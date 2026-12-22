using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Výsledek přesunu mezi truhlou a inventářem. Při čemkoli jiném než Ok se nic nezměnilo.</summary>
    public enum TransferResult
    {
        Ok,
        /// <summary>Neplatný index v truhle nebo prázdný zdrojový slot.</summary>
        InvalidSlot,
        /// <summary>Cíl předmět nepřijme (gear slot jiného typu) nebo se druhý kus nesmí vrátit na místo prvního.</summary>
        NotAllowed,
        BackpackFull,
        ChestFull,
    }

    /// <summary>
    /// Přesuny předmětů mezi obsahem truhly (seznam) a inventářem hráče. Čistá logika bez Unity, UI jen volá tyto funkce.
    /// Typ T je typ předmětu v truhle (ve hře ItemDefinition, v testech atrapa); předměty z inventáře musí být také typu T.
    /// </summary>
    public static class ChestTransfer
    {
        private static bool Valid<T>(List<T> chest, int index) => chest != null && index >= 0 && index < chest.Count;

        /// <summary>
        /// Klik na předmět v truhle: jídlo, lektvar a zbraň do volného slotu hotbaru, výbava do batohu (viz <see cref="Inventory.TryTake"/>).
        /// Plno všude = BackpackFull a nic se nezmění.
        /// </summary>
        public static TransferResult TakeFirstFree<T>(List<T> chest, int index, Inventory inv) where T : class, IItem
        {
            if (!Valid(chest, index)) return TransferResult.InvalidSlot;
            if (!inv.TryTake(chest[index])) return TransferResult.BackpackFull;
            chest.RemoveAt(index);
            return TransferResult.Ok;
        }

        /// <summary>
        /// Přetažení z truhly do konkrétního slotu inventáře. Prázdný cíl: předmět tam přejde. Obsazený cíl: prohodí se
        /// (původní kus skončí v truhle na místě vzatého), ale jen když oba smí do slotu toho druhého.
        /// Gear slot přijme jen svůj typ.
        /// </summary>
        public static TransferResult TakeTo<T>(List<T> chest, int index, Inventory inv, SlotRef target) where T : class, IItem
        {
            if (!Valid(chest, index)) return TransferResult.InvalidSlot;
            var item = chest[index];
            if (!inv.CanPlace(item, target)) return TransferResult.NotAllowed;
            var occupant = inv.Get(target);
            if (occupant == null)
            {
                if (!inv.TryPlace(target, item)) return TransferResult.NotAllowed;
                chest.RemoveAt(index);
                return TransferResult.Ok;
            }
            // prohození: kus z inventáře musí být typu T, aby šel do seznamu truhly
            var back = occupant as T;
            if (back == null) return TransferResult.NotAllowed;
            inv.Remove(target);
            inv.TryPlace(target, item);
            chest[index] = back;
            return TransferResult.Ok;
        }

        /// <summary>
        /// Vložení předmětu ze slotu inventáře do truhly. chestIndex ukazuje na obsazené pole truhly: kusy se prohodí
        /// (vrácený kus musí smět do zdrojového slotu). Jinak (−1 nebo prázdné pole) se předmět připojí na konec,
        /// pokud truhla nemá plnou kapacitu.
        /// </summary>
        public static TransferResult PutFrom<T>(List<T> chest, int capacity, Inventory inv, SlotRef source, int chestIndex = -1) where T : class, IItem
        {
            if (chest == null) return TransferResult.InvalidSlot;
            var item = inv.Get(source);
            if (item == null) return TransferResult.InvalidSlot;
            var typed = item as T;
            if (typed == null) return TransferResult.NotAllowed;
            if (chestIndex >= 0 && chestIndex < chest.Count)
            {
                var other = chest[chestIndex];
                if (!inv.CanPlace(other, source)) return TransferResult.NotAllowed;
                inv.Remove(source);
                inv.TryPlace(source, other);
                chest[chestIndex] = typed;
                return TransferResult.Ok;
            }
            if (chest.Count >= capacity) return TransferResult.ChestFull;
            inv.Remove(source);
            chest.Add(typed);
            return TransferResult.Ok;
        }
    }
}
