using System.Collections;
using UnityEngine;

public class PrehistoireNightmareSequence : MonoBehaviour
{
    public PortailSalle portail;
    public Salle salle;
    bool active;
    Light nightmareLight;

    public void Trigger()
    {
        if (salle == null) salle = FindFirstObjectByType<Salle>();
        if (portail == null) portail = FindFirstObjectByType<PortailSalle>();
        if (!active) { active = true; StartCoroutine(Sequence()); }
    }

    IEnumerator Sequence()
    {
        // Let the fire become readable before the nightmare overtakes the room.
        yield return new WaitForSeconds(1.7f);
        Transform shadows = null;
        foreach (var candidate in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (candidate.name == "17 - Apparitions du cauchemar") { shadows = candidate; break; }
        if (shadows != null) shadows.gameObject.SetActive(true);
        FindFirstObjectByType<PrehistoireAtmosphere>()?.NightmarePulse(4.9f);
        float baseFog = RenderSettings.fogDensity;
        RenderSettings.fog = true;
        var go = new GameObject("Lueur rouge du cauchemar");
        go.transform.position = new Vector3(0f, 1.7f, 1.9f);
        nightmareLight = go.AddComponent<Light>();
        nightmareLight.type = LightType.Point;
        nightmareLight.color = new Color(.65f, .015f, .005f);
        nightmareLight.range = 9f;
        nightmareLight.intensity = 0f;
        var particles = go.AddComponent<ParticleSystem>();
        var main = particles.main; main.startColor = new Color(.42f,.025f,.012f,.55f); main.startSize = .065f; main.startLifetime = 2.8f; main.startSpeed = .3f; main.maxParticles = 80;
        var emission = particles.emission; emission.rateOverTime = 18f;
        var shape = particles.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 1.8f;
        var shader = Shader.Find("Sprites/Default");
        Material particleMaterial = null;
        if (shader != null)
        {
            particleMaterial = new Material(shader) { name = "Grain rouge du cauchemar - runtime" };
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMaterial;
        }
        PlayNightmareImpact(go);
        float elapsed = 0f;
        while (elapsed < 4.2f)
        {
            elapsed += Time.deltaTime; float t = Mathf.Clamp01(elapsed / 4.2f); float pulse = Mathf.Sin(elapsed * 10f) * .5f + .5f;
            nightmareLight.intensity = Mathf.Lerp(0f, 3.8f, t) + pulse * 1.1f;
            RenderSettings.fogDensity = Mathf.Lerp(baseFog, .075f, t) + pulse * .012f;
            // In VR, moving the tracked camera against the player's head causes nausea.
            yield return null;
        }
        if (salle != null) salle.Terminer();
        if (portail != null) portail.Ouvrir();
        yield return new WaitForSeconds(.7f);
        if (shadows != null) shadows.gameObject.SetActive(false);
        RenderSettings.fogDensity = baseFog; nightmareLight.intensity = 1.4f;
        particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        yield return new WaitForSeconds(3f);
        if (particleMaterial != null) Destroy(particleMaterial);
    }

    static void PlayNightmareImpact(GameObject host)
    {
        const int sampleRate = 22050;
        int length = sampleRate;
        var samples = new float[length];
        var random = new System.Random(2719);
        for (int i = 0; i < length; i++)
        {
            float t = (float)i / sampleRate;
            float envelope = Mathf.Min(1f, t * 170f) * Mathf.Exp(-5.3f * t);
            float rumble = Mathf.Sin(2f * Mathf.PI * (67f * t - 15f * t * t));
            samples[i] = envelope * (rumble * .52f + ((float)random.NextDouble() * 2f - 1f) * .06f);
        }
        var clip = AudioClip.Create("Impact sourd du cauchemar", length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        var source = host.AddComponent<AudioSource>();
        source.spatialBlend = 0f;
        source.volume = .65f;
        source.PlayOneShot(clip);
        Destroy(clip, 3f);
    }
}
