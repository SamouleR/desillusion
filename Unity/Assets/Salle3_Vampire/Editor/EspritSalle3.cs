using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Installe le personnage spectral et son son directionnel, derrière le cercueil.</summary>
public static class EspritSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Esprit";
    const string Son = "Assets/Salle3_Vampire/Sons/FroissementEsprit.wav";
    const string Texture = "Assets/Salle3_Vampire/Modeles/Sketchfab/MercyBrown/MercyBrown_Couleur.jpg";

    public static bool SourcesDisponibles() =>
        Charger<GameObject>(Dossier + "/MercyDebout.fbx") != null &&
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
        var modele = Charger<GameObject>(Dossier + "/MercyDebout.fbx");
        var personnage = (GameObject)PrefabUtility.InstantiatePrefab(modele, ancrage.transform);
        regie.esprit = personnage.GetComponentInChildren<MeshRenderer>();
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
            if (!profondeur) mat.SetTexture("_BaseMap", Charger<Texture2D>(Texture));
            AssetDatabase.CreateAsset(mat, chemin);
        }
        // On dessine le vitrail et la brume de la pièce avant les deux passes de Mercy.
        mat.renderQueue = profondeur ? 3010 : 3011;
        mat.SetFloat("_EcrireProfondeur", profondeur ? 1f : 0f);
        mat.SetFloat("_MasqueCouleur", profondeur ? 0f : 15f);
        if (profondeur) mat.EnableKeyword("_PROFONDEUR");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static T Charger<T>(string chemin) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(chemin);
        if (asset == null) Debug.LogError("[Salle 3] Ressource manquante pour l’esprit : " + chemin);
        return asset;
    }
}
