using System;

namespace TFC.Core
{
    public enum SlotArea { Backpack, Gear, Hotbar }

    /// <summary>Adresa slotu v inventáři. Pro gear je index (int)GearSlot - 1.</summary>
    public readonly struct SlotRef : IEquatable<SlotRef>
    {
        public SlotArea Area { get; }
        public int Index { get; }

        public SlotRef(SlotArea area, int index)
        {
            Area = area;
            Index = index;
        }

        public static SlotRef Backpack(int index) => new SlotRef(SlotArea.Backpack, index);
        public static SlotRef Hotbar(int index) => new SlotRef(SlotArea.Hotbar, index);
        public static SlotRef Gear(GearSlot slot)
        {
            if (slot == GearSlot.None) throw new ArgumentException("GearSlot.None nemá slot.", nameof(slot));
            return new SlotRef(SlotArea.Gear, (int)slot - 1);
        }

        public bool Equals(SlotRef other) => Area == other.Area && Index == other.Index;
        public override bool Equals(object obj) => obj is SlotRef o && Equals(o);
        public override int GetHashCode() => ((int)Area * 397) ^ Index;
        public override string ToString() => Area + "[" + Index + "]";
    }
}
