using System;

namespace TFC.Core
{
    public enum BossAttackPhase { Ready, Windup, Cooldown }

    /// <summary>
    /// Útok bosse s nápřahem: Ready -> Windup (hráč na dosah) -> úder přesně po Windup s -> Cooldown (attackSpeed s) -> Ready.
    /// Úder přijde vždy, i když hráč mezitím uhnul; jestli zasáhne, rozhodne volající (dosah v okamžiku úderu).
    /// </summary>
    public class BossAttack
    {
        private const float Eps = 1e-5f;
        private float remaining;

        public float Windup { get; }
        public float Cooldown { get; }
        public BossAttackPhase Phase { get; private set; }
        public int Strikes { get; private set; }

        /// <summary>Průběh nápřahu 0..1 (mimo nápřah 0), pro zbarvení spritu.</summary>
        public float WindupProgress => Phase == BossAttackPhase.Windup ? 1f - Math.Max(0f, remaining) / Windup : 0f;

        /// <param name="initialCooldown">Prodleva před prvním útokem (s).</param>
        public BossAttack(float windup, float cooldown, float initialCooldown = 0f)
        {
            if (windup <= 0 || cooldown < 0 || initialCooldown < 0) throw new ArgumentException("Neplatné parametry útoku.");
            Windup = windup;
            Cooldown = cooldown;
            if (initialCooldown > 0) { Phase = BossAttackPhase.Cooldown; remaining = initialCooldown; }
        }

        /// <summary>Hráč nápřah přerušil: úder nepřijde a začíná celá pauza. Vrací false, když se zrovna nenapřahoval.</summary>
        public bool Cancel()
        {
            if (Phase != BossAttackPhase.Windup) return false;
            Phase = BossAttackPhase.Cooldown;
            remaining = Cooldown;
            return true;
        }

        /// <summary>Posune čas. Vrací true právě v okamžiku úderu.</summary>
        public bool Tick(float dt, bool playerInRange)
        {
            switch (Phase)
            {
                case BossAttackPhase.Ready:
                    if (playerInRange) { Phase = BossAttackPhase.Windup; remaining = Windup; }
                    return false;
                case BossAttackPhase.Windup:
                    remaining -= dt;
                    if (remaining > Eps) return false;
                    Phase = BossAttackPhase.Cooldown;
                    remaining = Cooldown;
                    Strikes++;
                    return true;
                default:
                    remaining -= dt;
                    if (remaining <= Eps) Phase = BossAttackPhase.Ready;
                    return false;
            }
        }
    }
}
