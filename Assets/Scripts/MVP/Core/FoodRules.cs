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
    }
}
