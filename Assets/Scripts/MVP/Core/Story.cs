using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>S kým se dá ve vesnici mluvit o domě (prvních šest je ve stejném pořadí jako SpecialistId).</summary>
    public enum TalkerId { Tracker, Fence, Knight, Archer, Mage, Priest, Guard, Disenchanter }

    /// <summary>Co hráč o kobce ví (A9). Ukládá se a smrt na to nemá vliv.</summary>
    public sealed class StoryState
    {
        private readonly List<string> diaries = new List<string>();
        private readonly HashSet<string> heard = new HashSet<string>();

        /// <summary>Id nalezených deníků v pořadí, jak je hráč našel.</summary>
        public IReadOnlyList<string> Diaries => diaries;
        public IEnumerable<string> Heard => heard;
        public int DeepestFloor { get; private set; }
        /// <summary>Pán zla padl.</summary>
        public bool Finished { get; set; }
        /// <summary>Závěr se má ještě ukázat (pán zla padl a hráč zatím nevyšel ven).</summary>
        public bool EndingPending { get; set; }

        public bool Has(string diary) => diaries.Contains(diary);
        public bool Find(string diary)
        {
            if (string.IsNullOrEmpty(diary) || Has(diary)) return false;
            diaries.Add(diary);
            return true;
        }

        public void Reach(int floor) => DeepestFloor = Math.Max(DeepestFloor, floor);

        public bool HasHeard(string line) => heard.Contains(line);
        public void Hear(string line) { if (!string.IsNullOrEmpty(line)) heard.Add(line); }
    }

    /// <summary>Kdy se věta řekne: až když má hráč dost deníků, případně až po konci.</summary>
    public readonly struct TalkGate
    {
        public int Diaries { get; }
        public bool AfterEnd { get; }
        public TalkGate(int diaries, bool afterEnd) { Diaries = diaries; AfterEnd = afterEnd; }
        public bool IsOpen(StoryState s) => s.Diaries.Count >= Diaries && (!AfterEnd || s.Finished);
    }

    public static class StoryRules
    {
        /// <summary>Pořadí věty, kterou teď člověk řekne: poslední, na kterou už hráč má. -1 = nemá co říct.</summary>
        public static int CurrentLine(IReadOnlyList<TalkGate> lines, StoryState s)
        {
            for (int i = lines.Count - 1; i >= 0; i--) if (lines[i].IsOpen(s)) return i;
            return -1;
        }
    }
}
