using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Salle 3 : décor de la mission finale, posé sur le coffre.
/// Une bougie éteinte, une lettre anonyme (l'encre n'apparaît qu'à la lumière de la bougie)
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

        // --- Bougie éteinte ---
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

        // --- Boîte d'allumettes (cachée jusqu'à la fin) ---
        var boiteGo = new GameObject("Boîte d'allumettes");
        boiteGo.transform.SetParent(g, false);
        boiteGo.transform.position = dessus + new Vector3(0.09f, 0.008f, -0.2f);
        boiteGo.transform.rotation = Quaternion.Euler(0f, 25f, 0f);
        var t = boiteGo.transform;
        var carton = MatLit("Boite_Carton", new Color(0.82f, 0.74f, 0.58f), null, 0.15f);
        var bois = MatLit("Boite_Bois", new Color(0.72f, 0.58f, 0.38f), null, 0.15f);
        Cube("Étui", t, Vector3.zero, new Vector3(0.056f, 0.016f, 0.037f), carton);
        Plaque("Étiquette", t, new Vector3(0f, 0.0081f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector2(0.054f, 0.035f), MatLit("Boite_Etiquette", Color.white, "Boite_Etiquette.png", 0.15f));
        var grattoir = MatLit("Boite_Grattoir", Color.white, "Boite_Grattoir.png", 0.05f);
        Plaque("Grattoir avant", t, new Vector3(0f, 0f, -0.0186f), Quaternion.identity, new Vector2(0.054f, 0.013f), grattoir);
        Plaque("Grattoir arrière", t, new Vector3(0f, 0f, 0.0186f), Quaternion.Euler(0f, 180f, 0f), new Vector2(0.054f, 0.013f), grattoir);
        Cube("Tiroir", t, new Vector3(0.016f, -0.001f, 0f), new Vector3(0.05f, 0.012f, 0.033f), bois);
        var rouge = MatLit("Tete_Allumette", new Color(0.55f, 0.08f, 0.05f), null, 0.3f);
        for (int i = 0; i < 6; i++)
            Sphere("Tête d'allumette", t, new Vector3(0.039f, 0.004f, -0.0125f + i * 0.005f), 0.004f, rouge);

        // allumette craquée, tenue au bout de la boîte
        var allumette = new GameObject("Allumette craquée").transform;
        allumette.SetParent(t, false);
        allumette.localPosition = new Vector3(0.045f, 0.006f, 0f);
        allumette.localRotation = Quaternion.Euler(0f, 0f, 20f);
        var tige = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tige.name = "Tige";
        Object.DestroyImmediate(tige.GetComponent<Collider>());
        tige.transform.SetParent(allumette, false);
        tige.transform.localPosition = new Vector3(0.022f, 0f, 0f);
        tige.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        tige.transform.localScale = new Vector3(0.0026f, 0.022f, 0.0026f);
        tige.GetComponent<Renderer>().sharedMaterial = bois;
        Sphere("Tête noircie", allumette, new Vector3(0.045f, 0f, 0f), 0.0045f, MatLit("Tete_Noircie", new Color(0.1f, 0.06f, 0.04f), null, 0.2f));
        var flammeAllumette = Flamme(allumette, new Vector3(0.05f, 0.008f, 0f), new Vector3(0.009f, 0.02f, 0.009f), feu);
        flammeAllumette.transform.rotation = Quaternion.identity; // une flamme monte toujours
        var lumAllumette = Lumiere(flammeAllumette.transform.parent, new Vector3(0.05f, 0.02f, 0f), 0.35f, 1.1f);

        var col = boiteGo.AddComponent<BoxCollider>();
        col.center = new Vector3(0.008f, 0f, 0f);
        col.size = new Vector3(0.075f, 0.02f, 0.04f);
        var rb = boiteGo.AddComponent<Rigidbody>();
        rb.mass = 0.05f; rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var grab = boiteGo.AddComponent<XRGrabInteractable>();
        grab.movementType = XRBaseInteractable.MovementType.Kinematic;
        grab.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near;
        grab.throwOnDetach = false;
        boiteGo.AddComponent<LibererApresPrise>();
        var boite = boiteGo.AddComponent<BoiteAllumettes>();
        boite.allumette = allumette.gameObject;
        boite.flamme = flammeAllumette;
        boite.lumiere = lumAllumette;
        boite.bougie = bougie;
        boite.sonCraquement = Source(boiteGo, "Craquement", 0.7f);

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

    static void Plaque(string nom, Transform parent, Vector3 pos, Quaternion rot, Vector2 taille, Material m)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = nom;
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.transform.SetParent(parent, false);
        q.transform.localPosition = pos; q.transform.localRotation = rot; q.transform.localScale = new Vector3(taille.x, taille.y, 1f);
        q.GetComponent<Renderer>().sharedMaterial = m;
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
