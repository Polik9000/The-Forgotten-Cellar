# TODO: MVP The Forgotten Cellar

Zdroj pravdy je [`docs/koncept-a-mvp.md`](docs/koncept-a-mvp.md), část B (tabulka B2, čísla B3). Časový limit MVP je 6 týdnů.

**Jak číst tento soubor**
- Položky jsou seřazené podle závislostí. Další položku začni, až když má hotové všechny své závislosti.
- Tag `[B2: …]` říká, ke kterému řádku tabulky B2 položka patří.
- **Hotovo když** platí jen tehdy, když jsou splněná všechna kritéria a všechny EditMode testy jsou v Unity Test Runneru zelené. Hotovou položku odškrtni (`[x]`).
- Logika (výpočty, stavové automaty, generátor, ukládání) se píše jako čisté C# v `TFC.Core` a má EditMode testy. Hratelnost se ověřuje ručním scénářem v Play módu.
- Grafika je v MVP placeholder (barevné tvary nebo přebarvené sprity). Finální grafika je mimo kritickou cestu.
- Odkaz na položku „2“ znamená 2a i 2b. Položka „3“ potřebuje obě.
- Čísla z B3 jsou výchozí. Patří do ScriptableObject assetů, ne natvrdo do kódu.

## Rozhodnutí (nad rámec docs)

| Otázka | Rozhodnutí |
|---|---|
| Grafika chybějících nepřátel, vesnice a místností | placeholdery |
| Ověřování | EditMode testy z příkazové řádky (viz CLAUDE.md) + ruční scénář. Práce běží lokálně, kde je Unity. |
| Studna v kobce | náhodná místnost, ale ne na každém patře. Konfiguruje se v `FloorConfig`, výchozí je patro 2. Rozhodne se playtestem (každé 2. patro / jen po bossovi / 2 za vrstvu). |
| `Hra.unity` | zůstane jako reference, vyřadí se z Build Settings. `Assets/_Recovery/` se smaže. |
| Pravé tlačítko (úskok) | schopnost třídy od začátku podle A4 (plná hra, 23. 12. 2026) |
| Druhá třída (rozšíření) | Rytíř. Mág potřebuje manu a kouzla, lukostřelec střelbu. |
| Cesta z arény sklepa (rozšíření) | jen dolů; domů ze startovní místnosti každého patra, výprava začíná vždy na patře 1 (A2) |
| Runy (rozšíření) | Oheň, Jed, Led a Krev do zbraně, Kámen a Vítr do brnění; padají až v kryptách |
| Prodej vesnické výbavy | nejde, obchodník ho odmítne |
| Prodej jídla z kobky | 1 mince (23. 12. 2026) |
| XP pro Obranu | za zásahy, které hráč dostane |
| Odchod ze hry během výpravy | od 24. 12. 2026 se uloží rozehrané patro (pozice, nepřátelé, truhly, věci na zemi, padlý boss) a Pokračovat vede přesně tam. Dřív se odchod počítal jako smrt |

## Rozpory současného kódu s B3

- `Assets/Scripts/Battle/Enemy.cs`: staty se nastavují podle jména objektu. Pavouk má Dmg 4 (B3: 3). Chybí netopýr, had, pes, ropucha a Matka pavouků.
- `Assets/Scripts/Battle/Player.cs`: hráč má 10 HP (B3: 20). Smrt zastaví čas a ukáže DeadPanel.
- `Assets/Scripts/Inventorz/EquipManager.cs`: hotbar má 8 slotů (B3: 4). Gear sloty jsou čepice, kalhoty, bota L a bota R (B3: hlava, tělo, nohy).
- `Assets/Scripts/Inventorz/*`: poloha předmětu se ukládá do jména objektu (`dagger:equip1.1IN`) a skripty jména přepisují (`Zkouska2.cs`, `ItemToSlot.cs`).
- `Assets/Scripts/Battle/PlayerLevelManager.cs`: level postavy (+2 HP, +10 % dmg). MVP ho nahrazuje skilly.
- Ukládání neexistuje (PlayerPrefs drží jen hlasitost).

---

## 0. Příprava projektu `[B2: všechny řádky]`
Závisí na: nic

- [x] Složky `Assets/Scripts/MVP/{Core,Data,Dungeon,Village,UI}`.
- [x] `TFC.Core.asmdef` pro čistou logiku (bez `MonoBehaviour`) a `TFC.Game.asmdef` pro Unity vrstvu (odkazuje na Core).
- [x] `Assets/Tests/EditMode/TFC.Tests.EditMode.asmdef` (odkaz na `TFC.Core`, NUnit) a 1 smoke test.
- [x] Prázdné scény `Intro`, `Village`, `Dungeon` v `Assets/Scenes/`.
- [x] Build Settings: `Uvodni_Obrazovka`, `Intro`, `Village`, `Dungeon`. `Hra.unity` z buildu vyřadit.
- [x] Smazat `Assets/_Recovery/` (včetně `.meta`).

**Hotovo když:**
- projekt se v Unity 6000.3.14f1 zkompiluje bez chyb,
- Test Runner (EditMode) ukazuje 1 zelený smoke test,
- Build Settings obsahují přesně 4 scény v pořadí výše.

## 1. Data nepřátel (EnemyDefinition) `[B2: 6 nepřátel sklepa + Matka pavouků]`
Závisí na: 0

- [x] `EnemyDefinition` ScriptableObject: id, název, MaxHp, Dmg, XP, rychlost, AttackSpeed, dosah útoku, chaseRange, sprite, typ chování.
- [x] 7 assetů v `Assets/Data/Enemies/` s čísly z B3: krysa 5/2/2, netopýr 4/1/2, had 8/2/4, pes 12/4/5, pavouk 10/3/5, ropucha 15/3/6, Matka pavouků 150/6/50 (HP/dmg/XP).
- [x] Čistá funkce škálování: HP a Dmg × 1,2^(patro − 1).
- [x] `Enemy.cs` bere staty z `EnemyDefinition`, ne z `gameObject.name`. Prefaby `krysa` a `pavouk` dostanou svůj asset.

**Hotovo když:**
- `grep -rn "name.Contains" Assets/Scripts/Battle` nic nenajde,
- EditMode test porovná všech 7 assetů s tabulkou B3,
- test škálování: krysa na patře 3 má 7,2 HP a 2,88 dmg,
- ruční test: krysa i pavouk ve staré scéně fungují jako dřív (útok, smrt, XP).

Čeká na ruční test: krysa i pavouk ve staré scéně (Hra.unity) fungují jako dřív (útok, smrt, XP). Staty nyní z assetů; AI rychlost a chaseRange se přepisují z EnemyDefinition.

## 2a. Data předmětů a model inventáře `[B2: Zloděj; pravidla smrti]`
Závisí na: 0

- [x] `ItemDefinition` ScriptableObject: id, název, ikona, typ (zbraň, výbava, jídlo, spotřební), gear slot (hlava, tělo, nohy, žádný), rarita (běžná, vzácná), nákupní cena, původ (Village, Dungeon), výživa, efekt (léčení, dmg, obrana).
- [x] Assety pro existující předměty (dýka, lektvar léčení, stealth set) a chléb, suchar, syrové maso.
- [x] Čistý model `Inventory` v `TFC.Core`: 12 slotů batohu, 3 gear sloty (hlava, tělo, nohy), 4 sloty hotbaru; vybraný slot hotbaru = co hráč drží v ruce. Operace přidat, přesunout, vybavit, odebrat, vybrat hotbar slot.
- [x] `LootTable` pro truhly: 1–2 předměty, 10% šance na 1–5 mincí.

**Hotovo když:**
- v modelu inventáře nejsou `name.Contains`, `PartAfter` ani práce se jmény objektů,
- EditMode testy: přidání do plného batohu vrátí false; zbraň nejde do slotu hlava; výběr hotbaru přijme jen 1–4; `LootTable` dá na 10 000 pokusech vždy 1–2 předměty a mince v 10 % ± 1 %,
- test porovná assety předmětů s hodnotami z B3 (chléb +40, suchar +15, maso +15).

