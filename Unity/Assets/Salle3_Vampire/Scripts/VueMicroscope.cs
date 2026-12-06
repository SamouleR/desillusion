using UnityEngine;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Vue dans le microscope (salle 3). Quand la lame est posée et que le joueur approche la tête de l'oculaire,
/// l'image des bacilles remplit son champ de vision. Elle est floue, et devient nette quand la molette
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
    [Tooltip("Distance tête - oculaire (m) pour regarder dedans")] public float distanceOeil = 0.2f;
    [Range(0, 1)] public float reglageNet = 0.65f;
    public float tolerance = 0.06f;

    public bool BacillesVus { get; private set; }

    const int Taille = 256;
    const int NiveauxFlou = 6;
    Texture2D[] images;
    GameObject vue;
    Material mat;
    TextMeshPro texte;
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
        bool lamePrete = platine != null && platine.LamePosee && cam != null;

        if (lamePrete && teteProche && !forceEditeur) PlacerSurOculaire();
        bool regarde = lamePrete && (teteProche || forceEditeur);

        if (vue != null) vue.SetActive(regarde);
        if (!regarde || vue == null) { tempsNet = 0; return; }

        float ecart = Mathf.Abs(molette.Valeur - reglageNet);
        int niveau = Mathf.Clamp(Mathf.RoundToInt(ecart / 0.08f), 0, NiveauxFlou - 1);
        mat.mainTexture = images[niveau];

        // la découverte ne compte que si l'image est vraiment dans le champ de vision
        Vector3 versVue = vue.transform.position - cam.transform.position;
        bool dansLeChamp = Vector3.Angle(cam.transform.forward, versVue) < 30f;

        if (!BacillesVus && dansLeChamp && ecart <= tolerance)
        {
            tempsNet += Time.deltaTime;
            if (tempsNet >= 1f) Decouvrir();
        }
        else tempsNet = 0;
    }

    // L'image est fixe dans le monde : posée dans l'oculaire, tournée vers le haut.
    // Si le joueur tourne la tête, elle sort de son champ de vision, comme un vrai microscope.
    void PlacerSurOculaire()
    {
        if (vue == null) CreerVue();
        vue.transform.SetPositionAndRotation(oculaire.position - Vector3.up * 0.02f, Quaternion.LookRotation(Vector3.down, Vector3.forward));
        vue.transform.localScale = Vector3.one * 0.12f;
    }

    // Mode éditeur (F7) : l'image est posée devant le joueur au moment où il appuie, puis ne bouge plus.
    void PlacerDevant(Camera cam)
    {
        if (vue == null) CreerVue();
        var t = cam.transform;
        vue.transform.SetPositionAndRotation(t.position + t.forward * 0.3f, Quaternion.LookRotation(t.forward, t.up));
        vue.transform.localScale = Vector3.one * 0.32f;
    }

    void Decouvrir()
    {
        BacillesVus = true;
        Carnet.Ajouter("vampire_bacilles_vus");
        if (texte != null) texte.gameObject.SetActive(true);
        Debug.Log("[Salle 3] Bacilles observés au microscope.");
    }

    void CreerVue()
    {
        vue = GameObject.CreatePrimitive(PrimitiveType.Quad);
        vue.name = "Vue microscope";
        Destroy(vue.GetComponent<Collider>());
        mat = new Material(Shader.Find("Sprites/Default"));
        mat.renderQueue = 3990;
        vue.GetComponent<Renderer>().sharedMaterial = mat;

        var go = new GameObject("Texte vue");
        go.transform.SetParent(vue.transform, false);
        go.transform.localPosition = new Vector3(0, -0.42f, -0.01f);
        texte = go.AddComponent<TextMeshPro>();
        texte.text = "Des bâtonnets rouges...\ncomme sur la planche de Koch !";
        texte.fontSize = 0.4f;
        texte.alignment = TextAlignmentOptions.Center;
        texte.rectTransform.sizeDelta = new Vector2(1.2f, 0.2f);
        texte.color = new Color(1f, 0.9f, 0.7f);
        texte.sortingOrder = 10;
        go.SetActive(BacillesVus);
    }

    void GenererImages()
    {
        var px = new Color[Taille * Taille];
        var fond = new Color(0.55f, 0.68f, 0.92f);
        var rouge = new Color(0.82f, 0.12f, 0.25f);
        for (int i = 0; i < px.Length; i++) px[i] = fond;

        var rnd = new System.Random(1882);
        for (int b = 0; b < 45; b++)
        {
            float cx = rnd.Next(30, Taille - 30), cy = rnd.Next(30, Taille - 30);
            float ang = (float)(rnd.NextDouble() * Mathf.PI);
            float lon = 8 + (float)rnd.NextDouble() * 10f;
            float dx = Mathf.Cos(ang), dy = Mathf.Sin(ang);
            for (float t = -lon; t <= lon; t += 0.5f)
                for (int ox = -1; ox <= 1; ox++)
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        int x = Mathf.RoundToInt(cx + dx * t) + ox, y = Mathf.RoundToInt(cy + dy * t) + oy;
                        if (x >= 0 && y >= 0 && x < Taille && y < Taille) px[y * Taille + x] = rouge;
                    }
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
                if (d > rayon) px[y * Taille + x] = Color.clear;
                else if (d > rayon - 12) px[y * Taille + x] = Color.Lerp(px[y * Taille + x], Color.black, (d - (rayon - 12)) / 12f);
            }
    }
}
