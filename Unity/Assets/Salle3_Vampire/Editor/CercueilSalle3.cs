using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Salle 3 : le cercueil ouvert.
/// - La cuve est générée ici (forme hexagonale des cercueils anciens, parois en bois, intérieur garni de lin),
///   parce que le modèle Sketchfab est un bloc fermé.
/// - Le couvercle est le cercueil Sketchfab « Wooden Coffins (Free) » aplati, appuyé contre le mur.
/// Les objets de la greybox (« Caisse », « Couvercle appuyé ») restent pour les scripts mais sont cachés.
/// </summary>
public static class CercueilSalle3
{
    const string Habillage = "Assets/Salle3_Vampire/Materiaux/Habillage";
    const string MeshDir = "Assets/Salle3_Vampire/Modeles/GreyboxMeshes";

    // Contour vu de dessus (x = longueur, tête à -X ; z = demi-largeur), en mètres
    static readonly Vector2[] Contour =
    {
        new Vector2(-0.95f, -0.2f), new Vector2(-0.55f, -0.33f), new Vector2(0.95f, -0.19f),
        new Vector2(0.95f, 0.19f), new Vector2(-0.55f, 0.33f), new Vector2(-0.95f, 0.2f),
    };
    const float Hauteur = 0.32f, Epaisseur = 0.025f;
    static readonly Vector3 CentreCuve = new Vector3(0, 0.5f, 1f);
    public static Vector3 FondInterieur => CentreCuve + Vector3.up * Epaisseur;

    public static void Appliquer(Transform root)
    {
        var groupe = root.Find("1 Cercueil (illusion + loupe)");
        if (groupe == null) return;
        var bois = AssetDatabase.LoadAssetAtPath<Material>($"{Habillage}/Bois sombre.mat");
        var lin = AssetDatabase.LoadAssetAtPath<Material>($"{Habillage}/Lin.mat");
        if (lin != null) { lin.SetColor("_BaseColor", new Color(0.62f, 0.56f, 0.46f)); Tissu.Appliquer(lin, 40f, 0.9f); } // garniture vieillie, moins claire

        // Cuve ouverte à la place de la « Caisse »
        var caisse = groupe.Find("Caisse");
        if (caisse != null)
        {
            Cacher(caisse);
            var cuve = new GameObject("Cercueil ouvert");
            cuve.transform.SetParent(groupe, false);
            cuve.transform.localPosition = CentreCuve; // posé sur les tréteaux
            var mesh = Cuve();
            cuve.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = cuve.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { bois, lin };
            cuve.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        // Couvercle : le cercueil Sketchfab aplati, appuyé au mur nord
        var ancien = groupe.Find("Couvercle appuyé");
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Salle3_Vampire/Modeles/Sketchfab/Cercueil/Cercueil.fbx");
        if (ancien != null && fbx != null)
        {
            Cacher(ancien);
            var c = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            PrefabUtility.UnpackPrefabInstance(c, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            c.name = "Couvercle (modèle Sketchfab)";
            c.transform.SetParent(groupe, false);
            foreach (var r in c.GetComponentsInChildren<Renderer>(true))
                if (r.name != "low3") Object.DestroyImmediate(r.gameObject); // on garde le cercueil n°1
            var piece = c.GetComponentInChildren<Renderer>();
            var mfPiece = piece.GetComponent<MeshFilter>();
            mfPiece.sharedMesh = SansCroix(mfPiece.sharedMesh); // la croix du couvercle est retirée
            piece.sharedMaterial = ModelesSketchfab.MatPBR("Cercueil", "Cercueil1", false);
            piece.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // aplati à 7 cm, ramené à 1,9 m de haut, centré sur l'ancien couvercle
            var b = piece.bounds; // monde, modèle à l'origine sans rotation
            c.transform.localScale = new Vector3(0.62f / b.size.x, 1.9f / b.size.y, 0.07f / b.size.z);
            c.transform.localRotation = Quaternion.Euler(-12f, 180f, 0f); // face (croix) vers la pièce, haut contre le mur
            var centreActuel = piece.bounds.center;
            c.transform.position += ancien.position - centreActuel;
        }
        Debug.Log("[Salle 3] Cercueil ouvert et couvercle posés.");
    }

    /// <summary>Copie du mesh sans la croix : le morceau mince et haut posé sur la face (repéré par sa forme).</summary>
    static Mesh SansCroix(Mesh src)
    {
        var v = src.vertices;
        var cle = new Dictionary<Vector3Int, int>(); var id = new int[v.Length];
        for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(v[i] * 10000f); if (!cle.TryGetValue(k, out int j)) { j = cle.Count; cle[k] = j; } id[i] = j; }
        var parent = new int[cle.Count]; for (int i = 0; i < parent.Length; i++) parent[i] = i;
        int R(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        var tous = src.triangles;
        for (int i = 0; i < tous.Length; i += 3) { int a = R(id[tous[i]]); parent[R(id[tous[i + 1]])] = a; parent[R(id[tous[i + 2]])] = a; }
        var boites = new Dictionary<int, Bounds>();
        for (int i = 0; i < tous.Length; i++) { int r = R(id[tous[i]]); if (!boites.TryGetValue(r, out var b)) b = new Bounds(v[tous[i]], Vector3.zero); b.Encapsulate(v[tous[i]]); boites[r] = b; }
        var croix = new HashSet<int>();
        foreach (var kv in boites) if (kv.Value.size.y > 0.5f && kv.Value.size.z < 0.06f && kv.Value.size.x < 0.5f) croix.Add(kv.Key);

        var m = Object.Instantiate(src); m.name = "Couvercle sans croix";
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var t = src.GetTriangles(s); var garde = new List<int>();
            for (int i = 0; i < t.Length; i += 3) if (!croix.Contains(R(id[t[i]]))) { garde.Add(t[i]); garde.Add(t[i + 1]); garde.Add(t[i + 2]); }
            m.SetTriangles(garde, s);
        }
        string chemin = $"{MeshDir}/Couvercle sans croix.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(chemin) != null) AssetDatabase.DeleteAsset(chemin);
        AssetDatabase.CreateAsset(m, chemin);
        Debug.Log($"[Salle 3] Couvercle : {croix.Count} morceau(x) de croix retiré(s)");
        return m;
    }

    static void Cacher(Transform t)
    {
        var r = t.GetComponent<Renderer>(); if (r != null) r.enabled = false;
        var col = t.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col);
    }

