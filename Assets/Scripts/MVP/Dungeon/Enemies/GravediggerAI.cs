using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Kostlivce oživí lopatou přímo u hromádky kostí. Zásah kopání přeruší.</summary>
    public class GravediggerAI : EnemyBrain
    {
        private ReviveRitual ritual;
        private int strokes;
        public bool IsChanneling => ritual != null && ritual.IsChanneling;
        public override bool Committed => IsChanneling;
        public override bool Patrols => BonePile.Nearest(Body.RoomId, transform.position) == null;
        public override bool Interrupt() => ritual.Interrupt();
        public Vector2 DigDirection { get; private set; }
        public float DigLift => Mathf.PingPong(ritual.Progress * 6f, 1f);

        protected override void OnInit() => ritual = new ReviveRitual(Body.Definition.ReviveTime, Body.Definition.ReviveCooldown);

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            var bones = BonePile.Nearest(Body.RoomId, transform.position);
            bool inReach = bones != null
                && Vector2.Distance(bones.transform.position, transform.position) <= def.ReviveRange
                && !LineOfSight.Blocked(transform.position, bones.transform.position);
            bool wasDigging = IsChanneling;
            if (ritual.Tick(dt, inReach))
            {
                DigDirt(bones.transform.position);
                Body.Raise(bones, def.ReviveHpFraction);
                GameEvents.RaiseEnemyRevived(bones.Definition.Id);
                GameSession.Say(Loc.T("The gravedigger raises the dead!"));
                return;
            }
            if (IsChanneling)
            {
                var at = (Vector2)bones.transform.position;
                DigDirection = (at - (Vector2)transform.position).normalized;
                Body.Renderer.flipX = DigDirection.x > 0f;
                bones.Stir(ritual.Progress);
                if (!wasDigging) strokes = 0;
                int next = Mathf.FloorToInt(ritual.Progress * 3f);
                if (next > strokes) { strokes = next; DigDirt(at); }
                return;
            }
            if (bones == null) { Body.Chase(dt, def.Speed); return; }
            if (!inReach && !Body.IsBiting) Body.WalkTo(bones.transform.position, dt, def.Speed);
            Body.ContactAttack();
        }

        public override float FilterDamage(float damage, Vector2 from, bool magic)
        {
            if (damage > 0f) ritual.Interrupt();
            return damage;
        }

        private void DigDirt(Vector2 at)
        {
            for (int i = -1; i <= 1; i++)
            {
                var grain = World.MakeSprite("Dirt", Body.Config.art.pixel, at + Vector2.right * (i * 0.1f), 1540, null, false);
                grain.transform.localScale = Vector3.one * (0.08f / Body.Config.art.pixel.bounds.size.x);
                grain.GetComponent<SpriteRenderer>().color = new Color(0.54f, 0.35f, 0.19f);
                var time = grain.AddComponent<TimedVisual>();
                time.life = 0.35f;
                time.drift = new Vector2(i * 0.85f, 1.5f);
                time.gravity = 7f;
            }
        }
    }
}
