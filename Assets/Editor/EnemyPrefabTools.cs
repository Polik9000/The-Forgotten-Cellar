using TFC.Core;
using TFC.Game;
using UnityEditor;
using UnityEngine;

namespace TFC.EditorTools
{
    /// <summary>
    /// Sestaví prefaby nepřátel (Assets/Prefabs/Enemies/Id.prefab) z EnemyDefinition assetů a propojí je s assetem.
    /// Existující prefab nepřepisuje (může být ručně upravený), jen doplní chybějící odkaz v assetu a vymění komponenty, kterým chybí skript.
    /// Z příkazové řádky: -executeMethod TFC.EditorTools.EnemyPrefabTools.BuildEnemyPrefabs
    /// </summary>
    public static class EnemyPrefabTools
    {
        private const string DataDir = "Assets/Data/Enemies";
        private const string PrefabRoot = "Assets/Prefabs";
        private const string PrefabDir = "Assets/Prefabs/Enemies";

        [MenuItem("TFC/Dungeon/Build enemy prefabs")]
        public static void BuildEnemyPrefabs()
        {
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder(PrefabRoot, "Enemies");

            int created = 0, linked = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { DataDir }))
            {
                var defPath = AssetDatabase.GUIDToAssetPath(guid);
                var def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(defPath);
                if (def == null) continue;

                var path = PrefabDir + "/" + def.Id + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    prefab = CreatePrefab(def, path);
                    created++;
                    Debug.Log("[EnemyPrefabTools] Vytvořen prefab " + path);
                }
                else if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(prefab) > 0) Repair(path);

                if (def.Prefab != prefab)
                {
                    var so = new SerializedObject(def);
                    so.FindProperty("prefab").objectReferenceValue = prefab;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(def);
                    linked++;
                }
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[EnemyPrefabTools] Hotovo: nových prefabů " + created + ", doplněných odkazů v assetech " + linked);
        }

        private static GameObject CreatePrefab(EnemyDefinition def, string path)
        {
            var go = new GameObject(def.DisplayName);
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = def.Sprite;
                go.transform.localScale = Vector3.one * World.SpriteScale;
                go.AddComponent<YSort>();
                go.AddComponent<EnemyController>();
                EnemyBrain.AddFor(go, def.Behavior);
                return PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>YSort býval v souboru World.cs, takže na něj prefab neměl platný odkaz.</summary>
        private static void Repair(string path)
        {
            var go = PrefabUtility.LoadPrefabContents(path);
            try
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
                if (go.GetComponent<YSort>() == null) go.AddComponent<YSort>();
                PrefabUtility.SaveAsPrefabAsset(go, path);
                Debug.Log("[EnemyPrefabTools] Opraven prefab " + path);
            }
            finally { PrefabUtility.UnloadPrefabContents(go); }
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
