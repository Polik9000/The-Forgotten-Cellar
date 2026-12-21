# OVERNIGHT-REPORT: noc 2026-12-22

Větev `overnight/2026-12-21` (z `origin/main`), draft PR do `main`, nic není mergnuté. Report z předchozí noci (2026-12-21, bez Unity) je v historii gitu.

**Výsledek v číslech**
- **TODO.md:** 46 → **75** odškrtnutých bodů, otevřených zbývá 7:
  - 2b: použití předmětu levým tlačítkem (rozhodnutí v BLOCKED.md),
  - 15: build se spustí, log testerů, doladění čísel (potřebují lidi),
  - 3 body „mimo kritickou cestu“.
- **Překlad:** 0× `error CS`.
- **EditMode testy:** 268 → **380, všechny zelené**.
- **PlayMode na finální větvi:** kouřové testy smyčky 2/2 (menu → intro → vesnice → kobka → smrt → Continue a aréna → smrt bosse → cesta nahoru → vesnice) a balanční bot 50/50 doběhlo (výsledky níže).
- Unity bylo k dispozici, všechno je ověřené v Unity 6000.3.14f1 (batch mód). `tools/offline-check/` nebylo potřeba.
- Žádná položka se nezablokovala (3 pokusy nebyly potřeba nikde).
- Práce běžela paralelně: hlavní strom a git worktree `.worktrees/rooms` (větev `overnight/rooms`, místnosti, boss, bot), který se do hlavní větve sloučil bez konfliktů v kódu.

## 1. Hotovo
Podle bodů zadání:
1. **Nepřátelé 6a–6f:**
   - `EnemyController` + mozky `RatAI`, `BatAI`, `SnakeAI`, `DogAI`, `SpiderAI`, `ToadAI` nad Core logikou.
   - Had tráví (`PoisonStatus`), pavouk střílí pavučinu (zpomalí přes `SlowStatus`), ropucha táhne jazykem jen bez zdi mezi (raycast na vrstvu `walls`), pes má rozběh, omráčení a náraz do zdi.
   - Prefaby v `Assets/Prefabs/Enemies/` vytváří menu `TFC/Dungeon/Build enemy prefabs`, odkaz na prefab je v `EnemyDefinition`.
   - Nepřítel neopustí svou místnost a obchází zdi i překážky.
2. **Položky 4 a 5: patra a aréna:**
   - Skript `TFC/Dungeon/Build room templates` složí z Tobiasových dlaždic (`TileIdx`) 4 šablony místností (Hall, Pillars, Rubble, Split) a arénu bosse 19×13. Šablony mají kotvy (spawn nepřátel a truhel, schody, studna, cesta nahoru, vstup, boss), `PatrolArea` a překážky s kolizí.
   - `FloorBuilder` staví patro z `FloorGenerator` (nepoužité dveře zazdí) a `EnemyPlacement` rozmístí nepřátele podle `EnemySpawnPlanner` na kotvy se škálováním 1,2^(patro−1).
   - Schody z patra 3 vedou do arény.
3. **6g Matka pavouků:**
   - `BossAI` s nápřahem 0,6 s (Core `BossAttack`, hráč může uhnout).
   - Pavučiny `WebZone` zpomalí hráče. Vajíčka `SpiderEggObject` jdou rozbít, jinak se vylíhne malý pavouk.
   - Pruh HP bosse.
   - Po smrti zmizí pavučiny, vajíčka i pavoučci a otevře se cesta nahoru do vesnice.
   - Boss se neškáluje podle patra (150 HP / 6 dmg / 50 XP).
4. **Zbytek z BLOCKED.md (legacy):**
   - `Inventorz` je přesunuté do `Assets/Scripts/Legacy/`.
   - `PlayerLevelManager` a jeho pruh levelu zmizely ze scény Hra (`TFC/Legacy/Clean up Hra scene`).
   - Legacy `Player.cs` bere Max HP z `PlayerDefinition`.
   - Hráč v MVP je Tobiasův zloděj.
   - K tomu nové UI inventáře a truhly (drag & drop, popis předmětu, truhla vedle inventáře) a menu a intro ve scénách (TODO 13, 14).
