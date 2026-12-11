using UnityEngine;

/// <summary>
/// Lumière inquiétante en haut de l'escalier : elle tremble comme une flamme lointaine,
/// et de temps en temps elle baisse d'un coup, comme si quelqu'un passait devant, là-haut.
/// </summary>
[RequireComponent(typeof(Light))]
public class LueurLugubre : MonoBehaviour
{
    public float intensite = 0.7f;
    [Tooltip("Une ombre passe toutes les X à Y secondes")] public Vector2 intervalle = new Vector2(6f, 14f);
    Light l;
    float prochain, passage = -10f, graine;

    void Awake() { l = GetComponent<Light>(); graine = Random.value * 100f; prochain = Time.time + Random.Range(intervalle.x, intervalle.y); }

    void Update()
    {
        float t = Time.time;
        // tremblement lent et irrégulier
        float f = 0.65f + 0.35f * Mathf.PerlinNoise(graine, t * 1.3f) + 0.08f * (Mathf.PerlinNoise(graine + 7f, t * 9f) - 0.5f);
        if (t > prochain) { passage = t; prochain = t + Random.Range(intervalle.x, intervalle.y); }
        // quelqu'un passe : la lumière s'assombrit puis revient (environ 1 s)
        float d = t - passage;
        if (d < 1.1f) f *= 1f - 0.85f * Mathf.Sin(Mathf.Clamp01(d / 1.1f) * Mathf.PI);
        l.intensity = intensite * f;
    }
}
