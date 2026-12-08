using UnityEditor;
using UnityEngine;

/// <summary>
/// Salle 3 : trame de tissu (toile tissée, faite par script : Modeles/Tissu) ajoutée en « détail » sur un matériau URP,
/// pour qu'on voie de près que c'est du tissu (linceul, garniture du cercueil, mouchoir).
/// </summary>
public static class Tissu
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Tissu";

    public static void Appliquer(Material m, float repetitions, float relief = 0.8f)
    {
        if (m == null) return;
        var normale = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/Tissu_Normale.png");
        var detail = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/Tissu_Detail.png");
        var imp = AssetImporter.GetAtPath($"{Dossier}/Tissu_Normale.png") as TextureImporter;
        if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
        var impD = AssetImporter.GetAtPath($"{Dossier}/Tissu_Detail.png") as TextureImporter;
        if (impD != null && impD.sRGBTexture) { impD.sRGBTexture = false; impD.SaveAndReimport(); }
        m.SetTexture("_DetailAlbedoMap", detail);
        m.SetTexture("_DetailNormalMap", normale);
        m.SetFloat("_DetailAlbedoMapScale", 1f);
        m.SetFloat("_DetailNormalMapScale", relief);
        m.SetTextureScale("_DetailAlbedoMap", Vector2.one * repetitions);
        m.EnableKeyword("_DETAIL_MULX2");
        EditorUtility.SetDirty(m);
    }
}
