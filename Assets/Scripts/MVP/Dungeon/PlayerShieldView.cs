using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Štít, který hráč při bloku drží před sebou ve směru, kam míří. Zastavená rána ho odrazí zpátky a je na něm vidět, kolik ještě
    /// vydrží; když praskne, rozletí se.
    /// </summary>
    public class PlayerShieldView : MonoBehaviour
    {
        private const float Ahead = 0.34f, HandHeight = 0.4f, KnockTime = 0.18f;

        private PlayerController player;
        private SpriteRenderer sr;
        private float knock;

        public static PlayerShieldView Create(PlayerController player)
        {
            var go = World.MakeSprite("PlayerShield", null, player.transform.position, 0, player.transform);
            var v = go.AddComponent<PlayerShieldView>();
            v.player = player;
            v.sr = go.GetComponent<SpriteRenderer>();
            GameEvents.ShieldStruck += v.OnStruck;
            return v;
        }

        private void OnDestroy() => GameEvents.ShieldStruck -= OnStruck;

        private Sprite Look
        {
            get
            {
                var looks = player.Art.playerShield;
                float left = player.Abilities.ShieldShare;
                return looks[Mathf.Clamp(Mathf.CeilToInt((1f - left) * looks.Length - 0.01f), 0, looks.Length - 1)];
            }
        }

        private void OnStruck(bool broke)
        {
            knock = KnockTime;
            if (!broke) return;
            var looks = player.Art.playerShield;
            for (int i = -1; i <= 1; i++)
            {
                var bit = World.MakeSprite("ShieldBit", looks[looks.Length - 1], transform.position + new Vector3(i * 0.25f, i == 0 ? 0.2f : 0f, 0f), 2100);
                bit.transform.localScale *= 0.45f;
                bit.transform.rotation = Quaternion.Euler(0, 0, i * 50f);
                bit.AddComponent<TimedVisual>().life = 0.5f;
            }
        }

        private void LateUpdate()
        {
            knock -= Time.deltaTime;
            bool up = player.Abilities.Blocking && !player.IsDead;
            sr.enabled = up;
            if (!up) return;
            sr.sprite = Look;
            var dir = player.AimDir;
            float ahead = Ahead - (knock > 0f ? 0.1f * knock / KnockTime : 0f);
            // Bod na těle následuje i houpání při chůzi a posun při úderu.
            Vector3 body = player.Renderer.transform.position;
            float side = player.Facing.x < -0.1f ? -1f : 1f;
            transform.position = body + new Vector3(side * 0.15f + dir.x * ahead, HandHeight + dir.y * 0.16f, 0f);
            sr.sortingOrder = player.Renderer.sortingOrder + 2;
            transform.localScale = new Vector3(World.SpriteScale * (1f - 0.35f * Mathf.Abs(dir.x)), World.SpriteScale, 1f);
            sr.color = knock > 0f ? new Color(1f, 0.95f, 0.6f) : Color.white;
        }
    }
}
