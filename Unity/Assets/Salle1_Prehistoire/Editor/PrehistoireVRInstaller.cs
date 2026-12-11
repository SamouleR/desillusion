using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Installs the imported XRI Starter Assets rig into Salle 1 only once.</summary>
public static class PrehistoireVRInstaller
{
    const string PrefabPath =
        "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
    const string RigName = "Joueur VR - Quest 3";

    public static bool Build(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == RigName || root.name == "Joueur VR")
            {
                root.name = RigName;
                root.transform.position = new Vector3(0f, .05f, -3.4f);
                if (root.GetComponent<PrehistoireVRModeSelector>() == null)
                    root.AddComponent<PrehistoireVRModeSelector>();
                if (root.GetComponent<PrehistoireVRInteraction>() == null)
                    root.AddComponent<PrehistoireVRInteraction>();
                foreach (var behaviour in root.GetComponentsInChildren<Behaviour>(true))
                    if (behaviour.GetType().Name == "ContinuousMoveProvider") behaviour.enabled = true;
                EditorSceneManager.MarkSceneDirty(scene);
                return true;
            }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("Salle 1 : le prefab XR Origin des Starter Assets est absent.");
            return false;
        }
        var rig = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if (rig == null) return false;
        rig.name = RigName;
        rig.transform.position = new Vector3(0f, .05f, -3.4f);
        rig.transform.rotation = Quaternion.identity;
        rig.AddComponent<PrehistoireVRModeSelector>();
        rig.AddComponent<PrehistoireVRInteraction>();
        EditorSceneManager.MarkSceneDirty(scene);
        return true;
    }
}
