using System.Linq;
using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    /// <summary>TODO 14: stránky intra, další stránka a Skip. Čisté Core.</summary>
    public class IntroTests
    {
        [Test]
        public void DefaultText_Has3To5Pages_InAscii_WithTheA9Story()
        {
            var pages = IntroSequence.DefaultPages;
            Assert.That(pages.Length, Is.InRange(IntroSequence.MinPages, IntroSequence.MaxPages));
            foreach (var p in pages)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(p));
                Assert.IsTrue(p.All(ch => ch == '\n' || (ch >= 32 && ch < 127)), "pixelový font nemusí mít jiné znaky: " + p);
            }
            var all = string.Join(" ", pages).ToLowerInvariant();
            foreach (var word in new[] { "teacher", "map", "house", "well", "down", "ring" }) StringAssert.Contains(word, all);
        }

        [Test]
        public void Next_GoesThroughEveryPage_ThenFinishes()
        {
            var s = new IntroSequence(new[] { "a", "b", "c" });
            Assert.AreEqual("a", s.Current);
            Assert.AreEqual("1/3", s.Counter);
            s.Next();
            Assert.AreEqual("b", s.Current);
            s.Next();
            Assert.AreEqual("c", s.Current);
            Assert.IsTrue(s.IsLastPage);
            Assert.IsFalse(s.IsFinished);
            s.Next();
            Assert.IsTrue(s.IsFinished);
            Assert.IsNull(s.Current);
            s.Next();
            Assert.IsTrue(s.IsFinished);
        }

        [Test]
        public void Skip_FinishesFromAnyPage()
        {
            var s = new IntroSequence(IntroSequence.DefaultPages);
            s.Next();
            s.Skip();
            Assert.IsTrue(s.IsFinished);
        }

        [Test]
        public void EmptyIntro_IsRejected()
        {
            Assert.Throws<System.ArgumentException>(() => new IntroSequence(new string[0]));
            Assert.Throws<System.ArgumentException>(() => new IntroSequence(null));
        }
    }
}
