# Art brief: The Forgotten Cellar 2 (chybějící grafika pro MVP)

> **Stav k 24. 12. 2026:** zadání je z doby MVP. Všechna místa už mají aspoň předběžnou grafiku ze skriptu (`tools/art/pixelart.js`), takže teď jde o překreslování, ne o doplňování. Prompt níž mluví o větvi `feature/mvp-cellar` a o jediné postavě, před použitím ho uprav.

Tohle je zadání pro generátor obrázků. Připravila ho Claude Code po implementaci logiky MVP. Kód je hotový, ale většina nepřátel, předmětů, vesnice a dungeonových objektů nemá grafiku (v assetech je `sprite: {fileID: 0}` / `icon: {fileID: 0}`). Finální pixel art kreslí Tobias, tohle jsou návrhy a placeholdery, které se dají rovnou použít v editoru.

Repo: `Polik9000/The-Forgotten-Cellar`, větev `feature/mvp-cellar`. Zdroj pravdy o hře: `docs/koncept-a-mvp.md` (část A vize, část B MVP). Seznam všeho, co chybí, je i v tomto souboru níže.

---

## PROMPT (zkopírovat do ChatGPT)

You are a pixel-art game artist. I am making **The Forgotten Cellar 2**, a 2D top-down pixel-art extraction roguelite (Unity 2D). The player is a thief called Kryštof who goes down into a dark cellar, fights small monsters, loots chests, gets hungry, and goes back up to a village to trade. The mood is dark, damp, slightly comic. The game is in English.

Please draw the missing sprites listed below. You have access to the GitHub repo `Polik9000/The-Forgotten-Cellar` (branch `feature/mvp-cellar`). Read `docs/art-brief.md` and `docs/koncept-a-mvp.md` there, and look at the existing art for the style before you draw anything:

- Enemies: `Assets/Textury/Nepřátelé/Krysa.png`, `Pavouk.png`
- Items: `Assets/Textury/Items/*.png` (Dagger, HealingPotion, CapOfStealth, PantsOfStealth, ...)
- Chest: `Assets/Textury/Truhla_Zavrena.png`, `Truhla_Otevrena.png`
- UI: `Assets/Textury/UI/` (Hotbar.png, Hrac_INV.png, Health.png, Chest_INV.png, ...)
- Tiles: `Assets/Tilemaps/netilemap_cesta-rozborena 1.png`
- Player: `Assets/Textury/zlodej/SL.png`, `SR.png`
- Menu screen for overall look: `Assets/Scenes/Uvodni_Obrazovka.unity` (I attached a screenshot)

