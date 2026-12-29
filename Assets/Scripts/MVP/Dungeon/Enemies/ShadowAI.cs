using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Stín (Lurker): mimo světlo není vidět a nejde trefit. Připlíží se, udeří a zase zmizí ve tmě. Ve slabé záři kolem hráče ho zraní
    /// každý, u pochodně, s lucernou nebo s kouzlem Světlo dostává víc a je pomalejší.
    /// </summary>
    public class ShadowAI : EnemyBrain
    {
        private const float FirstAttackDelay = 0.4f;
        private BossAttack claw;

        public override bool IsWindingUp => claw != null && claw.Phase == BossAttackPhase.Windup;
        public override float WindupProgress => claw != null ? claw.WindupProgress : 0f;
        public override bool Interrupt() => claw.Cancel();
        public override bool Committed => IsWindingUp;
        public override bool CanBeHit => Lights.IsLit(transform.position);

        protected override void OnInit() => claw = new BossAttack(Body.Definition.AttackWindup, Body.Definition.AttackSpeed, FirstAttackDelay);

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            float speed = def.Speed * (Lights.Dark && Lights.IsBright(transform.position) ? def.BrightSpeed : 1f);
            if (claw.Tick(dt, Body.InReach)) { if (Body.InReach) Body.HurtPlayer(); return; }
            if (IsWindingUp) return;
            // po úderu couvá zpátky do tmy
            if (claw.Phase == BossAttackPhase.Cooldown && claw.Strikes > 0 && Body.Dist < def.KeepDistanceMax) Body.Move(-Body.DirToPlayer * speed * dt);
            else if (Body.Dist > Body.Radius * 1.1f) Body.Approach(dt, speed);
        }

        public override float FilterDamage(float damage, Vector2 from, bool magic) =>
            Lights.Dark && Lights.IsBright(transform.position) ? damage * Body.Definition.BrightDamage : damage;

        /// <summary>Barvu řídí EnemyController (rána, oheň, led), tady se jen schová ve tmě.</summary>
        private void LateUpdate()
        {
            if (Body == null) return;
            var c = Body.Renderer.color;
            c.a = CanBeHit ? 1f : 0f;
            Body.Renderer.color = c;
        }
    }
}
