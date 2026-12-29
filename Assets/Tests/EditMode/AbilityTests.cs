using System;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;

namespace TFC.Tests
{
    /// <summary>Schopnosti, stropy skillů, mana a druhy zbraní (A8): pravidla učení, sloty, ukládání a data v assetech.</summary>
    public class AbilityTests
    {
        private static SkillConfig Cfg => AssetDatabase.LoadAssetAtPath<SkillConfig>("Assets/Data/SkillConfig.asset");
        private static GameConfig Game => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
        private static AbilityDefinition A(AbilityId id) => Cfg.Ability(id);

        [Test]
        public void EverySkill_HasOneLessonAtEachLimit_AndSomethingEarly()
        {
            foreach (var skill in SkillSet.All)
            {
                var of = Cfg.Abilities.Where(a => a.Skill == skill).ToList();
                CollectionAssert.AreEquivalent(new[] { 10, 20 }, of.Where(a => a.RaisesCap).Select(a => a.RequiredLevel), skill.ToString());
                Assert.IsTrue(of.Any(a => a.RequiredLevel <= 5), skill + " nemá nic pro začátek");
            }
        }

        [Test]
        public void EveryAbility_IsCompleteAndUnique()
        {
            CollectionAssert.AllItemsAreUnique(Cfg.Abilities.Select(a => a.Id));
            foreach (var a in Cfg.Abilities)
            {
                Assert.IsNotNull(a.Icon, a.Key);
                Assert.Greater(a.Price, 0, a.Key);
                Assert.IsNotEmpty(a.Description, a.Key);
                if (a.Kind == AbilityKind.Press) Assert.IsTrue(a.Cooldown > 0, a.Key + " bez přebití by šlo mačkat pořád");
            }
            foreach (SpecialistId t in Enum.GetValues(typeof(SpecialistId))) Assert.IsTrue(Cfg.Abilities.Any(a => a.Teacher == t), t + " nemá co učit");
        }

        /// <summary>Útok musí nechat hráče opravdu nekrytého: déle než trvá seknutí.</summary>
        [Test]
        public void Attacking_LeavesTheBlockerOpenLongerThanTheSwing()
        {
            Assert.Greater(A(AbilityId.Block).Duration, PlayerController.SwingTime);
        }

        [Test]
        public void Learning_ChecksPlaceLevelAndCoins_InThisOrder()
        {
            var s = TestState.New(coins: 100);
            var bleed = A(AbilityId.Bleeding);
            Assert.AreEqual(LearnResult.LevelTooLow, Training.TryLearn(s, bleed, bleed.Price));
            s.Skills.Melee.Restore(bleed.RequiredLevel, 0);
            Assert.AreEqual(LearnResult.NotEnoughCoins, Training.TryLearn(s, bleed, 101));
            Assert.AreEqual(LearnResult.Ok, Training.TryLearn(s, bleed, bleed.Price));
            Assert.AreEqual(100 - bleed.Price, s.Coins);
            Assert.IsTrue(s.Abilities.Has(AbilityId.Bleeding));
            Assert.AreEqual(LearnResult.AlreadyKnown, Training.TryLearn(s, bleed, bleed.Price));
            Assert.AreEqual(100 - bleed.Price, s.Coins, "podruhé se neplatí");
        }

        /// <summary>Zloděj úskok umí od začátku, strop Chůze mu ale specialista musí zvednout stejně jako ostatním.</summary>
        [Test]
        public void StartingAbility_DoesNotRaiseTheLimit_ButTheLessonStillDoes()
        {
            var s = TestState.New(coins: 200);
            var dodge = A(AbilityId.Dodge);
            s.Abilities.Learn(dodge);
            Assert.AreEqual(10, s.Skills.Walking.Limit);
            s.Skills.Walking.Restore(10, 0);
            Assert.AreEqual(LearnResult.Ok, Training.TryLearn(s, dodge, dodge.Price));
            Assert.AreEqual(20, s.Skills.Walking.Limit);
            Assert.AreEqual(LearnResult.AlreadyKnown, Training.TryLearn(s, dodge, dodge.Price));
            Assert.AreEqual(20, s.Skills.Walking.Limit);
        }