### Hard technical rules (match the existing assets exactly)
- True pixel art, **no anti-aliasing, no blur, no gradients, no sub-pixel shading**. Each art pixel must be exactly one pixel in the file. Unity imports with Point filter and 100 pixels per unit.
- **Transparent PNG background**, one sprite per file, no drop shadow baked in, no text in the sprites.
- The base grid is **15x15 px** (all current enemies, items and tiles are 15x15). Reference screen is 240x135 px (a 1920x1080 screen divided by 8). Sprites are drawn small and scaled up by the engine.
- Palette: dark cellar greys (bricks around #2a2a2a to #4a4a4a), near-black outlines, muted purple-grey fur (rat), black with red eyes (spider), warm brown wood for chests and the orange (#b4501c-ish) of the menu buttons as the one warm accent. Sample the real colours from the attached files. Keep to roughly 8 to 12 colours per sprite.
- Perspective: the same as `Krysa.png` and `Pavouk.png` (top-down with a slight side view, creature head pointing to the **left**). Items are shown flat like `Dagger.png`.
- Keep a clear 1 px dark outline so everything reads on a dark floor.
- File names must be exactly as listed (PascalCase, `.png`) so I can drop them into the folders given.

### A. Enemies (15x15 each; also give a 2-frame move strip 30x15 named `<Name>_Move.png`)
| File | Target folder | What it is |
|---|---|---|
| `Bat.png` | `Assets/Textury/Nepřátelé/` | Small bat, wings spread, erratic flyer. 4 HP enemy, should look fast and a bit comic. Move strip: wings up / wings down. |
| `Snake.png` | `Assets/Textury/Nepřátelé/` | Small snake coiled and ready to strike, a bit venomous green or sickly yellow so it differs from the rat. |
| `Dog.png` | `Assets/Textury/Nepřátelé/` | Feral cellar dog, stocky, grey-brown, bared teeth. Also `Dog_Stunned.png` (dazed, stars or tongue out) and a `TelegraphMark.png` (7x15 red exclamation mark shown over its head before it charges). |
| `Toad.png` | `Assets/Textury/Nepřátelé/` | Giant toad, wide and squat, 15x15 is fine. Also `Toad_Tongue.png` (a 15x5 pink tongue segment that can be stretched). |
| `MotherOfSpiders.png` | `Assets/Textury/Nepřátelé/` | **Boss**, a huge spider, **48x48 px**, same black body and red eyes as `Pavouk.png` but much more menacing, egg sac on its back. 2-frame move strip 96x48. |
| `Spiderling.png` | `Assets/Textury/Nepřátelé/` | Tiny baby spider hatched from eggs, **9x9 px**. |
| `SpiderEgg.png` | `Assets/Textury/Nepřátelé/` | Pale egg sac, **11x11 px**, plus `SpiderEgg_Cracking.png` (the same egg cracked, 11x11) for the moment before it hatches. |
| `WebProjectile.png` | `Assets/Textury/Nepřátelé/` | Spider's web shot, white-grey ball of silk, **7x7 px**. |
| `WebZone.png` | `Assets/Textury/Nepřátelé/` | Sticky cobweb on the floor, semi-transparent, **30x30 px**, tileable edges not needed. |

Existing rat and spider need a 2-frame move strip too (`Krysa_Move.png`, `Pavouk_Move.png`, 30x15) in the same style as the new ones.

### B. Items and inventory icons (15x15 each, same folder `Assets/Textury/Items/`)
The game draws items 1:1 with the inventory frame, centred in the slot. Keep the scale of `CapOfStealth.png` (the drawing is 7x5 px) and `PantsOfStealth.png` (7x8 px): worn gear must sit on the silhouettes drawn in `Hrac_INV.png` (head 7x5, body 11x8 with sleeves, legs 7x8). Weapons point up with the handle at the bottom, because the player holds them in his hand.

### B2. Tutorial icons and pillars (placeholders, 1 px black outline)
- `Assets/Textury/UI/MouseLeft.png`, `MouseWheel.png` (11x13): mouse with the left button / the wheel highlighted in orange. `Ring.png` (13x13): the ring from the story.
- `Assets/Textury/Dungeon/StoneBlock.png` (60x60, 4x4 tiles): pillar tiles. Column = left edge, middle, right edge, single; row = top edge, middle, bottom edge, single. Bottom tiles show a capital, a narrower shaft and a base, so a pillar looks like it carries the ceiling.
| File | What it is |
|---|---|
| `Bread.png` | Small loaf of bread. |
| `Rusk.png` | Hard dry rusk or hardtack biscuit. |
| `RawMeat.png` | A raw piece of meat on the bone, slightly sickly. |
| `LeatherCap.png` | Simple brown leather cap (head slot, village gear, plain compared with the black stealth gear). |
| `PatchedVest.png` | Patched cloth/leather vest (body slot). |
| `PatchedTrousers.png` | Patched trousers (legs slot). |
| `HandAxe.png` | Small hand axe, wooden handle (weapon slot, drawn at the same diagonal angle as `Dagger.png`). |
| `Coin.png` | Gold coin icon, 9x9. |

### C. Dungeon objects (`Assets/Textury/Dungeon/`, new folder)
| File | Size | What it is |
|---|---|---|
| `DungeonWell.png` | 30x30 | Old stone well in a dungeon room (the player can send one item up through it). |
| `Rubble.png` | 15x15 | Pile of rubble where the snake hides (a few variants: `Rubble_2.png`, `Rubble_3.png`). |
| `StoneBlock.png` | 60x60 | Solid stone blocks inside rooms (pillars, short walls), a sheet of 4x4 tiles, 15x15 each. Columns: left end, middle, right end, single width. Rows: top end, middle, bottom end (shows the brick front), single height (also with the front). Must read as a raised block, not as a hole. |
| `Door_Open.png` / `Door_Closed.png` | 15x30 | Doorway between rooms in the same brick style, open and closed. |
| `SpawnMarker.png` | 7x7 | Not for the game. A neutral marker for the level editor only. |

### D. Village (`Assets/Textury/Village/`, new folder)
The village is **one single screen**, 240x135 px.
| File | Size | What it is |
|---|---|---|
| `VillageBackground.png` | 240x135 | A small, tired medieval village square at dusk, hand-drawn pixel art: a run-down house (the player's base), a stall, an old stone well in the centre, and a dark cellar hatch/entrance on one side. Leave clear flat areas where characters will stand. Same dark and muted palette, a bit warmer than the cellar. |
| `StallFront.png` | 62x60 | Front of Martin's stall, drawn over him in the game: awning with its shadow, counter, goods on it. Transparent in the middle, where he stands. Sits at pixel (165, 39) of the background, so the dark inside of the stall belongs to `VillageBackground.png`. |
| `Martin.png` | 18x27 | Merchant Martin, a stout, grumpy shopkeeper behind or beside his stall. Plus `Martin_Idle.png` 2-frame strip 36x27. |
| `VillageWell.png` | 30x30 | The well where the player picks up the item sent from the dungeon. |
| `CellarEntrance.png` | 30x30 | Open cellar hatch with stairs going down into the dark. |
| `Intro_Map.png` | 240x135 | **Optional, lowest priority.** A hand-drawn treasure map to an abandoned house with a well, used on a text-only intro screen. |

### E. HUD and status icons (`Assets/Textury/UI/`)
| File | Size | What it is |
|---|---|---|
| `../MVP/ExitArrow.png` | 11x11 | White arrow pointing down with a black outline, floats above stairs. The game tints it orange (down) or green (up). |
| `Hunger.png` | 52x6 | Hunger bar frame in the exact style and size of `Health.png` (look at it), but yellow-orange instead of red. |
| `HungerIcon.png` | 9x9 | Small drumstick or bread icon for the bar. |
| `Status_Poison.png` | 9x9 | Green drop or skull, poison status. |
| `Status_Slow.png` | 9x9 | Little cobweb, slow status. |
| `Skill_Melee.png` | 15x15 | Skill icon: crossed dagger (Melee combat). |
| `Skill_Defense.png` | 15x15 | Skill icon: shield (Defense). |
| `ShopPanel.png` | 129x100 | Merchant trade window in the same style as `Chest_INV.png` (look at it): item grid on one side, price column on the other. Empty slots, no text. |

### F. Expansion beyond the MVP (all placeholders, generated by `tools/art/pixelart.js`)
| File | Size | What it is |
|---|---|---|
| `Assets/Textury/rytir/KR.png`, `KL.png` | 10x25 | Knight facing right / left, same proportions as the cropped thief (8x25). |
| `Nepřátelé/SkeletonSoldier.png`, `SkeletonShield.png` | 15x27, 7x15 | Fallen elven soldier with a sword; the shield is a separate sprite that the game turns around him. |
| `Nepřátelé/SkeletonArcher.png`, `Arrow.png` | 15x27, 13x5 | Skeleton with a bow; the arrow points right. |
| `Nepřátelé/Slime.png`, `SmallSlime.png` | 17x14, 11x9 | Green slime and the small ones it splits into. |
| `Nepřátelé/Ghost.png` | 17x24 | Ghost. The game draws it half transparent until it attacks. |
| `Nepřátelé/Gravedigger.png` | 17x26 | Hooded gravedigger with a shovel. |
| `Nepřátelé/Mimic.png` | 15x18 | Chest with teeth. Hidden, it uses the closed chest sprite. |
| `Nepřátelé/BoneKnight.png`, `Bones.png` | 38x46, 17x11 | **Boss** and the pile of bones left by every skeleton. |
| `Nepřátelé/Urn.png`, `Urn_Broken.png` | 17x21 | Urn at the edge of the arena, whole and broken. |
| `Dungeon/CryptTiles.png` | 150x60 | Tobias's tilemap recoloured to white stone, same tile indexes. |
| `Dungeon/CryptPillar.png`, `CryptDecor.png` | 60x60, 60x15 | Pillar tiles overgrown with roots; four floor decorations (roots, leaves). |
| `Items/OldSword.png`, `DustyPotion.png`, `ElvenBlade.png`, `ElvenHelm.png`, `ElvenMail.png`, `ElvenGreaves.png`, `ElvenBread.png` | 15x15 | Knight's sword, weak potion from chests, elven gear and food. |
| `Items/Rune_<Fire, Poison, Ice, Blood, Stone, Wind><1-3>.png` | 15x15 | Runes, the tier is shown by the number of dots. |
| `UI/Skill_Walking.png`, `Skill_Looting.png` | 15x15 | Skill icons: boot, coin bag. |
| `Village/Runesmith.png` | 28x29 | Runesmith behind his stone table with an anvil. |

### What I want back
1. First a **single contact sheet** (all sprites together, on the grey #3a3a3a background, upscaled 8x with nearest-neighbour) so I can approve the look.
2. After approval, **each sprite as its own transparent PNG at its true size**, named exactly as in the tables, grouped by the folders above.
3. For every sprite, one line saying which colours you used.

### Don't
- Do not change or redraw the existing assets, only use them as a style reference.
- No new characters, classes, enemies or locations beyond this list.
- No anti-aliased or "pixel-looking" upscaled images. If it is not a real 1:1 pixel-art PNG, I cannot use it.

---

## Poznámky pro Tobiase (nejsou součástí promptu)
- K promptu přilož soubory z `docs/art-reference/` (vybrané reference) nebo to, co ChatGPT vidí v repu.
- Aktuálně chybějící assety v repu (`sprite`/`icon` = 0): `Assets/Data/Enemies/{Bat,Snake,Dog,Toad,MotherOfSpiders}.asset`, `Assets/Data/Items/{Bread,Rusk,RawMeat,LeatherCap,PatchedVest,PatchedTrousers,HandAxe}.asset`. Po dodání grafiky přiřaď sprite v Inspectoru.
- Zloděj (`Assets/Textury/zlodej/SL.png`, `SR.png`, 3700x9990 px) je mnohem větší než zbytek her a v tomto briefu se nepředělává.
- Čísla velikostí (48x48 boss, 30x30 objekty, 18x27 Martin) jsou návrh, uprav podle toho, jak velké postavy vypadají ve scéně.
