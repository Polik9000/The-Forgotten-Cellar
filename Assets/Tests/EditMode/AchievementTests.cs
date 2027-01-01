using System.IO;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;

namespace TFC.Tests
{
    public class AchievementTests
    {
        [Test]
        public void List_SurvivesWriteAndRead_AndSkipsUnknownLines()
        {
            var list = new AchievementList();
            Assert.IsTrue(list.Add(AchievementId.ByAHair));
            Assert.IsFalse(list.Add(AchievementId.ByAHair));
            list.Add(AchievementId.HomeAlive);
            var back = AchievementList.Read(list.Write() + "\r\nFromTheFuture\n");
            Assert.AreEqual(2, back.Count);
            Assert.IsTrue(back.Has(AchievementId.ByAHair) && back.Has(AchievementId.HomeAlive));
            Assert.AreEqual(0, AchievementList.Read(null).Count);
        }

        [Test]
        public void EveryAchievement_HasItsOwnNameAndText()
        {
            CollectionAssert.AllItemsAreUnique(System.Array.ConvertAll(AchievementList.All, Achievements.Title));
            CollectionAssert.AllItemsAreUnique(System.Array.ConvertAll(AchievementList.All, Achievements.Text));
        }

        [Test]
        public void WithoutASave_NothingIsGranted()
        {
            var before = GameSession.Saves;
            try
            {
                GameSession.Saves = null;
                Achievements.Grant(AchievementId.HomeAlive);
                Assert.IsFalse(Achievements.List.Has(AchievementId.HomeAlive));
            }
            finally { GameSession.Saves = before; }
        }
    }
}
