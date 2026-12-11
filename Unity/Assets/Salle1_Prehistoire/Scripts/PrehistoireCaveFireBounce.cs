using UnityEngine;

/// <summary>Lets the cave walls catch the light only after the player lights the hearth.</summary>
public sealed class PrehistoireCaveFireBounce : MonoBehaviour
{
    public Light hearth;
    public Light bounce;
    PrehistoireFireEffect fire;

    void Start()
    {
        fire = FindFirstObjectByType<PrehistoireFireEffect>();
        if (hearth != null) hearth.intensity = 0f;
        if (bounce != null) bounce.intensity = 0f;
    }

    void LateUpdate()
    {
        if (fire == null || fire.fireLight == null) return;
        float strength = fire.fireLight.intensity;
        if (hearth != null) hearth.intensity = strength * .64f;
        if (bounce != null) bounce.intensity = strength * .17f;
    }
}
