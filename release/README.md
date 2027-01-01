# Vydání hry: krok za krokem

Všechno je jen připravené. Nic se nikam nenahrálo a workflow ještě nikdy neběžel.

## Kam vydat a kolik to stojí (zjištěno 24. 12. 2026)

| Obchod | Poplatek | Podíl obchodu | Poznámka |
|---|---|---|---|
| **itch.io** | zdarma | 10 %, dá se změnit | nejrychlejší; účet pro vydávání od 18 let, mladší se souhlasem rodiče |
| **Microsoft Store** | zdarma pro jednotlivce | 12 % u her | ověření dokladem a selfie, schvalování až 3 pracovní dny |
| Steam | **100 USD za hru** (vrátí se po 1 000 USD tržeb) | 30 % | nejméně 21 dní čekání, stránka „Coming Soon“ aspoň 2 týdny |
| Google Play | 25 USD jednou | 15 % do 1 mil. USD | od 18 let, 12 testerů po 14 dní; chce AAB, my stavíme APK |

**Doporučení:** nejdřív itch.io zdarma, posbírat ohlasy, pak Microsoft Store. Steam se platí, takže pro něj nic připravené není.
Podmínky se mění, před registrací si je u obchodu přečti znovu.

## Než cokoli zveřejníš
- [x] Hudba: Martin Lednický, souhlas je (24. 12. 2026). Uvedený je v menu hry i v textech.
- [ ] Rozhodnout cenu. Doporučuju zdarma, na itch.io s dobrovolným příspěvkem.
- [ ] Věk: pokud ti není 18, založ účty s rodičem. U Microsoft Store jsem nejnižší věk neověřil.
- [ ] Přiznat použití AI (viz níže).
- [ ] Projít `release/texts/` a přepsat, co nezní jako ty.
- [ ] Dohrát hru aspoň jednou celou ručně. Zatím ji celou hrál jen bot.

## A. itch.io
1. Založ účet na itch.io a v nastavení zapni vydávání her.
2. **Create new project:** Kind *Downloadable*, Pricing *No payments* nebo *$0 or donate*.
3. Texty: `texts/store-en.md` (případně `store-cs.md`). Cover: `media/itch-630x500.png`. Obrázky: 4–5 kusů z `media/screenshots/`.
4. Trailer nahraj na YouTube a vlož odkaz. Soubor: `Builds/Promo/trailer.mp4`.
5. Vyplň otázku na generativní AI. Stránku nech jako **Draft**.
6. Nahraj ZIP s hrou z GitHub Releases (nebo z workflow) a zaškrtni Windows. **Nebal `Builds/Windows`:** to je vývojářský build, který poslouchá na síti, a proto se Windows ptají na firewall. Přidej návod z `texts/itch-install.md`, stáhni a vyzkoušej. Pak teprve **Public**.

Windows u nepodepsané hry ukáže varování a zapnuté Smart App Control ji zablokuje úplně. Ve verzi z Microsoft Store tohle odpadá, protože ji podepíše Store.

## B. Microsoft Store
1. Registrace jednotlivce: <https://storedeveloper.microsoft.com> (doklad a selfie).
2. V Partner Center založ novou hru typu **MSIX** a rezervuj název `The Forgotten Cellar`.
3. V **Product identity** najdeš tři hodnoty, které patří do proměnných na GitHubu: `Package/Identity/Name` → `MSIX_IDENTITY_NAME`, `Package/Identity/Publisher` → `MSIX_PUBLISHER`, `PublisherDisplayName` → `MSIX_PUBLISHER_NAME`.
4. Spusť workflow s verzí aspoň `1.0.0` a stáhni balíček `.msix`. Jde to i doma: `release/msix/pack.ps1` (potřebuje Windows SDK).
5. První odeslání je ruční: balíček, texty, obrázky, dotazník na věk (IARC), zásady soukromí (`texts/privacy.md` je potřeba někam vyvěsit, stačí veřejná stránka na GitHubu).
6. Zdůvodnění `runFullTrust`: *“The game is a Win32 Unity application packaged as MSIX. It needs full trust only to run its executable. It does not install services or drivers.”*

| Obrázek pro Store | Soubor v `media/` |
|---|---|
| Poster 1440×2160 | `poster-1440x2160.png` |
| Box art 2160×2160 | `box-2160x2160.png` |
| Super hero 3840×2160 (bez textu) | `hero-3840x2160.png` |
| Ikona 300×300 | `ikona-300.png` |
| Snímky 1920×1080 | `screenshots/` |

## C. GitHub Action
`.github/workflows/release.yml` se spouští jen ručně: **Actions → Vydání → Run workflow**. Tlačítko se objeví až po mergi do `main`.
Pustí testy, sestaví Windows verzi a udělá ZIP. MSIX přidá, když jsou vyplněné proměnné. APK a nahrání na itch.io jsou volitelné.

**Settings → Secrets and variables → Actions:**

| Druh | Jméno | Co to je |
|---|---|---|
| Secret | `UNITY_LICENSE` | obsah souboru `.ulf` z `C:\ProgramData\Unity\` |
| Secret | `UNITY_EMAIL`, `UNITY_PASSWORD` | účet Unity; heslo nesmí začínat `@` (chyba v unity-builderu) |
| Secret | `BUTLER_API_KEY` | itch.io → Settings → API keys |
| Variable | `ITCH_TARGET` | `uzivatel/nazev-hry` |
| Variable | `MSIX_IDENTITY_NAME`, `MSIX_PUBLISHER`, `MSIX_PUBLISHER_NAME` | z Partner Center |

V **Settings → Environments** založ `itch` a přidej sebe jako *Required reviewer*. Bez toho by se po zaškrtnutí nahrávalo bez schválení.

## Přiznání AI
Obchody se na generativní AI ptají. Pravdivá odpověď je ano: kód, část grafiky, zvukové efekty ze skriptu a texty vznikly s Claude Code. Hudba je od člověka, část grafiky je tvoje.

## Jak obrázky a video vznikly
Je to skutečná hra, kterou hraje bot. Nově se nahrají testy `BalanceBot.RecordTrailer` a `BalanceBot.RecordStoreArt` (PlayMode, s grafikou, výstup do složky v proměnné `TFC_OUT`). Trailer není v gitu kvůli velikosti (48 MB).
