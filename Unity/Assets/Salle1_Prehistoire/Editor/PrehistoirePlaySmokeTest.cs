using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class PrehistoirePlaySmokeTest
{
    const string RunningKey = "Desillusion.Valley.SmokeTest";
    static int stage, index, failures;
    static bool ticking;
    static double next, deadline;
    static RituelBraises ritual;
    static readonly int[] Pattern = { 0, 1, 0, 2 };

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Salle1_Prehistoire/Scenes/Salle1_Prehistoire.unity");
        PrehistoireAutoSceneRepair.Repair();
        EnterPlay();
    }

    public static void RefreshAndRun()
    {
        PrehistoireValleyInstaller.RefreshScene();
        EnterPlay();
    }

    static void EnterPlay()
    {
        SessionState.SetBool(RunningKey, true);
        ResumeOnLoad();
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void ResumeOnLoad()
    {
        if (!SessionState.GetBool(RunningKey, false)) return;
        EditorApplication.playModeStateChanged -= OnPlayMode;
        EditorApplication.playModeStateChanged += OnPlayMode;
        if (EditorApplication.isPlaying) EditorApplication.delayCall += Begin;
    }

    static void OnPlayMode(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        Begin();
    }

    static void Begin()
    {
        if (ticking) return;
        ticking = true;
        stage = index = failures = 0;
        EditorApplication.playModeStateChanged -= OnPlayMode;
        next = EditorApplication.timeSinceStartup + 3.0;
        deadline = EditorApplication.timeSinceStartup + 115.0;
        EditorApplication.update += Tick;
    }

    static void Check(bool success, string label)
    {
        Debug.Log("[PLAY TEST] " + (success ? "PASS " : "FAIL ") + label);
        if (!success) failures++;
    }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < next) return;
        if (stage == 0)
        {
            var intro = UnityEngine.Object.FindFirstObjectByType<PrehistoireOpeningSequence>();
            if ((Camera.main == null || (intro != null && intro.IsRunning)) && EditorApplication.timeSinceStartup < deadline)
                return;
            Check(Camera.main != null, "caméra joueur");
            CheckValley();
            CaptureValley();

            Check(UnityEngine.Object.FindFirstObjectByType<PrehistoireRoomBuilder>() != null, "constructeur de salle");
            Check(UnityEngine.Object.FindFirstObjectByType<PrehistoireAtmosphere>() != null, "ambiance sonore et particules");
            Check(GameObject.Find("Décor 3D - falaise, entrée et grotte") != null, "décor extérieur et grotte");
            var cave = GameObject.Find("19 - Grotte reconstruite - seuil, passage et foyer");
            Check(cave != null && cave.transform.Find("02 - Passage rocheux") != null,
                "passage interieur de la grotte reconstruit");
            var allTransforms = UnityEngine.Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var species in new[] { "Bird_-54_-270", "Reindeer_123_-212",
                "Mammoth_-72_-185", "Raptor_-24_44", "Trex_25_66" })
            {
                Transform found = null;
                foreach (var candidate in allTransforms)
                    if (candidate.name == species) { found = candidate; break; }
                Check(found != null, "animal place : " + species);
                if (found != null && (species.StartsWith("Bird_") ||
                    species.StartsWith("Raptor_") || species.StartsWith("Trex_")))
                {
                    var animator = found.GetComponentInChildren<Animator>(true);
                    Check(animator != null && animator.runtimeAnimatorController != null,
                        "controleur de squelette : " + species);
                }
            }
            var soundscape = UnityEngine.Object.FindFirstObjectByType<PrehistoireAtmosphere>();
            Check(soundscape != null && soundscape.caveDeep != null && soundscape.stream != null,
                "caverne et ruisseau sonorises");
            var caveBounce = UnityEngine.Object.FindFirstObjectByType<PrehistoireCaveFireBounce>();
            Check(caveBounce != null && caveBounce.hearth != null && caveBounce.hearth.intensity < .1f,
                "reflets du foyer eteints avant le rituel");
            var fire = UnityEngine.Object.FindFirstObjectByType<PrehistoireFireEffect>();
            Check(fire != null && fire.fireLight != null && fire.fireLight.intensity < .1f, "foyer éteint avant le rituel");
            ritual = UnityEngine.Object.FindFirstObjectByType<RituelBraises>();
            Check(ritual != null, "rituel créé");
            var pickups = UnityEngine.Object.FindObjectsByType<ScenarioPickup>(FindObjectsSortMode.None);
            Check(pickups.Length >= 3, "trois objets à récupérer");
            foreach (var pickup in pickups) pickup.Collect();
            var scenario = UnityEngine.Object.FindFirstObjectByType<PrehistoireScenario>();
            Check(scenario != null && scenario.AllCollected, "trois ressources collectées");
            var hearth = UnityEngine.Object.FindFirstObjectByType<ScenarioHearth>();
            Check(hearth != null, "foyer interactif présent");
            if (hearth != null) hearth.Prepare();
            Check(scenario != null && scenario.HearthPrepared && ritual != null && ritual.materialsReady,
                "foyer préparé avant le rituel");
            if (ritual == null) { Finish(); return; }
            stage = 1; next = EditorApplication.timeSinceStartup + 1;
        }
        else if (stage == 1)
        {
            ritual.Toucher(Pattern[index++]);
            if (index == Pattern.Length)
            {
                stage = 2;
                next = EditorApplication.timeSinceStartup + 6.0;
                deadline = EditorApplication.timeSinceStartup + 35.0;
            }
            else next = EditorApplication.timeSinceStartup + 1;
        }
        else
        {
            var portal = UnityEngine.Object.FindFirstObjectByType<PortailSalle>();
            if ((portal == null || !portal.Ouvert) && EditorApplication.timeSinceStartup < deadline) return;
            var caveBounce = UnityEngine.Object.FindFirstObjectByType<PrehistoireCaveFireBounce>();
            Check(caveBounce != null && caveBounce.hearth != null && caveBounce.hearth.intensity > .5f,
                "parois eclairees apres allumage du foyer");
            var fire = UnityEngine.Object.FindFirstObjectByType<PrehistoireFireEffect>();
            Check(fire != null && fire.fireLight != null && fire.fireLight.intensity > 2f, "feu allumé après le rituel");
            Check(portal != null && portal.Ouvert, "portail ouvert après cauchemar");
            Check(UnityEngine.Object.FindFirstObjectByType<Salle>()?.Terminee == true, "salle terminée");
            Finish();
        }
    }

    static void CheckValley()
    {
        var valley = PrehistoireValleyGameplay.Current;
        Check(valley != null, "carte Blender intégrée à la scène de jeu");
        if (valley == null) return;
        Check(Camera.main != null && Vector3.Distance(Camera.main.transform.position, valley.spawn) < 2.2f,
            "réveil au départ du sentier");
        Check(valley.GetComponentsInChildren<MeshRenderer>().Length > 1000, "relief et végétation importés");
        var native = GameObject.Find("Vallée des Arches - assets Unity");
        Check(native != null && native.GetComponentsInChildren<MeshRenderer>().Length >= 10,
            "assets Unity placés dans la vallée");
        var trex = native != null ? native.transform.Find("T. rex de la vallee") : null;
        var trexAnimator = trex != null ? trex.GetComponentInChildren<Animator>(true) : null;
        Check(trexAnimator != null && trexAnimator.runtimeAnimatorController != null &&
            trexAnimator.runtimeAnimatorController.animationClips.Length >= 4, "quatre clips du T. rex extérieur");
        var terrain = valley.transform.Find("Relief");
        Check(terrain != null && terrain.GetComponentsInChildren<MeshCollider>().Length >= 4,
            "berges et relief accessibles avec collision");
        if (terrain != null)
        {
            var colliders = terrain.GetComponentsInChildren<MeshCollider>();
            bool walkable = true;
            float previous = 0f;
            for (float z = valley.spawn.z; z < valley.caveThreshold; z += .5f)
            {
                var ray = new Ray(new Vector3(0f, 4f, z), Vector3.down);
                bool hitGround = false;
                foreach (var collider in colliders)
                    if (collider.Raycast(ray, out var hit, 8f))
                    {
                        if (Mathf.Abs(hit.point.y - previous) > .27f) walkable = false;
                        previous = hit.point.y;
                        hitGround = true;
                        break;
                    }
                walkable &= hitGround;
            }
            Check(walkable, "sol continu et praticable entre le départ et le seuil");
        }
        var pickups = UnityEngine.Object.FindObjectsByType<ScenarioPickup>(FindObjectsSortMode.None);
        bool hasOre = false, hasWood = false, hasFlint = false;
        foreach (var pickup in pickups)
        {
            if (pickup.itemId == "pyrite") hasOre |= pickup.transform.position.z < -34f;
            if (pickup.itemId == "fagot") hasWood |= pickup.transform.position.z < valley.caveThreshold;
            if (pickup.itemId == "silex") hasFlint |= pickup.transform.position.z > 0f;
        }
        Check(hasOre && hasWood && hasFlint, "ressources réparties entre le ruisseau, le seuil et la chambre");
    }

    static void CaptureValley()
    {
        const string option = "-valleyPreview";
        var args = Environment.GetCommandLineArgs();
        int idx = Array.IndexOf(args, option);
        if (idx < 0 || idx == args.Length - 1 || Camera.main == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            return;
        var source = Camera.main;
        var probe = new GameObject("Capture de vérification");
        var camera = probe.AddComponent<Camera>();
        camera.CopyFrom(source);
        camera.enabled = false;
        camera.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        camera.aspect = 16f / 9f;
        const int width = 1120, height = 630;
        var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            if (!RenderPipeline.SupportsRenderRequest(camera, request)) return;
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
            pixels.Apply(false);
            File.WriteAllBytes(args[idx + 1], pixels.EncodeToPNG());
            Debug.Log("[PLAY TEST] Capture Unity enregistrée.");
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Aperçu Unity indisponible : " + exception.Message);
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            UnityEngine.Object.Destroy(pixels);
            UnityEngine.Object.Destroy(probe);
        }
    }

    static void Finish()
    {
        EditorApplication.update -= Tick;
        SessionState.EraseBool(RunningKey);
        Debug.Log("[PLAY TEST] RESULT " + (failures == 0 ? "PASS" : "FAIL") + " failures=" + failures);
        EditorApplication.Exit(failures == 0 ? 0 : 1);
    }
}
