using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TFC.Core;
using TFC.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TFC.Tests
{
    /// <summary>Game vrstva playtest logu: zápis do souboru, vypnutí bez uložené hry, odolnost proti chybě I/O.</summary>
    public class PlaytestLoggerTests
    {
        private string dir, file;
        private GameConfig config;

        [SetUp]
        public void SetUp()
        {
            dir = Path.Combine(Path.GetTempPath(), "tfc_playtest_" + System.Guid.NewGuid().ToString("N"));
            file = Path.Combine(dir, "sub", "playtest-log.txt"); // podsložka ještě neexistuje, logger ji musí vytvořit
            PlaytestLogger.ResetForTests();
            PlaytestLogger.PathOverride = file;
            config = ScriptableObject.CreateInstance<GameConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            PlaytestLogger.ResetForTests();
            PlaytestLogger.PathOverride = null;
            GameSession.Saves = null;
            Object.DestroyImmediate(config);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        [Test]
        public void HeaderAndLines_AreAppendedToTheFile()
        {
            PlaytestLogger.WriteSessionHeader("0.9.1", "test", "2026-12-22T10:00:00");
            PlaytestLogger.Append(PlaytestLogger.Journal.RunStart(1f, 42));
            PlaytestLogger.Append(PlaytestLogger.Journal.FloorEnter(1.5f, 1, false));
            Assert.IsTrue(File.Exists(file));
            var lines = File.ReadAllLines(file);
            Assert.AreEqual(3, lines.Length);
            StringAssert.Contains("session_start version=0.9.1 build=test date=2026-12-22T10:00:00", lines[0]);
            StringAssert.Contains("run_start seed=42", lines[1]);
            StringAssert.Contains("floor_enter floor=1 boss=false", lines[2]);
        }

        [Test]
        public void Append_AddsToTheEnd_NotOverwrites()
        {
            PlaytestLogger.Append(PlaytestLogger.Journal.Chest(1f, 1));
            PlaytestLogger.Append(PlaytestLogger.Journal.Chest(2f, 2));
            var lines = File.ReadAllLines(file);
            Assert.AreEqual(2, lines.Length);
            StringAssert.Contains("chest floor=1", lines[0]);
            StringAssert.Contains("chest floor=2", lines[1]);
        }

        [Test]
        public void Install_WithoutSaveFile_StaysOff()
        {
            GameSession.Saves = null; // bot a PlayMode testy
            config.playtestLog = PlaytestLogMode.Always;
            PlaytestLogger.Install(config);
            Assert.IsFalse(PlaytestLogger.Installed);
            GameEvents.RaiseRunStarted(1);
            Assert.IsFalse(File.Exists(file));
        }

        [Test]
        public void Install_ModeOff_StaysOff()
        {
            GameSession.Saves = new SaveFile(Path.Combine(dir, "save.json"));
            config.playtestLog = PlaytestLogMode.Off;
            PlaytestLogger.Install(config);
            Assert.IsFalse(PlaytestLogger.Installed);
            GameEvents.RaiseRunStarted(1);
            Assert.IsFalse(File.Exists(file));
        }

        [Test]
        public void Install_IsIdempotent_AndLogsGameEventsOnce()
        {
            GameSession.Saves = new SaveFile(Path.Combine(dir, "save.json"));
            config.playtestLog = PlaytestLogMode.Always;
            PlaytestLogger.Install(config);
            PlaytestLogger.Install(config);
            PlaytestLogger.Install(config);
            Assert.IsTrue(PlaytestLogger.Installed);
            GameEvents.RaiseRunStarted(5);
            GameEvents.RaiseFloorEntered(1, false);
            GameEvents.RaiseChestOpened(1);
            var text = File.ReadAllText(file);
            Assert.AreEqual(1, Regex.Matches(text, "session_start").Count);
            Assert.AreEqual(1, Regex.Matches(text, "run_start seed=5").Count);
            Assert.AreEqual(1, Regex.Matches(text, "floor_enter floor=1 boss=false").Count);
            Assert.AreEqual(1, Regex.Matches(text, "chest floor=1").Count);
        }

        [Test]
        public void Uninstall_StopsLogging()
        {
            GameSession.Saves = new SaveFile(Path.Combine(dir, "save.json"));
            config.playtestLog = PlaytestLogMode.Always;
            PlaytestLogger.Install(config);
            PlaytestLogger.Uninstall();
            GameEvents.RaiseRunStarted(9);
            StringAssert.DoesNotContain("run_start", File.ReadAllText(file));
        }

        [Test]
        public void IoFailure_DoesNotThrow_AndWarnsOnce()
        {
            // cesta vede „přes“ soubor, takže složku nejde vytvořit
            var blocker = Path.Combine(dir, "blocker");
            Directory.CreateDirectory(dir);
            File.WriteAllText(blocker, "x");
            PlaytestLogger.PathOverride = Path.Combine(blocker, "log.txt");
            LogAssert.Expect(LogType.Warning, new Regex("PlaytestLog"));
            Assert.DoesNotThrow(() =>
            {
                PlaytestLogger.Append(PlaytestLogger.Journal.Chest(1f, 1));
                PlaytestLogger.Append(PlaytestLogger.Journal.Chest(2f, 1)); // druhá chyba se už nehlásí
            });
        }
    }
}
