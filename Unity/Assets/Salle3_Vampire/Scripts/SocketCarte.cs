using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Emplacement d'un signe sur le tableau. N'importe quelle carte peut y être posée :
/// aucun retour pendant la pose. Quand les 3 emplacements sont remplis,
/// RevelationCrypte vérifie tout d'un coup (Valider / Refuser).
/// </summary>
public class SocketCarte : XRSocketInteractor
{
    public string idSigneAttendu;
    public GameObject validation;
    public GameObject refus;

    public CarteExplication Occupant { get; private set; }
    public bool Juste => Occupant != null && Occupant.idSigne == idSigneAttendu;
    public bool Verrouille { get; private set; }

    /// <summary>Une carte vient d'être posée (juste ou non).</summary>
    public static event System.Action<SocketCarte> CartePosee;

    float pauseJusqua;

    static CarteExplication Carte(IXRInteractable i) => i.transform.GetComponent<CarteExplication>();

    public override bool CanHover(IXRHoverInteractable interactable) =>
        Time.time >= pauseJusqua && base.CanHover(interactable) && Carte(interactable) != null
        && (Occupant == null || IsSelecting(interactable as IXRSelectInteractable));

    public override bool CanSelect(IXRSelectInteractable interactable)
    {
        if (!base.CanSelect(interactable)) return false;
        if (IsSelecting(interactable)) return true;
        return !Verrouille && Time.time >= pauseJusqua && Occupant == null && Carte(interactable) != null;
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        Occupant = Carte(args.interactableObject);
        if (Occupant != null) CartePosee?.Invoke(this);
    }

    protected override void OnSelectExited(SelectExitEventArgs args)
    {
        base.OnSelectExited(args);
        if (!Verrouille) Occupant = null;
    }

    /// <summary>Bonne combinaison : la carte reste en place et la coche apparaît.</summary>
    public void Valider()
    {
        Verrouille = true;
        if (Occupant != null) Occupant.Fixer(this);
        if (validation != null) validation.SetActive(true);
        if (refus != null) refus.SetActive(false);
        Carnet.Ajouter("vampire_explication_" + idSigneAttendu);
    }

    /// <summary>Mauvaise combinaison : croix un instant, puis la carte retourne à sa place.</summary>
    public void Refuser(float delai)
    {
        StartCoroutine(Ejecter(delai));
    }

    IEnumerator Ejecter(float delai)
    {
        if (refus != null) refus.SetActive(true);
        yield return new WaitForSeconds(delai);
        if (refus != null) refus.SetActive(false);
        var carte = Occupant;
        pauseJusqua = Time.time + 1f;
        if (hasSelection && interactionManager != null)
            interactionManager.SelectExit((IXRSelectInteractor)this, firstInteractableSelected);
        Occupant = null;
        if (carte != null) carte.Ranger();
    }
}
