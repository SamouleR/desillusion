using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Persists the new environment even when Unity restored an unsaved backup scene.</summary>
[InitializeOnLoad]
public static class PrehistoireAutoSceneRepair
{
    const string ScenePath = "Assets/Salle1_Prehistoire/Scenes/Salle1_Prehistoire.unity";
    const string RootName = "Décor 3D - falaise, entrée et grotte";
    static int retries;

    static PrehistoireAutoSceneRepair() { EditorApplication.delayCall += Repair; }

    [MenuItem("Désillusion/Salle 1/Appliquer les assets et sauvegarder la vraie scène")]
    public static void Repair()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            if (++retries < 20) EditorApplication.delayCall += Repair;
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Salle1_Prehistoire/Modeles/NouveauxScans/Arbres/Pine.fbx") == null)
        {
            Debug.LogWarning("Salle 1 : le pin scanné n'est pas encore importé.");
            return;
        }
        var previous = SceneManager.GetActiveScene();
        var target = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !target.isLoaded;
        if (opened) target = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(target);
            PrehistoireArtDirectionInstaller.Build();
            PrehistoireVRInstaller.Build(target);
            const string soundFolder = "Assets/Salle1_Prehistoire/Assets_Tiers/Audio/Nature - Essentials/";
            foreach (var sceneRoot in target.GetRootGameObjects())
            {
                var atmosphere = sceneRoot.GetComponentInChildren<PrehistoireAtmosphere>(true);
                if (atmosphere == null) continue;
                atmosphere.caveDeep = AssetDatabase.LoadAssetAtPath<AudioClip>(
                    soundFolder + "Ambiance_Cave_Deep_Loop_Stereo.wav");
                atmosphere.stream = AssetDatabase.LoadAssetAtPath<AudioClip>(
                    soundFolder + "Ambiance_Stream_Calm_Loop_Stereo.wav");
                EditorUtility.SetDirty(atmosphere);
                break;
            }
            GameObject root = null;
            foreach (var candidate in target.GetRootGameObjects())
                if (candidate.name == RootName) { root = candidate; break; }
            if (root == null || root.transform.Find("16 - Faune vivante de la vall\u00e9e") == null ||
                root.transform.Find("17 - Apparitions du cauchemar") == null ||
                root.transform.Find("19 - Grotte reconstruite - seuil, passage et foyer") == null ||
                root.transform.Find("20 - Scans textures de la grotte") == null ||
                root.transform.Find("21 - Accessoires et reliefs secondaires") == null)
                throw new System.InvalidOperationException("La grotte ou la faune manque dans la sc\u00e8ne reconstruite.");
            var valley = root.transform.Find("16 - Faune vivante de la vall\u00e9e");
            var nightmare = root.transform.Find("17 - Apparitions du cauchemar");
            var forest = root.transform.Find("12 - Arbres et v\u00e9g\u00e9tation scann\u00e9s");
            if (valley.Find("Bird_-54_-270") == null || valley.Find("Reindeer_123_-212") == null ||
                nightmare.Find("Raptor_-24_44") == null || nightmare.Find("Trex_25_66") == null ||
                forest == null || forest.Find("Juniper_Cliff") == null)
                throw new System.InvalidOperationException("Des animaux ou le gen\u00e9vrier manquent dans la sc\u00e8ne.");
            PrehistoireValleyInstaller.PreserveIntegration(target);
            EditorSceneManager.SaveScene(target);
            Debug.Log("Salle 1 : vraie scène sauvegardée avec scans, forêt et animaux.");
        }
        finally
        {
            if (previous.isLoaded && previous.handle != target.handle) SceneManager.SetActiveScene(previous);
            if (opened) EditorSceneManager.CloseScene(target, true);
        }
    }
}
