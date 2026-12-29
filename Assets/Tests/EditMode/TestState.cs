using TFC.Core;
using TFC.Game;
using UnityEditor;

namespace TFC.Tests
{
    /// <summary>Pomocné továrny pro testy nad GameState a assety.</summary>
    public static class TestState
    {
        public static GameState New(int coins = 0) =>
            new GameState(AssetDatabase.LoadAssetAtPath<SkillConfig>("Assets/Data/SkillConfig.asset").CreateSkillSet())
            {
                Coins = coins
            };

        public static ItemDefinition Item(string file) =>
            AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/Data/Items/" + file + ".asset");

        public static VillageConfig VillageCfg() =>
            AssetDatabase.LoadAssetAtPath<VillageConfig>("Assets/Data/VillageConfig.asset");

        public static ShopConfig ShopCfg() =>
            AssetDatabase.LoadAssetAtPath<ShopConfig>("Assets/Data/ShopConfig.asset");
    }
}
