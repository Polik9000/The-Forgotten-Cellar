using System;

namespace TFC.Core
{
    /// <summary>
    /// Hlídkování: nepřítel, který o hráči neví, chodí mezi náhodnými body své místnosti a mezi nimi postává.
    /// Jen rozhoduje, kam jít; chůzi a překážky řeší volající.
    /// </summary>
    public class Patrol
    {
        /// <summary>Blíž než takhle (dlaždice) je cíl dosažený.</summary>
        private const float Arrived = 0.15f;

        private readonly Random rng;
        private readonly float pauseMin, pauseMax;
        private float pause, timeLeft, goalX, goalY;
        private bool walking;

        public Patrol(Random rng, float pauseMin, float pauseMax)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (pauseMin < 0 || pauseMax < pauseMin) throw new ArgumentException("Neplatné parametry hlídkování.");
            this.rng = rng; this.pauseMin = pauseMin; this.pauseMax = pauseMax;
            pause = Between(0, pauseMax); // smečka nevyrazí najednou
        }

        private float Between(float min, float max) => min + (float)rng.NextDouble() * (max - min);

        /// <summary>Zahodí cíl i postávání a hned vyrazí jinam.</summary>
        public void Restart() { walking = false; pause = 0; }

        /// <summary>
        /// Posune čas. Vrací true, když se má jít, a v <paramref name="toX"/>, <paramref name="toY"/> kam: náhodný bod obdélníku.
        /// Cíl, ke kterému se nedá dojít (překážka), se po chvíli vzdá; čas se počítá z délky cesty a rychlosti.
        /// </summary>
        public bool Tick(float dt, float x, float y, float minX, float minY, float maxX, float maxY, float speed, out float toX, out float toY)
        {
            toX = x; toY = y;
            if (walking)
            {
                timeLeft -= dt;
                float dx = goalX - x, dy = goalY - y;
                if (dx * dx + dy * dy < Arrived * Arrived || timeLeft <= 0)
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
                goalX = Between(minX, maxX);
                goalY = Between(minY, maxY);
                float dx = goalX - x, dy = goalY - y;
                timeLeft = (float)Math.Sqrt(dx * dx + dy * dy) / speed * 1.5f + 0.5f;
                walking = true;
            }
            toX = goalX; toY = goalY;
            return true;
        }
    }
}
