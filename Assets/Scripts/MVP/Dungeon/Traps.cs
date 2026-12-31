using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Past na podlaze nebo ve zdi. Hroty zraní i nepřítele, který se honí za hráčem.</summary>
    public abstract class Trap : MonoBehaviour
    {
        protected const float StepRadius = 0.55f;
        protected DungeonBootstrap dungeon;
        protected TrapConfig numbers;
        protected SpriteRenderer sr;

        public Vector2 Position => transform.position;
        protected PlayerController Player => dungeon.Player;
        protected bool PlayerOn => Vector2.Distance(Player.transform.position, transform.position) < StepRadius && !Player.IsDashing;
        /// <summary>Poškození podle hloubky, obtížnosti a třídy (zloděje pasti zraní méně).</summary>
        protected float Damage(float baseDamage) => EnemyScaling.Scale(baseDamage, GameSession.State.Run.Floor) * GameSession.Difficulty.EnemyDamage * GameSession.Character.TrapDamage;

        public static Trap Create(DungeonBootstrap dungeon, TrapConfig numbers, TrapSpot spot, System.Random rng)
        {
            var art = dungeon.Config.art;
            var go = World.MakeSprite(spot.Kind + "Trap", spot.Kind == TrapKind.Spikes ? art.spikesDown : spot.Kind == TrapKind.Pit ? art.pit : art.dartHole, new Vector3(spot.X, spot.Y, 0), -40);
            Trap t = spot.Kind == TrapKind.Spikes ? go.AddComponent<SpikeTrap>() : spot.Kind == TrapKind.Pit ? go.AddComponent<PitTrap>() : (Trap)go.AddComponent<DartTrap>();
            t.dungeon = dungeon; t.numbers = numbers; t.sr = go.GetComponent<SpriteRenderer>();
            t.Setup(rng);
            return t;
        }

        protected abstract void Setup(System.Random rng);
        protected abstract void Tick(float dt);

        /// <summary>Detektor pastí je obarví, bez něj jsou vidět jen slabě.</summary>
        protected Color Look => GameSession.Knows(AbilityId.TrapDetector)
            ? Color.Lerp(Color.white, new Color(1f, 0.35f, 0.25f), 0.35f + 0.35f * Mathf.Sin(Time.time * 4f)) : new Color(1, 1, 1, numbers.visibility);

        private void Update()
        {
            if (Time.deltaTime <= 0f || !dungeon.Built || Player == null || Player.IsDead) return;
            Tick(Time.deltaTime);
            if (Time.time < warnUntil) sr.color = Color.Lerp(Color.white, new Color(1f, 0.2f, 0.15f), 0.5f + 0.5f * Mathf.Sin(Time.time * 20f));
        }

        private float warnUntil;
        /// <summary>Někdo na ni právě láká (ropucha míří jazykem): bliká, ať to hráč vidí předem.</summary>
        public void Warn() => warnUntil = Time.time + 0.15f;
    }

    /// <summary>Hroty: jezdí pravidelně, chce to počkat, až zajedou.</summary>
    public class SpikeTrap : Trap
    {
        private SpikeCycle cycle;
        private bool struck;
        private readonly System.Collections.Generic.HashSet<EnemyController> pierced = new System.Collections.Generic.HashSet<EnemyController>();
        public SpikePhase Phase => cycle.Phase;

        protected override void Setup(System.Random rng) =>
            cycle = new SpikeCycle(numbers.spikesDown, numbers.spikesWarning, numbers.spikesUp, (float)rng.NextDouble() * 3f);

        protected override void Tick(float dt)
        {
            cycle.Tick(dt);
            var art = dungeon.Config.art;
            sr.sprite = Phase == SpikePhase.Up ? art.spikesUp : art.spikesDown;
            sr.color = Phase == SpikePhase.Down ? Look : Color.white;
            // varování: hroty cvaknou a zatřesou se
            transform.localScale = Vector3.one * World.SpriteScale * (Phase == SpikePhase.Warning ? 1f + 0.12f * Mathf.Abs(Mathf.Sin(Time.time * 25f)) : 1f);
            if (Phase != SpikePhase.Up) { struck = false; pierced.Clear(); return; }
            foreach (var e in EnemyController.AllCopy())
                if (e.Brain != null && !e.Brain.PassesWalls && e.Definition.Behavior != EnemyBehavior.Erratic && Vector2.Distance(e.transform.position, transform.position) < StepRadius && pierced.Add(e))
                    e.HurtByOther(EnemyScaling.Scale(numbers.spikesDamage, GameSession.State.Run.Floor));
            if (struck || !PlayerOn) return;
            struck = Player.Hurt(Damage(numbers.spikesDamage), "spikes", trainsDefense: false, attack: "spikes");
        }
    }

    /// <summary>Propadlo: podlaha praská, a kdo na ní zůstane stát, spadne o patro níž.</summary>
    public class PitTrap : Trap
    {
        private TrapFuse fuse;
        protected override void Setup(System.Random rng) => fuse = new TrapFuse(numbers.pitDelay);

        protected override void Tick(float dt)
        {
            bool fell = fuse.Tick(dt, PlayerOn);
            sr.color = Color.Lerp(Look, Color.white, fuse.Progress * 2f);
            if (!fell) return;
            // pád bere díl plných životů a brnění proti němu nepomůže; zloděj umí padat líp
            float hurt = GameSession.Stats.MaxHp * numbers.pitShare * GameSession.Character.TrapDamage;
            Player.HurtTrue(hurt, "pit");
            if (!Player.IsDead) dungeon.FallDown(hurt);
        }
    }

    /// <summary>Šipky ze zdi: vystřelí po dráze před sebou, jakmile do ní hráč vstoupí.</summary>
    public class DartTrap : Trap
    {
        private TrapFuse fuse;
        private Vector2 dir;
        private Rect room;
        /// <summary>Kam střílí.</summary>
        public Vector2 Direction => dir;

        protected override void Setup(System.Random rng) => fuse = new TrapFuse(numbers.dartDelay, numbers.dartCooldown);

        public void Aim(Vector2 direction, Rect bounds)
        {
            dir = direction;
            room = bounds;
            transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        private bool PlayerInLine
        {
            get
            {
                Vector2 p = Player.transform.position, to = p - Position;
                return room.Contains(p) && Vector2.Dot(to, dir) > 0.6f && Mathf.Abs(to.x * dir.y - to.y * dir.x) < 0.45f && !LineOfSight.Blocked(Position + dir * 0.7f, p);
            }
        }

        protected override void Tick(float dt)
        {
            bool shoot = fuse.Tick(dt, PlayerInLine);
            sr.color = Color.Lerp(Look, new Color(1f, 0.5f, 0.3f), fuse.Progress);
            if (!shoot) return;
            var go = World.MakeSprite("Dart", dungeon.Config.art.arrow, Position + dir * 0.5f, 20);
            go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            var dart = go.AddComponent<ArrowProjectile>();
            dart.velocity = dir * numbers.dartSpeed;
            dart.player = Player;
            dart.bounds = room;
            dart.damage = Damage(numbers.dartDamage);
            dart.source = "darts";
            dart.trapDamage = EnemyScaling.Scale(numbers.dartDamage, GameSession.State.Run.Floor);
        }
    }
}
