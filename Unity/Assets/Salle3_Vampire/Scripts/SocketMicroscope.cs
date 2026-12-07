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
    [UnityEngine.Tooltip("Petit clic mécanique quand la lame se cale sur la platine, facultatif")]
    public UnityEngine.AudioClip sonPose;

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
        MarquerLamePosee();
    }

    /// <summary>Tests sans casque : fait comme si la lame préparée était posée.</summary>
    public void ForcerPourTest()
    {
        Carnet.Ajouter("vampire_lame_preparee");
        MarquerLamePosee();
    }

    void MarquerLamePosee()
    {
        if (LamePosee) return;
        LamePosee = true;
        Carnet.Ajouter("vampire_lame_posee");
        if (sonPose != null) UnityEngine.AudioSource.PlayClipAtPoint(sonPose, transform.position, 0.7f);
        Debug.Log("[Salle 3] Lame posée sur le microscope.");
        LameEnPlace?.Invoke();
    }
}
