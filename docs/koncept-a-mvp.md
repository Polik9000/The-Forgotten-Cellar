# The Forgotten Cellar: koncept a MVP

Verze z 18. 10. 2026. Část A je celá vize hry, část B je první hratelná verze (MVP), která má ověřit, jestli hra baví. Tento dokument nahrazuje všechny dřívější pracovní soubory.

---

# Část A: Koncept

## A1. O hře

Pixel-art roguelite s vynášením lootu (Unity 2D, hra v angličtině a češtině). Lezeš do prokletého sklepa pod opuštěným barákem, bereš, co uneseš, a rozhoduješ se, jestli jít hlouběji, nebo se vrátit. Nahoře ve vesnici proměníš kořist v trvalá vylepšení. Na dně čeká pán zla, nekromant, kvůli kterému se v kobce pořád rodí stvůry. Jeho porážkou hra končí.

**Jádro hry je jedno rozhodnutí: jít hlouběji, nebo domů?** Všechno ostatní mu slouží.

## A2. Herní smyčka

1. **Vesnice:** vyzvedneš věc ze studny, nakoupíš a naučíš se nové věci u specialistů.
2. **Sestup:** vždy začínáš ve sklepě (1. patro). Patra jsou při každém sestupu jiná, protože pán zla přeskupuje podzemí (viz A9).
3. **Cestou:** nepřátelé, pasti, truhly, hlad. Jednou za výpravu můžeš poslat předmět studnou nahoru, po druhé opravě studny dva. *(rozhodl Tobias 26. 12. 2026)*
4. **Návrat a útěk:** na začátku každého patra jsou schody nahoru. *(rozhodl Tobias 26. 12. 2026)* Z prvního patra a po poražení posledního bosse vedou rovnou domů. Odjinud začíná **útěk**, protože pán zla tě nechce pustit: jedno krátké patro za každou navštívenou vrstvu, od té současné po sklep (ze sklepa 1, z krypt 2, z kaple 3), a pak vesnice.
   - Útěkové patro má 4–5 místností s dlaždicemi, ovzduším a nepřáteli své vrstvy (4–5, bez mimika). Schody nahoru jsou nejmíň tři dveře daleko a v místnostech na cestě k nim někdo stojí. *(rozhodl Tobias 27. 12. 2026)* Nejsou v něm truhly, pasti, deníky, zamčená truhla, studna ani boss. Začínáš ve startovní místnosti, schody nahoru jsou v nejvzdálenější, dolů se nejde a zpátky taky ne.
   - Nepřátelé mají sílu patra, na kterém ses otočil (životy, poškození, brnění, štít i XP), i ve sklepě. Vědí o tobě od začátku a loví tě; po příchodu je krátká chvilka milosti a do startovní místnosti nesmí.
   - Hlad ubývá dál rychlostí dané vrstvy, prsten při útěku neléčí. Smrt je obyčejná smrt, teprve na konci jsi doma se vším, co neseš.
   - Když útěk začínáš z patra s nevyužitou studnou a neseš věc z kobky, kterou by vzala, hra se jednou zeptá (stačí stisknout znovu).
5. **Smrt:** prsten tě přenese nahoru, ale výbava z kobky zůstane dole.

## A3. Pravidla smrti

| Zůstane | Ztratíš |
|---|---|
| mince | výbavu z kobky, kterou máš u sebe |
| výbavu koupenou ve vesnici (slabší než z hlubších pater) | runy v ní |
| odčarovanou výbavu | jídlo a spotřební věci z kobky |
| předmět poslaný studnou | |
| levely skillů | |

**Hlavní cesta, jak dostat silnou věc z kobky do bezpečí, je studna** (1 předmět za výpravu, po druhé opravě 2) nebo živý návrat, hlouběji než na prvním patře přes útěk (A2). *(rozhodl Tobias 26. 12. 2026)* Smrt při útěku se počítá jako každá jiná. Odčarování existuje jen jako drahá služba ve vesnici.

**Vypnutí hry není smrt** (rozhodnuto 24. 12. 2026): rozehraná výprava se průběžně ukládá a Pokračovat vede na stejné místo v kobce.

## A4. Postavy

Čtyři třídy, každá s pasivkou a schopností na pravé tlačítko. Vzhled postav je inspirovaný reálnými lidmi. Postavy označené „(doplní se)“ můžou vzniknout podle kohokoli z lidí, kteří se na hře budou podílet.

