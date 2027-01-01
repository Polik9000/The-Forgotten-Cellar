# Měření botem před plnou hrou (23. 12. 2026)

Výchozí stav, se kterým se budou porovnávat další fáze: jen sklep a krypty (patra 1–8), zloděj a rytíř, stropy skillů na levelu 10.

**Jak se měřilo:** `BalanceBot.Campaign`, seedy 1–6, nejvýš 12 výprav za sebou se stejným postupem. Bot uhýbá střelám, rozběhu psa a nápřahům s reakcí 6 snímků, jí, pije lektvary, nakupuje u Martina a vrací se domů, když má pod 45 % životů a nemá lektvar. Není to člověk: prostor čte přesně, ale nic si neplánuje.

| Třída | Dohráno (patro 8) | V kolikáté výpravě | Matka pavouků poprvé padla |
|---|---|---|---|
| Zloděj | 5 ze 6 | 5.–9. | 2.–6. výprava |
| Rytíř | 5 ze 6 | 4.–6. | 2.–4. výprava |

**Čistý výdělek jedné výpravy v mincích (medián, v závorce rozsah, obě třídy):** do patra 3 asi 10 (2–20), do patra 4–7 asi 21 (15–42), na patro 8 asi 45 (27–59). Podle toho jsou nastavené ceny u specialistů.

**Co z toho plyne**
- Boj na blízko je na levelu 10 už po 2.–4. výpravě a dál neroste. Stropy zvedané u specialistů to spraví a dají mincím smysl.
- Zloděj na začátku umírá hlavně na jed a hada na patrech 2–3 (9 ze 14 smrtí).
- Hodně záleží na zbrani: s elfí čepelí (poškození 5,1) bot hru dohraje, s dýkou (2,5) se většinou vrátí z patra 3–5.

**Nedořešeno**
- Zloděj na seedu 4 hru za 12 výprav nedohrál, elfí čepel mu padla až v jedenácté.
- Rytíř na seedu 4 skončil na patře 8 stavem „stuck“ (bot se zasekl nebo mu vypršel čas). Příčina zatím není známá.
- Jednou při dřívějším běhu spadl bot u schodů na chybějícím objektu. V tomhle měření se to neopakovalo, hlídá to kontrola s popisem v `UseExit`.
