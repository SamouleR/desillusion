using UnityEngine;

/// <summary>
/// La lumière raconte l'enquête (salle 3) :
/// - à chaque avancée, les flammes ont un sursaut puis la crypte reste un peu plus claire ;
/// - une énigme réussie (indice clé, bonnes cartes) donne un sursaut plus fort ;
/// - une erreur fait baisser les flammes un instant ;
/// - à la fin, l'esprit souffle : tout s'éteint sauf la lune.
/// TorcheFlamme et IllusionCrypte lisent LumiereProgression.Facteur ; les lumières fixes (lune) sont gérées ici.
/// </summary>
public class LumiereProgression : MonoBehaviour
{
    public static float Facteur = 1f;
    public static LumiereProgression Instance { get; private set; }

    [Tooltip("Gain de lumière gardé après chaque énigme réussie")] public float gainParEnigme = 0.07f;
    [Tooltip("Gain maximum (1 = lumière de départ)")] public float gainMax = 0.4f;
    [Tooltip("Entrées du carnet qui comptent comme énigmes réussies (sursaut fort)")]
    public string[] enigmes = { "vampire_corps_examine", "vampire_registre", "vampire_froid", "vampire_bacilles_vus" };

    float baseCible = 1f, sursaut, ombre;
    bool souffle;
    Light[] fixes;
    float[] basesFixes;
    float ambiantBase;

    void Awake() { Instance = this; Facteur = 1f; }

    void Start()
    {
        var toutes = FindObjectsByType<Light>(FindObjectsSortMode.None);
        var liste = new System.Collections.Generic.List<Light>();
        foreach (var l in toutes)
            if (l.GetComponentInParent<TorcheFlamme>() == null && l.GetComponent<LumiereLibre>() == null) liste.Add(l);
        // la bougie du labo est animée par IllusionCrypte
        var illusion = FindFirstObjectByType<IllusionCrypte>();
        if (illusion != null && illusion.bougie != null) liste.Remove(illusion.bougie);
        fixes = liste.ToArray();
        basesFixes = new float[fixes.Length];
        for (int i = 0; i < fixes.Length; i++) basesFixes[i] = fixes[i].intensity;
        ambiantBase = RenderSettings.ambientIntensity;
    }

    void OnEnable() => Carnet.EntreeAjoutee += SurCarnet;
    void OnDisable() { Carnet.EntreeAjoutee -= SurCarnet; Facteur = 1f; }

    void SurCarnet(string id)
    {
        if (souffle || id == null || !id.StartsWith("vampire_")) return;
        Avancer(System.Array.IndexOf(enigmes, id) >= 0);
    }

    /// <summary>Avancée : petit sursaut. Énigme : sursaut fort et la crypte reste plus claire.</summary>
    public void Avancer(bool enigme)
    {
        baseCible = Mathf.Min(1f + gainMax, baseCible + (enigme ? gainParEnigme : gainParEnigme * 0.3f));
        sursaut = Mathf.Max(sursaut, enigme ? 1f : 0.45f);
    }

    public void Erreur() => ombre = 1f;
    /// <summary>L'esprit souffle : flammes cachées, sons de feu coupés, lumières presque éteintes (la lune reste).</summary>
    public void Souffler()
    {
        souffle = true;
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            string n = r.name.ToLowerInvariant();
            if ((n.Contains("flamme") || n.Contains("feu")) && r.GetComponentInParent<LumiereLibre>() == null) r.enabled = false;
        }
        foreach (var ps in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            if (ps.GetComponentInParent<TorcheFlamme>() != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (a.name.StartsWith("Son : feu") || a.name.StartsWith("Son : bougie")) a.Stop();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        sursaut = Mathf.MoveTowards(sursaut, 0f, dt * 1.2f);
        ombre = Mathf.MoveTowards(ombre, 0f, dt * 0.6f);
        float cible = souffle ? 0.03f : baseCible * (1f + 0.7f * sursaut * sursaut) * (1f - 0.6f * ombre);
        Facteur = Mathf.Lerp(Facteur, cible, 1f - Mathf.Exp(-dt * (souffle ? 18f : 7f)));

        if (fixes != null)
            for (int i = 0; i < fixes.Length; i++)
                if (fixes[i] != null) fixes[i].intensity = basesFixes[i] * (souffle ? 0.7f : Mathf.Lerp(1f, Facteur, 0.4f));
        RenderSettings.ambientIntensity = ambiantBase * (souffle ? 0.5f : Mathf.Lerp(1f, Facteur, 0.6f));
    }
}