## 2b. UI inventáře, truhly a hotbaru `[B2: Zloděj]`
Závisí na: 2a

- [x] Nové UI inventáře, truhly a hotbaru nad modelem z 2a (drag & drop, popis předmětu, staty). Nahradí `ItemToSlot`, `Zkouska2`, `StayHere`, `ShowIf`, `DragManager`, `ItemPresun`, `EquipManager`, `ItemAbillity`, `StatsManager`, `ItemStats`, `InventoryStats`, `ChestNaming`. Staré skripty přesunout do `Assets/Scripts/Legacy/` nebo smazat. *(`UiSlot` drag & drop, `ChestTransfer`, `HudText.ItemTooltip`; celé `Inventorz` je v `Assets/Scripts/Legacy/Inventorz`; testy `ChestTransferTests`, `ItemTooltipTests`, `LegacyCleanupTests`; ruční test čeká)*
- [x] Truhly berou obsah z `LootTable`. *(`DungeonBootstrap`: `config.chestLoot.Create().Roll` při prvním otevření; `LootTableTests`)*
- [x] Hotbar na klávesách 1–4, použití levým tlačítkem. *(jako v Minecraftu: 1–4 nebo kolečko vezme věc do ruky, levé tlačítko nebo mezerník ji použije; `InputSourceTests`, `InventoryTests`; ruční test čeká)*

**Hotovo když:**
- v UI kódu nejsou `name.Contains`, `PartAfter` ani přejmenování objektů,
- ruční test: předmět jde přetáhnout mezi batohem, truhlou, gearem a hotbarem a po zavření a otevření inventáře zůstane na místě; klávesy 1–4 vyberou hotbar, 5–8 nedělají nic.

## 3. Zloděj Kryštof `[B2: 1 třída: Zloděj Kryštof]`
Závisí na: 1, 2

- [x] Hráč má 20 HP (hodnota v `PlayerDefinition` SO). *(nový hráč `PlayerController` bere Max HP z `PlayerStats(config.player.MaxHp, …)`; `PlayerStatsTests`; ruční test čeká)*
- [x] Útok levým tlačítkem zbraní v ruce (dýka). Využít existující `Player.DmgToEnemy` a kurzor z `CursorController.cs`. *(`PlayerController.Attack`: LMB nebo mezerník, poškození `PlayerStats.AttackDamage` = zbraň v ruce × Boj na blízko, auto-aim na nejbližší cíl místo kurzoru; ruční test čeká)*
- [x] Obrana a dmg se počítají z gearu (`ItemDefinition`), ne z jmen. *(`PlayerStats`; `PlayerStatsTests`)*
- [x] Sprite z `Assets/Textury/zlodej/`. *(`GameConfig.art.player/playerLeft` = `zlodej/SR.png`, `SL.png`; test `Player_UsesTobiasThiefSprites`)*
- [x] Odstranit `PlayerLevelManager` a jeho UI (nahradí ho skilly v položce 12). *(skript smazán, komponenta a pruh levelu odstraněny ze scény Hra nástrojem `TFC/Legacy/Clean up Hra scene`; legacy `Player.cs` bere Max HP z `PlayerDefinition`; `LegacyCleanupTests`)*
- [x] Pravé tlačítko nic nedělá (úskok do MVP nepatří). *(`InputSourceTests`: `Assets/Scripts/MVP` pravé tlačítko nečte)*

**Hotovo když:**
- ruční test: hráč začíná na 20/20 HP,
- dýka zabije krysu (5 HP) a XP z ní se nepřičte do levelu postavy,
- nasazení kusu výbavy zvýší Obranu přesně o hodnotu z jejího assetu (vidět v panelu statů).

Napojeno (vertikální řez + noc 2026-12-22): nový hráč `PlayerController` (20 HP z `PlayerDefinition`, útok LMB/mezerník zbraní v ruce, Obrana z výbavy, Tobiasův zloděj), legacy `Player.cs` bere Max HP z `PlayerDefinition`, `PlayerLevelManager` odstraněn. Čeká na ruční test: hráč začíná na 20/20 HP, dýka zabije krysu a XP z ní jde do skillu Melee, ne do levelu postavy, nasazení výbavy zvýší Obranu v panelu statů o hodnotu z assetu.

## 4. Generátor pater `[B2: generování pater z ručních místností]`
Závisí na: 0

- [x] `RoomTemplate` prefab: dveře N/E/S/W, spawn body nepřátel a truhel, `PatrolArea` (PolygonCollider2D), kotvy pro schody dolů, studnu a cestu nahoru. *(`RoomTemplate`, `RoomAnchor`, `RoomSet`; `RoomTemplateTests`)*
- [x] Aspoň 4 ručně kreslené místnosti z existující tilemapy (`Assets/Tilemaps/`) a 1 aréna pro bosse. *(Hall, Pillars, Colonnade, Split + BossArena 19×13 z Tobiasových dlaždic; podle zadání noci je negeneruje ruka, ale skript `TFC/Dungeon/Build room templates`, rozvržení jde v prefabech dokreslit)*
- [x] Čistý algoritmus v `TFC.Core`: graf 6–8 místností na mřížce, startovní místnost s cestou nahoru, schody dolů v nejvzdálenější místnosti (BFS), všechno určuje seed.
- [x] Unity vrstva postaví patro z grafu (instancuje místnosti, propojí dveře). *(`FloorBuilder`, nepoužité dveře se zazdí; `FloorBuilderTests`: průchodnost flood-fillem)*
- [x] `EnemyAI.patrolArea` se nastaví z místnosti, ve které nepřítel vznikl (dnes `GameObject.Find("PatrolArea" + …)`). *(nový `EnemyController` dostane `Interior` z `PatrolArea` své místnosti a z něj neodejde; legacy `EnemyAI` zůstává jen ve scéně Hra)*

**Hotovo když:**
- EditMode test na 1000 seedech: vždy 6–8 místností, graf je souvislý, schody jsou v místnosti s maximální BFS vzdáleností od startu, stejný seed dá stejný graf,
- ruční test: 3 sestupy po sobě dají 3 různé mapy a všechny dveře vedou do místnosti.

Čeká na ruční test: 3 sestupy po sobě dají 3 různé mapy a všechny dveře vedou do místnosti (až bude existovat Unity vrstva a ručně kreslené místnosti).
Napojeno (noc 2026-12-22): šablony místností, `FloorBuilder`, `EnemyPlacement`, kotvy. Čeká na ruční test: vzhled místností a okrajů, kolize s pilíři, 3 sestupy = 3 různé mapy.

## 5. The Cellar: 3 patra a boss místnost `[B2: The Cellar: 3 patra + místnost s bossem]`
Závisí na: 1, 4

- [x] `FloorConfig` SO pro patra 1, 2, 3 a boss patro: pool nepřátel, počet nepřátel 6–10, násobič hladu, šance nebo seznam pater pro studnu, počet truhel.
- [x] Pool podle B3: patro 1 krysa a netopýr, patro 2 + had a pes, patro 3 všichni, boss patro Matka pavouků.
- [x] `RunState`: aktuální patro, seed výpravy. Schody dolů zvýší patro, patro 4 načte boss arénu. *(napojeno: schody z patra 3 vedou do arény)*
- [x] Spawner rozmístí nepřátele na spawn body (mimo startovní místnost) se škálováním z položky 1. *(`EnemyPlacement` podle `EnemySpawnPlanner` na kotvy `EnemySpawn`, smečky kolem kotvy; HP/dmg přes `MaxHpOnFloor`/`DmgOnFloor`)*

**Hotovo když:**
- EditMode test: patro 1 spawne jen krysy a netopýry, patro 2 nic mimo krysa/netopýr/had/pes, patro 3 všech 6 typů, počet nepřátel na patře je vždy 6–10, ve startovní místnosti nikdo,
- ruční test: projdu patra 1 → 2 → 3 → boss aréna bez chyb v konzoli.

