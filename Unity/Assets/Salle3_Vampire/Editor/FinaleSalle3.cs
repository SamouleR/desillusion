using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Salle 3 : décor de la mission finale, posé sur le coffre.
/// Une bougie éteinte, une lettre anonyme (l'encre n'apparaît qu'à la lumière de la bougie, allumée avec une allumette)
/// et une boîte d'allumettes, cachée jusqu'à ce que les 3 cartes soient justes.
/// Boîte et lettre faites ici (textures dans Modeles/Finale), bougeoir = modèle du projet.
/// </summary>
public static class FinaleSalle3
{
    const string Dossier = "Assets/Salle3_Vampire/Modeles/Finale";
    const string Decor = "Assets/Salle3_Vampire/Modeles/Accessoires/Decor/Bougeoir";
    const string Sons = "Assets/Salle3_Vampire/Sons/Ambiance";

    const string TexteLettre =
        "Monsieur Brown,\n\n" +
        "Ne touchez pas au cœur de Mercy.\n" +
        "Ce n'est pas elle qui prend votre fils.\n\n" +
        "Le même mal est dans nos poitrines,\n" +
        "à tous, ici, au village.\n" +
        "Brûler un cœur ne guérit personne.\n\n" +
        "<align=right>Un ami</align>";

    public static void Poser(Transform parent, Vector3 dessus, RevelationCrypte revel)
    {
        var g = new GameObject("Mission finale (bougie, lettre, allumettes)").transform;
        g.SetParent(parent, false);
        var feu = AssetDatabase.LoadAssetAtPath<Material>($"{Decor}/Flamme.mat");

        // --- Bougie éteinte sur le coffre : l'allumette l'allume, sa lumière révèle l'encre de la lettre ---
        BougieFinale bougie = null;
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{Decor}/Bougeoir.fbx");
        if (fbx != null)
        {
            var b = (GameObject)PrefabUtility.InstantiatePrefab(fbx, g);
            b.name = "Bougie de la dernière lettre";
            b.transform.position = dessus + new Vector3(-0.04f, 0f, -0.2f);
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{Decor}/Bougeoir.mat");
            foreach (var r in b.GetComponentsInChildren<Renderer>()) { if (mat != null) r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var meche = new GameObject("Mèche").transform;
            meche.SetParent(b.transform, false);
            meche.localPosition = new Vector3(0f, 0.178f, 0f);
            var flamme = Flamme(b.transform, new Vector3(0f, 0.185f, 0f), new Vector3(0.008f, 0.023f, 0.008f), feu);
            var l = Lumiere(b.transform, new Vector3(0f, 0.2f, 0f), 0.6f, 1.6f);
            bougie = b.AddComponent<BougieFinale>();
            bougie.meche = meche; bougie.flamme = flamme; bougie.lumiere = l;
            bougie.sonAllumage = Source(b, "Allumage", 0.55f);
            // la bougie qui crépite une fois allumée
            bougie.sonFeu = b.AddComponent<AudioSource>();
            bougie.sonFeu.playOnAwake = false; bougie.sonFeu.loop = true; bougie.sonFeu.volume = 0.35f; bougie.sonFeu.spatialBlend = 1f;
            bougie.sonFeu.rolloffMode = AudioRolloffMode.Linear; bougie.sonFeu.minDistance = 0.3f; bougie.sonFeu.maxDistance = 2.5f; bougie.sonFeu.dopplerLevel = 0f;
            bougie.sonFeu.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Sons}/Bougie.ogg");
        }

        // --- Lettre anonyme, posée à plat, lisible depuis la pièce ---
        var lettre = new GameObject("Lettre anonyme").transform;
        lettre.SetParent(g, false);
        lettre.position = dessus + new Vector3(0.05f, 0.004f, 0.02f);
        lettre.rotation = Quaternion.Euler(90f, -90f, 0f);
        var papier = GameObject.CreatePrimitive(PrimitiveType.Quad);
        papier.name = "Papier";
        Object.DestroyImmediate(papier.GetComponent<Collider>());
        papier.transform.SetParent(lettre, false);
        papier.transform.localScale = new Vector3(0.15f, 0.205f, 1f);
        papier.GetComponent<Renderer>().sharedMaterial = MatLit("Lettre", Color.white, "Lettre_Papier.png", 0.1f);
        var texte = new GameObject("Encre").AddComponent<TextMeshPro>();
        texte.transform.SetParent(lettre, false);
        texte.transform.localPosition = new Vector3(0f, 0f, -0.0008f);
        var police = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Salle3_Vampire/Resources/Polices/IMFellEnglish SDF.asset");
        if (police != null) texte.font = police;
        texte.text = TexteLettre;
        texte.fontSize = 0.085f;
        texte.color = new Color(0.16f, 0.08f, 0.04f);
        texte.alignment = TextAlignmentOptions.TopLeft;
        texte.textWrappingMode = TextWrappingModes.Normal;
        texte.rectTransform.sizeDelta = new Vector2(0.128f, 0.18f);
        if (bougie != null) { bougie.texteLettre = texte; bougie.lettre = lettre; }

        // --- Boîte d'allumettes (cachée jusqu'à la fin), à deux mains ---
        var boiteGo = new GameObject("Boîte d'allumettes");
        boiteGo.transform.SetParent(g, false);
        boiteGo.transform.position = dessus + new Vector3(0.09f, 0.01f, -0.2f);
        boiteGo.transform.rotation = Quaternion.Euler(0f, 25f, 0f);
        var t = boiteGo.transform;
        var carton = MatLit("Boite_Carton", new Color(0.82f, 0.74f, 0.58f), null, 0.15f);
        var bois = MatLit("Boite_Bois", new Color(0.72f, 0.58f, 0.38f), null, 0.15f);
        // boîte un peu plus grande qu'une vraie (8 cm) : plus facile à viser et à frotter en VR
        Cube("Étui", t, Vector3.zero, new Vector3(0.08f, 0.02f, 0.052f), carton);
        Plaque("Étiquette", t, new Vector3(0f, 0.0101f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector2(0.077f, 0.05f), MatLit("Boite_Etiquette", Color.white, "Boite_Etiquette.png", 0.15f));
        var grattoir = MatLit("Boite_Grattoir", Color.white, "Boite_Grattoir.png", 0.05f);
        var g1 = Plaque("Grattoir avant", t, new Vector3(0f, 0f, -0.0262f), Quaternion.identity, new Vector2(0.077f, 0.017f), grattoir);
        var g2 = Plaque("Grattoir arrière", t, new Vector3(0f, 0f, 0.0262f), Quaternion.Euler(0f, 180f, 0f), new Vector2(0.077f, 0.017f), grattoir);
        Collider Grattoir(Transform plaque)
        {
            var c = plaque.gameObject.AddComponent<BoxCollider>();
            c.isTrigger = true; c.size = new Vector3(1f, 1.3f, 0.012f); c.center = new Vector3(0f, 0f, -0.004f); // fine couche devant le grattoir
            return c;
        }
        var grattoirs = new[] { Grattoir(g1), Grattoir(g2) };

        // tiroir qui dépasse : on l'attrape avec l'autre main pour sortir une allumette
        var tiroirGo = new GameObject("Tiroir (tirer une allumette)");
        tiroirGo.transform.SetParent(t, false);
        tiroirGo.transform.localPosition = new Vector3(0.024f, -0.001f, 0f);
        Cube("Tiroir", tiroirGo.transform, Vector3.zero, new Vector3(0.072f, 0.015f, 0.047f), bois);
        var rouge = MatLit("Tete_Allumette", new Color(0.55f, 0.08f, 0.05f), null, 0.3f);
        for (int i = 0; i < 7; i++)
            Sphere("Tête d'allumette", tiroirGo.transform, new Vector3(0.03f, 0.006f, -0.018f + i * 0.006f), 0.005f, rouge);
        var colTiroir = tiroirGo.AddComponent<BoxCollider>();
        colTiroir.center = new Vector3(0.03f, 0f, 0f);
        colTiroir.size = new Vector3(0.035f, 0.02f, 0.05f);
        var tiroir = tiroirGo.AddComponent<XRSimpleInteractable>();
        tiroir.colliders.Clear(); tiroir.colliders.Add(colTiroir);

        var col = boiteGo.AddComponent<BoxCollider>();
        col.center = new Vector3(-0.008f, 0f, 0f);
        col.size = new Vector3(0.066f, 0.022f, 0.056f);
        var rb = boiteGo.AddComponent<Rigidbody>();
        rb.mass = 0.05f; rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; // une petite boîte traversait le sol en tombant
        var grab = boiteGo.AddComponent<XRGrabInteractable>();
        grab.colliders.Clear(); grab.colliders.Add(col); // le tiroir a son propre interactable
        grab.movementType = XRBaseInteractable.MovementType.Kinematic;
        grab.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near;
        grab.throwOnDetach = false;
        boiteGo.AddComponent<LibererApresPrise>();

        // --- Allumette modèle (désactivée, copiée à chaque tirage) ---
        var am = new GameObject("Allumette (modèle)");
        am.transform.SetParent(g, false);
        am.transform.position = dessus + new Vector3(0.09f, 0.05f, -0.2f);
        var tige = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tige.name = "Tige";
        Object.DestroyImmediate(tige.GetComponent<Collider>());
        tige.transform.SetParent(am.transform, false);
        tige.transform.localPosition = new Vector3(0f, 0.03f, 0f);
        tige.transform.localScale = new Vector3(0.003f, 0.03f, 0.003f);
        tige.GetComponent<Renderer>().sharedMaterial = bois;
        var teteGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        teteGo.name = "Tête";
        Object.DestroyImmediate(teteGo.GetComponent<Collider>());
        teteGo.transform.SetParent(am.transform, false);
        teteGo.transform.localPosition = new Vector3(0f, 0.061f, 0f);
        teteGo.transform.localScale = new Vector3(0.0055f, 0.007f, 0.0055f);
        teteGo.GetComponent<Renderer>().sharedMaterial = rouge;
        var flammeAllumette = Flamme(am.transform, new Vector3(0f, 0.072f, 0f), new Vector3(0.009f, 0.02f, 0.009f), feu);
        var lumAllumette = Lumiere(am.transform, new Vector3(0f, 0.08f, 0f), 0.4f, 1.2f);
        var capsule = am.AddComponent<CapsuleCollider>();
        capsule.center = new Vector3(0f, 0.032f, 0f); capsule.height = 0.065f; capsule.radius = 0.006f;
        var rbA = am.AddComponent<Rigidbody>();
        rbA.mass = 0.01f; rbA.interpolation = RigidbodyInterpolation.Interpolate;
        rbA.isKinematic = true; // tenue en main ; lâchée, elle tombe (LibererApresPrise)
        rbA.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        var grabA = am.AddComponent<XRGrabInteractable>();
        var prisePied = new GameObject("Prise").transform;
        prisePied.SetParent(am.transform, false);
        prisePied.localPosition = new Vector3(0f, 0.012f, 0f);
        prisePied.localRotation = Quaternion.Euler(-60f, 0f, 0f); // tenue entre les doigts, tête vers l'avant
        grabA.attachTransform = prisePied;
        grabA.movementType = XRBaseInteractable.MovementType.Kinematic;
        grabA.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near;
        grabA.throwOnDetach = false;
        am.AddComponent<LibererApresPrise>();
        var allumette = am.AddComponent<Allumette>();
        allumette.tete = teteGo.transform;
        allumette.rendTete = teteGo.GetComponent<Renderer>();
        allumette.teteNoircie = MatLit("Tete_Noircie", new Color(0.1f, 0.06f, 0.04f), null, 0.2f);
        allumette.flamme = flammeAllumette;
        allumette.lumiere = lumAllumette;
        allumette.sonCraquement = Source(am, "Craquement", 0.7f);
        allumette.sonFrottement = Source(am, "Frottement", 0.5f);
        am.SetActive(false);

        var boite = boiteGo.AddComponent<BoiteAllumettes>();
        boite.tiroir = tiroir;
        boite.grattoirs = grattoirs;
        boite.modele = allumette;
        boite.bougie = bougie;
        boite.sonTirer = Source(boiteGo, "Frottement", 0.25f);

        if (revel != null)
        {
            revel.boite = boite;
            revel.bougieFinale = bougie;
            var souffle = new GameObject("Son : souffle de l'esprit");
            souffle.transform.SetParent(g, false);
            revel.sonSouffle = souffle.AddComponent<AudioSource>();
            revel.sonSouffle.playOnAwake = false; revel.sonSouffle.spatialBlend = 0f; revel.sonSouffle.volume = 0.9f;
            revel.sonSouffle.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Sons}/Souffle.wav");
        }
        Debug.Log("[Salle 3] Mission finale posée sur le coffre (bougie, lettre anonyme, allumettes).");
    }

