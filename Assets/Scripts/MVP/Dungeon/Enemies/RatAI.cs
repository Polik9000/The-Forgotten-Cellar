using UnityEngine;

namespace TFC.Game
{
    /// <summary>Krysa (Pack): honí hráče a kousne při kontaktu.</summary>
    public class RatAI : EnemyBrain
    {
        private EnemyController reinforcements;
        private bool calledForHelp;
        private float fleeLeft;

        public override bool Committed => reinforcements != null;

        public override void Tick(float dt)
        {
            if (!calledForHelp && reinforcements == null && CanCallForHelp())
            {
                reinforcements = FindOtherPack();
                if (reinforcements != null)
                {
                    calledForHelp = true;
                    fleeLeft = 4f;
                }
            }
            if (reinforcements != null && reinforcements.Hp > 0f && (fleeLeft -= dt) > 0f)
            {
                Vector2 at = reinforcements.transform.position;
                if (Vector2.Distance(transform.position, at) > 1.5f)
                {
                    Body.WalkTo(at, dt, Body.Definition.Speed);
                    return;
                }
                foreach (var other in EnemyController.All)
                    if (other != null && other.Hp > 0f && other.Definition == Body.Definition && other.PackId == reinforcements.PackId)
                        other.Hunt(0);
                Body.Hunt(0);
            }
            reinforcements = null;
            Body.Chase(dt, Body.Definition.Speed);
        }

        private bool CanCallForHelp()
        {
            if (Body.Roam == null || Body.PackId < 0 || Body.Definition.PackMin < 2 || Body.Hunts || Body.IsBiting) return false;
            foreach (var other in EnemyController.All)
                if (other != null && other != Body && other.Hp > 0f && other.Definition == Body.Definition && other.PackId == Body.PackId)
                    return false;
            return true;
        }

        private EnemyController FindOtherPack()
        {
            EnemyController closest = null;
            float distance = float.PositiveInfinity;
            foreach (var other in EnemyController.All)
            {
                if (other == null || other.Hp <= 0f || other.Definition != Body.Definition || other.PackId < 0 || other.PackId == Body.PackId) continue;
                float gap = Vector2.Distance(other.transform.position, transform.position);
                if (gap >= distance) continue;
                distance = gap;
                closest = other;
            }
            return closest;
        }
    }
}
