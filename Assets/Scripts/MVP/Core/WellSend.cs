using System.Collections.Generic;

namespace TFC.Core
{
    public enum WellSendResult { Ok, NotOnRun, AlreadyUsedThisRun, WellOccupied, EmptySlot, TooHeavy }

    /// <summary>
    /// Studna v kobce: za výpravu jde poslat nahoru tolik předmětů, kolik studna podle oprav pojme (nejdřív 1), každý do její nosnosti.
    /// </summary>
    public static class WellSend
    {
        /// <summary>Jde ještě něco poslat? Ok, nebo důvod, proč ne.</summary>
        public static WellSendResult Check(GameState state, int limit = 1)
        {
            if (!state.IsOnRun) return WellSendResult.NotOnRun;
            if (state.WellSentThisRun >= limit) return WellSendResult.AlreadyUsedThisRun;
            if (state.WellItems.Count >= limit) return WellSendResult.WellOccupied;
            return WellSendResult.Ok;
        }

        public static WellSendResult TrySend(GameState state, SlotRef slot, float capacity = float.PositiveInfinity, int limit = 1)
        {
            var can = Check(state, limit);
            if (can != WellSendResult.Ok) return can;
            var item = state.Inventory.Get(slot);
            if (item == null) return WellSendResult.EmptySlot;
            if (item.Weight > capacity) return WellSendResult.TooHeavy;
            state.WellItems.Add(state.Inventory.Remove(slot));
            state.WellSentThisRun++;
            return WellSendResult.Ok;
        }

        /// <summary>Má hráč v batohu nebo hotbaru věc z kobky, kterou by studna teď vzala?</summary>
        public static bool HasSendableLoot(GameState state, float capacity, int limit = 1)
        {
            if (Check(state, limit) != WellSendResult.Ok) return false;
            for (int i = 0; i < Inventory.BackpackSize; i++) if (Loot(state.Inventory.Get(SlotRef.Backpack(i)), capacity)) return true;
            for (int i = 0; i < Inventory.HotbarSize; i++) if (Loot(state.Inventory.Get(SlotRef.Hotbar(i)), capacity)) return true;
            return false;
        }

        /// <summary>Co ze studny ubylo. Dvě stejné věci jsou dvě: odečítá se po kusech.</summary>
        public static List<IItem> Taken(IEnumerable<IItem> before, IEnumerable<IItem> left)
        {
            var taken = new List<IItem>(before);
            foreach (var i in left) taken.Remove(i);
            return taken;
        }

        private static bool Loot(IItem item, float capacity) => item != null && item.Origin == ItemOrigin.Dungeon && item.Weight <= capacity;
    }
}
