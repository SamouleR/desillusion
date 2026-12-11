using UnityEngine;

/// <summary>
/// Suit les 3 signes du corps (salle 3). Quand les 3 sont trouvés, l'étape « corps » de l'enquête est finie.
/// Plus tard : déclenchera la suite (registre, labo...).
/// </summary>
public class EnqueteCorps : MonoBehaviour
{
    public IndiceLoupe[] signes;
    public bool Terminee { get; private set; }

    void OnEnable() => IndiceLoupe.SigneTrouve += Verifier;
    void OnDisable() => IndiceLoupe.SigneTrouve -= Verifier;

    void Verifier(IndiceLoupe _)
    {
        if (Terminee || signes == null) return;
        foreach (var s in signes) if (s == null || !s.Trouve) return;
        Terminee = true;
        Carnet.Ajouter("vampire_corps_examine");
        Debug.Log("[Salle 3] Les 3 signes du corps sont notés.");
    }
}
