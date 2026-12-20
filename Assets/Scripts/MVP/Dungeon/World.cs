using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TFC.Game
{
    /// <summary>Pomocné funkce světa: 1 dlaždice = 1 jednotka, sprity 15 px (PPU 100) se škálují na 1 jednotku.</summary>
    public static class World
    {
        public const float SpriteScale = 100f / 15f;
        public const int RoomW = 20;
        public const int RoomH = 11;

        public static GameObject MakeSprite(string name, Sprite sprite, Vector3 pos, int order, Transform parent = null, bool scaled = true)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            if (scaled) go.transform.localScale = Vector3.one * SpriteScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return go;
        }

        public static Camera EnsureCamera(float orthoSize)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0, 0, -10);
            return cam;
        }

        /// <summary>2D renderer kreslí sprity bez globálního světla černě, proto jedno bílé globální světlo.</summary>
        public static void EnsureGlobalLight()
        {
            foreach (var l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
                if (l.lightType == Light2D.LightType.Global) return;
            var go = new GameObject("Global Light 2D");
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
        }

        public static Vector2 RoomOrigin(TFC.Core.GridPos p) => new Vector2(p.X * RoomW, p.Y * RoomH);
        public static Vector2 RoomCenter(TFC.Core.GridPos p) => RoomOrigin(p) + new Vector2(RoomW / 2f, RoomH / 2f);
    }

    /// <summary>Řadí sprite podle Y (nižší = víc vpředu).</summary>
    public class YSort : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer target;
        private void Awake() { if (target == null) target = GetComponent<SpriteRenderer>(); }
        private void LateUpdate() { target.sortingOrder = 1000 - Mathf.RoundToInt(transform.position.y * 10f); }
    }

    /// <summary>Krátce žijící vizuální efekt (zásek, jazyk, …).</summary>
    public class TimedVisual : MonoBehaviour
    {
        public float life = 0.15f;
        private float t;
        private SpriteRenderer sr;
        private void Awake() { sr = GetComponent<SpriteRenderer>(); }
        private void Update()
        {
            t += Time.deltaTime;
            if (sr != null) { var c = sr.color; c.a = Mathf.Clamp01(1f - t / life); sr.color = c; }
            if (t >= life) Destroy(gameObject);
        }
    }
}
