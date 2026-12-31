using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Pasti (A5): hroty jezdí ze země ven a zpátky, šipky střílí ze zdi, propadlo shodí hráče o patro níž.</summary>
    public enum TrapKind { Spikes, Darts, Pit, Bell, FallingRocks }

    public enum SpikePhase { Down, Warning, Up }

    /// <summary>Rytmus hrotů: dole, varování, nahoře, a znovu.</summary>
    public sealed class SpikeCycle
    {
        private readonly float down, warning, up;
        private float t;

        public SpikeCycle(float down, float warning, float up, float offset)
        {
            if (down <= 0 || warning <= 0 || up <= 0) throw new ArgumentOutOfRangeException(nameof(down));
            this.down = down; this.warning = warning; this.up = up;
            t = offset % (down + warning + up);
        }

        public SpikePhase Phase => t < down ? SpikePhase.Down : t < down + warning ? SpikePhase.Warning : SpikePhase.Up;
        public void Tick(float dt) => t = (t + dt) % (down + warning + up);
    }

    /// <summary>Past, která se spustí, když na ní hráč chvíli zůstane (propadlo, šipky). Kdo přejde rychle, nic se mu nestane.</summary>
    public sealed class TrapFuse
    {
        private readonly float delay, cooldown;
        private float held, rest;

        public TrapFuse(float delay, float cooldown = 0f) { this.delay = delay; this.cooldown = cooldown; }

        /// <summary>Jak blízko je past ke spuštění (0–1).</summary>
        public float Progress => delay <= 0 ? 0f : Math.Min(1f, held / delay);

        /// <summary>Vrací true ve chvíli, kdy past sklapne.</summary>
        public bool Tick(float dt, bool stepped)
        {
            rest -= dt;
            if (rest > 0) { held = 0; return false; }
            held = stepped ? held + dt : Math.Max(0f, held - dt);
            if (held < delay) return false;
            held = 0;
            rest = cooldown;
            return true;
        }
    }

    public readonly struct TrapSpot
    {
        public TrapKind Kind { get; }
        public float X { get; }
        public float Y { get; }
        public TrapSpot(TrapKind kind, float x, float y) { Kind = kind; X = x; Y = y; }
    }

    /// <summary>Kam na patře dát pasti: jen na volná místa, která jde obejít, a dost daleko od sebe.</summary>
    public static class TrapPlanner
    {
        public static List<TrapSpot> Plan(IReadOnlyList<(float x, float y)> free, IReadOnlyList<TrapKind> kinds, int count, float spacing, Random rng)
        {
            var left = new List<(float x, float y)>(free);
            var res = new List<TrapSpot>();
            while (res.Count < count && left.Count > 0 && kinds.Count > 0)
            {
                int i = rng.Next(left.Count);
                var at = left[i];
                left.RemoveAt(i);
                if (res.Exists(s => (s.X - at.x) * (s.X - at.x) + (s.Y - at.y) * (s.Y - at.y) < spacing * spacing)) continue;
                res.Add(new TrapSpot(kinds[res.Count % kinds.Count], at.x, at.y));
            }
            return res;
        }
    }
}
