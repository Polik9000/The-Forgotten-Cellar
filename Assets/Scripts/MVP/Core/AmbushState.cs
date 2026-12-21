namespace TFC.Core
{
    /// <summary>
    /// Had ze suti: dokud hráč není blíž než TriggerRange, je schovaný a nedá se trefit.
    /// Jakmile vyskočí, zůstane odhalený.
    /// </summary>
    public class AmbushState
    {
        public float TriggerRange { get; }
        public bool IsHidden { get; private set; } = true;
        /// <summary>Schovaného hada trefit nejde.</summary>
        public bool CanBeHit => !IsHidden;
        /// <summary>Vrací se na true právě v jednom volání: v okamžiku výskoku.</summary>
        public bool JustEmerged { get; private set; }

        public AmbushState(float triggerRange)
        {
            TriggerRange = triggerRange;
        }

        public void Update(float distanceToPlayer)
        {
            JustEmerged = false;
            if (IsHidden && distanceToPlayer <= TriggerRange)
            {
                IsHidden = false;
                JustEmerged = true;
            }
        }
    }
}
