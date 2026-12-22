using TFC.Core;
using UnityEngine;

namespace TFC.Game
{
    /// <summary>Střela nepřítele: letí rovně a skončí o hráče, zeď, překážku nebo okraj místnosti. Dá se jí uhnout i se za něco schovat.</summary>
    public abstract class Projectile : MonoBehaviour
    {
        private const float HitDistance = 0.55f;

        public Vector2 velocity;
        public PlayerController player;
        public Rect bounds;
        private float life = 4f;

        private void Update()
        {
            if (!Step(Time.deltaTime)) Destroy(gameObject);
        }

        /// <summary>Posune střelu o jeden krok. Vrací false, když skončila (zásah, zeď, okraj místnosti, čas).</summary>
        public bool Step(float dt)
        {
            Vector2 from = transform.position;
            Vector2 p = from + velocity * dt;
            transform.position = p;
            life -= dt;
            if (life <= 0 || !bounds.Contains(p) || LineOfSight.Blocked(from, p)) return false;
            if (player == null || Vector2.Distance(p, player.transform.position) >= HitDistance) return true;
            OnHit();
            return false;
        }

        protected abstract void OnHit();
    }

    /// <summary>Pavučina pavouka: zpomalí hráče.</summary>
    public class WebProjectile : Projectile
    {
        protected override void OnHit()
        {
            GameSession.Slow.Apply();
            GameSession.Say(Loc.T("Webbed! You are slowed."));
        }
    }

    /// <summary>Šíp kostlivce lučištníka: zraní hráče.</summary>
    public class ArrowProjectile : Projectile
    {
        public float damage;
        public string source;

        protected override void OnHit() => player.Hurt(damage, source);
    }
}
