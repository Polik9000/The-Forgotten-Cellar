using System.Collections.Generic;
using System.Linq;
using TFC.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TFC.Game
{
    /// <summary>Světla na patře. Pravidla (stín je na světle zranitelný) i vykreslování vychází ze stejného seznamu.</summary>
    public static class Lights
    {
        /// <summary>Na patře je tma. Jinde je všechno vidět a stín nemá kam zmizet.</summary>
        public static bool Dark { get; set; }

        public static bool IsLit(Vector2 p) => !Dark || Darkness.IsLit(LightSource.All.Select(l => l.Spot), p.x, p.y);
        /// <summary>Silné světlo: pochodeň, lucerna nebo kouzlo, ne jen slabá záře kolem hráče.</summary>
        public static bool IsBright(Vector2 p) => !Dark || Darkness.IsLit(LightSource.All.Where(l => l.Strong).Select(l => l.Spot), p.x, p.y);
    }

    /// <summary>Jeden zdroj světla: kruh pro pravidla a k němu Light2D.</summary>
    public class LightSource : MonoBehaviour
    {
        public static readonly List<LightSource> All = new List<LightSource>();
        /// <summary>Záře se ztrácí postupně, proto je kreslená o kus větší než kruh, který platí.</summary>
        private const float GlowOuter = 1.35f, GlowInner = 0.45f;

        private float radius;
        private Light2D glow;

        public bool Strong { get; set; }
        public LightSpot Spot => new LightSpot(transform.position.x, transform.position.y, radius);
        public float Radius
        {
            get => radius;
            set
            {
                if (radius == value) return;
                radius = value;
                glow.pointLightOuterRadius = value * GlowOuter;
                glow.pointLightInnerRadius = value * GlowInner;
            }
        }

        public static LightSource Create(Transform parent, float radius, Color color, bool strong)
        {
            var go = new GameObject("Light");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<LightSource>();
            l.glow = go.AddComponent<Light2D>();
            l.glow.lightType = Light2D.LightType.Point;
            l.glow.color = color;
            l.glow.falloffIntensity = 0.6f;
            l.Strong = strong;
            l.Radius = radius;
            return l;
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);
    }

    /// <summary>Pochodeň v kapli. Některé hoří, ostatní si hráč zapálí.</summary>
    public static class Torch
    {
        private static readonly Color Fire = new Color(1f, 0.72f, 0.42f);

        public static void Create(GameConfig config, Vector2 at, float radius, bool burning)
        {
            var go = World.MakeSprite("Torch", config.art.torchOut, at, 0);
            go.AddComponent<YSort>();
            void Light()
            {
                var sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = config.art.torchLit;
                World.Glow(sr);
                LightSource.Create(go.transform, radius, Fire, true);
            }
            if (burning) { Light(); return; }
            var it = go.AddComponent<Interactable>();
            it.radius = 1.3f;
            it.prompt = () => Loc.T("F: Light the torch");
            it.onUse = () => { it.enabledForUse = false; Light(); };
        }
    }
}
