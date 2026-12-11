using UnityEngine;

/// <summary>Second step of the level: bring the collected materials back to the hearth.</summary>
public class ScenarioHearth : MonoBehaviour
{
    public GameObject kindlingPrefab;
    public GameObject pyritePrefab;
    public GameObject flintPrefab;
    bool prepared;

    void Awake()
    {
        // A generous interaction volume works with gaze, mouse and XR proximity.
        if (GetComponent<SphereCollider>() == null)
        {
            var interaction = gameObject.AddComponent<SphereCollider>();
            interaction.isTrigger = true;
            interaction.center = new Vector3(0, .7f, 0);
            interaction.radius = .8f;
        }
    }

    void Update()
    {
        if (prepared) return;
        var scenario = FindFirstObjectByType<PrehistoireScenario>();
        if (scenario == null || !scenario.AllCollected) return;
        var camera = Camera.main;
        if (camera == null) return;
        Vector3 player = camera.transform.position;
        Vector3 hearth = transform.position;
        if (new Vector2(player.x - hearth.x, player.z - hearth.z).magnitude < 1.15f &&
            Mathf.Abs(player.y - hearth.y) < 2.2f)
            Prepare();
    }

    void OnMouseDown() { Prepare(); }

    public void Prepare()
    {
        if (prepared) return;
        var scenario = FindFirstObjectByType<PrehistoireScenario>();
        if (scenario == null || !scenario.AllCollected) return;
        prepared = true;
        Place(kindlingPrefab, new Vector3(0, .07f, 0), .54f, "Petit bois préparé");
        Place(pyritePrefab, new Vector3(-.44f, .09f, .2f), .19f, "Pyrite déposée");
        Place(flintPrefab, new Vector3(.43f, .09f, .17f), .18f, "Silex déposé");
        scenario.PrepareHearth();
    }

    void Place(GameObject prefab, Vector3 offset, float size, string objectName)
    {
        if (prefab == null) return;
        var instance = Instantiate(prefab, transform);
        instance.name = objectName;
        instance.transform.position = transform.position + offset;
        var renderers = instance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            float longest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            if (longest > .0001f) instance.transform.localScale *= size / longest;
            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            Vector3 target = transform.position + offset;
            instance.transform.position += new Vector3(target.x - bounds.center.x,
                target.y - bounds.min.y, target.z - bounds.center.z);
        }
        foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
    }
}
