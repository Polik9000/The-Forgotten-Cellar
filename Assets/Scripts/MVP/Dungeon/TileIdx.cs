namespace TFC.Game
{
    /// <summary>
    /// Čísla dlaždic v Tobiasově tilemapě (Assets/Tilemaps/netilemap_cesta-rozborena 1.png, 15 px).
    /// Přiřazení je odvozené z jeho ručně postavených pater ve scéně Hra: podlaha 37, schody 35 a 36, okraj místnosti 22–29,
    /// dveře v okraji 30–33, jednodlaždicová chodba 0 / 6, černá výplň 34.
    /// </summary>
    public static class TileIdx
    {
        public const int CorridorVertical = 0;
        public const int CorridorHorizontal = 6;
        public const int EdgeTop = 22;
        public const int EdgeBottom = 23;
        public const int EdgeLeft = 24;
        public const int EdgeRight = 25;
        public const int CornerTopRight = 26;
        public const int CornerTopLeft = 27;
        public const int CornerBottomRight = 28;
        public const int CornerBottomLeft = 29;
        public const int DoorLeft = 30;
        public const int DoorRight = 31;
        public const int DoorBottom = 32;
        public const int DoorTop = 33;
        public const int Dark = 34;
        /// <summary>Jeho schody (dvě varianty). Která je dolů a která nahoru, je odhad, stačí prohodit čísla.</summary>
        public const int StairsDown = 35;
        public const int StairsUp = 36;
        public const int Floor = 37;
        public const int Count = 38;
    }
}
