using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>Carte d'explication (salle 3) à poser sur le bon signe du tableau.</summary>
[RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
public class CarteExplication : MonoBehaviour, IXRSelectFilter
{
    [Tooltip("Signe auquel cette carte correspond : bouche, ventre ou ongles")]
    public string idSigne;

    XRGrabInteractable prise;
    Rigidbody corps;
    Pose repos;
    SocketCarte emplacement;
    Coroutine retour;

    public bool canProcess => isActiveAndEnabled;

    void Awake()
    {
        prise = GetComponent<XRGrabInteractable>();
        corps = GetComponent<Rigidbody>();
        repos = new Pose(transform.position, transform.rotation);
    }

    void OnEnable()
    {
        prise.selectFilters.Add(this);
        prise.selectExited.AddListener(SurLacher);
    }

    void OnDisable()
    {
        prise.selectFilters.Remove(this);
        prise.selectExited.RemoveListener(SurLacher);
        if (retour != null) StopCoroutine(retour);
        retour = null;
    }

    public bool Process(IXRSelectInteractor interactor, IXRSelectInteractable _) =>
        emplacement == null || interactor == emplacement;

    public void Fixer(SocketCarte socket) => emplacement = socket;

    void SurLacher(SelectExitEventArgs _)
    {
        if (emplacement != null || !isActiveAndEnabled) return;
        if (retour != null) StopCoroutine(retour);
        retour = StartCoroutine(RangerSiLibre());
    }

    /// <summary>Renvoie la carte à sa place de départ (mauvaise combinaison sur le tableau).</summary>
    public void Ranger()
    {
        if (emplacement != null) return;
        if (!corps.isKinematic) { corps.linearVelocity = Vector3.zero; corps.angularVelocity = Vector3.zero; }
        corps.position = repos.position;
        corps.rotation = repos.rotation;
        transform.SetPositionAndRotation(repos.position, repos.rotation);
    }

    IEnumerator RangerSiLibre()
    {
        // Laisser au socket le temps de saisir la carte lâchée dans son volume.
        yield return new WaitForSeconds(0.45f);
        if (emplacement == null && !prise.isSelected)
        {
            corps.position = repos.position;
            corps.rotation = repos.rotation;
            transform.SetPositionAndRotation(repos.position, repos.rotation);
        }
        retour = null;
    }
}
