using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Habillage du laboratoire et des abords du cercueil.</summary>
public static class PetitsObjetsSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Accessoires/Decor";
    static readonly string[] Modeles = { "Sacoche", "Livres", "Encrier", "Flacon", "Crane", "Bougeoir" };

    static GameObject Modele(string nom) =>
        AssetDatabase.LoadAssetAtPath<GameObject>($"{Dossier}/{nom}/{nom}.fbx");

    public static bool SourcesDisponibles()
    {
        foreach (var nom in Modeles)
        {
            if (Modele(nom) != null) continue;
            Debug.LogError($"[Salle 3] Accessoire introuvable : {Dossier}/{nom}/{nom}.fbx");
            return false;
        }
        return true;
    }

    public static Transform Appliquer(Transform labo, Transform cercueil)
    {
        var sacoche = Poser("Sacoche", "Sacoche du médecin", cercueil, new Vector3(-0.67f, 0f, 0.48f), 172f);
        var mailleSacoche = sacoche.GetComponentInChildren<MeshFilter>();
        mailleSacoche.gameObject.AddComponent<MeshCollider>().sharedMesh = mailleSacoche.sharedMesh;

        Poser("Crane", "Crâne", cercueil, new Vector3(0.73f, 0f, 0.51f), 202f);
        Poser("Livres", "Pile de livres", labo, new Vector3(1.25f, 0.825f, 0.585f), -7f);
        Poser("Encrier", "Encrier et plume", labo, new Vector3(1.43f, 0.825f, 0.075f), -104f);

        var flacon = Poser("Flacon", "Flacon de colorant", labo, new Vector3(1.40f, 0.825f, -0.30f), -86f);
        var verre = Materiau("Flacon", "Verre ambré", new Color(0.25f, 0.092f, 0.027f), 0.79f);
        var liege = Materiau("Flacon", "Liège", new Color(0.30f, 0.19f, 0.11f), 0.06f);
        flacon.Find("Verre").GetComponent<Renderer>().sharedMaterial = verre;
        flacon.Find("Liege").GetComponent<Renderer>().sharedMaterial = liege;

        var bougeoir = Poser("Bougeoir", "Bougeoir", labo, new Vector3(1.45f, 0.825f, 0.665f), 0f);
        var flamme = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flamme.name = "Flamme de la bougie";
        Object.DestroyImmediate(flamme.GetComponent<Collider>());
        flamme.transform.SetParent(bougeoir, false);
        flamme.transform.localPosition = new Vector3(0f, 0.185f, 0f);
        flamme.transform.localScale = new Vector3(0.008f, 0.023f, 0.008f);
        var feu = Materiau("Bougeoir", "Flamme", new Color(1f, 0.54f, 0.18f), 0f);
        feu.EnableKeyword("_EMISSION");
        feu.SetColor("_EmissionColor", new Color(2.2f, 0.85f, 0.23f));
        EditorUtility.SetDirty(feu);
        var renduFlamme = flamme.GetComponent<MeshRenderer>();
        renduFlamme.sharedMaterial = feu;
        renduFlamme.shadowCastingMode = ShadowCastingMode.Off;
        Debug.Log("[Salle 3] Six petits accessoires posés.");
        return bougeoir;
    }

    static Transform Poser(string asset, string nom, Transform parent, Vector3 position, float angle)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(Modele(asset), parent);
        instance.name = nom;
        instance.transform.localPosition = position;
        instance.transform.localRotation = Quaternion.Euler(0f, angle, 0f);

        var mat = Materiau(asset, asset, Color.white, 0.22f);
        foreach (var r in instance.GetComponentsInChildren<Renderer>())
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        return instance.transform;
    }

    static Material Materiau(string dossier, string nom, Color teinte, float lisse)
    {
        string prefixe = $"{Dossier}/{dossier}/{nom}";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(prefixe + ".mat");
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, prefixe + ".mat");
        }
        mat.SetColor("_BaseColor", teinte);
        mat.SetTexture("_BaseMap", Texture(prefixe + "_Couleur.png", false, false));
        var normale = Texture(prefixe + "_Normale.png", true, true);
        var metal = Texture(prefixe + "_MetalLisse.png", false, true);
        var occlusion = Texture(prefixe + "_Occlusion.png", false, true);
        mat.SetTexture("_BumpMap", normale);
        mat.SetTexture("_MetallicGlossMap", metal);
        mat.SetTexture("_OcclusionMap", occlusion);
        mat.SetFloat("_Metallic", metal ? 1f : 0f);
        mat.SetFloat("_Smoothness", metal ? 0.86f : lisse);
        if (normale != null) mat.EnableKeyword("_NORMALMAP");
        if (metal != null) mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        if (occlusion != null) mat.EnableKeyword("_OCCLUSIONMAP");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Texture2D Texture(string chemin, bool normale, bool lineaire)
    {
        var import = AssetImporter.GetAtPath(chemin) as TextureImporter;
        if (import == null) return null;
        var type = normale ? TextureImporterType.NormalMap : TextureImporterType.Default;
        if (import.textureType != type || import.sRGBTexture != !lineaire || import.maxTextureSize != 1024)
        {
            import.textureType = type;
            import.sRGBTexture = !lineaire;
            import.maxTextureSize = 1024;
            import.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
    }
}
