using System;
using System.Collections.Generic;

namespace TFC.Core
{
    /// <summary>Vajíčko Matky pavouků: po HatchTime s se vylíhne pavouk, dřív rozbité nevylíhne nic.</summary>
    public class SpiderEgg
    {
        private const float Eps = 1e-5f;
        private float remaining;

        public float HatchTime { get; }
        public bool Hatched { get; private set; }
        public bool Broken { get; private set; }
        public bool IsActive => !Hatched && !Broken;
        /// <summary>Zbývající čas do vylíhnutí (s); po vylíhnutí 0 nebo méně.</summary>
        public float Remaining => remaining;

        public SpiderEgg(float hatchTime)
        {
            if (hatchTime <= 0) throw new ArgumentOutOfRangeException(nameof(hatchTime));
            HatchTime = hatchTime;
            remaining = hatchTime;
        }

        /// <summary>Posune čas. Vrací true právě jednou: v okamžiku vylíhnutí.</summary>
        public bool Tick(float dt)
        {
            if (!IsActive) return false;
            remaining -= dt;
            if (remaining > Eps) return false;
            Hatched = true;
            return true;
        }

        /// <summary>Hráč vajíčko rozbil. Po vylíhnutí už to nejde.</summary>
        public bool Break()
        {
            if (!IsActive) return false;
            Broken = true;
            return true;
        }
    }

    [Flags]
    public enum BossAction { None = 0, SpinWeb = 1, LayEgg = 2 }

    public readonly struct BossParams
    {
        public float WebInterval { get; }
        public float EggInterval { get; }
        public float EggHatchTime { get; }
        public int MaxEggs { get; }

        public BossParams(float webInterval, float eggInterval, float eggHatchTime, int maxEggs)
        {
            if (webInterval <= 0 || eggInterval <= 0 || eggHatchTime <= 0 || maxEggs < 1)
                throw new ArgumentException("Neplatné parametry bosse.");
            WebInterval = webInterval; EggInterval = eggInterval; EggHatchTime = eggHatchTime; MaxEggs = maxEggs;
        }
    }

    /// <summary>
    /// Matka pavouků: v pravidelných intervalech zapřádá arénu pavučinami (zóny se zpomalením jako SlowStatus)
    /// a klade vajíčka (nejvýš MaxEggs najednou). Vylíhnutá vajíčka hlásí počet nových malých pavouků.
    /// </summary>
    public class BossScheduler
    {
        private readonly BossParams p;
        private float webTimer, eggTimer;
        private readonly List<SpiderEgg> eggs = new List<SpiderEgg>();

        public IReadOnlyList<SpiderEgg> Eggs => eggs;
        public int ActiveEggs { get { int n = 0; foreach (var e in eggs) if (e.IsActive) n++; return n; } }
        public int WebsSpun { get; private set; }
        public int SpiderlingsHatched { get; private set; }

        public BossScheduler(BossParams p)
        {
            this.p = p;
            webTimer = p.WebInterval;
            eggTimer = p.EggInterval;
        }

        /// <summary>Posune čas, vrací akce, které má boss provést v tomto kroku, a počet právě vylíhlých pavouků.</summary>
        /// <param name="eggPace">Kolikrát rychleji klade vajíčka (rozzuřená); líhnou se pořád stejně dlouho.</param>
        public BossAction Tick(float dt, out int newSpiderlings, float eggPace = 1f)
        {
            var action = BossAction.None;
            newSpiderlings = 0;

            foreach (var e in eggs) if (e.Tick(dt)) newSpiderlings++;
            eggs.RemoveAll(e => !e.IsActive);
            SpiderlingsHatched += newSpiderlings;

            webTimer -= dt;
            if (webTimer <= 1e-5f)
            {
                webTimer += p.WebInterval;
                WebsSpun++;
                action |= BossAction.SpinWeb;
            }

            eggTimer -= dt * eggPace;
            if (eggTimer <= 1e-5f)
            {
                eggTimer += p.EggInterval;
                if (ActiveEggs < p.MaxEggs)
                {
                    eggs.Add(new SpiderEgg(p.EggHatchTime));
                    action |= BossAction.LayEgg;
                }
            }
            return action;
        }
    }
}
