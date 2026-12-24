using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests.EditMode
{
    /// <summary>Čeština a angličtina: přepnutí, dosazování hodnot a úplnost překladu (texty v kódu, názvy v assetech, znaky ve fontu).</summary>
    public class LocTests
    {
        [SetUp] public void SetUp() => Loc.Set(Language.English);
        [TearDown] public void TearDown() => Loc.Set(Language.English);

        [Test]
        public void Czech_TranslatesText_EnglishKeepsTheOriginal()
        {
            Assert.AreEqual("Backpack", Loc.T("Backpack"));
            Loc.Set(Language.Czech);
            Assert.AreEqual("Batoh", Loc.T("Backpack"));
        }

        /// <summary>Chybějící překlad nesmí udělat prázdné místo ani pád.</summary>
        [Test]
        public void TextWithoutTranslation_StaysInEnglish()
        {
            Loc.Set(Language.Czech);
            Assert.AreEqual("Nobody translated this", Loc.T("Nobody translated this"));
            Assert.IsNull(Loc.T(null));
        }

        [Test]
        public void Format_FillsValues_WithADecimalPointInBothLanguages()
        {
            var before = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("cs-CZ"); // desetinná čárka
                Assert.AreEqual("Heals 2.5", Loc.F("Heals {0}", 2.5f));
                Loc.Set(Language.Czech);
                Assert.AreEqual("Koupeno: Chléb za 3", Loc.F("Bought {0} for {1}", "Chléb", 3));
                Assert.AreEqual("Vyléčí 2.5", Loc.F("Heals {0}", 2.5f));
            }
            finally { System.Threading.Thread.CurrentThread.CurrentCulture = before; }
        }

        [Test]
        public void Changed_FiresOnlyWhenTheLanguageReallyChanges()
        {
            int fired = 0;
            Action count = () => fired++;
            Loc.Changed += count;
            try
            {
                Loc.Set(Language.English);
                Assert.AreEqual(0, fired);
                Loc.Set(Language.Czech);
                Loc.Set(Language.Czech);
                Assert.AreEqual(1, fired);
            }
            finally { Loc.Changed -= count; }
        }

        [Test]
        public void EveryTextInTheCode_HasACzechTranslation()
        {
            var missing = CodeTexts().Where(t => !CzechTexts.All.ContainsKey(t)).Distinct().ToList();
            Assert.IsEmpty(missing, "Bez překladu: " + string.Join(" | ", missing));
            Assert.Greater(CodeTexts().Count(), 80, "test texty v kódu nenašel, změnil se zápis?");
        }

        /// <summary>Hláška napsaná rovnou do Say by v české hře svítila anglicky.</summary>
        [Test]
        public void EveryMessage_GoesThroughTheTranslation()
        {
            var direct = Sources().SelectMany(s => Regex.Matches(s.text, @"\bSay\(\s*(""|[^;]*[?:+]\s*"")[^;]*;").Cast<Match>().Select(m => s.file + ": " + m.Value.Trim())).ToList();
            direct.RemoveAll(d => d.Contains("Loc."));
            Assert.IsEmpty(direct, string.Join("\n", direct));
        }

        [Test]
        public void EveryNameInTheData_HasACzechTranslation()
        {
            var names = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:ItemDefinition")) names.Add(Name(guid));
            foreach (var guid in AssetDatabase.FindAssets("t:EnemyDefinition")) names.Add(Name(guid));
            foreach (var guid in AssetDatabase.FindAssets("t:LayerConfig")) names.Add(Name(guid));
            // u postav se jméno (Kryštof) nepřekládá, třída a texty ano
            foreach (var guid in AssetDatabase.FindAssets("t:PlayerDefinition"))
                names.AddRange(new[] { Text(guid, "className"), Text(guid, "description"), Text(guid, "introFirstPage") }.Where(t => t != ""));
            Assert.Greater(names.Count, 15);
            foreach (var guid in AssetDatabase.FindAssets("t:AbilityDefinition")) names.AddRange(new[] { Text(guid, "displayName"), Text(guid, "description") });
            names.AddRange(IntroSequence.DefaultPages);
            var story = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset").story;
            names.AddRange(story.diaries.SelectMany(d => new[] { d.title, d.text }).Concat(story.talks.SelectMany(t => t.lines).Select(l => l.text)).Concat(story.ending));
            foreach (var guid in AssetDatabase.FindAssets("t:SummonDefinition")) names.Add(Text(guid, "line"));
            names.AddRange(new[] { ItemType.Weapon, ItemType.Gear, ItemType.Food, ItemType.Consumable }.Select(t => t.ToString()));
            names.AddRange(new[] { GearSlot.Head, GearSlot.Body, GearSlot.Legs }.Select(t => t.ToString()));
            names.AddRange(new[] { ItemOrigin.Village, ItemOrigin.Dungeon }.Select(t => t.ToString()));
            names.AddRange(SkillSet.All.Select(s => s.ToString()));
            var missing = names.Where(n => !CzechTexts.All.ContainsKey(n)).Distinct().ToList();
            Assert.IsEmpty(missing, "Bez překladu: " + string.Join(" | ", missing));
        }

        /// <summary>Překlad bez {0} by zahodil hodnotu, {1} navíc by hru shodil výjimkou.</summary>
        [Test]
        public void EveryTranslation_KeepsThePlaceholders()
        {
            string Holes(string s) => string.Join(",", Regex.Matches(s, @"\{\d+\}").Cast<Match>().Select(m => m.Value).Distinct().OrderBy(x => x));
            foreach (var kv in CzechTexts.All)
            {
                Assert.AreEqual(Holes(kv.Key), Holes(kv.Value), kv.Key);
                Assert.IsNotEmpty(kv.Value.Trim(), kv.Key);
            }
            Assert.IsNotEmpty(CzechTexts.All);
        }

        /// <summary>Silkscreen, který je ve hře, má jen anglické znaky; háčky a čárky dodává záložní font SilkscreenCzech.</summary>
        [Test]
        public void GameFont_HasEveryCharacterOfTheTranslation()
        {
            var font = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset").font;
            // jen vlastní font a jeho záloha: obecná záloha TextMesh Pro (Liberation Sans) by písmeno taky ukázala, ale úplně jiným stylem
            bool Has(char c) => font.HasCharacter(c) || font.fallbackFontAssetTable.Any(f => f != null && f.HasCharacter(c));
            var needed = new HashSet<char>("áčďéěíňóřšťúůýžÁČĎÉĚÍŇÓŘŠŤÚŮÝŽ");
            foreach (var kv in CzechTexts.All) foreach (char c in kv.Key + kv.Value) if (c != '\n') needed.Add(c);
            var missing = needed.Where(c => !Has(c)).ToArray();
            Assert.IsEmpty(missing, "Ve fontu chybí: " + new string(missing));
        }

        /// <summary>Písmena s háčky jsou z vedlejšího fontu; s jinými mezerami by se slova trhala („TUTORIÁ L“).</summary>
        [TestCase("CERVENA", "ČERVENÁ")]
        [TestCase("DUM", "DŮM")]
        [TestCase("TUTORIAL", "TUTORIÁL")]
        public void AccentedLetters_TakeAsMuchRoomAsPlainOnes(string plain, string accented)
        {
            var go = new UnityEngine.GameObject("text");
            try
            {
                var t = go.AddComponent<TMPro.TextMeshPro>();
                t.font = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Data/GameConfig.asset").font;
                t.fontSize = 36;
                Assert.AreEqual(t.GetPreferredValues(plain).x, t.GetPreferredValues(accented).x, 0.01f);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        private static string Name(string guid) => Text(guid, "displayName");

        private static string Text(string guid, string field) =>
            new SerializedObject(AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid))).FindProperty(field).stringValue;

        private static IEnumerable<(string file, string text)> Sources() =>
            Directory.GetFiles("Assets/Scripts/MVP", "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.EndsWith("CzechTexts.cs") && !f.EndsWith("Loc.cs"))
                .Select(f => (Path.GetFileName(f), File.ReadAllText(f)));

        /// <summary>Texty, které kód posílá do překladu: Loc.T, Loc.F, Loc.Key a popisky napojené přes Localize.</summary>
        private static IEnumerable<string> CodeTexts() =>
            Sources().SelectMany(s => Regex.Matches(s.text, @"(?:Loc\.(?:T|F|Key)|\.Localize)\(\s*""((?:[^""\\]|\\.)*)""").Cast<Match>())
                .Select(m => Regex.Unescape(m.Groups[1].Value));
    }
}
