using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Uses the user's own FBX wildlife, textures and imported animation clips.</summary>
public static class PrehistoireWildlifeInstaller
{
    const string Animals = "Assets/Salle1_Prehistoire/Modeles/NouveauxScans/Animaux/";
    const string Textures = "Assets/Salle1_Prehistoire/Modeles/NouveauxScans/Textures/Animaux/";
    const string Materials = "Assets/Salle1_Prehistoire/Materiaux/Scans_Realistes/";

    public static void Build(Transform level)
    {
        if (level == null || AssetDatabase.LoadAssetAtPath<GameObject>(Animals + "Mammoth.fbx") == null) return;
        var valley = Group(level, "16 - Faune vivante de la vallée");
        // Distinct habitats keep the opening readable. None block the 3 m path.
        PlaceOnce("Mammoth", valley, new Vector3(-12.4f, -.3f, -23.5f), 3.2f, 32, 2.4f);
        PlaceOnce("Mammoth", valley, new Vector3(-7.2f, -.25f, -18.5f), 3.1f, 140, 1.1f);
        PlaceOnce("Deer", valley, new Vector3(9.4f, 0f, -33.2f), 1.25f, -25, 1.2f);
        PlaceOnce("Deer", valley, new Vector3(12.4f, 0f, -29.3f), 1.05f, 68, 1f);
        PlaceOnce("Boar", valley, new Vector3(-6.3f, 0f, -37.5f), 1.15f, 45, 1.4f);
        PlaceOnce("Reindeer", valley, new Vector3(12.3f, 0f, -21.2f), 1.2f, -55, .4f);
        PlaceOnce("Bird", valley, new Vector3(-5.4f, 8.3f, -27f), 1.05f, 0, 4f, true);
        PlaceOnce("Bird", valley, new Vector3(8.7f, 7.5f, -22f), .85f, 90, 3f, true);

        var nightmare = Group(level, "17 - Apparitions du cauchemar");
        PlaceOnce("Raptor", nightmare, new Vector3(-2.4f, 0f, 4.4f), 1.3f, 145, .35f, false, true);
        PlaceOnce("Trex", nightmare, new Vector3(2.5f, 0f, 6.6f), 1.55f, -45, .35f, false, true);
        // The entire group is switched on only after the ritual fire is lit.
        nightmare.gameObject.SetActive(false);
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static Transform Group(Transform parent, string name)
    {
        var found = parent.Find(name);
        if (found != null) return found;
        var group = new GameObject(name).transform;
        group.SetParent(parent);
        return group;
    }

    static void PlaceOnce(string species, Transform parent, Vector3 position,
        float width, float yaw, float radius, bool bird = false, bool nightmare = false)
    {
        string name = species == "Trex"
            ? species + "_" + Mathf.RoundToInt(position.x * 10f) + "_" + Mathf.RoundToInt(position.z * 10f)
            : species + "_" + (int)(position.x * 10) + "_" + (int)(position.z * 10);
        var existing = parent.Find(name);
        if (species == "Trex")
        {
            var roundedDown = parent.Find("Trex_25_65");
            if (roundedDown != null && roundedDown != existing)
                UnityEngine.Object.DestroyImmediate(roundedDown.gameObject);
        }
        string path = Animals + species + ".fbx";
        if (species == "Trex" && AssetDatabase.LoadAssetAtPath<GameObject>(Animals + "Trex_Vallee.fbx") != null)
        {
            path = Animals + "Trex_Vallee.fbx";
            if (AssetImporter.GetAtPath(path) is ModelImporter importer &&
                (!importer.importAnimation || importer.animationType != ModelImporterAnimationType.Generic))
            {
                importer.importAnimation = true;
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.SaveAndReimport();
            }
            if (existing != null && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(existing.gameObject) != path)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
                existing = null;
            }
        }
        if (existing != null)
        {
            ConfigureAnimal(existing.gameObject, species, path, radius, bird, nightmare);
            return;
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        instance.name = name;
        instance.transform.SetParent(parent);
        instance.transform.position = Vector3.zero;
        instance.transform.rotation = Quaternion.Euler(0, yaw, 0);
        var bounds = GetBounds(instance);
        if (bounds.size.x > .00001f) instance.transform.localScale *= width / bounds.size.x;
        bounds = GetBounds(instance);
        instance.transform.position = new Vector3(position.x - bounds.center.x,
            position.y - bounds.min.y, position.z - bounds.center.z);
        ConfigureAnimal(instance, species, path, radius, bird, nightmare);
    }

    static void ConfigureAnimal(GameObject instance, string species, string path,
        float radius, bool bird, bool nightmare)
    {
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            var existing = renderer.sharedMaterials;
            for (int i = 0; i < existing.Length; i++)
                existing[i] = MaterialFor(species, existing[i] != null ? existing[i].name : "", i) ?? existing[i];
            renderer.sharedMaterials = existing;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        var controller = ControllerFor(species, path);
        if (controller != null)
        {
            // UnityEngine.Object can be a destroyed "fake null". C# ?? does not detect it.
            var animator = instance.GetComponent<Animator>();
            if (animator == null) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        }
        var motion = instance.GetComponent<PrehistoireWildlifeMotion>();
        if (motion == null) motion = instance.AddComponent<PrehistoireWildlifeMotion>();
        motion.radius = radius;
        motion.bird = bird;
        motion.nightmare = nightmare;
        motion.speed = bird ? .45f : nightmare ? .18f : .27f;
    }

    static Bounds GetBounds(GameObject go)
    {
        var all = go.GetComponentsInChildren<Renderer>(true);
        if (all.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var result = all[0].bounds;
        for (int i = 1; i < all.Length; i++) result.Encapsulate(all[i].bounds);
        return result;
    }

    static AnimatorController ControllerFor(string species, string fbx)
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(fbx);
        string modelName = System.IO.Path.GetFileNameWithoutExtension(fbx);
        string target = Materials + modelName + "_Animations.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(target);
        if (controller != null) return controller;
        AnimationClip first = null;
        foreach (var item in clips)
            if (item is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            { first = clip; break; }
        if (first == null) return null;
        EnsureMaterialFolder();
        controller = AnimatorController.CreateAnimatorControllerAtPath(target);
        foreach (var item in clips)
            if (item is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                controller.AddMotion(clip);
        return controller;
    }

    static Material MaterialFor(string species, string sourceName, int slot)
    {
        string source = sourceName.ToLowerInvariant();
        if ((species == "Raptor" || species == "Trex") && source.Contains("color_000"))
            return SolidMaterial(species, "Dark", new Color(.035f, .03f, .027f));
        if (species == "Trex" && source.Contains("color_cccccc"))
            return SolidMaterial(species, "Pale", new Color(.62f, .57f, .49f));
        int atlas = species == "Raptor" ? (source.Contains("eyes") ? 0 : source.Contains("raptorb") ? 3 : 2) :
            species == "Trex" ? (source.Contains("eyes") ? 4 : source.Contains("saurusc") ? 1 :
                source.Contains("saurusa") ? 2 : 0) : 0;
        string image = species switch
        {
            "Boar" => "Boar/wild_boar_male_common_1_diff.ddsc.DECA.REF.png",
            "Bird" => "Bird/gull.png",
            "Raptor" => "Raptor/Raptor_" + atlas + ".png",
            "Trex" => "Trex/Trex_" + atlas + ".png",
            _ => species + "/" + species + "_0.png"
        };
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + image);
        if (texture == null) return null;
        EnsureMaterialFolder();
        string path = Materials + species + "_Faune_" + atlas + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetTexture("_BaseMap", texture);
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", .15f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Material SolidMaterial(string species, string suffix, Color color)
    {
        EnsureMaterialFolder();
        string path = Materials + species + "_Faune_" + suffix + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", .09f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void EnsureMaterialFolder()
    {
        if (!AssetDatabase.IsValidFolder(Materials.TrimEnd('/')))
            AssetDatabase.CreateFolder("Assets/Salle1_Prehistoire/Materiaux", "Scans_Realistes");
    }
}
