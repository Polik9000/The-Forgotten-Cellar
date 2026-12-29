using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    public class PlayerStatsTests
    {
        /// <summary>Sílu kořisti nastavuje obtížnost a zůstává po jiných testech; tady se počítají čísla z assetů.</summary>
        [SetUp]
        public void FullLootPower() => LootScaling.Multiplier = 1f;

        private static PlayerDefinition Def() =>
            AssetDatabase.LoadAssetAtPath<PlayerDefinition>("Assets/Data/Player.asset");

        private static (GameState state, PlayerStats stats) New()
        {
            var s = TestState.New();
            return (s, new PlayerStats(Def().MaxHp, s.Inventory, s.Skills));
        }

        [Test]
        public void PlayerStartsWith20Hp_FromDefinitionAsset()
        {
            Assert.AreEqual(20f, Def().MaxHp);
            var (_, stats) = New();
            Assert.AreEqual(20f, stats.MaxHp);
        }

        [Test]
        public void EquippingGear_RaisesDefenseByExactlyItsAssetValue()
        {
            var (s, stats) = New();
            Assert.AreEqual(0f, stats.Defense);

            foreach (var file in new[] { "CapOfStealth", "PatchedVest", "PatchedTrousers" })
            {
                var item = TestState.Item(file);
                float before = stats.Defense;
                s.Inventory.TryAdd(item);
                Assert.AreEqual(before, stats.Defense, "v batohu obranu nedává");
                s.Inventory.Equip(FindInBackpack(s, item));
                Assert.AreEqual(before + item.Defense, stats.Defense, 1e-6f, file);
            }
            Assert.AreEqual(1f + 2f + 1.5f, stats.Defense, 1e-6f);
        }

        private static int FindInBackpack(GameState s, ItemDefinition item)
        {
            for (int i = 0; i < Inventory.BackpackSize; i++)
                if (ReferenceEquals(s.Inventory.Get(SlotRef.Backpack(i)), item)) return i;
            return -1;
        }

        [Test]
        public void UnequippingGear_LowersDefenseAgain()
        {
            var (s, stats) = New();
            s.Inventory.TryAdd(TestState.Item("PatchedVest"));
            s.Inventory.Equip(0);
            Assert.AreEqual(2f, stats.Defense);
            s.Inventory.Move(SlotRef.Gear(GearSlot.Body), SlotRef.Backpack(5));
            Assert.AreEqual(0f, stats.Defense);
        }

        [Test]
        public void Dagger_KillsRat_InThreeHits_AndDamageComesFromTheAsset()
        {
            var (s, stats) = New();
            Assert.AreEqual(0f, stats.AttackDamage, "bez zbraně v ruce");
            s.Inventory.TryTake(TestState.Item("Dagger")); // první slot hotbaru, ten je vybraný
            Assert.AreEqual(TestState.Item("Dagger").Damage, stats.AttackDamage, 1e-6f);
            var rat = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/Rat.asset");
            Assert.AreEqual(3, stats.HitsToKill(rat.MaxHp), "5 HP při dmg 2 = 3 zásahy");
        }

        [Test]
        public void KillingARat_GivesSkillXp_NotCharacterLevel()
        {
            var (s, _) = New();
            var rat = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/Data/Enemies/Rat.asset");
            s.Skills.OnEnemyKilled(rat.Xp, 1);
            Assert.AreEqual(2.0, s.Skills.Melee.XpIntoLevel, 1e-6);
            Assert.AreEqual(1, s.Skills.Defense.Level);
        }

        [Test]
        public void Skills_BoostDamageAndMaxHp_AtLevel5()
        {
            var (s, stats) = New();
            s.Inventory.TryTake(TestState.Item("HandAxe"));
            Assert.AreEqual(3f, stats.AttackDamage, 1e-6f);
            s.Skills.Melee.Restore(5, 0);
            s.Skills.Defense.Restore(5, 0);
            Assert.AreEqual(3f * 1.12f, stats.AttackDamage, 1e-5f);
            Assert.AreEqual(24f, stats.MaxHp, 1e-6f);
        }

        [Test]
        public void InvalidInput_IsRejected()
        {
            var s = TestState.New();
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new PlayerStats(0, s.Inventory, s.Skills));
            Assert.Throws<System.ArgumentNullException>(() => new PlayerStats(20, null, s.Skills));
        }
    }
}
