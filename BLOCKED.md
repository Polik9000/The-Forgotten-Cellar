# BLOCKED

## Předpoklady běhu (platí pro celý běh)
- **Závislost položky je splněná**, když jsou hotové její automaticky ověřitelné body a zbývá jen řádek „Čeká na ruční test: …“. Jinak by položky 3, 2b a 9 zablokovaly 6g, 12 a 13.
- Položky 14 (textové intro) a 15 (playtest build) jsou čistě ruční, nebudu je implementovat naslepo.

## Rozhodnutí k potvrzení (nezablokovalo práci)
- **Stealth set (položka 2a):** B3 má 4 gear sloty (hlava, tělo, nohy, zbraň), ale legacy set má 6 kusů (čepice, kalhoty, 2 boty, 2 rukavice). Vytvořil jsem assety jen pro `CapOfStealth` (hlava, obrana 1) a `PantsOfStealth` (nohy, obrana 1). Boty a rukavice (sprity v `Assets/Textury/Items/`) nemají slot. Možnosti: (a) nechat je mimo MVP, (b) přiřadit boty k slotu nohy / rukavice k tělu jako samostatné předměty, (c) udělat z nich kus „těla“. Doporučení: (a), v MVP stačí cap + pants; tělo doplní vesnická výbava (položka 7).
- **Lektvar léčení:** legacy léčil +20 (hráč měl 10 HP); pro hráče s 20 HP jsem dal `healAmount = 10`. K ladění v playtestu.
- **Dýka** má origin `Village` (startovní zbraň, nevykoupí se a po smrti zůstává). Chléb má origin `Village`, suchar a syrové maso `Dungeon`.
- Pool truhlí (`Assets/Data/Loot/ChestLoot.asset`) je zatím suchar, čepice a kalhoty (syrové maso padá z nepřátel, ne z truhel, podle položky 8). Lektvar do truhel nepatří, dokud o tom nerozhodne uživatel.

## Položka 4: co musí udělat Tobias v editoru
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