Čeká na ruční test: průchod 1 → 2 → 3 → boss aréna bez chyb v konzoli.
Napojeno (noc 2026-12-22): spawner na kotvy, aréna bosse po schodech z patra 3.

## 6. Nepřátelé
Každý nepřítel je samostatná položka `[B2: 6 nepřátel sklepa + Matka pavouků]`. Ověřuje se testy (`EnemyReachTests`, `EnemyCounterplayTests`) a ručně přímo v kobce. Sprity jsou placeholder. Pohyb staví na `EnemyController` a `RoomGrid` (cesta kolem překážek), legacy `EnemyAI.cs` zůstává jen ve scéně Hra.

### 6a. Krysa
Závisí na: 1, 5

- [x] Spawnuje ve smečkách po 2–4.
- [x] Je rychlá, ale o něco pomalejší než hráč (4 vs. 5; po prvním hraní rozhodl Tobias 23. 12. 2026, dřív byla rychlejší).

**Hotovo když:**
- EditMode test: spawner dá krysy vždy ve skupině 2–4,
- ruční test: od krys jde poodstoupit a smečka po hráči jde společně.

Čeká na ruční test: od krys jde poodstoupit a smečka po hráči jde společně (rychlost krysy 4 vs. hráč 5; smečky jsou v jedné místnosti, ale společné chování smečky závisí na AI v Unity scéně).

### 6b. Netopýr
Závisí na: 1, 5

- [x] Letí cik-cak (střídá směr), po 2–3 s letu se na ≥ 0,5 s zastaví. *(`BatAI` nad `BatFlight`, prefab `Assets/Prefabs/Enemies/bat.prefab`; ruční test čeká)*
- [x] Neopustí svou místnost. *(`EnemyController.Move` drží nepřítele uvnitř místnosti a mimo zdi; test `Enemy_CannotLeaveItsRoom`)*

**Hotovo když:**
- EditMode test: časovač střídá fázi letu (2–3 s) a pauzy (≥ 0,5 s),
- ruční test: netopýra jde spolehlivě trefit během pauzy a za letu jen obtížně.

Napojeno (noc 2026-12-22): komponenta `BatAI`, prefab z `TFC/Dungeon/Build enemy prefabs`, sprite shora v Tobiasově stylu (předběžný). Čeká na ruční test: netopýra jde trefit během pauzy a za letu jen obtížně.

### 6c. Had
Závisí na: 1, 5

- [x] Je schovaný v suti (sprite skrytý nebo jen náznak) a nedá se trefit. *(`SnakeAI`: schovaný ukazuje sprite suti, `CanBeHit` je false)*
- [x] Když se hráč přiblíží pod daný dosah, vyskočí a zaútočí: 2 dmg + jed (1 HP/s po 5 s, stejný efekt jako otrava z masa). *(`SnakeAI`: zásah = dmg z assetu + `GameSession.Poison.Apply()`)*

**Hotovo když:**
- EditMode test: jed ubere přesně 5 HP v 5 tikách, nový jed během běžícího jen obnoví délku,
- ruční test: hada není vidět, dokud nevyskočí, a po výskoku ho jde zabít.

Hotovo v Core a ověřeno testy: jed (`PoisonStatus`, `StatusEffectConfig`, 5 HP v 5 tikách, obnova bez sčítání), logika schování a výskoku (`AmbushState`). Napojeno (noc 2026-12-22): `SnakeAI`, prefab `snake.prefab`, sprite shora (předběžný). Čeká na ruční test: hada není vidět, dokud nevyskočí (jen hromádka suti), a po výskoku ho jde zabít; kousnutí otráví (ikona jedu v HUD).

### 6d. Sklepní pes
Závisí na: 1, 5

- [x] Stavový automat Idle → Telegraph (viditelné znamení ≥ 0,5 s) → Charge (rozběh rovně) → Stunned (≥ 1 s bezbranný) → Idle.
- [x] Zásah během rozběhu dá 4 dmg. *(`DogAI`: jeden zásah za rozběh přes `RegisterPlayerHit`, dmg z `Dog.asset`)*

**Hotovo když:**
- EditMode test: přechody automatu a délky fází sedí s assetem,
- ruční test: když uhnu chůzí stranou, rozběhu se vyhnu a ve fázi Stunned psa trefím bez protiútoku.

Napojeno (noc 2026-12-22): `DogAI` (telegraf vykřičníkem, rozběh `chargeSpeed` se zamknutým směrem, náraz do zdi ukončí rozběh), prefab `dog.prefab`. Čeká na ruční test: úhyb chůzí stranou a bezbranný pes ve fázi Stunned.

### 6e. Pavouk
Závisí na: 1, 5

- [x] Drží odstup od hráče a plive pavučinu (projektil). *(`SpiderAI` nad `KiteBehavior`, `WebProjectile`)*
- [x] Zásah pavučinou zpomalí hráče o 50 % na 2 s. Zpomalení se nesčítá, jen obnoví. *(`WebProjectile` → `GameSession.Slow.Apply()`; nový hráč `PlayerController` násobí rychlost `Slow.SpeedMultiplier`. Legacy `Pohyb.moveSpeed` se nemění, scéna Hra není v buildu.)*
- [x] Dmg 3 podle B3 (starý kód měl 4).

**Hotovo když:**
- EditMode test: zpomalení skončí přesně po 2 s a dvě pavučiny po sobě nedají víc než 50 %,
- ruční test: projektilu jde uhnout a pavouk se vzdaluje, když k němu jdu.

Hotovo v Core: `SlowStatus` (−50 % na 2 s, bez sčítání), `KiteBehavior` (odstup a pauza mezi střelami), čísla v assetech. Napojeno (vertikální řez + noc 2026-12-22): `SpiderAI`, prefab `spider.prefab` s Tobiasovým spritem. Čeká na ruční test: projektilu jde uhnout a pavouk se vzdaluje.

### 6f. Obří ropucha
Závisí na: 1, 5

- [x] Když je hráč v dosahu jazyka a mezi nimi není zeď (raycast na vrstvu `walls`), po krátkém nápřahu ho jazykem přitáhne k sobě. *(`ToadAI` + `LineOfSight.Blocked` = `Physics2D.Linecast` na vrstvu `walls`; testy `LineOfSight_*`)*

**Hotovo když:**
- EditMode test: podmínka přitažení vrátí false, když je mezi ropuchou a hráčem zeď nebo je hráč mimo dosah,
- ruční test: za překážkou mě ropucha nepřitáhne, v otevřeném prostoru ano.

Hotovo v Core: `TongueAttack.CanPull` (dosah + zeď) a nápřah/pauza jazyka, čísla v `Toad.asset`. Napojeno (noc 2026-12-22): `ToadAI`, prefab `toad.prefab`, sprite shora (předběžný). Čeká na ruční test: za překážkou mě ropucha nepřitáhne, v otevřeném prostoru ano.

### 6g. Matka pavouků
Závisí na: 1, 4, 5, 6e, 7, 12

- [x] Boss v aréně: 150 HP, 6 dmg, 50 XP. *(neškáluje se podle patra: `scalesWithFloor=false`; `BossTests2`)*
- [x] Zapřádá arénu pavučinami (zóny, které zpomalí jako pavučina z 6e). *(`WebZone` → `GameSession.Slow`, nejvýš 6 zón)*
- [x] Klade vajíčka, ze kterých se po N s vylíhnou malí pavouci. Vajíčko jde rozbít dřív. *(`SpiderEggObject` nad Core `SpiderEgg`, `Spiderling.asset` s placeholder čísly)*
- [x] Po smrti se otevře cesta nahoru. Návrat do vesnice se napojí v položce 9. *(`DungeonBootstrap.OnBossDefeated`; od rozšíření vede z téhle arény cesta dolů do krypt a domů se jde z patra 5, viz 18a)*

**Hotovo když:**
- EditMode test: vajíčko se vylíhne přesně po N s, rozbité vajíčko nevylíhne nic,
- ruční test: se skilly na levelu 3 a vesnickou výbavou jde boss porazit; na levelu 10 je boj výrazně kratší (oba časy zapsat do playtest logu).

