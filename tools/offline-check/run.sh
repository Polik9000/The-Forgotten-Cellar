#!/usr/bin/env bash
# Offline kontrola bez Unity (např. v cloudu bez editoru). Potřebuje .NET SDK 8. Popis v README.md.
#  1) CoreTests: TFC.Core + EditMode testy, které nepoužívají UnityEngine/UnityEditor/TFC.Game, spuštěné přes NUnit.
#  2) GameTypecheck: TFC.Game, Assets/Editor a všechny EditMode testy proti stubům Unity API v stubs/ (jen kompilace).
# Rozhodující je vždy Unity Test Runner (příkaz v CLAUDE.md).
set -euo pipefail
cd "$(dirname "$0")"
tests=../../../Assets/Tests/EditMode
{
  echo '<Project><ItemGroup>'
  for f in CoreTests/$tests/*.cs; do
    if ! grep -qE 'UnityEditor|UnityEngine|TFC\.Game|AssetDatabase' "$f"; then
      echo "  <Compile Include=\"$tests/$(basename "$f")\" />"
    fi
  done
  echo '</ItemGroup></Project>'
} > CoreTests/CoreTests.generated.props
echo "== CoreTests: $(grep -c Compile CoreTests/CoreTests.generated.props) souborů testů bez Unity"
dotnet test CoreTests/CoreTests.csproj --nologo -v q "$@"
echo "== GameTypecheck"
dotnet build GameTypecheck/GameTypecheck.csproj --nologo -v q
