---
name: rebuild-for-desktop-shortcut
description: Tobias hraje přes zástupce na ploše, který spouští Builds/Windows; po změnách ve hře build obnovit, ale exe (ikona, jméno, verze) neměnit
metadata:
  type: project
---

Od 22. 12. 2026 má Tobias na ploše zástupce „The Forgotten Cellar“ na `Builds/Windows/TheForgottenCellar.exe` a chce si hru zkoušet poklikáním, ne přes editor.

**Why:** Složka `Builds/` není v gitu a sama se neobnoví, takže bez nového buildu by po mých změnách hrál starou verzi. Nepodepsané exe navíc Smart App Control v noci na 22. 12. blokoval a pustil ho až o pár hodin později, nejspíš podle otisku souboru.

**How to apply:** Po dokončené změně ve hře spusť build (`TFC.EditorTools.BuildTools.BuildPlaytest`, Unity vždy s `--burst-disable-compilation`) a ověř, že se otisk exe nezměnil. Nesahej na ikonu, jméno ani verzi hry bez domluvy. Build a testy zatěžují disk: když Tobias napíše, že něco kopíruje nebo potřebuje počítač, hned je zastav. Viz [[ui-reference-minecraft-and-original-game]].
