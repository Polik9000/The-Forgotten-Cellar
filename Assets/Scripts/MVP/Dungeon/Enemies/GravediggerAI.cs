using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Hrobník (Reviver): jde ke kostem padlého kostlivce ve své místnosti a zaříkáváním ho oživí (Core ReviveRitual). Když žádné
    /// kosti nejsou, jde po hráči s lopatou. Kdo ho nezabije prvního, bojuje pořád dokola.
    /// </summary>
    public class GravediggerAI : EnemyBrain
    {
        private static readonly Color RitualColor = new Color(0.5f, 1f, 0.55f);

        private ReviveRitual ritual;

        public bool IsChanneling => ritual != null && ritual.IsChanneling;
        public override bool Committed => IsChanneling;
        public override bool OwnsColor => IsChanneling;
        /// <summary>Kosti v místnosti ho zaměstnají, i když o hráči neví.</summary>
        public override bool Patrols => BonePile.Nearest(Body.RoomId, transform.position) == null;

        protected override void OnInit() => ritual = new ReviveRitual(Body.Definition.ReviveTime, Body.Definition.ReviveCooldown);

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            var bones = BonePile.Nearest(Body.RoomId, transform.position);
            bool inReach = bones != null && Vector2.Distance(bones.transform.position, transform.position) <= def.ReviveRange;
            if (ritual.Tick(dt, inReach))
            {
                Body.Raise(bones, def.ReviveHpFraction);
                GameEvents.RaiseEnemyRevived(bones.Definition.Id);
                GameSession.Say(Loc.T("The gravedigger raises the dead!"));
            }
            if (IsChanneling)
            {
                Body.Renderer.color = Color.Lerp(Color.white, RitualColor, 0.4f + 0.6f * ritual.Progress);
                return;
            }
            if (bones == null) { Body.Chase(dt, def.Speed); return; }
            if (!inReach) Body.WalkTo(bones.transform.position, dt, def.Speed);
            Body.ContactAttack();
        }
    }
}
