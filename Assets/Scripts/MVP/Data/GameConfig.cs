using TMPro;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Sprity, které potřebuje runtime vrstva. Placeholdery z tools/art/pixelart.js, přepsáním PNG se vymění.</summary>
    [System.Serializable]
    public class GameArt
    {
        public Sprite slash;
        public Sprite pixel;
        /// <summary>Šipka nad schody (bílá, míří dolů; hra ji obarví a otočí).</summary>
        public Sprite exitArrow;
        public Sprite rubble;
        public Sprite dungeonWell;
        /// <summary>Pasti: hroty zajeté a vysunuté, prasklá podlaha, otvor ve zdi (střílí doprava).</summary>
        public Sprite spikesDown;
        public Sprite spikesUp;
        public Sprite pit;
        public Sprite dartHole;
        /// <summary>The Shadow Chapel: kruh dopadu, pochodně, značka impa, hlína nad červem, znak kletby.</summary>
        public Sprite zone;
        /// <summary>The Bone Throne: propast, prasklá dlaždice, hroty, balvan, trůn a střela pána zla.</summary>
        public Sprite chasm;
        public Sprite chasmEdge;
        public Sprite crackedCell;
        public Sprite boneSpikes;
        public Sprite risenRock;
        public Sprite throne;
        public Sprite skullBolt;
        /// <summary>Příběh: deník v kobce a obrázky komiksu. Obrázky s postavou jsou pro každou zvlášť (pořadí characters).</summary>
        public Sprite diary;
        public Sprite[] introTeachers;
        public Sprite[] introDark;
        public Sprite[] endingMorning;
        public Sprite[] introPanels;
        public Sprite[] endingPanels;
        public Sprite crystal;
        public Sprite crystalBroken;
        public Sprite commanderShield;
        public Sprite smoke;
        public Sprite throwingKnife;
        public Sprite torchLit;
        public Sprite torchOut;
        public Sprite impMark;
        public Sprite wormTrail;
        public Sprite curse;
        /// <summary>Materiál bez světla (věci, které musí být vidět i ve tmě).</summary>
        public Material unlit;
        public Sprite chestClosed;
        public Sprite chestOpen;
        public Sprite coin;
        public Sprite webProjectile;
        public Sprite webZone;
        public Sprite telegraphMark;
        public Sprite tongue;
        /// <summary>The Elven Crypts: štít kostlivce (shora, hrana doprava), šíp (hrot doprava), kosti po kostlivci, urna bosse.</summary>
        public Sprite skeletonShield;
        public Sprite skeletonSword;
        public Sprite gravediggerShovel;
        public Sprite golemArm;
        /// <summary>Štít hráče při bloku: celý, nalomený, skoro rozbitý.</summary>
        public Sprite[] playerShield;
        public Sprite arrow;
        /// <summary>Útoky hráče: výboj z hole, ohnivá koule, blesk (protáhne se), past na zemi, ledová past, zaměřovač.</summary>
        public Sprite magicBolt;
        public Sprite fireball;
        public Sprite lightning;
        public Sprite snare;
        public Sprite iceTrap;
        public Sprite crosshair;
        public Sprite bones;
        public Sprite urn;
        public Sprite urnBroken;
        /// <summary>Tři místa vesnice: dvorek hráče, vesnice a vnitřek jeho baráku.</summary>
        public Sprite yardBackground;
        public Sprite villageBackground;
        public Sprite homeInterior;
        public Sprite homeHouse;
        /// <summary>Domy specialistů v pořadí SpecialistId, pak runotepec a odčarovač.</summary>
        public Sprite[] houses;
        /// <summary>Obyčejné domy, které vyplňují ulice, věci na ulici v pořadí TownProp a obyvatelé v pořadí Townsfolk.</summary>
        public Sprite[] townHouses;
        public Sprite[] townProps;
        public Sprite[] townsfolk;
        public Sprite chimneySmoke;
        public Sprite chatBubble;
        public Sprite stallBack;
        /// <summary>Cedule nad domem: obrázek řemesla a jméno.</summary>
        public Sprite nameBoard;
        /// <summary>Zařízení baráku v pořadí Storage, Bed, Workshop, rozbité a opravené.</summary>
        public Sprite[] homeBroken;
        public Sprite[] homeRepaired;
        public Sprite villageWell;
        public Sprite cellarEntrance;
        public Sprite martin;
        public Sprite runesmith;
        /// <summary>Plachta, stín, pult a zboží stánku; kreslí se přes Martina.</summary>
        public Sprite stallFront;
        public Sprite disenchanter;
        public Sprite guard;
        /// <summary>Obrázky oprav v pořadí Repair, stavební materiál a obyčejné oblečení.</summary>
        public Sprite[] repairs;
        public Sprite material;
        public Sprite plainClothes;
        public Sprite shopPanel;
        public Sprite hungerIcon;
        public Sprite skillMelee;
        public Sprite skillDefense;
        public Sprite skillWalking;
        public Sprite skillLooting;
        public Sprite mouseRight;
        /// <summary>Tlačítka na displeji telefonu.</summary>
        public Sprite touchUse;
        public Sprite touchPause;
        public Sprite touchAbilities;
        public Sprite touchMap;
        public Sprite touchClose;
        /// <summary>Specialisté v pořadí SpecialistId.</summary>
        public Sprite[] specialists;
        public Sprite skillRanged;
        public Sprite skillMagic;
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
    public class AudioSlots // náladu hudby určuje MusicMood
    {
        public AudioClip attack, playerHurt, enemyHit, enemyDeath, playerDeath, chestOpen, wellUse, bossEngaged, bossDefeated, levelUp;
        public AudioClip ability, eat, drink, stairs, learn, shatter, diary;
        [Tooltip("Hudba má dvě stejně dlouhé vrstvy, které běží pořád spolu; hra jen mění, jak je která slyšet. Prázdné = bez hudby.")]
        public AudioClip music;
        public AudioClip musicMelody;
        [Tooltip("Hlasitost vrstev: x = základ, y = melodie.")]
        public Vector2 menuMix = new Vector2(1f, 0f);
        public Vector2 storyMix = new Vector2(0.8f, 1f);
        public Vector2 villageMix = new Vector2(0.35f, 1f);
        public Vector2 dungeonMix = new Vector2(0.6f, 0f);
        public Vector2 bossMix = new Vector2(1f, 1f);
        [Tooltip("Jak dlouho se hudba přelévá z jedné nálady do druhé (s).")]
        public float musicFade = 2.5f;

        public Vector2 MixFor(MusicMood mood)
        {
            switch (mood)
            {
                case MusicMood.Menu: return menuMix;
                case MusicMood.Story: return storyMix;
                case MusicMood.Village: return villageMix;
                case MusicMood.Boss: return bossMix;
                default: return dungeonMix;
            }
        }
        [Range(0, 1)] public float sfxVolume = 0.8f;
        [Range(0, 1)] public float musicVolume = 0.5f;
    }

    /// <summary>Útěk po schodech nahoru (A2): jak velké jsou útěkové patro a jeho osazenstvo.</summary>
    [System.Serializable]
    public class EscapeSettings
    {
        public int minRooms = 4;
        public int maxRooms = 5;
        [Tooltip("Kolik dveří je ke schodům nahoru nejmíň.")]
        public int stairsDistance = 3;
        public int minEnemies = 4;
        public int maxEnemies = 5;
        [Tooltip("Po příchodu na útěkové patro: jak dlouho (s) hráče nic nezraní a nepřátelé se ještě nehrnou.")]
        public float graceSeconds = 1.5f;
    }

    /// <summary>Kořen konfigurace hry: odkazy na všechny ScriptableObject assety a umění. Drží ho bootstrap objekty scén.</summary>
    [CreateAssetMenu(menuName = "TFC/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Tooltip("Hratelné postavy v pořadí, v jakém je ukáže výběr. První je výchozí (i pro starší uložené hry).")]
        public PlayerDefinition[] characters;
        public HungerConfig hunger;
        public SkillConfig skills;
        public StatusEffectConfig status;
        public ShopConfig shop;
        public ItemCatalog catalog;
        public RuneConfig runes;
        public VillageConfig village;
        public DifficultyConfig difficulty;
        [Tooltip("Okno ladění obtížnosti ve výběru postavy a v pauze. Vypnout pro vydání bez ladění.")]
        public bool tuningEnabled = true;
        public TrapConfig traps;
        public ThroneConfig throne;
        public StoryConfig story;
        [Tooltip("Všechna patra kobky za sebou. Vrstvu (místnosti, truhly) má každé patro ve svém assetu.")]
        public FloorConfig[] floors;
        public EscapeSettings escape = new EscapeSettings();
        public ItemDefinition rawMeat;
        [Tooltip("Co vznikne ze syrového masa kouzlem Vaření.")]
        public ItemDefinition cookedMeat;
        public TMP_FontAsset font;
        [Tooltip("Placeholder: počáteční mince nových her (v docs není číslo).")]
        public int startingCoins = 10;
        [Tooltip("Placeholder: jak dlouho (reálné s) je po smrti vidět YOU DIED, než prsten přenese hráče do vesnice.")]
        public float deathToVillageSeconds = 2.5f;
        [Tooltip("Placeholder: jak dlouho (s) platí výzva „Overwrite save?“ u New Game, když už existuje uložená hra.")]
        public float newGameConfirmSeconds = 3f;
        [Tooltip("Placeholder: za jak dlouho (s) po zobrazení stránky intra jde přejít na další, aby dvojklik nepřeskočil dvě stránky.")]
        public float introMinSecondsPerPage = 0.3f;
        [Header("Hlídkování: jak rychle nepřítel chodí (nejvýš), jak dlouho postává (s) a jak dlouho si pamatuje hráče, kterého nevidí")]
        public float alertMemory = 2.5f;
        public float patrolSpeed = 1.2f;
        [Tooltip("Jaký díl nepřátel na začátku patra spí a na jakou vzdálenost je vzbudí chůze (dlaždice).")]
        [Range(0f, 1f)] public float sleepChance = 0.25f;
        public float wakeDistance = 2.8f;
        public float patrolPauseMin = 0.6f;
        public float patrolPauseMax = 2.2f;
        public GameArt art;
        [Tooltip("Zvukové efekty a hudba. Sloty jsou prázdné, dokud nebudou soubory; prázdný slot se prostě nepřehraje.")]
        public AudioSlots audio = new AudioSlots();
        [Tooltip("Playtest log (playtest-log.txt v persistentDataPath): Off = nikdy, DevelopmentOnly = jen Development build a editor, Always = vždy.")]
        public TFC.Core.PlaytestLogMode playtestLog = TFC.Core.PlaytestLogMode.DevelopmentOnly;
        [Tooltip("Dlaždice z Tobiasovy tilemapy (Assets/Tilemaps/netilemap_cesta-rozborena 1.png), index = číslo v názvu spritu. Viz TileIdx.")]
        public Sprite[] dungeonTiles;

        /// <summary>Postava podle id z uložené hry. Neznámé nebo chybějící id = výchozí postava.</summary>
        public PlayerDefinition CharacterFor(string id)
        {
            foreach (var c in characters) if (c != null && c.Id == id) return c;
            return characters[0];
        }

        /// <summary>Počet pater a bossova patra podle assetů pater.</summary>
        public TFC.Core.DungeonPlan Plan()
        {
            int last = 1;
            var bosses = new System.Collections.Generic.List<int>();
            foreach (var f in floors)
            {
                if (f == null) continue;
                last = Mathf.Max(last, f.Floor);
                if (f.IsBossFloor) bosses.Add(f.Floor);
            }
            return new TFC.Core.DungeonPlan(last, bosses.ToArray());
        }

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
                    {
                        if (af.GetValue(value) is Sprite[] list ? list.Length > 0 && System.Array.TrueForAll(list, s => s) : (bool)(af.GetValue(value) as Object)) continue;
                        missing.Add("art." + af.Name);
                    }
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
