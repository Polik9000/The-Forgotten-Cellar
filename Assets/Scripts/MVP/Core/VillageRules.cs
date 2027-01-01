using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Co jde ve vesnici opravit (A7).</summary>
    public enum Repair { Storage, Bed, Workshop, Well, WellLock }

    public enum VillageResult { Ok, NotInVillage, NotEnoughCoins, NotEnoughMaterial, AlreadyDone, NotPossible, Caught, InventoryFull }

    /// <summary>Jeden stupeň opravy: cena v mincích, materiál a co přinese (místa, HP, nosnost…).</summary>
    public readonly struct RepairStep
    {
        public int Coins { get; }
        public int Material { get; }
        public float Effect { get; }
        /// <summary>Jen u studny: kolik předmětů za výpravu vezme.</summary>
        public int Items { get; }
        public RepairStep(int coins, int material, float effect, int items = 1) { Coins = coins; Material = material; Effect = effect; Items = Math.Max(1, items); }
    }

    /// <summary>Čísla vesnice z assetu VillageConfig.</summary>
    public sealed class VillageRules
    {
        /// <summary>Stupně oprav v pořadí Repair.</summary>
        public RepairStep[][] Repairs;
        /// <summary>Kolik váhy uveze neopravená studna.</summary>
        public float WellBaseCapacity;
        public int MaterialPrice, DisenchantCommon, DisenchantRare;

        // podezření 0–100
        public float SuspicionPerSale, SuspicionPerWornPiece, SuspicionRich, SuspicionCaught, SuspicionStolen;
        public int FreeSales, RichCoins;
        public float SuspicionDecay, PlainClothesDecay;
        public int PlainClothesPrice;
        public int BribePrice, GiftPrice;
        public float BribeRelief, GiftRelief;

        // následky
        public float PricesFrom, PriceRise, SearchFrom, SearchFine, WellTheftFrom, AttackFrom, AttackDamage, EventChance, EventRelief;

        // krádeže
        public float StealBase, StealPerLevel, StealPerCoin, StealRepeat, StealMax;

        /// <summary>Kopie s cenami krát <paramref name="prices"/> a silou postele a dílny krát <paramref name="upgrades"/> (ladění).</summary>
        public VillageRules Scaled(float prices, float upgrades)
        {
            var r = (VillageRules)MemberwiseClone();
            r.MaterialPrice = DifficultyRules.Amount(MaterialPrice, prices);
            r.DisenchantCommon = DifficultyRules.Amount(DisenchantCommon, prices);
            r.DisenchantRare = DifficultyRules.Amount(DisenchantRare, prices);
            r.PlainClothesPrice = DifficultyRules.Amount(PlainClothesPrice, prices);
            r.BribePrice = DifficultyRules.Amount(BribePrice, prices);
            r.GiftPrice = DifficultyRules.Amount(GiftPrice, prices);
            r.Repairs = new RepairStep[Repairs.Length][];
            for (int i = 0; i < Repairs.Length; i++)
            {
                // místa v truhle a nosnost studny se nemění, ať nezůstanou uvězněné věci
                float power = i == (int)Repair.Bed || i == (int)Repair.Workshop ? upgrades : 1f;
                r.Repairs[i] = Array.ConvertAll(Repairs[i], s => new RepairStep(DifficultyRules.Amount(s.Coins, prices), s.Material,
                    i == (int)Repair.Bed ? (float)Math.Round(s.Effect * power, MidpointRounding.AwayFromZero) : s.Effect * power, s.Items)); // postel dává celé HP
            }
            return r;
        }
    }

    /// <summary>Co hráč ve vesnici vybudoval a jak je nápadný. Ukládá se.</summary>
    public sealed class VillageState
    {
        public const float MaxSuspicion = 100f;
        private readonly int[] levels = new int[Enum.GetValues(typeof(Repair)).Length];

        public int Material { get; set; }
        public bool PlainClothes { get; set; }
        public float Suspicion { get; private set; }
        /// <summary>Věci uložené doma. Smrt na ně nemůže.</summary>
        public List<IItem> Storage { get; } = new List<IItem>();

        /// <summary>Vesničané na hráče zaútočili: další výprava začne zraněná.</summary>
        public bool Ambushed { get; set; }

        // platí jen pro jednu návštěvu vesnice
        public int SoldThisVisit { get; set; }
        public int StolenThisVisit { get; set; }
        public bool CaughtThisVisit { get; set; }
        public bool GiftThisVisit { get; set; }

        public int Level(Repair r) => levels[(int)r];
        public void SetLevel(Repair r, int level) => levels[(int)r] = Math.Max(0, level);

        public void AddSuspicion(float amount) => Suspicion = Math.Max(0f, Math.Min(MaxSuspicion, Suspicion + amount));

        public void StartVisit()
        {
            SoldThisVisit = StolenThisVisit = 0;
            CaughtThisVisit = GiftThisVisit = false;
        }
    }

    public enum VillageEvent { None, Search, WellRobbed, Attack }

    /// <summary>Pravidla vesnice (A7): opravy, odčarovač, podezření a krádeže. Odmítnutá akce nic nezmění.</summary>
    public sealed class Village
    {
        public VillageRules Rules { get; }
        /// <summary>Citlivost vesnice podle obtížnosti: násobí, jak rychle podezření roste.</summary>
        public float Sensitivity { get; set; } = 1f;

        public Village(VillageRules rules) { Rules = rules ?? throw new ArgumentNullException(nameof(rules)); }

        // ---------------- opravy ----------------

        /// <summary>Další stupeň opravy, null = hotovo.</summary>
        public RepairStep? Next(GameState s, Repair r)
        {
            var steps = Rules.Repairs[(int)r];
            int level = s.Village.Level(r);
            return level < steps.Length ? steps[level] : (RepairStep?)null;
        }

        /// <summary>Co oprava dává teď (0 = zatím nic).</summary>
        public float Effect(GameState s, Repair r)
        {
            int level = Math.Min(s.Village.Level(r), Rules.Repairs[(int)r].Length);
            return level == 0 ? 0f : Rules.Repairs[(int)r][level - 1].Effect;
        }

        public float WellCapacity(GameState s) => Math.Max(Rules.WellBaseCapacity, Effect(s, Repair.Well));
        /// <summary>Kolik předmětů za výpravu studna vezme (a kolik jich v ní smí čekat).</summary>
        public int WellSlots(GameState s)
        {
            var steps = Rules.Repairs[(int)Repair.Well];
            int level = Math.Min(s.Village.Level(Repair.Well), steps.Length);
            return level == 0 ? 1 : steps[level - 1].Items;
        }

        public int StorageSize(GameState s) => (int)Effect(s, Repair.Storage);

        public VillageResult TryRepair(GameState s, Repair r)
        {
            if (s.IsOnRun) return VillageResult.NotInVillage;
            var next = Next(s, r);
            if (next == null) return VillageResult.AlreadyDone;
            if (s.Coins < next.Value.Coins) return VillageResult.NotEnoughCoins;
            if (s.Village.Material < next.Value.Material) return VillageResult.NotEnoughMaterial;
            s.Coins -= next.Value.Coins;
            s.Village.Material -= next.Value.Material;
            s.Village.SetLevel(r, s.Village.Level(r) + 1);
            return VillageResult.Ok;
        }

        public VillageResult TryBuyMaterial(GameState s)
        {
            int price = Price(s, Rules.MaterialPrice);
            if (s.IsOnRun) return VillageResult.NotInVillage;
            if (s.Coins < price) return VillageResult.NotEnoughCoins;
            s.Coins -= price;
            s.Village.Material++;
            return VillageResult.Ok;
        }

        // ---------------- odčarovač ----------------

        public static bool CanDisenchant(IItem item) => item != null && item.IsEquipment() && item.Origin == ItemOrigin.Dungeon;
        public int DisenchantPrice(IItem item) => item.Rarity == Rarity.Rare ? Rules.DisenchantRare : Rules.DisenchantCommon;

        /// <summary>Zbaví věc kletby kobky i s runami v ní: po smrti zůstane jako vesnická.</summary>
        public VillageResult TryDisenchant(GameState s, SlotRef slot)
        {
            if (s.IsOnRun) return VillageResult.NotInVillage;
            var item = s.Inventory.Get(slot);
            if (!CanDisenchant(item)) return VillageResult.NotPossible;
            if (s.Coins < DisenchantPrice(item)) return VillageResult.NotEnoughCoins;
            s.Coins -= DisenchantPrice(item);
            s.Inventory.Remove(slot);
            s.Inventory.TryPlace(slot, RunedItem.Cleanse(item));
            return VillageResult.Ok;
        }

        // ---------------- podezření ----------------

        private void Suspect(GameState s, float amount) => s.Village.AddSuspicion(amount * Sensitivity);

        /// <summary>Cena u Martina: podezřelým prodává dráž.</summary>
        public int Price(GameState s, int basePrice) =>
            s.Village.Suspicion >= Rules.PricesFrom ? (int)Math.Ceiling(basePrice * (1f + Rules.PriceRise) - 1e-4) : basePrice;

        /// <summary>Prvních pár prodaných věcí nikoho nezajímá, další už ano.</summary>
        public void OnSold(GameState s)
        {
            if (++s.Village.SoldThisVisit > Rules.FreeSales) Suspect(s, Rules.SuspicionPerSale);
        }

        /// <summary>
        /// Návrat z kobky: podezření nejdřív od minula opadne, pak si lidé všimnou brnění z kobky a peněz. Obyčejné oblečení brnění zakryje.
        /// Kdo je hodně podezřelý, toho může potkat prohlídka, vykradená studna nebo rovnou útok (vždy nejvýš jedno).
        /// </summary>
        public VillageEvent OnArrival(GameState s, Random rng, out int fine)
        {
            var v = s.Village;
            fine = 0;
            v.StartVisit();
            v.AddSuspicion(-(Rules.SuspicionDecay + (v.PlainClothes ? Rules.PlainClothesDecay : 0f)));
            if (!v.PlainClothes)
                foreach (GearSlot g in new[] { GearSlot.Head, GearSlot.Body, GearSlot.Legs })
                    if (s.Inventory.Get(SlotRef.Gear(g))?.Origin == ItemOrigin.Dungeon) Suspect(s, Rules.SuspicionPerWornPiece);
            if (s.Coins >= Rules.RichCoins) Suspect(s, Rules.SuspicionRich);

            if (v.Suspicion < Rules.SearchFrom || rng.NextDouble() >= Rules.EventChance) return VillageEvent.None;
            // vesnice si vybila zlost, podezření tím trochu opadne
            float before = v.Suspicion;
            v.AddSuspicion(-Rules.EventRelief);
            if (before >= Rules.AttackFrom) { v.Ambushed = true; return VillageEvent.Attack; }
            if (before >= Rules.WellTheftFrom && s.WellItems.Count > 0 && v.Level(Repair.WellLock) == 0)
            {
                s.WellItems.Clear();
                return VillageEvent.WellRobbed;
            }
            fine = (int)(s.Coins * Rules.SearchFine);
            s.Coins -= fine;
            return VillageEvent.Search;
        }

        /// <summary>Po smrti prsten přenese hráče domů s prázdnou: podezření jen opadne.</summary>
        public void OnDeath(GameState s)
        {
            s.Village.StartVisit();
            s.Village.AddSuspicion(-Rules.SuspicionDecay);
        }

        /// <summary>Úplatek stráži: drahý, ale kdykoli.</summary>
        public VillageResult TryBribe(GameState s)
        {
            if (s.IsOnRun) return VillageResult.NotInVillage;
            if (s.Village.Suspicion <= 0) return VillageResult.AlreadyDone;
            if (s.Coins < Rules.BribePrice) return VillageResult.NotEnoughCoins;
            s.Coins -= Rules.BribePrice;
            s.Village.AddSuspicion(-Rules.BribeRelief);
            return VillageResult.Ok;
        }

        /// <summary>Dar chrámu: levný, ale jednou za návštěvu.</summary>
        public VillageResult TryGift(GameState s)
        {
            if (s.IsOnRun) return VillageResult.NotInVillage;
            if (s.Village.GiftThisVisit || s.Village.Suspicion <= 0) return VillageResult.AlreadyDone;
            if (s.Coins < Rules.GiftPrice) return VillageResult.NotEnoughCoins;
            s.Coins -= Rules.GiftPrice;
            s.Village.GiftThisVisit = true;
            s.Village.AddSuspicion(-Rules.GiftRelief);
            return VillageResult.Ok;
        }

        public VillageResult TryBuyPlainClothes(GameState s)
        {
            if (s.IsOnRun) return VillageResult.NotInVillage;
            if (s.Village.PlainClothes) return VillageResult.AlreadyDone;
            int price = Price(s, Rules.PlainClothesPrice);
            if (s.Coins < price) return VillageResult.NotEnoughCoins;
            s.Coins -= price;
            s.Village.PlainClothes = true;
            return VillageResult.Ok;
        }

        // ---------------- krádeže ----------------

        /// <param name="bonus">Zloděj a schopnost Kapsář.</param>
        public float StealChance(GameState s, IItem item, float bonus)
        {
            // co už hráč má, to z pultu nevezme
            if (s.Village.CaughtThisVisit || Shop.Owns(s, item)) return 0f;
            float chance = Rules.StealBase + bonus + s.Skills.Looting.Level * Rules.StealPerLevel - item.BuyPrice * Rules.StealPerCoin - s.Village.StolenThisVisit * Rules.StealRepeat;
            return Math.Max(0f, Math.Min(Rules.StealMax, chance));
        }

        /// <summary>Pokus o krádež z pultu. Chycený zloděj u Martina do příští návštěvy nic neukradne a vesnice si ho všimne.</summary>
        public VillageResult TrySteal(GameState s, IItem item, float bonus, Random rng)
        {
            if (s.IsOnRun) return VillageResult.NotInVillage;
            float chance = StealChance(s, item, bonus);
            if (chance <= 0f) return VillageResult.NotPossible;
            if (rng.NextDouble() >= chance)
            {
                s.Village.CaughtThisVisit = true;
                Suspect(s, Rules.SuspicionCaught);
                return VillageResult.Caught;
            }
            if (!s.Inventory.TryTake(item)) return VillageResult.InventoryFull;
            s.Village.StolenThisVisit++;
            Suspect(s, Rules.SuspicionStolen);
            return VillageResult.Ok;
        }
    }
}
