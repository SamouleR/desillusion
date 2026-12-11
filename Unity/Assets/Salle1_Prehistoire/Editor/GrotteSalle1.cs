using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Grotte de Samuel (Unity/SourceArt/GrotteTutoriel/Grotte.blend), exportée en FBX avec ses matériaux
/// procéduraux cuits en textures (couleur + relief). Ce menu règle l'import, crée les matériaux URP,
/// le prefab Prefabs/Grotte.prefab et une scène d'aperçu (Scenes/Grotte_Apercu.unity) qu'il ouvre.
/// La scène de la salle 1 (Salle1_Prehistoire.unity) n'est pas modifiée : c'est à Samuel d'y poser le prefab.
/// </summary>
public static class GrotteSalle1
{
    const string Dossier = "Assets/Salle1_Prehistoire/Modeles/Grotte";
    const string Prefab = "Assets/Salle1_Prehistoire/Prefabs/Grotte.prefab";
    const string Scene = "Assets/Salle1_Prehistoire/Scenes/Grotte_Apercu.unity";

    [MenuItem("Désillusion/Salle 1 : importer la grotte de Samuel")]
    public static void Importer()
    {
        foreach (var n in new[] { "Voute", "Sol", "Eboulis" })
        {
            var imp = AssetImporter.GetAtPath($"{Dossier}/{n}_Normale.png") as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
        }
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dossier}/Grotte.fbx");
        if (fbx == null) { Debug.LogError("[Salle 1] Grotte.fbx introuvable dans " + Dossier); return; }

        var racine = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        racine.name = "Grotte";
        foreach (var r in racine.GetComponentsInChildren<MeshRenderer>())
        {
            string n = r.name.Contains("Voute") ? "Voute" : r.name.Contains("Sol") ? "Sol" : "Eboulis";
            r.sharedMaterial = Materiau(n);
            r.shadowCastingMode = n == "Eboulis" ? ShadowCastingMode.On : ShadowCastingMode.TwoSided;
            if (n == "Sol") r.gameObject.AddComponent<MeshCollider>(); // pour marcher / se téléporter
        }
        // la lumière du jour au fond de la grotte, et une faible lumière froide à l'entrée (comme dans le rendu de Samuel)
        Lumiere(racine.transform, "Lumière du seuil (fond)", new Vector3(0.4f, 4.0f, 12.0f), new Color(0.84f, 0.9f, 1f), 6f, 16f);
        Lumiere(racine.transform, "Lumière de l'entrée", new Vector3(1.0f, 2.4f, -4.0f), new Color(0.63f, 0.69f, 0.8f), 1.2f, 8f);
        Directory.CreateDirectory("Assets/Salle1_Prehistoire/Prefabs");
        var prefab = PrefabUtility.SaveAsPrefabAsset(racine, Prefab);
        Object.DestroyImmediate(racine);

        // scène d'aperçu : la grotte et une caméra au point de vue du rendu de Samuel
        EditorSceneManager.SaveOpenScenes(); // pas de fenêtre de confirmation (le pilote ne peut pas cliquer)
        var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        PrefabUtility.InstantiatePrefab(prefab);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.06f, 0.065f, 0.08f);
        var cam = new GameObject("Caméra d'aperçu").AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.transform.position = new Vector3(-0.3f, 1.35f, -4.8f);
        cam.transform.rotation = Quaternion.Euler(-2f, 0f, 0f);
        cam.fieldOfView = 60f;
        cam.backgroundColor = new Color(0.82f, 0.87f, 0.95f); // le jour au bout du passage, comme dans le rendu
        cam.clearFlags = CameraClearFlags.SolidColor;
        EditorSceneManager.SaveScene(sc, Scene);

        // capture pour vérifier sans ouvrir le casque
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var img = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        img.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); img.Apply();
        RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt);
        Directory.CreateDirectory("Captures");
        File.WriteAllBytes("Captures/Grotte_Apercu.png", img.EncodeToPNG());
        Debug.Log("[Salle 1] Grotte importée : prefab " + Prefab + ", aperçu ouvert : " + Scene);
    }

    static Material Materiau(string n)
    {
        string chemin = $"{Dossier}/{n}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, chemin); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/{n}_Couleur.jpg"));
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/{n}_Normale.png"));
        m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_Smoothness", n == "Sol" ? 0.35f : 0.15f); // sol de gravier humide un peu brillant
        m.SetFloat("_Cull", 0f); // la voûte se voit de l'intérieur
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Lumiere(Transform parent, string nom, Vector3 pos, Color c, float intensite, float portee)
    {
        var l = new GameObject(nom).AddComponent<Light>();
        l.transform.SetParent(parent, false);
        l.transform.localPosition = pos;
        l.type = LightType.Point; l.color = c; l.intensity = intensite; l.range = portee;
        l.shadows = LightShadows.None;
    }
}
