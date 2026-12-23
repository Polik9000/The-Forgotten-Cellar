# Balanční bot, noc 2026-12-22 (surová data)

Výstup PlayMode testu `TFC.Tests.PlayMode.BalanceBot` (`Assets/Tests/PlayMode/BalanceBot.cs`), Unity 6000.3.14f1, batch mód, `Time.captureFramerate = 30`. Časy jsou herní sekundy.
- **Boss fights:** nová hra, jen dýka, bez jídla, skilly nastavené na danou úroveň, start rovnou v aréně (patro 4). `Trade` = stojí u bosse a bije. `Dodge` = při nápřahu bosse ustoupí z dosahu (uhne vždy, dokonaleji než člověk).
- **Floors / Run results:** celá výprava z vesnice (2× chléb), bez cheat-léčení. `Path` = jen místnosti na cestě ke schodům, `All` = všechny místnosti a truhly. Na bossovi taktika `Dodge`.
- Bot s běžnými nepřáteli jen stojí a vyměňuje rány (neuhýbá smečkám, výpadu psa ani jazyku ropuchy), proto jsou výsledky pesimistické. Délky jsou dolní meze (bot nezkoumá ani neváhá).
- Příčina smrti v tabulce je odhad bota (nejbližší nepřítel nebo jed z posledního snímku). Přesnou příčinu teď zapisuje playtest log (`cause=`).

Shrnutí a doporučení: OVERNIGHT-REPORT.md a BLOCKED.md (sekce „Vyvážení“).

Soubor obsahuje čtyři běhy. **Platí běh 4** (úpravy dat, níže). Běhy 1–3 jsou měření před úpravami.

# Běh 4: pomůže lektvar v truhlách, víc mincí nebo víc masa?
Zadání: úpravu nechat, jen když celá výprava projde aspoň u 3 z 5 seedů a boss pořád nejde vyhrát bez uhýbání. Čísla z B3 se neměnila, jen data (`ChestLoot.asset`, `GameConfig.asset`, `DustyPotion.asset`, `Floor1–3.asset`). Zloděj s dýkou projde **všechny místnosti a truhly**. „Uhýbá“ a „stojí“ se týká jen bosse, běžným nepřátelům bot neuhýbá nikdy.

**V datech sklepa nezůstala žádná úprava. Každá zkoušená varianta porušila aspoň jednu podmínku, takže truhly, mince i drop masa jsou jako dřív.**

## Kolo 1: seedy 1–5
| Úprava | uhýbá, skilly 3 / 4 | stojí, skilly 3 / 4 |
|---|---|---|
| beze změny | 0/5, 0/5 | 0/5, 0/5 |
| 20 startovních mincí | 0/5, 0/5 | 0/5, 0/5 |
| maso padá dvakrát častěji (50 %) | 0/5, 0/5 | 0/5, 0/5 |
| lektvar léčí 10 | 3/5, 3/5 | **1/5** |
| lektvar léčí 10, 20 mincí | 4/5, 4/5 | **1/5** |
| dvakrát lektvar 10, 20 mincí | 5/5, 5/5 | **1/5** |
| lektvar 8, 20 mincí | 4/5, 4/5 | **1/5** |
| lektvar 7, 20 mincí | 3/5, 4/5 | 0/5, 0/5 |
| lektvar 6, 20 mincí | 2/5, 4/5 | 0/5, 0/5 |
| lektvar 5, 20 mincí | 1/5, 2/5 | 0/5, 0/5 |
| lektvar 5, 6, 7 nebo 8, 10 mincí | 1/5, 1/5 | 0/5, 0/5 |
| lektvar 9, 10 mincí | 1/5, 2/5 | **1/5** |

„Lektvar“ je nový Zaprášený lektvar v poolu truhel, který má stejnou váhu jako suchar, čepice a kalhoty.

## Kolo 2: ověření na nových seedech 6–15
Varianta „lektvar 7, 20 mincí“ byla vybraná z 14 zkoušených na stejných pěti seedech, proto jsem ji ověřil na jiných.

| Úprava | uhýbá, skilly 3 / 4 | stojí, skilly 3 / 4 |
|---|---|---|
| beze změny | 0/10, 1/10 | 0/10, 0/10 |
| lektvar 7, 20 mincí | 10/10, 10/10 | **3/10, 3/10** |

Podmínka tedy neplatila: kdo si k bossovi donese aspoň 4 lektvary, vyhraje i bez uhýbání (11 z 12 takových výprav, s 0–3 lektvary 0 z 38).

