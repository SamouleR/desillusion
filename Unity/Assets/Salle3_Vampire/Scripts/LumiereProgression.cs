using System.Collections;
using UnityEngine;

/// <summary>
/// La lumière raconte l'enquête (salle 3) :
/// - énigme réussie : les flammes vacillent et s'éteignent presque, comme un courant d'air glacé,
///   avec un murmure, puis reviennent plus fortes et la cloche sonne (de plus en plus aiguë à chaque énigme) ;
/// - petite avancée : léger sursaut des flammes ;
/// - erreur : les flammes baissent un instant ;
/// - Nuit() (les 3 cartes posées) : tout s'éteint sauf la torche (BougieGardee) et la lune ;
/// - Souffler() (l'esprit) : la bougie du coffre s'éteint aussi ; la torche, elle, ne s'éteint jamais.
/// TorcheFlamme et IllusionCrypte demandent leur intensité à LumiereProgression.Pour(...).
/// </summary>
public class LumiereProgression : MonoBehaviour
{
    public static float Facteur = 1f;
    public static LumiereProgression Instance { get; private set; }

    [Tooltip("Gain de lumière gardé après chaque énigme réussie")] public float gainParEnigme = 0.07f;
    [Tooltip("Gain maximum (1 = lumière de départ)")] public float gainMax = 0.4f;
    [Tooltip("Entrées du carnet qui comptent comme énigmes réussies")]
    public string[] enigmes = { "vampire_corps_examine", "vampire_registre", "vampire_froid", "vampire_bacilles_vus" };
    [Tooltip("Cloche de validation : sa hauteur monte à chaque énigme (du grave vers l'aigu)")] public AudioSource cloche;
    public float hauteurDepart = 0.72f, hauteurParEnigme = 0.12f;
    [Tooltip("Murmure / souffle pendant le vacillement")] public AudioSource murmure;
    [Tooltip("Rafale de vent forte quand toutes les flammes s'éteignent")] public AudioSource rafale;

    float baseCible = 1f, sursaut, ombre, coupure = 1f;
    int nbEnigmes;
    bool nuit, souffle;
    Light[] fixes;
    float[] basesFixes;
    float ambiantBase;

    /// <summary>Multiplicateur d'intensité pour une flamme donnée (0 si elle doit être éteinte).</summary>
    public static float Pour(Component c)
    {
        var i = Instance;
        if (i == null) return 1f;
        bool gardee = c != null && c.GetComponentInParent<BougieGardee>() != null; // la torche ne s'éteint jamais
        if ((i.souffle || i.nuit) && !gardee) return 0f;
        return i.nuit ? 1f : FacteurApplique;
    }

    void Awake() { Instance = this; Facteur = 1f; }

