using System;
using System.Collections.Generic;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Věc, se kterou hráč mluví klávesou E (truhla, schody, studna, Martin…). Registr místo FindObjects.</summary>
    public class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();

        public float radius = 1.6f;
        public Func<string> prompt;
        public Action onUse;
        public bool enabledForUse = true;
        /// <summary>Jen pro truhly: zbylý obsah (kvůli testům a botovi), jinak null.</summary>
        public Func<List<ItemDefinition>> openContents;

        private void OnEnable() { All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        public static Interactable Nearest(Vector2 from)
        {
            Interactable best = null;
            float bestD = float.MaxValue;
            foreach (var i in All)
            {
                if (!i.enabledForUse) continue;
                float d = Vector2.Distance(from, i.transform.position);
                if (d <= i.radius && d < bestD) { best = i; bestD = d; }
            }
            return best;
        }
    }

    /// <summary>Sebratelný předmět nebo mince na zemi (maso z nepřátel, přebytek z truhly).</summary>
    public class Pickup : MonoBehaviour
    {
        public ItemDefinition item;
        public int coins;
        public Transform player;
        private float age;

        private void Update()
        {
            age += Time.deltaTime;
            transform.position += Vector3.up * (Mathf.Sin(age * 5f) * 0.1f * Time.deltaTime);
            if (player == null || age < 0.4f) return;
            if (Vector2.Distance(player.position, transform.position) > 0.8f) return;
            if (coins > 0) { GameSession.State.Coins += coins; GameSession.Say("+" + coins + " coins"); Destroy(gameObject); return; }
            if (item != null && GameSession.State.Inventory.TryAdd(item)) { GameSession.Say("Picked up " + item.DisplayName); Destroy(gameObject); }
        }
    }

    /// <summary>Střela pavouka (pavučina). Letí rovně, při zásahu zpomalí hráče.</summary>
    public class WebProjectile : MonoBehaviour
    {
        public Vector2 velocity;
        public PlayerController player;
        public Rect bounds;
        private float life = 4f;

        private void Update()
        {
            transform.position += (Vector3)(velocity * Time.deltaTime);
            life -= Time.deltaTime;
            Vector2 p = transform.position;
            if (life <= 0 || !bounds.Contains(p)) { Destroy(gameObject); return; }
            if (player != null && Vector2.Distance(p, player.transform.position) < 0.55f)
            {
                GameSession.Slow.Apply();
                GameSession.Say("Webbed! Slowed.");
                Destroy(gameObject);
            }
        }
    }
}
