using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TFC.EditorTools
{
    /// <summary>
    /// Zakládání a úprava datových assetů ze skriptu, aby se YAML nemusel psát ručně. Existující asset <see cref="Ensure{T}"/> nepřepíše:
    /// čísla v něm už mohl někdo doladit v Inspectoru.
    /// </summary>
    public static class AssetKit
    {
        public static T Load<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) Debug.LogError("[AssetKit] chybí " + path);
            return a;
        }

        /// <summary>Vrátí asset na cestě; když neexistuje, založí ho a nastaví mu pole.</summary>
        public static T Ensure<T>(string path, params (string field, object value)[] values) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            Set(a, values);
            Debug.Log("[AssetKit] založen " + path);
            return a;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Nastaví serializovaná pole podle jména (i privátní): čísla, text, bool, enum, odkaz na asset, seznam odkazů.</summary>
        public static void Set(Object target, params (string field, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var p = so.FindProperty(field);
                if (p == null) { Debug.LogError("[AssetKit] " + target.name + " nemá pole " + field); continue; }
                Assign(p, value);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void Assign(SerializedProperty p, object value)
        {
            if (value is IEnumerable list && !(value is string))
            {
                var items = list.Cast<object>().ToArray();
                p.arraySize = items.Length;
                for (int i = 0; i < items.Length; i++) Assign(p.GetArrayElementAtIndex(i), items[i]);
                return;
            }
            switch (p.propertyType)
            {
                case SerializedPropertyType.String: p.stringValue = (string)value; break;
                case SerializedPropertyType.Boolean: p.boolValue = (bool)value; break;
                case SerializedPropertyType.Integer: p.intValue = Convert.ToInt32(value); break;
                case SerializedPropertyType.Float: p.floatValue = Convert.ToSingle(value, CultureInfo.InvariantCulture); break;
                case SerializedPropertyType.Enum: p.intValue = Convert.ToInt32(value); break;
                case SerializedPropertyType.ObjectReference: p.objectReferenceValue = (Object)value; break;
                default: Debug.LogError("[AssetKit] pole " + p.propertyPath + " typu " + p.propertyType + " neumím nastavit"); break;
            }
        }

        /// <summary>
        /// Zapíše do datových assetů všechna pole. Když ScriptableObject dostane nové pole, v souboru chybí a jeho hodnota žije jen v kódu
        /// jako výchozí. Nastavené hodnoty se nemění. Hlídá to test DataAssetTests.
        /// </summary>
        [MenuItem("TFC/Data/Write all numbers into assets")]
        public static void WriteAllNumbers()
        {
            var paths = AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/Data" }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            AssetDatabase.ForceReserializeAssets(paths, ForceReserializeAssetsOptions.ReserializeAssets);
            Debug.Log("[AssetKit] zapsáno assetů: " + paths.Length);
        }

        /// <summary>
        /// Změna čísel z příkazové řádky (ladění podle bota). Každé -set je „cesta assetu|pole|hodnota“, víc seznamů se odděluje čárkou:
        /// Unity.exe -batchmode -quit -projectPath . -executeMethod TFC.EditorTools.AssetKit.SetFromCommandLine -set "Assets/Data/GameConfig.asset|startingCoins|10"
        /// </summary>
        public static void SetFromCommandLine()
        {
            var args = Environment.GetCommandLineArgs();
            int n = 0;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] != "-set") continue;
                var part = args[i + 1].Split('|');
                var target = Load<ScriptableObject>(part[0]);
                if (target == null) continue;
                var p = new SerializedObject(target).FindProperty(part[1]);
                if (p == null) { Debug.LogError("[AssetKit] " + part[0] + " nemá pole " + part[1]); continue; }
                Set(target, (part[1], Parse(p.propertyType, part[2])));
                Debug.Log("[AssetKit] " + part[0] + ": " + part[1] + " = " + part[2]);
                n++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[AssetKit] změněno polí: " + n);
        }

        private static object Parse(SerializedPropertyType type, string text)
        {
            switch (type)
            {
                case SerializedPropertyType.String: return text;
                case SerializedPropertyType.Boolean: return text == "1" || text == "true";
                case SerializedPropertyType.ObjectReference: return Load<Object>(text);
                case SerializedPropertyType.Generic: return text.Split(',').Select(t => (object)Load<Object>(t.Trim())).ToArray();
                default: return double.Parse(text, CultureInfo.InvariantCulture);
            }
        }
    }
}
