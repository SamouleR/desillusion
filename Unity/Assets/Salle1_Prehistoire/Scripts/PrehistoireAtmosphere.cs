using UnityEngine;

/// <summary>Blends the valley and cave soundscape and keeps ambient particles inexpensive in VR.</summary>
public class PrehistoireAtmosphere : MonoBehaviour
{
    public AudioClip wind;
    public AudioClip night;
    public AudioClip cave;
    public AudioClip caveDeep;
    public AudioClip drips;
    public AudioClip stream;
    public AudioClip birds;
    public AudioClip insects;

    AudioSource windSource, nightSource, caveSource, deepSource, dripSource, streamSource, birdsSource, insectsSource;
    ParticleSystem caveDust, valleyMist;
    Material particleMaterial;
    Material duskSky;
    Material previousSky;
    float nightmareUntil;
    AudioSource forestScore, riverScore, chamberScore;

    void Start()
    {
        previousSky = RenderSettings.skybox;
        forestScore = Loop("Musique du sous-bois", Resources.Load<AudioClip>("MusiqueVallee/Foret"), .32f);
        riverScore = Loop("Musique de la berge", Resources.Load<AudioClip>("MusiqueVallee/Berge"), 0f);
        chamberScore = Loop("Musique de la chambre", Resources.Load<AudioClip>("MusiqueVallee/Grotte"), 0f);
        var skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            duskSky = new Material(skyShader) { name = "Ciel de crépuscule préhistorique - runtime" };
            duskSky.SetColor("_SkyTint", new Color(.22f, .29f, .43f));
            duskSky.SetColor("_GroundColor", new Color(.13f, .12f, .14f));
            duskSky.SetFloat("_AtmosphereThickness", .65f);
            duskSky.SetFloat("_Exposure", .18f);
            duskSky.SetFloat("_SunSize", .009f);
            RenderSettings.skybox = duskSky;
        }
        windSource = Loop("Vent de la vallée", wind, .27f);
        nightSource = Loop("Vie nocturne extérieure", night, .15f);
        birdsSource = Loop("Oiseaux dans la forêt", birds, .15f);
        insectsSource = Loop("Insectes au crépuscule", insects, .07f);
        caveSource = Loop("Résonance profonde de la grotte", cave, 0f);
        deepSource = Loop("Souffle des galeries", caveDeep, 0f);
        dripSource = Loop("Gouttes dans la grotte", drips, 0f);
        streamSource = Loop("Ruisseau en contrebas de la falaise", stream, .1f);
        if (streamSource != null)
        {
            streamSource.transform.position = PrehistoireValleyGameplay.Current != null
                ? PrehistoireValleyGameplay.Current.CreekSound : new Vector3(-12f, -.7f, -28f);
            streamSource.spatialBlend = 1f;
            streamSource.rolloffMode = AudioRolloffMode.Linear;
            streamSource.minDistance = 3f;
            streamSource.maxDistance = 19f;
        }
        if (dripSource != null)
        {
            dripSource.transform.position = new Vector3(2.4f, 2.4f, 2f);
            dripSource.spatialBlend = .85f;
            dripSource.minDistance = 1.4f;
            dripSource.maxDistance = 11f;
        }

