using UnityEditor;
using UnityEngine;

/// <summary>
/// Salle 3 : décor de crypte (modèles Sketchfab CC BY, voir Modeles/Sketchfab/CREDITS.txt)
/// et tableaux aux murs (peintures du domaine public, Modeles/Peintures).
/// Rien n'est interactif ici : c'est de l'ambiance, sans lumière en plus (on reste à 4 lumières).
/// </summary>
public static class DecoVampireSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Sketchfab";
    const string DossierPeintures = "Assets/Salle3_Vampire/Modeles/Peintures";

    public static void Appliquer(Transform root)
    {
        ModelesSketchfab.ReglerImports();
        var g = new GameObject("Décor de crypte").transform;
        g.SetParent(root, false);

        // Coffre contre le mur ouest, sous le tableau du médecin, avec les pieux des villageois posés dessus
        var coffre = Poser("Coffre", g, new Vector3(-1.33f, 0f, 0.78f), 90f, 0.7f);
        if (coffre != null)
        {
            float dessus = Haut(coffre);
            // Pieux de chasseur de vampires, laissés par les villageois
            var p1 = Poser("Pieu", g, new Vector3(-1.3f, dessus + 0.02f, 0.98f), 0f, 0.42f);
            if (p1 != null) { p1.rotation = Quaternion.Euler(0, 5f, 90f); PoserSur(p1, dessus, -1.3f, 0.98f); }
            var p2 = Poser("Pieu", g, new Vector3(-1.38f, dessus + 0.02f, 1.02f), 0f, 0.4f);
            if (p2 != null) { p2.rotation = Quaternion.Euler(0, -12f, 90f); PoserSur(p2, dessus, -1.38f, 1.02f); }
            // Mission finale : bougie éteinte, lettre anonyme et boîte d'allumettes sur le coffre
            var lim = Limites(coffre);
            FinaleSalle3.Poser(g, new Vector3(lim.center.x, dessus, lim.center.z), root.GetComponent<RevelationCrypte>());
        }

        // Tresse d'ail accrochée à côté de la porte (protection contre « le vampire »)
        for (int i = 0; i < 6; i++)
        {
            var a = Poser("Ail", g, new Vector3(-0.64f + (i % 2) * 0.035f, 1.97f - i * 0.1f, -1.56f), i * 47f, 0.09f);
            if (a != null) a.rotation = Quaternion.Euler(i % 2 == 0 ? 14f : -12f, i * 47f, 0f); // tige vers le haut, nouée à la corde
        }
        var corde = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        corde.name = "Corde de la tresse d'ail";
        Object.DestroyImmediate(corde.GetComponent<Collider>());
        corde.transform.SetParent(g, false);
        corde.transform.position = new Vector3(-0.625f, 1.8f, -1.575f);
        corde.transform.localScale = new Vector3(0.008f, 0.26f, 0.008f);
        corde.GetComponent<Renderer>().sharedMaterial = Couleur("Corde", new Color(0.42f, 0.33f, 0.2f), 0.1f);

        // Grand chandelier de fer éteint, dans le coin derrière la tête du cercueil
        var candelabre = Poser("Candelabre", g, new Vector3(1.33f, 0f, -1.33f), 135f, 1.25f, hauteur: true); // dans le coin sud-est, près de la porte
        if (candelabre != null) AllumerBougies(candelabre);
        BougiePupitre(g);

        // Pile de vrais livres sur la table du labo (remplace l'ancienne pile)
        Poser("PileLivres", g, new Vector3(1.27f, 0.825f, 0.6f), -8f, 0.24f);

        // Tableaux aux murs : un modèle peint, et trois peintures dans des cadres anciens
        var t1 = Poser("Tableau1", g, Vector3.zero, 0f, 0.62f);
        if (t1 != null) Accrocher(t1, new Vector3(1.585f, 1.82f, -0.15f), Vector3.left);
        Peinture(g, "Abbaye", new Vector3(-1.585f, 1.92f, 0.12f), Vector3.right, 0.5f);
        Peinture(g, "IleDesMorts", new Vector3(0f, 2.39f, -1.585f), Vector3.forward, 0.44f); // au-dessus de la porte d'entrée
        Peinture(g, "Cimetiere", new Vector3(1.08f, 1.62f, -1.585f), Vector3.forward, 0.42f);
        Debug.Log("[Salle 3] Décor de crypte posé (coffre, pieux, ail, chandelier, livres, tableaux).");
    }

    /// <summary>Bougie sur une petite tablette au bout du pupitre, à côté du registre : elle éclaire la lecture.</summary>
    static void BougiePupitre(Transform parent)
    {
        const string Decor = "Assets/Salle3_Vampire/Modeles/Accessoires/Decor/Bougeoir";
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Decor}/Bougeoir.fbx");
        if (fbx == null) return;
        var racine = new GameObject("Bougie sur la bibliothèque").transform;
        racine.SetParent(parent, false);
        // posée sur le haut de la bibliothèque, au bout côté pupitre : elle éclaire les livres et la lecture
        Vector3 pos = new Vector3(-1.45f, 1.9f, -0.62f);
        Transform meuble = null;
        foreach (var t in parent.root.GetComponentsInChildren<Transform>(true))
            if (t.name == "Meuble" && t.parent != null && t.parent.name == "Bibliothèque") { meuble = t; break; }
        if (meuble != null)
        {
            var lim = Limites(meuble);
            pos = new Vector3(lim.center.x - 0.05f, lim.max.y, lim.max.z - 0.22f); // bien posée sur le dessus, côté mur
        }
        else Debug.LogWarning("[Salle 3] Bibliothèque introuvable pour la bougie");
        var b = (GameObject)PrefabUtility.InstantiatePrefab(fbx, racine);
        b.name = "Bougeoir";
        b.transform.position = pos;
        var mat = AssetDatabase.LoadAssetAtPath<Material>($"{Decor}/Bougeoir.mat");
        foreach (var r in b.GetComponentsInChildren<Renderer>()) { if (mat != null) r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        var flamme = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flamme.name = "Flamme";
        Object.DestroyImmediate(flamme.GetComponent<Collider>());
        flamme.transform.SetParent(b.transform, false);
        flamme.transform.localPosition = new Vector3(0f, 0.185f, 0f);
        flamme.transform.localScale = new Vector3(0.008f, 0.023f, 0.008f);
        var feu = AssetDatabase.LoadAssetAtPath<Material>($"{Decor}/Flamme.mat");
        if (feu != null) flamme.GetComponent<Renderer>().sharedMaterial = feu;
        var l = new GameObject("Lumière bougie du pupitre").AddComponent<Light>();
        l.transform.SetParent(b.transform, false);
        l.transform.localPosition = new Vector3(0f, 0.2f, 0f);
        l.type = LightType.Point; l.color = new Color(1f, 0.62f, 0.3f); l.intensity = 0.45f; l.range = 1.8f; l.shadows = LightShadows.None;
        var v = b.AddComponent<TorcheFlamme>();
        v.lumiere = l; v.intensite = 0.45f; v.portee = 1.8f; v.vacillement = 0.2f;
    }

    /// <summary>
    /// Allume les bougies du candélabre : on cherche le haut de chaque bougie dans le mesh
    /// (groupes de sommets les plus hauts) et on y pose une flamme qui vacille, plus une seule petite lumière.
    /// </summary>
    static void AllumerBougies(Transform t)
    {
        var pts = new System.Collections.Generic.List<Vector3>();
        float minY = float.MaxValue, maxY = float.MinValue;
        foreach (var mf in t.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            foreach (var sommet in mf.sharedMesh.vertices)
            {
                var w = mf.transform.TransformPoint(sommet);
                pts.Add(w); minY = Mathf.Min(minY, w.y); maxY = Mathf.Max(maxY, w.y);
            }
        }
        float h = maxY - minY, seuil = minY + 0.72f * h;
        var groupes = new System.Collections.Generic.List<(Vector3 somme, int n, float haut)>();
        foreach (var p in pts)
        {
            if (p.y < seuil) continue;
            int trouve = -1;
            for (int i = 0; i < groupes.Count; i++)
            {
                var c = groupes[i].somme / groupes[i].n;
                if (new Vector2(c.x - p.x, c.z - p.z).magnitude < 0.1f) { trouve = i; break; }
            }
            if (trouve < 0) groupes.Add((p, 1, p.y));
            else groupes[trouve] = (groupes[trouve].somme + p, groupes[trouve].n + 1, Mathf.Max(groupes[trouve].haut, p.y));
        }
        var feu = AssetDatabase.LoadAssetAtPath<Material>("Assets/Salle3_Vampire/Modeles/Accessoires/Decor/Bougeoir/Flamme.mat");
        int nb = 0; Vector3 milieu = Vector3.zero;
        foreach (var g in groupes)
        {
            if (g.n < 8 || g.haut < minY + 0.78f * h) continue; // pas une bougie : petit détail du bois
            bool sousUneAutre = false; // bord d'une coupelle juste à côté d'une bougie plus haute
            var cg = g.somme / g.n;
            foreach (var o in groupes)
            {
                var co = o.somme / o.n;
                if (o.haut > g.haut + 0.01f && new Vector2(co.x - cg.x, co.z - cg.z).magnitude < 0.16f) sousUneAutre = true;
            }
            if (sousUneAutre) continue;
            var c = g.somme / g.n;
            var f = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            f.name = "Flamme";
            Object.DestroyImmediate(f.GetComponent<Collider>());
            f.transform.SetParent(t, true);
            f.transform.position = new Vector3(c.x, g.haut + 0.028f, c.z);
            f.transform.localScale = Vector3.one;
            f.transform.localScale = new Vector3(0.016f / t.lossyScale.x, 0.045f / t.lossyScale.y, 0.016f / t.lossyScale.z);
            var r = f.GetComponent<Renderer>();
            if (feu != null) r.sharedMaterial = feu;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            f.AddComponent<FlammeBougie>();
            var meche = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            meche.name = "Mèche";
            Object.DestroyImmediate(meche.GetComponent<Collider>());
            meche.transform.SetParent(t, true);
            meche.transform.position = new Vector3(c.x, g.haut + 0.006f, c.z);
            meche.transform.localScale = Vector3.one;
            meche.transform.localScale = new Vector3(0.003f / t.lossyScale.x, 0.007f / t.lossyScale.y, 0.003f / t.lossyScale.z);
            meche.GetComponent<Renderer>().sharedMaterial = Couleur("Meche", new Color(0.05f, 0.04f, 0.03f), 0.1f);
            milieu += f.transform.position; nb++;
        }
        if (nb == 0) { Debug.LogWarning("[Salle 3] Candélabre : aucune bougie trouvée"); return; }
        var l = new GameObject("Lumière des bougies du candélabre").AddComponent<Light>();
        l.transform.SetParent(t, true);
        l.transform.position = milieu / nb + Vector3.up * 0.06f;
        l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.28f); l.intensity = 0.3f; l.range = 1.4f; l.shadows = LightShadows.None;
        var v = t.gameObject.AddComponent<TorcheFlamme>();
        v.lumiere = l; v.intensite = 0.3f; v.portee = 1.4f; v.vacillement = 0.2f;
        Debug.Log($"[Salle 3] Candélabre : {nb} bougie(s) allumée(s).");
    }

    /// <summary>
    /// Peinture du domaine public dans le cadre doré du modèle « Victorian Framed Painting » :
    /// on cache sa toile d'origine et on met la nôtre à la même place (recadrée pour garder ses proportions).
    /// </summary>
    static void Peinture(Transform parent, string nom, Vector3 pos, Vector3 normale, float largeur)
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{DossierPeintures}/{nom}.jpg");
        if (tex == null) { Debug.LogWarning("[Salle 3] Peinture introuvable : " + nom); return; }
        var t = Poser("Tableau1", parent, Vector3.zero, 0f, largeur);
        if (t == null) return;
        t.name = "Tableau : " + nom;
        Accrocher(t, pos, normale);

        Renderer toileOrigine = null;
        foreach (var r in t.GetComponentsInChildren<Renderer>()) if (r.name.StartsWith("Painting")) toileOrigine = r;
        if (toileOrigine == null) { Debug.LogWarning("[Salle 3] Toile du cadre introuvable"); return; }
        var b = toileOrigine.bounds;
        toileOrigine.enabled = false;

        // Dimensions de la toile dans le plan du mur
        Vector3 droite = Vector3.Cross(Vector3.up, normale).normalized;
        float l = Mathf.Abs(Vector3.Dot(b.size, new Vector3(Mathf.Abs(droite.x), 0, Mathf.Abs(droite.z))));
        float h = b.size.y;
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "Toile : " + nom;
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.transform.SetParent(t, true);
        q.transform.position = b.center + normale * 0.002f;
        q.transform.rotation = Quaternion.LookRotation(-normale, Vector3.up);
        var ls = t.lossyScale;
        q.transform.localScale = new Vector3(l / ls.x, h / ls.y, 1f);

        var m = AssetDatabase.LoadAssetAtPath<Material>($"{DossierPeintures}/{nom}.mat");
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, $"{DossierPeintures}/{nom}.mat"); }
        m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", new Color(0.85f, 0.82f, 0.76f));
        m.SetFloat("_Smoothness", 0.35f); m.SetFloat("_Metallic", 0f);
        // Recadrage au centre pour garder les proportions de la peinture
        float rCadre = l / Mathf.Max(h, 0.001f), rImage = (float)tex.width / tex.height;
        var tiling = rImage > rCadre ? new Vector2(rCadre / rImage, 1f) : new Vector2(1f, rImage / rCadre);
        m.SetTextureScale("_BaseMap", tiling);
        m.SetTextureOffset("_BaseMap", (Vector2.one - tiling) * 0.5f);
        EditorUtility.SetDirty(m);
        var rq = q.GetComponent<Renderer>(); rq.sharedMaterial = m; rq.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static Transform Instancier(string nom, Transform parent)
    {
        var obj = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dossier}/{nom}/{nom}.obj");
        if (obj == null) { Debug.LogWarning("[Salle 3] Modèle introuvable : " + nom); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(obj);
        go.name = nom;
        go.transform.SetParent(parent, false);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string m = mats[i] != null ? mats[i].name : "";
                bool texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/{nom}/{nom}_{m}_Couleur.png") != null;
                mats[i] = texture ? ModelesSketchfab.MatPBR(nom, $"{nom}_{m}", false) : Couleur("Fer vieilli", new Color(0.16f, 0.15f, 0.14f), 0.35f, 0.6f);
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return go.transform;
    }

    /// <summary>Pose un modèle : mis à la taille (plus grande dimension, ou hauteur), posé au sol à la position donnée.</summary>
    static Transform Poser(string nom, Transform parent, Vector3 pos, float angle, float taille, bool hauteur = false, bool posee = false)
    {
        var t = Instancier(nom, parent);
        if (t == null) return null;
        t.rotation = Quaternion.Euler(0, angle, 0);
        var b = Limites(t);
        float actuel = hauteur ? b.size.y : Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (actuel > 0) t.localScale *= taille / actuel;
        b = Limites(t);
        t.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
        return t;
    }

    static void PoserSur(Transform t, float y, float x, float z)
    {
        var b = Limites(t);
        t.position += new Vector3(x - b.center.x, y - b.min.y, z - b.center.z);
    }

    static void Accrocher(Transform t, Vector3 pos, Vector3 normale)
    {
        // Le modèle regarde vers -Z : on le tourne vers la pièce, puis on le plaque contre le mur
        t.rotation = Quaternion.LookRotation(-normale, Vector3.up) * Quaternion.Euler(0, 180f, 0);
        var b = Limites(t);
        t.position += pos - b.center;
        b = Limites(t);
        float retrait = Vector3.Dot(b.extents, new Vector3(Mathf.Abs(normale.x), Mathf.Abs(normale.y), Mathf.Abs(normale.z)));
        t.position += normale * retrait;
    }

    static float Haut(Transform t) => Limites(t).max.y;

    static Bounds Limites(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static Material Couleur(string nom, Color c, float lisse, float metal = 0f)
    {
        string chemin = $"{Dossier}/Deco_{nom}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, chemin); }
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", lisse); m.SetFloat("_Metallic", metal);
        EditorUtility.SetDirty(m);
        return m;
    }
}
