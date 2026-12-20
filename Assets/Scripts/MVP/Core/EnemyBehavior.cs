namespace TFC.Core
{
    /// <summary>Typ chování nepřítele. Konkrétní AI se doplňuje v položkách 6a–6g.</summary>
    public enum EnemyBehavior
    {
        Pack,       // krysa: rychlá, ve smečkách
        Erratic,    // netopýr: cik-cak s pauzami
        Ambusher,   // had: schovaný, vyskočí
        Charger,    // pes: telegraf, rozběh, omráčení
        Ranged,     // pavouk: drží odstup, plive pavučinu
        Puller,     // ropucha: přitahuje jazykem
        Boss        // Matka pavouků
    }
}
