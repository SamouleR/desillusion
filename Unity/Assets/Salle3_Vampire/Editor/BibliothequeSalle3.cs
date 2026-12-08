using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Salle 3 : bibliothèque ancienne contre le mur ouest, près de la porte.
/// Modèle « Antique wooden bookcase » (Lorenzo Drago, CC BY). Quatre cases à hauteur des yeux
/// sont vidées et remplies de livres dont les titres viennent de Textes/titres_bibliotheque.txt.
/// </summary>
public static class BibliothequeSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Sketchfab/Bibliotheque";
    const string FichierTitres = "Assets/Salle3_Vampire/Textes/titres_bibliotheque.txt";
    const float Echelle = 0.32f;
    // Piles de livres d'origine remplacées par nos livres (cases à 0,83 m et 1 m de haut)
    static readonly string[] CasesVidees = { "Cube.033", "Cube.028", "Cube.046", "Cube.048", "Cube.062", "Cube.057", "Cube.064", "Cube.023" };
    static readonly Color[] Cuirs =
    {
        new Color(0.30f, 0.07f, 0.06f), new Color(0.12f, 0.18f, 0.11f), new Color(0.26f, 0.16f, 0.09f),
        new Color(0.09f, 0.10f, 0.17f), new Color(0.10f, 0.08f, 0.07f), new Color(0.36f, 0.27f, 0.17f),
    };

    public static void Poser(Transform parent)
    {
        var obj = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dossier}/Bibliotheque.obj");
        if (obj == null) { Debug.LogWarning("[Salle 3] Bibliothèque introuvable : " + Dossier); return; }

        var racine = new GameObject("Bibliothèque").transform;
        racine.SetParent(parent, false);
        var meuble = (GameObject)PrefabUtility.InstantiatePrefab(obj);
        meuble.name = "Meuble";
        meuble.transform.SetParent(racine, false);
        // Dos du meuble contre le mur ouest (x = -1,6), façade vers la pièce
        racine.position = new Vector3(-1.595f, 0f, -0.97f);
        racine.rotation = Quaternion.Euler(0, 90f, 0);
        meuble.transform.localScale = Vector3.one * Echelle;

        var matMeuble = ModelesSketchfab.MatPBR("Bibliotheque", "Bibliotheque_bookcase", false);
        var matLivres = Eclaircir(ModelesSketchfab.MatPBR("Bibliotheque", "Bibliotheque_book-stacks", false), 1.35f);
        var cases = new List<Bounds>();
        foreach (var r in meuble.GetComponentsInChildren<MeshRenderer>())
        {
            bool pile = r.name.Contains("book-stacks");
            r.sharedMaterial = pile ? matLivres : matMeuble;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach (var c in CasesVidees)
                if (r.name.StartsWith(c + "_")) { cases.Add(r.bounds); r.gameObject.SetActive(false); }
        }
        if (cases.Count == 0)
            Debug.LogWarning("[Salle 3] Bibliothèque : cases introuvables. Noms : " +
                string.Join(", ", System.Linq.Enumerable.Select(meuble.GetComponentsInChildren<MeshRenderer>(true), r => r.name)));
        // Un seul collider simple pour le meuble (on ne traverse pas, on ne grimpe pas dessus)
        var b = new Bounds(racine.position, Vector3.zero);
        foreach (var r in meuble.GetComponentsInChildren<MeshRenderer>()) b.Encapsulate(r.bounds);
        var col = racine.gameObject.AddComponent<BoxCollider>();
        col.center = racine.InverseTransformPoint(b.center) - new Vector3(0, 0, 0.03f);
        col.size = new Vector3(b.size.z, b.size.y, b.size.x * 0.6f);

        var titres = LireTitres();
        RemplirAvecVraisLivres(racine, cases, titres);
    }

    // ---------- vrais livres (modèle « 12 Old Books », Pedro Belthori, CC BY) ----------

    const string DossierLivres = "Assets/Salle3_Vampire/Modeles/Sketchfab/Livres12";
    const string DossierTitres = "Assets/Salle3_Vampire/Modeles/Sketchfab/Bibliotheque/Titres";

    // Côté du dos de chaque livre dans le modèle (vérifié sur photos : menu « aperçu des nouveaux modèles »)
    static readonly Dictionary<int, Vector3> Dos = new Dictionary<int, Vector3>
    {
        { 1, Vector3.right }, { 4, Vector3.right }, { 5, Vector3.forward }, { 6, Vector3.right }, { 7, Vector3.back },
        { 8, Vector3.forward }, { 9, Vector3.left }, { 10, Vector3.forward }, { 11, Vector3.forward }, { 12, Vector3.forward },
    };

    struct ModeleLivre { public int n; public Mesh mesh; public Material mat; public Quaternion corr; public Bounds b; }

    static List<ModeleLivre> ChargerLivres()
    {
        var l = new List<ModeleLivre>();
        var obj = AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierLivres}/Livres12.obj");
        if (obj == null) { Debug.LogWarning("[Salle 3] Livres12 introuvable"); return l; }
        foreach (var mf in obj.GetComponentsInChildren<MeshFilter>(true))
        {
            var nom = mf.name.Split('_')[0];                 // « Book7 »
            if (!int.TryParse(nom.Replace("Book", ""), out int n)) continue;
            // Les livres sont un peu tournés dans le fichier : on les redresse, et on mesure les limites redressées
            var corr = Redresser(mf.sharedMesh);
            var bb = new Bounds(corr * mf.sharedMesh.vertices[0], Vector3.zero);
            foreach (var v in mf.sharedMesh.vertices) bb.Encapsulate(corr * v);
            l.Add(new ModeleLivre { n = n, mesh = mf.sharedMesh, mat = Eclaircir(ModelesSketchfab.MatPBR("Livres12", "Livres12_" + nom, false), 1.3f), corr = corr, b = bb });
        }
        l.Sort((x, y) => x.n.CompareTo(y.n));
        return l;
    }

    /// <summary>
    /// Rotation qui remet le livre parfaitement à plat et aligné sur les axes : axes principaux des sommets
    /// (le plus petit = épaisseur -> Y), en restant au plus près de l'orientation d'origine (pour garder le côté du dos).
    /// Certains livres du fichier sont légèrement penchés : sans ça, ils paraissent tordus une fois debout.
    /// </summary>
    static Quaternion Redresser(Mesh m)
    {
        var v = m.vertices;
        Vector3 c = Vector3.zero; foreach (var p in v) c += p; c /= v.Length;
        var a = new double[3, 3];
        foreach (var p0 in v)
        {
            var p = p0 - c;
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) a[i, j] += p[i] * p[j];
        }
        // Jacobi 3x3
        var vec = new double[3, 3] { { 1, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } };
        for (int it = 0; it < 50; it++)
        {
            int pI = 0, qI = 1; double max = System.Math.Abs(a[0, 1]);
            if (System.Math.Abs(a[0, 2]) > max) { pI = 0; qI = 2; max = System.Math.Abs(a[0, 2]); }
            if (System.Math.Abs(a[1, 2]) > max) { pI = 1; qI = 2; max = System.Math.Abs(a[1, 2]); }
            if (max < 1e-12) break;
            double th = 0.5 * System.Math.Atan2(2 * a[pI, qI], a[qI, qI] - a[pI, pI]);
            double co = System.Math.Cos(th), si = System.Math.Sin(th);
            for (int k = 0; k < 3; k++)
            {
                double akp = a[k, pI], akq = a[k, qI];
                a[k, pI] = co * akp - si * akq; a[k, qI] = si * akp + co * akq;
            }
            for (int k = 0; k < 3; k++)
            {
                double apk = a[pI, k], aqk = a[qI, k];
                a[pI, k] = co * apk - si * aqk; a[qI, k] = si * apk + co * aqk;
            }
            for (int k = 0; k < 3; k++)
            {
                double vkp = vec[k, pI], vkq = vec[k, qI];
                vec[k, pI] = co * vkp - si * vkq; vec[k, qI] = si * vkp + co * vkq;
            }
        }
        var axes = new Vector3[3]; var val = new double[3];
        for (int j = 0; j < 3; j++) { axes[j] = new Vector3((float)vec[0, j], (float)vec[1, j], (float)vec[2, j]).normalized; val[j] = a[j, j]; }
        int iMin = 0; for (int j = 1; j < 3; j++) if (val[j] < val[iMin]) iMin = j;
        Vector3 ey = axes[iMin]; if (Vector3.Dot(ey, Vector3.up) < 0) ey = -ey;
        // parmi les deux autres, celui le plus proche de X devient X
        Vector3 a1 = axes[(iMin + 1) % 3], a2 = axes[(iMin + 2) % 3];
        Vector3 ex = Mathf.Abs(Vector3.Dot(a1, Vector3.right)) >= Mathf.Abs(Vector3.Dot(a2, Vector3.right)) ? a1 : a2;
        if (Vector3.Dot(ex, Vector3.right) < 0) ex = -ex;
        Vector3 ez = Vector3.Cross(ex, ey); // proche de +Z si ex ~ +X et ey ~ +Y
        return Quaternion.Inverse(Quaternion.LookRotation(ez, ey));
    }

    /// <summary>Angle (degrés, autour de Y) dont le livre est tourné dans le fichier : celui qui donne la plus petite emprise au sol.</summary>
    static float Biais(Mesh m)
    {
        var v = m.vertices;
        float meilleur = 0f, aire = float.MaxValue;
        for (float a = -45f; a < 45f; a += 0.5f)
        {
            var q = Quaternion.Euler(0, a, 0);
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            foreach (var p in v) { var r = q * p; x0 = Mathf.Min(x0, r.x); x1 = Mathf.Max(x1, r.x); z0 = Mathf.Min(z0, r.z); z1 = Mathf.Max(z1, r.z); }
            float s = (x1 - x0) * (z1 - z0);
            if (s < aire - 1e-7f) { aire = s; meilleur = a; }
        }
        return meilleur;
    }

    static float Taille(Vector3 v, Vector3 axe) => Mathf.Abs(Vector3.Dot(v, axe));

    static void RemplirAvecVraisLivres(Transform racine, List<Bounds> cases, List<string> titres)
    {
        var modeles = ChargerLivres();
        if (modeles.Count == 0) return;
        // Seulement les livres bien alignés dans le fichier (les autres sont un peu tournés : leurs dimensions seraient fausses)
        var debout = modeles.FindAll(m => Dos.ContainsKey(m.n));
        Vector3 F = racine.forward;                       // façade du meuble (vers la pièce)
        var rnd = new System.Random(1892);
        int t = 0, total = 0;
        for (int c = 0; c < cases.Count; c++)
        {
            var cell = cases[c];
            float z = cell.min.z + 0.008f, zMax = cell.max.z - 0.006f;
            float avant = cell.max.x + 0.06f;
            // Une case sur trois commence par une petite pile couchée
            if (c % 3 == 1)
            {
                float largeurPile = 0;
                float y = cell.min.y + 0.001f;
                for (int k = 0; k < 2 + rnd.Next(2); k++)
                {
                    var m = debout[rnd.Next(debout.Count)];
                    var s = Dos[m.n];
                    var h = Mathf.Abs(s.x) > 0.5f ? Vector3.forward : Vector3.right;
                    var b = m.b;
                    float ech = Mathf.Min(0.15f / Taille(b.size, s), 0.15f / Taille(b.size, h)) * (0.85f + 0.1f * (float)rnd.NextDouble());
                    float ep = b.size.y * ech;
                    var rot = Quaternion.Euler(0, (float)rnd.NextDouble() * 10f - 5f, 0) * Quaternion.FromToRotation(s, F);
                    float larg = Taille(b.size, h) * ech;
                    var centre = new Vector3(avant - Taille(b.size, s) * ech / 2f, y + ep / 2f, z + larg / 2f);
                    Poser(racine, m, centre, rot, ech, null, F, 0, 0);
                    y += ep + 0.0005f;
                    largeurPile = Mathf.Max(largeurPile, larg);
                    total++;
                }
                z += largeurPile + 0.01f;
            }
            // Livres debout, serrés, avec parfois un léger penché
            while (true)
            {
                var m = debout[rnd.Next(debout.Count)];
                var s = Dos[m.n];
                var h = Mathf.Abs(s.x) > 0.5f ? Vector3.forward : Vector3.right;
                var b = m.b;
                float H = 0.12f + 0.03f * (float)rnd.NextDouble();
                float ech = H / Taille(b.size, h);
                ech = Mathf.Min(ech, 0.19f / Taille(b.size, s));
                H = Taille(b.size, h) * ech;
                float ep = b.size.y * ech;
                if (z + ep > zMax) break;
                var rot = Quaternion.LookRotation(F, Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(s, h));
                var centre = new Vector3(avant - Taille(b.size, s) * ech / 2f, cell.min.y + H / 2f + 0.001f, z + ep / 2f);
                string titre = null;
                if (ep > 0.018f && t < titres.Count && rnd.NextDouble() < 0.7) titre = titres[t++];
                Poser(racine, m, centre, rot, ech, titre, F, H, ep);
                z += ep + 0.0012f;
                total++;
            }
        }
        Debug.Log($"[Salle 3] Bibliothèque : {total} vrais livres, {t} titres sur les dos.");
    }

    static void Poser(Transform parent, ModeleLivre m, Vector3 centre, Quaternion rot, float ech, string titre, Vector3 F, float H, float ep)
    {
        var livre = new GameObject(string.IsNullOrEmpty(titre) ? "Livre" : "Livre : " + titre).transform;
        livre.SetParent(parent, true);
        livre.SetPositionAndRotation(centre, rot);
        livre.localScale = Vector3.one * ech / Mathf.Max(parent.lossyScale.x, 0.0001f);
        var go = new GameObject("Modèle");
        go.transform.SetParent(livre, false);
        go.transform.localRotation = m.corr;
        go.transform.localPosition = -m.b.center;
        go.AddComponent<MeshFilter>().sharedMesh = m.mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = m.mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (string.IsNullOrEmpty(titre)) return;

        livre.gameObject.AddComponent<BoxCollider>().size = m.b.size;
        livre.gameObject.AddComponent<XRSimpleInteractable>();
        livre.gameObject.AddComponent<LivreBibliotheque>().titre = titre;

        // Titre doré imprimé sur le dos : une petite étiquette éclairée comme le reste (pas d'émission)
        var mat = MatTitre(titre);
        if (mat == null) return;
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "Titre";
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.transform.SetParent(livre, true);
        float profondeur = 0f;
        foreach (var v in new[] { m.b.extents })
            profondeur = Mathf.Abs(Vector3.Dot(livre.InverseTransformDirection(F).normalized, v));
        q.transform.position = centre + F * (profondeur * livre.lossyScale.x + 0.0012f);
        q.transform.rotation = Quaternion.LookRotation(-F, Vector3.up) * Quaternion.Euler(0, 0, 90f);
        q.transform.localScale = Vector3.one; // remis à l'échelle juste après, en monde
        var monde = new Vector3(H * 0.78f, ep * 0.7f, 1f);
        var ls = livre.lossyScale;
        q.transform.localScale = new Vector3(monde.x / ls.x, monde.y / ls.x, 1f);
        var rq = q.GetComponent<Renderer>();
        rq.sharedMaterial = mat;
        rq.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>Texture du titre (lettres dorées sur fond transparent) faite une fois avec TextMeshPro, puis matériau éclairé.</summary>
    // Les livres étaient trop sombres dans la crypte : on éclaircit leur texture (multiplicateur de couleur)
    static Material Eclaircir(Material m, float f)
    {
        if (m == null) return m;
        m.SetColor("_BaseColor", new Color(f, f, f, 1f));
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MatTitre(string titre)
    {
        if (!AssetDatabase.IsValidFolder(DossierTitres)) AssetDatabase.CreateFolder("Assets/Salle3_Vampire/Modeles/Sketchfab/Bibliotheque", "Titres");
        string nom = "Titre_" + Mathf.Abs(titre.GetHashCode()).ToString("X8");
        string cheminTex = $"{DossierTitres}/{nom}.png", cheminMat = $"{DossierTitres}/{nom}.mat";
        if (!File.Exists(cheminTex)) CuireTitre(titre, cheminTex);
        AssetDatabase.ImportAsset(cheminTex);
        var imp = AssetImporter.GetAtPath(cheminTex) as TextureImporter;
        if (imp != null && (!imp.alphaIsTransparency || !imp.mipMapsPreserveCoverage))
        {
            imp.alphaIsTransparency = true; imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = 0.4f;
            imp.maxTextureSize = 512; imp.SaveAndReimport();
        }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(cheminMat);
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, cheminMat); }
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(cheminTex));
        mat.SetColor("_BaseColor", new Color(1f, 0.83f, 0.48f)); // or plus clair : se lit mieux à la lumière de la torche
        mat.SetFloat("_Metallic", 0.25f);
        mat.SetFloat("_Smoothness", 0.45f);
        mat.SetFloat("_AlphaClip", 1f); mat.SetFloat("_Cutoff", 0.4f); mat.EnableKeyword("_ALPHATEST_ON");
        mat.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void CuireTitre(string titre, string chemin)
    {
        const int L = 512, Hh = 64;
        var racine = new GameObject("Cuisson titre");
        racine.transform.position = new Vector3(0, -500, 0);
        var t = new GameObject("Texte").AddComponent<TextMeshPro>();
        t.transform.SetParent(racine.transform, false);
        var police = Resources.Load<TMP_FontAsset>("Polices/IMFellEnglish SDF");
        if (police != null) t.font = police;
        t.text = titre; t.color = Color.white; t.alignment = TextAlignmentOptions.Center;
        t.enableAutoSizing = true; t.fontSizeMin = 1f; t.fontSizeMax = 6f;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = new Vector2(7.6f, 0.95f);
        t.ForceMeshUpdate();
        var cam = new GameObject("Cam").AddComponent<Camera>();
        cam.transform.SetParent(racine.transform, false);
        cam.transform.localPosition = new Vector3(0, 0, -5f);
        cam.orthographic = true; cam.orthographicSize = 0.5f; cam.aspect = (float)L / Hh;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0);
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 20f;
        var rt = new RenderTexture(L, Hh, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(L, Hh, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, L, Hh), 0, 0); tex.Apply();
        // Lettres blanches -> alpha (la couleur dorée vient du matériau)
        var px = tex.GetPixels();
        for (int i = 0; i < px.Length; i++) { float a = Mathf.Max(px[i].r, px[i].a * px[i].g); px[i] = new Color(1, 1, 1, Mathf.Clamp01(a * 1.3f)); }
        tex.SetPixels(px); tex.Apply();
        File.WriteAllBytes(chemin, tex.EncodeToPNG());
        RenderTexture.active = null; cam.targetTexture = null;
        Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(racine);
    }

    static List<string> LireTitres()
    {
        var l = new List<string>();
        if (!File.Exists(FichierTitres)) return l;
        foreach (var ligne in File.ReadAllLines(FichierTitres))
            if (!ligne.StartsWith("#")) l.Add(ligne.Trim());
        return l;
    }

    static Material MatCuir(int i)
    {
        string chemin = $"{Dossier}/Cuir_{i}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, chemin); }
        m.SetColor("_BaseColor", Cuirs[i]);
        m.SetFloat("_Smoothness", 0.32f);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }
}
