using System;

namespace TFC.Core
{
    /// <summary>Skilly hráče (A8). Jméno hodnoty je zároveň klíč do překladu.</summary>
    public enum SkillId { Melee, Defense, Walking, Looting, Ranged, Magic }

    /// <summary>Boj na dálku: bonusy za level nad 1.</summary>
    public readonly struct RangedRules
    {
        public float DamagePerLevel { get; }
        /// <summary>0,02 = o 2 % delší dostřel.</summary>
        public float RangePerLevel { get; }
        /// <summary>0,01 = o 1 % rychlejší natažení.</summary>
        public float ReloadPerLevel { get; }

        public RangedRules(float damagePerLevel, float rangePerLevel, float reloadPerLevel)
        {
            DamagePerLevel = damagePerLevel; RangePerLevel = rangePerLevel; ReloadPerLevel = reloadPerLevel;
        }
    }

    /// <summary>Magie: bonusy za level nad 1 a XP za utracenou manu (léčivá a užitková kouzla by jinak nerostla).</summary>
    public readonly struct MagicRules
    {
        public float PowerPerLevel { get; }
        public float ManaPerLevel { get; }
        public float XpPerMana { get; }

        public MagicRules(float powerPerLevel, float manaPerLevel, float xpPerMana)
        {
            PowerPerLevel = powerPerLevel; ManaPerLevel = manaPerLevel; XpPerMana = xpPerMana;
        }
    }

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
        /// <summary>Obrana: bonus k obraně za level nad 1.</summary>
        public float DefensePerLevel { get; }
        /// <summary>Obrana: XP za jeden zásah, který hráč dostane.</summary>
        public float DefenseXpPerHit { get; }
        public WalkingRules Walking { get; }
        public LootingRules Looting { get; }
        public RangedRules Ranged { get; }
        public MagicRules Magic { get; }
        /// <summary>Boj na blízko: o kolik rychlejší je útok za level nad 1 (0,01 = 1 %).</summary>
        public float MeleeSpeedPerLevel { get; }
        /// <summary>Levely, na kterých se každý skill zastaví, dokud strop nezvedne specialista.</summary>
        public int[] Limits { get; }

