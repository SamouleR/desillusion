using UnityEngine;

public sealed class SanctuaryTambour : MonoBehaviour
{
    [SerializeField] private Transform[] slats;
    [SerializeField] private Transform handle;
    [SerializeField, Min(0.1f)] private float duration = 2.6f;
    private const float Height = 0.42f;
    private const float Radius = 0.075f;
    private const float Curve = Radius * Mathf.PI / 2f;
    private float elapsed;

    public bool IsOpening { get; private set; }
    public float OpenDuration => duration;

    public void Configure(Transform[] panels, Transform grip)
    {
        slats = panels;
        handle = grip;
        SetPosition(0f);
    }

    public void Open() => IsOpening = true;

    private void Update()
    {
        if (!IsOpening || elapsed >= duration) return;
        elapsed = Mathf.Min(duration, elapsed + Time.deltaTime);
        SetPosition((Height + Curve) * Mathf.SmoothStep(0f, 1f, elapsed / duration));
    }

    private void SetPosition(float slide)
    {
        float spacing = Height / slats.Length;
        for (int i = 0; i < slats.Length; i++)
            PlaceOnTrack(slats[i], (i + 0.5f) * spacing + slide);

        float handleDistance = spacing * 1.5f + slide;
        PlaceOnTrack(handle, handleDistance);
        handle.localPosition += handle.localRotation * new Vector3(-0.032f, 0, 0);
    }

    private static void PlaceOnTrack(Transform item, float distance)
    {
        float bend = Mathf.Clamp((distance - Height) / Radius, 0f, Mathf.PI / 2f);
        item.localPosition = new Vector3(
            Radius * (1f - Mathf.Cos(bend)) + Mathf.Max(0f, distance - Height - Curve),
            Mathf.Min(distance, Height) + Radius * Mathf.Sin(bend), 0);
        item.localRotation = Quaternion.Euler(0, 0, -bend * Mathf.Rad2Deg);
    }
}
