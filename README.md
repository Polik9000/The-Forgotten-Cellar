# The Forgotten Cellar

2D roguelite hra v Unity (C#). Hráč prochází sklepem, bojuje s nepřáteli (krysy, pavouci), sbírá předměty z truhel, spravuje inventář a vybavení a snaží se dojít do cíle.

Vznikla jako projekt pro stříbrnou úroveň programu Duke of Edinburgh's International Award a slouží jako portfolio.

## Co je v kódu

- **Pohyb:** WASD nebo šipky (`Pohyb.cs`).
- **Boj:** hráč útočí na nepřátele kurzorem v dosahu; nepřátelé hlídkují po své oblasti a při přiblížení hráče ho pronásledují (`Battle/`).
- **Zkušenosti a úrovně:** za nepřátele se získává XP. Každá úroveň zvyšuje maximální zdraví a poškození (`PlayerLevelManager.cs`).
- **Inventář a vybavení:** přetahování předmětů, sloty vybavení, statistiky (`Inventorz/`).
- **Truhly:** otevírají se klávesou F (`Inventorz/Chest/`).
- **Teleporty, cílová zóna s výhrou, menu, restart a nastavení hlasitosti.**
- Scény: `Uvodni_Obrazovka` (úvodní menu) a `Hra`.

## Jak spustit

1. Nainstaluj Unity **6000.3.14f1** (Unity Hub).
2. Naklonuj repozitář a otevři složku jako projekt v Unity Hubu.
3. Otevři scénu `Assets/Scenes/Uvodni_Obrazovka` (nebo `Hra`) a spusť Play.

Projekt používá 2D Universal Render Pipeline.
