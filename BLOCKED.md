# BLOCKED

## Noc 2026-12-21 (větev `claude/overnight-unity-wiring`): rozhodnutí k potvrzení
Položky 13, 10, 8, 12 a 14 jsou napojené, žádná nebyla zablokovaná (každá napoprvé). **Běh neměl Unity:** ověřeno jen offline kontrolou `tools/offline-check/` (type-check proti stubům + Core testy, 73/73). `SessionSaveTests` a `DeathFlowTests` běží jen v Unity. Zbývající body 13 (menu) a 14 (scéna Intro) potřebují spustit TFC/Art/Build scenes (OVERNIGHT-REPORT.md).
- **Jídlo a lektvar:** s plným hladem se nejí, při plném HP se lektvar nepije. Předmět zůstane a hra to oznámí. Ve vesnici je hlad vždy plný, takže se tam nejí. Jestli má jít jíst kdykoli (a hodnota se jen ořízne na 100), stačí v `FoodRules.TryEat` vypustit podmínku `IsHungry` (a upravit test ve `FoodUseTests`).
- **Statusy:** jed a zpomalení se po návratu i po smrti zruší (`GameSession.ClearStatuses`).
- **Intro:** „intro viděno“ se uloží až na konci intra nebo po Skip. Kdo zavře hru uprostřed, uvidí intro po Continue znovu.
- **New Game při existujícím save:** potvrzení druhým kliknutím do 3 s (popisek „Overwrite save?“), žádný dialog.
- **Uložení při zavření hry** (`Application.quitting`): během výpravy to znamená smrt při dalším načtení (A3), ve vesnici obyčejné uložení.
- **Text intra** je v kódu (`IntroSequence.DefaultPages`, 4 stránky, jen ASCII kvůli fontu), ne v assetu: asset bych bez Unity neověřil. Přesun do ScriptableObject je jednoduchý, pokud ho chceš ladit v editoru.
- **Obrana:** nový level přidá +1 Max HP a hned i +1 aktuální HP (jinak by level vypadal, že nic nedal).
- **Čísla:** pauza po smrti 2,5 s, potvrzení New Game 3 s a minimum stránky intra 0,3 s jsou v `GameConfig` (placeholdery). Layout UI (pozice, šířky, `continueOffset` 80) zůstal v kódu a na komponentě jako zbytek HUD.

## Předpoklady běhu (platí pro celý běh)
- **Závislost položky je splněná**, když jsou hotové její automaticky ověřitelné body a zbývá jen řádek „Čeká na ruční test: …“. Jinak by položky 3, 2b a 9 zablokovaly 6g, 12 a 13.
- Položky 14 (textové intro) a 15 (playtest build) jsou čistě ruční, nebudu je implementovat naslepo.

## Rozhodnutí k potvrzení (nezablokovalo práci)
- **Stealth set (položka 2a):** B3 má 4 gear sloty (hlava, tělo, nohy, zbraň), ale legacy set má 6 kusů (čepice, kalhoty, 2 boty, 2 rukavice). Vytvořil jsem assety jen pro `CapOfStealth` (hlava, obrana 1) a `PantsOfStealth` (nohy, obrana 1). Boty a rukavice (sprity v `Assets/Textury/Items/`) nemají slot. Možnosti: (a) nechat je mimo MVP, (b) přiřadit boty k slotu nohy / rukavice k tělu jako samostatné předměty, (c) udělat z nich kus „těla“. Doporučení: (a), v MVP stačí cap + pants; tělo doplní vesnická výbava (položka 7).
- **Lektvar léčení:** legacy léčil +20 (hráč měl 10 HP); pro hráče s 20 HP jsem dal `healAmount = 10`. K ladění v playtestu.
- **Dýka** má origin `Village` (startovní zbraň, nevykoupí se a po smrti zůstává). Chléb má origin `Village`, suchar a syrové maso `Dungeon`.
- Pool truhlí (`Assets/Data/Loot/ChestLoot.asset`) je zatím suchar, čepice a kalhoty (syrové maso padá z nepřátel, ne z truhel, podle položky 8). Lektvar do truhel nepatří, dokud o tom nerozhodne uživatel.

