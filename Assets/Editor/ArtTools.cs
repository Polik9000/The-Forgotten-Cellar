using System.Collections.Generic;
using System.IO;
using System.Linq;
using TFC.Game;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace TFC.EditorTools
{
    /// <summary>
    /// Import placeholder grafiky (tools/art/pixelart.js), přiřazení spritů do assetů a sestavení GameConfig + scén.
    /// Nové PNG pod Assets/Textury dostanou pixel-art nastavení automaticky. Přepsání PNG (Tobias, Astra) zachová .meta i reference.
    /// </summary>
    public class ArtPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!ArtTools.IsManifestPath(assetPath)) return;
            if (!assetImporter.importSettingsMissing) return;
            ArtTools.Apply((TextureImporter)assetImporter);
        }
    }

    public static class ArtTools
    {
        private const string ManifestPath = "tools/art/manifest.json";
        public const string StoneBlockPng = "Assets/Textury/Dungeon/StoneBlock.png";
        /// <summary>Listy vrstvy: CryptTiles.png, ChapelPillar.png a podobně.</summary>
        public static string LayerSheet(string layer, string part) => "Assets/Textury/Dungeon/" + layer + part + ".png";
        private static readonly string[] ThemedLayers = { "Crypt", "Chapel", "Throne" }, SheetParts = { "Tiles", "Pillar", "Decor" };
        private const string CursorPng = "Assets/Textury/UI/CursorGame.png";
        /// <summary>Listy dlaždic: cesta a hrana dlaždice v px. Importují se rozřezané, ostatní PNG z manifestu jsou jeden sprite.</summary>
        private static readonly Dictionary<string, int> Sheets =
            ThemedLayers.SelectMany(l => SheetParts, LayerSheet).Append(StoneBlockPng).ToDictionary(p => p, _ => 15);
        /// <summary>
        /// Stojící postavy nepřátel: pivot mají kousek nad nohama jako hráč, aby se s ním správně řadily a měřila se vzdálenost od nohou.
        /// Ostatní nepřátelé jsou kreslení shora a mají ho uprostřed.
        /// </summary>
        private static readonly string[] Standing = { "SkeletonSoldier", "SkeletonArcher", "Ghost", "Gravedigger", "BoneKnight", "Shadow", "Cultist", "Imp", "StoneGolem", "Worm", "Archmage", "Commander", "Huntmaster", "Guildmaster", "DarkLord", "TorchLit", "TorchOut" };
        private const float PivotAboveFeetPx = 5f;

        public static bool IsManifestPath(string assetPath)
        {
            if (!File.Exists(ManifestPath)) return false;
            return File.ReadAllText(ManifestPath).Contains("\"" + assetPath + "\"");
        }

        public static void Apply(TextureImporter ti)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Center;
            s.spriteMeshType = SpriteMeshType.FullRect;
            if (System.Array.IndexOf(Standing, Path.GetFileNameWithoutExtension(ti.assetPath)) >= 0)
            {
                ti.GetSourceTextureWidthAndHeight(out _, out int height);
                s.spriteAlignment = (int)SpriteAlignment.Custom;
                s.spritePivot = new Vector2(0.5f, PivotAboveFeetPx / height);
            }
            ti.SetTextureSettings(s);
            if (ti.assetPath != CursorPng) return;
            // kurzor pro Cursor.SetCursor musí být čitelná textura, ne sprite
            ti.textureType = TextureImporterType.Cursor;
            ti.isReadable = true;
        }

        /// <summary>
        /// Naimportuje list dlaždic rozřezaný na čtverce a vrátí jeho sprity. Jmenují se Soubor_N, N po řádcích od levého horního rohu.
        /// Při opakovaném importu si sprity nechají své ID, takže odkazy z dlaždic přežijí i přemalování PNG.
        /// </summary>
        public static Sprite[] ImportSheet(string path)
        {
            int cell = Sheets[path];
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            Apply(ti);
            ti.spriteImportMode = SpriteImportMode.Multiple;
            ti.GetSourceTextureWidthAndHeight(out int w, out int h);
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var data = factory.GetSpriteEditorDataProviderFromObject(ti);
            data.InitSpriteEditorDataProvider();
            var ids = data.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
            string file = Path.GetFileNameWithoutExtension(path);
            var rects = new List<SpriteRect>();
            for (int y = 0; y < h / cell; y++)
                for (int x = 0; x < w / cell; x++)
                {
                    string name = file + "_" + rects.Count;
                    rects.Add(new SpriteRect
                    {
                        name = name, alignment = SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f),
                        rect = new Rect(x * cell, h - (y + 1) * cell, cell, cell),
                        spriteID = ids.TryGetValue(name, out var id) ? id : GUID.Generate(),
                    });
                }
            data.SetSpriteRects(rects.ToArray());
            data.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            data.Apply();
            ti.SaveAndReimport();
            var byName = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
            return rects.Select(r => byName[r.name]).ToArray();
        }

        [MenuItem("TFC/Art/Import placeholders and build game config")]
        public static void ImportAndAssign()
        {
            AssetDatabase.Refresh();
            // Vynutit nastavení u všech PNG z manifestu (i když už byla importována s výchozím nastavením).
            foreach (var line in File.ReadAllLines(ManifestPath))
            {
                var t = line.Trim().Trim(',').Trim('"');
                if (!t.EndsWith(".png")) continue;
                if (Sheets.ContainsKey(t)) ImportSheet(t);
                else if (AssetImporter.GetAtPath(t) is TextureImporter ti) { Apply(ti); ti.SaveAndReimport(); }
            }
            AssignEnemySprites();
            AssignItemIcons();
            BuildGameConfig();
            BuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[ArtTools] hotovo");
        }

        private static Sprite S(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite sp) { s = sp; break; }
            if (s == null) Debug.LogWarning("[ArtTools] chybí sprite " + path);
            return s;
        }

        private static void SetObj(Object target, string field, Object value, bool onlyIfEmpty)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning("[ArtTools] pole " + field + " neexistuje na " + target.name); return; }
            if (onlyIfEmpty && p.objectReferenceValue != null) return;
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void AssignEnemySprites()
        {
            const string e = "Assets/Textury/Nepřátelé/";
            var map = new (string asset, string png)[]
            {
                ("Bat", "Bat.png"), ("Snake", "Snake.png"), ("Dog", "Dog.png"), ("Toad", "Toad.png"), ("MotherOfSpiders", "MotherOfSpiders.png"),
            };
            foreach (var (asset, png) in map)
            {
                var def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/" + asset + ".asset");
                if (def != null) SetObj(def, "sprite", S(e + png), true);
            }
        }

        private static void AssignItemIcons()
        {
            const string i = "Assets/Textury/Items/";
            var map = new (string asset, string png)[]
            {
                ("Bread", "Bread.png"), ("Rusk", "Rusk.png"), ("RawMeat", "RawMeat.png"), ("LeatherCap", "LeatherCap.png"),
                ("PatchedVest", "PatchedVest.png"), ("PatchedTrousers", "PatchedTrousers.png"), ("HandAxe", "HandAxe.png"),
            };
            foreach (var (asset, png) in map)
            {
                var def = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/" + asset + ".asset");
                if (def != null) SetObj(def, "icon", S(i + png), true);
            }
        }

        /// <summary>Jen GameConfig (po přidání nového spritu), bez scén. I z příkazové řádky: -executeMethod TFC.EditorTools.ArtTools.RefreshGameConfig</summary>
        [MenuItem("TFC/Art/Refresh game config")]
        public static void RefreshGameConfig() => BuildGameConfig();

        public static GameConfig BuildGameConfig()
        {
            const string path = "Assets/Data/GameConfig.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>(path);
            if (cfg == null) { cfg = ScriptableObject.CreateInstance<GameConfig>(); AssetDatabase.CreateAsset(cfg, path); }
            T L<T>(string p) where T : Object => AssetDatabase.LoadAssetAtPath<T>(p);
            cfg.characters = new[] { L<PlayerDefinition>("Assets/Data/Player.asset"), L<PlayerDefinition>("Assets/Data/Characters/Knight.asset"),
                L<PlayerDefinition>("Assets/Data/Characters/Mage.asset"), L<PlayerDefinition>("Assets/Data/Characters/Archer.asset") };
            cfg.hunger = L<HungerConfig>("Assets/Data/HungerConfig.asset");
            cfg.skills = L<SkillConfig>("Assets/Data/SkillConfig.asset");
            cfg.status = L<StatusEffectConfig>("Assets/Data/StatusEffects.asset");
            cfg.shop = L<ShopConfig>("Assets/Data/ShopConfig.asset");
            cfg.catalog = L<ItemCatalog>("Assets/Data/ItemCatalog.asset");
            cfg.runes = L<RuneConfig>("Assets/Data/RuneConfig.asset");
            cfg.village = L<VillageConfig>("Assets/Data/VillageConfig.asset");
            cfg.difficulty = L<DifficultyConfig>("Assets/Data/DifficultyConfig.asset");
            cfg.traps = L<TrapConfig>("Assets/Data/TrapConfig.asset");
            cfg.throne = L<ThroneConfig>("Assets/Data/ThroneConfig.asset");
            cfg.story = L<StoryConfig>("Assets/Data/StoryConfig.asset");
            cfg.rawMeat = L<ItemDefinition>("Assets/Data/Items/RawMeat.asset");
            cfg.cookedMeat = L<ItemDefinition>("Assets/Data/Items/CookedMeat.asset");
            cfg.font = L<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/Silkscreen-Regular SDF.asset");
            cfg.floors = AssetDatabase.FindAssets("t:FloorConfig", new[] { "Assets/Data/Floors" }).Select(AssetDatabase.GUIDToAssetPath).Select(L<FloorConfig>).OrderBy(f => f.Floor).ToArray();
            const string t = "Assets/Textury/";
            cfg.art = new GameArt
            {
                slash = S(t + "MVP/Slash.png"), pixel = S(t + "MVP/Pixel.png"), exitArrow = S(t + "MVP/ExitArrow.png"),
                rubble = S(t + "Dungeon/Rubble.png"),
                dungeonWell = S(t + "Dungeon/DungeonWell.png"),
                spikesDown = S(t + "Dungeon/SpikesDown.png"), spikesUp = S(t + "Dungeon/SpikesUp.png"), pit = S(t + "Dungeon/Pit.png"), dartHole = S(t + "Dungeon/DartHole.png"),
                chasm = S(t + "Dungeon/Chasm.png"), chasmEdge = S(t + "Dungeon/ChasmEdge.png"), crackedCell = S(t + "Dungeon/CrackedCell.png"), boneSpikes = S(t + "Dungeon/BoneSpikes.png"),
                risenRock = S(t + "Dungeon/RisenRock.png"), throne = S(t + "Dungeon/Throne.png"), skullBolt = S(t + "Nepřátelé/SkullBolt.png"),
                diary = S(t + "Dungeon/Diary.png"),
                introTeachers = new[] { "Thief", "Knight", "Mage", "Archer" }.Select(n => S(t + "Story/Teacher_" + n + ".png")).ToArray(),
                introDark = new[] { "Thief", "Knight", "Mage", "Archer" }.Select(n => S(t + "Story/Dark_" + n + ".png")).ToArray(),
                endingMorning = new[] { "Thief", "Knight", "Mage", "Archer" }.Select(n => S(t + "Story/End_Morning_" + n + ".png")).ToArray(),
                introPanels = new[] { "Teacher_Thief", "House", "Ring", "Dark_Thief" }.Select(n => S(t + "Story/" + n + ".png")).ToArray(),
                endingPanels = new[] { "End_Fall", "End_Rest", "End_Morning_Thief", "End_Village", "End_Well" }.Select(n => S(t + "Story/" + n + ".png")).ToArray(),
                zone = S(t + "MVP/Zone.png"), smoke = S(t + "MVP/Smoke.png"), throwingKnife = S(t + "Nepřátelé/ThrowingKnife.png"), commanderShield = S(t + "Nepřátelé/CommanderShield.png"),
                crystal = S(t + "Nepřátelé/Crystal.png"), crystalBroken = S(t + "Nepřátelé/Crystal_Broken.png"), torchLit = S(t + "Dungeon/TorchLit.png"), torchOut = S(t + "Dungeon/TorchOut.png"),
                impMark = S(t + "Nepřátelé/ImpMark.png"), wormTrail = S(t + "Nepřátelé/WormTrail.png"), curse = S(t + "UI/Status_Curse.png"), unlit = UnlitMaterial(),
                chestClosed = S(t + "Truhla_Zavrena.png"), chestOpen = S(t + "Truhla_Otevrena.png"), coin = S(t + "Items/Coin.png"),
                webProjectile = S(t + "Nepřátelé/WebProjectile.png"), webZone = S(t + "Nepřátelé/WebZone.png"),
                telegraphMark = S(t + "Nepřátelé/TelegraphMark.png"), tongue = S(t + "Nepřátelé/Toad_Tongue.png"),
                playerShield = Enumerable.Range(0, 3).Select(n => S(t + "MVP/PlayerShield" + n + ".png")).ToArray(),
                skeletonShield = S(t + "Nepřátelé/SkeletonShield.png"), arrow = S(t + "Nepřátelé/Arrow.png"), bones = S(t + "Nepřátelé/Bones.png"),
                skeletonSword = S(t + "Nepřátelé/SkeletonSword.png"), gravediggerShovel = S(t + "Nepřátelé/GravediggerShovel.png"),
                golemArm = S(t + "Nepřátelé/GolemArm.png"),
                urn = S(t + "Nepřátelé/Urn.png"), urnBroken = S(t + "Nepřátelé/Urn_Broken.png"),
                villageBackground = S(t + "Village/VillageBackground.png"), villageWell = S(t + "Village/VillageWell.png"),
                cellarEntrance = S(t + "Village/CellarEntrance.png"), martin = S(t + "Village/Martin.png"), runesmith = S(t + "Village/Runesmith.png"),
                stallFront = S(t + "Village/StallFront.png"),
                shopPanel = S(t + "UI/ShopPanel.png"), hungerIcon = S(t + "UI/HungerIcon.png"),
                skillMelee = S(t + "UI/Skill_Melee.png"), skillDefense = S(t + "UI/Skill_Defense.png"),
                skillWalking = S(t + "UI/Skill_Walking.png"), skillLooting = S(t + "UI/Skill_Looting.png"),
                statusPoison = S(t + "UI/Status_Poison.png"), statusSlow = S(t + "UI/Status_Slow.png"), hotbar = S(t + "UI/Hotbar.png"),
                inventoryFrame = S(t + "UI/Hrac_INV.png"), chestFrame = S(t + "UI/Chest_INV.png"),
                mouseLeft = S(t + "UI/MouseLeft.png"), mouseWheel = S(t + "UI/MouseWheel.png"), ring = S(t + "UI/Ring.png"),
                skillRanged = S(t + "UI/Skill_Ranged.png"), skillMagic = S(t + "UI/Skill_Magic.png"), mouseRight = S(t + "UI/MouseRight.png"),
                touchUse = S(t + "UI/Touch_Use.png"), touchPause = S(t + "UI/Touch_Pause.png"), touchAbilities = S(t + "UI/Touch_Abilities.png"), touchMap = S(t + "UI/Touch_Map.png"), touchClose = S(t + "UI/Touch_Close.png"),
                magicBolt = S(t + "MVP/MagicBolt.png"), fireball = S(t + "MVP/Fireball.png"), lightning = S(t + "MVP/Lightning.png"),
                snare = S(t + "MVP/Snare.png"), iceTrap = S(t + "MVP/IceTrap.png"), crosshair = S(t + "MVP/Crosshair.png"),
                disenchanter = S(t + "Village/Disenchanter.png"), guard = S(t + "Village/Guard.png"),
                repairs = System.Enum.GetNames(typeof(TFC.Core.Repair)).Select(n => S(t + "UI/Repair_" + n + ".png")).ToArray(),
                material = S(t + "Items/Material.png"), plainClothes = S(t + "Items/PlainClothes.png"),
                yardBackground = S(t + "Village/YardBackground.png"), homeInterior = S(t + "Village/HomeInterior.png"), homeHouse = S(t + "Village/HomeHouse.png"),
                stallBack = S(t + "Village/StallBack.png"), nameBoard = S(t + "Village/NameBoard.png"),
                townHouses = Enumerable.Range(0, 6).Select(n => S(t + "Village/Town_House" + n + ".png")).ToArray(),
                townProps = System.Enum.GetNames(typeof(TownProp)).Select(n => S(t + "Village/Town_" + n + ".png")).ToArray(),
                townsfolk = Enumerable.Range(0, 10).Select(n => S(t + "Village/Folk_" + n + ".png")).ToArray(),
                chimneySmoke = S(t + "Village/Town_Smoke.png"), chatBubble = S(t + "Village/Town_Bubble.png"),
                houses = new[] { "Tracker", "Fence", "Knight", "Archer", "Mage", "Priest", "Runesmith", "Disenchanter" }.Select(n => S(t + "Village/House_" + n + ".png")).ToArray(),
                homeBroken = new[] { "Storage", "Bed", "Workshop" }.Select(n => S(t + "Village/Home_" + n + "0.png")).ToArray(),
                homeRepaired = new[] { "Storage", "Bed", "Workshop" }.Select(n => S(t + "Village/Home_" + n + "1.png")).ToArray(),
                specialists = new[] { "Tracker", "Fence", "OldKnight", "Bowman", "Mage", "Priest" }.Select(n => S(t + "Village/" + n + ".png")).ToArray(),
                cursor = L<Texture2D>(CursorPng),
            };
            FillEmptySounds(cfg.audio);
            cfg.dungeonTiles = LoadTileset();
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssets();
            var missing = cfg.MissingReferences();
            if (missing.Count > 0) Debug.LogWarning("[ArtTools] GameConfig má nevyplněno: " + string.Join(", ", missing));
            return cfg;
        }

        /// <summary>Jen prázdné sloty: zvuk, který tam někdo dal ručně, zůstane.</summary>
        private static void FillEmptySounds(AudioSlots a)
        {
            AudioClip C(AudioClip now, string file) => now != null ? now : AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Zvuky/" + file + ".wav");
            a.attack = C(a.attack, "Attack"); a.playerHurt = C(a.playerHurt, "PlayerHurt"); a.enemyHit = C(a.enemyHit, "EnemyHit"); a.enemyDeath = C(a.enemyDeath, "EnemyDeath");
            a.playerDeath = C(a.playerDeath, "PlayerDeath"); a.chestOpen = C(a.chestOpen, "ChestOpen"); a.wellUse = C(a.wellUse, "Well"); a.bossEngaged = C(a.bossEngaged, "BossStart");
            a.bossDefeated = C(a.bossDefeated, "BossDead"); a.levelUp = C(a.levelUp, "LevelUp"); a.ability = C(a.ability, "Ability"); a.eat = C(a.eat, "Eat"); a.drink = C(a.drink, "Drink");
            AudioClip Music(AudioClip now, string file)
            {
                if (now != null) return now;
                string at = "Assets/Hudba/" + file + ".wav";
                if (!(AssetImporter.GetAtPath(at) is AudioImporter imp)) return null;
                var set = imp.defaultSampleSettings;
                set.loadType = AudioClipLoadType.CompressedInMemory;
                set.compressionFormat = AudioCompressionFormat.Vorbis;
                set.quality = 0.7f;
                set.preloadAudioData = true;
                imp.defaultSampleSettings = set;
                imp.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<AudioClip>(at);
            }
            a.music = Music(a.music, "Zaklad"); a.musicMelody = Music(a.musicMelody, "Melodie");
            a.stairs = C(a.stairs, "Stairs"); a.learn = C(a.learn, "Learn"); a.shatter = C(a.shatter, "Break"); a.diary = C(a.diary, "Diary");
        }

        /// <summary>Uložený materiál, ne Shader.Find za běhu: do buildu se shader dostane, jen když na něj něco odkazuje.</summary>
        private static Material UnlitMaterial()
        {
            const string path = "Assets/Data/SpriteUnlit.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>Dlaždice z Tobiasovy tilemapy seřazené podle čísla na konci názvu (netilemap_cesta-rozborena 1_N).</summary>
        public static Sprite[] LoadTileset()
        {
            const string path = "Assets/Tilemaps/netilemap_cesta-rozborena 1.png";
            var res = new Sprite[TileIdx.Count];
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(o is Sprite sp)) continue;
                int us = sp.name.LastIndexOf('_');
                if (us >= 0 && int.TryParse(sp.name.Substring(us + 1), out int i) && i >= 0 && i < res.Length) res[i] = sp;
            }
            return res;
        }

        [MenuItem("TFC/Art/Build scenes")]
        public static void BuildScenes()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            if (cfg == null) { Debug.LogError("[ArtTools] GameConfig.asset nenalezen"); return; }
            EnsureBootstrap("Assets/Scenes/Village.unity", "VillageBootstrap", typeof(VillageBootstrap), cfg);
            EnsureBootstrap("Assets/Scenes/Dungeon.unity", "DungeonBootstrap", typeof(DungeonBootstrap), cfg);
            EnsureBootstrap("Assets/Scenes/Intro.unity", "Intro", typeof(IntroController), cfg);
            // Hlavní menu: převezme Tobiasovo tlačítko Play (to jediné volá SwitchScene), viz MainMenuController.
            EnsureBootstrap("Assets/Scenes/Uvodni_Obrazovka.unity", "MainMenu", typeof(MainMenuController), cfg, (scene, so) =>
            {
                var prop = so.FindProperty("playButton");
                if (prop.objectReferenceValue != null) return;
                var play = FindSceneSwitchButton(scene);
                if (play != null) prop.objectReferenceValue = play;
                else Debug.LogWarning("[ArtTools] V Uvodni_Obrazovka nenalezeno právě jedno tlačítko se SwitchScene; přiřaď Play(button) do MainMenu ručně.");
            });
        }

        /// <summary>Tlačítko, jehož akce v editoru volá SwitchScene (v menu je to jen Play). Vrací null, když jich není právě jedno.</summary>
        private static UnityEngine.UI.Button FindSceneSwitchButton(UnityEngine.SceneManagement.Scene scene)
        {
            UnityEngine.UI.Button found = null;
            int count = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var b in root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                    for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                        if (b.onClick.GetPersistentMethodName(i) == "SwitchScene") { found = b; count++; break; }
            return count == 1 ? found : null;
        }

        private static void EnsureBootstrap(string scenePath, string goName, System.Type type, GameConfig cfg,
            System.Action<UnityEngine.SceneManagement.Scene, SerializedObject> extra = null)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            // OpenScene(Single) uvolní nepoužívané assety, proto se config znovu načte až teď.
            cfg = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameObject go = null;
            foreach (var root in scene.GetRootGameObjects()) if (root.GetComponent(type) != null) go = root;
            if (go == null) { go = new GameObject(goName); go.AddComponent(type); }
            var so = new SerializedObject(go.GetComponent(type));
            so.FindProperty("config").objectReferenceValue = cfg;
            extra?.Invoke(scene, so);
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[ArtTools] " + goName + " config=" + (so.FindProperty("config").objectReferenceValue != null) + " cfg=" + (cfg != null));
            EditorUtility.SetDirty(go.GetComponent(type));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
