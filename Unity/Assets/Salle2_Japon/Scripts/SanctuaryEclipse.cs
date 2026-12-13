using UnityEngine;

public sealed class SanctuaryEclipse : MonoBehaviour
{
    [SerializeField] private Renderer sun, paper;
    [SerializeField] private Light daylight;
    [SerializeField] private Light[] lanterns;
    [SerializeField] private Material eveningSky;
    private static readonly int Separation = Shader.PropertyToID("_Separation");
    private static readonly int Exposure = Shader.PropertyToID("_Exposure");
    private float offset = 1.10f, elapsed, revealAt = -1;
    private float hintStart = float.PositiveInfinity;
    private SanctuaryTellurium model;
    private bool manual;
    private float exitSide;
    public void Bind(SanctuaryTellurium machine) => model = machine;
    public void BeginAdjustment() => manual = true;
    private MaterialPropertyBlock block;
    private Material sky;
    private float[] lightLevels;
    private Color skyAmbient, equatorAmbient, groundAmbient;
    private Transform slidingShutter;
    [SerializeField] private Renderer woodLight;
    public bool ShutterOpen => slideTime >= 1f;
    private static readonly int Strength = Shader.PropertyToID("_Strength");
    private float slideTime;

    public void Configure(Renderer solarDisc, Renderer image, Light key, Light[] lamps, Material skyMaterial)
    {
        sun = solarDisc;
        paper = image;
        daylight = key;
        lanterns = lamps;
        eveningSky = skyMaterial;
    }

    private void Awake()
    {
        if (sun == null) { enabled = false; return; }
        block = new MaterialPropertyBlock();
        sky = new Material(eveningSky);
        RenderSettings.skybox = sky;
        skyAmbient = RenderSettings.ambientSkyColor;
        equatorAmbient = RenderSettings.ambientEquatorColor;
        groundAmbient = RenderSettings.ambientGroundColor;
        lightLevels = new float[lanterns.Length];
        for (int i = 0; i < lanterns.Length; i++) lightLevels[i] = lanterns[i].intensity;
        Apply();
    }

    public void RevealWoodLight() => hintStart = elapsed;

    public void OpenShutter(Transform shutter)
    {
        slidingShutter = shutter;

        slideTime = 0f;
    }

    public void Reveal(int approachSide)
    {
        exitSide = -approachSide;
        revealAt = elapsed;
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        elapsed += dt;
        if (model != null)
        {
            if (revealAt >= 0)
            {
                float t = Mathf.SmoothStep(0f, 1f, (elapsed - revealAt - 2.5f) / 6f);
                model.Track(exitSide * 2.35f * t);
            }
            else if (!manual)
            {
                float t = Mathf.SmoothStep(0f, 1f, elapsed / 19f);
                model.Track(Mathf.Lerp(1.10f, SanctuaryTellurium.StartingGap, t));
            }
            // Sample the rendered pose, never the requested destination.
            offset = model.Separation;
        }
        if (slidingShutter != null && slideTime < 1f)
        {
            slideTime = Mathf.Min(1f, slideTime + dt * .69f);
            float travel = .503f * Mathf.SmoothStep(0, 1, slideTime);
            for (int i = 0; i < slidingShutter.childCount; i++)
            {
                Transform slat = slidingShutter.GetChild(i);
                float y = -.26f + i * .03f + travel;
                float angle = Mathf.Max(0, y - .27f) / .09f;
                slat.localPosition = new Vector3(0, Mathf.Min(y,.27f) + .09f * Mathf.Sin(angle),
                    .18f + .09f * Mathf.Cos(angle));
                slat.localRotation = Quaternion.Euler(-angle * Mathf.Rad2Deg, 180f, 0);
            }
            if (slideTime >= 1 && woodLight) woodLight.enabled = false;
        }

        Apply();
    }

    private void Apply()
    {
        block.SetFloat(Separation, offset);
        sun.SetPropertyBlock(block);
        // Both receiver quads face the player with the same screen-space UV as the sky.
        paper.SetPropertyBlock(block);
        if (woodLight && woodLight.enabled)
        {
            // Light stays fixed on the sliding wood, then transfers to the washi.
            float travel = .503f * Mathf.SmoothStep(0, 1, slideTime);
            block.SetFloat(Strength, Mathf.Lerp(.32f, 1f, Mathf.InverseLerp(0, 3, elapsed - hintStart)));
            block.SetFloat("_Bottom", -.23f + travel);
            woodLight.SetPropertyBlock(block);
        }

        float visible = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 2.18f, Mathf.Abs(offset)));
        daylight.intensity = Mathf.Lerp(0.008f, 0.93f, visible);
        daylight.color = Color.Lerp(new Color(0.43f, 0.55f, 0.83f), new Color(0.83f, 0.85f, 0.98f), visible);
        sky.SetFloat(Exposure, Mathf.Lerp(0.10f, 1.18f, visible));
        float ambient = Mathf.Lerp(0.24f, 1f, visible);
        RenderSettings.ambientSkyColor = skyAmbient * ambient;
        RenderSettings.ambientEquatorColor = equatorAmbient * ambient;
        RenderSettings.ambientGroundColor = groundAmbient * ambient;
        for (int i = 0; i < lanterns.Length; i++)
            lanterns[i].intensity = lightLevels[i] * Mathf.Lerp(0.17f, 0.62f, revealAt >= 0 ? visible : 0f);
    }

    private void OnDestroy()
    {
        if (sky == null) return;
        RenderSettings.skybox = eveningSky;
        RenderSettings.ambientSkyColor = skyAmbient;
        RenderSettings.ambientEquatorColor = equatorAmbient;
        RenderSettings.ambientGroundColor = groundAmbient;
        Destroy(sky);
    }
}



