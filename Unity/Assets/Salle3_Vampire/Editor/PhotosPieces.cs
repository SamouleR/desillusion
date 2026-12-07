using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Outil de vérification : photographie chaque pièce d'un FBX (chemin dans Unity/Commandes/pieces.txt), de face et de côté.</summary>
public static class PhotosPieces
{
    /// <summary>Morceaux non reliés d'un mesh (sommets soudés par position) : nombre de triangles et boîte englobante.</summary>
    public static System.Collections.Generic.List<string> Composantes(Mesh m)
    {
        var v = m.vertices; var t = m.triangles;
        var cle = new System.Collections.Generic.Dictionary<Vector3Int, int>();
        var id = new int[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var k = Vector3Int.RoundToInt(v[i] * 10000f);
            if (!cle.TryGetValue(k, out int j)) { j = cle.Count; cle[k] = j; }
            id[i] = j;
        }
        var parent = new int[cle.Count];
        for (int i = 0; i < parent.Length; i++) parent[i] = i;
        int Racine(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        for (int i = 0; i < t.Length; i += 3)
        {
            int a = Racine(id[t[i]]), b = Racine(id[t[i + 1]]), c = Racine(id[t[i + 2]]);
            parent[b] = a; parent[Racine(c)] = a;
        }
        var groupes = new System.Collections.Generic.Dictionary<int, (int tris, Bounds b)>();
        for (int i = 0; i < t.Length; i += 3)
        {
            int r = Racine(id[t[i]]);
            var p = v[t[i]];
            if (!groupes.TryGetValue(r, out var g)) g = (0, new Bounds(p, Vector3.zero));
            g.b.Encapsulate(p); g.b.Encapsulate(v[t[i + 1]]); g.b.Encapsulate(v[t[i + 2]]); g.tris++;
            groupes[r] = g;
        }
        var res = new System.Collections.Generic.List<string>();
        foreach (var g in groupes.Values) res.Add($"{g.tris} tris, centre {g.b.center}, taille {g.b.size}");
        res.Sort();
        return res;
    }

    [MenuItem("Désillusion/Salle 3 : photos des pièces d'un modèle (vérification)")]
    static void Photos()
    {
        string projet = Directory.GetParent(Application.dataPath).FullName;
        string chemin = File.ReadAllText(Path.Combine(projet, "Commandes", "pieces.txt")).Trim();
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
        if (fbx == null) { Debug.LogWarning("[Salle 3] Modèle introuvable : " + chemin); return; }
        string dossier = Path.Combine(projet, "Captures", "Pieces");
        Directory.CreateDirectory(dossier);

        var inst = (GameObject)Object.Instantiate(fbx, new Vector3(100, 0, 0), Quaternion.identity);
        var cam = new GameObject("cam").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.3f, 0.3f, 0.33f);
        cam.fieldOfView = 30f; cam.nearClipPlane = 0.01f; cam.farClipPlane = 100f;
        var lum = new GameObject("lum").AddComponent<Light>();
        lum.type = LightType.Directional; lum.intensity = 1.5f; lum.transform.rotation = Quaternion.Euler(40, -30, 0);
        var rt = new RenderTexture(512, 512, 24); cam.targetTexture = rt;
        var renderers = inst.GetComponentsInChildren<Renderer>();
        foreach (var cible in renderers)
        {
            foreach (var r in renderers) r.enabled = r == cible;
            var b = cible.bounds; float d = b.extents.magnitude * 4f;
            string[] vues = { "face", "cote", "dessus" };
            Vector3[] dirs = { Vector3.back, Vector3.right, Vector3.up + Vector3.back * 0.01f };
            for (int i = 0; i < 3; i++)
            {
                cam.transform.position = b.center + dirs[i].normalized * d;
                cam.transform.LookAt(b.center);
                cam.Render(); RenderTexture.active = rt;
                var t = new Texture2D(512, 512, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); t.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dossier, $"{cible.name}_{vues[i]}.png"), t.EncodeToPNG());
                Object.DestroyImmediate(t);
            }
            File.AppendAllText(Path.Combine(dossier, "pieces.txt"), $"{cible.name} centre {b.center - new Vector3(100, 0, 0)} taille {b.size}\n");
            var mf = cible.GetComponent<MeshFilter>();
            if (mf != null) foreach (var c in Composantes(mf.sharedMesh))
                File.AppendAllText(Path.Combine(dossier, "pieces.txt"), $"   morceau : {c}\n");
        }
        cam.targetTexture = null; rt.Release();
        Object.DestroyImmediate(inst); Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(lum.gameObject);
        Debug.Log("[Salle 3] Photos des pièces dans " + dossier);
    }
}
