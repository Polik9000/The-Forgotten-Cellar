using System.Collections.Generic;
using System.Linq;
using TFC.Game;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TFC.EditorTools
{
    /// <summary>
    /// Připraví scénu hlavního menu: přiřadí Tobiasova tlačítka do MainMenuController a odstraní, co nahradil nový kód (panely Tutorial
    /// a Settings z první hry, jejich otevírací objekty, vlastní kreslení kurzoru, které systémový kurzor nevracelo).
    /// Tlačítka pozná podle toho, co po kliknutí dělala, ne podle jmen. Opakované spuštění nic nezmění.
    /// Z příkazové řádky: -executeMethod TFC.EditorTools.MenuTools.SetUpMenuScene
    /// </summary>
    public static class MenuTools
    {
        public const string MenuScene = "Assets/Scenes/Uvodni_Obrazovka.unity";
        /// <summary>Rozměr, na který Tobias menu rozložil: na větší obrazovce se celé zvětší, dřív zůstávala malá tlačítka uprostřed.</summary>
        private static readonly Vector2 Reference = new Vector2(1280, 720);

        [MenuItem("TFC/Menu/Set up menu scene")]
        public static void SetUpMenuScene()
        {
            var scene = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            var menu = All<MainMenuController>(scene).Single();
            var so = new SerializedObject(menu);
            var buttons = All<Button>(scene);
            var old = new HashSet<GameObject>();

            foreach (var b in buttons)
            {
                var panel = OpenedPanel(b, out string method);
                if (method == "QuitGame") so.FindProperty("quitButton").objectReferenceValue = b;
                if (panel == null) continue;
                // nastavení je panel s posuvníkem hlasitosti, ten druhý je tutoriál
                so.FindProperty(panel.GetComponentInChildren<Slider>(true) != null ? "settingsButton" : "tutorialButton").objectReferenceValue = b;
                old.Add(panel);
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            foreach (var c in All<CursorVisualController>(scene)) { old.Add(c.cursorImage.gameObject); old.Add(c.gameObject); }
            foreach (var c in All<PanelTurnOff>(scene)) old.Add(c.gameObject);
            foreach (var c in All<Scaling>(scene)) old.Add(c.gameObject);
            foreach (var c in All<SceneSwitchWithoutPanel>(scene)) old.Add(c.gameObject);
            foreach (var c in All<Quit>(scene)) old.Add(c.gameObject);
            foreach (var c in All<PanelTurnOn>(scene))
                if (c.GetComponent<Image>() != null) Object.DestroyImmediate(c); // pozadí menu s tlačítky zůstává
                else old.Add(c.gameObject);
            foreach (var go in old) if (go != null) Object.DestroyImmediate(go);

            // akce tlačítek dává MainMenuController, ty z první hry mířily na odstraněné objekty
            foreach (var b in All<Button>(scene))
                while (b.onClick.GetPersistentEventCount() > 0) UnityEventTools.RemovePersistentListener(b.onClick, 0);

            var scaler = All<CanvasScaler>(scene).Single();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Reference;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[MenuTools] menu připravené, odstraněno objektů: " + old.Count);
        }

        private static List<T> All<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToList();

        /// <summary>Panel, který tlačítko otevírá přes PanelTurnOn.ShowPanel (null = žádný), a jméno volané metody.</summary>
        private static GameObject OpenedPanel(Button button, out string method)
        {
            method = null;
            var calls = new SerializedObject(button).FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
            for (int i = 0; i < calls.arraySize; i++)
            {
                var call = calls.GetArrayElementAtIndex(i);
                method = call.FindPropertyRelative("m_MethodName").stringValue;
                if (call.FindPropertyRelative("m_Target").objectReferenceValue is PanelTurnOn)
                    return call.FindPropertyRelative("m_Arguments.m_ObjectArgument").objectReferenceValue as GameObject;
            }
            return null;
        }
    }
}
