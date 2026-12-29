using System;

namespace TFC.Core
{
    public enum LeapPhase { Rest, Crouch, Air, Dazed }

    /// <summary>
    /// Skok Matky pavouků: přikrčí se (je vidět, kam dopadne), vyletí, dopadne a chvíli se nemůže vzpamatovat. Odpočinek se počítá
    /// až od vzpamatování, takže dva skoky za sebou nepřijdou nikdy.
    /// </summary>
    public class LeapAttack
    {
        private const float Eps = 1e-5f;
        private readonly float crouch, air, dazed;
        private float left;

        public LeapPhase Phase { get; private set; } = LeapPhase.Rest;
        /// <summary>Kolik z fáze uběhlo (0–1).</summary>
        public float Progress { get; private set; }
        /// <summary>Zbytek odpočinku do dalšího skoku (s), při skoku 0.</summary>
        public float RestLeft => Phase == LeapPhase.Rest ? Math.Max(0f, left) : 0f;
        /// <summary>Od přikrčení po dopad (s): tolik času má hráč na útěk.</summary>
        public float WarnTime => crouch + air;
        private float length;

        public LeapAttack(float firstRest, float crouch, float air, float dazed)
        {
            if (firstRest < 0 || crouch <= 0 || air <= 0 || dazed <= 0) throw new ArgumentException("Neplatné parametry skoku.");
            this.crouch = crouch; this.air = air; this.dazed = dazed;
            left = length = firstRest;
        }

        /// <param name="mayStart">Smí teď začít (ne uprostřed kousnutí).</param>
        /// <param name="rest">Odpočinek, který začne po vzpamatování.</param>
        /// <returns>True ve chvíli, kdy začala nová fáze.</returns>
        public bool Tick(float dt, bool mayStart, float rest)
        {
            left -= dt;
            Progress = length <= 0 ? 1f : Math.Min(1f, 1f - Math.Max(0f, left) / length);
            if (left > Eps || (Phase == LeapPhase.Rest && !mayStart)) return false;
            switch (Phase)
            {
                case LeapPhase.Rest: Go(LeapPhase.Crouch, crouch); break;
                case LeapPhase.Crouch: Go(LeapPhase.Air, air); break;
                case LeapPhase.Air: Go(LeapPhase.Dazed, dazed); break;
                default: Go(LeapPhase.Rest, rest); break;
            }
            return true;
        }

        /// <summary>Zkrátí odpočinek, který už běží (boss se právě rozzuřil).</summary>
        public void Hurry(float rest) { if (Phase == LeapPhase.Rest) left = Math.Min(left, rest); }

        private void Go(LeapPhase phase, float seconds) { Phase = phase; left = length = seconds; Progress = 0f; }
    }
}
