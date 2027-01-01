using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Síla run podle stupně (z RuneConfig). V poli je hodnota pro stupeň 1, 2 a 3.</summary>
    public sealed class RuneRules
    {
        private readonly Dictionary<RuneKind, float[]> strength = new Dictionary<RuneKind, float[]>();

        /// <summary>Jak dlouho cíl hoří, je otrávený nebo zpomalený (s).</summary>
        public float FireSeconds { get; }
        public float PoisonSeconds { get; }
        public float IceSeconds { get; }
        /// <summary>Víc runami Ledu nejde nepřítele zpomalit, jinak by se zastavil úplně.</summary>
        public float IceMaxSlow { get; }

        public RuneRules(float[] fireDamagePerSecond, float fireSeconds, float[] poisonDamagePerSecond, float poisonSeconds, float[] iceSlow, float iceSeconds,
            float iceMaxSlow, float[] bloodHealPerHit, float[] stoneDefense, float[] windSpeed)
        {
            strength[RuneKind.Fire] = fireDamagePerSecond;
            strength[RuneKind.Poison] = poisonDamagePerSecond;
            strength[RuneKind.Ice] = iceSlow;
            strength[RuneKind.Blood] = bloodHealPerHit;
            strength[RuneKind.Stone] = stoneDefense;
            strength[RuneKind.Wind] = windSpeed;
            foreach (var kv in strength)
                if (kv.Value == null || kv.Value.Length != Rune.MaxTier) throw new ArgumentException("Runa " + kv.Key + " potřebuje sílu pro " + Rune.MaxTier + " stupně.");
            FireSeconds = fireSeconds; PoisonSeconds = poisonSeconds; IceSeconds = iceSeconds; IceMaxSlow = iceMaxSlow;
        }

        public float Strength(Rune rune) => strength[rune.Kind][rune.Tier - 1];
    }

    /// <summary>Součet účinků run, které hráč právě používá (zbraň v ruce a nasazené brnění).</summary>
    public readonly struct RuneEffects
    {
        public float BurnPerSecond { get; }
        public float PoisonPerSecond { get; }
        /// <summary>Krvácení (schopnost): běží zvlášť a sčítá se s jedem.</summary>
        public float BleedPerSecond { get; }
        /// <summary>O kolik je zasažený nepřítel pomalejší (0,2 = o 20 %).</summary>
        public float Slow { get; }
        public float HealPerHit { get; }
        public float Defense { get; }
        /// <summary>O kolik je hráč rychlejší (0,05 = o 5 %).</summary>
        public float Speed { get; }

        private RuneEffects(float[] sum, RuneRules rules)
        {
            BurnPerSecond = sum[(int)RuneKind.Fire];
            PoisonPerSecond = sum[(int)RuneKind.Poison];
            BleedPerSecond = 0f;
            Slow = Math.Min(rules.IceMaxSlow, sum[(int)RuneKind.Ice]);
            HealPerHit = sum[(int)RuneKind.Blood];
            Defense = sum[(int)RuneKind.Stone];
            Speed = sum[(int)RuneKind.Wind];
        }

        private RuneEffects(RuneEffects from, float burn, float poison, float slow, float bleed)
        {
            this = from;
            BurnPerSecond = Math.Max(from.BurnPerSecond, burn);
            PoisonPerSecond = Math.Max(from.PoisonPerSecond, poison);
            Slow = Math.Max(from.Slow, slow);
            BleedPerSecond = Math.Max(from.BleedPerSecond, bleed);
        }

        /// <summary>Totéž a k tomu účinek schopnosti (hořící koule, jedovatý šíp). Platí silnější z obou.</summary>
        public RuneEffects And(float burn = 0f, float poison = 0f, float slow = 0f, float bleed = 0f) => new RuneEffects(this, burn, poison, slow, bleed);

        public static RuneEffects Of(IEnumerable<IItem> used, RuneRules rules)
        {
            var sum = new float[6];
            foreach (var item in used)
                foreach (var rune in item.Runes) sum[(int)rune.Kind] += rules.Strength(rune);
            return new RuneEffects(sum, rules);
        }
    }

    /// <summary>
    /// Co na nepříteli nechaly runy ze zbraně: hoření a jed ubírají životy za sekundu, led ho zpomalí. Nový zásah obnoví délku a platí
    /// silnější z obou hodnot, účinky se nesčítají.
    /// </summary>
    public sealed class Afflictions
    {
        private float burn, burnLeft, poison, poisonLeft, slow, slowLeft, bleed, bleedLeft;

        public bool IsBurning => burnLeft > 0;
        public bool IsPoisoned => poisonLeft > 0;
        public bool IsBleeding => bleedLeft > 0;
        public bool IsChilled => slowLeft > 0;
        /// <summary>Násobič rychlosti všeho, co nepřítel dělá.</summary>
        public float SpeedMultiplier => IsChilled ? 1f - slow : 1f;

        public void Apply(RuneEffects weapon, RuneRules rules)
        {
            Refresh(weapon.BurnPerSecond, rules.FireSeconds, ref burn, ref burnLeft);
            Refresh(weapon.PoisonPerSecond, rules.PoisonSeconds, ref poison, ref poisonLeft);
            Refresh(weapon.BleedPerSecond, rules.PoisonSeconds, ref bleed, ref bleedLeft);
            Refresh(weapon.Slow, rules.IceSeconds, ref slow, ref slowLeft);
        }

        private static void Refresh(float value, float seconds, ref float current, ref float left)
        {
            if (value <= 0) return;
            current = left > 0 ? Math.Max(current, value) : value;
            left = seconds;
        }

        /// <summary>Posune čas a vrátí, kolik životů za tu dobu ubral oheň, jed a krvácení.</summary>
        public float Tick(float dt)
        {
            float damage = burn * Math.Min(dt, burnLeft) + poison * Math.Min(dt, poisonLeft) + bleed * Math.Min(dt, bleedLeft);
            bleedLeft = Math.Max(0f, bleedLeft - dt);
            burnLeft = Math.Max(0f, burnLeft - dt);
            poisonLeft = Math.Max(0f, poisonLeft - dt);
            slowLeft = Math.Max(0f, slowLeft - dt);
            return damage;
        }
    }
}
