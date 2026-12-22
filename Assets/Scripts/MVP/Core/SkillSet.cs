using System;

namespace TFC.Core
{
    /// <summary>Skilly hráče (A8). Jméno hodnoty je zároveň klíč do překladu.</summary>
    public enum SkillId { Melee, Defense, Walking, Looting }

    /// <summary>Chůze: bonusy za level nad 1 a XP za jednu ujitou dlaždici.</summary>
    public readonly struct WalkingRules
    {
        /// <summary>0,01 = o 1 % rychlejší.</summary>
        public float SpeedPerLevel { get; }
        /// <summary>0,02 = o 2 % pomalejší hlad.</summary>
        public float HungerPerLevel { get; }
        public float XpPerTile { get; }

        public WalkingRules(float speedPerLevel, float hungerPerLevel, float xpPerTile)
        {
            SpeedPerLevel = speedPerLevel; HungerPerLevel = hungerPerLevel; XpPerTile = xpPerTile;
        }
    }

    /// <summary>Lootění: bonusy za level nad 1 a XP za otevřenou truhlu.</summary>
    public readonly struct LootingRules
    {
        /// <summary>Šance na předmět navíc v truhle.</summary>
        public float ExtraItemPerLevel { get; }
        /// <summary>Šance, že místo obyčejné věci padne to nejlepší, co v truhle může být.</summary>
        public float BetterItemPerLevel { get; }
        public float XpPerChest { get; }

        public LootingRules(float extraItemPerLevel, float betterItemPerLevel, float xpPerChest)
        {
            ExtraItemPerLevel = extraItemPerLevel; BetterItemPerLevel = betterItemPerLevel; XpPerChest = xpPerChest;
        }
    }

    /// <summary>Čísla skillů (z SkillConfig): bonusy za level a zdroje XP.</summary>
    public readonly struct SkillRules
    {
        public SkillCurve Curve { get; }
        /// <summary>Boj na blízko: bonus k poškození za level nad 1 (0,03 = +3 %).</summary>
        public float MeleeDamagePerLevel { get; }
        /// <summary>Obrana: bonus k Max HP za level nad 1.</summary>
        public float DefenseHpPerLevel { get; }
        /// <summary>Obrana: XP za jeden zásah, který hráč dostane.</summary>
        public float DefenseXpPerHit { get; }
        public WalkingRules Walking { get; }
        public LootingRules Looting { get; }

        public SkillRules(SkillCurve curve, float meleeDamagePerLevel, float defenseHpPerLevel, float defenseXpPerHit,
            WalkingRules walking = default, LootingRules looting = default)
        {
            Curve = curve;
            MeleeDamagePerLevel = meleeDamagePerLevel;
            DefenseHpPerLevel = defenseHpPerLevel;
            DefenseXpPerHit = defenseXpPerHit;
            Walking = walking;
            Looting = looting;
        }
    }

    /// <summary>Skilly hráče: Boj na blízko a Obrana (B3), Chůze a Lootění (A8). Rostou používáním, level 1 je bez bonusu.</summary>
    public class SkillSet
    {
        public static readonly SkillId[] All = (SkillId[])Enum.GetValues(typeof(SkillId));

        private readonly SkillProgress[] progress;

        public SkillRules Rules { get; }
        public SkillProgress Melee => this[SkillId.Melee];
        public SkillProgress Defense => this[SkillId.Defense];
        public SkillProgress Walking => this[SkillId.Walking];
        public SkillProgress Looting => this[SkillId.Looting];
        public SkillProgress this[SkillId id] => progress[(int)id];

        public SkillSet(SkillRules rules)
        {
            Rules = rules;
            progress = new SkillProgress[All.Length];
            for (int i = 0; i < progress.Length; i++) progress[i] = new SkillProgress(rules.Curve);
        }

        /// <summary>XP za zabitého nepřítele: XP nepřítele × 1,2^(patro − 1).</summary>
        public static float MeleeXpForKill(float enemyXp, int floor) => EnemyScaling.Scale(enemyXp, floor);

        /// <summary>Zabitý nepřítel: XP do Boje na blízko. Vrací počet nových levelů (pro hlášku v HUD).</summary>
        public int OnEnemyKilled(float enemyXp, int floor) => Melee.AddXp(MeleeXpForKill(enemyXp, floor));

        /// <summary>Zásah, který hráč dostal: XP do Obrany. Vrací počet nových levelů.</summary>
        public int OnPlayerHit() => Defense.AddXp(Rules.DefenseXpPerHit);

        /// <summary>Hráč ušel kus cesty (dlaždice): XP do Chůze. Vrací počet nových levelů.</summary>
        public int OnWalked(float tiles) => Walking.AddXp(tiles * Rules.Walking.XpPerTile);

        /// <summary>Hráč otevřel truhlu: XP do Lootění. Vrací počet nových levelů.</summary>
        public int OnChestOpened() => Looting.AddXp(Rules.Looting.XpPerChest);

        /// <summary>Násobič poškození z Boje na blízko (level 1 = ×1,0).</summary>
        public float MeleeDamageMultiplier => 1f + Rules.MeleeDamagePerLevel * (Melee.Level - 1);

        /// <summary>Bonus k Max HP z Obrany (level 1 = +0).</summary>
        public float MaxHpBonus => Rules.DefenseHpPerLevel * (Defense.Level - 1);

        /// <summary>Násobič rychlosti chůze (level 1 = ×1,0).</summary>
        public float SpeedMultiplier => 1f + Rules.Walking.SpeedPerLevel * (Walking.Level - 1);

        /// <summary>Násobič rychlosti hladu (level 1 = ×1,0, vyšší level méně).</summary>
        public float HungerMultiplier => Math.Max(0.1f, 1f - Rules.Walking.HungerPerLevel * (Walking.Level - 1));

        /// <summary>Štěstí při otevírání truhel (level 1 = žádné).</summary>
        public LootLuck LootLuck => new LootLuck(Rules.Looting.ExtraItemPerLevel * (Looting.Level - 1), Rules.Looting.BetterItemPerLevel * (Looting.Level - 1));
    }
}
