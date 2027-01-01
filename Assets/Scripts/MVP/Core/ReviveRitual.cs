using System;

namespace TFC.Core
{
    /// <summary>
    /// Hrobník: když má na dosah kosti padlého kostlivce, zaříkává je po dobu Channel s a pak vstanou. Zmizí-li kosti dřív
    /// (nebo hrobník umře), začíná znovu. Po oživení si dává pauzu.
    /// </summary>
    public class ReviveRitual
    {
        private const float Eps = 1e-5f;
        private float channelLeft, cooldownLeft;

        public float Channel { get; }
        public float Cooldown { get; }
        public bool IsChanneling { get; private set; }
        /// <summary>Průběh zaříkávání 0–1.</summary>
        public float Progress => IsChanneling ? 1f - Math.Max(0f, channelLeft) / Channel : 0f;

        public ReviveRitual(float channel, float cooldown)
        {
            if (channel <= 0 || cooldown < 0) throw new ArgumentException("Neplatné parametry oživování.");
            Channel = channel;
            Cooldown = cooldown;
        }

        /// <summary>Posune čas. Vrací true právě v okamžiku, kdy kosti vstanou.</summary>
        public bool Tick(float dt, bool bonesInReach)
        {
            cooldownLeft = Math.Max(0f, cooldownLeft - dt);
            if (!bonesInReach || cooldownLeft > 0) { IsChanneling = false; return false; }
            if (!IsChanneling) { IsChanneling = true; channelLeft = Channel; return false; }
            channelLeft -= dt;
            if (channelLeft > Eps) return false;
            IsChanneling = false;
            cooldownLeft = Cooldown;
            return true;
        }

        public bool Interrupt()
        {
            if (!IsChanneling) return false;
            IsChanneling = false;
            cooldownLeft = Cooldown * 0.5f;
            return true;
        }
    }
}