## Položka 4: co musí udělat Tobias v editoru
- Nakreslit z tilemapy v `Assets/Tilemaps/` aspoň 4 místnosti a 1 bossovu arénu jako prefaby (`RoomTemplate`): se čtyřmi průchody N/E/S/W (nepoužité dveře se zazdí), spawn body nepřátel a truhel, `PatrolArea` (PolygonCollider2D), kotvy pro schody dolů, studnu a cestu nahoru. Bez toho nejde ověřit Unity vrstva, která staví patro z `FloorLayout`.
- Generátor je hotový a otestovaný (`TFC.Core/FloorGenerator.cs`). `RoomNode.TemplateIndex` je index do seznamu těchto šablon.

## Rozhodnutí k potvrzení: vesnice a obchod (položka 7)
- **Vesnická výbava (placeholder):** `LeatherCap` (hlava, obrana 1, 15 mincí), `PatchedVest` (tělo, 2, 25), `PatchedTrousers` (nohy, 1, 20), `HandAxe` (zbraň, dmg 3, 40). Názvy, staty a ceny jsou moje výchozí odhady v rozsahu 15–40, ladí se v `Assets/Data/Items/`. Sprity nemají (`icon` prázdná), finální grafika je na Tobiasovi.
- **Výkup:** obchodník kupuje jen výbavu a zbraně z kobky (`Origin = Dungeon`, typ Gear/Weapon). Jídlo a spotřební věci z kobky (suchar, maso) neodkoupí, protože TODO říká „výkup výbavy z kobky“. Chceš-li je vykupovat taky, stačí rozšířit `Shop.IsSellable`.
- **Obchod během výpravy:** `TryBuy`/`TrySell` vrací `NotInVillage`, když je `GameState.Run != null`.

## Rozhodnutí k potvrzení: pravidla smrti (položka 10)
- **Co je „z kobky“:** `ApplyDeath` maže jen předměty s `Origin = Dungeon` (výbava, jídlo i spotřební). Vesnické věci (chléb, lektvar, vesnická výbava, startovní dýka) zůstanou, i když je hráč do kobky vzal s sebou. Tak čtu A3 doslova („jídlo a spotřební věci **z kobky**“). Pokud mají zmizet i vesnické zásoby, které hráč do kobky vzal, změní se podmínka v `RunFlow.ApplyDeath` na jeden řádek.

## Rozhodnutí k potvrzení: Obrana a poškození (položka 3)
- **Vzorec snížení poškození Obranou není v docs.** Hotové je jen to, co je zadané: Obrana = součet obrany nasazené výbavy (`PlayerStats.Defense`) a zobrazuje se. Jak Obrana snižuje zásah (odečet, procenta, minimum 1) nechávám na tobě. Doporučení: odečet s minimem 1 (`max(1, dmg − obrana)`), protože obrana kusů je 1–2 a nepřátelé dávají 1–6.
- **Dýka (dmg 2)** zabíjí krysu (5 HP) na 3 zásahy; „zabije krysu“ z TODO jsem četl jako „je schopná ji zabít“.

---

# Co zbývá a co musí udělat Tobias (přehled)

Všechna logika, kterou jde ověřit bez editoru, je v `TFC.Core` (a data v `Assets/Data/`) a pokrytá EditMode testy. Zbývá Unity vrstva: scény, prefaby, MonoBehaviours a UI. Do scén a prefabů jsem nesahal (kromě 2 řádků v prefabech `krysa` a `pavouk`, viz níže), takže ověření prakticky vždy vyžaduje otevřít editor.

