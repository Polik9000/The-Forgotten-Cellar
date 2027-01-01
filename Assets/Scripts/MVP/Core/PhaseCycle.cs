using System;

namespace TFC.Core
{
    /// <summary>
    /// Fáze pořád dokola, každá s vlastní délkou: Imp (odpočinek, značka, nabíjení) nebo Červ (pod zemí, praskliny, venku).
    /// </summary>
    public sealed class PhaseCycle
    {
        private const float Eps = 1e-5f;
        private readonly float[] seconds;
        private float left;

        public int Phase { get; private set; }
        /// <summary>Kolik z fáze už uběhlo (0–1).</summary>
        public float Progress => 1f - Math.Max(0f, left) / seconds[Phase];

        public PhaseCycle(params float[] seconds)
        {
            if (seconds.Length == 0 || Array.Exists(seconds, s => s <= 0)) throw new ArgumentException("Každá fáze musí mít délku.");
            this.seconds = seconds;
            left = seconds[0];
        }

        /// <summary>Posune čas. Vrací true ve chvíli, kdy začíná další fáze (<see cref="Phase"/> už je ta nová).</summary>
        public bool Tick(float dt)
        {
            left -= dt;
            if (left > Eps) return false;
            Jump((Phase + 1) % seconds.Length);
            return true;
        }

        public void Jump(int phase) { Phase = phase; left = seconds[phase]; }
    }

    /// <summary>Kouzlení, které jde přerušit (kletba kultisty): kdo ho včas trefí nebo se schová, tomu se nic nestane.</summary>
    public sealed class InterruptibleCast
    {
        private const float Eps = 1e-5f;
        private float left, rest;

        public float Seconds { get; }
        public float Cooldown { get; }
        public bool IsCasting { get; private set; }
        public float Progress => IsCasting ? 1f - Math.Max(0f, left) / Seconds : 0f;

        public InterruptibleCast(float seconds, float cooldown, float firstDelay = 0f)
        {
            if (seconds <= 0 || cooldown < 0) throw new ArgumentException("Neplatné parametry kouzla.");
            Seconds = seconds; Cooldown = cooldown; rest = firstDelay;
        }

        /// <summary>Posune čas. Vrací true ve chvíli, kdy je kouzlo hotové.</summary>
        public bool Tick(float dt, bool hasTarget)
        {
            rest -= dt;
            if (!hasTarget) { Interrupt(); return false; }
            if (!IsCasting)
            {
                if (rest > Eps) return false;
                IsCasting = true;
                left = Seconds;
                return false;
            }
            left -= dt;
            if (left > Eps) return false;
            IsCasting = false;
            rest = Cooldown;
            return true;
        }

        /// <summary>Přeruší kouzlení. Vrací true, když bylo co přerušit; pak si kultista musí odpočinout.</summary>
        public bool Interrupt()
        {
            if (!IsCasting) return false;
            IsCasting = false;
            rest = Cooldown;
            return true;
        }
    }

    /// <summary>Kamenná kůže golema: ubere kus z každé rány, ale vždycky něco projde. Zmrzlý kámen praská.</summary>
    public static class StoneSkin
    {
        /// <param name="least">Jaký díl rány projde vždycky.</param>
        /// <param name="chilledMultiplier">Násobič rány do zmrzlého, kůže ho pak nechrání.</param>
        public static float Taken(float damage, float armor, float least, bool chilled, float chilledMultiplier) =>
            chilled ? damage * chilledMultiplier : Math.Max(damage * least, damage - armor);
    }
}
