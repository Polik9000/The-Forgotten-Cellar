using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Schopnosti z A8. Do uložené hry se zapisuje jméno, takže se hodnoty nepřejmenovávají.</summary>
    public enum AbilityId
    {
        Dodge, Sprint, SilentStep, Endurance, LightFoot, Orientation,
        ThiefsEye, LuckyHand, TrapDetector, Lockpick, Pickpocket, Butcher,
        HeavyStrike, Spin, CritChance, CritBonus, ShieldBash, Counterattack, Bleeding,
        Aiming, PiercingShot, DoubleShot, PoisonArrows, Backstep, LayTrap,
        SecondSpell, ChargedSpell, Fireball, ChainLightning, IceTrap, Heal, Light, Cooking, MagicShield,
        Block, LastStand, Regeneration, Thorns, FirmStance, PoisonResistance,
    }

    /// <summary>Pasivní platí pořád, Press se použije stisknutím, Hold platí, dokud hráč tlačítko drží.</summary>
    public enum AbilityKind { Passive, Press, Hold }

    /// <summary>Kdo ve vesnici schopnost učí (A7).</summary>
    public enum SpecialistId { Tracker, Fence, Knight, Archer, Mage, Priest }

    /// <summary>Pohled Core logiky na schopnost; čísla drží AbilityDefinition (asset).</summary>
    public interface IAbility
    {
        AbilityId Id { get; }
        AbilityKind Kind { get; }
        SkillId Skill { get; }
        SpecialistId Teacher { get; }
        int RequiredLevel { get; }
        int Price { get; }
        /// <summary>Naučením se zároveň zvedne strop skillu (level 10 a 20).</summary>
        bool RaisesCap { get; }
    }

    /// <summary>Co hráč umí a co má na pravém tlačítku a na druhé klávese (tam patří jen kouzla a až po naučení druhého kouzla).</summary>
    public sealed class AbilityBook
    {
        public const int SlotCount = 2;

        private readonly HashSet<AbilityId> known = new HashSet<AbilityId>();
        private readonly AbilityId?[] slots = new AbilityId?[SlotCount];

        public IReadOnlyCollection<AbilityId> Known => known;
        public event Action Changed;

        public bool Has(AbilityId id) => known.Contains(id);
        public AbilityId? Slot(int slot) => slots[slot];

        /// <summary>Naučí schopnost. První použitelná jde rovnou na pravé tlačítko, ať ji hráč nemusí hledat v okně.</summary>
        public void Learn(IAbility ability)
        {
            if (!known.Add(ability.Id)) return;
            if (slots[0] == null) Equip(0, ability);
            else if (slots[1] == null) Equip(1, ability);
            Changed?.Invoke();
        }

        public bool CanEquip(int slot, IAbility ability) =>
            Has(ability.Id) && ability.Kind != AbilityKind.Passive && (slot == 0 || (ability.Skill == SkillId.Magic && Has(AbilityId.SecondSpell)));

        /// <summary>Dá schopnost do slotu. Když už je v tom druhém, prohodí se.</summary>
        public bool Equip(int slot, IAbility ability)
        {
            if (!CanEquip(slot, ability)) return false;
            int other = 1 - slot;
            if (slots[other] == ability.Id) slots[other] = null;
            slots[slot] = ability.Id;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Uložená hra: nejdřív všechno, co hráč umí, pak sloty.</summary>
        public void Restore(IEnumerable<IAbility> learned, IAbility first, IAbility second)
        {
            known.Clear();
            slots[0] = slots[1] = null;
            foreach (var a in learned) known.Add(a.Id);
            if (first != null) Equip(0, first);
            if (second != null) Equip(1, second);
        }
    }

    public enum LearnResult { Ok, AlreadyKnown, LevelTooLow, NotEnoughCoins, NotInVillage }

    /// <summary>Učení u specialistů (A8): mince a potřebný level skillu. Schopnosti ze stropu navíc skill odemknou dál.</summary>
    public static class Training
    {
        /// <summary>Dá se schopnost ještě koupit? Kdo úskok umí od začátku, platí u stropu jen za jeho zvednutí.</summary>
        public static bool IsDone(GameState state, IAbility a) =>
            a.RaisesCap ? state.Skills[a.Skill].Limit > a.RequiredLevel : state.Abilities.Has(a.Id);

        public static LearnResult Check(GameState state, IAbility a, int price)
        {
            if (state.IsOnRun) return LearnResult.NotInVillage;
            if (IsDone(state, a)) return LearnResult.AlreadyKnown;
            if (state.Skills[a.Skill].Level < a.RequiredLevel) return LearnResult.LevelTooLow;
            return state.Coins < price ? LearnResult.NotEnoughCoins : LearnResult.Ok;
        }

        public static LearnResult TryLearn(GameState state, IAbility a, int price)
        {
            var res = Check(state, a, price);
            if (res != LearnResult.Ok) return res;
            state.Coins -= price;
            if (a.RaisesCap) state.Skills[a.Skill].RaiseLimit();
            state.Abilities.Learn(a);
            return res;
        }
    }

    /// <summary>Mana: ubírají ji kouzla a sama se doplňuje.</summary>
    public sealed class ManaPool
    {
        public float Max { get; private set; }
        public float Value { get; private set; }

        public ManaPool(float max) { Max = Value = max; }

        /// <summary>Nové maximum (level Magie). Co přibylo, je rovnou plné.</summary>
        public void SetMax(float max)
        {
            if (max > Max) Value += max - Max;
            Max = max;
            Value = Math.Min(Value, Max);
        }

        public void Refill() => Value = Max;
        public void Restore(float saved) => Value = Math.Max(0, Math.Min(Max, saved));
        public void Tick(float dt, float perSecond) => Value = Math.Min(Max, Value + dt * perSecond);

        public bool TrySpend(float cost)
        {
            if (Value < cost - 1e-4f) return false;
            Value = Math.Max(0, Value - cost);
            return true;
        }
    }

    /// <summary>Kritický zásah: šance je součet schopností, násobič základ a k němu bonus.</summary>
    public static class Crit
    {
        public const float BaseMultiplier = 1.5f;
        public static float Roll(Random rng, float chance, float bonus) => chance > 0 && rng.NextDouble() < chance ? BaseMultiplier + bonus : 1f;
    }
}
