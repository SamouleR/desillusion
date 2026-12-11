using System.Collections.Generic;
using UnityEngine;

/// <summary>Short, bounded wildlife movement; animals never enter the centre path.</summary>
public class PrehistoireWildlifeMotion : MonoBehaviour
{
    public static void EnsureSceneAnimals()
    {
        foreach (var transform in FindObjectsByType<Transform>(FindObjectsInactive.Include,
            FindObjectsSortMode.None))
        {
            string name = transform.name;
            bool bird = name.StartsWith("Bird_");
            bool nightmare = name.StartsWith("Raptor_") || name.StartsWith("Trex_");
            bool mammoth = name.StartsWith("Mammoth_");
            bool deer = name.StartsWith("Deer_");
            bool boar = name.StartsWith("Boar_");
            bool reindeer = name.StartsWith("Reindeer_");
            if (!(bird || nightmare || mammoth || deer || boar || reindeer)) continue;
            var motion = transform.GetComponent<PrehistoireWildlifeMotion>() ??
                transform.gameObject.AddComponent<PrehistoireWildlifeMotion>();
            motion.bird = bird;
            motion.nightmare = nightmare;
            motion.radius = bird ? 3f : nightmare ? .35f : mammoth ? 1f : .65f;
            motion.speed = bird ? .45f : nightmare ? .18f : .27f;
        }
    }

    public float radius = 1.4f;
    public float speed = .27f;
    public bool bird;
    public bool nightmare;
    Vector3 origin;
    Quaternion facing;
    Animator animator;
    float phase;
    float nextClip;
    int[] stateHashes;
    SkinnedMeshRenderer morphRenderer;
    int lastMorph = -1;
    int lastNext = -1;

    void OnEnable()
    {
        origin = transform.position;
        facing = transform.rotation;
        phase = Mathf.Abs(origin.x * 2.71f + origin.z * .83f);
        animator = GetComponentInChildren<Animator>();
        nextClip = Time.time + 4f;
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            var clips = animator.runtimeAnimatorController.animationClips;
            var states = new List<int>(clips.Length);
            if (animator.layerCount > 0)
            {
                string layer = animator.GetLayerName(0);
                foreach (var clip in clips)
                {
                    int hash = Animator.StringToHash(layer + "." + clip.name);
                    if (animator.HasState(0, hash) && !states.Contains(hash)) states.Add(hash);
                }
            }
            stateHashes = states.ToArray();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        }
        foreach (var skinned in GetComponentsInChildren<SkinnedMeshRenderer>())
            if (skinned.sharedMesh != null && skinned.sharedMesh.blendShapeCount > 100)
            { morphRenderer = skinned; break; }
    }

    void Update()
    {
        float time = Time.time * speed + phase;
        float arc = Mathf.Sin(time) * radius;
        transform.position = origin + (facing * Vector3.right) * arc +
            (bird ? Vector3.up * (Mathf.Sin(time * 2.6f) * .32f) : Vector3.zero);
        transform.rotation = facing * Quaternion.Euler(0, Mathf.Cos(time) * 22f, 0);
        if (morphRenderer != null)
        {
            // The supplied deer animation is 148 successive morph targets, 24 frames/s.
            // Its FBX keeps those shapes even though its glTF animation track is not imported.
            int count = morphRenderer.sharedMesh.blendShapeCount;
            float frame = (Time.time * 24f + phase * 7f) % count;
            int current = Mathf.FloorToInt(frame);
            int next = (current + 1) % count;
            if (lastMorph >= 0 && lastMorph != current && lastMorph != next)
                morphRenderer.SetBlendShapeWeight(lastMorph, 0f);
            if (lastNext >= 0 && lastNext != current && lastNext != next)
                morphRenderer.SetBlendShapeWeight(lastNext, 0f);
            morphRenderer.SetBlendShapeWeight(current, 100f * (1f - (frame - current)));
            morphRenderer.SetBlendShapeWeight(next, 100f * (frame - current));
            lastMorph = current;
            lastNext = next;
        }
        if (animator == null || stateHashes == null || stateHashes.Length < 2 || Time.time < nextClip) return;
        nextClip = Time.time + (nightmare ? 3f : 7f);
        animator.CrossFade(stateHashes[Random.Range(0, stateHashes.Length)], .3f, 0);
    }
}
