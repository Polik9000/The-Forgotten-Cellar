using TMPro;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Sprity, které potřebuje runtime vrstva. Placeholdery z tools/art/pixelart.js, přepsáním PNG se vymění.</summary>
    [System.Serializable]
    public class GameArt
    {
        /// <summary>Tobiasův zloděj otočený doprava / doleva (Assets/Textury/zlodej).</summary>
        public Sprite player;
        public Sprite playerLeft;
        public Sprite slash;
        public Sprite pixel;
        public Sprite rubble;
        /// <summary>Schody dolů: placeholder, jeho tilemapa má jen schody nahoru.</summary>
        public Sprite stairsDown;
        public Sprite dungeonWell;
        public Sprite chestClosed;
        public Sprite chestOpen;
        public Sprite coin;
        public Sprite webProjectile;
        public Sprite webZone;
        public Sprite telegraphMark;
        public Sprite tongue;
        public Sprite villageBackground;
        public Sprite villageWell;
        public Sprite cellarEntrance;
        public Sprite martin;
        public Sprite shopPanel;
        public Sprite hungerIcon;
        public Sprite skillMelee;
        public Sprite skillDefense;
        public Sprite statusPoison;
        public Sprite statusSlow;
        public Sprite hotbar;
        /// <summary>Tobiasovy rámy inventáře: Hrac_INV (234×137), Chest_INV (129×99), Hotbar (129×17, 8 slotů).</summary>
        public Sprite inventoryFrame;
        public Sprite chestFrame;
    }

    /// <summary>Kořen konfigurace hry: odkazy na všechny ScriptableObject assety a umění. Drží ho bootstrap objekty scén.</summary>
    [CreateAssetMenu(menuName = "TFC/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        public PlayerDefinition player;
        public HungerConfig hunger;
        public SkillConfig skills;
        public StatusEffectConfig status;
        public ShopConfig shop;
        public ItemCatalog catalog;
        public FloorConfig[] floors;
        public LootTableDefinition chestLoot;
        public ItemDefinition startingWeapon;
        public ItemDefinition rawMeat;
        public TMP_FontAsset font;
        [Tooltip("Placeholder: počáteční mince nových her (v docs není číslo).")]
        public int startingCoins = 10;
        public GameArt art;
        [Tooltip("Dlaždice z Tobiasovy tilemapy (Assets/Tilemaps/netilemap_cesta-rozborena 1.png), index = číslo v názvu spritu. Viz TileIdx.")]
        public Sprite[] dungeonTiles;

        public FloorConfig FloorFor(int floor)
        {
            foreach (var f in floors) if (f != null && f.Floor == floor) return f;
            return null;
        }

        /// <summary>Vrátí názvy polí, která nejsou vyplněná (pro test bootstrapu).</summary>
        public System.Collections.Generic.List<string> MissingReferences()
        {
            var missing = new System.Collections.Generic.List<string>();
            foreach (var f in typeof(GameConfig).GetFields())
            {
                var value = f.GetValue(this);
                if (f.FieldType == typeof(GameArt))
                {
                    if (value == null) { missing.Add("art"); continue; }
                    foreach (var af in typeof(GameArt).GetFields())
                        if (!(af.GetValue(value) as Object)) missing.Add("art." + af.Name);
                }
                else if (typeof(Object).IsAssignableFrom(f.FieldType))
                {
                    if (!(value as Object)) missing.Add(f.Name);
                }
                else if (f.FieldType.IsArray)
                {
                    var arr = value as System.Array;
                    if (arr == null || arr.Length == 0) missing.Add(f.Name);
                }
            }
            return missing;
        }
    }
}
