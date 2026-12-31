using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Bomba z dílny. Dopad i dosah výbuchu jsou vidět během doutnání pojistky.</summary>
    public sealed class ThrownBomb : MonoBehaviour
    {
        private PlayerController player;
        private float timeLeft, fuse, radius, damage;
        private SpriteRenderer flash;
        private Vector2 from, landing;
        private Rect? cage;

        public static bool IsBomb(IItem item, VillageConfig config) => config.bomb != null && item.Id == config.bomb.Id;

        public static Vector2 Landing(Vector2 from, Vector2 aim, Vector2? cursor, float range)
        {
            Vector2 offset = cursor.HasValue ? Vector2.ClampMagnitude(cursor.Value - from, range) : aim * range;
            var hit = Physics2D.Linecast(from, from + offset, LineOfSight.WallsMask);
            return hit.collider == null ? from + offset : hit.point - offset.normalized * 0.15f;
        }

        public static bool Throw(GameConfig config, PlayerController player, Vector2 at)
        {
            var configBomb = config.village;
            Vector2 from = player.transform.position;
            Rect? cage = player.ShotCage?.Invoke();
            if (cage.HasValue && !cage.Value.Contains(at)) return false;
            if (!GameSession.State.IsOnRun || Vector2.Distance(from, at) < 0.25f) return false;
            var bomb = World.MakeSprite("LitBomb", configBomb.bomb.Icon, from, 1520).AddComponent<ThrownBomb>();
            bomb.player = player;
            bomb.from = from;
            bomb.landing = at;
            bomb.fuse = bomb.timeLeft = configBomb.bombFuse;
            bomb.radius = configBomb.bombRadius;
            bomb.damage = configBomb.bombDamage;
            bomb.cage = cage;
            bomb.flash = World.MakeSprite("BombRadius", config.art.zone, at, -34, bomb.transform, false).GetComponent<SpriteRenderer>();
            bomb.flash.transform.localScale = Vector3.one * (2f * bomb.radius / bomb.flash.sprite.bounds.size.x / bomb.transform.lossyScale.x);
            World.Glow(bomb.flash);
            return true;
        }

        private void Update()
        {
            timeLeft -= Time.deltaTime;
            float flight = Mathf.Clamp01((fuse - timeLeft) * 4f);
            transform.position = Vector2.Lerp(from, landing, flight) + Vector2.up * (Mathf.Sin(flight * Mathf.PI) * 0.6f);
            flash.transform.position = landing;
            flash.color = new Color(1f, 0.52f, 0.16f, Mathf.Lerp(0.35f, 0.9f, 1f - timeLeft / fuse));
            if (timeLeft > 0f) return;
            PlayerProjectile.Explode(landing, radius, damage, SkillId.Ranged, default, cage, bomb: true);
            if (player != null && Vector2.Distance(landing, player.transform.position) <= radius && !LineOfSight.Blocked(landing, player.transform.position))
                player.Hurt(damage, "bomb", trainsDefense: false, attack: "explosion");
            CameraShake.Kick(0.3f);
            Destroy(gameObject);
        }
    }

    /// <summary>Střela nepřítele: letí rovně a skončí o hráče, zeď, překážku nebo okraj místnosti. Dá se jí uhnout i se za něco schovat.</summary>
    public abstract class Projectile : MonoBehaviour
    {
        protected const float HitDistance = 0.55f;

        public Vector2 velocity;
        public PlayerController player;
        public Rect bounds;
        private float life = 4f;

        private void Update()
        {
            if (!Step(Time.deltaTime)) Destroy(gameObject);
        }

        /// <summary>Posune střelu o jeden krok. Vrací false, když skončila (zásah, zeď, okraj místnosti, čas).</summary>
        public bool Step(float dt)
        {
            if (dt <= 0f) return true;
            Vector2 from = transform.position;
            Vector2 p = from + velocity * dt;
            life -= dt;
            if (life <= 0) return false;
            if (TryHitAlongPath(from, p)) return false;
            if (!bounds.Contains(p) || LineOfSight.Blocked(from, p)) return false;
            transform.position = p;
            if (player == null || Vector2.Distance(p, player.transform.position) >= HitDistance) return true;
            OnHit();
            return false;
        }

        protected abstract void OnHit();
        protected virtual bool TryHitAlongPath(Vector2 from, Vector2 to) => false;

        protected static float HitAt(Vector2 from, Vector2 to, Vector2 target, float radius)
        {
            Vector2 path = to - from;
            float length = path.magnitude;
            Vector2 offset = target - from;
            if (offset.sqrMagnitude <= radius * radius) return 0f;
            if (length <= 0f) return float.PositiveInfinity;
            Vector2 direction = path / length;
            float along = Vector2.Dot(offset, direction);
            float acrossSquared = Mathf.Max(0f, offset.sqrMagnitude - along * along);
            if (along < 0f || acrossSquared > radius * radius) return float.PositiveInfinity;
            float hit = along - Mathf.Sqrt(radius * radius - acrossSquared);
            return hit <= length ? hit / length : float.PositiveInfinity;
        }
    }

    /// <summary>Pavučina pavouka: zpomalí hráče.</summary>
    public class WebProjectile : Projectile
    {
        protected override void OnHit()
        {
            GameSession.Slow.Apply();
            GameSession.Say(Loc.T("Webbed! You are slowed."));
        }
    }

    /// <summary>Šíp kostlivce lučištníka: zraní hráče.</summary>
    public class ArrowProjectile : Projectile
    {
        public float damage;
        public string source;
        public float trapDamage;

        protected override void OnHit() =>
            player.Hurt(damage, source, (Vector2)transform.position - velocity, trainsDefense: trapDamage <= 0f,
                attack: trapDamage > 0f ? "dart" : "projectile");

        protected override bool TryHitAlongPath(Vector2 from, Vector2 to)
        {
            if (trapDamage <= 0f) return false;
            float first = player != null && !player.IsDead
                ? VisibleHitAt(from, to, player.transform.position, HitDistance)
                : float.PositiveInfinity;
            EnemyController hit = null;
            foreach (var enemy in EnemyController.AllCopy())
            {
                if (!enemy.CanTakeHazardDamage(true)) continue;
                float contact = VisibleHitAt(from, to, enemy.transform.position, Mathf.Max(HitDistance, enemy.Radius));
                if (contact >= first) continue;
                first = contact;
                hit = enemy;
            }
            if (float.IsPositiveInfinity(first)) return false;
            transform.position = Vector2.Lerp(from, to, first);
            if (hit != null) hit.HurtByOther(trapDamage, canHitUnalerted: true);
            else OnHit();
            return true;
        }

        private float VisibleHitAt(Vector2 from, Vector2 to, Vector2 target, float radius)
        {
            float contact = HitAt(from, to, target, radius);
            if (float.IsPositiveInfinity(contact)) return contact;
            return bounds.Contains(target) && !LineOfSight.Blocked(from, target) ? contact : float.PositiveInfinity;
        }
    }

    /// <summary>Střela hráče (šíp, kouzelný výboj, ohnivá koule): zraní první nepřátele v cestě, zastaví ji zeď.</summary>
    public class PlayerProjectile : MonoBehaviour
    {
        /// <summary>Poloměr, ve kterém střela zasáhne tělo nepřítele (dlaždice).</summary>
        private const float HitDistance = 0.55f;

        public Vector2 velocity;
        public float range, damage;
        public SkillId by;
        public RuneEffects runes;
        /// <summary>Proletí nepřítelem a letí dál.</summary>
        public bool pierce;
        /// <summary>Po dopadu zraní všechny do téhle vzdálenosti (0 = jen zasaženého).</summary>
        public float blast;
        /// <summary>Kde smí letět. Ze startovní místnosti střela ven nevyletí: nepřátelé do ní nesmí, takže by je šlo beztrestně postřílet.</summary>
        public Rect? cage;
        public System.Action<bool> Landed;

        private readonly System.Collections.Generic.HashSet<IHittable> struck = new System.Collections.Generic.HashSet<IHittable>();

        private void Update()
        {
            if (!Step(Time.deltaTime)) Destroy(gameObject);
        }

        /// <summary>Jeden krok letu. Vrací false, když střela skončila.</summary>
        public bool Step(float dt)
        {
            Vector2 from = transform.position, p = from + velocity * dt;
            range -= velocity.magnitude * dt;
            bool stopped = range <= 0 || (cage.HasValue && !cage.Value.Contains(p)) || LineOfSight.Blocked(from, p);
            if (!stopped) transform.position = p;
            foreach (var h in Hittables.Copy())
            {
                if (!h.CanBeHit || struck.Contains(h) || DistanceTo(h, transform.position) > HitDistance + h.ExtraReach) continue;
                struck.Add(h);
                if (blast > 0) { stopped = true; break; }
                Landed?.Invoke(h.TakeDamage(damage, from, by, runes));
                if (!pierce) return false;
            }
            if (stopped && blast > 0) Explode(transform.position, blast, damage, by, runes);
            return !stopped;
        }

        private static float DistanceTo(IHittable h, Vector2 p)
        {
            Vector2 at = h.Position;
            at.y = Mathf.Clamp(p.y, at.y, at.y + h.Height);
            return Vector2.Distance(at, p);
        }

        public static void Explode(Vector2 at, float radius, float damage, SkillId by, RuneEffects runes, Rect? cage = null, bool bomb = false)
        {
            foreach (var h in Hittables.Copy())
            {
                if (!h.CanBeHit || (cage.HasValue && !cage.Value.Contains(h.Position))
                    || DistanceTo(h, at) > radius + h.ExtraReach || LineOfSight.Blocked(at, h.Position)) continue;
                if (bomb && h is EnemyController enemy) enemy.TakeBombDamage(damage, at);
                else h.TakeDamage(damage, at, by, runes);
            }
        }
    }

    /// <summary>Past, kterou položil hráč: sklapne pod prvním nepřítelem, zraní ho a omráčí nebo zmrazí.</summary>
    public class PlayerTrap : MonoBehaviour
    {
        private const float TriggerDistance = 0.7f, Arming = 0.3f;

        public float damage, stun, radius, life = 30f;
        public SkillId by;
        public RuneEffects runes;
        private float age;

        private void Update()
        {
            age += Time.deltaTime;
            if (age < Arming) return;
            if (age > life) { Destroy(gameObject); return; }
            if (Hittables.Nearest(transform.position, TriggerDistance, h => h is EnemyController) == null) return;
            foreach (var h in Hittables.Copy())
            {
                if (!h.CanBeHit || Vector2.Distance(transform.position, h.Position) - h.ExtraReach > radius) continue;
                h.TakeDamage(damage, transform.position, by, runes);
                if (stun > 0 && h is EnemyController e) e.Stun(stun);
            }
            Destroy(gameObject);
        }
    }
}
