#if UNITY_EDITOR
using NUnit.Framework;
using TFC.Core;

namespace TFC.Tests.PlayMode
{
    /// <summary>Hra si jazyk bere podle Windows a nastavení hráče; testy a nahrávky chtějí angličtinu, češtinu si zapnou samy.</summary>
    [SetUpFixture]
    public class EnglishByDefault
    {
        [OneTimeSetUp] public void SetUp() => Loc.Set(Language.English);
    }
}
#endif
