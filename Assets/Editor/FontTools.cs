using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace TFC.EditorTools
{
    /// <summary>
    /// Česká písmena do hry. Silkscreen SDF, který používá menu i hra, má jen anglické znaky a jeho zdrojový soubor v projektu není.
    /// Tady vznikne vedlejší font z Assets/Fonts/SilkscreenCzech.ttf (dělá ho tools/font/silkscreen-czech.js) a zapíše se mu jako záloha:
    /// TextMesh Pro si z něj vezme jen znaky, které v hlavním fontu chybí.
    /// Z příkazové řádky: -executeMethod TFC.EditorTools.FontTools.BuildCzechFont
    /// </summary>
    public static class FontTools
    {
        private const string Source = "Assets/Fonts/SilkscreenCzech.ttf";
        private const string Target = "Assets/Fonts/SilkscreenCzech SDF.asset";
        private const string MainFont = "Assets/TextMesh Pro/Resources/Fonts & Materials/Silkscreen-Regular SDF.asset";
        private const string Characters = "ÁČĎÉĚÍŇÓŘŠŤÚŮÝŽáčďéěíňóřšťúůýž„“–×";

        [MenuItem("TFC/Fonts/Build Czech letters")]
        public static void BuildCzechFont()
        {
            AssetDatabase.ImportAsset(Source);
            var main = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(MainFont);
            var source = AssetDatabase.LoadAssetAtPath<Font>(Source);
            if (main == null || source == null) { Debug.LogError("[FontTools] chybí " + (main == null ? MainFont : Source)); return; }

            // stejná velikost, okraj a způsob vykreslení jako hlavní font, jinak by písmena s háčky byla jinak ostrá
            var font = TMP_FontAsset.CreateFontAsset(source, Mathf.RoundToInt(main.faceInfo.pointSize), main.atlasPadding, main.atlasRenderMode, 512, 512, AtlasPopulationMode.Dynamic, false);
            if (!font.TryAddCharacters(Characters, out string missing)) { Debug.LogError("[FontTools] font nemá znaky: " + missing); return; }
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            // Tobias má v hlavním fontu stažené mezery mezi písmeny; bez stejného nastavení by se slova trhala („TUTORIÁ L“)
            font.normalSpacingOffset = main.normalSpacingOffset;
            font.boldSpacing = main.boldSpacing;
            font.normalStyle = main.normalStyle;
            font.boldStyle = main.boldStyle;

            font.name = "SilkscreenCzech SDF";
            AssetDatabase.DeleteAsset(Target);
            AssetDatabase.CreateAsset(font, Target);
            font.atlasTexture.name = font.name + " Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            font.material.name = font.name + " Material";
            AssetDatabase.AddObjectToAsset(font.material, font);

            main.fallbackFontAssetTable = new List<TMP_FontAsset> { font };
            EditorUtility.SetDirty(font);
            EditorUtility.SetDirty(main);
            AssetDatabase.SaveAssets();
            Debug.Log("[FontTools] hotovo: " + font.characterTable.Count + " znaků, záloha pro " + main.name);
        }
    }
}
