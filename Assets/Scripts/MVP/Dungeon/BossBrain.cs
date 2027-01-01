using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Společný základ bossů: boj začne, až hráče uvidí, měří se jeho délka a po smrti bosse se uklidí aréna a otevře cesta dál.
    /// Co boss v boji dělá, je v <see cref="Fight"/>.
    /// </summary>
    public abstract class BossBrain : EnemyBrain
    {
        private float fightTime;

        protected DungeonBootstrap Arena { get; private set; }
        /// <summary>Vyvolal ho pán zla: jeho smrtí boj nekončí, jen se o ní dozví ten, kdo ho vyvolal.</summary>
        public bool Summoned { get; set; }
        /// <summary>Boj začal (hráč bosse viděl).</summary>
        public bool HasEngaged { get; private set; }
        public bool IsDefeated { get; private set; }
        /// <summary>Teď ho nic nezraní, dokud hráč neudělá něco jiného (rozbije krystaly, obejde štít).</summary>
        public virtual bool Immune => false;
        /// <summary>Boss ostatním neuhýbá.</summary>
        public override bool Committed => true;
        public override bool Patrols => false;

        protected override void OnInit() => Body.Died += OnBossDied;

        /// <summary>Volá DungeonBootstrap po vytvoření bosse: aréna kvůli průchozím buňkám, seznamu nepřátel a otevření schodů.</summary>
        public virtual void Setup(DungeonBootstrap arena) => Arena = arena;

        public sealed override void Tick(float dt)
        {
            if (IsDefeated) return;
            if (!HasEngaged)
            {
                if (Body.Dist > Body.Definition.ChaseRange || LineOfSight.Blocked(transform.position, Body.Player.transform.position)) return;
                HasEngaged = true;
                if (!Summoned)
                {
                    if (GameSession.State.Log.MeetBoss(Body.Definition.Id))
                        GameSession.AutoSave.Save(GameSession.State, SaveReason.Progress);
                    GameEvents.RaiseBossEngaged();
                }
            }
            fightTime += dt;
            Fight(dt);
        }

        protected void LogPhase(string phase)
        {
            if (PlaytestLogger.Installed)
                PlaytestLogger.Detail("boss_phase", "boss=" + Body.Definition.Id + " phase=" + phase
                    + " hp=" + PlaytestJournal.Num(Body.Hp) + " fight_s=" + PlaytestJournal.Num(fightTime));
        }

        protected abstract void Fight(float dt);

        /// <summary>Boss padl: zmizí všechno, co v aréně nechal.</summary>
        protected abstract void CleanUp();

        /// <summary>Věta o smrti bosse; kudy se jde dál, doplní aréna.</summary>
        protected abstract string DefeatText { get; }

        /// <summary>Mluví sám (učitel): jeho poslední slova patří do rámečku s řečí, ne do hlášky.</summary>
        protected virtual bool Speaks => false;

        private void OnBossDied(EnemyController boss)
        {
            if (IsDefeated) return;
            IsDefeated = true;
            CleanUp();
            if (Summoned) return;
            string way = Arena != null ? " " + Arena.OnBossDefeated(boss.Definition.Id, boss.transform.position) : "";
            if (Speaks)
            {
                GameSession.Speak(DefeatText);
                if (way != "") GameSession.Say(way.Trim());
            }
            else GameSession.Say(DefeatText + way);
            Achievements.BossDown(boss.Definition.Behavior);
            GameEvents.RaiseBossDefeated(fightTime); // délka boje v sekundách
        }
    }
}
