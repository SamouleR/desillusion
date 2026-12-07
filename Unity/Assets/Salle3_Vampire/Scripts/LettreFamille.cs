using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Permet de relire la lettre sans se pencher contre le pupitre.</summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public class LettreFamille : MonoBehaviour
{
    const string Lettre = "Colorado Springs, décembre 1891\n\n" +
        "Mon cher père,\nJe tousse encore toutes les nuits.\nMes habits flottent sur moi.\n" +
        "J’espère que Lena se porte mieux.\n\nTon fils, Edwin";

    XRSimpleInteractable interaction;

    void Awake()
    {
        interaction = GetComponent<XRSimpleInteractable>();
        interaction.selectEntered.AddListener(Lire);
    }

    void OnDestroy() => interaction.selectEntered.RemoveListener(Lire);

    void Lire(SelectEnterEventArgs _) => TexteDevantJoueur.Afficher(Lettre, 12f);
}
