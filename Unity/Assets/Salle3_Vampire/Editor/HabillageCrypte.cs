using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Salle 3 : habillage rapide de la greybox (textures Poly Haven CC0, brume, neige, lumière de lune).
/// Appelé automatiquement à la fin de « générer la greybox », ou seul via le menu.
/// Les cubes reçoivent des UV « en mètres » (projection en boîte) pour que la texture garde
/// la même taille sur tous les objets, quelle que soit leur forme.
/// </summary>
public static class HabillageCrypte
{
    const string TexDir = "Assets/Salle3_Vampire/Textures/PolyHaven";
    const string MatDir = "Assets/Salle3_Vampire/Materiaux/Habillage";
    const string MeshDir = "Assets/Salle3_Vampire/Modeles/GreyboxMeshes";

    static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

    [MenuItem("Désillusion/Salle 3 : appliquer l'habillage (textures, brume)")]
    static void Menu()
    {
        var root = GameObject.Find("Greybox crypte");
        if (root == null) { Debug.LogError("[Salle 3] Ouvrez la scène Salle3_Vampire et générez la greybox d'abord."); return; }
        Appliquer(root.transform);
        EditorSceneManager.MarkSceneDirty(root.scene);
        EditorSceneManager.SaveScene(root.scene);
    }

    public static void Appliquer(Transform root)
    {
        meshes.Clear();
        Dossier(MatDir); Dossier(MeshDir);
        PreparerTextures();

        var pierre = Mat("Pierre murs", "medieval_blocks_03", 0.5f, 0.12f, new Color(0.75f, 0.75f, 0.8f));
        var sol = Mat("Dalles sol", "seaworn_stone_tiles", 0.5f, 0.2f, new Color(0.7f, 0.72f, 0.78f));
        var boisSombre = Mat("Bois sombre", "dark_wooden_planks", 1f, 0.25f, Color.white);
        var boisBrut = Mat("Bois brut", "rough_wood", 1.2f, 0.15f, Color.white);
        var lin = Mat("Lin", "rough_linen", 2.5f, 0.05f, new Color(0.92f, 0.9f, 0.85f));

        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            if (mf.sharedMesh.name != "Cube" && !mf.sharedMesh.name.StartsWith("Boite ")) continue;
            var mat = r.sharedMaterial;
            if (mat == null) continue;
            string n = r.gameObject.name;
            Material nouveau = null;
            switch (mat.name)
            {
                case "GB_Pierre": nouveau = n.StartsWith("Sol") ? sol : pierre; break;
                case "GB_Bois":
                    nouveau = (n.Contains("Tréteau") || n == "Pied" || n.Contains("Pied du pupitre") || n.Contains("Plateau incliné") || n.Contains("Rebord")) ? boisBrut : boisSombre;
                    break;
                case "GB_Drap":
                    if (n != "Bougie") nouveau = lin;
                    break;
            }
            if (nouveau == null) continue;
            r.sharedMaterial = nouveau;
            mf.sharedMesh = BoiteEnMetres(r.transform.lossyScale);
        }

        // le plan gris de la scène de base fait doublon avec le sol de pierre : on le cache (sa collision reste pour la téléportation)
        var plan = GameObject.Find("Sol - zone de jeu 3 x 3 m");
        if (plan != null && plan.GetComponent<MeshRenderer>() != null) plan.GetComponent<MeshRenderer>().enabled = false;

