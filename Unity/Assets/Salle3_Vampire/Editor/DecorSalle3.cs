using UnityEditor;
using UnityEngine;

/// <summary>
/// Salle 3 : décor (étape 2) — fenêtre gothique, croix en or, toiles d'araignée. Modèles Sketchfab CC BY (voir CREDITS.txt).
/// Appelé à la fin de la génération de la greybox.
/// </summary>
public static class DecorSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Sketchfab";

    // Réglages d'orientation des modèles (vérifiés sur les photos)
    static readonly Vector3 RotFenetre = new Vector3(0, 0, 0);
    static readonly Vector3 RotCroix = new Vector3(0, 180, 0);

    public static void Appliquer(Transform root)
    {
        var groupe = root.Find("Décor");
        if (groupe != null) Object.DestroyImmediate(groupe.gameObject);
        groupe = new GameObject("Décor").transform;
        groupe.SetParent(root, false);

        // Vraie fenêtre dans l'ouverture du mur nord : vitrail au plomb, nuit dehors, lune sur le cercueil
        FenetreSalle3.Creer(groupe);

        // Croix en or, à gauche de la fenêtre
        var croix = Support(groupe, "Croix en or", new Vector3(-0.6f, 1.8f, 1.6f));
        var orGrave = MatCroix();
        ModelesSketchfab.Poser(croix, "Croix", new[] { orGrave }, new Vector3(0.3f, 0.48f, 0.05f), RotCroix, ModelesSketchfab.Ancrage.Centre, new Vector3(0, 0, 0.012f)); // encastrée dans la pierre
        RepartirMateriauxCroix(croix, orGrave, MatCroixBois());

        Toiles(groupe);
        Debug.Log("[Salle 3] Décor posé (fenêtre, croix, toiles).");
    }

    static Transform Support(Transform parent, string nom, Vector3 pos)
    {
        var t = new GameObject(nom).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }


    static Material MatCroix()
    {
        var m = Materiau("Croix", "Croix");
        m.SetColor("_BaseColor", new Color(1f, 0.78f, 0.38f)); // or
        m.SetFloat("_Metallic", 0.65f);
        m.SetFloat("_Smoothness", 0.62f);
        var nor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/Croix/Croix_Normale.png");
        if (nor != null) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); }
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Le modèle a deux matériaux : la face gravée et le « bois » (dos, côtés). Les deux deviennent de l'or.</summary>
    static void RepartirMateriauxCroix(Transform croix, Material grave, Material bois)
    {
        var orig = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dossier}/Croix/Croix.fbx").GetComponentsInChildren<Renderer>(true);
        var inst = croix.GetComponentsInChildren<Renderer>(true);
        var lignes = new System.Collections.Generic.List<string>();
        for (int i = 0; i < Mathf.Min(orig.Length, inst.Length); i++)
        {
            var om = orig[i].sharedMaterials; var sm = inst[i].sharedMaterials;
            for (int k = 0; k < Mathf.Min(om.Length, sm.Length); k++)
            {
                string n = om[k] != null ? om[k].name : "";
                bool estBois = n.ToLowerInvariant().Contains("wood") || n.ToLowerInvariant().Contains("edge");
                sm[k] = estBois ? bois : grave;
                lignes.Add($"{inst[i].name} [{k}] {n} -> {(estBois ? "bois" : "gravé")}");
            }
            inst[i].sharedMaterials = sm;
        }
        System.IO.File.WriteAllLines(System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "Captures", "materiaux_croix.txt"), lignes);
    }

    static Material MatCroixBois()
    {
        var m = Materiau("Croix", "CroixBois");
        m.SetColor("_BaseColor", new Color(0.85f, 0.62f, 0.28f)); // or plus sombre, patiné
        m.SetFloat("_Metallic", 0.6f);
        m.SetFloat("_Smoothness", 0.5f);
        var nor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/Croix/CroixBois_Normale.png");
        if (nor != null) { m.SetTexture("_BumpMap", nor); m.EnableKeyword("_NORMALMAP"); }
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Materiau(string obj, string prefixe)
    {
        string chemin = $"{Dossier}/{obj}/{prefixe}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, chemin); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/{obj}/{prefixe}_Couleur.png"));
        return m;
    }

    // ---------- toiles d'araignée ----------

    struct Coin { public Vector3 pos; public Vector3 regard; public float taille; public int toile; }

    static readonly Coin[] Coins =
    {
        // Coins du plafond, plus bas et plus grands qu'avant pour être vus à la torche
        new Coin { pos = new Vector3(-1.5f, 2.35f, 1.5f), regard = new Vector3(1, -0.6f, -1), taille = 0.75f, toile = 0 },
        new Coin { pos = new Vector3(1.5f, 2.35f, 1.5f), regard = new Vector3(-1, -0.6f, -1), taille = 0.7f, toile = 1 },
        new Coin { pos = new Vector3(1.5f, 2.35f, -1.5f), regard = new Vector3(-1, -0.6f, 1), taille = 0.75f, toile = 3 },
        // Au-dessus de la bibliothèque, contre le mur sud
        new Coin { pos = new Vector3(-1.5f, 1.75f, -1.5f), regard = new Vector3(1, -0.2f, 1), taille = 0.55f, toile = 2 },
        // Sous la table du labo et entre le tréteau du cercueil et le mur
        new Coin { pos = new Vector3(1.52f, 0.55f, 0.72f), regard = new Vector3(-1, 0.2f, -1), taille = 0.4f, toile = 4 },
        new Coin { pos = new Vector3(-1.5f, 0.3f, 1.5f), regard = new Vector3(1, 0.3f, -1), taille = 0.45f, toile = 4 },
        // Haut de l'encadrement de la porte (vu en se retournant)
        new Coin { pos = new Vector3(0.45f, 2.12f, -1.58f), regard = new Vector3(-0.5f, -0.4f, 1), taille = 0.35f, toile = 1 },
    };

    static void Toiles(Transform groupe)
    {
        var obj = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dossier}/Toiles/Toiles.obj");
        if (obj == null) { Debug.LogWarning("[Salle 3] Toiles introuvables"); return; }
        var mats = new[] { MatToile(1), MatToile(2), MatToile(3) };
        var filtres = obj.GetComponentsInChildren<MeshFilter>(true);
        if (filtres.Length == 0) return;
        var g = new GameObject("Toiles d'araignée").transform;
        g.SetParent(groupe, false);
        for (int i = 0; i < Coins.Length; i++)
        {
            var c = Coins[i];
            var source = filtres[c.toile % filtres.Length];
            var go = new GameObject("Toile " + (i + 1));
            go.transform.SetParent(g, false);
            var mesh = DoubleFace(source.sharedMesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            var src = source.GetComponent<MeshRenderer>();
            int n = src != null ? src.sharedMaterials.Length : 1;
            var tab = new Material[n];
            for (int k = 0; k < n; k++) tab[k] = mats[(c.toile + k) % mats.Length];
            r.sharedMaterials = tab;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // centrée sur le coin, tournée vers la pièce, mise à la taille voulue
            var b = mesh.bounds;
            float k2 = c.taille / Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            go.transform.localScale = Vector3.one * k2;
            go.transform.rotation = Quaternion.LookRotation(-c.regard.normalized, Vector3.up);
            go.transform.position = c.pos - go.transform.rotation * (b.center * k2);
        }
    }

    /// <summary>
    /// Copie du maillage avec les deux faces : chaque côté reçoit la lumière correctement
    /// (avec un seul côté affiché des deux faces, le dos apparaissait noir et épais).
    /// </summary>
    static Mesh DoubleFace(Mesh src)
    {
        string chemin = $"{Dossier}/Toiles/{src.name}_DeuxFaces.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
        if (m != null) return m;
        var v = src.vertices; var n = src.normals; var uv = src.uv;
        int c = v.Length;
        var v2 = new Vector3[c * 2]; var n2 = new Vector3[c * 2]; var uv2 = new Vector2[c * 2];
        for (int i = 0; i < c; i++)
        {
            v2[i] = v2[i + c] = v[i];
            n2[i] = n.Length == c ? n[i] : Vector3.up; n2[i + c] = -n2[i];
            if (uv.Length == c) uv2[i] = uv2[i + c] = uv[i];
        }
        m = new Mesh { name = src.name + " deux faces", indexFormat = c * 2 > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        m.vertices = v2; m.normals = n2; m.uv = uv2;
        m.subMeshCount = src.subMeshCount;
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var t = src.GetTriangles(s);
            var t2 = new int[t.Length * 2];
            for (int i = 0; i < t.Length; i += 3)
            {
                t2[i] = t[i]; t2[i + 1] = t[i + 1]; t2[i + 2] = t[i + 2];
                t2[t.Length + i] = t[i] + c; t2[t.Length + i + 1] = t[i + 2] + c; t2[t.Length + i + 2] = t[i + 1] + c;
            }
            m.SetTriangles(t2, s);
        }
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, chemin);
        return m;
    }

    static Material MatToile(int i)
    {
        string chemin = $"{Dossier}/Toiles/Toile_{i}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, chemin); }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/Toiles/Toile_{i}.png");
        var imp = AssetImporter.GetAtPath($"{Dossier}/Toiles/Toile_{i}.png") as TextureImporter;
        // Fils fins, gris poussière, un peu translucides ; de loin ils s'effacent (comme de vraies toiles)
        if (imp != null && (!imp.alphaIsTransparency || imp.mipMapsPreserveCoverage))
        {
            imp.alphaIsTransparency = true;
            imp.mipMapsPreserveCoverage = false;
            imp.SaveAndReimport();
        }
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", new Color(0.78f, 0.76f, 0.72f, 0.55f));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetFloat("_AlphaClip", 0f); m.DisableKeyword("_ALPHATEST_ON");
        m.SetFloat("_Cull", 2f); // le maillage a déjà ses deux faces
        m.SetFloat("_Smoothness", 0.35f);
        m.DisableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", Color.black);
        EditorUtility.SetDirty(m);
        return m;
    }
}
