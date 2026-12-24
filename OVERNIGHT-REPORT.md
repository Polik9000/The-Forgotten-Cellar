# OVERNIGHT-REPORT: vyvážení, mobil a příprava vydání, 24. 12. 2026

Větev `overnight/2026-12-24` (z `feature/plna-hra`), jen lokální commity. Nic se nepushlo, nemergnulo ani nikde nezveřejnilo. Zpráva z minulé noci je v historii gitu.

**Výsledek**
- **Vyvážení je hotové:** na Medium dohraje hru každá třída a stát u bosse nestačí. Měřil to bot, ne člověk.
- **Mobil:** APK je hotové (65 MB, `Builds/Android/TheForgottenCellar2.apk`), jen na šířku, a běží v emulátoru. Dřívější verze běží na Tobiasově telefonu.
- **Koncept:** žádná celá část A1–A9 nechybí, pár menších věcí jsem doplnil. Na GitHubu nejsou žádná issues.
- **Vydání:** workflow, balíček pro Microsoft Store, texty, obrázky a trailer jsou připravené. Začni v `release/README.md`.
- **Steam se platí** (100 USD za hru), takže pro něj nic připravené není. itch.io a Microsoft Store jsou zdarma.

## 1. Změněné soubory
| Oblast | Kde |
|---|---|
| Dotykové ovládání | `Assets/Scripts/MVP/UI/TouchControls.cs`, `Core/KeyHints.cs`, ikony `Assets/Textury/UI/Touch_*.png` |
| Buildy | `Assets/Editor/BuildTools.cs` (APK, OpenGL ES místo Vulkanu, se kterým hra v emulátoru padala, verze z příkazové řádky, chyba buildu vrátí kód 1) |
| Vyvážení | `Assets/Data/Enemies`, `Floors`, `TrapConfig.asset`, `Assets/Editor/ContentTools.cs` |
| Doplnění podle konceptu | skill Obrana přidává obranu, netopýři chodí po víc kusech, Zlodějské oko ukáže mimika na mapě, opravený text deníku |
| Bot a nahrávání | `Assets/Tests/PlayMode/BalanceBot*.cs` (nový `BalanceBot.Promo.cs`) |
| Vydání | `.github/workflows/release.yml`, `release/` |
| Dokumentace | `README.md` (přepsaný na dvojku), `docs/balance-bot-2026-12-24.md`, `docs/playtest.md`, `docs/art-brief.md`, `BLOCKED.md`, `TODO.md` |

**Mimo repozitář:** v Unity přibyl modul Android (po tvém potvrzení). V emulátoru zůstala nainstalovaná hra.

Tvoje vlastní změny v `ProjectSettings.asset` a `The-Forgotten-Cellar.slnx` jsem necommitoval. `CLAUDE.md` pořád tvrdí, že README je zastaralé; nesahal jsem na to, tu větu můžeš smazat.

## 2. Jak bylo ověřeno
| Kontrola | Výsledek |
|---|---|
| EditMode (`-runTests -testPlatform EditMode`) | 630 / 630 |
| PlayMode, všechny třídy `*Tests` | 80 / 80 |
| `GameLoopSmokeTest` | 4 / 4 |
| Kampaně bota na Medium | 13 ze 13 dohráno (zloděj, rytíř, mág 3 ze 3, lukostřelec 4 ze 4) |
| Kampaně na Easy / Hard | 8 z 8 / 0 ze 7, bot tam došel na patro 12–13 |
| Stání u bosse | 0 výher ze 100, s uhýbáním 100 ze 100 |
| Windows build | prošel, `TheForgottenCellar2.exe` má stejný otisk jako dřív |
| Balíček MSIX | zabalil se lokálně se zkušebními údaji, do Store se neposílal |
| Trailer | 58 s, 1920×1080, zvuk v každé vteřině; `Builds/Promo/trailer.mp4` (není v gitu) |
| Android | emulátor Pixel 7, Android 16: menu, výběr postavy, intro, dvorek, vesnice, barák, inventář, sestup do sklepa, útok, kouzlo, pauza a návrat z pozadí fungují, žádná chyba v logu, 289 MB paměti. **Nezkoušel jsem** souboj s nepřítelem, truhlu ani plynulost |

**Neověřené:** workflow na GitHubu nikdy neběžel, zkontrolovaný je jen zápis YAML. Hard nikdo nedohrál.

## 3. Otevřená rozhodnutí
Všechna jsou v `BLOCKED.md`, první sekce, i s doporučením. Nejdůležitější před zveřejněním: cena a statistiky Unity.

## 4. Co můžeš udělat jen ty
1. Založit účty na itch.io a v Microsoft Partner Center.
2. Vložit licenci Unity a klíče do nastavení GitHubu (seznam v `release/README.md`).
3. Pushnout větev a otevřít PR (text níž).
4. Smazat uloženou hru, jestli chceš čistý start. Nesmazal jsem ji, bez dozoru nic nemažu.
5. Doinstalovat v Unity Hubu Android SDK a OpenJDK, jestli chceš stavět další APK (`BLOCKED.md`, bod 1).
6. **Zahrát si:** dům a vesnice, tma v kapli, souboj s učitelem a s pánem zla, příběh, hlasitost hudby, obtížnosti a hlavně dotykové ovládání na opravdovém telefonu.

## Text pro PR
**Název:** Závěrečné vyvážení, dotykové ovládání a příprava vydání

Staví na #8. Dokončuje poslední bod plné hry (vyvážení) a připravuje vydání.
- Každá třída dohraje Medium, stát u bosse nestačí (`docs/balance-bot-2026-12-24.md`)
- Dotykové ovládání a build pro Android, jen na šířku
- Ručně spouštěný workflow: testy, Windows ZIP, MSIX, volitelně APK a itch.io
- Texty, obrázky a trailer pro obchody, návod v `release/README.md`

🤖 Generated with [Claude Code](https://claude.com/claude-code)

https://claude.ai/code/session_01Q3Y6Pj2XjWsrvyw6ZwCz9b

## Doplněk 24. 12. dopoledne

- Trailer uvádí každou postavu šikmým barevným pruhem s velkou postavou a jménem. Název je všude v propagaci a textech jen **The Forgotten Cellar**, bez dvojky.
- Hra už neukazuje prázdný panel řeči, když není co říct (`HudController`). EditMode 630/630, vybrané PlayMode testy 19/19, Windows build obnovený.
- Hra je zveřejněná jako `v0.2.0-alpha` (Android APK a Windows ZIP): https://github.com/Polik9000/The-Forgotten-Cellar/releases/tag/v0.2.0-alpha. Zdrojový kód téhle verze na GitHubu zatím není, větev je jen lokálně.
