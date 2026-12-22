using System;
using TFC.Core;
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
        private const float FullNoticeEvery = 3f;

        public ItemDefinition item;
        public int coins;
        public PlayerController player;
        private float age, nextFullNotice;

        private void Update()
        {
            age += Time.deltaTime;
            transform.position += Vector3.up * (Mathf.Sin(age * 5f) * 0.1f * Time.deltaTime);
            // mrtvý hráč nic nesebere: pravidla smrti už proběhla a věc z kobky by si odnesl domů
            if (player == null || player.IsDead || age < 0.4f) return;
            if (Vector2.Distance(player.transform.position, transform.position) > 0.8f) return;
            if (coins > 0) { GameSession.State.Coins += coins; GameSession.Say(Loc.F("+{0} coins", coins)); Destroy(gameObject); return; }
            if (item == null) return;
            if (GameSession.State.Inventory.TryTake(item)) { GameSession.Say(Loc.F("Picked up {0}", item.DisplayName)); Destroy(gameObject); }
            else if (age >= nextFullNotice) { nextFullNotice = age + FullNoticeEvery; GameSession.Say(Loc.T("Your backpack is full.")); }
        }
    }

    /// <summary>Střela pavouka (pavučina). Letí rovně, při zásahu zpomalí hráče. Zeď ani překážka ji nepustí, dá se za ni schovat.</summary>
    public class WebProjectile : MonoBehaviour
    {
        public Vector2 velocity;
        public PlayerController player;
        public Rect bounds;
        private float life = 4f;

        private void Update()
        {
            if (!Step(Time.deltaTime)) Destroy(gameObject);
        }

        /// <summary>Posune střelu o jeden krok. Vrací false, když skončila (zásah, zeď, okraj místnosti, čas).</summary>
        public bool Step(float dt)
        {
            Vector2 from = transform.position;
            Vector2 p = from + velocity * dt;
            transform.position = p;
            life -= dt;
            if (life <= 0 || !bounds.Contains(p) || LineOfSight.Blocked(from, p)) return false;
            if (player != null && Vector2.Distance(p, player.transform.position) < 0.55f)
            {
                GameSession.Slow.Apply();
                GameSession.Say(Loc.T("Webbed! You are slowed."));
                return false;
            }
            return true;
        }
    }
}
