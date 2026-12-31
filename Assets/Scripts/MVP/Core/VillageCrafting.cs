using System;
using System.Collections.Generic;

namespace TFC.Core
{
    public static class VillageCrafting
    {
        public static VillageResult TryCraft(GameState state, IItem material, int count, IItem product, IItem upgradeFrom, int price)
        {
            if (state.IsOnRun) return VillageResult.NotInVillage;
            if (material == null || product == null || count <= 0 || price < 0) return VillageResult.NotPossible;
            if (state.Coins < price) return VillageResult.NotEnoughCoins;

            var ingredients = new List<SlotRef>();
            SlotRef? original = null;
            var inventory = state.Inventory;
            foreach (var slot in Inventory.AllSlots)
            {
                var part = inventory.Get(slot);
                if (part == null) continue;
                if (upgradeFrom != null && part.Id == upgradeFrom.Id && inventory.CanPlace(product, slot))
                    original ??= slot;
                else if (part.Id == material.Id && slot.Area != SlotArea.Gear && ingredients.Count < count)
                    ingredients.Add(slot);
            }
            if (upgradeFrom != null && !original.HasValue) return VillageResult.NotPossible;
            if (ingredients.Count != count) return VillageResult.NotEnoughMaterial;

            IItem made = product;
            if (original.HasValue)
            {
                var old = inventory.Get(original.Value);
                if (old.Runes.Count > product.RuneSlots) return VillageResult.NotPossible;
                made = RunedItem.With(product, old.Runes);
            }
            foreach (var slot in ingredients) inventory.Remove(slot);
            if (original.HasValue)
            {
                inventory.Remove(original.Value);
                inventory.TryPlace(original.Value, made);
            }
            else inventory.TryTake(made); // aspoň jeden slot uvolnil spotřebovaný materiál
            state.Coins -= price;
            return VillageResult.Ok;
        }
    }
}
