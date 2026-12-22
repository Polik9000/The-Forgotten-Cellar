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
        /// <summary>Šipka nad schody (bílá, míří dolů; hra ji obarví a otočí).</summary>
        public Sprite exitArrow;
        public Sprite rubble;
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
        /// <summary>Plachta, stín, pult a zboží stánku; kreslí se přes Martina.</summary>
        public Sprite stallFront;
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
        /// <summary>Obrázky do tutoriálu: myš s levým tlačítkem, myš s kolečkem, prsten.</summary>
        public Sprite mouseLeft;
        public Sprite mouseWheel;
        public Sprite ring;
        /// <summary>Kurzor myši ve hře (Tobiasova dýka z menu), hrot je vlevo nahoře.</summary>
        public Texture2D cursor;
    }

    /// <summary>
    /// Zvukové sloty (zatím prázdné: v repu jsou jen hudba z menu první hry, žádné efekty). Vyplněný slot se přehraje,
    /// prázdný se přeskočí. Hlasitosti jsou 0 až 1.
    /// </summary>
    [System.Serializable]
    public class AudioSlots
    {
        public AudioClip attack, playerHurt, enemyHit, enemyDeath, playerDeath, chestOpen, wellUse, bossEngaged, bossDefeated, levelUp;
        [Tooltip("Smyčka hudby ve vesnici a v kobce. Prázdné = bez hudby (menu má vlastní hudbu ve scéně).")]
        public AudioClip music;
        [Range(0, 1)] public float sfxVolume = 0.8f;
        [Range(0, 1)] public float musicVolume = 0.5f;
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
        [Tooltip("Placeholder: jak dlouho (reálné s) je po smrti vidět YOU DIED, než prsten přenese hráče do vesnice.")]
        public float deathToVillageSeconds = 2.5f;
        [Tooltip("Placeholder: jak dlouho (s) platí výzva „Overwrite save?“ u New Game, když už existuje uložená hra.")]
        public float newGameConfirmSeconds = 3f;
        [Tooltip("Placeholder: za jak dlouho (s) po zobrazení stránky intra jde přejít na další, aby dvojklik nepřeskočil dvě stránky.")]
        public float introMinSecondsPerPage = 0.3f;
        public GameArt art;
        [Tooltip("Zvukové efekty a hudba. Sloty jsou prázdné, dokud nebudou soubory; prázdný slot se prostě nepřehraje.")]
        public AudioSlots audio = new AudioSlots();
        [Tooltip("Playtest log (playtest-log.txt v persistentDataPath): Off = nikdy, DevelopmentOnly = jen Development build a editor, Always = vždy.")]
        public TFC.Core.PlaytestLogMode playtestLog = TFC.Core.PlaytestLogMode.DevelopmentOnly;
        [Tooltip("Dlaždice z Tobiasovy tilemapy (Assets/Tilemaps/netilemap_cesta-rozborena 1.png), index = číslo v názvu spritu. Viz TileIdx.")]
        public Sprite[] dungeonTiles;
        [Tooltip("Šablony místností (prefaby), boss aréna a dlaždice pro stavbu pater. Vytváří TFC/Dungeon/Build room templates.")]
        public RoomSet rooms;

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
