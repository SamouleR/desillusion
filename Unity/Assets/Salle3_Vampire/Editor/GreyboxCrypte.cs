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

    static Material pierre, bois, interactif, verre, nuit;

    [MenuItem("Désillusion/Salle 3 : générer la greybox de la crypte")]
    static void Generer()
    {
        var modeleCorps = CorpsSalle3.Charger(out var collisionCorps);
        var modeleMicroscope = MicroscopeSalle3.Charger();
        if (modeleCorps == null || modeleMicroscope == null || !PetitsObjetsSalle3.SourcesDisponibles() ||
            !PapiersSalle3.SourcesDisponibles() || !EspritSalle3.SourcesDisponibles() || !TableauCartesSalle3.SourcesDisponibles() ||
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath);

        var ancien = GameObject.Find("Greybox crypte");
        if (ancien != null) Object.DestroyImmediate(ancien);

        CreerMateriaux();
        PoliceAncienne.Preparer();
        int calqueLoupe = AssurerCalque(Loupe.NomCalque, 8);
        var root = new GameObject("Greybox crypte").transform;

        // Pièce : intérieur 3,2 x 3,2 m, hauteur 2,6 m, porte de 1 m au sud
        var murs = Groupe("Murs", root);
        Cube("Sol pierre", murs, new Vector3(0, -0.05f, 0), new Vector3(3.6f, 0.1f, 3.6f), pierre);
        Cube("Plafond", murs, new Vector3(0, 2.65f, 0), new Vector3(3.6f, 0.1f, 3.6f), pierre);
        // Mur nord plein : la fenêtre gothique (modèle Sketchfab) est posée dessus, côté pièce
        // Mur nord avec une vraie ouverture de fenêtre (0,7 x 1 m) au-dessus du cercueil
        Cube("Mur nord (bas)", murs, new Vector3(0, 0.65f, 1.7f), new Vector3(3.6f, 1.3f, 0.2f), pierre);
        Cube("Mur nord (haut)", murs, new Vector3(0, 2.45f, 1.7f), new Vector3(3.6f, 0.3f, 0.2f), pierre);
        Cube("Mur nord (gauche)", murs, new Vector3(-1.075f, 1.8f, 1.7f), new Vector3(1.45f, 1f, 0.2f), pierre);
        Cube("Mur nord (droite)", murs, new Vector3(1.075f, 1.8f, 1.7f), new Vector3(1.45f, 1f, 0.2f), pierre);
        Cube("Mur ouest", murs, new Vector3(-1.7f, 1.3f, 0), new Vector3(0.2f, 2.6f, 3.6f), pierre);
        Cube("Mur est", murs, new Vector3(1.7f, 1.3f, 0), new Vector3(0.2f, 2.6f, 3.6f), pierre);
        Cube("Mur sud (gauche porte)", murs, new Vector3(-1.15f, 1.3f, -1.7f), new Vector3(1.3f, 2.6f, 0.2f), pierre);
        Cube("Mur sud (droite porte)", murs, new Vector3(1.15f, 1.3f, -1.7f), new Vector3(1.3f, 2.6f, 0.2f), pierre);
        Cube("Mur sud (linteau)", murs, new Vector3(0, 2.4f, -1.7f), new Vector3(1f, 0.4f, 0.2f), pierre);
        // (plus de porte en bois entrouverte : la grille en fer suffit, voir Escalier)

        // Derrière la porte : un escalier de pierre qui remonte vers la nuit (la crypte est sous terre).
        // La neige descend les marches et entre dans la crypte, une lueur de lune bleutée vient d'en haut.
        Escalier(murs);

        // 1. Cercueil au nord, sur tréteaux, couvercle appuyé derrière
        var cercueil = Groupe("1 Cercueil (illusion + loupe)", root);
        Cube("Tréteau gauche", cercueil, new Vector3(-0.7f, 0.25f, 1f), new Vector3(0.1f, 0.5f, 0.6f), bois);
        Cube("Tréteau droit", cercueil, new Vector3(0.7f, 0.25f, 1f), new Vector3(0.1f, 0.5f, 0.6f), bois);
        Cube("Caisse", cercueil, new Vector3(0, 0.62f, 1f), new Vector3(1.9f, 0.25f, 0.6f), bois);
        var corps = Groupe("Corps de Mercy Brown", cercueil);
        corps.localPosition = CercueilSalle3.FondInterieur;
        var renduCorps = CorpsSalle3.Poser(modeleCorps, collisionCorps, corps);
        Cube("Couvercle appuyé", cercueil, new Vector3(1.05f, 1f, 1.45f), new Vector3(0.65f, 1.9f, 0.06f), bois)
            .transform.rotation = Quaternion.Euler(-12f, 0, 0);
        // Loupe posée à côté de la sacoche, attrapable
        var loupeGo = new GameObject("Loupe (attrapable)");
        loupeGo.transform.SetParent(cercueil, false);
        loupeGo.transform.localPosition = new Vector3(-0.36f, 0.043f, 0.36f);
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
        // La lentille est mince : le volume de contact doit suivre son épaisseur.
        Object.DestroyImmediate(verreGo.GetComponent<Collider>());
        verreGo.AddComponent<BoxCollider>().size = new Vector3(1f, 2f, 1f);
        var rbLoupe = loupeGo.AddComponent<Rigidbody>();
        rbLoupe.mass = 0.3f;
        rbLoupe.interpolation = RigidbodyInterpolation.Interpolate;
        rbLoupe.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        rbLoupe.isKinematic = true; // rangée dans la sacoche : elle ne bouge pas avant d'être prise
        var grabLoupe = loupeGo.AddComponent<XRGrabInteractable>();
        grabLoupe.attachTransform = manche.transform;
        // Cinématique : la loupe suit la main sans être repoussée par le corps ou le cercueil (plus de tremblements)
        grabLoupe.movementType = XRBaseInteractable.MovementType.VelocityTracking; // physique : la loupe bute contre le corps au lieu de le traverser
        grabLoupe.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near; // prise au rayon : elle vient dans la main
        grabLoupe.throwOnDetach = false;
        loupeGo.AddComponent<LibererApresPrise>();
        var loupe = loupeGo.AddComponent<Loupe>();
        loupe.verre = verreGo.transform;
        loupe.materiauImage = MatImageLoupe();

        var enquete = cercueil.gameObject.AddComponent<EnqueteCorps>();
        enquete.signes = CorpsSalle3.PlacerSignes(corps, renduCorps, calqueLoupe,
            Mat("Detail_Sang", new Color(0.37f, 0.045f, 0.035f)),
            Mat("Detail_Veines", new Color(0.20f, 0.10f, 0.23f)),
            Mat("Detail_Ongles", new Color(0.65f, 0.58f, 0.43f)));

        // 2. Registre sur pupitre, à l'ouest
        var registre = Groupe("2 Registre et lettres", root);
        Cube("Pied du pupitre", registre, new Vector3(-1.3f, 0.55f, 0.1f), new Vector3(0.12f, 1.1f, 0.12f), bois);
        var plateauRegistre = Cube("Plateau incliné", registre, new Vector3(-1.25f, 1.12f, 0.015f),
            new Vector3(0.45f, 0.04f, 0.76f), bois).transform;
        plateauRegistre.rotation = Quaternion.Euler(0, 0, -20f);
        var livre = Cube("Registre", registre, new Vector3(-1.24f, 1.16f, 0.1f), new Vector3(0.32f, 0.03f, 0.42f), interactif);
        livre.transform.rotation = Quaternion.Euler(0, 0, -20f);
        var lettres = PapiersSalle3.PoserCourrier(registre, plateauRegistre);
        PapiersSalle3.PoserPlaque(murs);
        livre.AddComponent<XRSimpleInteractable>();
        var indRegistre = livre.AddComponent<IndiceObjet>();
        indRegistre.idCarnet = "vampire_registre";
        indRegistre.phrase = "Trois morts dans la même famille.\nToux, amaigrissement.";
        indRegistre.aAfficher = null; // les lettres sont visibles dès le début, posées à côté du registre
        // pas de clic : on reste devant le registre en le regardant, une fois le corps et le mouchoir examinés
        indRegistre.parRegard = true;
        indRegistre.prerequis = new[] { "vampire_corps_examine", "vampire_bacilles_vus" };
        indRegistre.tempsRegard = 3f; indRegistre.distanceRegard = 1.3f;
        indRegistre.sonTrouve = livre.AddComponent<AudioSource>();
        indRegistre.sonTrouve.playOnAwake = false; indRegistre.sonTrouve.volume = 0.7f; indRegistre.sonTrouve.spatialBlend = 1f;
        indRegistre.sonTrouve.clip = ChargerSon("PageTourne");
        // une fois lu, seule la phrase du registre part en pixels ; le livre reste jusqu'à la fin de la salle
        var dpRegistre = livre.AddComponent<DisparitionPixels>();
        dpRegistre.apres = "vampire_registre"; dpRegistre.delai = 6f;
        foreach (var lf in lettres.GetComponentsInChildren<LettreFamille>(true)) AjouterSon(lf.gameObject, "PapierPrise", 0.6f);

        // 3. Thermomètre vissé au mur sud, près de la porte (il ne se décroche pas : on le touche pour lire)
        var froid = Groupe("3 Thermomètre", root);
        // On le lit en s'approchant : la colonne rouge s'arrête à -8 °C sur l'échelle (pas de clic, pas de texte qui flotte)
        var thermo = ThermometreSalle3.Creer(froid, new Vector3(-1.05f, 1.45f, -1.594f), Vector3.forward, bois, verre);
        // lecture du thermomètre : pas de texte, un bruit de givre (et une voix off si Sons/Voix/06_Froid existe)
        var lecture = thermo.GetComponentInChildren<ThermometreLecture>();
        if (lecture != null)
        {
            lecture.sonLecture = thermo.AddComponent<AudioSource>();
            lecture.sonLecture.playOnAwake = false; lecture.sonLecture.volume = 0.8f; lecture.sonLecture.spatialBlend = 0.7f;
            lecture.sonLecture.clip = ChargerSon("Givre");
            var vf = ChargerVoix("06_Froid");
            if (vf != null) { lecture.voixOff = thermo.AddComponent<AudioSource>(); lecture.voixOff.playOnAwake = false; lecture.voixOff.spatialBlend = 0f; lecture.voixOff.clip = vf; }
        }

        // 4. Table de labo à l'est
        var labo = Groupe("4 Laboratoire", root);
        Cube("Plateau de table", labo, new Vector3(1.25f, 0.8f, 0.1f), new Vector3(0.6f, 0.05f, 1.3f), bois);
        foreach (var p in new[] { new Vector3(1.0f, 0.39f, -0.5f), new Vector3(1.5f, 0.39f, -0.5f), new Vector3(1.0f, 0.39f, 0.7f), new Vector3(1.5f, 0.39f, 0.7f) })
            Cube("Pied", labo, p, new Vector3(0.06f, 0.78f, 0.06f), bois);
        // Mouchoir du frère malade + lame : on frotte l'un sur l'autre
        var mouchoir = Cube("Mouchoir (frère malade)", labo, new Vector3(1.1f, 0.84f, -0.25f), new Vector3(0.16f, 0.015f, 0.16f), interactif);
        Attrapable(mouchoir, 0.05f);
        var lame = Cube("Lame de verre", labo, new Vector3(1.1f, 0.835f, -0.02f), new Vector3(0.03f, 0.006f, 0.08f), verre);
        Attrapable(lame, 0.02f);
        var lameComp = lame.AddComponent<LameMicroscope>();
        lameComp.mouchoir = mouchoir.transform;
        AccessoiresSalle3.Mouchoir(mouchoir);
        AccessoiresSalle3.Lame(lame, lameComp);
        // Mouchoir : silencieux. Lame : petit tintement seulement quand elle se cale sur la platine du microscope
        AjouterSon(lame, "VerreClink", 0.4f);
        var sonLame = lame.GetComponent<SonInteraction>();
        if (sonLame != null) sonLame.seulementSurSupport = true;

        var vueMicro = MicroscopeSalle3.Poser(modeleMicroscope, labo, new Vector3(1.14f, 0.825f, 0.25f));
        var bougeoir = PetitsObjetsSalle3.Appliquer(labo, cercueil);
        // carnet de Koch ouvert sur la table : après la mise au point, on le regarde et on comprend
        var koch = FinaleSalle3.PoserCarnetKoch(labo, new Vector3(1.36f, 0.827f, -0.12f), 180f);
        // les objets des énigmes restent jusqu'à la fin : toute la salle part en pixels d'un seul mouvement (FinPixels)
        PapiersSalle3.PoserFiche(labo);
        var lumBougie = Lumiere("Lumière bougie", bougeoir, new Vector3(0, 0.196f, 0),
            new Color(1f, 0.62f, 0.3f), 0.45f, 1.6f);
        vueMicro.platine.sonPose = ChargerSon("MicroscopeClic");
        // Sons du microscope : clic quand on regarde dans l'oculaire, tic à chaque cran de la molette
        if (vueMicro.oculaire != null)
        {
            vueMicro.sonRegard = SourceVoix(vueMicro.oculaire, 0.6f);
            vueMicro.sonRegard.clip = ChargerSon("MicroscopeClic");
            vueMicro.sonRegard.volume = 0.45f;
        }
        if (vueMicro.molette != null)
        {
            vueMicro.molette.sonCran = SourceVoix(vueMicro.molette.transform, 0.6f);
            vueMicro.molette.sonCran.clip = ChargerSon("MicroscopeCran");
            vueMicro.molette.sonCran.volume = 0.35f;
        }
        SonEnBoucle("Son : bougie", bougeoir, new Vector3(0, 0.19f, 0), "Bougie", 0.18f, 0.3f, 1.8f);

        // Fin de l'enquête : plus de spot qui s'allume (pas d'électricité en 1892), le carnet et les textes guident
        root.gameObject.AddComponent<EnqueteCrypte>();

        var illusion = EspritSalle3.Poser(cercueil, lumBougie, vueMicro);
        // premier « passage » de Mercy : on ne la voit pas, on l'entend gémir depuis le cercueil
        if (illusion != null)
        {
            var gem = new GameObject("Son : gémissement de Mercy");
            gem.transform.SetParent(cercueil, false);
            gem.transform.localPosition = new Vector3(0f, 0.6f, 1f);
            illusion.gemissement = gem.AddComponent<AudioSource>();
            illusion.gemissement.playOnAwake = false; illusion.gemissement.volume = 0.8f;
            illusion.gemissement.spatialBlend = 0.9f; illusion.gemissement.rolloffMode = AudioRolloffMode.Linear;
            illusion.gemissement.minDistance = 1f; illusion.gemissement.maxDistance = 6f; illusion.gemissement.dopplerLevel = 0f;
            illusion.gemissement.clip = ChargerSon("Gemissement");
        }

        var tableau = TableauCartesSalle3.Creer(root, bois, out var cartes, out var emplacements);

        // Révélation et sortie
        var revel = root.gameObject.AddComponent<RevelationCrypte>();
        // la lumière suit les progrès de l'enquête : vacillement qui fait peur + cloche de plus en plus aiguë
        var lumProg = root.gameObject.AddComponent<LumiereProgression>();
        lumProg.cloche = new GameObject("Son : cloche de validation").AddComponent<AudioSource>();
        lumProg.cloche.transform.SetParent(root, false);
        lumProg.cloche.playOnAwake = false; lumProg.cloche.spatialBlend = 0f; lumProg.cloche.volume = 0.6f;
        lumProg.cloche.clip = ChargerSon("Cloche");
        lumProg.murmure = new GameObject("Son : murmure du vacillement").AddComponent<AudioSource>();
        lumProg.murmure.transform.SetParent(root, false);
        lumProg.murmure.playOnAwake = false; lumProg.murmure.spatialBlend = 0f; lumProg.murmure.volume = 0.5f;
        lumProg.murmure.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Salle3_Vampire/Sons/FroissementEsprit.wav");
        lumProg.rafale = new GameObject("Son : rafale de vent").AddComponent<AudioSource>();
        lumProg.rafale.transform.SetParent(root, false);
        lumProg.rafale.playOnAwake = false; lumProg.rafale.spatialBlend = 0f; lumProg.rafale.volume = 1f;
        lumProg.rafale.clip = ChargerSon("RafaleVent");
        revel.cartes = cartes;
        revel.emplacements = emplacements;
        revel.illusion = illusion;
        revel.corps = renduCorps;
        var phrase = new GameObject("Position phrase du père");
        phrase.transform.SetParent(root, false);
        phrase.transform.position = new Vector3(0, 1.6f, 1.3f);
        revel.positionPhrase = phrase.transform;
        revel.voixPere = SourceVoix(phrase.transform, 0.72f);
        revel.voixPere.clip = ChargerVoix("04_Pere");
        // voix de Mercy à la fin (à générer : Sons/Voix/05_Esprit.wav). Sans elle, la phrase s'affiche
        var voixEsprit = ChargerVoix("05_Esprit");
        if (voixEsprit != null) { revel.voixEsprit = SourceVoix(phrase.transform, 0.85f); revel.voixEsprit.clip = voixEsprit; }

        // Torche provisoire sur son support, au départ du joueur (la lanterne est abandonnée)
        TorcheEtSupports.Creer(root);
        XRGrabInteractable grabTorche = null;
        foreach (var g in root.GetComponentsInChildren<XRGrabInteractable>(true))
            if (g.name == "Torche (à ramasser)") grabTorche = g;
        if (grabTorche != null) SonEnBoucle("Son : feu de la torche", grabTorche.transform, Vector3.up * 0.3f, "FeuTorche", 0.28f, 0.4f, 3.5f);
        var carnet = root.gameObject.AddComponent<CarnetSalle3>();
        carnet.torche = grabTorche;
        carnet.loupe = grabLoupe;
        revel.sonCartes = SourceVoix(tableau.transform, 0.8f);
        revel.sonCartes.clip = ChargerSon("PageTourne");
        // Cloche lointaine à chaque énigme réussie, coup sourd si la combinaison de cartes est fausse
        var validation = new GameObject("Son : validation d'énigme");
        validation.transform.SetParent(root, false);
        revel.sonValidation = validation.AddComponent<AudioSource>();
        revel.sonValidation.playOnAwake = false; revel.sonValidation.spatialBlend = 0f; revel.sonValidation.volume = 0.55f;
        revel.sonValidation.clip = ChargerSon("Validation");
        revel.sonRefus = SourceVoix(tableau.transform, 0.5f);
        revel.sonRefus.clip = ChargerSon("Refus");
        revel.sonRefus.volume = 0.8f;
        revel.sonTransition = ChargerSon("TransitionPixels");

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
        aide.delaiNiveau1 = 45f;
        aide.delaiNiveau2 = 90f;
        aide.delaiNiveau3 = 135f;
        aide.materiauPoussieres = HabillageCrypte.MatParticules("GB_PoussieresAide", HabillageCrypte.TextureDouce());
        aide.etapes = new[]
        {
            new AideSalle3.Etape { nom = "Prendre la torche", idTermine = "vampire_torche_prise", cibles = new[] { grabTorche != null ? grabTorche.gameObject : null },
                objectif = "Prendre la torche accrochée au mur, près du cercueil.",
                aideVague = "Il fait trop noir pour enquêter.\nUne flamme brûle près de toi.",
                aideClaire = "Attrape la torche accrochée au mur,\nà côté de la croix dorée, près du cercueil.\nAppuie une fois sur la gâchette pour la prendre." },
            new AideSalle3.Etape { nom = "Prendre la loupe", idTermine = "vampire_loupe_prise", cibles = new[] { loupeGo },
                objectif = "Trouver un instrument pour examiner le corps.",
                aideVague = "Le médecin n'est pas venu les mains vides.\nSa sacoche est ouverte au pied du cercueil.",
                aideClaire = "Prends la loupe rangée dans la sacoche,\npar terre, devant le cercueil." },
            new AideSalle3.Etape { nom = "Examiner le corps", idTermine = "vampire_corps_examine", cibles = new[] { corps.gameObject },
                objectif = "Examiner le corps à la loupe : bouche, ventre, mains.",
                aideVague = "Les villageois parlent de trois signes.\nRegarde le corps de près, à travers la loupe.",
                aideClaire = "Tiens la loupe au-dessus de la bouche, du ventre,\npuis des mains du corps, une seconde chacun." },
            new AideSalle3.Etape { nom = "Le froid", idTermine = "vampire_froid", cibles = new[] { thermo },
                objectif = "Comprendre pourquoi le corps est si bien conservé.",
                aideVague = "Pourquoi le corps est-il si bien conservé ?\nRegarde près de la porte.",
                aideClaire = "Approche-toi du thermomètre fixé au mur, près de la porte,\net lis la température." },
            new AideSalle3.Etape { nom = "Préparer la lame", idTermine = "vampire_lame_preparee", cibles = new[] { mouchoir, lame },
                objectif = "Chercher la maladie chez les vivants : le mouchoir du frère.",
                aideVague = "Le frère tousse encore.\nSon mouchoir est resté sur la table.",
                aideClaire = "Prends le mouchoir et la lame de verre,\npuis frotte l'un contre l'autre." },
            new AideSalle3.Etape { nom = "Poser la lame", idTermine = "vampire_lame_posee", cibles = new[] { vueMicro.platine.gameObject },
                objectif = "Observer la lame au microscope.",
                aideVague = "La lame est prête.\nIl faut un instrument pour voir plus petit.",
                aideClaire = "Pose la lame préparée sous le microscope." },
            new AideSalle3.Etape { nom = "Mise au point", idTermine = "vampire_microscope_net", cibles = new[] { vueMicro.molette.gameObject },
                objectif = "Regarder dans le microscope et faire la mise au point.",
                aideVague = "Approche ton œil de l'oculaire.",
                aideClaire = "Penche-toi sur l'oculaire et tourne la molette\njusqu'à ce que l'image soit nette." },
            new AideSalle3.Etape { nom = "Le carnet de Koch", idTermine = "vampire_bacilles_vus", cibles = new[] { koch },
                objectif = "Comparer ce que tu as vu au carnet ouvert sur la table du labo.",
                aideVague = "Un savant a déjà dessiné ce que tu viens de voir.",
                aideClaire = "Regarde le carnet ouvert sur la table du labo\npendant quelques secondes." },
            new AideSalle3.Etape { nom = "Lire le registre", idTermine = "vampire_registre", cibles = new[] { livre },
                objectif = "Comprendre ce qui est arrivé à cette famille.",
                aideVague = "Quelqu'un a noté chaque mort de cette famille.",
                aideClaire = "Approche-toi du registre posé sur le pupitre\net lis-le quelques secondes." },
            new AideSalle3.Etape { nom = "Le tableau", idTermine = "vampire_revelation", cibles = new[] { tableau.gameObject },
                objectif = "Associer chaque signe à sa vraie cause sur le tableau.",
                aideVague = "Chaque signe a une explication.\nLe tableau du médecin attend.",
                aideClaire = "Place chaque carte en face du signe qu'elle explique :\nbouche, ventre, ongles." },
        };
        var arrivee = root.gameObject.AddComponent<ArriveeSalle3>();
        arrivee.aide = aide;
        var voix = Groupe("Voix du narrateur", root);
        arrivee.narrateur = SourceVoix(voix, 0f);
        arrivee.voixPhrases = new[] { ChargerVoix("01_Lieu"), ChargerVoix("02_Famille"), ChargerVoix("03_Village") };

        var vent = new GameObject("Son : vent par la porte");
        vent.transform.SetParent(root, false);
        vent.transform.localPosition = new Vector3(0, 1.3f, -1.6f);
        var sonVent = vent.AddComponent<AudioSource>();
        const string cheminVent = "Assets/Salle3_Vampire/Sons/Vent_provisoire.wav";
        sonVent.clip = ChargerSon("Vent");
        if (sonVent.clip == null) { AssetDatabase.ImportAsset(cheminVent); sonVent.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(cheminVent); }
        if (sonVent.clip == null) Debug.LogWarning("[Salle 3] Son de vent introuvable : " + cheminVent);
        else Debug.Log("[Salle 3] Son de vent branché.");
        sonVent.loop = true;
        sonVent.playOnAwake = true;
        sonVent.volume = 0.45f;
        sonVent.spatialBlend = 0.8f;
        sonVent.rolloffMode = AudioRolloffMode.Linear;
        sonVent.minDistance = 1f;
        sonVent.maxDistance = 8f;

        // Musique d'ambiance dans le casque (provisoire : à remplacer par le thème de Jayson, ou à jouer par la régie)
        var musique = ChargerSon("Musique");
        if (musique != null)
        {
            var m = Groupe("Son : musique d'ambiance", root).gameObject.AddComponent<AudioSource>();
            m.clip = musique; m.loop = true; m.playOnAwake = true; m.volume = 0.16f; m.spatialBlend = 0f;
        }

        // Bibliothèque et sacoche du médecin (la loupe est rangée dedans)
        BibliothequeSalle3.Poser(root);
        SacocheSalle3.Poser(cercueil, loupeGo.transform);

        HabillageCrypte.Appliquer(root);
        ModelesSketchfab.Appliquer(root);
        // la phrase du registre s'écrit sur une page glissée dans le livre (plus de cadre qui flotte)
        RegistreEcrit.Poser(root.Find("2 Registre et lettres/Registre") ?? GameObject.Find("Registre")?.transform);
        DecorSalle3.Appliquer(root);
        DecoVampireSalle3.Appliquer(root);
        // petit son de validation quand la loupe confirme un signe (bouche, ventre, ongles)
        var sonSigne = ChargerSon("ValidationLoupe");
        foreach (var il in root.GetComponentsInChildren<IndiceLoupe>(true)) il.sonTrouve = sonSigne;
        CercueilSalle3.Appliquer(root);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Salle 3] Greybox de la crypte générée.");
    }

    static AudioClip ChargerVoix(string nom)
    {
        string chemin = $"Assets/Salle3_Vampire/Sons/Voix/{nom}";
        return AssetDatabase.LoadAssetAtPath<AudioClip>(chemin + ".mp3") ??
               AssetDatabase.LoadAssetAtPath<AudioClip>(chemin + ".wav");
    }

    const string DossierSons = "Assets/Salle3_Vampire/Sons/Ambiance";

    /// <summary>Son libre de droits rangé dans Sons/Ambiance (mp3 ou wav). Null s'il n'y est pas encore.</summary>
    static AudioClip ChargerSon(string nom)
    {
        string chemin = null;
        foreach (var ext in new[] { ".ogg", ".mp3", ".wav" })
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(DossierSons + "/" + nom + ext) != null) { chemin = DossierSons + "/" + nom + ext; break; }
        if (chemin != null) ReglerImportSon(chemin);
        var c = chemin != null ? AssetDatabase.LoadAssetAtPath<AudioClip>(chemin) : null;
        if (c == null) Debug.LogWarning($"[Salle 3] Son absent (pas grave, le jeu marche sans) : {DossierSons}/{nom}");
        return c;
    }

    /// <summary>Sons longs (vent, musique) lus en streaming, sons courts chargés en mémoire : léger pour le Quest.</summary>
    static void ReglerImportSon(string chemin)
    {
        var imp = AssetImporter.GetAtPath(chemin) as AudioImporter;
        if (imp == null) return;
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(chemin);
        bool long_ = clip != null && clip.length > 20f;
        var reg = imp.defaultSampleSettings;
        var type = long_ ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        if (reg.loadType == type && reg.compressionFormat == AudioCompressionFormat.Vorbis && imp.forceToMono) return;
        reg.loadType = type;
        reg.compressionFormat = AudioCompressionFormat.Vorbis;
        reg.quality = 0.6f;
        imp.defaultSampleSettings = reg;
        imp.forceToMono = true;
        imp.SaveAndReimport();
    }

    static void AjouterSon(GameObject objet, string nom, float volume)
    {
        var clip = ChargerSon(nom);
        if (clip == null || objet == null || objet.GetComponent<XRBaseInteractable>() == null) return;
        var s = objet.AddComponent<SonInteraction>();
        s.clip = clip;
        s.volume = volume;
    }

    static void SonEnBoucle(string nom, Transform parent, Vector3 pos, string son, float volume, float min, float max)
    {
        var clip = ChargerSon(son);
        if (clip == null) return;
        var go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var a = go.AddComponent<AudioSource>();
        a.clip = clip; a.loop = true; a.playOnAwake = true; a.volume = volume;
        a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = min; a.maxDistance = max; a.dopplerLevel = 0f;
    }

    static AudioSource SourceVoix(Transform parent, float spatialisation)
    {
        var source = parent.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.volume = 0.94f;
        source.spatialBlend = spatialisation;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 1.15f;
        source.maxDistance = 3.8f;
        source.dopplerLevel = 0f;
        return source;
    }

    static void CreerMateriaux()
    {
        if (!AssetDatabase.IsValidFolder(MatDir))
            AssetDatabase.CreateFolder("Assets/Salle3_Vampire/Materiaux", "Greybox");
        pierre = Mat("GB_Pierre", new Color(0.35f, 0.36f, 0.4f));
        bois = Mat("GB_Bois", new Color(0.32f, 0.24f, 0.18f));
        interactif = Mat("GB_Interactif", new Color(0.95f, 0.65f, 0.2f));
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

    static void Attrapable(GameObject go, float masse)
    {
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = masse;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        var g = go.AddComponent<XRGrabInteractable>();
        g.movementType = XRBaseInteractable.MovementType.VelocityTracking;
        g.farAttachMode = UnityEngine.XR.Interaction.Toolkit.Attachment.InteractableFarAttachMode.Near; // prise au rayon : l'objet vient dans la main
        g.throwOnDetach = false;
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

    static void Escalier(Transform parent)
    {
        var g = Groupe("Escalier vers la sortie", parent);
        const int marches = 8; const float haut = 0.18f, giron = 0.28f, largeur = 1.0f, z0 = -2.5f;
        // palier juste derrière la porte
        Cube("Palier", g, new Vector3(0, -0.05f, -2.15f), new Vector3(largeur, 0.1f, 0.7f), pierre);
        var neigeSol = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Neige_Sol.mat");
        if (neigeSol == null) { neigeSol = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(neigeSol, $"{MatDir}/Neige_Sol.mat"); }
        neigeSol.SetColor("_BaseColor", new Color(0.78f, 0.82f, 0.9f));
        neigeSol.SetFloat("_Smoothness", 0.55f);
        EditorUtility.SetDirty(neigeSol);
        for (int i = 0; i < marches; i++)
        {
            float h = (i + 1) * haut, z = z0 - (i + 0.5f) * giron;
            Cube($"Marche {i + 1}", g, new Vector3(0, h / 2f, z), new Vector3(largeur, h, giron), pierre);
            // un peu de neige poussée contre le fond de chaque marche, plus il y en a vers le haut
            float e = 0.06f + 0.012f * i;
            Cube($"Neige marche {i + 1}", g, new Vector3(0, h + 0.006f, z - giron / 2f + e / 2f + 0.01f), new Vector3(largeur - 0.08f, 0.012f + 0.003f * i, e), neigeSol, false);
        }
        float zHaut = z0 - marches * giron, yHaut = marches * haut;
        Cube("Palier du haut (neige)", g, new Vector3(0, yHaut - 0.03f, zHaut - 0.3f), new Vector3(largeur, 0.06f, 0.6f), neigeSol);
        float zMilieu = (-1.6f + zHaut - 0.6f) / 2f, longueur = -1.6f - (zHaut - 0.6f);
        Cube("Mur de l'escalier (ouest)", g, new Vector3(-0.6f, 2.0f, zMilieu), new Vector3(0.2f, 4.0f, longueur), pierre);
        Cube("Mur de l'escalier (est)", g, new Vector3(0.6f, 2.0f, zMilieu), new Vector3(0.2f, 4.0f, longueur), pierre);
        // plafond : plat au-dessus du palier, puis en pente au-dessus des marches
        Cube("Plafond du palier", g, new Vector3(0, 2.65f, -2.15f), new Vector3(1.4f, 0.1f, 0.7f), pierre);
        float pente = Mathf.Atan2(yHaut, marches * giron) * Mathf.Rad2Deg;
        float lPente = Mathf.Sqrt(yHaut * yHaut + marches * giron * marches * giron);
        Cube("Voûte de l'escalier", g, new Vector3(0, 2.65f + yHaut / 2f, z0 - marches * giron / 2f), new Vector3(1.4f, 0.1f, lPente), pierre)
            .transform.localRotation = Quaternion.Euler(pente, 0, 0);
        // grille en fer forgé fermée au pied des marches : on voit l'escalier, on ne passe pas
        Grille(g, new Vector3(0, 0, -2.42f), largeur);
        // la nuit au bout : un ciel d'hiver bleu sombre (sans lumière propre, il ne coûte rien)
        var ciel = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(ciel.GetComponent<Collider>());
        ciel.name = "Nuit dehors";
        ciel.transform.SetParent(g, false);
        ciel.transform.localPosition = new Vector3(0, yHaut + 1.2f, zHaut - 0.6f);
        ciel.transform.localScale = new Vector3(1.2f, 2.4f, 1f);
        ciel.transform.localRotation = Quaternion.Euler(0, 0, 0); // face vers +Z, vers la crypte
        var matCiel = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Nuit_Dehors.mat");
        if (matCiel == null) { matCiel = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(matCiel, $"{MatDir}/Nuit_Dehors.mat"); }
        matCiel.SetColor("_BaseColor", new Color(0.07f, 0.1f, 0.2f));
        EditorUtility.SetDirty(matCiel);
        ciel.GetComponent<Renderer>().sharedMaterial = matCiel;
        // lueur de lune qui descend les marches
        var lune = new GameObject("Lune en haut de l'escalier").AddComponent<Light>();
        lune.transform.SetParent(g, false);
        lune.transform.localPosition = new Vector3(0, yHaut + 1.6f, zHaut - 0.4f);
        lune.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
        lune.type = LightType.Spot; lune.spotAngle = 70f; lune.range = 5f; lune.intensity = 0.9f;
        lune.color = new Color(0.55f, 0.66f, 1f); lune.shadows = LightShadows.None;
        lune.intensity = 0.45f;
        // et là-haut, une lueur jaunâtre qui tremble et s'éteint parfois : quelqu'un passe ?
        var lueur = new GameObject("Lueur lugubre en haut").AddComponent<Light>();
        lueur.transform.SetParent(g, false);
        lueur.transform.localPosition = new Vector3(0.25f, yHaut + 0.9f, zHaut - 0.45f);
        lueur.type = LightType.Point; lueur.range = 3.2f; lueur.shadows = LightShadows.None;
        lueur.color = new Color(0.78f, 0.86f, 0.52f);
        lueur.gameObject.AddComponent<LueurLugubre>().intensite = 1.4f;
    }

    static void Grille(Transform parent, Vector3 pos, float largeur)
    {
        const string D = "Assets/Salle3_Vampire/Modeles/Sketchfab/Grille";
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{D}/Grille.fbx");
        var imp = AssetImporter.GetAtPath($"{D}/Grille_Normale.png") as TextureImporter;
        if (imp != null && imp.textureType != TextureImporterType.NormalMap) { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
        var bloc = new GameObject("Grille en fer (fermée)");
        bloc.transform.SetParent(parent, false);
        bloc.transform.localPosition = pos;
        float hauteurGrille = 1.74f;
        if (fbx != null)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(fbx, bloc.transform);
            var r0 = g.GetComponentInChildren<Renderer>();
            float k = largeur / Mathf.Max(0.01f, r0.bounds.size.x);
            g.transform.localScale = Vector3.one * k;
            hauteurGrille = r0.bounds.size.y;
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{D}/Grille.mat");
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, $"{D}/Grille.mat"); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{D}/Grille_Couleur.jpg"));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{D}/Grille_Normale.png")); mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{D}/Grille_Metal.png")); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetFloat("_Smoothness", 0.6f);
            EditorUtility.SetDirty(mat);
            foreach (var r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
        }
        else Debug.LogWarning("[Salle 3] Grille.fbx introuvable : passage bloqué sans grille visible");
        // linteau de pierre au-dessus de la grille, jusqu'à la voûte
        Cube("Linteau de la grille", bloc.transform, new Vector3(0, (hauteurGrille + 2.65f) / 2f, 0), new Vector3(largeur, 2.65f - hauteurGrille, 0.22f), pierre);
        // personne ne passe (et dans la vraie salle, c'est le mur)
        var mur = bloc.AddComponent<BoxCollider>();
        mur.center = new Vector3(0, 1.3f, 0); mur.size = new Vector3(largeur, 2.6f, 0.15f);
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
