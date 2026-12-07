using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Livre de la bibliothèque : quand on le touche, son titre s'affiche en grand (le dos est petit).</summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public class LivreBibliotheque : MonoBehaviour
{
    public string titre;
    XRSimpleInteractable interaction;

    void Awake()
    {
        interaction = GetComponent<XRSimpleInteractable>();
        interaction.selectEntered.AddListener(Lire);
    }

    void OnDestroy() { if (interaction != null) interaction.selectEntered.RemoveListener(Lire); }

    void Lire(SelectEnterEventArgs _)
    {
        if (!string.IsNullOrEmpty(titre)) TexteDevantJoueur.Afficher("« " + titre + " »", 3f);
    }
}
