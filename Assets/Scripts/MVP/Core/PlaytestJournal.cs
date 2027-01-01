using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TFC.Core
{
    /// <summary>
    /// Skládá řádky playtest logu a počítá délky (patro, výprava, boj s bossem). Čistá logika bez Unity:
    /// čas v sekundách předává volající, stavy hráče (HP, levely skillů) také. Každá metoda vrací řádky, které právě vznikly
    /// (jedna událost může dát víc řádků, např. konec patra a smrt), a přidává je do <see cref="Lines"/>.
    /// Formát řádku: <c>[mm:ss.f] událost klíč=hodnota klíč=hodnota</c>, anglicky, bez diakritiky, čísla vždy s tečkou
    /// (InvariantCulture), takže log je stejný i na českém Windows.
    /// </summary>
    public sealed class PlaytestJournal
    {
        private readonly List<string> lines = new List<string>();
        private float? runStart;
        private float? floorStart;
        private int floorNumber;

        public IReadOnlyList<string> Lines => lines;
        /// <summary>Délka patra, které se naposledy uzavřelo (s); 0, když žádné.</summary>
        public float LastFloorSeconds { get; private set; }
        /// <summary>Délka boje s posledním poraženým bossem (s); 0, když žádný.</summary>
        public float LastBossFightSeconds { get; private set; }
        /// <summary>Délka poslední ukončené výpravy (s); 0, když žádná.</summary>
        public float LastRunSeconds { get; private set; }
        public bool IsOnRun => runStart.HasValue;
        public bool IsOnFloor => floorStart.HasValue;

        /// <summary>Délka právě běžící výpravy v čase <paramref name="t"/> (0, když výprava neběží).</summary>
        public float RunSeconds(float t) => runStart.HasValue ? Math.Max(0f, t - runStart.Value) : 0f;

        // ---- formátování ----

        /// <summary>[mm:ss.f], minuty se nezalamují po hodině (95 min = 95:00.0).</summary>
        public static string Stamp(float t)
        {
            long tenths = (long)Math.Round(Math.Max(0f, t) * 10.0, MidpointRounding.AwayFromZero);
            long minutes = tenths / 600;
            long rest = tenths % 600;
            return string.Format(CultureInfo.InvariantCulture, "[{0:00}:{1:00}.{2}]", minutes, rest / 10, rest % 10);
        }

        /// <summary>Číslo s jedním desetinným místem a tečkou, bez ohledu na CurrentCulture.</summary>
        public static string Num(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);

        private static string Bool(bool v) => v ? "true" : "false";

        /// <summary>Hodnota bez mezer a bez znaků mimo ASCII (jedno slovo v řádku).</summary>
        public static string Word(string s)
        {
            if (string.IsNullOrEmpty(s)) return "none";
            var sb = new StringBuilder(s.Length);
            foreach (char c in s) sb.Append(c > ' ' && c < 127 ? c : '_');
            return sb.ToString();
        }

        private IReadOnlyList<string> Add(float t, string text)
        {
            return Add(t, new[] { text });
        }

        public IReadOnlyList<string> Hit(float t, string source, string attack, float damage, float health, bool blocked, bool behind, float defenseXp) =>
            Add(t, "player_hit source=" + Word(source) + " attack=" + Word(attack) + " damage=" + Num(damage)
                + " hp=" + Num(health) + " blocked=" + Bool(blocked) + " behind=" + Bool(behind) + " defense_xp=" + Num(defenseXp));

        public IReadOnlyList<string> Detail(float t, string action, string details) => Add(t, action + " " + details);

        private IReadOnlyList<string> Add(float t, params string[] texts)
        {
            var added = new List<string>(texts.Length);
            foreach (var text in texts)
            {
                var line = Stamp(t) + " " + text;
                lines.Add(line);
                added.Add(line);
            }
            return added;
        }

        /// <summary>Uzavře běžící patro a vrátí jeho řádek (nebo nic, když žádné patro neběží).</summary>
        private string CloseFloor(float t, string reason)
        {
            if (!floorStart.HasValue) return null;
            float seconds = Math.Max(0f, t - floorStart.Value);
            LastFloorSeconds = seconds;
            floorStart = null;
            return "floor_end floor=" + floorNumber.ToString(CultureInfo.InvariantCulture) + " seconds=" + Num(seconds) + " reason=" + reason;
        }

        private IReadOnlyList<string> AddAll(float t, string first, string second)
        {
            if (first == null) return Add(t, second);
            return Add(t, first, second);
        }

        private static string I(int v) => v.ToString(CultureInfo.InvariantCulture);

        // ---- události ----

        /// <summary>Začátek relace (spuštění hry). Verzi, typ buildu a datum předává volající.</summary>
        public IReadOnlyList<string> SessionStart(float t, string version, string buildType, string date)
            => Add(t, "session_start version=" + Word(version) + " build=" + Word(buildType) + " date=" + Word(date));

        /// <summary>Nepovinná hodnota na konec řádku; bez ní se klíč nepíše.</summary>
        private static string Optional(string key, string value) => value == null ? "" : " " + key + "=" + Word(value);

        public IReadOnlyList<string> RunStart(float t, int seed, string character = null)
        {
            runStart = t;
            floorStart = null;
            return Add(t, "run_start seed=" + I(seed) + Optional("character", character));
        }

        /// <summary>Odložená výprava pokračuje; délka se počítá od pokračování.</summary>
        public IReadOnlyList<string> RunResume(float t, int floor)
        {
            runStart = t;
            floorStart = null;
            return Add(t, "run_resume floor=" + I(floor));
        }

        public IReadOnlyList<string> FloorEnter(float t, int floor, bool bossArena, string layer = null)
        {
            floorStart = t;
            floorNumber = floor;
            return Add(t, "floor_enter floor=" + I(floor) + " boss=" + Bool(bossArena) + Optional("layer", layer));
        }

        /// <summary>Útěkové patro: uzavře předchozí (reason=escape). floor = kde se hráč otočil (podle něj síla nepřátel).</summary>
        public IReadOnlyList<string> EscapeEnter(float t, int floor, int step, string layer = null)
        {
            var end = CloseFloor(t, "escape");
            floorStart = t;
            floorNumber = floor;
            return AddAll(t, end, "escape_enter floor=" + I(floor) + " step=" + I(step) + Optional("layer", layer));
        }

        /// <summary>Sestup po schodech: uzavře patro (reason=descend).</summary>
        public IReadOnlyList<string> Descend(float t)
        {
            var end = CloseFloor(t, "descend");
            return end == null ? new string[0] : Add(t, end);
        }

        /// <summary>Smrt: uzavře patro (reason=death) a zapíše místo, příčinu a stav hráče. Výprava tím končí.</summary>
        public IReadOnlyList<string> Death(float t, int floor, int room, float x, float y, string cause, float maxHp, int melee, int defense, float bossLeft = -1f)
        {
            var end = CloseFloor(t, "death");
            float run = RunSeconds(t);
            LastRunSeconds = run;
            runStart = null;
            return AddAll(t, end,
                "death floor=" + I(floor) + " room=" + I(room) + " x=" + Num(x) + " y=" + Num(y) + " cause=" + Word(cause)
                + " max_hp=" + Num(maxHp) + " melee=" + I(melee) + " defense=" + I(defense) + " run_seconds=" + Num(run) + (bossLeft >= 0f ? " boss_hp_left=" + I((int)Math.Round(bossLeft * 100f)) + "%" : ""));
        }

        /// <summary>Návrat do vesnice po schodech nahoru: uzavře patro (reason=return). Výprava tím končí.</summary>
        public IReadOnlyList<string> Return(float t, int floor, int melee, int defense)
        {
            var end = CloseFloor(t, "return");
            float run = RunSeconds(t);
            LastRunSeconds = run;
            runStart = null;
            return AddAll(t, end,
                "return floor=" + I(floor) + " run_seconds=" + Num(run) + " melee=" + I(melee) + " defense=" + I(defense));
        }

        public IReadOnlyList<string> Food(float t, string item, string result)
            => Add(t, "food item=" + Word(item) + " result=" + Word(result));

        public IReadOnlyList<string> Potion(float t, string item, float heal)
            => Add(t, "potion item=" + Word(item) + " heal=" + Num(heal));

        public IReadOnlyList<string> WellSend(float t, string item, int floor)
            => Add(t, "well_send item=" + Word(item) + " floor=" + I(floor));

        public IReadOnlyList<string> WellCollect(float t, string item)
            => Add(t, "well_collect item=" + Word(item));

        public IReadOnlyList<string> SkillUp(float t, string skill, int level)
            => Add(t, "skill_up skill=" + Word(skill) + " level=" + I(level));

        public IReadOnlyList<string> Chest(float t, int floor)
            => Add(t, "chest floor=" + I(floor));

        public IReadOnlyList<string> RuneInserted(float t, string item, string rune)
            => Add(t, "rune_insert item=" + Word(item) + " rune=" + Word(rune));

        public IReadOnlyList<string> AbilityLearned(float t, string ability)
            => Add(t, "ability_learn ability=" + Word(ability));

        /// <summary>Hrobník oživil kostlivce.</summary>
        public IReadOnlyList<string> EnemyRevived(float t, string enemy)
            => Add(t, "enemy_revived enemy=" + Word(enemy));

        /// <summary>Truhla byla mimik.</summary>
        public IReadOnlyList<string> Mimic(float t, int floor)
            => Add(t, "mimic floor=" + I(floor));

        /// <summary>Kostěný rytíř se rozpadl (urna je celá), složil se zpátky, nebo hráč rozbil urnu.</summary>
        public IReadOnlyList<string> BossCollapsed(float t) => Add(t, "boss_collapsed");
        public IReadOnlyList<string> BossReassembled(float t) => Add(t, "boss_reassembled");
        public IReadOnlyList<string> UrnBroken(float t) => Add(t, "urn_broken");

        public IReadOnlyList<string> BossEngaged(float t, int melee, int defense, float hp)
            => Add(t, "boss_engaged melee=" + I(melee) + " defense=" + I(defense) + " hp=" + Num(hp) + " run_seconds=" + Num(RunSeconds(t)));

        /// <summary>Boss padl: uzavře patro (reason=boss_defeated). Délku boje počítá hra (BossAI), journal ji jen zapíše.</summary>
        public IReadOnlyList<string> BossDefeated(float t, float fightSeconds, float hpLeft, int melee, int defense)
        {
            var end = CloseFloor(t, "boss_defeated");
            LastBossFightSeconds = Math.Max(0f, fightSeconds);
            return AddAll(t, end,
                "boss_defeated fight_seconds=" + Num(LastBossFightSeconds) + " hp_left=" + Num(hpLeft) + " melee=" + I(melee) + " defense=" + I(defense));
        }
    }
}
