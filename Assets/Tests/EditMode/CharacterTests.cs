using System.IO;
using System.Linq;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>TODO 17: hratelné třídy (A4). Zloděj zůstává podle B3, rytíř má víc HP a obrany a je pomalejší; volba přežije uložení.</summary>
    public class CharacterTests
    {
        private string path;
        private GameConfig config;
        private PlayerDefinition Thief => config.CharacterFor("thief");
        private PlayerDefinition Knight => config.CharacterFor("knight");

        [SetUp]
        public void SetUp()
        {
            path = Path.Combine(Path.GetTempPath(), "tfc_character_" + System.Guid.NewGuid().ToString("N") + ".json");
            config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset");
            GameSession.Saves = new SaveFile(path);
        }

        [TearDown]
        public void TearDown()
        {
            GameSession.Saves.Delete();
            GameSession.Saves = null;
            GameSession.NewGame(config); // další testy zase se zlodějem
        }

        [Test]
        public void Thief_KeepsTheB3Numbers_AndIsTheDefault()
        {
            Assert.AreSame(config.characters[0], Thief);
            Assert.AreEqual(20f, Thief.MaxHp);
            Assert.AreEqual(5f, Thief.MoveSpeed);
            Assert.AreEqual(0f, Thief.BaseDefense);
            Assert.AreEqual("dagger", Thief.StartingItems.Single().Id);
        }

        [Test]
        public void Knight_IsTougherButSlower()
        {
            Assert.AreEqual("knight", Knight.Id);
            Assert.Greater(Knight.MaxHp, Thief.MaxHp);
            Assert.Greater(Knight.BaseDefense, Thief.BaseDefense);
            Assert.Less(Knight.MoveSpeed, Thief.MoveSpeed);
        }

        /// <summary>Startovní věci jsou z vesnice: po smrti zůstanou a Martin je nevykoupí, takže z nové hry nejde udělat zdroj mincí.</summary>
        [Test]
        public void StartingItems_AreVillageItemsInTheCatalog()
        {
            foreach (var c in config.characters)
            {
                Assert.IsTrue(c.StartingItems.Any(i => i.Type == ItemType.Weapon), c.Id + " nemá čím bojovat");
                foreach (var i in c.StartingItems)
                {
                    Assert.AreEqual(ItemOrigin.Village, i.Origin, i.Id);
                    Assert.AreSame(i, config.catalog.Find(i.Id), i.Id + " chybí v katalogu, po načtení by zmizel");
                }
            }
        }

        /// <summary>Hra zvětší postavu na pevnou výšku a ruku se zbraní počítá podle ní, takže sprite nesmí mít prázdné okraje ani jiný tvar.</summary>
        [Test]
        public void EveryCharacter_HasBothSpritesInTheThiefsProportions()
        {
            foreach (var c in config.characters)
                foreach (var s in new[] { c.SpriteRight, c.SpriteLeft })
                {
                    Assert.IsNotNull(s, c.Id);
                    Assert.That(s.rect.width / s.rect.height, Is.InRange(0.3f, 0.42f), c.Id);
                }
            CollectionAssert.AllItemsAreUnique(config.characters.Select(c => c.Id));
        }

        [Test]
        public void NewGameAsKnight_UsesHisStatsAndWeapon()
        {
            GameSession.NewGame(config, Knight);
            Assert.AreSame(Knight, GameSession.Character);
            Assert.AreEqual(Knight.MaxHp, GameSession.Stats.MaxHp);
            Assert.AreEqual(Knight.MaxHp, GameSession.PlayerHp);
            Assert.AreEqual(Knight.BaseDefense, GameSession.Stats.Defense, "obrana třídy platí i bez výbavy");
            Assert.AreEqual("old_sword", GameSession.State.Inventory.HeldWeapon.Id);
        }

        [Test]
        public void Continue_BringsBackTheSameCharacter()
        {
            GameSession.NewGame(config, Knight);
            GameSession.NewGame(config, Knight);
            Assert.IsTrue(GameSession.Continue(config));
            Assert.AreSame(Knight, GameSession.Character);
            Assert.AreEqual(Knight.MaxHp, GameSession.Stats.MaxHp);
        }

        /// <summary>Uložená hra z doby před třídami nebo s neznámou třídou: hraje se za zloděje.</summary>
        [TestCase("{\"version\":1,\"coins\":5}")]
        [TestCase("{\"version\":1,\"coins\":5,\"character\":\"wizard\"}")]
        public void SaveWithoutAKnownCharacter_LoadsAsThief(string json)
        {
            File.WriteAllText(path, json);
            Assert.IsTrue(GameSession.Continue(config));
            Assert.AreSame(Thief, GameSession.Character);
            Assert.AreEqual(5, GameSession.State.Coins);
        }

        [Test]
        public void GameSetup_PutsWeaponInTheHandAndGearOn()
        {
            var s = GameSetup.NewGame(TestState.New().Skills, 3, TestState.Item("LeatherCap"), TestState.Item("OldSword"), TestState.Item("Bread"));
            Assert.AreEqual("leather_cap", s.Inventory.Get(SlotRef.Gear(GearSlot.Head)).Id);
            Assert.AreEqual("old_sword", s.Inventory.HeldWeapon.Id);
            Assert.AreEqual("bread", s.Inventory.Get(SlotRef.Hotbar(1)).Id);
            Assert.AreEqual(3, s.Coins);
        }

        /// <summary>A9: každého učil jiný učitel, zbytek intra je společný.</summary>
        [Test]
        public void Intro_StartsWithTheCharactersOwnTeacher()
        {
            var thief = IntroSequence.PagesFor(Thief.IntroFirstPage);
            var knight = IntroSequence.PagesFor(Knight.IntroFirstPage);
            Assert.AreEqual(IntroSequence.DefaultPages, thief);
            Assert.AreNotEqual(thief[0], knight[0]);
            CollectionAssert.AreEqual(thief.Skip(1), knight.Skip(1));
        }
    }
}
