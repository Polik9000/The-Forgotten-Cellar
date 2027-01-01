using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace TFC.Tests
{
    /// <summary>TODO 2b a 3: klávesy 5–8 nic nedělají a pravé tlačítko myši se v MVP nepoužívá (kontrola zdrojáků, běží i bez Unity).</summary>
    public class InputSourceTests
    {
        private static string ProjectRoot()
        {
            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "Scripts"))) dir = dir.Parent;
            if (dir == null) dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets", "Scripts"))) dir = dir.Parent;
            Assert.IsNotNull(dir, "Kořen projektu nenalezen");
            return dir.FullName;
        }

        [Test]
        public void KeyboardInput_ReadsOnlyAlpha1To4ForTheHotbar()
        {
            var src = File.ReadAllText(Path.Combine(ProjectRoot(), "Assets/Scripts/MVP/Dungeon/PlayerInput.cs"));
            var digits = new System.Collections.Generic.HashSet<string>();
            foreach (Match m in Regex.Matches(src, @"KeyCode\.(Alpha\d|Keypad\d)")) digits.Add(m.Groups[1].Value);
            CollectionAssert.AreEquivalent(new[] { "Alpha1", "Alpha2", "Alpha3", "Alpha4" }, digits);
        }

        [Test]
        public void Inventory_AcceptsOnlyHotbarSlots1To4()
        {
            var inv = new TFC.Core.Inventory();
            foreach (int n in new[] { 0, 5, 6, 7, 8, 9 })
            {
                Assert.IsFalse(inv.SelectHotbar(n), "klávesa " + n);
                Assert.AreEqual(1, inv.SelectedHotbar);
            }
        }

        [Test]
        public void RightMouseButton_IsReadOnlyByThePlayerInput()
        {
            var root = Path.Combine(ProjectRoot(), "Assets", "Scripts", "MVP");
            int files = 0;
            foreach (var file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                files++;
                if (Path.GetFileName(file) == "PlayerInput.cs") continue; // schopnost třídy (A4)
                var src = File.ReadAllText(file).Replace(" ", "");
                StringAssert.DoesNotContain("GetMouseButton(1)", src, file);
                StringAssert.DoesNotContain("GetMouseButtonDown(1)", src, file);
                StringAssert.DoesNotContain("GetMouseButtonUp(1)", src, file);
                StringAssert.DoesNotContain("InputButton.Right", src, file);
            }
            Assert.Greater(files, 10, "kontrola musí něco procházet");
        }
    }
}
