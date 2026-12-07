using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Prise « collante » pour un seul objet (la torche) : un appui pour la prendre, on peut lâcher la gâchette,
/// un deuxième appui pour la lâcher. Les autres objets gardent la prise normale.
/// Principe : quand une main survole l'objet, elle passe en mode « Sticky » ; elle revient à son mode d'origine après.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class PriseCollante : MonoBehaviour
{
    XRGrabInteractable grab;
    readonly Dictionary<XRBaseInputInteractor, XRBaseInputInteractor.InputTriggerType> modesOrigine = new();

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        grab.hoverEntered.AddListener(Survol);
        grab.hoverExited.AddListener(FinSurvol);
        grab.selectExited.AddListener(Lache);
    }

    void OnDestroy()
    {
        foreach (var kv in modesOrigine) if (kv.Key != null) kv.Key.selectActionTrigger = kv.Value;
    }

    void Survol(HoverEnterEventArgs e)
    {
        if (e.interactorObject is XRBaseInputInteractor main && !modesOrigine.ContainsKey(main))
        {
            modesOrigine[main] = main.selectActionTrigger;
            main.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.Sticky;
        }
    }

    void FinSurvol(HoverExitEventArgs e)
    {
        if (e.interactorObject is XRBaseInputInteractor main && !(grab.isSelected && grab.interactorsSelecting.Contains(main)))
            Retablir(main);
    }

    void Lache(SelectExitEventArgs e)
    {
        // La main lâche la torche : si elle ne la survole plus, elle retrouve sa prise normale
        if (e.interactorObject is XRBaseInputInteractor main && !grab.interactorsHovering.Contains(main))
            Retablir(main);
    }

    void Retablir(XRBaseInputInteractor main)
    {
        if (modesOrigine.TryGetValue(main, out var mode)) { main.selectActionTrigger = mode; modesOrigine.Remove(main); }
    }
}
