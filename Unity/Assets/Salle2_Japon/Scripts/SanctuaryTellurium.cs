using UnityEngine;

public sealed class SanctuaryTellurium : MonoBehaviour
{
    public Transform pivot, sun, moon;
    public Renderer globe, satellite;
    public Light lamp;
    private MaterialPropertyBlock block;
    // Signed displacement in apparent solar radii. The tabletop orbit is scaled
    // to the available travel inside the cabinet. Zero is the Earth-Sun axis.
    public const float StartingGap = .58f;
    private const float DegreesPerRadius = 10f / StartingGap;
    private float target;
    public float Separation { get; private set; }

    public void Aim(float gap) => target = gap * DegreesPerRadius;

    public void Track(float gap)
    {
        Aim(gap);
        Pose(target);
    }

    private void OnEnable()
    {
        block = new MaterialPropertyBlock();
        Track(1.10f);
    }

    private void Update()
    {
        float current = Separation * DegreesPerRadius;
        if (Mathf.Abs(current - target) > .00001f)
            Pose(Mathf.MoveTowards(current, target, 6f * Time.deltaTime));
    }

    private void Pose(float angle)
    {
        Separation = angle / DegreesPerRadius;
        pivot.localRotation = Quaternion.Euler(0,angle,0);
        block.SetVector("_Lamp", sun.position);
        block.SetVector("_Orb", moon.position);
        globe.SetPropertyBlock(block);
        satellite.SetPropertyBlock(block);
    }
}

