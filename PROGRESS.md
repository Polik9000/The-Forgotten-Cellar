# PROGRESS

Metrika = počet položek TODO s ověřitelnými body splněnými a zelenými testy.
Ověření: `Unity.exe -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults <mimo repo> -logFile <soubor>`;
pass = 0× `error CS` v logu, `failed="0"` a `total` odpovídá očekávanému počtu.

| Iterace | Položka | Metrika | Testů (zelených / celkem) | Poznámka |
|---|---|---|---|---|
| 0 (baseline) | – | 0 | 0 / 0 | projekt se kompiluje, 0× `error CS`, „No tests were executed“, běh ~6,5 min (první import) |
| 1 | 0 Příprava projektu | 1 | 4 / 4 | smoke test + 3 testy Build Settings (4 scény v pořadí, bez `Hra.unity`) |
| 2 | 1 Data nepřátel | 2 | 21 / 21 | 7 assetů vs. B3, škálování (krysa p.3 = 7,2 HP / 2,88 dmg), prefaby krysa+pavouk mají asset, v Battle není `name.Contains`. Ruční test staré scény čeká. |
| 3 | 2a Data předmětů a model inventáře | 3 | 57 / 57 | Inventory (12+4+4), LootTable (10 000 pokusů), 7 assetů předmětů vs. B3, chest loot asset. Vše automaticky ověřeno. |
| 4 | 4 Generátor pater (jen Core) | 4 | 63 / 63 | 1000 seedů: 6–8 místností, souvislost, schody na max BFS, symetrické dveře, determinismus. Prefaby místností a Unity vrstva čekají na Tobiase. |
| 5 | 5 The Cellar: patra a boss (Core + data) | 5 | 75 / 75 | 4 FloorConfig assety, EnemySpawnPlanner (pool, 6–10 nepřátel, smečky, nikdo ve startu, 1000 seedů), RunState. Unity spawner čeká na prefaby místností. |
| 6 | 6a Krysa | 6 | 79 / 79 | smečky 2–4 (1000 seedů), krysa rychlejší než hráč (6 vs. 5, `PlayerDefinition`). |
| 7 | 6b Netopýr (Core) | 7 | 85 / 85 | `BatFlight` časovač: let 2–3 s, pauza ≥ 0,5 s (50 seedů × 60 s), cik-cak. Unity run skončil s exit 139 (segfault při vypnutí), ale XML ukazuje 85/85, 0× error CS. |
| 8 | 6c Had (Core) | 8 | 93 / 93 | `PoisonStatus` (5 HP v 5 tikách, obnova bez sčítání), `AmbushState`, `StatusEffects.asset`. |
| 9 | 6d Pes (Core) | 9 | 104 / 104 | `ChargerStateMachine`: přechody a délky fází z `Dog.asset` (telegraf ≥ 0,5 s, stun ≥ 1 s), zásah jednou za rozběh, náraz do zdi. |
| 10 | 6e Pavouk (Core) | 10 | 111 / 111 | `SlowStatus` (konec přesně po 2 s, nesčítá se), `KiteBehavior`, Dmg 3. |
| 11 | 6f Ropucha (Core) | 11 | 119 / 119 | `TongueAttack.CanPull` false za zdí a mimo dosah, nápřah se ruší při úhybu. |
| 12 | 8 Hlad (Core + data) | 12 | 132 / 132 | `HungerMeter` (300 s na patře 1, ×1,44 na patře 3, −5 HP za 10 s na nule), jídlo +40/+15/+15, otrava masa 20 % ± 1 % z 10 000, drop masa v assetech. HUD a napojení čekají. |
| 13 | 12 Skilly (Core + data) | 13 | 142 / 142 | křivka +10 %/level, strop 10, level 5 = +12 % dmg a +4 HP, krysa na patře 3 = 2,88 XP. UI panel čeká. |
| 14 | 7 Vesnice (Core + data) | 14 | 159 / 159 | nákup odečte přesnou cenu, bez mincí odmítnuto beze změny, prodej 5/20 podle rarity, vesnická výbava a dýka se odmítnou, studna. Scéna a UI čekají. |
| 15 | 10 Pravidla smrti (Core) | 15 | 171 / 171 | `RunFlow.ApplyDeath`: test pro každý řádek tabulky A3 (mince, vesnická výbava, studna, levely zůstanou; dungeon výbava, jídlo a spotřební z kobky zmizí). |
| 16 | 9 Návrat nahoru (Core) | 16 | 171 / 171 | `ReturnToVillage`: inventář zůstane, výprava se vynuluje, hlad se doplní, nový sestup od patra 1 s jiným seedem. |
| 17 | 11 Studna v kobce (Core) | 17 | 180 / 180 | studna jen na nakonfigurovaných patrech (4 patra × 1000 seedů, výchozí patro 2), druhý předmět za výpravu odmítnut, poslat → zemřít → vyzvednout. |
| 18 | 13 Ukládání (Core + Game) | 18 | 196 / 196 | JSON round-trip beze změny, poškozený/chybějící soubor → nový stav bez výjimky, uložení během výpravy = smrt při načtení, koupě chleba → save → load. Menu a volání ukládání čekají. |
| 19 | 3 Zloděj Kryštof (Core) | 19 | 203 / 203 | `PlayerStats`: 20 HP z assetu, Obrana přesně dle assetů výbavy, dmg z gear slotu zbraň × skill, dýka zabije krysu na 3 zásahy. Scény a `Player.cs` čekají. |
| 20 | 6g Matka pavouků (Core) | 20 | 213 / 213 | vajíčko se vylíhne přesně po N s, rozbité nevylíhne nic, boss klade vejce a pavučiny podle intervalů, strop vajec. Aréna a AI čekají. |
| 21 | Vertikální řez (Unity vrstva) | 20 | 218 / 218 | Přidáno 5 EditMode testů (GameConfig bez prázdných referencí, bootstrap ve scénách Village a Dungeon, sprity všech nepřátel a předmětů, pixel-art import). Metrika TODO položek se nemění: nic z toho není ručně ověřeno. PlayMode `DemoPlaythrough` projel smyčku a nahrál 112 s MP4. |

