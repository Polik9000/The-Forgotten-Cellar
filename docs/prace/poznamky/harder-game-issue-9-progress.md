---
name: harder-game-issue-9-progress
description: Issue #9 (těžší hra) a opravy po hraní 0.3.0 jsou v draft PR #10 a vydání v0.4.1-alpha; čeká se na Tobiasovo hraní
metadata:
  type: project
---

Stav k 28. 12. 2026: větev `feature/tezsi-hra`, draft PR #10 (základ `feature/plna-hra`), vydání v0.4.1-alpha s APK a Windows ZIP. Seznam z [[feedback-from-playing]] je hotový, k tomu 14 úspěchů. Měření je v `docs/balance-bot-2026-12-28.md`.

Zkušený bot dohraje Střední průměrně na 10,7. výpravě (cíl 12–15), nováček na 19.; zkouška `deepGrowth` 1,16 nic nezměnila, čísla schválně ponechána.

**Čeká na Tobiase:** zahrát si to (Matka, štít, Těžký úder, animace, telefon), případně poslat kód nastavení, pak doladit konečná čísla a zavřít #9. Odložené: prsteny, rukavice, boty.

**Why:** bot dělá jen základ, konečná čísla chce Tobias podle vlastního hraní.

**How to apply:**
- Unity na tomhle stroji spouštět s `--burst-disable-compilation`, i při buildech: Smart App Control blokuje překladač Burst (chyba 0x800711C7). Ochranu nevypínat.
- Lidem dávat jen `BuildRelease`. `BuildPlaytest` (zástupce na ploše) poslouchá na síti a Windows se ptají na firewall. Po `BuildRelease` vždy znovu `BuildPlaytest`, jinak na ploše zůstane jiné exe.
- Unity jen jedno najednou, dvě vyčerpají paměť. Android build potřebuje asi 10 GB volného místa; C: bývá skoro plné. S polovinou jader a `-job-worker-count 3` trvá asi 28 minut a paměť vydrží.
- Kopie projektu neukládat do Tempu, mizí z ní soubory (28. 12. zmizely balíčky z Library/PackageCache; pomohlo zkopírovat je z hlavního projektu).
- Emulátor pouštět s `-no-snapshot -gpu swiftshader_indirect`; první obrazovka hry naskočí až asi po minutě.

Viz [[rebuild-for-desktop-shortcut]].
