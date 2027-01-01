using System;

namespace TFC.Core
{
    [Serializable]
    public sealed class VillageQuest
    {
        public string id = "";
        public int run, progress;
        public bool Active => !string.IsNullOrEmpty(id);

        public bool Accept(GameState state, string questId)
        {
            if (state.IsOnRun || Active || string.IsNullOrEmpty(questId)) return false;
            id = questId;
            run = state.Log.Runs + 1;
            progress = 0;
            return true;
        }

        public bool Claim(GameState state, string questId, int required, RunPrep prep, int coins)
        {
            if (state.IsOnRun || !Active || id != questId || state.Log.Runs != run || progress < required) return false;
            state.Coins += coins;
            state.Preps.Add(prep);
            Clear();
            return true;
        }

        public void Clear()
        {
            id = "";
            run = progress = 0;
        }

        public void Restore(VillageQuest previous)
        {
            if (previous == null || !previous.Active) return;
            id = previous.id;
            run = Math.Max(0, previous.run);
            progress = Math.Max(0, previous.progress);
        }
    }
}
