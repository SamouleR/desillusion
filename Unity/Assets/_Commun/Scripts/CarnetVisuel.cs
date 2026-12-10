using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Carnet du joueur, commun aux 4 salles. Créé tout seul au lancement : rien à poser dans les scènes.
/// Bouton X (manette gauche) ou touche C dans l'éditeur : un petit carnet de cuir apparaît en bas à droite
/// de la vue et s'ouvre (la couverture tourne), puis se referme au deuxième appui.
/// Page de gauche : les découvertes de la salle en cours (« ? » tant qu'elles manquent).
/// Page de droite : ce qu'on a compris dans les salles précédentes, puis « À faire » (Carnet.Objectif).
/// À chaque nouvelle note décrite, un petit message rappelle d'ouvrir le carnet.
/// Les salles décrivent leurs entrées avec Carnet.Decrire(id, salle, texte).
/// </summary>
public class CarnetVisuel : MonoBehaviour
{
    public static CarnetVisuel Instance { get; private set; }

    const float LargeurPage = 0.1f, HauteurPage = 0.1f * 1653f / 1165f, DureeOuverture = 0.8f, DelaiAppui = 0.35f;
    // Position dans la vue : en bas à droite, assez près pour être lu, sans cacher le centre
    static readonly Vector3 PositionVue = new Vector3(0.13f, -0.115f, 0.36f);
    Transform livre, couverture, cam;
    float ouverture; // 0 = fermé, 1 = ouvert
    TextMeshPro pageGauche, pageDroite, rappel, titreDroite;
    Material matPageGauche; // texture de la page de gauche = page de la salle du carnet imprimé
    bool a5;
    Coroutine rappelEnCours;
    AudioSource son;
    bool ouvert;
    bool premiereNote = true;
    float dernierAppui = -10f;
#if ENABLE_INPUT_SYSTEM
    InputAction bouton;
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Creer()
    {
        if (Instance != null) return;
        var go = new GameObject("Carnet du joueur");
        DontDestroyOnLoad(go);
        go.AddComponent<CarnetVisuel>();
    }

    void Awake()
    {
        Instance = this;
        Construire();
        livre.gameObject.SetActive(false);
        rappel.gameObject.SetActive(false);
        son = gameObject.AddComponent<AudioSource>();
        son.playOnAwake = false;
        son.spatialBlend = 0f;
        son.volume = 0.5f;
        son.clip = Resources.Load<AudioClip>("Carnet/Page");
    }

    void OnEnable()
    {
        Carnet.EntreeAjoutee += SurEntree;
        Carnet.ObjectifChange += SurObjectif;
        SceneManager.sceneLoaded += SurScene;
#if ENABLE_INPUT_SYSTEM
        bouton = new InputAction("Ouvrir le carnet", InputActionType.Button);
        bouton.AddBinding("<XRController>{LeftHand}/primaryButton");
        bouton.AddBinding("<Keyboard>/c");
        bouton.Enable();
#endif
    }

    void OnDisable()
    {
        Carnet.EntreeAjoutee -= SurEntree;
        Carnet.ObjectifChange -= SurObjectif;
        SceneManager.sceneLoaded -= SurScene;
#if ENABLE_INPUT_SYSTEM
        bouton?.Disable();
        bouton?.Dispose();
#endif
    }

    void SurScene(Scene s, LoadSceneMode m) { cam = null; ouvert = false; ouverture = 0f; if (livre != null) livre.gameObject.SetActive(false); }

    void SurObjectif(string _) { if (ouvert) Remplir(); }

    void SurEntree(string id)
    {
        if (!Carnet.Decrite(id, out _)) return;
        if (ouvert) { Remplir(); return; }
        string msg = premiereNote ? "Nouvelle note dans ton carnet.\nBouton X pour l'ouvrir." : "Nouvelle note dans ton carnet (X).";
        premiereNote = false;
        if (rappelEnCours != null) StopCoroutine(rappelEnCours);
        rappelEnCours = StartCoroutine(Rappel(msg));
    }

