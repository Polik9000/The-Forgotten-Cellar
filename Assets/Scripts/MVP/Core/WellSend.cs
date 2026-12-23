namespace TFC.Core
{
    public enum WellSendResult { Ok, NotOnRun, AlreadyUsedThisRun, WellOccupied, EmptySlot, TooHeavy }

    /// <summary>Studna v kobce: za výpravu jde poslat nahoru 1 předmět do nosnosti, kterou má studna podle oprav.</summary>
    public static class WellSend
    {
        public static WellSendResult TrySend(GameState state, SlotRef slot, float capacity = float.PositiveInfinity)
        {
            if (!state.IsOnRun) return WellSendResult.NotOnRun;
            if (state.WellUsedThisRun) return WellSendResult.AlreadyUsedThisRun;
            if (state.WellItem != null) return WellSendResult.WellOccupied;
            if (state.Inventory.Get(slot) == null) return WellSendResult.EmptySlot;
            if (state.Inventory.Get(slot).Weight > capacity) return WellSendResult.TooHeavy;
            state.WellItem = state.Inventory.Remove(slot);
            state.WellUsedThisRun = true;
            return WellSendResult.Ok;
        }
    }
}
