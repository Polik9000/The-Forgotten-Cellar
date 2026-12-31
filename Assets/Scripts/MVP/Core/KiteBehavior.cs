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

        /// <summary>O kolik za hranici dojde, než se zastaví, a jak dlouho musí hráče vidět, aby už neobcházel (s).</summary>
        private const float Settle = 0.7f, SeeTime = 0.3f, LossGrace = 0.12f;
        private KiteMove move = KiteMove.Hold;
        private float seen, hiddenFor;
        private bool foundSight;

        /// <summary>
        /// Kam jít. Co začne, to dokončí s rezervou: kdyby se rozhodoval každý snímek znovu, na hranici odstupu nebo u rohu by cukal
        /// sem a tam.
        /// </summary>
        /// <param name="hidden">Hráč je za zdí.</param>
        /// <param name="cornered">Dalším couváním by hráče ztratil z očí: radši zůstane stát.</param>
        public KiteMove Decide(float distanceToPlayer, bool hidden = false, bool cornered = false, float dt = 0f)
        {
            if (hidden)
            {
                hiddenFor += dt;
                seen = 0f;
                if (foundSight && dt > 0f && hiddenFor < LossGrace) return KiteMove.Hold;
                return move = KiteMove.Approach;
            }
            foundSight = true;
            hiddenFor = 0f;
            seen += dt;
            float settle = Math.Min(Settle, (MaxRange - MinRange) * 0.4f);
            if (move == KiteMove.Retreat && distanceToPlayer >= MinRange + settle) move = KiteMove.Hold;
            else if (move == KiteMove.Approach && distanceToPlayer <= MaxRange - settle)
            {
                if (seen >= SeeTime || dt <= 0f) move = KiteMove.Hold;
                else return KiteMove.Hold;
            }
            if (distanceToPlayer > MaxRange) move = KiteMove.Approach;
            else if (move == KiteMove.Hold && distanceToPlayer < MinRange) move = KiteMove.Retreat;
            return move == KiteMove.Retreat && cornered ? KiteMove.Hold : move;
        }

        /// <summary>Do výstřelu zbývá nejvýš tolik sekund a hráč je na dostřel: čas se napřáhnout.</summary>
        public bool AboutToShoot(float lead, float distanceToPlayer) => cooldown <= lead && distanceToPlayer <= MaxRange;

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
