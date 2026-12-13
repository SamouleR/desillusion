using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public sealed class SanctuaryLevel : MonoBehaviour
{
    private enum Stage { Ritual, Projection, Observation, Cabinet, ShadowStudy, Alignment, Totality, Complete }

    private readonly Dictionary<Collider, Action> actions = new();


    private Stage stage;
    [SerializeField] private SanctuaryDemonFlight demonFlight;

    public void ConfigureDemonFlight(SanctuaryDemonFlight flight) => demonFlight = flight;
    [SerializeField] private SanctuaryVillager[] villagers = Array.Empty<SanctuaryVillager>();

    public void ConfigureVillagers(SanctuaryVillager[] cast) => villagers = cast;

    private void Cue(SanctuaryVillager.Beat beat)
    {
        foreach (SanctuaryVillager villager in villagers) villager.SetBeat(beat);
        if (demonFlight != null) demonFlight.SetBeat(beat);
    }

    private void React(int gesture)
    {
        foreach (SanctuaryVillager villager in villagers) villager.ReactToRitual(gesture);
        if (demonFlight != null) demonFlight.ReactToRitual(gesture);
    }
    private SanctuaryScore score;
    private Camera desktopCamera;
    [SerializeField] private SanctuaryMallet mallet;
    [SerializeField] private Salle salle;
#if UNITY_EDITOR
    private static bool previewOnly;
    private InputAction leftSim, rightSim;
    private string oldLeft,oldRight;
    private void SimulatorKeys()
    {
        const string assetPath="Assets/Samples/XR Interaction Toolkit/3.5.1/XR Interaction Simulator/XR Interaction Simulator Controls.inputactions";
        var controls=UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>(assetPath);
        if(!controls)return;
        leftSim=controls.FindAction("Toggle Manipulate Left");
        rightSim=controls.FindAction("Toggle Manipulate Right");
        if(leftSim == null || rightSim == null || leftSim.bindings.Count == 0 || rightSim.bindings.Count == 0)
        {
            leftSim = rightSim = null;
            return;
        }
        oldLeft=leftSim.bindings[0].overridePath;
        oldRight=rightSim.bindings[0].overridePath;
        leftSim.ApplyBindingOverride(0,"<Keyboard>/f3");
        rightSim.ApplyBindingOverride(0,"<Keyboard>/f4");
    }
    private void RestoreKeys()
    {
        if(leftSim!=null){
            if(oldLeft==null) leftSim.RemoveBindingOverride(0);
            else leftSim.ApplyBindingOverride(0,oldLeft);
        }
        if(rightSim!=null){
            if(oldRight==null) rightSim.RemoveBindingOverride(0);
            else rightSim.ApplyBindingOverride(0,oldRight);
        }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetPreview() => previewOnly=false;
#endif
    private bool useRig;
    private void Awake()
    {
        if (salle && salle.portail) salle.portail.GetComponent<Renderer>().enabled = false;
        useRig=XRSettings.isDeviceActive;
#if UNITY_EDITOR
        if(!useRig && !previewOnly)
        {
            SimulatorKeys();
            // Le simulateur est fourni par les réglages XRI communs.
            useRig=true;
        }
#endif
    }
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private Light altarLight;
    [SerializeField] private TextMesh prompt;
    [SerializeField] private GameObject flame;
    [SerializeField] private GameObject incenseSmoke;
    [SerializeField] private GameObject projection;
    [SerializeField] private SanctuaryEclipse eclipse;
    [SerializeField] private GameObject shutter;
    [SerializeField] private GameObject apparatus;
    [SerializeField] private GameObject moon;
    [SerializeField] private GameObject shadow;
    [SerializeField] private GameObject bell;
    [SerializeField] private GameObject moonTowardCenter;
    [SerializeField] private GameObject moonTowardEdge;
    private AudioClip bellClip;
    private enum RitualCue { Listening, Bell, Incense, Candle }
    private RitualCue ritualCue;
    [SerializeField] private SanctuaryRitualBench ritualBench;

    [SerializeField] private GameObject observationButton, alignmentButton;
    [SerializeField] private SanctuaryTambour cabinet;
    [SerializeField] private GameObject cabinetHandle;
    private SanctuaryTellurium model;
    private const int InitialSteps = 5;
    private int remaining = InitialSteps;
    private int approachSide = 1;
    private float alignedSince = -1;
    [SerializeField] private TextMesh paperHint, tableHint;
    private bool shadowObserved;

    public void ConfigureSteps(GameObject observation, GameObject proceed, TextMesh rearText,
        TextMesh modelText, SanctuaryTambour cabinetDoor, GameObject doorHandle)
    {
        observationButton = observation;
        alignmentButton = proceed;
        paperHint = rearText;
        tableHint = modelText;
        cabinet = cabinetDoor;
        cabinetHandle = doorHandle;
    }

    private float desktopYaw;
    private float desktopPitch;

    public void ConfigureProjection(SanctuaryEclipse sequence, GameObject paperProjection, GameObject woodenShutter)
    {
        eclipse = sequence;
        projection = paperProjection;
        shutter = woodenShutter;
    }

    public void ConfigureRitualBench(SanctuaryRitualBench bench) => ritualBench = bench;

    private void Start()
    {
        score=gameObject.AddComponent<SanctuaryScore>();
        Transform rig = GameObject.Find("Joueur VR")?.transform;
#if UNITY_EDITOR
        if(useRig && !XRSettings.isDeviceActive && rig)
        {
            // Simulated controllers come from the Input System, without a native XR display.
            var modes=rig.GetComponent<UnityEngine.XR.Interaction.Toolkit.Inputs.XRInputModalityManager>();
            if(modes) modes.enabled=false;
            foreach(var controller in rig.GetComponentsInChildren<Transform>(true))
                if(controller.name=="Left Controller" || controller.name=="Right Controller")
                    controller.gameObject.SetActive(true);
            foreach(var driver in rig.GetComponentsInChildren<UnityEngine.InputSystem.XR.TrackedPoseDriver>())
                driver.ignoreTrackingState=true;
        }
#endif
        if(useRig && rig) SanctuaryHand.Install(rig);
        Transform locomotion = rig != null ? rig.Find("Locomotion") : null;
        if (locomotion != null)
            locomotion.gameObject.SetActive(false);

        flame.SetActive(false);
        incenseSmoke.SetActive(false);
        projection.SetActive(false);
        observationButton.SetActive(false);
        alignmentButton.SetActive(false);
        paperHint.text = "";
        tableHint.text = "";

        Interactable(alignmentButton, StartAlignment);
        Interactable(cabinetHandle, OpenCabinet);
        apparatus.SetActive(true);
        shadow.SetActive(false);
        model = apparatus.GetComponent<SanctuaryTellurium>();
        eclipse.Bind(model);
        model.lamp.enabled = false;
        mallet.Hit=RingBell;
        if(!useRig) Interactable(bell, RingBell);
        ritualBench.Initialize(PlaceIncense, LightCandle, Say, useRig);
        Interactable(shutter, OpenShutter);
        Interactable(moonTowardCenter, () => MoveMoon(1));
        Interactable(moonTowardEdge, () => MoveMoon(-1));

        Say("Toma — Il fait nuit en plein jour… Regardez au-dessus des toits.");
#if UNITY_EDITOR
        if(leftSim!=null) prompt.text+="\nF3 gauche  ·  F4 droite  ·  maintenir G pour saisir";
#endif
        StartCoroutine(After(12f, "Aya — Quelque chose passe derrière les arbres…", () =>
        {
            ritualCue = RitualCue.Bell;
            Say(useRig ? "Genji — Prends le maillet appuyé contre l’autel. Frappe la cloche !" : "Genji — Sonnez la cloche. Peut-être que le bruit les fera fuir.");
        }));
    }


    private void Update()
    {
        if (stage == Stage.Alignment && remaining == 0 && Mathf.Abs(model.Separation) < .0001f)
        {
            if (alignedSince < 0f) alignedSince = Time.time;
            if (Time.time - alignedSince >= 9f) StartTotality();
        }
        else alignedSince = -1f;

        if (salle && salle.Terminee && salle.portail)
            salle.portail.GetComponent<Renderer>().enabled = true;
        UpdateDesktopPreview();
        if (stage == Stage.Observation && eclipse.ShutterOpen) WatchPaper();
    }
    private void UpdateDesktopPreview()
    {
#if UNITY_EDITOR
        if(!XRSettings.isDeviceActive && Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame)
        {
            previewOnly=!previewOnly;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }
#endif
        if (useRig || Keyboard.current == null || Mouse.current == null)
            return;

        if (desktopCamera == null)
        {
            Camera headsetCamera = Camera.main;
            if (headsetCamera != null)
                headsetCamera.gameObject.SetActive(false);

            GameObject view = new("Aperçu sans casque", typeof(Camera), typeof(AudioListener));
            view.transform.position = new Vector3(0, 1.58f, -0.45f);
            view.tag = "MainCamera";
            desktopCamera = view.GetComponent<Camera>();
            desktopCamera.nearClipPlane = 0.04f;
            desktopCamera.fieldOfView = 70;
        }

        Keyboard keys = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (mouse.rightButton.isPressed)
        {
            Vector2 look = mouse.delta.ReadValue() * 0.13f;
            desktopYaw += look.x;
            desktopPitch = Mathf.Clamp(desktopPitch - look.y, -70, 70);
            desktopCamera.transform.rotation = Quaternion.Euler(desktopPitch, desktopYaw, 0);
        }

        if (mouse.leftButton.wasPressedThisFrame &&
            Physics.Raycast(desktopCamera.ScreenPointToRay(mouse.position.ReadValue()), out RaycastHit hit, 3f))
        {
            if (actions.TryGetValue(hit.collider, out Action action)) action();
            else ritualBench.DesktopSelect(hit.collider);
        }

        if (keys.xKey.wasPressedThisFrame) ritualBench.DesktopDrop();
        if (keys.digit1Key.wasPressedThisFrame) RingBell();
        if (keys.digit2Key.wasPressedThisFrame || keys.digit3Key.wasPressedThisFrame) ritualBench.DesktopAdvance();

        if (keys.eKey.wasPressedThisFrame) OpenShutter();

        if (keys.enterKey.wasPressedThisFrame)
        {
            if (stage == Stage.Cabinet) OpenCabinet();
            else StartAlignment();
        }
        if (keys.leftArrowKey.wasPressedThisFrame) MoveMoon(-1);
        if (keys.rightArrowKey.wasPressedThisFrame) MoveMoon(1);
        if (keys.rKey.wasPressedThisFrame) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void RingBell()
    {
        if(!bellClip) bellClip = CreateBellSound();
        audioSource.PlayOneShot(bellClip);
        score.Bell();
        if (stage != Stage.Ritual || ritualCue != RitualCue.Bell) return;
        ritualCue = RitualCue.Listening;
        React(0);
        Say("Genji — Écoutez… Elles se sont éloignées.");
        StartCoroutine(After(17f, "Toma — Elles reviennent. Et le jour baisse encore.", () =>
        {
            ritualCue = RitualCue.Incense;
            ritualBench.BeginIncense();
        }));
    }

    private void PlaceIncense()
    {
        if (stage != Stage.Ritual || ritualCue != RitualCue.Incense) return;
        ritualCue = RitualCue.Listening;
        React(2);
        incenseSmoke.SetActive(true);
        Say("Aya — Regardez la fumée. Les ombres sont toujours là.");
        StartCoroutine(After(17f, "Genji — Le Soleil faiblit encore.", () =>
        {
            ritualCue = RitualCue.Candle;
            ritualBench.BeginCandle();
        }));
    }

    private void LightCandle()
    {
        if (stage != Stage.Ritual || ritualCue != RitualCue.Candle) return;
        ritualCue = RitualCue.Listening;
        flame.SetActive(true);
        React(1);
        altarLight.intensity = 1.4f;
        eclipse.RevealWoodLight();
        Say("Genji — La flamme tient. Le ciel, lui, ne s’éclaircit pas.");
        StartCoroutine(After(15f, "Aya — Attendez… Il y a un drôle de reflet sur le bois, derrière vous.", () =>
        {
            stage = Stage.Projection;
            Cue(SanctuaryVillager.Beat.Projection);

            Say("Aya — Cette lumière sur le bois… Soulevez le volet, pour voir.");
        }));
    }

    private void OpenShutter()
    {
        if (stage != Stage.Projection) return;
        stage = Stage.Observation;
        score.Discovery();
        eclipse.OpenShutter(shutter.transform);
        projection.SetActive(true);
        shutter.GetComponent<Collider>().enabled = false;
        Say("Aya — Là, sur le papier… Vous voyez cette courbe ?");
    }

    private float gazeSeconds;
    private bool crescentSeen;

    private void WatchPaper()
    {
        if (crescentSeen) return;
        Camera view = useRig ? Camera.main : desktopCamera;
        if (view == null) return;
        Vector3 target = projection.transform.position;
        Vector3 delta = target - view.transform.position;
        // Limit the sight line to the opening between the guides.
        float depth = -delta.z;
        if (depth <= .245f) { gazeSeconds = 0; return; }
        Vector3 atFrame = target - delta * (.244f / depth) - eclipse.transform.position;
        float tolerance = Mathf.Clamp(Mathf.Atan2(.23f, depth) * Mathf.Rad2Deg, 12f, 24f);
        bool visible = Mathf.Abs(atFrame.x) < .397f && atFrame.y < .232f && atFrame.y > -.29f
            && Vector3.Angle(view.transform.forward, delta) < tolerance;
        gazeSeconds = visible ? gazeSeconds + Time.deltaTime : 0;
        if (gazeSeconds < 1.65f) return;
        crescentSeen = true;
        Say("Aya — C’est le même croissant que sur le bois…");
        StartCoroutine(After(12f, "Genji — La lumière passe par le petit trou. D’où vient cette ombre ?", ObserveProjection));
    }

    private void ObserveProjection()
    {
        if (stage != Stage.Observation || !crescentSeen) return;
        stage = Stage.Cabinet;
        paperHint.text = "La lumière du Soleil traverse le petit trou.";
        tableHint.text = "Soulevez la poignée du rideau en bois.";
        Cue(SanctuaryVillager.Beat.Alignment);
        Say("Toma — À votre droite, essayez le rideau de l’établi.");
    }

    private void OpenCabinet()
    {
        if (stage != Stage.Cabinet || cabinet.IsOpening) return;
        cabinet.Open();
        eclipse.BeginAdjustment();
        model.lamp.enabled = true;
        tableHint.text = "Le rideau remonte dans le meuble…";
        StartCoroutine(After(cabinet.OpenDuration, null, () =>
        {
            stage = Stage.ShadowStudy;
            tableHint.text = "Tournez le bras vers la droite.\nRegardez la tache sur le globe.";
        }));
    }

    private void ObserveShadow()
    {
        shadowObserved = true;
        Cue(SanctuaryVillager.Beat.Shadow);
        tableHint.text = "Regardez l’ombre sur le globe.\nD’où vient-elle ?";
        StartCoroutine(After(20f, null, () =>
        {
            tableHint.text = "La sphère intercepte la lumière.\nTouchez la plaque pour essayer l’alignement.";
            alignmentButton.SetActive(true);
        }));
    }

    private void StartAlignment()
    {
        if (stage != Stage.ShadowStudy || !alignmentButton.activeSelf) return;
        stage = Stage.Alignment;
        score.Alignment();
        alignmentButton.SetActive(false);

        tableHint.text = "Placez la Lune entre le Soleil et la Terre.\nObservez la réaction du globe.";
        Cue(SanctuaryVillager.Beat.Alignment);
    }

    private void MoveMoon(int direction)
    {
        if (stage != Stage.Alignment && (stage != Stage.ShadowStudy || shadowObserved)) return;
        int next = Mathf.Clamp(remaining - direction, -InitialSteps, InitialSteps);
        if (next == remaining) return;
        if (next == 0) approachSide = remaining > 0 ? 1 : -1;
        remaining = next;
        alignedSince = -1f;
        model.Aim(remaining * SanctuaryTellurium.StartingGap / InitialSteps);
        shadow.SetActive(Mathf.Abs(remaining) <= 3);
        if (stage == Stage.ShadowStudy)
        {
            if (shadow.activeSelf) ObserveShadow();
            return;
        }
        score.Centered(remaining==0);
        tableHint.text = remaining == 0
            ? "Gardez les trois astres alignés.\nRegardez ce qui se passe dans le ciel."
            : "Tournez le bras. Observez le croissant\net l’ombre sur la Terre.";
    }

    private void StartTotality()
    {
        stage = Stage.Totality;
        score.Totality();
        Cue(SanctuaryVillager.Beat.Reveal);
        eclipse.Reveal(approachSide);
        StartCoroutine(After(8.5f, null, () => shadow.SetActive(false)));
        tableHint.text = "Levez les yeux au-dessus de la cour.";
        Say("Toma — La Lune passe devant le Soleil…");
        StartCoroutine(After(13f, "Aya — Ce que nous voyions, c’était son ombre.", () =>
        {
            stage = Stage.Complete;
            if (salle) salle.Terminer();
            Say("Le Soleil, la Lune et la Terre étaient alignés.\nVous venez de reproduire une éclipse solaire.\nEntrez dans le cercle au sol derrière vous, à droite.");
        }));
    }

    private IEnumerator After(float duration, string halfwayLine, Action action)
    {
        if (halfwayLine != null)
        {
            yield return new WaitForSeconds(duration * 0.47f);
            Say(halfwayLine);
            yield return new WaitForSeconds(duration * 0.53f);
        }
        else
        {
            yield return new WaitForSeconds(duration);
        }

        action();
    }
    private void Say(string text) => prompt.text = text;

    private void Interactable(GameObject target, Action action)
    {
        Collider collider = target.GetComponent<Collider>();
        actions.Add(collider, action);
        target.AddComponent<XRSimpleInteractable>().selectEntered.AddListener(_ => action());
    }


    private static AudioClip CreateBellSound()
    {
        const int sampleRate = 24000;
        float[] samples = new float[sampleRate * 3];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / sampleRate;
            float tone = Mathf.Sin(2 * Mathf.PI * 210 * t) + 0.4f * Mathf.Sin(2 * Mathf.PI * 511 * t);
            samples[i] = tone * Mathf.Exp(-2.5f * t) * Mathf.Min(1, t * 160) * 0.28f;
        }

        AudioClip clip = AudioClip.Create("Cloche du sanctuaire", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void OnDestroy()
    {
#if UNITY_EDITOR
        RestoreKeys();
#endif
        if (bellClip != null) Destroy(bellClip);
    }
}