    void Start()
    {
        var liste = new System.Collections.Generic.List<Light>();
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.GetComponentInParent<TorcheFlamme>() == null && l.GetComponent<LumiereLibre>() == null) liste.Add(l);
        var illusion = FindFirstObjectByType<IllusionCrypte>();
        if (illusion != null && illusion.bougie != null) liste.Remove(illusion.bougie); // animée par IllusionCrypte
        fixes = liste.ToArray();
        basesFixes = new float[fixes.Length];
        for (int i = 0; i < fixes.Length; i++) basesFixes[i] = fixes[i].intensity;
        ambiantBase = RenderSettings.ambientIntensity;
    }

    void OnEnable() => Carnet.EntreeAjoutee += SurCarnet;
    void OnDisable() { Carnet.EntreeAjoutee -= SurCarnet; Facteur = 1f; }

    void SurCarnet(string id)
    {
        if (nuit || souffle || id == null || !id.StartsWith("vampire_")) return;
        if (System.Array.IndexOf(enigmes, id) >= 0) Enigme();
        else sursaut = Mathf.Max(sursaut, 0.45f);
    }

    /// <summary>Énigme réussie : vacillement qui fait peur, retour plus fort, cloche plus aiguë que la précédente.</summary>
    public void Enigme()
    {
        baseCible = Mathf.Min(1f + gainMax, baseCible + gainParEnigme);
        StopAllCoroutines();
        StartCoroutine(Frisson(true));
    }

    /// <summary>Compatibilité : avancée simple ou énigme.</summary>
    public void Avancer(bool enigme) { if (enigme) Enigme(); else sursaut = Mathf.Max(sursaut, 0.45f); }

    public void Erreur() => ombre = 1f;

    IEnumerator Frisson(bool avecCloche)
    {
        if (murmure != null) { murmure.pitch = Random.Range(0.9f, 1.1f); murmure.Play(); }
        // les flammes sont soufflées par à-coups, comme si quelque chose passait dans la crypte
        float[] valeurs = { 0.15f, 0.9f, 0.05f, 0.5f, 0.02f, 0.02f, 0.35f, 0.04f };
        float[] durees = { 0.07f, 0.06f, 0.16f, 0.05f, 0.25f, 0.2f, 0.06f, 0.22f };
        for (int k = 0; k < valeurs.Length; k++) { coupure = valeurs[k]; yield return new WaitForSeconds(durees[k]); }
        coupure = 1f;
        sursaut = 1f; // retour en force
        if (avecCloche && cloche != null)
        {
            cloche.pitch = hauteurDepart + hauteurParEnigme * nbEnigmes;
            nbEnigmes++;
            cloche.Play();
        }
    }

    /// <summary>Les 3 cartes posées : toutes les flammes s'éteignent d'un coup, sauf la bougie de la bibliothèque.</summary>
    public void Nuit()
    {
        nuit = true;
        StopAllCoroutines();
        coupure = 1f;
        if (rafale != null) rafale.Play();
        CacherFlammes(false);
    }

    /// <summary>Le joueur rallume la torche avec une allumette : elle seule reprend vie dans le noir.</summary>
    public void Rallumer(Transform torche)
    {
        if (torche == null) return;
        if (torche.GetComponent<BougieGardee>() == null) torche.gameObject.AddComponent<BougieGardee>();
        foreach (var r in torche.GetComponentsInChildren<Renderer>(true))
        {
            string n = r.name.ToLowerInvariant();
            if (n.Contains("flamme") || n.Contains("feu")) r.enabled = true;
        }
        foreach (var ps in torche.GetComponentsInChildren<ParticleSystem>(true)) ps.Play(true);
        foreach (var a in torche.GetComponentsInChildren<AudioSource>(true))
            if (a.name.StartsWith("Son : feu")) a.Play();
    }

    /// <summary>L'esprit souffle : même la dernière bougie s'éteint, il ne reste que la lune.</summary>
    public void Souffler()
    {
        souffle = true;
        if (rafale != null) { rafale.Stop(); rafale.Play(); }
        CacherFlammes(false); // la torche (BougieGardee) reste allumée
    }

    void CacherFlammes(bool aussiGardees)
    {
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            string n = r.name.ToLowerInvariant();
            if (!(n.Contains("flamme") || n.Contains("feu"))) continue;
            if (r.GetComponentInParent<LumiereLibre>() != null) continue;
            if (!aussiGardees && r.GetComponentInParent<BougieGardee>() != null) continue;
            r.enabled = false;
        }
        foreach (var ps in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            if (ps.GetComponentInParent<TorcheFlamme>() != null && (aussiGardees || ps.GetComponentInParent<BougieGardee>() == null))
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if ((a.name.StartsWith("Son : feu") || a.name.StartsWith("Son : bougie")) && (aussiGardees || a.GetComponentInParent<BougieGardee>() == null))
                a.Stop();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        sursaut = Mathf.MoveTowards(sursaut, 0f, dt * 0.9f);
        ombre = Mathf.MoveTowards(ombre, 0f, dt * 0.6f);
        float lisse = baseCible * (1f + 0.9f * sursaut * sursaut) * (1f - 0.6f * ombre);
        Facteur = Mathf.Lerp(Facteur, lisse, 1f - Mathf.Exp(-dt * 7f)) ;
        float f = Facteur * coupure; // les coupures sont immédiates, pas lissées
        Facteur = Mathf.Max(0.0001f, Facteur);
        FacteurApplique = f;

        if (fixes != null)
            for (int i = 0; i < fixes.Length; i++)
                if (fixes[i] != null) fixes[i].intensity = basesFixes[i] * (nuit || souffle ? 1.1f : Mathf.Lerp(1f, f, 0.5f));
        RenderSettings.ambientIntensity = ambiantBase * (souffle ? 0.45f : nuit ? 0.6f : Mathf.Lerp(1f, f, 0.6f));
    }

    /// <summary>Facteur réellement appliqué cette image (avec les coupures du vacillement).</summary>
    public static float FacteurApplique = 1f;
}
