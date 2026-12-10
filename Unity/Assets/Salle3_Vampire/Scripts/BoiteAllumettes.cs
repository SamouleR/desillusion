using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Boîte d'allumettes de la fin (salle 3), à deux mains :
/// une main tient la boîte, l'autre attrape le tiroir : une allumette vient dans cette main.
/// On frotte la tête de l'allumette sur le grattoir (le côté brun de la boîte) pour l'enflammer.
/// Si la boîte tombe au sol ou sous le sol, elle revient sur le coffre.
/// Dans l'éditeur : F10 = une allumette déjà enflammée qui allume la bougie (test sans casque).
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class BoiteAllumettes : MonoBehaviour
{
    [Tooltip("Tiroir : on l'attrape avec l'autre main pour tirer une allumette")] public XRSimpleInteractable tiroir;
    [Tooltip("Côtés grattoirs (colliders en trigger)")] public Collider[] grattoirs;
    [Tooltip("Allumette modèle (désactivée), copiée à chaque tirage")] public Allumette modele;
    public BougieFinale bougie;
    public AudioSource sonTirer;

    XRGrabInteractable prise;
    Allumette courante;
    Pose depart;
    bool aideMontree;

    void Awake()
    {
        prise = GetComponent<XRGrabInteractable>();
        depart = new Pose(transform.position, transform.rotation);
    }

    void OnEnable()
    {
        prise.selectEntered.AddListener(SurPrise);
        if (tiroir != null) tiroir.selectEntered.AddListener(SurTiroir);
    }

    void OnDisable()
    {
        prise.selectEntered.RemoveListener(SurPrise);
        if (tiroir != null) tiroir.selectEntered.RemoveListener(SurTiroir);
    }

    void SurPrise(SelectEnterEventArgs _)
    {
        if (aideMontree) return;
        aideMontree = true;
        TexteDevantJoueur.Afficher("Avec l'autre main, attrape le tiroir\npour prendre une allumette,\npuis frotte-la sur le côté brun.", 6f);
    }

    void SurTiroir(SelectEnterEventArgs args) => StartCoroutine(Tirer(args.interactorObject));

    IEnumerator Tirer(IXRSelectInteractor main)
    {
        yield return null; // on laisse XRI finir la sélection du tiroir avant de la remplacer
        var gestion = tiroir.interactionManager;
        if (gestion == null) yield break;
        if (tiroir.isSelected) gestion.SelectExit(main, (IXRSelectInteractable)tiroir);
        if (!prise.isSelected || (courante != null && courante.gameObject != null)) yield break; // il faut tenir la boîte dans l'autre main
        var a = NouvelleAllumette(main.GetAttachTransform(tiroir).position);
        if (sonTirer != null) sonTirer.Play();
        gestion.SelectEnter(main, a.GetComponent<XRGrabInteractable>());
    }

    Allumette NouvelleAllumette(Vector3 position)
    {
        var go = Instantiate(modele.gameObject, position, transform.rotation, transform.parent);
        go.name = "Allumette";
        go.SetActive(true);
        courante = go.GetComponent<Allumette>();
        courante.grattoirs = grattoirs;
        courante.bougie = bougie;
        courante.boite = this;
        return courante;
    }

    /// <summary>Pour les tests sans casque : une allumette déjà enflammée.</summary>
    public Allumette AllumetteDeTest()
    {
        var a = NouvelleAllumette(transform.position + Vector3.up * 0.05f);
        a.Enflammer();
        return a;
    }

    /// <summary>L'esprit souffle : l'allumette en cours s'éteint aussi.</summary>
    public void Eteindre()
    {
        if (courante != null) courante.Eteindre();
    }

    void Update()
    {
#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.f10Key.wasPressedThisFrame)
        {
            var a = NouvelleAllumette(transform.position + Vector3.up * 0.05f);
            a.Enflammer();
            if (bougie != null) bougie.Allumer();
        }
#endif
        // tombée sous le sol, ou lâchée par terre : elle revient sur le coffre
        if (transform.position.y < 0.02f && !prise.isSelected)
        {
            var rb = GetComponent<Rigidbody>();
            if (rb != null) { if (!rb.isKinematic) rb.linearVelocity = Vector3.zero; rb.isKinematic = true; }
            if (rb != null) { rb.position = depart.position; rb.rotation = depart.rotation; }
            transform.SetPositionAndRotation(depart.position, depart.rotation);
        }
    }
}
