using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Salle 3 : génère la greybox de la crypte (cubes gris + lumières) dans la scène Salle3_Vampire.
/// Menu : Désillusion > Salle 3 : générer la greybox de la crypte.
/// Relancer le menu remplace l'ancienne greybox (objet « Greybox crypte »).
/// Repères : la zone de jeu réelle 3 x 3 m est centrée sur (0, 0, 0). Nord = +Z, porte au sud (-Z).
/// Couleurs : gris = décor, ambre = objet interactif, cyan = objet réel dans la pièce (support imprimé 3D).
/// </summary>
public static class GreyboxCrypte
{
    const string ScenePath = "Assets/Salle3_Vampire/Scenes/Salle3_Vampire.unity";
    const string MatDir = "Assets/Salle3_Vampire/Materiaux/Greybox";

    static Material pierre, bois, interactif, reel, drap, verre, nuit;

    [MenuItem("Désillusion/Salle 3 : générer la greybox de la crypte")]
    static void Generer()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath);

        var ancien = GameObject.Find("Greybox crypte");
        if (ancien != null) Object.DestroyImmediate(ancien);

        CreerMateriaux();
        int calqueLoupe = AssurerCalque(Loupe.NomCalque, 8);
        var root = new GameObject("Greybox crypte").transform;

        // Pièce : intérieur 3,2 x 3,2 m, hauteur 2,6 m, porte de 1 m au sud
        var murs = Groupe("Murs", root);
        Cube("Sol pierre", murs, new Vector3(0, -0.05f, 0), new Vector3(3.6f, 0.1f, 3.6f), pierre);
        Cube("Plafond", murs, new Vector3(0, 2.65f, 0), new Vector3(3.6f, 0.1f, 3.6f), pierre);
        Cube("Mur nord (bas)", murs, new Vector3(0, 0.75f, 1.7f), new Vector3(3.6f, 1.5f, 0.2f), pierre);
        Cube("Mur nord (gauche fenêtre)", murs, new Vector3(-1.1f, 2.05f, 1.7f), new Vector3(1.4f, 1.1f, 0.2f), pierre);
        Cube("Mur nord (droite fenêtre)", murs, new Vector3(1.1f, 2.05f, 1.7f), new Vector3(1.4f, 1.1f, 0.2f), pierre);
        Cube("Mur nord (haut)", murs, new Vector3(0, 2.5f, 1.7f), new Vector3(0.8f, 0.2f, 0.2f), pierre);
        Cube("Ciel de nuit (fenêtre)", murs, new Vector3(0, 2.05f, 1.82f), new Vector3(0.8f, 0.7f, 0.02f), nuit, false);
        Cube("Mur ouest", murs, new Vector3(-1.7f, 1.3f, 0), new Vector3(0.2f, 2.6f, 3.6f), pierre);
        Cube("Mur est", murs, new Vector3(1.7f, 1.3f, 0), new Vector3(0.2f, 2.6f, 3.6f), pierre);
        Cube("Mur sud (gauche porte)", murs, new Vector3(-1.15f, 1.3f, -1.7f), new Vector3(1.3f, 2.6f, 0.2f), pierre);
        Cube("Mur sud (droite porte)", murs, new Vector3(1.15f, 1.3f, -1.7f), new Vector3(1.3f, 2.6f, 0.2f), pierre);
        Cube("Mur sud (linteau)", murs, new Vector3(0, 2.4f, -1.7f), new Vector3(1f, 0.4f, 0.2f), pierre);
        Cube("Croix (relief)", murs, new Vector3(0.75f, 1.9f, 1.58f), new Vector3(0.08f, 0.45f, 0.04f), pierre);
        Cube("Croix (barre)", murs, new Vector3(0.75f, 2f, 1.58f), new Vector3(0.28f, 0.08f, 0.04f), pierre);
        Cube("Porte entrouverte", murs, new Vector3(-0.35f, 1.1f, -1.95f), new Vector3(0.9f, 2.2f, 0.06f), bois)
            .transform.rotation = Quaternion.Euler(0, -35f, 0);

        // 1. Cercueil au nord, sur tréteaux, couvercle appuyé derrière
        var cercueil = Groupe("1 Cercueil (illusion + loupe)", root);
        Cube("Tréteau gauche", cercueil, new Vector3(-0.7f, 0.25f, 1f), new Vector3(0.1f, 0.5f, 0.6f), bois);
        Cube("Tréteau droit", cercueil, new Vector3(0.7f, 0.25f, 1f), new Vector3(0.1f, 0.5f, 0.6f), bois);
        Cube("Caisse", cercueil, new Vector3(0, 0.62f, 1f), new Vector3(1.9f, 0.25f, 0.6f), bois);
        var corpsDrap = Cube("Corps sous drap", cercueil, new Vector3(0, 0.8f, 1f), new Vector3(1.6f, 0.14f, 0.42f), drap);
        Cube("Couvercle appuyé", cercueil, new Vector3(1.05f, 1f, 1.45f), new Vector3(0.65f, 1.9f, 0.06f), bois)
            .transform.rotation = Quaternion.Euler(-12f, 0, 0);
        Cube("Sacoche du médecin (loupe)", cercueil, new Vector3(-0.45f, 0.12f, 0.35f), new Vector3(0.35f, 0.24f, 0.2f), interactif);
        // Silhouette du vampire (provisoire : forme translucide derrière le cercueil)
        var silhouette = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        silhouette.name = "Silhouette du vampire (brume)";
        Object.DestroyImmediate(silhouette.GetComponent<Collider>());
        silhouette.transform.SetParent(cercueil, false);
        silhouette.transform.localPosition = new Vector3(0, 1.25f, 1.45f);
        silhouette.transform.localScale = new Vector3(0.45f, 0.75f, 0.25f);
        var matSil = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/GB_Silhouette.mat");
        if (matSil == null)
        {
            matSil = new Material(Shader.Find("Sprites/Default"));
            AssetDatabase.CreateAsset(matSil, $"{MatDir}/GB_Silhouette.mat");
        }
        matSil.color = new Color(0.6f, 0.7f, 0.9f, 0.3f);
        silhouette.GetComponent<Renderer>().sharedMaterial = matSil;

        // Loupe posée sur la sacoche, attrapable
        var loupeGo = new GameObject("Loupe (attrapable)");
        loupeGo.transform.SetParent(cercueil, false);
        loupeGo.transform.localPosition = new Vector3(-0.45f, 0.27f, 0.35f);
        loupeGo.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        var manche = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        manche.name = "Manche";
        manche.transform.SetParent(loupeGo.transform, false);
        manche.transform.localScale = new Vector3(0.025f, 0.06f, 0.025f);
        manche.GetComponent<Renderer>().sharedMaterial = bois;
        var verreGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        verreGo.name = "Verre";
        verreGo.transform.SetParent(loupeGo.transform, false);
        verreGo.transform.localPosition = new Vector3(0, 0.1f, 0);
        verreGo.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        verreGo.transform.localScale = new Vector3(0.09f, 0.005f, 0.09f);
        verreGo.GetComponent<Renderer>().sharedMaterial = interactif;
        var rbLoupe = loupeGo.AddComponent<Rigidbody>();
        rbLoupe.mass = 0.3f;
        rbLoupe.interpolation = RigidbodyInterpolation.Interpolate;
        var grabLoupe = loupeGo.AddComponent<XRGrabInteractable>();
        grabLoupe.attachTransform = manche.transform;
        grabLoupe.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        grabLoupe.throwOnDetach = false;
        var loupe = loupeGo.AddComponent<Loupe>();
        loupe.verre = verreGo.transform;
        loupe.materiauImage = MatImageLoupe();

        // 3 signes à examiner sur le corps
        var enquete = cercueil.gameObject.AddComponent<EnqueteCorps>();
        enquete.signes = new[]
        {
            Signe("Signe : bouche", cercueil, new Vector3(-0.7f, 0.874f, 1f), "vampire_signe_bouche", "Du sang à la bouche ?"),
            Signe("Signe : ventre", cercueil, new Vector3(0f, 0.874f, 1f), "vampire_signe_ventre", "Le ventre est gonflé ?"),
            Signe("Signe : mains", cercueil, new Vector3(0.35f, 0.874f, 0.82f), "vampire_signe_ongles", "Les ongles ont poussé ?"),
        };
        // Détails minuscules, visibles seulement à travers la loupe
        DetailsSigne(enquete.signes[0], calqueLoupe, Mat("Detail_Sang", new Color(0.35f, 0.02f, 0.02f)), 7, new Vector3(0.012f, 0.001f, 0.009f), 0.03f, 31);
        DetailsSigne(enquete.signes[1], calqueLoupe, Mat("Detail_Veines", new Color(0.25f, 0.12f, 0.3f)), 9, new Vector3(0.05f, 0.001f, 0.003f), 0.06f, 17);
        DetailsSigne(enquete.signes[2], calqueLoupe, Mat("Detail_Ongles", new Color(0.75f, 0.7f, 0.55f)), 5, new Vector3(0.006f, 0.003f, 0.028f), 0.025f, 5);

        // 2. Registre sur pupitre, à l'ouest
        var registre = Groupe("2 Registre et lettres", root);
        Cube("Pied du pupitre", registre, new Vector3(-1.3f, 0.55f, 0.1f), new Vector3(0.12f, 1.1f, 0.12f), bois);
        Cube("Plateau incliné", registre, new Vector3(-1.25f, 1.12f, 0.1f), new Vector3(0.45f, 0.04f, 0.55f), bois)
            .transform.rotation = Quaternion.Euler(0, 0, -20f);
        var livre = Cube("Registre", registre, new Vector3(-1.24f, 1.16f, 0.1f), new Vector3(0.32f, 0.03f, 0.42f), interactif);
        livre.transform.rotation = Quaternion.Euler(0, 0, -20f);
        var lettres = Cube("Lettres de la famille (apparaissent)", registre, new Vector3(-1.05f, 1.2f, 0.42f), new Vector3(0.18f, 0.01f, 0.24f), drap, false);
        lettres.transform.rotation = Quaternion.Euler(0, 15f, -20f);
        livre.AddComponent<XRSimpleInteractable>();
        var indRegistre = livre.AddComponent<IndiceObjet>();
        indRegistre.idCarnet = "vampire_registre";
        indRegistre.phrase = "Trois morts en deux ans.\nToux, amaigrissement.";
        indRegistre.aAfficher = lettres;

        // 3. Thermomètre au mur, près de la porte
        var froid = Groupe("3 Thermomètre", root);
        var thermo = Cube("Thermomètre", froid, new Vector3(-1.57f, 1.4f, -1.1f), new Vector3(0.04f, 0.3f, 0.06f), interactif);
        var rbThermo = thermo.AddComponent<Rigidbody>();
        rbThermo.isKinematic = true;
        rbThermo.mass = 0.2f;
        rbThermo.interpolation = RigidbodyInterpolation.Interpolate;
        var grabThermo = thermo.AddComponent<XRGrabInteractable>();
        grabThermo.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        grabThermo.throwOnDetach = false;
        var indThermo = thermo.AddComponent<IndiceObjet>();
        indThermo.idCarnet = "vampire_froid";
        indThermo.phrase = "-8 °C dans la crypte.";
        indThermo.libererApresPrise = true;

        // 4. Table de labo à l'est, microscope = support réel imprimé en 3D
        var labo = Groupe("4 Laboratoire", root);
        Cube("Plateau de table", labo, new Vector3(1.25f, 0.8f, 0.1f), new Vector3(0.6f, 0.05f, 1.3f), bois);
        foreach (var p in new[] { new Vector3(1.0f, 0.39f, -0.5f), new Vector3(1.5f, 0.39f, -0.5f), new Vector3(1.0f, 0.39f, 0.7f), new Vector3(1.5f, 0.39f, 0.7f) })
            Cube("Pied", labo, p, new Vector3(0.06f, 0.78f, 0.06f), bois);
        Cube("Microscope (support réel)", labo, new Vector3(1.3f, 1.0f, 0.25f), new Vector3(0.18f, 0.35f, 0.25f), reel);
        // Mouchoir du frère malade + lame : on frotte l'un sur l'autre
        var mouchoir = Cube("Mouchoir (frère malade)", labo, new Vector3(1.1f, 0.84f, -0.25f), new Vector3(0.16f, 0.015f, 0.16f), interactif);
        Attrapable(mouchoir, 0.05f);
        var lame = Cube("Lame de verre", labo, new Vector3(1.1f, 0.835f, -0.02f), new Vector3(0.03f, 0.006f, 0.08f), verre);
        Attrapable(lame, 0.02f);
        var lameComp = lame.AddComponent<LameMicroscope>();
        lameComp.mouchoir = mouchoir.transform;
        AccessoiresSalle3.Mouchoir(mouchoir);
        AccessoiresSalle3.Lame(lame, lameComp);

        // Platine du microscope : accepte la lame préparée
        var platine = new GameObject("Platine (pose de la lame)");
        platine.transform.SetParent(labo, false);
        platine.transform.position = new Vector3(1.16f, 0.95f, 0.25f);
        var zonePlatine = platine.AddComponent<SphereCollider>();
        zonePlatine.isTrigger = true;
        zonePlatine.radius = 0.07f;
        var socket = platine.AddComponent<SocketMicroscope>();

        // Oculaire (on y approche la tête) et molette de mise au point
        var oculaire = new GameObject("Oculaire");
        oculaire.transform.SetParent(labo, false);
        oculaire.transform.position = new Vector3(1.25f, 1.22f, 0.25f);
        var molette = new GameObject("Molette de mise au point");
        molette.transform.SetParent(labo, false);
        molette.transform.position = new Vector3(1.3f, 0.98f, 0.09f);
        var colMolette = molette.AddComponent<SphereCollider>();
        colMolette.radius = 0.05f;
        var visuelMolette = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        visuelMolette.name = "Visuel molette";
        Object.DestroyImmediate(visuelMolette.GetComponent<Collider>());
        visuelMolette.transform.SetParent(molette.transform, false);
        visuelMolette.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        visuelMolette.transform.localScale = new Vector3(0.06f, 0.01f, 0.06f);
        visuelMolette.GetComponent<Renderer>().sharedMaterial = interactif;
        var pivotMolette = new GameObject("Rotation").transform;
        pivotMolette.SetParent(molette.transform, false);
        visuelMolette.transform.SetParent(pivotMolette, true);
        molette.AddComponent<XRSimpleInteractable>();
        var compMolette = molette.AddComponent<MoletteMiseAuPoint>();
        compMolette.visuel = pivotMolette;
        var vueMicro = labo.gameObject.AddComponent<VueMicroscope>();
        vueMicro.platine = socket;
        vueMicro.molette = compMolette;
        vueMicro.oculaire = oculaire.transform;
        Cube("Flacon de colorant", labo, new Vector3(1.4f, 0.9f, -0.3f), new Vector3(0.06f, 0.14f, 0.06f), interactif);
        Cube("Journal de Koch", labo, new Vector3(1.2f, 0.835f, 0.6f), new Vector3(0.3f, 0.02f, 0.4f), interactif);
        var bougie = Cube("Bougie", labo, new Vector3(1.45f, 0.88f, 0.55f), new Vector3(0.04f, 0.12f, 0.04f), drap);
        var lumBougie = Lumiere("Lumière bougie", bougie.transform, new Vector3(0, 0.6f, 0), new Color(1f, 0.62f, 0.3f), 0.6f, 2.5f);

        // Fin de l'enquête : la table de labo s'éclaire
        var spot = new GameObject("Lumière labo (fin d'enquête)");
        spot.transform.SetParent(labo, false);
        spot.transform.position = new Vector3(1.2f, 2.3f, 0.1f);
        spot.transform.rotation = Quaternion.Euler(90f, 0, 0);
        var ls = spot.AddComponent<Light>();
        ls.type = LightType.Spot; ls.spotAngle = 50f; ls.range = 3f; ls.intensity = 2.5f;
        ls.color = new Color(1f, 0.85f, 0.6f); ls.shadows = LightShadows.None;
        var enqueteCrypte = root.gameObject.AddComponent<EnqueteCrypte>();
        enqueteCrypte.aActiver = spot;

        // 1bis. Illusion : silhouette du coin de l'œil, drap qui respire, bougie qui vacille
        var illusion = cercueil.gameObject.AddComponent<IllusionCrypte>();
        illusion.silhouette = silhouette.GetComponent<Renderer>();
        illusion.drap = corpsDrap.transform;
        illusion.bougie = lumBougie;
        var points = new[] { new Vector3(0, 1.25f, 1.45f), new Vector3(1.3f, 1.2f, 1.35f), new Vector3(-1.2f, 1.2f, -0.6f), new Vector3(0.9f, 1.2f, -1.2f) };
        illusion.apparitions = new Transform[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            var a = new GameObject("[repère] Apparition silhouette " + (i + 1)).transform;
            a.SetParent(cercueil, false);
            a.position = points[i];
            illusion.apparitions[i] = a;
        }

        // 5. Tableau des signes : poser chaque carte d'explication sur le bon signe
        var tableau = Groupe("5 Tableau des signes (3 cartes)", root);
        Cube("Tableau", tableau, new Vector3(-1.57f, 1.45f, 1.05f), new Vector3(0.04f, 0.75f, 0.95f), bois);
        string[] ids = { "bouche", "ventre", "ongles" };
        string[] signes = { "Sang à la bouche", "Ventre gonflé", "Ongles longs" };
        string[] explications = { "Liquides de\ndécomposition", "Gaz de\ndécomposition", "La peau se rétracte\nen séchant" };
        var emplacements = new SocketCarte[3];
        for (int i = 0; i < 3; i++)
        {
            float y = 1.7f - i * 0.25f;
            Texte("Signe " + signes[i], tableau, new Vector3(-1.54f, y, 1.32f), signes[i], 0.35f);
            Cube("Emplacement " + ids[i], tableau, new Vector3(-1.545f, y, 0.95f), new Vector3(0.01f, 0.13f, 0.2f), drap, false);
            var slot = new GameObject("Socket " + ids[i]);
            slot.transform.SetParent(tableau, false);
            slot.transform.position = new Vector3(-1.53f, y, 0.95f);
            slot.transform.rotation = Quaternion.Euler(0, 0, 90f);
            var bc = slot.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(0.18f, 0.1f, 0.24f);
            var sc = slot.AddComponent<SocketCarte>();
            sc.idSigneAttendu = ids[i];
            emplacements[i] = sc;
        }

        // Rebord sous le tableau, où apparaissent les cartes (dans le désordre)
        Cube("Rebord", tableau, new Vector3(-1.45f, 0.95f, 1.05f), new Vector3(0.22f, 0.04f, 0.95f), bois);
        var cartes = Groupe("Cartes d'explication", tableau);
        int[] ordre = { 2, 0, 1 };
        for (int k = 0; k < 3; k++)
        {
            int i = ordre[k];
            var carte = new GameObject("Carte : " + ids[i]);
            carte.transform.SetParent(cartes, false);
            carte.transform.position = new Vector3(-1.43f, 0.985f, 0.75f + k * 0.3f);
            Cube("Papier", carte.transform, Vector3.zero, new Vector3(0.12f, 0.006f, 0.18f), drap);
            var t = Texte("Texte", carte.transform, new Vector3(-1.43f, 0.99f, 0.75f + k * 0.3f), explications[i], 0.22f);
            t.transform.rotation = Quaternion.Euler(90f, -90f, 0);
            Attrapable(carte, 0.03f);
            carte.AddComponent<CarteExplication>().idSigne = ids[i];
        }

        // Révélation et sortie
        var revel = root.gameObject.AddComponent<RevelationCrypte>();
        revel.cartes = cartes.gameObject;
        revel.emplacements = emplacements;
        revel.silhouette = silhouette.GetComponent<Renderer>();
        revel.corps = corpsDrap.GetComponent<Renderer>();
        var phrase = new GameObject("Position phrase du père");
        phrase.transform.SetParent(root, false);
        phrase.transform.position = new Vector3(0, 1.6f, 1.3f);
        revel.positionPhrase = phrase.transform;

        // Lanterne : premier objet ramassé, au départ du joueur
        // Lanterne : premier objet ramassé, au départ du joueur. Le corps se balance sous l'anse.
        var lanterne = new GameObject("Lanterne (à ramasser)");
        lanterne.transform.SetParent(root, false);
        lanterne.transform.localPosition = new Vector3(0.35f, 0f, -0.45f);
        var boite = lanterne.AddComponent<BoxCollider>();
        boite.size = new Vector3(0.15f, 0.3f, 0.15f);
        boite.center = new Vector3(0, 0.15f, 0);
        var pivotLanterne = new GameObject("Pivot (anse)").transform;
        pivotLanterne.SetParent(lanterne.transform, false);
        pivotLanterne.localPosition = new Vector3(0, 0.3f, 0);
        var corpsLanterne = Cube("Corps", pivotLanterne, new Vector3(0, -0.16f, 0), new Vector3(0.15f, 0.25f, 0.15f), interactif, false);
        Cube("Anse", pivotLanterne, new Vector3(0, -0.015f, 0), new Vector3(0.1f, 0.03f, 0.02f), bois, false);
        var lumLanterne = new GameObject("Lumière lanterne");
        lumLanterne.transform.SetParent(corpsLanterne.transform.parent, false);
        lumLanterne.transform.localPosition = new Vector3(0, -0.15f, 0);
        var ll = lumLanterne.AddComponent<Light>();
        ll.type = LightType.Point; ll.color = new Color(1f, 0.7f, 0.35f); ll.intensity = 1.2f; ll.range = 4f; ll.shadows = LightShadows.None;
        var rb = lanterne.AddComponent<Rigidbody>();
        rb.mass = 1.5f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var prise = new GameObject("Prise (anse)").transform;
        prise.SetParent(lanterne.transform, false);
        prise.localPosition = new Vector3(0, 0.3f, 0);
        var grab = lanterne.AddComponent<XRGrabInteractable>();
        grab.attachTransform = prise;
        grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        grab.throwOnDetach = false;
        grab.useDynamicAttach = false;
        lanterne.AddComponent<BalancementLanterne>().pivot = pivotLanterne;

        // Brume et neige : simples repères pour plus tard
        Marqueur("Neige qui entre par la porte (particules)", root, new Vector3(0, 0.1f, -1.4f));
        Marqueur("Brume au sol (particules)", root, new Vector3(0, 0.05f, 0.4f));

        // Ambiance : nuit d'hiver, lumière lunaire froide par la fenêtre
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional)
            {
                l.color = new Color(0.55f, 0.65f, 0.9f);
                l.intensity = 0.15f;
                l.transform.rotation = Quaternion.Euler(35f, 180f, 0);
            }
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.05f, 0.06f, 0.09f);
        RenderSettings.skybox = null;
        var joueurCam = GameObject.Find("Joueur VR");
        if (joueurCam != null)
            foreach (var cam in joueurCam.GetComponentsInChildren<Camera>(true))
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.02f, 0.03f, 0.06f);
            }

        // Joueur au point de départ J
        var joueur = GameObject.Find("Joueur VR");
        if (joueur != null) joueur.transform.position = new Vector3(0, 0, -0.6f);
        if (joueur != null && joueur.GetComponent<ReglagesJoueur>() == null) joueur.AddComponent<ReglagesJoueur>();

        // Portail près de la porte pour les tests (la vraie sortie se fera par la vue du microscope)
        var portail = Object.FindFirstObjectByType<PortailSalle>();
        if (portail != null) portail.transform.position = new Vector3(0, 0.01f, -1.35f);

        // Arrivée (fondu depuis le noir + intro), aide progressive et son d'ambiance
        var aide = root.gameObject.AddComponent<AideSalle3>();
        aide.etapes = new[]
        {
            new AideSalle3.Etape { nom = "Examiner le corps", idTermine = "vampire_corps_examine", cibles = new[] { loupeGo },
                aideVague = "Le médecin n'est pas venu les mains vides.\nSa sacoche est restée près du cercueil.",
                aideClaire = "Prends la loupe et regarde de près\nla bouche, le ventre et les mains du corps." },
            new AideSalle3.Etape { nom = "Lire le registre", idTermine = "vampire_registre", cibles = new[] { livre },
                aideVague = "Quelqu'un a noté chaque mort de cette famille.",
                aideClaire = "Touche le registre posé sur le pupitre." },
            new AideSalle3.Etape { nom = "Le froid", idTermine = "vampire_froid", cibles = new[] { thermo },
                aideVague = "Pourquoi le corps est-il si bien conservé ?\nRegarde près de la porte.",
                aideClaire = "Prends le thermomètre accroché au mur, près de la porte." },
            new AideSalle3.Etape { nom = "Préparer la lame", idTermine = "vampire_lame_preparee", cibles = new[] { mouchoir, lame },
                aideVague = "Le frère tousse encore.\nSon mouchoir est resté sur la table.",
                aideClaire = "Frotte la lame de verre avec le mouchoir taché." },
            new AideSalle3.Etape { nom = "Poser la lame", idTermine = "vampire_lame_posee", cibles = new[] { platine },
                aideVague = "La lame est prête.\nIl faut un instrument pour voir plus petit.",
                aideClaire = "Pose la lame préparée sous le microscope." },
            new AideSalle3.Etape { nom = "Mise au point", idTermine = "vampire_bacilles_vus", cibles = new[] { molette },
                aideVague = "Approche ton œil de l'oculaire.",
                aideClaire = "Regarde dans l'oculaire et tourne la molette\njusqu'à ce que l'image soit nette." },
            new AideSalle3.Etape { nom = "Le tableau", idTermine = "vampire_revelation", cibles = new[] { tableau.gameObject },
                aideVague = "Chaque signe a une explication.\nLe tableau attend.",
                aideClaire = "Pose chaque carte sous le signe qu'elle explique :\nbouche, ventre, ongles." },
        };
        root.gameObject.AddComponent<ArriveeSalle3>().aide = aide;

        var vent = new GameObject("Son : vent par la porte");
        vent.transform.SetParent(root, false);
        vent.transform.localPosition = new Vector3(0, 1.3f, -1.6f);
        var sonVent = vent.AddComponent<AudioSource>();
        const string cheminVent = "Assets/Salle3_Vampire/Sons/Vent_provisoire.wav";
        AssetDatabase.ImportAsset(cheminVent);
        sonVent.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(cheminVent);
        if (sonVent.clip == null) Debug.LogWarning("[Salle 3] Son de vent introuvable : " + cheminVent);
        else Debug.Log("[Salle 3] Son de vent branché.");
        sonVent.loop = true;
        sonVent.playOnAwake = true;
        sonVent.volume = 0.45f;
        sonVent.spatialBlend = 0.8f;
        sonVent.rolloffMode = AudioRolloffMode.Linear;
        sonVent.minDistance = 1f;
        sonVent.maxDistance = 8f;

        HabillageCrypte.Appliquer(root);
        ModelesSketchfab.Appliquer(root);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Salle 3] Greybox de la crypte générée.");
    }

    static void CreerMateriaux()
    {
        if (!AssetDatabase.IsValidFolder(MatDir))
            AssetDatabase.CreateFolder("Assets/Salle3_Vampire/Materiaux", "Greybox");
        pierre = Mat("GB_Pierre", new Color(0.35f, 0.36f, 0.4f));
        bois = Mat("GB_Bois", new Color(0.32f, 0.24f, 0.18f));
        drap = Mat("GB_Drap", new Color(0.8f, 0.78f, 0.72f));
        interactif = Mat("GB_Interactif", new Color(0.95f, 0.65f, 0.2f));
        reel = Mat("GB_Reel", new Color(0.2f, 0.85f, 0.85f));
        verre = Mat("GB_Verre", new Color(0.75f, 0.85f, 0.9f));
        nuit = Mat("GB_CielNuit", new Color(0.04f, 0.07f, 0.16f));
        nuit.EnableKeyword("_EMISSION");
        nuit.SetColor("_EmissionColor", new Color(0.05f, 0.09f, 0.22f));
    }

    static Material Mat(string nom, Color c)
    {
        string path = $"{MatDir}/{nom}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_BaseColor", c);
        m.SetColor("_Color", c);
        EditorUtility.SetDirty(m);
        return m;
    }

    static TMPro.TextMeshPro Texte(string nom, Transform parent, Vector3 posMonde, string contenu, float taille)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        go.transform.position = posMonde;
        go.transform.rotation = Quaternion.LookRotation(Vector3.left);
        var t = go.AddComponent<TMPro.TextMeshPro>();
        t.text = contenu;
        t.fontSize = taille;
        t.alignment = TMPro.TextAlignmentOptions.Center;
        t.rectTransform.sizeDelta = new Vector2(0.4f, 0.12f);
        t.color = new Color(0.15f, 0.1f, 0.08f);
        return t;
    }

    static void Attrapable(GameObject go, float masse)
    {
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = masse;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var g = go.AddComponent<XRGrabInteractable>();
        g.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        g.throwOnDetach = false;
    }

    static IndiceLoupe Signe(string nom, Transform parent, Vector3 pos, string id, string phrase)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var i = go.AddComponent<IndiceLoupe>();
        i.idCarnet = id;
        i.phrase = phrase;
        return i;
    }

    /// <summary>Petits morceaux posés sur le drap autour du signe, sur le calque de la loupe.</summary>
    static void DetailsSigne(IndiceLoupe signe, int calque, Material m, int nombre, Vector3 taille, float etalement, int graine)
    {
        var etat = Random.state;
        Random.InitState(graine);
        var g = new GameObject("Détail (visible à la loupe)");
        g.transform.SetParent(signe.transform, false);
        for (int i = 0; i < nombre; i++)
        {
            var c = Cube("Morceau " + i, g.transform,
                new Vector3(Random.Range(-etalement, etalement), 0, Random.Range(-etalement, etalement)) * 1f,
                Vector3.Scale(taille, new Vector3(Random.Range(0.7f, 1.3f), 1, Random.Range(0.7f, 1.3f))), m, false);
            c.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 180f), 0);
            c.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        Random.state = etat;
        if (calque >= 0)
            foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = calque;
        signe.detail = g;
        // Un peu lumineux pour rester lisible dans la crypte sombre
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", m.GetColor("_BaseColor") * 0.6f);
    }

    static Material MatImageLoupe()
    {
        string path = $"{MatDir}/GB_ImageLoupe.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Crée le calque s'il n'existe pas (Project Settings > Tags and Layers). Renvoie son numéro.</summary>
    static int AssurerCalque(string nom, int place)
    {
        int existant = LayerMask.NameToLayer(nom);
        if (existant >= 0) return existant;
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tm.FindProperty("layers");
        var p = layers.GetArrayElementAtIndex(place);
        if (!string.IsNullOrEmpty(p.stringValue))
        {
            Debug.LogWarning($"[Salle 3] Le calque {place} est déjà pris par « {p.stringValue} », pas de calque Loupe.");
            return -1;
        }
        p.stringValue = nom;
        tm.ApplyModifiedProperties();
        return place;
    }

    static Transform Groupe(string nom, Transform parent)
    {
        var g = new GameObject(nom).transform;
        g.SetParent(parent, false);
        return g;
    }

    static GameObject Cube(string nom, Transform parent, Vector3 pos, Vector3 taille, Material m, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nom;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static void Marqueur(string nom, Transform parent, Vector3 pos)
    {
        var go = new GameObject("[repère] " + nom);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
    }

    static Light Lumiere(string nom, Transform parent, Vector3 posLocale, Color c, float intensite, float portee)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = posLocale;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensite;
        l.range = portee;
        l.shadows = LightShadows.None;
        return l;
    }
}
