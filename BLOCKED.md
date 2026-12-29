# BLOCKED

## Opravy po hraní 0.3.0 (27. 12. 2026): předběžná čísla
Koncept je neuvádí, jsou v assetech a čekají na hraní.
- **Přípravy na jednu výpravu:** broušení, lepší šípy a křišťál po 15 mincích (+15 % poškození), jídlo na cestu 10 mincí (hlad o 20 % pomaleji), požehnání 12 mincí (+4 životy).
- **Runotepec** prodává nejslabší runu za 60 mincí, překupník dýku za 40.
- **Matka pavouků:** skok po 6,5 s, pod půlkou životů po 3,5 s, provaz po 11 s.
- **Rány zezadu** 2×, dýkou 3×. **Propadlo** ubere 12 % životů. **Truhly:** dost jídla od hladu 65, dost lektvarů od 3 kusů.
- **Prsteny, rukavice a boty** jsou odložené, sloty pro ně zůstávají zašedlé.

## Noc 2026-12-24 (větev `overnight/2026-12-24`): co čeká na tebe

**Co zbývá udělat**
1. **Android: doinstalovat SDK, NDK a Javu do Unity.** Hlavní modul už v Unity je, zbytek chtěl ještě jedno potvrzení správce. APK jsem proto sestavil s nástroji v dočasné složce, která časem zmizí.
   - Co udělat: Unity Hub → Installs → 6000.3.14f1 → Add modules → zaškrtnout „Android SDK & NDK Tools“ a „OpenJDK“ a potvrdit okno Windows. Je to potřeba jen pro další buildy APK na tomhle počítači.
   - Build: `Unity.exe -batchmode -quit -projectPath . -buildTarget Android -executeMethod TFC.EditorTools.BuildTools.BuildAndroid`. Na 16 vláknech mu nestačila paměť, zavři při něm ostatní programy.
   - **Vulkan je na Androidu vypnutý:** hra s ním v emulátoru padala hned po startu. Jede na OpenGL ES 3. Jestli padá i na opravdovém telefonu, ověřené není.
   - Na širokém telefonu jsou po stranách dvorku úzké černé pruhy. Jde o vzhled, oprava by chtěla rozšířit mapu.