## Kolo 3: vzácnější lektvar, seedy 1–15
| Úprava | uhýbá, skilly 3 / 4 | z toho seedy 1–5 | stojí, skilly 3 / 4 |
|---|---|---|---|
| lektvar 7, dvakrát suchar, 20 mincí | 9/15, 11/15 | 2/5, 3/5 | 0/15, 0/15 |
| lektvar 8, dvakrát suchar, 20 mincí | 10/15, 12/15 | 2/5, 3/5 | **1/15, 1/15** |
| lektvar 7, dvakrát suchar, 20 mincí, truhly 3/3/3 | 13/15, 14/15 | 4/5, 4/5 | **2/15, 3/15** |

Truhly 3/3/3 znamenají o jednu truhlu víc na patrech 1 a 2 (jinak 2/2/3). Výpravy totiž umírají na patře 2 bez jediného nalezeného lektvaru.

## Další měření (finální kód před runami, seedy 1–5)
- **Matka pavouků, jen dýka:** uhýbá 15/15, stojí 0/15, stojí a má 1–3 léčivé lektvary 0/30.
- **Kostěný rytíř, elfí výbava, skilly 6:** uhýbá 5/5, stojí 0/5.
- **Elfí krypty od patra 5 po bosse:** s věcmi nalezenými ve sklepě (skilly 5) 1/5, s nakoupenou vesnickou výbavou (skilly 8) 5/5. Od té doby truhly krypt dávají víc jídla a lektvarů a navíc runy, takže teď by měly být spíš o něco lehčí. Znovu změřené to není.

## Co z toho plyne
- Startovní mince nesmí dosáhnout 25. Za 25 si hráč koupí vestu s obranou 2, a s výbavou Stealth by pak bosse nejspíš odstál (odhad z čísel, neměřeno).
- Větší drop masa nepomohl: v takhle krátkých výpravách bota hlad nezabíjí.

Běhy 1–3 (před rozšířením): platí z nich běh 3 (po opravě pohybu nepřátel, commit `ba8a8f5`). Běhy 1 a 2 jsou starší: nepřátelé se v nich sekali o rohy překážek, takže boj byl lehčí, než měl být. Rozdíly mezi 1 a 2 jsou šum z fyziky a časování (boss s uhýbáním 4/5 vs. 5/5).

# Shrnutí běhu 3
| Souboj s bossem (5 seedů) | uhýbá | jen stojí a bije |
|---|---|---|
| skilly 3 | 5/5, medián 39 s | 0/5, smrt za 9 s |
| skilly 4 | 5/5, medián 38 s | 0/5, smrt za 9 s |
| skilly 10 | 5/5, medián 34 s | 0/5, smrt za 12 s |

Bot reaguje na nápřah okamžitě, proto z boje vychází skoro bez zranění; člověk ne. **Celá výprava:** 2 výhry z 20 (jen rovnou cestou ke schodům, seed 4). Ostatní smrti jsou na patrech 2–3, nejčastěji jed a ropucha.

**Co by pomohlo** (zkoušeno dočasnou změnou dat, 5 seedů × rovnou ke schodům / všechny místnosti × skilly 1 a 4 = 20 výprav na variantu, ještě před úpravou odstupu bosse; součet = kolik pater bot celkem došel):

| Varianta | výhry | součet pater |
|---|---|---|
| beze změny | 0 z 20 | 49 |
| lektvar léčení v truhlách | 0 z 20 | 53 |
| obrana 2 u čepice a kalhot Stealth (teď 1) | 2 z 20 | 51 |
| obojí | 1 z 20 | 55 |

Na 5 seedech jsou to spíš náznaky než důkaz. Žádná z variant v hře není, rozhodnutí je v BLOCKED.md.

# Běh 3 (platí)
## BalanceBot 2026-12-22 07:25

### Boss fights

