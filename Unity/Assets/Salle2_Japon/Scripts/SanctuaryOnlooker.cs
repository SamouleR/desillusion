using UnityEngine;

// Ambient attention stays on the courtyard, never follows the headset.
public sealed class SanctuaryOnlooker : MonoBehaviour
{
    public Transform body, head, left, right;
    public float phase;
    public bool praying;
    public float scan = 14f, inclination = -5f;
    public float period = 5f;

    void LateUpdate()
    {
        float t = Time.time + phase;
        float breath = Mathf.Sin(t * (1.55f + .11f * Mathf.Cos(phase)));
        float cycle = t / period;
        int beat = Mathf.FloorToInt(cycle);
        float blend = Mathf.SmoothStep(0, 1, (cycle - beat) * period / .84f);
        float glance = Mathf.Lerp(Mathf.Sin(beat * 2.4f + phase), Mathf.Sin((beat + 1) * 2.4f + phase), blend);
        float nod = Mathf.Lerp(Mathf.Cos(beat * 1.7f + phase), Mathf.Cos((beat + 1) * 1.7f + phase), blend);
        float yaw = scan * glance;
        body.localRotation = Quaternion.Euler((praying ? 9 : 2) + breath * 1.3f, yaw * .22f, 0);
        head.localRotation = Quaternion.Euler(inclination + (praying ? 7 : 12) * nod + breath, yaw * .78f, 2 * breath);
        left.localRotation = Quaternion.Euler(praying ? -34 : -8 + breath * 3, 0, praying ? 4 : -10);
        right.localRotation = Quaternion.Euler(praying ? -34 : -12 - breath * 3, 0, praying ? -4 : 10);
    }
}
