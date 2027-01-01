using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    public class KeyHintsTests
    {
        [TearDown] public void TearDown() { Loc.Adapt = null; }

        [TestCase("F: Open chest", "Open chest")]
        [TestCase("Close (Esc)", "Close")]
        [TestCase("Přeskočit (Esc)", "Přeskočit")]
        [TestCase("Truhla: na věc klikni, nebo ji přetáhni.  E / F / Esc: zavřít", "Truhla: na věc klikni, nebo ji přetáhni.")]
        [TestCase("Klik: nasadit nebo přesunout\nTažení: dát kamkoli\nE / Esc: zavřít", "Klik: nasadit nebo přesunout\nTažení: dát kamkoli")]
        [TestCase("Damage {0}", "Damage {0}")]
        public void Without_DropsOnlyTheKeys(string text, string expected) => Assert.AreEqual(expected, KeyHints.Without(text));

        [Test]
        public void EveryText_StaysReadableWithoutKeys()
        {
            foreach (var t in CzechTexts.All)
            {
                foreach (var text in new[] { t.Key, t.Value })
                {
                    string plain = KeyHints.Without(text);
                    Assert.IsNotEmpty(plain, text);
                    StringAssert.DoesNotContain("Esc:", plain);
                    StringAssert.DoesNotStartWith("F: ", plain);
                }
            }
        }

        [Test]
        public void Loc_UsesTheDeviceAdaptation()
        {
            Loc.Adapt = KeyHints.Without;
            Assert.AreEqual("Open chest", Loc.T("F: Open chest"));
            Assert.AreEqual("Learn from: Mage", Loc.F("F: Learn from: {0}", "Mage"));
        }
    }
}
