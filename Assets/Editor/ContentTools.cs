using System.Linq;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;

namespace TFC.EditorTools
{
    /// <summary>
    /// Obsah nad rámec MVP (TODO 17 a 18): postavy, předměty, nepřátelé, patra a vrstvy kobky. Čísla v tabulkách jsou předběžná (v B3 nejsou)
    /// a platí jen při založení assetu; doladěný asset skript nepřepíše. Odkazy mezi assety (vrstva patra, katalog předmětů) srovná vždycky.
    /// Z příkazové řádky: -executeMethod TFC.EditorTools.ContentTools.BuildAll
    /// </summary>
    public static class ContentTools
    {
        private const string Items = "Assets/Data/Items/", Enemies = "Assets/Data/Enemies/", Floors = "Assets/Data/Floors/", Loot = "Assets/Data/Loot/",
            Layers = "Assets/Data/Layers/", Characters = "Assets/Data/Characters/", Art = "Assets/Textury/", EnemyArt = Art + "Nepřátelé/", ItemArt = Art + "Items/";

        [MenuItem("TFC/Content/Build all (characters, crypts, layers)")]
        public static void BuildAll()
        {
            BuildCharacters();
            BuildRunes();
            BuildCryptLoot();
            BuildCryptEnemies();
            EnemyPrefabTools.BuildEnemyPrefabs();
            RoomTools.BuildCryptRooms();
            BuildLayers();
            RefreshCatalog();
            ArtTools.BuildGameConfig();
            AssetDatabase.SaveAssets();
            AssetKit.WriteAllNumbers();
            Debug.Log("[ContentTools] hotovo");
        }

        private static Sprite Sprite(string path) => AssetKit.Load<Sprite>(path);
        private static ItemDefinition Item(string file) => AssetKit.Load<ItemDefinition>(Items + file + ".asset");
        private static EnemyDefinition Enemy(string file) => AssetKit.Load<EnemyDefinition>(Enemies + file + ".asset");

        // ---------------- postavy (A4) ----------------

        private static void BuildCharacters()
        {
            // zloděj: čísla z B3 (20 HP, rychlost 5) už v assetu jsou, doplní se jen to, co dřív drželo GameConfig
            var thief = AssetKit.Load<PlayerDefinition>("Assets/Data/Player.asset");
            if (thief.StartingItems.Count == 0)
                AssetKit.Set(thief, ("id", "thief"), ("className", "Thief"), ("description", "Quick on his feet. Starts with a dagger."),
                    ("spriteRight", Sprite(Art + "zlodej/SR.png")), ("spriteLeft", Sprite(Art + "zlodej/SL.png")), ("startingItems", new[] { Item("Dagger") }));

            AssetKit.Ensure<ItemDefinition>(Items + "OldSword.asset", ("id", "old_sword"), ("displayName", "Old Sword"), ("icon", Sprite(ItemArt + "OldSword.png")),
                ("type", ItemType.Weapon), ("origin", ItemOrigin.Village), ("damage", 2));
            AssetKit.Ensure<PlayerDefinition>(Characters + "Knight.asset", ("id", "knight"), ("displayName", ""), ("className", "Knight"),
                ("description", "Lasts longer in a fight, but walks slower. Starts with an old sword."), ("maxHp", 24), ("moveSpeed", 4.25f), ("baseDefense", 1),
                ("spriteRight", Sprite(Art + "rytir/KR.png")), ("spriteLeft", Sprite(Art + "rytir/KL.png")), ("startingItems", new[] { Item("OldSword") }),
                ("introFirstPage", "Your commander never taught you much. How to hold a sword, how to take a blow, how to march until you drop.\n\nOn your last day, he pressed an old map into your hand."));
        }

        // ---------------- runy (A8) ----------------

        private const string RuneItems = Items + "Runes/";

