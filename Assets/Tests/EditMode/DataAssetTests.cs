using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TFC.Tests
{
    /// <summary>
    /// Konvence: čísla patří do assetů, ne do kódu. Pole, které v souboru chybí, si Unity potichu doplní výchozí hodnotou z C#, takže
    /// v Inspectoru vypadá jako nastavené, ale změna kódu ho změní taky.
    /// </summary>
    public class DataAssetTests
    {
        [Test]
        public void EveryNumber_IsWrittenInTheAssetFile()
        {
            var missing = new List<string>();
            int checkedAssets = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/Data" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var yaml = File.ReadAllText(path).Replace("\r\n", "\n");
                var p = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(path)).GetIterator();
                checkedAssets++;
                for (bool children = true; p.NextVisible(children); children = false)
                    if (!yaml.Contains("\n  " + p.name + ":")) missing.Add(Path.GetFileName(path) + ": " + p.name);
            }
            Assert.Greater(checkedAssets, 50);
            Assert.IsEmpty(missing, "spusť TFC/Data/Write all numbers into assets\n" + string.Join("\n", missing));
        }
    }
}
