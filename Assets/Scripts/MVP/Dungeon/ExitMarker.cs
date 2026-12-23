using System;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Šipka nad schody: dlaždice schodů je tmavá jako podlaha kolem a snadno se přehlédne. Dolů (hlouběji) je oranžová,
    /// nahoru (domů) zelená. Ukazuje se, jen když jdou schody použít. S <c>guide</c> (východ z arény po smrti bosse, urna Kostěného
    /// rytíře) zůstane na kraji obrazovky a ukazuje směr, dokud cíl není vidět.
    /// </summary>
    public class ExitMarker : MonoBehaviour
    {
        /// <summary>Stejné barvy ukazuje tutoriál.</summary>
        public static readonly Color DownColor = new Color(1f, 0.55f, 0.2f), UpColor = new Color(0.55f, 0.9f, 0.45f);
        /// <summary>Nad postavami (nejvýš kolem 1000) i střelami.</summary>
        private const int SortingOrder = 1900;
        private const float BobHeight = 0.1f, BobSpeed = 4f;
        /// <summary>Kam až smí šipka ke kraji obrazovky (dlaždice): svisle víc kvůli HUD nahoře a hotbaru dole.</summary>
        private const float MarginX = 1.2f, MarginY = 2.4f;

        private Transform target;
        private Func<bool> visible;
        private Camera cam;
        private SpriteRenderer sr;
        private bool up, guide;
        private float lift;

        /// <param name="lift">Jak vysoko nad středem cíle se šipka vznáší (dlaždice).</param>
        public static ExitMarker Create(GameConfig config, Camera cam, Interactable target, bool up, bool guide = false, float lift = 1f) =>
            Create(config, cam, target.transform, () => target.enabledForUse, up ? UpColor : DownColor, up, guide, lift);

        /// <summary>Šipka nad libovolnou věcí, vidět je jen, když to <paramref name="visible"/> dovolí.</summary>
        public static ExitMarker Create(GameConfig config, Camera cam, Transform target, Func<bool> visible, Color color, bool up, bool guide, float lift)
        {
            var go = World.MakeSprite("ExitMarker", config.art.exitArrow, target.position, SortingOrder);
            var m = go.AddComponent<ExitMarker>();
            m.target = target; m.visible = visible; m.cam = cam; m.up = up; m.guide = guide; m.lift = lift;
            m.sr = go.GetComponent<SpriteRenderer>();
            m.sr.color = color;
            World.Glow(m.sr);
            m.sr.enabled = false;
            return m;
        }

        private void LateUpdate()
        {
            sr.enabled = target != null && visible();
            if (!sr.enabled) return;
            Vector2 goal = target.position;
            Vector2 at = goal + Vector2.up * (lift + Mathf.Sin(Time.time * BobSpeed) * BobHeight);
            float angle = up ? 180f : 0f; // sprite míří dolů
            if (guide)
            {
                Vector2 c = cam.transform.position;
                float h = cam.orthographicSize - MarginY, w = cam.orthographicSize * cam.aspect - MarginX;
                var inside = new Vector2(Mathf.Clamp(at.x, c.x - w, c.x + w), Mathf.Clamp(at.y, c.y - h, c.y + h));
                if ((inside - at).sqrMagnitude > 0.01f)
                {
                    at = inside;
                    var dir = goal - at;
                    angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + 90f;
                }
            }
            transform.SetPositionAndRotation(at, Quaternion.Euler(0, 0, angle));
        }
    }
}
