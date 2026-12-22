using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TFC.EditorTools
{
    /// <summary>
    /// Text nápovědy (tlačítko Tutorial) v hlavním menu. Panel je Tobiasův z první hry a popisoval její ovládání
    /// (inventář E, truhla F, zbraň v hotbaru), v nové hře je jiné. Mění se jen text, vzhled panelu zůstává.
    /// Z příkazové řádky: -executeMethod TFC.EditorTools.MenuTools.UpdateTutorialText
    /// </summary>
    public static class MenuTools
    {
        public const string MenuScene = "Assets/Scenes/Uvodni_Obrazovka.unity";

        /// <summary>První řádek zůstal stejný jako ve staré hře, podle něj se text ve scéně najde.</summary>
        private const string FirstLine = "Movement: W, A, S, D";

        /// <summary>Třetí a čtvrtý řádek musí být krátké: po stranách mají Tobiasovy obrázky dýk.</summary>
        public const string Tutorial = FirstLine + @"
Attack: left mouse button or Space
Interact: E
Inventory: Tab
Hotbar: 1-4, then F to eat or drink the selected item

E opens chests, uses wells and stairs, and talks to Martin. Your weapon belongs in the weapon slot of the inventory. Food and potions work only from the hotbar.

Loot the cellar, watch your hunger and decide: deeper, or back home? Every floor has a way up in its first room and stairs down in the farthest one.
If you die, you lose everything you found in the cellar. Coins, village gear and skills stay with you.";

        [MenuItem("TFC/Menu/Update tutorial text")]
        public static void UpdateTutorialText()
        {
            var scene = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Single);
            int found = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (!t.text.StartsWith(FirstLine)) continue;
                    found++;
                    t.text = Tutorial.Replace("\r", "");
                    EditorUtility.SetDirty(t);
                }
            if (found != 1) { Debug.LogError("[MenuTools] text nápovědy nalezen " + found + "×, čekán jednou; scéna se neuložila"); return; }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[MenuTools] nápověda v menu přepsaná");
        }
    }
}