    // Anti-spam : un appui pendant l'animation est ignoré, et jamais deux appuis trop rapprochés
    public void Basculer()
    {
        bool enMouvement = ouverture > 0f && ouverture < 1f;
        if (enMouvement || Time.unscaledTime - dernierAppui < DelaiAppui) return;
        dernierAppui = Time.unscaledTime;
        if (ouvert) Fermer(); else Ouvrir();
    }

    void JouerPage()
    {
        if (son.clip == null || son.isPlaying) return;
        son.Play();
    }

    public void Ouvrir()
    {
        ouvert = true;
        Remplir();
        livre.gameObject.SetActive(true);
        rappel.gameObject.SetActive(false);
        JouerPage();
    }

    public void Fermer()
    {
        ouvert = false; // l'animation referme la couverture puis cache le carnet
        JouerPage();
    }

    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (bouton != null && bouton.WasPressedThisFrame()) Basculer();
#endif
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        if (cam == null) return;

        // Animation en deux temps : le carnet fermé monte dans la vue (0 à 0,35), puis la couverture
        // tourne autour du dos vers le joueur, comme un vrai livre (0,35 à 1). La fermeture rejoue l'inverse.
        ouverture = Mathf.MoveTowards(ouverture, ouvert ? 1f : 0f, Time.deltaTime / DureeOuverture);
        float m = Lisse(Mathf.Clamp01(ouverture / 0.35f));
        float e = Lisse(Mathf.Clamp01((ouverture - 0.35f) / 0.65f));
        if (couverture != null) couverture.localRotation = Quaternion.Euler(0, 172f * e, 0);
        // l'écriture et les feuilles n'apparaissent qu'une fois la couverture bien ouverte :
        // carnet fermé, elles transperçaient le cuir (le « bug » à l'ouverture)
        bool pagesVisibles = a5 ? e > 0.001f : e > 0.55f;
        if (pageDroite != null && pageDroite.transform.parent.gameObject.activeSelf != pagesVisibles) pageDroite.transform.parent.gameObject.SetActive(pagesVisibles);
        if (pageGauche != null && pageGauche.transform.parent.gameObject.activeSelf != pagesVisibles) pageGauche.transform.parent.gameObject.SetActive(pagesVisibles);
        if (!ouvert && ouverture <= 0f && livre.gameObject.activeSelf) livre.gameObject.SetActive(false);

