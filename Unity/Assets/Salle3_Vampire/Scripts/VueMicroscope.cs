using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Vue dans le microscope (salle 3). Quand la lame est posée et que le joueur approche la tête de l'oculaire,
/// un champ circulaire apparaît à l'oculaire. Elle est floue, et devient nette quand la molette
/// est au bon réglage. Gardée nette 1 seconde : la découverte est notée.
/// Dans l'éditeur : F9 = lame posée + regarder dedans, F7 = regarder / ne plus regarder,
/// F8 = mise au point automatique, flèches haut / bas = molette.
/// L'image est générée par le script : bacilles rouges en bâtonnets sur fond bleu (coloration de Ziehl-Neelsen).
/// </summary>
public class VueMicroscope : MonoBehaviour
{
    public SocketMicroscope platine;
    public MoletteMiseAuPoint molette;
    public Transform oculaire;
    [Tooltip("Distance tête - oculaire (m) pour regarder dedans")] public float distanceOeil = 0.25f;
    [Range(0, 1)] public float reglageNet = 0.65f;
    public float tolerance = 0.06f;
    [Tooltip("Petit clic quand on se met à regarder dans l'oculaire")] public AudioSource sonRegard;
    bool regardaitAvant;

    public bool BacillesVus { get; private set; }
    public bool ObservationEnCours { get; private set; }

    const float DiametreOculaire = 0.08f;
    const float DiametreEditeur = 0.21f;
    const int Taille = 320;
    const int NiveauxFlou = 6;
    Texture2D[] images;
    GameObject vue;
    Material mat;
    Parchemin texte;
    float tempsNet;
    bool forceEditeur;

    void Start()
    {
        GenererImages();
    }

    void LateUpdate()
    {
        var cam = Camera.main;
#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
        // Dans l'éditeur, F7 = regarder dans le microscope (difficile de pencher la tête au simulateur)
        if (Keyboard.current != null && Keyboard.current.f7Key.wasPressedThisFrame)
        {
            forceEditeur = !forceEditeur;
            if (forceEditeur && cam != null) PlacerDevant(cam);
        }
        // F8 = mise au point automatique, F9 = lame posée + regarder dedans (sauter le frottement)
        if (Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame && molette != null)
            molette.Regler(reglageNet);
        if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame && platine != null && cam != null)
        {
            platine.ForcerPourTest();
            forceEditeur = true;
            PlacerDevant(cam);
        }
#endif
        bool teteProche = cam != null && oculaire != null
                          && Vector3.Distance(cam.transform.position, oculaire.position) <= distanceOeil;
        bool viseOculaire = teteProche &&
                            Vector3.Angle(cam.transform.forward, oculaire.position - cam.transform.position) < 35f;
        bool lamePrete = platine != null && platine.LamePosee && cam != null;

        if (lamePrete && viseOculaire && !forceEditeur) PlacerSurOculaire(cam);
        ObservationEnCours = lamePrete && (viseOculaire || forceEditeur);
        if (vue != null) vue.SetActive(ObservationEnCours);
        if (ObservationEnCours && !regardaitAvant && sonRegard != null && !sonRegard.isPlaying) sonRegard.Play();
        regardaitAvant = ObservationEnCours;
        if (texte != null) texte.gameObject.SetActive(ObservationEnCours && BacillesVus);
        if (!ObservationEnCours || vue == null) { tempsNet = 0; return; }

        float ecart = Mathf.Abs(molette.Valeur - reglageNet);
        int niveau = Mathf.Clamp(Mathf.RoundToInt(ecart / 0.08f), 0, NiveauxFlou - 1);
        mat.mainTexture = images[niveau];

        Vector3 versVue = vue.transform.position - cam.transform.position;
        bool dansLeChamp = Vector3.Angle(cam.transform.forward, versVue) < 30f;

        if (!BacillesVus && dansLeChamp && ecart <= tolerance)
        {
            tempsNet += Time.deltaTime;
            if (tempsNet >= 1f) Decouvrir();
        }
        else tempsNet = 0;

