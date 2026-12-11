using UnityEngine;

/// <summary>Loops the prehistoric ambience assigned by the editor installer.</summary>
public class PrehistoireAudioController : MonoBehaviour
{
    public AudioSource source;
    public AudioClip ambience;

    void Awake()
    {
        if (source == null) source = GetComponent<AudioSource>();
        if (source == null) source = gameObject.AddComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = .55f;
        if (ambience != null)
        {
            source.clip = ambience;
            source.Play();
        }
    }
}
