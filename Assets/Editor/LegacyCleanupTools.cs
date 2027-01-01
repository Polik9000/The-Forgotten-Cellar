using System;
using System.Collections.Generic;
using System.Linq;
using TFC.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TFC.EditorTools
{
    /// <summary>
    /// Jednorázový úklid legacy scény Hra: odstraní PlayerLevelManager a UI levelu,
    /// komponentě Player přiřadí PlayerDefinition. Nástroj je záměrně bez přímé reference na typ
    /// PlayerLevelManager (hledá se přes reflexi), aby šel zkompilovat i po smazání jeho zdrojáku.
    /// </summary>
    public static class LegacyCleanupTools
    {
        public const string HraScenePath = "Assets/Scenes/Hra.unity";
        public const string PlayerAssetPath = "Assets/Data/Player.asset";
        const string LevelManagerTypeName = "PlayerLevelManager";

        [MenuItem("TFC/Legacy/Clean up Hra scene")]
        public static void CleanUpHraScene()
        {
            var scene = EditorSceneManager.OpenScene(HraScenePath, OpenSceneMode.Single);
            bool changed = false;

            Type levelManagerType = FindType(LevelManagerTypeName);
            if (levelManagerType != null)
                changed |= RemoveLevelManagers(levelManagerType);
            else
                Debug.Log("[Legacy] Typ PlayerLevelManager už neexistuje, přeskakuji odstranění komponent.");

            changed |= AssignPlayerDefinition();
            changed |= RemoveMissingScriptsOnPlayers();

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("[Legacy] Scéna Hra uložena.");
            }
            else
            {
                Debug.Log("[Legacy] Scéna Hra beze změn.");
            }
        }

        static Type FindType(string name)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                foreach (var type in assembly.GetTypes())
                {
                    if (type.Name == name && typeof(MonoBehaviour).IsAssignableFrom(type)) return type;
                }
            }
            return null;
        }

        static bool RemoveLevelManagers(Type levelManagerType)
        {
            var managers = Object.FindObjectsByType(levelManagerType, FindObjectsInactive.Include, FindObjectsSortMode.None)
                .OfType<Component>().ToList();
            Debug.Log($"[Legacy] Nalezeno komponent PlayerLevelManager: {managers.Count}");
            if (managers.Count == 0) return false;

            // 1) Sesbírat GameObjecty, na které manager odkazuje (UI levelu).
            var candidates = new List<GameObject>();
            foreach (var manager in managers)
            {
                var so = new SerializedObject(manager);
                var it = so.GetIterator();
                while (it.NextVisible(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                    if (it.name == "m_Script") continue;
                    var go = ToGameObject(it.objectReferenceValue);
                    if (go == null || go == manager.gameObject) continue;
                    if (!candidates.Contains(go)) candidates.Add(go);
                    Debug.Log($"[Legacy] PlayerLevelManager.{it.propertyPath} -> {GetPath(go)}");
                }
            }

            // 2) Smazat jen bezpečné kandidáty.
            var toDelete = new List<GameObject>();
            foreach (var go in candidates)
            {
                string reason = CheckSafeToDelete(go, managers);
                if (reason != null)
                    Debug.Log($"[Legacy] Ponechávám {GetPath(go)}: {reason}");
                else
                    toDelete.Add(go);
            }

            // 3) Odstranit komponenty managerů (nejdřív, ať nic neodkazuje na mazané objekty).
            foreach (var manager in managers)
            {
                var host = manager.gameObject;
                Debug.Log($"[Legacy] Mažu komponentu PlayerLevelManager z {GetPath(host)}");
                Object.DestroyImmediate(manager);
                if (host.GetComponents<Component>().Length == 1) // jen Transform
                {
                    Debug.Log($"[Legacy] Host nemá nic dalšího, mažu GameObject {GetPath(host)}");
                    Object.DestroyImmediate(host);
                }
            }

            // 4) Mazání UI, pak případné prázdné kontejnery (jen RectTransform, bez dětí, ne Canvas).
            var parents = new List<Transform>();
            foreach (var go in toDelete)
            {
                if (go == null) continue;
                var parent = go.transform.parent;
                Debug.Log($"[Legacy] Mažu UI levelu {GetPath(go)}");
                Object.DestroyImmediate(go);
                if (parent != null && !parents.Contains(parent)) parents.Add(parent);
            }
            foreach (var parent in parents)
            {
                var current = parent;
                while (current != null && IsEmptyUiContainer(current))
                {
                    var next = current.parent;
                    Debug.Log($"[Legacy] Mažu prázdný kontejner {GetPath(current.gameObject)}");
                    Object.DestroyImmediate(current.gameObject);
                    current = next;
                }
            }
            return true;
        }

        static bool IsEmptyUiContainer(Transform t)
        {
            if (t.childCount != 0) return false;
            if (t.GetComponentInParent<Canvas>(true) == null) return false;
            var components = t.GetComponents<Component>();
            // Jen RectTransform (kontejner bez vlastní funkce); Canvas ani nic jiného nemazat.
            return components.Length == 1 && components[0] is RectTransform;
        }

        /// <summary>Vrací důvod, proč objekt nemazat, nebo null, když je bezpečné ho smazat.</summary>
        static string CheckSafeToDelete(GameObject go, List<Component> managers)
        {
            if (go.GetComponentInParent<Canvas>(true) == null) return "neleží pod Canvasem";
            if (go.GetComponent<Canvas>() != null) return "je to Canvas";
            if (go.CompareTag("Player") || go.GetComponentInChildren<Player>(true) != null) return "obsahuje hráče";
            foreach (var manager in managers)
                if (manager.transform.IsChildOf(go.transform)) return "je předkem PlayerLevelManager";

            // Nesmí na něj (ani na jeho potomky) ukazovat nic mimo jeho podstrom a mimo manager.
            var subtree = new HashSet<Object>();
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                subtree.Add(t.gameObject);
                foreach (var c in t.GetComponents<Component>()) if (c != null) subtree.Add(c);
            }
            var managerSet = new HashSet<Object>(managers);
            foreach (var root in go.scene.GetRootGameObjects())
            {
                foreach (var owner in root.GetComponentsInChildren<Component>(true))
                {
                    if (owner == null || owner is Transform) continue;
                    if (subtree.Contains(owner) || managerSet.Contains(owner)) continue;
                    var so = new SerializedObject(owner);
                    var it = so.GetIterator();
                    while (it.NextVisible(true))
                    {
                        if (it.propertyType != SerializedPropertyType.ObjectReference) continue;
                        var target = it.objectReferenceValue;
                        if (target != null && subtree.Contains(target))
                            return $"odkazuje na něj {GetPath(owner.gameObject)} ({owner.GetType().Name}.{it.propertyPath})";
                    }
                }
            }
            return null;
        }

        static bool AssignPlayerDefinition()
        {
            var definition = AssetDatabase.LoadAssetAtPath<PlayerDefinition>(PlayerAssetPath);
            if (definition == null)
            {
                Debug.LogError($"[Legacy] Chybí {PlayerAssetPath}.");
                return false;
            }
            bool changed = false;
            foreach (var player in Object.FindObjectsByType<Player>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(player);
                var prop = so.FindProperty("definition");
                if (prop == null)
                {
                    Debug.LogError("[Legacy] Player nemá pole definition.");
                    continue;
                }
                if (prop.objectReferenceValue == definition) continue;
                prop.objectReferenceValue = definition;
                so.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log($"[Legacy] Player.definition na {GetPath(player.gameObject)} = {PlayerAssetPath} (MaxHp {definition.MaxHp})");
                changed = true;
            }
            return changed;
        }

        static bool RemoveMissingScriptsOnPlayers()
        {
            bool changed = false;
            foreach (var player in Object.FindObjectsByType<Player>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(player.gameObject);
                if (removed > 0)
                {
                    Debug.Log($"[Legacy] Odstraněno {removed}x missing script z {GetPath(player.gameObject)}");
                    changed = true;
                }
            }
            return changed;
        }

        static GameObject ToGameObject(Object o)
        {
            if (o is GameObject go) return go;
            if (o is Component c) return c.gameObject;
            return null;
        }

        static string GetPath(GameObject go)
        {
            var names = new Stack<string>();
            for (var t = go.transform; t != null; t = t.parent) names.Push(t.name);
            return string.Join("/", names);
        }
    }
}
