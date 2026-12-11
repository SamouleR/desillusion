using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Places the user's optimized scans and wires their original textures into URP.</summary>
public static class PrehistoireScanInstaller
{
    const string Models = "Assets/Salle1_Prehistoire/Modeles/NouveauxScans/";
    const string Textures = Models + "Textures/";
    const string Materials = "Assets/Salle1_Prehistoire/Materiaux/Scans_Realistes/";
    const string RootName = "Décor 3D - falaise, entrée et grotte";

    [MenuItem("Désillusion/Salle 1/Placer les nouveaux scans réalistes")]
    public static void BuildFromMenu()
    {
        var root = GameObject.Find(RootName);
        if (root == null) { Debug.LogWarning("Ouvrez d'abord la scène Salle1_Prehistoire."); return; }
        Build(root.transform);
        EditorSceneManager.SaveOpenScenes();
    }

    public static void Build(Transform level)
    {
        if (level == null) return;
        UpgradeTerrain(level);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Arbres/Pine.fbx") == null) return;
        var terrain = level.GetComponentInChildren<Terrain>(true);
        var forest = Group(level, "12 - Arbres et végétation scannés");
        if (forest.childCount == 0)
        {
            var random = new System.Random(33217);
            string[] trees = { "Pine_Tall", "Pine", "Black_Pine", "Birch_Autumn", "Birch_Summer", "Oak_Autumn", "Dead_Pine" };
            int placedTrees = 0;
            for (int i = 0; i < 38; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (3.9f + (float)random.NextDouble() * 10.1f);
                float z = -40f + (float)random.NextDouble() * 25f;
                float width = 3.2f + (float)random.NextDouble() * 2.4f;
                string species = trees[(i * 13 + i / 5) % trees.Length];
                if (Place(Models + "Arbres/" + species + ".fbx", forest,
                    new Vector3(x, Ground(terrain, x, z) - .08f, z), width, random.Next(360), "tree") != null)
                    placedTrees++;
            }
            // Replace stylized foreground trees only after realistic trees were placed.
            if (placedTrees > 0) DeactivateOldTrees(level);
            for (int i = 0; i < 52; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (2.15f + (float)random.NextDouble() * 10f);
                float z = -39.5f + (float)random.NextDouble() * 24f;
                var name = i % 3 == 0 ? "Grass_Small" : "Grass_Clump";
                Place(Models + "Herbes/" + name + ".fbx", forest,
                    new Vector3(x, Ground(terrain, x, z) - .06f, z),
                    .35f + (float)random.NextDouble() * .45f, random.Next(360), "grass");
            }
            for (int i = 0; i < 13; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (4.6f + (float)random.NextDouble() * 7f);
                float z = -38f + (float)random.NextDouble() * 22f;
                Place(Models + "Arbres/Bramble.fbx", forest,
                    new Vector3(x, Ground(terrain, x, z) - .08f, z), 1.1f, random.Next(360), "tree");
            }
        }
        // The small low-poly trees only fill the far skyline, never the main path.
        for (int i = 0; i < 10; i++)
        {
            float x = (i % 2 == 0 ? -1f : 1f) * (15f + (i % 5) * 1.4f);
            float z = -46f + i * 2.7f;
            PlaceOnce(Models + "Arbres/" + (i % 2 == 0 ? "Distant_Tree" : "Distant_Tree_B") + ".fbx", forest,
                new Vector3(x, Ground(terrain, x, z) - .07f, z), 2.8f, i * 73f,
                "distantTree", "Distant_Tree_" + i);
        }
        PlaceOnce(Models + "Arbres/Juniper.fbx", forest,
            new Vector3(-8.5f, Ground(terrain, -8.5f, -19f) - .08f, -19f),
            2.3f, 35f, "tree", "Juniper_Cliff");

        var rocks = Group(level, "13 - Roches et blocs moussus scannés");
        if (rocks.childCount == 0)
        {
            var random = new System.Random(22071);
            string[] names = { "Moss_Rock", "Moss_Pebble", "Moss_Wall" };
            for (int i = 0; i < 25; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float x = side * (2.7f + (float)random.NextDouble() * 10f);
                float z = -40f + (float)random.NextDouble() * 27f;
                string name = names[i % names.Length];
                float width = name == "Moss_Wall" ? 2f : .45f + (float)random.NextDouble() * 1.1f;
                Place(Models + "Roches/" + name + ".fbx", rocks,
                    new Vector3(x, Ground(terrain, x, z) - .1f, z), width, random.Next(360), name);
            }
        }

        var cliffs = Group(level, "14 - Falaises et cavités photographiées");
        // Each scan is a background landform. Keep the 3 m centre corridor unobstructed.
            PlaceOnce(Models + "Falaise/Mountain_Cliff.fbx", cliffs,
                new Vector3(12.5f, -.3f, -20f), 12f, 35, "Mountain_Cliff");
            PlaceOnce(Models + "Sentier/Mountain_Trail.fbx", cliffs,
                new Vector3(-12f, -.28f, -29f), 9f, -42, "Mountain_Trail");
            PlaceOnce(Models + "Grottes/Lancieux_Cave.fbx", cliffs,
                new Vector3(-11.5f, -.35f, -14f), 9f, 15, "Lancieux_Cave");
            PlaceOnce(Models + "Grottes/Pedra_Cave.fbx", cliffs,
                new Vector3(11.5f, -.35f, -13.6f), 9f, -18, "Pedra_Cave");
            PlaceOnce(Models + "Grottes/Kalamos_Cave.fbx", cliffs,
                new Vector3(-13.5f, -.4f, -22f), 8f, 40, "Kalamos_Cave");
            PlaceOnce(Models + "Grottes/Chartist_Cave.fbx", cliffs,
                new Vector3(14f, -.4f, -30f), 9f, -35, "Chartist_Cave");
            PlaceOnce(Models + "Grottes/Hilbre_Cave.fbx", cliffs,
                new Vector3(-14f, -.4f, -36f), 8f, 25, "Hilbre_Cave");
            PlaceOnce(Models + "Grottes/Treak_Cavern.fbx", cliffs,
                new Vector3(-9.3f, -.3f, 3.8f), 8f, 120f, "Treak_Cavern");
        var organic = Group(level, "18 - Racines et outils de pierre");
        PlaceOnce(Models + "Racines/Roots.fbx", organic,
            new Vector3(-4.7f, -.05f, -18.3f), 3.2f, 18f, "roots", "Roots_Left");
        PlaceOnce(Models + "Racines/Roots.fbx", organic,
            new Vector3(5.2f, -.05f, -12.4f), 2.5f, 145f, "roots", "Roots_Right");
        PlaceOnce(Models + "Accessoires/Spear.fbx", organic,
            new Vector3(2.4f, .12f, 5.2f), .22f, 25f, "spear");
        PlaceOnce(Models + "Accessoires/Aurochs_Skull.fbx", organic,
            new Vector3(-3.4f, .8f, 5.8f), .75f, -32f, "aurochs");
        var caveDetails = Group(level, "20 - Scans textures de la grotte");
        for (int i = 0; i < 7; i++)
        {
            float z = -16.9f + i * 3.35f;
            float side = i % 2 == 0 ? -1f : 1f;
            PlaceOnce(Models + "Roches/Moss_Wall.fbx", caveDetails,
                new Vector3(side * (4.65f + i % 3 * .32f), -.13f, z),
                2.45f + i % 3 * .3f, side < 0 ? 85f : -88f,
                "Moss_Wall", "Paroi_moussue_" + i);
            PlaceOnce(Models + "Roches/Moss_Rock.fbx", caveDetails,
                new Vector3(side * (3.15f + i % 2 * .7f), -.12f, z + 1.12f),
                .75f + i % 3 * .24f, i * 61f,
                "Moss_Rock", "Bloc_moussu_" + i);
        }
        PlaceOnce(Models + "Grottes/Treak_Cavern.fbx", caveDetails,
            new Vector3(-8.5f, -.3f, -9.1f), 5.5f, 132f,
            "Treak_Cavern", "Alcove_Treak_ouest");
        PlaceOnce(Models + "Racines/Roots.fbx", caveDetails,
            new Vector3(-4.3f, -.1f, -15.1f), 2.35f, 38f,
            "roots", "Racines_entree");
        PlaceOnce(Models + "Racines/Roots.fbx", caveDetails,
            new Vector3(4.85f, -.1f, 3.15f), 2.6f, 158f,
            "roots", "Racines_chambre");
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static Transform Group(Transform parent, string name)
    {
        var child = parent.Find(name);
        if (child != null) return child;
        child = new GameObject(name).transform;
        child.SetParent(parent);
        return child;
    }

    static void DeactivateOldTrees(Transform level)
    {
        foreach (var groupName in new[] { "01 - Vallée préhistorique", "11 - Sol de forêt et sous-bois" })
        {
            var group = level.Find(groupName);
            if (group == null) continue;
            foreach (Transform child in group)
                if (child.name.StartsWith("Conifer_") || child.name == "Birch" ||
                    child.name == "Juniper" || child.name == "Maple") child.gameObject.SetActive(false);
        }
    }

    static void UpgradeTerrain(Transform level)
    {
        var terrain = level.GetComponentInChildren<Terrain>(true);
        if (terrain == null || terrain.terrainData == null) return;
        var layers = terrain.terrainData.terrainLayers;
        if (layers == null || layers.Length < 2) return;
        var scanned = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "Herbes/simple-grass-chunks_ground_close_04_basecolor.jpg");
        if (scanned == null) return;
        layers[0].diffuseTexture = scanned;
        layers[0].normalMapTexture = Normal(Textures + "Herbes/simple-grass-chunks_ground_close_04_normal.jpg");
        layers[0].tileSize = new Vector2(3.1f, 3.1f);
        EditorUtility.SetDirty(layers[0]);
    }