## Zablokované položky (nedělal jsem je, protože potřebují editor)
- **2b UI inventáře, truhly a hotbaru:** nová UI nad `Inventory` (drag & drop, popis, staty, truhly z `LootTable`, hotbar 1–4) je celé UI/scéna/prefab práce a nahrazuje legacy skripty (`ItemToSlot`, `Zkouska2`, `StayHere`, `ShowIf`, `DragManager`, `ItemPresun`, `EquipManager`, `ItemAbillity`, `StatsManager`, `ItemStats`, `InventoryStats`, `ChestNaming`) závislé na jménech objektů ve scéně `Hra.unity`. Naslepo se to bezpečně udělat nedá. Model je hotový: `Inventory`, `SlotRef`, `LootTable`, `PlayerStats`.
- **14 Textové intro** a **15 Playtest build:** čistě ruční (scéna `Intro`, text podle A9, Windows build, playtest log s 3–5 testery).

## Unity vrstva, která navazuje na hotové Core (v editoru)
| Co | Napojit na |
|---|---|
| Room prefaby (4 + aréna), `RoomTemplate`, `FloorBuilder` (staví patro z `FloorLayout`), `EnemyAI.patrolArea` z místnosti | `FloorGenerator`, `FloorLayout`, `EnemySpawnPlanner` |
| Spawner prefabů nepřátel podle `SpawnEntry` (nastavit `Enemy.Floor`, `EnemyDefinition`) | `EnemySpawnPlanner`, `Enemy.cs` |
| `BatAI`, `SnakeAI`, `DogAI`, `SpiderAI`+projektil pavučiny, `ToadAI`, `BossAI`, prefaby a sprity netopýra, hada, psa, ropuchy, bosse | `BatFlight`, `AmbushState`+`PoisonStatus`, `ChargerStateMachine`, `KiteBehavior`+`SlowStatus`, `TongueAttack`, `BossScheduler`+`SpiderEgg` |
| Zpomalení hráče pavučinou: vynásobit `Pohyb.moveSpeed` hodnotou `SlowStatus.SpeedMultiplier` | `SlowStatus`, `StatusEffectConfig` |
| `Player.cs`: staty z `PlayerDefinition`/`PlayerStats`, smrt → `RunFlow.ApplyDeath` a přenos do Village (místo `Time.timeScale = 0` a DeadPanel), XP do `SkillSet` místo `PlayerLevelManager` *(smrt napojena 2026-12-21 přes `PlayerDeath`)* | `PlayerStats`, `RunFlow`, `SkillSet` |
| Odstranit `PlayerLevelManager` a jeho UI (je navázaný na scény) | položka 3 |
| Scéna `Village` (Martin, studna, tlačítko Sestup, UI obchodu) | `Shop`, `VillageWell`, `ShopConfig` |
| Studna v kobce (objekt v místnosti, výběr předmětu), cesta nahoru (F) | `WellSend`, `RunFlow.ReturnToVillage` |
| Hlad: tick v Dungeon scéně s `FloorConfig.HungerMultiplier`, HP ztráty, HUD, jídlo z hotbaru, drop masa při smrti nepřítele (`EnemyDefinition.MeatDropChance`) *(napojeno 2026-12-21)* | `HungerMeter`, `FoodRules` |
| Skilly: UI panel (level, XP do dalšího), volání `OnEnemyKilled` a `OnPlayerHit` *(napojeno 2026-12-21)* | `SkillSet` |
| Ukládání: volat `SaveFile.Write` při návratu a po nákupu/prodeji, při sestupu uložit snímek s `inRun`, menu Continue/New Game v `Uvodni_Obrazovka` *(napojeno 2026-12-21; menu do scény přidá TFC/Art/Build scenes)* | `SaveFile`, `SaveSerializer` |

## Ruční testy (shrnuto z TODO.md, řádky „Čeká na ruční test“)
Položky 1, 3, 4, 5, 6a–6g, 7, 8, 9, 10, 11, 12, 13 mají vždy jeden ruční scénář. Jsou popsány přímo v `TODO.md` pod každou položkou.

## Jediná úprava YAML (prefaby)
V `Assets/Textury/Prefaby/krysa.prefab` a `pavouk.prefab` jsem přidal 2 řádky ke komponentě `Enemy`: `definition: {fileID: 11400000, guid: <asset>, type: 2}` a `Floor: 1`. Ověřeno testem (`Prefab_EnemyComponent_HasItsDefinition`) a načtením v editoru při testech; ruční test staré scény `Hra.unity` (útok, smrt, XP) je ještě potřeba. Pozor: `Enemy.cs` teď přepisuje `EnemyAI.speed` a `chaseRange` z assetu, takže krysa ve staré scéně běží rychlostí 6 (dřív 2).

