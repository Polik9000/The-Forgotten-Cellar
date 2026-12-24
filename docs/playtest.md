# Playtest: návod pro testery

Testuješ **The Forgotten Cellar**, pixel-art extraction roguelite. Hra umí česky i anglicky, jazyk se přepíná v menu **Nastavení**. Jedna výprava k prvnímu bossovi (patro 4) má trvat **12–15 minut**. Chceme hlavně zjistit, jestli tě baví smyčka „jít hlouběji, nebo se vrátit domů“ a jestli po smrti nebo návratu **sám chceš jít znovu dolů**.

## 1. Spuštění
1. Rozbal ZIP, který ti poslal Tobias, kamkoli (třeba na plochu). Hra nepotřebuje instalaci ani Unity.
2. Spusť `TheForgottenCellar2.exe`.
3. Když Windows ukáže modré okno „Systém Windows ochránil váš počítač“, klikni na **Další informace → Přesto spustit**. Hra není podepsaná, to je u testovacích verzí normální.
   Pokud máš zapnuté **Smart App Control** (Windows 11), nepodepsanou hru zablokuje úplně a „Přesto spustit“ nenabídne. Pak napiš Tobiasovi. Smart App Control kvůli testu nevypínej, protože ho nejde zapnout zpátky bez přeinstalace Windows.
4. Hra běží přes celou obrazovku, okno se zapne v **Nastavení**. Ukončíš ji v hlavním menu tlačítkem **Konec** (ze hry přes Esc), nebo **Alt+F4**.
5. Nápis „Development Build“ v rohu je v pořádku: testovací verze zapisuje ladicí log (viz bod 4).

## 2. Ovládání
| Akce | Klávesa |
|---|---|
| Pohyb | W A S D nebo šipky |
| Vzít věc z hotbaru do ruky | 1–4 nebo kolečko myši |
| Použít, co držíš (zbraní udeřit, jídlo sníst, lektvar vypít) | levé tlačítko myši nebo mezerník |
| Schopnost (úskok, blok, kouzlo), druhé kouzlo | pravé tlačítko myši, Q |
| Okno schopností | K |
| Interakce (truhla, schody, studna, Martin, runotepec, cesta nahoru) | F |
| Inventář | E nebo Tab (předměty jde přetahovat myší, klik je rychlé nasazení, najetí myší ukáže, co věc dělá) |
| Truhla | F: nahoře je truhla, pod ní tvůj batoh a hotbar; klik přesune věc na druhou stranu, věci z vesnice jdou odložit jen tažením |
| Přeskočit intro | Přeskočit nebo Esc |
| Mapa patra (vpravo nahoře je malá, M ji zvětší) | M |
| Posunout dlouhý seznam (Martin, runotepec) | kolečko myši |
| Zavřít okno, pauza (tutoriál, nastavení, hlavní menu) | Esc |

## 3. Co zkusit (v tomto pořadí)
1. **Nová hra** → **výběr postavy** → intro → vesnice. Na výběr jsou čtyři: zloděj je rychlý, rytíř víc vydrží, mág kouzlí a lukostřelec střílí zdálky. Ovládání najdeš i ve hře pod tlačítkem **Tutoriál**. U obchodníka Martina kup jídlo (chléb), dá se ti rovnou do hotbaru, a sestup do sklepa.
2. **Patra 1–3:** projdi místnosti, otevírej truhly, bojuj. Na každém patře je ve startovní místnosti **cesta nahoru** (vrátíš se domů se vším, co neseš) a v nejvzdálenější místnosti **schody dolů**.
3. **Studna** (bývá na patrech 2, 6 a 10): pošli jí nahoru jeden předmět. Ve vesnici si ho pak vyzvedneš u studny.
4. **Hlad:** ukazatel sytosti klesá, na nule ztrácíš životy. Jí se z ruky: vezmi jídlo z hotbaru (1–4) a klikni levým tlačítkem. Pak si zase vezmi zbraň. Když je hotbar plný, padá jídlo do batohu; v inventáři (E) ho klikem přesuneš. Když jsi zraněný a aspoň trochu sytý, pomalu se léčíš.
5. **Matka pavouků** čeká za schody z patra 3 (vlastní aréna): zapřádá arénu pavučinami (zpomalí tě) a klade vajíčka (rozbij je, než se vylíhnou). Po její smrti se otevře **cesta dolů**. Kdo chce domů, sejde po ní a hned v první místnosti krypt najde cestu nahoru.
6. **Elfí krypty (patra 5–7).** Jsou těžší než sklep, počítej s tím, že tam napoprvé umřeš. Čekají tam kostlivci, slizy, duch a hrobník a každý chce jiný postup. Zkus na ně přijít sám a zapiš si, co ti dalo zabrat.
7. **Kostěný rytíř (patro 8).** Po smrti se složí zpátky, pokud mu v tom nezabráníš. Rozhlédni se po aréně.
   **Barák a vesnice:** ve svém baráku opravíš truhlu, postel a dílnu a jde se z něj do sklepa. Venku u studny je silnější lano a zámek. Po cestě nahoru dojdeš do vesnice: Martin je hned vpravo, ostatní najdeš podle cedulí nad domy. Pod mincemi vidíš podezření, zkus i něco ukrást.
   **Kaple (patra 9–12) a trůn (patro 13):** ve tmě zapaluj pochodně klávesou F, u Martina je lucerna. Napiš, jestli je u pána zla poznat, kam nešlapat a že se má nejdřív porazit pomocník.
   **Pasti:** hroty, šipky ze zdi a prasklá podlaha, která tě shodí o patro níž. Napiš, jestli jsou dost vidět.
