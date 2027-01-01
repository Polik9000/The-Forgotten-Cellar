using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Řadí sprite podle Y (nižší = víc vpředu). Musí být v souboru stejného jména: odkazují na ni prefaby nepřátel.
    /// </summary>
    public class YSort : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer target;
        /// <summary>Podle čeho se řadí (výchozí vlastní transform); hráč řadí podle kořene, sprite je potomek.</summary>
        public Transform anchor;
        /// <summary>Obrázek se přestěhoval na jiný objekt (tělo nepřítele).</summary>
        public void SortBy(SpriteRenderer sr) => target = sr;
        private void Awake() { if (target == null) target = GetComponentInChildren<SpriteRenderer>(); if (anchor == null) anchor = transform; }
        /// <summary>Létá: kreslí se i přes to, co stojí před ním.</summary>
        public int above;
        private void LateUpdate() { target.sortingOrder = 1000 + above - Mathf.RoundToInt(anchor.position.y * 10f); }
    }
}
