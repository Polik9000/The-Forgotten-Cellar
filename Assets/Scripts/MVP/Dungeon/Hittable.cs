using System.Collections.Generic;
using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Cokoli, co hráč může zasáhnout (nepřítel, boss, vajíčko, urna).</summary>
    public interface IHittable
    {
        Vector3 Position { get; }
        bool CanBeHit { get; }
        /// <summary>O kolik dál než běžného nepřítele jde cíl zasáhnout: střed velkého bosse je hluboko v jeho těle.</summary>
        float ExtraReach { get; }
        /// <summary>Jak vysoko nad Position sahá tělo (postavy mají Position u nohou), kvůli střelám namířeným do těla.</summary>
        float Height => 0f;
        /// <summary>Duch: zeď ho před zbraní neschová, stejně jako jeho ruce nezastaví.</summary>
        bool ThroughWalls => false;
        /// <summary>Dosáhne na něj rána z tohohle místa, nebo stojí za zdí?</summary>
        bool InTheOpen(Vector2 from) => ThroughWalls || !LineOfSight.Blocked(from, Position);
        /// <param name="by">Čím hráč útočí. Magie zraní i nehmotného ducha a XP za zabití jde do tohohle skillu.</param>
        /// <param name="runes">Účinky run ve zbrani, které zásah na cíli nechá (hoření, jed, zpomalení).</param>
        /// <returns>True, když cíl opravdu něco ztratil (ránu nezastavil štít).</returns>
        bool TakeDamage(float dmg, Vector2 from, SkillId by = SkillId.Melee, RuneEffects runes = default);
    }

    /// <summary>Registr zásahových cílů. Registrují se v OnEnable, odregistrují v OnDisable.</summary>
    public static class Hittables
    {
        public static readonly List<IHittable> All = new List<IHittable>();

        public static void Register(IHittable h) { if (h != null && !All.Contains(h)) All.Add(h); }
        public static void Unregister(IHittable h) { All.Remove(h); }

        /// <summary>Nejbližší zasažitelný cíl do dané vzdálenosti, null = žádný.</summary>
        public static IHittable Nearest(Vector2 from, float range, System.Predicate<IHittable> filter = null)
        {
            IHittable best = null;
            foreach (var h in All)
            {
                if (!h.CanBeHit || (filter != null && !filter(h))) continue;
                float d = Vector2.Distance(from, h.Position) - h.ExtraReach;
                if (d < range) { range = d; best = h; }
            }
            return best;
        }

        /// <summary>Kopie seznamu: poškození může cíl zničit uprostřed průchodu.</summary>
        public static List<IHittable> Copy() => new List<IHittable>(All);
    }
}
