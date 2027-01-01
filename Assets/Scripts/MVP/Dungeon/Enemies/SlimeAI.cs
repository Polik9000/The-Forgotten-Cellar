using UnityEngine;

namespace TFC.Game
{
    /// <summary>Sliz (Splitter): poskakuje k hráči a po smrti se rozdělí na menší (EnemyDefinition.SplitInto). Hořící shoří celý.</summary>
    public class SlimeAI : EnemyBrain
    {
        private const float HopSpeed = 7f, Squash = 0.14f, SplitDistance = 0.5f;

        private Vector3 fullScale;
        private float hop;

        protected override void OnInit() => fullScale = transform.localScale;

        public override void Tick(float dt)
        {
            hop += dt * HopSpeed;
            float s = Mathf.Sin(hop) * Squash;
            transform.localScale = new Vector3(fullScale.x * (1f + s), fullScale.y * (1f - s), fullScale.z);
            Body.Chase(dt, Body.Definition.Speed);
        }

        public override void OnDeath()
        {
            var def = Body.Definition;
            if (def.SplitInto == null || Body.IsBurning) return;
            float start = (float)Body.Rng.NextDouble() * 360f;
            for (int i = 0; i < def.SplitCount; i++)
            {
                var small = Body.Spawn(def.SplitInto, transform.position);
                small.Move(Quaternion.Euler(0, 0, start + 360f * i / def.SplitCount) * Vector3.right * SplitDistance);
            }
        }
    }
}
