using UnityEngine;

namespace TFC.Game
{
    /// <summary>Věci na ulici; pořadí odpovídá GameArt.townProps.</summary>
    public enum TownProp { Fountain, MarketRed, MarketBlue, Barrel, Crates, HayCart, Bench, Lamp, Laundry, Notice, Tree, Flowers }

    public readonly struct TownHouse
    {
        public readonly int Kind;
        /// <summary>Spodek domu, střed šířky.</summary>
        public readonly Vector2 At;
        public TownHouse(int kind, float x, float y) { Kind = kind; At = new Vector2(x, y); }
    }

    /// <summary>
    /// Rozmístění městečka (dlaždice od levého dolního rohu): ulice od jihu na náměstí s kašnou a tři příčné ulice. Dlažbu a obrázky
    /// kreslí tools/art/pixelart.js, takže při posunu ulic se musí změnit obojí.
    /// </summary>
    public static class TownLayout
    {
        public const float Width = 40f, Height = 27f;
        public static readonly Vector2 Arrival = new Vector2(20f, 2f);
        /// <summary>Kudy se od jihu přichází a na sever od čeho už se nechodí.</summary>
        public const float RoadLeft = 16.9f, RoadRight = 23.1f, SouthEdge = 1.9f, NorthEdge = 19.2f;

        /// <summary>Domy lidí s cedulí v pořadí SpecialistId, pak runotepec a odčarovač.</summary>
        public static readonly Vector2[] Named =
        {
            new Vector2(8.1f, 4.8f), // Tracker
            new Vector2(35.8f, 4.8f), // Fence
            new Vector2(3.4f, 12.6f), // Knight
            new Vector2(8.6f, 19.4f), // Archer
            new Vector2(29.1f, 19.4f), // Mage
            new Vector2(20f, 19.6f), // Priest
            new Vector2(13f, 4.8f), // Runesmith
            new Vector2(36.4f, 12.6f), // Disenchanter
        };
        /// <summary>O kolik vedle středu domu jeho obyvatel stojí, aby nezakrýval dveře.</summary>
        public static readonly float[] StandsAside = { 1.6f, 1.6f, 0.7f, 0.7f, 1.2f, 1.6f, 0.9f, 1.5f };
        public static readonly Vector2 Stall = new Vector2(25.1f, 4.3f), Guard = new Vector2(22.3f, 6.2f);

        public static readonly TownHouse[] Houses =
        {
            new TownHouse(0, 3.1f, 4.8f),
            new TownHouse(5, 30.4f, 4.8f),
            new TownHouse(2, 8.7f, 12.6f),
            new TownHouse(3, 31.6f, 12.6f),
            new TownHouse(1, 3.3f, 19.4f),
            new TownHouse(3, 13.8f, 19.4f),
            new TownHouse(0, 25.2f, 19.4f),
            new TownHouse(4, 33.1f, 19.4f),
            new TownHouse(1, 37.8f, 19.4f),
        };
        /// <summary>Další řada za městem, vidět jsou hlavně střechy.</summary>
        public static readonly TownHouse[] Behind =
        {
            new TownHouse(2, 1.2f, 22.4f),
            new TownHouse(0, 6f, 22.8f),
            new TownHouse(1, 11f, 22.4f),
            new TownHouse(2, 16f, 22.9f),
            new TownHouse(5, 24f, 22.9f),
            new TownHouse(3, 28.4f, 23.2f),
            new TownHouse(1, 31.6f, 22.6f),
            new TownHouse(0, 35.4f, 23f),
            new TownHouse(2, 39.4f, 22.6f),
        };
        /// <summary>Střed komína od středu domu (dlaždice), pro kouř. Pořadí jako GameArt.townHouses.</summary>
        public static readonly float[] ChimneyX = { -1.2f, -1.07f, -0.4f, -1.13f, -1.2f, -1.73f };

