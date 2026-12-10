using TMPro;
using UnityEngine;

/// <summary>
/// Bougie éteinte posée sur le coffre, à côté d'une lettre anonyme dont l'encre ne se voit qu'à sa lumière.
/// Allumée (par l'allumette), la lettre devient lisible ; quand le joueur l'a lue, Lue passe à vrai.
/// </summary>
public class BougieFinale : MonoBehaviour
{
    public Transform meche;
    public GameObject flamme;
    public Light lumiere;
    public TextMeshPro texteLettre;
    public Transform lettre;
    public AudioSource sonAllumage;
    [Tooltip("Crépitement de la bougie allumée (en boucle)")] public AudioSource sonFeu;
    [Tooltip("Secondes à regarder la lettre pour la lire")] public float tempsLecture = 4f;
    [Tooltip("Au pire, la lettre est considérée lue après ce délai")] public float delaiMax = 15f;

    public bool Allumee { get; private set; }
    public bool Lue { get; private set; }

    float intensite, lecture, depuis, encre;

    void Awake()
    {
        if (lumiere != null) { intensite = lumiere.intensity; lumiere.enabled = false; }
        if (flamme != null) flamme.SetActive(false);
        if (texteLettre != null) texteLettre.alpha = 0f;
    }

    public void Allumer()
    {
        if (Allumee) return;
        Allumee = true;
        depuis = Time.time;
        if (flamme != null) flamme.SetActive(true);
        if (lumiere != null) lumiere.enabled = true;
        if (sonAllumage != null) sonAllumage.Play();
        if (sonFeu != null) sonFeu.Play();
        Carnet.Ajouter("vampire_bougie_finale");
        Debug.Log("[Salle 3] Bougie finale allumée : la lettre anonyme devient lisible.");
    }

    public void Eteindre()
    {
        Allumee = false;
        if (flamme != null) flamme.SetActive(false);
        if (lumiere != null) lumiere.enabled = false;
        if (sonFeu != null) sonFeu.Stop();
    }

    void Update()
    {
        // l'encre apparaît doucement à la lumière, et disparaît quand la bougie s'éteint
        encre = Mathf.MoveTowards(encre, Allumee ? 1f : 0f, Time.deltaTime / (Allumee ? 2.5f : 0.8f));
        if (texteLettre != null) texteLettre.alpha = encre;
        if (!Allumee) return;
        if (lumiere != null) lumiere.intensity = intensite * (0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 6f, 4f));
        if (Lue) return;

        var cam = Camera.main;
        if (cam != null && lettre != null)
        {
            Vector3 vers = lettre.position - cam.transform.position;
            bool regarde = vers.magnitude < 1.1f && Vector3.Angle(cam.transform.forward, vers) < 35f && encre > 0.8f;
            if (regarde) lecture += Time.deltaTime;
        }
        if (lecture >= tempsLecture || Time.time - depuis > delaiMax)
        {
            Lue = true;
            Carnet.Ajouter("vampire_lettre_anonyme");
        }
    }
}
