using UnityEngine;

public sealed class SanctuaryDemonFlight : MonoBehaviour
{
    [SerializeField] private Transform[] figures;
    [SerializeField] private Renderer[] models;
    private static readonly int Flight = Shader.PropertyToID("_Flight");
    private MaterialPropertyBlock properties;
    private float targetPresence = 1f, presence;
    private float recoilUntil = -1f, gustUntil = -1f;
    private float nextPassAt, passStartedAt, passDuration;
    private int completedPasses, activeActor = -1;
    private float direction, laneHeight, bearing;
    // Keep the first crossing on the eclipse, then visit the open sky around the pavilion.
    private static readonly float[] Bearings = { 0, 98, 187, 265, -15, 137, 315, 66, 215, 287, 12, 164 };

    private void Awake()
    {
        properties = new MaterialPropertyBlock();
        nextPassAt = Time.time + 2.8f;
        foreach (Renderer model in models) model.enabled = false;
    }

    public void Configure(Transform[] actors, Renderer[] silhouettes)
    {
        figures = actors;
        models = silhouettes;
    }

    public void SetBeat(SanctuaryVillager.Beat next)
    {
        targetPresence = next switch
        {
            SanctuaryVillager.Beat.Ritual => 1f,
            SanctuaryVillager.Beat.Projection => 0.82f,
            SanctuaryVillager.Beat.Alignment => 0.59f,
            SanctuaryVillager.Beat.Shadow => 0.39f,
            _ => 0f
        };
    }

    public void ReactToRitual(int gesture)
    {
        if (gesture == 0) recoilUntil = Time.time + 2.2f;
        else gustUntil = Time.time + 2.4f;
    }

    private void LateUpdate()
    {
        float now = Time.time;
        presence = Mathf.MoveTowards(presence, targetPresence, Time.deltaTime * (targetPresence == 0f ? 0.48f : 0.64f));
        if (activeActor < 0 && targetPresence > 0f && now >= nextPassAt && now >= recoilUntil)
            BeginPass(now);

        if (activeActor < 0) return;
        float u = (now - passStartedAt) / passDuration;
        if (u >= 1f || presence <= 0.005f && targetPresence == 0f)
        {
            models[activeActor].enabled = false;
            activeActor = -1;
            return;
        }

        float recoil = Mathf.Clamp01((recoilUntil - now) / 2.2f);
        float gust = Mathf.Clamp01((gustUntil - now) / 2.4f);
        var actor = figures[activeActor];
        Vector3 point = FlightPoint(u, recoil);
        Vector3 vector = FlightPoint(Mathf.Min(1f, u + 0.015f), recoil) - FlightPoint(Mathf.Max(0f, u - 0.015f), recoil);
        actor.localPosition = point;
        Quaternion heading = Quaternion.LookRotation(vector.normalized, Vector3.up);
        float sweep = Mathf.Sin(u * Mathf.PI);
        float bank = -direction * (7f + 12f * sweep) + gust * Mathf.Sin(now * 5.2f) * 5f;
        // The upright sculpt spans local Y from tail to head. Put that axis along the path.
        actor.localRotation = heading * Quaternion.AngleAxis(bank, Vector3.forward)
            * Quaternion.AngleAxis(81f + sweep * 4f - recoil * 10f, Vector3.right);

        float appear = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.18f, u));
        float vanish = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.74f, 1f, u));
        float veiling = Mathf.Lerp(activeActor == 0 ? 0.68f : 0.48f, 1f, sweep);
        float opacity = appear * vanish * veiling * presence * (1f - recoil * 0.52f);
        models[activeActor].enabled = opacity > 0.008f;
        float phase = (now - passStartedAt) * (activeActor == 0 ? 9.4f : 7.2f) + completedPasses * 1.17f;
        properties.SetVector(Flight, new Vector4(phase, opacity, gust, sweep));
        models[activeActor].SetPropertyBlock(properties);
    }

    private void BeginPass(float now)
    {
        // Four distant crossings per close pass. Only one silhouette takes flight at a time.
        activeActor = completedPasses % 5 == 4 ? 0 : 1 + completedPasses % 2;
        bearing = Bearings[completedPasses % Bearings.Length];
        direction = completedPasses % 2 == 0 ? 1f : -1f;
        laneHeight = (completedPasses % 3 - 1) * (activeActor == 0 ? 0.35f : 0.8f);
        passStartedAt = now;
        passDuration = activeActor == 0 ? 3.2f : 6.1f + (completedPasses % 3) * 0.55f;
        nextPassAt = now + passDuration + (activeActor == 0 ? 4.5f : 2.15f + (completedPasses % 3) * 1.35f);
        completedPasses++;
    }

    private Vector3 FlightPoint(float u, float recoil)
    {
        float arch = Mathf.Sin(u * Mathf.PI);
        bool close = activeActor == 0;
        float distance = (close ? 14.5f : activeActor == 1 ? 34f : 46f) + 2.8f * recoil;
        float sweep = close ? 104f : 91f;
        float angle = (bearing + direction * (u - .5f) * sweep) * Mathf.Deg2Rad;
        float radius = distance - arch * (close ? 2.6f : 3.1f) + 1.4f * u;
        float dip = Mathf.Exp(-Mathf.Pow((u - .63f) * 5.2f, 2));
        // Choose the altitude per crossing so the trajectory stays nearly horizontal.
        float side = Mathf.Abs(Mathf.Sin(bearing * Mathf.Deg2Rad));
        float altitude = 1.6f + (distance - 2.3f) * (.278f + .122f * side);
        float y = altitude + laneHeight + arch * .78f - dip * .54f + .65f * recoil;
        return new Vector3(Mathf.Sin(angle) * radius, y, Mathf.Cos(angle) * radius);
    }
}
