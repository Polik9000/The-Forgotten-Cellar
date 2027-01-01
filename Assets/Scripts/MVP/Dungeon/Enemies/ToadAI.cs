using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Obří ropucha (Puller): jazykem přitáhne hráče, jen když mezi nimi není zeď (Core TongueAttack).</summary>
    public class ToadAI : EnemyBrain
    {
        private TongueAttack tongue;

        public override bool Committed => tongue != null && tongue.Phase == TonguePhase.Windup;
        public override float WindupProgress => tongue != null ? tongue.WindupProgress : 0f;
        public override bool Interrupt() => tongue.Cancel();

        protected override void OnInit()
        {
            tongue = Body.Definition.CreateTongue();
            dice = new System.Random(Body.Floor * 397 ^ Body.SpawnIndex);
        }

        // ---------------- past mezi ní a hráčem ----------------

        /// <summary>Jak často zkusí hráče přitáhnout přes past, jak dlouho si pro ni přechází (s) a jak daleko za ní stojí (dlaždice).</summary>
        private const float BaitChance = 0.4f, BaitTime = 2.5f, BehindTrap = 1.3f;
        private System.Random dice;
        private Trap bait;
        private float baitLeft;
        private bool thought;

        /// <summary>Kam si stoupnout, aby past ležela mezi ní a hráčem.</summary>
        private Vector2 BehindBait => bait.Position + (bait.Position - (Vector2)Body.Player.transform.position).normalized * BehindTrap;

        private bool Useful(Trap t)
        {
            bait = t;
            float reach = Vector2.Distance(BehindBait, Body.Player.transform.position);
            return !(t is DartTrap) && reach < tongue.Range - 0.3f && reach > Body.Definition.TongueMinRange && Body.CanStandAt(BehindBait)
                && Vector2.Distance(BehindBait, transform.position) < Body.Definition.Speed * BaitTime && !LineOfSight.Blocked(BehindBait, Body.Player.transform.position);
        }

        /// <summary>Jde si stoupnout za past. Vrací true, dokud je na cestě a jazyk si šetří.</summary>
        private bool Sneak(float dt)
        {
            if (tongue.Phase == TonguePhase.Cooldown) { thought = false; bait = null; return false; }
            if (tongue.Phase != TonguePhase.Ready) return false;
            if (!thought)
            {
                thought = true;
                Trap found = null;
                if (Body.Dungeon != null && dice.NextDouble() < BaitChance) foreach (var t in Body.Dungeon.Traps) if (t != null && Useful(t)) { found = t; break; }
                bait = found;
                baitLeft = BaitTime;
            }
            if (bait == null) return false;
            baitLeft -= dt;
            if (baitLeft <= 0f || !Useful(bait)) { bait = null; return false; }
            if (Vector2.Distance(transform.position, BehindBait) < 0.35f) return false;
            Body.WalkTo(BehindBait, dt, Body.Definition.Speed);
            return true;
        }

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            float dist = Body.Dist;
            if (dist > def.ChaseRange) return;
            // zeď se hledá jen v dosahu jazyka: mimo dosah je podmínka neplatná i bez ní
            bool wallBetween = dist <= tongue.Range && LineOfSight.Blocked(transform.position, Body.Player.transform.position);
            if (!wallBetween && !Body.IsBiting && Sneak(dt)) { Body.ContactAttack(); return; }
            if (Committed && bait != null) bait.Warn();
            // hráče, který už stojí u ní, jazykem netahá (odstrčilo by ho to od ní pryč)
            if (tongue.Update(dt, dist, wallBetween || dist < def.TongueMinRange))
            {
                var dir = Body.DirToPlayer;
                var g = World.MakeSprite("Tongue", Body.Config.art.tongue, transform.position + (Vector3)(dir * 1.0f), 1600, null, false);
                g.transform.localScale = new Vector3(dist / 0.15f, World.SpriteScale, 1);
                g.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                g.transform.position = transform.position + (Vector3)(dir * dist * 0.5f);
                g.AddComponent<TimedVisual>().life = 0.25f;
                bool overTrap = bait != null && Vector2.Dot(bait.Position - (Vector2)transform.position, dir) > 0f && Vector2.Distance(bait.Position, transform.position) < dist;
                Body.Player.Pull(overTrap ? bait.Position : (Vector2)transform.position + dir * 0.9f);
                Body.Player.Stun(Body.Config.status.TongueStunDuration);
                GameSession.Say(Loc.T("The toad's tongue stuns you and pulls you in!"));
            }
            else if (tongue.Phase != TonguePhase.Windup)
            {
                if (dist > Body.Radius * 1.1f && !Body.IsBiting) Body.Approach(dt, def.Speed);
            }
            Body.ContactAttack();
        }
    }
}
