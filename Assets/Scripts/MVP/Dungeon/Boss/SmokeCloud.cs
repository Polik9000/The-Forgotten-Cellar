using UnityEngine;

namespace TFC.Game
{
    /// <summary>Kouř šéfa cechu: není přes něj vidět a kdo v něm stojí, jde pomaleji.</summary>
    public class SmokeCloud : MonoBehaviour
    {
        private const int Order = 3000;
        private const float FadeTime = 0.8f;
        private EnemyController owner;
        private float radius, left;
        private SpriteRenderer sr;

        public static void Create(EnemyController owner, Vector2 at, float radius, float seconds)
        {
            var sprite = owner.Config.art.smoke;
            var go = World.MakeSprite("Smoke", sprite, at, Order, null, false);
            go.transform.localScale = Vector3.one * (2f * radius / sprite.bounds.size.x);
            var s = go.AddComponent<SmokeCloud>();
            s.owner = owner; s.radius = radius; s.left = seconds; s.sr = go.GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            left -= Time.deltaTime;
            if (left <= 0 || owner == null) { Destroy(gameObject); return; }
            sr.color = new Color(1f, 1f, 1f, 0.9f * Mathf.Clamp01(left / FadeTime));
            transform.Rotate(0, 0, 12f * Time.deltaTime);
            var p = owner.Player;
            if (p != null && !p.IsDead && Vector2.Distance(p.transform.position, transform.position) < radius * 0.8f) GameSession.Slow.Apply();
        }
    }
}
