using System.Collections.Generic;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Kosti po padlém kostlivci. Samy nic nedělají, ale hrobník ve stejné místnosti je umí oživit.</summary>
    public class BonePile : MonoBehaviour
    {
        /// <summary>Řazení: nad podlahou (−100), pod postavami i sloupy.</summary>
        private const int SortingOrder = -95;

        private static readonly List<BonePile> All = new List<BonePile>();

        /// <summary>Kdo z kostí vstane.</summary>
        public EnemyDefinition Definition { get; private set; }
        public int RoomId { get; private set; }

        public static BonePile Create(EnemyController dead)
        {
            var go = World.MakeSprite("Bones", dead.Config.art.bones, dead.transform.position, SortingOrder);
            var b = go.AddComponent<BonePile>();
            b.Definition = dead.Definition;
            b.RoomId = dead.RoomId;
            return b;
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        /// <summary>Nejbližší kosti v místnosti, nebo null.</summary>
        public static BonePile Nearest(int roomId, Vector2 from)
        {
            BonePile best = null;
            float bestDistance = float.MaxValue;
            foreach (var b in All)
            {
                float d = Vector2.Distance(from, b.transform.position);
                if (b.RoomId != roomId || d >= bestDistance) continue;
                best = b; bestDistance = d;
            }
            return best;
        }
    }
}