| Postava | Třída | Pasivka | Pravé tlačítko |
|---|---|---|---|
| Kryštof | Zloděj | pasti ho zraní méně, krádeže ve vesnici s mnohem vyšší šancí | úskok nebo krátká neviditelnost |
| Kuba | Mág | víc many, kouzlo Vaření od začátku | kouzlo (ohnivá koule, štít…) |
| (doplní se) | Rytíř | víc HP a obrany, pomalejší | blok nebo úder štítem |
| (doplní se) | Lukostřelec | útok na dálku, rychlejší | průstřel nebo odskok |

**Ovládání:** WSAD pohyb, levé tlačítko útok, čísla hotbar, pravé tlačítko schopnost třídy. Druhou aktivní schopnost má každá třída na Q. *(rozhodl Tobias 27. 12. 2026)*
**Souboj** *(rozhodl Tobias 27. 12. 2026)***:** rány nejdou přes zeď (kromě ducha). Blok zepředu vydrží asi čtyři rány, pak praskne a tři vteřiny se spravuje; rytíři po druhém učení nepraskne. Těžký úder při minutí zakymácí hráčem, zásah do nápřahu útok přeruší. Rána do nepřítele, který o hráči neví nebo spí, bolí dvakrát, dýkou třikrát; rána do zad hráče 1,25krát. Část nepřátel spí.
**Obtížnosti:** Easy / Medium / Hard násobí staty nepřátel, rychlost hladu a citlivost vesnice. *(rozhodl Tobias 26. 12. 2026)* Cíl jsou výpravy do dohrání: Lehká 6–8, Střední 12–15, Těžká 20 a víc. Každá má variantu Mírnější, Doporučená a Ostřejší a jde si nastavit i vlastní hodnoty. Kořist sama na pána zla stačit nemá, rozhodují vylepšení z vesnice.

## A5. Podzemí

- **Patra** se skládají z ručně kreslených místností (dveře, spawn body pro nepřátele a truhly, oblast hlídkování). Schody dolů jsou v nejvzdálenější místnosti. Hlouběji jsou silnější nepřátelé, lepší loot a rychlejší hlad. 4 vrstvy po 2–4 patrech, celkem zhruba 10–15 pater.
- **Pasti:** hroty, šipky ze zdi, propadla. Nebojuješ s nimi, ale můžou tě zabít. Propadlo vezme díl plných životů (12 %) a brnění proti němu nepomůže; hroty zraní i nepřítele, který tě honí. *(rozhodl Tobias 27. 12. 2026)*
- **Truhly** nedají jídlo ani lektvary, když jich máš u sebe dost; komu jídlo dlouho nepadlo, tomu ho truhla dá určitě. *(rozhodl Tobias 27. 12. 2026)*
- **Truhly:** výbava z kobky, jídlo, runy a malá šance na mince.
- **Hlad:** ukazatel pomalu klesá, hlouběji rychleji, a na nule ztrácíš HP. Jídlo z vesnice je výživné, ale zabírá místo. Jídlo z truhel je méně výživné. Syrové maso z nepřátel má šanci na otravu, kterou odstraní kouzlo Vaření.
- **Studna** vede až dolů. Za výpravu pošleš nahoru jeden předmět do určité váhy. *(rozhodl Tobias 26. 12. 2026)* Stojí na druhém a třetím patře každé vrstvy (2, 3, 6, 7, 10, 11). Neopravená uveze váhu 4, po první opravě 8 (všechno), po druhé zůstane na 8 a za výpravu vezme dvě věci.
- **Útěk** (A2): po schodech nahoru hlouběji než na prvním patře se domů musí probojovat přes krátké patro každé navštívené vrstvy. *(rozhodl Tobias 26. 12. 2026)*

## A6. Vrstvy, nepřátelé a bossové

**Pravidla pro nepřátele:** každý nepřítel nutí hrát jinak (uhnout, obejít, zabít přednostně). Slabina je bonus, ne podmínka: každého nepřítele zabije každá třída, správný nástroj jen zrychlí boj.

| Vrstva | Prostředí | Boss |
|---|---|---|
| **The Cellar** | sklep, naštvaná a zvětšená zvířata | Matka pavouků |
| **The Elven Crypts** | rozvaliny prastarého elfího města a jeho hrobky | Kostěný rytíř |
| **The Shadow Chapel** | podzemní komplex kultu ve tmě, na konci kaple | tvůj učitel |
| **The Bone Throne** | trůnní síň nekromanta | pán zla |

### The Cellar

