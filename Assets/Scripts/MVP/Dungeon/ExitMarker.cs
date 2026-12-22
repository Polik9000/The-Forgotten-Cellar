using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Šipka nad schody: dlaždice schodů je tmavá jako podlaha kolem a snadno se přehlédne. Dolů (hlouběji) je oranžová,
    /// nahoru (domů) zelená. Ukazuje se, jen když jdou schody použít. S <c>guide</c> (cesta nahoru po smrti bosse) zůstane
    /// na kraji obrazovky a ukazuje směr, dokud schody nejsou vidět.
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

        private Interactable target;
        private Camera cam;
        private SpriteRenderer sr;
        private bool up, guide;
        private float lift;

        /// <param name="lift">Jak vysoko nad středem cíle se šipka vznáší (dlaždice).</param>
        public static ExitMarker Create(GameConfig config, Camera cam, Interactable target, bool up, bool guide = false, float lift = 1f)
        {
            var go = World.MakeSprite("ExitMarker", config.art.exitArrow, target.transform.position, SortingOrder);
            var m = go.AddComponent<ExitMarker>();
            m.target = target; m.cam = cam; m.up = up; m.guide = guide; m.lift = lift;
            m.sr = go.GetComponent<SpriteRenderer>();
            m.sr.color = up ? UpColor : DownColor;
            m.sr.enabled = false;
            return m;
        }

        private void LateUpdate()
        {
            sr.enabled = target != null && target.enabledForUse;
            if (!sr.enabled) return;
            Vector2 goal = target.transform.position;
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
