using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Seznam všech předmětů hry (id → ItemDefinition) pro načítání uložené hry.</summary>
    [CreateAssetMenu(menuName = "TFC/Item Catalog", fileName = "ItemCatalog")]
    public class ItemCatalog : ScriptableObject
    {
        [SerializeField] private List<ItemDefinition> items = new List<ItemDefinition>();

        public IReadOnlyList<ItemDefinition> Items => items;

        public ItemDefinition Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var i in items) if (i != null && i.Id == id) return i;
            return null;
        }

        /// <summary>Runa jako předmět do batohu.</summary>
        public ItemDefinition Find(Rune rune)
        {
            foreach (var i in items) if (i != null && i.Rune is Rune r && r.Equals(rune)) return i;
            return null;
        }
    }
}
