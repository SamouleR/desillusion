using UnityEngine;

/// <summary>Short tactile sounds for the three fire materials and ritual stones.</summary>
public class PrehistoireInteractionAudio : MonoBehaviour
{
    AudioSource source;
    AudioClip pickup, stone, error, success;

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = .75f;
        source.minDistance = 1f;
        source.maxDistance = 9f;
        source.volume = .35f;
        pickup = Tone("Objet trouvé", 510f, .12f, .08f);
        stone = Tone("Pierre du rituel", 245f, .2f, .16f);
        error = Tone("Rituel interrompu", 126f, .3f, .27f);
        success = Tone("Feu éveillé", 390f, .5f, .1f);
    }

    static AudioClip Tone(string name, float startHz, float lengthSeconds, float drift)
    {
        const int rate = 22050;
        int count = Mathf.RoundToInt(rate * lengthSeconds);
        var buffer = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / rate;
            float phase = 2f * Mathf.PI * startHz * (t + drift * t * t);
            float envelope = Mathf.Min(1f, t * 180f) * Mathf.Min(1f, (lengthSeconds - t) * 180f);
            envelope *= Mathf.Exp(-4f * t / lengthSeconds);
            buffer[i] = (Mathf.Sin(phase) * .75f + Mathf.Sin(phase * 2f) * .13f) * envelope * .25f;
        }
        var clip = AudioClip.Create(name, count, 1, rate, false);
        clip.SetData(buffer, 0);
        return clip;
    }

    public void PlayPickup(Vector3 position) { Play(pickup, position); }
    public void PlayStone(Vector3 position) { Play(stone, position); }
    public void PlayError(Vector3 position) { Play(error, position); }
    public void PlaySuccess(Vector3 position) { Play(success, position); }

    void Play(AudioClip clip, Vector3 position)
    {
        if (clip == null) return;
        transform.position = position;
        source.PlayOneShot(clip);
    }

    void OnDestroy()
    {
        if (pickup != null) Destroy(pickup);
        if (stone != null) Destroy(stone);
        if (error != null) Destroy(error);
        if (success != null) Destroy(success);
    }
}
