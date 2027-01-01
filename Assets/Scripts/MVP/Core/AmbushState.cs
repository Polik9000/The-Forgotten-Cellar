namespace TFC.Core
{
    /// <summary>
    /// Had ze suti a mimik: dokud hráč není blíž než TriggerRange, je schovaný (hada v suti nejde ani trefit).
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

        /// <summary>Odhalí se bez ohledu na vzdálenost (do mimika někdo uhodil). Vrací true, když byl dosud schovaný.</summary>
        public bool Reveal()
        {
            bool was = IsHidden;
            IsHidden = false;
            return was;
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
