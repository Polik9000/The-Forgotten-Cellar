using NUnit.Framework;
using TFC.Core;
using TFC.Game;

namespace TFC.Tests
{
    public class SmokeTests
    {
        [Test]
        public void Assemblies_AreReachableFromTests()
        {
            Assert.AreEqual("TFC.Core", CoreAssembly.Name);
            Assert.AreEqual("TFC.Game", GameAssembly.Name);
        }
    }
}
