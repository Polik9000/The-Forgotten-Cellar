using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>
    /// Čistý model inventáře: 12 slotů batohu, 3 gear sloty (hlava, tělo, nohy) a 4 sloty hotbaru.
    /// Vybraný slot hotbaru je to, co hráč drží v ruce (zbraň, jídlo, lektvar). Jeden slot = jeden předmět (bez stackování).
    /// </summary>
    public class Inventory
    {
        public const int BackpackSize = 12;
        public const int GearSize = 3;
        public const int HotbarSize = 4;

        private readonly IItem[] backpack = new IItem[BackpackSize];
        private readonly IItem[] gear = new IItem[GearSize];
        private readonly IItem[] hotbar = new IItem[HotbarSize];

        /// <summary>Vybraný slot hotbaru, číslováno 1–4 (jako klávesy).</summary>
        public int SelectedHotbar { get; private set; } = 1;

        /// <summary>Vyvolá se po každé změně obsahu nebo výběru.</summary>
        public event Action Changed;

        private IItem[] Array(SlotArea area)
        {
            switch (area)
            {
                case SlotArea.Backpack: return backpack;
                case SlotArea.Gear: return gear;
                case SlotArea.Hotbar: return hotbar;
                default: throw new ArgumentOutOfRangeException(nameof(area));
            }
        }

        private IItem[] Checked(SlotRef r)
        {
            var arr = Array(r.Area);
            if (r.Index < 0 || r.Index >= arr.Length)
                throw new ArgumentOutOfRangeException(nameof(r), "Neplatný slot " + r);
            return arr;
        }

        public IItem Get(SlotRef r) => Checked(r)[r.Index];

        /// <summary>Smí předmět (nebo prázdno) do cílového slotu? Gear slot přijme jen svůj typ.</summary>
        public bool CanPlace(IItem item, SlotRef target)
        {
            Checked(target);
            if (item == null) return true;
            if (target.Area == SlotArea.Gear)
                return (int)item.GearSlot - 1 == target.Index && item.GearSlot != GearSlot.None;
            return true;
        }

        /// <summary>Přidá předmět do prvního volného slotu batohu. Plný batoh vrací false.</summary>
        public bool TryAdd(IItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            return PlaceInFirstFree(backpack, item);
        }

        /// <summary>
        /// Převezme novou věc (z truhly, ze země, z obchodu, ze studny). Co se používá z ruky, jde jako v Minecraftu nejdřív do
        /// volného slotu hotbaru, výbava do batohu; když tam místo není, zkusí se to druhé. Plno všude vrací false.
        /// </summary>
        public bool TryTake(IItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            var first = item.IsUsedFromHand() ? hotbar : backpack;
            var second = item.IsUsedFromHand() ? backpack : hotbar;
            return PlaceInFirstFree(first, item) || PlaceInFirstFree(second, item);
        }

        private bool PlaceInFirstFree(IItem[] area, IItem item)
        {
            int i = System.Array.IndexOf(area, null);
            if (i < 0) return false;
            area[i] = item;
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Přesune předmět z jednoho slotu do druhého. Je-li cíl obsazený, předměty se prohodí
        /// (obě strany musí prohození povolit). Při neplatném tahu se nic nezmění a vrací false.
        /// </summary>
        public bool Move(SlotRef from, SlotRef to)
        {
            var src = Checked(from);
            var dst = Checked(to);
            if (from.Equals(to)) return false;
            var a = src[from.Index];
            var b = dst[to.Index];
            if (a == null) return false;
            if (!CanPlace(a, to) || !CanPlace(b, from)) return false;
            dst[to.Index] = a;
            src[from.Index] = b;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Vybaví předmět z batohu do odpovídajícího gear slotu (původní kus jde do batohu).</summary>
        public bool Equip(int backpackIndex)
        {
            var item = Get(SlotRef.Backpack(backpackIndex));
            if (item == null || item.GearSlot == GearSlot.None) return false;
            return Move(SlotRef.Backpack(backpackIndex), SlotRef.Gear(item.GearSlot));
        }

        /// <summary>Odebere předmět ze slotu a vrátí ho (null, když byl slot prázdný).</summary>
        public IItem Remove(SlotRef r)
        {
            var arr = Checked(r);
            var item = arr[r.Index];
            if (item == null) return null;
            arr[r.Index] = null;
            Changed?.Invoke();
            return item;
        }

        /// <summary>Položí předmět do prázdného slotu (pro obnovu uloženého stavu). Obsazený slot nebo nepovolený předmět vrací false.</summary>
        public bool TryPlace(SlotRef target, IItem item)
        {
            var arr = Checked(target);
            if (item == null || arr[target.Index] != null || !CanPlace(item, target)) return false;
            arr[target.Index] = item;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Odebere všechny předměty splňující podmínku (batoh, gear i hotbar) a vrátí je.</summary>
        public System.Collections.Generic.List<IItem> RemoveWhere(Func<IItem, bool> predicate)
        {
            var removed = new System.Collections.Generic.List<IItem>();
            foreach (var arr in new[] { backpack, gear, hotbar })
            {
                for (int i = 0; i < arr.Length; i++)
                {
                    if (arr[i] != null && predicate(arr[i]))
                    {
                        removed.Add(arr[i]);
                        arr[i] = null;
                    }
                }
            }
            if (removed.Count > 0) Changed?.Invoke();
            return removed;
        }

        /// <summary>Vybere slot hotbaru. Přijme jen 1–4, jinak nic nezmění a vrací false.</summary>
        public bool SelectHotbar(int number)
        {
            if (number < 1 || number > HotbarSize) return false;
            SelectedHotbar = number;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Kolečko myši: o slot dál (+1) nebo zpět (−1), za koncem pokračuje od začátku.</summary>
        public void StepHotbar(int step) => SelectHotbar(((SelectedHotbar - 1 + step) % HotbarSize + HotbarSize) % HotbarSize + 1);

        /// <summary>Co hráč drží v ruce (null = nic).</summary>
        public IItem SelectedHotbarItem => hotbar[SelectedHotbar - 1];

        /// <summary>Zbraň v ruce, nebo null, když hráč drží něco jiného nebo nic.</summary>
        public IItem HeldWeapon => SelectedHotbarItem != null && SelectedHotbarItem.Type == ItemType.Weapon ? SelectedHotbarItem : null;

        /// <summary>Co hráč právě používá: nasazené brnění a zbraň v ruce (odtud platí runy).</summary>
        public IEnumerable<IItem> UsedItems()
        {
            foreach (var it in gear) if (it != null) yield return it;
            if (HeldWeapon != null) yield return HeldWeapon;
        }

        /// <summary>Adresy všech slotů: hotbar, na sobě, batoh.</summary>
        public static IEnumerable<SlotRef> AllSlots
        {
            get
            {
                for (int i = 0; i < HotbarSize; i++) yield return SlotRef.Hotbar(i);
                for (int i = 0; i < GearSize; i++) yield return new SlotRef(SlotArea.Gear, i);
                for (int i = 0; i < BackpackSize; i++) yield return SlotRef.Backpack(i);
            }
        }

        public IEnumerable<IItem> AllItems()
        {
            foreach (var arr in new[] { backpack, gear, hotbar })
                foreach (var it in arr)
                    if (it != null) yield return it;
        }

        public int Count
        {
            get
            {
                int n = 0;
                foreach (var _ in AllItems()) n++;
                return n;
            }
        }

        /// <summary>Součet obrany z vybavených kusů (gear sloty).</summary>
        public float TotalDefense
        {
            get { float s = 0; foreach (var it in gear) if (it != null) s += LootScaling.Of(it, it.Defense); return s; }
        }

        /// <summary>Poškození zbraně v ruce (0, když hráč zbraň nedrží; v batohu ani v jiném slotu hotbaru se nepočítá).</summary>
        public float WeaponDamage => HeldWeapon != null ? LootScaling.Of(HeldWeapon, HeldWeapon.Damage) : 0f;
    }
}
