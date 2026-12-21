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
        public void Dagger_IsStartingWeaponInWeaponSlot()
        {
            var d = Load("Dagger");
            Assert.AreEqual(ItemType.Weapon, d.Type);
            Assert.AreEqual(GearSlot.Weapon, d.GearSlot);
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

        [Test]
        public void AllItems_HaveUniqueIdsAndNames()
        {
            var guids = AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/Data/Items" });
            var items = guids.Select(g => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            Assert.AreEqual(11, items.Count);
            Assert.AreEqual(items.Count, items.Select(i => i.Id).Distinct().Count());
            Assert.IsTrue(items.All(i => !string.IsNullOrEmpty(i.DisplayName)));
            Assert.IsTrue(items.All(i => (i.GearSlot != GearSlot.None) == (i.Type == ItemType.Weapon || i.Type == ItemType.Gear)),
                "Jen zbraně a výbava mají gear slot.");
        }

        [Test]
        public void ChestLootAsset_UsesB3NumbersAndOnlyDungeonItems()
        {
            var def = AssetDatabase.LoadAssetAtPath<LootTableDefinition>("Assets/Data/Loot/ChestLoot.asset");
            Assert.IsNotNull(def);
            Assert.AreEqual(1, def.MinItems);
            Assert.AreEqual(2, def.MaxItems);
            Assert.AreEqual(0.10f, def.CoinChance, 1e-6f);
            Assert.AreEqual(1, def.CoinMin);
            Assert.AreEqual(5, def.CoinMax);
            Assert.IsNotEmpty(def.Pool);
            Assert.IsTrue(def.Pool.All(i => i != null && i.Origin == ItemOrigin.Dungeon));
            var roll = def.Create().Roll(new System.Random(1));
            Assert.That(roll.Items.Count, Is.InRange(1, 2));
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