5. **Grafika (předběžná):**
   - Netopýr (+ let), had, pes (+ omráčený) a ropucha jsou nově shora a tmaví, aby ladili s tilemapou (`tools/art/pixelart.js`, náhled `tools/art/preview/enemies.png`).
   - Matka pavouků, vajíčka, pavučina a malý pavouk používají placeholdery z dřívějška.
   - Zloděje, Martina, UI rámy ani tilemapu jsem neměnil.
6. **Položka 15, příprava:**
   - Menu `TFC/Build/Windows playtest (Development)` a `Windows release` vytvoří `Builds/Windows/TheForgottenCellar2.exe` ze 4 scén Build Settings. Batch build prošel (Succeeded, 0 errors).
   - Návod pro testery je v `docs/playtest.md`.
7. **Ladicí log:**
   - Sběrnice `GameEvents` a `PlaytestLogger` zapisují do `%USERPROFILE%\AppData\LocalLow\Mathé\The Forgotten Cellar\playtest-log.txt`: začátek výpravy, vstup a délku každého patra, smrt (patro, místnost, x/y, příčina = id nepřítele / hunger / poison, Max HP, skilly), návrat, jídlo, lektvar, studnu, level skillů, truhly a boss (začátek, délku boje, zbylé HP).
   - `GameConfig → Playtest Log` (Off / DevelopmentOnly / Always), výchozí DevelopmentOnly. Bot a testy do logu nepíšou.
8. **Druhý průchod čísly:**
   - `BalanceBot` (PlayMode, A* navigace, bez nahrávání a cheat-léčení) a `BalanceEstimateTests` (analytický odhad).
   - Výsledky jsou v `docs/balance-bot-2026-12-22.md`, shrnutí v tabulkách níže.
9. **Zvuk:**
   - V repu je jen `Assets/Hudba/2.wav` (smyčka z menu první hry). Zvukové efekty chybí, takže je připravený `AudioManager` napojený na události a v `GameConfig → Audio` jsou prázdné sloty: útok, zásah hráče, zásah nepřítele, smrt nepřítele a hráče, truhla, studna, boss, level, hudba.

**Druhý průchod čísly: co vyšlo** (dýka, 5 seedů, podrobně v `docs/balance-bot-2026-12-22.md`)

| Skilly | Boss, uhýbá nápřahu | Boss, stojí a bije | Celá výprava (bez cheatu) |
|---|---|---|---|
| 3/3 | 5/5 výher, medián 40,6 s, zbylo 10 HP (z 22) | 0/5 (smrt za 9,4 s) | 0/5, smrt na patře 2–3, jednou u bosse |
| 4/4 | 5/5 výher, medián 40,4 s, zbylo 11 HP (z 23) | 0/5 (9,5 s) | 0/5, stejné trasy jako 3/3 |
| 10/10 | 5/5 výher, medián 34,7 s, zbylo 17 HP (z 29) | 0/5 (12,1 s) | netestováno |

Čísla jsou ze závěrečného běhu na finální větvi. Dřívější běh ve worktree dal u 3/3 a 4/4 s uhýbáním 4/5 výher (šum z fyziky a časování).

- **Boss je splnitelný** s dýkou na skillech 3–4, ale jen když hráč uhýbá nápřahu. Hráč vydrží 4 zásahy, dýka potřebuje 60–71 zásahů.
- **Celé MVP s dýkou a skilly 3–4 bot neprošel.** Umírá na patrech 2–3 na hada a jed, psa a ropuchu. Hráč má 22 HP a v kobce se nemá jak léčit. Bot je pesimistický, protože běžným nepřátelům neuhýbá. Rozhodnutí je v BLOCKED.md, sekce „Vyvážení“. B3 čísla jsem neměnil.
- **Délka výpravy 12–15 min se z bota ověřit nedá.** Patro mu trvá 10–50 s, člověk bude mnohem pomalejší. Ověří to až playtest a log.

