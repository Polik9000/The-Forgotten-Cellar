using System;

namespace TFC.Core
{
    /// <summary>Obtížnost (A4). Ukládá se jménem; uložené hry z doby před obtížnostmi jsou Medium.</summary>
    public enum Difficulty { Easy, Medium, Hard }

    /// <summary>Varianta obtížnosti: mírnější, doporučená, ostřejší.</summary>
    public enum Variant { Milder, Recommended, Harsher }

    /// <summary>Co se dá ladit. Pořadí odpovídá <see cref="DifficultyRules.Keys"/>.</summary>
    public enum TuneValue { EnemyHp, EnemyDamage, BossHp, BossDamage, DeepGrowth, Hunger, Suspicion, RingHeal, CoinGain, Prices, UpgradePower, LootPower }

    /// <summary>Neměnná sada čísel, kterými se hra ladí. Vždy v mezích <see cref="Min"/>–<see cref="Max"/>.</summary>
    public sealed class DifficultyRules : IEquatable<DifficultyRules>
    {
        /// <summary>Krátké klíče do kódu pro export (TuningCode).</summary>
        public static readonly string[] Keys = { "eh", "ed", "bh", "bd", "dg", "hu", "su", "rh", "cg", "pr", "up", "lp" };
        private static readonly float[] Mins = { 0.25f, 0f, 0.25f, 0f, 1f, 0f, 0f, 0f, 0.25f, 0.25f, 0.25f, 0.25f };
        private static readonly float[] Maxs = { 3f, 3f, 3f, 3f, 1.3f, 3f, 3f, 1f, 3f, 3f, 3f, 3f };
        private static readonly float[] Steps = { 0.05f, 0.05f, 0.05f, 0.05f, 0.01f, 0.05f, 0.1f, 0.05f, 0.05f, 0.05f, 0.05f, 0.05f };
        private static readonly float[] Defaults = { 1f, 1f, 1f, 1f, 1.08f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };
        public static int Count => Keys.Length;

        private readonly float[] v;
        private DifficultyRules(float[] values) { v = values; }

        /// <summary>Hra beze změn (dnešní Medium).</summary>
        public static readonly DifficultyRules Neutral = new DifficultyRules((float[])Defaults.Clone());

        public static float Min(TuneValue t) => Mins[(int)t];
        public static float Max(TuneValue t) => Maxs[(int)t];
        public static float Step(TuneValue t) => Steps[(int)t];

        public float this[TuneValue t] => v[(int)t];

        /// <summary>Kopie se změněnou hodnotou, oříznutou do mezí.</summary>
        public DifficultyRules With(TuneValue t, float value)
        {
            var copy = (float[])v.Clone();
            int i = (int)t;
            copy[i] = float.IsNaN(value) ? Defaults[i] : Math.Max(Mins[i], Math.Min(Maxs[i], value));
            return new DifficultyRules(copy);
        }

        /// <summary>O jeden krok nahoru (+1) nebo dolů (−1).</summary>
        public DifficultyRules Stepped(TuneValue t, int direction) => With(t, (float)Math.Round((double)this[t] + direction * (double)Step(t), 3));

        public float EnemyHp => this[TuneValue.EnemyHp];
        public float EnemyDamage => this[TuneValue.EnemyDamage];
        public float BossHp => this[TuneValue.BossHp];
        public float BossDamage => this[TuneValue.BossDamage];
        /// <summary>Růst síly za patro od devátého.</summary>
        public float DeepGrowth => this[TuneValue.DeepGrowth];
        public float Hunger => this[TuneValue.Hunger];
        /// <summary>Jak rychle vesnice nabírá podezření.</summary>
        public float Suspicion => this[TuneValue.Suspicion];
        /// <summary>Kolik z plných životů a many vrátí prsten po bossovi.</summary>
        public float RingHeal => this[TuneValue.RingHeal];
        public float CoinGain => this[TuneValue.CoinGain];
        public float Prices => this[TuneValue.Prices];
        public float UpgradePower => this[TuneValue.UpgradePower];
        public float LootPower => this[TuneValue.LootPower];

        /// <summary>Bossové mají vlastní čísla místo čísel nepřátel.</summary>
        public float Hp(bool boss) => boss ? BossHp : EnemyHp;
        public float Damage(bool boss) => boss ? BossDamage : EnemyDamage;

        /// <summary>Celočíselná částka krát násobič; z nenulové nikdy neudělá nulu.</summary>
        public static int Amount(int amount, float multiplier) =>
            amount <= 0 ? amount : Math.Max(1, (int)Math.Round(amount * (double)multiplier, MidpointRounding.AwayFromZero));

        public bool Equals(DifficultyRules other)
        {
            if (other == null) return false;
            for (int i = 0; i < v.Length; i++) if (Math.Abs(v[i] - other.v[i]) > 1e-4f) return false;
            return true;
        }
        public override bool Equals(object obj) => Equals(obj as DifficultyRules);
        public override int GetHashCode() => v[0].GetHashCode() ^ v[1].GetHashCode();
    }

    /// <summary>Co si hráč zvolil: obtížnost, varianta, platná čísla a jestli je upravil ručně.</summary>
    public sealed class TuningChoice
    {
        public Difficulty Level { get; }
        public Variant Variant { get; }
        public DifficultyRules Values { get; }
        public bool Custom { get; }

        public TuningChoice(Difficulty level, Variant variant, DifficultyRules values, bool custom = false)
        {
            Level = level; Variant = variant; Values = values ?? throw new ArgumentNullException(nameof(values)); Custom = custom;
        }

        /// <summary>Vlastní čísla (test, bot), jako základ se bere Medium doporučená.</summary>
        public static TuningChoice Own(DifficultyRules values) => new TuningChoice(Difficulty.Medium, Variant.Recommended, values, true);
    }
}
