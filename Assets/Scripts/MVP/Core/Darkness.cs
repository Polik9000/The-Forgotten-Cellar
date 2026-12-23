using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Kruh světla (pochodeň, lucerna, kouzlo, záře kolem hráče).</summary>
    public readonly struct LightSpot
    {
        public float X { get; }
        public float Y { get; }
        public float Radius { get; }
        public LightSpot(float x, float y, float radius) { X = x; Y = y; Radius = radius; }
        public bool Covers(float x, float y) => (x - X) * (x - X) + (y - Y) * (y - Y) <= Radius * Radius;
    }

    /// <summary>Tma v The Shadow Chapel (A6): co je a není na světle. Stejný seznam světel čte i vykreslování.</summary>
    public static class Darkness
    {
        public static bool IsLit(IEnumerable<LightSpot> lights, float x, float y)
        {
            foreach (var l in lights) if (l.Covers(x, y)) return true;
            return false;
        }
    }
}
