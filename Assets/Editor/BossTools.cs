using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;

namespace TFC.EditorTools
{
    /// <summary>
    /// Boss (TODO 6g): vytvoří placeholder Spiderling.asset, doplní čísla a sprity do MotherOfSpiders.asset
    /// (B3 čísla 150/6/50 a intervaly se nemění) a postaví prefaby nepřátel včetně bosse.
    /// </summary>
    public static class BossTools
    {
        private const string Dir = "Assets/Data/Enemies";
        private const string Art = "Assets/Textury/Nepřátelé/";

        [MenuItem("TFC/Dungeon/Build boss assets")]
        public static void BuildBossAssets()
        {
            var spiderling = EnsureSpiderling();
            var boss = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(Dir + "/MotherOfSpiders.asset");
            if (boss == null) { Debug.LogError("[BossTools] Chybí MotherOfSpiders.asset"); return; }

            var so = new SerializedObject(boss);
            so.FindProperty("scalesWithFloor").boolValue = false;
            so.FindProperty("bodyRadius").floatValue = 1.0f;
            so.FindProperty("attackRange").floatValue = 1.2f;
            so.FindProperty("attackWindup").floatValue = 0.6f;
            so.FindProperty("maxWebZones").intValue = 6;
            so.FindProperty("webZoneRadius").floatValue = 1.2f;
            so.FindProperty("spiderling").objectReferenceValue = spiderling;
            so.FindProperty("eggSprite").objectReferenceValue = LoadSprite(Art + "SpiderEgg.png");
            so.FindProperty("eggCrackingSprite").objectReferenceValue = LoadSprite(Art + "SpiderEgg_Cracking.png");
            so.FindProperty("eggCrackTime").floatValue = 2f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(boss);
            AssetDatabase.SaveAssets();

            EnemyPrefabTools.BuildEnemyPrefabs();
            Debug.Log("[BossTools] Hotovo: boss a Spiderling nastaveny, prefaby postaveny.");
        }

        /// <summary>Spiderling: placeholder čísla (v B3 nejsou), vylíhne se z vajíčka bosse a chová se jako krysa.</summary>
        private static EnemyDefinition EnsureSpiderling()
        {
            var path = Dir + "/Spiderling.asset";
            var def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (def != null) return def;

            def = ScriptableObject.CreateInstance<EnemyDefinition>();
            AssetDatabase.CreateAsset(def, path);
            var so = new SerializedObject(def);
            so.FindProperty("id").stringValue = "spiderling";
            so.FindProperty("displayName").stringValue = "Spiderling";
            so.FindProperty("maxHp").floatValue = 3f;
            so.FindProperty("dmg").floatValue = 1f;
            so.FindProperty("xp").intValue = 1;
            so.FindProperty("speed").floatValue = 4.5f;
            so.FindProperty("attackSpeed").floatValue = 1f;
            so.FindProperty("attackRange").floatValue = 0.3f;
            so.FindProperty("chaseRange").floatValue = 20f;
            so.FindProperty("sprite").objectReferenceValue = LoadSprite(Art + "Spiderling.png");
            so.FindProperty("behavior").enumValueIndex = (int)EnemyBehavior.Pack;
            so.FindProperty("packMin").intValue = 1;
            so.FindProperty("packMax").intValue = 1;
            so.FindProperty("meatDropChance").floatValue = 0f;
            so.FindProperty("scalesWithFloor").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssets();
            Debug.Log("[BossTools] Vytvořen " + path);
            return def;
        }

        private static Sprite LoadSprite(string path)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite sp) { s = sp; break; }
            if (s == null) Debug.LogWarning("[BossTools] Chybí sprite " + path);
            return s;
        }
    }
}
