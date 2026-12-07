using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Outil de vérification : photographie chaque « Modèle ... » sous 3 angles (dans Unity/Captures).</summary>
public static class PhotosModeles
{
    [MenuItem("Désillusion/Salle 3 : photos des modèles (vérification)")]
    static void Photos()
    {
        string dossier = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Captures");
        Directory.CreateDirectory(dossier);
        var camGo = new GameObject("Cam photo");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.25f, 0.25f, 0.28f);
        cam.fieldOfView = 35f;
        cam.nearClipPlane = 0.01f;
        var lumGo = new GameObject("Lumière photo");
        var lum = lumGo.AddComponent<Light>();
        lum.type = LightType.Point; lum.range = 3f; lum.intensity = 3f;
        var rt = new RenderTexture(512, 512, 24);
        cam.targetTexture = rt;

        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            bool accessoire = t.name == "Mouchoir (frère malade)" || t.name == "Lame de verre";
            if (!t.name.StartsWith("Modèle ") && !accessoire) continue;
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) continue;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float d = Mathf.Max(b.extents.magnitude * 3.2f, 0.25f);
            // Vue depuis le centre de la pièce, vue de dessus, vue de côté
            var versCentre = (new Vector3(0, 1.6f, 0) - b.center).normalized;
            var dirs = new[] { versCentre, Vector3.up + versCentre * 0.01f, Vector3.Cross(Vector3.up, versCentre).normalized };
            string[] noms = { "joueur", "dessus", "cote" };
            for (int i = 0; i < 3; i++)
            {
                cam.transform.position = b.center + dirs[i].normalized * d;
                cam.transform.LookAt(b.center, i == 1 ? -versCentre : Vector3.up);
                lum.transform.position = cam.transform.position + Vector3.up * 0.2f;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(512, 512, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dossier, $"{(accessoire ? t.name.Split(' ')[0] : t.name.Substring(7))}_{noms[i]}.png"), tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
        }
        // Dimensions de chaque FBX dans son propre repère (pour régler les rotations)
        var lignes = new System.Collections.Generic.List<string>();
        foreach (var chemin in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Salle3_Vampire/Modeles/Sketchfab" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(chemin);
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(p));
            go.transform.position = Vector3.zero; go.transform.rotation = Quaternion.identity; go.transform.localScale = Vector3.one;
            var rs2 = go.GetComponentsInChildren<Renderer>();
            var bb = rs2[0].bounds; foreach (var r in rs2) bb.Encapsulate(r.bounds);
            lignes.Add($"{p} taille {bb.size.x:0.000} {bb.size.y:0.000} {bb.size.z:0.000} centre {bb.center.x:0.000} {bb.center.y:0.000} {bb.center.z:0.000}");
            foreach (var tr in go.GetComponentsInChildren<Transform>()) lignes.Add($"   {tr.name} rot {tr.localEulerAngles} echelle {tr.localScale}");
            Object.DestroyImmediate(go);
        }
        File.WriteAllLines(Path.Combine(dossier, "dimensions.txt"), lignes);
        cam.targetTexture = null;
        Object.DestroyImmediate(camGo); Object.DestroyImmediate(lumGo); rt.Release();
        Debug.Log("[Salle 3] Photos dans " + dossier);
    }
}