        private static void BuildRunes()
        {
            AssetKit.Ensure<RuneConfig>("Assets/Data/RuneConfig.asset");
            foreach (RuneKind kind in System.Enum.GetValues(typeof(RuneKind)))
                for (int tier = 1; tier <= Rune.MaxTier; tier++)
                    AssetKit.Ensure<ItemDefinition>(RuneItems + kind + tier + ".asset", ("id", "rune_" + new Rune(kind, tier).Code), ("displayName", kind + " Rune"),
                        ("icon", Sprite(ItemArt + "Rune_" + kind + tier + ".png")), ("type", ItemType.Rune), ("rarity", Rarity.Rare), ("origin", ItemOrigin.Dungeon),
                        ("runeKind", kind), ("runeTier", tier));
        }

        // ---------------- The Elven Crypts (A6) ----------------

        private static ItemDefinition Gear(string file, string id, string name, ItemType type, GearSlot slot, Rarity rarity, float damage, float defense, int runeSlots) =>
            AssetKit.Ensure<ItemDefinition>(Items + file + ".asset", ("id", id), ("displayName", name), ("icon", Sprite(ItemArt + file + ".png")), ("type", type),
                ("gearSlot", slot), ("rarity", rarity), ("origin", ItemOrigin.Dungeon), ("damage", damage), ("defense", defense), ("runeSlots", runeSlots));

        private static void BuildCryptLoot()
        {
            // slabší než lektvar od Martina (10), stejně jako jídlo z truhel je méně výživné (A5); po smrti zmizí jako každá věc z kobky
            var potion = AssetKit.Ensure<ItemDefinition>(Items + "DustyPotion.asset", ("id", "dusty_potion"), ("displayName", "Dusty Potion"), ("icon", Sprite(ItemArt + "DustyPotion.png")),
                ("type", ItemType.Consumable), ("origin", ItemOrigin.Dungeon), ("healAmount", 7));
            // kostlivci maso nemají a hlad je tu skoro dvakrát rychlejší než na prvním patře, proto jídlo padá nejčastěji (opakování v poolu = váha)
            var bread = AssetKit.Ensure<ItemDefinition>(Items + "ElvenBread.asset", ("id", "elven_bread"), ("displayName", "Elven Bread"), ("icon", Sprite(ItemArt + "ElvenBread.png")),
                ("type", ItemType.Food), ("origin", ItemOrigin.Dungeon), ("nutrition", 30));
            var pool = new[]
            {
                bread, bread, bread, potion, potion,
                Gear("ElvenBlade", "elven_blade", "Elven Blade", ItemType.Weapon, GearSlot.None, Rarity.Rare, 4, 0, 3),
                Gear("ElvenHelm", "elven_helm", "Elven Helm", ItemType.Gear, GearSlot.Head, Rarity.Common, 0, 2, 2),
                Gear("ElvenMail", "elven_mail", "Elven Mail", ItemType.Gear, GearSlot.Body, Rarity.Rare, 0, 3, 3),
                Gear("ElvenGreaves", "elven_greaves", "Elven Greaves", ItemType.Gear, GearSlot.Legs, Rarity.Common, 0, 2, 2),
            };
            AssetKit.Ensure<LootTableDefinition>(Loot + "CryptLoot.asset", ("pool", pool), ("minItems", 1), ("maxItems", 2), ("coinChance", 0.4f), ("coinMin", 4), ("coinMax", 10),
                ("finds", System.Enum.GetValues(typeof(RuneKind)).Cast<RuneKind>().Select(k => AssetKit.Load<ItemDefinition>(RuneItems + k + "1.asset")).ToArray()), ("findChance", 0.3f));
        }

        private static EnemyDefinition CryptEnemy(string file, string id, string name, EnemyBehavior behavior, params (string field, object value)[] numbers) =>
            AssetKit.Ensure<EnemyDefinition>(Enemies + file + ".asset", new (string, object)[]
                { ("id", id), ("displayName", name), ("behavior", behavior), ("sprite", Sprite(EnemyArt + file + ".png")) }.Concat(numbers).ToArray());

