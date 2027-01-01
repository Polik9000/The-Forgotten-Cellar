namespace TFC.Core
{
    /// <summary>Typ chování nepřítele. Hodnoty jsou uložené v assetech, nové se přidávají na konec.</summary>
    public enum EnemyBehavior
    {
        Pack,       // krysa: rychlá, ve smečkách
        Erratic,    // netopýr: cik-cak s pauzami
        Ambusher,   // had: schovaný, vyskočí
        Charger,    // pes: telegraf, rozběh, omráčení
        Ranged,     // pavouk: drží odstup, plive pavučinu
        Puller,     // ropucha: přitahuje jazykem
        Boss,       // Matka pavouků
        Shielded,   // kostlivec voják: štít zepředu
        Archer,     // kostlivec lučištník: natáhne luk a vystřelí
        Splitter,   // sliz: po smrti se rozdělí
        Phaser,     // duch: prochází zdmi
        Reviver,    // hrobník: oživuje kostlivce
        Mimic,      // mimik: dělá, že je truhla
        BoneKnight, // Kostěný rytíř, boss krypt
        Lurker,     // stín: ve tmě neviditelný
        Curser,     // kultista: kletba, kterou jde přerušit
        Blinker,    // imp: teleportuje se ke značce a střílí
        Crusher,    // kamenný golem: pomalý, odolný, úder do země
        Burrower,   // červ: vynoří se pod hráčem
        Archmage,   // učitel mága
        Commander,  // učitel rytíře
        Huntmaster, // učitel lukostřelce
        Guildmaster,// učitel zloděje
        DarkLord,   // pán zla, poslední boss
        Pickpocket  // kapsář z krypty
    }
}
