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
    [Tooltip("L'objet est figé au mur au départ et tombe normalement une fois lâché")] public bool libererApresPrise;

    public bool Trouve { get; private set; }

    XRBaseInteractable interactable;
    Parchemin texte;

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
        if (Trouve) return;
        Trouve = true;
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
        // Le parchemin reste là où l'indice a été trouvé (pas accroché à l'objet qu'on déplace)
        texte = Parchemin.Creer(null, transform.position + Vector3.up * hauteurTexte + decalageTexte, phrase, largeurTexte, tailleTexte);
        texte.Montrer();
    }

    void LateUpdate()
    {
        if (texte != null) texte.FaireFaceAuJoueur();
    }
}
