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
            BuildAbilities();
            BuildCharacters();
            BuildRunes();
            BuildCryptLoot();
            BuildRangedClasses();
            BuildVillage();
            BuildCryptEnemies();
            BuildChapelLoot();
            BuildChapelEnemies();
            BuildTeachers();
            BuildDarkLord();
            StoryTools.Build();
            EnemyPrefabTools.BuildEnemyPrefabs();
            RoomTools.BuildCryptRooms();
            RoomTools.BuildChapelRooms();
            RoomTools.BuildThroneRoom();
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

        // ---------------- vesnice (A7) ----------------

        /// <summary>Čísla oprav, podezření a krádeží jsou výchozí hodnoty VillageConfig; váhy předmětů se doplní jen tam, kde je ještě výchozí 1.</summary>
        private static void BuildVillage()
        {
            AssetKit.Ensure<VillageConfig>("Assets/Data/VillageConfig.asset");
            foreach (var guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { Items.TrimEnd('/') }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item.Weight != 1f) continue;
                float weight = item.Type == ItemType.Weapon ? (item.Rarity == Rarity.Rare ? 4f : 2f)
                    : item.Type == ItemType.Gear ? (item.GearSlot == GearSlot.Body ? 4f : item.GearSlot == GearSlot.Legs ? 3f : 2f) + (item.Defense >= 2f ? 1f : 0f) : 0.5f;
                AssetKit.Set(item, ("weight", weight));
            }
        }

        // ---------------- schopnosti (A8) ----------------

        private const string AbilityAssets = "Assets/Data/Abilities/";
        private static AbilityDefinition Ability(AbilityId id) => AssetKit.Load<AbilityDefinition>(AbilityAssets + id + ".asset");

        /// <summary>
        /// Čísla na konci řádku: mana, přebití (s), síla, trvání (s), dosah. Síla je u útoků násobič poškození, u pasivních bonus nebo šance.
        /// Zvláštní význam: Dodge a Backstep: dosah = délka skoku, síla = jak dlouho po něm ještě chrání. Sprint: dosah = násobič hladu.
        /// Block: dosah = násobič rychlosti chůze, trvání = na jak dlouho útok kryt spustí. Bleeding a PoisonArrows: dosah = zranění za sekundu jako díl poškození zbraně.
        /// LayTrap: dosah = kolik pastí smí ležet. ChainLightning: trvání = kolik cílů. Fireball: trvání = hoření jako díl síly.
        /// IceTrap: trvání = zpomalení. Regeneration: trvání = po kolika sekundách přibude síla HP.
        /// </summary>
        private static void BuildAbilities()
        {
            void A(AbilityId id, string name, string text, AbilityKind kind, SkillId skill, SpecialistId teacher, int level, int price, bool cap,
                float mana, float cooldown, float power, float duration, float range) =>
                AssetKit.Ensure<AbilityDefinition>(AbilityAssets + id + ".asset", ("id", id.ToString()), ("displayName", name), ("description", text),
                    ("icon", Sprite(Art + "UI/Ability_" + id + ".png")), ("kind", kind), ("skill", skill), ("teacher", teacher), ("requiredLevel", level), ("price", price),
                    ("raisesCap", cap), ("manaCost", mana), ("cooldown", cooldown), ("power", power), ("duration", duration), ("range", range));

            A(AbilityId.Dodge, "Dodge", "A quick roll. Nothing hits you while you roll.", AbilityKind.Press, SkillId.Walking, SpecialistId.Tracker, 10, 30, true, 0, 1.6f, 0.1f, 0.18f, 2.4f);
            A(AbilityId.Sprint, "Sprint", "Hold to run faster. You get hungry sooner.", AbilityKind.Hold, SkillId.Walking, SpecialistId.Tracker, 20, 110, true, 0, 0, 0.45f, 0, 2.5f);
            A(AbilityId.Orientation, "Orientation", "The map shows the whole floor and the stairs down.", AbilityKind.Passive, SkillId.Walking, SpecialistId.Tracker, 3, 18, false, 0, 0, 1, 0, 0);
            A(AbilityId.SilentStep, "Silent Step", "Monsters notice you from half the distance.", AbilityKind.Passive, SkillId.Walking, SpecialistId.Tracker, 5, 25, false, 0, 0, 0.45f, 0, 0);
            A(AbilityId.Endurance, "Endurance", "You get hungry a quarter slower.", AbilityKind.Passive, SkillId.Walking, SpecialistId.Tracker, 7, 30, false, 0, 0, 0.25f, 0, 0);
            A(AbilityId.LightFoot, "Light Foot", "Webs and frost slow you much less.", AbilityKind.Passive, SkillId.Walking, SpecialistId.Tracker, 8, 30, false, 0, 0, 0.65f, 0, 0);
            A(AbilityId.ThiefsEye, "Thief's Eye", "Unopened chests show on the map. A red mark is a mimic.", AbilityKind.Passive, SkillId.Looting, SpecialistId.Fence, 10, 30, true, 0, 0, 1, 0, 0);
            A(AbilityId.LuckyHand, "Lucky Hand", "Chests often hold one more item.", AbilityKind.Passive, SkillId.Looting, SpecialistId.Fence, 20, 110, true, 0, 0, 0.6f, 0, 0);
            A(AbilityId.Butcher, "Butcher", "Animals drop meat almost twice as often.", AbilityKind.Passive, SkillId.Looting, SpecialistId.Fence, 3, 15, false, 0, 0, 0.8f, 0, 0);
            A(AbilityId.TrapDetector, "Trap Detector", "Traps glow, so you see them in time.", AbilityKind.Passive, SkillId.Looting, SpecialistId.Fence, 5, 20, false, 0, 0, 1, 0, 0);
            A(AbilityId.Lockpick, "Lockpick", "Opens locked chests. They hold more than the others.", AbilityKind.Passive, SkillId.Looting, SpecialistId.Fence, 6, 30, false, 0, 0, 1, 0, 0);
            A(AbilityId.Light, "Light", "A bright glow around you. Shadows cannot stand it.", AbilityKind.Press, SkillId.Magic, SpecialistId.Mage, 3, 15, false, 4, 1, 0, 45, 6);
            A(AbilityId.Pickpocket, "Pickpocket", "Stealing from Martin works much more often.", AbilityKind.Passive, SkillId.Looting, SpecialistId.Fence, 4, 20, false, 0, 0, 0.2f, 0, 0);
            A(AbilityId.HeavyStrike, "Heavy Strike", "Hits very hard and stops an attack in its windup. Miss, and you stagger.", AbilityKind.Press, SkillId.Melee, SpecialistId.Knight, 10, 30, true, 0, 3, 3.2f, 0.25f, 0.3f);
            A(AbilityId.Spin, "Spin", "Hits everyone around you.", AbilityKind.Press, SkillId.Melee, SpecialistId.Knight, 20, 110, true, 0, 4, 1.9f, 0, 0.5f);
            A(AbilityId.Bleeding, "Bleeding", "Some of your hits leave a bleeding wound.", AbilityKind.Passive, SkillId.Melee, SpecialistId.Knight, 3, 18, false, 0, 0, 0.3f, 0, 0.25f);
            A(AbilityId.ShieldBash, "Shield Bash", "Stuns whoever stands in front of you.", AbilityKind.Press, SkillId.Melee, SpecialistId.Knight, 5, 25, false, 0, 4, 0.8f, 1.2f, 1.8f);
            A(AbilityId.Counterattack, "Counterattack", "After you are hit, your next hit is much stronger.", AbilityKind.Passive, SkillId.Melee, SpecialistId.Knight, 7, 30, false, 0, 0, 0.6f, 2, 0);
            A(AbilityId.CritChance, "Critical Hits", "Your weapons sometimes hit half again as hard.", AbilityKind.Passive, SkillId.Melee, SpecialistId.Knight, 8, 35, false, 0, 0, 0.15f, 0, 0);
            A(AbilityId.CritBonus, "Deadly Hits", "Critical hits do twice the damage.", AbilityKind.Passive, SkillId.Melee, SpecialistId.Knight, 14, 70, false, 0, 0, 0.5f, 0, 0);
            A(AbilityId.Aiming, "Aiming", "Stand still for a moment and your arrows hit harder.", AbilityKind.Passive, SkillId.Ranged, SpecialistId.Archer, 10, 30, true, 0, 0, 0.4f, 0.5f, 0);
            A(AbilityId.PiercingShot, "Piercing Shot", "An arrow that flies through everyone in its way.", AbilityKind.Press, SkillId.Ranged, SpecialistId.Archer, 20, 110, true, 0, 3, 1.7f, 0, 0);
            A(AbilityId.Backstep, "Backstep", "Jump back from danger. Nothing hits you in the jump.", AbilityKind.Press, SkillId.Ranged, SpecialistId.Archer, 3, 18, false, 0, 2, 0.1f, 0.18f, 2.6f);
            A(AbilityId.LayTrap, "Lay Trap", "A snare that wounds and holds the first one to step in.", AbilityKind.Press, SkillId.Ranged, SpecialistId.Archer, 5, 25, false, 0, 5, 2, 2, 2);
            A(AbilityId.PoisonArrows, "Poison Arrows", "Some of your arrows are poisoned.", AbilityKind.Passive, SkillId.Ranged, SpecialistId.Archer, 7, 30, false, 0, 0, 0.35f, 0, 0.3f);
            A(AbilityId.DoubleShot, "Double Shot", "Sometimes you loose two arrows at once.", AbilityKind.Passive, SkillId.Ranged, SpecialistId.Archer, 8, 35, false, 0, 0, 0.25f, 0, 0);
            A(AbilityId.SecondSpell, "Thrifty Magic", "Your spells cost a quarter less mana.", AbilityKind.Passive, SkillId.Magic, SpecialistId.Mage, 10, 30, true, 0, 0, 0.25f, 0, 0);
            A(AbilityId.ChargedSpell, "Charged Spell", "After a pause, your next spell is much stronger.", AbilityKind.Passive, SkillId.Magic, SpecialistId.Mage, 20, 110, true, 0, 0, 0.6f, 4, 0);
            A(AbilityId.Cooking, "Cooking", "Raw meat is cooked before you eat it. It never makes you sick.", AbilityKind.Passive, SkillId.Magic, SpecialistId.Mage, 2, 15, false, 2, 0, 1, 0, 0);
            A(AbilityId.Fireball, "Fireball", "Explodes and sets monsters on fire.", AbilityKind.Press, SkillId.Magic, SpecialistId.Mage, 3, 20, false, 5, 1, 1.65f, 0.25f, 7);
            A(AbilityId.Heal, "Healing", "Gives you back some health.", AbilityKind.Press, SkillId.Magic, SpecialistId.Mage, 4, 25, false, 12, 6, 5, 0, 0);
            A(AbilityId.IceTrap, "Ice Trap", "Freezes the ground. Whoever steps in is hurt and slowed.", AbilityKind.Press, SkillId.Magic, SpecialistId.Mage, 6, 28, false, 6, 3, 1.6f, 0.5f, 1.8f);
            A(AbilityId.ChainLightning, "Chain Lightning", "Jumps from one monster to the next.", AbilityKind.Press, SkillId.Magic, SpecialistId.Mage, 8, 35, false, 7, 2, 1.7f, 4, 6);
            A(AbilityId.MagicShield, "Magic Shield", "Takes the next blows instead of you.", AbilityKind.Press, SkillId.Magic, SpecialistId.Mage, 7, 30, false, 10, 8, 8, 10, 0);
            A(AbilityId.Block, "Block", "Hold (tap on a phone): softens front hits, but you walk slowly. The shield can break.", AbilityKind.Hold, SkillId.Defense, SpecialistId.Knight, 10, 30, true, 0, 0, 0.8f, 0.35f, 0.5f);
            A(AbilityId.LastStand, "Last Stand", "Once per floor, a deadly blow leaves you alive.", AbilityKind.Passive, SkillId.Defense, SpecialistId.Priest, 20, 110, true, 0, 0, 1, 0, 0);
            A(AbilityId.Regeneration, "Regeneration", "You slowly heal in the dungeon.", AbilityKind.Passive, SkillId.Defense, SpecialistId.Priest, 4, 25, false, 0, 0, 1, 14, 0);
            A(AbilityId.PoisonResistance, "Poison Resistance", "Poison hurts you half as much.", AbilityKind.Passive, SkillId.Defense, SpecialistId.Priest, 5, 25, false, 0, 0, 0.5f, 0, 0);
            A(AbilityId.Thorns, "Thorns", "Whoever strikes you gets hurt too.", AbilityKind.Passive, SkillId.Defense, SpecialistId.Knight, 7, 30, false, 0, 0, 1, 0, 0);
            A(AbilityId.FirmStance, "Firm Stance", "You shake off stuns sooner.", AbilityKind.Passive, SkillId.Defense, SpecialistId.Knight, 6, 25, false, 0, 0, 0.6f, 0, 0);

            var skills = AssetKit.Load<SkillConfig>("Assets/Data/SkillConfig.asset");
            var all = AssetDatabase.FindAssets("t:AbilityDefinition", new[] { "Assets/Data/Abilities" }).Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<AbilityDefinition>).OrderBy(a => a.Teacher).ThenBy(a => a.Skill).ThenBy(a => a.RequiredLevel).ToArray();
            if (skills.Abilities.Count == 0) AssetKit.Set(skills, ("maxLevel", 30));
            if (!skills.Abilities.SequenceEqual(all)) AssetKit.Set(skills, ("abilities", all));
        }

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

        private static ItemDefinition Weapon(string file, string id, string name, ItemOrigin origin, WeaponKind kind, float damage, float cooldown, float range, int price, int runeSlots, Rarity rarity = Rarity.Common) =>
            AssetKit.Ensure<ItemDefinition>(Items + file + ".asset", ("id", id), ("displayName", name), ("icon", Sprite(ItemArt + file + ".png")), ("type", ItemType.Weapon),
                ("origin", origin), ("weaponKind", kind), ("damage", damage), ("attackCooldown", cooldown), ("range", range), ("buyPrice", price), ("runeSlots", runeSlots), ("rarity", rarity));

        /// <summary>Mág a lukostřelec, jejich zbraně a co která třída umí od začátku.</summary>
        private static void BuildRangedClasses()
        {
            var shortBow = Weapon("ShortBow", "short_bow", "Short Bow", ItemOrigin.Village, WeaponKind.Bow, 2, 0.7f, 6.5f, 0, 0);
            var huntingBow = Weapon("HuntingBow", "hunting_bow", "Hunting Bow", ItemOrigin.Village, WeaponKind.Bow, 3, 0.7f, 7, 40, 0);
            var elvenBow = Weapon("ElvenBow", "elven_bow", "Elven Bow", ItemOrigin.Dungeon, WeaponKind.Bow, 4, 0.65f, 7.5f, 0, 3, Rarity.Rare);
            var oldStaff = Weapon("OldStaff", "old_staff", "Old Staff", ItemOrigin.Village, WeaponKind.Staff, 2, 0.75f, 5.5f, 0, 0);
            var oakStaff = Weapon("OakStaff", "oak_staff", "Oak Staff", ItemOrigin.Village, WeaponKind.Staff, 3, 0.75f, 6, 40, 0);
            var elvenStaff = Weapon("ElvenStaff", "elven_staff", "Elven Staff", ItemOrigin.Dungeon, WeaponKind.Staff, 4, 0.7f, 6.5f, 0, 3, Rarity.Rare);
            AssetKit.Ensure<ItemDefinition>(Items + "CookedMeat.asset", ("id", "cooked_meat"), ("displayName", "Cooked Meat"), ("icon", Sprite(ItemArt + "CookedMeat.png")),
                ("type", ItemType.Food), ("origin", ItemOrigin.Dungeon), ("nutrition", 25));

            var shop = AssetKit.Load<ShopConfig>("Assets/Data/ShopConfig.asset");
            // zbraně neprodává Martin, ale specialisté (pořadí SpecialistId: stopař, překupník, rytíř, lukostřelec, mág, kněz)
            if (!shop.Weapons.Any()) AssetKit.Set(shop, ("specialistWeapons", new[] { null, Item("Dagger"), Item("HandAxe"), huntingBow, oakStaff, null }));
            var crypt = AssetKit.Load<LootTableDefinition>(Loot + "CryptLoot.asset");
            if (!crypt.Pool.Contains(elvenBow)) AssetKit.Set(crypt, ("pool", crypt.Pool.Concat(new[] { elvenBow, elvenStaff }).ToArray()));

            AssetKit.Ensure<PlayerDefinition>(Characters + "Mage.asset", ("id", "mage"), ("displayName", "Jake"), ("className", "Mage"),
                ("description", "Weak body, strong spells. Starts with a staff, Fireball and Cooking."), ("maxHp", 17), ("moveSpeed", 4.75f), ("baseDefense", 0), ("baseMana", 20), ("weapon", WeaponKind.Staff),
                ("spriteRight", Sprite(Art + "mag/R.png")), ("spriteLeft", Sprite(Art + "mag/L.png")), ("startingItems", new[] { oldStaff }),
                ("startingAbilities", new[] { Ability(AbilityId.Fireball), Ability(AbilityId.Cooking) }),
                ("introFirstPage", "The archmage taught you one spell and said the rest would come by itself. The other pupils only laughed.\n\nOn your last day, he pressed an old map into your hand."));
            AssetKit.Ensure<PlayerDefinition>(Characters + "Archer.asset", ("id", "archer"), ("displayName", ""), ("className", "Archer"),
                ("description", "Fast, and hits from afar. Starts with a short bow and Backstep."), ("maxHp", 18), ("moveSpeed", 5.4f), ("baseDefense", 0), ("baseMana", 10), ("weapon", WeaponKind.Bow),
                ("spriteRight", Sprite(Art + "lukostrelec/R.png")), ("spriteLeft", Sprite(Art + "lukostrelec/L.png")), ("startingItems", new[] { shortBow }),
                ("startingAbilities", new[] { Ability(AbilityId.Backstep) }),
                ("introFirstPage", "The master hunter showed you how to draw a bow. He never showed you what to do when the beast does not fall.\n\nOn your last day, he pressed an old map into your hand."));

            var thief = AssetKit.Load<PlayerDefinition>("Assets/Data/Player.asset");
            if (thief.StartingAbilities.Count == 0)
                AssetKit.Set(thief, ("startingAbilities", new[] { Ability(AbilityId.Dodge) }), ("trapDamage", 0.5f), ("stealBonus", 0.35f), ("description", "Quick on his feet. Starts with a dagger and Dodge."));
            var knight = AssetKit.Load<PlayerDefinition>(Characters + "Knight.asset");
            if (knight.StartingAbilities.Count == 0)
                AssetKit.Set(knight, ("startingAbilities", new[] { Ability(AbilityId.Block) }), ("baseMana", 8), ("description", "Tough, but walks slower. Starts with an old sword and Block."));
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
            var soldier = CryptEnemy("SkeletonSoldier", "skeleton_soldier", "Skeleton Soldier", EnemyBehavior.Shielded, ("maxHp", 10), ("dmg", 3.6f), ("xp", 5), ("speed", 2.2f),
                ("attackSpeed", 1.4f), ("attackRange", 0.6f), ("chaseRange", 9), ("attackWindup", 0.6f), ("shieldHp", 4), ("shieldArc", 140), ("turnSpeed", 90), ("packMax", 2), ("leavesBones", true));
            var archer = CryptEnemy("SkeletonArcher", "skeleton_archer", "Skeleton Archer", EnemyBehavior.Archer, ("maxHp", 6), ("dmg", 3), ("xp", 5), ("speed", 2),
                ("attackSpeed", 2), ("attackRange", 0.3f), ("chaseRange", 11), ("attackWindup", 0.7f), ("keepDistanceMin", 3.5f), ("keepDistanceMax", 7), ("shotCooldown", 1.8f), ("shotSpeed", 9), ("leavesBones", true));
            var small = CryptEnemy("SmallSlime", "small_slime", "Small Slime", EnemyBehavior.Pack, ("maxHp", 4), ("dmg", 1.2f), ("xp", 1), ("speed", 3.2f),
                ("attackSpeed", 1), ("attackRange", 0.2f), ("chaseRange", 14), ("bodyRadius", 0.45f));
            CryptEnemy("Slime", "slime", "Slime", EnemyBehavior.Splitter, ("maxHp", 9), ("dmg", 2.4f), ("xp", 3), ("speed", 2.2f),
                ("attackSpeed", 1.2f), ("attackRange", 0.25f), ("chaseRange", 9), ("splitInto", small), ("splitCount", 2), ("packMax", 2));
            CryptEnemy("Ghost", "ghost", "Ghost", EnemyBehavior.Phaser, ("maxHp", 6), ("dmg", 3), ("xp", 6), ("speed", 2),
                ("attackSpeed", 1.6f), ("attackRange", 0.4f), ("chaseRange", 30), ("attackWindup", 0.6f), ("etherealDamage", 0.5f), ("solidTime", 1));
            CryptEnemy("Gravedigger", "gravedigger", "Gravedigger", EnemyBehavior.Reviver, ("maxHp", 9), ("dmg", 2.4f), ("xp", 7), ("speed", 1.8f),
                ("attackSpeed", 1.5f), ("attackRange", 0.4f), ("chaseRange", 9), ("reviveRange", 0.9f), ("reviveTime", 2), ("reviveCooldown", 4), ("reviveHpFraction", 0.5f),
                ("maxPerFloor", 1), ("companions", new[] { soldier, archer }));
            CryptEnemy("Mimic", "mimic", "Mimic", EnemyBehavior.Mimic, ("maxHp", 14), ("dmg", 4.4f), ("xp", 8), ("speed", 3.4f),
                ("attackSpeed", 1.2f), ("attackRange", 0.3f), ("chaseRange", 14), ("ambushRange", 1.2f), ("maxPerFloor", 1));
            CryptEnemy("BoneKnight", "bone_knight", "Bone Knight", EnemyBehavior.BoneKnight, ("maxHp", 500), ("dmg", 13.5f), ("xp", 80), ("speed", 1.8f), ("scalesWithFloor", false),
                ("attackSpeed", 1.8f), ("attackRange", 1.5f), ("chaseRange", 14), ("bodyRadius", 1), ("attackWindup", 0.85f),
                ("telegraphTime", 0.8f), ("chargeDuration", 1), ("stunTime", 1.5f), ("idleTime", 5), ("chargeSpeed", 10), ("aimLockTime", 0.35f), ("chargeDistance", 3.5f),
                ("reviveTime", 6), ("reviveHpFraction", 0.5f), ("urnHp", 8));
        }

        // ---------------- The Shadow Chapel (A6) ----------------

        private static void BuildChapelLoot()
        {
            var vial = AssetKit.Ensure<ItemDefinition>(Items + "DarkVial.asset", ("id", "dark_vial"), ("displayName", "Dark Vial"), ("icon", Sprite(ItemArt + "DarkVial.png")),
                ("type", ItemType.Consumable), ("origin", ItemOrigin.Dungeon), ("healAmount", 11));
            var bread = AssetKit.Ensure<ItemDefinition>(Items + "BlackBread.asset", ("id", "black_bread"), ("displayName", "Black Bread"), ("icon", Sprite(ItemArt + "BlackBread.png")),
                ("type", ItemType.Food), ("origin", ItemOrigin.Dungeon), ("nutrition", 35));
            var pool = new[]
            {
                bread, bread, bread, vial, vial,
                Gear("ShadowBlade", "shadow_blade", "Shadow Blade", ItemType.Weapon, GearSlot.None, Rarity.Rare, 5.5f, 0, 3),
                Weapon("ShadowBow", "shadow_bow", "Shadow Bow", ItemOrigin.Dungeon, WeaponKind.Bow, 5.5f, 0.65f, 7.5f, 0, 3, Rarity.Rare),
                Weapon("ShadowStaff", "shadow_staff", "Shadow Staff", ItemOrigin.Dungeon, WeaponKind.Staff, 5.5f, 0.7f, 6.5f, 0, 3, Rarity.Rare),
                Gear("CultHood", "cult_hood", "Cult Hood", ItemType.Gear, GearSlot.Head, Rarity.Common, 0, 3, 2),
                Gear("CultMail", "cult_mail", "Cult Mail", ItemType.Gear, GearSlot.Body, Rarity.Rare, 0, 4.5f, 3),
                Gear("CultGreaves", "cult_greaves", "Cult Greaves", ItemType.Gear, GearSlot.Legs, Rarity.Common, 0, 3, 2),
            };
            AssetKit.Ensure<LootTableDefinition>(Loot + "ChapelLoot.asset", ("pool", pool), ("minItems", 1), ("maxItems", 2), ("coinChance", 0.45f), ("coinMin", 6), ("coinMax", 14),
                ("finds", System.Enum.GetValues(typeof(RuneKind)).Cast<RuneKind>().Select(k => AssetKit.Load<ItemDefinition>(RuneItems + k + "1.asset")).ToArray()), ("findChance", 0.4f));

            var lantern = AssetKit.Ensure<ItemDefinition>(Items + "Lantern.asset", ("id", "lantern"), ("displayName", "Lantern"), ("icon", Sprite(ItemArt + "Lantern.png")),
                ("type", ItemType.Tool), ("origin", ItemOrigin.Village), ("buyPrice", 30), ("lightRadius", 5), ("weight", 2));
            var shop = AssetKit.Load<ShopConfig>("Assets/Data/ShopConfig.asset");
            if (!shop.Stock.Contains(lantern)) AssetKit.Set(shop, ("stock", shop.Stock.Concat(new[] { lantern }).ToArray()));
        }

        /// <summary>Čtyři učitelé (A6). Čísla se s patrem nenásobí; na obtížnosti ano.</summary>
        private static void BuildTeachers()
        {
            var dog = CryptEnemy("HuntingDog", "hunting_dog", "Hunting Dog", EnemyBehavior.Charger, ("maxHp", 45), ("dmg", 11), ("xp", 0), ("speed", 2.6f), ("scalesWithFloor", false),
                ("attackSpeed", 1), ("attackRange", 0.3f), ("chaseRange", 30), ("telegraphTime", 0.7f), ("chargeDuration", 0.8f), ("stunTime", 1.4f), ("idleTime", 1.4f), ("chargeSpeed", 9));
            var copy = CryptEnemy("Decoy", "decoy", "Decoy", EnemyBehavior.Lurker, ("maxHp", 1), ("dmg", 9), ("xp", 0), ("speed", 2.8f), ("scalesWithFloor", false),
                ("attackSpeed", 1.6f), ("attackRange", 0.6f), ("chaseRange", 30), ("attackWindup", 0.6f), ("keepDistanceMax", 3), ("sprite", Sprite(EnemyArt + "Guildmaster.png")));
            Teacher("Archmage", "archmage", "Archmage", EnemyBehavior.Archmage, "Characters/Mage", ("maxHp", 280), ("dmg", 13), ("speed", 1.9f), ("attackWindup", 0.6f), ("shotCooldown", 1.5f), ("shotSpeed", 8),
                ("keepDistanceMin", 3), ("keepDistanceMax", 7), ("zoneRadius", 1.35f), ("zoneDelay", 1.1f), ("zoneCount", 5), ("zoneDamage", 1.1f), ("urnHp", 14), ("props", 2));
            Teacher("Commander", "commander", "Commander", EnemyBehavior.Commander, "Characters/Knight", ("maxHp", 370), ("dmg", 17.5f), ("speed", 2.1f), ("attackSpeed", 1.2f), ("attackRange", 1.2f), ("bodyRadius", 0.8f),
                ("attackWindup", 0.65f), ("telegraphTime", 0.9f), ("chargeSpeed", 16), ("stunTime", 1.8f), ("shieldArc", 150), ("turnSpeed", 65), ("moveTime", 4), ("zoneRadius", 2.4f), ("zoneDelay", 1), ("zoneDamage", 1.05f));
            Teacher("Huntmaster", "huntmaster", "Master Hunter", EnemyBehavior.Huntmaster, "Characters/Archer", ("maxHp", 275), ("dmg", 15), ("speed", 2.4f), ("attackWindup", 0.6f), ("shotCooldown", 1.3f), ("shotSpeed", 9),
                ("keepDistanceMin", 3.5f), ("keepDistanceMax", 8), ("moveTime", 2.5f), ("props", 8), ("helper", dog), ("maxHelpers", 1));
            Teacher("Guildmaster", "guildmaster", "Guild Master", EnemyBehavior.Guildmaster, "Player", ("maxHp", 345), ("dmg", 17), ("speed", 2.8f), ("attackSpeed", 1.2f), ("attackRange", 0.9f),
                ("attackWindup", 0.5f), ("telegraphTime", 0.75f), ("chargeSpeed", 14), ("stunTime", 1.4f), ("moveTime", 2.2f), ("zoneRadius", 1.4f), ("zoneDamage", 1.3f), ("helper", copy), ("maxHelpers", 2));
        }

        // ---------------- The Bone Throne (A6) ----------------

        private static void BuildDarkLord()
        {
            CryptEnemy("DarkLord", "dark_lord", "The Dark Lord", EnemyBehavior.DarkLord, ("maxHp", 430), ("dmg", 14), ("xp", 200), ("scalesWithFloor", false), ("speed", 2), ("chaseRange", 30), ("bodyRadius", 0.7f),
                ("attackWindup", 0.6f), ("shotCooldown", 1.4f), ("shotSpeed", 8), ("keepDistanceMin", 1.2f), ("keepDistanceMax", 6), ("moveRest", 2.5f), ("stunTime", 2.6f),
                ("zoneRadius", 1.25f), ("zoneDelay", 0.95f), ("zoneDamage", 1));
            SummonDefinition Summon(string file, EnemyDefinition boss, float at, float hp, float dmg, string line) =>
                AssetKit.Ensure<SummonDefinition>("Assets/Data/Summons/" + file + ".asset", ("boss", boss), ("atHpShare", at), ("maxHp", hp), ("damage", dmg), ("line", line));
            AssetKit.Ensure<ThroneConfig>("Assets/Data/ThroneConfig.asset", ("summons", new[]
            {
                Summon("UndeadMother", Enemy("MotherOfSpiders"), 0.75f, 78, 12, "Dark lord: You killed my pet. Look, she forgives nothing."),
                Summon("UndeadKnight", Enemy("BoneKnight"), 0.5f, 95, 12, "Dark lord: Rise, knight. You have not served your time."),
                Summon("UndeadTeacher", null, 0.25f, 110, 12, "Dark lord: You left your teacher lying in the chapel. I did not."),
            }));
        }

        private static void Teacher(string file, string id, string name, EnemyBehavior behavior, string pupil, params (string field, object value)[] numbers)
        {
            var t = CryptEnemy(file, id, name, behavior, new (string, object)[] { ("xp", 120), ("scalesWithFloor", false), ("chaseRange", 30), ("bodyRadius", 0.6f), ("moveRest", 2.5f) }.Concat(numbers).ToArray());
            var c = AssetKit.Load<PlayerDefinition>("Assets/Data/" + pupil + ".asset");
            if (c.Teacher == null) AssetKit.Set(c, ("teacher", t));
        }

        /// <summary>Základní čísla; na patře 9 se násobí zhruba 3,9 a dál už rostou pomalu (DifficultyConfig).</summary>
        private static void BuildChapelEnemies()
        {
            CryptEnemy("Shadow", "shadow", "Shadow", EnemyBehavior.Lurker, ("maxHp", 6), ("dmg", 3.2f), ("xp", 6), ("speed", 3.1f), ("attackSpeed", 1.4f), ("attackRange", 0.5f),
                ("chaseRange", 9), ("attackWindup", 0.5f), ("keepDistanceMax", 4.5f), ("packMax", 2));
            CryptEnemy("Cultist", "cultist", "Cultist", EnemyBehavior.Curser, ("maxHp", 6), ("dmg", 2.6f), ("xp", 7), ("speed", 2.1f), ("attackSpeed", 1.5f), ("attackRange", 0.3f),
                ("chaseRange", 9), ("attackWindup", 2.2f), ("shotCooldown", 4), ("keepDistanceMin", 3), ("keepDistanceMax", 6), ("curseTime", 8), ("maxPerFloor", 3));
            CryptEnemy("Imp", "imp", "Imp", EnemyBehavior.Blinker, ("maxHp", 5), ("dmg", 3), ("xp", 6), ("speed", 1.5f), ("attackSpeed", 1), ("attackRange", 0.3f),
                ("chaseRange", 10), ("idleTime", 1.2f), ("telegraphTime", 0.9f), ("attackWindup", 0.7f), ("shotSpeed", 7), ("keepDistanceMin", 2.5f), ("keepDistanceMax", 5));
            CryptEnemy("StoneGolem", "stone_golem", "Stone Golem", EnemyBehavior.Crusher, ("maxHp", 14), ("dmg", 4.4f), ("xp", 10), ("speed", 1.3f), ("attackSpeed", 1.6f), ("attackRange", 1.3f),
                ("chaseRange", 8), ("attackWindup", 1), ("bodyRadius", 0.8f), ("armor", 0.6f), ("maxPerFloor", 2));
            CryptEnemy("Worm", "worm", "Worm", EnemyBehavior.Burrower, ("maxHp", 8), ("dmg", 3.6f), ("xp", 8), ("speed", 3), ("attackSpeed", 1), ("attackRange", 1.1f),
                ("chaseRange", 8), ("idleTime", 1.6f), ("telegraphTime", 0.9f), ("stunTime", 2.6f), ("bodyRadius", 0.7f), ("maxPerFloor", 3));
        }

        /// <summary>Patra krypt: první tři druhy, na dalším patře dva nové, na třetím všichni (stejně jako ve sklepě), pak boss.</summary>
        private static void BuildLayers()
        {
            var first = new[] { Enemy("SkeletonSoldier"), Enemy("SkeletonArcher"), Enemy("Slime") };
            var second = first.Concat(new[] { Enemy("Ghost"), Enemy("Gravedigger") }).ToArray();
            var third = new[] { Enemy("Pickpocket") }.Concat(second).Concat(new[] { Enemy("Mimic") }).ToArray();
            // hlad by s +20 % za patro (B3) byl na patře 7 třikrát rychlejší než na prvním a jídla by se nedalo unést dost, proto dál roste pomaleji
            Floor(5, first, 1.8f, false);
            Floor(6, second, 1.9f, true);
            Floor(7, third, 2.0f, true);
            AssetKit.Ensure<FloorConfig>(Floors + "FloorBoneKnight.asset", ("floor", 8), ("isBossFloor", true), ("enemyPool", new[] { Enemy("BoneKnight") }),
                ("minEnemies", 1), ("maxEnemies", 1), ("hungerMultiplier", 2.1f), ("hasWell", false), ("chestCount", 0));

            var cellar = AssetKit.Ensure<LayerConfig>(Layers + "Cellar.asset", ("id", "cellar"), ("displayName", "The Cellar"),
                ("rooms", AssetKit.Load<RoomSet>(RoomTools.RoomSetPath)), ("chestLoot", AssetKit.Load<LootTableDefinition>(Loot + "ChestLoot.asset")));
            var crypts = AssetKit.Ensure<LayerConfig>(Layers + "Crypts.asset", ("id", "crypts"), ("displayName", "The Elven Crypts"),
                ("rooms", AssetKit.Load<RoomSet>(RoomTools.CryptSetPath)), ("chestLoot", AssetKit.Load<LootTableDefinition>(Loot + "CryptLoot.asset")));
            AssetKit.Ensure<DifficultyConfig>("Assets/Data/DifficultyConfig.asset");
            AssetKit.Ensure<TrapConfig>("Assets/Data/TrapConfig.asset");
            Traps("Floor1", 2, TrapKind.Spikes, TrapKind.Darts);
            Traps("Floor2", 3, TrapKind.Spikes, TrapKind.Pit, TrapKind.Darts);
            Traps("Floor3", 4, TrapKind.Spikes, TrapKind.Darts);
            Traps("Floor5", 4, TrapKind.Darts, TrapKind.Spikes, TrapKind.Pit);
            Traps("Floor6", 5, TrapKind.Spikes, TrapKind.Darts, TrapKind.Pit);
            Traps("Floor7", 5, TrapKind.Darts, TrapKind.Spikes);
            var early = new[] { Enemy("Shadow"), Enemy("Cultist"), Enemy("Imp") };
            var middle = early.Concat(new[] { Enemy("StoneGolem") }).ToArray();
            Floor(9, early, 2.15f, false);
            Floor(10, new[] { Enemy("Pickpocket") }.Concat(middle).ToArray(), 2.2f, true);
            Floor(11, middle.Concat(new[] { Enemy("Worm") }).ToArray(), 2.25f, true);
            AssetKit.Ensure<FloorConfig>(Floors + "FloorTeacher.asset", ("floor", 12), ("isBossFloor", true),
                ("enemyPool", new[] { Enemy("Guildmaster"), Enemy("Commander"), Enemy("Archmage"), Enemy("Huntmaster") }),
                ("minEnemies", 1), ("maxEnemies", 1), ("hungerMultiplier", 2.3f), ("hasWell", false), ("chestCount", 0));
            AssetKit.Ensure<FloorConfig>(Floors + "FloorDarkLord.asset", ("floor", 13), ("isBossFloor", true), ("enemyPool", new[] { Enemy("DarkLord") }),
                ("minEnemies", 1), ("maxEnemies", 1), ("hungerMultiplier", 2.35f), ("hasWell", false), ("chestCount", 0));
            Traps("Floor9", 5, TrapKind.Spikes, TrapKind.Darts, TrapKind.Pit);
            Traps("Floor10", 5, TrapKind.Darts, TrapKind.Spikes, TrapKind.Pit);
            Traps("Floor11", 6, TrapKind.Spikes, TrapKind.Darts);
            var chapel = AssetKit.Ensure<LayerConfig>(Layers + "Chapel.asset", ("id", "chapel"), ("displayName", "The Shadow Chapel"),
                ("rooms", AssetKit.Load<RoomSet>(RoomTools.ChapelSetPath)), ("chestLoot", AssetKit.Load<LootTableDefinition>(Loot + "ChapelLoot.asset")),
                ("dark", true), ("ambient", 0.09f), ("arenaAmbient", 0.7f));
            SetLayer("FloorDarkLord", AssetKit.Ensure<LayerConfig>(Layers + "Throne.asset", ("id", "throne"), ("displayName", "The Bone Throne"),
                ("rooms", AssetKit.Load<RoomSet>(RoomTools.ThroneSetPath)), ("chestLoot", AssetKit.Load<LootTableDefinition>(Loot + "ChapelLoot.asset")), ("arenaAmbient", 0.75f)));
            foreach (var f in new[] { "Floor9", "Floor10", "Floor11", "FloorTeacher" }) SetLayer(f, chapel);
            foreach (var f in new[] { "Floor1", "Floor2", "Floor3", "FloorBoss" }) SetLayer(f, cellar);
            foreach (var f in new[] { "Floor5", "Floor6", "Floor7", "FloorBoneKnight" }) SetLayer(f, crypts);
        }

        private static void Floor(int number, EnemyDefinition[] pool, float hunger, bool well) =>
            AssetKit.Ensure<FloorConfig>(Floors + "Floor" + number + ".asset", ("floor", number), ("enemyPool", pool), ("minEnemies", 6), ("maxEnemies", 10),
                ("hungerMultiplier", hunger), ("hasWell", well), ("chestCount", 3));

        private static void Traps(string floor, int count, params TrapKind[] kinds)
        {
            var f = AssetKit.Load<FloorConfig>(Floors + floor + ".asset");
            if (f.TrapCount == 0) AssetKit.Set(f, ("trapCount", count), ("trapKinds", kinds));
        }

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
