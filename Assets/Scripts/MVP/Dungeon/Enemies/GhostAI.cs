using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Duch (Phaser): prochází zdmi a hráče pronásleduje i do dalších místností. Nehmotného zraní zbraň jen napůl; když útočí,
    /// zhmotní se a na chvíli je zranitelný naplno (Core GhostForm).
    /// </summary>
    public class GhostAI : EnemyBrain
    {
        private const float EtherealAlpha = 0.45f, FloatHeight = 0.12f, FloatSpeed = 3f;

        private GhostForm form;
        private bool awake;
        private float bob;

        public bool IsSolid => form.IsSolid;
        public override bool IsWindingUp => form.IsWindingUp;
        public override float WindupProgress => form != null ? form.WindupProgress : 0f;
        public override bool Interrupt() => form.Cancel();
        public override bool PassesWalls => true;
        public override bool StaysActive => awake;
        public override bool OwnsColor => true;
        public override bool Committed => true;

        protected override void OnInit()
        {
            var def = Body.Definition;
            form = new GhostForm(def.AttackWindup, def.AttackSpeed, def.SolidTime, def.EtherealDamage);
            Body.Renderer.color = new Color(1f, 1f, 1f, EtherealAlpha);
        }

        public override void Tick(float dt)
        {
            awake = true;
            var def = Body.Definition;
            // do startovní místnosti za hráčem nejde ani duch: vrací se domů
            if (Body.Roam != null && !Body.CanFollow) Body.Move(Body.PathDir * def.Speed * dt);
            else if (!form.IsWindingUp && Body.Dist > Body.Radius * 1.1f) Body.Move(Body.DirToPlayer * def.Speed * dt);
            float before = Mathf.Sin(bob);
            bob += dt * FloatSpeed;
            Body.Move(Vector2.up * ((Mathf.Sin(bob) - before) * FloatHeight));
            if (form.Tick(dt, Body.InReach) && Body.InReach) Body.HurtPlayer();

            Body.Renderer.flipX = Body.DirToPlayer.x > 0;
            Body.Renderer.color = new Color(1f, 1f, 1f, form.IsSolid ? 1f : EtherealAlpha);
        }

        public override float FilterDamage(float damage, Vector2 from, bool magic) => form.DamageTaken(damage, magic);
    }
}