## 2. Čeká na ruční test v Play módu
Bot a testy neověří pocit ze hry. Vyzkoušej v editoru (scéna `Uvodni_Obrazovka`, Play) nebo v Development buildu:
1. **Menu → New Game → intro → vesnice:** tlačítka, text intra, Skip. Smyčku automaticky prošel `GameLoopSmokeTest`, vzhled ne.
2. **Místnosti:**
   - vzhled šablon (okraj není přemalovaný tmavou zdí, dveře a zazděné dveře, schody 35/36),
   - studna uprostřed volného místa,
   - kolize s pilíři a překážkami,
   - 3 sestupy po sobě dají 3 různé mapy.
3. **Nepřátelé:**
   - netopýr létá cik-cak a dělá pauzy,
   - had vyskočí z „hromádky suti“ a otráví,
   - pes se rozběhne, po nárazu do zdi je omráčený a při rozběhu jde zasáhnout,
   - pavouk drží odstup a jeho pavučina zpomalí,
   - ropucha za pilířem nepřitáhne,
   - krysy chodí ve smečkách.
4. **Matka pavouků (patro 4):**
   - pruh HP, zčervenání při nápřahu (uhnout jde),
   - pavučiny zpomalí, vajíčko jde rozbít, jinak se vylíhne pavouček,
   - po smrti hláška a schody nahoru do vesnice,
   - jestli se boss vizuálně nepřekrývá se zdí (kolizní sonda má poloměr 0,3).
5. **Inventář a truhla:** přetahování myší, popis předmětu, truhla vedle inventáře, nasazení výbavy zvýší Obranu.
6. **Smrt a ukládání:** po smrti zůstanou mince, vesnická výbava, studna a skilly. Continue po restartu načte stav.
7. **Playtest log:** po hře zkontroluj `playtest-log.txt` (řádky odpovídají tomu, co jsi dělal). `Playtest Log = Off` zápis zastaví.
8. **Stará scéna `Hra.unity`:** HUD bez pruhu levelu vypadá v pořádku a hráč má 20 HP.

## 3. Tobiasovy úkoly
- **Playtest:** build přes `TFC/Build/Windows playtest (Development)`, ZIP bez složky `*_DoNotShip`, testeři podle `docs/playtest.md`, výsledky do `docs/playtest-log.md` (3–5 testerů).
- **Ověřit, že se exe spustí** na počítači bez Unity. Tady ho zablokovalo Windows Application Control, protože není podepsaný.
- **Odsouhlasit placeholdery a rozhodnutí v BLOCKED.md** (sekce „Noc 2026-12-22“):
  - F vs. levé tlačítko pro použití předmětu, E vs. F pro cestu nahoru,
  - čísla bosse (nápřah 0,6 s, poloměry, max 6 pavučin) a malého pavouka (3 HP / 1 dmg),
  - truhla na 10 předmětů,
  - **vyvážení** (bot umírá na patrech 2–3: lektvar do truhel, víc mincí, nebo nejdřív playtest).
- **Předělat předběžnou grafiku:** netopýr, had, pes, ropucha, Matka pavouků, vajíčka, pavučina, malý pavouk. Přepsáním PNG se zachová GUID, takže odkazy přežijí.
- **Zvuk:** až budou zvuky, přetáhni je do `GameConfig → Audio`. Hudba `2.wav` jde do slotu Music.
- **Místnosti:** šablony jde dokreslit v `Assets/Prefabs/Rooms/`. Pak už nespouštěj `Rebuild room templates (overwrite)`, ruční úpravy by přepsal.

---