Pořadí nepřátel: krysa → netopýr → had → pes → pavouk → ropucha. Patro 1: krysa a netopýr. Patro 2: + had a pes. Patro 3: všichni. Patro 4: boss.

| Nepřítel | Co dělá | Jak na něj |
|---|---|---|
| Krysa | rychlá, slabá, ve smečkách | zásahy do skupiny |
| Netopýr | létá cik-cak v hejnu | počkat, až se zastaví |
| Had | schovaný v suti, vyskočí a otráví | dívat se pod nohy |
| Sklepní pes | rozběhne se proti tobě | uskočit stranou, pak je chvíli bezbranný |
| Pavouk | plive pavučinu, která zpomalí | uhýbat, zabít zdálky |
| Obří ropucha | jazykem tě přitáhne | držet se z dosahu nebo za překážkou |

**Matka pavouků:** obří pavouk. Zapřádá místnost pavučinami a klade vajíčka, ze kterých se líhnou malí pavouci. Vajíčka jde rozbít dřív, než se vylíhnou. Skáče na místě nahoru a dolů: kruh na zemi ukáže, odkud utéct, a po dopadu je chvíli omráčená. Pod půlkou životů skáče častěji. Kdo byl v kobce víckrát, na toho hází i provaz z pavučiny. *(rozhodl Tobias 27. 12. 2026)*

### The Elven Crypts

Bílý kámen, kořeny a zarostlé sloupy, pod nimi hrobky. Kostlivci jsou padlí elfí vojáci.

| Nepřítel | Co dělá | Jak na něj |
|---|---|---|
| Kostlivec voják | štít zepředu, otáčí se pomalu, štít má vlastní životy | obejít, nebo rozbít štít |
| Kostlivec lučištník | drží odstup a střílí | krýt se, dorazit zblízka |
| Sliz | po smrti se rozdělí na 2 menší | oheň ho spálí bez rozdělení |
| Duch | prochází zdmi, fyzický útok ho zraní napůl, při vlastním útoku se zhmotní | magie kdykoli, ostatní při jeho útoku |
| Hrobník | oživuje padlé kostlivce | zabít jako prvního |
| Mimik | vypadá jako truhla | Zlodějské oko ho prozradí |

**Kostěný rytíř:** po „smrti“ se jednou složí zpátky, pokud nerozbiješ jeho urnu na kraji arény. Do prvního pádu je urna zapečetěná, pak je na ni 6 s. *(rozhodl Tobias 27. 12. 2026)*

### The Shadow Chapel

Je tu tma a vidíš jen kolem sebe. Pochodně, kouzlo Světlo nebo lucerna z vesnice dosah zvětší.

| Nepřítel | Co dělá | Jak na něj |
|---|---|---|
| Stín | ve tmě neviditelný, na světle zranitelný | pochodeň, kouzlo Světlo |
| Kultista | kletba: dočasně tě nejde léčit | přerušit ho, než dokončí |
| Imp | ukáže značku, kam se teleportuje, ohnivou kouli viditelně nabíjí | počkat u značky, uhnout výstřelu |
| Kamenný golem | pomalý, velmi odolný | nabitý těžký úder, runa Led |
| Červ | vynoří se ze země pod tebou | sledovat praskliny v zemi |

Na konci vrstvy, v kapli, čeká **tvůj učitel**:

| Třída hráče | Učitel | Jak bojuje |
|---|---|---|
| Mág | Arcimág | meteory (na zemi kruh dopadu), magická bariéra zrušitelná rozbitím krystalů, přitažení do středu arény, ve 2. fázi tvoje kouzla |
| Rytíř | Velitel | výpad přes arénu, štítová hradba (zepředu nezranitelný), válečný pokřik, drtivý úder do země |
| Lukostřelec | Mistr lovec | aréna plná pastí, drží odstup, schovává se ve stínu, lovecký pes |
| Zloděj | Šéf cechu | neviditelnost, kouřové bomby, kopie sebe sama, ukradne ti předmět a vrátíš si ho zásahem |

Před bojem a mezi fázemi mluví a je vidět, že s tebou počítal jako s obětí.

### The Bone Throne: pán zla

Nekromant, který **ovládá i samotné podzemí**. Viz A9.

