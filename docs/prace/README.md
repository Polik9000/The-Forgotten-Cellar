# Rozpracovaný stav (28. 12. 2026)

Záloha věcí, které jinak nejsou v repu, před výměnou disku.

- `poznamky/feedback-from-playing-0-4-1.md`: **připomínky z hraní 0.4.1, body 1–50, seznam další práce.** Hotový je jen bod 1 (postel), na zbytku se ještě nezačalo.
- `poznamky/`: starší připomínky, rozhodnutí, nápady ze Shattered Pixel Dungeon a pravidla pro práci. Je to kopie paměti Claude Code pro tenhle projekt.
- `snimky/`: snímky, na které poznámky odkazují.
- `ulozene-hry/`: uložená hra z 27. 12. (výprava v 7. patře) a z 28. 12. (po páté výpravě) i se záznamem hraní.
- `skripty/`: spouštění Unity s hlídačem, stavba APK, balení ZIPu, snímky z videa. `%USERPROFILE%` v cestách před použitím nahradit skutečnou složkou, cesty do Tempu přepsat.

## Obnova na novém disku

1. Naklonovat repo a přepnout na `feature/tezsi-hra`.
2. Nainstalovat Unity 6000.3.14f1 (na APK i podporu Androidu).
3. Uložená hra: obsah `ulozene-hry/2026-12-28/` do `%USERPROFILE%\AppData\LocalLow\Mathé\The Forgotten Cellar\`.
4. Paměť Claude Code: `poznamky/*.md` do složky `memory` u tohoto projektu.
5. Hra na plochu: `TFC.EditorTools.BuildTools.BuildPlaytest`. Hotové APK a ZIP 0.4.1 jsou v GitHub releases.
