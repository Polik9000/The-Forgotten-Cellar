namespace TFC.Core
{
    /// <summary>Kryt spuštěný útokem: po tu dobu hráč nekryje, i když blok drží nebo má zapnutý.</summary>
    public class BlockLower
    {
        private float left;
        public bool IsLowered => left > 0f;

        /// <summary>Spustí kryt na danou dobu (s). Delší běžící dobu nezkrátí.</summary>
        public void Lower(float seconds) { if (seconds > left) left = seconds; }

        public void Tick(float dt) { if (left > 0f) left -= dt; }
    }

    /// <summary>
    /// Blok na telefonu: klepnutím se zapne a dalším vypne, palec tak zůstane volný na útok.
    /// Vypne se sám, když se ve slotu změní schopnost.
    /// </summary>
    public class AbilityToggle
    {
        private AbilityId? ability;
        public bool On { get; private set; }

        /// <param name="inSlot">Co je zrovna ve slotu tlačítka.</param>
        /// <param name="tapped">Kleplo se na tlačítko od minulého dotazu.</param>
        public bool Update(AbilityId? inSlot, bool tapped)
        {
            if (inSlot != ability) { ability = inSlot; On = false; }
            if (tapped && inSlot.HasValue) On = !On;
            return On;
        }

        public void Reset() => On = false;
    }
}
