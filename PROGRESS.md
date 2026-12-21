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
