using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Objet figé sur son support au départ ; une fois pris puis lâché, il tombe normalement.</summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class LibererApresPrise : MonoBehaviour
{
    XRGrabInteractable grab;
    bool libere;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        grab.selectExited.AddListener(Lache);
    }

    void OnDestroy() { if (grab != null) grab.selectExited.RemoveListener(Lache); }

    void Lache(SelectExitEventArgs _)
    {
        if (!libere) StartCoroutine(Liberer());
    }

    IEnumerator Liberer()
    {
        yield return null;
        var rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.isKinematic = false; rb.useGravity = true; }
        libere = true;
    }
}
