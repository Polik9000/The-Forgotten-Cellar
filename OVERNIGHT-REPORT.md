# OVERNIGHT-REPORT (noc 2026-12-21)

Větev `claude/overnight-unity-wiring` (z `main`, ffc636b). Draft PR, nemergovat.
Úkol: napojit hotovou logiku z `TFC.Core` do Unity vrstvy, položky TODO 13, 10, 8, 12, 14 (v tomto pořadí).
Boj s novými nepřáteli ani bosse jsem nezačal.
Předchozí report (běh na `feature/mvp-cellar`) je v historii gitu, commit ffc636b.

## Nejdůležitější: tenhle běh neviděl Unity
V cloudovém kontejneru Unity není a žádný tvůj počítač nebyl připojený. **Oficiální příkaz z CLAUDE.md jsem nespustil.**
Místo něj jsem postavil offline kontrolu `tools/offline-check/` (.NET 8, NUnit, stuby Unity API, popis v jejím README):
- **type-check:** přeloží celé `Assets/Scripts/MVP/**`, `Assets/Editor/**`, `Assets/Tests/EditMode/**` a `Battle/Player.cs` proti stubům. Chybu typu `error CS` najde (ověřeno vloženou chybou), ale stuby nejsou skutečné Unity. Co Unity udělá za běhu (scény, serializace, UI layout), tím neověří.
- **Core testy:** spustí EditMode testy, které nepotřebují Unity.

Výsledek po každém commitu: **0 chyb překladu, Core testy 39 → 73/73 zelených.**
5 nových testů běží jen v Unity, takže je mám jen přeložené: `SessionSaveTests` (4) a `DeathFlowTests` (1).
**První krok pro tebe:** spustit příkaz z CLAUDE.md a ověřit 0× `error CS` a `failed="0"`.

## Metrika (odškrtnuté body TODO)
| Položka | Před | Po | Co zbývá |
|---|---|---|---|
| 13 Ukládání | 2/4 | 3/4 | bod „Menu v `Uvodni_Obrazovka`“: kód hotový, do scény ho dostane krok v editoru (níže) |
| 10 Smrt | 1/2 | 2/2 | ruční test |
| 8 Hlad | 3/5 | 5/5 | ruční test |
| 12 Skilly | 4/5 | 5/5 | ruční test |
| 14 Intro | 0/3 | 2/3 | bod „Scéna `Intro`“: kód a text hotové, do scény ho dostane krok v editoru |

Celkem +7 bodů. Každá položka metriku zlepšila, takže stop pravidlo se nespustilo. Žádná položka nepotřebovala víc než 1 pokus, proto v `BLOCKED.md` není žádná zablokovaná položka, jen rozhodnutí k potvrzení.

## Co je hotové (commity)
| Commit | Co |
|---|---|
| 1fce209 | Offline kontrola bez Unity (`tools/offline-check/`, spuštění `bash tools/offline-check/run.sh`). |
| 1f99fd3 | **13:** `AutoSave` (Core) ukládá jen po úspěšné akci: nákup, prodej, vyzvednutí ze studny, návrat, smrt. Během výpravy (sestup, další patro, poslání studnou, odchod ze hry) uloží snímek, který se po načtení vyhodnotí jako smrt. `GameSession.NewGame/Continue/HasSave`, `MenuFlow`, `MainMenuController` (převezme tlačítko Play jako New Game, nad ním přidá Continue, jen když existuje save). |
| 1c37d82 | **10:** `PlayerDeath`: pravidla A3, uložení a hláška o prstenu, po 2,5 s reálného času scéna Village. Používá ho nový hráč (`DungeonBootstrap`) i starý `Player.cs`. Ten už nedělá `Time.timeScale = 0` ani nezobrazuje DeadPanel (hlídá to test nad zdrojáky). |
| ca879db | **8:** HUD hladu má pruh i číslo „Hunger 73/100“ a na nule bliká červeně. Jídlo se jí klávesou F z vybraného slotu hotbaru (`FoodRules.TryEat`). Syrové maso padá z nepřátel se šancí z `EnemyDefinition.MeatDropChance`. Otrava masa tiká v kobce. Jed a zpomalení se po návratu i smrti zruší. |
| df80dcd | **12:** XP za zabití (`AwardKill`, XP × 1,2^(patro − 1)) a za zásah, který hráč dostane (`AwardHit`). Panel skillů v HUD: ikona, „Melee Lv 3“, pruh, „XP 4.0/12.1“. Hláška „Melee is now level 2!“. |
| 6d95dd5 | **14:** `IntroSequence` (Core, 4 stránky podle A9) a `IntroController`: klik nebo klávesa = další stránka, Skip/Esc, na konci uloží „intro viděno“ a načte Village. New Game → Intro → Village, Continue → Village. |
| 1d1cbcd | Časy přechodů (pauza po smrti, potvrzení New Game, minimum stránky intra) přesunuty do `GameConfig` podle pravidla „čísla do SO assetů“. |