    static float Ground(Terrain terrain, float x, float z)
    {
        return terrain == null ? 0f : terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y;
    }

    static void PlaceOnce(string path, Transform parent, Vector3 position, float width, float angle,
        string family, string objectName = null)
    {
        string name = objectName ?? Path.GetFileNameWithoutExtension(path);
        var existing = parent.Find(name);
        if (existing != null)
        {
            ApplyScanMaterials(existing.gameObject, family);
            return;
        }
        var instance = Place(path, parent, position, width, angle, family);
        if (instance != null) instance.name = name;
    }

    static GameObject Place(string path, Transform parent, Vector3 position, float width, float angle, string family)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return null;
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (instance == null) return null;
        instance.transform.SetParent(parent);
        instance.name = Path.GetFileNameWithoutExtension(path);
        instance.transform.position = Vector3.zero;
        instance.transform.rotation = Quaternion.Euler(0, angle, 0);
        var bounds = BoundsOf(instance);
        if (bounds.size.x > .0001f) instance.transform.localScale *= width / bounds.size.x;
        bounds = BoundsOf(instance);
        instance.transform.position += new Vector3(position.x - bounds.center.x,
            position.y - bounds.min.y, position.z - bounds.center.z);
        ApplyScanMaterials(instance, family);
        return instance;
    }

    // Shared with the interior builder so the same scanned texture mapping is used
    // for every additional rock, root and photogrammetry cave piece.
    public static GameObject PlaceInteriorDetail(string path, Transform parent, Vector3 position,
        float width, float angle, string family, string name)
    {
        var instance = Place(path, parent, position, width, angle, family);
        if (instance != null) instance.name = name;
        return instance;
    }

    static void ApplyScanMaterials(GameObject instance, string family)
    {
        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
        {
            var original = renderer.sharedMaterials;
            var assigned = new Material[original.Length];
            for (int i = 0; i < original.Length; i++)
            {
                var existing = original[i];
                // This installer runs again whenever Unity reloads the scene. A material
                // created by a previous pass must never become part of its own file name.
                var assetPath = existing == null ? "" : AssetDatabase.GetAssetPath(existing);
                assigned[i] = assetPath.StartsWith(Materials, StringComparison.OrdinalIgnoreCase)
                    ? existing
                    : ScanMaterial(family, instance.name, existing != null ? existing.name : "", i) ?? existing;
            }
            renderer.sharedMaterials = assigned;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        foreach (var collider in instance.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
    }

    static Bounds BoundsOf(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static Material ScanMaterial(string family, string model, string sourceName, int slot)
    {
        string color = null, normal = null;
        bool alpha = false;
        if (family == "tree")
        {
            string name = sourceName.ToLowerInvariant();
            string map;
            string bump = null;
            if (name.Contains("bark birch")) { map = "birch bark_12"; bump = "birch bark normal_13"; }
            else if (name.Contains("bark beech")) { map = "beech bark_9"; bump = "beech bark normal_10"; }
            else if (name.Contains("bark cedar")) { map = "cedar bark_16"; bump = "cedar bark normal_17"; }
            else if (name.Contains("bark smooth")) { map = "smooth bark_22"; bump = "smooth bark normal_23"; }
            else if (name.Contains("bark furrowed")) { map = "furrowed bark_3"; bump = "furrowed bark normal_4"; }
            else if (name.Contains("bark pine") || (slot == 0 && name.StartsWith("material")))
            { map = "pine bark_0"; bump = "pine bark normal_1"; }
            else if (name.Contains("needles short")) { map = "needles_24"; alpha = true; }
            else if (name.Contains("needles")) { map = "needles_2"; alpha = true; }
            else if (name.Contains("leaves lobed")) { map = "lobed leaves_15"; alpha = true; }
            else if (name.Contains("leaves small")) { map = "small leaves_14"; alpha = true; }
            else if (name.Contains("leaves ovate")) { map = "ovate leaves_11"; alpha = true; }
            else if (name.Contains("leaves juniper")) { map = "juniper leaves_18"; alpha = true; }
            else if (slot > 0)
            {
                map = model.StartsWith("Birch") ? "small leaves_14" : model == "Oak_Autumn" ?
                    "lobed leaves_15" : model == "Bramble" ? "ovate leaves_11" : "needles_2";
                alpha = true;
            }
            else map = "pine bark_0";
            color = Textures + "Arbres/gravel-rally-tree-pack-27-trees-3-seasons_" + map + ".png";
            if (alpha)
            {
                string foliage = model == "Birch_Autumn" ? "Leaves_Autumn" :
                    model == "Birch_Summer" ? "Leaves_Summer" :
                    model == "Oak_Autumn" ? "Leaves_Oak" :
                    model == "Bramble" ? "Leaves_Bramble" :
                    model.StartsWith("Juniper") ? "Leaves_Juniper" : "Needles_Forest";
                color = Textures + "Arbres/" + foliage + ".png";
            }
            if (bump != null) normal = Textures + "Arbres/gravel-rally-tree-pack-27-trees-3-seasons_" + bump + ".png";
        }
        else if (family == "grass")
        {
            color = Textures + "Herbes/" + (model == "Grass_Small" ? "Grass_Small_Color.png" : "Grass_Clump_Color.png");
            alpha = true;
        }
        else if (model == "Moss_Rock" || family == "Moss_Rock") color = Textures + "Roches/mossy-rocks-13-3d-model-free_a3755175-ee0d-4dc0-9356-06589ad54524.glb_basecolor.jpg_0.jpg";
        else if (model == "Moss_Pebble") color = Textures + "Roches/pabble-with-mossy-texture-3d-model-free_6f7d67b2-811e-4d80-9449-d6f0239ae0e2.glb_basecolor.jpg_0.jpg";
        else if (model == "Moss_Wall" || family == "Moss_Wall") color = Textures + "Roches/pabble-with-mossy-wall-3d-model-free_5ffcd731-09b8-4d78-a85c-b9d5c813459b.glb_basecolor.jpg_0.jpg";
        else if (model == "Mountain_Cliff") color = Textures + "Falaise/peak-cliff-mountain-rock_20260124_006_RC_LOD0_u0_v0_diffuse.png";
        else if (model == "Mountain_Trail") color = Textures + "Sentier/peak-mountain-hiking-trail_20260124_007_RC_LOD0_u0_v0_diffuse.png";
        else if (model == "Lancieux_Cave")
        {
            color = Textures + "Grottes/cave-in-lancieux_tex_u1_v1_diffuse.jpg";
            normal = Textures + "Grottes/cave-in-lancieux_tex_u1_v1_normal.jpg";
        }
        else if (model == "Pedra_Cave")
        {
            string suffix = sourceName.Contains("u2_v2") ? "u2_v2" : sourceName.Contains("u2_v1") ? "u2_v1" :
                sourceName.Contains("u1_v2") ? "u1_v2" : "u1_v1";
            color = Textures + "Grottes/pedra-tosca-cave_Cave_" + suffix + ".jpg";
        }
        else if (model == "Kalamos_Cave") color = Textures + "Grottes/kalamos-cave_Cave_diffuse.jpg";
        else if (model == "Chartist_Cave") color = Textures + "Grottes/chartist-cave_model.jpg";
        else if (model == "Hilbre_Cave") color = Textures + "Grottes/hilbre-cave_color.jpg";
        else if (model == "Treak_Cavern" || family == "Treak_Cavern")
        {
            var tile = System.Text.RegularExpressions.Regex.Match(sourceName, @"Treak4_u\d_v\d");
            if (tile.Success)
                color = Textures + "Grottes/treak-cliff-cavern-stalactites_" + tile.Value + ".jpg";
        }
        else if (family == "roots")
        {
            color = Textures + "Racines/tex_u1_v1_diffuse.jpg";
            normal = Textures + "Racines/tex_u1_v1_normal.jpg";
        }
        else if (family == "spear") color = Textures + "Animaux/Spear/Spear_0.png";
        else if (family == "aurochs") color = Textures + "Accessoires/Aurochs_Skull.png";
        else if (family == "distantTree")
        {
            color = Textures + "Arbres/Distant_Tree.png";
            alpha = true;
        }
        if (color == null) return null;
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(color);
        if (texture == null) return null;
        if (!AssetDatabase.IsValidFolder(Materials.TrimEnd('/')))
            AssetDatabase.CreateFolder("Assets/Salle1_Prehistoire/Materiaux", "Scans_Realistes");
        string identity = family + "|" + model + "|" + sourceName;
        string digest;
        using (var sha = System.Security.Cryptography.SHA256.Create())
            digest = BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(identity)))
                .Replace("-", "").Substring(0, 12).ToLowerInvariant();
        string shortFamily = family.Length > 20 ? family.Substring(0, 20) : family;
        string shortModel = model.Length > 24 ? model.Substring(0, 24) : model;
        string key = (shortFamily + "_" + shortModel + "_" + digest)
            .Replace(' ', '_').Replace('/', '_').Replace('\\', '_');
        var path = Materials + key + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            material = new Material(shader) { name = key };
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetTexture("_BaseMap", texture);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", .09f);
        var normalTexture = normal == null ? null : Normal(normal);
        if (normalTexture != null)
        {
            material.SetTexture("_BumpMap", normalTexture);
            material.EnableKeyword("_NORMALMAP");
        }
        if (alpha)
        {
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", .38f);
            material.SetFloat("_Cull", 0f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = 2450;
            var importer = AssetImporter.GetAtPath(color) as TextureImporter;
            if (importer != null && !importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    static Texture2D Normal(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
