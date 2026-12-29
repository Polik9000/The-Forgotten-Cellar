using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>TODO 20: runy podle A7 a A8. Pravidla v Core, čísla a sloty v assetech, ukládání.</summary>
    public class RuneTests
    {
        /// <summary>Sílu kořisti nastavuje obtížnost a zůstává po jiných testech; tady se počítají čísla z assetů.</summary>
        [SetUp]
        public void FullLootPower() => LootScaling.Multiplier = 1f;

        private static readonly RuneKind[] Kinds = (RuneKind[])Enum.GetValues(typeof(RuneKind));

        private static GameConfig Cfg() => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
        private static RuneRules Rules() => Cfg().runes.CreateRules();
        private static IItem RuneItem(RuneKind kind, int tier = 1) => Cfg().catalog.Find(new Rune(kind, tier));
        private static Runesmith Smith() => new Runesmith(Cfg().runes.InsertPrice, Cfg().runes.ExtractPrice, r => Cfg().catalog.Find(r));

        private static IItem With(string file, params Rune[] runes) => RunedItem.With(TestState.Item(file), runes);

        /// <summary>Stav ve vesnici: elfí čepel v ruce a za ní věci do batohu.</summary>
        private static GameState WithBlade(int coins, params IItem[] others)
        {
            var s = TestState.New(coins);
            s.Inventory.TryTake(TestState.Item("ElvenBlade"));
            foreach (var o in others) Assert.IsTrue(s.Inventory.TryAdd(o));
            return s;
        }

        // ---------------- předměty a data ----------------

        [Test]
        public void EveryRune_IsInTheCatalogInAllTiers_AndIsLostOnDeath()
        {
            foreach (var kind in Kinds)
                for (int tier = 1; tier <= Rune.MaxTier; tier++)
                {
                    var item = Cfg().catalog.Find(new Rune(kind, tier));
                    Assert.IsNotNull(item, kind + " " + tier);
                    Assert.AreEqual(ItemType.Rune, item.Type);
                    Assert.AreEqual(ItemOrigin.Dungeon, item.Origin);
                    Assert.IsFalse(item.IsUsedFromHand(), "runa nemá lézt do hotbaru místo jídla");
                }
        }

        /// <summary>A8: zbraně a brnění mají 0–3 sloty, lepší předměty víc.</summary>
        [Test]
        public void BetterGear_HasMoreSlots()
        {
            int Slots(string file) => TestState.Item(file).RuneSlots;
            Assert.AreEqual(0, Slots("Dagger"));
            Assert.AreEqual(3, Slots("ElvenBlade"));
            Assert.AreEqual(3, Slots("ElvenMail"));
            foreach (var guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/Data/Items" }))
            {
                var i = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(i.RuneSlots, Is.InRange(0, 3), i.Id);
                if (!i.IsEquipment()) Assert.AreEqual(0, i.RuneSlots, i.Id);
            }
            foreach (var elven in new[] { "ElvenHelm", "ElvenMail", "ElvenGreaves" })
                foreach (var other in new[] { "CapOfStealth", "PantsOfStealth", "PatchedVest", "LeatherCap" })
                    Assert.Greater(Slots(elven), Slots(other), elven + " vs. " + other);
        }

        [Test]
        public void StrongerTier_IsAlwaysStronger_ButWeakerThanThreeWeakOnesTogether()
        {
            var rules = Rules();
            foreach (var kind in Kinds)
                for (int tier = 2; tier <= Rune.MaxTier; tier++)
                {
                    float weak = rules.Strength(new Rune(kind, tier - 1)), strong = rules.Strength(new Rune(kind, tier));
                    Assert.Greater(strong, weak, kind + " " + tier);
                    Assert.LessOrEqual(strong, 3 * weak + 1e-5f, kind + ": spojení šetří sloty, nesmí ale vyrábět sílu z ničeho");
                }
        }

        [Test]
        public void Runes_FallOnlyFromCryptChests_AndRarely()
        {
            Assert.AreEqual(0f, AssetDatabase.LoadAssetAtPath<LootTableDefinition>("Assets/Data/Loot/ChestLoot.asset").FindChance, "sklep zůstává podle B3");
            var crypt = AssetDatabase.LoadAssetAtPath<LootTableDefinition>("Assets/Data/Loot/CryptLoot.asset");
            Assert.That(crypt.FindChance, Is.InRange(0.05f, 0.5f));
            CollectionAssert.AreEquivalent(Kinds, crypt.Finds.Select(i => i.Rune.Value.Kind));
            var table = crypt.Create();
            var rng = new Random(5);
            int runes = Enumerable.Range(0, 5000).Sum(_ => table.Roll(rng).Items.Count(i => i.Rune.HasValue));
            Assert.AreEqual(crypt.FindChance, runes / 5000.0, 0.02);
        }

        // ---------------- účinky ----------------

        [Test]
        public void Runes_WorkOnlyInTheWeaponInHandAndInWornArmor()
        {
            var s = TestState.New();
            var stats = new PlayerStats(20, s.Inventory, s.Skills, 0f, Rules());
            var rules = Rules();
            s.Inventory.TryTake(With("ElvenBlade", new Rune(RuneKind.Fire), new Rune(RuneKind.Blood)));
            s.Inventory.TryAdd(With("ElvenMail", new Rune(RuneKind.Stone), new Rune(RuneKind.Wind)));
            Assert.AreEqual(rules.Strength(new Rune(RuneKind.Fire)), stats.Runes.BurnPerSecond, 1e-5f);
            Assert.AreEqual(rules.Strength(new Rune(RuneKind.Blood)), stats.Runes.HealPerHit, 1e-5f);
            Assert.AreEqual(0f, stats.Defense, "zbroj v batohu nechrání, ani její runy");
            Assert.AreEqual(0f, stats.Runes.Speed);
            s.Inventory.Equip(0);
            Assert.AreEqual(TestState.Item("ElvenMail").Defense + rules.Strength(new Rune(RuneKind.Stone)), stats.Defense, 1e-5f);
            Assert.AreEqual(rules.Strength(new Rune(RuneKind.Wind)), stats.Runes.Speed, 1e-5f);
            s.Inventory.SelectHotbar(2);
            Assert.AreEqual(0f, stats.Runes.BurnPerSecond, "čepel není v ruce");
        }

        [Test]
        public void Ice_NeverStopsTheEnemyCompletely()
        {
            var full = With("ElvenBlade", new Rune(RuneKind.Ice, 3), new Rune(RuneKind.Ice, 3), new Rune(RuneKind.Ice, 3));
            var fx = RuneEffects.Of(new[] { full }, Rules());
            Assert.AreEqual(Rules().IceMaxSlow, fx.Slow, 1e-5f);
            var a = new Afflictions();
            a.Apply(fx, Rules());
            Assert.Greater(a.SpeedMultiplier, 0.3f);
        }

        [Test]
        public void Afflictions_BurnForTheirTime_AndANewHitOnlyRefreshesThem()
        {
            var rules = new RuneRules(new[] { 2f, 4f, 7f }, 3f, new[] { 1f, 2f, 3f }, 8f, new[] { 0.2f, 0.3f, 0.5f }, 2f, 0.6f, new[] { 1f, 2f, 3f }, new[] { 1f, 2f, 3f }, new[] { 1f, 2f, 3f });
            var fire = RuneEffects.Of(new[] { With("ElvenBlade", new Rune(RuneKind.Fire)) }, rules);
            var a = new Afflictions();
            Assert.AreEqual(0f, a.Tick(1f));
            a.Apply(fire, rules);
            Assert.IsTrue(a.IsBurning);
            Assert.AreEqual(4f, a.Tick(2f), 1e-4f);
            a.Apply(fire, rules);
            Assert.AreEqual(6f, a.Tick(10f), 1e-4f, "druhý zásah délku obnoví, ale nesečte: 3 s po 2 HP");
            Assert.IsFalse(a.IsBurning);
            Assert.AreEqual(1f, a.SpeedMultiplier);
        }

        // ---------------- runotepec ----------------

        [Test]
        public void Insert_CostsCoins_AndTheRuneBecomesPartOfTheItem()
        {
            var s = WithBlade(7, RuneItem(RuneKind.Fire));
            var smith = Smith();
            Assert.AreEqual(RuneResult.Ok, smith.Insert(s, SlotRef.Hotbar(0), SlotRef.Backpack(0)));
            Assert.AreEqual(7 - Cfg().runes.InsertPrice, s.Coins);
            Assert.IsNull(s.Inventory.Get(SlotRef.Backpack(0)));
            var blade = s.Inventory.Get(SlotRef.Hotbar(0));
            Assert.AreEqual("elven_blade", blade.Id, "pro zbytek hry je to pořád tatáž zbraň");
            Assert.AreEqual(new Rune(RuneKind.Fire), blade.Runes.Single());
            Assert.AreSame(blade, s.Inventory.HeldWeapon);
        }

        [Test]
        public void Insert_IsRefused_AndNothingChanges()
        {
            var smith = Smith();
            void Refused(RuneResult expected, GameState s, SlotRef item, SlotRef rune)
            {
                int coins = s.Coins, count = s.Inventory.Count;
                Assert.AreEqual(expected, smith.Insert(s, item, rune));
                Assert.AreEqual(coins, s.Coins);
                Assert.AreEqual(count, s.Inventory.Count);
            }
            Refused(RuneResult.NotEnoughCoins, WithBlade(0, RuneItem(RuneKind.Fire)), SlotRef.Hotbar(0), SlotRef.Backpack(0));
            Refused(RuneResult.DoesNotFit, WithBlade(99, RuneItem(RuneKind.Stone)), SlotRef.Hotbar(0), SlotRef.Backpack(0));
            Refused(RuneResult.InvalidSlot, WithBlade(99), SlotRef.Hotbar(0), SlotRef.Backpack(0));
            var dagger = TestState.New(99);
            dagger.Inventory.TryTake(TestState.Item("Dagger")); dagger.Inventory.TryAdd(RuneItem(RuneKind.Fire));
            Refused(RuneResult.NoFreeSlot, dagger, SlotRef.Hotbar(0), SlotRef.Backpack(0));
            var onRun = WithBlade(99, RuneItem(RuneKind.Fire));
            onRun.Run = new RunState(1);
            Refused(RuneResult.NotInVillage, onRun, SlotRef.Hotbar(0), SlotRef.Backpack(0));
        }

        /// <summary>A8: vyjmutí runu zničí, nebo stojí mince.</summary>
        [Test]
        public void Remove_DestroysTheRuneForFree_OrReturnsItForCoins()
        {
            var smith = Smith();
            int price = Cfg().runes.ExtractPrice;
            var s = TestState.New(price);
            s.Inventory.TryTake(With("ElvenBlade", new Rune(RuneKind.Fire), new Rune(RuneKind.Ice)));
            Assert.AreEqual(RuneResult.Ok, smith.Remove(s, SlotRef.Hotbar(0), 0, keep: false));
            Assert.AreEqual(price, s.Coins);
            Assert.AreEqual(new Rune(RuneKind.Ice), s.Inventory.Get(SlotRef.Hotbar(0)).Runes.Single());
            Assert.AreEqual(RuneResult.Ok, smith.Remove(s, SlotRef.Hotbar(0), 0, keep: true));
            Assert.AreEqual(0, s.Coins);
            Assert.AreSame(TestState.Item("ElvenBlade"), s.Inventory.Get(SlotRef.Hotbar(0)), "bez run je to zase obyčejná čepel");
            Assert.AreEqual("rune_ice1", s.Inventory.Get(SlotRef.Backpack(0)).Id);
        }

        [Test]
        public void Remove_WithoutCoins_KeepsTheRuneInside()
        {
            var s = TestState.New(0);
            s.Inventory.TryTake(With("ElvenBlade", new Rune(RuneKind.Fire)));
            Assert.AreEqual(RuneResult.NotEnoughCoins, Smith().Remove(s, SlotRef.Hotbar(0), 0, keep: true));
            Assert.AreEqual(1, s.Inventory.Get(SlotRef.Hotbar(0)).Runes.Count);
            Assert.AreEqual(RuneResult.InvalidSlot, Smith().Remove(s, SlotRef.Hotbar(0), 5, keep: false));
        }

        [Test]
        public void ThreeSameRunes_MergeIntoAStrongerOne()
        {
            var smith = Smith();
            var s = TestState.New(0);
            for (int i = 0; i < 2; i++) s.Inventory.TryAdd(RuneItem(RuneKind.Wind));
            s.Inventory.TryAdd(RuneItem(RuneKind.Stone));
            Assert.AreEqual(RuneResult.NotEnoughRunes, smith.Merge(s, new Rune(RuneKind.Wind)));
            Assert.AreEqual(3, s.Inventory.Count);
            s.Inventory.TryAdd(RuneItem(RuneKind.Wind));
            Assert.AreEqual(RuneResult.Ok, smith.Merge(s, new Rune(RuneKind.Wind)));
            CollectionAssert.AreEquivalent(new[] { "rune_wind2", "rune_stone1" }, s.Inventory.AllItems().Select(i => i.Id));
            Assert.AreEqual(RuneResult.AlreadyStrongest, smith.Merge(s, new Rune(RuneKind.Wind, Rune.MaxTier)));
        }

        // ---------------- runa je součást předmětu ----------------

        [Test]
        public void Death_TakesTheRunesWithTheDungeonItem_VillageItemKeepsThem()
        {
            var s = TestState.New();
            s.Inventory.TryTake(With("ElvenBlade", new Rune(RuneKind.Fire)));
            s.Inventory.TryTake(With("HandAxe", new Rune(RuneKind.Ice)));
            s.Inventory.TryAdd(RuneItem(RuneKind.Blood));
            RunFlow.StartRun(s, 1);
            var lost = RunFlow.ApplyDeath(s);
            CollectionAssert.AreEquivalent(new[] { "elven_blade", "rune_blood1" }, lost.Select(i => i.Id));
            Assert.AreEqual("hand_axe+ice1", ItemCode.Encode(s.Inventory.AllItems().Single()));
        }

        [Test]
        public void Save_KeepsRunesInInventoryAndWell()
        {
            var cfg = Cfg();
            var s = TestState.New();
            s.Inventory.TryTake(With("ElvenBlade", new Rune(RuneKind.Fire, 2), new Rune(RuneKind.Ice)));
            s.Inventory.TryPlace(SlotRef.Gear(GearSlot.Body), With("ElvenMail", new Rune(RuneKind.Stone, 3)));
            s.WellItems.Add(With("ElvenHelm", new Rune(RuneKind.Wind)));
            var r = SaveSerializer.FromJson(SaveSerializer.ToJson(s), cfg.catalog, cfg.skills, out bool loaded);
            Assert.IsTrue(loaded);
            CollectionAssert.AreEqual(new[] { new Rune(RuneKind.Fire, 2), new Rune(RuneKind.Ice) }, r.Inventory.HeldWeapon.Runes);
            Assert.AreEqual("elven_mail+stone3", ItemCode.Encode(r.Inventory.Get(SlotRef.Gear(GearSlot.Body))));
            Assert.AreEqual("elven_helm+wind1", ItemCode.Encode(r.WellItems[0]));
        }

        /// <summary>Ručně upravený nebo starší save: neznámá runa, runa na špatném místě a runa navíc zmizí, předmět zůstane.</summary>
        [TestCase("elven_blade+fire1+nonsense9+stone1", "elven_blade+fire1")]
        [TestCase("elven_blade+fire1+fire1+fire1+fire1", "elven_blade+fire1+fire1+fire1")]
        [TestCase("dagger+fire1", "dagger")]
        [TestCase("elven_blade", "elven_blade")]
        public void Decode_SkipsRunesThatCannotBeThere(string code, string expected)
        {
            Assert.AreEqual(expected, ItemCode.Encode(ItemCode.Decode(code, id => Cfg().catalog.Find(id))));
        }

        [Test]
        public void Decode_UnknownItem_IsNull()
        {
            Assert.IsNull(ItemCode.Decode("ghost_item+fire1", id => Cfg().catalog.Find(id)));
            Assert.IsNull(ItemCode.Decode("", id => Cfg().catalog.Find(id)));
        }

        [Test]
        public void RunedItem_RejectsMoreRunesThanSlots() =>
            Assert.Throws<ArgumentException>(() => With("ElvenHelm", new Rune(RuneKind.Stone), new Rune(RuneKind.Stone), new Rune(RuneKind.Stone)));

        // ---------------- texty ----------------

        [Test]
        public void Tooltip_ListsRunesAndFreeSlots()
        {
            var text = HudText.ItemDetails(With("ElvenBlade", new Rune(RuneKind.Fire, 2)));
            StringAssert.Contains("Fire Rune II", text);
            StringAssert.Contains("Free rune slots: 2", text);
            StringAssert.Contains("Weapon: sets enemies on fire", HudText.ItemDetails(RuneItem(RuneKind.Fire)));
            Assert.AreEqual("Fire Rune II", Cfg().catalog.Find(new Rune(RuneKind.Fire, 2)).DisplayName);
        }
    }
}