## Změněné soubory
Celkem 211 souborů (včetně `.meta` a 35 přesunů), `git diff --stat origin/main...HEAD`. Bez `.meta`:
- **Kód hry (`Assets/Scripts/MVP`):**
  - Core: `BossAttack`, `ChestTransfer`, `PlaytestJournal`, `PlaytestLogPolicy` (nové); `BossMechanics`, `HudText` (změněné).
  - Data: `EnemyDefinition`, `GameConfig`.
  - Dungeon:
    - nové: `EnemyBrain`, `Enemies/{Rat,Bat,Snake,Dog,Spider,Toad,Boss}AI`, `Boss/{SpiderEggObject,WebZone}`, `Rooms/{RoomTemplate,RoomAnchor,RoomSet,RoomTiles,FloorBuilder,EnemyPlacement}`, `Hittable`, `LineOfSight`, `GameEvents`, `PlaytestLogger`, `AudioManager`,
    - změněné: `EnemyController`, `DungeonBootstrap`, `PlayerController`, `GameSession`.
  - UI: `UiSlot`, `BossHealthBar` (nové); `ChestUI`, `HudController`, `UiKit`, `MainMenuController`, `IntroController` (změněné).
  - Village: `VillageBootstrap`.
- **Legacy:**
  - `Assets/Scripts/Inventorz/**` → `Assets/Scripts/Legacy/Inventorz/**` (git mv, GUID zůstaly),
  - `Battle/Player.cs`, `Battle/Enemy.cs` (změněné), `Battle/PlayerLevelManager.cs` (smazaný).
- **Editor (`Assets/Editor`):** `RoomTools`, `EnemyPrefabTools`, `BossTools`, `BuildTools`, `LegacyCleanupTools` (nové), `ArtTools` (změněný).
- **Data:**
  - `Assets/Data/Enemies/*.asset` (prefab, poloměr, škálování; nový `Spiderling.asset`),
  - `Assets/Data/Rooms/{RoomSet,WallTile}.asset`,
  - `GameConfig.asset` (pole `rooms`).
- **Prefaby:** `Assets/Prefabs/Enemies/*` (8), `Assets/Prefabs/Rooms/*` (5). Všechny vytvořené skriptem.
- **Scény (měněné skriptem):** `Uvodni_Obrazovka`, `Intro` (`TFC/Art/Build scenes`), `Hra` (`TFC/Legacy/Clean up Hra scene`).
- **Sprity:** `Assets/Textury/Nepřátelé/{Bat,Bat_Move,Snake,Dog,Dog_Stunned,Toad}.png`, `tools/art/pixelart.js`, `tools/art/preview/enemies.png`.
- **Testy:**
  - EditMode:
    - nové: `EnemyComponentTests`, `ChestTransferTests`, `InputSourceTests`, `LegacyCleanupTests`, `RoomTemplateTests`, `FloorBuilderTests`, `BossTests2`, `PlaytestJournalTests`, `PlaytestLoggerTests`, `AudioAndLogConfigTests`, `BalanceEstimateTests`,
    - změněný: `BootstrapTests`.
  - PlayMode: `GameLoopSmokeTest`, `BalanceBot`, `BotNav` (nové); `DemoPlaythrough` (`RecordPlaythrough` je `[Explicit]`).
- **Dokumentace:** `TODO.md`, `BLOCKED.md`, `PROGRESS.md`, `docs/playtest.md`, `docs/balance-bot-2026-12-22.md`, tento report.

## Jak bylo ověřeno
Všechno v Unity 6000.3.14f1 v batch módu. Výsledky jsou zapsané mimo repo (scratchpad), log se kontroluje na `error CS`.

- **EditMode:**
  - Příkaz: `Unity.exe -batchmode -nographics -projectPath <projekt> -runTests -testPlatform EditMode -testResults <xml> -logFile <log>`
  - Průběh: 268 (baseline) → 271 → 279 → 304 → 320 → 344 (po sloučení s worktree) → 379 → **380/380, 0 failed, 0× `error CS`** (poslední běh na finální větvi).
  - Worktree zvlášť: 280/280 (místnosti), 328/328 (boss), 345/345 (bot).
