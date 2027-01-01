using System;

namespace TFC.Core
{
    /// <summary>
    /// Výdrž štítu při bloku. Každá zastavená rána ho nalomí, po posledním dílku praskne a nekryje, dokud se celý nespraví.
    /// Spravuje se, jen když ho hráč nedrží. Štít toho, kdo se naučil blokovat pořádně, se nerozbije nikdy.
    /// </summary>
    public class ShieldStamina
    {
        private const float Eps = 1e-4f;

        /// <summary>Kolik běžných ran vydrží a za jak dlouho se prasklý spraví (s).</summary>
        public float Max { get; }
        public float RechargeTime { get; }
        public float Left { get; private set; }
        public bool Broken { get; private set; }
        /// <summary>Kolik zbývá, 0–1.</summary>
        public float Share => Left / Max;

        public ShieldStamina(float max, float rechargeTime)
        {
            if (max <= 0 || rechargeTime <= 0) throw new ArgumentException("Neplatná výdrž štítu.");
            Max = Left = max;
            RechargeTime = rechargeTime;
        }

        /// <summary>Štít zastavil ránu (1 = běžná). Vrací true, když tím praskl.</summary>
        public bool Take(float blows)
        {
            if (Broken || blows <= 0) return false;
            Left = Math.Max(0f, Left - blows);
            if (Left > Eps) return false;
            Left = 0f;
            return Broken = true;
        }

        /// <param name="held">Hráč blok drží (nebo ho má zapnutý): štít se nespravuje.</param>
        public void Tick(float dt, bool held)
        {
            if (held) return;
            Left = Math.Min(Max, Left + Max * dt / RechargeTime);
            if (Left >= Max - Eps) { Left = Max; Broken = false; }
        }
    }
}
