namespace TFC.Core
{
    /// <summary>Síla výbavy z kobky (ladění). Jako EnemyScaling je to nastavení celé hry.</summary>
    public static class LootScaling
    {
        public static float Multiplier { get; set; } = 1f;

        /// <summary>Poškození nebo obrana předmětu; odčarovaná věc z kobky zůstává věcí z kobky.</summary>
        public static float Of(IItem item, float value) => RunedItem.Plain(item).Origin == ItemOrigin.Dungeon ? value * Multiplier : value;
    }
}