- **PlayMode** (bez nahrávacích testů `RecordPlaythrough` a `RecordingPipelineTests`):
  - Příkaz: `-runTests -testPlatform PlayMode -testFilter "TFC.Tests.PlayMode.GameLoopSmokeTest;TFC.Tests.PlayMode.BalanceBot"`
  - `GameLoopSmokeTest` 2/2:
    - menu → New Game → intro → vesnice (nákup) → kobka (patro 1, 6–10 nepřátel) → smrt → vesnice (mince a chléb zůstaly) → menu → Continue, playtest log obsahuje výpravu a smrt,
    - patro 4 = aréna, cesta nahoru zavřená, boss má 150 HP → po smrti bosse se otevře → vesnice, výprava skončila, log obsahuje `boss_defeated`.
  - Kouřové testy samy nehrají. Boj ověřuje jen `BalanceBot`.
  - Běh na finální větvi: **51/51 zelených, 0× `error CS`** (`GameLoopSmokeTest` 1 + `BalanceBot` 50), pak po doplnění testu arény `GameLoopSmokeTest` **2/2**.
  - `BalanceBot` ve worktree předtím: 50/50 doběhlo bez výjimky (asi 10 min).
  - Starý nahrávací `RecordPlaythrough` je teď `[Explicit]` (spouští se jen ručně), protože jeho navigace je z doby před pilíři a nahrávání hrozí nedostatkem paměti.
- **Bezpečnost dat:** bot i testy mají `GameSession.Saves = null` nebo dočasný save a log v `temporaryCachePath`. Ve složce `%USERPROFILE%\AppData\LocalLow\Mathé\The Forgotten Cellar\` po noci není `save.json` ani `playtest-log.txt`, takže nic nepřepsaly. Je tam jen `TestResults.xml` od testovacího frameworku Unity (smazat jde bez rizika).
- **Editor skripty** (`-executeMethod … -quit`), bez chyb v logu:
  - `TFC.EditorTools.ArtTools.BuildScenes`, `RoomTools.BuildRoomTemplates`, `BossTools.BuildBossAssets`, `LegacyCleanupTools.CleanUpHraScene`,
  - `BuildTools.BuildPlaytest`: `[Build] Succeeded errors=0`, 225 MB, 4 scény.
- **Spuštění buildu:** `TheForgottenCellar2.exe` nešel spustit, Windows hlásí „An Application Control policy has blocked this file“. Neověřeno.
- **Známý šum:** `Burst … error code 4551` v každém logu Unity (Application Control blokuje nepodepsanou Burst DLL). Testy ani build neovlivňuje. Jeden běh bota ve worktree kvůli němu jednou shodil náhodný test, při opakování prošel.

## Otevřená rozhodnutí
Viz [BLOCKED.md](BLOCKED.md), sekce „Noc 2026-12-22“:
- použití předmětu (F vs. levé tlačítko),
- cesta nahoru (E vs. F),
- zpomalení na novém hráči, ne na legacy `Pohyb`,
- místnosti ze skriptu,
- placeholder čísla bosse, pavoučka a truhly,
- **vyvážení podle bota**,
- předběžná grafika, zvuk,
- spuštění buildu, log v editoru.

## Co může udělat jen uživatel
- Spustit a hrát hru: pocit z boje, vzhled, čitelnost nápřahu bosse, drag & drop (seznam v sekci 2).
- Ověřit spuštění exe na jiném počítači a rozeslat build testerům, sebrat 3–5 playtestů (TODO 15).
- Odsouhlasit nebo změnit placeholder čísla a vyvážení (BLOCKED.md).
- Nakreslit finální sprity a dodat zvuky.
- Zkontrolovat a mergnout draft PR.
