using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Outil de vérification (salle 3) : photographie des modèles importés sous plusieurs angles,
/// loin de la crypte, pour vérifier leur orientation avant de les poser.
/// Livres12 : chaque livre est photographié de ses 4 côtés (+X, -X, +Z, -Z) pour trouver le dos.
/// </summary>
static class ApercuModeles
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Sketchfab";

    [MenuItem("Désillusion/Salle 3 : aperçu des nouveaux modèles (vérification)")]
    static void Apercu()
    {
        string sortie = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Captures", "Apercu");
        Directory.CreateDirectory(sortie);
        var racine = new GameObject("Aperçu temporaire").transform;
        racine.position = new Vector3(200, 0, 0);
        lum = new GameObject("Lumière").AddComponent<Light>();
        lum.type = LightType.Directional; lum.intensity = 1.6f; lum.transform.rotation = Quaternion.Euler(35, 30, 0);
        lum.transform.SetParent(racine, false);
        try
        {
            // Livres : un par un, 4 côtés
            var livres = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dossier}/Livres12/Livres12.obj");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(livres);
            inst.transform.SetParent(racine, false);
            foreach (Transform b in inst.transform)
            {
                foreach (Transform o in inst.transform) o.gameObject.SetActive(o == b);
                var r = b.GetComponent<Renderer>();
                if (r == null) continue;
                var c = r.bounds.center; float d = r.bounds.extents.magnitude * 2.6f;
                foreach (var (nom, dir) in new[] { ("px", Vector3.right), ("mx", Vector3.left), ("pz", Vector3.forward), ("mz", Vector3.back) })
                    Photo(Path.Combine(sortie, $"livre_{b.name.Split('_')[0]}_{nom}.png"), c + dir * d + Vector3.up * d * 0.25f, c);
            }
            Object.DestroyImmediate(inst);
            // Autres modèles : 2 vues
            foreach (var n in new[] { "Ail", "Candelabre", "Coffre", "Pieu", "PileLivres", "Tableau1" })
            {
                var m = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dossier}/{n}/{n}.obj");
                if (m == null) continue;
                var g = (GameObject)PrefabUtility.InstantiatePrefab(m);
                g.transform.SetParent(racine, false);
                var b = new Bounds(g.transform.position, Vector3.zero);
                foreach (var r in g.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
                float d = b.extents.magnitude * 2.4f;
                Photo(Path.Combine(sortie, $"{n}_face.png"), b.center + new Vector3(0.3f, 0.35f, -1f).normalized * d, b.center);
                Photo(Path.Combine(sortie, $"{n}_cote.png"), b.center + new Vector3(1f, 0.35f, 0.3f).normalized * d, b.center);
                Debug.Log($"[Aperçu] {n} : taille {b.size}");
                Object.DestroyImmediate(g);
            }
        }
        finally { Object.DestroyImmediate(racine.gameObject); }
        Debug.Log("[Aperçu] Images dans " + sortie);
    }

    static Light lum;

    static void Photo(string chemin, Vector3 pos, Vector3 cible)
    {
        // Lumière dans l'axe de la caméra : chaque face photographiée est éclairée
        if (lum != null) lum.transform.rotation = Quaternion.LookRotation(cible - pos);
        var go = new GameObject("Cam aperçu");
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos; cam.transform.LookAt(cible);
        cam.fieldOfView = 30f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.6f, 0.65f);
        cam.nearClipPlane = 0.01f; cam.farClipPlane = 1000f;
        var rt = new RenderTexture(256, 256, 24);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(256, 256, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); tex.Apply();
        File.WriteAllBytes(chemin, tex.EncodeToPNG());
        RenderTexture.active = null; cam.targetTexture = null;
        Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(go);
    }
}
