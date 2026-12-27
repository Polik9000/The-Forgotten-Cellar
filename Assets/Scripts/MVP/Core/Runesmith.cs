using System;
using System.Collections.Generic;

namespace TFC.Core
{
    public enum RuneResult { Ok, NotInVillage, InvalidSlot, DoesNotFit, NoFreeSlot, NotEnoughCoins, InventoryFull, NotEnoughRunes, AlreadyStrongest }

    /// <summary>
    /// Runotepec ve vesnici (A7, A8): za mince vloží runu do zbraně nebo brnění a za víc mincí ji zase vyndá; bez placení ji vyndat jde,
    /// ale zničí se. Tři stejné runy spojí do silnější zadarmo. Odmítnutá práce nic nezmění.
    /// </summary>
    public sealed class Runesmith
    {
        private const int MergeCount = 3;
        private readonly int insertPrice, extractPrice;
        private readonly Func<Rune, IItem> itemOf;

        /// <param name="insertPrice">Cena vložení runy 1. stupně; vyšší stupeň stojí násobek (stupeň × cena).</param>
        /// <param name="itemOf">Runa jako předmět do batohu (z katalogu).</param>
        public Runesmith(int insertPrice, int extractPrice, Func<Rune, IItem> itemOf)
        {
            this.insertPrice = insertPrice; this.extractPrice = extractPrice; this.itemOf = itemOf;
        }

        public int InsertPrice(Rune rune) => insertPrice * rune.Tier;
        public int ExtractPrice(Rune rune) => extractPrice * rune.Tier;

        /// <summary>Vloží runu z <paramref name="runeSlot"/> do předmětu na <paramref name="itemSlot"/>.</summary>
        public RuneResult Insert(GameState state, SlotRef itemSlot, SlotRef runeSlot)
        {
            if (state.IsOnRun) return RuneResult.NotInVillage;
            var item = state.Inventory.Get(itemSlot);
            var rune = state.Inventory.Get(runeSlot)?.Rune;
            if (item == null || rune == null) return RuneResult.InvalidSlot;
            if (!rune.Value.Fits(item)) return RuneResult.DoesNotFit;
            if (item.Runes.Count >= item.RuneSlots) return RuneResult.NoFreeSlot;
            if (state.Coins < InsertPrice(rune.Value)) return RuneResult.NotEnoughCoins;
            state.Coins -= InsertPrice(rune.Value);
            state.Inventory.Remove(runeSlot);
            Replace(state.Inventory, itemSlot, new List<Rune>(item.Runes) { rune.Value });
            return RuneResult.Ok;
        }

        /// <summary>Vyndá runu z předmětu. <paramref name="keep"/> = zaplatit a dostat ji zpátky, jinak se zničí zadarmo.</summary>
        public RuneResult Remove(GameState state, SlotRef itemSlot, int index, bool keep)
        {
            if (state.IsOnRun) return RuneResult.NotInVillage;
            var item = state.Inventory.Get(itemSlot);
            if (item == null || index < 0 || index >= item.Runes.Count) return RuneResult.InvalidSlot;
            var rune = item.Runes[index];
            if (keep)
            {
                if (state.Coins < ExtractPrice(rune)) return RuneResult.NotEnoughCoins;
                if (!state.Inventory.TryTake(itemOf(rune))) return RuneResult.InventoryFull;
                state.Coins -= ExtractPrice(rune);
            }
            var left = new List<Rune>(item.Runes);
            left.RemoveAt(index);
            Replace(state.Inventory, itemSlot, left);
            return RuneResult.Ok;
        }

        /// <summary>Tři stejné runy z batohu spojí do jedné o stupeň silnější.</summary>
        public RuneResult Merge(GameState state, Rune rune)
        {
            if (state.IsOnRun) return RuneResult.NotInVillage;
            if (rune.Tier >= Rune.MaxTier) return RuneResult.AlreadyStrongest;
            var slots = new List<SlotRef>(MergeCount);
            foreach (var slot in Inventory.AllSlots)
                if (slots.Count < MergeCount && state.Inventory.Get(slot)?.Rune is Rune r && r.Equals(rune)) slots.Add(slot);
            if (slots.Count < MergeCount) return RuneResult.NotEnoughRunes;
            foreach (var slot in slots) state.Inventory.Remove(slot);
            state.Inventory.TryPlace(slots[0], itemOf(new Rune(rune.Kind, rune.Tier + 1)));
            return RuneResult.Ok;
        }

        /// <summary>Prodá runu, kterou má zrovna na skladě. Drahá je schválně: runy se mají hledat v kobce.</summary>
        public RuneResult Buy(GameState state, int price)
        {
            if (state.IsOnRun) return RuneResult.NotInVillage;
            if (!state.RuneOffer.HasValue) return RuneResult.InvalidSlot;
            if (state.Coins < price) return RuneResult.NotEnoughCoins;
            if (!state.Inventory.TryTake(itemOf(new Rune(state.RuneOffer.Value, 1)))) return RuneResult.InventoryFull;
            state.Coins -= price;
            state.RuneOffer = null;
            return RuneResult.Ok;
        }

        private static void Replace(Inventory inventory, SlotRef slot, IReadOnlyList<Rune> runes)
        {
            var item = inventory.Remove(slot);
            inventory.TryPlace(slot, RunedItem.With(item, runes));
        }
    }
}
