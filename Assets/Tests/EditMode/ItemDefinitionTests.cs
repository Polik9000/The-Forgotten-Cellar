using System.IO;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    public class ItemDefinitionTests
    {
        private static ItemDefinition Load(string file) =>
            AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/" + file + ".asset");

        // B3: chléb +40, suchar +15, syrové maso +15
        [TestCase("Bread", "bread", 40)]
        [TestCase("Rusk", "rusk", 15)]
        [TestCase("RawMeat", "raw_meat", 15)]
        public void Food_MatchesB3Nutrition(string file, string id, int nutrition)
        {
            var item = Load(file);
            Assert.IsNotNull(item);
            Assert.AreEqual(id, item.Id);
            Assert.AreEqual(ItemType.Food, item.Type);
            Assert.AreEqual(nutrition, item.Nutrition);
        }

        [Test]
        public void Prices_MatchB3()
        {
            Assert.AreEqual(3, Load("Bread").BuyPrice);
            Assert.AreEqual(10, Load("HealingPotion").BuyPrice);
        }

        [Test]
        public void Dagger_IsAWeaponHeldInTheHand()
        {
            var d = Load("Dagger");
            Assert.AreEqual(ItemType.Weapon, d.Type);
            Assert.AreEqual(GearSlot.None, d.GearSlot, "zbraň se nenosí, drží se v hotbaru");
            Assert.AreEqual(2f, d.Damage);
            Assert.AreEqual(ItemOrigin.Village, d.Origin);
        }

        [Test]
        public void StealthSet_FitsB3GearSlotsWithDefenseOne()
        {
            var cap = Load("CapOfStealth");
            var pants = Load("PantsOfStealth");
            Assert.AreEqual(GearSlot.Head, cap.GearSlot);
            Assert.AreEqual(GearSlot.Legs, pants.GearSlot);
            Assert.AreEqual(1f, cap.Defense);
            Assert.AreEqual(1f, pants.Defense);
            Assert.AreEqual(ItemOrigin.Dungeon, cap.Origin);
        }

        [Test]
        public void HealingPotion_IsConsumableThatHeals()
        {
            var p = Load("HealingPotion");
            Assert.AreEqual(ItemType.Consumable, p.Type);
            Assert.Greater(p.HealAmount, 0f);
        }

        /// <summary>TODO 16: lektvar z truhly je věc z kobky (po smrti zmizí) a léčí míň než ten koupený za 10 mincí.</summary>
        [Test]
        public void DustyPotion_IsAWeakerDungeonPotion()
        {
            var p = Load("DustyPotion");
            Assert.AreEqual(ItemType.Consumable, p.Type);
            Assert.AreEqual(ItemOrigin.Dungeon, p.Origin);
            Assert.Greater(p.HealAmount, 0f);
            Assert.Less(p.HealAmount, Load("HealingPotion").HealAmount);
        }

        [Test]
        public void AllItems_HaveUniqueIdsAndNames()
        {
            var guids = AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/Data/Items" });
            var items = guids.Select(g => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            Assert.GreaterOrEqual(items.Count, 11);
            Assert.AreEqual(items.Count, items.Select(i => i.Id).Distinct().Count());
            Assert.IsTrue(items.All(i => !string.IsNullOrEmpty(i.DisplayName)));
            Assert.IsTrue(items.All(i => (i.GearSlot != GearSlot.None) == (i.Type == ItemType.Gear)),
                "Gear slot má jen výbava.");
        }

        /// <summary>A5: hlouběji je lepší kořist. Každý kus z krypt je lepší než ten nejlepší do stejného místa ze sklepa a od Martina.</summary>
        [Test]
        public void CryptGear_IsBetterThanAnythingFromAboveIt()
        {
            ItemDefinition[] Pool(string file) => AssetDatabase.LoadAssetAtPath<LootTableDefinition>("Assets/Data/Loot/" + file + ".asset").Pool.ToArray();
            var above = Pool("ChestLoot").Concat(TestState.ShopCfg().Stock).Concat(TestState.ShopCfg().Weapons).ToArray();
            var gear = Pool("CryptLoot").Where(i => i.IsEquipment()).ToArray();
            Assert.GreaterOrEqual(gear.Length, 4);
            Assert.IsTrue(gear.Any(i => i.Rarity == Rarity.Rare), "aspoň jeden vzácný kus, aby Martin měl co vykoupit za 20 (B3)");
            foreach (var g in gear)
            {
                Assert.AreEqual(ItemOrigin.Dungeon, g.Origin, g.Id);
                foreach (var other in above.Where(o => o.Type == g.Type && o.GearSlot == g.GearSlot))
                    Assert.Greater(g.Damage + g.Defense, other.Damage + other.Defense, g.Id + " není lepší než " + other.Id);
            }
            foreach (var food in Pool("CryptLoot").Where(i => i.Type == ItemType.Food))
                Assert.Less(food.Nutrition, Load("Bread").Nutrition, "jídlo z truhel je méně výživné než z vesnice (A5)");
        }

        [Test]
        public void ChestLootAsset_UsesB3NumbersAndOnlyDungeonItems()
        {
            var def = AssetDatabase.LoadAssetAtPath<LootTableDefinition>("Assets/Data/Loot/ChestLoot.asset");
            Assert.IsNotNull(def);
            Assert.AreEqual(1, def.MinItems);
            Assert.AreEqual(2, def.MaxItems);
            Assert.AreEqual(0.4f, def.CoinChance, 1e-6f);
            Assert.AreEqual(2, def.CoinMin);
            Assert.AreEqual(6, def.CoinMax);
            Assert.IsNotEmpty(def.Pool);
            Assert.IsTrue(def.Pool.All(i => i != null && i.Origin == ItemOrigin.Dungeon));
            var roll = def.Create().Roll(new System.Random(1));
            Assert.That(roll.Items.Count, Is.InRange(0, 2));
            Assert.AreEqual(1, def.MaxFood, "nejvýš jedno jídlo v truhle");
            Assert.AreEqual(0.5f, def.FoodChance, 1e-6f);
        }

        [Test]
        public void CoreInventory_HasNoNameBasedLogic()
        {
            foreach (var f in Directory.GetFiles("Assets/Scripts/MVP/Core", "*.cs"))
            {
                var text = File.ReadAllText(f);
                StringAssert.DoesNotContain("name.Contains", text, f);
                StringAssert.DoesNotContain("PartAfter", text, f);
                StringAssert.DoesNotContain("gameObject", text, f);
            }
        }
    }
}
