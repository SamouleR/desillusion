using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Builds the prehistoric cave set dressing and its playable ritual puzzle.</summary>
public class PrehistoireRoomBuilder : MonoBehaviour
{
    [Header("Room")]
    public Vector2 roomSize = new Vector2(8f, 7f);
    public float wallHeight = 3.2f;
    [Tooltip("Activé uniquement tant que les modèles Sketchfab ne sont pas importés.")]
    public bool useProceduralFallback = true;
    [Header("Puzzle")]
    public Salle salle;
    public PortailSalle portail;
    public AudioSource fireAudio;

    readonly List<Material> runtimeMaterials = new List<Material>();
    Material rock, darkRock, sand, ember, paintOchre, paintWhite, bone, charcoal;
    Light fireLight;
    float flickerSeed;

    void Awake()
    {
        // La scène doit rester jouable même si aucun XR Origin n'a été posé dans l'éditeur.
        if (FindFirstObjectByType<PrehistoirePlayerBootstrap>() == null)
            gameObject.AddComponent<PrehistoirePlayerBootstrap>();
        CreateMaterials();
        if (!useProceduralFallback)
        {
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.075f, .055f, .045f);
            RenderSettings.fogDensity = .035f;
            RenderSettings.ambientLight = new Color(.17f, .13f, .1f);
            BuildPuzzle();
            BuildMicroDetail();
            if (GetComponent<PrehistoireMural>() == null) gameObject.AddComponent<PrehistoireMural>();
            var scenarioLight = new GameObject("Lueur du foyer importé").AddComponent<Light>();
            scenarioLight.type = LightType.Point;
            scenarioLight.color = new Color(1f, .28f, .08f);
            scenarioLight.range = 7f;
            scenarioLight.intensity = 0f;
            scenarioLight.transform.position = new Vector3(0, 1.2f, -.2f);
            var ignition = gameObject.AddComponent<PrehistoireFireEffect>();
            ignition.fireLight = scenarioLight;
            ignition.fireAudio = fireAudio;
            ignition.CreateParticles(new Vector3(0, .35f, -.2f));
            var chamberLight = new GameObject("Lumière chaude de la chambre du rituel").AddComponent<Light>();
            chamberLight.type = LightType.Point;
            chamberLight.color = new Color(1f, .58f, .32f);
            chamberLight.range = 7f;
            chamberLight.intensity = 2.8f;
            chamberLight.transform.position = new Vector3(0, 2.4f, 3.3f);
            if (portail != null)
            {
                portail.transform.position = new Vector3(0, .04f, 3.25f);
                portail.transform.localScale = new Vector3(1.45f, .06f, 1.45f);
            }
            PrehistoireWildlifeMotion.EnsureSceneAnimals();
            return;
        }
        BuildRoom();
        BuildFire();
        BuildStoryStations();
        BuildPuzzle();
        BuildCaveArt();
        BuildMicroDetail();
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(.075f, .055f, .045f);
        RenderSettings.fogDensity = .035f;
        RenderSettings.ambientLight = new Color(.17f, .13f, .1f);
        if (portail != null)
        {
            portail.transform.position = new Vector3(0, .04f, 3.25f);
            portail.transform.localScale = new Vector3(1.45f, .06f, 1.45f);
        }
        PrehistoireWildlifeMotion.EnsureSceneAnimals();
    }

    void Update()
    {
        if (fireLight != null)
        {
            flickerSeed += Time.deltaTime;
            fireLight.intensity = 2.2f + Mathf.PerlinNoise(flickerSeed * 8f, 0) * 1.1f;
        }
    }

    void CreateMaterials()
    {
        rock = Mat("Basalte", new Color(.19f, .16f, .14f), false, true);
        darkRock = Mat("Pierre sombre", new Color(.09f, .075f, .07f), false, true);
        sand = Mat("Terre ocre", new Color(.30f, .20f, .13f), false, true);
        ember = Mat("Braises", new Color(1f, .22f, .035f), true);
        paintOchre = Mat("Pigment ocre", new Color(.72f, .29f, .075f), true);
        paintWhite = Mat("Pigment cendre", new Color(.67f, .59f, .45f), true);
        bone = Mat("Os", new Color(.72f, .64f, .49f));
        charcoal = Mat("Charbon", new Color(.035f, .028f, .024f));
    }

    Material Mat(string name, Color c, bool glow = false, bool textured = false)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        m.name = name;
        m.color = c;
        if (textured)
        {
            var noise = new Texture2D(96, 96, TextureFormat.RGBA32, false, true);
            noise.name = name + " · grain procédural";
            for (int y = 0; y < noise.height; y++)
                for (int x = 0; x < noise.width; x++)
                {
                    float n = Mathf.PerlinNoise(x * .085f, y * .085f) * .65f + Mathf.PerlinNoise(x * .31f, y * .31f) * .35f;
                    float shade = Mathf.Lerp(.55f, 1.18f, n);
                    noise.SetPixel(x, y, new Color(c.r * shade, c.g * shade, c.b * shade, 1f));
                }
            noise.Apply();
            m.SetTexture("_BaseMap", noise);
            m.SetTexture("_MainTex", noise);
            m.SetTextureScale("_BaseMap", new Vector2(3.2f, 3.2f));
            m.SetTextureScale("_MainTex", new Vector2(3.2f, 3.2f));
        }
        if (glow)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * 1.6f);
        }
        runtimeMaterials.Add(m);
        return m;
    }

    GameObject Primitive(string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Transform parent = null)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.localScale = scale;
        if (mat != null) g.GetComponent<Renderer>().sharedMaterial = mat;
        return g;
    }

    void BuildRoom()
    {
        var floor = Primitive("Sol - terre battue", PrimitiveType.Cube, new Vector3(0, -.16f, 0), new Vector3(roomSize.x, .32f, roomSize.y), sand);
        floor.GetComponent<Collider>().enabled = true;
        // Rugged cave perimeter; the rear wall is split around the exit portal.
        Primitive("Paroi gauche", PrimitiveType.Cube, new Vector3(-roomSize.x / 2, wallHeight / 2, 0), new Vector3(.65f, wallHeight, roomSize.y + .5f), rock);
        Primitive("Paroi droite", PrimitiveType.Cube, new Vector3(roomSize.x / 2, wallHeight / 2, 0), new Vector3(.65f, wallHeight, roomSize.y + .5f), rock);
        Primitive("Paroi du fond gauche", PrimitiveType.Cube, new Vector3(-2.2f, wallHeight / 2, roomSize.y / 2), new Vector3(3.6f, wallHeight, .65f), rock);
        Primitive("Paroi du fond droite", PrimitiveType.Cube, new Vector3(2.2f, wallHeight / 2, roomSize.y / 2), new Vector3(3.6f, wallHeight, .65f), rock);
        Primitive("Plafond rocheux", PrimitiveType.Cube, new Vector3(0, wallHeight + .2f, 0), new Vector3(roomSize.x, .45f, roomSize.y), darkRock);
        // Stalagmites and loose stones frame the walkable central area.
        for (int i = 0; i < 16; i++)
        {
            float side = i % 2 == 0 ? -1 : 1;
            float z = -2.7f + (i / 2) * .75f;
            float h = Random.Range(.35f, 1.05f);
            var stone = Primitive("Rocher de paroi", PrimitiveType.Capsule, new Vector3(side * Random.Range(3.25f, 3.8f), h * .45f, z), new Vector3(Random.Range(.35f, .7f), h, Random.Range(.4f, .8f)), i % 3 == 0 ? darkRock : rock);
            stone.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), Random.Range(-8, 8));
        }
    }

    void BuildFire()
    {
        var hearth = new GameObject("Foyer central");
        hearth.transform.position = new Vector3(0, 0, -.15f);
        for (int i = 0; i < 9; i++)
        {
            float a = i * Mathf.PI * 2f / 9f;
            var stone = Primitive("Pierre du cercle", PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * .72f, .12f, -.15f + Mathf.Sin(a) * .55f), new Vector3(.34f, .23f, .28f), darkRock, hearth.transform);
            stone.transform.rotation = Quaternion.Euler(0, i * 19, 8);
        }
        Primitive("Braises", PrimitiveType.Sphere, new Vector3(0, .12f, -.15f), new Vector3(.85f, .22f, .65f), ember, hearth.transform);
        // Unity n'a pas de PrimitiveType.Cone : un cylindre très fin donne une flamme stylisée.
        var flame = Primitive("Flamme", PrimitiveType.Cylinder, new Vector3(0, .53f, -.15f), new Vector3(.36f, .85f, .36f), paintOchre, hearth.transform);
        flame.transform.rotation = Quaternion.Euler(0, 0, 8f);
        flame.GetComponent<Collider>().enabled = false;
        fireLight = new GameObject("Lueur vacillante du feu").AddComponent<Light>();
        fireLight.type = LightType.Point;
        fireLight.color = new Color(1f, .34f, .10f);
        fireLight.range = 8f;
        fireLight.intensity = 0f;
        fireLight.transform.position = new Vector3(0, 1.05f, -.15f);
        flame.SetActive(false);
        var smoke = new GameObject("Fumée légère").AddComponent<ParticleSystem>();
        smoke.transform.position = new Vector3(0, .85f, -.15f);
        var main = smoke.main;
        main.startLifetime = 2.6f; main.startSpeed = .18f; main.startSize = .16f;
        main.startColor = new Color(.23f, .19f, .16f, .3f); main.maxParticles = 24;
        var emission = smoke.emission; emission.rateOverTime = 3f;
        smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var ignition = gameObject.AddComponent<PrehistoireFireEffect>();
        ignition.fireLight = fireLight;
        ignition.flameVisual = flame;
        ignition.smoke = smoke;
        ignition.fireAudio = fireAudio;
        hearth.AddComponent<ScenarioHearth>();
    }

    void BuildStoryStations()
    {
        Station(new Vector3(-2.65f, 1.35f, -.4f), paintOchre, 0);
        Station(new Vector3(2.65f, 1.35f, -.4f), paintWhite, 1);
        Station(new Vector3(0, 1.45f, 1.15f), paintOchre, 2);
        // Low stone benches / artefacts create discoverable props around the fire.
        Primitive("Outil en silex", PrimitiveType.Cube, new Vector3(-2.45f, .38f, 1.4f), new Vector3(.45f, .08f, .12f), bone).transform.rotation = Quaternion.Euler(0, -28, 12);
        Primitive("Lame de silex", PrimitiveType.Cube, new Vector3(-2.16f, .42f, 1.42f), new Vector3(.24f, .06f, .09f), charcoal).transform.rotation = Quaternion.Euler(0, 18, -8);
        Primitive("Os gravé", PrimitiveType.Capsule, new Vector3(2.35f, .34f, 1.48f), new Vector3(.09f, .09f, .48f), bone).transform.rotation = Quaternion.Euler(0, 24, 90);
    }

    void Station(Vector3 pos, Material pigment, int symbol)
    {
        var root = new GameObject("Panneau symbolique");
        root.transform.position = pos;
        var backing = Primitive("Plaque gravée", PrimitiveType.Cube, pos, new Vector3(1.85f, .68f, .08f), darkRock, root.transform);
        backing.GetComponent<Collider>().enabled = false;
        // Pictograms only: hand, animal and fire. No written language in the experience.
        if (symbol == 0)
        {
            for (int i = 0; i < 5; i++)
                Primitive("Doigt peint", PrimitiveType.Capsule, pos + new Vector3(-.25f + i * .12f, .06f, -.055f), new Vector3(.045f, .22f, .035f), pigment, root.transform).transform.rotation = Quaternion.Euler(0, 0, -12 + i * 5);
        }
        else if (symbol == 1)
        {
            var animal = Primitive("Bison gravé", PrimitiveType.Sphere, pos + new Vector3(0, .03f, -.055f), new Vector3(.22f, .11f, .05f), pigment, root.transform);
            animal.transform.rotation = Quaternion.Euler(0, 0, 10);
            Primitive("Corne gauche", PrimitiveType.Capsule, pos + new Vector3(-.22f, .18f, -.055f), new Vector3(.035f, .12f, .03f), pigment, root.transform).transform.rotation = Quaternion.Euler(0, 0, -35);
            Primitive("Corne droite", PrimitiveType.Capsule, pos + new Vector3(.22f, .18f, -.055f), new Vector3(.035f, .12f, .03f), pigment, root.transform).transform.rotation = Quaternion.Euler(0, 0, 35);
        }
        else
        {
            Primitive("Flamme gravée", PrimitiveType.Sphere, pos + new Vector3(0, .06f, -.055f), new Vector3(.16f, .26f, .05f), pigment, root.transform);
            for (int i = 0; i < 3; i++)
                Primitive("Étincelle", PrimitiveType.Sphere, pos + new Vector3(-.18f + i * .18f, .28f + (i % 2) * .08f, -.055f), new Vector3(.035f, .055f, .025f), pigment, root.transform);
        }
    }

    void BuildCaveArt()
    {
        // Animal silhouettes and hand marks on side walls, deliberately bold at VR viewing distance.
        for (int sideIndex = 0; sideIndex < 2; sideIndex++)
        {
            float x = sideIndex == 0 ? -3.64f : 3.64f;
            for (int i = 0; i < 4; i++)
            {
                float z = -2.2f + i * 1.3f;
                var body = Primitive("Silhouette de bison", PrimitiveType.Sphere, new Vector3(x, 1.62f + (i % 2) * .18f, z), new Vector3(.10f, .40f, .74f), i % 2 == 0 ? paintOchre : paintWhite);
                body.transform.rotation = Quaternion.Euler(0, 90, 0);
                body.GetComponent<Collider>().enabled = false;
                var head = Primitive("Tête gravée", PrimitiveType.Sphere, new Vector3(x, 1.78f + (i % 2) * .18f, z + .48f), new Vector3(.12f, .2f, .2f), body.GetComponent<Renderer>().sharedMaterial);
                head.GetComponent<Collider>().enabled = false;
                for (int leg = 0; leg < 4; leg++)
                {
                    float dz = z - .25f + leg * .16f;
                    var line = Primitive("Patte peinte", PrimitiveType.Cube, new Vector3(x, 1.13f, dz), new Vector3(.07f, .48f, .055f), body.GetComponent<Renderer>().sharedMaterial);
                    line.GetComponent<Collider>().enabled = false;
                }
            }
        }
        // Hanging stalactites overhead.
        for (int i = 0; i < 10; i++)
        {
            float x = -3.2f + i * .71f;
            float h = Random.Range(.35f, .9f);
            var spike = Primitive("Stalactite", PrimitiveType.Capsule, new Vector3(x, wallHeight - h / 2, 2.55f), new Vector3(.18f, h, .18f), darkRock);
            spike.transform.rotation = Quaternion.Euler(0, 0, Random.Range(-8, 8));
            spike.GetComponent<Collider>().enabled = false;
        }
    }

    void BuildMicroDetail()
    {
        // Small irregular stones break up the flat floor and make the space read at VR scale.
        for (int i = 0; i < 34; i++)
        {
            float x = Random.Range(-3.05f, 3.05f);
            float z = Random.Range(-2.75f, 2.75f);
            if (new Vector2(x, z - -.15f).magnitude < 1.15f) continue;
            float s = Random.Range(.035f, .12f);
            var pebble = Primitive("Éclat de roche", PrimitiveType.Sphere, new Vector3(x, .05f, z), new Vector3(s * 1.7f, s, s), i % 4 == 0 ? bone : darkRock);
            pebble.transform.rotation = Quaternion.Euler(Random.Range(0, 360), Random.Range(0, 360), Random.Range(0, 360));
        }
        // Mineral veins catch the firelight on the cave walls.
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? -3.34f : 3.34f;
            for (int i = 0; i < 7; i++)
            {
                float z = -2.5f + i * .8f;
                var vein = Primitive("Veine minérale", PrimitiveType.Capsule, new Vector3(x, 1.05f + (i % 3) * .5f, z), new Vector3(.025f, Random.Range(.2f, .5f), .025f), i % 2 == 0 ? paintWhite : paintOchre);
                vein.transform.rotation = Quaternion.Euler(0, 0, Random.Range(-35f, 35f));
                vein.GetComponent<Collider>().enabled = false;
            }
        }
    }

    void BuildPuzzle()
    {
        var puzzle = new GameObject("Énigme · Le rythme des braises").AddComponent<RituelBraises>();
        puzzle.salle = salle != null ? salle : FindFirstObjectByType<Salle>();
        puzzle.portail = portail;
        puzzle.sequenceAttendue = new[] { 0, 1, 0, 2 };
        puzzle.requireMaterials = true;
        var scenario = new GameObject("Scénario · préparer le feu").AddComponent<PrehistoireScenario>();
        scenario.rituel = puzzle;
        scenario.gameObject.AddComponent<PrehistoireInteractionAudio>();
        new GameObject("Éclats ocre des interactions").AddComponent<PrehistoireInteractionVfx>();
        puzzle.pierres = new Transform[3];
        Color[] colors = { new Color(1f, .25f, .04f), new Color(1f, .62f, .12f), new Color(.8f, .12f, .05f) };
        string[] names = { "Pierre-soleil", "Pierre-flamme", "Pierre-cendre" };
        for (int i = 0; i < 3; i++)
        {
            var stone = Primitive(names[i], PrimitiveType.Sphere, new Vector3(-.8f + i * .8f, .32f, 2.3f), new Vector3(.48f, .55f, .18f), Mat(names[i] + " gravée", colors[i] * .64f, false, true));
            stone.transform.rotation = Quaternion.Euler(0, 0, Random.Range(-7f, 7f));
            puzzle.pierres[i] = stone.transform;
            // Separate interaction zones prevent neighbouring stones from firing together.
            var trigger = stone.AddComponent<SphereCollider>(); trigger.isTrigger = true; trigger.radius = .38f;
            var rb = stone.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var interact = stone.AddComponent<PierreRituel>(); interact.index = i; interact.rituel = puzzle;
        }
        // Four large colored signs make the sequence legible at VR viewing distance.
        int[] clue = { 0, 1, 0, 2 };
        for (int i = 0; i < 4; i++)
        {
            var mark = Primitive("Signe du rythme " + (i + 1), PrimitiveType.Sphere,
                new Vector3(-.75f + i * .5f, 1.48f, 2.75f), new Vector3(.13f, .18f, .045f),
                clue[i] == 2 ? bone : Mat("Pigment du signe " + i, colors[clue[i]] * .65f));
            mark.GetComponent<Collider>().enabled = false;
        }
    }

    void OnDestroy() { foreach (var m in runtimeMaterials) if (m != null) Destroy(m); }
}

