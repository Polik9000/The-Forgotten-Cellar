using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Červ (Burrower): pod zemí ho nic nezraní a jde po hráči, je vidět jen hlína. Pak pod hráčem popraská zem a vynoří se.
    /// Kdo z prasklin uteče, má na něj chvíli času, než zase zaleze (Core PhaseCycle: pod zemí, praskliny, venku).
    /// </summary>
    public class WormAI : EnemyBrain
    {
        private const int Under = 0, Cracks = 1, Out = 2;
        private const float TrailWobble = 0.06f;

        private PhaseCycle cycle;
        private Sprite body;

        public bool IsOut => cycle != null && cycle.Phase == Out;
        public override bool CanBeHit => IsOut;
        public override bool Patrols => false;
        public override bool Committed => true;

        protected override void OnInit()
        {
            cycle = new PhaseCycle(Body.Definition.IdleTime, Body.Definition.TelegraphTime, Body.Definition.StunTime);
            body = Body.Renderer.sprite;
            Body.Renderer.sprite = Body.Config.art.wormTrail;
        }

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            // o hráči neví: leží pod zemí a čeká
            if (cycle.Phase == Under && !Body.IsAlerted) return;
            if (cycle.Phase == Under)
            {
                if (Body.Dist > 0.3f) Body.Approach(dt, def.Speed);
                transform.position += new Vector3(Mathf.Sin(Time.time * 30f) * TrailWobble * dt * 10f, 0, 0);
                if (!Body.CanFollow) return; // do startovní místnosti nesmí
                if (Body.FarFromFight) return; // daleko: jen se plíží, nevynoří se pod hráčem přes celé patro
            }
            if (!cycle.Tick(dt)) return;
            switch (cycle.Phase)
            {
                case Cracks:
                    // vynoří se tam, kde je hráč teď
                    transform.position = Body.CanStandAt(Body.Player.transform.position) ? Body.Player.transform.position : transform.position;
                    DangerZone.Circle(Body, transform.position, def.AttackRange, def.TelegraphTime, Body.Damage);
                    break;
                case Out: Body.Renderer.sprite = body; break;
                default: Body.Renderer.sprite = Body.Config.art.wormTrail; break;
            }
        }
    }
}
