using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Textes du carnet pour la salle 3 (ce que le joueur a compris), et petites étapes
/// qui servent à l'aide : torche prise, loupe prise.
/// </summary>
public class CarnetSalle3 : MonoBehaviour
{
    public const string Salle = "La crypte, 1892";
    public XRBaseInteractable torche;
    public XRBaseInteractable loupe;

    void Awake()
    {
        Carnet.Decrire("vampire_corps_examine", Salle, "Le corps : du sang à la bouche, un ventre gonflé, de longs ongles. Un vampire ?");
        Carnet.Decrire("vampire_registre", Salle, "Le registre : trois morts chez les Brown, tous avec la toux et l'amaigrissement.");
        Carnet.Decrire("vampire_froid", Salle, "-8 °C dans la crypte : ce froid conserve les corps.");
        Carnet.Decrire("vampire_bacilles_vus", Salle, "Le mouchoir d'Edwin au microscope : des bacilles de Koch.");
        Carnet.Decrire("vampire_lettre_anonyme", Salle, "Une lettre anonyme : « Ce n'est pas elle qui prend votre fils. Le même mal est dans nos poitrines. »");
        Carnet.Decrire("vampire_revelation", Salle, "Mercy n'est pas un vampire. C'est la tuberculose, qui passe d'un vivant à l'autre.");
    }

    void OnEnable()
    {
        if (torche != null) torche.selectEntered.AddListener(a => EnMain(a, "vampire_torche_prise"));
        if (loupe != null) loupe.selectEntered.AddListener(a => EnMain(a, "vampire_loupe_prise"));
    }

    // Un support (socket) qui tient l'objet ne compte pas : seulement une vraie main
    static void EnMain(SelectEnterEventArgs a, string id)
    {
        if (a.interactorObject is XRSocketInteractor) return;
        Carnet.Ajouter(id);
    }
}
