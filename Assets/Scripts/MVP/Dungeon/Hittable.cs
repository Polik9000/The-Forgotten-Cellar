using System.Collections.Generic;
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
        /// <param name="magic">Kouzelné poškození (runy): neplatí na něj nehmotnost ducha.</param>
        void TakeDamage(float dmg, Vector2 from, bool magic = false);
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
