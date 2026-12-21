using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Had (Ambusher): schovaný pod sutí, vyskočí, když se hráč přiblíží. Zásah (kontakt i výpad) otráví hráče.
    /// Dokud je schovaný, ukazuje se jen náznak suti a nedá se trefit.
    /// </summary>
    public class SnakeAI : EnemyBrain
    {
        private AmbushState ambush;
        private float lungeTimer;
        private Vector2 dirLock;

        public override bool CanBeHit => ambush == null || ambush.CanBeHit;
        public override bool OwnsColor => ambush != null && ambush.IsHidden;

        protected override void OnInit()
        {
            ambush = new AmbushState(Body.Definition.ChaseRange);
            var sr = Body.Renderer;
            var rubble = Body.Config != null && Body.Config.art != null ? Body.Config.art.rubble : null;
            if (rubble != null) { sr.sprite = rubble; sr.color = Color.white; }
            else sr.color = new Color(1, 1, 1, 0f); // bez obrázku suti zůstane had neviditelný jako dřív
        }

        public override void Tick(float dt)
        {
            ambush.Update(Body.Dist);
            if (ambush.IsHidden) return;
            if (ambush.JustEmerged)
            {
                var sr = Body.Renderer;
                if (Body.Definition.Sprite != null) sr.sprite = Body.Definition.Sprite;
                sr.color = Color.white;
                lungeTimer = 0.25f;
                dirLock = Body.DirToPlayer;
                GameSession.Say("A snake lunges out!");
            }
            if (lungeTimer > 0)
            {
                lungeTimer -= dt;
                Body.Move(dirLock * Body.Definition.Speed * 3f * dt);
                Strike();
                return;
            }
            if (Body.Dist > Body.Definition.ChaseRange) return;
            if (Body.Dist > EnemyController.BodyRadius * 1.1f) Body.Move(Body.DirToPlayer * Body.Definition.Speed * dt);
            Strike();
        }

        /// <summary>Kontaktní útok: poškození z assetu a jed.</summary>
        private void Strike()
        {
            if (Body.ContactAttack()) GameSession.Poison.Apply();
        }
    }
}