        // brouillard léger : profondeur et froid, presque gratuit sur le Quest
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.002f, 0.002f, 0.004f);
        RenderSettings.fogDensity = 0.15f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.004f, 0.005f, 0.008f); // obscurité maximale : sans torche on ne voit presque rien
        // Pas de reflets du « ciel » : sinon les métaux lisses (supports de torche, laiton) brillent en fines lignes blanches dans le noir
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = null;
        RenderSettings.reflectionIntensity = 0f;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { l.intensity = 0f; l.shadows = LightShadows.None; l.enabled = false; } // éteinte : sinon le Quest calcule des ombres pour rien

        var ambiance = root.Find("Ambiance");
        if (ambiance != null) Object.DestroyImmediate(ambiance.gameObject);
        ambiance = new GameObject("Ambiance").transform;
        ambiance.SetParent(root, false);

        var doux = TextureDouce();
        Brume(ambiance, doux);
        Neige(ambiance, doux);
        RayonDeLune(ambiance);
        AssetDatabase.SaveAssets();
        Debug.Log("[Salle 3] Habillage appliqué (textures, brume, neige, lune).");
    }

    // ---------- textures et matériaux ----------

    static void PreparerTextures()
    {
        foreach (var path in Directory.GetFiles(TexDir, "*.jpg"))
        {
            var p = path.Replace('\\', '/');
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp == null) continue;
            bool change = false;
            if (p.Contains("_nor_gl") && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; change = true; }
            if (p.Contains("_rough") && imp.sRGBTexture) { imp.sRGBTexture = false; change = true; }
            if (imp.maxTextureSize != 1024) { imp.maxTextureSize = 1024; change = true; }
            if (change) imp.SaveAndReimport();
        }
    }

    static Material Mat(string nom, string tex, float metresParTuile, float lissage, Color teinte)
    {
        string path = $"{MatDir}/{nom}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{tex}_diff_1k.jpg");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{tex}_nor_gl_1k.jpg");
        m.SetTexture("_BaseMap", albedo);
        m.SetColor("_BaseColor", teinte);
        m.SetTexture("_BumpMap", normal);
        m.SetFloat("_BumpScale", 1f);
        m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_Smoothness", lissage);
        m.SetFloat("_Metallic", 0f);
        var tiling = Vector2.one / metresParTuile;
        m.SetTextureScale("_BaseMap", tiling);
        m.SetTextureScale("_BumpMap", tiling);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Cube dont les UV sont en mètres (projection en boîte), mis en cache par taille.
    static Mesh BoiteEnMetres(Vector3 taille)
    {
        taille = new Vector3(Mathf.Abs(taille.x), Mathf.Abs(taille.y), Mathf.Abs(taille.z));
        string cle = $"Boite {taille.x:0.###}x{taille.y:0.###}x{taille.z:0.###}";
        if (meshes.TryGetValue(cle, out var deja)) return deja;
        string path = $"{MeshDir}/{cle}.asset";
        var existant = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existant != null) { meshes[cle] = existant; return existant; }

        var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var src = tmp.GetComponent<MeshFilter>().sharedMesh;
        var mesh = Object.Instantiate(src);
        Object.DestroyImmediate(tmp);
        mesh.name = cle;
        var v = mesh.vertices; var n = mesh.normals; var uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var p = Vector3.Scale(v[i], taille);
            var a = n[i];
            if (Mathf.Abs(a.x) > 0.5f) uv[i] = new Vector2(p.z * Mathf.Sign(a.x), p.y);
            else if (Mathf.Abs(a.y) > 0.5f) uv[i] = new Vector2(p.x, p.z * Mathf.Sign(a.y));
            else uv[i] = new Vector2(-p.x * Mathf.Sign(a.z), p.y);
        }
        mesh.uv = uv;
        mesh.RecalculateTangents();
        AssetDatabase.CreateAsset(mesh, path);
        meshes[cle] = mesh;
        return mesh;
    }

    // ---------- ambiance ----------

    public static Texture2D TextureDouce()
    {
        string path = "Assets/Salle3_Vampire/Textures/Particule_douce.png";
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (t != null) return t;
        const int s = 64;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f - 0.5f, s / 2f - 0.5f)) / (s / 2f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1, 1, 1, a * a));
            }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.alphaIsTransparency = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    public static Material MatParticules(string nom, Texture2D tex)
    {
        string path = $"{MatDir}/{nom}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetTexture("_BaseMap", tex);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Brume(Transform parent, Texture2D tex)
    {
        var go = new GameObject("Brume au sol");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0, 0.15f, 0.2f);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.prewarm = true;
        main.startLifetime = 12f; main.startSpeed = 0.02f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startColor = new Color(0.16f, 0.18f, 0.24f, 0.1f); // la brume n'est pas éclairée : sombre
        main.maxParticles = 60;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 5f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(3f, 0.15f, 3f);
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                  new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = MatParticules("Brume", tex);
    }

    static void Neige(Transform parent, Texture2D tex)
    {
        var go = new GameObject("Neige (porte)");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0, 2.6f, -4.3f); // tombe en haut de l'escalier et descend les marches
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.prewarm = true;
        main.startLifetime = 9f; main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.025f);
        main.startColor = new Color(0.45f, 0.5f, 0.6f, 0.6f);
        main.gravityModifier = 0.05f;
        main.maxParticles = 200;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 30f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(0.9f, 0.1f, 1.0f);
        var vel = ps.velocityOverLifetime; vel.enabled = true;
        vel.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
        vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        vel.z = new ParticleSystem.MinMaxCurve(0.25f, 0.45f); // le courant d'air pousse la neige vers la crypte
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = MatParticules("Neige", tex);
    }

    static void RayonDeLune(Transform parent)
    {
        var go = new GameObject("Lune par la fenêtre");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(0, 2.2f, 1.6f);
        go.transform.rotation = Quaternion.Euler(55f, 180f, 0);
        var l = go.AddComponent<Light>();
        l.type = LightType.Spot; l.spotAngle = 40f; l.range = 5f; l.intensity = 0.6f;
        l.color = new Color(0.55f, 0.68f, 1f); l.shadows = LightShadows.None;
    }

    static void Dossier(string chemin)
    {
        if (AssetDatabase.IsValidFolder(chemin)) return;
        var parent = Path.GetDirectoryName(chemin).Replace('\\', '/');
        Dossier(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(chemin));
    }
}
