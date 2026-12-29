# Těžší hra: měření botem (27. 12. 2026, issue #9)

**Cíl:** Lehká 6–8 výprav, Střední 12–15, Těžká 20 a víc. Vylepšení ve vesnici musí rozhodovat a stát u bosse nesmí stačit.
**Výsledek:** splněno pro zkušeného bota. Člověk hraje jinak, takže konečná čísla určí hraní.

Každé číslo je jedna celá hra od nuly (`BalanceBot.Campaign`), tedy ve které výpravě bot porazil pána zla.

| Třída | Střední | Těžká | Lehká |
|---|---|---|---|
| Rytíř | 16, 17 | 28, 20 | 9, 2, 6 |
| Mág | 14, 13, 13 | 15, 19 | 9, 7, 10 |
| Lukostřelec | 15, 13, 15 | 20, 21 | 4, 2, 5 |
| Zloděj | 15, 16 | 19, 26 | 3, 5, 4 |
| **Průměr** | **14,7** | **21** | **5,5** |

- Dvě hry na Střední chybí: bot v chodbě donekonečna couval před ropuchou. Chyba bota, opraveno.
- Lehká na jiných kobkách a s nepatrně těžšími čísly (nepřátelé 0,90, bossové 0,86) vyšla na 4–12, průměr 8,3. Dohromady 6,9. Jednotlivé hry se hodně liší podle štěstí na kobku.
- Předvolby Mírnější a Ostřejší se samostatně neměřily, leží mezi změřenými hodnotami.

## Kdy poprvé padnou bossové (Střední)

| Boss | Cíl | Změřeno |
|---|---|---|
| Matka pavouků | 3.–4. | 2.–4. |
| Kostěný rytíř | 6.–7. | 2.–11., nejčastěji 3.–5. |
| Učitel | 9.–11. | 5.–15. |
| Pán zla | 12.–15. | 13.–17. |

První dva bossové padají dřív, než byl cíl. Silnější Kostěný rytíř by ale zastavil lukostřelce, kterému už teď občas trvá 10–11 výprav.

## První výprava bez ničeho (Střední, 10 kobek na třídu)

| Třída | Zkušený: kde umřel | Nováček |
|---|---|---|
| Rytíř | patra 2–6 | patra 2–4, šestkrát u Matky pavouků |
| Mág | patra 3–8, jednou u Kostěného rytíře | patra 1–3 |
| Lukostřelec | patra 2–5 | patra 1–2 |
| Zloděj | patra 2–5 | patra 2–4, jednou u Matky pavouků |

Matku pavouků nováček neporazil ani jednou ze 40.

## Vylepšení a samotná kořist
Bez vylepšení nedohrál hru ani mág, ani rytíř (0 ze 4 her po 20 výpravách, měřeno na o něco slabších bossech, než jsou teď).

## Stát u bosse a jen bít (Střední)

| Boss | Stojí a bije | Uhýbá |
|---|---|---|
| Matka pavouků | 0 z 24 | 24 z 24 |
| Kostěný rytíř | 0 z 8 | 8 z 8 |
| Učitel | 0 z 8 | 4 z 8 |
| Pán zla | 0 z 8 | 1 z 8 |

Tohle měření dává postavě kořist a úroveň 11–12, ale jen začáteční schopnosti. U pána zla to tedy znovu ukazuje, že bez vylepšení to nejde.

## Útěk nahoru
S 5–7 nepřáteli na útěkovém patře se bot z patra 6 a hlouběji vrátil domů 3× z 66 pokusů. S 3–4 nepřáteli 10× z 23. Bot utíká, až když má pod 45 % životů a žádný lektvar.

## Co se změnilo

| Co | Dřív (životy / síla) | Teď |
|---|---|---|
| Matka pavouků | 150 / 6 | 230 / 6,5 |
| Kostěný rytíř | 260 / 12 | 500 / 13,5 |
| Pán zla | 350 / 13 | 430 / 14 |
| Mistr lovec | 290 / 15 | 275 / 15 |
| Šéf cechu | 380 / 19 | 345 / 17 |
| Vyvolaní: Matka, rytíř, učitel | 70, 85, 100 / 11 | 78, 95, 110 / 12 |
| Kostlivec voják, lučištník | 8 / 3, 5 / 2,5 | 10 / 3,6, 6 / 3 |
| Sliz, malý sliz | 7 / 2, 3 / 1 | 9 / 2,4, 4 / 1,2 |
| Hrobník, mimik | 7 / 2, 11 / 4 | 9 / 2,4, 14 / 4,4 |
| Ohnivá koule | síla 1,8 | 1,65 |

Na Střední navíc výbava z kobky dává 75 % své síly, vylepšení z vesnice 130 %, prsten po bossovi léčí polovinu a nepřátelé od patra 8 rostou o 14 % za patro místo 8 %.

## Chyby bota, které měření zkreslovaly
- U pána zla šel zraněný ke schodům nahoru, které jsou za souboje zamčené. Kvůli tomu vycházela Těžká delší. Měření v tabulkách jsou už po opravě.
- Couval před jazykem ropuchy v úzké chodbě donekonečna.
