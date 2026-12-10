using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Allumette tirée de la boîte (salle 3). On la tient dans une main et on frotte sa tête
/// sur le grattoir de la boîte, tenue dans l'autre main : assez de frottement rapide = elle s'enflamme.
/// Elle brûle quelques secondes ; approchée de la mèche de la bougie finale, elle l'allume.
/// Consumée ou lâchée, elle disparaît après un moment.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class Allumette : MonoBehaviour
{
    public Transform tete;
    public GameObject flamme;
    public Light lumiere;
    public Renderer rendTete;
    public Material teteNoircie;
    public AudioSource sonFrottement;
    public AudioSource sonCraquement;
    [HideInInspector] public Collider[] grattoirs;
    [HideInInspector] public BougieFinale bougie;
    [HideInInspector] public BoiteAllumettes boite;

    [Tooltip("Distance de frottement rapide (m) pour qu'elle prenne feu")] public float frottementNecessaire = 0.07f;
    [Tooltip("Vitesse minimale (m/s) de la tête sur le grattoir")] public float vitesseMin = 0.25f;
    public float dureeFlamme = 18f;

    public bool Allumee { get; private set; }
    bool consumee;
    float frotte, fin, intensite, lachee = -1f;
    Vector3 avant;
    XRGrabInteractable prise;

    void Awake()
    {
        prise = GetComponent<XRGrabInteractable>();
        if (lumiere != null) { intensite = lumiere.intensity; lumiere.enabled = false; }
        if (flamme != null) flamme.SetActive(false);
        prise.selectExited.AddListener(_ => lachee = Time.time);
        prise.selectEntered.AddListener(_ => lachee = -1f);
    }

    void Start() { if (tete != null) avant = tete.position; }

    public void Enflammer()
    {
        if (Allumee || consumee) return;
        Allumee = true;
        fin = Time.time + dureeFlamme;
        if (flamme != null) flamme.SetActive(true);
        if (lumiere != null) lumiere.enabled = true;
        if (sonCraquement != null) sonCraquement.Play();
        if (rendTete != null && teteNoircie != null) rendTete.sharedMaterial = teteNoircie;
        Vibrer(0.8f, 0.15f);
        Debug.Log("[Salle 3] Allumette enflammée.");
    }

    public void Eteindre()
    {
        if (!Allumee) return;
        Allumee = false;
        consumee = true;
        if (flamme != null) flamme.SetActive(false);
        if (lumiere != null) lumiere.enabled = false;
        if (lachee < 0f) lachee = Time.time; // elle disparaîtra un peu plus tard
    }

    void Vibrer(float force, float duree)
    {
        if (prise.firstInteractorSelecting is XRBaseInputInteractor main) main.SendHapticImpulse(force, duree);
    }

    void Update()
    {
        if (tete == null) return;
        Vector3 ici = tete.position;
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        float deplacement = Vector3.Distance(ici, avant);
        avant = ici;

        if (!Allumee && !consumee && prise.isSelected && grattoirs != null)
        {
            bool contact = false;
            foreach (var g in grattoirs)
                if (g != null && g.enabled && Vector3.Distance(g.ClosestPoint(ici), ici) < 0.012f) { contact = true; break; }
            if (contact && deplacement / dt > vitesseMin)
            {
                frotte += deplacement;
                Vibrer(0.25f, 0.03f);
                if (sonFrottement != null && !sonFrottement.isPlaying) sonFrottement.Play();
                if (frotte >= frottementNecessaire) Enflammer();
            }
            else frotte = Mathf.Max(0f, frotte - dt * 0.05f);
        }

        if (Allumee)
        {
            float reste = fin - Time.time;
            if (reste <= 0f) { Eteindre(); return; }
            float n = Mathf.PerlinNoise(Time.time * 11f, 2f);
            if (lumiere != null) lumiere.intensity = intensite * (0.75f + 0.5f * n) * Mathf.Clamp01(reste / 3f + 0.3f);
            if (flamme != null) flamme.transform.rotation = Quaternion.identity; // la flamme monte toujours
            if (bougie != null && !bougie.Allumee && bougie.meche != null && flamme != null
                && Vector3.Distance(flamme.transform.position, bougie.meche.position) < 0.08f)
                bougie.Allumer();
        }

        // lâchée (ou consumée puis lâchée) : elle disparaît après quelques secondes ; tombée sous le sol : tout de suite
        if ((lachee > 0f && Time.time - lachee > (Allumee ? 6f : 3f)) || transform.position.y < -0.5f)
            Destroy(gameObject);
    }
}
