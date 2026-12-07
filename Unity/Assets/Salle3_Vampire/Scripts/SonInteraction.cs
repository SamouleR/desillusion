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

    void Prise(SelectEnterEventArgs _) => Jouer();
    void Lache(SelectExitEventArgs _) { if (aussiAuLacher) Jouer(); }

    public void Jouer()
    {
        if (clip == null) return;
        source.pitch = Random.Range(0.94f, 1.06f);
        source.PlayOneShot(clip, volume);
    }
}
