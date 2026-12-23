using System.Collections.Generic;
using System.Linq;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Nabídka a výkupní ceny obchodníka Martina (B3).</summary>
    [CreateAssetMenu(menuName = "TFC/Shop Config", fileName = "ShopConfig")]
    public class ShopConfig : ScriptableObject
    {
        [SerializeField] private List<ItemDefinition> stock = new List<ItemDefinition>();
        [SerializeField] private int sellCommon = 5;
        [SerializeField] private int sellRare = 20;
        [SerializeField] private int sellFood = 1;

        public IReadOnlyList<ItemDefinition> Stock => stock;
        public int SellCommon => sellCommon;
        public int SellRare => sellRare;
        public int SellFood => sellFood;

        public Shop CreateShop(Village village = null) =>
            new Shop(new ShopRules(sellCommon, sellRare, stock.Cast<IItem>().ToList(), sellFood), village);
    }
}
