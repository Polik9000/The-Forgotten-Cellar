using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Věc, kterou hráč drží (vybraný slot hotbaru), nakreslená v jeho ruce. Zbraň je ve stejném měřítku jako ostatní sprity,
    /// hráč ji drží za rukojeť a při útoku s ní bodne ve směru útoku. Jídlo a lektvary jsou zmenšené, jinak by byly větší než on.
    /// </summary>
    public class HeldItemView : MonoBehaviour
    {
        /// <summary>Kde má Tobiasův zloděj ruku: od středu nohou do strany (kam se dívá) a nahoru (dlaždice).</summary>
        private const float HandSide = 0.17f, HandUp = 0.29f;
        private const float FoodScale = 0.6f;
        /// <summary>Od ruky ke středu spritu zbraně, sklon zbraně (stupně) a délka bodnutí (dlaždice, s).</summary>
        private const float GripToCentre = 0.2f, Tilt = 30f, StabReach = 0.75f, StabTime = 0.12f;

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
                bool stab = player.SinceAttack < StabTime;
                angle = stab ? Mathf.Atan2(player.Facing.y, player.Facing.x) * Mathf.Rad2Deg - 90f : -Tilt * side;
                Vector2 blade = Quaternion.Euler(0, 0, angle) * Vector3.up;
                hand += blade * (stab ? StabReach : GripToCentre);
            }
            transform.localPosition = hand;
            transform.localRotation = Quaternion.Euler(0, 0, angle);
        }
    }
}