1. Bojuješ s pánem zla. Aréna se mění: zvedají se a propadají kusy podlahy, ze země vyrážejí kamenné hroty (místo dopadu se předem ukáže prasklinami).
2. Na 3/4 života vyvolá **nemrtvou Matku pavouků**. Dokud žije, je pán zla nezranitelný a léčí se přes ni viditelným paprskem.
3. Na 2/4 života stejně vyvolá **Kostěného rytíře**.
4. Na 1/4 života vyvolá **tvého nemrtvého učitele**.
5. Poslední fáze bez pomocníků: pán zla rozlamuje arénu na ostrůvky a mezi nimi je propast. Zbývá mu čtvrtina života plus to, co si stihl doléčit, takže fáze netrvá příliš krátce.

Vyvolaní bossové jsou slabší verze originálů.

## A7. Vesnice

- **Tři místa** *(podle Tobiasova náčrtu z 23. 12. 2026)*: dvorek s cestou, plotem, studnou a barákem, vnitřek baráku a samotná vesnice. Po cestě nahoru se jde do vesnice, dolů zpátky.
- **Barák:** základna, jako jediný dům se dá projít. Uvnitř je truhla, postel, dílna a vstup do sklepa. Opravy přidají úložiště, postel (bonus HP na začátku výpravy) a dílnu.
- **Městečko:** náměstí s kašnou a trhem, domy těsně vedle sebe a obyvatelé, kteří jen tak chodí nebo si povídají (nejde s nimi mluvit).
- **Domy ve vesnici:** každý člověk stojí před svým domem a nad ním je cedule s obrázkem a jménem, aby bylo zdálky poznat, kdo je kde.
- **Studna:** vyzvedneš předmět poslaný z kobky. Opravy zvyšují nosnost a přidají zámek.
- **Obchodník Martin:** nákup a prodej: jídlo, lektvary, oblečení, lucerna a materiál na opravy. Zbraně neprodává. *(rozhodl Tobias 26. 12. 2026)*
- **Specialisté:** stopař, překupník, rytíř, lukostřelec, mág, kněz. Učí stropy skillů a nové schopnosti.
- **Zbraně u specialistů** *(rozhodl Tobias 26. 12. 2026)*: mág prodává hůl, lukostřelec luk a rytíř sekeru. Koupit si je může každá třída; komu zbraň patří, platí méně (B3); sekera patří rytíři i zlodějovi, oba bojují zblízka. S cizí zbraní se útočí podle ní a roste skill, který k ní patří, od úrovně 1. Truhly dál dávají jen zbraně vlastní třídy.
- **Už máš** *(rozhodl Tobias 26. 12. 2026)*: co stačí mít jednou (oblečení, lucerna, zbraň), zůstane v obchodě na svém místě zašedlé a nejde koupit ani ukrást, dokud to hráč má u sebe, na sobě, v úložišti doma nebo ve studni. Po ztrátě to jde koupit znovu. Lepší kus do stejného místa nákup neblokuje. Jídlo, lektvary a materiál jdou koupit vždycky.
- **Lidé ve vesnici** prodávají kromě učení i přípravu na jednu výpravu: rytíř nabroušenou čepel, lukostřelec ostré šípy, mág nabitý krystal, stopař jídlo na cestu, kněz požehnání. Překupník má dýku. *(rozhodl Tobias 27. 12. 2026)*
- **Runotepec:** vkládá runy a po každé výpravě draze prodá jednu náhodnou nejslabší. *(rozhodl Tobias 27. 12. 2026)* **Odčarovač:** za hodně mincí odčaruje výbavu z kobky.
- **Podezření:** ukazatel, jak moc jsi vesnici nápadný.
  - Roste, když prodáš hodně věcí naráz, chodíš v brnění, máš moc peněz nebo tě chytí při krádeži.
  - Klesá samo mezi výpravami, úplatky, darem chrámu nebo obyčejným oblečením.
  - Následky: vyšší ceny, v plné verzi i prohlídky stráží, vykradená studna a útok.
  - Krást může každý, ale vyplatí se to hlavně zlodějovi. Podezření má hráče jen trochu brzdit.

## A8. Postup

### Měna
Jediná měna jsou **mince**. Zůstávají i po smrti. Dole jsou vzácné, hlavní příjem je prodej vynesené výbavy.
**Za mince se platí:** stropy a schopnosti u specialistů, zbraně (u specialistů) a výbava, jídlo, runy, odčarování a opravy.

### Skilly
- **Level skillu roste používáním.** Každý level dá malý pasivní bonus a je trvalý. Level postavy nahrazují levely skillů.
- **Grind je dobrovolná pomoc:** kdo se zasekne, může si skilly vygrindit a hra mu půjde snáz. Hra musí jít dohrát i bez grindu, jen je těžší.
- **Strop:** na levelu 10 a 20 se skill zastaví. Specialista ho za mince zvedne a naučí novou vlastnost.
- **Schopnosti:** učíš se je u specialisty za mince. Každá vyžaduje určitý level skillu.

