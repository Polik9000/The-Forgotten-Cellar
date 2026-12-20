using System;

namespace TFC.Core
{
    public enum BatPhase { Flying, Paused }

    /// <summary>Čísla letu netopýra (z EnemyDefinition). Časy v sekundách.</summary>
    public readonly struct BatFlightParams
    {
        public float FlightMin { get; }
        public float FlightMax { get; }
        public float PauseMin { get; }
        public float PauseMax { get; }
        /// <summary>Jak často za letu změní směr cik-cak.</summary>
        public float ZigZagInterval { get; }

        public BatFlightParams(float flightMin, float flightMax, float pauseMin, float pauseMax, float zigZagInterval)
        {
            if (flightMin <= 0 || flightMax < flightMin) throw new ArgumentException("Neplatná délka letu.");
            if (pauseMin <= 0 || pauseMax < pauseMin) throw new ArgumentException("Neplatná délka pauzy.");
            if (zigZagInterval <= 0) throw new ArgumentException("Neplatný interval cik-caku.");
            FlightMin = flightMin; FlightMax = flightMax;
            PauseMin = pauseMin; PauseMax = pauseMax;
            ZigZagInterval = zigZagInterval;
        }
    }

    /// <summary>
    /// Časovač netopýra: střídá let (FlightMin–FlightMax s) a pauzu (PauseMin–PauseMax s).
    /// Za letu střídá znaménko cik-caku. Nezávisí na Unity, takže je testovatelný.
    /// </summary>
    public class BatFlight
    {
        private readonly BatFlightParams p;
        private readonly Random rng;
        private float remaining;
        private float zigRemaining;

        public BatPhase Phase { get; private set; } = BatPhase.Flying;
        /// <summary>+1 / −1: na jakou stranu od hlavního směru se zrovna letí.</summary>
        public int ZigZagSign { get; private set; } = 1;
        /// <summary>Délka právě běžící fáze (po jejím výběru).</summary>
        public float CurrentPhaseDuration { get; private set; }

        /// <summary>Vyvolá se při každém přechodu fáze: (nová fáze, délka fáze, kterou právě skončila).</summary>
        public event Action<BatPhase, float> PhaseChanged;

        public BatFlight(BatFlightParams p, Random rng)
        {
            this.p = p;
            this.rng = rng;
            StartPhase(BatPhase.Flying);
        }

        private float Next(float min, float max) => min + (float)rng.NextDouble() * (max - min);

        private void StartPhase(BatPhase phase)
        {
            Phase = phase;
            CurrentPhaseDuration = phase == BatPhase.Flying ? Next(p.FlightMin, p.FlightMax) : Next(p.PauseMin, p.PauseMax);
            remaining = CurrentPhaseDuration;
            zigRemaining = p.ZigZagInterval;
        }

        public void Tick(float dt)
        {
            if (dt < 0) throw new ArgumentOutOfRangeException(nameof(dt));
            while (dt > 0)
            {
                float step = Math.Min(dt, remaining);
                if (Phase == BatPhase.Flying)
                {
                    float zs = step;
                    while (zs > 0)
                    {
                        float z = Math.Min(zs, zigRemaining);
                        zigRemaining -= z;
                        zs -= z;
                        if (zigRemaining <= 1e-6f)
                        {
                            ZigZagSign = -ZigZagSign;
                            zigRemaining = p.ZigZagInterval;
                        }
                    }
                }
                remaining -= step;
                dt -= step;
                if (remaining <= 1e-6f)
                {
                    float finished = CurrentPhaseDuration;
                    StartPhase(Phase == BatPhase.Flying ? BatPhase.Paused : BatPhase.Flying);
                    PhaseChanged?.Invoke(Phase, finished);
                }
            }
        }
    }
}
