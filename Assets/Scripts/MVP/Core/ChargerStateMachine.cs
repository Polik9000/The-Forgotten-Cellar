using System;

namespace TFC.Core
{
    public enum ChargerPhase { Idle, Telegraph, Charge, Stunned }

    public readonly struct ChargerParams
    {
        public float TriggerRange { get; }
        public float TelegraphTime { get; }
        public float ChargeDuration { get; }
        public float StunTime { get; }
        public float IdleTime { get; }

        public ChargerParams(float triggerRange, float telegraphTime, float chargeDuration, float stunTime, float idleTime)
        {
            if (triggerRange <= 0 || telegraphTime <= 0 || chargeDuration <= 0 || stunTime <= 0 || idleTime < 0)
                throw new ArgumentException("Neplatné parametry rozběhu.");
            TriggerRange = triggerRange; TelegraphTime = telegraphTime; ChargeDuration = chargeDuration;
            StunTime = stunTime; IdleTime = idleTime;
        }
    }

    /// <summary>
    /// Sklepní pes: Idle → Telegraph (viditelné znamení) → Charge (rozběh rovně) → Stunned (bezbranný) → Idle.
    /// Rozběh končí uplynutím času nebo nárazem do zdi. Zásah hráče za rozběhu se započítá jen jednou.
    /// </summary>
    public class ChargerStateMachine
    {
        private readonly ChargerParams p;
        private float timer;
        private bool hitThisCharge;

        public ChargerPhase Phase { get; private set; } = ChargerPhase.Idle;
        /// <summary>True jen v tom volání Update, ve kterém začal rozběh (Unity vrstva si zamkne směr).</summary>
        public bool ChargeJustStarted { get; private set; }
        public bool IsDefenseless => Phase == ChargerPhase.Stunned;
        /// <summary>Kolik sekund zbývá do konce fáze (v Idle po odpočinku 0, dokud není hráč v dosahu).</summary>
        public float TimeLeft => timer;

        public event Action<ChargerPhase, ChargerPhase> PhaseChanged;

        public ChargerStateMachine(ChargerParams p)
        {
            this.p = p;
            timer = p.IdleTime;
        }

        private void Go(ChargerPhase next)
        {
            var old = Phase;
            Phase = next;
            switch (next)
            {
                case ChargerPhase.Idle: timer = p.IdleTime; break;
                case ChargerPhase.Telegraph: timer = p.TelegraphTime; break;
                case ChargerPhase.Charge: timer = p.ChargeDuration; hitThisCharge = false; ChargeJustStarted = true; break;
                case ChargerPhase.Stunned: timer = p.StunTime; break;
            }
            PhaseChanged?.Invoke(old, next);
        }

        public void Update(float dt, float distanceToPlayer)
        {
            if (dt < 0) throw new ArgumentOutOfRangeException(nameof(dt));
            ChargeJustStarted = false;
            const float Eps = 1e-6f;
            while (true)
            {
                float step = Math.Min(dt, timer);
                timer -= step;
                dt -= step;
                if (timer > Eps) break; // fáze ještě trvá, čas došel

                if (Phase == ChargerPhase.Idle)
                {
                    // Odpočinek skončil: čeká na hráče v dosahu.
                    if (distanceToPlayer > p.TriggerRange) { timer = 0; break; }
                    Go(ChargerPhase.Telegraph);
                }
                else if (Phase == ChargerPhase.Telegraph) Go(ChargerPhase.Charge);
                else if (Phase == ChargerPhase.Charge) Go(ChargerPhase.Stunned);
                else Go(ChargerPhase.Idle);
            }
        }

        /// <summary>Hráč ho zastavil dřív, než se rozběhl: rovnou omráčení.</summary>
        public bool Interrupt()
        {
            if (Phase != ChargerPhase.Telegraph) return false;
            Go(ChargerPhase.Stunned);
            return true;
        }

        /// <summary>Hráč byl zasažen během rozběhu. Vrací true jen poprvé za rozběh (platí poškození).</summary>
        public bool RegisterPlayerHit()
        {
            if (Phase != ChargerPhase.Charge || hitThisCharge) return false;
            hitThisCharge = true;
            return true;
        }

        /// <summary>Pes se za rozběhu zarazí o hráče: rozběh končí omráčením jako o zeď. Volá jen ten, kdo to tak chce (rytíř běží dál).</summary>
        public void NotifyPlayerImpact()
        {
            if (Phase == ChargerPhase.Charge) Go(ChargerPhase.Stunned);
        }

        /// <summary>Náraz do zdi za rozběhu: pes se omráčí hned.</summary>
        public void NotifyWallHit()
        {
            if (Phase == ChargerPhase.Charge) Go(ChargerPhase.Stunned);
        }
    }
}
