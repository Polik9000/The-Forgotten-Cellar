using System.IO;
using NUnit.Framework;

namespace TFC.Tests
{
    /// <summary>TODO 10: smrt už nezastavuje čas ani neukazuje DeadPanel (kontrola zdrojáků, běží i bez Unity).</summary>
    public class DeathSourceTests
    {
        /// <summary>Kořen projektu (složka s Assets/). Unity spouští testy v kořeni, offline kontrola o pár složek níž.</summary>
        private static string ProjectRoot()
        {
            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "Scripts"))) dir = dir.Parent;
            if (dir == null) dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "Scripts"))) dir = dir.Parent;
            Assert.IsNotNull(dir, "Kořen projektu nenalezen");
            return dir.FullName;
        }

        private static string Read(string relative) => File.ReadAllText(Path.Combine(ProjectRoot(), relative));

        [TestCase("Assets/Scripts/Battle/Player.cs")]
        [TestCase("Assets/Scripts/MVP/Dungeon/DungeonBootstrap.cs")]
        [TestCase("Assets/Scripts/MVP/Dungeon/PlayerController.cs")]
        public void Death_DoesNotStopTimeOrShowDeadPanel(string file)
        {
            var src = Read(file).Replace(" ", "");
            StringAssert.DoesNotContain("Time.timeScale=0", src);
            StringAssert.DoesNotContain("eadPanel.SetActive(true)", src);
        }

        [TestCase("Assets/Scripts/Battle/Player.cs")]
        [TestCase("Assets/Scripts/MVP/Dungeon/DungeonBootstrap.cs")]
        public void Death_GoesThroughTheSharedRingTransfer(string file)
        {
            var src = Read(file);
            StringAssert.Contains("PlayerDeath.Apply()", src);
            StringAssert.Contains("PlayerDeath.ToVillage(", src);
        }
    }
}