| melee | defense | tactic | seed | result | fight_s | hp_left | eggs_hatched | hits_taken |
|---|---|---|---|---|---|---|---|---|
| 3 | 3 | Trade | 1 | death | 9.4 | 0.0/22 | 0 | 4 |
| 3 | 3 | Trade | 2 | death | 9.5 | 0.0/22 | 0 | 4 |
| 3 | 3 | Trade | 3 | death | 9.4 | 0.0/22 | 0 | 4 |
| 3 | 3 | Trade | 4 | death | 9.5 | 0.0/22 | 0 | 4 |
| 3 | 3 | Trade | 5 | death | 9.4 | 0.0/22 | 0 | 4 |
| 3 | 3 | Dodge | 1 | win | 38.8 | 22.0/22 | 0 | 0 |
| 3 | 3 | Dodge | 2 | win | 39.7 | 22.0/22 | 0 | 0 |
| 3 | 3 | Dodge | 3 | win | 39.2 | 22.0/22 | 0 | 0 |
| 3 | 3 | Dodge | 4 | win | 39.1 | 21.0/22 | 1 | 1 |
| 3 | 3 | Dodge | 5 | win | 39.5 | 21.0/22 | 1 | 1 |
| 4 | 4 | Trade | 1 | death | 9.4 | 0.0/23 | 0 | 4 |
| 4 | 4 | Trade | 2 | death | 9.4 | 0.0/23 | 0 | 4 |
| 4 | 4 | Trade | 3 | death | 9.4 | 0.0/23 | 0 | 4 |
| 4 | 4 | Trade | 4 | death | 9.4 | 0.0/23 | 0 | 4 |
| 4 | 4 | Trade | 5 | death | 9.4 | 0.0/23 | 0 | 4 |
| 4 | 4 | Dodge | 1 | win | 37.5 | 23.0/23 | 0 | 0 |
| 4 | 4 | Dodge | 2 | win | 38.8 | 23.0/23 | 0 | 0 |
| 4 | 4 | Dodge | 3 | win | 37.9 | 23.0/23 | 0 | 0 |
| 4 | 4 | Dodge | 4 | win | 37.4 | 23.0/23 | 0 | 0 |
| 4 | 4 | Dodge | 5 | win | 37.5 | 22.0/23 | 1 | 1 |
| 10 | 10 | Trade | 1 | death | 12.1 | 0.0/29 | 0 | 5 |
| 10 | 10 | Trade | 2 | death | 12.1 | 0.0/29 | 0 | 5 |
| 10 | 10 | Trade | 3 | death | 12.1 | 0.0/29 | 0 | 5 |
| 10 | 10 | Trade | 4 | death | 12.1 | 0.0/29 | 0 | 5 |
| 10 | 10 | Trade | 5 | death | 12.1 | 0.0/29 | 0 | 5 |
| 10 | 10 | Dodge | 1 | win | 32.6 | 29.0/29 | 0 | 0 |
| 10 | 10 | Dodge | 2 | win | 34.0 | 29.0/29 | 0 | 0 |
| 10 | 10 | Dodge | 3 | win | 33.5 | 29.0/29 | 0 | 0 |
| 10 | 10 | Dodge | 4 | win | 32.6 | 29.0/29 | 0 | 0 |
| 10 | 10 | Dodge | 5 | win | 34.0 | 28.0/29 | 1 | 1 |

### Floors (Path)

| seed | melee | floor | floor_s | hp_end | kills | chests |
|---|---|---|---|---|---|---|
| 1 | 3 | 1 | 14.4 | 19.0 | 3 | 0 |
| 1 | 3 | 2 | 17.5 | 0.0 | 2 | 1 |
| 1 | 4 | 1 | 14.4 | 20.0 | 3 | 0 |
| 1 | 4 | 2 | 18.5 | 0.0 | 3 | 1 |
| 2 | 3 | 1 | 12.8 | 15.0 | 7 | 0 |
| 2 | 3 | 2 | 11.6 | 7.4 | 2 | 1 |
| 2 | 3 | 3 | 9.9 | 0.0 | 3 | 1 |
| 2 | 4 | 1 | 13.0 | 17.0 | 7 | 0 |
| 2 | 4 | 2 | 11.6 | 9.4 | 2 | 1 |
| 2 | 4 | 3 | 11.3 | 0.0 | 3 | 1 |
| 3 | 3 | 1 | 20.5 | 11.0 | 8 | 1 |
| 3 | 3 | 2 | 10.0 | 0.0 | 4 | 0 |
| 3 | 4 | 1 | 20.5 | 12.0 | 8 | 1 |
| 3 | 4 | 2 | 11.0 | 0.0 | 4 | 0 |
| 4 | 3 | 1 | 9.5 | 19.0 | 4 | 1 |
| 4 | 3 | 2 | 10.5 | 19.0 | 0 | 1 |
| 4 | 3 | 3 | 28.4 | 0.3 | 6 | 2 |
| 4 | 3 | 4 | 36.5 | 0.3 | 0 | 0 |
| 4 | 4 | 1 | 9.5 | 20.0 | 4 | 1 |
| 4 | 4 | 2 | 10.5 | 20.0 | 0 | 1 |
| 4 | 4 | 3 | 28.9 | 1.3 | 6 | 2 |
| 4 | 4 | 4 | 34.8 | 1.3 | 0 | 0 |
| 5 | 3 | 1 | 9.6 | 20.0 | 3 | 0 |
| 5 | 3 | 2 | 17.1 | 9.2 | 6 | 1 |
| 5 | 3 | 3 | 6.1 | 0.0 | 4 | 0 |
| 5 | 4 | 1 | 9.6 | 21.0 | 3 | 0 |
| 5 | 4 | 2 | 16.5 | 10.2 | 6 | 1 |
| 5 | 4 | 3 | 6.1 | 0.0 | 4 | 0 |

### Run results (Path)