        /// <summary>Základní čísla; HP, poškození a štít se jako ve sklepě násobí 1,2 za patro, takže na patře 5 platí zhruba dvojnásobek.</summary>
        private static void BuildCryptEnemies()
        {
            var soldier = CryptEnemy("SkeletonSoldier", "skeleton_soldier", "Skeleton Soldier", EnemyBehavior.Shielded, ("maxHp", 8), ("dmg", 3), ("xp", 5), ("speed", 2.2f),
                ("attackSpeed", 1.4f), ("attackRange", 0.6f), ("chaseRange", 9), ("attackWindup", 0.5f), ("shieldHp", 4), ("shieldArc", 140), ("turnSpeed", 90), ("packMax", 2), ("leavesBones", true));
            var archer = CryptEnemy("SkeletonArcher", "skeleton_archer", "Skeleton Archer", EnemyBehavior.Archer, ("maxHp", 5), ("dmg", 2.5f), ("xp", 5), ("speed", 2),
                ("attackSpeed", 2), ("attackRange", 0.3f), ("chaseRange", 11), ("attackWindup", 0.7f), ("keepDistanceMin", 3.5f), ("keepDistanceMax", 7), ("shotCooldown", 1.8f), ("shotSpeed", 9), ("leavesBones", true));
            var small = CryptEnemy("SmallSlime", "small_slime", "Small Slime", EnemyBehavior.Pack, ("maxHp", 3), ("dmg", 1), ("xp", 1), ("speed", 3.2f),
                ("attackSpeed", 1), ("attackRange", 0.2f), ("chaseRange", 14), ("bodyRadius", 0.45f));
            CryptEnemy("Slime", "slime", "Slime", EnemyBehavior.Splitter, ("maxHp", 7), ("dmg", 2), ("xp", 3), ("speed", 2.2f),
                ("attackSpeed", 1.2f), ("attackRange", 0.25f), ("chaseRange", 9), ("splitInto", small), ("splitCount", 2), ("packMax", 2));
            CryptEnemy("Ghost", "ghost", "Ghost", EnemyBehavior.Phaser, ("maxHp", 6), ("dmg", 3), ("xp", 6), ("speed", 2),
                ("attackSpeed", 1.6f), ("attackRange", 0.4f), ("chaseRange", 30), ("attackWindup", 0.6f), ("etherealDamage", 0.5f), ("solidTime", 1));
            CryptEnemy("Gravedigger", "gravedigger", "Gravedigger", EnemyBehavior.Reviver, ("maxHp", 7), ("dmg", 2), ("xp", 7), ("speed", 1.8f),
                ("attackSpeed", 1.5f), ("attackRange", 0.4f), ("chaseRange", 9), ("reviveRange", 2.5f), ("reviveTime", 2), ("reviveCooldown", 4), ("reviveHpFraction", 0.5f),
                ("maxPerFloor", 1), ("companions", new[] { soldier, archer }));
            CryptEnemy("Mimic", "mimic", "Mimic", EnemyBehavior.Mimic, ("maxHp", 11), ("dmg", 4), ("xp", 8), ("speed", 3.4f),
                ("attackSpeed", 1.2f), ("attackRange", 0.3f), ("chaseRange", 14), ("ambushRange", 1.2f), ("maxPerFloor", 1));
            CryptEnemy("BoneKnight", "bone_knight", "Bone Knight", EnemyBehavior.BoneKnight, ("maxHp", 260), ("dmg", 12), ("xp", 80), ("speed", 1.8f), ("scalesWithFloor", false),
                ("attackSpeed", 1.8f), ("attackRange", 1.5f), ("chaseRange", 14), ("bodyRadius", 1), ("attackWindup", 0.7f),
                ("telegraphTime", 0.8f), ("chargeDuration", 1), ("stunTime", 1.5f), ("idleTime", 5), ("chargeSpeed", 10), ("aimLockTime", 0.35f), ("chargeDistance", 3.5f),
                ("reviveTime", 6), ("reviveHpFraction", 0.5f), ("urnHp", 8));
        }

