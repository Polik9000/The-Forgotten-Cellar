# Druhá kontrola připomínek k 0.4.1

1. ledna 2027 · větev `fix/playtest-0-4-1` · [původní zápis z hraní](feedback-from-playing-0-4-1.md)

## Co se změnilo po zkoušce na telefonu

- Na dvorku ukazuje zlatý kroužek na další ovládací prvek. Pokyny pro telefon i klávesnici se zalamují v rámečku. Hráč si vybere zbraň, zasáhne cvičného panáka a vyzkouší schopnost své třídy. Kruh pro další úkol vznikne až po dokončení úskoku. Držení tlačítka z předchozího kroku se nepočítá jako další klepnutí.
- Hráč sebere a sní cvičný chleba, otevře batoh a přehled schopností, vyzkouší mapu s vlastní pozicí a studnou, prohlédne si studnu lupou a dojde k ní. Cvičení z hlavní nabídky má oddělený stav. Při ukončení hry z menu se cvičná postava nemůže uložit přes rozehranou hru.
- Lupa je vlevo od mapy. Při prohlížení stojí čas. Rozhoduje místo na obrázku nepřítele, včetně vzdálené místnosti. Lupa rozliší sloup, podlahu, chodbu i zeď. Popis se přesune k opačnému okraji displeje.
- Po vypití lektvaru zůstane místo na liště průhledné. Český překlad zahrnuje i typy předmětů. V obchodě a u runotepce se dlouhé popisy zalamují. Při načtení jiné hry zmizí staré hlášky i promluvy.
- Nositele klíče označuje jemný zlatý kroužek u nohou. Zamčená truhla napoví, co hledat. Značka neprozradí maskovanou truhlu ani schovaného hada.

## Kontrola původního seznamu

Čísla odkazují na původní poznámky. Tabulka zahrnuje i chování, které už ve větvi bylo před touto revizí. U návrhů, které zůstávají otevřené, je uveden důvod.

| Body | Výsledek kontroly |
| --- | --- |
| 1, 21 | U postele a zranění při pádu se zobrazují zaokrouhlené hodnoty. Interní výpočet nadále používá desetinná čísla. |
| 2, 3, 5 | Štít se řídí držením u ruky a směrem krytu. Pohledy na postavu zepředu a zezadu zůstávají návrhem. Vyžadují další sady obrázků pro každou třídu. |
| 4, 10, 11, 35 | Prověřeno rozdělení skupin po místnostech, průchody a smyčky v nových patrech. Staré výpravy používají svá pravidla rozložení. Upraveno obcházení sousedů a pohyb krys v boji. |
| 6, 7, 8 | Šípová past může zasáhnout i hada. Zásah z pasti nepřidává zkušenost obrany, u protivníků se výnos mění podle síly. |
| 9 | Deník zaznamenává zásahy, obranu, štít, těžký úder, okolnosti smrti, přesuny věcí, obchod a krádeže. Doplněny změny fází Matky, Kostěného rytíře a bossů se dvěma fázemi. |
| 12, 17, 38 | Kontrola průběhu boje s Matkou, ústupu a výpadu rytíře a ochrany proti opakovanému omráčení. Další změny životů a časování by vyžadovaly srovnání více sestav postavy. |
| 13, 14 | Otevření batohu, schopností, truhly nebo studny pozastavuje hru. Na počítači se mapa drží přes M, na telefonu ji hráč zapíná a vypíná klepnutím. |
| 15, 40 | Střelci mají pravidla pro držení vzdálenosti. Při útěku teď i vzdálený střelec pokračuje v pronásledování. Test ověřuje bojovníka po boku podpory na devíti běžných patrech při sestupu i útěku pro 100 seedů na kombinaci. |
| 16, 32, 33 | Kostlivec při nápřahu odkryje předek, což nyní testujeme zvlášť proti zvednutému štítu včetně run. Hrobník chodí ke kostem a kope. Část nepřátel stále sdílí stejné pohyby útoku. |
| 18, 19, 20, 22 | Ověřeno chování netopýrů, přivolání pomoci u krys a krádež předmětů. Ozdobná prasklina zůstala podle přání. Nápady na další obsah jsou v [samostatném seznamu](spd-ideas.md). |
| 23, 24, 25 | U kultisty lupa vysvětluje zákaz léčení při kletbě. U ostatních nepřátel popisuje útok a možnou obranu. Aktivní účinky mají vlastní nápovědu. |
| 26 | Kontrola pastí, klíče, nálad pater, navazující rány, volby cesty, útěku, Věřiny stránky a Tomáše. Upravena značka klíče a kontrola uloženého patra. Hroty přestanou vyhodnocovat zásahy, když už výprava skončila. |
| 27, 28, 29, 30 | Ve větvi jsou zakázky od vesničanů, předávání trofejí, výroba ve vesnici, bomby a odměny za silné protivníky. Po doručení domů se trofej znovu nedává. |
| 31, 47 | Studna má samostatnou střechu a pevnou základnu. Kontrola se týká studny, všechny ostatní kulisy ve vesnici nebyly ručně obejity. |
| 34 | Přepracovaný výcvik viz výše. Nabízí se při první nové hře bez uloženého postupu. Z nabídky ho lze spustit kdykoliv znovu. |
| 36, 43 | Do odhadu zásob pro truhly se nepočítají vesnické nákupy. Hlad při souboji zůstává aktivní. |
| 37 | Podrobnosti na mapě vycházejí z Orientace a znalosti pastí. Cvičná mapa vysvětluje polohu hráče a cíl. |
| 39, 44, 48 | Zůstává možnost bojovat beze zbraně a kombinovat třídy. Vzájemné blokování hráče a nepřátel zůstává otevřené kvůli riziku uzavření úzké chodby. |
| 41, 42 | Pán zla má varování před výstřelem. Po pádu z arény následuje kostnice. |
| 45, 49, 50 | Odeslaná výbava se při vyzvednutí ve vesnici odčaruje natrvalo. Hláška ve studně vysvětluje výsledek. Kožené vybavení zůstává po smrti a lze ho vylepšovat. U run se zobrazuje účinek a určení. |
| 46 | Hra rozlišuje první a opakované setkání s bossem. |