| seed | melee | result | floors | total_s | death_cause | boss_s |
|---|---|---|---|---|---|---|
| 1 | 3 | death | 2 | 32.0 | rat | 0.0 |
| 1 | 4 | death | 2 | 32.9 | rat | 0.0 |
| 2 | 3 | death | 3 | 34.3 | toad | 0.0 |
| 2 | 4 | death | 3 | 35.9 | toad | 0.0 |
| 3 | 3 | death | 2 | 30.5 | poison | 0.0 |
| 3 | 4 | death | 2 | 31.5 | poison | 0.0 |
| 4 | 3 | win | 4 | 87.2 | none | 36.5 |
| 4 | 4 | win | 4 | 86.2 | none | 34.8 |
| 5 | 3 | death | 3 | 32.8 | toad | 0.0 |
| 5 | 4 | death | 3 | 32.2 | toad | 0.0 |

### Floors (All)

| seed | melee | floor | floor_s | hp_end | kills | chests |
|---|---|---|---|---|---|---|
| 1 | 3 | 1 | 51.9 | 15.0 | 8 | 2 |
| 1 | 3 | 2 | 18.5 | 0.0 | 3 | 1 |
| 1 | 4 | 1 | 51.9 | 16.0 | 8 | 2 |
| 1 | 4 | 2 | 20.6 | 0.0 | 5 | 1 |
| 2 | 3 | 1 | 51.9 | 16.0 | 8 | 2 |
| 2 | 3 | 2 | 34.0 | 0.0 | 8 | 2 |
| 2 | 4 | 1 | 52.6 | 17.0 | 8 | 2 |
| 2 | 4 | 2 | 34.1 | 0.8 | 8 | 2 |
| 2 | 4 | 3 | 0.8 | 0.0 | 0 | 0 |
| 3 | 3 | 1 | 26.1 | 11.0 | 8 | 2 |
| 3 | 3 | 2 | 21.7 | 0.0 | 5 | 2 |
| 3 | 4 | 1 | 26.1 | 12.0 | 8 | 2 |
| 3 | 4 | 2 | 21.7 | 0.0 | 5 | 2 |
| 4 | 3 | 1 | 28.7 | 13.0 | 9 | 2 |
| 4 | 3 | 2 | 28.3 | 5.2 | 9 | 2 |
| 4 | 3 | 3 | 11.3 | 0.0 | 2 | 1 |
| 4 | 4 | 1 | 28.9 | 14.0 | 9 | 2 |
| 4 | 4 | 2 | 28.4 | 6.2 | 9 | 2 |
| 4 | 4 | 3 | 21.3 | 0.0 | 3 | 1 |
| 5 | 3 | 1 | 37.2 | 11.0 | 9 | 2 |
| 5 | 3 | 2 | 28.4 | 0.0 | 8 | 2 |
| 5 | 4 | 1 | 37.2 | 12.0 | 9 | 2 |
| 5 | 4 | 2 | 29.4 | 0.0 | 8 | 2 |

### Run results (All)

| seed | melee | result | floors | total_s | death_cause | boss_s |
|---|---|---|---|---|---|---|
| 1 | 3 | death | 2 | 70.4 | rat | 0.0 |
| 1 | 4 | death | 2 | 72.5 | snake | 0.0 |
| 2 | 3 | death | 2 | 85.9 | poison | 0.0 |
| 2 | 4 | death | 3 | 87.5 | poison | 0.0 |
| 3 | 3 | death | 2 | 47.8 | poison | 0.0 |
| 3 | 4 | death | 2 | 47.8 | poison | 0.0 |
| 4 | 3 | death | 3 | 68.3 | toad | 0.0 |
| 4 | 4 | death | 3 | 78.5 | toad | 0.0 |
| 5 | 3 | death | 2 | 65.6 | poison | 0.0 |
| 5 | 4 | death | 2 | 66.6 | poison | 0.0 |

# Běh 1 (worktree)
## BalanceBot 2026-12-22 00:29

### Boss fights

