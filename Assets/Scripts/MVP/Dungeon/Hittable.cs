using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Cokoli, co hráč může zasáhnout útokem na blízko (nepřítel, později boss a vajíčka).</summary>
    public interface IHittable
    {
        Vector3 Position { get; }
        bool CanBeHit { get; }
        /// <summary>O kolik dál než běžného nepřítele jde cíl zasáhnout: střed velkého bosse je hluboko v jeho těle.</summary>
        float ExtraReach { get; }
        /// <param name="magic">Kouzelné poškození: neplatí na něj nehmotnost ducha.</param>
        /// <param name="runes">Účinky run ve zbrani, které zásah na cíli nechá (hoření, jed, zpomalení).</param>
        /// <returns>True, když cíl opravdu něco ztratil (ránu nezastavil štít).</returns>
        bool TakeDamage(float dmg, Vector2 from, bool magic = false, RuneEffects runes = default);
    }

    /// <summary>Registr zásahových cílů. Registrují se v OnEnable, odregistrují v OnDisable.</summary>
    public static class Hittables
    {
        public static readonly List<IHittable> All = new List<IHittable>();

        public static void Register(IHittable h) { if (h != null && !All.Contains(h)) All.Add(h); }
        public static void Unregister(IHittable h) { All.Remove(h); }

        /// <summary>Kopie seznamu: poškození může cíl zničit uprostřed průchodu.</summary>
        public static List<IHittable> Copy() => new List<IHittable>(All);
    }
}