| Skill | Roste | Pasivně | Strop 10 | Strop 20 | Schopnosti k naučení | Specialista |
|---|---|---|---|---|---|---|
| Chůze | chozením | rychlost, menší spotřeba jídla | úskok | sprint | Tichý krok, Vytrvalec, Lehká noha, Orientace | stopař |
| Lootění | otevíráním truhel | víc a lepší předměty | Zlodějské oko | Šťastná ruka | Detektor pastí, Paklíč, Kapsář, Řezník | překupník |
| Boj na blízko | útoky zblízka | síla, rychlost útoku | těžký úder | otočka | crit šance, crit bonus, úder štítem, protiútok, krvácení | rytíř |
| Boj na dálku | střelbou | dosah, nabíjení | míření | průstřel | dvojitý výstřel, jedovaté šípy, odskok, pokládání pastí | lukostřelec |
| Magie | kouzly | mana, síla kouzel | druhé kouzlo v hotbaru | nabité kouzlo | ohnivá koule, řetězový blesk, ledová past, léčení, Světlo, Vaření | mág |
| Obrana | blokováním a zásahy | obrana, HP | blok | Poslední vzdor | regenerace, trny, pevný postoj, odolnost proti jedu | rytíř, kněz |

### Runy
- Zbraně a brnění mají 0–3 sloty, lepší předměty víc. Runy jsou vzácné.
- **Oheň** (zapálí), **Jed**, **Led** (zpomalí), **Krev** (léčí z útoků), **Kámen** (obrana), **Vítr** (rychlost).
- Tři stejné runy se spojí do silnější. Vyjmutí runu zničí, nebo stojí mince.
- Runa je součástí předmětu, takže při smrti o ni přijdeš spolu s ním.

## A9. Příběh

- **Úvod:** po výběru postavy komiks nebo animace. Učitel dá postavě mapu k opuštěnému baráku se studnou. Uvnitř je vstup do podzemí, u kterého najde **prsten**.
- **Učitelé** (arcimág, velitel, mistr lovec, šéf cechu) slouží pánovi zla. Mapu dali svým žákům, protože je naučili tak málo, že z nich budou snadné oběti. Proto jsou nepřátelé postupně silnější.
- **Vesnice něco ví:** lidé s mapou v baráku mizí. Proto je vesnice podezřívavá. Pravdu skládáš z deníků a rozhovorů se specialisty.
- **Pán zla hýbe zemí.** Proto je podzemí při každém sestupu jiné. Přeskupuje chodby, aby se z něj nikdo nedostal a aby si nikdo nezapamatoval cestu. V boji zemi používá jako zbraň.
- **Kletba kobky** působí na smrt, ne na věci. Dokud žiješ, kořist je tvoje. Když umřeš, kobka si vezme zpátky, co je její, a prsten zachrání jen tebe. Studna je z materiálu, který kletbu ruší. Mince a vesnická výbava nejsou z kobky. (Proč mince zůstávají, když je nacházíš dole, se ještě domyslí, třeba že prsten chrání obyčejný kov.)
- **Pán zla** je nekromant. Oživuje mrtvé, a proto se kobka plní stvůrami. U povrchu je jeho moc slabá a jen mění zvířata. Jeho nemrtví jsou i dřívější dobrodruzi s mapou.
- **Konec:** porážka pána zla v The Bone Throne.

## A10. Odloženo na později

Vyvolávání jednotek (oživené sošky) a elitní nepřátelé s náhodnými vlastnostmi.

---

# Část B: MVP

## B1. Co má MVP ověřit

**Baví smyčka „hlouběji, nebo domů“ v real-time boji?**

Úspěch znamená, že většina z 3–5 testerů po smrti nebo návratu sama chce jít znovu dolů. **Časový limit: 6 týdnů.**

## B2. Obsah MVP

| Je v MVP | Není v MVP |
|---|---|
| 1 třída: **Zloděj Kryštof** (sprite i boj na blízko už existují) | ostatní třídy |
| The Cellar: 3 patra + místnost s bossem | vrstvy 2–4 |
| 6 nepřátel sklepa + Matka pavouků | ostatní nepřátelé, učitelé, pán zla |
| generování pater z ručních místností | |
| hlad, studna, pravidla smrti, návrat nahoru | runy, odčarování, podezření |
| vesnice jako jedna obrazovka: obchodník a studna | specialisté, barák s opravami |
| 2 skilly: Boj na blízko, Obrana | stromy schopností, stropy |
| ukládání postupu | |
| krátké textové intro | komiks, deníky, dialogy |