Hotovo v Core: `SpiderEgg` (líhne přesně po N s, rozbité nic), `BossScheduler` (pavučiny a vejce v intervalech, strop vajec), čísla bosse v `MotherOfSpiders.asset`. Čeká na ruční test: boss jde porazit se skilly na levelu 3 a výbavou z vesnice, na levelu 10 je boj kratší (oba časy do playtest logu). Napojeno (noc 2026-12-22): `BossAI` (nápřah 0,6 s, hráč může uhnout), pavučiny, vajíčka, pruh HP, otevření cesty nahoru. Balanční bot (`BalanceBot`, 5 seedů): s dýkou a skilly 3 i 4 vyhraje 4–5/5 s uhýbáním (asi 40 s), na levelu 10 5/5 (asi 35 s), bez uhýbání 0/5; data v `docs/balance-bot-2026-12-22.md`.

## 7. Vesnice `[B2: vesnice jako jedna obrazovka: obchodník a studna]`
Závisí na: 2

- [x] Scéna `Village`: jedna obrazovka, obchodník Martin, studna, tlačítko Sestup do kobky. *(`VillageBootstrap` + `ShopUI`; sestup je místo u vstupu do sklepa s klávesou E, ne tlačítko v UI)*
- [x] Nákup: chléb 3, lektvar léčení 10, 3–4 kusy vesnické výbavy za 15–40 mincí.
- [x] Výkup výbavy z kobky: běžná 5, vzácná 20. Vesnickou výbavu obchodník nevykoupí.
- [x] Studna: vyzvednutí poslaného předmětu do inventáře.

**Hotovo když:**
- EditMode testy: nákup odečte přesně cenu; bez dost mincí se nákup odmítne a nic se nezmění; prodej dungeon předmětu dá 5 nebo 20 podle rarity; prodej vesnického předmětu se odmítne,
- ruční test celé smyčky: vesnice → kobka → návrat → prodej → nákup → kobka.

Hotovo v Core: `GameState`, `Shop` (nákup/prodej, odmítnutí bez mincí, vesnická výbava a jídlo se neodkoupí), `VillageWell.TryCollect`, `ShopConfig` s 4 kusy vesnické výbavy (placeholder názvy a ceny 15–40). Čeká na ruční test smyčky vesnice → kobka → návrat → prodej → nákup → kobka. Napojeno (vertikální řez): scéna `Village` (Martin s obchodem, studna, vstup do sklepa).

## 8. Hlad `[B2: hlad]`
Závisí na: 2, 5

- [x] Ukazatel 100 bodů. Na patře 1 ubude 1 bod za 3 s, na každém dalším patře o 20 % rychleji (násobič z `FloorConfig`).
- [x] Na nule hráč ztrácí 1 HP za 2 s.
- [x] Jídlo: chléb +40, suchar +15, syrové maso +15 s 20% šancí na otravu (1 HP/s po 5 s).
- [x] Syrové maso padá z nepřátel (šance v assetu), suchar z truhel. *(napojeno ve vertikálním řezu, hod přes `FoodRules.Roll`; ověřeno offline, ruční test čeká)*
- [x] HUD ukazatel hladu. *(pruh + číslo „Hunger 73/100“, na nule bliká červeně; ověřeno offline: `HudText` testy + type-check, ruční test čeká)*

**Hotovo když:**
- EditMode testy: plný hlad na patře 1 vydrží 300 s (± 1 s); na patře 3 klesá 1,44× rychleji než na patře 1; na nule ubere 5 HP za 10 s; otrava z masa nastane v 20 % ± 1 % z 10 000 pokusů a ubere 5 HP,
- ruční test: ukazatel klesá a snězení chleba ho zvedne o 40.

Hotovo v Core: `HungerMeter`, `FoodRules` (jídlo, otrava), `HungerConfig`, šance dropu masa v `EnemyDefinition.MeatDropChance`, suchar v poolu truhel. Napojeno (vertikální řez + noc 2026-12-21, bez Unity): hlad tiká v kobce s násobičem patra a na nule ubírá HP, jídlo z vybraného slotu hotbaru levým tlačítkem (`FoodRules.TryEat`: s plným hladem, tedy ve vesnici, se nejí a jídlo zůstane), maso otráví (jed tiká v kobce), maso padá z nepřátel jako sebratelný předmět, HUD ukazuje pruh i číslo. Jed a zpomalení se po návratu a smrti zruší. Čeká na ruční test: ukazatel klesá a snězení chleba ho zvedne o 40 (číslo v HUD).

## 9. Návrat nahoru `[B2: návrat nahoru]`
Závisí na: 2, 5, 7

- [x] Ve startovní místnosti každého patra je cesta nahoru. Interakce (klávesa F) vrátí hráče do vesnice se vším, co nese. *(kotva `WayUp` ve startovní místnosti; interakce je na **E** jako u truhel a schodů)*
- [x] Výprava se ukončí (`RunState` se vynuluje, hlad se doplní).

**Hotovo když:**
- ruční test: předmět z truhly na patře 2 je po návratu v inventáři ve vesnici,
- další sestup začíná zase na patře 1 s novou mapou.

Hotovo v Core: `RunFlow.ReturnToVillage` (inventář a mince zůstanou, `Run` se vynuluje, hlad se doplní, další `StartRun` začíná patrem 1). Čeká na ruční test: předmět z truhly na patře 2 je po návratu v inventáři ve vesnici. Napojeno: cesta nahoru (E) načte Village přes `GameSession.ReturnToVillage`.

## 10. Pravidla smrti `[B2: pravidla smrti]`
Závisí na: 2, 5, 7

- [x] Čistá funkce `ApplyDeath(state)` podle A3: zůstanou mince, vesnická výbava, předmět ve studni a levely skillů. Zmizí výbava z kobky, jídlo a spotřební věci z kobky.
- [x] Smrt přenese hráče do vesnice (prsten). Nahradí `Time.timeScale = 0` a DeadPanel v `Player.cs`. *(ověřeno offline: kontrola zdrojáků + type-check; EditMode `DeathFlowTests` čeká na běh v Unity)*

**Hotovo když:**
- EditMode test pro každý řádek tabulky A3 (bez run a odčarování, ty nejsou v MVP),
- ruční test: umřu s dungeon dýkou a 10 mincemi, ve vesnici mám 10 mincí a dýku ne.

Napojeno (noc 2026-12-21, bez Unity): `PlayerDeath` (pravidla A3 + uložení, hláška o prstenu, po 2,5 s reálného času scéna Village) používá nový hráč v `DungeonBootstrap` i starý `Player.cs` (scéna Hra); `Player.cs` už nezastavuje čas ani neukazuje DeadPanel. Čeká na ruční test: umřu s výbavou z kobky a 10 mincemi, ve vesnici mám 10 mincí a tu výbavu ne (dýka z kobky v MVP není, startovní dýka je vesnická a zůstává). Rozhodnutí o vesnickém jídle viz BLOCKED.md.

## 11. Studna v kobce `[B2: studna]`
Závisí na: 2, 4, 5, 7, 10

- [x] Místnost se studnou je náhodná místnost patra. Na kterých patrech se objeví, určuje `FloorConfig` (výchozí: patro 2).
- [x] Za výpravu jde poslat nahoru 1 předmět, bez váhového limitu.
- [x] Poslaný předmět čeká ve studni ve vesnici.

**Hotovo když:**
- EditMode testy: druhý předmět ve stejné výpravě se odmítne; generátor dá studnu jen na nakonfigurovaná patra (1000 seedů),
- ruční test: pošlu předmět studnou, umřu a ve vesnici si ho ze studny vyzvednu.

Hotovo v Core: `FloorGenerator(hasWell)`, `WellSend.TrySend`, napojení na `GameState.WellItem` a `VillageWell`. Čeká na ruční test: pošlu předmět studnou, umřu a ve vesnici si ho vyzvednu. Napojeno: studna v místnosti, menu výběru předmětu (`WellUI`) a vyzvednutí ve vesnici.
- Poznámka pro playtest: zapsat, jestli je studna moc vzácná nebo moc častá. Možnosti: každé 2. patro, jen po bossovi, 2 za vrstvu.

