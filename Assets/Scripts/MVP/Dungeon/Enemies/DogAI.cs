using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Sklepní pes (Charger): telegraf, rozběh po přímce, omráčení po nárazu do zdi nebo do hráče (Core ChargerStateMachine).
    /// Na konci telegrafu přestane mířit (vykřičník ztmavne), takže kdo teď ukročí stranou, rozběhu uhne.
    /// </summary>
    public class DogAI : EnemyBrain
    {
        private ChargerStateMachine charger;
        private readonly ChargeMark mark = new ChargeMark();
        private Vector2 dirLock;

        public override bool Committed => charger != null && charger.Phase != ChargerPhase.Idle;
        public ChargerPhase Phase => charger.Phase;
        /// <summary>Pes je v telegrafu a směr rozběhu už nezmění (test, případně zvuk).</summary>
        public bool AimLocked => charger.Phase == ChargerPhase.Telegraph && charger.TimeLeft <= Body.Definition.AimLockTime;

        protected override void OnInit()
        {
            charger = new ChargerStateMachine(Body.Definition.Charger);
        }

        private void OnDestroy() => mark.Hide();

        public override bool Interrupt()
        {
            if (!charger.Interrupt()) return false;
            mark.Hide();
            return true;
        }

        private readonly System.Collections.Generic.HashSet<EnemyController> trampled = new System.Collections.Generic.HashSet<EnemyController>();
        /// <summary>Kdo se mu při rozběhu připlete do cesty, toho porazí taky.</summary>
        private void TrampleOthers()
        {
            foreach (var other in EnemyController.AllCopy())
                if (other != Body && Vector2.Distance(other.transform.position, transform.position) < Body.Radius + 0.35f && trampled.Add(other)) other.HurtByOther(Body.Damage);
        }

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            var sr = Body.Renderer;
            // v chodbě se rozběhu uhnout nedá: tam se jen přiblíží a kousne
            bool corridor = Body.PlayerInCorridor && charger.Phase == ChargerPhase.Idle;
            var before = charger.Phase;
            charger.Update(dt, corridor || Body.IsBiting ? float.MaxValue : Body.Dist);
            if (before != ChargerPhase.Telegraph && charger.Phase == ChargerPhase.Telegraph) Body.View.WindUp(Body.DirToPlayer, def.TelegraphTime);
            switch (charger.Phase)
            {
                case ChargerPhase.Idle:
                    Body.View.Tilt = 0f;
                    trampled.Clear();
                    dirLock = Vector2.zero;
                    // drží si odstup na rozběh: ze vzdálenosti nula by se rozběhu uhnout nedalo
                    if (corridor || Body.IsBiting) { if (Body.Dist > Body.Radius * 1.1f && !Body.IsBiting) Body.Approach(dt, def.Speed); Body.ContactAttack(); }
                    else if (!Body.CanFollow || (Body.Dist > def.ChargeDistance && (Body.Dist < def.ChaseRange * 0.6f || !Body.PlayerInHome))) Body.Approach(dt, def.Speed);
                    break;
                case ChargerPhase.Telegraph:
                    bool aiming = !AimLocked;
                    if (aiming || dirLock == Vector2.zero) dirLock = Body.DirToPlayer;
                    mark.Show(Body, dirLock, aiming);
                    break;
                case ChargerPhase.Charge:
                    mark.Hide();
                    if (Body.Move(dirLock * def.ChargeSpeed * dt)) charger.NotifyWallHit();
                    TrampleOthers();
                    if (Body.Dist < Body.Radius + 0.35f && Body.HasClearLine && charger.RegisterPlayerHit())
                    {
                        Body.HurtPlayer();
                        charger.NotifyPlayerImpact();
                    }
                    break;
                case ChargerPhase.Stunned:
                    mark.Hide();
                    Body.View.Tilt = 90f;
                    sr.color = new Color(0.7f, 0.9f, 1f);
                    break;
            }
        }
    }
}
