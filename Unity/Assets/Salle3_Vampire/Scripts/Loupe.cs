using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Loupe du médecin (salle 3). Le point « Verre » est ce qui doit s'approcher des indices du corps.
/// Ne compte que si le joueur la tient en main.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class Loupe : MonoBehaviour
{
    public Transform verre;
    XRGrabInteractable grab;

    public static Loupe Instance { get; private set; }
    public bool EnMain => grab != null && grab.isSelected;
    public Vector3 PositionVerre => verre != null ? verre.position : transform.position;

    void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        Instance = this;
    }

    public void Vibrer(float force = 0.5f, float duree = 0.15f)
    {
        if (grab != null && grab.firstInteractorSelecting is XRBaseInputInteractor main)
            main.SendHapticImpulse(force, duree);
    }
}
