using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>Assembles the imported, textured Asset Store modules into a walkable prehistoric level.</summary>
public static class PrehistoireArtDirectionInstaller
{
    const string Cave = "Assets/Salle1_Prehistoire/Assets_Tiers/Environnements/LoafbrrAssets/MInesAndCaveSet/prefabs/";
    const string Skog = "Assets/Salle1_Prehistoire/Assets_Tiers/Environnements/Skog/Prefabs/";
    const string ArtRoot = "Décor 3D - falaise, entrée et grotte";
    const string MaterialFolder = "Assets/Salle1_Prehistoire/Materiaux/AssetStore_URP";
    static readonly Dictionary<Material, Material> converted = new Dictionary<Material, Material>();
    static Transform root;

    [MenuItem("Désillusion/Reconstruire la carte préhistorique")]
    public static void RebuildFromMenu()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != "Assets/Salle1_Prehistoire/Scenes/Salle1_Prehistoire.unity")
        {
            Debug.LogWarning("Ouvrez d'abord Salle1_Prehistoire.unity.");
            return;
        }
        Build(true);
        PrehistoireValleyInstaller.PreserveIntegration(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
    }

    public static void Build() { Build(false); }

    static void Build(bool force)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Cave + "Ground/Ground_Cave_A.prefab") == null) return;
        GameObject old = null;
        foreach (var sceneRoot in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            if (sceneRoot.name == ArtRoot) { old = sceneRoot; break; }
        if (old != null && !force)
        {
            var existingIntro = old.GetComponent<PrehistoireOpeningSequence>();
            if (existingIntro == null) existingIntro = old.AddComponent<PrehistoireOpeningSequence>();
            existingIntro.duration = 15f;
            RepairExistingMaterials(old);
            AddMissingSetDressing(old.transform);
            AddCaveMouth(old.transform);
            AddChamberComposition(old.transform);
            AddCaveReconstruction(old.transform);
            AddRemainingDetail(old.transform);
            AddViewMarkers(old.transform);
            AddHorizon(old.transform);
            AddLevelStations(old.transform);
            AddForestFloor(old.transform);
            PrehistoireScanInstaller.Build(old.transform);
            AddRealisticInterior(old.transform);
            AddExteriorRecomposition(old.transform);
            AddFreeRocks(old.transform);
            PrehistoireWildlifeInstaller.Build(old.transform);
            return;
        }
        if (old != null) UnityEngine.Object.DestroyImmediate(old);
        root = new GameObject(ArtRoot).transform;
        converted.Clear();

        // The imported Sketchfab object was a huge isolated rock, not a navigable cavern.
        var badGrotto = GameObject.Find("Grotte Sketchfab (pixol3d)");
        if (badGrotto != null) badGrotto.SetActive(false);
        var oldFloor = GameObject.Find("Sol - zone de jeu 3 x 3 m");
        if (oldFloor != null) oldFloor.SetActive(false);

        var exterior = Group("01 - Vallée préhistorique");
        var threshold = Group("02 - Falaise et entrée");
        var chamber = Group("03 - Grotte du réveil et rituel");
        var details = Group("04 - Détails organiques");

        // A broad textured ground plane and a narrow path guide the fly-in toward the cave.
        for (int z = -32; z <= -8; z += 4)
            for (int x = -12; x <= 12; x += 4)
                Place(Cave + "Ground/Ground_Cave_" + ((x + z + 100) % 3 == 0 ? "B" : "A") + ".prefab",
                    exterior, new Vector3(x, 0, z), 4.12f, (x * 19 + z * 7) % 4 * 90f, true);

        // The cavern has a continuous floor, side walls, a roof and a rear wall.
        for (int z = -4; z <= 8; z += 3)
        {
            for (int x = -3; x <= 3; x += 3)
                Place(Cave + "Ground/Ground_Cave_" + ((z + 4) % 2 == 0 ? "C" : "A") + ".prefab",
                    chamber, new Vector3(x, 0, z), 3.12f, 0, true);
            Place(Cave + "Wall/Wall_Caves_A.prefab", chamber, new Vector3(-4.4f, 0, z), 3.1f, 90);
            Place(Cave + "Wall/Wall_Caves_B.prefab", chamber, new Vector3(4.4f, 0, z), 3.1f, -90);
            Place(Cave + "Wall/Cave_Wall_Rocks_A.prefab", chamber, new Vector3(-4.7f, .1f, z + .8f), 2.5f, 90);
            Place(Cave + "Wall/Cave_Wall_Rocks_B.prefab", chamber, new Vector3(4.7f, .1f, z - .7f), 2.5f, -90);
            for (int x = -3; x <= 3; x += 3)
                Place(Cave + "Ground/Ground_Cave_D.prefab", chamber, new Vector3(x, 3.25f, z), 3.15f, 180, false, true);
        }
        for (int x = -3; x <= 3; x += 3)
            Place(Cave + "Wall/Wall_Caves_C.prefab", chamber, new Vector3(x, 0, 9.1f), 3.15f, 180);
        for (int z = -4; z <= 7; z += 4)
        {
            Place(Cave + "Wall/Cave_Pillar_A.prefab", chamber, new Vector3(-3.65f, 0, z), 1.55f);
            Place(Cave + "Wall/Cave_Pillar_B.prefab", chamber, new Vector3(3.65f, 0, z + 1), 1.45f);
        }

        // Cliffs conceal the seam between the exterior and the enclosed room.
        for (int x = -12; x <= 12; x += 3)
        {
            if (Mathf.Abs(x) < 2) continue;
            Place(Cave + "Wall/Wall_Caves_A.prefab", threshold, new Vector3(x, 0, -7.3f), 3.4f, 180);
            Place(Cave + "Wall/Cave_Wall_Rocks_C.prefab", threshold, new Vector3(x, .15f, -8.1f), 3.8f, 180);
            Place(Cave + "Wall/Wall_Caves_B.prefab", threshold, new Vector3(x, 2.8f, -7.8f), 3.35f, 180);
        }
        Place(Cave + "Wall/Wall_Caves_Entrance_A.prefab", threshold, new Vector3(0, 0, -7.15f), 4.6f, 180);
        Place(Cave + "Wall/Cave_Wall_Rocks_D.prefab", threshold, new Vector3(0, 3.6f, -7.6f), 4.4f, 180);
        for (int z = -13; z <= -7; z += 3)
        {
            Place(Cave + "Wall/Tunnel_A.prefab", threshold, new Vector3(0, 0, z), 3.4f, 0);
            Place(Cave + "Ground/Ground_Cave_A.prefab", threshold, new Vector3(0, 0, z), 3.4f, 0, true);
        }

        var random = new System.Random(72624);
        for (int i = 0; i < 34; i++)
        {
            float z = -33 + (float)random.NextDouble() * 24f;
            float side = random.Next(2) == 0 ? -1 : 1;
            float x = side * (4.8f + (float)random.NextDouble() * 9f);
            string tree = i % 4 == 0 ? Skog + "Conifers/Conifer_01.prefab" :
                i % 4 == 1 ? Skog + "Conifers/Conifer_02.prefab" :
                i % 4 == 2 ? Skog + "Birch/Birch.prefab" : Skog + "Juniper/Juniper.prefab";
            Place(tree, exterior, new Vector3(x, -.1f, z), 3.7f + (float)random.NextDouble() * 2.8f, random.Next(360));
        }
        for (int i = 0; i < 64; i++)
        {
            float z = -33 + (float)random.NextDouble() * 25;
            float x = -12 + (float)random.NextDouble() * 24;
            if (Mathf.Abs(x) < 1.7f && i % 3 != 0) continue;
            string prefab = i % 5 == 0 ? Skog + "Rocks/Rock_0" + (i % 4 + 1) + ".prefab" :
                i % 3 == 0 ? Skog + "Fern/Fern.prefab" : Skog + "Grass/GrassClump.prefab";
            Place(prefab, details, new Vector3(x, 0, z), i % 5 == 0 ? 1.5f : .45f, random.Next(360));
        }
        for (int i = 0; i < 17; i++)
        {
            float a = i * 2.39996f;
            float r = 2.4f + (i % 4) * .32f;
            float x = Mathf.Cos(a) * r;
            float z = 2f + Mathf.Sin(a) * r;
            if (Mathf.Abs(x) < 1.2f && z < -.3f) continue;
            Place(i % 3 == 0 ? Cave + "Wall/Cave_Rocks_A.prefab" : Skog + "Rocks/Rock_02.prefab",
                details, new Vector3(x, 0, z), .65f + i % 3 * .19f, i * 121);
        }

        // Invisible collision only: visible surfaces come entirely from the textured models.
        Walkable("Sol praticable de la vallée", exterior, new Vector3(0, -.18f, -20), new Vector3(30, .30f, 29));
        Walkable("Sol praticable du passage", threshold, new Vector3(0, -.18f, -8.8f), new Vector3(3.1f, .30f, 5));
        Walkable("Sol praticable de la chambre", chamber, new Vector3(0, -.18f, 2), new Vector3(8, .30f, 15));

        var sun = GameObject.Find("Lumière extérieure du crépuscule") ?? new GameObject("Lumière extérieure du crépuscule");
        sun.transform.SetParent(root);
        sun.transform.rotation = Quaternion.Euler(23, -35, 0);
        var light = sun.GetComponent<Light>();
        if (light == null) light = sun.AddComponent<Light>();
        light.type = LightType.Directional; light.color = new Color(.57f, .68f, .83f); light.intensity = .55f;
        var originalSun = GameObject.Find("Directional Light");
        if (originalSun != null) originalSun.SetActive(false);

        var intro = root.gameObject.AddComponent<PrehistoireOpeningSequence>();
        intro.duration = 15f;
        AddMissingSetDressing(root);
        AddCaveMouth(root);
        AddChamberComposition(root);
        AddCaveReconstruction(root);
        AddRemainingDetail(root);
        AddViewMarkers(root);
        AddHorizon(root);
        AddLevelStations(root);
        AddForestFloor(root);
        PrehistoireScanInstaller.Build(root);
        AddRealisticInterior(root);
        AddExteriorRecomposition(root);
        AddFreeRocks(root);
        PrehistoireWildlifeInstaller.Build(root);
        Debug.Log("DÉSILLUSION : carte préhistorique reconstruite avec modules texturés et séquence d'ouverture.");
    }

    static void AddForestFloor(Transform level)
    {
        const string groupName = "11 - Sol de forêt et sous-bois";
        if (level.Find(groupName) != null) return;
        const string terrainPath = "Assets/Salle1_Prehistoire/Materiaux/Foret_Terrain.asset";
        const string dirtLayerPath = "Assets/Salle1_Prehistoire/Materiaux/Foret_Terre.terrainlayer";
        const string grassLayerPath = "Assets/Salle1_Prehistoire/Materiaux/Foret_Mousse.terrainlayer";
        const string mineTextures = "Assets/Salle1_Prehistoire/Assets_Tiers/Environnements/LoafbrrAssets/MInesAndCaveSet/Textures/MinesGround/";
        const string skogTextures = "Assets/Salle1_Prehistoire/Assets_Tiers/Environnements/Skog/Textures/";
        var soil = AssetDatabase.LoadAssetAtPath<Texture2D>(mineTextures + "Mines_Ground_1k_Diffuse.png");
        var moss = AssetDatabase.LoadAssetAtPath<Texture2D>(skogTextures + "Grass.png");
        if (soil == null || moss == null) { Debug.LogWarning("Textures du sol de forêt introuvables."); return; }
        var dirtLayer = ForestLayer(dirtLayerPath, soil,
            mineTextures + "Mines_Ground_1k_Normal.png", new Vector2(3.2f, 3.2f));
        var grassLayer = ForestLayer(grassLayerPath, moss,
            skogTextures + "Grass_Normal.png", new Vector2(2.6f, 2.6f));
        var data = AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath);
        if (data == null)
        {
            data = new TerrainData { heightmapResolution = 129, alphamapResolution = 128 };
            AssetDatabase.CreateAsset(data, terrainPath);
        }
        data.size = new Vector3(32f, 1f, 30f);
        data.terrainLayers = new[] { dirtLayer, grassLayer };
        var heights = new float[129, 129];
        for (int z = 0; z < 129; z++)
        for (int x = 0; x < 129; x++)
        {
            float wx = -16f + x * .25f;
            float wz = -42f + z * 30f / 128f;
            float trailX = .65f * Mathf.Sin(wz * .19f);
            float edge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.3f, 6f, Mathf.Abs(wx - trailX)));
            float entrance = Mathf.Clamp01((-12f - wz) / 3f);
            heights[z, x] = .45f + entrance * (.02f + edge *
                (.12f + .11f * Mathf.PerlinNoise(wx * .28f + 12f, wz * .23f + 26f)));
        }
        data.SetHeights(0, 0, heights);
        var paint = new float[128, 128, 2];
        for (int z = 0; z < 128; z++)
        for (int x = 0; x < 128; x++)
        {
            float wx = -16f + (x + .5f) * .25f;
            float wz = -42f + (z + .5f) * 30f / 128f;
            float path = Mathf.Abs(wx - .65f * Mathf.Sin(wz * .19f));
            float patch = Mathf.PerlinNoise(wx * .27f + 20f, wz * .31f + 11f);
            float grass = Mathf.Clamp01((path - 1.05f) * .5f + (patch - .53f) * .65f);
            paint[z, x, 0] = 1f - grass;
            paint[z, x, 1] = grass;
        }
        data.SetAlphamaps(0, 0, paint);
        EditorUtility.SetDirty(data);
        var group = new GameObject(groupName).transform;
        group.SetParent(level);
        var terrainObject = Terrain.CreateTerrainGameObject(data);
        terrainObject.name = "Terre forestière texturée - sentier continu";
        terrainObject.transform.SetParent(group);
        terrainObject.transform.position = new Vector3(-16f, -.45f, -42f);
        var terrain = terrainObject.GetComponent<Terrain>();
        terrain.drawInstanced = true;
        terrain.heightmapPixelError = 5f;
        terrain.basemapDistance = 60f;
        // The old cave-ground tiles would poke through the continuous forest terrain.
        var exterior = level.Find("01 - Vallée préhistorique");
        if (exterior != null)
            foreach (Transform tile in exterior)
                if (tile.name.StartsWith("Ground_Cave_")) tile.gameObject.SetActive(false);
        var oldWalkable = level.Find("01 - Vallée préhistorique/Sol praticable de la vallée");
        if (oldWalkable != null) oldWalkable.gameObject.SetActive(false);
        var horizon = level.Find("09 - Horizon et vallée lointaine");
        if (horizon != null)
            foreach (Transform tile in horizon)
                if (tile.name.StartsWith("Ground_Cave_") && tile.position.z > -42f)
                    tile.gameObject.SetActive(false);
        var random = new System.Random(18427);
        for (int i = 0; i < 145; i++)
        {
            float z = -40.5f + (float)random.NextDouble() * 26f;
            float side = random.Next(2) == 0 ? -1f : 1f;
            float x = side * (2.65f + (float)random.NextDouble() * 12.2f);
            float groundY = terrain.SampleHeight(new Vector3(x, 0, z)) - .45f;
            string path;
            float width;
            if (i % 7 == 0)
            {
                path = Skog + (i % 3 == 0 ? "Conifers/Conifer_01.prefab" : "Birch/Birch.prefab");
                width = 3.1f + (float)random.NextDouble() * 2.3f;
            }
            else if (i % 11 == 0)
            {
                path = Skog + "Rocks/Rock_0" + (i % 4 + 1) + ".prefab";
                width = .55f + (float)random.NextDouble() * .75f;
            }
            else
            {
                path = Skog + (i % 4 == 0 ? "Bush/Bush.prefab" :
                    i % 3 == 0 ? "Grass/GrassClump.prefab" : "Fern/Fern.prefab");
                width = .35f + (float)random.NextDouble() * .55f;
            }
            var plant = Place(path, group, new Vector3(x, groundY - .02f, z), width, random.Next(360));
            if (plant != null && i % 7 != 0)
                foreach (var collider in plant.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static TerrainLayer ForestLayer(string path, Texture2D diffuse, string normalPath, Vector2 tileSize)
    {
        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (layer == null)
        {
            layer = new TerrainLayer();
            AssetDatabase.CreateAsset(layer, path);
        }
        layer.diffuseTexture = diffuse;
        var importer = AssetImporter.GetAtPath(normalPath) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.NormalMap)
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
        layer.tileSize = tileSize;
        EditorUtility.SetDirty(layer);
        return layer;
    }

    static void AddFreeRocks(Transform level)
    {
        const string folder = "Assets/Salle1_Prehistoire/Assets_Tiers/Environnements/Free_Rocks/_prefabs/";
        const string groupName = "15 - Blocs et corniches Free Rocks";
        if (level.Find(groupName) != null || AssetDatabase.LoadAssetAtPath<GameObject>(folder + "rock1.prefab") == null) return;
        var stones = new GameObject(groupName).transform;
        stones.SetParent(level);
        for (int i = 0; i < 16; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * (4.7f + (i % 4) * 1.05f);
            float z = -36f + i * 1.32f;
            Place(folder + "rock" + (i % 4 + 1) + ".prefab", stones,
                new Vector3(x, -.12f, z), .8f + i % 3 * .55f, i * 67f);
        }
        Place(folder + "cliff.prefab", stones, new Vector3(-7.3f, -.3f, -15.7f), 5.2f, 19f);
        Place(folder + "cliff.prefab", stones, new Vector3(7.5f, -.3f, -16f), 5.4f, -17f);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static void AddCaveMouth(Transform level)
    {
        const string groupName = "06 - Arche rocheuse et falaise";
        if (level.Find(groupName) != null) return;
        var mouth = new GameObject(groupName).transform;
        mouth.SetParent(level);

        // The cave opens at the start of the tunnel. A clear 3 m corridor remains
        // underneath the overhang for the player and the exterior camera shot.
        Place(Cave + "Wall/Wall_Caves_Entrance_B.prefab", mouth,
            new Vector3(0, 0, -13.85f), 5.7f, 180f);
        for (int sideIndex = 0; sideIndex < 2; sideIndex++)
        {
            float side = sideIndex == 0 ? -1f : 1f;
            for (int row = 0; row < 3; row++)
            {
                float z = -17.3f + row * 3.2f;
                Place(Cave + "Wall/Wall_Caves_A.prefab", mouth,
                    new Vector3(side * (6.2f + row * .25f), 0, z), 4.1f, 180f);
                Place(Cave + "Wall/Cave_Wall_Rocks_" + (row % 2 == 0 ? "E" : "F") + ".prefab",
                    mouth, new Vector3(side * 4.9f, .35f, z + .35f), 3.1f, 180f);
            }
            Place(Cave + "Wall/Cave_Pillar_C.prefab", mouth,
                new Vector3(side * 3.25f, 0, -14f), 2.35f, sideIndex == 0 ? 25f : -25f);
            Place(Cave + "Wall/Cave_Rocks_D.prefab", mouth,
                new Vector3(side * 3.2f, 1.25f, -14.45f), 2.55f, sideIndex == 0 ? 30f : -30f);
            Place(Cave + "Wall/Cave_Rocks_B.prefab", mouth,
                new Vector3(side * 4.4f, 0, -17.4f), 2.1f, sideIndex * 130f);
            Place(Skog + "Fern/Fern.prefab", mouth,
                new Vector3(side * 3.5f, 0, -17.9f), .68f, sideIndex * 93f);
            Place(Skog + "Bush/Bush.prefab", mouth,
                new Vector3(side * 5.1f, 0, -16.8f), 1.25f, sideIndex * 71f);
        }
        Place(Cave + "Wall/Cave_Wall_Rocks_D.prefab", mouth,
            new Vector3(0, 3.15f, -14.2f), 6.4f, 180f);
        Place(Cave + "Wall/Cave_Wall_Rocks_G.prefab", mouth,
            new Vector3(-2.7f, 3.05f, -13.6f), 3.7f, 155f);
        Place(Cave + "Wall/Cave_Wall_Rocks_G.prefab", mouth,
            new Vector3(2.7f, 3.05f, -13.6f), 3.7f, 205f);
        Place(Cave + "Wall/Wall_Caves_B.prefab", mouth,
            new Vector3(0, 5.3f, -13.5f), 8f, 180f);

        var glow = new GameObject("Reflet ocre au seuil");
        glow.transform.SetParent(mouth);
        glow.transform.position = new Vector3(0, 2.1f, -11.2f);
        var light = glow.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, .39f, .19f);
        light.intensity = .55f;
        light.range = 4.5f;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static void AddChamberComposition(Transform level)
    {
        const string groupName = "07 - Chambre du rituel et strates";
        if (level.Find(groupName) != null) return;
        var chamber = new GameObject(groupName).transform;
        chamber.SetParent(level);

        // Layered rock around the chamber, clear of the hearth, pickups and portal.
        for (int i = 0; i < 5; i++)
        {
            float z = -2.7f + i * 2.45f;
            Place(Cave + "Wall/Cave_Wall_Rocks_" + (i % 2 == 0 ? "E" : "F") + ".prefab",
                chamber, new Vector3(-4.15f, .45f, z), 2.65f, 90f);
            Place(Cave + "Wall/Cave_Wall_Rocks_" + (i % 2 == 0 ? "F" : "E") + ".prefab",
                chamber, new Vector3(4.15f, .45f, z + .4f), 2.65f, -90f);
        }
        Place(Cave + "Wall/Cave_Pillar_A.prefab", chamber, new Vector3(-3.3f, 0, 6.7f), 1.65f, 25f);
        Place(Cave + "Wall/Cave_Pillar_B.prefab", chamber, new Vector3(3.3f, 0, 6.9f), 1.65f, -25f);
        Place(Cave + "Wall/Cave_Rocks_A.prefab", chamber, new Vector3(-2.75f, 0, 5.2f), 1.2f, 40f);
        Place(Cave + "Wall/Cave_Rocks_B.prefab", chamber, new Vector3(2.75f, 0, 5.4f), 1.25f, 135f);
        Place(Cave + "Wall/Cave_Wall_Rocks_G.prefab", chamber,
            new Vector3(0, 3.3f, 6.5f), 6.5f, 180f);
        // Small irregular stones visually anchor the unlit hearth without blocking interaction.
        for (int i = 0; i < 10; i++)
        {
            float angle = i * Mathf.PI * 2f / 10f;
            float radius = 1.25f + (i % 3) * .17f;
            Place(Skog + "Rocks/Rock_0" + (i % 4 + 1) + ".prefab", chamber,
                new Vector3(Mathf.Cos(angle) * radius, 0, -.2f + Mathf.Sin(angle) * radius),
                .25f + (i % 3) * .08f, i * 37f);
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static void AddCaveReconstruction(Transform level)
    {
        const string groupName = "19 - Grotte reconstruite - seuil, passage et foyer";
        if (level.Find(groupName) != null) return;
        var cave = new GameObject(groupName).transform;
        cave.SetParent(level);
        var entrance = new GameObject("01 - Falaise et arche naturelle").transform;
        entrance.SetParent(cave);
        var passage = new GameObject("02 - Passage rocheux").transform;
        passage.SetParent(cave);
        var interior = new GameObject("03 - Chambre et alcoves").transform;
        interior.SetParent(cave);
        var details = new GameObject("04 - Pierres, racines et lumiere").transform;
        details.SetParent(cave);

        // Build an asymmetric rock face around the opening. The walkable centre is
        // kept clear from x=-1.5 to x=1.5 all the way to the ritual chamber.
        for (int row = 0; row < 4; row++)
        {
            float z = -17.5f + row * 2.45f;
            float left = -5.35f + .32f * row;
            float right = 5.75f - .21f * row;
            Place(Cave + "Wall/Wall_Caves_" + (row % 2 == 0 ? "D" : "A") + ".prefab",
                entrance, new Vector3(left, -.2f, z), 4.65f, 160f + row * 11f);
            Place(Cave + "Wall/Wall_Caves_" + (row % 2 == 0 ? "B" : "C") + ".prefab",
                entrance, new Vector3(right, -.18f, z + .55f), 4.35f, 190f - row * 13f);
            Place(Cave + "Wall/Cave_Wall_Rocks_" + (row % 2 == 0 ? "F" : "C") + ".prefab",
                entrance, new Vector3(left + .8f, .14f, z + .8f), 2.2f, 82f);
            Place(Cave + "Wall/Cave_Wall_Rocks_" + (row % 2 == 0 ? "E" : "G") + ".prefab",
                entrance, new Vector3(right - .85f, .08f, z), 2.35f, -80f);
        }
        // Three staggered lintels create a silhouette with depth instead of a
        // flat rectangular hole. Their lower bounds stay above head height.
        Place(Cave + "Wall/Cave_Wall_Rocks_G.prefab", entrance,
            new Vector3(-1.5f, 3.35f, -15.85f), 4.15f, 171f);
        Place(Cave + "Wall/Cave_Wall_Rocks_D.prefab", entrance,
            new Vector3(1.7f, 3.62f, -14.65f), 4.3f, 193f);
        Place(Cave + "Wall/Cave_Wall_Rocks_F.prefab", entrance,
            new Vector3(-.25f, 4.25f, -13.1f), 5.7f, 177f);
        Place(Cave + "Wall/Cave_Pillar_C.prefab", entrance,
            new Vector3(-2.9f, -.18f, -15.45f), 2.1f, 13f);
        Place(Cave + "Wall/Cave_Pillar_B.prefab", entrance,
            new Vector3(3.15f, -.18f, -14.8f), 2f, -19f);

        // Rock strata narrow gradually and then open into the hearth chamber.
        for (int row = 0; row < 5; row++)
        {
            float z = -12.4f + row * 2f;
            float spread = 3.55f + .12f * row;
            Place(Cave + "Wall/Cave_Wall_Rocks_" + (row % 2 == 0 ? "B" : "F") + ".prefab",
                passage, new Vector3(-spread, .05f, z), 2.6f, 89f);
            Place(Cave + "Wall/Cave_Wall_Rocks_" + (row % 2 == 0 ? "A" : "E") + ".prefab",
                passage, new Vector3(spread, .08f, z + .55f), 2.45f, -91f);
            Place(Cave + "Ground/Ground_Cave_A.prefab", passage,
                new Vector3(0, -.07f, z), 3f, row * 71f, true);
            if (row % 2 == 0)
                Place(Cave + "Wall/Cave_Wall_Rocks_G.prefab", passage,
                    new Vector3(row == 0 ? -.7f : .65f, 3.55f, z + .8f), 4.6f, row * 43f);
        }
        // Irregular coves on both sides keep the interaction stations unobstructed.
        for (int row = 0; row < 4; row++)
        {
            float z = -1.7f + row * 2.8f;
            Place(Cave + "Wall/Wall_Caves_Corner.prefab", interior,
                new Vector3(-5.3f, -.1f, z), 3.15f, 75f + row * 7f);
            Place(Cave + "Wall/Wall_Caves_D.prefab", interior,
                new Vector3(5.35f, -.1f, z + .7f), 3.1f, -82f - row * 7f);
            Place(Cave + "Wall/Cave_Rocks_C.prefab", interior,
                new Vector3(-4.75f, .05f, z + 1.35f), 1.15f, 24f + row * 43f);
            Place(Cave + "Wall/Cave_Rocks_D.prefab", interior,
                new Vector3(4.7f, .04f, z - .65f), 1.05f, 85f + row * 32f);
        }
        for (int i = 0; i < 18; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float z = -17.7f + i * 1.42f;
            float x = side * (2.65f + (i % 4) * .55f);
            Place(Skog + "Rocks/Rock_0" + (i % 4 + 1) + ".prefab", details,
                new Vector3(x, -.08f, z), .32f + (i % 3) * .21f, i * 67f);
        }
        var hearth = AddCaveLight(details, "Lueur du foyer au fond", new Vector3(0, 1.35f, -.15f),
            new Color(1f, .37f, .12f), 0f, 8.5f);
        var bounce = AddCaveLight(details, "Rebond sur les parois", new Vector3(-2.65f, 1.8f, 4.7f),
            new Color(1f, .32f, .11f), 0f, 5f);
        var fireBounce = details.gameObject.AddComponent<PrehistoireCaveFireBounce>();
        fireBounce.hearth = hearth;
        fireBounce.bounce = bounce;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static Light AddCaveLight(Transform parent, string name, Vector3 position,
        Color color, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = position;
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
        light.shadows = LightShadows.Soft;
        return light;
    }

    static void AddRealisticInterior(Transform level)
    {
        const string groupName = "22 - Interieur naturel et quete du feu";
        if (level.Find(groupName) != null) return;
        const string scans = "Assets/Salle1_Prehistoire/Modeles/NouveauxScans/";
        var chamber = new GameObject(groupName).transform;
        chamber.SetParent(level);
        Transform Section(string name)
        {
            var section = new GameObject(name).transform;
            section.SetParent(chamber);
            return section;
        }
        var ground = Section("01 - Sol, chemin et reliefs praticables");
        var walls = Section("02 - Parois en strates et alcoves");
        var roof = Section("03 - Voute et stalactites");
        var rocks = Section("04 - Roches et blocs moussus");
        var roots = Section("05 - Racines, bois et traces de vie");
        var lighting = Section("06 - Lumiere froide avant le feu");

        // Keep the original invisible walkable floor, but hide the rectangular
        // tiling and the old, densely doubled walls. The fire, portal and quest
        // pickups are separate scene objects and are left intact.
        Transform oldRoom = null;
        foreach (Transform child in level)
            if (child.name.StartsWith("03 - Grotte", StringComparison.Ordinal))
            { oldRoom = child; break; }
        if (oldRoom != null)
            foreach (var renderer in oldRoom.GetComponentsInChildren<Renderer>(true))
                renderer.enabled = false;
        var oldStrata = level.Find("07 - Chambre du rituel et strates");
        if (oldStrata != null) oldStrata.gameObject.SetActive(false);
        var oldRebuild = level.Find("19 - Grotte reconstruite - seuil, passage et foyer");
        if (oldRebuild != null)
        {
            var oldPassage = oldRebuild.Find("02 - Passage rocheux");
            var oldInterior = oldRebuild.Find("03 - Chambre et alcoves");
            if (oldPassage != null) oldPassage.gameObject.SetActive(false);
            if (oldInterior != null) oldInterior.gameObject.SetActive(false);
        }
        var oldScanDetails = level.Find("20 - Scans textures de la grotte");
        if (oldScanDetails != null) oldScanDetails.gameObject.SetActive(false);

        // The centre line remains clear from the entrance through the hearth.
        // The staggered edges and varying tile sizes hide the square grid.
        for (int row = 0; row < 7; row++)
        {
            float z = -4.7f + row * 2.15f;
            for (int lane = -1; lane <= 1; lane++)
            {
                float x = lane * (2.65f + .2f * Mathf.Sin(row * 2.3f));
                var tile = Place(Cave + "Ground/Ground_Cave_" +
                    ((row + lane + 9) % 3 == 0 ? "C" : "A") + ".prefab",
                    ground, new Vector3(x, -.12f - .025f * (row % 3), z + lane * .22f),
                    3.1f, (row * 67 + lane * 27 + 360) % 360, true);
                if (tile != null)
                    foreach (var collider in tile.GetComponentsInChildren<Collider>(true))
                        collider.enabled = false;
            }
        }
        Walkable("Sol invisible continu de la chambre", ground,
            new Vector3(0, -.2f, 2.0f), new Vector3(8.9f, .32f, 14.5f));

        // The cross-section widens around the hearth and closes again toward
        // the back wall. Alternating modules make a broken, layered silhouette.
        for (int row = 0; row < 7; row++)
        {
            float z = -4.55f + row * 2.23f;
            float spread = 4.65f + .65f * Mathf.Sin(row * .72f);
            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float side = sideIndex == 0 ? -1f : 1f;
                string wall = row % 3 == 0 ? "Wall_Caves_Corner" :
                    row % 2 == 0 ? "Wall_Caves_D" : "Wall_Caves_B";
                Place(Cave + "Wall/" + wall + ".prefab", walls,
                    new Vector3(side * spread, -.24f, z + side * .28f),
                    3.25f + row % 3 * .2f, side < 0 ? 83f + row * 3 : -84f - row * 2);
                Place(Cave + "Wall/Cave_Wall_Rocks_" +
                    ((row + sideIndex) % 2 == 0 ? "F" : "G") + ".prefab", walls,
                    new Vector3(side * (spread - .28f), .8f + row % 2 * .18f, z + .7f),
                    2.5f + row % 3 * .22f, side < 0 ? 77f : -79f);
                if (row % 2 == 0)
                    PrehistoireScanInstaller.PlaceInteriorDetail(scans + "Roches/Moss_Wall.fbx",
                        walls, new Vector3(side * (spread - .43f), -.2f, z - .48f),
                        2.25f, side < 0 ? 90f : -90f, "Moss_Wall",
                        "Paroi scannee " + row + " " + sideIndex);
            }
            if (row < 6)
            {
                float offset = row % 2 == 0 ? -1.05f : 1.15f;
                Place(Cave + "Ground/Ground_Cave_D.prefab", roof,
                    new Vector3(offset, 3.7f + .18f * (row % 3), z + .55f),
                    5.9f, row * 41f, false, true);
                Place(Cave + "Wall/Cave_Wall_Rocks_" + (row % 2 == 0 ? "D" : "E") +
                    ".prefab", roof, new Vector3(-offset * .7f, 3.55f, z - .45f),
                    2.65f, row * 59f, false, true);
            }
        }
        for (int i = -1; i <= 1; i++)
            Place(Cave + "Wall/Wall_Caves_C.prefab", walls,
                new Vector3(i * 3.15f, -.2f, 9.5f), 3.55f, 180f + i * 7f);

        // Two larger scanned pockets frame the fire while keeping the pickup
        // stations and the portal's centre approach free of collision meshes.
        PrehistoireScanInstaller.PlaceInteriorDetail(scans + "Grottes/Treak_Cavern.fbx",
            walls, new Vector3(-7.15f, -.35f, 5.4f), 5.25f, 133f,
            "Treak_Cavern", "Alcove de la paroi ouest");
        PrehistoireScanInstaller.PlaceInteriorDetail(scans + "Roches/Moss_Wall.fbx",
            walls, new Vector3(4.65f, -.2f, 6.5f), 2.7f, -86f,
            "Moss_Wall", "Paroi humide du fond");

        var random = new System.Random(240912);
        for (int i = 0; i < 38; i++)
        {
            float z = -4.6f + (float)random.NextDouble() * 13.3f;
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * (2.9f + (float)random.NextDouble() * 1.7f);
            if ((Mathf.Abs(z + 3.3f) < .7f && x < 0) ||
                (Mathf.Abs(z - 3.6f) < .7f && x > 0) ||
                (Mathf.Abs(z - 7.1f) < .7f && x < 0)) continue;
            var path = scans + "Roches/" + (i % 4 == 0 ? "Moss_Rock" : "Moss_Pebble") + ".fbx";
            PrehistoireScanInstaller.PlaceInteriorDetail(path, rocks,
                new Vector3(x, -.13f, z), i % 4 == 0 ? .7f : .22f + i % 3 * .1f,
                random.Next(360), i % 4 == 0 ? "Moss_Rock" : "Moss_Pebble",
                "Pierre humide " + i);
        }
        for (int i = 0; i < 6; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float z = -3f + i * 2.15f;
            PrehistoireScanInstaller.PlaceInteriorDetail(scans + "Racines/Roots.fbx", roots,
                new Vector3(side * 4.15f, -.13f, z), 1.75f + i % 3 * .25f,
                side < 0 ? 38f : 151f, "roots", "Racines de la strate " + i);
        }
        Place("Assets/Salle1_Prehistoire/Modeles/FBX_Export/large_petrified_wood_tree_trunk.fbx",
            roots, new Vector3(-3.85f, -.12f, 2.5f), 1.9f, 37f);
        Place("Assets/Salle1_Prehistoire/Modeles/FBX_Export/logs.fbx", roots,
            new Vector3(3.55f, -.12f, -1.55f), .75f, 111f);
        Place("Assets/Salle1_Prehistoire/Modeles/FBX_Export/torch_stick.fbx", roots,
            new Vector3(4.25f, -.12f, 5.95f), .09f, -22f);
        PrehistoireScanInstaller.PlaceInteriorDetail(scans + "Accessoires/Aurochs_Skull.fbx",
            roots, new Vector3(-4.2f, .55f, 6.4f), .62f, -30f,
            "aurochs", "Crane dans l'alcove");

        AddCaveLight(lighting, "Lumiere du seuil avant rituel", new Vector3(0, 2.4f, -4.4f),
            new Color(.37f, .51f, .7f), .65f, 7.4f);
        AddCaveLight(lighting, "Reflet bleu sur les pierres humides", new Vector3(2.85f, 2.8f, 4.5f),
            new Color(.34f, .44f, .58f), .18f, 4.3f);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static void AddExteriorRecomposition(Transform level)
    {
        const string groupName = "23 - Foret profonde et approche de la grotte";
        if (level.Find(groupName) != null) return;
        const string scans = "Assets/Salle1_Prehistoire/Modeles/NouveauxScans/";

        // Earlier prototype foliage is pale in URP and overlaps the scanned forest.
        // Keep its rock props and the painted terrain; replace only the foliage.
        foreach (var groupNumber in new[] { "01 -", "04 -", "05 -", "06 -", "09 -", "11 -" })
        {
            Transform group = null;
            foreach (Transform child in level)
                if (child.name.StartsWith(groupNumber, StringComparison.Ordinal))
                { group = child; break; }
            if (group == null) continue;
            foreach (Transform child in group)
            {
                string n = child.name;
                if (n.StartsWith("Conifer_") || n == "Birch" || n == "Juniper" ||
                    n == "Maple" || n == "Fern" || n == "Bush" ||
                    n == "GrassClump") child.gameObject.SetActive(false);
            }
        }

        var exterior = new GameObject(groupName).transform;
        exterior.SetParent(level);
        Transform Section(string name)
        {
            var section = new GameObject(name).transform;
            section.SetParent(exterior);
            return section;
        }
        var canopy = Section("01 - Canopée et troncs scannés");
        var undergrowth = Section("02 - Sous-bois et bord du sentier");
        var scree = Section("03 - Éboulis et blocs moussés");
        var approach = Section("04 - Racines et relief de l'entrée");
        var terrain = level.GetComponentInChildren<Terrain>(true);
        float Ground(float x, float z) => terrain == null ? 0f :
            terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y;
        var random = new System.Random(120944);

        // Tree groups are offset from the sight line to the cave. A few saplings
        // frame the path, while taller trunks close the skyline farther out.
        string[] species = { "Pine_Tall", "Black_Pine", "Birch_Autumn", "Pine", "Oak_Autumn", "Dead_Pine" };
        for (int i = 0; i < 18; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float z = -38.8f + (float)random.NextDouble() * 22.4f;
            float x = side * (5.8f + (float)random.NextDouble() * 8.6f);
            string tree = species[(i * 7 + i / 3) % species.Length];
            PrehistoireScanInstaller.PlaceInteriorDetail(scans + "Arbres/" + tree + ".fbx",
                canopy, new Vector3(x, Ground(x, z) - .08f, z),
                3.2f + (float)random.NextDouble() * 2.3f, random.Next(360),
                "tree", "Arbre de la vallée " + i);
        }
        for (int i = 0; i < 44; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float z = -39f + (float)random.NextDouble() * 25.2f;
            float x = side * (2.35f + (float)random.NextDouble() * 8.8f);
            string plant = i % 5 == 0 ? "Bramble" : i % 3 == 0 ? "Grass_Small" : "Grass_Clump";
            string folder = plant == "Bramble" ? "Arbres/" : "Herbes/";
            PrehistoireScanInstaller.PlaceInteriorDetail(scans + folder + plant + ".fbx",
                undergrowth, new Vector3(x, Ground(x, z) - .05f, z),
                plant == "Bramble" ? .9f : .28f + (float)random.NextDouble() * .28f,
                random.Next(360), plant == "Bramble" ? "tree" : "grass",
                "Sous-bois " + i);
        }
        for (int i = 0; i < 29; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float z = -38.5f + (float)random.NextDouble() * 24f;
            float x = side * (2.55f + (float)random.NextDouble() * 7f);
            bool large = i % 5 == 0;
            PrehistoireScanInstaller.PlaceInteriorDetail(scans + "Roches/" +
                (large ? "Moss_Rock" : "Moss_Pebble") + ".fbx",
                scree, new Vector3(x, Ground(x, z) - .14f, z),
                large ? .9f + i % 3 * .28f : .18f + i % 4 * .12f,
                random.Next(360), large ? "Moss_Rock" : "Moss_Pebble",
                "Éboulis du sentier " + i);
        }

        // Photogrammetry around the mouth gives it geological continuity with
        // the surrounding cliff without placing a cave scan across the path.
        for (int i = 0; i < 6; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float z = -20.5f + (i / 2) * 2.5f;
            float x = side * (5.25f + (i / 2) * .55f);
            PrehistoireScanInstaller.PlaceInteriorDetail(scans + "Roches/Moss_Wall.fbx",
                approach, new Vector3(x, Ground(x, z) - .18f, z),
                2.2f + i % 3 * .3f, side < 0 ? 77f : -80f,
                "Moss_Wall", "Strate moussue du seuil " + i);
        }
        for (int i = 0; i < 4; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * (3.9f + i % 2 * 1.1f);
            float z = -24f + i * 2.3f;
            PrehistoireScanInstaller.PlaceInteriorDetail(scans + "Racines/Roots.fbx",
                approach, new Vector3(x, Ground(x, z) - .1f, z),
                1.8f + i % 2 * .35f, side < 0 ? 19f : 142f,
                "roots", "Racines près du sentier " + i);
        }
        Place("Assets/Salle1_Prehistoire/Modeles/FBX_Export/large_petrified_wood_tree_trunk.fbx",
            approach, new Vector3(-5.4f, Ground(-5.4f, -24f) - .1f, -24f), 2.65f, 27f);
        Place("Assets/Salle1_Prehistoire/Assets_Tiers/Environnements/Free_Rocks/_prefabs/cliff.prefab",
            approach, new Vector3(8.7f, Ground(8.7f, -17.9f) - .32f, -17.9f), 4.65f, -24f);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static void AddRemainingDetail(Transform level)
    {
        const string groupName = "21 - Accessoires et reliefs secondaires";
        if (level.Find(groupName) != null) return;
        var extras = new GameObject(groupName).transform;
        extras.SetParent(level);
        Place("Assets/Salle1_Prehistoire/Modeles/FBX_Export/torch_stick.fbx", extras,
            new Vector3(3.35f, 0f, 5.8f), .11f, -23f);
        // The large scan fills the lateral cliff, away from the walkable path.
        Place("Assets/Salle1_Prehistoire/Modeles/FBX_Export/prehistoric_cave_environment.fbx",
            extras, new Vector3(-13.5f, -.3f, -19.5f), 8f, 72f);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static void AddHorizon(Transform level)
    {
        const string groupName = "09 - Horizon et vallée lointaine";
        if (level.Find(groupName) != null) return;
        var horizon = new GameObject(groupName).transform;
        horizon.SetParent(level);
        // Extends the visible terrain behind the opening camera and hides the square map edge.
        for (int z = -44; z <= -36; z += 4)
            for (int x = -16; x <= 16; x += 4)
                Place(Cave + "Ground/Ground_Cave_B.prefab", horizon,
                    new Vector3(x, 0, z), 4.12f, (x + z) % 4 * 90f, true);
        for (int i = 0; i < 10; i++)
        {
            float z = -44f + i * 3.1f;
            float side = i % 2 == 0 ? -1f : 1f;
            Place(Cave + "Wall/Wall_Caves_A.prefab", horizon,
                new Vector3(side * (14f + i % 3 * 3f), 0, z), 7f + i % 3 * 1.5f,
                side < 0 ? 75f : -75f);
        }
        var random = new System.Random(61127);
        for (int i = 0; i < 22; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * (7.5f + (float)random.NextDouble() * 11f);
            float z = -43f + (float)random.NextDouble() * 27f;
            string tree = i % 3 == 0 ? Skog + "Birch/Birch.prefab" :
                Skog + "Conifers/Conifer_0" + (i % 2 + 1) + ".prefab";
            Place(tree, horizon, new Vector3(x, 0, z), 3.9f + (float)random.NextDouble() * 3.2f,
                random.Next(360));
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static void AddLevelStations(Transform level)
    {
        const string groupName = "10 - Sites de collecte du feu";
        var stations = level.Find(groupName);
        if (stations == null)
        {
            stations = new GameObject(groupName).transform;
            stations.SetParent(level);
        }
        else
        {
            // Rebuild these three stations when an existing scene receives new coordinates.
            for (int child = stations.childCount - 1; child >= 0; child--)
                UnityEngine.Object.DestroyImmediate(stations.GetChild(child).gameObject);
        }
        string[] names = { "Pyrite", "Pointe de silex", "Fagot sec" };
        Vector3[] positions = {
            new Vector3(-2.2f, .43f, -3.3f),
            new Vector3(2.15f, .4f, 3.6f),
            new Vector3(-1.75f, .38f, 7.1f)
        };
        for (int i = 0; i < names.Length; i++)
        {
            var support = Place(Cave + "Wall/Cave_Rocks_" + (i == 1 ? "B" : "A") + ".prefab",
                stations, new Vector3(positions[i].x, 0, positions[i].z), 1.05f, i * 117f);
            float itemHeight = positions[i].y;
            if (support != null)
            {
                var supportBounds = GetBounds(support);
                if (supportBounds.size.y > 0) itemHeight = Mathf.Max(itemHeight, supportBounds.max.y + .08f);
            }
            var itemPosition = new Vector3(positions[i].x, itemHeight, positions[i].z);
            var item = GameObject.Find(names[i]);
            if (item != null)
            {
                var itemBounds = GetBounds(item);
                item.transform.position += itemPosition - new Vector3(itemBounds.center.x, itemBounds.min.y, itemBounds.center.z);
            }
            var glow = new GameObject("Reflet minéral " + (i + 1));
            glow.transform.SetParent(stations);
            glow.transform.position = itemPosition + new Vector3(0, .35f, 0);
            var light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = i == 1 ? new Color(.53f, .69f, .82f) : new Color(.83f, .44f, .2f);
            light.intensity = .32f;
            light.range = 2.1f;
            light.shadows = LightShadows.None;
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static void AddViewMarkers(Transform level)
    {
        const string groupName = "08 - Cadrages de référence";
        if (level.Find(groupName) != null) return;
        var views = new GameObject(groupName).transform;
        views.SetParent(level);
        View(views, "01 - Approche dans la vallée", new Vector3(4.4f, 2.1f, -29f), new Vector3(0, 2.7f, -14f));
        View(views, "02 - Sous l'arche", new Vector3(1.7f, 1.65f, -19f), new Vector3(0, 2f, -12.4f));
        View(views, "03 - Chambre avant le feu", new Vector3(0, 1.65f, -2.8f), new Vector3(0, 1.6f, 7.8f));
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static void View(Transform parent, string name, Vector3 position, Vector3 target)
    {
        var marker = new GameObject(name).transform;
        marker.SetParent(parent);
        marker.position = position;
        marker.rotation = Quaternion.LookRotation(target - position);
    }

    static void AddMissingSetDressing(Transform level)
    {
        const string groupName = "05 - Sentier et entrée préhistoriques";
        if (level.Find(groupName) != null) return;
        var trail = new GameObject(groupName).transform;
        trail.SetParent(level);
        // Keep the centre clear for the opening camera and the player's approach.
        var stones = new System.Random(81206);
        for (int i = 0; i < 30; i++)
        {
            float z = -31f + i * .8f;
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * (2.35f + (float)stones.NextDouble() * 2.5f);
            string rock = Skog + "Rocks/Rock_0" + (i % 4 + 1) + ".prefab";
            Place(rock, trail, new Vector3(x, -.02f, z), .48f + i % 4 * .2f, stones.Next(360));
            if (i % 3 == 0)
                Place(Skog + "Fern/Fern.prefab", trail,
                    new Vector3(x + side * .65f, 0, z + .35f), .45f, stones.Next(360));
            if (i % 5 == 0)
                Place(Skog + "Bush/Bush.prefab", trail,
                    new Vector3(x + side * 1.1f, 0, z - .4f), 1.2f, stones.Next(360));
        }
        for (int i = 0; i < 12; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float z = -6.5f + i * 1.2f;
            Place(Cave + "Wall/Cave_Rocks_" + (i % 2 == 0 ? "B" : "C") + ".prefab",
                trail, new Vector3(side * 3.8f, 0, z), 1.15f, stones.Next(360));
            if (i < 6)
                Place(Skog + "Mushrooms/Mushroom_0" + (i % 2 + 1) + ".prefab",
                    trail, new Vector3(side * 3.1f, 0, z + .45f), .22f, stones.Next(360));
        }
        Place("Assets/Salle1_Prehistoire/Modeles/FBX_Export/large_petrified_wood_tree_trunk.fbx",
            trail, new Vector3(-6.3f, 0, -11f), 2.5f, 55f);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    static Transform Group(string name)
    {
        var group = new GameObject(name).transform;
        group.SetParent(root);
        return group;
    }

    static void Walkable(string name, Transform parent, Vector3 position, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        go.transform.position = position;
        var collider = go.AddComponent<BoxCollider>();
        collider.size = size;
    }

    static GameObject Place(string path, Transform parent, Vector3 location, float width, float rotation = 0,
        bool topAtZero = false, bool ceiling = false)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) return null;
        var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        if (obj == null) return null;
        obj.transform.SetParent(parent);
        obj.name = System.IO.Path.GetFileNameWithoutExtension(path);
        obj.transform.position = Vector3.zero;
        obj.transform.rotation = Quaternion.Euler(ceiling ? 180 : 0, rotation, 0);
        var bounds = GetBounds(obj);
        if (bounds.size.sqrMagnitude < .000001f) return obj;
        obj.transform.localScale *= width / Mathf.Max(.01f, bounds.size.x);
        bounds = GetBounds(obj);
        obj.transform.position += new Vector3(location.x - bounds.center.x,
            location.y - (topAtZero ? bounds.max.y : bounds.min.y), location.z - bounds.center.z);
        foreach (var renderer in obj.GetComponentsInChildren<Renderer>(true))
        {
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) if (mats[i] != null) mats[i] = UrpMaterial(mats[i]);
            renderer.sharedMaterials = mats;
        }
        return obj;
    }

    static Bounds GetBounds(GameObject obj)
    {
        var renderers = obj.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(obj.transform.position, Vector3.zero);
        var bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static Material UrpMaterial(Material original)
    {
        if (converted.TryGetValue(original, out var cached)) return cached;
        if (original.shader != null && original.shader.name.StartsWith("Universal Render Pipeline/"))
            return converted[original] = original;
        var originalPath = AssetDatabase.GetAssetPath(original);
        if (string.IsNullOrEmpty(originalPath)) return original;
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/Salle1_Prehistoire/Materiaux", "AssetStore_URP");
        string destination = MaterialFolder + "/" + AssetDatabase.AssetPathToGUID(originalPath) + "_URP.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(destination);
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return original;
            material = new Material(shader) { name = original.name + " URP" };
            AssetDatabase.CreateAsset(material, destination);
        }
        RestoreTextureProperties(original, material);
        return converted[original] = material;
    }

    static void RepairExistingMaterials(GameObject level)
    {
        converted.Clear();
        int repaired = 0;
        foreach (var renderer in level.GetComponentsInChildren<Renderer>(true))
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                var current = materials[i];
                if (current == null) continue;
                string path = AssetDatabase.GetAssetPath(current);
                if (!path.StartsWith(MaterialFolder + "/", StringComparison.Ordinal)) continue;
                string guid = System.IO.Path.GetFileNameWithoutExtension(path).Replace("_URP", "");
                var source = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (source == null) continue;
                if (RestoreTextureProperties(source, current)) repaired++;
            }
        }
        if (repaired > 0) AssetDatabase.SaveAssets();
        Debug.Log($"Préhistoire : {repaired} matériaux du décor réparés depuis leurs textures source.");
    }

    static bool RestoreTextureProperties(Material original, Material target)
    {
        Texture texture = SavedTexture(original, "_BaseMap") ?? SavedTexture(original, "_MainTex") ??
            SavedTexture(original, "_BaseColor") ?? SavedTexture(original, "_ColorTexture");
        bool changed = texture != null && target.GetTexture("_BaseMap") != texture;
        if (changed) target.SetTexture("_BaseMap", texture);
        var tint = texture == null ? SavedColor(original, "_TopColor", SavedColor(original, "_BaseColor", Color.white)) :
            SavedColor(original, "_BaseColor", SavedColor(original, "_Color", Color.white));
        if (target.GetColor("_BaseColor") != tint) { target.SetColor("_BaseColor", tint); changed = true; }
        var normal = SavedTexture(original, "_BumpMap") ?? SavedTexture(original, "_Normal") ??
            SavedTexture(original, "_NormalMapTexture");
        if (normal != null && target.GetTexture("_BumpMap") != normal)
        {
            target.SetTexture("_BumpMap", normal);
            target.EnableKeyword("_NORMALMAP");
            changed = true;
        }
        var occlusion = SavedTexture(original, "_OcclusionMap") ?? SavedTexture(original, "_AOMap");
        if (occlusion != null && target.GetTexture("_OcclusionMap") != occlusion)
        { target.SetTexture("_OcclusionMap", occlusion); changed = true; }
        if (SavedFloat(original, "_AlphaClip") > .5f)
        {
            if (target.GetFloat("_AlphaClip") < .5f) changed = true;
            target.SetFloat("_AlphaClip", 1f);
            target.SetFloat("_Cutoff", Mathf.Clamp(SavedFloat(original, "_AlphaThreshold", .5f), .1f, .8f));
            target.EnableKeyword("_ALPHATEST_ON");
            target.renderQueue = 2450;
            target.SetFloat("_Cull", SavedFloat(original, "_Cull", 0f));
        }
        target.SetFloat("_Smoothness", .13f);
        if (changed) EditorUtility.SetDirty(target);
        return changed;
    }

    static Texture SavedTexture(Material material, string property)
    {
        var entries = new SerializedObject(material).FindProperty("m_SavedProperties.m_TexEnvs");
        if (entries == null) return null;
        for (int i = 0; i < entries.arraySize; i++)
        {
            var entry = entries.GetArrayElementAtIndex(i);
            if (entry.FindPropertyRelative("first")?.stringValue != property) continue;
            return entry.FindPropertyRelative("second")?.FindPropertyRelative("m_Texture")?.objectReferenceValue as Texture;
        }
        return null;
    }

    static Color SavedColor(Material material, string property, Color fallback)
    {
        var entries = new SerializedObject(material).FindProperty("m_SavedProperties.m_Colors");
        if (entries == null) return fallback;
        for (int i = 0; i < entries.arraySize; i++)
        {
            var entry = entries.GetArrayElementAtIndex(i);
            if (entry.FindPropertyRelative("first")?.stringValue == property)
                return entry.FindPropertyRelative("second").colorValue;
        }
        return fallback;
    }

    static float SavedFloat(Material material, string property, float fallback = 0f)
    {
        var entries = new SerializedObject(material).FindProperty("m_SavedProperties.m_Floats");
        if (entries == null) return fallback;
        for (int i = 0; i < entries.arraySize; i++)
        {
            var entry = entries.GetArrayElementAtIndex(i);
            if (entry.FindPropertyRelative("first")?.stringValue == property)
                return entry.FindPropertyRelative("second").floatValue;
        }
        return fallback;
    }
}
