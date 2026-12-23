using System;

namespace TFC.Core
{
    /// <summary>
    /// Průběh boje s pánem zla (A6): při daných podílech životů vyvolá pomocníka, dokud ten žije, je nezranitelný a léčí se.
    /// Po posledním pomocníkovi přijde závěrečná fáze.
    /// </summary>
    public sealed class ThroneFight
    {
        private readonly float[] summonAt;
        private readonly float healPerSecond, healLimit;
        private float healed;

        /// <summary>Kolik pomocníků už vyvolal.</summary>
        public int Summoned { get; private set; }
        /// <summary>Pomocník žije: pána zla nic nezraní.</summary>
        public bool Shielded { get; private set; }
        /// <summary>Všichni pomocníci padli: aréna se rozlomí.</summary>
        public bool IsLastPhase => Summoned == summonAt.Length && !Shielded;
        /// <summary>Pod tenhle podíl životů ho teď nic nedostane (další pomocník), v závěru 0.</summary>
        public float Limit => Summoned < summonAt.Length ? summonAt[Summoned] : 0f;

        /// <param name="healLimit">Kolik si přes jednoho pomocníka nejvýš doléčí (podíl plných životů).</param>
        public ThroneFight(float[] summonAt, float healPerSecond, float healLimit)
        {
            for (int i = 0; i < summonAt.Length; i++)
                if (summonAt[i] <= 0 || summonAt[i] >= 1 || (i > 0 && summonAt[i] >= summonAt[i - 1])) throw new ArgumentException("Prahy musí klesat mezi 1 a 0.");
            this.summonAt = summonAt;
            this.healPerSecond = healPerSecond; this.healLimit = healLimit;
        }

        /// <summary>Je čas na dalšího pomocníka? Když ano, vrátí jeho pořadí a od té chvíle je pán zla krytý; jinak -1.</summary>
        public int TrySummon(float hpShare)
        {
            if (Shielded || Summoned >= summonAt.Length || hpShare > summonAt[Summoned] + 1e-4f) return -1;
            Shielded = true;
            healed = 0f;
            return Summoned++;
        }

        public void HelperDied() => Shielded = false;

        /// <summary>Kolik z rány projde: nikdy nepřeskočí dalšího pomocníka.</summary>
        public float Taken(float damage, float hp, float maxHp) => Shielded ? 0f : Math.Max(0f, Math.Min(damage, Limit > 0 ? hp - Limit * maxHp : damage));

        /// <summary>Kolik se teď doléčí (podíl plných životů).</summary>
        public float Heal(float dt)
        {
            if (!Shielded) return 0f;
            float h = Math.Min(healPerSecond * dt, healLimit - healed);
            healed += h;
            return h;
        }
    }
}
