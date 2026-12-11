using UnityEngine;

/// <summary>Reusable ochre motes when materials or ritual stones react.</summary>
public class PrehistoireInteractionVfx : MonoBehaviour
{
    ParticleSystem particles;
    Material material;

    void Awake()
    {
        particles = gameObject.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .65f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.35f, .85f);
        main.startSize = new ParticleSystem.MinMaxCurve(.035f, .075f);
        main.startColor = new Color(.93f, .39f, .09f, .7f);
        main.maxParticles = 48;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = particles.emission;
        emission.rateOverTime = 0f;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = .12f;
        var color = particles.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(.35f, .14f, .05f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = gradient;
        var shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            material = new Material(shader) { name = "Éclats ocre - runtime" };
            particles.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        }
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public void Burst(Vector3 position, int count = 10)
    {
        transform.position = position;
        particles.Emit(Mathf.Clamp(count, 1, 24));
    }

    void OnDestroy() { if (material != null) Destroy(material); }
}
