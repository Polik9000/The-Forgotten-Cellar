using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace TFC.Tests
{
    public class ProjectSetupTests
    {
        [Test]
        public void BuildSettings_ContainExactlyFourScenesInOrder()
        {
            var paths = EditorBuildSettings.scenes.Select(s => s.path).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                "Assets/Scenes/Uvodni_Obrazovka.unity",
                "Assets/Scenes/Intro.unity",
                "Assets/Scenes/Village.unity",
                "Assets/Scenes/Dungeon.unity",
            }, paths);
        }

        [Test]
        public void BuildSettings_AllScenesAreEnabled()
        {
            Assert.IsTrue(EditorBuildSettings.scenes.All(s => s.enabled));
        }

        [Test]
        public void LegacyHraScene_IsNotInBuild()
        {
            Assert.IsFalse(EditorBuildSettings.scenes.Any(s => s.path.EndsWith("Hra.unity")));
        }
    }
}
