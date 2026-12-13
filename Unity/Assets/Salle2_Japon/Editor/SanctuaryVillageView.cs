using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class SanctuaryVillageView
{
    [MenuItem("Sanctuaire/Cadrer les villageois")]
    public static void FocusCast()
    {
        EditorApplication.delayCall += () =>
        {
            if (SceneManager.GetActiveScene().name != "Salle2_Japon") return;
            var view = EditorWindow.GetWindow<SceneView>();
            view.in2DMode = false;
            view.orthographic = false; view.LookAtDirect(new Vector3(.21f, 1.26f, 2.65f), Quaternion.Euler(8, 0, 0), 1.20f);
            view.Focus();
            view.Repaint();
            Debug.Log("[Sanctuaire] Vue villageois : " + Object.FindObjectsByType<SanctuaryVillager>(FindObjectsSortMode.None).Length + " + " + Object.FindObjectsByType<SanctuaryOnlooker>(FindObjectsSortMode.None).Length);
        };
    }
}