| melee | defense | tactic | seed | result | fight_s | hp_left | eggs_hatched | hits_taken |
|---|---|---|---|---|---|---|---|---|
| 3 | 3 | Trade | 1 | death | 9.4 | 0.0/22 | 0 | 4 |
| 3 | 3 | Trade | 2 | death | 9.5 | 0.0/22 | 0 | 4 |
| 3 | 3 | Trade | 3 | death | 9.4 | 0.0/22 | 0 | 4 |
| 3 | 3 | Trade | 4 | death | 9.5 | 0.0/22 | 0 | 4 |
| 3 | 3 | Trade | 5 | death | 9.4 | 0.0/22 | 0 | 4 |
| 3 | 3 | Dodge | 1 | death | 41.1 | 0.0/22 | 2 | 5 |
| 3 | 3 | Dodge | 2 | win | 40.5 | 10.0/22 | 0 | 2 |
| 3 | 3 | Dodge | 3 | win | 39.5 | 21.0/22 | 1 | 1 |
| 3 | 3 | Dodge | 4 | win | 42.5 | 10.0/22 | 0 | 2 |
| 3 | 3 | Dodge | 5 | win | 42.6 | 3.0/22 | 1 | 4 |
| 4 | 4 | Trade | 1 | death | 9.4 | 0.0/23 | 0 | 4 |
| 4 | 4 | Trade | 2 | death | 9.5 | 0.0/23 | 0 | 4 |
| 4 | 4 | Trade | 3 | death | 9.4 | 0.0/23 | 0 | 4 |
| 4 | 4 | Trade | 4 | death | 9.5 | 0.0/23 | 0 | 4 |
| 4 | 4 | Trade | 5 | death | 9.4 | 0.0/23 | 0 | 4 |
| 4 | 4 | Dodge | 1 | win | 40.4 | 4.0/23 | 2 | 4 |
| 4 | 4 | Dodge | 2 | win | 39.6 | 11.0/23 | 0 | 2 |
| 4 | 4 | Dodge | 3 | win | 38.8 | 22.0/23 | 1 | 1 |
| 4 | 4 | Dodge | 4 | win | 40.7 | 11.0/23 | 0 | 2 |
| 4 | 4 | Dodge | 5 | death | 41.0 | 0.0/23 | 1 | 5 |
| 10 | 10 | Trade | 1 | death | 12.1 | 0.0/29 | 0 | 5 |
| 10 | 10 | Trade | 2 | death | 12.1 | 0.0/29 | 0 | 5 |
| 10 | 10 | Trade | 3 | death | 12.1 | 0.0/29 | 0 | 5 |
| 10 | 10 | Trade | 4 | death | 12.1 | 0.0/29 | 0 | 5 |
| 10 | 10 | Trade | 5 | death | 12.1 | 0.0/29 | 0 | 5 |
| 10 | 10 | Dodge | 1 | win | 34.1 | 17.0/29 | 0 | 2 |
| 10 | 10 | Dodge | 2 | win | 34.5 | 23.0/29 | 0 | 1 |
| 10 | 10 | Dodge | 3 | win | 33.9 | 28.0/29 | 1 | 1 |
| 10 | 10 | Dodge | 4 | win | 36.3 | 17.0/29 | 0 | 2 |
| 10 | 10 | Dodge | 5 | win | 36.2 | 16.0/29 | 1 | 3 |

### Floors (Path)

| seed | melee | floor | floor_s | hp_end | kills | chests |
|---|---|---|---|---|---|---|
| 1 | 3 | 1 | 14.7 | 19.0 | 3 | 0 |
| 1 | 3 | 2 | 19.5 | 0.0 | 5 | 1 |
| 1 | 4 | 1 | 14.6 | 20.0 | 3 | 0 |
| 1 | 4 | 2 | 19.5 | 0.0 | 5 | 1 |
| 2 | 3 | 1 | 12.6 | 16.0 | 7 | 0 |
| 2 | 3 | 2 | 11.5 | 8.4 | 2 | 1 |
| 2 | 3 | 3 | 9.9 | 0.0 | 3 | 1 |
| 2 | 4 | 1 | 12.6 | 17.0 | 7 | 0 |
| 2 | 4 | 2 | 11.5 | 9.4 | 2 | 1 |
| 2 | 4 | 3 | 13.0 | 0.0 | 4 | 1 |
| 3 | 3 | 1 | 17.7 | 18.0 | 8 | 1 |
| 3 | 3 | 2 | 23.6 | 0.0 | 6 | 0 |
| 3 | 4 | 1 | 17.7 | 19.0 | 8 | 1 |
| 3 | 4 | 2 | 23.9 | 0.0 | 6 | 0 |
| 4 | 3 | 1 | 8.7 | 20.0 | 4 | 1 |
| 4 | 3 | 2 | 10.5 | 20.0 | 0 | 1 |
| 4 | 3 | 3 | 27.5 | 1.3 | 6 | 2 |
| 4 | 3 | 4 | 12.1 | 0.0 | 0 | 0 |
| 4 | 4 | 1 | 8.6 | 21.0 | 4 | 1 |
| 4 | 4 | 2 | 10.5 | 21.0 | 0 | 1 |
| 4 | 4 | 3 | 27.5 | 2.3 | 6 | 2 |
| 4 | 4 | 4 | 12.1 | 0.0 | 0 | 0 |
| 5 | 3 | 1 | 9.6 | 20.0 | 3 | 0 |
| 5 | 3 | 2 | 15.4 | 11.6 | 6 | 1 |
| 5 | 3 | 3 | 8.0 | 0.0 | 4 | 0 |
| 5 | 4 | 1 | 9.6 | 21.0 | 3 | 0 |
| 5 | 4 | 2 | 15.5 | 12.6 | 6 | 1 |
| 5 | 4 | 3 | 8.0 | 0.0 | 4 | 0 |

