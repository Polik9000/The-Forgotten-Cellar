using System;

namespace TFC.Core
{
    /// <summary>Škálování nepřátel s hloubkou: +20 % HP a poškození za každé patro (B3).</summary>
    public static class EnemyScaling
    {
        public const double PerFloorMultiplier = 1.2;

        /// <summary>
        /// Od kterého patra roste síla pomaleji a jak. +20 % z B3 je pro první dvě vrstvy; na patře 12 by to byl skoro osminásobek
        /// a výbava hráče tak rychle neroste. Čísla jsou v DifficultyConfig.
        /// </summary>
        public static int DeepFrom { get; private set; } = 8;
        public static double DeepMultiplier { get; private set; } = 1.08;

        public static void Configure(int deepFrom, double deepMultiplier)
        {
            if (deepFrom < 1 || deepMultiplier < 1) throw new ArgumentOutOfRangeException(nameof(deepFrom));
            DeepFrom = deepFrom;
            DeepMultiplier = deepMultiplier;
        }

        /// <summary>Násobič pro dané patro (patro 1 = 1,0).</summary>
        public static float Multiplier(int floor)
        {
            if (floor < 1) throw new ArgumentOutOfRangeException(nameof(floor), "Patro začíná od 1.");
            return (float)(Math.Pow(PerFloorMultiplier, Math.Min(floor, DeepFrom) - 1) * Math.Pow(DeepMultiplier, Math.Max(0, floor - DeepFrom)));
        }

        /// <summary>Hodnota (HP, poškození, XP) po škálování na dané patro.</summary>
        public static float Scale(float baseValue, int floor)
        {
            return baseValue * Multiplier(floor);
        }
    }
}
