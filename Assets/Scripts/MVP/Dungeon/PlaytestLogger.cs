using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Playtest log (bod 7): poslouchá <see cref="GameEvents"/>, skládá řádky v <see cref="PlaytestJournal"/> a připisuje je
    /// do playtest-log.txt v Application.persistentDataPath (append, po každém řádku se soubor zavře, tedy i flush).
    /// Zapíná ho GameConfig.playtestLog (výchozí jen Development build) a nikdy se nezapne bez uložené hry
    /// (GameSession.Saves == null je bot a PlayMode testy, ty nesmí psát do hráčova logu).
    /// Chyba zápisu (plný disk, zamčený soubor) hru nesmí shodit: zaloguje se jednou Debug.LogWarning a další řádky se zkusí dál.
    /// </summary>
    public static class PlaytestLogger
    {
        public const string FileName = "playtest-log.txt";

        /// <summary>Cesta k logu místo výchozí (testy). null = persistentDataPath/playtest-log.txt.</summary>
        public static string PathOverride;

        /// <summary>Skládá řádky; sdílený mezi všemi událostmi celé relace.</summary>
        public static PlaytestJournal Journal { get; private set; } = new PlaytestJournal();

        /// <summary>Přihlášeno ke GameEvents (log je zapnutý).</summary>
        public static bool Installed { get; private set; }

        private static bool headerWritten;
        private static bool warned;
        private static readonly Queue<(float time, string state)> recent = new Queue<(float, string)>();
        private static float traceAt;

        public static string LogPath => PathOverride ?? Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>
        /// Zapne nebo vypne log podle configu. Idempotentní: opakované volání (každá scéna ho volá ve svém bootstrapu)
        /// se přihlásí ke GameEvents jen jednou. Hlavičku relace zapíše jen při prvním zapnutí.
        /// </summary>
        public static void Install(GameConfig config)
        {
            bool enabled = config != null
                && GameSession.Saves != null
                && PlaytestLogPolicy.IsEnabled(config.playtestLog, Debug.isDebugBuild);
            if (!enabled) { Uninstall(); return; }
            if (Installed) return;
            Installed = true;
            Subscribe();
            if (!headerWritten)
            {
                headerWritten = true;
                string build = Application.isEditor ? "editor" : (Debug.isDebugBuild ? "development" : "release");
                WriteSessionHeader(Application.version, build, DateTime.Now.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture));
            }
        }

        /// <summary>Odhlásí se ze všech událostí (vypnutý log, konec testu).</summary>
        public static void Uninstall()
        {
            if (!Installed) return;
            Installed = false;
            Unsubscribe();
        }

        /// <summary>Zahodí nasbíraný stav (nová prázdná journal, hlavička se zapíše znovu). Pro testy.</summary>
        public static void ResetForTests()
        {
            Uninstall();
            Journal = new PlaytestJournal();
            headerWritten = false;
            warned = false;
            ClearTrace();
        }

        private static float Now => Time.realtimeSinceStartup;

        /// <summary>Zapíše hlavičku relace (verze hry, typ buildu, datum). Veřejné kvůli testu.</summary>
        public static void WriteSessionHeader(string version, string buildType, string date)
        {
            Append(Journal.SessionStart(Now, version, buildType, date));
        }

        /// <summary>Připíše řádky na konec souboru. Chyba I/O se jednou ohlásí a hra pokračuje. Veřejné kvůli testu.</summary>
        public static void Append(IReadOnlyList<string> lines)
        {
            if (lines == null || lines.Count == 0) return;
            try
            {
                string path = LogPath;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var sb = new StringBuilder();
                foreach (var l in lines) sb.Append(l).Append('\n');
                File.AppendAllText(path, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception e)
            {
                if (warned) return;
                warned = true;
                Debug.LogWarning("[PlaytestLog] Zápis do logu selhal (další chyby se už nehlásí): " + e.Message);
            }
        }

        private static int Melee => GameSession.State != null ? GameSession.State.Skills.Melee.Level : 0;
        private static int Defense => GameSession.State != null ? GameSession.State.Skills.Defense.Level : 0;
        private static float MaxHp => GameSession.Stats != null ? GameSession.Stats.MaxHp : 0f;

        private static void Subscribe()
        {
            GameEvents.RunStarted += OnRunStarted;
            GameEvents.RunResumed += OnRunResumed;
            GameEvents.FloorEntered += OnFloorEntered;
            GameEvents.Descended += OnDescended;
            GameEvents.EscapeFloorEntered += OnEscapeFloor;
            GameEvents.ReturnedToVillage += OnReturned;
            GameEvents.PlayerDied += OnDied;
            GameEvents.FoodEaten += OnFood;
            GameEvents.PotionUsed += OnPotion;
            GameEvents.WellSent += OnWellSent;
            GameEvents.WellCollected += OnWellCollected;
            GameEvents.SkillLevelUp += OnSkillUp;
            GameEvents.ChestOpened += OnChest;
            GameEvents.RuneInserted += OnRuneInserted;
            GameEvents.AbilityLearned += OnAbilityLearned;
            GameEvents.EnemyRevived += OnEnemyRevived;
            GameEvents.MimicRevealed += OnMimic;
            GameEvents.BossEngaged += OnBossEngaged;
            GameEvents.BossCollapsed += OnBossCollapsed;
            GameEvents.BossReassembled += OnBossReassembled;
            GameEvents.UrnBroken += OnUrnBroken;
            GameEvents.BossDefeated += OnBossDefeated;
        }

        private static void Unsubscribe()
        {
            GameEvents.RunStarted -= OnRunStarted;
            GameEvents.RunResumed -= OnRunResumed;
            GameEvents.FloorEntered -= OnFloorEntered;
            GameEvents.Descended -= OnDescended;
            GameEvents.EscapeFloorEntered -= OnEscapeFloor;
            GameEvents.ReturnedToVillage -= OnReturned;
            GameEvents.PlayerDied -= OnDied;
            GameEvents.FoodEaten -= OnFood;
            GameEvents.PotionUsed -= OnPotion;
            GameEvents.WellSent -= OnWellSent;
            GameEvents.WellCollected -= OnWellCollected;
            GameEvents.SkillLevelUp -= OnSkillUp;
            GameEvents.ChestOpened -= OnChest;
            GameEvents.RuneInserted -= OnRuneInserted;
            GameEvents.AbilityLearned -= OnAbilityLearned;
            GameEvents.EnemyRevived -= OnEnemyRevived;
            GameEvents.MimicRevealed -= OnMimic;
            GameEvents.BossEngaged -= OnBossEngaged;
            GameEvents.BossCollapsed -= OnBossCollapsed;
            GameEvents.BossReassembled -= OnBossReassembled;
            GameEvents.UrnBroken -= OnUrnBroken;
            GameEvents.BossDefeated -= OnBossDefeated;
        }

        private static string Character => GameSession.Character != null ? GameSession.Character.Id : null;

        private static string LayerOf(int floor)
        {
            var cfg = GameSession.Config != null ? GameSession.Config.FloorFor(floor) : null;
            return cfg != null && cfg.Layer != null ? cfg.Layer.Id : null;
        }

        private static void OnRunStarted(int seed) { ClearTrace(); Append(Journal.RunStart(Now, seed, Character)); }
        private static void OnRunResumed(int floor) { ClearTrace(); Append(Journal.RunResume(Now, floor)); }

        private static void ClearTrace() { recent.Clear(); traceAt = 0f; }

        public static void PlayerHit(string source, string attack, float damage, bool blocked, bool behind, float xp)
        {
            if (Installed) Append(Journal.Hit(Now, source, attack, damage, Mathf.Max(0, GameSession.PlayerHp), blocked, behind, xp));
        }

        public static void Detail(string action, string details)
        {
            if (Installed) Append(Journal.Detail(Now, action, details));
        }

        public static void Trace(PlayerController player, bool dying = false)
        {
            if (!Installed || !GameSession.State.IsOnRun || (!dying && (Time.deltaTime <= 0f || Now < traceAt))) return;
            float now = Now;
            traceAt = now + 0.5f;
            Vector2 at = player.transform.position;
            float nearest = float.PositiveInfinity;
            foreach (var e in EnemyController.All)
                if (e != null && e.CanBeHit) nearest = Mathf.Min(nearest, Vector2.Distance(e.transform.position, at));
            string distance = float.IsPositiveInfinity(nearest) ? "none" : PlaytestJournal.Num(nearest);
            bool backing = Vector2.Dot(player.MoveDir, player.AimDir) < -0.5f;
            string state = "xy=" + PlaytestJournal.Num(at.x) + "," + PlaytestJournal.Num(at.y)
                + " shield=" + (player.Abilities.Blocking ? "up" : "down")
                + " attack=" + (player.SinceAttack < 0.3f ? "true" : "false")
                + " backing=" + (backing ? "true" : "false") + " enemy_distance=" + distance;
            recent.Enqueue((now, state));
            while (recent.Count > 0 && now - recent.Peek().time > 10f) recent.Dequeue();
            if (!dying) return;
            var lines = new List<string>();
            foreach (var point in recent) lines.AddRange(Journal.Detail(point.time, "death_trace", point.state));
            Append(lines);
            ClearTrace();
        }
        private static void OnFloorEntered(int floor, bool boss) => Append(Journal.FloorEnter(Now, floor, boss, LayerOf(floor)));
        private static void OnEscapeFloor(int floor, int mapFloor, int step) => Append(Journal.EscapeEnter(Now, floor, step, LayerOf(mapFloor)));
        private static void OnDescended(int from) => Append(Journal.Descend(Now));
        private static void OnReturned(int floor) => Append(Journal.Return(Now, floor, Melee, Defense));
        private static void OnDied(int floor, int room, Vector2 pos, string cause) => Append(Journal.Death(Now, floor, room, pos.x, pos.y, cause, MaxHp, Melee, Defense, BossLeft()));
        /// <summary>Kolik životů (0–1) zbývalo bossovi, u kterého hráč umřel; −1 = u žádného.</summary>
        private static float BossLeft()
        {
            foreach (var e in EnemyController.All) if (e != null && e.Definition != null && e.Definition.IsBoss && e.MaxHp > 0f) return e.Hp / e.MaxHp;
            return -1f;
        }
        private static void OnFood(string item, string result) => Append(Journal.Food(Now, item, result));
        private static void OnPotion(string item, float heal) => Append(Journal.Potion(Now, item, heal));
        private static void OnWellSent(string item, int floor) => Append(Journal.WellSend(Now, item, floor));
        private static void OnWellCollected(string item) => Append(Journal.WellCollect(Now, item));
        private static void OnSkillUp(string skill, int level) => Append(Journal.SkillUp(Now, skill, level));
        private static void OnChest(int floor) => Append(Journal.Chest(Now, floor));
        private static void OnRuneInserted(string item, string rune) => Append(Journal.RuneInserted(Now, item, rune));
        private static void OnAbilityLearned(string ability) => Append(Journal.AbilityLearned(Now, ability));
        private static void OnEnemyRevived(string enemy) => Append(Journal.EnemyRevived(Now, enemy));
        private static void OnMimic(int floor) => Append(Journal.Mimic(Now, floor));
        private static void OnBossCollapsed() => Append(Journal.BossCollapsed(Now));
        private static void OnBossReassembled() => Append(Journal.BossReassembled(Now));
        private static void OnUrnBroken() => Append(Journal.UrnBroken(Now));
        private static void OnBossEngaged() => Append(Journal.BossEngaged(Now, Melee, Defense, GameSession.PlayerHp));
        private static void OnBossDefeated(float fightSeconds) => Append(Journal.BossDefeated(Now, fightSeconds, GameSession.PlayerHp, Melee, Defense));
    }
}