## 12. Skilly Boj na blízko a Obrana `[B2: 2 skilly: Boj na blízko, Obrana]`
Závisí na: 1, 3

- [x] Boj na blízko dostává XP za zabité nepřátele: XP nepřítele × 1,2^(patro − 1).
- [x] Obrana dostává XP za zásahy, které hráč dostane (XP za zásah je číslo k ladění v assetu).
- [x] Level 1–10, potřebné XP rostou o 10 % za level (základ v assetu).
- [x] Bonus: Boj na blízko +3 % dmg za level, Obrana +1 Max HP za level.
- [x] UI panel skillů (level, XP do dalšího levelu). *(řádky v HUD: ikona, „Melee Lv 3“, pruh a „XP 4.0/12.1“; ověřeno offline: `HudText` testy + type-check, ruční test čeká)*

**Hotovo když:**
- EditMode testy: křivka XP roste o 10 % za level; nad level 10 se nejde dostat; bonusy na levelu 5 jsou +12 % dmg a +4 HP (level 1 = bez bonusu); XP z krysy na patře 3 je 2,88,
- ruční test: po jedné výpravě bez grindu je Boj na blízko na levelu 3–4 (zapsat do playtest logu).

Hotovo v Core: `SkillProgress`, `SkillSet`, `SkillConfig` (základ XP = 10 je výchozí odhad k ladění). Napojeno (vertikální řez + noc 2026-12-21, bez Unity): XP za zabití (`GameSession.AwardKill`, XP × 1,2^(patro − 1)) a za zásah, který hráč dostane (`AwardHit`; hlad a jed se nepočítají), bonusy přes `PlayerStats` (dmg zbraně × Boj na blízko, Max HP + Obrana; nový level Obrany přidá i aktuální HP), hláška „Melee is now level 3!“, panel skillů v HUD. Skilly se ukládají (TODO 13). Čeká na ruční test: po jedné výpravě bez grindu je Boj na blízko na levelu 3–4 (zapsat do playtest logu).

## 13. Ukládání `[B2: ukládání postupu]`
Závisí na: 7, 10, 11, 12

- [x] `SaveData` v JSON v `Application.persistentDataPath`: mince, vesnické předměty a gear (podle id), předmět ve studni, XP a levely skillů, příznak „intro viděno“.
- [x] Ukládá se při návratu do vesnice a po každém nákupu nebo prodeji. *(ověřeno offline: Core testy + type-check; EditMode `SessionSaveTests` čeká na běh v Unity)*
- [x] Odchod ze hry během výpravy se po dalším spuštění vyhodnotí jako smrt (`ApplyDeath`).
- [x] Menu v `Uvodni_Obrazovka`: Continue (jen když save existuje) a New Game. *(`MainMenuController` ve scéně přes TFC/Art/Build scenes spuštěné v batch módu, převzal tlačítko Play; hlídá `BootstrapTests`; ruční test čeká)*

**Hotovo když:**
- EditMode test: serializace a deserializace vrátí stejný stav; poškozený nebo chybějící soubor vrátí nový stav bez výjimky,
- ruční test: koupím chléb, vypnu hru, zapnu Continue a mám stejné mince, chléb a skilly.

Hotovo v Core/Game: `SaveData`, `SaveSerializer`, `SaveFile` (zápis přes .tmp, poškozený soubor → nový stav), `ItemCatalog`, vyhodnocení „uloženo během výpravy“ jako smrti při načtení. Napojeno (noc 2026-12-21, bez Unity): `AutoSave` (Core) ukládá po úspěšném nákupu, prodeji, vyzvednutí ze studny, návratu, smrti a během výpravy (sestup, další patro, studna, odchod ze hry); odmítnutá akce neukládá. `GameSession.NewGame/Continue`, `MenuFlow`, `MainMenuController` (převezme tlačítko Play, Continue nad ním, New Game se při existujícím save potvrzuje druhým kliknutím). Čeká na ruční test: koupím chléb, vypnu hru, zapnu Continue a mám stejné mince, chléb a skilly. Čeká na krok v editoru: TFC/Art/Build scenes (OVERNIGHT-REPORT.md).

## 14. Textové intro `[B2: krátké textové intro]`
Závisí na: 0, 13

- [x] Scéna `Intro`: 3–5 obrazovek textu v angličtině podle A9 (učitel dá mapu k opuštěnému baráku se studnou, uvnitř vstup do podzemí a prsten). *(`IntroController` se 4 stránkami z `IntroSequence.DefaultPages` ve scéně přes TFC/Art/Build scenes; hlídá `BootstrapTests`; ruční test čeká)*
- [x] Pokračování klávesou nebo kliknutím, tlačítko Skip. *(Skip i Esc; ověřeno offline: `IntroTests` + type-check, ruční test čeká)*
- [x] Ukáže se jen po New Game. *(`MenuFlow`: New Game → Intro → Village, Continue → Village; ověřeno offline)*

**Hotovo když:**
- ruční test: New Game → intro → vesnice; Continue jde rovnou do vesnice; Skip přeskočí celé intro.

Napojeno (noc 2026-12-21, bez Unity): `IntroSequence` (Core), `IntroController` (stránky, počítadlo, nápověda, Skip, na konci uloží „intro viděno“ a načte Village). Výjimka: kdo odejde ze hry dřív, než intro dočte nebo přeskočí, uvidí ho po Continue znovu. Text je v kódu jako ostatní herní texty (jen ASCII kvůli pixelovému fontu). Čeká na krok v editoru (TFC/Art/Build scenes) a na ruční test výše.

## 15. Playtest build `[B1: ověření smyčky]`
Závisí na: 0–14

- [ ] Windows build. *(hotovo a na Tobiasově počítači běží: `TFC/Build/Windows playtest (Development)`, zástupce na ploše dělá `tools/launcher/create-shortcut.ps1`; „spustí se na počítači bez Unity“ musí ověřit Tobias)*
- [ ] Playtest log (`docs/playtest-log.md`): délka výpravy k bossovi, level skillů u bosse, kde byla studna, jestli tester sám chce jít znovu dolů. *(hra teď sama zapisuje `playtest-log.txt` s délkami pater, smrtí, jídlem, studnou, skilly a bossem; návod pro testery v `docs/playtest.md`)*
- [ ] Doladit čísla v assetech podle výsledků. *(první data z bota: `docs/balance-bot-2026-12-22.md`; bot celou výpravu se skilly 3–4 neprošel, rozhodnutí v BLOCKED.md „Vyvážení“)*

**Hotovo když:**
- build se spustí na počítači bez Unity,
- celá výprava k bossovi trvá 12–15 minut (medián z testerů),
- v logu jsou zapsaní 3–5 testerů.

---

## Vertikální řez (placeholder Unity vrstva, ověřeno jen botem)
Přidáno po noci na přání uživatele: placeholder grafika (`tools/art/pixelart.js`), hratelná smyčka vesnice → patro 1 → patro 2 → studna → cesta nahoru → prodej a nahrávka bota (`Assets/Tests/PlayMode/DemoPlaythrough.cs`). **Nic z toho není ručně otestované**, proto se kvůli tomu neodškrtávají body „ruční test“.
- Hráč (`PlayerController`, vstup přes `IPlayerInput`), HP/hlad/jed/zpomalení v HUD, hotbar, inventář (Tab), použití jídla.
- Nepřátelé (`EnemyController`) nad `BatFlight`, `AmbushState`, `ChargerStateMachine`, `KiteBehavior`, `TongueAttack`; smečky z `EnemySpawnPlanner`; drop masa; XP do skillů.
- Patro z `FloorLayout` jako **placeholder obdélníkové místnosti 20×11** (dveře uprostřed stěn, kolize na vrstvě `walls`): ruční šablony místností od Tobiase zatím nejsou napojené.
- Truhly (`LootTable`), schody dolů, cesta nahoru, studna na patře 2, vesnice (Martin, obchod, studna, sestup).
- Dříve nenapojené věci (Matka pavouků, patro 3, ukládání, menu Continue, intro, drag & drop) jsou hotové, viz položky 5, 6g, 13, 14 a 2b.