        if (BacillesVus) PlacerNote(cam, versVue);
    }

    void PlacerNote(Camera cam, Vector3 versVue)
    {
        if (texte == null)
        {
            texte = Parchemin.Creer(transform, Vector3.zero, "", 0.105f, 0.091f);
            texte.marge = 0.006f;
            texte.Ecrire("De fins bacilles rouges.\nComme ceux de Koch.", false);
        }

        // La note se place sous le cercle, orientée comme le regard et légèrement en avant.
        var position = cam.transform.position + versVue * 0.92f
                       - cam.transform.up * (vue.transform.localScale.x * 0.44f + 0.035f);
        texte.transform.SetPositionAndRotation(position, cam.transform.rotation);
        texte.gameObject.SetActive(true);
    }

    void OnDisable()
    {
        ObservationEnCours = false;
        tempsNet = 0f;
        if (vue != null) vue.SetActive(false);
        if (texte != null) texte.gameObject.SetActive(false);
    }

    // Le champ reste centré sur l'oculaire et garde sa forme ronde quand on se penche.
    void PlacerSurOculaire(Camera cam)
    {
        if (vue == null) CreerVue();
        Vector3 axe = (oculaire.position - cam.transform.position).normalized;
        vue.transform.SetPositionAndRotation(oculaire.position - axe * 0.032f,
            Quaternion.LookRotation(axe, cam.transform.up));
        vue.transform.localScale = Vector3.one * DiametreOculaire;
    }

    // Mode éditeur (F7) : l'image est posée devant le joueur au moment où il appuie, puis ne bouge plus.
    void PlacerDevant(Camera cam)
    {
        if (vue == null) CreerVue();
        var t = cam.transform;
        vue.transform.SetPositionAndRotation(t.position + t.forward * 0.3f, Quaternion.LookRotation(t.forward, t.up));
        vue.transform.localScale = Vector3.one * DiametreEditeur;
    }

    void Decouvrir()
    {
        BacillesVus = true;
        Carnet.Ajouter("vampire_bacilles_vus");
        Debug.Log("[Salle 3] Bacilles observés au microscope.");
    }

    void CreerVue()
    {
        vue = GameObject.CreatePrimitive(PrimitiveType.Quad);
        vue.name = "Vue microscope";
        vue.transform.SetParent(transform, false);
        Destroy(vue.GetComponent<Collider>());
        mat = new Material(Shader.Find("Sprites/Default"));
        mat.renderQueue = 3990;
        vue.GetComponent<Renderer>().sharedMaterial = mat;

    }

    void GenererImages()
    {
        var px = new Color[Taille * Taille];
        var clair = new Color(0.71f, 0.76f, 0.88f);
        var fonce = new Color(0.39f, 0.46f, 0.65f);
        for (int y = 0; y < Taille; y++)
            for (int x = 0; x < Taille; x++)
            {
                float u = (float)x / Taille, v = (float)y / Taille;
                float grain = Mathf.PerlinNoise(u * 76f, v * 76f) * 0.22f;
                float champ = Mathf.PerlinNoise(u * 8f + 6f, v * 8f) * 0.56f + grain;
                px[y * Taille + x] = Color.Lerp(clair, fonce, champ);
            }

        var rnd = new System.Random(1882);
        for (int b = 0; b < 64; b++)
        {
            float cx = rnd.Next(14, Taille - 14), cy = rnd.Next(14, Taille - 14);
            float angle = (float)(rnd.NextDouble() * Mathf.PI);
            float longueur = 3.5f + (float)rnd.NextDouble() * 7f;
            float epaisseur = 0.65f + (float)rnd.NextDouble() * 0.9f;
            float courbe = (float)(rnd.NextDouble() - 0.5) * 3f;
            var rouge = Color.Lerp(new Color(0.42f, 0.06f, 0.24f), new Color(0.86f, 0.20f, 0.37f), (float)rnd.NextDouble());
            TracerBacille(px, new Vector2(cx, cy), angle, longueur, epaisseur, courbe, rouge);
        }

        images = new Texture2D[NiveauxFlou];
        var courant = px;
        for (int n = 0; n < NiveauxFlou; n++)
        {
            if (n > 0) courant = Flou(courant, 2 + n);
            var tex = new Texture2D(Taille, Taille, TextureFormat.RGBA32, false);
            var avecCercle = (Color[])courant.Clone();
            MasqueRond(avecCercle);
            tex.SetPixels(avecCercle);
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            images[n] = tex;
        }
    }

    static void TracerBacille(Color[] px, Vector2 centre, float angle, float longueur, float epaisseur,
        float courbe, Color encre)
    {
        var axe = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        var cote = new Vector2(-axe.y, axe.x);
        int marge = Mathf.CeilToInt(longueur + epaisseur + Mathf.Abs(courbe) + 1f);
        int minX = Mathf.Max(0, (int)centre.x - marge), maxX = Mathf.Min(Taille - 1, (int)centre.x + marge);
        int minY = Mathf.Max(0, (int)centre.y - marge), maxY = Mathf.Min(Taille - 1, (int)centre.y + marge);
        for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                Vector2 delta = new Vector2(x, y) - centre;
                float t = Vector2.Dot(delta, axe);
                float point = Mathf.Clamp(t, -longueur, longueur);
                float traverse = Vector2.Dot(delta, cote) - courbe * (1f - point * point / (longueur * longueur));
                float distance = new Vector2(t - point, traverse).magnitude;
                float alpha = Mathf.Clamp01(epaisseur + 0.55f - distance);
                int i = y * Taille + x;
                px[i] = Color.Lerp(px[i], encre, alpha * 0.87f);
            }
    }

    static Color[] Flou(Color[] src, int r)
    {
        var tmp = new Color[src.Length];
        var dst = new Color[src.Length];
        for (int y = 0; y < Taille; y++)
            for (int x = 0; x < Taille; x++)
            {
                Color s = Color.clear; int c = 0;
                for (int k = -r; k <= r; k++) { int xx = x + k; if (xx < 0 || xx >= Taille) continue; s += src[y * Taille + xx]; c++; }
                tmp[y * Taille + x] = s / c;
            }
        for (int y = 0; y < Taille; y++)
            for (int x = 0; x < Taille; x++)
            {
                Color s = Color.clear; int c = 0;
                for (int k = -r; k <= r; k++) { int yy = y + k; if (yy < 0 || yy >= Taille) continue; s += tmp[yy * Taille + x]; c++; }
                dst[y * Taille + x] = s / c;
            }
        return dst;
    }

    static void MasqueRond(Color[] px)
    {
        float c = Taille / 2f, rayon = Taille / 2f - 2;
        for (int y = 0; y < Taille; y++)
            for (int x = 0; x < Taille; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float vignette = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(rayon * 0.73f, rayon, d));
                var couleur = Color.Lerp(px[y * Taille + x], new Color(0.025f, 0.03f, 0.06f), vignette);
                couleur.a = Mathf.Clamp01(rayon - d + 0.5f);
                px[y * Taille + x] = couleur;
            }
    }
}
