using UnityEngine;

public sealed class SanctuaryVillager : MonoBehaviour
{
    public enum Beat { Ritual, Projection, Alignment, Shadow, Reveal }
    public enum Role { Officiant, Veilleuse, Temoin }

    [SerializeField] private Role role;
    [SerializeField] private Transform torso, head, leftArm, rightArm, leftElbow, rightElbow;
    private Beat beat;
    private float startTime, impulseUntil;
    private int ritualGesture;
    private Quaternion facing;
    private Vector3 torsoRest;

    public void Configure(Role character, Transform body, Transform face, Transform left, Transform right,
        Transform leftForearm, Transform rightForearm)
    {
        role = character;
        torso = body;
        head = face;
        leftArm = left;
        rightArm = right;
        leftElbow = leftForearm;
        rightElbow = rightForearm;
    }

    private void Awake()
    {
        facing = transform.localRotation;
        torsoRest = torso.localPosition;
    }

    public void SetBeat(Beat next)
    {
        beat = next;
        startTime = Time.time;
    }

    public void ReactToRitual(int gesture)
    {
        ritualGesture = gesture;
        impulseUntil = Time.time + 0.75f;
    }

    private void LateUpdate()
    {
        float t = Time.time - startTime;
        float breath = Mathf.Sin(Time.time * 2.2f + (int)role * 1.7f);
        float startle = Mathf.Clamp01((impulseUntil - Time.time) / 0.75f);
        bool reveal = beat == Beat.Reveal;
        bool watchSky = beat == Beat.Ritual || (reveal && t < 2f);
        Vector3 target = beat switch
        {
            Beat.Projection => new(-0.38f, 1.29f, -1.48f),
            Beat.Alignment or Beat.Shadow => new(1.21f, 1.15f, 0),
            _ when watchSky && (role != Role.Officiant || reveal) => new(0, 12, 42),
            _ => new(0, 1.55f, -0.35f)
        };

        Vector3 look = target - transform.position;
        // The sky is mostly behind the villagers. Turn their shoulders before moving the head.
        Quaternion bodyDirection = Quaternion.LookRotation(Vector3.ProjectOnPlane(look, Vector3.up));
        float bodyWeight = watchSky ? (reveal ? 0.64f : 0.47f) : 0.75f;
        if (role == Role.Temoin && !reveal && watchSky)
        {
            // Look back at the player between sightings.
            float glance = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.48f,.25f,Mathf.Cos(t*.52f)));
            target = head.position + Quaternion.Euler(-14f*glance, Mathf.Lerp(184f, 0f, glance), 0) * Vector3.forward * 10;
            bodyWeight *= glance;
        }
        Quaternion bodyRotation = Quaternion.Slerp(facing, bodyDirection, bodyWeight);
        float blend = 1 - Mathf.Exp(-Time.deltaTime * 6f);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, bodyRotation, blend);

        Vector3 localLook = torso.InverseTransformDirection(target - head.position);
        float yaw = Mathf.Clamp(Mathf.Atan2(localLook.x, localLook.z) * Mathf.Rad2Deg, -65, 65);
        float pitch = -Mathf.Atan2(localLook.y, new Vector2(localLook.x, localLook.z).magnitude) * Mathf.Rad2Deg;
        head.localRotation = Quaternion.Slerp(head.localRotation,
            Quaternion.Euler(Mathf.Clamp(pitch, -46, 28) + breath, yaw, breath), blend);

        float leftPitch = -8f, rightPitch = -10f, leftBend = -16f, rightBend = -21f;
        switch (beat)
        {
            case Beat.Ritual:
                leftPitch = role == Role.Veilleuse ? -21f : role == Role.Temoin ? -12f : -28f;
                rightPitch = role == Role.Officiant ? -54f : role == Role.Temoin ? -24f : -39f;
                leftBend = role == Role.Temoin ? -14f : -47f;
                rightBend = role == Role.Temoin ? -96f : -47f;
                break;
            case Beat.Projection:
                if (role == Role.Veilleuse) { rightPitch = -78f; rightBend = -8f; }
                break;
            case Beat.Alignment:
            case Beat.Shadow:
                if (role == Role.Temoin) { leftPitch = -54f; leftBend = -35f; }
                break;
            case Beat.Reveal:
                if (t < 2f) { leftPitch = -31f; rightPitch = -37f; }
                break;
        }

        float flinch = startle * (ritualGesture == 0 ? 20f : 9f);
        Rotate(leftArm, Quaternion.Euler(leftPitch - flinch + 2.5f * breath, 0, -12f), blend);
        Rotate(rightArm, Quaternion.Euler(rightPitch - flinch - 2f * breath, 0, 12f), blend);
        Rotate(leftElbow, Quaternion.Euler(leftBend, 0, 0), blend);
        Rotate(rightElbow, Quaternion.Euler(rightBend, 0, 0), blend);

        float bow = reveal && role == Role.Officiant && t > 2f ? Mathf.Sin(Mathf.Clamp01((t - 2f) / 1.8f) * Mathf.PI) * 20f : 0f;
        Rotate(torso, Quaternion.Euler(bow + (beat == Beat.Shadow ? 7f : 2f), 0, breath * 1.5f), blend);
        torso.localPosition = torsoRest + Vector3.up * (breath * 0.008f - startle * 0.023f);
    }

    private static void Rotate(Transform joint, Quaternion pose, float blend) =>
        joint.localRotation = Quaternion.Slerp(joint.localRotation, pose, blend);
}