    /// <summary>Cuve : parois extérieures, intérieures, rebord, fond. UV en mètres (comme les matériaux de l'habillage).</summary>
    static Mesh Cuve()
    {
        string chemin = $"{MeshDir}/Cercueil ouvert.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
        if (m == null) { m = new Mesh { name = "Cercueil ouvert" }; AssetDatabase.CreateAsset(m, chemin); }
        m.Clear();

        var v = new List<Vector3>(); var uv = new List<Vector2>();
        var tBois = new List<int>(); var tLin = new List<int>();
        int n = Contour.Length;
        var ext = Contour;
        var inte = Retrait(Contour, Epaisseur);
        float fond = Epaisseur;

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, List<int> tri)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            float l = Vector3.Distance(a, b), h = Vector3.Distance(a, d);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(l, 0)); uv.Add(new Vector2(l, h)); uv.Add(new Vector2(0, h));
            tri.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        Vector3 P(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            // paroi extérieure (vue de dehors)
            Quad(P(ext[j], 0), P(ext[i], 0), P(ext[i], Hauteur), P(ext[j], Hauteur), tBois);
            // paroi intérieure (vue de dedans) : garniture
            Quad(P(inte[i], fond), P(inte[j], fond), P(inte[j], Hauteur), P(inte[i], Hauteur), tLin);
            // rebord
            Quad(P(ext[i], Hauteur), P(inte[i], Hauteur), P(inte[j], Hauteur), P(ext[j], Hauteur), tBois);
        }
        // fond intérieur (lin) et dessous (bois) : éventail depuis le centre
        Vector2 centre = Vector2.zero; foreach (var p in inte) centre += p; centre /= n;
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n, k = v.Count;
            v.Add(P(centre, fond)); v.Add(P(inte[j], fond)); v.Add(P(inte[i], fond));
            uv.Add(centre); uv.Add(inte[j]); uv.Add(inte[i]);
            tLin.AddRange(new[] { k, k + 1, k + 2 });
            k = v.Count;
            v.Add(P(centre, 0)); v.Add(P(ext[i], 0)); v.Add(P(ext[j], 0));
            uv.Add(centre); uv.Add(ext[i]); uv.Add(ext[j]);
            tBois.AddRange(new[] { k, k + 1, k + 2 });
        }
        m.SetVertices(v); m.SetUVs(0, uv);
        m.subMeshCount = 2;
        m.SetTriangles(tBois, 0); m.SetTriangles(tLin, 1);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Contour décalé vers l'intérieur (polygone convexe, sens trigo).</summary>
    static Vector2[] Retrait(Vector2[] c, float d)
    {
        int n = c.Length; var res = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            Vector2 a = c[(i - 1 + n) % n], b = c[i], e = c[(i + 1) % n];
            Vector2 n1 = Normale(b - a), n2 = Normale(e - b);
            Vector2 bis = (n1 + n2).normalized;
            float k = d / Mathf.Max(0.2f, Vector2.Dot(bis, n1));
            res[i] = b + bis * k;
        }
        return res;
    }
    static Vector2 Normale(Vector2 dir) => new Vector2(-dir.y, dir.x).normalized; // vers l'intérieur pour un contour trigo
}