## Noc 2026-12-21 (`claude/overnight-unity-wiring`, bez Unity)
Metrika = odškrtnuté body TODO u položek 13, 10, 8, 12, 14. Ověření: `bash tools/offline-check/run.sh` (type-check proti stubům Unity + EditMode testy bez Unity), ne příkaz z CLAUDE.md, protože kontejner Unity nemá.

| Iterace | Položka | Body (před → po) | Offline: chyby překladu / Core testy | Poznámka |
|---|---|---|---|---|
| 0 (baseline) | – | – | 0 / 39 z 39 | nová offline kontrola, negativní test (vložená chyba) ji shodí |
| 1 | 13 Ukládání | 2/4 → 3/4 | 0 / 51 z 51 | `AutoSave`, `MenuFlow`, `MainMenuController`; menu do scény přidá TFC/Art/Build scenes; `SessionSaveTests` jen v Unity |
| 2 | 10 Smrt | 1/2 → 2/2 | 0 / 56 z 56 | `PlayerDeath`, `Player.cs` bez `Time.timeScale = 0` a DeadPanel; `DeathFlowTests` jen v Unity |
| 3 | 8 Hlad | 3/5 → 5/5 | 0 / 65 z 65 | HUD číslo, `FoodRules.TryEat`, drop masa přes `FoodRules.Roll` |
| 4 | 12 Skilly | 4/5 → 5/5 | 0 / 69 z 69 | panel skillů v HUD, hláška o levelu |
| 5 | 14 Intro | 0/3 → 2/3 | 0 / 73 z 73 | `IntroSequence`, `IntroController`; scénu doplní TFC/Art/Build scenes |
| 6 | čísla do `GameConfig` | – | 0 / 73 z 73 | časy přechodů z kódu do SO |

## Noc 2026-12-22 (`overnight/2026-12-21`, s Unity 6000.3.14f1)
Metrika = odškrtnuté body v TODO.md (`- [x]`), 0× `error CS`, všechny EditMode testy zelené. Ověření: `Unity.exe -batchmode -nographics -projectPath <projekt> -runTests -testPlatform EditMode -testResults <mimo repo> -logFile <soubor>`. Místnosti a boss vznikaly paralelně v git worktree (`overnight/rooms`), pak se sloučily.

