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

        private Vector3? rest;
        private float stirred;
        /// <summary>Hrobník je zaříkává: kosti se třesou a zelenají (0–1).</summary>
        public void Stir(float progress)
        {
            rest = rest ?? transform.position;
            stirred = Time.time;
            transform.position = rest.Value + new Vector3(Mathf.Sin(Time.time * 45f) * 0.05f * progress, Mathf.Abs(Mathf.Sin(Time.time * 30f)) * 0.08f * progress, 0f);
            GetComponent<SpriteRenderer>().color = Color.Lerp(Color.white, new Color(0.5f, 1f, 0.55f), 0.3f + 0.7f * progress);
        }

        private void Update()
        {
            if (!rest.HasValue || Time.time - stirred < 0.1f) return;
            transform.position = rest.Value;
            rest = null;
            GetComponent<SpriteRenderer>().color = Color.white;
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
