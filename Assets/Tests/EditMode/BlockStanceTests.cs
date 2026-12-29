using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests
{
    /// <summary>Kryt spuštěný útokem a přepínání bloku na telefonu.</summary>
    public class BlockStanceTests
    {
        [Test]
        public void Lowered_ForTheGivenTime_ThenUpAgain()
        {
            var lower = new BlockLower();
            Assert.IsFalse(lower.IsLowered);
            lower.Lower(0.35f);
            lower.Tick(0.3f);
            Assert.IsTrue(lower.IsLowered);
            lower.Tick(0.1f);
            Assert.IsFalse(lower.IsLowered);
        }

        [Test]
        public void AnotherAttack_StartsTheTimeAgain_ButNeverShortensIt()
        {
            var lower = new BlockLower();
            lower.Lower(0.35f);
            lower.Tick(0.3f);
            lower.Lower(0.35f);
            lower.Tick(0.3f);
            Assert.IsTrue(lower.IsLowered);
            lower.Lower(0.01f);
            lower.Tick(0.02f);
            Assert.IsTrue(lower.IsLowered);
        }

        [Test]
        public void Toggle_TapOnAndOff()
        {
            var toggle = new AbilityToggle();
            Assert.IsFalse(toggle.Update(AbilityId.Block, false));
            Assert.IsTrue(toggle.Update(AbilityId.Block, true));
            Assert.IsTrue(toggle.Update(AbilityId.Block, false), "puštění prstu blok nevypne");
            Assert.IsFalse(toggle.Update(AbilityId.Block, true));
        }

        [Test]
        public void Toggle_ResetsOnChangeOfAbility_AndOnReset()
        {
            var toggle = new AbilityToggle();
            toggle.Update(AbilityId.Block, true);
            Assert.IsFalse(toggle.Update(AbilityId.Dodge, false));
            Assert.IsFalse(toggle.Update(AbilityId.Block, false), "po výměně se sám nezapne");
            toggle.Update(AbilityId.Block, true);
            toggle.Reset();
            Assert.IsFalse(toggle.On);
            Assert.IsFalse(toggle.Update(null, true), "prázdný slot nejde zapnout");
        }
    }
}
