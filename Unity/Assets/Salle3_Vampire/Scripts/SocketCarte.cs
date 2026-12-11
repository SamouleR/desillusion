using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Emplacement du tableau (salle 3) pour un signe. N'accepte que la bonne carte d'explication.
/// Une mauvaise carte approchée fait vibrer la main et ne s'accroche pas.
/// </summary>
public class SocketCarte : XRSocketInteractor
{
    public string idSigneAttendu;
    public bool Juste { get; private set; }
    public static event System.Action<SocketCarte> CarteJuste;

    float derniereVibration;

    static CarteExplication Carte(IXRInteractable i) => i.transform.GetComponent<CarteExplication>();

    public override bool CanHover(IXRHoverInteractable interactable) =>
        base.CanHover(interactable) && Carte(interactable) != null;

    public override bool CanSelect(IXRSelectInteractable interactable)
    {
        if (!base.CanSelect(interactable)) return false;
        var c = Carte(interactable);
        return c != null && c.idSigne == idSigneAttendu;
    }

    protected override void OnHoverEntered(HoverEnterEventArgs args)
    {
        base.OnHoverEntered(args);
        var c = Carte(args.interactableObject);
        if (c == null || c.idSigne == idSigneAttendu || Time.time - derniereVibration < 0.5f) return;
        derniereVibration = Time.time;
        if (args.interactableObject is IXRSelectInteractable sel && sel.firstInteractorSelecting is XRBaseInputInteractor main)
            main.SendHapticImpulse(0.7f, 0.15f);
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        if (Juste) return;
        Juste = true;
        Carnet.Ajouter("vampire_explication_" + idSigneAttendu);
        Debug.Log($"[Salle 3] Bonne explication pour : {idSigneAttendu}");
        CarteJuste?.Invoke(this);
    }
}
