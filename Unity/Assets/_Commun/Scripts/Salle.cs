using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Un seul par scène. Quand l'énigme est résolue, appelez Terminer() :
/// la découverte est ajoutée au carnet et le portail s'ouvre.
/// En test (éditeur ou build de développement), la touche F5 termine la salle.
/// </summary>
public class Salle : MonoBehaviour
{
    [Tooltip("Identifiant de la salle, ajouté au carnet à la fin (ex. vampire)")]
    public string idSalle;

    [Tooltip("Portail ouvert à la fin de la salle (vide pour la dernière salle)")]
    public PortailSalle portail;

    public bool Terminee { get; private set; }

    public void Terminer()
    {
        if (Terminee) return;
        Terminee = true;
        Carnet.Ajouter(idSalle);
        if (portail != null) portail.Ouvrir();
        Debug.Log($"[Salle] {idSalle} terminée");
    }

#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && ENABLE_INPUT_SYSTEM
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame) Terminer();
    }
#endif
}
