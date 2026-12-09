using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Boîte d'allumettes de la fin (salle 3). On la prend, gâchette = on craque une allumette.
/// La flamme tient quelques secondes ; approchée de la mèche de la bougie finale, elle l'allume.
/// Dans l'éditeur : F10 = craquer une allumette et allumer la bougie directement.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class BoiteAllumettes : MonoBehaviour
{
    public GameObject allumette;
    public GameObject flamme;
    public Light lumiere;
    public AudioSource sonCraquement;
    public BougieFinale bougie;
    public float dureeFlamme = 20f;
    public float distanceMeche = 0.09f;

    public bool Allumee { get; private set; }
    float fin, intensite;
    bool aideMontree;
    XRGrabInteractable prise;

    void Awake()
    {
        prise = GetComponent<XRGrabInteractable>();
        if (lumiere != null) intensite = lumiere.intensity;
        if (allumette != null) allumette.SetActive(false);
        Eteindre();
    }

    void OnEnable()
    {
        prise.activated.AddListener(SurGachette);
        prise.selectEntered.AddListener(SurPrise);
    }

    void OnDisable()
    {
        prise.activated.RemoveListener(SurGachette);
        prise.selectEntered.RemoveListener(SurPrise);
    }

    void SurGachette(ActivateEventArgs _) => Craquer();

    void SurPrise(SelectEnterEventArgs _)
    {
        if (aideMontree) return;
        aideMontree = true;
        TexteDevantJoueur.Afficher("Gâchette : craquer une allumette.\nApproche la flamme de la mèche.", 5f);
    }

    public void Craquer()
    {
        if (Allumee) return;
        if (allumette != null) allumette.SetActive(true);
        if (flamme != null) flamme.SetActive(true);
        if (lumiere != null) lumiere.enabled = true;
        Allumee = true;
        fin = Time.time + dureeFlamme;
        if (sonCraquement != null) sonCraquement.Play();
    }

    public void Eteindre()
    {
        Allumee = false;
        if (flamme != null) flamme.SetActive(false);
        if (lumiere != null) lumiere.enabled = false;
    }

    void Update()
    {
#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.f10Key.wasPressedThisFrame)
        {
            Craquer();
            if (bougie != null) bougie.Allumer();
        }
#endif
        if (!Allumee) return;
        if (Time.time > fin)
        {
            Eteindre();
            if (allumette != null) allumette.SetActive(false); // allumette consumée : on peut en craquer une autre
            return;
        }
        if (lumiere != null) lumiere.intensity = intensite * (0.75f + 0.5f * Mathf.PerlinNoise(Time.time * 11f, 2f));
        if (bougie != null && !bougie.Allumee && flamme != null && bougie.meche != null
            && Vector3.Distance(flamme.transform.position, bougie.meche.position) < distanceMeche)
            bougie.Allumer();
    }
}
