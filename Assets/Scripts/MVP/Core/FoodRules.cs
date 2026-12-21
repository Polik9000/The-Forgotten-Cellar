using System;

namespace TFC.Core
{
    /// <summary>Pravidla jídla: výživa a otrava (syrové maso 20 %). Čísla jsou v ItemDefinition.</summary>
    public static class FoodRules
    {
        /// <summary>Hodí na úspěch se šancí <paramref name="chance"/> (0–1).</summary>
        public static bool Roll(double chance, Random rng)
        {
            if (chance < 0 || chance > 1) throw new ArgumentOutOfRangeException(nameof(chance));
            return rng.NextDouble() < chance;
        }

        /// <summary>
        /// Sní jídlo: doplní hlad. Vrací true, když se hráč otrávil
        /// (pak volající zavolá PoisonStatus.Apply()). Ne-jídlo se nesní (vyhodí výjimku).
        /// </summary>
        public static bool Eat(HungerMeter hunger, IItem food, Random rng)
        {
            if (food == null) throw new ArgumentNullException(nameof(food));
            if (food.Type != ItemType.Food) throw new ArgumentException("Předmět není jídlo: " + food.Id, nameof(food));
            hunger.Eat(food.Nutrition);
            return food.PoisonChance > 0 && Roll(food.PoisonChance, rng);
        }

        /// <summary>Má smysl jíst? S plným ukazatelem by se jídlo jen vyhodilo (ve vesnici je hlad vždy plný).</summary>
        public static bool IsHungry(HungerMeter hunger) => hunger.Value < hunger.Max - 1e-3f;

        /// <summary>
        /// Použití jídla z hotbaru: s plným ukazatelem se nesní a vrací NotHungry (předmět zůstane).
        /// Jinak sní (<see cref="Eat"/>) a vrací Ate nebo Poisoned. Odebrání z inventáře a jed dělá volající.
        /// </summary>
        public static FoodResult TryEat(HungerMeter hunger, IItem food, Random rng)
        {
            if (food == null || food.Type != ItemType.Food) return FoodResult.NotFood;
            if (!IsHungry(hunger)) return FoodResult.NotHungry;
            return Eat(hunger, food, rng) ? FoodResult.Poisoned : FoodResult.Ate;
        }
    }

    public enum FoodResult { Ate, Poisoned, NotHungry, NotFood }
}
