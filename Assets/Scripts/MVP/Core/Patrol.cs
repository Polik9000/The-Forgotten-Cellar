using System;

namespace TFC.Core
{
    /// <summary>
    /// Hlídkování: nepřítel, který zrovna nikoho nehoní, chodí mezi náhodnými body kolem svého místa a mezi nimi postává.
    /// Jen rozhoduje, kam jít; chůzi a překážky řeší volající.
    /// </summary>
    public class Patrol
    {
        /// <summary>Blíž než takhle (dlaždice) je cíl dosažený.</summary>
        private const float Arrived = 0.15f;

        private readonly Random rng;
        private readonly float radius, pauseMin, pauseMax;
        private float pause, walked, goalX, goalY;
        private bool walking;

        public Patrol(Random rng, float radius, float pauseMin, float pauseMax)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (radius <= 0 || pauseMin < 0 || pauseMax < pauseMin) throw new ArgumentException("Neplatné parametry hlídkování.");
            this.rng = rng; this.radius = radius; this.pauseMin = pauseMin; this.pauseMax = pauseMax;
            pause = Between(0, pauseMax); // smečka nevyrazí najednou
        }

        private float Between(float min, float max) => min + (float)rng.NextDouble() * (max - min);

        /// <summary>
        /// Posune čas. Vrací true, když se má jít, a v <paramref name="toX"/>, <paramref name="toY"/> kam. Cíl, ke kterému se nedá
        /// dojít, se po chvíli vzdá (<paramref name="maxWalk"/> s).
        /// </summary>
        public bool Tick(float dt, float x, float y, float homeX, float homeY, float maxWalk, out float toX, out float toY)
        {
            toX = x; toY = y;
            if (walking)
            {
                walked += dt;
                float dx = goalX - x, dy = goalY - y;
                if (dx * dx + dy * dy < Arrived * Arrived || walked >= maxWalk)
                {
                    walking = false;
                    pause = Between(pauseMin, pauseMax);
                    return false;
                }
            }
            else
            {
                pause -= dt;
                if (pause > 0) return false;
                double angle = rng.NextDouble() * Math.PI * 2;
                float dist = Between(radius * 0.4f, radius);
                goalX = homeX + (float)Math.Cos(angle) * dist;
                goalY = homeY + (float)Math.Sin(angle) * dist;
                walked = 0;
                walking = true;
            }
            toX = goalX; toY = goalY;
            return true;
        }
    }
}
