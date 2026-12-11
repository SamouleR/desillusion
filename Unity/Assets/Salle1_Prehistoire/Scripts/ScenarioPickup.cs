using UnityEngine;

public class ScenarioPickup : MonoBehaviour
{
    public string itemId;
    bool collected;

    void Update()
    {
        if (collected || Camera.main == null) return;
        Vector3 player = Camera.main.transform.position;
        Vector3 item = transform.position;
        if (new Vector2(player.x - item.x, player.z - item.z).magnitude < .72f &&
            Mathf.Abs(player.y - item.y) < 2f)
            Collect();
    }

    void OnMouseDown() { Collect(); }
    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<Camera>() != null || other.GetComponentInParent<CharacterController>() != null || other.CompareTag("MainCamera")) Collect();
    }

    public void Collect()
    {
        if (collected) return;
        collected = true;
        FindFirstObjectByType<PrehistoireInteractionAudio>()?.PlayPickup(transform.position);
        FindFirstObjectByType<PrehistoireInteractionVfx>()?.Burst(transform.position, 12);
        FindFirstObjectByType<PrehistoireScenario>()?.Collect(itemId);
        gameObject.SetActive(false);
    }
}