Každý nový soubor je commitnutý i s `.meta`. Scény, prefaby ani `.asset` soubory jsem ručně neupravoval. Nový kód nehledá objekty podle `gameObject.name` (bootstrap se pozná podle komponenty, tlačítko Play podle akce `SwitchScene`).

## Co musíš udělat v editoru (jednou, asi 2 minuty)
1. Otevři projekt a počkej na import.
2. Spusť menu **TFC/Art/Build scenes**. Nástroj (`Assets/Editor/ArtTools.cs`) teď navíc:
   - do `Assets/Scenes/Intro.unity` přidá objekt `Intro` s `IntroController` a vyplní mu `config`,
   - do `Assets/Scenes/Uvodni_Obrazovka.unity` přidá objekt `MainMenu` s `MainMenuController` a vyplní `config` a `playButton` (tlačítko, které jako jediné volá `SwitchScene`),
   - obě scény uloží.
3. Když v konzoli uvidíš `[ArtTools] V Uvodni_Obrazovka nenalezeno právě jedno tlačítko se SwitchScene`, přetáhni ručně `Play(button)` do pole `Play Button` na objektu `MainMenu` a scénu ulož.
4. Volitelně: pokud Continue nesedí nad New Game, uprav `Continue Offset` na `MainMenu` (výchozí 80). Nové časy najdeš v `Assets/Data/GameConfig.asset` (`Death To Village Seconds` 2,5, `New Game Confirm Seconds` 3, `Intro Min Seconds Per Page` 0,3). Do assetu je Unity zapíše při dalším uložení.
5. Spusť EditMode testy příkazem z CLAUDE.md. Pak můžeš odškrtnout body „Menu v `Uvodni_Obrazovka`“ (13) a „Scéna `Intro`“ (14).

## Co čeká na ruční test v Play módu (začni z `Uvodni_Obrazovka`)
1. **Ukládání (13):** New Game → projdi intro → ve vesnici kup chléb → vypni hru → zapni → Continue. Mince, chléb a skilly jsou stejné a intro se neukáže.
2. **Menu (13):** bez save (smaž `save.json` v `Application.persistentDataPath`) není Continue vidět. Se save první klik na New Game ukáže „Overwrite save?“ a teprve druhý klik do 3 s začne novou hru.
3. **Smrt (10):** vezmi v kobce výbavu, měj 10 mincí a umři. Uvidíš „YOU DIED“ a hlášku o prstenu a po 2,5 s jsi ve vesnici s 10 mincemi, bez výbavy z kobky, se startovní dýkou. Hra nezamrzne. Pokud ještě používáš starou scénu `Hra`, umři i tam: přenese tě do vesnice a DeadPanel se neukáže.
4. **Hlad (8):** v kobce číslo „Hunger“ klesá. Až bude pod 60, vyber chléb na hotbaru (1–4) a stiskni F: číslo stoupne o 40. Ve vesnici (plný hlad) se nejí a chléb zůstane. Občas padne syrové maso z nepřítele, po snězení někdy otráví.
5. **Skilly (12):** po jedné výpravě bez grindu je Boj na blízko na levelu 3–4 (zapsat do playtest logu). Pruh XP Boje na blízko roste po zabití, pruh Obrany po zásahu.
6. **Intro (14):** New Game → 4 stránky → vesnice. Skip (i Esc) přeskočí celé intro. Continue jde rovnou do vesnice.

## Rozhodnutí, která jsem udělal sám (k potvrzení, detail v BLOCKED.md)
- S plným hladem se nejí a lektvar se nepije při plném HP (předmět zůstane, místo toho hláška).
- Jed a zpomalení se po návratu do vesnice i po smrti zruší.
- Kdo odejde ze hry dřív, než intro dočte nebo přeskočí, uvidí ho po Continue znovu.
- New Game se při existujícím save potvrzuje druhým kliknutím (bez dialogu).
- Hra se uloží i při zavření okna (během výpravy to znamená smrt při dalším načtení, podle A3).
- Text intra je v kódu (`IntroSequence.DefaultPages`) jako ostatní herní texty, ne v assetu. Je jen v ASCII kvůli pixelovému fontu.
- Nový level Obrany přidá +1 Max HP a hned i +1 aktuální HP.
- Layout UI (pozice, šířky pruhů, `continueOffset`) zůstal v kódu a na komponentě stejně jako zbytek HUD. Do `GameConfig` šla jen čísla, která ovlivňují hraní.

## Co je v BLOCKED.md
Žádná položka z této noci není zablokovaná. Přibyla sekce „Noc 2026-12-21: rozhodnutí k potvrzení“ (seznam výše) a poznámka, že offline kontrola nenahrazuje běh Unity. Starší rozhodnutí (stealth set, Obrana, co maže smrt, vesnické jídlo) zůstala beze změny. V přehledové tabulce Unity vrstvy jsou řádky Player.cs (smrt), Hlad, Skilly a Ukládání označené jako napojené.
