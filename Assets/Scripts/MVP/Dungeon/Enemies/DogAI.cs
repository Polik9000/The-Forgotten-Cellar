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

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            var sr = Body.Renderer;
            // v chodbě se rozběhu uhnout nedá: tam se jen přiblíží a kousne
            bool corridor = Body.PlayerInCorridor && charger.Phase == ChargerPhase.Idle;
            charger.Update(dt, corridor ? float.MaxValue : Body.Dist);
            switch (charger.Phase)
            {
                case ChargerPhase.Idle:
                    sr.transform.rotation = Quaternion.identity;
                    dirLock = Vector2.zero;
                    // drží si odstup na rozběh: ze vzdálenosti nula by se rozběhu uhnout nedalo
                    if (corridor) { if (Body.Dist > Body.Radius * 1.1f) Body.Approach(dt, def.Speed); Body.ContactAttack(); }
                    else if (!Body.CanFollow || (Body.Dist > def.ChargeDistance && (Body.Dist < def.ChaseRange * 0.6f || !Body.PlayerInHome))) Body.Approach(dt, def.Speed);
                    break;
                case ChargerPhase.Telegraph:
                    bool aiming = !AimLocked;
                    if (aiming || dirLock == Vector2.zero) dirLock = Body.DirToPlayer;
                    mark.Show(Body, dirLock, aiming);
                    sr.color = new Color(1f, 0.75f, 0.75f);
                    break;
                case ChargerPhase.Charge:
                    mark.Hide();
                    if (Body.Move(dirLock * def.ChargeSpeed * dt)) charger.NotifyWallHit();
                    if (Body.Dist < Body.Radius + 0.35f && charger.RegisterPlayerHit())
                    {
                        Body.Player.Hurt(def.DmgOnFloor(Body.Floor), def.Id);
                        charger.NotifyPlayerImpact();
                    }
                    break;
                case ChargerPhase.Stunned:
                    mark.Hide();
                    sr.transform.rotation = Quaternion.Euler(0, 0, 90f);
                    sr.color = new Color(0.7f, 0.9f, 1f);
                    break;
            }
        }
    }
}