### Run results (Path)

| seed | melee | result | floors | total_s | death_cause | boss_s |
|---|---|---|---|---|---|---|
| 1 | 3 | death | 2 | 34.2 | snake | 0.0 |
| 1 | 4 | death | 2 | 34.1 | snake | 0.0 |
| 2 | 3 | death | 3 | 34.0 | toad | 0.0 |
| 2 | 4 | death | 3 | 37.1 | toad | 0.0 |
| 3 | 3 | death | 2 | 41.3 | poison | 0.0 |
| 3 | 4 | death | 2 | 41.7 | poison+dog | 0.0 |
| 4 | 3 | death | 4 | 58.7 | mother_of_spiders | 12.1 |
| 4 | 4 | death | 4 | 58.6 | mother_of_spiders | 12.1 |
| 5 | 3 | death | 3 | 33.0 | toad | 0.0 |
| 5 | 4 | death | 3 | 33.1 | toad | 0.0 |

### Floors (All)

| seed | melee | floor | floor_s | hp_end | kills | chests |
|---|---|---|---|---|---|---|
| 1 | 3 | 1 | 52.1 | 13.0 | 8 | 2 |
| 1 | 3 | 2 | 17.0 | 0.0 | 2 | 1 |
| 1 | 4 | 1 | 52.1 | 14.0 | 8 | 2 |
| 1 | 4 | 2 | 18.0 | 0.0 | 4 | 1 |
| 2 | 3 | 1 | 51.5 | 16.0 | 8 | 2 |
| 2 | 3 | 2 | 33.3 | 0.0 | 8 | 2 |
| 2 | 4 | 1 | 51.5 | 17.0 | 8 | 2 |
| 2 | 4 | 2 | 33.4 | 0.8 | 8 | 2 |
| 2 | 4 | 3 | 0.8 | 0.0 | 0 | 0 |
| 3 | 3 | 1 | 23.4 | 18.0 | 8 | 2 |
| 3 | 3 | 2 | 36.1 | 0.0 | 7 | 2 |
| 3 | 4 | 1 | 23.3 | 19.0 | 8 | 2 |
| 3 | 4 | 2 | 37.1 | 0.0 | 8 | 2 |
| 4 | 3 | 1 | 26.7 | 16.0 | 9 | 2 |
| 4 | 3 | 2 | 29.0 | 10.2 | 9 | 2 |
| 4 | 3 | 3 | 25.1 | 0.0 | 5 | 1 |
| 4 | 4 | 1 | 26.7 | 17.0 | 9 | 2 |
| 4 | 4 | 2 | 29.0 | 11.2 | 9 | 2 |
| 4 | 4 | 3 | 25.1 | 0.0 | 5 | 1 |
| 5 | 3 | 1 | 35.9 | 15.0 | 9 | 2 |
| 5 | 3 | 2 | 33.2 | 0.0 | 8 | 2 |
| 5 | 4 | 1 | 35.9 | 16.0 | 9 | 2 |
| 5 | 4 | 2 | 46.5 | 0.0 | 9 | 2 |

### Run results (All)

| seed | melee | result | floors | total_s | death_cause | boss_s |
|---|---|---|---|---|---|---|
| 1 | 3 | death | 2 | 69.1 | rat | 0.0 |
| 1 | 4 | death | 2 | 70.1 | bat | 0.0 |
| 2 | 3 | death | 2 | 84.9 | poison | 0.0 |
| 2 | 4 | death | 3 | 85.7 | poison | 0.0 |
| 3 | 3 | death | 2 | 59.4 | poison+snake | 0.0 |
| 3 | 4 | death | 2 | 60.4 | poison+dog | 0.0 |
| 4 | 3 | death | 3 | 80.8 | toad | 0.0 |
| 4 | 4 | death | 3 | 80.8 | toad | 0.0 |
| 5 | 3 | death | 2 | 69.1 | dog | 0.0 |
| 5 | 4 | death | 2 | 82.3 | bat | 0.0 |


# Běh 2 (finální větev, platí)

## BalanceBot (finální větev) 2026-12-22 00:36

### Boss fights

