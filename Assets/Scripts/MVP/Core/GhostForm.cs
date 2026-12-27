using System;

namespace TFC.Core
{
    /// <summary>
    /// Duch: nehmotného zraní zbraň jen zčásti, magie vždy naplno. Když útočí, zhmotní se: po celý nápřah a ještě chvíli po úderu
    /// platí každý zásah naplno.
    /// </summary>
    public class GhostForm
    {
        private readonly BossAttack attack;
        private float solidLeft;

        /// <summary>Jak dlouho po úderu zůstane hmotný (s).</summary>
        public float SolidTime { get; }
        /// <summary>Podíl poškození, který nehmotnému ubere zbraň (0,5 = polovina).</summary>
        public float EtherealDamage { get; }
        public bool IsSolid => attack.Phase == BossAttackPhase.Windup || solidLeft > 0;
        public bool IsWindingUp => attack.Phase == BossAttackPhase.Windup;
        public float WindupProgress => attack.WindupProgress;

        public GhostForm(float windup, float cooldown, float solidTime, float etherealDamage)
        {
            if (solidTime < 0 || etherealDamage < 0 || etherealDamage > 1) throw new ArgumentException("Neplatné parametry ducha.");
            attack = new BossAttack(windup, cooldown);
            SolidTime = solidTime;
            EtherealDamage = etherealDamage;
        }

        public bool Cancel() => attack.Cancel();

        /// <summary>Posune čas. Vrací true v okamžiku úderu (jestli zasáhne, rozhoduje volající podle dosahu).</summary>
        public bool Tick(float dt, bool playerInRange)
        {
            solidLeft = Math.Max(0f, solidLeft - dt);
            if (!attack.Tick(dt, playerInRange)) return false;
            solidLeft = SolidTime;
            return true;
        }

        public float DamageTaken(float damage, bool magic) => magic || IsSolid ? damage : damage * EtherealDamage;
    }
}