## Technické poznámky
- Jeden běh Unity skončil exit kódem 139 (segfault při vypnutí editoru) i když výsledky testů byly uložené a zelené (iterace 7). Neopakovalo se.
- Unity při každém běhu přepisuje `ProjectSettings/ProjectSettings.asset` (odebírá `SENTIS_ANALYTICS_ENABLED`) a `The-Forgotten-Cellar.slnx`; tyto změny jsem nikdy necommitoval.
- Soubory `.meta` pro ručně vytvořené assety mají nové náhodné GUID (podle CLAUDE.md). Pozor při merge: žádné GUID se nepřepisují.

## Vertikální řez (placeholder Unity vrstva)
- **Grafika je moje placeholder** (`tools/art/pixelart.js`, `node tools/art/pixelart.js`; seznam souborů v `tools/art/manifest.json`). Finální grafika má stejné názvy a složky podle `docs/art-brief.md`: přepsáním PNG zůstane .meta (GUID), takže reference v assetech přežijí. Generátor nikdy nepřepíše soubor, který není v manifestu.
- **Místnosti jsou obdélníky 20×11** sestavené za běhu (`DungeonBootstrap`), ne ruční šablony. Použité sprity zdi a podlahy jsou moje placeholdery, ne dlaždice z `Assets/Tilemaps`. Až budou ruční prefaby místností, nahradí se `BuildRoom`.
- **Placeholder čísla mimo B3:** poškození hráče `max(1, dmg − obrana)` (docs vzorec pro obranu nedefinují), počáteční mince 10 (`GameConfig.startingCoins`), rychlost střely pavouka 6, dosah zásahu hráče 1,7 a cooldown 0,4 s, rychlost přitažení ropuchou. K potvrzení.
- Studna v kobce bere předmět z vybraného slotu hotbaru, jinak první předmět v batohu (bez UI výběru).
- Nenapojeno: Matka pavouků (aréna, `BossScheduler`), patra 3+, ukládání, menu Continue, intro (položky 14 a 15 dál ruční). *(2026-12-21: ukládání, menu a intro napojeny, viz začátek souboru.)*
- Nahrávka bota není ruční test. Bot má pevný seed, míří automaticky a jednou si doplnil HP (`cheatHeals` v `bot.log`).
- Nový PlayMode assembly `TFC.Tests.PlayMode` (jen editor) používá `UnityEditor.Media.MediaEncoder`; žádný nový balíček.

## Dungeon ve stylu Tobiasovy tilemapy (vertikální řez, 2. iterace)
- Dlaždice místností a chodeb jsou z `Assets/Tilemaps/netilemap_cesta-rozborena 1.png`, přiřazení indexů (`TileIdx`) jsem odvodil ze scény `Hra` (podlaha 37, okraj 22–29, dveře 30–33, chodba 0/6, černá 34). Rohy chodeb a křižovatky se nepoužívají, chodby jsou rovné. Zkontrolovat, že indexy odpovídají tomu, co Tobias zamýšlel.
- Hráč je Tobiasův `zlodej` (SR/SL), bez animace chůze (jen lehké houpání). Placeholder Kristof, Floor a Wall smazány.
- Místnosti 11×9 dlaždic s 1 dlaždici širokými chodbami délky 4; zatím obdélníky, ne ruční šablony. Velikost je placeholder.
- Kamera plynule sleduje hráče (ortho 7). Nepřátelé v sousedních místnostech jsou vidět, ale aktivní jsou až po vstupu do jejich místnosti.
- Nový záznam bota se nepodařilo dokončit: systém dvakrát zabil PlayMode běh kvůli nedostatku paměti (a předchozí běh se zasekl kvůli kolizi hráče, opraveno). EditMode 224/224 zelených, ale nová verze bota neprošla celá. Chybí ruční test.
