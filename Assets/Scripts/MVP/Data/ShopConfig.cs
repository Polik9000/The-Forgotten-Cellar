using System.Collections.Generic;
using System.Linq;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Nabídka a výkupní ceny obchodníka Martina (B3) a zbraně, které prodávají specialisté (A7).</summary>
    [CreateAssetMenu(menuName = "TFC/Shop Config", fileName = "ShopConfig")]
    public class ShopConfig : ScriptableObject
    {
        [SerializeField] private List<ItemDefinition> stock = new List<ItemDefinition>();
        [SerializeField] private int sellCommon = 5;
        [SerializeField] private int sellRare = 20;
        [SerializeField] private int sellFood = 1;
        [Tooltip("Zbraň, kterou prodává specialista, v pořadí SpecialistId (prázdné = žádnou neprodává).")]
        [SerializeField] private List<ItemDefinition> specialistWeapons = new List<ItemDefinition>();
        [Tooltip("Cena zbraně pro postavu, které nepatří. Své třídě se prodává za buyPrice zbraně.")]
        [SerializeField] private int foreignWeaponPrice = 60;

        /// <summary>Příprava na jednu výpravu: kdo ji prodává, za kolik a jak je silná.</summary>
        [System.Serializable]
        public class PrepOffer
        {
            public RunPrep prep;
            public SpecialistId seller;
            public int price = 15;
            [Tooltip("Podíl (0,15 = o 15 %), u požehnání počet životů.")]
            public float power = 0.15f;
        }

        [Tooltip("Přípravy na jednu výpravu.")]
        [SerializeField] private List<PrepOffer> preps = new List<PrepOffer>
        {
            new PrepOffer { prep = RunPrep.Whetstone, seller = SpecialistId.Knight, price = 15, power = 0.15f },
            new PrepOffer { prep = RunPrep.SharpArrows, seller = SpecialistId.Archer, price = 15, power = 0.15f },
            new PrepOffer { prep = RunPrep.FocusCrystal, seller = SpecialistId.Mage, price = 15, power = 0.15f },
            new PrepOffer { prep = RunPrep.TrailFood, seller = SpecialistId.Tracker, price = 10, power = 0.2f },
            new PrepOffer { prep = RunPrep.Blessing, seller = SpecialistId.Priest, price = 12, power = 4f },
        };

        public PrepOffer PrepOf(SpecialistId who) => preps.Find(p => p.seller == who);
        public float Power(RunPrep prep) => preps.Find(p => p.prep == prep)?.power ?? 0f;

        public IReadOnlyList<ItemDefinition> Stock => stock;
        public int SellCommon => sellCommon;
        public int SellRare => sellRare;
        public int SellFood => sellFood;
        public IEnumerable<ItemDefinition> Weapons => specialistWeapons.Where(w => w != null);
        public int ForeignWeaponPrice => foreignWeaponPrice;
        public ItemDefinition WeaponOf(SpecialistId who) => (int)who < specialistWeapons.Count ? specialistWeapons[(int)who] : null;

        public Shop CreateShop(Village village = null) =>
            new Shop(new ShopRules(sellCommon, sellRare, stock.Cast<IItem>().ToList(), sellFood, Weapons.Cast<IItem>().ToList(), foreignWeaponPrice), village);
    }
}
