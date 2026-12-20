namespace TFC.Core
{
    public enum WellSendResult { Ok, NotOnRun, AlreadyUsedThisRun, WellOccupied, EmptySlot }

    /// <summary>Studna v kobce: za výpravu jde poslat nahoru 1 předmět (bez váhového limitu).</summary>
    public static class WellSend
    {
        public static WellSendResult TrySend(GameState state, SlotRef slot)
        {
            if (!state.IsOnRun) return WellSendResult.NotOnRun;
            if (state.WellUsedThisRun) return WellSendResult.AlreadyUsedThisRun;
            if (state.WellItem != null) return WellSendResult.WellOccupied;
            if (state.Inventory.Get(slot) == null) return WellSendResult.EmptySlot;
            state.WellItem = state.Inventory.Remove(slot);
            state.WellUsedThisRun = true;
            return WellSendResult.Ok;
        }
    }
}
