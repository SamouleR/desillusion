using UnityEngine;

/// <summary>
/// Flamme de la torche (salle 3) : la lumière vacille et bouge un peu, comme un vrai feu.
/// C'est la source de lumière principale du joueur : la crypte est presque noire sans elle.
/// </summary>
public class TorcheFlamme : MonoBehaviour
{
    public Light lumiere;
    public float intensite = 0.8f;
    public float portee = 2.8f;
    [Range(0f, 1f)] public float vacillement = 0.25f;

    Vector3 positionDepart;
    float graine;

    void Start()
    {
        if (lumiere == null) lumiere = GetComponentInChildren<Light>();
        if (lumiere != null) positionDepart = lumiere.transform.localPosition;
        graine = Random.value * 100f;
    }

    void Update()
    {
        if (lumiere == null) return;
        float t = Time.time * 9f + graine;
        float n = Mathf.PerlinNoise(t, 0.3f) * 0.7f + Mathf.PerlinNoise(t * 2.3f, 1.7f) * 0.3f;
        lumiere.intensity = intensite * LumiereProgression.Pour(this) * (1f - vacillement + n * vacillement * 2f);
        lumiere.range = portee * (0.95f + 0.1f * n);
        lumiere.transform.localPosition = positionDepart + new Vector3(
            (Mathf.PerlinNoise(t * 0.7f, 5f) - 0.5f) * 0.02f, (n - 0.5f) * 0.015f, (Mathf.PerlinNoise(t * 0.7f, 9f) - 0.5f) * 0.02f);
    }
}
