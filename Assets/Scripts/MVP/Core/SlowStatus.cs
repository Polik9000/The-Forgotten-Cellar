using System;

namespace TFC.Core
{
    /// <summary>
    /// Zpomalení (pavučina): rychlost × SpeedFactor po dobu Duration s. Zpomalení se nesčítá:
    /// další zásah jen obnoví délku, násobič zůstává SpeedFactor (B3: −50 % na 2 s).
    /// </summary>
    public class SlowStatus
    {
        public float SpeedFactor { get; }
        public double Duration { get; }
        public double Remaining { get; private set; }

        public bool IsActive => Remaining > 1e-9;
        /// <summary>Násobič rychlosti hráče (1 = bez zpomalení).</summary>
        public float SpeedMultiplier => IsActive ? SpeedFactor : 1f;

        /// <summary>Násobič rychlosti útoku: pavučina zdržuje ruce míň než nohy.</summary>
        /// <param name="resist">Lehká noha (0–1): kolik zpomalení odpustí.</param>
        public float AttackMultiplier(float resist = 0f) => IsActive ? 1f - (1f - SpeedFactor) * 0.5f * (1f - resist) : 1f;

        /// <summary>Hráč se z pavučiny vysekal.</summary>
        public void Clear() => Remaining = 0;

        public SlowStatus(float speedFactor, double duration)
        {
            if (speedFactor <= 0 || speedFactor > 1 || duration <= 0) throw new ArgumentException("Neplatné zpomalení.");
            SpeedFactor = speedFactor;
            Duration = duration;
        }

        public void Apply() => Remaining = Duration;
        /// <summary>Zbytek zpomalení z uložené hry.</summary>
        public void Restore(double left) => Remaining = Math.Max(0, Math.Min(Duration, left));

        public void Tick(double dt)
        {
            if (dt < 0) throw new ArgumentOutOfRangeException(nameof(dt));
            Remaining = Math.Max(0, Remaining - dt);
        }
    }
}
