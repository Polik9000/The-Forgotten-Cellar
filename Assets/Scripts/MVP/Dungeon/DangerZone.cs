using System;
using System.Collections.Generic;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Označené místo, kam za chvíli dopadne rána: praskliny nad červem, stín meteoru, úder golema do země. Červená plocha se plní
    /// a kdo z ní do té doby odejde, tomu se nic nestane. Je vidět i ve tmě.
    /// </summary>
    public class DangerZone : MonoBehaviour
    {
        public static readonly List<DangerZone> All = new List<DangerZone>();
        private static readonly Color Warn = new Color(1f, 0.25f, 0.15f);
        /// <summary>Jak dlouho po ráně ještě zableskne (s).</summary>
        private const float Flash = 0.15f;

        private EnemyController owner;
        private PlayerController player;
        private Vector2 dir;
        private float radius, length, total, left, damage;
        private Action<bool> onBlast;
        private SpriteRenderer edge, fill;
        private string source;
        private bool detached;
        private string attack;

        public Vector2 Center => transform.position;
        /// <summary>Pruh (výpad přes arénu) místo kruhu.</summary>
        public bool IsLine => length > 0;
        public Vector2 Direction => dir;
        public bool Armed => left > 0;

        /// <param name="delay">Za jak dlouho rána dopadne (s).</param>
        /// <param name="blast">Zavolá se při dopadu, true = trefila hráče.</param>
        public static DangerZone Circle(EnemyController owner, Vector2 at, float radius, float delay, float damage, Action<bool> blast = null, string attack = null)
        {
            var zone = Make(owner, at, Vector2.right, 0f, radius, delay, damage, blast);
            zone.attack = attack;
            return zone;
        }

        public static void ScatterBones(EnemyController owner)
        {
            var zone = Circle(owner, owner.transform.position, 1.35f, 0.65f, owner.Damage * 0.6f);
            zone.detached = true;
            zone.attack = "bone_burst";
        }

        /// <summary>Pruh od bodu daným směrem.</summary>
        public static DangerZone Line(EnemyController owner, Vector2 from, Vector2 dir, float length, float halfWidth, float delay, float damage, Action<bool> blast = null) =>
            Make(owner, from, dir.normalized, length, halfWidth, delay, damage, blast);

        private static DangerZone Make(EnemyController owner, Vector2 at, Vector2 dir, float length, float radius, float delay, float damage, Action<bool> blast)
        {
            var art = owner.Config.art;
            var go = new GameObject("DangerZone");
            go.transform.position = at;
            var z = go.AddComponent<DangerZone>();
            z.owner = owner; z.player = owner.Player; z.source = owner.Definition.Id; z.dir = dir; z.length = length; z.radius = radius;
            z.total = z.left = delay; z.damage = damage; z.onBlast = blast;
            z.edge = Part(go.transform, length > 0 ? art.pixel : art.zone, -36);
            z.fill = Part(go.transform, length > 0 ? art.pixel : art.zone, -35);
            z.Draw();
            return z;
        }

        private static SpriteRenderer Part(Transform parent, Sprite sprite, int order)
        {
            var sr = World.MakeSprite("Part", sprite, parent.position, order, parent, false).GetComponent<SpriteRenderer>();
            World.Glow(sr);
            return sr;
        }

        /// <summary>Leží bod v místě dopadu? Rezerva je pro toho, kdo chce mít jistotu.</summary>
        public bool Contains(Vector2 p, float margin = 0f)
        {
            Vector2 to = p - Center;
            if (!IsLine) return to.magnitude <= radius + margin;
            float along = Vector2.Dot(to, dir);
            return along >= -margin && along <= length + margin && Mathf.Abs(to.x * dir.y - to.y * dir.x) <= radius + margin;
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void Update()
        {
            // kdo ránu chystal, už není: nic nedopadne
            if (left > 0 && owner == null && !detached) { Destroy(gameObject); return; }
            bool armed = left > 0;
            left -= Time.deltaTime;
            if (armed && left <= 0)
            {
                bool hit = player != null && !player.IsDead && Contains(player.transform.position)
                    && player.Hurt(damage, source, IsLine ? Center : (Vector2?)null, attack: attack ?? (IsLine ? "line" : "area"));
                onBlast?.Invoke(hit);
                HurtOthers();
            }
            if (left <= -Flash) { Destroy(gameObject); return; }
            Draw();
        }

        /// <summary>Komu z nepřátel spadne rána na hlavu, toho zraní taky. Bossové si vlastní pomocníky hlídají, jen Matka skáče po všem.</summary>
        private void HurtOthers()
        {
            if (!detached && (owner == null || (owner.Definition.IsBoss && !(owner.Brain is BossAI)))) return;
            foreach (var other in EnemyController.AllCopy())
                if (other != owner && Contains(other.transform.position)) other.HurtByOther(damage);
        }

        private void Draw()
        {
            float done = Mathf.Clamp01(1f - left / total);
            Place(edge, 1f);
            Place(fill, left > 0 ? done : 1f);
            edge.color = new Color(Warn.r, Warn.g, Warn.b, 0.28f);
            fill.color = left > 0 ? new Color(Warn.r, Warn.g, Warn.b, 0.4f) : new Color(1f, 0.9f, 0.6f, 0.85f);
        }

        private void Place(SpriteRenderer part, float share)
        {
            Vector2 size = part.sprite.bounds.size;
            if (!IsLine) { part.transform.localScale = new Vector3(2f * radius * share / size.x, 2f * radius * share / size.y, 1f); return; }
            part.transform.localScale = new Vector3(length * share / size.x, 2f * radius / size.y, 1f);
            part.transform.SetPositionAndRotation(Center + dir * (length * share * 0.5f), Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg));
        }
    }
}