## Doplněno podle Tobiase (22. 12. 2026)
- [x] Čeština vedle angličtiny, přepínač v nastavení, česká písmena ve fontu Silkscreen. *(`Loc`, `CzechTexts`, `tools/font`; `LocTests`, `MenuTests`)*
- [x] Nové Nastavení (jazyk, hlasitost, celá obrazovka) a Tutoriál. *(`SettingsWindow`, `TutorialWindow`)*
- [x] Pauza na Esc ve vesnici i v kobce. *(`PauseMenu`)*
- [x] Sloupy v místnostech souměrně. *(`RoomTools.Normal`; `RoomTemplateTests`)*
- [x] Kurzor myši je vidět i po odchodu z menu. *(`GameCursor`; `MenuTests`)*

# Rozšíření za MVP (část A konceptu, noc 2026-12-22)

Zadal Tobias 22. 12. 2026: po MVP pokračovat podle [`docs/koncept-a-mvp.md`](docs/koncept-a-mvp.md), část A (A4 postavy, A6 vrstvy, A8 postup). Pořadí je podle zadání, dřívější položka má přednost. Čísla, která nejsou v B3, jsou **předběžná** (v assetech, seznam v BLOCKED.md) a grafika taky.

## 16. Vyvážení MVP podle bota `[B1, B3]`
Závisí na: 15 (data z bota)

- [x] Bot změří úpravy dat bez zásahu do čísel z B3: lektvar v truhlách, startovní mince, drop jídla (5 seedů, skilly 3 a 4).
- [x] Úprava, která splní podmínku, je v assetech; ostatní ne. Čísla jsou v `docs/balance-bot-<datum>.md`. *(nezůstala žádná, viz BLOCKED.md; běh 4)*
- [x] Rychlost střely pavouka je v `Spider.asset`, ne v kódu. *(`shotSpeed`; hlídá `DataAssetTests`)*

**Hotovo když:**
- celá výprava projde aspoň u 3 z 5 seedů a boss pořád nejde vyhrát bez uhýbání (0 z 5), nebo žádná úprava v assetech nezůstane,
- čísla z B3 se nezměnila (hlídají je testy assetů).

## 17. Druhá třída: Rytíř `[A4]`
Závisí na: 3, 13, 14

Rytíř je podle A4 nejjednodušší: víc HP a obrany, pomalejší, bojuje zblízka jako zloděj. Mág potřebuje manu a kouzla, lukostřelec střelbu.

- [x] `PlayerDefinition` pro každou třídu: HP, rychlost, vlastní obrana, sprity, startovní výbava, první stránka intra. *(`Player.asset` je zloděj, `Characters/Knight.asset` rytíř: 24 HP, obrana 1, rychlost 4,25, Starý meč)*
- [x] Výběr postavy po New Game, před intrem (A9). Volba se ukládá a po Continue platí. *(`CharacterWindow`, `GameState.CharacterId`)*
- [x] Startovní výbava rytíře je vesnická: po smrti zůstane a Martin ji nevykoupí.
- [x] Předběžný sprite rytíře (vlevo, vpravo) v měřítku Tobiasova zloděje. *(`Textury/rytir`, 10×25 px)*

**Hotovo když:**
- EditMode testy: zloděj má pořád čísla z B3, rytíř má víc HP a obrany a je pomalejší; save bez třídy se načte jako zloděj, save s rytířem jako rytíř,
- PlayMode test: menu → New Game → výběr → intro → vesnice, hráč má staty a sprite vybrané třídy,
- ruční test: obě třídy jdou vybrat myší a rytíř se hraje pomaleji, ale víc vydrží.

Čeká na ruční test: vybrat obě třídy myší, rytíř se hraje pomaleji, ale víc vydrží. Schopnosti na pravém tlačítku (blok, úskok) sem nepatří, viz BLOCKED.md.

## 18. Druhá vrstva: The Elven Crypts `[A5, A6]`
Závisí na: 5, 6g, 9

### 18a. Napojení vrstev
- [x] Vrstva je asset (`LayerConfig`): jméno, sada místností, truhly. Každé patro (`FloorConfig`) ví, do které vrstvy patří.
- [x] Po smrti Matky pavouků se místo cesty nahoru otevře cesta dolů na patro 5. Domů se jde z jeho startovní místnosti (A2, bod 4). Nová výprava začíná vždy na patře 1 (A2, bod 2). *(výklad k potvrzení v BLOCKED.md)*
- [x] Po smrti posledního bosse se otevře cesta nahoru.

**Hotovo když:** EditMode test: z bossova patra se dolů jde až po smrti bosse, z posledního patra vůbec; PlayMode test: boss → dolů → patro 5 → nahoru → vesnice. *(`DungeonPlan`, `GameLoopSmokeTest`)*

### 18b. Místnosti krypt
- [x] Dlaždice krypt jsou Tobiasova tilemapa v tónu bílého kamene, sloupy jsou zarostlé kořeny (skript, předběžné). *(`CryptTiles.png`, `CryptPillar.png`, `CryptDecor.png`; původní tilemapa se nemění)*
- [x] Aspoň 4 šablony místností a aréna s urnou na kraji (`TFC/Dungeon/Build crypt rooms`, existující prefaby nepřepisuje). *(`Crypt_Nave`, `Crypt_Tombs`, `Crypt_Garden`, `Crypt_Ossuary`, `Crypt_BossArena`)*

**Hotovo když:** testy šablon a stavby pater (rozměry, dveře, kotvy, souměrné sloupy, dosažitelnost, 30 seedů) projdou i pro krypty. Čeká na ruční test: vzhled místností a orientace v nich.

### 18c–18h. Nepřátelé krypt
Každý má mechaniku z A6, čísla v assetu, prefab ze skriptu a předběžný sprite.

- [x] 18c. Kostlivec voják: štít zepředu s vlastními životy, otáčí se pomalu.
- [x] 18d. Kostlivec lučištník: drží odstup, viditelně natáhne luk a vystřelí; šíp zastaví překážka.
- [x] 18e. Sliz: po smrti se rozdělí na 2 menší.
- [x] 18f. Duch: prochází zdmi, nehmotného zraní zbraň napůl, při vlastním útoku se zhmotní.
- [x] 18g. Hrobník: oživuje padlé kostlivce ve své místnosti.
- [x] 18h. Mimik: vypadá jako truhla, dokud se hráč nepřiblíží nebo do něj neudeří.
- [x] Patra 5–7 (`Floor5`–`Floor7`): 6–10 nepřátel, první tři druhy, pak duch a hrobník, na patře 7 všichni.

**Hotovo když:** EditMode test pravidla každého nepřítele a složení pater (1000 seedů), PlayMode test, že jde každý zabít podle sloupce „Jak na něj“; ruční test: každý nutí hrát jinak.

Čeká na ruční test: každý z nich nutí hrát jinak a je poznat, co dělá (štít, natažený luk, zhmotnění ducha, zaříkávání hrobníka). Zlodějské oko, které má mimika prozradit, zatím není (BLOCKED.md).

### 18i. Kostěný rytíř
- [x] Boss na patře 8: po „smrti“ se jednou složí zpátky, pokud hráč nerozbije urnu na kraji arény. *(`BoneRevival` v Core, `BoneKnightAI`, `UrnObject`; při skládání urna pulzuje a ukazuje na ni šipka)*

**Hotovo když:** EditMode test všech cest (urna rozbitá předem, během rozpadu, vůbec); PlayMode test arény; bot ho umí porazit s výbavou z krypt. *(bot 5/5 s uhýbáním, 0/5 bez něj)* Čeká na ruční test: hráč sám pochopí, k čemu je urna.

