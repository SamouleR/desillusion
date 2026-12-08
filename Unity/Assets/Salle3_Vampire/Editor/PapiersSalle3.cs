using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Pose les documents d'Exeter et la plaque commémorative dans la crypte.</summary>
public static class PapiersSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Accessoires/Papiers";
    public const string NomCourrier = "Courrier de la famille Brown";
    public const string NomPlaque = "Plaque commémorative de Mercy Brown";

    public static bool SourcesDisponibles()
    {
        foreach (var nom in new[] { "Lettre", "Enveloppe", "Fiche", "Plaque" })
        {
            string chemin = $"{Dossier}/{nom}.png";
            if (AssetImporter.GetAtPath(chemin) is not TextureImporter import)
            {
                Debug.LogError($"[Salle 3] Texture de document introuvable : {chemin}");
                return false;
            }
            if (import.maxTextureSize == 1024 && import.npotScale == TextureImporterNPOTScale.None &&
                import.wrapMode == TextureWrapMode.Clamp) continue;
            import.maxTextureSize = 1024;
            import.npotScale = TextureImporterNPOTScale.None;
            import.wrapMode = TextureWrapMode.Clamp;
            import.SaveAndReimport();
        }
        return true;
    }

    public static GameObject PoserCourrier(Transform registre, Transform plateau)
    {
        var courrier = new GameObject(NomCourrier);
        courrier.transform.SetParent(registre, false);
        courrier.transform.SetPositionAndRotation(
            plateau.TransformPoint(new Vector3(0, 0.5f, 0)) + Vector3.back * 0.22f + plateau.right * 0.06f,
            plateau.rotation);

        PoserPapier(courrier.transform, "Enveloppe", "Enveloppe adressée à George Brown",
            new Vector3(0.065f, 0.002f, -0.024f), new Vector2(0.158f, 0.104f), -106f);
        var lettre = PoserPapier(courrier.transform, "Lettre", "Lettre d’Edwin Brown",
            new Vector3(-0.027f, 0.005f, 0.028f), new Vector2(0.155f, 0.207f), -83f);
        lettre.gameObject.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, 0.065f);
        lettre.gameObject.AddComponent<XRSimpleInteractable>();
        lettre.gameObject.AddComponent<LettreFamille>();
        // visibles dès le début, posées à côté du registre
        return courrier;
    }

    public static void PoserFiche(Transform labo)
    {
        PoserPapier(labo, "Fiche", "Fiche du prélèvement d’Edwin Brown",
            new Vector3(1.37f, 0.827f, -0.437f), new Vector2(0.145f, 0.097f), 99f);
    }

    public static void PoserPlaque(Transform murs)
    {
        var plaque = new GameObject(NomPlaque).transform;
        plaque.SetParent(murs, false);
        plaque.localPosition = new Vector3(-0.925f, 1.53f, 1.579f);

        var cadre = Materiau("Cadre", new Color(0.23f, 0.205f, 0.16f), 0.22f);
        Primitive("Pierre de support", plaque, PrimitiveType.Cube, Vector3.forward * 0.009f,
            new Vector3(0.483f, 0.25f, 0.035f), cadre);

        // Le motif gravé garde un contraste minimum dans le noir, sans éclairer le mur.
        var gravure = Materiau("Plaque", Color.white, 0.23f, "Plaque");
        // Pas d'émission : la plaque se lit seulement quand on l'éclaire, comme une vraie gravure
        gravure.SetTexture("_EmissionMap", null);
        gravure.SetColor("_EmissionColor", Color.black);
        gravure.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        gravure.DisableKeyword("_EMISSION");
        EditorUtility.SetDirty(gravure);
        Primitive("Face gravée", plaque, PrimitiveType.Quad, Vector3.back * 0.01f,
            new Vector3(0.467f, 0.234f, 1f), gravure);

        var metal = Materiau("Fixations", new Color(0.38f, 0.30f, 0.19f), 0.42f);
        foreach (float x in new[] { -0.202f, 0.202f })
        foreach (float y in new[] { -0.088f, 0.088f })
            Primitive("Clou de fixation", plaque, PrimitiveType.Sphere, new Vector3(x, y, -0.011f),
                new Vector3(0.014f, 0.014f, 0.008f), metal);
    }

    static Transform PoserPapier(Transform parent, string texture, string nom, Vector3 position, Vector2 taille, float angle)
    {
        var papier = new GameObject(nom).transform;
        papier.SetParent(parent, false);
        papier.localPosition = position;
        papier.localRotation = Quaternion.Euler(90f, angle, 0f);
        papier.localScale = new Vector3(taille.x, taille.y, taille.x);
        papier.gameObject.AddComponent<MeshFilter>().sharedMesh = MaillePapier();
        var rendu = papier.gameObject.AddComponent<MeshRenderer>();
        rendu.sharedMaterial = Materiau(texture, Color.white, 0.17f, texture);
        rendu.shadowCastingMode = ShadowCastingMode.Off;
        return papier;
    }

    static Mesh MaillePapier()
    {
        string chemin = $"{Dossier}/Feuille.asset";
        var maille = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
        if (maille != null) return maille;

        const int cotes = 9;
        var sommets = new Vector3[cotes * cotes];
        var uv = new Vector2[sommets.Length];
        var triangles = new int[(cotes - 1) * (cotes - 1) * 6];
        int triangle = 0;
        for (int j = 0; j < cotes; j++)
        for (int i = 0; i < cotes; i++)
        {
            int n = j * cotes + i;
            float u = (float)i / (cotes - 1), v = (float)j / (cotes - 1);
            float x = u - 0.5f, y = v - 0.5f;
            float vague = Mathf.Sin(v * 12f + u * 5f) * 0.0025f;
            float pli = Mathf.SmoothStep(0f, 0.028f, Mathf.Abs(x) * 2f) * Mathf.Abs(y + 0.12f);
            sommets[n] = new Vector3(x + Mathf.Sin(v * 29f) * 0.002f, y, -pli - vague);
            uv[n] = new Vector2(u, v);
            if (i == cotes - 1 || j == cotes - 1) continue;
            triangles[triangle++] = n;
            triangles[triangle++] = n + cotes;
            triangles[triangle++] = n + 1;
            triangles[triangle++] = n + 1;
            triangles[triangle++] = n + cotes;
            triangles[triangle++] = n + cotes + 1;
        }
        maille = new Mesh { name = "Feuille légèrement pliée", vertices = sommets, uv = uv, triangles = triangles };
        maille.RecalculateNormals();
        AssetDatabase.CreateAsset(maille, chemin);
        return maille;
    }

    static void Primitive(string nom, Transform parent, PrimitiveType type, Vector3 position, Vector3 taille, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = nom;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    static Material Materiau(string nom, Color teinte, float lisse, string texture = null)
    {
        string chemin = $"{Dossier}/{nom}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (mat != null) return mat;
        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", teinte);
        mat.SetFloat("_Smoothness", lisse);
        if (texture != null)
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/{texture}.png"));
        AssetDatabase.CreateAsset(mat, chemin);
        return mat;
    }
}
