using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Sklepní pes (Charger): telegraf, rozběh po přímce, omráčení po nárazu do zdi (Core ChargerStateMachine).
    /// Na konci telegrafu přestane mířit (vykřičník ztmavne), takže kdo teď ukročí stranou, rozběhu uhne.
    /// </summary>
    public class DogAI : EnemyBrain
    {
        private ChargerStateMachine charger;
        private GameObject mark;
        private Vector2 dirLock;

        public override bool Committed => charger != null && charger.Phase != ChargerPhase.Idle;
        public ChargerPhase Phase => charger.Phase;
        /// <summary>Pes je v telegrafu a směr rozběhu už nezmění (test, případně zvuk).</summary>
        public bool AimLocked => charger.Phase == ChargerPhase.Telegraph && charger.TimeLeft <= Body.Definition.AimLockTime;

        protected override void OnInit()
        {
            charger = new ChargerStateMachine(Body.Definition.Charger);
        }

        private void OnDestroy()
        {
            if (mark != null) Destroy(mark);
        }

        private void ClearMark()
        {
            if (mark != null) { Destroy(mark); mark = null; }
        }

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            var sr = Body.Renderer;
            charger.Update(dt, Body.Dist);
            switch (charger.Phase)
            {
                case ChargerPhase.Idle:
                    sr.transform.rotation = Quaternion.identity;
                    dirLock = Vector2.zero;
                    // drží si odstup na rozběh: ze vzdálenosti nula by se rozběhu uhnout nedalo
                    if (!Body.PlayerInRoom || (Body.Dist > def.ChargeDistance && Body.Dist < def.ChaseRange * 0.6f)) Body.Approach(dt, def.Speed);
                    break;
                case ChargerPhase.Telegraph:
                    bool aiming = !AimLocked;
                    if (aiming || dirLock == Vector2.zero) dirLock = Body.DirToPlayer;
                    if (mark == null) mark = World.MakeSprite("Telegraph", Body.Config.art.telegraphMark, transform.position, 1500);
                    mark.transform.position = transform.position + (Vector3)(dirLock * 1.3f);
                    mark.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dirLock.y, dirLock.x) * Mathf.Rad2Deg - 90f);
                    mark.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, aiming ? 0.45f : 1f);
                    sr.color = new Color(1f, 0.75f, 0.75f);
                    break;
                case ChargerPhase.Charge:
                    ClearMark();
                    if (Body.Move(dirLock * def.ChargeSpeed * dt)) charger.NotifyWallHit();
                    if (Body.Dist < Body.Radius + 0.35f && charger.RegisterPlayerHit()) Body.Player.Hurt(def.DmgOnFloor(Body.Floor), def.Id);
                    break;
                case ChargerPhase.Stunned:
                    ClearMark();
                    sr.transform.rotation = Quaternion.Euler(0, 0, 90f);
                    sr.color = new Color(0.7f, 0.9f, 1f);
                    break;
            }
        }
    }
}
