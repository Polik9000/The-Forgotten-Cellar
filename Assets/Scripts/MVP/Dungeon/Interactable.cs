using System;
using TFC.Core;
using System.Collections.Generic;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Věc, se kterou hráč mluví klávesou F (truhla, schody, studna, Martin…). Registr místo FindObjects.</summary>
    public class Interactable : MonoBehaviour
    {
        public static readonly List<Interactable> All = new List<Interactable>();

        public float radius = 1.6f;
        public Func<string> prompt;
        public Action onUse;
        public bool enabledForUse = true;
        /// <summary>Jen pro truhly: zbylý obsah (kvůli testům a botovi), jinak null.</summary>
        public Func<List<IItem>> openContents;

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
                if (d > i.radius || d >= bestD) continue;
                // bez nápovědy není co použít: vybraná truhla nesmí zakrýt schody nebo studnu hned vedle
                if (i.prompt != null && string.IsNullOrEmpty(i.prompt())) continue;
                best = i; bestD = d;
            }
            return best;
        }
    }

    /// <summary>Sebratelný předmět nebo mince na zemi (maso z nepřátel, přebytek z truhly).</summary>
    public class Pickup : MonoBehaviour
    {
        public static readonly List<Pickup> All = new List<Pickup>();
        private const float FullNoticeEvery = 3f;

        public ItemDefinition item;
        public int coins;
        public PlayerController player;
        private float age, nextFullNotice;

        private void OnEnable() { All.Add(this); }
        private void OnDisable() { All.Remove(this); }

        /// <summary>Zmizí hned. Destroy počká na konec snímku a uložení mezitím by věc zapsalo u hráče i na zemi.</summary>
        private void Vanish()
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void Update()
        {
            age += Time.deltaTime;
            transform.position += Vector3.up * (Mathf.Sin(age * 5f) * 0.1f * Time.deltaTime);
            // mrtvý hráč nic nesebere: pravidla smrti už proběhla a věc z kobky by si odnesl domů
            if (player == null || player.IsDead || age < 0.4f) return;
            if (Vector2.Distance(player.transform.position, transform.position) > 0.8f) return;
            if (coins > 0) { GameSession.State.Coins += coins; GameSession.Say(Loc.F("+{0} coins", coins)); Vanish(); return; }
            if (item == null) return;
            if (GameSession.State.Inventory.TryTake(item)) { GameSession.Say(Loc.F("Picked up {0}", item.DisplayName)); Vanish(); }
            else if (age >= nextFullNotice) { nextFullNotice = age + FullNoticeEvery; GameSession.Say(Loc.T("Your backpack is full.")); }
        }
    }
}
