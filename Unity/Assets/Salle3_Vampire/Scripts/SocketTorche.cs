using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>Support mural de la salle 3 : n'accepte que la torche. Posée dessus, elle continue d'éclairer.</summary>
public class SocketTorche : XRSocketInteractor
{
    static bool EstTorche(IXRInteractable i) => i != null && i.transform.GetComponent<TorcheFlamme>() != null;

    public override bool CanHover(IXRHoverInteractable interactable) => EstTorche(interactable) && base.CanHover(interactable);
    public override bool CanSelect(IXRSelectInteractable interactable) => EstTorche(interactable) && base.CanSelect(interactable);

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        Debug.Log($"[Salle 3] Torche posée sur {name}");
    }
}
