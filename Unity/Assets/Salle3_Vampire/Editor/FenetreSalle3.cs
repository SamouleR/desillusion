using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Salle 3 : fenêtre crédible dans l'ouverture du mur nord (x -0,35..0,35, y 1,3..2,3, mur de 20 cm).
/// - vitrail au plomb en losanges, transparent ; cadre et barreaux en fer
/// - dehors, à quelques mètres : ciel de nuit, lune, cimetière en silhouettes (effet de profondeur)
/// - la lune passe par la fenêtre et éclaire le cercueil : spot + rayon visible + poussière
/// Tout est généré ici (textures comprises), sans modèle externe.
/// </summary>
public static class FenetreSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Fenetre";
    static readonly Vector3 Centre = new Vector3(0, 1.8f, 1.7f);
    const float L = 0.7f, H = 1f;
    static readonly Vector3 CibleLune = new Vector3(-0.15f, 0.75f, 0.95f); // le corps dans le cercueil

    public static void Creer(Transform parent)
    {
        if (!AssetDatabase.IsValidFolder(Dossier)) AssetDatabase.CreateFolder("Assets/Salle3_Vampire/Modeles", "Fenetre");
        var g = new GameObject("Fenêtre (ouverture réelle)").transform;
        g.SetParent(parent, false);

        // Vitrail (au milieu de l'épaisseur du mur)
        var vitre = GameObject.CreatePrimitive(PrimitiveType.Quad);
        vitre.name = "Vitrail au plomb";
        Object.DestroyImmediate(vitre.GetComponent<Collider>());
        vitre.transform.SetParent(g, false);
        vitre.transform.position = Centre + new Vector3(0, 0, 0.02f);
        vitre.transform.localScale = new Vector3(L, H, 1);
        vitre.GetComponent<Renderer>().sharedMaterial = MatVitrail();
        vitre.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Cadre et barreaux en fer forgé
        var fer = MatFer();
        Barre(g, "Cadre haut", new Vector3(0, H / 2 - 0.02f, 0.02f), new Vector3(L, 0.04f, 0.05f), fer);
        Barre(g, "Cadre bas", new Vector3(0, -H / 2 + 0.02f, 0.02f), new Vector3(L, 0.04f, 0.05f), fer);
        Barre(g, "Cadre gauche", new Vector3(-L / 2 + 0.02f, 0, 0.02f), new Vector3(0.04f, H, 0.05f), fer);
        Barre(g, "Cadre droit", new Vector3(L / 2 - 0.02f, 0, 0.02f), new Vector3(0.04f, H, 0.05f), fer);
        Barre(g, "Meneau", new Vector3(0, 0, 0.02f), new Vector3(0.03f, H, 0.04f), fer);
        Barre(g, "Traverse", new Vector3(0, 0.12f, 0.02f), new Vector3(L, 0.03f, 0.04f), fer);

        // Rebord en pierre côté pièce
        var pierre = AssetDatabase.LoadAssetAtPath<Material>("Assets/Salle3_Vampire/Materiaux/Habillage/Pierre murs.mat");
        var rebord = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rebord.name = "Rebord de fenêtre";
        rebord.transform.SetParent(g, false);
        rebord.transform.position = new Vector3(0, 1.28f, 1.57f);
        rebord.transform.localScale = new Vector3(0.82f, 0.05f, 0.1f);
        if (pierre != null) rebord.GetComponent<Renderer>().sharedMaterial = pierre;

        // Dehors : la nuit, à 3 m derrière le mur
        var nuit = GameObject.CreatePrimitive(PrimitiveType.Quad);
        nuit.name = "Dehors : ciel et cimetière";
        Object.DestroyImmediate(nuit.GetComponent<Collider>());
        nuit.transform.SetParent(g, false);
        nuit.transform.position = new Vector3(0, 2.4f, 4.8f);
        nuit.transform.localScale = new Vector3(7f, 3.5f, 1f);
        nuit.GetComponent<Renderer>().sharedMaterial = MatNuit();
        nuit.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        LumiereDeLune(g);
        // Rayon(g); // retiré : le faisceau visible faisait une plaque grise peu crédible (la lune éclaire quand même le cercueil)
        Poussiere(g);
    }

    static void Barre(Transform g, string nom, Vector3 local, Vector3 taille, Material m)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = nom;
        Object.DestroyImmediate(b.GetComponent<Collider>());
        b.transform.SetParent(g, false);
        b.transform.position = Centre + local;
        b.transform.localScale = taille;
        b.GetComponent<Renderer>().sharedMaterial = m;
    }

    // ---------- lumière de lune ----------

    static void LumiereDeLune(Transform g)
    {
        // on réutilise le spot créé par l'habillage s'il existe, sinon on en crée un
        var ancien = GameObject.Find("Lune par la fenêtre");
        if (ancien != null) Object.DestroyImmediate(ancien);
        var go = new GameObject("Lune par la fenêtre");
        go.transform.SetParent(g, false);
        var depart = Centre + new Vector3(0, 0.55f, 0.9f); // dehors, en hauteur
        go.transform.position = depart;
        go.transform.rotation = Quaternion.LookRotation(CibleLune - depart);
        var l = go.AddComponent<Light>();
        l.type = LightType.Spot; l.spotAngle = 32f; l.innerSpotAngle = 18f;
        l.range = 4.5f; l.intensity = 2.6f;
        l.color = new Color(0.62f, 0.74f, 1f);
        l.shadows = LightShadows.None;
    }

    /// <summary>Rayon de lune visible : tronc de pyramide additif, de la fenêtre au cercueil, qui s'estompe.</summary>
    static void Rayon(Transform g)
    {
        var go = new GameObject("Rayon de lune (visible)");
        go.transform.SetParent(g, false);
        var dir = (CibleLune - (Centre + new Vector3(0, 0.55f, 0.9f))).normalized;
        float longueur = Vector3.Distance(Centre, CibleLune) * 1.05f;
        Vector3 a0 = Centre + new Vector3(-L / 2 + 0.05f, -H / 2 + 0.05f, -0.1f), a1 = Centre + new Vector3(L / 2 - 0.05f, -H / 2 + 0.05f, -0.1f);
        Vector3 a2 = Centre + new Vector3(L / 2 - 0.05f, H / 2 - 0.05f, -0.1f), a3 = Centre + new Vector3(-L / 2 + 0.05f, H / 2 - 0.05f, -0.1f);
        Vector3 d = dir * longueur;
        float e = 1.35f; // le rayon s'élargit un peu
        Vector3 c = Centre + d;
        Vector3 Ouvre(Vector3 p) => c + (p + d - c) * e;
        var v = new[] { a0, a1, a2, a3, Ouvre(a0), Ouvre(a1), Ouvre(a2), Ouvre(a3) };
        var col = new Color[8];
        for (int i = 0; i < 4; i++) { col[i] = new Color(0.55f, 0.68f, 1f, 0.035f); col[i + 4] = new Color(0.55f, 0.68f, 1f, 0f); }
        var t = new[] { 0, 1, 5, 0, 5, 4, 1, 2, 6, 1, 6, 5, 2, 3, 7, 2, 7, 6, 3, 0, 4, 3, 4, 7 };
        var m = new Mesh { name = "Rayon de lune", vertices = v, colors = col, triangles = t };
        m.RecalculateBounds();
        string chemin = $"{Dossier}/Rayon de lune.asset";
        var ancien = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
        if (ancien != null) AssetDatabase.DeleteAsset(chemin);
        AssetDatabase.CreateAsset(m, chemin);
        go.AddComponent<MeshFilter>().sharedMesh = m;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = MatAdditif("Rayon", null);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static void Poussiere(Transform g)
    {
        var go = new GameObject("Poussière dans le rayon");
        go.transform.SetParent(g, false);
        var milieu = Vector3.Lerp(Centre, CibleLune, 0.45f);
        go.transform.position = milieu;
        go.transform.rotation = Quaternion.LookRotation(CibleLune - Centre);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
        main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(0.004f, 0.01f);
        main.startColor = new Color(0.8f, 0.86f, 1f, 0.7f);
        main.maxParticles = 120; main.prewarm = true;
        var em = ps.emission; em.rateOverTime = 14f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box;
        sh.scale = new Vector3(0.6f, 0.8f, Vector3.Distance(Centre, CibleLune) * 0.8f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.015f; noise.frequency = 0.3f;
        var fade = ps.colorOverLifetime; fade.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                   new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
        fade.color = gr;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = MatAdditif("Poussiere", HabillageCrypte.TextureDouce());
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // ---------- matériaux ----------

    static Material Mat(string nom, string shader)
    {
        string chemin = $"{Dossier}/{nom}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, chemin); }
        return m;
    }

    static Material MatAdditif(string nom, Texture2D tex)
    {
        var m = Mat(nom, "Universal Render Pipeline/Particles/Unlit");
        if (tex != null) m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MatFer()
    {
        var m = Mat("Fer forgé", "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", new Color(0.09f, 0.085f, 0.08f));
        m.SetFloat("_Metallic", 0.7f); m.SetFloat("_Smoothness", 0.35f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MatVitrail()
    {
        var m = Mat("Vitrail", "Universal Render Pipeline/Lit");
        m.SetTexture("_BaseMap", Texture("Vitrail", 384, 512, Vitrail));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        m.SetFloat("_Smoothness", 0.9f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MatNuit()
    {
        var m = Mat("Nuit dehors", "Universal Render Pipeline/Unlit");
        m.SetTexture("_BaseMap", Texture("Nuit dehors", 1024, 512, Nuit));
        m.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------- textures générées ----------

    static Texture2D Texture(string nom, int w, int h, System.Func<float, float, Color> f)
    {
        string chemin = $"{Dossier}/{nom}.png";
        if (!File.Exists(chemin))
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(x / (float)(w - 1), y / (float)(h - 1));
            t.SetPixels(px); t.Apply();
            File.WriteAllBytes(chemin, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(chemin);
            var imp = (TextureImporter)AssetImporter.GetAtPath(chemin);
            imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
    }

    /// <summary>Losanges de verre légèrement bleutés et irréguliers, sertis de plomb sombre.</summary>
    static Color Vitrail(float u, float v)
    {
        float a = u * 5f + v * 7f, b = u * 5f - v * 7f; // losanges
        float da = Mathf.Abs(a - Mathf.Round(a)), db = Mathf.Abs(b - Mathf.Round(b));
        float plomb = Mathf.Min(da, db);
        if (plomb < 0.045f) return new Color(0.07f, 0.07f, 0.075f, 1f);
        float n = Mathf.PerlinNoise(Mathf.Floor(a) * 3.1f, Mathf.Floor(b) * 2.7f);
        var verre = Color.Lerp(new Color(0.55f, 0.66f, 0.72f), new Color(0.62f, 0.7f, 0.6f), n);
        verre.a = 0.12f + 0.12f * Mathf.PerlinNoise(u * 30f, v * 40f); // ondulations du verre ancien
        return verre;
    }

    /// <summary>Ciel d'hiver, étoiles, lune voilée, collines et cimetière en silhouettes.</summary>
    static Color Nuit(float u, float v)
    {
        var haut = new Color(0.01f, 0.015f, 0.04f); var bas = new Color(0.06f, 0.08f, 0.16f);
        var c = Color.Lerp(bas, haut, Mathf.Pow(v, 0.7f));
        // étoiles
        float h = Mathf.Abs(Mathf.Sin(Mathf.Floor(u * 900f) * 12.9898f + Mathf.Floor(v * 450f) * 78.233f) * 43758.5453f) % 1f;
        if (h > 0.9965f && v > 0.35f) c += new Color(0.6f, 0.65f, 0.8f) * (h - 0.9965f) * 250f;
        // lune et halo (en haut à gauche, pour que le rayon descende vers le cercueil)
        var lune = new Vector2(0.38f, 0.78f);
        float d = Vector2.Distance(new Vector2(u * 2f, v), new Vector2(lune.x * 2f, lune.y));
        if (d < 0.035f) c = new Color(0.85f, 0.88f, 0.95f) * (0.9f + 0.1f * Mathf.PerlinNoise(u * 80f, v * 40f));
        else c += new Color(0.25f, 0.3f, 0.45f) * Mathf.Exp(-d * 7f) * 0.6f;
        // nuages fins
        c = Color.Lerp(c, new Color(0.1f, 0.12f, 0.2f), Mathf.Clamp01(Mathf.PerlinNoise(u * 4f, v * 9f) - 0.55f) * 0.8f);
        // collines
        float colline = 0.28f + 0.05f * Mathf.Sin(u * 7f) + 0.03f * Mathf.PerlinNoise(u * 12f, 0.5f);
        if (v < colline) c = new Color(0.012f, 0.014f, 0.022f);
        // tombes et croix en silhouettes
        for (int i = 0; i < 9; i++)
        {
            float x = 0.12f + i * 0.095f + 0.02f * Mathf.Sin(i * 3.7f);
            float base0 = 0.28f + 0.05f * Mathf.Sin(x * 7f) - 0.01f;
            float hh = 0.05f + 0.025f * ((i * 7) % 3);
            bool croix = i % 3 == 1;
            if (croix)
            {
                if (Mathf.Abs(u - x) < 0.004f && v > base0 && v < base0 + hh * 1.4f) c = new Color(0.01f, 0.012f, 0.02f);
                if (Mathf.Abs(v - (base0 + hh)) < 0.008f && Mathf.Abs(u - x) < 0.014f) c = new Color(0.01f, 0.012f, 0.02f);
            }
            else if (Mathf.Abs(u - x) < 0.012f && v > base0 && v < base0 + hh - Mathf.Pow(Mathf.Abs(u - x) / 0.012f, 2) * 0.012f) c = new Color(0.01f, 0.012f, 0.02f);
        }
        // arbre mort à droite
        float tronc = 0.82f;
        if (Mathf.Abs(u - tronc) < 0.006f && v < 0.62f && v > 0.25f) c = new Color(0.008f, 0.01f, 0.016f);
        for (int k = 0; k < 4; k++)
        {
            float y0 = 0.45f + k * 0.04f, dirb = k % 2 == 0 ? 1 : -1;
            float t = (u - tronc) * dirb;
            if (t > 0 && t < 0.07f && Mathf.Abs(v - (y0 + t * 1.2f)) < 0.003f) c = new Color(0.008f, 0.01f, 0.016f);
        }
        c.a = 1f;
        return c;
    }
}
