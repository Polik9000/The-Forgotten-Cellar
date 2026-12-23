namespace TFC.Core
{
    /// <summary>Výprava odložená na začátku patra („Uložit a odejít“): co se po načtení vrátí kromě patra a seedu.</summary>
    public sealed class SuspendedRun
    {
        public float Hp { get; }
        public float Hunger { get; }
        public SuspendedRun(float hp, float hunger) { Hp = hp; Hunger = hunger; }
    }
}
