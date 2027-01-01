using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TFC.Game
{
    /// <summary>Pomocné funkce světa: 1 dlaždice = 1 jednotka, sprity 15 px (PPU 100) se škálují na 1 jednotku.</summary>
    public static class World
    {
        public const float SpriteScale = 100f / 15f;
        /// <summary>Místnost vč. okrajového pásu (jako v Tobiasově tilemapě): lichý rozměr, aby dveře byly uprostřed.</summary>
        public const int RoomW = 11;
        public const int RoomH = 9;
        /// <summary>Délka jednodlaždicové chodby mezi dvěma sousedními místnostmi.</summary>
        public const int CorridorLen = 4;
        public const int PitchX = RoomW + CorridorLen;
        public const int PitchY = RoomH + CorridorLen;
        public const int DoorX = RoomW / 2;
        public const int DoorY = RoomH / 2;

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

        /// <summary>Materiál, který nepotřebuje světlo (varování a kouzla musí být vidět i ve tmě). Nastaví ho kobka z GameArt.</summary>
        public static Material Unlit { get; set; }
        public static void Glow(SpriteRenderer sr) { if (Unlit != null) sr.sharedMaterial = Unlit; }

        /// <summary>2D renderer kreslí sprity bez globálního světla černě, proto jedno bílé globální světlo.</summary>
        public static void EnsureGlobalLight() => GlobalLight();

        /// <summary>Jas všude, kam nesvítí jiné světlo (1 = plný). Vrací předchozí hodnotu.</summary>
        public static float SetAmbient(float intensity)
        {
            var light = GlobalLight();
            float before = light.intensity;
            light.intensity = intensity;
            return before;
        }

        private static Light2D GlobalLight()
        {
            foreach (var l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
                if (l.lightType == Light2D.LightType.Global) return l;
            var go = new GameObject("Global Light 2D");
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
            return light;
        }

        public static Vector2 RoomOrigin(TFC.Core.GridPos p) => new Vector2(p.X * PitchX, p.Y * PitchY);
        public static Vector2 RoomCenter(TFC.Core.GridPos p) => RoomOrigin(p) + new Vector2(RoomW / 2f, RoomH / 2f);

        /// <summary>Pole mřížky místností, do kterého bod patří (místnost + chodba za jejím východem/severem).</summary>
        public static TFC.Core.GridPos GridOf(Vector2 pos) => new TFC.Core.GridPos(Mathf.FloorToInt(pos.x / PitchX), Mathf.FloorToInt(pos.y / PitchY));

        /// <summary>Je bod uvnitř obdélníku místnosti (ne v chodbě)?</summary>
        public static bool InsideRoom(Vector2 pos, TFC.Core.GridPos p)
        {
            var o = RoomOrigin(p);
            return pos.x >= o.x && pos.x < o.x + RoomW && pos.y >= o.y && pos.y < o.y + RoomH;
        }

        public static Vector2 DirVector(TFC.Core.Doors dir)
        {
            switch (dir)
            {
                case TFC.Core.Doors.North: return Vector2.up;
                case TFC.Core.Doors.South: return Vector2.down;
                case TFC.Core.Doors.East: return Vector2.right;
                default: return Vector2.left;
            }
        }

        /// <summary>Střed dlaždice dveří v okraji místnosti.</summary>
        public static Vector2 DoorCell(TFC.Core.GridPos p, TFC.Core.Doors dir)
        {
            var o = RoomOrigin(p);
            switch (dir)
            {
                case TFC.Core.Doors.North: return o + new Vector2(DoorX + 0.5f, RoomH - 0.5f);
                case TFC.Core.Doors.South: return o + new Vector2(DoorX + 0.5f, 0.5f);
                case TFC.Core.Doors.East: return o + new Vector2(RoomW - 0.5f, DoorY + 0.5f);
                default: return o + new Vector2(0.5f, DoorY + 0.5f);
            }
        }
    }

    /// <summary>Krátce žijící vizuální efekt (zásek, jazyk, …).</summary>
    public class TimedVisual : MonoBehaviour
    {
        public float life = 0.15f;
        public Vector2 drift;
        public float gravity;
        private float t;
        private SpriteRenderer sr;
        private void Awake() { sr = GetComponent<SpriteRenderer>(); }
        private void Update()
        {
            t += Time.deltaTime;
            drift.y -= gravity * Time.deltaTime;
            transform.position += (Vector3)(drift * Time.deltaTime);
            if (sr != null) { var c = sr.color; c.a = Mathf.Clamp01(1f - t / life); sr.color = c; }
            if (t >= life) Destroy(gameObject);
        }
    }
}
