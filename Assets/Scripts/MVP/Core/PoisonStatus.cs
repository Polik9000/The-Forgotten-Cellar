using System;

namespace TFC.Core
{
    /// <summary>
    /// Jed: DamagePerTick každých TickInterval s po dobu Duration s (B3: 1 HP/s po 5 s = 5 HP).
    /// Nový jed během běžícího jen obnoví délku, nesčítá se a nerestartuje fázi ticků.
    /// </summary>
    public class PoisonStatus
    {
        private const double Eps = 1e-9;

        public double Duration { get; }
        public double TickInterval { get; }
        public float DamagePerTick { get; }

        private double remaining;
        private double toNextTick;

        public bool IsActive => remaining > Eps;
        public double Remaining => remaining;

        public PoisonStatus(double duration, float damagePerTick, double tickInterval = 1.0)
        {
            if (duration <= 0 || tickInterval <= 0 || damagePerTick < 0) throw new ArgumentException("Neplatné parametry jedu.");
            Duration = duration;
            DamagePerTick = damagePerTick;
            TickInterval = tickInterval;
        }

        /// <summary>Otráví (nebo obnoví délku běžícího jedu).</summary>
        public void Apply()
        {
            if (!IsActive) toNextTick = TickInterval;
            remaining = Duration;
        }

        /// <summary>Zbytek jedu z uložené hry.</summary>
        public void Restore(double left)
        {
            remaining = Math.Max(0, Math.Min(Duration, left));
            toNextTick = TickInterval;
        }

        /// <summary>Posune čas a vrátí poškození, které jed za tu dobu způsobil.</summary>
        public float Tick(double dt)
        {
            if (dt < 0) throw new ArgumentOutOfRangeException(nameof(dt));
            float damage = 0;
            while (dt > Eps && IsActive)
            {
                double step = Math.Min(dt, Math.Min(remaining, toNextTick));
                dt -= step;
                remaining -= step;
                toNextTick -= step;
                if (toNextTick <= Eps)
                {
                    damage += DamagePerTick;
                    toNextTick = TickInterval;
                }
            }
            if (remaining <= Eps) remaining = 0;
            return damage;
        }
    }
}
