using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Phases 4 et sortie de la salle 3.
/// - Quand les bacilles ont été vus ET que l'enquête est complète (corps, registre, froid) :
///   les cartes d'explication apparaissent sous le tableau, avec un message pour y aller.
/// - Quand les 3 cartes sont justes : l'esprit se dissout, le corps devient une planche,
///   le père prend la parole avant la sortie.
/// - Puis des particules bleues entourent le joueur et la salle 4 se charge.
/// </summary>
public class RevelationCrypte : MonoBehaviour
{
    public GameObject cartes;
    public SocketCarte[] emplacements;
    public IllusionCrypte illusion;
    public Renderer corps;
    public Color couleurPlanche = new Color(0.93f, 0.88f, 0.75f);
    public Transform positionPhrase;
    public AudioSource voixPere;
    public string phraseFinale = "« Ce n'est pas elle...\nc'est en nous. »";
    public string sceneSuivante = "Salle4_Futur";
    public float attenteAvantSortie = 6f;
    [Tooltip("Entrées du carnet nécessaires avant que les cartes apparaissent")]
    public string[] indicesRequis = { "vampire_corps_examine", "vampire_registre", "vampire_froid", "vampire_bacilles_vus" };
    [Tooltip("Son joué quand les cartes apparaissent, facultatif")]
    public AudioSource sonCartes;
    [Tooltip("Cloche jouée à chaque énigme réussie (indice clé, bonne combinaison)")]
    public AudioSource sonValidation;
    [Tooltip("Coup sourd quand la combinaison de cartes est fausse")]
    public AudioSource sonRefus;
    [Tooltip("Souffle pendant la transition en pixels de la sortie")]
    public AudioClip sonTransition;
    [Header("Mission finale : allumer la bougie, lire la lettre, l'esprit souffle")]
    public BoiteAllumettes boite;
    public BougieFinale bougieFinale;
    [Tooltip("Souffle de l'esprit qui éteint tout")] public AudioSource sonSouffle;

    bool revele, cartesMontrees;

    void Awake()
    {
        if (cartes != null) cartes.SetActive(false);
        if (boite != null) boite.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        Carnet.EntreeAjoutee += SurCarnet;
        SocketCarte.CartePosee += SurCarte;
    }

    void OnDisable()
    {
        Carnet.EntreeAjoutee -= SurCarnet;
        SocketCarte.CartePosee -= SurCarte;
    }

    void SurCarnet(string id)
    {
        if (System.Array.IndexOf(indicesRequis, id) >= 0 && sonValidation != null) sonValidation.Play();
        if (cartesMontrees || cartes == null) return;
        bool complet = true;
        foreach (var r in indicesRequis) if (!Carnet.Contient(r)) complet = false;
        if (complet)
        {
            cartesMontrees = true;
            cartes.SetActive(true);
            if (sonCartes != null) sonCartes.Play();
            Carnet.Ajouter("vampire_cartes");
            TexteDevantJoueur.Afficher("Tu as tous les indices.\nSur le tableau du médecin, place chaque carte\nface au signe qu'elle explique.", 7f);
            Debug.Log("[Salle 3] Toutes les pièces sont réunies : les cartes apparaissent.");
        }
        else if (id == "vampire_bacilles_vus")
            TexteDevantJoueur.Afficher("Des bacilles... mais il manque encore des indices.\nOuvre ton carnet (bouton X).", 6f);
    }

    // Aucune indication pendant la pose : on vérifie seulement quand les 3 cartes sont posées
    void SurCarte(SocketCarte _)
    {
        if (revele) return;
        foreach (var e in emplacements) if (e == null || e.Occupant == null) return;
        bool toutJuste = true;
        foreach (var e in emplacements) if (!e.Juste) toutJuste = false;
        if (toutJuste)
        {
            revele = true;
            foreach (var e in emplacements) e.Valider();
            if (sonValidation != null) sonValidation.Play();
            if (LumiereProgression.Instance != null) LumiereProgression.Instance.Avancer(true);
            StartCoroutine(MissionFinale());
        }
        else
        {
            if (sonRefus != null) sonRefus.Play();
            if (LumiereProgression.Instance != null) LumiereProgression.Instance.Erreur();
            TexteDevantJoueur.Afficher("Ce n'est pas la bonne explication.\nRelis ton carnet et réessaie.", 4f);
            foreach (var e in emplacements) e.Refuser(1.2f);
            Debug.Log("[Salle 3] Mauvaise combinaison de cartes : elles reviennent à leur place.");
        }
    }

