using System;
using System.Collections.Generic;

namespace TFC.Core
{
    [Serializable] public sealed class DeathRecord { public int run, floor; public string cause = ""; }
    [Serializable] public sealed class BossRecord { public string boss = ""; public int run; }

    /// <summary>Statistiky uložené hry pro ladění obtížnosti. Žádné osobní údaje.</summary>
    public sealed class PlayLog
    {
        public const int DeathsKept = 20;
        public int Runs { get; set; }
        public double PlaySeconds { get; set; }
        /// <summary>Který běh poprvé porazil kterého bosse.</summary>
        public List<BossRecord> Bosses { get; } = new List<BossRecord>();
        public List<BossRecord> BossMeetings { get; } = new List<BossRecord>();
        public List<DeathRecord> Deaths { get; } = new List<DeathRecord>();

        public void Tick(float dt) { if (dt > 0) PlaySeconds += dt; }

        public bool MeetBoss(string boss)
        {
            if (BossMeetings.Exists(b => b.boss == boss && b.run == Runs)) return false;
            BossMeetings.Add(new BossRecord { boss = boss, run = Runs });
            return true;
        }

        public int MeetingsWith(string boss) => BossMeetings.FindAll(b => b.boss == boss).Count;

        public void RestoreLegacyMotherMeetings(string boss, int floor)
        {
            var runs = new HashSet<int>();
            foreach (var b in Bosses) if (b.boss == boss) runs.Add(b.run);
            foreach (var d in Deaths) if (d.floor == floor) runs.Add(d.run);
            foreach (int run in runs) BossMeetings.Add(new BossRecord { boss = boss, run = run });
        }

        public void BossBeaten(string boss)
        {
            if (string.IsNullOrEmpty(boss) || Bosses.Exists(b => b.boss == boss)) return;
            Bosses.Add(new BossRecord { boss = boss, run = Runs });
        }

        public void Died(int floor, string cause)
        {
            Deaths.Add(new DeathRecord { run = Runs, floor = floor, cause = cause ?? "unknown" });
            if (Deaths.Count > DeathsKept) Deaths.RemoveRange(0, Deaths.Count - DeathsKept);
        }
    }
}