| melee | defense | tactic | seed | result | fight_s | hp_left | eggs_hatched | hits_taken |
|---|---|---|---|---|---|---|---|---|
| 3 | 3 | Trade | 1 | death | 9.4 | 0.0/22 | 0 | 4 |
| 3 | 3 | Trade | 2 | death | 9.4 | 0.0/22 | 0 | 4 |
| 3 | 3 | Trade | 3 | death | 9.4 | 0.0/22 | 0 | 4 |
| 3 | 3 | Trade | 4 | death | 9.4 | 0.0/22 | 0 | 4 |
| 3 | 3 | Trade | 5 | death | 9.4 | 0.0/22 | 0 | 4 |
| 3 | 3 | Dodge | 1 | win | 39.7 | 10.0/22 | 0 | 2 |
| 3 | 3 | Dodge | 2 | win | 40.6 | 10.0/22 | 0 | 2 |
| 3 | 3 | Dodge | 3 | win | 39.6 | 21.0/22 | 1 | 1 |
| 3 | 3 | Dodge | 4 | win | 42.5 | 10.0/22 | 0 | 2 |
| 3 | 3 | Dodge | 5 | win | 42.3 | 3.0/22 | 1 | 4 |
| 4 | 4 | Trade | 1 | death | 9.4 | 0.0/23 | 0 | 4 |
| 4 | 4 | Trade | 2 | death | 9.5 | 0.0/23 | 0 | 4 |
| 4 | 4 | Trade | 3 | death | 9.5 | 0.0/23 | 0 | 4 |
| 4 | 4 | Trade | 4 | death | 9.4 | 0.0/23 | 0 | 4 |
| 4 | 4 | Trade | 5 | death | 9.5 | 0.0/23 | 0 | 4 |
| 4 | 4 | Dodge | 1 | win | 40.4 | 4.0/23 | 2 | 4 |
| 4 | 4 | Dodge | 2 | win | 39.7 | 11.0/23 | 0 | 2 |
| 4 | 4 | Dodge | 3 | win | 38.7 | 22.0/23 | 1 | 1 |
| 4 | 4 | Dodge | 4 | win | 40.7 | 11.0/23 | 0 | 2 |
| 4 | 4 | Dodge | 5 | win | 41.5 | 4.0/23 | 1 | 4 |
| 10 | 10 | Trade | 1 | death | 12.1 | 0.0/29 | 0 | 5 |
| 10 | 10 | Trade | 2 | death | 12.1 | 0.0/29 | 0 | 5 |
| 10 | 10 | Trade | 3 | death | 12.1 | 0.0/29 | 0 | 5 |
| 10 | 10 | Trade | 4 | death | 12.1 | 0.0/29 | 0 | 5 |
| 10 | 10 | Trade | 5 | death | 12.1 | 0.0/29 | 0 | 5 |
| 10 | 10 | Dodge | 1 | win | 34.1 | 17.0/29 | 0 | 2 |
| 10 | 10 | Dodge | 2 | win | 34.7 | 23.0/29 | 0 | 1 |
| 10 | 10 | Dodge | 3 | win | 34.0 | 28.0/29 | 1 | 1 |
| 10 | 10 | Dodge | 4 | win | 36.3 | 17.0/29 | 0 | 2 |
| 10 | 10 | Dodge | 5 | win | 36.2 | 16.0/29 | 1 | 3 |

### Floors (Path)

| seed | melee | floor | floor_s | hp_end | kills | chests |
|---|---|---|---|---|---|---|
| 1 | 3 | 1 | 14.7 | 19.0 | 3 | 0 |
| 1 | 3 | 2 | 19.5 | 0.0 | 5 | 1 |
| 1 | 4 | 1 | 14.6 | 20.0 | 3 | 0 |
| 1 | 4 | 2 | 19.5 | 0.0 | 5 | 1 |
| 2 | 3 | 1 | 12.8 | 16.0 | 7 | 0 |
| 2 | 3 | 2 | 11.6 | 8.4 | 2 | 1 |
| 2 | 3 | 3 | 9.9 | 0.0 | 3 | 1 |
| 2 | 4 | 1 | 12.6 | 17.0 | 7 | 0 |
| 2 | 4 | 2 | 11.5 | 9.4 | 2 | 1 |
| 2 | 4 | 3 | 13.0 | 0.0 | 4 | 1 |
| 3 | 3 | 1 | 17.7 | 18.0 | 8 | 1 |
| 3 | 3 | 2 | 23.3 | 0.0 | 6 | 0 |
| 3 | 4 | 1 | 17.7 | 19.0 | 8 | 1 |
| 3 | 4 | 2 | 24.4 | 0.0 | 6 | 0 |
| 4 | 3 | 1 | 8.7 | 20.0 | 4 | 1 |
| 4 | 3 | 2 | 10.5 | 20.0 | 0 | 1 |
| 4 | 3 | 3 | 27.6 | 2.3 | 6 | 2 |
| 4 | 3 | 4 | 12.1 | 0.0 | 0 | 0 |
| 4 | 4 | 1 | 8.7 | 21.0 | 4 | 1 |
| 4 | 4 | 2 | 10.5 | 21.0 | 0 | 1 |
| 4 | 4 | 3 | 27.6 | 3.3 | 6 | 2 |
| 4 | 4 | 4 | 12.1 | 0.0 | 0 | 0 |
| 5 | 3 | 1 | 9.6 | 20.0 | 3 | 0 |
| 5 | 3 | 2 | 15.5 | 11.6 | 6 | 1 |
| 5 | 3 | 3 | 8.0 | 0.0 | 4 | 0 |
| 5 | 4 | 1 | 9.6 | 21.0 | 3 | 0 |
| 5 | 4 | 2 | 15.5 | 12.6 | 6 | 1 |
| 5 | 4 | 3 | 8.0 | 0.0 | 4 | 0 |

