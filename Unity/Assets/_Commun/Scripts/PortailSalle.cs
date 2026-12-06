using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Portail de fin de salle : quand la tête du joueur entre dans le cercle,
/// la scène suivante est chargée. Fermé (gris) par défaut, il devient cyan
/// quand la salle l'ouvre (Salle.Terminer()).
/// En test : F5 termine la salle (script Salle), F6 traverse le portail s'il est ouvert.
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
    Renderer rend;
    MaterialPropertyBlock bloc;

    static readonly Color Ferme = new Color(0.35f, 0.35f, 0.35f);
    static readonly Color Ouverte = new Color(0.2f, 0.9f, 1f);

    void Awake()
    {
        rend = GetComponent<Renderer>();
        bloc = new MaterialPropertyBlock();
        Ouvert = ouvertAuDepart;
        MettreAJourVisuel();
    }

    public void Ouvrir()
    {
        Ouvert = true;
        MettreAJourVisuel();
    }

    void MettreAJourVisuel()
    {
        if (visuelOuvert != null) visuelOuvert.SetActive(Ouvert);
        if (rend == null) return;
        rend.GetPropertyBlock(bloc);
        bloc.SetColor("_BaseColor", Ouvert ? Ouverte : Ferme);
        bloc.SetColor("_Color", Ouvert ? Ouverte : Ferme);
        rend.SetPropertyBlock(bloc);
    }

    void Update()
    {
        if (!Ouvert || enChargement || string.IsNullOrEmpty(sceneSuivante)) return;

#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.f6Key.wasPressedThisFrame)
        {
            Charger();
            return;
        }
#endif
        if (Camera.main == null) return;
        Vector3 tete = Camera.main.transform.position;
        Vector3 centre = transform.position;
        tete.y = centre.y = 0f;
        if (Vector3.Distance(tete, centre) <= rayon) Charger();
    }

    void Charger()
    {
        enChargement = true;
        Debug.Log($"[Portail] Chargement de {sceneSuivante}");
        SceneManager.LoadScene(sceneSuivante);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Application.isPlaying && Ouvert ? Color.cyan : Color.gray;
        Gizmos.DrawWireSphere(transform.position, rayon);
    }
}
