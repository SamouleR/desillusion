using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Pose le corps dans la cuve et projette les indices dessus.
/// Si la Mercy de Meshy est là (Modeles/Esprit/MercyMeshy.fbx), c'est elle qui est allongée, sans drap,
/// la peau grise (MercyMorte_Couleur.jpg) ; sinon l'ancien corps sous le linceul (Sketchfab DeadBody).
/// </summary>
public static class CorpsSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Sketchfab/DeadBody";
    const string DossierMercy = "Assets/Salle3_Vampire/Modeles/Esprit";
    // points des indices sur Mercy (repère du groupe « corps »), remplis par PoserMercy
    static bool mercy;
    static Vector3 pBouche, pVentre, pMains;

    public static GameObject Charger(out Mesh collision)
    {
        var modele = AssetDatabase.LoadAssetAtPath<GameObject>(Dossier + "/DeadBody.fbx");
        var volume = AssetDatabase.LoadAssetAtPath<GameObject>(Dossier + "/DeadBodyCollision.fbx");
        collision = volume != null ? volume.GetComponentInChildren<MeshFilter>()?.sharedMesh : null;
        if (modele != null && modele.GetComponentInChildren<MeshRenderer>() != null && collision != null &&
            AssetDatabase.LoadAssetAtPath<Texture2D>(Dossier + "/DeadBody_Couleur.png") != null)
            return modele;

        Debug.LogError("[Salle 3] Modèle, texture ou collision du corps manquant dans " + Dossier);
        return null;
    }

    public static MeshRenderer Poser(GameObject modele, Mesh collision, Transform corps)
    {
        var linceul = PoserLinceul(modele, collision, corps);
        mercy = false;
        var morte = PoserMercy(corps, linceul.bounds);
        if (morte == null) return linceul;
        // le linceul ne sert plus que de repère de place : on le retire
        var racine = linceul.transform;
        while (racine.parent != corps) racine = racine.parent;
        Object.DestroyImmediate(racine.gameObject);
        mercy = true;
        return morte;
    }

    static MeshRenderer PoserMercy(Transform corps, Bounds place)
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(DossierMercy + "/MercyMeshy.fbx");
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(DossierMercy + "/MercyMorte_Couleur.jpg");
        if (fbx == null || tex == null) return null;
        var inst = (GameObject)Object.Instantiate(fbx);
        inst.transform.SetParent(corps, false);
        inst.transform.localScale = Vector3.one * 0.87f; // 1,90 m dans le modèle : 1,65 m
        // allongée sur le dos : la tête vers -X (comme l'ancien corps), le visage vers le plafond
        inst.transform.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.left);
        inst.transform.localPosition = Vector3.zero;
        var peau = inst.GetComponentInChildren<SkinnedMeshRenderer>();
        Transform Os(string n) { foreach (var t in inst.GetComponentsInChildren<Transform>()) if (t.name == n) return t; return null; }
        var tete = Os("mixamorig:Head"); var dos = Os("mixamorig:Spine"); var main = Os("mixamorig:RightHandMiddle1") ?? Os("mixamorig:RightHand"); // la main droite de Mercy (côté où étaient les ongles)
        if (peau == null || tete == null || dos == null || main == null) { Object.DestroyImmediate(inst); return null; }

        // corps figé : on « cuit » la pose dans un maillage simple (moins cher qu'un personnage animé)
        var mesh = new Mesh { name = "Mercy morte" };
        peau.BakeMesh(mesh, true);
        mesh.RecalculateBounds();
        const string cheminMesh = DossierMercy + "/MercyMorte.asset";
        AssetDatabase.DeleteAsset(cheminMesh);
        AssetDatabase.CreateAsset(mesh, cheminMesh);
        var go = new GameObject("Mercy Brown (morte)");
        go.transform.SetParent(corps, false);
        go.transform.SetPositionAndRotation(peau.transform.position, peau.transform.rotation);
        var l = corps.lossyScale;
        go.transform.localScale = new Vector3(1f / l.x, 1f / l.y, 1f / l.z);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var rendu = go.AddComponent<MeshRenderer>();
        var mat = AssetDatabase.LoadAssetAtPath<Material>(DossierMercy + "/Mercy morte.mat");
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, DossierMercy + "/Mercy morte.mat"); }
        mat.SetTexture("_BaseMap", tex);
        mat.SetColor("_BaseColor", new Color(0.92f, 0.94f, 0.97f));
        mat.SetFloat("_Smoothness", 0.12f);
        mat.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(mat);
        rendu.sharedMaterial = mat;
        rendu.shadowCastingMode = ShadowCastingMode.Off;
        // l'échelle du FBX (unités, armature) varie selon l'export : on cale le maillage cuit sur la taille réelle du personnage
        float tailleVraie = TailleMax(peau.bounds.size), tailleCuite = TailleMax(rendu.bounds.size);
        if (tailleCuite > 0.0001f && Mathf.Abs(tailleVraie / tailleCuite - 1f) > 0.02f)
        {
            go.transform.localScale *= tailleVraie / tailleCuite;
            go.transform.position += peau.bounds.center - rendu.bounds.center;
        }

        Vector3 bouche = tete.position + corps.TransformDirection(Vector3.left) * 0.03f;
        Vector3 ventre = dos.position, mains = main.position;
        // à la place de l'ancien corps : même centre, posée au fond, raccourcie si la cuve est trop courte
        var b = rendu.bounds;
        float k = Mathf.Min(1f, place.size.x / Mathf.Max(0.01f, b.size.x) * 0.97f);
        if (k < 1f)
        {
            Vector3 o = go.transform.position;
            go.transform.localScale *= k;
            bouche = o + (bouche - o) * k; ventre = o + (ventre - o) * k; mains = o + (mains - o) * k;
            b = rendu.bounds;
        }
        var d = new Vector3(place.center.x - b.center.x, place.min.y - b.min.y, place.center.z - b.center.z);
        go.transform.position += d;
        bouche += d; ventre += d; mains += d;
        Object.DestroyImmediate(inst);
        pBouche = corps.InverseTransformPoint(bouche); pVentre = corps.InverseTransformPoint(ventre); pMains = corps.InverseTransformPoint(mains);

        var surface = go.AddComponent<MeshCollider>();
        surface.sharedMesh = mesh;
        Debug.Log($"[Salle 3] Mercy morte : place {place.center}/{place.size}, corps {rendu.bounds.center}/{rendu.bounds.size}, échelle {k:0.00}, bouche {pBouche}, ventre {pVentre}, mains {pMains}, origine corps {corps.position}");
        return rendu;
    }

    static float TailleMax(Vector3 v) => Mathf.Max(v.x, Mathf.Max(v.y, v.z));

    static MeshRenderer PoserLinceul(GameObject modele, Mesh collision, Transform corps)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(modele, corps);
        // Le FBX est déjà couché à l'échelle. Ce demi-tour place la tête à -X.
        instance.transform.localRotation = Quaternion.Euler(0, 180f, 0);
        var rendu = instance.GetComponentInChildren<MeshRenderer>();
        var mat = ModelesSketchfab.MatPBR("DeadBody", "DeadBody", false);
        mat.SetFloat("_Cull", 0f);
        mat.SetFloat("_BumpScale", 0.4f);
        mat.SetFloat("_Smoothness", 0.45f);
        mat.DisableKeyword("_OCCLUSIONMAP");
        // Linceul : toile de lin claire, avec la trame visible de près (sinon on dirait de la peau ou de la terre)
        mat.SetColor("_BaseColor", new Color(1.15f, 1.12f, 1.05f));
        mat.SetFloat("_Smoothness", 0.2f);
        Tissu.Appliquer(mat, 60f, 1f);
        rendu.sharedMaterial = mat;
        rendu.shadowCastingMode = ShadowCastingMode.Off;

        // Le volume fermé suit les plis du dessus et ferme les côtés jusqu'au fond de la cuve.
        var surface = rendu.gameObject.AddComponent<MeshCollider>();
        surface.sharedMesh = collision;
        return rendu;
    }

    public static IndiceLoupe[] PlacerSignes(Transform corps, MeshRenderer rendu, int calque,
        Material sang, Material veines, Material ongles)
    {
        var surface = rendu.GetComponent<MeshCollider>();
        Physics.SyncTransforms();
        // sur Mercy : on garde la forme des traces, recentrées sur sa bouche, son ventre, sa main
        Vector2 D(Vector2 ancien, Vector3 p) => mercy ? new Vector2(p.x, p.z) - ancien : Vector2.zero;
        dBouche = D(new Vector2(-0.644f, -0.003f), pBouche);
        dVentre = D(new Vector2(-0.079f, 0.018f), pVentre);
        dMains = D(new Vector2(0.133f, -0.087f), pMains);
        return new[]
        {
            Signe("bouche", "vampire_signe_bouche", "Du sang au niveau de la bouche ?", new Vector2(-0.644f, -0.003f), dBouche,
                sang, corps, surface, calque,
                (-0.647f, -0.002f, 0.0040f, 0.0060f, -22f),
                (-0.643f, -0.009f, 0.0045f, 0.0050f, 24f),
                (-0.639f, -0.012f, 0.0030f, 0.0030f, -7f),
                (-0.634f, -0.015f, 0.0025f, 0.0035f, 36f)),
            Signe("ventre", "vampire_signe_ventre", mercy ? "Le ventre est gonflé ?" : "Le ventre soulève le linceul ?", new Vector2(-0.079f, 0.018f), dVentre,
                veines, corps, surface, calque,
                (-0.086f, 0.013f, 0.012f, 0.0015f, -37f),
                (-0.078f, 0.019f, 0.011f, 0.0017f, -27f),
                (-0.070f, 0.021f, 0.010f, 0.0014f, -2f),
                (-0.075f, 0.013f, 0.010f, 0.0012f, 70f),
                (-0.073f, 0.004f, 0.010f, 0.0010f, 62f)),
            Signe("mains", "vampire_signe_ongles", mercy ? "Les ongles semblent longs ?" : "Les ongles semblent longs sous le drap ?", new Vector2(0.133f, -0.087f), dMains,
                ongles, corps, surface, calque,
                (0.127f, -0.079f, 0.008f, 0.0020f, 10f),
                (0.133f, -0.087f, 0.009f, 0.0025f, 8f),
                (0.130f, -0.096f, 0.007f, 0.0020f, 4f)),
        };
    }

    static Vector2 dBouche, dVentre, dMains;

    static IndiceLoupe Signe(string nom, string id, string phrase, Vector2 centre, Vector2 decalage, Material mat,
        Transform corps, MeshCollider surface, int calque,
        params (float x, float z, float longueur, float largeur, float angle)[] traces)
    {
        centre += decalage;
        var repere = new GameObject("Signe : " + nom);
        repere.transform.SetParent(corps, false);
        if (TrouverSurface(centre.x, centre.y, corps, surface, out var point))
            repere.transform.position = point.point + Vector3.up * 0.003f;
        else
            Debug.LogError($"[Salle 3] Indice {nom} hors du corps.");

        var signe = repere.AddComponent<IndiceLoupe>();
        signe.idCarnet = id;
        signe.phrase = phrase;
        var detail = new GameObject("Détail (visible à la loupe)");
        detail.transform.SetParent(repere.transform, false);
        signe.detail = detail;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", mat.GetColor("_BaseColor") * 0.4f);

        foreach (var trace in traces)
        {
            if (!TrouverSurface(trace.x + decalage.x, trace.z + decalage.y, corps, surface, out var impact))
            {
                Debug.LogWarning($"[Salle 3] Trace {nom} hors du corps à ({trace.x}, {trace.z}).");
                continue;
            }

            var morceau = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(morceau.GetComponent<Collider>());
            morceau.name = "Trace";
            if (calque >= 0) morceau.layer = calque;
            morceau.transform.SetParent(detail.transform, false);
            var rotation = Quaternion.FromToRotation(Vector3.up, impact.normal) * Quaternion.Euler(0, trace.angle, 0);
            morceau.transform.SetPositionAndRotation(impact.point + impact.normal * 0.0012f, rotation);
            morceau.transform.localScale = new Vector3(trace.longueur, 0.0004f, trace.largeur);
            var rendu = morceau.GetComponent<Renderer>();
            rendu.sharedMaterial = mat;
            rendu.shadowCastingMode = ShadowCastingMode.Off;
        }
        return signe;
    }

    static bool TrouverSurface(float x, float z, Transform corps, MeshCollider surface, out RaycastHit impact)
    {
        var origine = corps.TransformPoint(new Vector3(x, 1.0f, z)); // au-dessus du corps (Mercy est plus épaisse que le linceul)
        return surface.Raycast(new Ray(origine, -corps.up), out impact, 1.1f);
    }
}