    /// <summary>
    /// Une boîte d'allumettes apparaît : le joueur allume la bougie du coffre pour lire une lettre anonyme.
    /// Une fois lue, l'esprit apparaît près du cercueil et souffle : tout s'éteint, puis la phrase finale.
    /// </summary>
    IEnumerator MissionFinale()
    {
        if (boite != null && bougieFinale != null)
        {
            yield return new WaitForSeconds(2.5f);
            boite.gameObject.SetActive(true);
            Carnet.Objectif = "Allumer la bougie posée sur le coffre et lire la dernière lettre.";
            TexteDevantJoueur.Afficher("Une boîte d'allumettes est apparue sur le coffre.\nAllume la bougie : une dernière lettre attend.", 7f);
            Debug.Log("[Salle 3] Mission finale : boîte d'allumettes posée sur le coffre.");
            while (!bougieFinale.Lue) yield return null;
            yield return new WaitForSeconds(0.8f);

            // l'esprit apparaît près du cercueil, puis souffle
            if (illusion != null) StartCoroutine(illusion.Dissoudre());
            yield return new WaitForSeconds(1.5f);
            if (sonSouffle != null) sonSouffle.Play();
            bougieFinale.Eteindre();
            boite.Eteindre();
            if (LumiereProgression.Instance != null) LumiereProgression.Instance.Souffler();
            Debug.Log("[Salle 3] L'esprit souffle : tout s'éteint.");
            yield return new WaitForSeconds(1.6f);
        }
        yield return Reveler();
    }

    IEnumerator Reveler()
    {
        Debug.Log("[Salle 3] Révélation : ce n'est pas un vampire, c'est la tuberculose.");
        Carnet.Ajouter("vampire_revelation");

        if (illusion != null) yield return illusion.Dissoudre();

        // le corps devient une planche anatomique (greybox : changement de couleur)
        if (corps != null)
        {
            var bloc = new MaterialPropertyBlock();
            corps.GetPropertyBlock(bloc);
            bloc.SetColor("_BaseColor", couleurPlanche);
            bloc.SetColor("_Color", couleurPlanche);
            corps.SetPropertyBlock(bloc);
        }

        bool avecVoix = voixPere != null && voixPere.clip != null;
        if (positionPhrase != null)
        {
            var parchemin = Parchemin.Creer(null, positionPhrase.position, phraseFinale, 0.9f, 0.7f);
            parchemin.lettresParSeconde = 18f; // lentement : c'est la phrase finale
            parchemin.FaireFaceAuJoueur();
            parchemin.Montrer(animer: !avecVoix);
        }

        float tempsRestant = attenteAvantSortie;
        if (avecVoix)
        {
            voixPere.Play();
            float duree = voixPere.clip.length + 0.25f;
            yield return new WaitForSeconds(duree);
            tempsRestant = Mathf.Max(0.35f, tempsRestant - duree);
        }

        var salle = FindFirstObjectByType<Salle>();
        if (salle != null) salle.Terminer();

        yield return new WaitForSeconds(tempsRestant);

        // sortie : particules bleues autour du joueur, puis la vue se défait en pixels, puis salle 4
        if (Camera.main != null) CreerParticules(Camera.main.transform.position);
        yield return new WaitForSeconds(1.2f);
        if (Camera.main != null) yield return TransitionPixels.Fondu(Camera.main, 2.6f, true, sonTransition);
        if (!string.IsNullOrEmpty(sceneSuivante)) SceneManager.LoadScene(sceneSuivante);
    }

    void CreerParticules(Vector3 centre)
    {
        var go = new GameObject("Particules bleues (sortie)");
        go.transform.position = centre;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startColor = new Color(0.4f, 0.7f, 1f, 0.9f);
        main.startSize = 0.03f;
        main.startSpeed = 0.15f;
        main.startLifetime = 3f;
        main.maxParticles = 1500;
        var em = ps.emission;
        em.rateOverTime = 400f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 1.2f;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        rend.material = new Material(shader) { color = new Color(0.4f, 0.7f, 1f) };
        ps.Play();
    }
}
