# OVERNIGHT-REPORT

Větev `feature/mvp-cellar` (z `claude/confident-volta-axbu2y`). Zdroj pravdy `docs/koncept-a-mvp.md`, část B; plán `TODO.md`.

## Výsledek
- **Metrika:** 20 z 23 položek/podpoložek TODO má splněné všechny automaticky ověřitelné body se zelenými testy (0, 1, 2a, 3, 4, 5, 6a–6g, 7, 8, 9, 10, 11, 12, 13). Nehotové: 2b, 14, 15 (viz BLOCKED.md).
- **Testy:** baseline 0 testů → **213/213 zelených**, 0× `error CS`. Detail po iteracích v `PROGRESS.md`.
- Každá položka je ve vlastním commitu. Žádná položka není odškrtnutá celá, pokud má ruční test: u nich je v `TODO.md` řádek „Čeká na ruční test: …“.

## 1. Změněné soubory (shrnutí)
- `Assets/Scripts/MVP/Core/` (nové, čisté C#, `noEngineReferences`): `EnemyScaling`, `EnemyBehavior`, `Inventory`, `SlotRef`, `IItem`, `ItemEnums`, `LootTable`, `FloorGenerator`, `FloorLayout`, `FloorSpec`, `EnemySpawnPlanner`, `RunState`, `RunFlow`, `GameState`, `Shop`/`VillageWell`, `WellSend`, `HungerMeter`, `FoodRules`, `PoisonStatus`, `SlowStatus`, `AmbushState`, `BatFlight`, `ChargerStateMachine`, `KiteBehavior`, `TongueAttack`, `BossMechanics`, `SkillProgress`/`SkillSet`, `PlayerStats`.
- `Assets/Scripts/MVP/Data/` (ScriptableObjecty, `TFC.Game`): `EnemyDefinition`, `ItemDefinition`, `LootTableDefinition`, `FloorConfig`, `PlayerDefinition`, `StatusEffectConfig`, `HungerConfig`, `SkillConfig`, `ShopConfig`, `ItemCatalog`, `SaveData`, `SaveSerializer`/`SaveFile`.
- `Assets/Data/`: 7 nepřátel, 11 předmětů, 4 patra, chest loot, hráč, status efekty, hlad, skilly, obchod, katalog předmětů.
- `Assets/Tests/EditMode/`: 213 testů.
- Legacy: `Assets/Scripts/Battle/Enemy.cs` (staty z `EnemyDefinition`, bez `name.Contains`), prefaby `krysa` a `pavouk` (2 řádky), `ProjectSettings/EditorBuildSettings.asset` (4 scény), nové prázdné scény `Intro`, `Village`, `Dungeon`, smazáno `Assets/_Recovery/`.
- Dokumentace: `CLAUDE.md` (cesta k Unity), `TODO.md` (odškrtnuto), `PROGRESS.md`, `BLOCKED.md`, `.gitignore` (`TestResults*.xml`).

## 2. Jak bylo ověřeno
Po každé položce (příkaz z CLAUDE.md, výsledek mimo repo):

```
"C:\Program Files\Unity\Hub\Editor\6000.3.14f1\Editor\Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults <mimo repo>\res.xml -logFile <log>
```

Pass = `error CS` v logu 0×, `<test-run failed="0">` a `total` rovno očekávanému počtu (exit kód Unity jsem nepoužil jako kritérium, protože při 0 testech vrací 0 a jednou skončil segfaultem při vypnutí). Při prvním selhání (iterace 2a, 6b, 8, 12) šlo o chybu v testu nebo assetu, opraveno a znovu spuštěno, žádná položka nepřekročila 2 pokusy.
Kontrola prostředí: Build Settings (4 scény v pořadí, bez `Hra.unity`) a prefaby jsou ověřeny testy, `name.Contains` v `Assets/Scripts/Battle` testem proti zdrojákům.
Nic nebylo ověřeno v Play módu: žádná hratelnost, vzhled ani drag & drop.

## 3. Otevřená rozhodnutí
Viz `BLOCKED.md` (sekce „Rozhodnutí k potvrzení“): stealth set vs. 4 sloty, léčení lektvaru, původ dýky/chleba, pool truhel, vesnická výbava (placeholder), výkup jídla, co přesně maže smrt, vzorec Obrany.

## 4. Co může udělat jen Tobias
- Otevřít projekt v Unity a ručně ověřit scénáře z `TODO.md` („Čeká na ruční test“).
- Nakreslit místnosti (4 + aréna) a prefaby nepřátel/bosse, scény Village a Intro, UI (inventář, obchod, hlad, skilly), menu Continue/New Game, a napojit Unity vrstvu na Core (tabulka v `BLOCKED.md`).
- Finální pixel art, playtest s 3–5 testery, Windows build (položka 15).
- Schválit/upravit číselné odhady, které nejsou v B3 (rychlosti, ranges, časy, ceny vesnické výbavy, základ XP).
