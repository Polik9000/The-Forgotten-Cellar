using System;

namespace TFC.Core
{
    /// <summary>Škálování nepřátel s hloubkou: +20 % HP a poškození za každé patro (B3).</summary>
    public static class EnemyScaling
    {
        public const double PerFloorMultiplier = 1.2;

        /// <summary>Násobič pro dané patro (patro 1 = 1,0).</summary>
        public static float Multiplier(int floor)
        {
            if (floor < 1) throw new ArgumentOutOfRangeException(nameof(floor), "Patro začíná od 1.");
            return (float)Math.Pow(PerFloorMultiplier, floor - 1);
        }

        /// <summary>Hodnota (HP, poškození, XP) po škálování na dané patro.</summary>
        public static float Scale(float baseValue, int floor)
        {
            return baseValue * Multiplier(floor);
        }
    }
}
