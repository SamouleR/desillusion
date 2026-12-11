using UnityEngine;

/// <summary>
/// Phase 2 de la salle 3 : quand les 3 indices sont dans le carnet (corps, registre, froid),
/// l'enquête est finie et la table de labo s'éclaire pour montrer la suite.
/// </summary>
public class EnqueteCrypte : MonoBehaviour
{
    public string[] indicesRequis = { "vampire_corps_examine", "vampire_registre", "vampire_froid" };
    [Tooltip("Lumière (ou objet) activée quand l'enquête est finie")] public GameObject aActiver;

    public bool Terminee { get; private set; }

    void Awake()
    {
        if (aActiver != null) aActiver.SetActive(false);
    }

    void OnEnable() => Carnet.EntreeAjoutee += Verifier;
    void OnDisable() => Carnet.EntreeAjoutee -= Verifier;

    void Verifier(string _)
    {
        if (Terminee) return;
        foreach (var id in indicesRequis) if (!Carnet.Contient(id)) return;
        Terminee = true;
        if (aActiver != null) aActiver.SetActive(true);
        Debug.Log("[Salle 3] Enquête terminée : direction le laboratoire.");
    }
}
