# CLAUDE.md

## Projekt
The Forgotten Cellar 2: pixel-art extraction roguelite v Unity 2D (pokračování The Forgotten Cellar). Hra umí anglicky a česky (přepínač v nastavení), dokumentace a komentáře jsou česky.

- **Zdroj pravdy:** [`docs/koncept-a-mvp.md`](docs/koncept-a-mvp.md). Část A je celá hra, část B bylo MVP (hotové). Od 23. 12. 2026 se dělá **plná hra podle části A** kromě A10. Čísla z B3 platí dál, čísla, která dokument neuvádí, jsou předběžná v assetech a vypsaná v BLOCKED.md.
- **Plán:** [`TODO.md`](TODO.md). Pracuj položku po položce v daném pořadí, nezačínej položku s nehotovými závislostmi. Hotovou položku odškrtni až po splnění všech kritérií „Hotovo když“.
- `README.md` popisuje původní hru a je zastaralý.

## Prostředí
- Unity **6000.3.14f1**, 2D Universal Render Pipeline, Test Framework 1.6.0.
- Cesta k editoru na tomto stroji: `C:\Program Files\Unity\Hub\Editor\6000.3.14f1\Editor\Unity.exe`. Výsledky testů piš mimo repo (`-testResults <cesta>`), `TestResults*.xml` je v `.gitignore`.
- Práce běží **lokálně u uživatele**, kde je Unity nainstalované. Po každé položce ověř:
  - kompilaci a EditMode testy z příkazové řádky: `"<cesta k Unity.exe>" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults.xml -logFile -` (cestu k editoru 6000.3.14f1 zjisti z `ProjectSettings/ProjectVersion.txt` a běžných umístění, případně ji zapiš sem). Unity nesmí být zároveň otevřené na stejném projektu.
  - výsledek čti z `TestResults.xml` a z logu (chyby kompilace `error CS`).
- Logika (výpočty, stavové automaty, generátor, inventář, ukládání) je čisté C# bez `UnityEngine` v assembly `TFC.Core`, ke každé patří EditMode testy v `Assets/Tests/EditMode/`.
- Hratelnost (pocit z boje, vzhled, drag & drop) agent neověří. Ve shrnutí vždy napiš, co má uživatel vyzkoušet ručně v editoru.
- Při psaní kódu pro Unity API dávej pozor na verzi 6: `Rigidbody2D.linearVelocity`, `FindAnyObjectByType` místo `FindObjectOfType`.

## Struktura
- `Assets/Scripts/MVP/{Core,Data,Dungeon,Village,UI}`: nový kód.
- `Assets/Scripts/{Battle,Inventorz,…}`: legacy z první hry. Postupně se nahrazuje podle TODO. Nové věci do něj nepřidávej.
- `Assets/Data/`: ScriptableObject assety (nepřátelé, předměty, patra).
- `Assets/Scenes/`: `Uvodni_Obrazovka`, `Intro`, `Village`, `Dungeon`. `Hra.unity` je jen reference (mimo build).
- `Assets/Tests/EditMode/`: EditMode testy.

## Konvence
- **Čísla z B3 patří do ScriptableObject assetů**, nikdy natvrdo do kódu. Když se čísla v docs změní, uprav assety a testy, které je kontrolují.
- **Nic se neidentifikuje podle `gameObject.name`.** Žádné `name.Contains(...)` ani ukládání stavu do jmen objektů (tak fungoval starý inventář).
- Žádné `FindAnyObjectByType` / `GameObject.Find` v `Update`. Reference přes `[SerializeField]` nebo jednou v `Awake`.
- Nové identifikátory anglicky, komentáře česky. Herní texty piš v kódu anglicky přes `Loc.T` / `Loc.F` (stálé popisky `Localize`, `Loc.Key`) a ke každému přidej češtinu do `CzechTexts`, úplnost hlídá `LocTests`.
- Vstup: aktivní jsou starý i nový Input System (`activeInputHandler: 2`). Nový kód zatím používá `Input.*` jako zbytek projektu. Přechod na nový Input System by byl samostatná položka.
- S každým novým nebo přesunutým souborem v `Assets/` commituj i jeho `.meta`. Při ručním vytváření `.meta` použij nový náhodný GUID.
- Scény a prefaby (YAML) ručně neupravuj, kromě drobných a ověřitelných změn. Raději popiš, co má uživatel udělat v editoru.

## Git
- Commituj po logických celcích s popisnou zprávou.
- Na konci práce otevři draft PR, nemerguj.
