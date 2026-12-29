---
name: playtest-decisions-0-3-0
description: Rozhodnutí z rozhovoru 27. 12. 2026 k opravám po hraní 0.3.0; mají přednost před návrhy ve feedback-from-playing
metadata:
  type: project
---

Tobias 27. 12. 2026 dal pokyn začít se vším z [[feedback-from-playing]] (výstup: hra na ploše a APK). Kde se liší, platí tohle:

- **Cíl:** souboje mají bavit (uhýbat, přemýšlet), ne „držet štít a klikat“. Jen držet štít a klikat má na Matku stačit, ale pomalu a s velkou ztrátou životů.
- **Matka:** skok většinou na místě, ránu dá celý kruh kolem dopadu (2–3 dlaždice, vyznačený předem), štít ho nezastaví. Na střelce skáče k nim. Asi po 8–10 s, pod půlkou životů asi po 6 s. Nikdy dva skoky za sebou, po dopadu omráčená asi 2 s, vždy čas útočit. Nový útok od 7./5./3. výpravy.
- **Blok:** obyčejný 80 % zepředu, ubírají ho jen rány (asi 4 běžné), pak se rozbije a asi 3 s dobíjí; spuštěný se dobíjí sám; praskání je vidět. Vylepšený (rytíř u učitele) taky 80 %, ale nikdy se nerozbije: placená jistota pro toho, kdo chce dohrát bez snahy.
- **Těžký úder:** minutí = zakymácení asi 0,5 s, zásah = o něco větší rána, zásah do nápřahu = přerušení a omráčení (boss kratší). Rychlejší cesta než štít.
- **Tichý krok:** spící nepřátelé („Zzz“), ne neviditelnost.
- **Schválené:** Chris a Jake v angličtině; truhla zastaví hru, batoh ne; truhly nedají jídlo, když ho má dost; urna zapečetěná do prvního pádu; pavučina zpomalí útok a dýka ji seká; nepřátelé a pasti se zraní navzájem; runotepec draze prodává nejslabší runy; dobíjení úderu na slotu; rána do zad hráče 1,25×, na telefonu ne.
- **Přidáno na konci:** i další lidé ve vesnici mají něco prodávat, vymyslet mám já; jeho nápad lepší šípy u lukostřelce. Jedové oleje ne (to je runa). Animace útoku nezapomenout.
- **Teď ne:** prsteny, rukavice, boty, achievementy, easter eggy.

**Why:** většina je z otázek a odpovědí, v kódu ani v issue to není.
**How to apply:** řídit se tím při implementaci a při ladění botem.

**Noční běh 27.→28. 12. 2026 (Tobiasův pokyn):** mám na to celou noc, nenechat se zaseknout na Unity (minule se tak ztratila noc). Když budu kolem 3:00 hotový, dál testovat, hledat chyby a ladit; když zbude čas, smím vymyslet i další funkce, achievementy a easter eggy (tím je pro ně dané svolení, ale až nakonec).
Neztratit: rozběh Kostěného rytíře projde štítem i vylepšeným; Úskok zloděje se u zvednutí stropu vylepší (rychleji se dobíjí). Záloha uložené hry: `%USERPROFILE%\Documents\TFC-zaloha-save-2026-12-27`. Unity pouštět přes hlídač `unity-run.ps1` ve scratchpadu, vždy na pozadí.