## Jak probíhala zkouška

- V Unity 6000.3.14f1 prošlo 712 testů EditMode a 117 vybraných testů PlayMode bez přeskočení. Mezi nimi je pokračování ze souboru z 27. prosince, skutečný zásah panáka a pohyb po úskoku u všech čtyř postav, kontrola délky pokynů v češtině i angličtině, průhlednost políčka po lektvaru a odemčení truhly po smrti nositele klíče.
- Oddělení scény po doběhnutí bota zabránilo tomu, aby po jeho smrti za 2,5 s návrat do vesnice přerušil následující test kultisty.
- Na emulátoru Androidu 14 s displejem 2400 × 1080 jsem prošel český trénink přes nabídku, vstoupil do sklepa a lupou vybral krysu ve vedlejší místnosti i sloup. Po opravě úskoku jsem znovu za zloděje zasáhl panáka a použil schopnost. Kruh zůstal aktivní až do pohybu páčkou. Po odchodu z tréninku a ukončení hry měl uložený soubor výpravy stále původní čas změny a velikost. Test `PracticeFromMenu_DoesNotLeaveADummyToSaveOnQuit` porovnává i obsah souboru.
- V hotovém APK jsem dokončil výcvik u studny a přes tlačítko Pokračovat se vrátil k uloženému rytíři v prvním patře. Lupa rozpoznala sloup, krysu a netopýra. Vedle APK v místní složce `Builds/Android` je galerie devíti skutečných snímků `kontrola.html`.
- Bot `BalanceBot.Campaign(1)` začal jako zloděj na střední obtížnost. V první výpravě porazil Matku, při útěku ze šestého patra ho zabil kostlivý lučištník. Ve druhé porazil Kostěného rytíře, prošel jedenáctým patrem a ve dvanáctém ho zabil Šéf cechu. Při opakování kampaně skončily výpravy na čtvrtém a desátém patře. Konec hry bot neviděl.
- Samostatná zkouška `FullRun(1,3,Path,Dodge)` začíná s bojem a obranou na třetí úrovni. Ve dvou společných bězích padl bot u Matky po 49,3 a 56,3 s boje bez lektvarů. Stejný seed v těchto testech nezaručuje stejný výsledek souboje. Z jediného seedu nelze vyvodit, jak často by začínající hráči prohráli.
- V automatických testech Unity lze nastavit proměnnou prostředí `TFC_SILENT=1`. Ztlumí zvukové zdroje v dávkovém režimu editoru. Hra pro Windows a Android dál používá vlastní nastavení hlasitosti.
