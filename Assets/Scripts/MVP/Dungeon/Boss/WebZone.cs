using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Pavučina na podlaze arény (Matka pavouků). Dokud je hráč uvnitř poloměru, každý snímek se obnoví zpomalení
    /// (stejné jako u pavučiny pavouka, po odchodu dobíhá). Leží nad podlahou a pod postavami.
    /// </summary>
    public class WebZone : MonoBehaviour
    {
        /// <summary>Řazení: nad podlahou arény (-100), pod překážkami (-90) i postavami.</summary>
        private const int SortingOrder = -95;

        private PlayerController player;
        private float radius;
        private bool inside;

        public float Radius => radius;

        public static WebZone Create(GameConfig config, PlayerController player, Vector2 pos, float radius)
        {
            var sprite = config.art.webZone;
            var go = World.MakeSprite("WebZone", sprite, pos, SortingOrder, null, false);
            // sprite se zmenší (nebo zvětší) tak, aby jeho šířka odpovídala průměru zóny
            if (sprite != null) go.transform.localScale = Vector3.one * (2f * radius / sprite.bounds.size.x);
            var z = go.AddComponent<WebZone>();
            z.player = player; z.radius = radius;
            return z;
        }

        private void Update()
        {
            if (player == null || player.IsDead) return;
            bool now = Vector2.Distance(player.transform.position, transform.position) <= radius;
            if (now)
            {
                GameSession.Slow.Apply();
                if (!inside) GameSession.Say(Loc.T("Webbed! You are slowed."));
            }
            inside = now;
        }
    }
}
