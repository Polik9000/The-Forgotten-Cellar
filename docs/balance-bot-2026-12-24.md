# Závěrečné vyvážení botem (24. 12. 2026)

**Cíl z TODO 32:** každá třída na Medium dohraje bez grindu a stát u bosse nestačí. **Splněno**, tedy pro bota. Jak je hra těžká pro člověka, ukáže až ruční hraní.

`BalanceBot.Campaign`: nejvýš 12 výprav za sebou se stejným postupem, začíná se od nuly. Bot uhýbá, jí, nakupuje, učí se schopnosti a při málo životech jde domů.

## Celá hra

| Třída | Medium: dohráno | Ve které výpravě | Easy | Hard (do 12 výprav) |
|---|---|---|---|---|
| Zloděj | 3 ze 3 | 5, 7, 7 | 2 ze 2 (7, 3) | 0 ze 2, nejdál patro 13 |
| Rytíř | 3 ze 3 | 8, 6, 6 | 2 ze 2 (2, 4) | 0 ze 2, nejdál patro 12 |
| Mág | 3 ze 3 | 12, 8, 12 | 2 ze 2 (2, 1) | 0 ze 2, nejdál patro 13 |
| Lukostřelec | 4 ze 4 | 10, 8, 4, 8 | 2 ze 2 (5, 4) | 0 z 1, nejdál patro 12 |

- Easy se u lukostřelce měřilo ještě se silnějším lovcem (poškození 16, 330 životů), takže teď bude o něco lehčí.
- U lukostřelce na Hard se započítal jen jeden seed, druhý přerušila chyba bota (níž).
- Mág to má na Medium nejtěžší, dvakrát to stihl až v poslední povolené výpravě. Nejčastěji ho zabil arcimág.
- Hard bot za 12 výprav nedohrál ani jednou. Dostal se ale k učiteli nebo k pánovi zla, takže to vypadá na opravdu těžkou, ne nemožnou obtížnost. **Že se dá dohrát, ověřené není.**

## Stát u bosse, nebo uhýbat (Medium)

| Boss | Stojí a bije | Uhýbá |
|---|---|---|
| Matka pavouků (všechny třídy, skilly 3, 4 a 10) | 0 ze 48 | 48 ze 48 |
| Kostěný rytíř (všechny třídy) | 0 ze 16 | 16 ze 16 |
| Učitel: arcimág, velitel, šéf cechu | 0 z 12 | 12 z 12 |
| Učitel: mistr lovec | 0 z 8 | 8 z 8 |
| Pán zla (všechny třídy) | 0 ze 16 | 16 ze 16 |

## Co se změnilo

| Co | Dřív | Teď | Proč |
|---|---|---|---|
| Arcimág / velitel / šéf cechu, životy | 340 / 420 / 430 | 280 / 370 / 380 | v kampani má hráč horší výbavu než v samostatném měření |
| Mistr lovec, životy a poškození | 330 a 14 | 290 a 15 | kratší souboj, ale odstát ho nejde |
| Pán zla, životy a poškození | 400 a 14 | 350 a 13 | |
| Šipky ze zdi | 3,5 | 2,5 | |
| Hlad na patrech 9–13 | až 2,5× | 2,15–2,35× | |
| Kamenný golem | 11 HP, brnění 0,35 | 14 HP, brnění 0,6 | návrat k původním číslům: chyba byla v botovi, který neutekl z dopadu |

**Tři iterace:** 1. šipky, hlad a golem, 2. učitelé a pán zla, 3. mistr lovec. Ve druhé byl lovec s poškozením 16 pro lukostřelce stěna (1 ze 3 dohráno), proto třetí.

## Chyby bota, které měření zkreslovaly
- Nejedl z batohu, takže umíral hlady s jídlem u sebe.
- Neuměl utéct z místa dopadu golema.
- Když propadl pastí o patro níž, hledal schody ze starého patra a test spadl.
