using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Aide progressive de la salle 3, quand le joueur bloque sur une étape :
///  niveau 1 : de fines poussières scintillent autour de l'objet utile (aucune lumière, aucun texte) ;
///  niveau 2 : une phrase vague ;
///  niveau 3 : une phrase claire qui dit quoi faire.
/// Les niveaux arrivent seuls avec le temps, ou tout de suite si le joueur demande
/// (bouton B ou Y de la manette, touche H dans l'éditeur).
/// Toute nouvelle découverte dans le carnet remet l'aide à zéro.
/// </summary>
public class AideSalle3 : MonoBehaviour
{
    [Serializable]
    public class Etape
    {
        public string nom;
        [Tooltip("Identifiant du carnet qui veut dire que l'étape est finie")]
        public string idTermine;
        [Tooltip("Objets montrés par la lueur (le premier actif est utilisé)")]
        public GameObject[] cibles;
        [Tooltip("Ligne « À faire » du carnet pendant cette étape")] public string objectif;
        [TextArea] public string aideVague;
        [TextArea] public string aideClaire;
    }

    public Etape[] etapes;
    [Tooltip("Faux pendant l'intro, l'arrivée le met à vrai")]
    public bool actif = true;
    public float delaiNiveau1 = 60f;
    public float delaiNiveau2 = 120f;
    public float delaiNiveau3 = 180f;
    [Tooltip("Son joué à chaque aide (chuchotement), facultatif")]
    public AudioSource sonAide;
    [Tooltip("Matériau additif des poussières d'aide (préparé par l'éditeur)")]
    public Material materiauPoussieres;

    int niveau;
    float temps;
    ParticleSystem poussieres;
    Transform cibleLueur;
    Etape etapePrecedente;

#if ENABLE_INPUT_SYSTEM
    InputAction demande;
#endif

    void OnEnable()
    {
        Carnet.EntreeAjoutee += Progres;
#if ENABLE_INPUT_SYSTEM
        demande = new InputAction("Demander une aide", InputActionType.Button);
        demande.AddBinding("<XRController>{LeftHand}/secondaryButton");
        demande.AddBinding("<XRController>{RightHand}/secondaryButton");
        demande.AddBinding("<Keyboard>/h");
        demande.Enable();
#endif
    }

    void OnDisable()
    {
        Carnet.EntreeAjoutee -= Progres;
#if ENABLE_INPUT_SYSTEM
        demande?.Disable();
        demande?.Dispose();
#endif
    }

    void Start()
    {
        // Pas de lumière : des poussières claires qui tournent doucement autour de l'objet
        var go = new GameObject("Poussières d'aide");
        go.transform.SetParent(transform, false);
        poussieres = go.AddComponent<ParticleSystem>();
        var main = poussieres.main;
        main.playOnAwake = false;
        poussieres.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
        main.startSpeed = 0.015f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.014f);
        main.startColor = new Color(0.85f, 0.9f, 1f, 0.55f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 40;
        var em = poussieres.emission;
        em.rateOverTime = 14f;
        var sh = poussieres.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.12f;
        var vel = poussieres.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(-0.01f, 0.01f);
        vel.y = new ParticleSystem.MinMaxCurve(0.01f, 0.03f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.01f, 0.01f);
        var col = poussieres.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = materiauPoussieres;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Progres(string id)
    {
        niveau = 0;
        temps = 0f;
        if (poussieres != null) poussieres.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    Etape EtapeCourante()
    {
        if (etapes == null) return null;
        foreach (var e in etapes)
            if (!Carnet.Contient(e.idTermine)) return e;
        return null;
    }

    void Update()
    {
        var etape = EtapeCourante();
        if (etape != etapePrecedente)
        {
            etapePrecedente = etape;
            Carnet.Objectif = etape != null ? etape.objectif : "";
        }
        if (!actif || etape == null) { if (poussieres != null && poussieres.isEmitting) poussieres.Stop(true, ParticleSystemStopBehavior.StopEmitting); return; }

        temps += Time.deltaTime;
        int voulu = temps >= delaiNiveau3 ? 3 : temps >= delaiNiveau2 ? 2 : temps >= delaiNiveau1 ? 1 : 0;

#if ENABLE_INPUT_SYSTEM
        if (demande != null && demande.WasPressedThisFrame())
        {
            voulu = Mathf.Min(niveau + 1, 3);
            // Le temps saute au niveau demandé pour ne pas redescendre
            temps = Mathf.Max(temps, voulu == 1 ? delaiNiveau1 : voulu == 2 ? delaiNiveau2 : delaiNiveau3);
            if (voulu == niveau) Donner(etape, niveau); // déjà au niveau 3 : on répète la phrase
        }
#endif
        if (voulu > niveau)
        {
            niveau = voulu;
            Donner(etape, niveau);
        }

        AnimerLueur(etape);
    }

    void Donner(Etape etape, int n)
    {
        Debug.Log($"[Salle 3] Aide niveau {n} : {etape.nom}");
        if (sonAide != null) sonAide.Play();
        if (n == 2 && !string.IsNullOrEmpty(etape.aideVague)) TexteDevantJoueur.Afficher(etape.aideVague, 7f);
        if (n == 3 && !string.IsNullOrEmpty(etape.aideClaire)) TexteDevantJoueur.Afficher(etape.aideClaire, 9f, new Color(1f, 0.9f, 0.7f));
    }

    void AnimerLueur(Etape etape)
    {
        if (poussieres == null) return;
        cibleLueur = null;
        if (niveau >= 1 && etape.cibles != null)
            foreach (var c in etape.cibles)
                if (c != null && c.activeInHierarchy) { cibleLueur = c.transform; break; }
        if (cibleLueur == null)
        {
            if (poussieres.isEmitting) poussieres.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            return;
        }
        poussieres.transform.position = Centre(cibleLueur);
        if (!poussieres.isEmitting) poussieres.Play();
    }

    /// <summary>Tests : force l'aide à un niveau (0 à 3) pour l'étape en cours.</summary>
    public void ForcerNiveau(int n)
    {
        var etape = EtapeCourante();
        if (etape == null) return;
        niveau = n;
        temps = n == 1 ? delaiNiveau1 : n == 2 ? delaiNiveau2 : n == 3 ? delaiNiveau3 : 0f;
        if (n >= 2) Donner(etape, n);
    }

    static Vector3 Centre(Transform t)
    {
        // Seulement les rendus visibles (les cubes cachés sous les modèles ont des limites vides)
        bool init = false;
        var b = new Bounds(t.position, Vector3.zero);
        foreach (var r in t.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer || r.bounds.size == Vector3.zero) continue;
            if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds);
        }
        return init ? b.center : t.position;
    }

}