        var shader = Shader.Find("Sprites/Default");
        if (shader != null) particleMaterial = new Material(shader) { name = "Poussière préhistorique - runtime" };
        caveDust = Motes("Poussière en suspension", new Vector3(0, 2.1f, 1.5f),
            new Vector3(6f, 1.3f, 10f), 5f, 2.8f, .045f, new Color(.31f, .22f, .15f, .24f), 36);
        valleyMist = Motes("Brume basse extérieure", new Vector3(0, .35f, -21f),
            new Vector3(24f, .35f, 21f), 3f, 4.5f, .62f, new Color(.48f, .55f, .64f, .09f), 28);
    }

    AudioSource Loop(string name, AudioClip clip, float volume)
    {
        if (clip == null) return null;
        var go = new GameObject(name);
        go.transform.SetParent(transform);
        var source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.volume = volume;
        source.spatialBlend = 0f;
        source.Play();
        return source;
    }

    ParticleSystem Motes(string name, Vector3 position, Vector3 area, float rate,
        float lifetime, float size, Color tint, int max)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform);
        go.transform.position = position;
        var particles = go.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.loop = true;
        main.startLifetime = lifetime;
        main.startSpeed = .07f;
        main.startSize = size;
        main.startColor = tint;
        main.maxParticles = max;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = particles.emission;
        emission.rateOverTime = rate;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = area;
        var velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-.045f, .045f);
        velocity.y = new ParticleSystem.MinMaxCurve(.025f, .09f);
        velocity.z = new ParticleSystem.MinMaxCurve(-.045f, .045f);
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        if (particleMaterial != null) renderer.sharedMaterial = particleMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return particles;
    }

    void Update()
    {
        Camera camera = Camera.main;
        if (camera == null || !camera.enabled)
        {
            foreach (var candidate in Camera.allCameras)
                if (candidate.enabled) { camera = candidate; break; }
        }
        if (camera == null) return;
        // The cave mouth is at z=-14; the player wakes beyond the tunnel at z=-3.
        float inside = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-15f, -7f, camera.transform.position.z));
        float step = Time.deltaTime * .8f;
        Vector3 listener = camera.transform.position;
        float chamber = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(-21f,-12f,listener.z));
        float distance = Vector2.Distance(new Vector2(listener.x,listener.z),new Vector2(-3.55f,-35f));
        float river = (1f - Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(3f,14f,distance))) * (1f-chamber);
        SetScore(forestScore, 1f-river-chamber);
        SetScore(riverScore, river);
        SetScore(chamberScore, chamber);
        if (windSource != null) windSource.volume = Mathf.MoveTowards(windSource.volume, .27f * (1f - inside), step);
        if (nightSource != null) nightSource.volume = Mathf.MoveTowards(nightSource.volume, .15f * (1f - inside), step);
        if (birdsSource != null) birdsSource.volume = Mathf.MoveTowards(birdsSource.volume, .15f * (1f - inside), step);
        if (insectsSource != null) insectsSource.volume = Mathf.MoveTowards(insectsSource.volume, .07f * (1f - inside), step);
        if (caveSource != null) caveSource.volume = Mathf.MoveTowards(caveSource.volume,
            (Time.time < nightmareUntil ? .65f : .38f) * inside, step);
        if (dripSource != null) dripSource.volume = Mathf.MoveTowards(dripSource.volume, .22f * inside, step);
        if (deepSource != null) deepSource.volume = Mathf.MoveTowards(deepSource.volume,
            (Time.time < nightmareUntil ? .28f : .11f) * inside, step);
        if (streamSource != null) streamSource.volume = Mathf.MoveTowards(streamSource.volume,
            .12f * (1f - inside), step);
        if (Time.time >= nightmareUntil)
        {
            RenderSettings.fog = true;
            RenderSettings.fogColor = Color.Lerp(new Color(.15f, .20f, .27f),
                new Color(.075f, .055f, .045f), inside);
            RenderSettings.fogDensity = Mathf.Lerp(.012f, .035f, inside);
        }
        if (caveDust != null && caveDust.isEmitting != (inside > .5f))
        {
            if (inside > .5f) caveDust.Play();
            else caveDust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
        if (valleyMist != null && valleyMist.isEmitting != (inside < .5f))
        {
            if (inside < .5f) valleyMist.Play();
            else valleyMist.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    static void SetScore(AudioSource source, float weight)
    {
        if (source) source.volume = Mathf.MoveTowards(source.volume,.34f*Mathf.Sqrt(Mathf.Clamp01(weight)),Time.deltaTime*.18f);
    }

    public void NightmarePulse(float seconds) { nightmareUntil = Time.time + seconds; }

    void OnDestroy()
    {
        if (duskSky != null && RenderSettings.skybox == duskSky) RenderSettings.skybox = previousSky;
        if (duskSky != null) Destroy(duskSky);
        if (particleMaterial != null) Destroy(particleMaterial);
    }
}