## B3. Čísla (výchozí, upraví se při testování)

**Výprava:** celá výprava až k bossovi trvá 12–15 minut. Patro má 6–8 místností a 6–10 nepřátel.

| Patro | Nepřátelé |
|---|---|
| 1 | krysa, netopýr |
| 2 | + had, pes |
| 3 | všichni |
| boss | Matka pavouků |

| Nepřítel | HP | Poškození | Zvláštnost | XP |
|---|---|---|---|---|
| Krysa | 5 | 2 | rychlá (o něco pomalejší než hráč), ve smečkách | 2 |
| Netopýr | 4 | 1 | létá cik-cak | 2 |
| Had | 8 | 2 + jed | schovaný, vyskočí | 4 |
| Pes | 12 | 4 | rozběh | 5 |
| Pavouk | 10 | 3 | pavučina zpomalí | 5 |
| Ropucha | 15 | 3 | jazykem přitáhne | 6 |
| Matka pavouků | 210 | 6,5 | pavučiny, vajíčka s pavoučky, skok, provaz po několika setkáních | 50 |

Hlouběji mají nepřátelé +20 % HP a poškození za každé patro.

**Hráč:** 20 HP. Inventář 12 slotů, 3 sloty na výbavu (hlava, tělo, nohy), hotbar 4 sloty. Zbraň vlastní slot nemá: drží se v ruce z hotbaru jako v Minecraftu a levé tlačítko použije to, co hráč drží (zbraní udeří, jídlo sní, lektvar vypije). *(Rozhodl Tobias 22. 12. 2026.)*

**Hlad:** ukazatel 100. Na 1. patře ubude 1 bod za 3 s (plný vydrží asi 5 minut), na každém dalším patře o 20 % rychleji. Na nule ztrácíš 1 HP za 2 s. Dokud je sytost aspoň 30, zraněnému přibude 1 HP za 150 s (asi jedno za patro). Chléb z vesnice +40 (zabírá slot), suchar z truhly +15, syrové maso +15 s 20% šancí na otravu (1 HP/s po dobu 5 s).

**Chování po prvním hraní (23. 12. 2026):** nepřítel o hráči neví, dokud ho v místnosti neuvidí (nebo nedostane ránu); do té doby chodí náhodně po místnosti. Když ho ztratí z očí, ještě 2,5 s ho hledá a pak zase hlídkuje. Smečka se svolá. Kdo už honí, jde za hráčem chodbami i do dalších místností; do startovní místnosti nesmí. Po ztrátě se vrátí domů. Pes v chodbě neútočí rozběhem. Když do hráče za rozběhu narazí, zarazí se a je omráčený jako po nárazu do zdi. Ropucha jazykem hráče na 0,75 s omráčí. Na zkoušku je v kobce mapa patra: malá vpravo nahoře, pod M velká.

**Ekonomika**

| Položka | Cena |
|---|---|
| Chléb | 3 mince |
| Lektvar léčení | 10 mincí |
| Vesnická výbava (kus) | 15–40 mincí |
| Zbraň od specialisty, vlastní třída *(rozhodl Tobias 26. 12. 2026)* | 40 mincí |
| Zbraň od specialisty, cizí třída *(rozhodl Tobias 26. 12. 2026)* | 60 mincí |
| Prodej běžné výbavy z kobky | 5 mincí |
| Prodej vzácné výbavy z kobky | 20 mincí |
| Prodej jídla z kobky | 1 mince |

Truhla: 1–2 předměty, z toho nejvýš jedno jídlo (ve sklepě v 50 % truhel), 40% šance na 2–6 mincí (v kryptách 4–10). Syrové maso padá z nepřátel v 12 %. Kožená čapka a záplatované kalhoty mají obranu 1,5. Když by zůstala prázdná, dá mince.

**Skilly:** XP = XP nepřítele, hlouběji ×1,2 za patro. Boj na blízko +3 % poškození za level, Obrana +1 HP za level. Level 1–10, potřebné XP rostou o 10 % za level. Hráč bez grindu má u bosse zhruba level 3–4 a musí boss zvládnout. S grindem až na level 10 je boss výrazně snazší.
