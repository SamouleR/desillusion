using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Pose le corps dans la cuve et projette les indices sur le linceul.</summary>
public static class CorpsSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Sketchfab/DeadBody";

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
        return new[]
        {
            Signe("bouche", "vampire_signe_bouche", "Du sang au niveau de la bouche ?", new Vector2(-0.644f, -0.003f),
                sang, corps, surface, calque,
                (-0.647f, -0.002f, 0.0040f, 0.0060f, -22f),
                (-0.643f, -0.009f, 0.0045f, 0.0050f, 24f),
                (-0.639f, -0.012f, 0.0030f, 0.0030f, -7f),
                (-0.634f, -0.015f, 0.0025f, 0.0035f, 36f)),
            Signe("ventre", "vampire_signe_ventre", "Le ventre soulève le linceul ?", new Vector2(-0.079f, 0.018f),
                veines, corps, surface, calque,
                (-0.086f, 0.013f, 0.012f, 0.0015f, -37f),
                (-0.078f, 0.019f, 0.011f, 0.0017f, -27f),
                (-0.070f, 0.021f, 0.010f, 0.0014f, -2f),
                (-0.075f, 0.013f, 0.010f, 0.0012f, 70f),
                (-0.073f, 0.004f, 0.010f, 0.0010f, 62f)),
            Signe("mains", "vampire_signe_ongles", "Les ongles semblent longs sous le drap ?", new Vector2(0.133f, -0.087f),
                ongles, corps, surface, calque,
                (0.127f, -0.079f, 0.008f, 0.0020f, 10f),
                (0.133f, -0.087f, 0.009f, 0.0025f, 8f),
                (0.130f, -0.096f, 0.007f, 0.0020f, 4f)),
        };
    }

    static IndiceLoupe Signe(string nom, string id, string phrase, Vector2 centre, Material mat,
        Transform corps, MeshCollider surface, int calque,
        params (float x, float z, float longueur, float largeur, float angle)[] traces)
    {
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
            if (!TrouverSurface(trace.x, trace.z, corps, surface, out var impact))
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
        var origine = corps.TransformPoint(new Vector3(x, 0.4f, z));
        return surface.Raycast(new Ray(origine, -corps.up), out impact, 0.45f);
    }
}