| Iterace | Položka | Odškrtnuto v TODO | EditMode (zelených / celkem) | Poznámka |
|---|---|---|---|---|
| 0 (baseline) | – | 46 | 268 / 268 | větev z `origin/main` (PR #2–#4) |
| 1 | 13 menu, 14 intro (TFC/Art/Build scenes) | 48 | 271 / 271 | `MainMenuController` a `IntroController` ve scénách |
| 2 | 6a–6f nepřátelé (komponenty, prefaby) | 56 | 279 / 279 | `EnemyBrain` + 6 mozků, `Hittables`, `LineOfSight` (vrstva `walls`) |
| 3 | grafika nepřátel (předběžná) | 56 | – | netopýr, had, pes, ropucha shora (`tools/art/pixelart.js`) |
| 4 | 2b UI inventáře a truhly, 3 zbytek | 62 | 304 / 304 | drag & drop, truhla vedle inventáře, popis předmětu |
| 5 | legacy úklid (2b, 3) | 64 | 320 / 320 | `Inventorz` → `Legacy/`, `PlayerLevelManager` pryč ze scény Hra |
| 6 | 4 + 5 místnosti a patra (worktree) | – | 280 / 280 (worktree) | 4 šablony + aréna ze skriptu, `FloorBuilder`, spawner na kotvy |
| 7 | 6g Matka pavouků (worktree) | – | 328 / 328 (worktree) | `BossAI`, `BossAttack` (Core), pavučiny, vajíčka, pavoučci |
| 8 | sloučení worktree + TODO 4, 5, 6g, 7, 9 | 75 | 344 / 344 | bez konfliktů v kódu (jen `Assets/Prefabs.meta`) |
| 9 | 15 příprava: Windows build + docs/playtest.md | 75 | 344 / 344 | batch build Succeeded, 0 errors; spuštění exe zablokoval Windows Application Control |
| 10 | bod 7 ladicí log + bod 9 AudioManager | 75 | 379 / 379 | `GameEvents`, `PlaytestJournal` (Core), `PlaytestLogger`, prázdné zvukové sloty; PlayMode `GameLoopSmokeTest` 1/1 |
| 11 | bod 8 balanční bot (worktree) | 75 | 345 / 345 (worktree) | `BalanceBot` 50/50 doběhlo; boss s uhýbáním 4/5, výprava 0/10 |
| 12 | sloučení + závěrečné ověření | 75 | **380 / 380** | PlayMode na finální větvi 51/51; boss s uhýbáním 5/5, výprava 0/10 (smrt na patrech 2–3) |
| 13 | kouřový test arény (smrt bosse → cesta nahoru → vesnice) | 75 | 380 / 380 | PlayMode `GameLoopSmokeTest` 2/2; `RecordPlaythrough` je `[Explicit]` |

Metrika se v iteracích 9–13 nezvýšila, protože zbylé body TODO potřebují lidi (playtest, spuštění buildu, rozhodnutí F vs. LMB). Body 6–9 ze zadání noci jsou hotové, proto běh končí.
## Rozšíření za MVP, 22. 12. 2026 odpoledne (`overnight/2026-12-22-expansion`)
Metrika = odškrtnuté body v TODO.md, 0× `error CS`, všechny EditMode testy a kouřové PlayMode testy zelené. Základ je `feature/cestina-nastaveni-sloupy` (PR #6). Rozšíření přidalo do TODO 29 bodů (položky 16–21).

| Iterace | Položka | Odškrtnuto v TODO | EditMode | PlayMode (smyčka, menu, nepřátelé) | Poznámka |
|---|---|---|---|---|---|
| 0 (baseline) | – | 81 | 448 / 448 | – | |
| 1 | 16–19: rytíř, krypty, skilly, vyvážení | – | 514 / 514 | 32 / 32 | dva dílčí běhy s 2 a 1 pádem, opraveno |
| 2 | 20: runy a runotepec | – | 535 / 535 | 35 / 35 | jeden dílčí běh s 1 pádem (text popisu), opraveno |
| 3 | vlastní revize kódu | – | 536 / 536 | nepřátelé 22 / 22, menu 11 / 11 | dvojí smrt, přetékající seznam obchodu, čísla chybějící v assetech |
| 4 | 17–21 odškrtnuty, dokumenty | 107 | – | – | každé kritérium „Hotovo když“ má test, ruční testy jsou vypsané |
| 5 | 16: vyvážení sklepa, data vrácena | 110 | 536 / 536 | 37 / 37 | 17 úprav změřeno, žádná nesplnila obě podmínky; závěrečné ověření |
