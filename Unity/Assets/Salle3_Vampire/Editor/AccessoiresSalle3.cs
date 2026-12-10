using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Salle 3 : mouchoir et lame de verre faits maison (pas de bon modèle sur Sketchfab).
/// Mouchoir : tissu froissé généré par code, lin Poly Haven + taches de sang séché.
/// Lame : vraie taille d'une lame de microscope (26 x 76 x 1 mm), en verre transparent.
/// Les colliders restent assez gros pour attraper facilement.
/// </summary>
public static class AccessoiresSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Accessoires";
    const string Lin = "Assets/Salle3_Vampire/Textures/PolyHaven/rough_linen_diff_1k.jpg";
    const string LinNormale = "Assets/Salle3_Vampire/Textures/PolyHaven/rough_linen_nor_gl_1k.jpg";

    public static void Mouchoir(GameObject go)
    {
        CreerDossier();
        const float cote = 0.16f;
        go.transform.localScale = Vector3.one;
        go.GetComponent<MeshFilter>().sharedMesh = MeshTissu(cote);
        var box = go.GetComponent<BoxCollider>();
        if (box != null) { box.size = new Vector3(cote, 0.025f, cote); box.center = new Vector3(0, 0.005f, 0); }

        var m = Materiau("Mouchoir");
        m.SetTexture("_BaseMap", TextureMouchoir());
        m.SetColor("_BaseColor", Color.white);
        var nor = AssetDatabase.LoadAssetAtPath<Texture2D>(LinNormale);
        if (nor != null) { m.SetTexture("_BumpMap", nor); m.SetTextureScale("_BumpMap", new Vector2(0.25f, 0.25f)); m.EnableKeyword("_NORMALMAP"); }
        m.SetFloat("_Smoothness", 0.1f);
        m.SetFloat("_Cull", 0f);
        m.DisableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", Color.black);
        Tissu.Appliquer(m, 6f, 1f); // trame de coton visible quand on le prend en main
        EditorUtility.SetDirty(m);
        go.GetComponent<Renderer>().sharedMaterial = m;
    }

    public static void Lame(GameObject go, LameMicroscope lame)
    {
        CreerDossier();
        go.transform.localScale = new Vector3(0.026f, 0.002f, 0.076f);
        var box = go.GetComponent<BoxCollider>();
        if (box != null) box.size = new Vector3(1.3f, 6f, 1.15f); // ~3,4 x 1,2 x 8,7 cm : facile à attraper

        var m = Materiau("Verre lame");
        m.SetFloat("_Surface", 1f); // transparent
        m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.SetColor("_BaseColor", new Color(0.8f, 0.92f, 0.95f, 0.35f));
        m.SetFloat("_Smoothness", 0.95f);
        EditorUtility.SetDirty(m);
        go.GetComponent<Renderer>().sharedMaterial = m;
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // Frottis rose, un peu transparent, une fois la lame préparée
        if (lame != null) lame.couleurPreparee = new Color(0.85f, 0.35f, 0.45f, 0.7f);
    }

    static Mesh MeshTissu(float cote)
    {
        string chemin = $"{Dossier}/Mouchoir_tissu.asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
        if (mesh == null) { mesh = new Mesh { name = "Mouchoir tissu" }; AssetDatabase.CreateAsset(mesh, chemin); }
        mesh.Clear();
        const int n = 20;
        var v = new Vector3[(n + 1) * (n + 1)];
        var uv = new Vector2[v.Length];
        for (int z = 0; z <= n; z++)
            for (int x = 0; x <= n; x++)
            {
                float u = x / (float)n, w = z / (float)n;
                // Plis : une grosse vague en diagonale + du bruit, bords qui retombent
                float pli = 0.006f * Mathf.Sin((u * 0.8f + w * 1.3f) * Mathf.PI * 2f);
                float bruit = 0.004f * (Mathf.PerlinNoise(u * 4f + 3f, w * 4f + 7f) - 0.5f);
                float bord = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(w, 1 - w));
                float chute = bord < 0.12f ? -0.006f * (1f - bord / 0.12f) : 0f;
                v[z * (n + 1) + x] = new Vector3((u - 0.5f) * cote, 0.007f + pli + bruit + chute, (w - 0.5f) * cote);
                uv[z * (n + 1) + x] = new Vector2(u, w);
            }
        var t = new int[n * n * 6];
        int k = 0;
        for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                int a = z * (n + 1) + x, b = a + 1, c = a + n + 1, d = c + 1;
                t[k++] = a; t[k++] = c; t[k++] = b;
                t[k++] = b; t[k++] = c; t[k++] = d;
            }
        mesh.vertices = v; mesh.uv = uv; mesh.triangles = t;
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static Texture2D TextureMouchoir()
    {
        string chemin = $"{Dossier}/Mouchoir_Couleur.png";
        if (!File.Exists(chemin))
        {
            var lin = new Texture2D(2, 2);
            lin.LoadImage(File.ReadAllBytes(Lin));
            const int taille = 512;
            var tex = new Texture2D(taille, taille, TextureFormat.RGB24, false);
            var etat = Random.state;
            Random.InitState(1892);
            // Quelques taches (centre, rayon) de sang séché
            var taches = new Vector3[7];
            for (int i = 0; i < taches.Length; i++)
                taches[i] = new Vector3(Random.Range(0.3f, 0.7f), Random.Range(0.3f, 0.7f), Random.Range(0.03f, i == 0 ? 0.13f : 0.07f));
            Random.state = etat;
            var sang = new Color(0.35f, 0.08f, 0.06f);
            for (int y = 0; y < taille; y++)
                for (int x = 0; x < taille; x++)
                {
                    float u = x / (float)taille, w = y / (float)taille;
                    // Le lin est agrandi (un mouchoir = un quart de la texture)
                    var c = lin.GetPixelBilinear(u * 0.25f, w * 0.25f);
                    c = Color.Lerp(c, new Color(0.86f, 0.82f, 0.74f), 0.35f); // lin un peu jauni
                    float tache = 0f;
                    foreach (var s in taches)
                    {
                        float bord = s.z * (0.75f + 0.5f * Mathf.PerlinNoise(u * 18f + s.x * 50f, w * 18f + s.y * 50f));
                        float dist = Vector2.Distance(new Vector2(u, w), new Vector2(s.x, s.y));
                        tache = Mathf.Max(tache, Mathf.Clamp01((bord - dist) / (bord * 0.35f)));
                    }
                    tache *= 0.55f + 0.45f * Mathf.PerlinNoise(u * 40f, w * 40f);
                    tex.SetPixel(x, y, Color.Lerp(c, sang * (0.8f + 0.4f * c.grayscale), tache * 0.85f));
                }
            tex.Apply();
            File.WriteAllBytes(chemin, tex.EncodeToPNG());
            Object.DestroyImmediate(tex); Object.DestroyImmediate(lin);
            AssetDatabase.ImportAsset(chemin);
            var imp = (TextureImporter)AssetImporter.GetAtPath(chemin);
            imp.maxTextureSize = 512; imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
    }

    static Material Materiau(string nom)
    {
        string chemin = $"{Dossier}/{nom}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, chemin); }
        return m;
    }

    static void CreerDossier()
    {
        if (!AssetDatabase.IsValidFolder(Dossier)) AssetDatabase.CreateFolder("Assets/Salle3_Vampire/Modeles", "Accessoires");
    }
}
