using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Aide progressive de la salle 3, quand le joueur bloque sur une étape :
///  niveau 1 : une lueur froide apparaît au-dessus de l'objet utile (aucun texte) ;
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

    int niveau;
    float temps;
    Light lueur;
    Transform cibleLueur;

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
        var go = new GameObject("Lueur d'aide");
        go.transform.SetParent(transform, false);
        lueur = go.AddComponent<Light>();
        lueur.type = LightType.Point;
        lueur.color = new Color(0.55f, 0.75f, 1f);
        lueur.range = 0.8f;
        lueur.shadows = LightShadows.None;
        lueur.enabled = false;
    }

    void Progres(string id)
    {
        niveau = 0;
        temps = 0f;
        lueur.enabled = false;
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
        if (!actif || etape == null) { if (lueur != null) lueur.enabled = false; return; }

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
        if (niveau < 1) { lueur.enabled = false; return; }
        cibleLueur = null;
        if (etape.cibles != null)
            foreach (var c in etape.cibles)
                if (c != null && c.activeInHierarchy) { cibleLueur = c.transform; break; }
        if (cibleLueur == null) { lueur.enabled = false; return; }

        lueur.enabled = true;
        lueur.transform.position = Centre(cibleLueur) + Vector3.up * 0.2f;
        lueur.intensity = 0.6f + 0.5f * Mathf.Sin(Time.time * 2.5f);
    }

    static Vector3 Centre(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return t.position;
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b.center;
    }
}