8. **Runy** bývají v truhlách krypt. Ve vesnici je runotepec vloží do zbraně nebo brnění (stojí to mince). Tři stejné runy spojí v silnější.
9. **Skilly** je šest: Boj na blízko, Boj na dálku, Magie, Obrana, Chůze a Lootění. Rostou samy. Na úrovni 10 a 20 se zastaví, dokud ti strop za mince nezvedne specialista.
   **Schopnosti:** pravé tlačítko myši (druhé kouzlo na Q). Učí je specialisté v ulici vpravo od Martina. Klávesa K ukáže, co umíš.
10. **Aspoň jednou umři.** Ve vesnici zůstanou mince, vesnická výbava, předmět ve studni a levely skillů. Věci z kobky zmizí, i s runami, které v nich jsou.
11. **Ulož a vrať se:** ve vesnici zavři hru a znovu ji spusť přes **Pokračovat**. Mince, předměty i skilly musí zůstat. Když hru zavřeš nebo odejdeš do hlavního menu během výpravy, pokračuješ tam, kde jsi skončil (v aréně začneš u schodů, boss má životy, které mu zbyly).
12. Hraj, dokud tě to baví. Až tě to bavit přestane, zapiš si, kdy a proč.

## 4. Co nahlásit
Pošli Tobiasovi zprávu s tímhle (stačí v bodech):
- **Chtěl jsi po smrti nebo návratu sám jít znovu dolů?** (ano / ne / proč)
- Na jakou obtížnost jsi hrál a jestli seděla.
- Za koho jsi hrál a proč. Zkusil jsi i jinou postavu? Byl rozdíl znát?
- Jak dlouho trvala výprava k bossovi (odhad stačí, přesný čas je v logu).
- Na jaké úrovni byly skilly **Boj** a **Obrana** u bosse (vidíš je v HUD vlevo).
- Na kterém patře byla studna a jestli ti přišla moc vzácná, nebo moc častá.
- Porazil jsi Matku pavouků? Na kolikátý pokus? Bylo to moc lehké, nebo moc těžké? Musel jsi jí uhýbat, nebo stačilo stát a pít lektvary?
- Kam jsi došel v kryptách? Který nepřítel byl nejlepší a který jen otravný?
- Přišel jsi na to, jak zabránit Kostěnému rytíři, aby vstal?
- Použil jsi runy? Byl jejich účinek v boji vidět?
- Co bylo nejlepší a co nejvíc otravné (hlad, nepřátelé, inventář, obchod…).
- **Chyby:** co jsi dělal, co se stalo a co jsi čekal. Screenshot pomůže (Win+Shift+S).

**Přilož ladicí log a save.** Najdeš je ve složce (zkopíruj cestu do Průzkumníka):
```
%USERPROFILE%\AppData\LocalLow\Mathé\The Forgotten Cellar\
```
- `playtest-log.txt`: událostní log (postava, délka pater, kde a proč jsi umřel, co jsi snědl, levely skillů, studna, truhly, runy, bossové). Neobsahuje nic osobního. Řádek vypadá třeba takto: `[04:12.3] death floor=2 room=3 x=12.5 y=-4.0 cause=rat max_hp=21.0 melee=3 defense=2 run_seconds=252.3`. Log se píše jen v Development buildu a jde vypnout v `GameConfig` → `Playtest Log` (Off / DevelopmentOnly / Always).
- `save.json`: uložená hra.

### Co je v logu nového (rozšíření za MVP)
| Řádek | Kdy se zapíše |
|---|---|
| `run_start seed=… character=thief` | začátek výpravy, za koho se hraje (`thief`, `knight`, `mage`, `archer`) |
| `floor_enter floor=5 boss=false layer=crypts` | vstup na patro, ve které vrstvě je (`cellar`, `crypts`, `chapel`, `throne`) |
| `skill_up skill=walking level=2` | nový level, nově i `walking` a `looting` |
| `enemy_revived enemy=skeleton_soldier` | hrobník oživil kostlivce |
| `mimic floor=7` | truhla byla mimik |
| `boss_collapsed`, `boss_reassembled`, `urn_broken` | Kostěný rytíř se rozpadl, složil se zpátky, hráč rozbil urnu |
| `ability_learn ability=Bleeding` | specialista naučil schopnost |
| `rune_insert item=elven_blade rune=rune_fire1` | runotepec vložil runu |

## 5. Pro Tobiase: jak build připravit
1. V Unity spusť menu **TFC/Build/Windows playtest (Development)**. Výsledek je v `Builds/Windows/` (složka je v `.gitignore`).
   Z příkazové řádky (Unity zavřené): `Unity.exe -batchmode -quit -projectPath . -executeMethod TFC.EditorTools.BuildTools.BuildPlaytest -logFile build.log`
2. Složku `Builds/Windows/` zabal do ZIPu **bez** podsložky `*_BurstDebugInformation_DoNotShip` a pošli testerům. Než ZIP pošleš, hru aspoň jednou spusť sám: zástupce na plochu vytvoří `tools/launcher/create-shortcut.ps1` a spouští vždy poslední build. **Ikonu, jméno ani verzi hry teď neměň:** Windows (Smart App Control) nepodepsané `TheForgottenCellar2.exe` v noci na 22. 12. blokovaly a pustily ho až o pár hodin později. Nejspíš rozhodují podle otisku souboru, takže změněné exe by mohly zase zablokovat. Změny ve hře samotné nevadí, ty jsou v `TheForgottenCellar2_Data`.
3. Výsledky zapisuj do nového souboru `docs/playtest-log.md` (zatím neexistuje, TODO 15): 3–5 testerů, medián délky výpravy k bossovi má být 12–15 minut.
