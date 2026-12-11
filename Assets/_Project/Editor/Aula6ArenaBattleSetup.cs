using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Aula6ArenaBattleSetup
{
    private const string SentinelPrefabPath = "Assets/_Project/Prefabs/Sentinela.prefab";
    private const string BossPrefabPath = "Assets/_Project/Prefabs/Imperador_Rubro.prefab";
    private const string BarrierMaterialPath = "Assets/_Project/Materials/ArenaBarrier_Energy.mat";
    private const string SpikePrefabPath = "Assets/_Project/Prefabs/SpikeMarker_Rubra.prefab";
    private const string CorePrefabPath = "Assets/_Project/Prefabs/Nucleo_Ciano.prefab";
    private const string CoreMaterialPath = "Assets/_Project/Materials/Nucleo_Ciano.mat";
    private const int BarrierSegments = 32;
    private const int SentinelCount = 4;

    [MenuItem("BipRPG/Aula 6/Corrigir Arena_Circular e Criar Batalha")]
    private static void ConfigurarBatalha()
    {
        if (EditorApplication.isPlaying || !EditorSceneManager.GetActiveScene().IsValid())
        {
            Debug.LogError("Abra a cena do jogo e pare o Play Mode antes de configurar a batalha.");
            return;
        }

        GameObject arena = GameObject.Find("Arena_Circular");
        if (arena == null)
        {
            Debug.LogError("Arena_Circular não existe na cena aberta. Monte primeiro o Greybox da Aula 1.");
            return;
        }
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null)
        {
            Debug.LogError("Não encontrei o Bip com a tag Player na cena. Corrija o jogador antes de montar o encontro.");
            return;
        }
        GameObject sentinelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SentinelPrefabPath);
        GameObject bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
        if (sentinelPrefab == null || sentinelPrefab.GetComponent<GuardAI>() == null || sentinelPrefab.GetComponent<Health>() == null)
        {
            Debug.LogError("O prefab Sentinela precisa existir e conter GuardAI e Health. Prepare-o pela Aula 3 antes de configurar a arena.");
            return;
        }
        if (bossPrefab == null || bossPrefab.GetComponent<ImperadorRubroAI>() == null || bossPrefab.GetComponent<Health>() == null)
        {
            Debug.LogError("O prefab Imperador_Rubro precisa existir e conter ImperadorRubroAI e Health. Prepare-o pela Aula 5 antes de configurar a arena.");
            return;
        }

        if (!FlattenArena(arena, out Bounds arenaBounds))
            return;

        int barrierLayer = EnsureLayer("ArenaBarrier");
        int projectileLayer = EnsureLayer("Projectile");
        if (barrierLayer < 0 || projectileLayer < 0)
        {
            Debug.LogError("Não há slots de layer disponíveis para configurar a barreira e os disparos.");
            return;
        }

        Vector3 floorCenter = new Vector3(arenaBounds.center.x, arenaBounds.max.y, arenaBounds.center.z);
        float radius = Mathf.Min(arenaBounds.size.x, arenaBounds.size.z) * 0.5f;
        GameObject centerMarker = EnsureMarker(arena.transform, "ArenaCenter", floorCenter);
        Transform bossSpawn = EnsureMarker(arena.transform, "BossSpawnPoint", floorCenter + Vector3.up * 0.1f).transform;
        GameObject barrier = BuildBarrier(arena.transform, floorCenter, radius, barrierLayer);
        NavMeshSurface surface = EnsureArenaNavMesh(arena, arenaBounds);
        surface.BuildNavMesh();
        Physics.SyncTransforms();
        NavMeshAgent bossPrefabAgent = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath)?.GetComponent<NavMeshAgent>();
        if (!NavMesh.SamplePosition(bossSpawn.position, out NavMeshHit bossSpawnHit, 3f, bossPrefabAgent != null ? bossPrefabAgent.areaMask : NavMesh.AllAreas))
        {
            Debug.LogError("O centro da Arena_Circular não ficou sobre uma NavMesh. Confira o colisor plano e refaça o bake.", arena);
            return;
        }
        bossSpawn.position = bossSpawnHit.position;

        List<GuardAI> guards = GatherArenaSentinels(arenaBounds.center, radius);
        if (guards.Count < SentinelCount && !AddArenaSentinels(guards, arena, floorCenter, radius, SentinelCount))
            return;
        ConfigureArenaSentinels(guards, arenaBounds.center, radius);

        GameObject bossObject = FindOrCreateBoss(bossSpawn);
        if (bossObject == null)
            return;
        ImperadorRubroAI bossAI = bossObject.GetComponent<ImperadorRubroAI>();
        Health bossHealth = bossObject.GetComponent<Health>();
        if (bossAI == null || bossHealth == null)
        {
            Debug.LogError("O prefab do Imperador precisa ter ImperadorRubroAI e Health. Rode antes BipRPG > Aula 5 > Configurar Sentinelas e Imperador_Rubro.", bossObject);
            return;
        }
        BossHUD bossHud = Aula5BossSetup.GarantirHUD();
        Undo.RecordObject(bossAI, "Desbloqueio controlado do chefe");
        Undo.RecordObject(bossHealth, "Bloquear dano ao chefe antes da arena");
        bossAI.hud = bossHud;
        bossAI.spawnPoint = bossSpawn;
        bossAI.SetEncounterUnlocked(false);
        bossHealth.invulnerable = true;
        bossObject.transform.SetPositionAndRotation(bossSpawn.position, bossSpawn.rotation);
        Transform bossVisual = bossObject.transform.Find("Visual_Imperador_Rubro");
        if (bossVisual != null)
        {
            Undo.RecordObject(bossVisual, "Apoiar visual do Imperador Rubro no piso da arena");
            bossAI.AlinharVisualAoPiso(bossSpawn.position.y);
            PrefabUtility.RecordPrefabInstancePropertyModifications(bossVisual);
        }
        EditorUtility.SetDirty(bossAI);
        EditorUtility.SetDirty(bossHealth);
        PrefabUtility.RecordPrefabInstancePropertyModifications(bossAI);
        PrefabUtility.RecordPrefabInstancePropertyModifications(bossHealth);

        ArenaEncounterHUD encounterHud = EnsureArenaHUD();
        ArenaBossEncounter encounter = arena.GetComponent<ArenaBossEncounter>();
        if (encounter == null)
            encounter = Undo.AddComponent<ArenaBossEncounter>(arena);
        Undo.RecordObject(encounter, "Configurar encontro da Arena_Circular");
        encounter.arenaCenter = centerMarker.transform;
        encounter.arenaRadius = radius - 0.7f;
        encounter.entryRadius = Mathf.Max(2f, radius - 1.2f);
        encounter.player = playerObject.transform;
        encounter.sentinels = guards.ToArray();
        encounter.boss = bossAI;
        encounter.barrierRoot = barrier;
        encounter.arenaHud = encounterHud;
        barrier.SetActive(false);
        PrepararPoderesBoss(arena.transform, floorCenter, bossAI, encounter);
        EditorUtility.SetDirty(encounter);
        EditorUtility.SetDirty(bossAI);
        PrefabUtility.RecordPrefabInstancePropertyModifications(encounter);
        PrefabUtility.RecordPrefabInstancePropertyModifications(bossAI);

        AssignProjectileLayer(projectileLayer);
        EditorSceneManager.MarkSceneDirty(arena.scene);
        Selection.activeGameObject = arena;
        Debug.Log($"Arena_Circular nivelada. Barreira montada. {guards.Count} Sentinelas vinculadas; chefe bloqueado até a derrota do último.", arena);
    }

    private static bool FlattenArena(GameObject arena, out Bounds bounds)
    {
        Transform t = arena.transform;
        Undo.RecordObject(t, "Nivelar Arena_Circular");
        Vector3 euler = t.eulerAngles;
        t.rotation = Quaternion.Euler(0f, euler.y, 0f);

        MeshFilter mesh = arena.GetComponent<MeshFilter>();
        Renderer renderer = arena.GetComponent<Renderer>();
        if (mesh == null || mesh.sharedMesh == null || renderer == null)
        {
            Debug.LogError("Arena_Circular precisa ter um MeshFilter e Renderer no objeto raiz para alinhar o piso.", arena);
            bounds = default;
            return false;
        }

        Collider patioFloor = GameObject.Find("Chao_Forja")?.GetComponent<Collider>();
        Collider plazaFloor = GameObject.Find("Praca_Central")?.GetComponent<Collider>();
        float targetTop = patioFloor != null ? patioFloor.bounds.max.y : plazaFloor != null ? plazaFloor.bounds.max.y : renderer.bounds.max.y;
        Bounds local = mesh.sharedMesh.bounds;
        float worldTopOffset = local.max.y * t.lossyScale.y;
        Vector3 position = t.position;
        position.y = targetTop - worldTopOffset;
        t.position = position;

        CapsuleCollider capsule = arena.GetComponent<CapsuleCollider>();
        if (capsule != null)
            Undo.DestroyObjectImmediate(capsule);
        MeshCollider meshCollider = arena.GetComponent<MeshCollider>();
        if (meshCollider == null)
            meshCollider = Undo.AddComponent<MeshCollider>(arena);
        Undo.RecordObject(meshCollider, "Ajustar colisor da Arena_Circular");
        meshCollider.sharedMesh = mesh.sharedMesh;
        meshCollider.convex = false;
        meshCollider.enabled = true;
        EditorUtility.SetDirty(meshCollider);

        Physics.SyncTransforms();
        bounds = meshCollider.bounds;
        return bounds.size.x > 2f && bounds.size.z > 2f;
    }

    private static GameObject BuildBarrier(Transform arena, Vector3 floorCenter, float radius, int layer)
    {
        ArenaBarrierEffect existingEffect = Object.FindAnyObjectByType<ArenaBarrierEffect>(FindObjectsInactive.Include);
        GameObject root = existingEffect != null ? existingEffect.gameObject : GameObject.Find("Arena_Circular_Barrier");
        if (root == null)
        {
            root = new GameObject("Arena_Circular_Barrier");
            Undo.RegisterCreatedObjectUndo(root, "Criar barreira da arena");
        }
        if (root.transform.parent != null)
            Undo.SetTransformParent(root.transform, null, "Manter barreira com escala mundial");
        if (root.GetComponent<ArenaBarrierEffect>() == null)
            Undo.AddComponent<ArenaBarrierEffect>(root);
        Material material = EnsureBarrierMaterial();
        float wallHeight = 4.2f;
        float thickness = 0.35f;
        float ringRadius = Mathf.Max(2f, radius - thickness * 0.7f);
        float segmentLength = 2f * Mathf.PI * ringRadius / BarrierSegments;
        for (int i = 0; i < BarrierSegments; i++)
        {
            string segmentName = $"EnergyBarrier_{i + 1:00}";
            Transform existing = root.transform.Find(segmentName);
            GameObject segment = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (existing == null)
            {
                segment.name = segmentName;
                Undo.RegisterCreatedObjectUndo(segment, "Criar segmento da barreira");
                Undo.SetTransformParent(segment.transform, root.transform, "Adicionar segmento à barreira");
            }
            Undo.RecordObject(segment.transform, "Posicionar barreira da arena");
            float angle = (i / (float)BarrierSegments) * Mathf.PI * 2f;
            Vector3 radial = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            segment.transform.SetPositionAndRotation(
                floorCenter + radial * ringRadius + Vector3.up * (wallHeight * 0.5f),
                Quaternion.LookRotation(new Vector3(radial.z, 0f, -radial.x), Vector3.up));
            segment.transform.localScale = new Vector3(thickness, wallHeight, segmentLength + 0.08f);
            segment.layer = layer;
            Renderer segmentRenderer = segment.GetComponent<Renderer>();
            segmentRenderer.sharedMaterial = material;
            segmentRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            segmentRenderer.receiveShadows = false;
            BoxCollider box = segment.GetComponent<BoxCollider>();
            if (box == null)
                box = Undo.AddComponent<BoxCollider>(segment);
            box.isTrigger = false;
            NavMeshObstacle obstacle = segment.GetComponent<NavMeshObstacle>();
            if (obstacle == null)
                obstacle = Undo.AddComponent<NavMeshObstacle>(segment);
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
            obstacle.size = Vector3.one;
            EditorUtility.SetDirty(segment);
        }
        BuildBossSeal(root.transform, floorCenter, layer, material);
        root.SetActive(false);
        return root;
    }

    private static void BuildBossSeal(Transform root, Vector3 floorCenter, int layer, Material material)
    {
        const int segments = 8;
        const float sealRadius = 3.8f;
        const float sealHeight = 2.8f;
        float segmentLength = 2f * Mathf.PI * sealRadius / segments;
        for (int i = 0; i < segments; i++)
        {
            string segmentName = $"BossSeal_{i + 1:00}";
            Transform existing = root.Find(segmentName);
            GameObject segment = existing != null ? existing.gameObject : GameObject.CreatePrimitive(PrimitiveType.Cube);
            if (existing == null)
            {
                segment.name = segmentName;
                Undo.RegisterCreatedObjectUndo(segment, "Criar selo físico do Boss");
                Undo.SetTransformParent(segment.transform, root, "Adicionar selo à barreira da arena");
            }
            float angle = (i / (float)segments) * Mathf.PI * 2f;
            Vector3 radial = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            Undo.RecordObject(segment.transform, "Posicionar selo do Imperador");
            segment.transform.SetPositionAndRotation(
                floorCenter + Vector3.up * (sealHeight * 0.5f) + radial * sealRadius,
                Quaternion.LookRotation(new Vector3(radial.z, 0f, -radial.x), Vector3.up));
            segment.transform.localScale = new Vector3(0.28f, sealHeight, segmentLength + 0.1f);
            segment.layer = layer;
            Renderer renderer = segment.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            BoxCollider box = segment.GetComponent<BoxCollider>();
            if (box == null) box = Undo.AddComponent<BoxCollider>(segment);
            box.isTrigger = false;
            NavMeshObstacle obstacle = segment.GetComponent<NavMeshObstacle>();
            if (obstacle == null) obstacle = Undo.AddComponent<NavMeshObstacle>(segment);
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
            obstacle.size = Vector3.one;
        }
    }

    private static Material EnsureBarrierMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(BarrierMaterialPath);
        if (material != null)
            return material;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (shader == null)
            return null;
        material = new Material(shader) { name = "ArenaBarrier_Energy" };
        Color cyan = new Color(0.12f, 0.8f, 1f, 0.28f);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", cyan);
        if (material.HasProperty("_Color")) material.SetColor("_Color", cyan);
        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
        if (material.HasProperty("_SrcBlend")) material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (material.HasProperty("_DstBlend")) material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
        material.SetOverrideTag("RenderType", "Transparent");
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (material.HasProperty("_Mode"))
        {
            material.SetFloat("_Mode", 3f);
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        }
        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(0.08f, 0.72f, 1f) * 1.25f);
        }
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        AssetDatabase.CreateAsset(material, BarrierMaterialPath);
        return material;
    }

    private static NavMeshSurface EnsureArenaNavMesh(GameObject arena, Bounds bounds)
    {
        GameObject root = GameObject.Find("NavMesh_BossArena");
        if (root == null)
        {
            root = new GameObject("NavMesh_BossArena");
            Undo.RegisterCreatedObjectUndo(root, "Criar NavMesh da arena");
        }
        NavMeshSurface surface = root.GetComponent<NavMeshSurface>();
        if (surface == null)
            surface = Undo.AddComponent<NavMeshSurface>(root);
        Undo.RecordObject(surface, "Configurar NavMesh da Arena_Circular");
        surface.collectObjects = CollectObjects.Volume;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = 1 << LayerMask.NameToLayer("Default");
        surface.agentTypeID = NavMesh.GetSettingsByIndex(0).agentTypeID;
        surface.center = bounds.center;
        surface.size = new Vector3(bounds.size.x + 2f, 8f, bounds.size.z + 2f);
        root.transform.position = Vector3.zero;
        EditorUtility.SetDirty(surface);
        return surface;
    }

    private static List<GuardAI> GatherArenaSentinels(Vector3 center, float radius)
    {
        List<GuardAI> guards = new List<GuardAI>();
        foreach (GuardAI guard in Object.FindObjectsByType<GuardAI>(FindObjectsInactive.Exclude))
        {
            Vector2 offset = new Vector2(guard.transform.position.x - center.x, guard.transform.position.z - center.z);
            if (offset.sqrMagnitude <= radius * radius && guard.GetComponent<Health>() != null && !guards.Contains(guard))
                guards.Add(guard);
        }
        return guards;
    }

    private static bool AddArenaSentinels(List<GuardAI> guards, GameObject arena, Vector3 floorCenter, float radius, int targetCount)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SentinelPrefabPath);
        if (prefab == null)
        {
            Debug.LogError("Sentinela.prefab não existe; crie o prefab pela Aula 3 antes de montar o encontro.");
            return false;
        }
        NavMeshAgent prefabAgent = prefab.GetComponent<NavMeshAgent>();
        int areaMask = prefabAgent != null ? prefabAgent.areaMask : NavMesh.AllAreas;
        float spawnRadius = Mathf.Max(2f, radius * 0.53f);
        int created = 0;
        for (int i = 0; i < targetCount && guards.Count < targetCount; i++)
        {
            string name = $"Arena_Sentinela_{i + 1:00}";
            GameObject existing = GameObject.Find(name);
            if (existing != null)
            {
                GuardAI existingAI = existing.GetComponent<GuardAI>();
                if (existingAI != null && !guards.Contains(existingAI)) guards.Add(existingAI);
                continue;
            }

            float angle = (i / (float)targetCount) * Mathf.PI * 2f + Mathf.PI * 0.25f;
            Vector3 desired = floorCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * spawnRadius;
            if (!NavMesh.SamplePosition(desired, out NavMeshHit hit, 4f, areaMask))
            {
                Debug.LogError($"Não há NavMesh próxima do ponto fixo de {name}. Confira o bake da Arena_Circular.");
                return false;
            }
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, arena.scene) as GameObject;
            if (instance == null)
                return false;
            Undo.RegisterCreatedObjectUndo(instance, "Criar Sentinela da Arena");
            instance.name = name;
            instance.transform.SetPositionAndRotation(hit.position, Quaternion.Euler(0f, i * 90f, 0f));
            GuardAI ai = instance.GetComponent<GuardAI>();
            if (ai == null || instance.GetComponent<Health>() == null)
            {
                Debug.LogError("Sentinela.prefab precisa incluir GuardAI e Health.", instance);
                return false;
            }
            ai.waypoints = null;
            GameObject marker = EnsureMarker(arena.transform, $"Arena_SpawnPoint_{i + 1:00}", hit.position);
            ai.spawnPoint = marker.transform;
            guards.Add(ai);
            created++;
        }
        Debug.Log($"Sentinelas fixas da arena vinculadas/criadas: {guards.Count} total, {created} novos.");
        return guards.Count >= targetCount;
    }

    private static void ConfigureArenaSentinels(List<GuardAI> guards, Vector3 center, float radius)
    {
        Bounds bounds = new Bounds(center, new Vector3(radius * 2f, 8f, radius * 2f));
        foreach (GuardAI guard in guards)
        {
            if (guard == null) continue;
            Undo.RecordObject(guard, "Configurar Sentinela da Arena");
            guard.limitToPatrolArea = true;
            guard.patrolBounds = bounds;
            guard.arenaPadding = 1.25f;
            guard.viewDistance = Mathf.Max(18f, guard.viewDistance);
            guard.viewAngle = Mathf.Max(220f, guard.viewAngle);
            guard.destinationUpdateInterval = Mathf.Min(0.22f, guard.destinationUpdateInterval);
            guard.memoryDuration = Mathf.Max(8f, guard.memoryDuration);
            guard.chaseSpeed = Mathf.Clamp(guard.chaseSpeed, 4f, 5.4f);
            guard.obstacleMask = 1 << LayerMask.NameToLayer("Default");
            EditorUtility.SetDirty(guard);
            PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
        }
    }

    private static GameObject FindOrCreateBoss(Transform spawn)
    {
        ImperadorRubroAI existingAI = Object.FindAnyObjectByType<ImperadorRubroAI>(FindObjectsInactive.Include);
        GameObject boss = existingAI != null ? existingAI.gameObject : null;
        if (boss == null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
            if (prefab == null)
            {
                Debug.LogError("Imperador_Rubro.prefab não encontrado. Rode antes o menu da Aula 5.");
                return null;
            }
            boss = PrefabUtility.InstantiatePrefab(prefab, EditorSceneManager.GetActiveScene()) as GameObject;
            if (boss == null) return null;
            Undo.RegisterCreatedObjectUndo(boss, "Adicionar Imperador_Rubro à cena");
            boss.name = "Imperador_Rubro";
        }
        Undo.RecordObject(boss.transform, "Posicionar Imperador_Rubro na arena");
        boss.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
        return boss;
    }

    private static ArenaEncounterHUD EnsureArenaHUD()
    {
        ArenaEncounterHUD existing = Object.FindAnyObjectByType<ArenaEncounterHUD>(FindObjectsInactive.Include);
        if (existing != null) return existing;
        GameObject root = new GameObject("ArenaEncounterHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup), typeof(ArenaEncounterHUD));
        Undo.RegisterCreatedObjectUndo(root, "Criar interface do encontro da arena");
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        CanvasGroup group = root.GetComponent<CanvasGroup>();
        ArenaEncounterHUD hud = root.GetComponent<ArenaEncounterHUD>();
        hud.canvasGroup = group;
        GameObject panel = new GameObject("StatusPanel", typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(panel, "Criar painel de status da arena");
        Undo.SetTransformParent(panel.transform, root.transform, "Adicionar painel ao HUD da arena");
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 1f);
        panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -160f);
        panelRect.sizeDelta = new Vector2(820f, 112f);
        panel.GetComponent<Image>().color = new Color(0.02f, 0.08f, 0.12f, 0.86f);
        hud.messageLabel = MakeLabel(panel.transform, "EncounterMessage", 23, new Vector2(0f, -14f), new Vector2(790f, 45f), Color.white);
        hud.countLabel = MakeLabel(panel.transform, "SentinelCount", 18, new Vector2(0f, -62f), new Vector2(790f, 30f), new Color(0.37f, 0.88f, 1f));
        root.SetActive(false);
        return hud;
    }

    private static void PrepararPoderesBoss(Transform arena, Vector3 floorCenter, ImperadorRubroAI boss, ArenaBossEncounter encounter)
    {
        Transform[] points = new Transform[2];
        points[0] = EnsureMarker(arena, "BossSummonPoint_A", floorCenter + new Vector3(-6f, 0f, 0f)).transform;
        points[1] = EnsureMarker(arena, "BossSummonPoint_B", floorCenter + new Vector3(6f, 0f, 0f)).transform;
        boss.summonPoints = points;
        boss.sentinelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SentinelPrefabPath);
        boss.spikeMarkerPrefab = GarantirPrefabEspinhos();
        boss.corePrefab = GarantirPrefabNucleo();
        boss.arenaEncounter = encounter;
        boss.wakeUp = false;
        boss.encounterUnlocked = false;
        boss.movementSpeed = 3.5f;
        boss.acceleration = 6f;
        boss.shieldRange = 4f;
        boss.shieldDamage = 20;
        boss.shieldHitDelay = 0.6f;
        boss.chargeRange = 10f;
        boss.chargeSpeed = 14f;
        boss.chargeCooldown = 6f;
        boss.chargeDamage = 30;
        boss.chargeDuration = 1.8f;
        boss.recoverDuration = 1.5f;
        boss.stunDuration = 3f;
        boss.spikeCooldown = 8f;
        boss.spikeRadius = 4f;
        boss.spikeDamage = 15;
        boss.phaseTwoHealth = 0.5f;
        boss.awakenTrigger = "Awaken";
        boss.shieldTrigger = "Strike";
        boss.chargeTrigger = "Charge";
        boss.stunTrigger = "Stunned";
        boss.roarTrigger = "Roar";
        boss.spikeTrigger = "Slam";
        boss.summonTrigger = "Summon";
        boss.deathTrigger = "Death";
    }

    private static SpikeMarker GarantirPrefabEspinhos()
    {
        SpikeMarker prefab = AssetDatabase.LoadAssetAtPath<SpikeMarker>(SpikePrefabPath);
        if (prefab != null) return prefab;
        GameObject marker = new GameObject("SpikeMarker_Rubra");
        marker.AddComponent<SpikeMarker>();
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(marker, SpikePrefabPath);
        Object.DestroyImmediate(marker);
        return saved != null ? saved.GetComponent<SpikeMarker>() : null;
    }

    private static GameObject GarantirPrefabNucleo()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(CorePrefabPath);
        if (existing != null) return existing;
        Material material = AssetDatabase.LoadAssetAtPath<Material>(CoreMaterialPath);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) return null;
            material = new Material(shader) { name = "Nucleo_Ciano" };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", new Color(0.08f, 0.85f, 1f));
            if (material.HasProperty("_Color")) material.SetColor("_Color", new Color(0.08f, 0.85f, 1f));
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", new Color(0.04f, 0.7f, 1f) * 2f);
            }
            AssetDatabase.CreateAsset(material, CoreMaterialPath);
        }
        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "Nucleo_Ciano";
        core.transform.localScale = Vector3.one * 0.55f;
        Collider collider = core.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
        core.GetComponent<Renderer>().sharedMaterial = material;
        GameObject savedCore = PrefabUtility.SaveAsPrefabAsset(core, CorePrefabPath);
        Object.DestroyImmediate(core);
        return savedCore;
    }

    private static Text MakeLabel(Transform parent, string name, int size, Vector2 offset, Vector2 dimensions, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        Undo.RegisterCreatedObjectUndo(go, "Criar texto do HUD da arena");
        Undo.SetTransformParent(go.transform, parent, "Adicionar texto ao HUD da arena");
        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.raycastTarget = false;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = offset;
        rect.sizeDelta = dimensions;
        return text;
    }

    private static GameObject EnsureMarker(Transform parent, string name, Vector3 worldPosition)
    {
        Transform marker = parent.Find(name);
        GameObject result = marker != null ? marker.gameObject : new GameObject(name);
        if (marker == null)
        {
            Undo.RegisterCreatedObjectUndo(result, "Criar ponto " + name);
            Undo.SetTransformParent(result.transform, parent, "Vincular ponto à Arena_Circular");
        }
        Undo.RecordObject(result.transform, "Posicionar " + name);
        result.transform.position = worldPosition;
        return result;
    }

    private static int EnsureLayer(string layerName)
    {
        int current = LayerMask.NameToLayer(layerName);
        if (current >= 0) return current;
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets.Length == 0) return -1;
        SerializedObject tagManager = new SerializedObject(assets[0]);
        SerializedProperty layers = tagManager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty element = layers.GetArrayElementAtIndex(i);
            if (!string.IsNullOrEmpty(element.stringValue)) continue;
            element.stringValue = layerName;
            tagManager.ApplyModifiedProperties();
            return i;
        }
        return -1;
    }

    private static void AssignProjectileLayer(int layer)
    {
        string[] paths = { "Assets/_Project/Prefabs/LightPulse.prefab", "Assets/_Project/Prefabs/BossProjectile.prefab" };
        foreach (string path in paths)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            SetLayer(contents.transform, layer);
            PrefabUtility.SaveAsPrefabAsset(contents, path);
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static void SetLayer(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        foreach (Transform child in root) SetLayer(child, layer);
    }
}
