using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Věc, kterou hráč drží (vybraný slot hotbaru), nakreslená v jeho ruce. Zbraň je ve stejném měřítku jako ostatní sprity,
    /// hráč ji drží za rukojeť a při útoku s ní hýbe podle druhu útoku. Jídlo a lektvary jsou zmenšené, jinak by byly větší než on.
    /// </summary>
    public class HeldItemView : MonoBehaviour
    {
        /// <summary>Kde má Tobiasův zloděj ruku: od středu nohou do strany (kam se dívá) a nahoru (dlaždice).</summary>
        private const float HandSide = 0.17f, HandUp = 0.29f;
        private const float FoodScale = 0.6f;
        /// <summary>Od ruky ke středu spritu zbraně (dlaždice), sklon zbraně (stupně) a o kolik ji hráč při bodnutí vysune (dlaždice).</summary>
        private const float GripToCentre = 0.2f, Tilt = 30f, Thrust = 0.35f, RaiseBack = 120f;

        private PlayerController player;
        private SpriteRenderer sr;

        public static HeldItemView Create(PlayerController player)
        {
            var go = World.MakeSprite("HeldItem", null, player.transform.position, 0, player.transform);
            var v = go.AddComponent<HeldItemView>();
            v.player = player;
            v.sr = go.GetComponent<SpriteRenderer>();
            return v;
        }

        /// <summary>
        /// Natočení zbraně (stupně) a o kolik je vysunutá z ruky: bodnutí, máchnutí shora, otočka, úder štítem, výstřel s trhnutím
        /// a zvednutá hůl. Při napřahování těžkého úderu jde zbraň nad hlavu a třese se.
        /// </summary>
        private float Pose(float side, out float reach)
        {
            reach = 0f;
            float rest = -Tilt * side, aim = Mathf.Atan2(player.Facing.y, player.Facing.x) * Mathf.Rad2Deg - 90f;
            float charge = player.Abilities != null ? player.Abilities.HeavyCharge : 0f;
            if (charge > 0f) return Mathf.LerpAngle(rest, aim + RaiseBack * side, Mathf.Sqrt(charge)) + Mathf.Sin(Time.time * 50f) * 4f * charge;
            float p = player.SwingProgress;
            if (p >= 1f) return rest;
            float wave = Mathf.Sin(p * Mathf.PI);
            switch (player.LastSwing)
            {
                case PlayerController.SwingKind.Heavy:
                    reach = 0.25f * wave;
                    return aim + Mathf.Lerp(RaiseBack, -70f, 1f - (1f - p) * (1f - p)) * side;
                case PlayerController.SwingKind.Spin:
                    reach = Thrust * 0.6f;
                    return aim - 360f * p * side;
                case PlayerController.SwingKind.Bash:
                    return rest - 25f * wave * side; // tlačí štít, zbraň jde stranou
                case PlayerController.SwingKind.Shoot:
                    reach = -0.12f * wave;
                    return aim;
                case PlayerController.SwingKind.Cast:
                    reach = 0.18f * wave;
                    return Mathf.LerpAngle(rest, aim * 0.4f, wave);
                default:
                    reach = Thrust * wave;
                    return aim;
            }
        }

        private void LateUpdate()
        {
            var item = GameSession.State != null ? GameSession.State.Inventory.SelectedHotbarItem : null;
            sr.sprite = item != null && !player.IsDead ? GameSession.Icon(item) : null;
            if (sr.sprite == null) return;
            sr.sortingOrder = player.Renderer.sortingOrder + 1;
            sr.color = player.Renderer.color;

            float side = player.FacesLeft ? -1f : 1f;
            var hand = new Vector2(HandSide * side, HandUp + player.WalkBob);
            float angle = 0f;
            bool weapon = item.Type == ItemType.Weapon;
            transform.localScale = Vector3.one * (World.SpriteScale * (weapon ? 1f : FoodScale));
            if (weapon)
            {
                angle = Pose(side, out float reach);
                Vector2 blade = Quaternion.Euler(0, 0, angle) * Vector3.up;
                hand += blade * (GripToCentre + reach);
            }
            transform.localPosition = hand;
            transform.localRotation = Quaternion.Euler(0, 0, angle);
        }
    }
}
