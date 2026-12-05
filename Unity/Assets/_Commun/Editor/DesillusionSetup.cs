using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

/// <summary>
/// Outils de mise en place du projet (menu « Désillusion » en haut de Unity).
/// À lancer une seule fois par Jan, puis le résultat est poussé sur Git.
/// </summary>
public static class DesillusionSetup
{
    const string RigPath = "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
    const string SimulatorSettingsPath = "Assets/XRI/Settings/Resources/XRDeviceSimulatorSettings.asset";
    const string BasePath = "Assets/_Commun/Scenes/_Base.unity";

    static readonly (string dossier, string id)[] Salles =
    {
        ("Salle1_Prehistoire", "prehistoire"),
        ("Salle2_Japon", "japon"),
        ("Salle3_Vampire", "vampire"),
        ("Salle4_Futur", "futur"),
    };

    [MenuItem("Désillusion/1. Activer le simulateur XR (tests sans casque)")]
    static void ActiverSimulateur()
    {
        var sample = Sample.FindByPackage("com.unity.xr.interaction.toolkit", null)
            .FirstOrDefault(s => s.displayName == "XR Interaction Simulator");
        if (string.IsNullOrEmpty(sample.displayName))
        {
            Debug.LogError("[Désillusion] Sample « XR Interaction Simulator » introuvable dans le XR Interaction Toolkit.");
            return;
        }
        if (!sample.isImported)
        {
            sample.Import(Sample.ImportOptions.HideImportWindow);
            AssetDatabase.Refresh();
        }

        string prefabPath = Path.Combine(sample.importPath, "XR Interaction Simulator.prefab").Replace('\\', '/');
        int i = prefabPath.IndexOf("Assets/");
        if (i > 0) prefabPath = prefabPath.Substring(i);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        var settings = AssetDatabase.LoadMainAssetAtPath(SimulatorSettingsPath);
        if (prefab == null || settings == null)
        {
            Debug.LogWarning("[Désillusion] Import en cours : relancez ce menu dans quelques secondes. (" + prefabPath + ")");
            return;
        }

        var so = new SerializedObject(settings);
        so.FindProperty("m_AutomaticallyInstantiateSimulatorPrefab").boolValue = true;
        so.FindProperty("m_AutomaticallyInstantiateInEditorOnly").boolValue = true;
        so.FindProperty("m_SimulatorPrefab").objectReferenceValue = prefab;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        Debug.Log("[Désillusion] Simulateur XR activé : il apparaîtra automatiquement en Play, dans l'éditeur seulement.");
    }

    [MenuItem("Désillusion/2. Créer les scènes de base")]
    static void CreerScenes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var rig = AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
        if (rig == null)
        {
            Debug.LogError("[Désillusion] Rig VR introuvable : " + RigPath);
            return;
        }

        if (!File.Exists(BasePath)) CreerScene(BasePath, rig, null, null);

        var buildScenes = new List<EditorBuildSettingsScene>();
        for (int i = 0; i < Salles.Length; i++)
        {
            string path = $"Assets/{Salles[i].dossier}/Scenes/{Salles[i].dossier}.unity";
            string suivante = i + 1 < Salles.Length ? Salles[i + 1].dossier : null;
            if (File.Exists(path)) Debug.Log("[Désillusion] Déjà existante, non modifiée : " + path);
            else CreerScene(path, rig, Salles[i].id, suivante);
            buildScenes.Add(new EditorBuildSettingsScene(path, true));
        }
        EditorBuildSettings.scenes = buildScenes.ToArray();

        EditorSceneManager.OpenScene(buildScenes[0].path);
        Debug.Log("[Désillusion] Scènes prêtes et ajoutées à la liste de build, dans l'ordre des salles.");
    }

    static void CreerScene(string path, GameObject rigPrefab, string idSalle, string sceneSuivante)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // La caméra est fournie par le rig VR : on retire celle par défaut.
        foreach (var go in scene.GetRootGameObjects())
            if (go.GetComponent<Camera>() != null) Object.DestroyImmediate(go);

        // Zone de jeu réelle : 3 x 3 m, téléportation autorisée dessus.
        var sol = GameObject.CreatePrimitive(PrimitiveType.Plane);
        sol.name = "Sol - zone de jeu 3 x 3 m";
        sol.transform.localScale = new Vector3(0.3f, 1f, 0.3f);
        var zone = sol.AddComponent<TeleportationArea>();
        zone.interactionLayers = InteractionLayerMask.GetMask("Teleport");

        // Joueur VR : téléportation et saisie. Pas de déplacement au joystick (nausée).
        var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab, scene);
        rig.name = "Joueur VR";
        foreach (var move in rig.GetComponentsInChildren<ContinuousMoveProvider>(true))
            move.enabled = false;

        if (idSalle != null)
        {
            var salle = new GameObject("Salle").AddComponent<Salle>();
            salle.idSalle = idSalle;

            if (sceneSuivante != null)
            {
                var portail = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                portail.name = "Portail vers " + sceneSuivante;
                Object.DestroyImmediate(portail.GetComponent<Collider>());
                portail.transform.position = new Vector3(0f, 0.01f, 1.2f);
                portail.transform.localScale = new Vector3(1f, 0.01f, 1f);
                var p = portail.AddComponent<PortailSalle>();
                p.sceneSuivante = sceneSuivante;
                salle.portail = p;
            }
        }

        EditorSceneManager.SaveScene(scene, path);
    }
}