2. **Smazání uložené hry pro čistý start.** V noci jsem ji nechal být, bez dozoru nic nemažu. Stačí New Game, nebo smazat `save.json` a `save.json.bak` v `%USERPROFILE%\AppData\LocalLow\Mathé\The Forgotten Cellar\`.

**Před zveřejněním rozhodni** (postup je v `release/README.md`)

3. ~~**Hudba**~~ Vyřešeno 24. 12. 2026: složil ji Martin Lednický přímo pro hru a s použitím souhlasí. Uvedený je v hlavním menu i v textech.
4. **Věk a účty:** itch.io chce 18 let nebo souhlas rodiče. U Microsoft Store jsem hranici neověřil.
5. **Cena:** zdarma, dobrovolný příspěvek, nebo placená. Doporučení: zdarma na itch.io a nejdřív sbírat ohlasy.
6. **Steam** stojí 100 USD za hru. Doporučení: počkat, jak se hra chytne jinde.
7. **Statistiky Unity:** v ProjectSettings je `submitAnalytics: 1`, takže engine může posílat anonymní údaje o hardwaru. Možnosti: nechat a uvést v zásadách soukromí (návrh to tak má), nebo vypnout. Doporučení: vypnout, zásady pak budou jednodušší. Nesahal jsem na to, v souboru máš vlastní neuloženou změnu.
8. **AI:** obchody se na ni ptají. Texty to přiznávají, doporučuju to tak nechat.

**Kde se hra liší od konceptu** (nic z toho nebrání hraní)

| Co říká koncept | Jak to je | Doporučení |
|---|---|---|
| A8: za mince se kupují i runy | runotepec prodává jednu náhodnou nejslabší runu za návrat, 60 mincí | nechat, lepší runy zůstanou z kobky |
| A6: The Bone Throne jako vrstva | jediné patro s pánem zla | nechat |
| A7: útok vesničanů | další výprava začne se 60 % životů, ve vesnici se nebojuje | nechat |
| A2: cesta domů | z arén vede jen dolů, domů až z dalšího patra | nechat |
| Runy v truhlách | až od krypt, ve sklepě nejsou | nechat |
| A4: jména postav | rytíř a lukostřelec ho nemají | vymyslet, pole `displayName` v `Assets/Data/Characters` |
| A6: arcimág ve 2. fázi kouzlí tvoje kouzla | umí jen tři z nich | nechat |

### Drobnosti z revize 24. 12., které zůstaly
- **Schody do sklepa** jsou vidět hlavně díky šipce, samotné splývají s podlahou.
- **Rytíř a lukostřelec nemají jméno**, na rozdíl od zloděje a mága. Jména musíš dodat ty.
- **Kolemjdoucí ve vesnici** můžou na chvíli zakrýt hráče.
- **Mezery mezi tlačítky hlavní nabídky** jsou ve scéně, ruční úprava scény je na tobě.
- **Pokračování v kobce** si nepamatuje zapálené pochodně, kosti a rozbité štíty.

## Plná hra podle části A (větev `feature/plna-hra`, od 23. 12. 2026): co jsem zvolil
Koncept tahle čísla a detaily neuvádí. Všechno je v assetech a jde změnit.

- **Druhá schopnost je na klávese Q** a patří tam jen kouzla, až po naučení Druhého kouzla. Okno schopností je na K.
- **Manu mají všechny třídy** (mág 20, ostatní 8–10), jinak by se nemág neměl proč učit kouzla. Hůl střílí slabý výboj zadarmo, luk nepotřebuje šípy.
- **Startovní schopnosti:** zloděj úskok, rytíř blok, mág ohnivá koule a Vaření, lukostřelec odskok. Strop skillu tím nezvedají, ten se platí zvlášť.
- **Blok a útok:** útok spustí kryt na 0,35 s (`Block.asset`, trvání), pak se sám zvedne. Na telefonu se blok klepnutím zapíná a vypíná.
- **Průstřel je strop 20** (tak je v tabulce A8), proto s ním lukostřelec nezačíná, i když ho A4 nabízí jako jednu z možností.
- **Vaření je pasivní:** syrové maso se upeče samo při jídle, když na to má hráč manu.
- **Truhly i Martin dávají jen zbraně třídy, za kterou hraješ.** Ostatní věci jsou společné.
- **Ceny:** schopnosti 15–35 mincí, strop 10 za 30, strop 20 za 110. Vychází to z výdělku v `docs/balance-bot-2026-12-23.md`.
- **Ze startovní místnosti patra střely ven neletí.** Nepřátelé do ní nesmějí, takže by je odtud šlo beztrestně postřílet.
- **Vesnice (`Assets/Data/VillageConfig.asset`):** opravy stojí mince i materiál od Martina (úložiště 5 a 10 míst, postel +3 a +6 životů na začátku výpravy, dílna +10 % poškození zbraní, studna uveze 4, pak 8 a po druhé opravě 2 věci za výpravu (26. 12. 2026), zámek proti vykradení). Odčarování 40, vzácná věc 90.
- **Útěk (`GameConfig.escape`, 26. 12. 2026):** útěkové patro má 3–4 místnosti a 3–4 nepřátele, po příchodu 1,5 s milosti. S 5–7 nepřáteli byl útěk z patra 6 a hlouběji skoro jistá smrt (bot se vrátil 3× z 66), s 3–4 se vrátí zhruba 4 z 10 (27. 12. 2026). *(27. 12. 2026 po hraní: 4–5 místností, 4–5 nepřátel, schody aspoň 3 místnosti daleko a část nepřátel stojí v cestě.)*
- **Podezření** roste od 5. prodané věci za návštěvu, za brnění z kobky na sobě, od 100 mincí a za chycenou krádež. Od 30 Martin zdraží o čtvrtinu, od 50 hrozí prohlídka (čtvrtina mincí), od 65 vykradená studna, od 85 útok. **Útok vesničanů není boj ve vesnici**, jen další výprava začne se 60 % zdraví.
- **Krást jde u Martina přímo v obchodě,** tlačítko ukazuje šanci. Zloděj má o 35 procentních bodů víc.
- **Obtížnosti (`DifficultyConfig.asset`)** se volí u výběru postavy a každá má tři varianty, plus vlastní nastavení (26. 12. 2026). Lehká: nepřátelé 88 % životů a 85 % síly, hlad 87 %. Těžká: 105 %, 105 % a 110 %, bossové 110 %. Rozdíl dělá hlavně síla kořisti (83, 75 a 72 %), vylepšení z vesnice (133, 130 a 130 %) a léčení prstenem (70, 50 a 40 %). Změřeno v `docs/balance-bot-2026-12-27.md`. Starší uložená hra je Střední.
- **Pasti (`TrapConfig.asset`)** zraňují jen hráče, ne nepřátele, a jdou vždycky obejít. Propadlo shodí o patro níž; nad arénou bosse žádné není.
- **Paklíč** otevírá zamčenou truhlu, která je na patře navíc (šance 50 % od patra 2, dvojitý obsah). Bez něj hráč o nic běžného nepřijde.
- **Mág se jmenuje Kuba (A4), rytíř a lukostřelec jméno nemají.** Sprity mága, lukostřelce, specialistů, luků, holí a ikon jsou ze skriptu, na překreslení.
- **Stínová kaple (patra 9–12):** od patra 9 roste síla nepřátel na Střední o 14 % za patro místo 20 % (`DifficultyConfig`, `deepFrom` a `deepGrowth`; do 26. 12. 2026 to bylo 8 %), jinak by na patře 12 byli skoro osmkrát silnější než na začátku. Hlad tam ubývá 2,2–2,5×, studna je na patrech 10 a 11.
- **Tma:** hráč vidí 3,2 dlaždice kolem sebe, s lucernou (Martin, 30 mincí, stačí ji nosit) nebo s kouzlem Světlo 5. Pochodně hoří asi dvě z pěti, ostatní jde zapálit klávesou F. V aréně učitele tma není.
- **Slabiny nepřátel kaple jsou bonus, ne podmínka:** golema zraní každá rána aspoň z 35 %, těžký úder a led víc. Stín jde trefit všude, kam hráč vidí, na silném světle dostává 1,5×.
- **Učitelé:** 275–370 HP *(27. 12. 2026)*, dvě fáze, mezi obyčejnými ranami střídají zvláštní útoky. Arcimág ve druhé fázi kouzlí jen to, co hráč umí (jinak ohnivou kouli). Ukradená věc se vrátí zásahem, smrtí šéfa cechu i smrtí hráče.
- **Měření botem (výbava z kaple, skilly 11, jen začáteční schopnosti, Medium):** kdo jen stojí a bije, s žádným učitelem nevyhraje (0 z 26), kdo uhýbá, vyhraje skoro vždycky (25 z 26).
- **Kostěný trůn (patro 13):** jen aréna s pánem zla, 430 HP *(27. 12. 2026, dřív 350)*. Prsten hned po smrti učitele zahojí část ran a doplní manu, protože se tam jde rovnou od učitele (koncept to neuvádí).
- **Vyvolaní bossové** mají 78, 95 a 110 HP a vlastní sílu (`Assets/Data/Summons`). Matka pavouků umí všechno, Kostěný rytíř nemá urnu a podruhé nevstane, učitel nemá druhou fázi. Pán zla se přes každého doléčí nejvýš o 10 % svých životů.
- **Propast** stojí 4 životy bez ohledu na obranu a prsten vrátí hráče na nejbližší pevné místo, rovnou nezabíjí. Úskokem se dá přeskočit. Mosty mezi ostrůvky se přesouvají po 9 s a vždycky se dá dojít všude.
- **Měření botem (výbava z kaple, skilly 12, čtyři lektvary, Medium):** kdo stojí a bije, nevyhraje (0 z 24), kdo uhýbá, vyhraje 23 z 24. Nejtěžší to má zloděj.
- **Příběh (`Assets/Data/StoryConfig.asset`):** devět deníků, po jednom na patrech 1–3, 5–7 a 9–11. Leží tam, dokud je hráč nenajde, smrt je nebere a při čtení stojí čas. Lidé ve vesnici říkají víc po 3 a 6 denících a jinak po konci.
- **Vymyšlené, koncept to neuvádí:** pisatelé deníků (Jonáš, Věra, Tomáš), že prsten na schodu nechala Věra a že prsten chrání obyčejný kov, a proto mince zůstávají (na to se koncept ptá). Všechny texty jdou přepsat.
- **Konec:** po porážce pána zla se cestou nahoru ukáže komiks a hra pokračuje, dolů se dá jít znovu.
- **Hudba** je od Tobiasova kamaráda: základ a melodie, 32 s, které se dají hrát přes sebe. V menu hraje jen základ, v intru se přidá melodie, ve vesnici je melodie s tichým základem, v kobce tišší základ a u bosse obojí naplno. Poměry a rychlost přelévání jsou v `GameConfig` → `audio`. Další skladby: přepsat `Assets/Hudba/Zaklad.wav` a `Melodie.wav` stejně dlouhými soubory. *(Zbývá: jméno autora do titulků a jeho souhlas, až se hra bude zveřejňovat.)*
- **Zvuky** (`Assets/Zvuky`) jsou předběžné ze skriptu `tools/audio/sfx.js`, stačí je přepsat vlastním WAV stejného jména.
- **Vesnice:** dovnitř se chodí jen do hráčova baráku. Ostatní stojí před svým domem, jinak by byl nákup po každé výpravě samé přecházení. Po nové hře se začíná na cestě, po návratu, smrti a Continue doma. Domy kreslí `tools/art/pixelart.js`, polohy domů, věcí a trasy obyvatel jsou v `TownLayout`.
- *(Zrušeno 24. 12. 2026: chyba byla v botovi, který neuměl utéct z dopadu. Golem má zase 14 HP, brnění 0,6 a ránu 4,4.)* **Kamenný golem** má míň životů a tenčí kůži (11 HP, brnění 0,35, rána 3,6). S původními čísly na něj slabší zbraň potřebovala kolem 40 zásahů a měl na svědomí víc než půlku smrtí botů.
- **Prsten zahojí rány po každém bossovi** (vstup do krypt, kaple a trůnní síně, `healsOnEntry` ve vrstvě). Koncept to neuvádí; bez toho se boti do kaple dostávali polomrtví a skoro nikdo hru nedohrál.

## Noc 2026-12-22, rozšíření za MVP (větev `overnight/2026-12-22-expansion`)
Seřazeno podle důležitosti. Nic z toho práci nezastavilo, u každého bodu jsem zvolil výchozí řešení a jde změnit.

1. **Vyvážení sklepa: rozhodni, jestli chceš v truhlách lektvary.** V datech nezůstala žádná úprava, protože žádná spolehlivě nesplnila obě tvoje podmínky (výprava aspoň 3 z 5, boss ne bez uhýbání). Bot s dýkou tedy sklep pořád skoro neprojde.
   - Málo lektvarů nepomůže a hodně jich nechá hráče bosse odstát (kdo si donese aspoň 4, vyhrál bez uhýbání v 11 z 12 případů).
   - Nejblíž byla varianta „lektvar +7 HP, dvakrát suchar, 20 startovních mincí“: s uhýbáním 9 z 15 a 11 z 15, bez uhýbání 0 z 30. Na původních seedech 1–5 ale jen 2 z 5 na skillu 3.
   - O truhlu víc na patrech 1 a 2 k tomu pomůže ještě víc (13 z 15 a 14 z 15), ale bosse pak jde odstát v 5 výpravách z 30.
   - Doporučení: tuhle variantu (bez truhel navíc) zapnout. Bot běžným nepřátelům neuhýbá, takže člověku půjde sklep líp. Nezbyl čas změřit ještě „truhly 3/3/3 a třikrát suchar“, která by mohla splnit obojí. Stačí v `ChestLoot.asset` přidat do poolu `DustyPotion` a ještě jednou `Rusk`, v `GameConfig.asset` nastavit `startingCoins` na 20.
   - Data: `docs/balance-bot-2026-12-22.md`, běh 4.
2. **Cesta z arény sklepa vede jen dolů.** Po smrti Matky pavouků se otevře cesta do krypt. Kdo chce domů, sejde na patro 5 a hned v první místnosti najde cestu nahoru (A2, bod 4). Každá výprava začíná na patře 1, protože to tak říká A2, bod 2. Zadání „návrat k poslednímu patru“ jsem proto nečetl jako zkratku na poslední dosažené patro.
   - Možnosti: (a) nechat, (b) z arény otevřít obě cesty, (c) zkratka na patro 5 pro toho, kdo už Matku pavouků porazil (třeba za mince).
   - Doporučení: (a), a podle playtestu případně (c). Opakovat celý sklep může časem nudit.
3. **Schopnosti na pravém tlačítku nejsou** *(vyřešeno 23. 12. 2026: jsou, start podle A4)* (blok rytíře, úskok zloděje). Dokument si v tom odporuje: podle A4 je má třída od začátku, podle A8 se úskok a blok odemykají na levelu 10 u specialisty. Navíc je v TODO tvoje rozhodnutí, že pravé tlačítko do MVP nepatří.
   - Možnosti: (a) od začátku podle A4, (b) až u specialisty podle A8, (c) slabá verze od začátku a silnější u specialisty.
   - Doporučení: (a). Třídy se teď liší jen čísly a tohle by z nich udělalo dva různé způsoby hraní.
4. **Rytíř nemá jméno.** V A4 je „(doplní se)“, takže ve výběru je místo jména prázdno. Doplníš ho v `Assets/Data/Characters/Knight.asset`, pole `displayName`.
5. **Mimika nejde předem poznat.** *(vyřešeno: Zlodějské oko ho ukáže na mapě červeně)* A6 říká, že ho prozradí Zlodějské oko, to je ale schopnost u specialisty (A8) a specialisté zatím nejsou. Teď vypadá i nabízí nápovědu přesně jako truhla, první kousnutí ale přijde až po 0,4 s.
   - Možnosti: (a) nechat jako past, (b) drobný rozdíl v kresbě, (c) počkat na Zlodějské oko. Doporučení: (b), stačí o pixel jinak nakreslené víko.
6. **Runy: co dokument neříká.** Oheň, Jed, Led a Krev jdou jen do zbraně, Kámen a Vítr jen do brnění. Padají až v kryptách, ve sklepě ne, aby zůstal podle B3. Runotepec runy neprodává, jen vkládá (5 mincí za stupeň) a vyndává (10 za stupeň, nebo zadarmo, když se runa zničí). Spojení tří je zadarmo. Martin za výbavu s runami platí stejně jako bez nich.
7. **Stropy skillů, specialisté, podezření, pasti a odčarovač** *(vyřešeno 23. 12. 2026: všechno ve hře je)* (A5, A7, A8) nejsou. Skilly končí na levelu 10 a dál to nejde. Vesnice by na specialisty potřebovala víc než jednu obrazovku.

**Předběžná čísla k odsouhlasení (nejsou v B3, všechna jsou v assetech)**

| Co | Čísla | Kde |
|---|---|---|
| Rytíř | 24 HP, obrana 1, rychlost 4,25 (zloděj 5), Starý meč s poškozením 2 | `Characters/Knight.asset`, `Items/OldSword.asset` |
| Kostlivec voják | 8 HP, 3 poškození, 5 XP; štít 4 HP kryje 140°, otáčí se 90° za sekundu | `Enemies/SkeletonSoldier.asset` |
| Kostlivec lučištník | 5 HP, 2,5 poškození, 5 XP; natahuje 0,7 s, šíp letí 9 dlaždic za sekundu | `Enemies/SkeletonArcher.asset` |
| Sliz a malý sliz | 7 HP, 2 poškození, 3 XP; rozdělí se na dva po 3 HP, 1 poškození, 1 XP | `Enemies/Slime.asset`, `SmallSlime.asset` |
| Duch | 6 HP, 3 poškození, 6 XP; nehmotného zraní zbraň na 50 %, po útoku je 1 s hmotný | `Enemies/Ghost.asset` |
| Hrobník | 7 HP, 2 poškození, 7 XP; nejvýš jeden na patře, oživuje 2 s, kostlivec vstane s 50 % HP a už za něj nejsou XP | `Enemies/Gravedigger.asset` |
| Mimik | 11 HP, 4 poškození, 8 XP; nejvýš jeden na patře | `Enemies/Mimic.asset` |
| Kostěný rytíř | 260 HP, 12 poškození, 80 XP, neškáluje se; složí se za 6 s s 50 % HP, urna 8 HP | `Enemies/BoneKnight.asset` |
| Patra 5–8 | hlad ×1,8 / 1,9 / 2,0 / 2,1, studna na patrech 6 a 7, 3 truhly na patro | `Floors/` |
| Kořist krypt | čepel 4 (vzácná), přilba 2, zbroj 3 (vzácná), holenice 2, elfí chléb +30 sytosti, Zaprášený lektvar +7 HP; chléb má v poolu váhu 3, lektvar 2, výbava po 1 | `Items/Elven*.asset`, `Items/DustyPotion.asset`, `Loot/CryptLoot.asset` |
| Sloty na runy | elfí čepel a zbroj 3, přilba a holenice 2; výbava Stealth, vesta a sekyrka 1; ostatní 0 | `Items/` |
| Runy (stupeň 1/2/3) | Oheň 2/4/7 HP za sekundu po 3 s, Jed 1/2/3,5 po 8 s, Led 20/35/50 % na 2 s, Krev +0,2/0,4/0,7 HP za zásah, Kámen +1/2/3 obrany, Vítr +4/8/14 % rychlosti; 30 % truhel krypt má runu navíc | `RuneConfig.asset`, `Loot/CryptLoot.asset` |
| Chůze | za level +1 % rychlosti a o 2 % pomalejší hlad; 0,04 XP za dlaždici | `SkillConfig.asset` |
| Lootění | za level +4 % šance na předmět navíc a +4 % na lepší; 5 XP za truhlu | `SkillConfig.asset` |

Nepřátelé krypt (kromě bosse) sílí o 20 % za patro stejně jako ve sklepě, takže voják má na patře 5 asi 16,6 HP a 6,2 poškození.

**Předběžná grafika** (rytíř, celé krypty, runotepec, elfí výbava, runy, ikony skillů) je vypsaná v `docs/art-brief.md`, část F. Tvoje hotové věci jsem neměnil.

**Zvuk:** sloty zůstaly prázdné a beze změny. Nové události (runa, urna, složení bosse) vlastní zvukový slot nemají.

## Revize 2026-12-22 po Tobiasově zpětné vazbě: co čeká na tebe
Tvoje tři připomínky (Martin na pultu, truhla, „díry“ v podlaze) a chyby, které našla revize s agenty, jsou opravené. Níže je jen to, co je tvoje rozhodnutí. Seřazeno podle důležitosti.

1. **Sklep zatím nemá čím odměnit.** *(Krypty už ano: elfí výbava včetně dvou vzácných kusů, výkup za 20 mincí tedy nastat může. Sklep je beze změny, návrh níže platí dál.)* Pravidlo A3 říká, že vesnická výbava je slabší, ale teď je to naopak: z truhel padají jen čepice a kalhoty Stealth (obrana 1 a 1), u Martina koupíš vestu s obranou 2 a sekeru s poškozením 3. **Vzácný předmět neexistuje žádný**, takže výkup za 20 mincí z B3 nemůže nastat. Za celou výpravu si vyneseš nejvýš dva kusy po 5 mincích. Přitom „hlouběji, nebo domů“ stojí právě na kořisti.
   - Návrh (jen data, čísla k odsouhlasení): čepice a kalhoty Stealth obrana 2; jeden vzácný kus výbavy na tělo (obrana 3) a jedna vzácná zbraň (poškození 4), oba jen z truhel. Jména a sprity jsou na tobě.
2. ~~Vyvážení pater 2–3~~ Změřeno znovu, viz bod 1 v rozšíření nahoře. Původní text: (data v `docs/balance-bot-2026-12-22.md`, běh 3). Po opravě pohybu bot dohrál 2 z 20 výprav, běžným nepřátelům ale pořád neuhýbá. Nejčastěji umírá na hada a jed (kousnutí 2 + 5 HP z 22). Zkusil jsem varianty: s lektvarem v truhlách došel o kousek dál (53 pater místo 49), s obranou 2 u výbavy z kobky poprvé vyhrál (2 z 20). Na 5 seedech jsou to náznaky, ne důkaz. Doporučení: nejdřív bod 1, pak playtest.
3. ~~V nové hře není menu na Esc.~~ Přidáno 2026-12-22 (Pokračovat, Tutoriál, Nastavení, Hlavní menu). ~~Odchod do menu uprostřed výpravy se počítá jako smrt.~~ Od 24. 12. 2026 se rozehraná výprava uloží a pokračuje, i po vypnutí hry.
4. **Nepřátelé splývají s tmavou podlahou**, hlavně krysa a pavouk. Jsou to tvoje sprity a tvůj styl, takže jsem je nechal. Možnosti: světlo kolem hráče (lucerna), nebo světlejší obrys spritů.
5. **Levely skillů u bosse.** Kdo jde rovnou ke schodům, má u bosse Melee kolem levelu 4, jak chce B3. Kdo vybije všechny místnosti, má 7–9. Zatím bych nic neměnil; ladicí log levely zapisuje, playtest ukáže, co je běžné.
6. **Čísla mimo assety.** V kódu zůstávají konstanty, které nejsou v B3: dosah hráče 1,7, pauza útoku 0,4 s, nesmrtelnost po zásahu 0,5 s, přitažení ropuchou (14 dlaždic/s, 0,25 s), výpad hada (3× rychlost, 0,25 s), první rána bosse a lučištníka po začátku boje (0,6 a 0,8 s), první kousnutí mimika (0,4 s). Rychlost pavučiny je od rozšíření v `Spider.asset` (`shotSpeed`). Pokud je chceš ladit v Inspectoru, přesunu je.

**Změny chování, o kterých máš vědět**
- **Nepřátelé jsou nebezpečnější než dřív.** Dřív se sekali o rohy (krysa se ke hráči nedostala ve 29–57 % případů podle místnosti) a na okrajové dlaždice nesměli vůbec. Teď si cestu najdou. Když hráč uteče do chodby, vrátí se na své místo.
- **Pes** přestane mířit 0,35 s před rozběhem (`aimLockTime`) a sám nechodí blíž než 2,5 dlaždice (`chargeDistance`). **Ropucha** netahá hráče blíž než 1,5 dlaždice (`tongueMinRange`). Všechno jsou placeholdery v assetech.
- **Boss** se zastaví 1,7 dlaždice od hráče a jde zasáhnout z 2,15 (dřív 1,7), aby hráč nestál uvnitř jeho spritu. Pro toho, kdo uhýbá, je teď o něco lehčí.
- **Truhla:** klik přesune věc na druhou stranu, vesnické věci ale jdou odložit jen tažením. Co v truhle necháš, po odchodu z patra zmizí. Výbava se nasazuje až v inventáři (Tab).
- **Save** má vedle sebe zálohu předchozího uložení (`save.json.bak`), ze které se hra načte, když je hlavní soubor poškozený.
- **Inventář** používá tvoje čtyři panely ze scény Hra a věci kreslí 1:1 s rámem, takže výbava sedí na siluety. **Zbraň vlastní slot nemá**, drží se v ruce z hotbaru jako v Minecraftu (tvoje rozhodnutí 22. 12., v konceptu je opravené B3).
- **Hotbar:** 1–4 nebo kolečko vezme věc do ruky, levé tlačítko nebo mezerník ji použije. Klávesa F zmizela. Sebrané a koupené jídlo, lektvary a zbraně jdou rovnou do volného slotu hotbaru, výbava do batohu. Pěst (bez zbraně v ruce) dává 1 poškození.

- **Místnosti:** sloupy stojí v každé místnosti souměrně (tvoje připomínka 22. 12., hlídá test). `Room_Rubble` se jmenuje `Room_Colonnade`, protože z kamenů rozházených po místnosti jsou dvě řady sloupů.
- **Čeština:** překlady jsou v `Assets/Scripts/MVP/Core/CzechTexts.cs`, vlevo anglicky, vpravo česky. Zkontroluj hlavně jména předmětů (Cap of Stealth = Čepice stínů, Hand Axe = Sekyrka, Patched Vest = Látaná vesta) a „Hunger“, které je česky **Sytost**, protože ukazatel je plný, když je hráč najedený.
- **Menu:** ze scény `Uvodni_Obrazovka` zmizely panely Tutorial a Settings z první hry a pomocné objekty kolem nich. Nová okna staví kód (`TutorialWindow`, `SettingsWindow`), pozadí a tlačítka zůstala tvoje.

**Testy:** Windows na tomto stroji blokují knihovnu Burst (error 4551) a chyba občas shodí náhodný test. Pomáhá přidat k příkazu z CLAUDE.md přepínač `--burst-disable-compilation`.

## Noc 2026-12-22 (větev `overnight/2026-12-21`): rozhodnutí k potvrzení
Žádná položka se nezablokovala (všechny prošly na 1. pokus). Unity bylo k dispozici, všechno je ověřené v Unity 6000.3.14f1 v batch módu (viz OVERNIGHT-REPORT.md). Níže jsou rozhodnutí, která jsem udělal sám a která čekají na tvoje odsouhlasení. U každého je doporučení.

**Rozpory se zadáním TODO**
- ~~Použití předmětu z hotbaru je na F, ne na levém tlačítku (2b).~~ Vyřešeno 2026-12-22: levé tlačítko použije, co hráč drží v ruce.
- **Cesta nahoru je na E, ne na F (9).** E je interakce (truhla, schody, studna, Martin), F se už nepoužívá. Doporučuji nechat E.
- **Zpomalení pavučinou** působí na nového hráče (`PlayerController`: rychlost × `SlowStatus.SpeedMultiplier`), ne na legacy `Pohyb.moveSpeed`. `Pohyb` patří ke staré scéně `Hra`, a tak jsem ho neměnil.
- **Místnosti nejsou kreslené ručně**, podle zadání noci je skládá skript `TFC/Dungeon/Build room templates` z Tobiasových dlaždic. Prefaby `Assets/Prefabs/Rooms/*.prefab` jde v editoru dokreslit (Tile Palette). **Pozor:** menu `Rebuild room templates (overwrite)` ruční úpravy přepíše, menu `Build room templates` existující prefaby nechá být. Rozvržení všech místností je v `RoomTools.Normal`.

**Placeholder čísla (nejsou v B3), všechna v assetech**
- **Matka pavouků** (`MotherOfSpiders.asset`): B3 čísla 150 HP / 6 dmg / 50 XP zůstala a **neškálují se podle patra** (`scalesWithFloor = false`, jinak by měla na patře 4 259 HP a XP by bylo 86). Nové: poloměr těla 1,0, dosah útoku 1,2, **nápřah 0,6 s** (boss zčervená a udeří, jen když je hráč pořád na dosah, takže jde uhnout), nejvýš 6 pavučin o poloměru 1,2, prasklé vajíčko posledních 2 s. První úder nejdřív 0,6 s po začátku boje (konstanta v `BossAI`). Boj začne, až boss hráče uvidí (v `chaseRange` a bez zdi mezi nimi).
- **Malý pavouk** (`Spiderling.asset`, nový): 3 HP, 1 dmg, 1 XP, rychlost 4,5, útok každou 1 s, dosah 0,3, neškáluje se. Chová se jako krysa. Po smrti bosse zmizí (bez XP).
- **Truhla** pojme 10 předmětů. *(Rozložení změněno 2026-12-22 podle tebe: truhla, pod ní batoh, dole hotbar, viz výše.)*
- **Smečky:** členové se rozmístí 0,25–0,7 dlaždice kolem kotvy `EnemySpawn`. Hráč začíná uprostřed startovní místnosti.

**Vyvážení: rozhodnutí je na tobě (data v `docs/balance-bot-2026-12-22.md`)**
- **Boss je splnitelný, ale jen s uhýbáním.** S dýkou a skilly 3/3 a 4/4 vyhrál bot 4–5 z 5 bojů (podle běhu), když uhýbal nápřahu (boj asi 40 s, zbylo 3–22 HP). Při stání na místě nevyhrál ani jednou, a to ani na levelu 10. Hráč vydrží 4 zásahy (asi 9 s), dýka potřebuje 60–71 zásahů (asi 24–28 s čistého útoku).
- **Celou výpravu s dýkou a skilly 3–4 bot neprošel (0 z 20).** Umírá na patrech 2–3 (had a jed, pes, ropucha). K bossovi došel jednou, s 1–2 HP. Hráč má 22 HP a v kobce se nemá jak léčit: lektvar je jen u Martina za 10 a startovních mincí je 10. Bot je pesimistický, protože běžným nepřátelům neuhýbá.
- **Délku výpravy (12–15 min) z bota ověřit nejde.** Bot prochází patro za 10–50 s, člověk bude mnohem pomalejší.
- Možnosti: (a) nic neměnit a nejdřív udělat playtest s lidmi, (b) přidat lektvar léčení do poolu truhel (`ChestLoot.asset`, jen data; dřívější rozhodnutí „lektvar do truhel nepatří“ čeká na tebe), (c) zvednout startovní mince na 20, aby šlo koupit lektvar, (d) snížit poškození nepřátel na patrech 2–3, (e) prodloužit nápřah bosse nebo snížit jeho HP. **Doporučení:** nejdřív (a), protože bot neuhýbá. Když lidé taky umírají na patře 2–3, pak (b). B3 čísla jsem neměnil.

**Grafika (předběžná, k předělání)**
- Netopýr (+ animace letu), had, pes (+ omráčený), ropucha: nově shora a tmavší, aby ladili s tilemapou (`tools/art/pixelart.js`, náhled `tools/art/preview/enemies.png`). Matka pavouků, vajíčko, prasklé vajíčko, malý pavouk a pavučina jsou placeholdery z dřívějška. Silueta psa a ropuchy je nejslabší. Zloděje, Martina, UI rámy a tilemapu jsem neměnil.
- Schovaný had vypadá jako hromádka suti (`art.rubble`), aby byl past. Jestli má být vidět, stačí v `SnakeAI` nechat jeho sprite.

**Zvuk**
- V repu je jen `Assets/Hudba/2.wav` (smyčka z menu první hry, hraje v `Uvodni_Obrazovka`). Zvukové efekty nejsou, takže sloty v `GameConfig → Audio` jsou prázdné a nic jsem nevymýšlel. Hudbu do hry dáš přetažením klipu do slotu `Music`.

**Technické**
- ~~Windows build nejde na tomto stroji spustit.~~ Od 2026-12-22 dopoledne ho Smart App Control pouští (hra naběhla, menu česky). Zbývá ověřit počítač bez Unity (TODO 15). Pozor na změnu ikony, jména a verze, viz `docs/playtest.md`, bod 5.
- **Ladicí log** je ve výchozím stavu zapnutý v Development buildu **i v editoru** (`Debug.isDebugBuild`). Vypnout jde v `GameConfig → Playtest Log`. Bot a PlayMode testy do logu nepíšou.
- Chyba `Burst ... error code 4551` v logu Unity je způsobená Windows Application Control (blokuje nepodepsanou Burst DLL). Build neovlivňuje, ale občas shodí náhodný test; pomáhá `--burst-disable-compilation`.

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
- **Stealth set (položka 2a):** B3 má 3 gear sloty (hlava, tělo, nohy), ale legacy set má 6 kusů (čepice, kalhoty, 2 boty, 2 rukavice). Vytvořil jsem assety jen pro `CapOfStealth` (hlava, obrana 1) a `PantsOfStealth` (nohy, obrana 1). Boty a rukavice (sprity v `Assets/Textury/Items/`) nemají slot. Možnosti: (a) nechat je mimo MVP, (b) přiřadit boty k slotu nohy / rukavice k tělu jako samostatné předměty, (c) udělat z nich kus „těla“. Doporučení: (a), v MVP stačí cap + pants; tělo doplní vesnická výbava (položka 7).
- **Lektvar léčení:** legacy léčil +20 (hráč měl 10 HP); pro hráče s 20 HP jsem dal `healAmount = 10`. K ladění v playtestu.
- **Dýka** má origin `Village` (startovní zbraň, nevykoupí se a po smrti zůstává). Chléb má origin `Village`, suchar a syrové maso `Dungeon`.
- Pool truhlí (`Assets/Data/Loot/ChestLoot.asset`) je zatím suchar, čepice a kalhoty (syrové maso padá z nepřátel, ne z truhel, podle položky 8). Lektvar do truhel nepatří, dokud o tom nerozhodne uživatel.

## Položka 4: co musí udělat Tobias v editoru *(vyřešeno nocí 2026-12-22: šablony místností a aréna vznikly skriptem, viz výše)*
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

## Zablokované položky (nedělal jsem je, protože potřebují editor) *(2b vyřešeno 2026-12-22; 14 hotovo 2026-12-21; 15 připraveno 2026-12-22)*
- **2b UI inventáře, truhly a hotbaru:** nová UI nad `Inventory` (drag & drop, popis, staty, truhly z `LootTable`, hotbar 1–4) je celé UI/scéna/prefab práce a nahrazuje legacy skripty (`ItemToSlot`, `Zkouska2`, `StayHere`, `ShowIf`, `DragManager`, `ItemPresun`, `EquipManager`, `ItemAbillity`, `StatsManager`, `ItemStats`, `InventoryStats`, `ChestNaming`) závislé na jménech objektů ve scéně `Hra.unity`. Naslepo se to bezpečně udělat nedá. Model je hotový: `Inventory`, `SlotRef`, `LootTable`, `PlayerStats`.
- **14 Textové intro** a **15 Playtest build:** čistě ruční (scéna `Intro`, text podle A9, Windows build, playtest log s 3–5 testery).

## Unity vrstva, která navazuje na hotové Core (v editoru) *(celá tabulka napojena do noci 2026-12-22)*
| Co | Napojit na |
|---|---|
| Room prefaby (4 + aréna), `RoomTemplate`, `FloorBuilder` (staví patro z `FloorLayout`), `EnemyAI.patrolArea` z místnosti | `FloorGenerator`, `FloorLayout`, `EnemySpawnPlanner` |
| Spawner prefabů nepřátel podle `SpawnEntry` (nastavit `Enemy.Floor`, `EnemyDefinition`) | `EnemySpawnPlanner`, `Enemy.cs` |
| `BatAI`, `SnakeAI`, `DogAI`, `SpiderAI`+projektil pavučiny, `ToadAI`, `BossAI`, prefaby a sprity netopýra, hada, psa, ropuchy, bosse | `BatFlight`, `AmbushState`+`PoisonStatus`, `ChargerStateMachine`, `KiteBehavior`+`SlowStatus`, `TongueAttack`, `BossScheduler`+`SpiderEgg` |
| Zpomalení hráče pavučinou: vynásobit `Pohyb.moveSpeed` hodnotou `SlowStatus.SpeedMultiplier` | `SlowStatus`, `StatusEffectConfig` |
| `Player.cs`: staty z `PlayerDefinition`/`PlayerStats`, smrt → `RunFlow.ApplyDeath` a přenos do Village (místo `Time.timeScale = 0` a DeadPanel), XP do `SkillSet` místo `PlayerLevelManager` *(smrt napojena 2026-12-21 přes `PlayerDeath`)* | `PlayerStats`, `RunFlow`, `SkillSet` |
| Odstranit `PlayerLevelManager` a jeho UI (je navázaný na scény) | položka 3 |
| Scéna `Village` (Martin, studna, tlačítko Sestup, UI obchodu) | `Shop`, `VillageWell`, `ShopConfig` |
| Studna v kobce (objekt v místnosti, výběr předmětu), cesta nahoru (E) | `WellSend`, `RunFlow.ReturnToVillage` |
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
