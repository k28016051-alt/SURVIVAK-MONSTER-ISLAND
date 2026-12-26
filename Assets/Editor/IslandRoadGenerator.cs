#if UNITY_EDITOR
using UnityEditor;
using Unity.Netcode;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class IslandRoadGenerator
{
    private const int Seed = 260126;
    private const float IslandSize = 240f;
    private const float SeaLevel = 2.2f;

    [MenuItem("SURVIVAK/Создать тестовый остров")]
    public static void Generate()
    {
        if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Генератор острова",
            "Создать новую тестовую сцену с островом, холмами, пляжем, дорогой, лесом, камнями и бочками? Текущая сцена будет заменена.",
            "Создать остров", "Отмена"))
            return;

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Random.InitState(Seed);

        GameObject root = new GameObject("SURVIVAK_Test_Island");
        Terrain terrain = CreateIslandTerrain(root.transform);
        CreateSea(root.transform);
        CreateUnderwaterMarkers(root.transform);
        CreateUnderwaterSites(root.transform);
        CreateUnderwaterResources(root.transform);
        CreateRoad(root.transform, terrain);
        CreateForest(root.transform, terrain);
        CreateResourceRocks(root.transform, terrain);
        CreateBarrels(root.transform, terrain);
        CreateCaveEntrance(root.transform, terrain);
        CreateRuins(root.transform, terrain);
        CreateSurvivorCamp(root.transform, terrain);
        CreateBiomeMarkers(root.transform, terrain);

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Тестовый остров создан. Это процедурный блок-аут: модели, текстуры, освещение и оптимизацию нужно доработать.");
    }

    private static Terrain CreateIslandTerrain(Transform parent)
    {
        TerrainData data = new TerrainData();
        data.heightmapResolution = 129;
        data.size = new Vector3(IslandSize, 42f, IslandSize);

        int resolution = data.heightmapResolution;
        float[,] heights = new float[resolution, resolution];
        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float nx = (x / (float)(resolution - 1) - 0.5f) * 2f;
                float nz = (z / (float)(resolution - 1) - 0.5f) * 2f;
                float distance = Mathf.Sqrt(nx * nx + nz * nz);
                float edge = Mathf.InverseLerp(1.12f, 0.58f, distance);
                float broadNoise = Mathf.PerlinNoise(x * 0.035f, z * 0.035f) * 3.2f;
                float detail = Mathf.PerlinNoise(x * 0.11f + 17f, z * 0.11f) * 0.8f;
                float hill = Mathf.Clamp01(1f - distance) * 13f;
                float centerPeak = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(nx, nz), new Vector2(0.18f, 0.12f)) * 2.2f) * 9f;
                float height = Mathf.Max(0.25f, edge * (4f + broadNoise + detail + hill + centerPeak));
                heights[z, x] = height / data.size.y;
            }
        }
        data.SetHeights(0, 0, heights);

        GameObject terrainObject = Terrain.CreateTerrainGameObject(data);
        terrainObject.name = "Island_Terrain";
        terrainObject.transform.SetParent(parent);
        terrainObject.transform.position = new Vector3(-IslandSize * 0.5f, 0f, -IslandSize * 0.5f);
        Terrain terrain = terrainObject.GetComponent<Terrain>();
        terrain.drawInstanced = true;
        terrain.heightmapPixelError = 8f;
        terrain.basemapDistance = 500f;
        return terrain;
    }

    private static void CreateSea(Transform parent)
    {
        GameObject sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
        sea.name = "Ocean_Visual_Surface";
        sea.transform.SetParent(parent);
        sea.transform.position = new Vector3(0f, SeaLevel, 0f);
        sea.transform.localScale = new Vector3(30f, 1f, 30f);
        Collider collider = sea.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);

        GameObject volume = new GameObject("Ocean_Swimming_Volume");
        volume.transform.SetParent(parent);
        volume.transform.position = new Vector3(0f, SeaLevel, 0f);
        WaterVolume water = volume.AddComponent<WaterVolume>();
        water.Configure(SeaLevel, new Vector3(500f, 14f, 500f));
    }

    private static void CreateUnderwaterMarkers(Transform parent)
    {
        GameObject root = new GameObject("Underwater_Exploration_References");
        root.transform.SetParent(parent);
        Vector3[] locations =
        {
            new Vector3(112f, -4f, 28f),
            new Vector3(-108f, -4f, -35f),
            new Vector3(35f, -4f, 112f)
        };
        string[] names = { "Underwater_Coral_Reference", "Underwater_Wreck_Reference", "Underwater_Cave_Reference" };
        for (int i = 0; i < locations.Length; i++)
        {
            GameObject marker = new GameObject(names[i]);
            marker.transform.SetParent(root.transform);
            marker.transform.position = locations[i];
        }
    }

    private static void CreateUnderwaterResources(Transform parent)
    {
        GameObject root = new GameObject("Underwater_Resources_Blockout");
        root.transform.SetParent(parent);

        // Коралловые узлы дают металл как условный редкий подводный ресурс.
        Vector3[] coralPositions =
        {
            new Vector3(105f, -5.2f, 22f), new Vector3(116f, -5.4f, 34f),
            new Vector3(96f, -5.1f, 39f), new Vector3(88f, -5.3f, 18f),
            new Vector3(120f, -5.5f, 12f)
        };
        for (int i = 0; i < coralPositions.Length; i++)
        {
            GameObject coral = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            coral.name = "Coral_Metal_Resource_Node";
            coral.transform.SetParent(root.transform);
            coral.transform.position = coralPositions[i];
            coral.transform.localScale = new Vector3(1.5f, 1.1f, 1.5f);
            ResourceNode node = coral.AddComponent<ResourceNode>();
            EnsureNetworkResourceObject(coral);
            SerializedObject data = new SerializedObject(node);
            data.FindProperty("resourceType").enumValueIndex = (int)ResourceNode.ResourceType.Metal;
            data.FindProperty("amountRemaining").intValue = 8;
            data.FindProperty("amountPerHit").intValue = 1;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        // Обломки затонувшего судна и контейнеры — ориентир для будущей системы лута.
        GameObject wreck = new GameObject("Sunken_Wreck_Blockout");
        wreck.transform.SetParent(root.transform);
        wreck.transform.position = new Vector3(-108f, -5.8f, -35f);
        GameObject hull = GameObject.CreatePrimitive(PrimitiveType.Cube);
        hull.name = "Wreck_Hull";
        hull.transform.SetParent(wreck.transform);
        hull.transform.localPosition = Vector3.zero;
        hull.transform.localRotation = Quaternion.Euler(0f, 18f, 12f);
        hull.transform.localScale = new Vector3(13f, 2.2f, 4f);
        for (int i = 0; i < 3; i++)
        {
            GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "Sunken_Supply_Crate_Reference";
            crate.transform.SetParent(wreck.transform);
            crate.transform.localPosition = new Vector3(-3.5f + i * 3f, 1.5f, 2.2f);
            crate.transform.localScale = new Vector3(1.5f, 1.2f, 1.5f);
            crate.AddComponent<UnderwaterLootCrate>();
        }

        // Подводная каменная гряда с обычными узлами камня.
        for (int i = 0; i < 6; i++)
        {
            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = "Underwater_Stone_Node";
            rock.transform.SetParent(root.transform);
            rock.transform.position = new Vector3(35f + (i % 3) * 4f, -5.6f, 112f + (i / 3) * 4f);
            rock.transform.localScale = new Vector3(2f, 1.2f, 1.7f);
            ResourceNode node = rock.AddComponent<ResourceNode>();
            EnsureNetworkResourceObject(rock);
            SerializedObject data = new SerializedObject(node);
            data.FindProperty("resourceType").enumValueIndex = (int)ResourceNode.ResourceType.Stone;
            data.FindProperty("amountRemaining").intValue = 12;
            data.FindProperty("amountPerHit").intValue = 2;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }


    // Подводные точки интереса и ресурсы для кирки/топора.
    private static void CreateUnderwaterSites(Transform parent)
    {
        GameObject sites = new GameObject("Underwater_Exploration_Sites");
        sites.transform.SetParent(parent);

        Vector3 coralCenter = new Vector3(112f, 0.45f, 28f);
        GameObject coralSite = new GameObject("Coral_Garden_POI");
        coralSite.transform.SetParent(sites.transform);
        coralSite.transform.position = coralCenter;
        for (int i = 0; i < 7; i++)
        {
            float angle = i * Mathf.PI * 2f / 7f;
            Vector3 offset = new Vector3(Mathf.Cos(angle) * 3.2f, 0f, Mathf.Sin(angle) * 3.2f);
            GameObject coral = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            coral.name = "Coral_Resource_Node";
            coral.transform.SetParent(coralSite.transform);
            coral.transform.position = coralCenter + offset + Vector3.up * Random.Range(0.2f, 0.8f);
            coral.transform.localScale = new Vector3(1.1f, Random.Range(1.1f, 2f), 1.1f);
            ConfigureUnderwaterNode(coral, ResourceNode.ResourceType.Scrap, Random.Range(4, 9), 1);
        }

        Vector3 wreckCenter = new Vector3(-108f, 0.35f, -35f);
        GameObject wreck = new GameObject("Sunken_Wreck_POI");
        wreck.transform.SetParent(sites.transform);
        wreck.transform.position = wreckCenter;
        for (int i = 0; i < 5; i++)
        {
            GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "Wreck_Salvage_Crate";
            crate.transform.SetParent(wreck.transform);
            crate.transform.position = wreckCenter + new Vector3((i - 2) * 1.8f, Random.Range(0.1f, 0.8f), Random.Range(-1.5f, 1.5f));
            crate.transform.rotation = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(0f, 360f), Random.Range(-12f, 12f));
            crate.transform.localScale = new Vector3(1.3f, 0.9f, 1.1f);
            ConfigureUnderwaterNode(crate, i % 2 == 0 ? ResourceNode.ResourceType.Metal : ResourceNode.ResourceType.Scrap, Random.Range(5, 12), 1);
        }

        Vector3 caveCenter = new Vector3(35f, 0.4f, 112f);
        GameObject cave = new GameObject("Underwater_Cave_Resources_POI");
        cave.transform.SetParent(sites.transform);
        cave.transform.position = caveCenter;
        for (int i = 0; i < 4; i++)
        {
            GameObject ore = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ore.name = "Underwater_Metal_Ore_Node";
            ore.transform.SetParent(cave.transform);
            ore.transform.position = caveCenter + new Vector3((i - 1.5f) * 2.2f, Random.Range(0f, 0.5f), (i % 2) * 1.8f);
            ore.transform.localScale = new Vector3(1.4f, 1.1f, 1.3f);
            ConfigureUnderwaterNode(ore, ResourceNode.ResourceType.Metal, Random.Range(8, 15), 2);
        }
    }

    private static void EnsureNetworkResourceObject(GameObject target)
    {
        // Scene NetworkObjects must be independent roots, not nested beneath a plain grouping object.
        if (target.transform.parent != null)
            target.transform.SetParent(null, true);
        if (target.GetComponent<NetworkObject>() == null)
            target.AddComponent<NetworkObject>();
    }

    private static void ConfigureUnderwaterNode(GameObject target, ResourceNode.ResourceType type, int amount, int perHit)
    {
        ResourceNode node = target.AddComponent<ResourceNode>();
        EnsureNetworkResourceObject(target);
        SerializedObject serialized = new SerializedObject(node);
        serialized.FindProperty("resourceType").enumValueIndex = (int)type;
        serialized.FindProperty("amountRemaining").intValue = amount;
        serialized.FindProperty("amountPerHit").intValue = perHit;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateRoad(Transform parent, Terrain terrain)
    {
        Vector3[] points =
        {
            new Vector3(-105f, 0f, -75f),
            new Vector3(-55f, 0f, -35f),
            new Vector3(-5f, 0f, 0f),
            new Vector3(42f, 0f, 35f),
            new Vector3(96f, 0f, 78f)
        };

        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector3 start = SampleTerrain(terrain, points[i]);
            Vector3 end = SampleTerrain(terrain, points[i + 1]);
            Vector3 midpoint = (start + end) * 0.5f;
            Vector3 direction = end - start;
            GameObject road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "Road_Segment_" + (i + 1);
            road.transform.SetParent(parent);
            road.transform.position = midpoint + Vector3.up * 0.12f;
            road.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            road.transform.localScale = new Vector3(6f, 0.22f, direction.magnitude + 1f);
        }
    }

    private static void CreateForest(Transform parent, Terrain terrain)
    {
        for (int i = 0; i < 95; i++)
        {
            Vector3 position = new Vector3(Random.Range(-108f, 108f), 0f, Random.Range(-108f, 108f));
            if (Mathf.Abs(position.x) < 14f && Mathf.Abs(position.z) < 14f) continue;
            if (DistanceToRoad(position) < 10f) continue;
            position = SampleTerrain(terrain, position);
            if (position.y < SeaLevel + 1.5f) continue;

            float scale = Random.Range(0.75f, 1.45f);
            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Pine_Trunk_Blockout";
            trunk.transform.SetParent(parent);
            trunk.transform.position = position + Vector3.up * (2f * scale);
            trunk.transform.localScale = new Vector3(0.45f * scale, 2f * scale, 0.45f * scale);

            GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "Pine_Crown_Blockout";
            crown.transform.SetParent(parent);
            crown.transform.position = position + Vector3.up * (4.1f * scale);
            crown.transform.localScale = new Vector3(2.2f * scale, 3f * scale, 2.2f * scale);
        }
    }

    private static void CreateResourceRocks(Transform parent, Terrain terrain)
    {
        for (int i = 0; i < 32; i++)
        {
            Vector3 position = new Vector3(Random.Range(-105f, 105f), 0f, Random.Range(-105f, 105f));
            if (DistanceToRoad(position) < 7f) continue;
            position = SampleTerrain(terrain, position);
            if (position.y < SeaLevel + 2f) continue;

            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = "Stone_Resource_Node";
            rock.transform.SetParent(parent);
            rock.transform.position = position + Vector3.up * 0.8f;
            rock.transform.rotation = Random.rotation;
            rock.transform.localScale = new Vector3(Random.Range(1.1f, 2f), Random.Range(0.8f, 1.4f), Random.Range(1f, 1.8f));
            ResourceNode node = rock.AddComponent<ResourceNode>();
            EnsureNetworkResourceObject(rock);
            SerializedObject serialized = new SerializedObject(node);
            serialized.FindProperty("resourceType").enumValueIndex = (int)ResourceNode.ResourceType.Stone;
            serialized.FindProperty("amountRemaining").intValue = Random.Range(18, 36);
            serialized.FindProperty("amountPerHit").intValue = 2;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void CreateBarrels(Transform parent, Terrain terrain)
    {
        Vector3[] points =
        {
            new Vector3(-105f, 0f, -75f), new Vector3(-55f, 0f, -35f),
            new Vector3(-5f, 0f, 0f), new Vector3(42f, 0f, 35f)
        };
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 position = SampleTerrain(terrain, points[i]) + Vector3.right * (i % 2 == 0 ? 5f : -5f);
            GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            barrel.name = "Scrap_Barrel";
            barrel.transform.SetParent(parent);
            barrel.transform.position = position + Vector3.up * 0.8f;
            barrel.transform.localScale = new Vector3(0.75f, 0.8f, 0.75f);
            barrel.AddComponent<ScrapBarrel>();
            EnsureNetworkResourceObject(barrel);
        }
    }


    private static void CreateCaveEntrance(Transform parent, Terrain terrain)
    {
        Vector3 center = SampleTerrain(terrain, new Vector3(78f, 0f, -48f));
        GameObject cave = new GameObject("Cave_Entrance_POI");
        cave.transform.SetParent(parent);
        cave.transform.position = center;

        GameObject darkness = GameObject.CreatePrimitive(PrimitiveType.Cube);
        darkness.name = "Cave_Dark_Opening";
        darkness.transform.SetParent(cave.transform);
        darkness.transform.localPosition = new Vector3(0f, 2.4f, 0f);
        darkness.transform.localScale = new Vector3(7f, 4.8f, 0.6f);

        for (int i = 0; i < 7; i++)
        {
            float angle = Mathf.Lerp(-75f, 75f, i / 6f);
            float radians = angle * Mathf.Deg2Rad;
            GameObject boulder = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            boulder.name = "Cave_Rock_Frame";
            boulder.transform.SetParent(cave.transform);
            boulder.transform.localPosition = new Vector3(Mathf.Sin(radians) * 5f, 1.2f + Mathf.Cos(radians) * 3f, 0.25f);
            boulder.transform.localScale = new Vector3(2.2f, 2.8f, 2.1f);
        }

        GameObject marker = new GameObject("POI_Cave_Spawn_Reference");
        marker.transform.SetParent(cave.transform);
        marker.transform.localPosition = new Vector3(0f, 0.2f, -12f);
    }

    private static void CreateRuins(Transform parent, Terrain terrain)
    {
        Vector3 center = SampleTerrain(terrain, new Vector3(-72f, 0f, 68f));
        GameObject ruins = new GameObject("Ancient_Ruins_POI");
        ruins.transform.SetParent(parent);
        ruins.transform.position = center;

        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI * 0.25f;
            Vector3 local = new Vector3(Mathf.Cos(angle) * 9f, 0f, Mathf.Sin(angle) * 9f);
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "Ruins_Broken_Pillar";
            pillar.transform.SetParent(ruins.transform);
            pillar.transform.localPosition = local + Vector3.up * Random.Range(0.7f, 1.5f);
            pillar.transform.localScale = new Vector3(1.1f, Random.Range(0.7f, 1.5f), 1.1f);
        }

        GameObject altar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        altar.name = "Ancient_Altar_Blockout";
        altar.transform.SetParent(ruins.transform);
        altar.transform.localPosition = new Vector3(0f, 0.7f, 0f);
        altar.transform.localScale = new Vector3(3.5f, 1.4f, 3.5f);
    }

    private static void CreateSurvivorCamp(Transform parent, Terrain terrain)
    {
        Vector3 center = SampleTerrain(terrain, new Vector3(-18f, 0f, 82f));
        GameObject camp = new GameObject("Abandoned_Survivor_Camp_POI");
        camp.transform.SetParent(parent);
        camp.transform.position = center;

        for (int i = 0; i < 4; i++)
        {
            GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "Camp_Supply_Crate";
            crate.transform.SetParent(camp.transform);
            crate.transform.localPosition = new Vector3((i % 2) * 2.2f - 1.1f, 0.65f, (i / 2) * 2f - 1f);
            crate.transform.localScale = new Vector3(1.2f, 1.3f, 1.2f);
        }

        GameObject fire = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fire.name = "Camp_Unlit_Fire_Pit";
        fire.transform.SetParent(camp.transform);
        fire.transform.localPosition = new Vector3(0f, 0.25f, -3.5f);
        fire.transform.localScale = new Vector3(1.8f, 0.5f, 1.8f);

        GameObject spawn = new GameObject("POI_Camp_Spawn_Reference");
        spawn.transform.SetParent(camp.transform);
        spawn.transform.localPosition = new Vector3(0f, 0.2f, 5f);
    }

    private static void CreateBiomeMarkers(Transform parent, Terrain terrain)
    {
        CreateBiomeMarker(parent, "Biome_Jungle_Reference", new Vector3(-55f, 0f, -60f), terrain, CreatureSpawnZone.Biome.Jungle, 34f, 7, 30f);
        CreateBiomeMarker(parent, "Biome_Highlands_Reference", new Vector3(15f, 0f, 18f), terrain, CreatureSpawnZone.Biome.Highlands, 30f, 5, 42f);
        CreateBiomeMarker(parent, "Biome_Coast_Reference", new Vector3(102f, 0f, 12f), terrain, CreatureSpawnZone.Biome.Coast, 25f, 4, 50f);
        CreateBiomeMarker(parent, "Biome_Cave_Reference", new Vector3(78f, 0f, -48f), terrain, CreatureSpawnZone.Biome.Cave, 22f, 3, 65f);
    }

    private static void CreateBiomeMarker(Transform parent, string markerName, Vector3 position, Terrain terrain, CreatureSpawnZone.Biome biome, float radius, int population, float respawn)
    {
        GameObject marker = new GameObject(markerName);
        marker.transform.SetParent(parent);
        marker.transform.position = SampleTerrain(terrain, position);
        CreatureSpawnZone spawnZone = marker.AddComponent<CreatureSpawnZone>();
        spawnZone.Configure(biome, radius, population, respawn);
    }

    private static Vector3 SampleTerrain(Terrain terrain, Vector3 worldPosition)
    {
        Vector3 position = worldPosition;
        position.y = terrain.SampleHeight(worldPosition) + terrain.transform.position.y;
        return position;
    }

    private static float DistanceToRoad(Vector3 point)
    {
        Vector3[] centers = { new Vector3(-80f, 0f, -55f), new Vector3(-30f, 0f, -17f), new Vector3(18f, 0f, 17f), new Vector3(69f, 0f, 56f) };
        float best = float.MaxValue;
        for (int i = 0; i < centers.Length; i++)
            best = Mathf.Min(best, Vector2.Distance(new Vector2(point.x, point.z), new Vector2(centers[i].x, centers[i].z)));
        return best;
    }
}
#endif