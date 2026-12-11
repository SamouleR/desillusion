using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>Lights the hearth when the player completes the fire ritual.</summary>
public class PrehistoireFireEffect : MonoBehaviour
{
    public Light fireLight;
    public GameObject flameVisual;
    public ParticleSystem smoke;
    public AudioSource fireAudio;

    [Tooltip("Connect the external scent controller here when its Unity receiver is available.")]
    public UnityEvent onIgnited;

    bool ignited;
    ParticleSystem sparks;
    Material particleMaterial;
    float lightLevel;

    public void CreateParticles(Vector3 position)
    {
        var host = new GameObject("Flammes du foyer");
        host.transform.position = position;
        host.transform.SetParent(transform, true);
        smoke = host.AddComponent<ParticleSystem>();
        var main = smoke.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.25f, .7f);
        main.startSize = new ParticleSystem.MinMaxCurve(.12f, .3f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, .23f, .025f, .9f), new Color(1f, .66f, .09f, .65f));
        main.maxParticles = 50;
        var emission = smoke.emission;
        emission.rateOverTime = 27f;
        var shape = smoke.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = .32f;
        var renderer = smoke.GetComponent<ParticleSystemRenderer>();
        var shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            particleMaterial = new Material(shader) { name = "Flammes préhistoriques - runtime" };
            renderer.sharedMaterial = particleMaterial;
        }
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public void Ignite()
    {
        if (ignited) return;
        ignited = true;
        if (flameVisual != null) flameVisual.SetActive(true);
        if (smoke != null) smoke.Play();
        CreateSparks();
        if (sparks != null) sparks.Play();
        if (fireAudio != null)
        {
            fireAudio.loop = true;
            fireAudio.spatialBlend = 1f;
            if (fireAudio.clip != null) fireAudio.Play();
        }
        onIgnited?.Invoke();
        StartCoroutine(RaiseLight());
    }

    void CreateSparks()
    {
        if (sparks != null) return;
        if (particleMaterial == null)
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader != null) particleMaterial = new Material(shader) { name = "Étincelles préhistoriques - runtime" };
        }
        var go = new GameObject("Étincelles du feu");
        go.transform.SetParent(transform);
        go.transform.position = new Vector3(0f, .55f, -.2f);
        sparks = go.AddComponent<ParticleSystem>();
        var main = sparks.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.4f, .85f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.35f, .9f);
        main.startSize = new ParticleSystem.MinMaxCurve(.018f, .045f);
        main.startColor = new Color(1f, .47f, .08f, .8f);
        main.maxParticles = 24;
        var emission = sparks.emission;
        emission.rateOverTime = 8f;
        var shape = sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = .22f;
        var renderer = sparks.GetComponent<ParticleSystemRenderer>();
        if (particleMaterial != null) renderer.sharedMaterial = particleMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    IEnumerator RaiseLight()
    {
        if (fireLight == null) yield break;
        float elapsed = 0f;
        while (elapsed < 1.5f)
        {
            elapsed += Time.deltaTime;
            lightLevel = Mathf.SmoothStep(0f, 2.7f, Mathf.Clamp01(elapsed / 1.5f));
            yield return null;
        }
        lightLevel = 2.7f;
    }

    void Update()
    {
        if (!ignited || fireLight == null) return;
        fireLight.intensity = lightLevel * Mathf.Lerp(.84f, 1.15f,
            Mathf.PerlinNoise(Time.time * 6f, .4f));
    }

    void OnDestroy()
    {
        if (particleMaterial != null) Destroy(particleMaterial);
    }
}
