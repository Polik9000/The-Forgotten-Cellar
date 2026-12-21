# Offline kontrola bez Unity

Pro běhy, kde není nainstalované Unity (např. cloudová session agenta). **Nenahrazuje** příkaz z `CLAUDE.md`
(kompilace a EditMode testy v Unity 6000.3.14f1). Rozhodující je vždy Unity.

```
tools/offline-check/run.sh      # potřebuje .NET SDK 8 (apt install dotnet-sdk-8.0)
```

1. **CoreTests**: zkompiluje `TFC.Core` (C# 9 jako Unity 6) a spustí přes NUnit ty EditMode testy,
   které nepoužívají `UnityEngine`, `UnityEditor` ani `TFC.Game` (seznam se generuje při každém běhu).
2. **GameTypecheck**: zkompiluje `TFC.Core`, `TFC.Game`, `Assets/Editor` a všechny EditMode testy proti
   ručně psaným stubům Unity API v `stubs/`. Nic se nespouští.

Co to neodhalí: rozdíl mezi stubem a skutečným Unity API (stub může mít člen, který Unity nemá, nebo jiný
podpis), chyby v assetech a scénách, chování v Play módu. Stuby doplňuj jen podle skutečného API Unity 6.