### 18j. Kořist krypt
- [x] Truhly krypt mají lepší výbavu než sklep, včetně vzácné (výkup 20 mincí z B3 konečně může nastat), a jídlo. *(elfí čepel, přilba, zbroj, holenice, elfí chléb; `CryptLoot.asset`)*

**Hotovo když:** EditMode test: každý kus výbavy z krypt je lepší než ze sklepa a truhly krypt dávají jen věci z kobky.

## 19. Další skilly: Chůze a Lootění `[A8]`
Závisí na: 12, 13

- [x] Chůze roste chozením: rychlost a menší spotřeba jídla.
- [x] Lootění roste otevíráním truhel: víc a lepší předměty.
- [x] Oba skilly jsou v HUD, ve sloupci Postava a v uložené hře.

**Hotovo když:** EditMode testy: bonus na levelu 1 je nula, na levelu 10 sedí s assetem; starý save bez nich se načte s levelem 1; Boj a Obrana mají pořád čísla z B3.

Stropy na levelu 10 a 20, schopnosti a specialisté (A8) v tom nejsou, viz BLOCKED.md.

## 20. Runy `[A7, A8]`
Závisí na: 18j, 19

- [x] Zbraně a brnění mají 0–3 sloty, lepší předměty víc. Runa je součástí předmětu: při smrti zmizí s ním, studnou i do uložené hry jde s ním. *(`RunedItem`, v save „elven_blade+fire2“)*
- [x] Oheň, Jed, Led, Krev, Kámen a Vítr dělají, co říká A8. Oheň spálí slize bez rozdělení (A6). *(`RuneEffects`, `Afflictions`; čísla v `RuneConfig.asset`)*
- [x] Runy padají z truhel krypt a vkládá je runotepec ve vesnici za mince. *(`Runesmith` v Core, `RunesmithUI`)*
- [x] Tři stejné runy se spojí do silnější.

**Hotovo když:** EditMode testy každého bodu a ukládání; ruční test: runu jde přinést z krypt, vložit a její účinek je v boji vidět.

Čeká na ruční test: účinek run je v boji poznat (hořící nepřítel je oranžový, otrávený zelený, zpomalený modrý) a okno runotepce je srozumitelné.

## 21. Ladicí log a návod pro testery
Závisí na: 17–20

- [x] Log zapisuje nové události (třída, vrstva, urna, oživení, mimik, runy) a `docs/playtest.md` popisuje, co je nového.

## 22. Úpravy po prvním hraní (Tobias, 23. 12. 2026)

- [x] Krysy pomalejší, hlídkování, E na inventář (interakce F), skrytý kurzor, ztlumené siluety výbavy, omráčení ropuchou, regenerace ze sytosti, méně jídla, „Vzal jsi“, mapa patra pod M. *(EditMode a PlayMode testy)*

- [x] Nepřátelé hlídkují náhodně po místnosti, honí, jen když hráče vidí, a pak zase hlídkují.

- [x] Kdo hráče honí, jde za ním i chodbami (ne do startovní místnosti) a po ztrátě se vrátí.

Čeká na ruční test: boje v chodbách (hlavně lučištníci), rychlost krys, jak vypadá hlídkování, klávesy E a F, kurzor v oknech, délka omráčení, čitelnost mapy.

---

# Plná hra podle části A (schválil Tobias 23. 12. 2026)

Větev `feature/plna-hra`. Fáze jdou po sobě. Každá končí zelenými testy, commitem a obnoveným buildem. Vlastní rozhodnutí a čísla jdou do BLOCKED.md. Grafika a zvuky jsou předběžné ze skriptu, rytíř a lukostřelec zatím nemají jméno.

## 23. Základ
- [x] Rozsah v CLAUDE.md, tyhle položky, save beze změny verze (nová pole mají výchozí hodnoty).
- [x] „Uložit a odejít“ na začátku patra.

**Hotovo když:** test načte Tobiasův save z 23. 12. 2026; odložená výprava pokračuje právě jednou.

## 24. Bot
- [x] Uhýbá psovi, střelám a nápřahům, couvá před pomalými, jí a pije lektvary; umí kampaň (víc výprav se stejným postupem).
- [x] Uhýbá jazyku ropuchy.
- [x] Nové výchozí měření v `docs/balance-bot-2026-12-23.md`.

## 25. Základ boje `[A4, A8]`
- [x] Pravé tlačítko, míření myší a zaměřovač, mana, střely hráče, druh zbraně (zblízka, luk, hůl).
- [x] Skilly Boj na dálku a Magie; XP dostane skill, kterým nepřítel padl.
- [x] Stropy 10 a 20, schopnosti s požadovaným levelem, ukládání.

## 26. Čtyři třídy `[A4]`
- [x] Mág a lukostřelec, úskok zloděje, blok rytíře; ze startovní místnosti nejde beztrestně střílet.

## 27. Vesnice `[A7, A8]`
- [x] Šest specialistů (stropy a schopnosti), barák (úložiště, postel, dílna), studna (nosnost, zámek), odčarovač, podezření, krádeže.

## 28. Pasti a obtížnosti `[A4, A5]`
- [x] Hroty, šipky ze zdi, propadla; Easy, Medium, Hard. Starý save = Medium.

## 29. The Shadow Chapel `[A6]`
- [x] Tma a světlo, stín, kultista, imp, golem, červ, čtyři učitelé. *(hotovo 23. 12. 2026; pocit ze soubojů a tmy vyzkouší uživatel)*

## 30. The Bone Throne `[A6, A9]`
- [x] Pán zla, všech pět fází. *(hotovo 23. 12. 2026; pocit ze souboje vyzkouší uživatel)*

## 31. Příběh `[A9]`
- [x] Komiksové intro, deníky, rozhovory se specialisty, konec. *(hotovo 23. 12. 2026)*

## 32. Zvuky a závěrečné vyvážení
- [x] Zvuky ze skriptu. Každá třída na Medium dohraje bez grindu, stát u bosse nestačí. *(24. 12. 2026, měřeno botem: `docs/balance-bot-2026-12-24.md`; obtížnost pro člověka vyzkouší uživatel)*

## 33. Opravdová vesnice `[A7]`
- [x] Dvorek podle náčrtu (cesta, plot, pěšina, studna, barák), vnitřek baráku se vstupem do sklepa a vesnice s domy a cedulemi. *(hotovo 23. 12. 2026, `VillageWalkTests` celou cestu projde)*

## 34. Těžší hra (issue #9) `[A2, A4, A5, A7, B3]`
- [x] Tři obtížnosti po třech variantách, vlastní nastavení a kód k poslání; útěk nahoru místo návratu jedním krokem; studna na více patrech; zbraně u specialistů; útok i se štítem.
- [x] Čísla podle měření botem: Lehká 6–8 výprav, Střední 12–15, Těžká 20 a víc. *(27. 12. 2026, `docs/balance-bot-2026-12-27.md`)*
- [ ] Konečná čísla podle ručního hraní (kód z okna ladění).

## 35. Opravy po hraní 0.3.0 `[A2, A5, A6, A7, A8, B3]`
Zdroj: Tobiasovo hraní a rozhovor 27. 12. 2026. Rozehraná výprava ze starší verze musí jít dohrát (nová náhoda jen z vlastního generátoru).

**Chyby**
- [x] Rány nejdou přes zeď ani sloup (nepřátelé i hráč, výjimka duch); boss za sloupem nezůstane stát.
- [x] Lučištník a pavouk se necukají doleva a doprava (nejdřív zopakovat testem).
- [x] Zaměřovač je na počítači vidět vždycky, i s Těžkým úderem na tlačítku.
- [x] Studna: spodek pevný, vršek zprůhlední, když za ním někdo je; netopýr se kreslí nahoře.
- [x] Materiál se ukazuje jen u oprav.
- [x] Runotepec: bez runy nejde vybrat věc, kromě té, ve které runa už je.

