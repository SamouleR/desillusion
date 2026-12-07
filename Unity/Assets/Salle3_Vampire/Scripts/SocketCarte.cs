using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Emplacement d'un signe, avec un repère de validation et de refus.
/// </summary>
public class SocketCarte : XRSocketInteractor
{
    public string idSigneAttendu;
    public GameObject validation;
    public GameObject refus;
    public bool Juste { get; private set; }
    public static event System.Action<SocketCarte> CarteJuste;

    float derniereVibration;

    static CarteExplication Carte(IXRInteractable i) => i.transform.GetComponent<CarteExplication>();

    public override bool CanHover(IXRHoverInteractable interactable) =>
        !Juste && base.CanHover(interactable) && Carte(interactable) != null;

    public override bool CanSelect(IXRSelectInteractable interactable)
    {
        if (!base.CanSelect(interactable) || (Juste && !IsSelecting(interactable))) return false;
        var c = Carte(interactable);
        return c != null && c.idSigne == idSigneAttendu;
    }

    protected override void OnHoverEntered(HoverEnterEventArgs args)
    {
        base.OnHoverEntered(args);
        ActualiserRefus();
        var c = Carte(args.interactableObject);
        if (c == null || c.idSigne == idSigneAttendu || Time.time - derniereVibration < 0.5f) return;
        derniereVibration = Time.time;
        if (args.interactableObject is IXRSelectInteractable sel && sel.firstInteractorSelecting is XRBaseInputInteractor main)
            main.SendHapticImpulse(0.7f, 0.15f);
    }

    protected override void OnHoverExited(HoverExitEventArgs args)
    {
        base.OnHoverExited(args);
        ActualiserRefus();
    }

    void ActualiserRefus()
    {
        if (refus == null) return;
        if (!Juste)
            foreach (var objet in interactablesHovered)
            {
                var carte = Carte(objet);
                if (carte == null || carte.idSigne == idSigneAttendu) continue;
                refus.SetActive(true);
                return;
            }
        refus.SetActive(false);
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        var carte = Carte(args.interactableObject);
        if (Juste || carte == null || carte.idSigne != idSigneAttendu) return;
        Juste = true;
        carte.Fixer(this);
        if (validation != null) validation.SetActive(true);
        ActualiserRefus();
        Carnet.Ajouter("vampire_explication_" + idSigneAttendu);
        Debug.Log($"[Salle 3] Bonne explication pour : {idSigneAttendu}");
        CarteJuste?.Invoke(this);
    }
}
