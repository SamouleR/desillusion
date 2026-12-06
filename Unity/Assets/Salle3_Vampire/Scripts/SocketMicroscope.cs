using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Platine du microscope (salle 3) : n'accepte qu'une lame préparée.
/// Quand la lame est posée, l'étape suivante (vue au microscope + molette) peut commencer.
/// </summary>
public class SocketMicroscope : XRSocketInteractor
{
    public bool LamePosee { get; private set; }
    public System.Action LameEnPlace;

    static bool EstLamePreparee(IXRInteractable interactable)
    {
        var lame = interactable.transform.GetComponent<LameMicroscope>();
        return lame != null && lame.Preparee;
    }

    public override bool CanHover(IXRHoverInteractable interactable) =>
        base.CanHover(interactable) && EstLamePreparee(interactable);

    public override bool CanSelect(IXRSelectInteractable interactable) =>
        base.CanSelect(interactable) && EstLamePreparee(interactable);

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        if (LamePosee) return;
        LamePosee = true;
        Carnet.Ajouter("vampire_lame_posee");
        Debug.Log("[Salle 3] Lame posée sur le microscope.");
        LameEnPlace?.Invoke();
    }
}
