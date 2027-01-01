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
            var sprite = spot.Kind switch
            {
                TrapKind.Spikes => art.spikesDown,
                TrapKind.Pit => art.pit,
                TrapKind.Bell => numbers.bellSprite,
                TrapKind.FallingRocks => numbers.rockPlateSprite,
                _ => art.dartHole,
            };
            var go = World.MakeSprite(spot.Kind + "Trap", sprite, new Vector3(spot.X, spot.Y, 0), -40);
            Trap t = spot.Kind switch
            {
                TrapKind.Spikes => go.AddComponent<SpikeTrap>(),
                TrapKind.Pit => go.AddComponent<PitTrap>(),
                TrapKind.Bell => go.AddComponent<BellTrap>(),
                TrapKind.FallingRocks => go.AddComponent<RockfallTrap>(),
                _ => go.AddComponent<DartTrap>(),
            };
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
            // Při přechodu domů může stará scéna dostat ještě jeden snímek.
            if (Time.deltaTime <= 0f || !dungeon.Built || Player == null || Player.IsDead || GameSession.State?.Run == null) return;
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
        private float fuseLeft;
        private float reopenAt;
        protected override void Setup(System.Random rng) { }

        protected override void Tick(float dt)
        {
            if (Time.time < reopenAt)
            {
                DropThoseOnPit();
                return;
            }
            if (fuseLeft <= 0f)
            {
                sr.sprite = dungeon.Config.art.pit;
                sr.color = Look;
                if (PlayerOn || EnemyController.All.Exists(OnPit)) fuseLeft = numbers.pitDelay;
                return;
            }
            fuseLeft -= dt;
            sr.color = Color.Lerp(Look, Color.white, 1f - fuseLeft / numbers.pitDelay);
            if (fuseLeft > 0f) return;
            reopenAt = Time.time + 2f;
            sr.sprite = dungeon.Config.art.chasmEdge;
            DropThoseOnPit();
        }

        private void DropThoseOnPit()
        {
            foreach (var enemy in EnemyController.AllCopy()) if (OnPit(enemy)) enemy.FallIntoPit();
            if (!PlayerOn) return;
            // pád bere díl plných životů a brnění proti němu nepomůže; zloděj umí padat líp
            float hurt = GameSession.Stats.MaxHp * numbers.pitShare * GameSession.Character.TrapDamage;
            Player.HurtTrue(hurt, "pit");
            if (!Player.IsDead) dungeon.FallDown(hurt);
        }

        private bool OnPit(EnemyController enemy) => enemy != null && enemy.CanFall && Vector2.Distance(enemy.transform.position, Position) < StepRadius;
    }

    public class BellTrap : Trap
    {
        private float ringsAt;
        protected override void Setup(System.Random rng) => sr.color = Color.white;

        protected override void Tick(float dt)
        {
            if (!PlayerOn || Time.time < ringsAt) return;
            ringsAt = Time.time + numbers.bellCooldown;
            var own = dungeon.Layout.At(World.GridOf(Position));
            if (own == null) return;
            foreach (var enemy in dungeon.Enemies)
            {
                if (enemy == null || enemy.Hp <= 0f) continue;
                var room = dungeon.Layout.At(World.GridOf(enemy.transform.position));
                if (room == null) continue;
                if (room == own || room == dungeon.Layout.Neighbor(own, Doors.North) || room == dungeon.Layout.Neighbor(own, Doors.South)
                    || room == dungeon.Layout.Neighbor(own, Doors.East) || room == dungeon.Layout.Neighbor(own, Doors.West))
                    enemy.HearBell(Position, numbers.bellAttention);
            }
            Warn();
            GameSession.Say(Loc.T("The alarm bell rings. Nearby enemies heard it!"));
        }
    }

    public class RockfallTrap : Trap
    {
        private System.Random rng;
        private int stones;
        private float ringsAt, stoneAt;
        protected override void Setup(System.Random random) { rng = new System.Random(random.Next()); }

        protected override void Tick(float dt)
        {
            if (stones == 0)
            {
                if (!PlayerOn || Time.time < ringsAt) return;
                ringsAt = Time.time + numbers.rockCooldown;
                stones = rng.Next(4, 7);
                stoneAt = Time.time;
            }
            if (Time.time < stoneAt) return;
            Vector2 at = Position;
            if (stones < 4)
            {
                var offset = new Vector2((float)(rng.NextDouble() - 0.5) * 4f, (float)(rng.NextDouble() - 0.5) * 4f);
                if (dungeon.Floor.IsPassable(at + offset)) at += offset;
            }
            stoneAt = Time.time + numbers.rockDelayBetween;
            stones--;
            FallingStone.Create(dungeon.Config, Player, at, numbers.rockWarning, numbers.rockRadius,
                Damage(numbers.rockDamage), EnemyScaling.Scale(numbers.rockDamage, GameSession.State.Run.Floor));
        }
    }

    public class FallingStone : MonoBehaviour
    {
        private GameConfig config;
        private PlayerController player;
        private SpriteRenderer mark;
        private float left, warning, radius, playerDamage, enemyDamage;

        public static void Create(GameConfig config, PlayerController player, Vector2 at, float warning, float radius, float playerDamage, float enemyDamage)
        {
            var rock = World.MakeSprite("RockfallMark", config.art.zone, at, -34, null, false).AddComponent<FallingStone>();
            rock.config = config;
            rock.player = player;
            rock.warning = rock.left = warning;
            rock.radius = radius;
            rock.playerDamage = playerDamage;
            rock.enemyDamage = enemyDamage;
            rock.mark = rock.GetComponent<SpriteRenderer>();
            World.Glow(rock.mark);
            rock.transform.localScale = Vector3.one * (radius * 2f / rock.mark.sprite.bounds.size.x);
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;
            left -= Time.deltaTime;
            mark.color = new Color(1f, 0.4f, 0.2f, Mathf.Lerp(0.3f, 0.85f, 1f - left / warning));
            if (left > 0f) return;
            Vector2 at = transform.position;
            if (player != null && Vector2.Distance(at, player.transform.position) <= radius && !LineOfSight.Blocked(at, player.transform.position))
                player.Hurt(playerDamage, "rockfall", trainsDefense: false, attack: "falling_rock");
            foreach (var enemy in EnemyController.AllCopy())
                if (enemy != null && Vector2.Distance(at, enemy.transform.position) <= radius && !LineOfSight.Blocked(at, enemy.transform.position))
                    enemy.HurtByOther(enemyDamage, canHitUnalerted: true);
            var impact = World.MakeSprite("FallenRock", config.art.risenRock, at, -34);
            impact.AddComponent<TimedVisual>().life = 0.4f;
            CameraShake.Kick(0.12f);
            Destroy(gameObject);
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
