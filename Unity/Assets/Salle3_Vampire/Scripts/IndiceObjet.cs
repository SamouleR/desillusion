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
    [Tooltip("Objet à afficher quand l'indice est trouvé (ex. pages ouvertes)")] public GameObject aAfficher;
    [Tooltip("L'objet est figé au mur au départ et tombe normalement une fois lâché")] public bool libererApresPrise;

    public bool Trouve { get; private set; }

    XRBaseInteractable interactable;
    TextMeshPro texte;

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
        var go = new GameObject("Texte indice");
        texte = go.AddComponent<TextMeshPro>();
        texte.text = phrase;
        texte.fontSize = 0.5f;
        texte.alignment = TextAlignmentOptions.Center;
        texte.rectTransform.sizeDelta = new Vector2(0.9f, 0.3f);
        texte.color = new Color(1f, 0.9f, 0.7f);
        go.transform.position = transform.position + Vector3.up * hauteurTexte;
    }

    void LateUpdate()
    {
        if (texte == null || Camera.main == null) return;
        // la phrase reste au-dessus de l'endroit où l'objet a été trouvé, tournée vers le joueur
        var t = texte.transform;
        t.rotation = Quaternion.LookRotation(t.position - Camera.main.transform.position);
    }
}
