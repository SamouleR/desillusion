using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class PrehistoireSceneInstaller
{
    // Installation relancée à chaque recompilation pour maintenir la scène jouable.
    const string ScenePath = "Assets/Salle1_Prehistoire/Scenes/Salle1_Prehistoire.unity";
    const string RootName = "Prehistoire · Décor et assets";

    static PrehistoireSceneInstaller()
    {
        EditorApplication.delayCall += Install;
        EditorSceneManager.sceneOpened += (_, __) => EditorApplication.delayCall += Install;
    }

    public static void BatchBuild()
    {
        EditorSceneManager.OpenScene(ScenePath);
        Install();
        if (GameObject.Find("Décor 3D - falaise, entrée et grotte") == null)
            throw new System.InvalidOperationException("Les modules de grotte importés sont introuvables.");
        EditorSceneManager.SaveOpenScenes();
    }

    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path != ScenePath) return;

        var builder = Object.FindFirstObjectByType<PrehistoireRoomBuilder>();
        if (builder == null)
        {
            var root = new GameObject("PrehistoireRoomBuilder");
            builder = root.AddComponent<PrehistoireRoomBuilder>();
            builder.salle = Object.FindFirstObjectByType<Salle>();
            builder.portail = Object.FindFirstObjectByType<PortailSalle>();
        }
        if (builder.GetComponent<PrehistoirePlayerBootstrap>() == null)
            builder.gameObject.AddComponent<PrehistoirePlayerBootstrap>();
        builder.useProceduralFallback = !HasImportedModelAssets();

        var decor = GameObject.Find(RootName) ?? new GameObject(RootName);
        // Replace only our failed generated cave; preserve all user-authored objects.
        var oldCave = GameObject.Find("Caverne préhistorique");
        if (oldCave != null) Object.DestroyImmediate(oldCave);
        // The large single Sketchfab rock cannot serve as a room; the modular cave below replaces it.
        var audioObject = GameObject.Find("Ambiance · grotte préhistorique");
        if (audioObject == null)
        {
            audioObject = new GameObject("Ambiance · grotte préhistorique");
            var source = audioObject.AddComponent<AudioSource>();
            var controller = audioObject.AddComponent<PrehistoireAudioController>();
            controller.source = source;
            var audioGuids = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Salle1_Prehistoire/Sons" });
            if (audioGuids.Length > 0)
                controller.ambience = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(audioGuids[0]));
        }
        AddAsset("Assets/Salle1_Prehistoire/Prefabs/Torche/Sans titre.fbx", "Torche préhistorique", new Vector3(-1.6f, 1.15f, .5f), new Vector3(.65f, .65f, .65f), decor.transform);
        AddAsset("Assets/Salle1_Prehistoire/Modeles/FBX_Export/fireplace.fbx", "Foyer importé", new Vector3(0, 0, -.2f), new Vector3(1f, 1f, 1f), decor.transform);
        AddAsset("Assets/Salle1_Prehistoire/Modeles/FBX_Export/logs.fbx", "Bûches de la grotte", new Vector3(-2.2f, .18f, -.7f), new Vector3(.55f, .55f, .55f), decor.transform);
        AddAsset("Assets/Salle1_Prehistoire/Modeles/FBX_Export/large_petrified_wood_tree_trunk.fbx", "Tronc fossilisé", new Vector3(2.6f, .3f, 1.8f), new Vector3(.8f, .8f, .8f), decor.transform);
        AddAsset("Assets/Salle1_Prehistoire/Modeles/FBX_Export/tied_bundle_of_dry_firewood_twigs__kindling.fbx", "Fagot sec", new Vector3(-1.75f, .38f, 7.1f), new Vector3(.55f, .55f, .55f), decor.transform);
        AddAsset("Assets/Salle1_Prehistoire/Modeles/FBX_Export/pyrite.fbx", "Pyrite", new Vector3(-2.2f, .43f, -3.3f), new Vector3(.35f, .35f, .35f), decor.transform);
        AddAsset("Assets/Salle1_Prehistoire/Modeles/FBX_Export/flint_arrowhead.fbx", "Pointe de silex", new Vector3(2.15f, .4f, 3.6f), new Vector3(.35f, .35f, .35f), decor.transform);
        AttachHearth();
        AttachPickup("Pyrite", "pyrite");
        AttachPickup("Pointe de silex", "silex");
        AttachPickup("Fagot sec", "fagot");
        InstallPackDetails(decor.transform);
        var nightmareObject = GameObject.Find("Réveil du cauchemar");
        if (nightmareObject == null)
        {
            nightmareObject = new GameObject("Réveil du cauchemar");
            var nightmare = nightmareObject.AddComponent<PrehistoireNightmareSequence>();
            nightmare.portail = Object.FindFirstObjectByType<PortailSalle>();
            nightmare.salle = Object.FindFirstObjectByType<Salle>();
        }
        InstallBoneShadows();
        InstallAtmosphere(builder, audioObject);
        PrehistoireArtDirectionInstaller.Build();
        PrehistoireVRInstaller.Build(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static bool HasImportedModelAssets()
    {
        string[] guids = AssetDatabase.FindAssets("t:Model", new[] { "Assets/Salle1_Prehistoire/Modeles" });
        return guids != null && guids.Length > 0;
    }

    static void AddAsset(string path, string name, Vector3 position, Vector3 scale, Transform parent)
    {
        var existing = GameObject.Find(name);
        if (existing != null)
        {
            if (name == "Grotte Sketchfab (pixol3d)") { ApplyGrottoMaterial(existing); AddCaveColliders(existing); }
            return;
        }
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null) return;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        if (instance == null) return;
        instance.name = name;
        instance.transform.SetParent(parent);
        instance.transform.position = position;
        instance.transform.localScale = Vector3.one;
        // The cave is authored in metres; normalising its full bounds to 1 m made it invisible to the player.
        if (name == "Grotte Sketchfab (pixol3d)")
        {
            instance.transform.localScale = scale;
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                var b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                instance.transform.position += new Vector3(-b.center.x, -.12f - b.min.y, -b.center.z);
            }
            ApplyGrottoMaterial(instance);
        }
        else NormalizeToTargetSize(instance, scale);
        if (name != "Grotte Sketchfab (pixol3d)" && instance.GetComponentInChildren<Collider>() == null)
            instance.AddComponent<BoxCollider>();
        if (name == "Grotte Sketchfab (pixol3d)") AddCaveColliders(instance);
    }

    static void ApplyGrottoMaterial(GameObject cave)
    {
        const string folder = "Assets/Salle1_Prehistoire/Modeles/Sketchfab_Grotto/textures/";
        const string materialPath = "Assets/Salle1_Prehistoire/Materiaux/Grotto_Sketchfab_URP.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader);
            material.name = "Grotto Sketchfab URP";
            AssetDatabase.CreateAsset(material, materialPath);
        }
        var color = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "GRUTA_BASE_defaultMat_BaseColor.png");
        var normalPath = folder + "GRUTA_BASE_defaultMat_Normal.png";
        var normalImporter = AssetImporter.GetAtPath(normalPath) as TextureImporter;
        if (normalImporter != null && normalImporter.textureType != TextureImporterType.NormalMap)
        {
            normalImporter.textureType = TextureImporterType.NormalMap;
            normalImporter.SaveAndReimport();
        }
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        var roughness = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "GRUTA_BASE_defaultMat_Roughness.png");
        if (color != null) material.SetTexture("_BaseMap", color);
        if (normal != null) { material.SetTexture("_BumpMap", normal); material.EnableKeyword("_NORMALMAP"); }
        // URP expects gloss (the inverse of roughness); leave its roughness map unbound
        // until it is converted instead of making the cave unnaturally reflective.
        material.SetFloat("_Smoothness", .16f);
        EditorUtility.SetDirty(material);
        foreach (var renderer in cave.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = material;
    }

    static void InstallBoneShadows()
    {
        var host = GameObject.Find("Ombres de créatures préhistoriques") ?? new GameObject("Ombres de créatures préhistoriques");
        var effect = host.GetComponent<PrehistoireShadowIllusions>();
        if (effect == null) effect = host.AddComponent<PrehistoireShadowIllusions>();
        var assets = AssetDatabase.FindAssets("t:Model", new[] { "Assets" });
        var models = new System.Collections.Generic.List<GameObject>();
        foreach (var guid in assets)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.ToLowerInvariant().Contains("skeletons mini set") && !path.ToLowerInvariant().Contains("bone creatures") && !path.ToLowerInvariant().Contains("skeletonsfreeset")) continue;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model != null) models.Add(model);
            if (models.Count == 3) break;
        }
        effect.creatures = models.ToArray();
    }

    static void InstallPackDetails(Transform parent)
    {
        // The real Sketchfab cave supplies the structure. Asset Store modules dress its edges.
        var candidates = new System.Collections.Generic.List<string>();
        var guids = new System.Collections.Generic.HashSet<string>(AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }));
        guids.UnionWith(AssetDatabase.FindAssets("t:Model", new[] { "Assets" }));
        foreach (var guid in guids)
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var lower = path.ToLowerInvariant();
            if (!lower.Contains("mines and cave") && !lower.Contains("realistic rock set") && !lower.Contains("limestone rock strata")) continue;
            var filename = System.IO.Path.GetFileNameWithoutExtension(lower);
            if (!filename.Contains("rock") && !filename.Contains("stone") && !filename.Contains("boulder") && !filename.Contains("stalag")) continue;
            if (lower.Contains("demo") || lower.Contains("sample scene")) continue;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) candidates.Add(path);
            if (candidates.Count >= 12) break;
        }
        Vector3[] places = {
            new Vector3(-2.8f,.05f,-2.8f), new Vector3(2.8f,.05f,-2.5f),
            new Vector3(-2.8f,.1f,-1.1f), new Vector3(2.8f,.1f,-.5f),
            new Vector3(-2.9f,.05f,1.1f), new Vector3(2.85f,.05f,1.4f),
            new Vector3(-2.8f,.05f,2.7f), new Vector3(2.75f,.05f,3.2f),
            new Vector3(-2.6f,.05f,-3.9f), new Vector3(2.6f,.05f,-3.7f),
            new Vector3(-2.8f,.05f,4.1f), new Vector3(2.7f,.05f,4.2f)
        };
        for (int i = 0; i < candidates.Count; i++)
        {
            string name = "Roche détaillée Asset Store " + (i + 1);
            AddAsset(candidates[i], name, places[i], Vector3.one * (i % 3 == 0 ? 1.65f : 1.1f), parent);
            var placed = GameObject.Find(name);
            if (placed != null) placed.transform.rotation = Quaternion.Euler(0, i * 87f, 0);
        }
    }

    static void InstallCaveMusic()
    {
        var controller = Object.FindFirstObjectByType<PrehistoireAudioController>();
        if (controller == null) return;
        var cave = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Salle1_Prehistoire/Assets_Tiers/Audio/Nature - Essentials/Ambiance_Cave_Dark_Loop_Stereo.wav");
        if (cave != null)
        {
            controller.ambience = cave;
            EditorUtility.SetDirty(controller);
            return;
        }
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.ToLowerInvariant().Contains("caves and dungeons")) continue;
            controller.ambience = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            EditorUtility.SetDirty(controller);
            break;
        }
    }

    static void InstallAtmosphere(PrehistoireRoomBuilder builder, GameObject previousAudio)
    {
        const string folder = "Assets/Salle1_Prehistoire/Assets_Tiers/Audio/Nature - Essentials/";
        var host = GameObject.Find("Paysage sonore et particules préhistoriques") ??
            new GameObject("Paysage sonore et particules préhistoriques");
        var atmosphere = host.GetComponent<PrehistoireAtmosphere>();
        if (atmosphere == null) atmosphere = host.AddComponent<PrehistoireAtmosphere>();
        atmosphere.wind = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + "Ambiance_Wind_Forest_Loop_Stereo.wav");
        atmosphere.night = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + "Ambiance_Night_Loop_Stereo.wav");
        atmosphere.birds = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + "Ambiance_Forest_Birds_Loop_Stereo.wav");
        atmosphere.insects = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + "Ambiance_Cicadas_Loop_Stereo.wav");
        atmosphere.cave = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + "Ambiance_Cave_Dark_Loop_Stereo.wav");
        atmosphere.caveDeep = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + "Ambiance_Cave_Deep_Loop_Stereo.wav");
        atmosphere.drips = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + "Ambiance_Cave_Drips_Loop_Stereo.wav");
        atmosphere.stream = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + "Ambiance_Stream_Calm_Loop_Stereo.wav");
        if (previousAudio != null) previousAudio.SetActive(false);

        var fireObject = GameObject.Find("Crépitement du foyer") ?? new GameObject("Crépitement du foyer");
        fireObject.transform.position = new Vector3(0, .35f, -.2f);
        var source = fireObject.GetComponent<AudioSource>();
        if (source == null) source = fireObject.AddComponent<AudioSource>();
        source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(folder + "Ambiance_Firecamp_Small_Loop_Mono.wav");
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 1f;
        source.volume = .65f;
        source.minDistance = .7f;
        source.maxDistance = 11f;
        builder.fireAudio = source;
        EditorUtility.SetDirty(atmosphere);
        EditorUtility.SetDirty(builder);
    }

    static void AddCaveColliders(GameObject cave)
    {
        foreach (var filter in cave.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.GetComponent<Collider>() != null) continue;
            var collider = filter.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
        }
    }

    static void NormalizeToTargetSize(GameObject instance, Vector3 targetScale)
    {
        var renderers = instance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) { instance.transform.localScale = targetScale; return; }
        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        float largest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        float targetLargest = Mathf.Max(targetScale.x, Mathf.Max(targetScale.y, targetScale.z));
        if (largest > 0.0001f) instance.transform.localScale = Vector3.one * (targetLargest / largest);
    }

    static void AttachPickup(string objectName, string itemId)
    {
        var go = GameObject.Find(objectName);
        if (go == null || go.GetComponent<ScenarioPickup>() != null) return;
        var pickup = go.AddComponent<ScenarioPickup>();
        pickup.itemId = itemId;
    }

    static void AttachHearth()
    {
        var foyer = GameObject.Find("Foyer importé");
        if (foyer == null) return;
        var hearth = foyer.GetComponent<ScenarioHearth>();
        if (hearth == null) hearth = foyer.AddComponent<ScenarioHearth>();
        const string models = "Assets/Salle1_Prehistoire/Modeles/FBX_Export/";
        hearth.kindlingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(models + "tied_bundle_of_dry_firewood_twigs__kindling.fbx");
        hearth.pyritePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(models + "pyrite.fbx");
        hearth.flintPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(models + "flint_arrowhead.fbx");
        EditorUtility.SetDirty(hearth);
    }
}
