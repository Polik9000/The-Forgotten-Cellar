using System;

namespace TFC.Core
{
    public enum TonguePhase { Ready, Windup, Cooldown }

    /// <summary>
    /// Ropucha: jazykem přitáhne hráče, jen když je v dosahu a mezi nimi není zeď.
    /// Útok má nápřah (hráč může odejít z dosahu nebo za překážku) a pak pauzu.
    /// </summary>
    public class TongueAttack
    {
        public float Range { get; }
        public float WindupTime { get; }
        public float CooldownTime { get; }

        private float timer;
        public TonguePhase Phase { get; private set; } = TonguePhase.Ready;

        public TongueAttack(float range, float windupTime, float cooldownTime)
        {
            if (range <= 0 || windupTime <= 0 || cooldownTime < 0) throw new ArgumentException("Neplatné parametry jazyka.");
            Range = range; WindupTime = windupTime; CooldownTime = cooldownTime;
        }

        /// <summary>Průběh nápřahu 0–1.</summary>
        public float WindupProgress => Phase == TonguePhase.Windup ? 1f - Math.Max(0f, timer) / WindupTime : 0f;

        /// <summary>Hráč jazyk zarazil dřív, než vyletěl.</summary>
        public bool Cancel()
        {
            if (Phase != TonguePhase.Windup) return false;
            Phase = TonguePhase.Cooldown;
            timer = CooldownTime;
            return true;
        }

        /// <summary>Čistá podmínka přitažení: v dosahu a bez zdi mezi ropuchou a hráčem.</summary>
        public static bool CanPull(float distanceToPlayer, float range, bool wallBetween)
        {
            return !wallBetween && distanceToPlayer <= range;
        }

        /// <summary>
        /// Posune čas. Vrací true právě v okamžiku, kdy se má hráč přitáhnout
        /// (nápřah dokončen a podmínka stále platí).
        /// </summary>
        public bool Update(float dt, float distanceToPlayer, bool wallBetween)
        {
            bool canPull = CanPull(distanceToPlayer, Range, wallBetween);
            switch (Phase)
            {
                case TonguePhase.Ready:
                    if (canPull) { Phase = TonguePhase.Windup; timer = WindupTime; }
                    return false;
                case TonguePhase.Windup:
                    if (!canPull) { Phase = TonguePhase.Ready; return false; } // hráč uhnul
                    timer -= dt;
                    if (timer > 0) return false;
                    Phase = TonguePhase.Cooldown;
                    timer = CooldownTime;
                    return true;
                default:
                    timer -= dt;
                    if (timer <= 0) Phase = TonguePhase.Ready;
                    return false;
            }
        }
    }
}
