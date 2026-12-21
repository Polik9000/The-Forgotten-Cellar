# Balanční bot, noc 2026-12-22 (surová data)

Výstup PlayMode testu `TFC.Tests.PlayMode.BalanceBot` (`Assets/Tests/PlayMode/BalanceBot.cs`), Unity 6000.3.14f1, batch mód, `Time.captureFramerate = 30`. Časy jsou herní sekundy.
- **Boss fights:** nová hra, jen dýka, bez jídla, skilly nastavené na danou úroveň, start rovnou v aréně (patro 4). `Trade` = stojí u bosse a bije. `Dodge` = při nápřahu bosse ustoupí z dosahu (uhne vždy, dokonaleji než člověk).
- **Floors / Run results:** celá výprava z vesnice (2× chléb), bez cheat-léčení. `Path` = jen místnosti na cestě ke schodům, `All` = všechny místnosti a truhly. Na bossovi taktika `Dodge`.
- Bot s běžnými nepřáteli jen stojí a vyměňuje rány (neuhýbá smečkám, výpadu psa ani jazyku ropuchy), proto jsou výsledky pesimistické. Délky jsou dolní meze (bot nezkoumá ani neváhá).
- Příčina smrti v tabulce je odhad bota (nejbližší nepřítel nebo jed z posledního snímku). Přesnou příčinu teď zapisuje playtest log (`cause=`).

Shrnutí a doporučení: OVERNIGHT-REPORT.md a BLOCKED.md (sekce „Vyvážení“).

Soubor obsahuje dva běhy: **běh 1** ve worktree (před sloučením s logem a zvukem) a **běh 2** na finální větvi `overnight/2026-12-21`, který platí. Rozdíly mezi nimi jsou šum z fyziky a časování (boss s uhýbáním 4/5 vs. 5/5).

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
