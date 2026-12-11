using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Projects moving animal-bone shadows on the cave wall; visual only, no attack.</summary>
public class PrehistoireShadowIllusions : MonoBehaviour
{
    public GameObject[] creatures;
    readonly System.Collections.Generic.List<Transform> spawned = new System.Collections.Generic.List<Transform>();

    void Start()
    {
        if (creatures == null || creatures.Length == 0) return;
        var source = new GameObject("Lumière qui projette les ombres").AddComponent<Light>();
        source.transform.SetParent(transform);
        source.transform.position = new Vector3(0f, 1.65f, 1.2f);
        source.type = LightType.Point;
        source.color = new Color(1f, .52f, .24f);
        source.range = 10f; source.intensity = 2f; source.shadows = LightShadows.Soft;
        for (int i = 0; i < Mathf.Min(3, creatures.Length); i++)
        {
            if (creatures[i] == null) continue;
            var instance = Instantiate(creatures[i], new Vector3(-1.3f + i * 1.3f, .6f, 3.6f), Quaternion.Euler(0, 20f * i, 0), transform);
            instance.name = "Silhouette animale " + (i + 1);
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            foreach (var collider in instance.GetComponentsInChildren<Collider>()) collider.enabled = false;
            spawned.Add(instance.transform);
        }
    }

    void Update()
    {
        for (int i = 0; i < spawned.Count; i++)
        {
            var creature = spawned[i];
            var position = creature.position;
            position.x = -1.3f + i * 1.3f + Mathf.Sin(Time.time * (.55f + i * .12f)) * .38f;
            position.y = .6f + Mathf.Sin(Time.time * .8f + i) * .1f;
            creature.position = position;
            creature.rotation = Quaternion.Euler(0, Mathf.Sin(Time.time * .7f + i) * 25f, 0);
        }
    }
}
