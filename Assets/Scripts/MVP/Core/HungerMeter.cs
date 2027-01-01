using System;

namespace TFC.Core
{
    /// <summary>
    /// Ukazatel hladu (B3: 100 bodů, na patře 1 ubude 1 bod za 3 s, hlouběji rychleji o násobič patra).
    /// Na nule hráč ztrácí StarvationDamage HP každých StarvationInterval s.
    /// </summary>
    public class HungerMeter
    {
        public float Max { get; }
        public float SecondsPerPoint { get; }
        public float StarvationInterval { get; }
        public float StarvationDamage { get; }

        /// <summary>Po kolika s sytosti přibude 1 HP (0 = sytost neléčí) a od jaké sytosti.</summary>
        public float RegenInterval { get; }
        public float RegenMinHunger { get; }

        private double value;
        private double starveTimer;
        private double regenTimer;

        public float Value => (float)value;
        public bool IsStarving => value <= 1e-9;

        public HungerMeter(float max, float secondsPerPoint, float starvationInterval, float starvationDamage,
                           float regenInterval = 0, float regenMinHunger = 0)
        {
            if (max <= 0 || secondsPerPoint <= 0 || starvationInterval <= 0 || starvationDamage < 0 || regenInterval < 0 || regenMinHunger < 0)
                throw new ArgumentException("Neplatné parametry hladu.");
            Max = max;
            SecondsPerPoint = secondsPerPoint;
            StarvationInterval = starvationInterval;
            StarvationDamage = starvationDamage;
            RegenInterval = regenInterval;
            RegenMinHunger = regenMinHunger;
            value = max;
        }

        /// <summary>Znovu naplní ukazatel (návrat do vesnice, nová výprava).</summary>
        public void Refill()
        {
            value = Max;
            starveTimer = 0;
            regenTimer = 0;
        }

        /// <summary>Vrátí uloženou hodnotu (odložená výprava).</summary>
        public void Restore(float saved)
        {
            Refill();
            value = Math.Max(0, Math.Min(Max, saved));
        }

        /// <summary>Doplní hlad (clamp na Max).</summary>
        public void Eat(int nutrition)
        {
            if (nutrition < 0) throw new ArgumentOutOfRangeException(nameof(nutrition));
            value = Math.Min(Max, value + nutrition);
            if (!IsStarving) starveTimer = 0;
        }

        /// <summary>
        /// Přirozené léčení: vrací HP, které za tu dobu přibyly. Čas se počítá, jen když je hráč zraněný a dost sytý;
        /// jinak stojí, takže se neztratí ani nenastřádá.
        /// </summary>
        public int Regen(double dt, bool wounded)
        {
            if (dt < 0) throw new ArgumentOutOfRangeException(nameof(dt));
            if (RegenInterval <= 0 || !wounded || IsStarving || value < RegenMinHunger) return 0;
            regenTimer += dt;
            int healed = 0;
            while (regenTimer >= RegenInterval - 1e-9) { regenTimer -= RegenInterval; healed++; }
            return healed;
        }

        /// <summary>
        /// Posune čas. <paramref name="floorMultiplier"/> je násobič rychlosti ubývání (FloorConfig).
        /// Vrací HP, které hráč za tu dobu ztratil hladověním.
        /// </summary>
        public float Tick(double dt, float floorMultiplier)
        {
            if (dt < 0) throw new ArgumentOutOfRangeException(nameof(dt));
            if (floorMultiplier <= 0) throw new ArgumentOutOfRangeException(nameof(floorMultiplier));
            float damage = 0;
            double rate = floorMultiplier / SecondsPerPoint; // bodů za sekundu
            while (dt > 1e-12)
            {
                if (!IsStarving)
                {
                    double toZero = value / rate;
                    double step = Math.Min(dt, toZero);
                    value -= step * rate;
                    dt -= step;
                    if (value <= 1e-9) { value = 0; starveTimer = 0; }
                }
                else
                {
                    double step = Math.Min(dt, StarvationInterval - starveTimer);
                    starveTimer += step;
                    dt -= step;
                    if (starveTimer >= StarvationInterval - 1e-9)
                    {
                        damage += StarvationDamage;
                        starveTimer = 0;
                    }
                }
            }
            return damage;
        }
    }
}
