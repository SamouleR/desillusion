using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Indice de la salle 3 trouvé en attrapant (ou en touchant) un objet : registre, thermomètre...
/// À la première prise : note dans le carnet, vibration, courte phrase au-dessus de l'objet.
/// </summary>
[RequireComponent(typeof(XRBaseInteractable))]
public class IndiceObjet : MonoBehaviour
{
    public string idCarnet;
    public string phrase;
    [Tooltip("Hauteur de la phrase au-dessus de l'objet (m)")] public float hauteurTexte = 0.25f;
    [Tooltip("Décalage de la phrase dans le monde (ex. pour l'éloigner d'un mur)")] public Vector3 decalageTexte;
    [Tooltip("Largeur et taille de la phrase")] public float largeurTexte = 0.45f, tailleTexte = 0.38f;
    [Tooltip("Objet à afficher quand l'indice est trouvé (ex. pages ouvertes)")] public GameObject aAfficher;
    [Tooltip("Texte écrit sur l'objet (ex. une page du registre) : la phrase s'y écrit à l'encre au lieu du parchemin flottant")] public TextMeshPro ecriture;
    [Tooltip("L'objet est figé au mur au départ et tombe normalement une fois lâché")] public bool libererApresPrise;
    [Header("Validation au regard (registre)")]
    [Tooltip("Coché : pas besoin de cliquer, il suffit de rester devant en le regardant")] public bool parRegard;
    [Tooltip("Entrées du carnet nécessaires avant que l'indice puisse être trouvé")] public string[] prerequis;
    public float tempsRegard = 3f, distanceRegard = 1.3f, angleRegard = 30f;
    [Tooltip("Son joué quand l'indice est trouvé (ex. page qu'on tourne)")] public AudioSource sonTrouve;

    public bool Trouve { get; private set; }
    /// <summary>Le parchemin affiché quand l'indice est trouvé (null s'il n'y en a pas).</summary>
    public Parchemin Texte => texte;

    XRBaseInteractable interactable;
    Parchemin texte;
    float regard;

    void Awake()
    {
        interactable = GetComponent<XRBaseInteractable>();
        interactable.selectEntered.AddListener(OnPrise);
        interactable.selectExited.AddListener(OnLache);
        if (aAfficher != null) aAfficher.SetActive(false);
    }

    void OnDestroy()
    {
        if (interactable == null) return;
        interactable.selectEntered.RemoveListener(OnPrise);
        interactable.selectExited.RemoveListener(OnLache);
    }

    void OnPrise(SelectEnterEventArgs args)
    {
        if (args.interactorObject is XRBaseInputInteractor main) main.SendHapticImpulse(0.4f, 0.12f);
        if (parRegard) return; // celui-ci se trouve en le regardant, pas en cliquant
        Trouver();
    }

    bool PrerequisOk()
    {
        if (prerequis == null) return true;
        foreach (var p in prerequis) if (!string.IsNullOrEmpty(p) && !Carnet.Contient(p)) return false;
        return true;
    }

    void Update()
    {
        if (!parRegard || Trouve || !PrerequisOk()) { regard = 0f; return; }
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 vers = transform.position - cam.transform.position;
        bool regarde = vers.magnitude <= distanceRegard && Vector3.Angle(cam.transform.forward, vers) <= angleRegard;
        regard = regarde ? regard + Time.deltaTime : Mathf.Max(0f, regard - Time.deltaTime);
        if (regard >= tempsRegard) Trouver();
    }

    public void Trouver()
    {
        if (Trouve) return;
        Trouve = true;
        if (sonTrouve != null) sonTrouve.Play();
        Carnet.Ajouter(idCarnet);
        if (aAfficher != null) aAfficher.SetActive(true);
        AfficherTexte();
        Debug.Log($"[Salle 3] Indice : {phrase}");
    }

    void OnLache(SelectExitEventArgs args)
    {
        if (libererApresPrise) StartCoroutine(Liberer());
    }

    IEnumerator Liberer()
    {
        yield return null; // laisser le XR Grab Interactable remettre son état avant
        var rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.isKinematic = false; rb.useGravity = true; }
        libererApresPrise = false;
    }

    void AfficherTexte()
    {
        if (string.IsNullOrEmpty(phrase)) return;
        if (ecriture != null) { StartCoroutine(Ecrire()); return; }
        // Le parchemin reste là où l'indice a été trouvé (pas accroché à l'objet qu'on déplace)
        texte = Parchemin.Creer(null, transform.position + Vector3.up * hauteurTexte + decalageTexte, phrase, largeurTexte, tailleTexte);
        texte.Montrer();
    }

    // la phrase apparaît sur la page, lettre après lettre, comme écrite à la plume
    IEnumerator Ecrire()
    {
        ecriture.text = phrase;
        ecriture.gameObject.SetActive(true);
        ecriture.ForceMeshUpdate();
        int n = ecriture.textInfo.characterCount;
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.8f, n / 22f))
        {
            ecriture.maxVisibleCharacters = Mathf.CeilToInt(n * t);
            yield return null;
        }
        ecriture.maxVisibleCharacters = n;
    }

    void LateUpdate()
    {
        if (texte != null) texte.FaireFaceAuJoueur();
    }
}
