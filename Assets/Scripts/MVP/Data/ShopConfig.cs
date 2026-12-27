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
