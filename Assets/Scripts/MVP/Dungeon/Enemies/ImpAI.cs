using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>
    /// Imp (Blinker): stojí, pak ukáže značku a přemístí se na ni, nabije ohnivou kouli a vystřelí tam, kde hráč zrovna je. Kdo počká
    /// u značky, dostane ho dřív, než vystřelí (Core PhaseCycle: odpočinek, značka, nabíjení).
    /// </summary>
    public class ImpAI : EnemyBrain
    {
        private const int Rest = 0, Mark = 1, Charge = 2;
        /// <summary>Kolik míst kolem hráče zkusí a kde drží kouli.</summary>
        private const int Tries = 16;
        private const float HandDistance = 0.6f, HandHeight = 0.6f;

        private PhaseCycle cycle;
        private GameObject mark, ball;
        private Vector2 target;

        /// <summary>Kam se právě chystá, null = nikam.</summary>
        public Vector2? MarkedSpot => mark != null ? target : (Vector2?)null;
        public bool IsCharging => cycle != null && cycle.Phase == Charge;
        public override bool Committed => true;
        public override float WindupProgress => IsCharging ? cycle.Progress : 0f;
        public override bool IsWindingUp => false;
        public override bool Interrupt()
        {
            if (!IsCharging) return false;
            if (ball != null) Destroy(ball);
            ball = null;
            cycle.Jump(Rest);
            return true;
        }
        public override bool Patrols => !IsCharging && mark == null;

        protected override void OnInit() => cycle = new PhaseCycle(Body.Definition.IdleTime, Body.Definition.TelegraphTime, Body.Definition.AttackWindup);

        public override void Tick(float dt)
        {
            var def = Body.Definition;
            Body.Renderer.flipX = Body.DirToPlayer.x > 0;
            // za hráčem se nesmí (startovní místnost): nechá toho, i rozdělané kouzlo, a jde domů
            if (Body.Roam != null && !Body.CanFollow)
            {
                if (mark != null) Destroy(mark);
                if (ball != null) Destroy(ball);
                mark = ball = null;
                cycle.Jump(Rest);
                Body.Approach(dt, def.Speed);
                return;
            }
            // při lovu přes celé patro se k hráči nejdřív musí dostat, nepřemisťuje se k němu odkudkoli
            if (cycle.Phase == Rest && Body.FarFromFight)
            {
                Body.Approach(dt, def.Speed);
                return;
            }
            if (cycle.Tick(dt))
            {
                switch (cycle.Phase)
                {
                    case Mark:
                        target = PickSpot();
                        mark = Glowing("ImpMark", Body.Config.art.impMark, target, -30);
                        break;
                    case Charge:
                        Destroy(mark);
                        mark = null;
                        transform.position = target;
                        ball = Glowing("ImpBall", Body.Config.art.fireball, target, 1600);
                        break;
                    default:
                        Shoot();
                        break;
                }
            }
            if (ball == null) return;
            ball.transform.position = Hand;
            ball.transform.localScale = Vector3.one * World.SpriteScale * Mathf.Lerp(0.3f, 1f, cycle.Progress);
        }

        private Vector2 Hand => (Vector2)transform.position + Body.DirToPlayer * HandDistance + Vector2.up * HandHeight;

        private static GameObject Glowing(string name, Sprite sprite, Vector2 at, int order)
        {
            var go = World.MakeSprite(name, sprite, at, order);
            World.Glow(go.GetComponent<SpriteRenderer>());
            return go;
        }

        /// <summary>Volné místo kousek od hráče, odkud na něj uvidí. Když žádné není, zůstane, kde je.</summary>
        private Vector2 PickSpot()
        {
            var def = Body.Definition;
            Vector2 p = Body.Player.transform.position;
            if (Body.CanFollow)
                for (int i = 0; i < Tries; i++)
                {
                    float angle = (float)Body.Rng.NextDouble() * Mathf.PI * 2f, dist = Mathf.Lerp(def.KeepDistanceMin, def.KeepDistanceMax, (float)Body.Rng.NextDouble());
                    var at = p + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dist;
                    if (Body.CanStandAt(at) && !LineOfSight.Blocked(at, p)) return at;
                }
            return transform.position;
        }

        private void Shoot()
        {
            if (ball == null) return;
            Vector2 from = Hand, dir = ((Vector2)Body.Player.transform.position + Vector2.up * HandHeight * 0.5f - from).normalized;
            ball.transform.localScale = Vector3.one * World.SpriteScale;
            ball.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            var shot = ball.AddComponent<ArrowProjectile>();
            shot.velocity = dir * Body.Definition.ShotSpeed; shot.player = Body.Player; shot.bounds = Body.Bounds;
            shot.damage = Body.Damage; shot.source = Body.Definition.Id;
            ball = null;
        }

        private void OnDestroy()
        {
            if (mark != null) Destroy(mark);
            if (ball != null) Destroy(ball);
        }
    }
}
