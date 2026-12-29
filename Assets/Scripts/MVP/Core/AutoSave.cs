using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Proč se hra uložila (pro testy a log).</summary>
    public enum SaveReason
    {
        NewGame,
        IntroSeen,
        Bought,
        Sold,
        WellCollected,
        RunesChanged,
        Learned,
        VillageChanged,
        StoryChanged,
        ReturnedToVillage,
        Died,
        RunStarted,
        FloorChanged,
        WellSent,
        Quit,
        /// <summary>Průběžně během patra a při odložení hry na pozadí.</summary>
        Progress,
        SettingsChanged,
    }

    /// <summary>
    /// Herní akce, po kterých se ukládá (TODO 13): návrat do vesnice, smrt, každý nákup a prodej, vyzvednutí ze studny,
    /// a během výpravy sestup, další patro a poslání studnou. Zápis dělá předaný delegát (v Unity SaveFile, v testech záznam).
    /// Odmítnutá akce (málo mincí, plný batoh…) nic neuloží.
    /// Uložení během výpravy s sebou nese rozehrané patro (<see cref="SuspendedRun"/>), takže se po vypnutí hry pokračuje tam, kde hráč skončil.
    /// </summary>
    public sealed class AutoSave
    {
        private readonly Action<GameState, SaveReason> write;

        /// <param name="write">Zápis stavu. null = neukládat (bot, testy, které nechtějí sahat na soubor).</param>
        public AutoSave(Action<GameState, SaveReason> write)
        {
            this.write = write;
        }

        public bool Enabled => write != null;

        public void Save(GameState state, SaveReason reason)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            write?.Invoke(state, reason);
        }

        public TradeResult Buy(Shop shop, GameState state, IItem item)
        {
            var r = shop.TryBuy(state, item);
            if (r == TradeResult.Ok) Save(state, SaveReason.Bought);
            return r;
        }

        public TradeResult Sell(Shop shop, GameState state, SlotRef slot)
        {
            var r = shop.TrySell(state, slot);
            if (r == TradeResult.Ok) Save(state, SaveReason.Sold);
            return r;
        }

        public TradeResult CollectFromWell(GameState state, List<IItem> taken = null)
        {
            var r = VillageWell.TryCollect(state, taken);
            if (r == TradeResult.Ok) Save(state, SaveReason.WellCollected);
            return r;
        }

        /// <summary>Práce runotepce (vložit, vyndat, spojit). Uloží se jen, když se povedla.</summary>
        public RuneResult Runes(GameState state, Func<RuneResult> work)
        {
            var r = work();
            if (r == RuneResult.Ok) Save(state, SaveReason.RunesChanged);
            return r;
        }

        /// <summary>Práce ve vesnici (opravy, odčarování, úplatek, krádež). Uloží se i chycená krádež, aby nešla zkusit znovu načtením.</summary>
        public VillageResult Village(GameState state, Func<VillageResult> work)
        {
            var r = work();
            if (r == VillageResult.Ok || r == VillageResult.Caught) Save(state, SaveReason.VillageChanged);
            return r;
        }

        public LearnResult Learn(GameState state, IAbility ability, int price)
        {
            var r = Training.TryLearn(state, ability, price);
            if (r == LearnResult.Ok) Save(state, SaveReason.Learned);
            return r;
        }

        public RunState StartRun(GameState state, int seed, DungeonPlan plan = null)
        {
            var run = RunFlow.StartRun(state, seed, plan);
            Save(state, SaveReason.RunStarted);
            return run;
        }

        /// <summary>Schody dolů. Vrací false mimo výpravu, na posledním patře a u živého bosse (pak se nic neukládá).</summary>
        public bool Descend(GameState state)
        {
            if (!state.IsOnRun || !state.Run.Descend()) return false;
            Save(state, SaveReason.FloorChanged);
            return true;
        }

        /// <summary>Schody nahoru při útěku. False, když vedou domů (pak se volá <see cref="ReturnToVillage"/>).</summary>
        public bool Climb(GameState state)
        {
            if (!state.IsOnRun || !state.Run.Climb()) return false;
            Save(state, SaveReason.FloorChanged);
            return true;
        }

        public WellSendResult SendToWell(GameState state, SlotRef slot, float capacity = float.PositiveInfinity, int limit = 1)
        {
            var r = WellSend.TrySend(state, slot, capacity, limit);
            if (r == WellSendResult.Ok) Save(state, SaveReason.WellSent);
            return r;
        }

        public void ReturnToVillage(GameState state, HungerMeter hunger = null, Action arrive = null)
        {
            RunFlow.ReturnToVillage(state, hunger);
            arrive?.Invoke();
            Save(state, SaveReason.ReturnedToVillage);
        }

        /// <summary>Smrt: nejdřív pravidla A3 (<see cref="RunFlow.ApplyDeath"/>), pak uložení už bez věcí z kobky.</summary>
        public List<IItem> Die(GameState state, HungerMeter hunger = null, Action arrive = null)
        {
            var lost = RunFlow.ApplyDeath(state, hunger);
            arrive?.Invoke();
            Save(state, SaveReason.Died);
            return lost;
        }
    }
}
