using System.Globalization;
using System.Threading;
using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    /// <summary>Texty panelů Compare a Stats v inventáři.</summary>
    public class InventoryTextTests
    {
        /// <summary>Sílu kořisti nastavuje obtížnost a zůstává po jiných testech; tady se počítají čísla z assetů.</summary>
        [SetUp]
        public void FullLootPower() => LootScaling.Multiplier = 1f;

        [Test]
        public void ItemDetails_Weapon_ShowsDamageAndThatItSurvivesDeath() =>
            Assert.AreEqual("Weapon\nDamage 2\nHold it to hit\nKept if you die", HudText.ItemDetails(TestState.Item("Dagger")));

        [Test]
        public void ItemDetails_CellarGear_WarnsThatDeathTakesIt() =>
            Assert.AreEqual("Gear (Head)\nDefense 1\nFree rune slots: 1\nLost if you die", HudText.ItemDetails(TestState.Item("CapOfStealth")));

        [Test]
        public void ItemDetails_RawMeat_WarnsAboutPoison() =>
            Assert.AreEqual("Food\nHunger +15\nMay poison you\nHold it to eat\nLost if you die", HudText.ItemDetails(TestState.Item("RawMeat")));

        [Test]
        public void ItemDetails_RareItemSaysSo_AndEmptySlotIsEmpty()
        {
            StringAssert.Contains("\nRare\n", HudText.ItemDetails(new FakeItem { Type = ItemType.Weapon, Damage = 4, Rarity = Rarity.Rare }));
            Assert.AreEqual("", HudText.ItemDetails(null));
        }

        [Test]
        public void ItemTooltip_RawMeat_WarnsAboutPoison() =>
            StringAssert.Contains("May poison you", HudText.ItemTooltip(TestState.Item("RawMeat"), "Raw Meat"));

        /// <summary>Hra je v angličtině: na českých Windows se v panelu ukazovalo „Damage 2,18“.</summary>
        [Test]
        public void StatsColumn_UsesDecimalPoint_EvenOnCzechWindows()
        {
            var s = TestState.New();
            s.Inventory.TryTake(TestState.Item("Dagger"));
            s.Skills.Melee.Restore(4, 0);
            s.Skills.Defense.Restore(3, 0);
            var before = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("cs-CZ");
            try
            {
                var text = HudText.StatsColumn(new PlayerStats(20, s.Inventory, s.Skills), s.Skills);
                Assert.AreEqual("Max HP 22\nDefense 0.2\nDamage 2.18\n\nMelee Lv 4\nXP 0.0/13.3\n\nDefense Lv 3\nXP 0.0/12.1"
                    + "\n\nWalking Lv 1\nXP 0.0/10.0\n\nLooting Lv 1\nXP 0.0/10.0\n\nRanged Lv 1\nXP 0.0/10.0\n\nMagic Lv 1\nXP 0.0/10.0", text);
            }
            finally { Thread.CurrentThread.CurrentCulture = before; }
        }

        [Test]
        public void StatsColumn_WithoutWeapon_ShowsTheDamageTheHitReallyDoes()
        {
            var s = TestState.New();
            var stats = new PlayerStats(20, s.Inventory, s.Skills);
            Assert.AreEqual(0f, stats.AttackDamage);
            Assert.AreEqual(PlayerStats.UnarmedDamage, stats.HitDamage);
            StringAssert.Contains("Damage 1 (fists)\n", HudText.StatsColumn(stats, s.Skills));
        }
    }
}
