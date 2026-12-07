using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Salle 3 : remplace les cubes orange par les modèles Sketchfab (CC BY, voir Modeles/Sketchfab/CREDITS.txt).
/// Les colliders, les scripts et les points de prise restent sur les objets d'origine :
/// on cache juste le cube et on pose le modèle dessus, mis à la bonne taille.
/// Appelé à la fin de la génération de la greybox, ou via le menu.
/// </summary>
public static class ModelesSketchfab
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Sketchfab";

    [MenuItem("Désillusion/Salle 3 : poser les modèles Sketchfab")]
    static void Menu()
    {
        var root = GameObject.Find("Greybox crypte");
        if (root == null) { Debug.LogWarning("[Salle 3] Pas de greybox dans la scène."); return; }
        Appliquer(root.transform);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
    }

    public static void Appliquer(Transform root)
    {
        ReglerImports();

        // Registre : à plat sur le cube incliné du pupitre
        var livre = Trouver(root, "Registre");
        if (livre != null)
            Poser(livre, "Registre", new[] { MatPBR("Registre", "Registre", false) },
                  taille: new Vector3(0.32f, 0.1f, 0.42f), rotation: RotLivre, ancrage: Ancrage.Bas, decalage: new Vector3(0, -0.015f, 0));

        // Thermomètre : contre le mur ouest, face vers la pièce (+X)
        var thermo = Trouver(root, "Thermomètre");
        if (thermo != null)
            Poser(thermo, "Thermometre", new[] { MatPBR("Thermometre", "Thermometre", true) },
                  taille: new Vector3(0.06f, 0.3f, 0.12f), rotation: RotThermo, ancrage: Ancrage.Centre, decalage: Vector3.zero);

        // Lanterne : sous l'anse (le pivot), pour qu'elle se balance avec
        var pivot = Trouver(root, "Pivot (anse)");
        if (pivot != null)
        {
            Poser(pivot, "Lanterne", new[] { MatPBR("Lanterne", "Lanterne", true) },
                  taille: new Vector3(0.2f, 0.32f, 0.2f), rotation: RotLanterne, ancrage: Ancrage.Haut, decalage: Vector3.zero);
            foreach (var n in new[] { "Corps", "Anse" }) CacherRendu(Trouver(pivot, n));
        }

        // Loupe : le verre du modèle sur le point « Verre » (utilisé par la caméra de la loupe)
        var loupe = Trouver(root, "Loupe (attrapable)");
        if (loupe != null)
        {
            var mats = new[] { MatPBR("Loupe", "Magnifying", false), MatPBR("Loupe", "MagnifyingGlass", false) };
            var b = Poser(loupe, "Loupe", mats, taille: new Vector3(0.1f, 0.24f, 0.03f), rotation: RotLoupe, ancrage: Ancrage.Centre, decalage: DecalageLoupe);
            foreach (var n in new[] { "Manche", "Verre" }) CacherRendu(Trouver(loupe, n));
            // Le verre est au bout +Y : son centre est à un rayon du bout
            float rayon = b.size.x / 2f;
            var verre = Trouver(loupe, "Verre");
            if (verre != null)
            {
                verre.localPosition = new Vector3(b.center.x, b.max.y - rayon, b.center.z);
                if (b.size.x > 0f && b.size.z > 0f)
                    verre.localScale = new Vector3(b.size.x, b.size.z * 0.5f, b.size.x);
            }
            var comp = loupe.GetComponent<Loupe>();
            if (comp != null)
            {
                comp.rayonVerre = rayon * 0.85f; // le cadre en laiton prend le bord
                var modele = loupe.Find("Modèle Loupe");
                comp.cacherQuandActif = modele == null ? null : System.Array.FindAll(modele.GetComponentsInChildren<Renderer>(), r => r.name.Contains("Glass"));
            }
            Debug.Log($"[Salle 3] Verre de la loupe : rayon {rayon:0.000} m");
        }
        Debug.Log("[Salle 3] Modèles Sketchfab posés.");
    }

    // Réglages d'orientation (ajustés à l'œil dans la scène)
    static readonly Vector3 RotLivre = new Vector3(-90, 0, 0);
    static readonly Vector3 RotThermo = new Vector3(-90, -90, 0);
    static readonly Vector3 RotLanterne = new Vector3(-90, 0, 0);
    static readonly Vector3 RotLoupe = new Vector3(90, 0, 0);
    static readonly Vector3 DecalageLoupe = new Vector3(0, 0.03f, 0);

    public enum Ancrage { Centre, Bas, Haut }

    public static Bounds Poser(Transform cible, string nom, Material[] mats, Vector3 taille, Vector3 rotation, Ancrage ancrage, Vector3 decalage)
    {
        var ancien = cible.Find("Modèle " + nom);
        if (ancien != null) Object.DestroyImmediate(ancien.gameObject);

        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dossier}/{nom}/{nom}.fbx");
        if (fbx == null) { Debug.LogWarning($"[Salle 3] Modèle introuvable : {nom}"); return new Bounds(); }

        // Support qui annule l'échelle non uniforme du cube : dedans, 1 unité = 1 mètre
        var support = new GameObject("Modèle " + nom).transform;
        support.SetParent(cible, false);
        var s = cible.localScale;
        support.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);

        var m = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        m.transform.SetParent(support, false);
        m.transform.localRotation = Quaternion.Euler(rotation);
        m.transform.localPosition = Vector3.zero;
        m.transform.localScale = Vector3.one;

        var b = Limites(support, m);
        float k = float.MaxValue;
        for (int i = 0; i < 3; i++) if (taille[i] > 0 && b.size[i] > 0) k = Mathf.Min(k, taille[i] / b.size[i]);
        m.transform.localScale = Vector3.one * k;
        b = Limites(support, m);

        var point = b.center;
        if (ancrage == Ancrage.Bas) point.y = b.min.y;
        if (ancrage == Ancrage.Haut) point.y = b.max.y;
        m.transform.localPosition = -point + decalage;

        foreach (var r in m.GetComponentsInChildren<Renderer>())
        {
            var sm = r.sharedMaterials;
            Debug.Log($"[Salle 3] {nom} / {r.name} : matériaux {string.Join(", ", sm.Select(x => x ? x.name : "vide"))}");
            for (int i = 0; i < sm.Length; i++)
            {
                var nomMat = sm[i] != null ? sm[i].name : "";
                // Le matériau dont le nom ressemble le plus (ex. « MagnifyingGlass »), sinon le premier
                sm[i] = mats.OrderByDescending(x => Score(nomMat, x.name)).First();
            }
            r.sharedMaterials = sm;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        foreach (var c in m.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        Debug.Log($"[Salle 3] {nom} : taille d'origine {b.size / k}, échelle {k:0.0000}");

        CacherRendu(cible);
        return Limites(support, m);
    }

    static int Score(string nomFbx, string nomMat)
    {
        string a = nomFbx.ToLowerInvariant(), c = nomMat.ToLowerInvariant();
        if (a == c) return 100;
        if (a.Contains("glass") == c.Contains("glass")) return 10;
        return 0;
    }

    static Bounds Limites(Transform espace, GameObject m)
    {
        bool init = false;
        var b = new Bounds();
        foreach (var mf in m.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            var mb = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var coin = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var p = espace.InverseTransformPoint(mf.transform.TransformPoint(coin));
                if (!init) { b = new Bounds(p, Vector3.zero); init = true; } else b.Encapsulate(p);
            }
        }
        return b;
    }

    static Transform Trouver(Transform parent, string nom)
    {
        foreach (var t in parent.GetComponentsInChildren<Transform>(true))
            if (t.name == nom) return t;
        return null;
    }

    static void CacherRendu(Transform t)
    {
        if (t == null) return;
        var r = t.GetComponent<Renderer>();
        if (r != null) r.enabled = false;
    }

    public static Material MatPBR(string obj, string prefixe, bool decoupe)
    {
        string d = $"{Dossier}/{obj}";
        string chemin = $"{d}/{prefixe}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, chemin);
        }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{d}/{prefixe}_Couleur.png"));
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{d}/{prefixe}_Normale.png"));
        m.EnableKeyword("_NORMALMAP");
        m.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{d}/{prefixe}_MetalLisse.png"));
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetFloat("_Metallic", 1f);
        m.SetFloat("_Smoothness", 1f);
        m.SetTexture("_OcclusionMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{d}/{prefixe}_Occlusion.png"));
        m.EnableKeyword("_OCCLUSIONMAP");
        m.SetFloat("_AlphaClip", decoupe ? 1f : 0f);
        m.SetFloat("_Cutoff", 0.5f);
        if (decoupe) m.EnableKeyword("_ALPHATEST_ON"); else m.DisableKeyword("_ALPHATEST_ON");
        m.SetFloat("_Cull", decoupe ? 0f : 2f);
        EditorUtility.SetDirty(m);
        return m;
    }

    public static void ReglerImports()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Dossier }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp == null) continue;
            bool normale = p.EndsWith("_Normale.png");
            bool lineaire = p.EndsWith("_MetalLisse.png") || p.EndsWith("_Occlusion.png");
            var type = normale ? TextureImporterType.NormalMap : TextureImporterType.Default;
            bool srgb = !(normale || lineaire);
            if (imp.textureType == type && imp.sRGBTexture == srgb && imp.maxTextureSize == 1024) continue;
            imp.textureType = type;
            imp.sRGBTexture = srgb;
            imp.maxTextureSize = 1024;
            imp.SaveAndReimport();
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Dossier }))
        {
            var imp = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as ModelImporter;
            if (imp == null || imp.materialImportMode == ModelImporterMaterialImportMode.None && !imp.importAnimation) continue;
            imp.importAnimation = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.SaveAndReimport();
        }
    }
}
