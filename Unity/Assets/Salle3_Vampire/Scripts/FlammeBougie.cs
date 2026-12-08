using UnityEngine;

/// <summary>Petite flamme de bougie qui vacille (taille et léger balancement), sans lumière : gratuit sur le Quest.</summary>
public class FlammeBougie : MonoBehaviour
{
    Vector3 taille;
    float graine;

    void Start()
    {
        taille = transform.localScale;
        graine = Random.value * 100f;
    }

    void Update()
    {
        float t = Time.time * 7f + graine;
        float n = Mathf.PerlinNoise(t, graine);
        transform.localScale = new Vector3(taille.x * (0.9f + 0.2f * n), taille.y * (0.8f + 0.4f * Mathf.PerlinNoise(graine, t * 1.3f)), taille.z * (0.9f + 0.2f * n));
        transform.localRotation = Quaternion.Euler((Mathf.PerlinNoise(t * 0.5f, 3f) - 0.5f) * 12f, 0, (Mathf.PerlinNoise(5f, t * 0.5f) - 0.5f) * 12f);
    }
}
