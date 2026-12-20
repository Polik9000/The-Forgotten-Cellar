# PROGRESS

Metrika = počet položek TODO s ověřitelnými body splněnými a zelenými testy.
Ověření: `Unity.exe -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults <mimo repo> -logFile <soubor>`;
pass = 0× `error CS` v logu, `failed="0"` a `total` odpovídá očekávanému počtu.

| Iterace | Položka | Metrika | Testů (zelených / celkem) | Poznámka |
|---|---|---|---|---|
| 0 (baseline) | – | 0 | 0 / 0 | projekt se kompiluje, 0× `error CS`, „No tests were executed“, běh ~6,5 min (první import) |
| 1 | 0 Příprava projektu | 1 | 4 / 4 | smoke test + 3 testy Build Settings (4 scény v pořadí, bez `Hra.unity`) |
