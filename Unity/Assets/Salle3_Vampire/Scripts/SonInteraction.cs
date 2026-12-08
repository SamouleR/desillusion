using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Joue un petit son quand on attrape (ou touche) un objet : papier, page, verre...
/// Le son part de l'objet (3D), avec une légère variation de hauteur pour ne pas sonner répétitif.
/// </summary>
[RequireComponent(typeof(XRBaseInteractable))]
public class SonInteraction : MonoBehaviour
{
    public AudioClip clip;
    [Range(0, 1)] public float volume = 0.6f;
    public bool aussiAuLacher;
    [Tooltip("Ne joue que quand l'objet est posé sur un support (ex. la lame sur le microscope), pas quand on le prend en main")]
    public bool seulementSurSupport;
    [Tooltip("Temps minimum entre deux sons : appuyer 10 fois d'affilée ne fait pas 10 bruits")]
    public float delaiMin = 1.5f;

    float dernier = -10f;

    AudioSource source;
    XRBaseInteractable interactable;

    void Awake()
    {
        interactable = GetComponent<XRBaseInteractable>();
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 0.4f;
        source.maxDistance = 4f;
        source.dopplerLevel = 0f;
        interactable.selectEntered.AddListener(Prise);
        interactable.selectExited.AddListener(Lache);
    }

    void OnDestroy()
    {
        if (interactable == null) return;
        interactable.selectEntered.RemoveListener(Prise);
        interactable.selectExited.RemoveListener(Lache);
    }

    void Prise(SelectEnterEventArgs a)
    {
        bool support = a.interactorObject is UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor;
        if (seulementSurSupport != support) return;
        Jouer();
    }

    void Lache(SelectExitEventArgs _) { if (aussiAuLacher && !seulementSurSupport) Jouer(); }

    public void Jouer()
    {
        if (clip == null) return;
        if (Time.time - dernier < delaiMin || source.isPlaying) return;
        dernier = Time.time;
        source.pitch = Random.Range(0.94f, 1.06f);
        source.PlayOneShot(clip, volume);
    }
}