        [Test]
        public void SecondSlot_TakesAnyActiveAbility_ForEveryClass()
        {
            var b = new AbilityBook();
            b.Learn(A(AbilityId.Fireball));
            b.Learn(A(AbilityId.Heal));
            b.Learn(A(AbilityId.Dodge));
            Assert.AreEqual(AbilityId.Fireball, b.Slot(0), "první použitelná jde na pravé tlačítko");
            Assert.AreEqual(AbilityId.Heal, b.Slot(1), "druhá použitelná jde na druhé tlačítko");
            b.Learn(A(AbilityId.SecondSpell));
            Assert.IsTrue(b.Equip(1, A(AbilityId.Dodge)));
            Assert.IsTrue(b.Equip(1, A(AbilityId.Heal)));
            Assert.IsTrue(b.Equip(0, A(AbilityId.Heal)));
            Assert.IsNull(b.Slot(1), "stejné kouzlo nemá být dvakrát");
            Assert.IsFalse(b.Equip(0, A(AbilityId.Spin)), "neumí ji");
            Assert.IsFalse(b.Equip(0, A(AbilityId.SecondSpell)), "pasivní na tlačítko nepatří");
        }

        [Test]
        public void Save_KeepsAbilitiesSlotsAndLimits()
        {
            var game = Game;
            var s = TestState.New(coins: 500);
            foreach (var id in new[] { AbilityId.SecondSpell, AbilityId.Fireball, AbilityId.Heal, AbilityId.Thorns }) s.Abilities.Learn(A(id));
            s.Abilities.Equip(0, A(AbilityId.Heal));
            s.Abilities.Equip(1, A(AbilityId.Fireball));
            s.Skills.Magic.RaiseLimit();
            s.Skills.Magic.Restore(14, 3, 1);
            var json = SaveSerializer.ToJson(s);
            var back = SaveSerializer.FromJson(json, game.catalog, game.skills, out _);
            CollectionAssert.AreEquivalent(s.Abilities.Known, back.Abilities.Known);
            Assert.AreEqual(AbilityId.Heal, back.Abilities.Slot(0));
            Assert.AreEqual(AbilityId.Fireball, back.Abilities.Slot(1));
            Assert.AreEqual(14, back.Skills.Magic.Level);
            Assert.AreEqual(20, back.Skills.Magic.Limit);
            Assert.AreEqual(10, back.Skills.Melee.Limit);
        }

        [Test]
        public void Mana_SpendsRefillsAndGrows()
        {
            var m = new ManaPool(10);
            Assert.IsTrue(m.TrySpend(7));
            Assert.IsFalse(m.TrySpend(4));
            Assert.AreEqual(3, m.Value, 1e-4f);
            m.SetMax(12);
            Assert.AreEqual(5, m.Value, 1e-4f, "co přibylo, je plné");
            m.Tick(100, 1);
            Assert.AreEqual(12, m.Value, 1e-4f);
        }

        [Test]
        public void EachWeaponKind_TrainsAndUsesItsOwnSkill()
        {
            var s = TestState.New();
            s.Skills.Ranged.Restore(6, 0);
            s.Inventory.TryTake(TestState.Item("ShortBow"));
            var stats = new PlayerStats(20, s.Inventory, s.Skills);
            var bow = TestState.Item("ShortBow");
            Assert.AreEqual(bow.Damage * (1 + 5 * s.Skills.Rules.Ranged.DamagePerLevel), stats.AttackDamage, 1e-4f);
            s.Skills.OnEnemyKilled(5, 1, SkillId.Ranged);
            Assert.AreEqual(5, s.Skills.Ranged.XpIntoLevel, 1e-6);
            Assert.AreEqual(0, s.Skills.Melee.XpIntoLevel);
        }

        /// <summary>A4: čtyři třídy, každá se svou zbraní a schopností, kterou má rovnou na pravém tlačítku.</summary>
        [Test]
        public void FourClasses_EachWithItsWeaponAndAbility()
        {
            CollectionAssert.AreEqual(new[] { "thief", "knight", "mage", "archer" }, Game.characters.Select(c => c.Id));
            foreach (var c in Game.characters)
            {
                var weapon = c.StartingItems.Single(i => i.Type == ItemType.Weapon);
                Assert.AreEqual(c.Weapon, weapon.WeaponKind, c.Id);
                Assert.AreNotEqual(AbilityKind.Passive, c.StartingAbilities[0].Kind, c.Id);
                if (weapon.WeaponKind != WeaponKind.Melee) Assert.IsTrue(weapon.Range > 3 && weapon.AttackCooldown > 0, c.Id);
            }
        }
    }
}
