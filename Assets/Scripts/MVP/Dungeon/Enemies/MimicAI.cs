using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Mimik (Mimic): stojí na místě truhly, vypadá jako ona a nabízí i stejnou nápovědu. Odhalí se, když hráč přijde blízko, zkusí ho
    /// otevřít, nebo do něj uhodí (Core AmbushState). Po smrti z něj vypadne, co by bylo v truhle.
    /// </summary>
    public class MimicAI : EnemyBrain
    {
        /// <summary>Po odhalení chvíli jen cvakne zuby (s), ať jde uskočit.</summary>
        private const float FirstBiteDelay = 0.4f;

        private AmbushState ambush;
        private Interactable lid;

        public bool IsHidden => ambush == null || ambush.IsHidden;
        public override bool Committed => IsHidden;
        public override bool Patrols => !IsHidden;

        protected override void OnInit()
        {
            ambush = new AmbushState(Body.Definition.AmbushRange);
            Body.Renderer.sprite = Body.Config.art.chestClosed;
            lid = gameObject.AddComponent<Interactable>();
            lid.radius = DungeonBootstrap.ChestReach;
            lid.prompt = () => Loc.T("F: Open chest");
            lid.onUse = Reveal;
        }

        public override void Tick(float dt)
        {
            ambush.Update(Body.Dist);
            if (ambush.JustEmerged) Emerge();
            if (!IsHidden) Body.Chase(dt, Body.Definition.Speed);
        }

        private void Reveal() { if (ambush.Reveal()) Emerge(); }

        private void Emerge()
        {
            lid.enabledForUse = false;
            Body.Renderer.sprite = Body.Definition.Sprite;
            Body.DelayAttack(FirstBiteDelay);
            GameEvents.RaiseMimicRevealed(Body.Floor);
            GameSession.Say(Loc.T("The chest bites!"));
        }

        public override float FilterDamage(float damage, Vector2 from, bool magic)
        {
            Reveal();
            return damage;
        }

        public override void OnDeath() { if (Body.Dungeon != null) Body.Dungeon.DropChestLoot(transform.position); }
    }
}