### Run results (Path)

| seed | melee | result | floors | total_s | death_cause | boss_s |
|---|---|---|---|---|---|---|
| 1 | 3 | death | 2 | 34.1 | snake | 0.0 |
| 1 | 4 | death | 2 | 34.1 | snake | 0.0 |
| 2 | 3 | death | 3 | 34.3 | toad | 0.0 |
| 2 | 4 | death | 3 | 37.1 | toad | 0.0 |
| 3 | 3 | death | 2 | 41.1 | snake | 0.0 |
| 3 | 4 | death | 2 | 42.1 | poison+snake | 0.0 |
| 4 | 3 | death | 4 | 58.9 | mother_of_spiders | 12.1 |
| 4 | 4 | death | 4 | 58.9 | mother_of_spiders | 12.1 |
| 5 | 3 | death | 3 | 33.0 | toad | 0.0 |
| 5 | 4 | death | 3 | 33.0 | toad | 0.0 |

### Floors (All)

| seed | melee | floor | floor_s | hp_end | kills | chests |
|---|---|---|---|---|---|---|
| 1 | 3 | 1 | 52.1 | 13.0 | 8 | 2 |
| 1 | 3 | 2 | 16.9 | 0.0 | 2 | 1 |
| 1 | 4 | 1 | 52.1 | 14.0 | 8 | 2 |
| 1 | 4 | 2 | 17.9 | 0.0 | 4 | 1 |
| 2 | 3 | 1 | 51.4 | 16.0 | 8 | 2 |
| 2 | 3 | 2 | 33.4 | 0.0 | 8 | 2 |
| 2 | 4 | 1 | 51.4 | 17.0 | 8 | 2 |
| 2 | 4 | 2 | 33.4 | 0.8 | 8 | 2 |
| 2 | 4 | 3 | 0.8 | 0.0 | 0 | 0 |
| 3 | 3 | 1 | 23.3 | 18.0 | 8 | 2 |
| 3 | 3 | 2 | 36.1 | 0.0 | 7 | 2 |
| 3 | 4 | 1 | 23.3 | 19.0 | 8 | 2 |
| 3 | 4 | 2 | 37.1 | 0.0 | 8 | 2 |
| 4 | 3 | 1 | 26.7 | 16.0 | 9 | 2 |
| 4 | 3 | 2 | 28.7 | 10.2 | 9 | 2 |
| 4 | 3 | 3 | 26.6 | 0.0 | 5 | 1 |
| 4 | 4 | 1 | 26.7 | 17.0 | 9 | 2 |
| 4 | 4 | 2 | 28.7 | 11.2 | 9 | 2 |
| 4 | 4 | 3 | 26.6 | 0.0 | 5 | 1 |
| 5 | 3 | 1 | 36.8 | 15.0 | 9 | 2 |
| 5 | 3 | 2 | 33.2 | 0.0 | 8 | 2 |
| 5 | 4 | 1 | 36.8 | 16.0 | 9 | 2 |
| 5 | 4 | 2 | 46.4 | 0.0 | 9 | 2 |

### Run results (All)

| seed | melee | result | floors | total_s | death_cause | boss_s |
|---|---|---|---|---|---|---|
| 1 | 3 | death | 2 | 69.1 | rat | 0.0 |
| 1 | 4 | death | 2 | 70.1 | bat | 0.0 |
| 2 | 3 | death | 2 | 84.8 | poison | 0.0 |
| 2 | 4 | death | 3 | 85.6 | poison | 0.0 |
| 3 | 3 | death | 2 | 59.4 | poison+snake | 0.0 |
| 3 | 4 | death | 2 | 60.4 | poison+dog | 0.0 |
| 4 | 3 | death | 3 | 82.1 | toad | 0.0 |
| 4 | 4 | death | 3 | 82.1 | toad | 0.0 |
| 5 | 3 | death | 2 | 70.0 | dog | 0.0 |
| 5 | 4 | death | 2 | 83.2 | bat | 0.0 |
