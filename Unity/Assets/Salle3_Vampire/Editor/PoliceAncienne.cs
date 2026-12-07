using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Crée la police TextMeshPro « IM Fell English » (licence OFL) dans Resources/Polices, utilisée par les parchemins.
/// Les caractères français sont ajoutés une fois pour toutes (atlas figé : pas de modification pendant le jeu).
/// </summary>
public static class PoliceAncienne
{
    const string Ttf = "Assets/Salle3_Vampire/Polices/IMFellEnglish.ttf";
    const string Asset = "Assets/Salle3_Vampire/Resources/Polices/IMFellEnglish SDF.asset";
    const string Caracteres =
        " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
        "àâäçéèêëîïôöùûüÿœæÀÂÄÇÉÈÊËÎÏÔÖÙÛÜŸŒÆ«»…’‘“”–—°";

    [MenuItem("Désillusion/Salle 3 : recréer la police ancienne")]
    static void Menu() { Object.DestroyImmediate(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Asset), true); AssetDatabase.DeleteAsset(Asset); Preparer(); }

    public static TMP_FontAsset Preparer()
    {
        var existant = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Asset);
        if (existant != null) return existant;
        var font = AssetDatabase.LoadAssetAtPath<Font>(Ttf);
        if (font == null) { Debug.LogWarning("[Salle 3] Police introuvable : " + Ttf); return null; }

        var fa = TMP_FontAsset.CreateFontAsset(font, 72, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
        fa.name = "IMFellEnglish SDF";
        fa.TryAddCharacters(Caracteres, out string manquants);
        if (!string.IsNullOrEmpty(manquants)) Debug.Log("[Salle 3] Caractères absents de la police : " + manquants);

        if (!AssetDatabase.IsValidFolder("Assets/Salle3_Vampire/Resources")) AssetDatabase.CreateFolder("Assets/Salle3_Vampire", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Salle3_Vampire/Resources/Polices")) AssetDatabase.CreateFolder("Assets/Salle3_Vampire/Resources", "Polices");
        AssetDatabase.CreateAsset(fa, Asset);
        fa.atlasTexture.name = "IMFellEnglish Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTexture, fa);
        fa.material.name = "IMFellEnglish Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        fa.atlasPopulationMode = AtlasPopulationMode.Static; // figé : pas de changement de l'asset en jouant
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        Debug.Log("[Salle 3] Police ancienne créée : " + Asset);
        return fa;
    }
}
