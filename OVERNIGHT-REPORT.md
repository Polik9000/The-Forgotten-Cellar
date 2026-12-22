# OVERNIGHT-REPORT: rozšíření za MVP, 22. 12. 2026

Větev `overnight/2026-12-22-expansion` (z `feature/cestina-nastaveni-sloupy`, PR #6), draft PR tamtéž, nic není mergnuté. Report z předchozí noci je v historii gitu.

**Výsledek**
- **TODO.md:** 81 → **110** odškrtnutých bodů, otevřených zbývá 6 (3 v položce 15 a 3 mimo kritickou cestu potřebují lidi).
- **EditMode testy:** 448 → **536 / 536**, 0× `error CS`.
- **PlayMode testy** (smyčka hry, menu, nepřátelé): **37 / 37**.
- Běh skončil dřív než po 8 hodinách, protože Tobias potřeboval vypnout počítač.

## 1. Hotovo
1. **Vyvážení sklepa.** Změřil jsem 17 úprav a **žádnou nenechal**: každá porušila aspoň jednu z tvých dvou podmínek. První kandidát na seedech 1–5 prošel, ale na nových seedech porazil bosse bez uhýbání ve 3 z 10 výprav. Nejbližší variantu a doporučení najdeš v `BLOCKED.md`, bod 1.
2. **Rychlost střely pavouka** je v `Spider.asset` (`shotSpeed`). Při kontrole vyšlo najevo, že v souboru chyběla a hodnota žila jen v kódu, stejně jako čísla nových skillů. Doplnil jsem je a přidal test, který to hlídá u všech datových assetů. Zvukové sloty jsou beze změny.
3. **Rytíř:** výběr postavy po New Game, vlastní asset, Starý meč, vlastní první stránka intra, předběžný sprite.
4. **The Elven Crypts:** patra 5–7, šest nepřátel (kostlivec voják a lučištník, sliz, duch, hrobník, mimik), 4 šablony místností a aréna, boss Kostěný rytíř na patře 8. Z arény Matky pavouků vede cesta dolů, domů se jde ze startovní místnosti každého patra.
5. **Postup z A8:** skilly Chůze a Lootění, šest druhů run ve třech stupních a runotepec ve vesnici.
6. **Grafika** je předběžná, seznam je v `docs/art-brief.md`, část F. Zloděj, Martin, UI rámy, tilemapa, místnosti sklepa ani scény se nezměnily (ověřeno porovnáním s výchozí větví).
7. **Ladicí log a `docs/playtest.md`** popisují nové události.

Cestou opravené chyby:
- Nepřítel, kterého v jednom snímku dorazila rána a hoření, umřel dvakrát (dvojí XP a kořist).
- Dlouhý seznam u Martina přetékal z okna, teď se posouvá kolečkem.
- Po návratu z výběru postavy zůstal na tlačítku nápis „Přepsat hru?“.

## 2. Jak bylo ověřeno
Unity 6000.3.14f1, batch mód:
- `Unity.exe -batchmode -nographics -projectPath . -runTests -testPlatform EditMode`: 536 / 536.
- Totéž s `-testPlatform PlayMode` a filtrem `GameLoopSmokeTest;MenuTests;EnemyCounterplayTests`: 37 / 37.
- Vyvážení měřil `BalanceBot`, čísla jsou v `docs/balance-bot-2026-12-22.md`, běh 4.
- Vzhled obrazovek jsem prošel na snímcích ze hry (výběr postavy, krypty, nepřátelé, runotepec, inventář).
- **Windows build:** Development build prošel (`Succeeded, errors=0`) a leží v `Builds/Windows`, takže ho spustí zástupce na ploše. Otisk `TheForgottenCellar2.exe` je stejný jako předtím. Hru z buildu jsem nespouštěl.

## 3. Otevřená rozhodnutí
Všechna jsou v `BLOCKED.md`, první sekce, i s možnostmi a doporučením. Nejdůležitější:
1. vyvážení sklepa (bod 1),
2. z arény sklepa vede cesta jen dolů (bod 2),
3. schopnosti na pravém tlačítku, tedy blok a úskok (bod 3).

## 4. Čeká na ruční test v Play módu
1. **Výběr postavy:** obě třídy myší, rytíř je pomalejší, ale víc vydrží.
2. **Krypty:** jestli každý nepřítel nutí hrát jinak a jestli je poznat, co dělá (štít, natažený luk, zhmotnění ducha, zaříkávání hrobníka).
3. **Kostěný rytíř:** jestli hráč sám pochopí, k čemu je urna.
4. **Runy:** jestli je jejich účinek v boji vidět a jestli je okno runotepce srozumitelné.
5. **Skilly Chůze a Lootění:** jestli rostou přiměřeně rychle.

Nejrychlejší cesta do krypt je porazit Matku pavouků. Zkratka pro testování ve hře není.

## 5. Co může udělat jen Tobias
- Playtest s lidmi podle `docs/playtest.md`.
- Odsouhlasit předběžná čísla (tabulka v `BLOCKED.md`).
- Předělat předběžnou grafiku a vymyslet rytíři jméno.
- Zkontrolovat draft PR a rozhodnout o sloučení (#5, pak #6, pak tenhle).

## 6. Změněné soubory
Proti `feature/cestina-nastaveni-sloupy`:
- **Pravidla (`TFC.Core`):** `DungeonPlan`, `RunState`, `EnemySpawnPlanner`, `ShieldGuard`, `GhostForm`, `ReviveRitual`, `BoneRevival`, `SkillSet`, `LootLuck`, `LootTable`, `Rune`, `RuneEffects`, `Runesmith`, `PlaytestJournal`, `CzechTexts`.
- **Hra:** `BossBrain`, `BoneKnightAI`, mozky šesti nepřátel, `EnemyController`, `DungeonBootstrap`, `GameSession`, `CharacterWindow`, `RunesmithUI`, `ShopUI`, `UiKit`, `HudController`, `VillageBootstrap`.
- **Data:** `Assets/Data/{Characters,Layers,Enemies,Floors,Items,Loot}`, `RuneConfig.asset`, `SkillConfig.asset`, `GameConfig.asset`.
- **Nástroje v editoru:** `ContentTools`, `AssetKit`, `RoomTools`, `ArtTools`; grafika `tools/art/pixelart.js`.
- **Testy:** `CharacterTests`, `CryptAssetTests`, `CryptMechanicsTests`, `RuneTests`, `DataAssetTests` a rozšířené stávající, `BalanceBot`.
- **Dokumenty:** `TODO.md`, `BLOCKED.md`, `PROGRESS.md`, `docs/playtest.md`, `docs/art-brief.md`, `docs/balance-bot-2026-12-22.md`.
