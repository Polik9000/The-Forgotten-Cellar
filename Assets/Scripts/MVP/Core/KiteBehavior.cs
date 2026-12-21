using System;

namespace TFC.Core
{
    public enum KiteMove { Approach, Hold, Retreat }

    /// <summary>
    /// Pavouk: drží odstup MinRange–MaxRange od hráče a plive pavučinu každých ShotCooldown s,
    /// když je hráč v dosahu střelby (MaxRange).
    /// </summary>
    public class KiteBehavior
    {
        public float MinRange { get; }
        public float MaxRange { get; }
        public float ShotCooldown { get; }
        private float cooldown;

        public KiteBehavior(float minRange, float maxRange, float shotCooldown)
        {
            if (minRange <= 0 || maxRange < minRange || shotCooldown <= 0) throw new ArgumentException("Neplatné parametry.");
            MinRange = minRange; MaxRange = maxRange; ShotCooldown = shotCooldown;
            cooldown = shotCooldown;
        }

        public KiteMove Decide(float distanceToPlayer)
        {
            if (distanceToPlayer < MinRange) return KiteMove.Retreat;
            if (distanceToPlayer > MaxRange) return KiteMove.Approach;
            return KiteMove.Hold;
        }

        /// <summary>Posune čas. Vrací true, když má pavouk právě teď vystřelit.</summary>
        public bool Tick(float dt, float distanceToPlayer)
        {
            cooldown = Math.Max(0, cooldown - dt);
            if (cooldown > 0 || distanceToPlayer > MaxRange) return false;
            cooldown = ShotCooldown;
            return true;
        }
    }
}
