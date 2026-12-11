using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR;

/// <summary>Adapts the existing ritual to an approach on foot through the imported valley.</summary>
[DefaultExecutionOrder(-650)]
public sealed class PrehistoireValleyGameplay : MonoBehaviour
{
    public static PrehistoireValleyGameplay Current { get; private set; }

    public Vector3 spawn = new Vector3(.35f, .05f, -49.5f);
    public float caveThreshold = -16.9f;
    public Vector3 CreekSound => new Vector3(-3.55f, -.3f, -35f);

    PrehistoireScenario scenario;
    PrehistoireOpeningSequence opening;
    Vector3 checkpoint;
    Color previousFog, previousAmbient;
    float previousDensity;
    bool previousFogEnabled;
    AmbientMode previousAmbientMode;
    readonly List<(MeshRenderer renderer, Vector3 center, float squaredRange)> outdoorDetail = new();
    float nextVisibility;

    void Awake()
    {
        if (Current != null && Current != this && Current.gameObject.scene == gameObject.scene &&
            (Current.transform.position-transform.position).sqrMagnitude < .0001f)
        {
            gameObject.SetActive(false);
            return;
        }
        Current = this;
        checkpoint = spawn;
        previousFog = RenderSettings.fogColor;
        previousFogEnabled = RenderSettings.fog;
        previousDensity = RenderSettings.fogDensity;
        previousAmbient = RenderSettings.ambientLight;
        previousAmbientMode = RenderSettings.ambientMode;
    }

    void Start()
    {
        scenario = FindFirstObjectByType<PrehistoireScenario>();
        opening = FindFirstObjectByType<PrehistoireOpeningSequence>();
        SetAtmosphere(0f);
        ValleyCaveLandscape.Build(transform);
        AddVisibilityGroup(transform.Find("Végétation"), 31f, 65f);
        AddVisibilityGroup(transform.Find("Sous-bois et bois mort"), 35f, 55f);
    }

    void AddVisibilityGroup(Transform group, float close, float large)
    {
        if (group == null) return;
        foreach (var renderer in group.GetComponentsInChildren<MeshRenderer>())
        {
            var bounds = renderer.bounds;
            float range = bounds.size.y > 1.65f ? large : close;
            outdoorDetail.Add((renderer, bounds.center, range * range));
        }
    }

    void LateUpdate()
    {
        var playerCamera = Camera.main;
        var camera = playerCamera != null ? playerCamera : opening != null ? opening.SequenceCamera : null;
        if (camera == null) return;
        var point = camera.transform.position;
        if (Time.unscaledTime >= nextVisibility)
        {
            nextVisibility = Time.unscaledTime + .28f;
            foreach (var detail in outdoorDetail)
                detail.renderer.enabled = (point - detail.center).sqrMagnitude <= detail.squaredRange;
        }
        SetAtmosphere(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(caveThreshold - 2f, caveThreshold + 10f, point.z)));
        if (playerCamera == null) return;
        if (point.z > caveThreshold - 1f && point.y > -.12f && Mathf.Abs(point.x) < 1.4f)
            checkpoint = new Vector3(0f, .06f, caveThreshold - 1f);
        if (point.y > -5f) return;
        var controller = camera.GetComponentInParent<CharacterController>();
        var vr = camera.GetComponentInParent<PrehistoireVRModeSelector>();
        Transform rig = vr != null ? vr.transform : controller != null ? controller.transform : camera.transform;
        bool wasEnabled = controller != null && controller.enabled;
        if (wasEnabled) controller.enabled = false;
        rig.position = checkpoint;
        if (wasEnabled) controller.enabled = true;
    }

    void SetAtmosphere(float interior)
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Color.Lerp(new Color(.055f, .085f, .15f), new Color(.075f, .055f, .045f), interior);
        RenderSettings.fogDensity = Mathf.Lerp(.012f, .045f, interior);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.Lerp(new Color(.17f, .22f, .31f), new Color(.17f, .13f, .10f), interior);
    }

    void OnGUI()
    {
        var camera = Camera.main;
        if (camera == null || Application.platform == RuntimePlatform.Android || XRSettings.isDeviceActive ||
            (opening != null && opening.IsRunning) || (scenario != null && scenario.HearthPrepared))
            return;

        string objective = scenario != null && scenario.AllCollected
            ? "Rapporter les trois ressources au foyer."
            : camera.transform.position.z < caveThreshold
                ? "Suivre le ruisseau. Chercher la pyrite et le bois sec avant la grotte."
                : "Trouver le silex dans la chambre, puis préparer le foyer.";
        var rect = new Rect(16, 16, Mathf.Min(510f, Screen.width - 32f), 37);
        GUI.Box(rect, objective);
    }

    void OnDestroy()
    {
        if (Current != this) return;
        Current = null;
        RenderSettings.fog = previousFogEnabled;
        RenderSettings.fogColor = previousFog;
        RenderSettings.fogDensity = previousDensity;
        RenderSettings.ambientMode = previousAmbientMode;
        RenderSettings.ambientLight = previousAmbient;
    }
}