        /// <summary>Patra krypt: první tři druhy, na dalším patře dva nové, na třetím všichni (stejně jako ve sklepě), pak boss.</summary>
        private static void BuildLayers()
        {
            var first = new[] { Enemy("SkeletonSoldier"), Enemy("SkeletonArcher"), Enemy("Slime") };
            var second = first.Concat(new[] { Enemy("Ghost"), Enemy("Gravedigger") }).ToArray();
            var third = second.Concat(new[] { Enemy("Mimic") }).ToArray();
            // hlad by s +20 % za patro (B3) byl na patře 7 třikrát rychlejší než na prvním a jídla by se nedalo unést dost, proto dál roste pomaleji
            Floor(5, first, 1.8f, false);
            Floor(6, second, 1.9f, true);
            Floor(7, third, 2.0f, false);
            AssetKit.Ensure<FloorConfig>(Floors + "FloorBoneKnight.asset", ("floor", 8), ("isBossFloor", true), ("enemyPool", new[] { Enemy("BoneKnight") }),
                ("minEnemies", 1), ("maxEnemies", 1), ("hungerMultiplier", 2.1f), ("hasWell", false), ("chestCount", 0));

            var cellar = AssetKit.Ensure<LayerConfig>(Layers + "Cellar.asset", ("id", "cellar"), ("displayName", "The Cellar"),
                ("rooms", AssetKit.Load<RoomSet>(RoomTools.RoomSetPath)), ("chestLoot", AssetKit.Load<LootTableDefinition>(Loot + "ChestLoot.asset")));
            var crypts = AssetKit.Ensure<LayerConfig>(Layers + "Crypts.asset", ("id", "crypts"), ("displayName", "The Elven Crypts"),
                ("rooms", AssetKit.Load<RoomSet>(RoomTools.CryptSetPath)), ("chestLoot", AssetKit.Load<LootTableDefinition>(Loot + "CryptLoot.asset")));
            foreach (var f in new[] { "Floor1", "Floor2", "Floor3", "FloorBoss" }) SetLayer(f, cellar);
            foreach (var f in new[] { "Floor5", "Floor6", "Floor7", "FloorBoneKnight" }) SetLayer(f, crypts);
        }

        private static void Floor(int number, EnemyDefinition[] pool, float hunger, bool well) =>
            AssetKit.Ensure<FloorConfig>(Floors + "Floor" + number + ".asset", ("floor", number), ("enemyPool", pool), ("minEnemies", 6), ("maxEnemies", 10),
                ("hungerMultiplier", hunger), ("hasWell", well), ("chestCount", 3));

        private static void SetLayer(string floor, LayerConfig layer)
        {
            var f = AssetKit.Load<FloorConfig>(Floors + floor + ".asset");
            if (f.Layer != layer) AssetKit.Set(f, ("layer", layer));
        }

        /// <summary>Katalog pro načítání uložené hry musí znát každý předmět ze složky Items.</summary>
        [MenuItem("TFC/Content/Refresh item catalog")]
        public static void RefreshCatalog()
        {
            var catalog = AssetKit.Load<ItemCatalog>("Assets/Data/ItemCatalog.asset");
            var all = AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/Data/Items" }).Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<ItemDefinition>).ToList();
            var missing = all.Where(i => !catalog.Items.Contains(i)).OrderBy(i => i.Id, System.StringComparer.Ordinal).ToList();
            if (missing.Count == 0) return;
            AssetKit.Set(catalog, ("items", catalog.Items.Where(i => i != null).Concat(missing).ToArray()));
            Debug.Log("[ContentTools] do katalogu přidáno: " + string.Join(", ", missing.Select(i => i.Id)));
        }
    }
}