        if (livre.gameObject.activeSelf)
        {
            // En bas à droite de la vue, tourné vers les yeux ; un peu décalé vers la droite quand il est fermé
            var local = PositionVue + new Vector3(LargeurPage * 0.5f * (1f - e), -0.09f * (1f - m), 0);
            livre.position = cam.TransformPoint(local);
            livre.rotation = cam.rotation * Quaternion.LookRotation(PositionVue.normalized, Vector3.up) * Quaternion.Euler(-12f, 0, 0);
        }
        if (rappel.gameObject.activeSelf)
        {
            rappel.transform.position = cam.position + cam.forward * 0.9f - cam.up * 0.28f;
            rappel.transform.rotation = Quaternion.LookRotation(rappel.transform.position - cam.position, Vector3.up);
        }
    }

    static float Lisse(float t) => t * t * (3f - 2f * t);

    IEnumerator Rappel(string texte)
    {
        rappel.text = texte;
        rappel.gameObject.SetActive(true);
        rappel.alpha = 0f;
        for (float a = 0; a < 1f; a += Time.deltaTime / 0.4f) { rappel.alpha = a; yield return null; }
        rappel.alpha = 1f;
        yield return new WaitForSeconds(3.5f);
        for (float a = 1; a > 0f; a -= Time.deltaTime / 0.6f) { rappel.alpha = a; yield return null; }
        rappel.gameObject.SetActive(false);
    }

    void Remplir()
    {
        if (a5) { RemplirA5(); return; }
        string salle = Carnet.SalleCourante;
        var g = new StringBuilder();
        g.Append("<b><u><size=120%>").Append(string.IsNullOrEmpty(salle) ? "Carnet" : salle).Append("</size></u></b>\n\n");
        int trouvees = 0, total = 0;
        foreach (var id in Carnet.OrdreDescriptions)
        {
            if (!Carnet.Decrite(id, out var d) || d.salle != salle) continue;
            total++;
            if (Carnet.Contient(id)) { trouvees++; g.Append("- ").Append(d.texte).Append("\n\n"); }
        }
        if (total > trouvees) g.Append("<color=#7a6a55>? ? ?  (encore ").Append(total - trouvees).Append(" à découvrir)</color>");
        pageGauche.text = g.ToString();

        var dr = new StringBuilder();
        bool avant = false;
        foreach (var id in Carnet.OrdreDescriptions)
        {
            if (!Carnet.Decrite(id, out var d) || d.salle == salle || !Carnet.Contient(id)) continue;
            if (!avant) { dr.Append("<b>Salles précédentes</b>\n\n"); avant = true; }
            dr.Append("- ").Append(d.texte).Append("\n\n");
        }
        if (!string.IsNullOrEmpty(Carnet.Objectif))
            dr.Append(avant ? "\n" : "").Append("<b>Prochaine étape</b>\n\n").Append(Carnet.Objectif);
        pageDroite.text = dr.ToString();
    }

    // ---------- carnet A5 : le même que le carnet imprimé (Resources/Carnet/A5) ----------

    // Lignes des pages (en pixels de l'image 1165 x 1653) : la 1re à 470 px, puis tous les 95 px
    const float PremiereLigne = 470f, PasLigne = 95f, ImageH = 1653f, ImageL = 1165f, MargeG = 111f;
    const float Police = 0.052f; // 1 em = Police x 0,1 m en TextMeshPro 3D

    static float LigneY(float px) => HauteurPage * 0.5f - px / ImageH * HauteurPage;

    bool ConstruireA5()
    {
        var couv = Resources.Load<Texture2D>("Carnet/A5/Couverture");
        var dos = Resources.Load<Texture2D>("Carnet/A5/QuatriemeCouverture");
        var suite = Resources.Load<Texture2D>("Carnet/A5/Suite");
        if (couv == null || dos == null || suite == null) return false;
        a5 = true;
        float W = LargeurPage, H = HauteurPage, carton = 0.0022f, bloc = 0.005f, debord = 0.0025f;
        var cuir = Opaque(new Color(0.30f, 0.10f, 0.07f));
        var tranche = Opaque(new Color(0.86f, 0.81f, 0.70f));
        // Repère : dos en x = 0, tranche vers +x, joueur côté -z. Du joueur vers le fond :
        // couverture (pivote en x = 0) | page de droite | bloc de pages | 4e de couverture
        float zPage = 0.0003f;
        Bloc("Bloc de pages", new Vector3(W / 2f, 0, zPage + bloc / 2f), new Vector3(W - 0.001f, H - 0.002f, bloc), tranche);
        Bloc("Plat arrière", new Vector3(W / 2f, 0, zPage + bloc + carton / 2f), new Vector3(W + debord, H + debord, carton), cuir);
        Bloc("Dos", new Vector3(-carton / 2f, 0, (zPage + bloc + carton) / 2f - carton / 2f), new Vector3(carton, H + debord, bloc + 2f * carton + zPage), cuir);
        var quatrieme = Plaque("Quatrième de couverture", livre, new Vector3(W / 2f, 0, zPage + bloc + carton + 0.0002f), new Vector2(W + debord, H + debord), dos);
        quatrieme.localRotation = Quaternion.Euler(0, 180f, 0);
        // page de droite : une feuille lignée, posée sur le bloc
        var droite = new GameObject("Page droite").transform;
        droite.SetParent(livre, false);
        droite.localPosition = new Vector3(W / 2f, 0, zPage - 0.0001f);
        Plaque("Feuille", droite, Vector3.zero, new Vector2(W - 0.001f, H - 0.002f), suite);
        pageDroite = TexteA5(droite, 0.0002f);
        titreDroite = TexteA5(droite, 0.0002f);
        titreDroite.fontSize = Police * 1.55f;
        titreDroite.transform.localPosition = new Vector3(0, LigneY(125f), titreDroite.transform.localPosition.z);
        titreDroite.text = "Prochaine étape";

        // couverture : carton + visuel imprimé dehors, première page (celle de la salle) dedans
        couverture = new GameObject("Couverture (charnière)").transform;
        couverture.SetParent(livre, false);
        couverture.localPosition = new Vector3(0, 0, -0.0001f);
        var plat = Bloc("Plat avant", new Vector3(W / 2f, 0, -carton / 2f - 0.0001f), new Vector3(W + debord, H + debord, carton), cuir);
        plat.SetParent(couverture, false);
        plat.localPosition = new Vector3(W / 2f, 0, -carton / 2f);
        Plaque("Couverture imprimée", couverture, new Vector3(W / 2f, 0, -carton - 0.0002f), new Vector2(W + debord, H + debord), couv);
        var gauche = new GameObject("Page gauche").transform;
        gauche.SetParent(couverture, false);
        gauche.localPosition = new Vector3(W / 2f, 0, 0.0001f);
        gauche.localRotation = Quaternion.Euler(0, 180f, 0);
        var f = Plaque("Feuille", gauche, Vector3.zero, new Vector2(W - 0.001f, H - 0.002f), suite);
        matPageGauche = f.GetComponent<Renderer>().sharedMaterial;
        pageGauche = TexteA5(gauche, 0.0002f);
        livre.gameObject.SetActive(false);
        return true;
    }

    Transform Plaque(string nom, Transform parent, Vector3 pos, Vector2 taille, Texture2D tex)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(q.GetComponent<Collider>());
        q.name = nom;
        q.transform.SetParent(parent, false);
        q.transform.localPosition = pos;
        q.transform.localScale = new Vector3(taille.x, taille.y, 1f);
        var r = q.GetComponent<Renderer>();
        r.sharedMaterial = Opaque(Color.white, tex);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return q.transform;
    }

    // Texte posé sur les lignes de la feuille : chaque ligne de texte tombe sur une ligne imprimée
    TextMeshPro TexteA5(Transform page, float decalage)
    {
        var t = new GameObject("Texte");
        t.transform.SetParent(page, false);
        t.transform.localPosition = new Vector3(0, 0, -decalage);
        var tmp = t.AddComponent<TextMeshPro>();
        var police = Resources.Load<TMP_FontAsset>("Polices/IMFellEnglish SDF");
        if (police != null) tmp.font = police;
        tmp.fontSize = Police;
        tmp.color = new Color(0.16f, 0.09f, 0.05f);
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.overflowMode = TextOverflowModes.Truncate;
        tmp.margin = Vector4.zero;
        float l = LargeurPage * (1f - 2f * MargeG / ImageL);
        float bas = LigneY(1600f);
        // haut du cadre : une ligne au-dessus de la 1re ligne imprimée, le texte « s'assoit » dessus
        float haut = LigneY(PremiereLigne) + HauteurPage * PasLigne / ImageH * DecalageLigne;
        tmp.rectTransform.pivot = new Vector2(0.5f, 1f);
        tmp.rectTransform.sizeDelta = new Vector2(l, haut - bas);
        t.transform.localPosition = new Vector3(0, haut, -decalage);
        tmp.sortingOrder = 1;
        return tmp;
    }

    public static float DecalageLigne = 0.92f; // réglé sur les captures : la base des lettres juste au-dessus du trait

    static string Interligne => "<line-height=" + (HauteurPage * PasLigne / ImageH / (Police * 0.1f)).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + "em>";

    static string PageDeSalle(string salle)
    {
        string s = (salle ?? "").ToLowerInvariant();
        if (s.Contains("caverne") || s.Contains("préhistoire") || s.Contains("prehistoire")) return "Carnet/A5/Salle1";
        if (s.Contains("sanctuaire") || s.Contains("japon") || s.Contains("éclipse")) return "Carnet/A5/Salle2";
        if (s.Contains("crypte") || s.Contains("vampire")) return "Carnet/A5/Salle3";
        if (s.Contains("chambre") || s.Contains("futur")) return "Carnet/A5/Salle4";
        return null;
    }

    void RemplirA5()
    {
        string salle = Carnet.SalleCourante;
        string chemin = PageDeSalle(salle);
        var tex = chemin != null ? Resources.Load<Texture2D>(chemin) : null;
        if (tex == null) tex = Resources.Load<Texture2D>("Carnet/A5/Suite");
        matPageGauche.mainTexture = tex;
        if (matPageGauche.HasProperty("_BaseMap")) matPageGauche.SetTexture("_BaseMap", tex);

        var g = new StringBuilder(Interligne);
        if (chemin == null && !string.IsNullOrEmpty(salle)) g.Append(salle).Append('\n');
        int trouvees = 0, total = 0;
        foreach (var id in Carnet.OrdreDescriptions)
        {
            if (!Carnet.Decrite(id, out var d) || d.salle != salle) continue;
            total++;
            if (Carnet.Contient(id)) { trouvees++; g.Append(d.texte).Append('\n'); }
        }
        if (total > trouvees) g.Append("<color=#8a7a66>? ? ?  (encore ").Append(total - trouvees).Append(" à découvrir)</color>");
        pageGauche.text = g.ToString();

        var dr = new StringBuilder(Interligne);
        dr.Append(string.IsNullOrEmpty(Carnet.Objectif) ? "<color=#8a7a66>Rien pour l'instant.</color>" : Carnet.Objectif).Append('\n');
        bool avant = false;
        foreach (var id in Carnet.OrdreDescriptions)
        {
            if (!Carnet.Decrite(id, out var d) || d.salle == salle || !Carnet.Contient(id)) continue;
            if (!avant) { dr.Append("\n<color=#7a1f14>Salles précédentes</color>\n"); avant = true; }
            dr.Append(d.texte).Append('\n');
        }
        pageDroite.text = dr.ToString();
    }

    // ---------- construction ----------

    void Construire()
    {
        var cuir = Opaque(new Color(0.24f, 0.13f, 0.08f));
        var tranche = Opaque(new Color(0.8f, 0.76f, 0.66f));
        var tex = TexturePapier();

        livre = new GameObject("Livre").transform;
        livre.SetParent(transform, false);
        if (ConstruireA5()) { ConstruireRappel(); return; }
        if (ConstruireModele(tex)) { ConstruireRappel(); return; }
        // Le dos du carnet est en x = 0 ; la partie droite (4e de couverture + pages) reste fixe
        Bloc("Quatrième de couverture", new Vector3(LargeurPage / 2f, 0, 0.004f), new Vector3(LargeurPage + 0.006f, HauteurPage + 0.008f, 0.003f), cuir);
        Bloc("Tranche des pages", new Vector3(LargeurPage / 2f, 0, 0.0012f), new Vector3(LargeurPage - 0.002f, HauteurPage - 0.002f, 0.0024f), tranche);
        Bloc("Dos", new Vector3(-0.0015f, 0, 0.002f), new Vector3(0.004f, HauteurPage + 0.008f, 0.008f), cuir);
        pageDroite = Page("Page droite", livre, new Vector3(LargeurPage / 2f, 0, -0.0006f), tex); // devant le bloc de pages

        // Couverture : pivote autour du dos (x = 0) ; sa face intérieure porte la page de gauche
        couverture = new GameObject("Couverture (charnière)").transform;
        couverture.SetParent(livre, false);
        var plat = Bloc("Plat de couverture", new Vector3(LargeurPage / 2f, 0, -0.0032f), new Vector3(LargeurPage + 0.006f, HauteurPage + 0.008f, 0.003f), cuir);
        plat.SetParent(couverture, true);
        var elastique = Bloc("Élastique", new Vector3(LargeurPage * 0.86f, 0, -0.0052f), new Vector3(0.004f, HauteurPage + 0.009f, 0.0006f), Opaque(new Color(0.08f, 0.05f, 0.04f)));
        elastique.SetParent(couverture, true);
        // Page de gauche : collée à l'intérieur de la couverture, visible quand elle est rabattue à gauche
        var gauche = new GameObject("Support page gauche").transform;
        gauche.SetParent(couverture, false);
        gauche.localPosition = new Vector3(LargeurPage / 2f, 0, -0.0011f); // côté intérieur de la couverture (vers les pages)
        gauche.localRotation = Quaternion.Euler(0, 180f, 0); // la texture retournée met l'ombre de la reliure près du dos
        pageGauche = Page("Page gauche", gauche, Vector3.zero, tex);
        livre.gameObject.SetActive(false);
        ConstruireRappel();
    }

    /// <summary>
    /// Vrai modèle de carnet en cuir (« Leather journal », JF.Harlow_220, CC BY, voir Resources/Carnet/Modele/CREDITS.txt),
    /// découpé en couverture qui pivote / dos / bloc de pages. Repère : dos en x = 0, tranche vers +x, joueur côté -z.
    /// </summary>
    bool ConstruireModele(Texture2D papier)
    {
        var mCouv = MeshModele("Couverture"); var mDos = MeshModele("Dos"); var mPages = MeshModele("Pages");
        if (mCouv == null || mDos == null || mPages == null) return false;
        var cuir = Texture("Cuir"); var feuilles = Texture("Papier");
        var matCuir = Opaque(new Color(0.85f, 0.78f, 0.72f), cuir);
        var matPages = Opaque(new Color(0.9f, 0.84f, 0.72f), feuilles);
        Partie("Dos et 4e de couverture", livre, mDos, matCuir);
        var blocPages = Partie("Bloc de pages", livre, mPages, matPages);
        // un peu plus petit et en retrait : fermé, les pages ne doivent pas dépasser du cuir
        blocPages.localScale = new Vector3(0.975f, 0.975f, 0.85f);
        blocPages.localPosition = new Vector3(0.0012f, 0f, 0.0012f);
        // bande de cuir sur la charnière : fermé, on voyait une fente claire le long du dos
        var bande = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(bande.GetComponent<Collider>());
        bande.name = "Bande de charnière";
        bande.transform.SetParent(livre, false);
        bande.transform.localPosition = new Vector3(0.0012f, 0f, 0.0006f);
        bande.transform.localScale = new Vector3(0.0075f, mDos.bounds.size.y * 0.995f, 0.0045f);
        bande.GetComponent<Renderer>().sharedMaterial = matCuir;
        couverture = new GameObject("Couverture (charnière)").transform;
        couverture.SetParent(livre, false);
        Partie("Couverture", couverture, mCouv, matCuir);
        var mBouton = MeshModele("Bouton");
        if (mBouton != null) Partie("Bouton du fermoir", couverture, mBouton, Opaque(Color.white, Texture("Bouton")));

        // Page de droite : seulement l'écriture, posée sur les vraies pages du modèle
        // vraies feuilles de papier vieilli (bords jaunis, ombre côté reliure), posées sur les pages du modèle
        var vieille = Texture("PageVieillie");
        pageDroite = Page("Page droite", livre, new Vector3(0.046f, 0, 0.0034f), vieille != null ? vieille : papier, 0.006f);
        // Page de gauche : collée à l'intérieur de la couverture, visible une fois la couverture rabattue
        var gauche = new GameObject("Support page gauche").transform;
        gauche.SetParent(couverture, false);
        gauche.localPosition = new Vector3(0.047f, 0, 0.0080f);
        gauche.localRotation = Quaternion.Euler(0, 180f, 0);
        // feuille de papier vieilli (pas la texture du modèle : c'est un atlas, d'où le « carré blanc »)
        pageGauche = Page("Page gauche", gauche, Vector3.zero, vieille != null ? vieille : papier, 0.012f);
        livre.gameObject.SetActive(false);
        return true;
    }

    static Mesh MeshModele(string nom)
    {
        var go = Resources.Load<GameObject>("Carnet/Modele/" + nom);
        var mf = go != null ? go.GetComponentInChildren<MeshFilter>() : null;
        return mf != null ? mf.sharedMesh : null;
    }

    static Texture2D Texture(string nom) => Resources.Load<Texture2D>("Carnet/Modele/" + nom);

    static Transform Partie(string nom, Transform parent, Mesh mesh, Material mat)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    void ConstruireRappel()
    {
        var r = new GameObject("Rappel du carnet");
        r.transform.SetParent(transform, false);
        rappel = r.AddComponent<TextMeshPro>();
        var police = Resources.Load<TMP_FontAsset>("Polices/IMFellEnglish SDF");
        if (police != null) rappel.font = police;
        rappel.fontSize = 0.32f;
        rappel.alignment = TextAlignmentOptions.Center;
        rappel.color = new Color(0.95f, 0.88f, 0.72f);
        rappel.outlineWidth = 0.2f;
        rappel.outlineColor = new Color32(20, 10, 5, 255);
        rappel.rectTransform.sizeDelta = new Vector2(0.7f, 0.12f);
    }

    Transform Bloc(string nom, Vector3 pos, Vector3 taille, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.name = nom;
        go.transform.SetParent(livre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    // tex = null : pas de feuille, juste l'écriture (posée sur les pages du modèle). retrait : marge laissée autour de la feuille
    TextMeshPro Page(string nom, Transform parent, Vector3 pos, Texture2D tex, float retrait = 0.004f)
    {
        var page = new GameObject(nom).transform;
        page.SetParent(parent, false);
        page.localPosition = pos;
        if (tex != null) Feuille(page, tex, retrait);
        return Texte(page);
    }

    void Feuille(Transform page, Texture2D tex, float retrait)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(page, false);
        q.transform.localPosition = new Vector3(0, 0, 0.0004f);
        q.transform.localScale = new Vector3(LargeurPage - retrait, HauteurPage - retrait, 1f);
        var mp = Opaque(new Color(0.92f, 0.88f, 0.8f));
        mp.mainTexture = tex;
        if (mp.HasProperty("_BaseMap")) mp.SetTexture("_BaseMap", tex);
        q.GetComponent<Renderer>().sharedMaterial = mp;
    }

    static TextMeshPro Texte(Transform page)
    {
        var t = new GameObject("Texte");
        t.transform.SetParent(page, false);
        var tmp = t.AddComponent<TextMeshPro>();
        var police = Resources.Load<TMP_FontAsset>("Polices/IMFellEnglish SDF");
        if (police != null) tmp.font = police;
        tmp.fontSize = 0.066f;
        tmp.color = new Color(0.14f, 0.08f, 0.04f);
        tmp.margin = new Vector4(0.003f, 0.004f, 0.002f, 0.002f);
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.overflowMode = TextOverflowModes.Truncate;
        tmp.rectTransform.sizeDelta = new Vector2(LargeurPage - 0.016f, HauteurPage - 0.016f);
        tmp.sortingOrder = 1;
        return tmp;
    }

    // Matériau opaque non éclairé qui écrit la profondeur : sans ça, les faces du carnet
    // se dessinaient dans le désordre pendant l'ouverture (couverture visible à travers les pages)
    static Material Opaque(Color c, Texture2D tex)
    {
        var mat = Opaque(c);
        if (tex != null) { mat.mainTexture = tex; if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex); }
        return mat;
    }

    static Material Opaque(Color c)
    {
        var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
        var mat = new Material(sh) { color = c };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        return mat;
    }

    static Texture2D TexturePapier()
    {
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float bord = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y)) / (n * 0.12f);
                float v = 0.9f + 0.1f * Mathf.PerlinNoise(x * 0.15f, y * 0.15f) - 0.25f * (1f - Mathf.Clamp01(bord));
                px[y * n + x] = new Color(v, v * 0.96f, v * 0.88f, 1f);
            }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }
}
