using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Společný základ čtyř učitelů a pána zla (A6). Než začne, promluví; mezi obyčejnými ranami střídá zvláštní útoky (Core MoveDeck) a pod
    /// polovinou životů přejde do druhé fáze: další útok navíc a kratší pauzy. Každý zvláštní útok je krok po kroku zapsaný
    /// v <see cref="Move"/>: co vrátí, to jsou vteřiny do dalšího kroku (0 = hned v dalším snímku).
    /// </summary>
    public abstract class MoveSetBoss : BossBrain
    {
        private const float FirstAttackDelay = 0.8f, TalkTime = 3f, SecondPhasePace = 1.4f;
        protected static readonly Color Dazed = new Color(0.7f, 0.9f, 1f), Casting = new Color(0.8f, 0.7f, 1f), Raging = new Color(1f, 0.6f, 0.45f);

        protected BossAttack strike;
        private KiteBehavior kite;
        private MoveDeck deck;
        private IEnumerator<float> move;
        private float wait, rest, talk = TalkTime;
        private bool greeted, hidden;

        public bool SecondPhase { get; private set; }
        /// <summary>Právě dělá zvláštní útok.</summary>
        public bool InMove => move != null;
        public override bool IsWindingUp => strike != null && strike.Phase == BossAttackPhase.Windup;
        public override float WindupProgress => strike != null ? strike.WindupProgress : 0f;
        /// <summary>Obyčejnou ránu jde přerušit, zvláštní útok ne.</summary>
        public override bool Interrupt() => !InMove && strike.Cancel();
        public override bool OwnsColor => InMove;
        public override bool CanBeHit => !hidden;

        /// <summary>Barva při zvláštním útoku a délka snímku pro jeho kroky.</summary>
        protected Color Tint = Color.white;
        protected float Dt { get; private set; }
        protected EnemyDefinition Def => Body.Definition;
        protected float SpecialDamage => Body.Damage * Def.ZoneDamage;
        protected Vector2 Pos => transform.position;
        protected Vector2 PlayerPos => Body.Player.transform.position;

        protected override bool Speaks => true;
        protected abstract string Greeting { get; }
        protected abstract string SecondPhaseText { get; }
        /// <summary>Při jakém podílu životů začne druhá fáze (0 = nemá ji).</summary>
        protected virtual float SecondPhaseAt => 0.5f;
        /// <summary>Kolik zvláštních útoků teď umí.</summary>
        protected abstract int Moves { get; }
        protected abstract IEnumerator<float> Move(int index);
        /// <summary>Co dělá mezi zvláštními útoky.</summary>
        protected abstract void Stance(float dt);
        /// <summary>Běží pořád, i při zvláštním útoku.</summary>
        protected virtual void Always(float dt) { }

        protected override void OnInit()
        {
            base.OnInit();
            deck = new MoveDeck(Body.Rng);
            rest = Def.MoveRest;
            bool shoots = Def.ShotCooldown > 0;
            strike = new BossAttack(Def.AttackWindup, shoots ? Def.ShotCooldown : Def.AttackSpeed, FirstAttackDelay);
            if (shoots) kite = Def.CreateKite();
        }

        protected override void Fight(float dt)
        {
            Dt = dt;
            // vyvolaný nemrtvý učitel už nemluví a jde rovnou do boje
            if (Summoned) { greeted = true; talk = 0; }
            if (!greeted) { greeted = true; GameSession.Speak(Greeting); }
            // nechá hráče dočíst, ledaže ho praští dřív
            if (talk > 0 && Body.Hp >= Body.MaxHp) { talk -= dt; return; }
            if (!Summoned && !SecondPhase && Body.Hp <= Body.MaxHp * SecondPhaseAt)
            {
                SecondPhase = true;
                LogPhase("second");
                GameSession.Speak(SecondPhaseText);
            }
            Always(dt);
            if (move != null)
            {
                wait -= dt;
                if (wait <= 0)
                {
                    if (move.MoveNext()) wait = move.Current;
                    else EndMove();
                }
                if (move != null) Body.Renderer.color = Tint;
                return;
            }
            rest -= dt * (SecondPhase ? SecondPhasePace : 1f);
            if (rest <= 0 && !IsWindingUp) { move = Move(deck.Next(Moves)); wait = 0; Tint = Color.white; return; }
            Stance(dt);
        }

        /// <summary>Přestane s tím, co právě dělá.</summary>
        protected void EndMove()
        {
            move = null;
            rest = Def.MoveRest;
            Body.Renderer.color = Color.white;
        }

        // ---------------- společné útoky ----------------

        /// <summary>Zblízka: jde k hráči, napřáhne se a udeří.</summary>
        protected void Melee(float dt, float speed)
        {
            if (!IsWindingUp && (Body.Dist > Body.Radius + 0.6f || !Body.HasClearLine)) Body.Approach(dt, speed);
            if (strike.Tick(dt, Body.InReach) && Body.InReach) Body.HurtPlayer();
        }

        /// <summary>Z dálky: drží odstup, natáhne a vystřelí tam, kde hráč je.</summary>
        protected void Ranged(float dt, Sprite shot, int count = 1)
        {
            bool sees = !LineOfSight.Blocked(Pos, PlayerPos);
            if (!IsWindingUp)
                switch (kite.Decide(Body.Dist, !sees, Body.LosesSightBackwards, dt))
                {
                    case KiteMove.Approach: Body.Approach(dt, Def.Speed); break;
                    case KiteMove.Retreat: Body.Move(-Body.DirToPlayer * Def.Speed * dt); break;
                }
            if (strike.Tick(dt, sees)) Fan(shot, count, 14f, 1f);
        }

        /// <summary>Vějíř střel k hráči.</summary>
        protected void Fan(Sprite sprite, int count, float step, float damage, Vector2? lockedAim = null)
        {
            Vector2 from = Pos + Vector2.up * 0.4f, aim = lockedAim ?? (PlayerPos - from).normalized;
            for (int i = 0; i < count; i++)
            {
                Vector2 dir = Quaternion.Euler(0, 0, (i - (count - 1) / 2f) * step) * aim;
                var go = World.MakeSprite("TeacherShot", sprite, from + dir * 0.6f, 1600);
                World.Glow(go.GetComponent<SpriteRenderer>());
                go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                var a = go.AddComponent<ArrowProjectile>();
                a.velocity = dir * Def.ShotSpeed; a.player = Body.Player; a.bounds = Body.Bounds;
                a.damage = Body.Damage * damage; a.source = Def.Id;
            }
        }

        /// <summary>Schová se, nebo se zase ukáže; schovaného nejde trefit.</summary>
        protected void Hide(bool on, float alpha = 0f)
        {
            hidden = on;
            Tint = on ? new Color(1f, 1f, 1f, alpha) : Color.white;
            Body.Renderer.color = Tint;
        }

        protected int HelpersAlive()
        {
            int n = 0;
            foreach (var e in EnemyController.All) if (e.Definition == Def.Helper) n++;
            return n;
        }

        /// <summary>Volné místo v aréně aspoň tak daleko od hráče.</summary>
        protected Vector2 FreeSpot(float fromPlayer, float toPlayer = 100f)
        {
            const int tries = 40;
            var r = Body.Bounds;
            for (int i = 0; i < tries; i++)
            {
                var p = new Vector2(Mathf.Lerp(r.xMin + 1f, r.xMax - 1f, (float)Body.Rng.NextDouble()), Mathf.Lerp(r.yMin + 1f, r.yMax - 1f, (float)Body.Rng.NextDouble()));
                float d = Vector2.Distance(p, PlayerPos);
                if (d >= fromPlayer && d <= toPlayer && Body.CanStandAt(p)) return p;
            }
            return Pos;
        }

        /// <summary>Kam se daným směrem dostane, než narazí.</summary>
        protected float Reach(Vector2 dir, float max)
        {
            float d = 0f;
            while (d + 0.25f <= max && Body.CanStandAt(Pos + dir * (d + 0.25f))) d += 0.25f;
            return Mathf.Max(d, 1f);
        }

        /// <summary>Odejde z arény bez smrti: uklidí po sobě všechno.</summary>
        public void Dismiss() => CleanUp();

        protected override void CleanUp()
        {
            foreach (var e in EnemyController.AllCopy()) if (Def.Helper != null && e.Definition == Def.Helper) Destroy(e.gameObject);
            foreach (var z in DangerZone.All.ToArray()) Destroy(z.gameObject);
        }
    }
}