        public SkillRules(SkillCurve curve, float meleeDamagePerLevel, float defenseHpPerLevel, float defenseXpPerHit,
            WalkingRules walking = default, LootingRules looting = default, RangedRules ranged = default, MagicRules magic = default,
            float meleeSpeedPerLevel = 0f, int[] limits = null, float defensePerLevel = 0f)
        {
            Ranged = ranged;
            Magic = magic;
            MeleeSpeedPerLevel = meleeSpeedPerLevel;
            Limits = limits;
            Curve = curve;
            MeleeDamagePerLevel = meleeDamagePerLevel;
            DefenseHpPerLevel = defenseHpPerLevel;
            DefensePerLevel = defensePerLevel;
            DefenseXpPerHit = defenseXpPerHit;
            Walking = walking;
            Looting = looting;
        }
    }

    /// <summary>Skilly hráče: Boj na blízko a Obrana (B3), ostatní z A8. Rostou používáním, level 1 je bez bonusu.</summary>
    public class SkillSet
    {
        public static readonly SkillId[] All = (SkillId[])Enum.GetValues(typeof(SkillId));

        private readonly SkillProgress[] progress;

        public SkillRules Rules { get; }
        /// <summary>Ladění: násobič všech bonusů za level.</summary>
        public float Power { get; set; } = 1f;
        private float Bonus(float perLevel, SkillProgress p) => perLevel * (p.Level - 1) * Power;
        public SkillProgress Melee => this[SkillId.Melee];
        public SkillProgress Defense => this[SkillId.Defense];
        public SkillProgress Walking => this[SkillId.Walking];
        public SkillProgress Looting => this[SkillId.Looting];
        public SkillProgress Ranged => this[SkillId.Ranged];
        public SkillProgress Magic => this[SkillId.Magic];
        public SkillProgress this[SkillId id] => progress[(int)id];

        public SkillSet(SkillRules rules)
        {
            Rules = rules;
            progress = new SkillProgress[All.Length];
            for (int i = 0; i < progress.Length; i++) progress[i] = new SkillProgress(rules.Curve, rules.Limits);
        }

        /// <summary>XP za zabitého nepřítele: XP nepřítele × 1,2^(patro − 1).</summary>
        public static float MeleeXpForKill(float enemyXp, int floor) => EnemyScaling.Scale(enemyXp, floor);

        /// <summary>Zabitý nepřítel: XP do skillu, kterým dostal poslední ránu. Vrací počet nových levelů (pro hlášku v HUD).</summary>
        public int OnEnemyKilled(float enemyXp, int floor, SkillId by = SkillId.Melee) => this[by].AddXp(MeleeXpForKill(enemyXp, floor));

        /// <summary>Hráč utratil manu za kouzlo: XP do Magie. Vrací počet nových levelů.</summary>
        public int OnManaSpent(float mana) => Magic.AddXp(mana * Rules.Magic.XpPerMana);

        /// <summary>Zásah, který hráč dostal: XP do Obrany. Vrací počet nových levelů.</summary>
        public int OnPlayerHit(float weight = 1f) => Defense.AddXp(Rules.DefenseXpPerHit * Math.Max(0f, Math.Min(weight, 1f)));

        public static float DefenseTrainingWeight(int level, float threat, float grace, float fade)
        {
            float excess = Math.Max(0f, level - threat - grace);
            return Math.Max(0f, 1f - excess / Math.Max(1f, fade));
        }

        /// <summary>Hráč ušel kus cesty (dlaždice): XP do Chůze. Vrací počet nových levelů.</summary>
        public int OnWalked(float tiles) => Walking.AddXp(tiles * Rules.Walking.XpPerTile);

        /// <summary>Hráč otevřel truhlu: XP do Lootění. Vrací počet nových levelů.</summary>
        public int OnChestOpened() => Looting.AddXp(Rules.Looting.XpPerChest);

        /// <summary>Násobič poškození z Boje na blízko (level 1 = ×1,0).</summary>
        public float MeleeDamageMultiplier => 1f + Bonus(Rules.MeleeDamagePerLevel, Melee);

        /// <summary>Násobič poškození pro druh zbraně v ruce.</summary>
        public float DamageMultiplier(WeaponKind weapon) =>
            weapon == WeaponKind.Bow ? 1f + Bonus(Rules.Ranged.DamagePerLevel, Ranged)
            : weapon == WeaponKind.Staff ? 1f + Bonus(Rules.Magic.PowerPerLevel, Magic) : MeleeDamageMultiplier;

        /// <summary>Násobič pauzy mezi útoky (level 1 = ×1,0, vyšší level míň).</summary>
        public float CooldownMultiplier(WeaponKind weapon) =>
            weapon == WeaponKind.Bow ? 1f / (1f + Bonus(Rules.Ranged.ReloadPerLevel, Ranged))
            : weapon == WeaponKind.Staff ? 1f : 1f / (1f + Bonus(Rules.MeleeSpeedPerLevel, Melee));

        /// <summary>Násobič dostřelu luku.</summary>
        public float RangeMultiplier => 1f + Bonus(Rules.Ranged.RangePerLevel, Ranged);

        /// <summary>Bonus k maximální maně z Magie.</summary>
        public float ManaBonus => Bonus(Rules.Magic.ManaPerLevel, Magic);

        /// <summary>Bonus k Max HP z Obrany (level 1 = +0).</summary>
        public float DefenseBonus => Bonus(Rules.DefensePerLevel, Defense);
        public float MaxHpBonus => Bonus(Rules.DefenseHpPerLevel, Defense);

        /// <summary>Násobič rychlosti chůze (level 1 = ×1,0).</summary>
        public float SpeedMultiplier => 1f + Bonus(Rules.Walking.SpeedPerLevel, Walking);

        /// <summary>Násobič rychlosti hladu (level 1 = ×1,0, vyšší level méně).</summary>
        public float HungerMultiplier => Math.Max(0.1f, 1f - Bonus(Rules.Walking.HungerPerLevel, Walking));

        /// <summary>Štěstí při otevírání truhel (level 1 = žádné).</summary>
        public LootLuck LootLuck => new LootLuck(Bonus(Rules.Looting.ExtraItemPerLevel, Looting), Bonus(Rules.Looting.BetterItemPerLevel, Looting));
    }
}