    /// <summary>
    /// Carnet de Koch ouvert sur la table du labo : un croquis des bacilles (rouges sur fond bleu).
    /// Après avoir fait la mise au point au microscope, le joueur le regarde quelques secondes :
    /// il comprend que c'est la même chose, et l'énigme est résolue (pas de texte, la cloche sonne).
    /// </summary>
    public static GameObject PoserCarnetKoch(Transform parent, Vector3 position, float angle)
    {
        // même vrai livre ouvert que le registre (« Book Open », CC BY), avec ses pages refaites :
        // notes de Koch à gauche, croquis des bacilles rouges sur fond bleu à droite (Modeles/Finale/Registre_Koch_Couleur.png)
        var racineGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        racineGo.name = "Carnet de Koch (ouvert)";
        Object.DestroyImmediate(racineGo.GetComponent<Collider>());
        racineGo.GetComponent<Renderer>().enabled = false;
        var racine = racineGo.transform;
        racine.SetParent(parent, false);
        racine.position = position;
        racine.rotation = Quaternion.Euler(0f, angle, 0f);
        racine.localScale = new Vector3(0.26f, 0.03f, 0.34f); // place libre entre l'encrier et le flacon
        var mat = AssetDatabase.LoadAssetAtPath<Material>($"{Dossier}/Koch_Livre.mat");
        if (mat == null) { mat = new Material(ModelesSketchfab.MatPBR("Registre", "Registre", false)); AssetDatabase.CreateAsset(mat, $"{Dossier}/Koch_Livre.mat"); }
        mat.CopyPropertiesFromMaterial(ModelesSketchfab.MatPBR("Registre", "Registre", false));
        mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/Registre_Koch_Couleur.png"));
        EditorUtility.SetDirty(mat);
        ModelesSketchfab.Poser(racine, "Registre", new[] { mat }, new Vector3(0.26f, 0.1f, 0.34f), new Vector3(-90f, 0f, 0f),
            ModelesSketchfab.Ancrage.Bas, new Vector3(0f, 0f, 0f));
        racine = racineGo.transform;
        var col = racineGo.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.5f, 0f); col.size = new Vector3(1f, 2f, 1f);
        racineGo.AddComponent<XRSimpleInteractable>();
        var ind = racineGo.AddComponent<IndiceObjet>();
        ind.idCarnet = "vampire_bacilles_vus";
        ind.phrase = ""; // pas de texte : le joueur compare le croquis à ce qu'il vient de voir
        ind.parRegard = true;
        ind.prerequis = new[] { "vampire_microscope_net" };
        ind.tempsRegard = 2.5f; ind.distanceRegard = 1.1f; ind.angleRegard = 30f;
        ind.sonTrouve = racineGo.AddComponent<AudioSource>();
        ind.sonTrouve.playOnAwake = false; ind.sonTrouve.volume = 0.6f; ind.sonTrouve.spatialBlend = 1f;
        ind.sonTrouve.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Sons}/PageTourne.mp3");
        return racineGo;
    }

    static GameObject Flamme(Transform parent, Vector3 pos, Vector3 taille, Material feu)
    {
        var f = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        f.name = "Flamme";
        Object.DestroyImmediate(f.GetComponent<Collider>());
        f.transform.SetParent(parent, false);
        f.transform.localPosition = pos;
        f.transform.localScale = taille;
        var r = f.GetComponent<Renderer>();
        if (feu != null) r.sharedMaterial = feu;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        f.AddComponent<FlammeBougie>();
        f.AddComponent<LumiereLibre>();
        f.SetActive(false);
        return f;
    }

    static Light Lumiere(Transform parent, Vector3 pos, float intensite, float portee)
    {
        var go = new GameObject("Lumière");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.AddComponent<LumiereLibre>();
        var l = go.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, 0.62f, 0.3f); l.intensity = intensite; l.range = portee;
        l.shadows = LightShadows.None; l.enabled = false;
        return l;
    }

    static AudioSource Source(GameObject go, string son, float volume)
    {
        var a = go.AddComponent<AudioSource>();
        a.playOnAwake = false; a.volume = volume; a.spatialBlend = 1f;
        a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 0.5f; a.maxDistance = 3f; a.dopplerLevel = 0f;
        a.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Sons}/{son}.wav");
        return a;
    }

    static void Cube(string nom, Transform parent, Vector3 pos, Vector3 taille, Material m)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.name = nom;
        Object.DestroyImmediate(c.GetComponent<Collider>());
        c.transform.SetParent(parent, false);
        c.transform.localPosition = pos; c.transform.localScale = taille;
        c.GetComponent<Renderer>().sharedMaterial = m;
    }

    static void Sphere(string nom, Transform parent, Vector3 pos, float d, Material m)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        c.name = nom;
        Object.DestroyImmediate(c.GetComponent<Collider>());
        c.transform.SetParent(parent, false);
        c.transform.localPosition = pos; c.transform.localScale = Vector3.one * d;
        c.GetComponent<Renderer>().sharedMaterial = m;
    }

    static Transform Plaque(string nom, Transform parent, Vector3 pos, Quaternion rot, Vector2 taille, Material m)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = nom;
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.transform.SetParent(parent, false);
        q.transform.localPosition = pos; q.transform.localRotation = rot; q.transform.localScale = new Vector3(taille.x, taille.y, 1f);
        q.GetComponent<Renderer>().sharedMaterial = m;
        return q.transform;
    }

    static Material MatLit(string nom, Color c, string texture, float lisse)
    {
        string chemin = $"{Dossier}/{nom}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, chemin); }
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", lisse);
        m.SetFloat("_Metallic", 0f);
        if (texture != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dossier}/{texture}"));
        EditorUtility.SetDirty(m);
        return m;
    }
}