        public static readonly (TownProp what, float x, float y)[] Props =
        {
            (TownProp.Fountain, 20f, 12.4f),
            (TownProp.MarketRed, 14.4f, 13.2f),
            (TownProp.MarketBlue, 14.4f, 15.8f),
            (TownProp.MarketRed, 25.8f, 15.6f),
            (TownProp.MarketBlue, 25.8f, 13f),
            (TownProp.Lamp, 17.2f, 9.8f),
            (TownProp.Lamp, 22.8f, 9.8f),
            (TownProp.Lamp, 16.6f, 18.9f),
            (TownProp.Lamp, 23.4f, 18.9f),
            (TownProp.Tree, 12.2f, 9.6f),
            (TownProp.Tree, 27.9f, 9.6f),
            (TownProp.Tree, 24.2f, 8.2f),
            (TownProp.Tree, 26.6f, 8f),
            (TownProp.Barrel, 16f, 4.6f),
            (TownProp.Barrel, 16.9f, 4.4f),
            (TownProp.Barrel, 27.4f, 4.5f),
            (TownProp.HayCart, 38.2f, 9.2f),
            (TownProp.Bench, 18.5f, 16.2f),
            (TownProp.Bench, 21.5f, 16.2f),
            (TownProp.Notice, 24.9f, 9.7f),
            (TownProp.Laundry, 5.6f, 9.7f),
            (TownProp.Barrel, 11.3f, 12.5f),
            (TownProp.Crates, 28.8f, 12.4f),
            (TownProp.Flowers, 16.4f, 19.1f),
            (TownProp.Barrel, 11.4f, 19.2f),
            (TownProp.Crates, 31f, 19.2f),
            (TownProp.Crates, 23f, 7f),
        };
        /// <summary>Jak velký kus věci dole u země je plný, v pořadí TownProp.</summary>
        public static readonly Vector2[] Solid =
        {
            new Vector2(3.6f, 1.7f), new Vector2(2.6f, 1.2f), new Vector2(2.6f, 1.2f), new Vector2(0.9f, 0.6f), new Vector2(1.6f, 0.7f), new Vector2(2.6f, 0.9f),
            new Vector2(1.9f, 0.5f), new Vector2(0.4f, 0.3f), new Vector2(3.7f, 0.3f), new Vector2(1.4f, 0.4f), new Vector2(0.6f, 0.4f), new Vector2(1.6f, 0.5f),
        };

        /// <summary>Místa, mezi kterými obyvatelé chodí, a úseky ulic, které je spojují.</summary>
        public static readonly Vector2[] Stops =
        {
            new Vector2(2f, 3f), new Vector2(9f, 2.8f), new Vector2(18.4f, 3f), new Vector2(21.6f, 3.2f), new Vector2(29f, 2.9f), new Vector2(37f, 3f),
            new Vector2(18.4f, 10.6f), new Vector2(21.6f, 10.6f), new Vector2(12.8f, 11f), new Vector2(7f, 11.2f), new Vector2(2f, 11.4f),
            new Vector2(28f, 11.3f), new Vector2(33.5f, 11.2f), new Vector2(38f, 11.3f), new Vector2(16.9f, 17.6f), new Vector2(23.6f, 17.6f),
            new Vector2(12f, 17.9f), new Vector2(5.5f, 17.8f), new Vector2(28.4f, 17.9f), new Vector2(37f, 17.8f), new Vector2(16.9f, 12.5f), new Vector2(23.3f, 12.5f),
        };
        public static readonly (int a, int b)[] Ways =
        {
            (0, 1), (1, 2), (2, 3), (3, 4), (4, 5), (2, 6), (3, 7), (6, 7), (6, 8), (8, 9), (9, 10), (7, 11), (11, 12), (12, 13),
            (6, 20), (20, 14), (7, 21), (21, 15), (14, 15), (14, 16), (16, 17), (15, 18), (18, 19),
        };
        /// <summary>Kdo chodí po ulicích (číslo obrázku) a odkud začíná. Pes a slepice běhají taky.</summary>
        public static readonly (int who, int stop)[] Walkers = { (0, 1), (1, 11), (3, 14), (5, 4), (0, 18), (4, 7), (6, 20), (7, 6), (8, 9), (2, 19), (5, 16), (3, 12) };
        /// <summary>Kdo stojí a povídá si: dvojice vedle sebe.</summary>
        public static readonly (int left, int right, float x, float y)[] Talkers = { (1, 3, 4.6f, 3.8f), (4, 0, 19.9f, 11.4f), (2, 5, 33.2f, 18.2f) };
        /// <summary>Slepice zobou kolem vozu se senem.</summary>
        public static readonly Vector2[] Hens = { new Vector2(35f, 9.9f), new Vector2(36.1f, 9.6f), new Vector2(34.2f, 9.6f) };
    }
}
