using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class PrehistoireValleyInstaller
{
    const string ScenePath = "Assets/Salle1_Prehistoire/Scenes/Salle1_Prehistoire.unity";
    const string AssetRoot = "Assets/Salle1_Prehistoire/ValleeDesArches";
    const string MapPrefab = AssetRoot + "/ValleeDesArches.prefab";
    const string ExportPath = "Tools/BlenderMapWork/UnityExport";
    const string LegacyName = "Décor 3D - falaise, entrée et grotte";
    const string Skog = "Assets/Salle1_Prehistoire/Assets_Tiers/Environnements/Skog/Prefabs/";
    const string FreeRocks = "Assets/Salle1_Prehistoire/Assets_Tiers/Environnements/Free_Rocks/_prefabs/";
    const string TreeLog = "Assets/Salle1_Prehistoire/Assets_Tiers/Accessoires/RetroStyleGames/StickTogether/Environment/TreeLog/Prefabs/P_TreeLog.prefab";
    public const string ImportedName = "Vallée des Arches - carte Blender";

    [Serializable] sealed class Export
    {
        public Surface[] materials;
        public Geometry[] meshes;
        public Placement[] objects;
    }

    [Serializable] sealed class Surface
    {
        public string id, name, texture, rock, trail;
        public float[] color;
        public float mode, alphaCutoff, wind;
    }

    [Serializable] sealed class Geometry
    {
        public string id;
        public int vertexCount;
        public string[] materials;
    }

    [Serializable] sealed class Placement
    {
        public string name, mesh, group;
        public int collision;
        public float[] position, rotation, scale;
    }

    [MenuItem("Désillusion/Salle 1/Importer la Vallée des Arches")]
    public static void Install()
    {
        RunImport();
        var scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.isLoaded)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        PrehistoireAutoSceneRepair.Repair();
        MergeScene(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Impossible de sauvegarder Salle1_Prehistoire.");
        AssetDatabase.SaveAssets();
    }

    public static void RefreshScene()
    {
        var scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        PrehistoireAutoSceneRepair.Repair();
        MergeScene(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Impossible de sauvegarder Salle1_Prehistoire.");
        AssetDatabase.SaveAssets();
    }

    static void RunImport()
    {
        var index = Path.Combine(ExportPath, "map.json");
        if (!File.Exists(index))
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(MapPrefab) != null)
                return;
            throw new FileNotFoundException("Export Blender absent. Lancer Tools/export_vallee_unity.py dans Blender.", index);
        }
        var export = JsonUtility.FromJson<Export>(File.ReadAllText(index));
        if (export.meshes == null || export.objects == null || export.materials == null || export.objects.Length == 0)
            throw new InvalidDataException("Le manifeste de la vallée est vide.");

        EnsureFolder(AssetRoot);
        EnsureFolder(AssetRoot + "/Textures");
        EnsureFolder(AssetRoot + "/Materiaux");
        EnsureFolder(AssetRoot + "/Maillages");
        ImportTextures(export);
        var materials = new Dictionary<string, Material>();
        var meshes = new Dictionary<string, (Mesh mesh, Material[] materials)>();
        var collisionMeshes = new Dictionary<string, Mesh>();
        var needsDoubleSided = new HashSet<string>();
        foreach (var o in export.objects)
            if (o.collision == 2) needsDoubleSided.Add(o.mesh);
        var shader = Shader.Find("Desillusion/Vallee Prehistorique");
        if (shader == null) throw new InvalidOperationException("Shader de la vallée introuvable.");
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var record in export.materials)
                materials.Add(record.id, ImportMaterial(record, shader));
            foreach (var record in export.meshes)
            {
                var mesh = ReadMesh(record);
                var assigned = Array.ConvertAll(record.materials, name => materials[name]);
                if (needsDoubleSided.Contains(record.id))
                    collisionMeshes[record.id] = DoubleSided(mesh, record.id);
                meshes.Add(record.id, (PersistMesh(mesh, record.id), assigned));
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }

        var root = new GameObject(ImportedName);
        try
        {
            var groups = new Dictionary<string, Transform>();
            foreach (var entry in export.objects)
            {
                if (!groups.TryGetValue(entry.group, out var group))
                {
                    group = new GameObject(entry.group).transform;
                    group.SetParent(root.transform, false);
                    groups.Add(entry.group, group);
                }
                var item = new GameObject(entry.name);
                item.transform.SetParent(group, false);
                item.transform.localPosition = Vec(entry.position);
                item.transform.localRotation = new Quaternion(entry.rotation[0], entry.rotation[1], entry.rotation[2], entry.rotation[3]);
                item.transform.localScale = Vec(entry.scale);
                var asset = meshes[entry.mesh];
                item.AddComponent<MeshFilter>().sharedMesh = asset.mesh;
                var renderer = item.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = asset.materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                if (entry.collision == 1 || entry.collision == 2)
                {
                    var collider = item.AddComponent<MeshCollider>();
                    collider.sharedMesh = entry.collision == 2 ? collisionMeshes[entry.mesh] : asset.mesh;
                }
                else if (entry.collision == 3)
                {
                    var collider = item.AddComponent<CapsuleCollider>();
                    var meshBounds = asset.mesh.bounds;
                    collider.center = new Vector3(0f, meshBounds.min.y + meshBounds.size.y * .26f, 0f);
                    collider.height = Mathf.Max(.65f, meshBounds.size.y * .52f);
                    collider.radius = Mathf.Clamp(meshBounds.size.y * .022f, .13f, .42f);
                }
            }

            root.transform.SetPositionAndRotation(new Vector3(0f, 0f, -17.5f), Quaternion.identity);
            root.transform.localScale = Vector3.one * .48f;
            root.AddComponent<PrehistoireValleyGameplay>();
            if (PrefabUtility.SaveAsPrefabAsset(root, MapPrefab) == null)
                throw new IOException("Impossible de créer le prefab de la vallée.");
            Debug.Log($"[VALLÉE] Import : {export.objects.Length} objets, {meshes.Count} maillages, {materials.Count} matériaux.");
        }
        finally { Object.DestroyImmediate(root); }
    }

    static void ImportTextures(Export export)
    {
        var names = new HashSet<string>();
        foreach (var s in export.materials)
        {
            names.Add(s.texture);
            names.Add(s.rock);
            names.Add(s.trail);
        }
        var imported = new List<string>();
        foreach (var name in names)
        {
            if (string.IsNullOrEmpty(name)) continue;
            var target = AssetRoot + "/Textures/" + name;
            File.Copy(Path.Combine(ExportPath, "textures", name), target, true);
            imported.Add(target);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (var path in imported)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
            if (importer.maxTextureSize == 1024 && importer.isReadable == false && importer.mipmapEnabled) continue;
            importer.maxTextureSize = 1024;
            importer.isReadable = false;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }
    }

    static Material ImportMaterial(Surface description, Shader shader)
    {
        var path = AssetRoot + "/Materiaux/" + description.id + ".mat";
        var value = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (value == null)
        {
            value = new Material(shader);
            value.name = description.name;
            AssetDatabase.CreateAsset(value, path);
        }
        value.shader = shader;
        value.enableInstancing = true;
        value.SetColor("_BaseColor", new Color(description.color[0], description.color[1], description.color[2], description.color[3]));
        value.SetFloat("_Mode", description.mode);
        value.SetFloat("_Cutoff", description.alphaCutoff);
        value.SetFloat("_Wind", description.wind);
        BindTexture(value, "_BaseMap", description.texture);
        BindTexture(value, "_RockMap", description.rock);
        BindTexture(value, "_TrailMap", description.trail);
        EditorUtility.SetDirty(value);
        return value;
    }

    static void BindTexture(Material material, string slot, string name)
    {
        material.SetTexture(slot, string.IsNullOrEmpty(name) ? null :
            AssetDatabase.LoadAssetAtPath<Texture2D>(AssetRoot + "/Textures/" + name));
    }

    static Mesh ReadMesh(Geometry geometry)
    {
        using var buffer = File.OpenRead(Path.Combine(ExportPath, "meshes", geometry.id + ".bin"));
        using var reader = new BinaryReader(buffer);
        int count = reader.ReadInt32();
        int subMeshes = reader.ReadInt32();
        if (count != geometry.vertexCount || count <= 0 || count > 10000000 || subMeshes != geometry.materials.Length)
            throw new InvalidDataException("Géométrie invalide : " + geometry.id);
        var vertices = new Vector3[count];
        var normals = new Vector3[count];
        var uv = new Vector2[count];
        var colors = new Color[count];
        for (int i = 0; i < count; i++)
        {
            vertices[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            colors[i] = new Color(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        }
        var mesh = new Mesh { name = geometry.id, indexFormat = count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uv;
        mesh.colors = colors;
        mesh.subMeshCount = subMeshes;
        for (int j = 0; j < subMeshes; ++j)
        {
            int length = reader.ReadInt32();
            if (length <= 0 || length % 3 != 0 || length > (buffer.Length - buffer.Position) / sizeof(int))
                throw new InvalidDataException("Indices invalides : " + geometry.id);
            var triangles = new int[length];
            for (int i = 0; i < length; ++i) triangles[i] = reader.ReadInt32();
            mesh.SetTriangles(triangles, j, false);
        }
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh PersistMesh(Mesh mesh, string id)
    {
        var path = AssetRoot + "/Maillages/" + id + ".asset";
        var stored = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (stored == null)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, stored);
        EditorUtility.SetDirty(stored);
        Object.DestroyImmediate(mesh);
        return stored;
    }

    static Mesh DoubleSided(Mesh visual, string id)
    {
        var source = visual.triangles;
        var indices = new int[source.Length * 2];
        Array.Copy(source, indices, source.Length);
        for (int i = 0; i < source.Length; i += 3)
        {
            indices[source.Length + i] = source[i];
            indices[source.Length + i + 1] = source[i + 2];
            indices[source.Length + i + 2] = source[i + 1];
        }
        var mesh = new Mesh { name = id + "_collision", indexFormat = visual.indexFormat, vertices = visual.vertices };
        mesh.triangles = indices;
        return PersistMesh(mesh, id + "_collision");
    }

    public static void MergeScene(Scene scene)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapPrefab);
        if (prefab == null) throw new InvalidOperationException("Prefab de la vallée absent.");
        GameObject imported = Root(scene, ImportedName);
        if (imported == null) imported = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        var config = imported.GetComponent<PrehistoireValleyGameplay>();
        config.spawn = Ground(imported.transform, new Vector3(.35f, 0, -49.5f)) + Vector3.up * .065f;
        config.caveThreshold = -16.9f;
        EditorUtility.SetDirty(config);
        PrefabUtility.RecordPrefabInstancePropertyModifications(config);

        var art = Root(scene, LegacyName);
        if (art != null)
        {
            SuppressLegacy(art.transform);
            var opening = art.GetComponent<PrehistoireOpeningSequence>();
            if (opening != null) { opening.duration = 9f; EditorUtility.SetDirty(opening); }
        }
        foreach (var rig in scene.GetRootGameObjects())
            if (rig.GetComponent<PrehistoireVRModeSelector>() != null)
            {
                rig.transform.position = config.spawn;
                PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
            }

        AttachPickup(scene, "Pyrite", "pyrite");
        AttachPickup(scene, "Pointe de silex", "silex");
        AttachPickup(scene, "Fagot sec", "fagot");
        var pickups = new Dictionary<string, ScenarioPickup>(StringComparer.Ordinal);
        foreach (var root in scene.GetRootGameObjects())
            foreach (var pickup in root.GetComponentsInChildren<ScenarioPickup>(true))
                if (!string.IsNullOrEmpty(pickup.itemId)) pickups[pickup.itemId] = pickup;
        var pyrite = Ground(imported.transform, new Vector3(-1.28f, 0f, -38.95f));
        var fagot = Ground(imported.transform, new Vector3(1.43f, 0f, -21.8f));
        if (pickups.TryGetValue("pyrite", out var ore)) MovePickup(ore, pyrite + Vector3.up * .21f);
        if (pickups.TryGetValue("fagot", out var wood)) MovePickup(wood, fagot + Vector3.up * .24f);

        var native = Root(scene, "Vallée des Arches - assets Unity");
        if (native == null)
        {
            native = new GameObject("Vallée des Arches - assets Unity");
            SceneManager.MoveGameObjectToScene(native, scene);
            PlaceNative(FreeRocks + "rock2.prefab", "Dalle de pyrite", native.transform, pyrite - Vector3.up * .04f, .63f, 24);
            PlaceNative(FreeRocks + "rock3.prefab", "Support du bois sec", native.transform, fagot - Vector3.up * .04f, .69f, 108);
            PlaceNative(TreeLog, "Tronc tombé près du ruisseau", native.transform,
                Ground(imported.transform, new Vector3(-2.62f, 0, -45.6f)), .9f, 27);
            for (int i = 0; i < 12; ++i)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                var point = Ground(imported.transform, new Vector3(side * (2.05f + .26f * (i % 3)), 0f, -46f + i * 2.26f));
                PlaceNative(Skog + (i % 3 == 0 ? "Rocks/Rock_02.prefab" : "Fern/Fern.prefab"),
                    i % 3 == 0 ? "Bloc de lisière Skog" : "Fougère Skog", native.transform, point, .46f + i % 4 * .11f, i * 83);
            }
            PlaceNative(Skog + "Mushrooms/Mushroom_01.prefab", "Champignons du bois humide", native.transform,
                Ground(imported.transform, new Vector3(-2.43f, 0, -32.6f)), .51f, 49);
            PlaceGlow(native.transform, "Reflet de la pyrite", pyrite + Vector3.up * .42f, new Color(.89f,.68f,.32f));
            PlaceGlow(native.transform, "Repère du bois sec", fagot + Vector3.up * .43f, new Color(.95f,.71f,.49f));
        }

        if (art != null)
        {
            var nightmare = art.transform.Find("17 - Apparitions du cauchemar");
            PlacePredator(nightmare, "Trex_25_66", "T. rex de la vallee", native.transform,
                Ground(imported.transform, new Vector3(5.83f, 0f, -89.85f)), 2.35f, 55f);
            PlacePredator(nightmare, "Raptor_-24_44", "Velociraptor du sous-bois", native.transform,
                Ground(imported.transform, new Vector3(-5.3f, 0f, -52.8f)), 1.05f, 116f);
            var valley = art.transform.Find("16 - Faune vivante de la vallée");
            if (valley != null)
            {
                foreach (Transform animal in valley)
                {
                    var p = animal.position;
                    if (animal.name.StartsWith("Bird_", StringComparison.Ordinal)) continue;
                    if (Mathf.Abs(p.x) < 3f) p.x += 3.2f;
                    var ground = Ground(imported.transform, p);
                    var render = animal.GetComponentInChildren<Renderer>(true);
                    if (render != null) animal.position += ground - new Vector3(p.x, render.bounds.min.y, p.z);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(animal);
                }
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[VALLÉE] Carte rattachée à Salle1_Prehistoire. Départ : " + config.spawn);
    }

    public static void PreserveIntegration(Scene scene)
    {
        var imported = Root(scene, ImportedName);
        if (imported == null) return;
        var valley = imported.GetComponent<PrehistoireValleyGameplay>();
        if (valley != null)
            foreach (var rig in scene.GetRootGameObjects())
                if (rig.GetComponent<PrehistoireVRModeSelector>() != null)
                {
                    rig.transform.position = valley.spawn;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(rig.transform);
                }
        var legacy = Root(scene, LegacyName);
        if (legacy == null) return;
        SuppressLegacy(legacy.transform);
        var intro = legacy.GetComponent<PrehistoireOpeningSequence>();
        if (intro != null) intro.duration = 9f;
    }

    static void SuppressLegacy(Transform art)
    {
        foreach (Transform group in art)
        {
            if (group.name.StartsWith("08 ") || group.name.StartsWith("10 ") ||
                group.name.StartsWith("16 ") || group.name.StartsWith("17 ")) continue;
            foreach (var renderer in group.GetComponentsInChildren<Renderer>(true))
                if (renderer.GetComponentInParent<ScenarioPickup>() == null &&
                    renderer.GetComponentInParent<ScenarioHearth>() == null)
                    renderer.enabled = false;
            foreach (var collider in group.GetComponentsInChildren<Collider>(true))
                if (collider.GetComponentInParent<ScenarioPickup>() == null &&
                    collider.GetComponentInParent<ScenarioHearth>() == null)
                    collider.enabled = false;
        }
        var sun = art.GetComponentInChildren<Light>(true);
        foreach (var light in art.GetComponentsInChildren<Light>(true))
        {
            if (light.type != LightType.Directional) continue;
            sun = light;
            break;
        }
        if (sun != null && sun.type == LightType.Directional)
        {
            sun.transform.rotation = Quaternion.Euler(38f, -51f, 0f);
            sun.color = new Color(.56f, .69f, 1f);
            sun.intensity = .54f;
        }
    }

    static void AttachPickup(Scene scene, string name, string item)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var target in root.GetComponentsInChildren<Transform>(true))
            {
                if (target.name != name) continue;
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(target.gameObject);
                var pickup = target.GetComponent<ScenarioPickup>();
                if (pickup == null) pickup = target.gameObject.AddComponent<ScenarioPickup>();
                pickup.itemId = item;
                var trigger = target.GetComponent<SphereCollider>();
                if (trigger == null) trigger = target.gameObject.AddComponent<SphereCollider>();
                trigger.isTrigger = true;
                var bounds = WorldBounds(target.gameObject);
                trigger.center = target.InverseTransformPoint(bounds.center);
                trigger.radius = .31f / Mathf.Max(.001f, target.lossyScale.x);
                trigger.enabled = true;
                EditorUtility.SetDirty(pickup);
                PrefabUtility.RecordPrefabInstancePropertyModifications(pickup);
                return;
            }
        Debug.LogError("[VALLÉE] Ressource manquante : " + name);
    }

    static void MovePickup(ScenarioPickup pickup, Vector3 bottom)
    {
        var bounds = WorldBounds(pickup.gameObject);
        pickup.transform.position += bottom - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        PrefabUtility.RecordPrefabInstancePropertyModifications(pickup.transform);
    }

    static void PlaceNative(string path, string name, Transform parent, Vector3 position, float width, float yaw)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = name;
        instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, yaw, 0));
        var bounds = WorldBounds(instance);
        float span = Mathf.Max(bounds.size.x, bounds.size.z);
        if (span > .001f) instance.transform.localScale *= width / span;
        bounds = WorldBounds(instance);
        instance.transform.position += position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            var mats = renderer.sharedMaterials;
            for (var j = 0; j < mats.Length; ++j)
            {
                var material = mats[j];
                if (material == null || material.shader.name.Contains("Universal Render Pipeline")) continue;
                var id = "Native_" + AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(material));
                var target = AssetRoot + "/Materiaux/" + id + ".mat";
                var replacement = AssetDatabase.LoadAssetAtPath<Material>(target);
                if (replacement == null)
                {
                    var shader = Shader.Find("Desillusion/Vallee Prehistorique");
                    replacement = new Material(shader) { name = material.name };
                    replacement.SetColor("_BaseColor", material.HasProperty("_Color") ? material.color : Color.white);
                    if (material.HasProperty("_MainTex")) replacement.SetTexture("_BaseMap", material.GetTexture("_MainTex"));
                    if (path.Contains("/Fern/")) replacement.SetFloat("_Cutoff", .4f);
                    AssetDatabase.CreateAsset(replacement, target);
                }
                mats[j] = replacement;
            }
            renderer.sharedMaterials = mats;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
    }

    static void PlacePredator(Transform sources, string sourceName, string name, Transform parent,
        Vector3 position, float height, float yaw)
    {
        if (sources == null) return;
        var source = sources.Find(sourceName);
        if (source == null) return;
        var existing = parent.Find(name);
        if (existing != null)
        {
            var animator = existing.GetComponentInChildren<Animator>(true);
            if (animator != null && animator.runtimeAnimatorController != null) return;
            Object.DestroyImmediate(existing.gameObject);
        }
        var actor = Object.Instantiate(source.gameObject, parent);
        actor.name = name;
        actor.SetActive(true);
        actor.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, yaw, 0f));
        var bounds = WorldBounds(actor);
        if (bounds.size.y > .001f) actor.transform.localScale *= height / bounds.size.y;
        bounds = WorldBounds(actor);
        actor.transform.position += position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        var motion = actor.GetComponent<PrehistoireWildlifeMotion>();
        if (motion != null)
        {
            motion.nightmare = false;
            motion.radius = .72f;
            motion.speed = .29f;
        }
    }

    static void PlaceGlow(Transform parent, string name, Vector3 position, Color color)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(parent);
        light.transform.position = position;
        light.type = LightType.Point;
        light.color = color;
        light.intensity = 1.15f;
        light.range = 2.35f;
    }

    static Vector3 Ground(Transform terrain, Vector3 position)
    {
        Physics.SyncTransforms();
        var ray = new Ray(new Vector3(position.x, 70f, position.z), Vector3.down);
        var ground = terrain.Find("Relief");
        float nearest = float.PositiveInfinity;
        float elevation = position.y;
        foreach (var collider in ground.GetComponentsInChildren<MeshCollider>())
            if (collider.Raycast(ray, out var hit, 140f) && hit.distance < nearest)
            {
                nearest = hit.distance;
                elevation = hit.point.y;
            }
        return new Vector3(position.x, elevation, position.z);
    }

    static Bounds WorldBounds(GameObject item)
    {
        var bounds = new Bounds(item.transform.position, Vector3.zero);
        var renderers = item.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return bounds;
        bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    static GameObject Root(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == name) return root;
        return null;
    }

    static Vector3 Vec(float[] vector) => new Vector3(vector[0], vector[1], vector[2]);

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
