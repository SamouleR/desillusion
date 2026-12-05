using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Portail de fin de salle : quand la tête du joueur entre dans le cercle,
/// la scène suivante est chargée. Fermé par défaut : la salle l'ouvre
/// quand l'énigme est résolue (Salle.Terminer()).
/// La scène suivante doit être dans File > Build Profiles > Scene List.
/// </summary>
public class PortailSalle : MonoBehaviour
{
    [Tooltip("Nom exact de la scène à charger")]
    public string sceneSuivante;

    [Tooltip("Rayon (m) autour du portail qui déclenche le passage")]
    public float rayon = 0.6f;

    [Tooltip("Coché : le portail est ouvert dès le début (pratique pour tester)")]
    public bool ouvertAuDepart;

    [SerializeField] GameObject visuelOuvert;

    public bool Ouvert { get; private set; }
    bool enChargement;

    void Awake()
    {
        Ouvert = ouvertAuDepart;
        if (visuelOuvert != null) visuelOuvert.SetActive(Ouvert);
    }

    public void Ouvrir()
    {
        Ouvert = true;
        if (visuelOuvert != null) visuelOuvert.SetActive(true);
    }

    void Update()
    {
        if (!Ouvert || enChargement || Camera.main == null || string.IsNullOrEmpty(sceneSuivante)) return;

        Vector3 tete = Camera.main.transform.position;
        Vector3 centre = transform.position;
        tete.y = centre.y = 0f;

        if (Vector3.Distance(tete, centre) <= rayon)
        {
            enChargement = true;
            SceneManager.LoadScene(sceneSuivante);
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Application.isPlaying && Ouvert ? Color.cyan : Color.gray;
        Gizmos.DrawWireSphere(transform.position, rayon);
    }
}
