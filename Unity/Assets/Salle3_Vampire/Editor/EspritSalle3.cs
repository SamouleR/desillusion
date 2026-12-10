using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Installe le personnage spectral et son son directionnel, derrière le cercueil.</summary>
public static class EspritSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Esprit";
    const string Son = "Assets/Salle3_Vampire/Sons/FroissementEsprit.wav";
    const string TextureAncienne = "Assets/Salle3_Vampire/Modeles/Sketchfab/MercyBrown/MercyBrown_Couleur.jpg";
    const string TextureMeshy = Dossier + "/MercyMeshy_Couleur.jpg";
    static string Texture => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureMeshy) != null ? TextureMeshy : TextureAncienne;

    public static bool SourcesDisponibles() =>
        (AssetDatabase.LoadAssetAtPath<GameObject>(Dossier + "/MercyRig.fbx") != null || Charger<GameObject>(Dossier + "/MercyDebout.fbx") != null) &&
        Charger<Shader>(Dossier + "/Esprit.shader") != null &&
        Charger<Texture2D>(Texture) != null && Charger<AudioClip>(Son) != null;

    public static IllusionCrypte Poser(Transform cercueil, Light bougie, VueMicroscope microscope)
    {
        var regie = cercueil.gameObject.AddComponent<IllusionCrypte>();
        regie.bougie = bougie;
        regie.microscope = microscope;

        var ancrage = new GameObject("Esprit de Mercy Brown");
        ancrage.transform.SetParent(cercueil, false);
        regie.ancrageEsprit = ancrage.transform;
        // MercyRig = même modèle avec un squelette simple (Racine, Jupe, Torse, Cou, Tete)
        // MercyMeshy = Mercy de Meshy (CC BY 4.0) riggée avec un squelette Mixamo ; sinon le rig maison, sinon le modèle fixe
        var meshy = AssetDatabase.LoadAssetAtPath<GameObject>(Dossier + "/MercyMeshy.fbx");
        var modele = meshy ?? AssetDatabase.LoadAssetAtPath<GameObject>(Dossier + "/MercyRig.fbx") ?? Charger<GameObject>(Dossier + "/MercyDebout.fbx");
        var personnage = (GameObject)PrefabUtility.InstantiatePrefab(modele, ancrage.transform);
        if (meshy != null)
        {
            personnage.transform.localScale = Vector3.one * 0.87f; // 1,90 m dans le modèle : 1,65 m
            regie.hanche = 1.03f * 0.87f;
        }
        regie.esprit = personnage.GetComponentInChildren<Renderer>();
        if (regie.esprit is SkinnedMeshRenderer peau) peau.updateWhenOffscreen = true;
        regie.osJupe = Os(personnage.transform, "Jupe");
        regie.osCou = Os(personnage.transform, "Cou") ?? Os(personnage.transform, "mixamorig:Neck");
        regie.osTete = Os(personnage.transform, "Tete") ?? Os(personnage.transform, "mixamorig:Head");
        var cuisseG = Os(personnage.transform, "mixamorig:LeftUpLeg");
        if (cuisseG != null) regie.osJambes = new[] { cuisseG, Os(personnage.transform, "mixamorig:RightUpLeg") };
        var brasG = Os(personnage.transform, "mixamorig:LeftArm");
        if (brasG != null)
        {
            regie.osBras = new[] { brasG, Os(personnage.transform, "mixamorig:RightArm") };
            regie.osAvantBras = new[] { Os(personnage.transform, "mixamorig:LeftForeArm"), Os(personnage.transform, "mixamorig:RightForeArm") };
            regie.osBuste = Os(personnage.transform, "mixamorig:Spine2");
        }
        regie.esprit.sharedMaterials = new[] { Materiau(true), Materiau(false) };
        regie.esprit.shadowCastingMode = ShadowCastingMode.Off;
        regie.esprit.receiveShadows = false;
        regie.AppliquerPose(false, 0f);
        regie.esprit.enabled = false;

        var repereSon = new GameObject("Froissement de l’esprit");
        repereSon.transform.SetParent(cercueil, false);
        var son = repereSon.AddComponent<AudioSource>();
        son.clip = Charger<AudioClip>(Son);
        son.playOnAwake = false;
        son.spatialBlend = 1f;
        son.rolloffMode = AudioRolloffMode.Linear;
        son.minDistance = 0.65f;
        son.maxDistance = 3.5f;
        son.dopplerLevel = 0f;
        regie.froissement = son;
        return regie;
    }

    static Material Materiau(bool profondeur)
    {
        string chemin = Dossier + (profondeur ? "/Mercy profondeur.mat" : "/Mercy spectrale.mat");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (mat == null)
        {
            mat = new Material(Charger<Shader>(Dossier + "/Esprit.shader"));
            AssetDatabase.CreateAsset(mat, chemin);
        }
        if (!profondeur) mat.SetTexture("_BaseMap", Charger<Texture2D>(Texture));
        // On dessine le vitrail et la brume de la pièce avant les deux passes de Mercy.
        mat.renderQueue = profondeur ? 3010 : 3011;
        mat.SetFloat("_EcrireProfondeur", profondeur ? 1f : 0f);
        mat.SetFloat("_MasqueCouleur", profondeur ? 0f : 15f);
        if (profondeur) mat.EnableKeyword("_PROFONDEUR");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Transform Os(Transform t, string nom)
    {
        if (t.name == nom) return t;
        foreach (Transform e in t) { var r = Os(e, nom); if (r != null) return r; }
        return null;
    }

    static T Charger<T>(string chemin) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(chemin);
        if (asset == null) Debug.LogError("[Salle 3] Ressource manquante pour l’esprit : " + chemin);
        return asset;
    }
}
