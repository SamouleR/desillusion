using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Construit le tableau du médecin et les trois cartes que le joueur doit associer aux signes.</summary>
public static class TableauCartesSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Accessoires/Tableau";
    public const string Nom = "5 Tableau des signes (3 cartes)";
    const float LargeurCarte = 0.225f;
    const float HauteurCarte = 0.124f;
    static readonly string[] Ids = { "bouche", "ventre", "ongles" };
    static readonly string[] Illustrations = { "Bouche", "Ventre", "Ongles" };

    public static bool SourcesDisponibles()
    {
        foreach (var nom in new[] { "Tableau", "Bouche", "Ventre", "Ongles" })
        {
            string chemin = $"{Dossier}/{nom}.png";
            if (AssetImporter.GetAtPath(chemin) is not TextureImporter import)
            {
                Debug.LogError("[Salle 3] Texture du tableau introuvable : " + chemin);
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

    public static Transform Creer(Transform parent, Material bois, out GameObject cartes, out SocketCarte[] emplacements)
    {
        var tableau = Groupe(Nom, parent, new Vector3(-1.553f, 1.46f, 1.04f));
        tableau.localRotation = Quaternion.Euler(0f, -90f, 0f);
        var brass = Materiau("Laiton", new Color(0.255f, 0.151f, 0.067f), 0.08f, metal: true);
        var fond = Materiau("Fond des logements", new Color(0.065f, 0.043f, 0.030f), 0.03f);
        var carton = Materiau("Tranche des cartes", new Color(0.36f, 0.225f, 0.115f), 0.06f);
        var valide = Materiau("Coche gravée", new Color(0.39f, 0.69f, 0.53f), 0.67f);
        var refuse = Materiau("Croix gravée", new Color(0.84f, 0.33f, 0.24f), 0.63f);

        Cube("Panneau de noyer", tableau, new Vector3(0, 0, 0.008f), new Vector3(0.982f, 0.880f, 0.042f), bois, true);
        Face("Examen du corps", tableau, new Vector3(0, 0, -0.017f), new Vector2(0.94f, 0.85f),
            Materiau("Tableau", Color.white, 0.46f, "Tableau"));
        Cadre("Cadre extérieur", tableau, new Vector3(0, 0, -0.019f), 0.98f, 0.88f, 0.022f, 0.025f, bois);
        foreach (float x in new[] { -0.468f, 0.468f })
        foreach (float y in new[] { -0.414f, 0.414f })
            Cube("Coin en laiton", tableau, new Vector3(x, y, -0.033f), new Vector3(0.028f, 0.030f, 0.008f), brass);

        Cube("Rebord du porte-cartes", tableau, new Vector3(0, -0.522f, -0.132f),
            new Vector3(0.95f, 0.034f, 0.267f), bois, true);
        Cube("Bord en laiton", tableau, new Vector3(0, -0.514f, -0.267f), new Vector3(0.93f, 0.017f, 0.008f), brass);
        cartes = Groupe("Cartes d'explication", tableau, Vector3.zero).gameObject;
        emplacements = new SocketCarte[Ids.Length];
        int[] ordre = { 2, 0, 1 };
        for (int i = 0; i < Ids.Length; i++)
        {
            emplacements[i] = Logement(tableau, Ids[i], 0.166f - i * 0.210f, fond, brass, valide, refuse);
            var support = Groupe("Support de carte", tableau, new Vector3((i - 1) * 0.28f, -0.505f, -0.157f));
            Cube("Butée", support, new Vector3(0, 0.010f, -0.030f), new Vector3(0.228f, 0.019f, 0.015f), brass);
            Cube("Dos du support", support, new Vector3(0, 0.015f, 0.02f), new Vector3(0.228f, 0.034f, 0.027f), bois);
            CreerCarte(cartes.transform, ordre[i], support.localPosition + new Vector3(0, 0.062f, -0.004f), carton);
        }
        cartes.SetActive(false);
        return tableau;
    }

    static SocketCarte Logement(Transform parent, string id, float y, Material fond, Material laiton, Material valide, Material refuse)
    {
        var logement = Groupe("Logement : " + id, parent, new Vector3(0.226f, y, -0.025f));
        Cube("Fond du logement", logement, Vector3.zero, new Vector3(0.262f, 0.15f, 0.012f), fond);
        Cadre("Cadre du logement", logement, new Vector3(0, 0, -0.009f), 0.262f, 0.15f, 0.011f, 0.012f, laiton);
        var volume = logement.gameObject.AddComponent<BoxCollider>();
        volume.isTrigger = true;
        volume.center = new Vector3(0, 0, -0.068f);
        volume.size = new Vector3(0.19f, 0.118f, 0.14f);

        var socket = logement.gameObject.AddComponent<SocketCarte>();
        socket.idSigneAttendu = id;
        socket.attachTransform = Groupe("Ancrage de la carte", logement, new Vector3(0, 0, -0.018f));
        socket.showInteractableHoverMeshes = false;
        socket.keepSelectedTargetValid = true;

        var temoin = Groupe("Témoin", parent, new Vector3(0.396f, y, -0.027f));
        Cube("Bord du témoin", temoin, Vector3.zero, new Vector3(0.050f, 0.050f, 0.014f), laiton);
        Cube("Fond du témoin", temoin, new Vector3(0, 0, -0.008f), new Vector3(0.039f, 0.039f, 0.007f), fond);
        var coche = Groupe("Carte validée", temoin, new Vector3(0, 0, -0.014f));
        Trait(coche, new Vector2(-0.013f, 0), new Vector2(-0.004f, -0.010f), valide);
        Trait(coche, new Vector2(-0.004f, -0.010f), new Vector2(0.015f, 0.014f), valide);
        coche.gameObject.SetActive(false);
        socket.validation = coche.gameObject;

        var croix = Groupe("Carte refusée", temoin, new Vector3(0, 0, -0.014f));
        Trait(croix, new Vector2(-0.012f, -0.012f), new Vector2(0.012f, 0.012f), refuse);
        Trait(croix, new Vector2(-0.012f, 0.012f), new Vector2(0.012f, -0.012f), refuse);
        croix.gameObject.SetActive(false);
        socket.refus = croix.gameObject;
        return socket;
    }

    static void CreerCarte(Transform parent, int indice, Vector3 position, Material carton)
    {
        string id = Ids[indice];
        // Le corps rigide et l'ancrage ont une échelle unitaire ; seule la géométrie est dimensionnée.
        var racine = Groupe("Carte : " + id, parent, position);
        racine.localRotation = Quaternion.Euler(16f, 0f, 0f);
        Cube("Carton", racine, Vector3.zero, new Vector3(LargeurCarte, HauteurCarte, 0.010f), carton, true);
        var inscription = Materiau(Illustrations[indice], Color.white, 0.30f, Illustrations[indice]);
        Face("Explication", racine, new Vector3(0, 0, -0.0058f), new Vector2(LargeurCarte, HauteurCarte), inscription);

        var corps = racine.gameObject.AddComponent<Rigidbody>();
        corps.isKinematic = true;
        corps.useGravity = false;
        corps.mass = 0.04f;
        corps.interpolation = RigidbodyInterpolation.Interpolate;
        var prise = racine.gameObject.AddComponent<XRGrabInteractable>();
        prise.movementType = XRBaseInteractable.MovementType.Kinematic;
        prise.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near;
        prise.useDynamicAttach = true;
        prise.throwOnDetach = false;
        prise.attachEaseInTime = 0.10f;
        racine.gameObject.AddComponent<CarteExplication>().idSigne = id;
    }

    static void Cadre(string nom, Transform parent, Vector3 position, float largeur, float hauteur, float bord,
        float epaisseur, Material mat)
    {
        var cadre = Groupe(nom, parent, position);
        foreach (float sens in new[] { -1f, 1f })
        {
            Cube("Traverse", cadre, new Vector3(0, sens * (hauteur - bord) * 0.5f, 0),
                new Vector3(largeur, bord, epaisseur), mat);
            Cube("Montant", cadre, new Vector3(sens * (largeur - bord) * 0.5f, 0, 0),
                new Vector3(bord, hauteur - bord * 2f, epaisseur), mat);
        }
    }

    static void Trait(Transform parent, Vector2 debut, Vector2 fin, Material mat)
    {
        Vector2 direction = fin - debut;
        var trait = Cube("Trait", parent, (debut + fin) * 0.5f, new Vector3(direction.magnitude, 0.006f, 0.003f), mat);
        trait.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    static Transform Groupe(string nom, Transform parent, Vector3 position)
    {
        var objet = new GameObject(nom).transform;
        objet.SetParent(parent, false);
        objet.localPosition = position;
        return objet;
    }

    static Transform Face(string nom, Transform parent, Vector3 position, Vector2 taille, Material mat) =>
        Primitive(PrimitiveType.Quad, nom, parent, position, new Vector3(taille.x, taille.y, 1f), mat, false);

    static Transform Cube(string nom, Transform parent, Vector3 position, Vector3 taille, Material mat, bool solide = false) =>
        Primitive(PrimitiveType.Cube, nom, parent, position, taille, mat, solide);

    static Transform Primitive(PrimitiveType type, string nom, Transform parent, Vector3 position, Vector3 taille,
        Material mat, bool solide)
    {
        var objet = GameObject.CreatePrimitive(type);
        objet.name = nom;
        objet.transform.SetParent(parent, false);
        objet.transform.localPosition = position;
        objet.transform.localScale = taille;
        if (!solide) Object.DestroyImmediate(objet.GetComponent<Collider>());
        var rendu = objet.GetComponent<Renderer>();
        rendu.sharedMaterial = mat;
        rendu.shadowCastingMode = ShadowCastingMode.Off;
        return objet.transform;
    }

    static Material Materiau(string nom, Color teinte, float visibilite, string texture = null, bool metal = false)
    {
        string chemin = $"{Dossier}/{nom}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        bool nouveau = mat == null;
        if (nouveau) mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", teinte);
        mat.SetFloat("_Smoothness", metal ? 0.41f : 0.14f);
        mat.SetFloat("_Metallic", metal ? 0.55f : 0f);
        if (texture != null)
        {
            var image = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/{texture}.png");
            mat.SetTexture("_BaseMap", image);
        }
        // Pas d'émission : le tableau fait partie du décor, on ne le lit qu'à la lumière (torche, bougie)
        mat.SetTexture("_EmissionMap", null);
        mat.SetColor("_EmissionColor", Color.black);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        mat.DisableKeyword("_EMISSION");
        if (nouveau) AssetDatabase.CreateAsset(mat, chemin); else EditorUtility.SetDirty(mat);
        return mat;
    }
}
