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
/// Bouton X (manette gauche) ou touche C dans l'éditeur : ouvre / ferme le carnet dans la main gauche.
/// Page de gauche : les découvertes de la salle en cours (« ? » tant qu'elles manquent).
/// Page de droite : ce qu'on a compris dans les salles précédentes, puis « À faire » (Carnet.Objectif).
/// À chaque nouvelle note décrite, un petit message rappelle d'ouvrir le carnet.
/// Les salles décrivent leurs entrées avec Carnet.Decrire(id, salle, texte).
/// </summary>
public class CarnetVisuel : MonoBehaviour
{
    public static CarnetVisuel Instance { get; private set; }

    const float LargeurPage = 0.16f, HauteurPage = 0.21f;
    Transform livre, mainGauche, cam;
    TextMeshPro pageGauche, pageDroite, rappel;
    Coroutine rappelEnCours;
    AudioSource son;
    bool ouvert;
    bool premiereNote = true;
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

    void SurScene(Scene s, LoadSceneMode m) { mainGauche = null; cam = null; Fermer(); }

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

    public void Basculer() { if (ouvert) Fermer(); else Ouvrir(); }

    public void Ouvrir()
    {
        ouvert = true;
        Remplir();
        livre.gameObject.SetActive(true);
        rappel.gameObject.SetActive(false);
        if (son.clip != null) son.Play();
    }

    public void Fermer()
    {
        ouvert = false;
        if (livre != null) livre.gameObject.SetActive(false);
    }

    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        if (bouton != null && bouton.WasPressedThisFrame()) Basculer();
#endif
        if (cam == null && Camera.main != null) cam = Camera.main.transform;
        if (mainGauche == null) mainGauche = TrouverMainGauche();
        if (cam == null) return;

        if (ouvert)
        {
            // Le carnet est tenu dans la main gauche, tourné vers les yeux
            Vector3 pos = mainGauche != null
                ? mainGauche.position + mainGauche.forward * 0.09f + Vector3.up * 0.06f
                : cam.position + cam.forward * 0.42f - cam.up * 0.12f;
            livre.position = pos;
            livre.rotation = Quaternion.LookRotation(pos - cam.position, Vector3.up);
        }
        if (rappel.gameObject.activeSelf)
        {
            rappel.transform.position = cam.position + cam.forward * 0.9f - cam.up * 0.28f;
            rappel.transform.rotation = Quaternion.LookRotation(rappel.transform.position - cam.position, Vector3.up);
        }
    }

    static Transform TrouverMainGauche()
    {
        foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name == "Left Controller" || t.name == "LeftHand Controller" || t.name == "Left Hand") return t;
        return null;
    }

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
        string salle = Carnet.SalleCourante;
        var g = new StringBuilder();
        g.Append("<b>").Append(string.IsNullOrEmpty(salle) ? "Carnet" : salle).Append("</b>\n\n");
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

    // ---------- construction ----------

    void Construire()
    {
        livre = new GameObject("Livre").transform;
        livre.SetParent(transform, false);
        var couverture = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(couverture.GetComponent<Collider>());
        couverture.name = "Couverture";
        couverture.transform.SetParent(livre, false);
        couverture.transform.localPosition = new Vector3(0, 0, 0.006f);
        couverture.transform.localScale = new Vector3(LargeurPage * 2f + 0.016f, HauteurPage + 0.016f, 0.008f);
        couverture.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Sprites/Default")) { color = new Color(0.22f, 0.12f, 0.07f) };

        var tex = TexturePapier();
        pageGauche = Page("Page gauche", new Vector3(-LargeurPage / 2f - 0.002f, 0, 0), tex, -4f);
        pageDroite = Page("Page droite", new Vector3(LargeurPage / 2f + 0.002f, 0, 0), tex, 4f);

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

    TextMeshPro Page(string nom, Vector3 pos, Texture2D tex, float angle)
    {
        var page = new GameObject(nom).transform;
        page.SetParent(livre, false);
        page.localPosition = pos;
        page.localRotation = Quaternion.Euler(0, angle, 0);
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(q.GetComponent<Collider>());
        q.transform.SetParent(page, false);
        q.transform.localPosition = new Vector3(0, 0, 0.001f);
        q.transform.localScale = new Vector3(LargeurPage, HauteurPage, 1f);
        q.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = tex, color = new Color(0.86f, 0.82f, 0.72f) };

        var t = new GameObject("Texte");
        t.transform.SetParent(page, false);
        var tmp = t.AddComponent<TextMeshPro>();
        var police = Resources.Load<TMP_FontAsset>("Polices/IMFellEnglish SDF");
        if (police != null) tmp.font = police;
        tmp.fontSize = 0.105f;
        tmp.color = new Color(0.18f, 0.1f, 0.05f);
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.overflowMode = TextOverflowModes.Truncate;
        tmp.rectTransform.sizeDelta = new Vector2(LargeurPage - 0.022f, HauteurPage - 0.022f);
        tmp.sortingOrder = 1;
        return tmp;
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