**Souboje**
- [x] Animace útoku u všech nepřátel i hráčů, červené nápřahy pryč; krátký nápřah i u krysy, netopýra, pavouka, ropuchy, slizu a hrobníka.
- [x] Matka pavouků: skok s kruhem kolem dopadu, omráčení po dopadu, pod půlkou životů častěji, nikdy dva skoky za sebou, méně životů; nový útok od 7./5./3. výpravy.
- [x] Blok: výdrž, rozbití a dobití, praskání je vidět; vylepšený (rytíř u učitele) se nerozbije. Štít je vidět před postavou.
- [x] Těžký úder: minutí = zakymácení, zásah o něco silnější, zásah do nápřahu přeruší a omráčí.
- [x] Q (druhá schopnost) pro všechny třídy, i na telefonu; Druhé kouzlo dostane nový účinek.
- [x] Úskok zloděje se u zvednutí stropu vylepší.
- [x] Rány zezadu: do nepřítele, který neví nebo spí, 2×, dýkou 3×; hráč do zad 1,25× (ne při automatickém míření).
- [x] Spící nepřátelé, Tichý krok kolem nich projde.
- [x] Pavučina zpomalí i útok, dýka z ní vyseká.
- [x] Nepřátelé a pasti se zraní navzájem.
- [x] Ropucha občas s pastí v dráze jazyka.
- [x] Urna Kostěného rytíře je do prvního pádu zapečetěná; jeho rozběh projde i štítem.
- [x] Propadlo obranu nepočítá, je vidět, kolik ubralo.
- [x] Krvácení je červené a oddělené od jedu.
- [x] Dobíjení úderu na slotu se zbraní.

**Texty a okna**
- [x] Chris a Jake v angličtině.
- [x] Dovednosti: co přidává level, kde se zastaví a kdo strop zvedne.
- [x] Schopnosti: přesná čísla a pasivní / aktivní, i u učitele.
- [x] Léčení, Orientace, Regenerace, Protiútok, Úder štítem, Krvácení srozumitelně.
- [x] Jak změnit schopnost na tlačítku; po naučení ji nabídnout.
- [x] Krádež: „vyjde: 32 %“.
- [x] Truhla zastaví hru.
- [x] Hrobník: lopata jako lopata a je vidět, že oživuje.

**Vesnice a vyvážení**
- [x] Runotepec draze prodává nejslabší runy; specialisté prodávají něco ze svého (lepší šípy u lukostřelce).
- [x] Truhly nedávají jídlo a lektvary, když jich má hráč dost.
- [x] Útěk nahoru: schody dál, nepřátelé v cestě.
- [x] Bot: nováček a zkušený (průměrný profil není); štít, střídání a Těžký úder; do logu životy bosse při smrti. Zkušenému trvá Střední průměrně 10,7 výpravy, pod cílem 12–15, rozhodne hraní.
- [x] Uložená hra ze 0.3.0 jde načíst (test).
- [x] Windows build a APK (vydání v0.4.1-alpha).
- [x] Nakonec, když zbude čas: achievementy a easter eggy (14 úspěchů v pauze, jeden tajný).

## 36. Připomínky z hraní 0.4.1

Čísla odkazují na [původní poznámky z hraní](docs/prace/poznamky/feedback-from-playing-0-4-1.md). Překlad a testy čisté herní logiky lze ověřit mimo editor. EditMode, PlayMode, vyvážení botem a vizuální kontrola čekají na aktivní licenci Unity.

- [x] **1, 18, 20, 22, 39, 43, 44** — zaokrouhlení postele už bylo hotové, průzkum je v poznámkách. Schválený vzhled praskliny, pravidlo ztráty zbraně, hlad u bossů a míchání tříd platí dál.
- [ ] **6, 7, 8, 12, 21, 36, 38, 45, 46** — implementováno. Šipka zastaví na prvním cíli, pasti necvičí Obranu a slabé rány dávají méně XP. Matka má 210 HP, provaz od 5./3./2. setkání podle obtížnosti. Poškození propadla je celé číslo. Vesnické zásoby jsou navíc. Opakované přerušení má prodlevu. Výbava vytažená ze studny je odčarovaná.
- [ ] **4, 10, 11, 15, 35, 40** — rozestupy při rozmístění, pohybu a vyvolávání pomocníků, ústup při protisměru v chodbě, rovnoměrnější plán, hlavní okruh patra, úprava obcházení sloupů a doprovod podpor. Při načtení 0.4.1 platí původní pravidla stavby rozehraného patra. Ověřit seed z poznámek a souběh 2–5 nepřátel v jednodlaždicové chodbě. Spojnice přes prázdná políčka zůstávají volitelným námětem.
- [ ] **3, 5, 16, 17, 19, 23, 31, 32, 33, 41, 42, 47** — štít sleduje tělo hráče a postava se při krytí otočí ve směru bloku. Samostatný meč kostlivce, lopata hrobníka a pěsti golema. Kostěný rytíř umí ustoupit a rozběhnout se proti dlouhému krytí. Netopýr se hojí a odlétá, poslední krysa hledá pomoc, kostlivci rozhazují kosti, kapsář krade a utíká. Kletba má viditelné spojení, barevné HP a čas. Studna má průhledný vršek a zaoblený kamenný spodek. Pán zla má čitelnější nápřah a pod trůnem kostnici s návratem. Zbývají animace ostatních nepřátel, jejich galerie útoků a kontrola kolizí dalších rekvizit.
- [ ] **9, 13, 14, 24, 25, 37, 49, 50** — rozšířený log zásahů, štítu, posledních deseti sekund, nákupů a úložiště. Batoh, studna, truhla, schopnosti a lupa zastaví kobku. Velká mapa na počítači funguje při držení M, na telefonu přepínačem. Lupa ukazuje popisy bez odhalení přestrojeného mimika. Efekty mají popis a dobu trvání, Orientace podrobnou mapu. Kožená výbava je levnější, v obchodě má označenou trvalost a jde ji vylepšovat. Runy uvádějí účinek s čísly. Ověřit rozložení všech oken a popisků při hraní na telefonu.
- [ ] **26, 27, 28, 29, 30, 34** — propadla shazují nepřátele, Úder štítem odhazuje, v patrech jsou zvonky a padající kameny, klíč nese označený nepřítel a některá patra mají zvláštní náladu. Třídy získaly návaznosti na schopnosti a dvě specializace po Kostěném rytíři. Pán zla mluví při útěku, lukostřelec reaguje na Veřinu stránku a Tomáše lze v kryptě nechat odpočinout. Vesničané nabízejí jeden úkol na výpravu. Matka a rytíř dávají trofeje až do prvního donesení domů, potom z nich specialisté udělají trvalé vylepšení. Suroviny ze soubojů slouží na bomby a vylepšení v dílně. Tutoriál na dvorku se nabízí při nové hře a jde ho zkusit z menu v dočasné hře. Ověřit smyčku výroby, úkolů, trofejí a tutoriál s klávesnicí i dotykem.
- [ ] **2, 48** — pohled zepředu a zezadu a neprostupnost hráče vůči pozemním nepřátelům zůstávají otevřené. Druhý bod ověřit zvlášť kvůli jednodlaždicovým chodbám a útěku.

## Mimo kritickou cestu
- [ ] Finální sprity nepřátel, bosse, vesnice a místností.
- [ ] Zvuky a hudba.
- [x] Přepsat `README.md` na nový koncept. *(24. 12. 2026)*

## Kontrola pokrytí B2

| Řádek B2 (Je v MVP) | Položky |
|---|---|
| 1 třída: Zloděj Kryštof | 2a, 2b, 3 |
| The Cellar: 3 patra + místnost s bossem | 5 |
| 6 nepřátel sklepa + Matka pavouků | 1, 6a–6g |
| generování pater z ručních místností | 4 |
| hlad, studna, pravidla smrti, návrat nahoru | 8, 11, 10, 9 |
| vesnice jako jedna obrazovka: obchodník a studna | 7 |
| 2 skilly: Boj na blízko, Obrana | 12 |
| ukládání postupu | 13 |
| krátké textové intro | 14 |