/// <summary>Touch a stone to repeat the cave painting rhythm: Sun, Flame, Sun, Ash.</summary>
public class RituelBraises : MonoBehaviour
{
    public Salle salle;
    public PortailSalle portail;
    public Transform[] pierres;
    public int[] sequenceAttendue = { 0, 1, 0, 2 };
    public bool requireMaterials;
    public bool materialsReady;
    readonly List<int> saisie = new List<int>();
    float[] cooldown = new float[3];
    bool resolu;

    void Update()
    {
        // Desktop/XR simulator fallback: 1, 2 and 3 reproduce the ritual without a headset.
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame) Toucher(0);
            if (Keyboard.current.digit2Key.wasPressedThisFrame) Toucher(1);
            if (Keyboard.current.digit3Key.wasPressedThisFrame) Toucher(2);
        }
#endif
    }

    public void Toucher(int index)
    {
        if (requireMaterials && !materialsReady) return;
        if (resolu || index < 0 || index >= 3 || saisie.Count >= sequenceAttendue.Length) return;
        if (Time.time < cooldown[index]) return;
        cooldown[index] = Time.time + .75f;
        saisie.Add(index);
        var interactionAudio = FindFirstObjectByType<PrehistoireInteractionAudio>();
        var interactionVfx = FindFirstObjectByType<PrehistoireInteractionVfx>();
        Vector3 stonePosition = pierres != null && pierres[index] != null ? pierres[index].position : transform.position;
        if (saisie[saisie.Count - 1] != sequenceAttendue[saisie.Count - 1])
        {
            saisie.Clear();
            interactionAudio?.PlayError(stonePosition);
            interactionVfx?.Burst(stonePosition, 5);
            Debug.Log("[Préhistoire] Le feu s'éteint : observez l'indice et recommencez.");
            return;
        }
        interactionAudio?.PlayStone(stonePosition);
        interactionVfx?.Burst(stonePosition, 9);
        if (saisie.Count == sequenceAttendue.Length)
        {
            resolu = true;
            interactionAudio?.PlaySuccess(stonePosition);
            interactionVfx?.Burst(stonePosition, 24);
            FindFirstObjectByType<PrehistoireFireEffect>()?.Ignite();
            // The passage only becomes available when the nightmare sequence finishes.
            var nightmare = FindFirstObjectByType<PrehistoireNightmareSequence>();
            if (nightmare != null) nightmare.Trigger();
            else { if (salle != null) salle.Terminer(); if (portail != null) portail.Ouvrir(); }
            Debug.Log("[Préhistoire] Rituel réussi : le passage vers le Japon s'ouvre.");
        }
    }
}

public class PrehistoireScenario : MonoBehaviour
{
    public RituelBraises rituel;
    bool pyrite, silex, fagot;
    public bool AllCollected => pyrite && silex && fagot;
    public bool HearthPrepared { get; private set; }

    public void Collect(string id)
    {
        if (id == "pyrite") pyrite = true;
        if (id == "silex") silex = true;
        if (id == "fagot") fagot = true;
        if (AllCollected && rituel != null)
        {
            var light = GameObject.Find("Lueur du foyer importé")?.GetComponent<Light>();
            if (light != null) light.intensity = .18f;
        }
    }

    public void PrepareHearth()
    {
        if (!AllCollected || HearthPrepared) return;
        HearthPrepared = true;
        if (rituel != null) rituel.materialsReady = true;
        FindFirstObjectByType<PrehistoireInteractionAudio>()?.PlaySuccess(new Vector3(0, .35f, -.2f));
        FindFirstObjectByType<PrehistoireInteractionVfx>()?.Burst(new Vector3(0, .35f, -.2f), 18);
        var light = GameObject.Find("Lueur du foyer importé")?.GetComponent<Light>();
        if (light != null) light.intensity = .35f;
    }
}

