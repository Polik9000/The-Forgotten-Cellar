# The Forgotten Cellar 2

Pixelartová extraction roguelite v Unity 2D. Scházíš do sklepa pod opuštěným barákem, bojuješ, sbíráš kořist a na každém patře se rozhoduješ: hlouběji, nebo domů? Co vyneseš, je tvoje. Když umřeš, kobka si věci vezme zpátky.

![Pán zla](release/media/screenshots/shot-9-dark-lord.png)

- Čtyři postavy: zloděj, rytíř, mág, lukostřelec
- 13 pater ve čtyřech vrstvách, pokaždé jinak poskládaných
- Šest skillů, 40 schopností, runy, hlad, pasti a tři obtížnosti
- Vesnice s obchodem, specialisty a podezřením, opravy vlastního baráku
- Čeština a angličtina

Je to pokračování hry The Forgotten Cellar, která vznikla jako projekt pro stříbrnou úroveň programu Duke of Edinburgh's International Award. Zbytky první hry jsou ještě v `Assets/Scripts` mimo složku `MVP`.

## Ovládání

| Akce | Klávesa |
|---|---|
| Pohyb | WASD nebo šipky |
| Útok, použít věc v ruce | levé tlačítko myši nebo mezerník |
| Schopnost, druhé kouzlo | pravé tlačítko myši, Q |
| Hotbar | 1–4 nebo kolečko |
| Interakce | F |
| Inventář, schopnosti, mapa | E nebo Tab, K, M |
| Pauza | Esc |

## Jak spustit projekt

1. Nainstaluj Unity **6000.3.14f1** a Git LFS.
2. Naklonuj repozitář a otevři ho v Unity Hubu.
3. Otevři scénu `Assets/Scenes/Uvodni_Obrazovka` a dej Play.

Build pro Windows: menu **TFC/Build/Windows playtest (Development)**. Testy: Window → General → Test Runner.

## Kde co je

| Cesta | Obsah |
|---|---|
| `Assets/Scripts/MVP` | kód hry; `Core` je čisté C# bez Unity |
| `Assets/Data` | všechna čísla (nepřátelé, předměty, patra) |
| `Assets/Tests` | EditMode testy a PlayMode testy s botem, který hru hraje |
| `docs/koncept-a-mvp.md` | koncept hry |
| `TODO.md`, `BLOCKED.md` | plán a otevřená rozhodnutí |
| `release/` | návod na vydání, texty a obrázky do obchodů |

Část kódu, grafiky, zvuků a textů vznikla s pomocí Claude Code.
