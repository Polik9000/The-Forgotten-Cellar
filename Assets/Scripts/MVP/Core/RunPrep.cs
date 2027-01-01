using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Příprava na výpravu od lidí ve vesnici. Platí jednu výpravu, pak je pryč. Jména se ukládají, neměnit.</summary>
    public enum RunPrep { Whetstone, SharpArrows, FocusCrystal, TrailFood, Blessing }

    /// <summary>Co má hráč koupené na příští (nebo právě běžící) výpravu.</summary>
    public sealed class RunPreps
    {
        private readonly HashSet<RunPrep> bought = new HashSet<RunPrep>();

        public IEnumerable<RunPrep> All => bought;
        public bool Has(RunPrep p) => bought.Contains(p);
        public void Add(RunPrep p) => bought.Add(p);
        public void Clear() => bought.Clear();

        /// <summary>Koupí přípravu. Odmítnutý nákup nic nezmění.</summary>
        public static VillageResult TryBuy(GameState state, RunPrep prep, int price)
        {
            if (state.IsOnRun) return VillageResult.NotInVillage;
            if (state.Preps.Has(prep)) return VillageResult.AlreadyDone;
            if (state.Coins < price) return VillageResult.NotEnoughCoins;
            state.Coins -= price;
            state.Preps.Add(prep);
            return VillageResult.Ok;
        }

        /// <summary>Která příprava zesílí danou zbraň.</summary>
        public static RunPrep For(WeaponKind weapon) => weapon == WeaponKind.Bow ? RunPrep.SharpArrows : weapon == WeaponKind.Staff ? RunPrep.FocusCrystal : RunPrep.Whetstone;
    }
}
