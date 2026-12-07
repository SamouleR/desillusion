using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Aligne le microscope et ses interactions sur les repères du modèle.</summary>
public static class MicroscopeSalle3
{
    const string Chemin = "Assets/Salle3_Vampire/Modeles/Sketchfab/Microscope/Microscope.fbx";

    public static GameObject Charger()
    {
        var modele = AssetDatabase.LoadAssetAtPath<GameObject>(Chemin);
        if (modele != null && modele.transform.Find("MicroscopeFixe")?.GetComponent<MeshFilter>() != null &&
            modele.transform.Find("Molettes")?.GetComponent<MeshRenderer>() != null &&
            modele.transform.Find("ReperePlatine") != null && modele.transform.Find("RepereOculaire") != null &&
            modele.transform.Find("RepereMolette") != null)
            return modele;

        Debug.LogError("[Salle 3] Modèle ou repères du microscope manquants dans " + Chemin);
        return null;
    }

    public static VueMicroscope Poser(GameObject modele, Transform labo, Vector3 position)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(modele, labo);
        PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        instance.name = "Microscope d’époque";
        instance.transform.localPosition = position;

        var mat = ModelesSketchfab.MatPBR("Microscope", "Microscope", false);
        foreach (var rendu in instance.GetComponentsInChildren<MeshRenderer>())
        {
            rendu.sharedMaterial = mat;
            rendu.shadowCastingMode = ShadowCastingMode.Off;
        }
        var structure = instance.transform.Find("MicroscopeFixe").GetComponent<MeshFilter>();
        structure.gameObject.AddComponent<MeshCollider>().sharedMesh = structure.sharedMesh;

        var platine = CalerRepere(instance.transform, "ReperePlatine", "Platine (pose de la lame)");
        var zonePlatine = platine.gameObject.AddComponent<SphereCollider>();
        zonePlatine.isTrigger = true;
        zonePlatine.radius = 0.04f;
        var socket = platine.gameObject.AddComponent<SocketMicroscope>();

        var oculaire = CalerRepere(instance.transform, "RepereOculaire", "Oculaire");

        var molette = CalerRepere(instance.transform, "RepereMolette", "Molette de mise au point");
        molette.gameObject.AddComponent<SphereCollider>().radius = 0.03f;
        molette.gameObject.AddComponent<XRSimpleInteractable>();
        var pivot = new GameObject("Rotation").transform;
        pivot.SetParent(molette, false);
        instance.transform.Find("Molettes").SetParent(pivot, true);
        var miseAuPoint = molette.gameObject.AddComponent<MoletteMiseAuPoint>();
        miseAuPoint.visuel = pivot;

        var vue = labo.gameObject.AddComponent<VueMicroscope>();
        vue.platine = socket;
        vue.molette = miseAuPoint;
        vue.oculaire = oculaire;
        return vue;
    }

    static Transform CalerRepere(Transform microscope, string nomImport, string nomScene)
    {
        var repere = microscope.Find(nomImport);
        repere.name = nomScene;
        repere.localRotation = Quaternion.identity;
        // La position du repère est déjà en mètres. L'échelle importée du FBX ne doit
        // pas agrandir les colliders ni le pivot des molettes.
        repere.localScale = Vector3.one;
        return repere;
    }
}
