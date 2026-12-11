using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEditorInternal;

public static class Aula5BossSetup
{
    private const string BossModelPath = "Assets/_Project/Art/Characters/Imperador_Rubro.glb";
    private const string BossPrefabPath = "Assets/_Project/Prefabs/Imperador_Rubro.prefab";
    private const string ProjectilePrefabPath = "Assets/_Project/Prefabs/BossProjectile.prefab";
    private const string ProjectileMaterialPath = "Assets/_Project/Materials/BossProjectile_Rubra.mat";

    [MenuItem("BipRPG/Aula 5/Configurar Sentinelas e Imperador_Rubro")]
    [MenuItem("BipRPG/Aula 5/Criar batalha com Imperador_Rubro")]
    private static void ConfigurarEncontro()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Pare o Play Mode antes de configurar o Imperador_Rubro.");
            return;
        }

        if (GameObject.Find("Zona2_Patio") != null)
            Aula3Setup.AuditarECorrigirSentinelas();
        ConfigurarPrefabSentinela();

        GameObject arena = EncontrarArena();
        if (arena == null)
        {
            Debug.LogError("Não encontrei Arena_Circular, Zona2_Patio ou Praca_Central para definir o encontro do chefe.");
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogError("Bip/Player não encontrado na cena aberta.");
            return;
        }

        BossProjectile projectilePrefab = CriarPrefabDeEnergia();
        if (projectilePrefab == null)
        {
            Debug.LogError("Não foi possível preparar o terceiro ataque do Imperador_Rubro.");
            return;
        }
        GameObject prefab = GarantirPrefabBoss(projectilePrefab);
        if (prefab == null)
            return;

        Transform spawnPoint = GarantirBossSpawnPoint(arena);
        if (spawnPoint == null)
            return;

        NavMeshSurface bossSurface = PrepararNavMeshBoss(arena);
        bossSurface?.BuildNavMesh();
        Physics.SyncTransforms();
        if (!NavMesh.SamplePosition(spawnPoint.position, out NavMeshHit spawnHit, 3f, NavMesh.AllAreas))
        {
            Debug.LogError("BossSpawnPoint não está sobre uma NavMesh. Confira a área e refaça o bake.", spawnPoint);
            return;
        }
        NavMeshBuildSettings bossSettings = NavMesh.GetSettingsByIndex(0);
        if (!SpawnEstaLivre(spawnHit.position, bossSettings.agentRadius, bossSettings.agentHeight))
        {
            Debug.LogError("BossSpawnPoint está bloqueado por uma parede ou objeto sólido. Mova o ponto para um trecho livre da arena.", spawnPoint);
            return;
        }

        Undo.RecordObject(spawnPoint, "Validar posição do BossSpawnPoint na NavMesh");
        spawnPoint.position = spawnHit.position;
        GameObject boss = GameObject.Find("Imperador_Rubro");
        if (boss == null)
            boss = Object.FindAnyObjectByType<ImperadorRubroAI>(FindObjectsInactive.Include)?.gameObject;
        if (boss == null)
        {
            boss = PrefabUtility.InstantiatePrefab(prefab, SceneManager.GetActiveScene()) as GameObject;
            if (boss == null)
                boss = Object.Instantiate(prefab);
            Undo.RegisterCreatedObjectUndo(boss, "Adicionar Imperador_Rubro à cena");
            boss.transform.SetPositionAndRotation(spawnHit.position, Quaternion.identity);
        }
        else if (!boss.activeSelf)
        {
            Undo.RecordObject(boss, "Reativar chefe para preparar o encontro");
            boss.SetActive(true);
        }

        BossHUD hud = GarantirHUD();
        ConfigurarBossDaCena(boss, spawnPoint, hud, projectilePrefab);
        ImperadorRubroAI bossAI = boss.GetComponent<ImperadorRubroAI>();
        Transform bossVisual = boss.transform.Find("Visual_Imperador_Rubro");
        if (bossAI != null && bossVisual != null)
        {
            Undo.RecordObject(bossVisual, "Apoiar visual do Imperador Rubro no piso");
            bossAI.AlinharVisualAoPiso(spawnHit.position.y);
            PrefabUtility.RecordPrefabInstancePropertyModifications(bossVisual);
        }
        ConfigurarSentinelasDaCena();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = boss;
        Debug.Log("Aula 5 preparada: spawn fixo validado na NavMesh, Sentinelas e Boss configurados. Salve a cena antes do Play.");
    }

    private static void ConfigurarPrefabSentinela()
    {
        const string path = "Assets/_Project/Prefabs/Sentinela.prefab";
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(path))
            return;

        GameObject contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            GuardAI guard = contents.GetComponent<GuardAI>();
            NavMeshAgent agent = contents.GetComponent<NavMeshAgent>();
            if (guard == null || agent == null)
                return;
            ConfigurarAgenteSentinela(agent);
            ConfigurarGuardAI(guard);
            PrefabUtility.SaveAsPrefabAsset(contents, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static void ConfigurarSentinelasDaCena()
    {
        foreach (GuardAI guard in Object.FindObjectsByType<GuardAI>())
        {
            if (guard == null)
                continue;
            NavMeshAgent agent = guard.GetComponent<NavMeshAgent>();
            if (agent == null)
                agent = Undo.AddComponent<NavMeshAgent>(guard.gameObject);
            Undo.RecordObject(agent, "Melhorar aproximação e desvio da Sentinela");
            Undo.RecordObject(guard, "Ajustar perseguição da Sentinela");
            ConfigurarAgenteSentinela(agent);
            ConfigurarGuardAI(guard);
            EditorUtility.SetDirty(agent);
            EditorUtility.SetDirty(guard);
            PrefabUtility.RecordPrefabInstancePropertyModifications(agent);
            PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
        }
    }

    private static void ConfigurarAgenteSentinela(NavMeshAgent agent)
    {
        Vector3 position = agent.transform.position;
        int prioritySeed = Mathf.RoundToInt(position.x * 37f + position.z * 71f);
        agent.avoidancePriority = 30 + Mathf.Abs(prioritySeed % 60);
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        agent.autoBraking = true;
        agent.autoRepath = false;
        agent.updateRotation = false;
        agent.speed = 1.8f;
        agent.acceleration = 5f;
        agent.angularSpeed = 230f;
        agent.stoppingDistance = 0.2f;
    }

    private static void ConfigurarGuardAI(GuardAI guard)
    {
        guard.patrolSpeed = 1.8f;
        guard.chaseSpeed = 6.2f;
        guard.memoryDuration = 6f;
        guard.engagementRadius = 1.25f;
        guard.destinationUpdateInterval = 0.25f;
        guard.destinationChangeThreshold = 0.5f;
        int defaultLayer = LayerMask.NameToLayer("Default");
        guard.obstacleMask = defaultLayer >= 0 ? 1 << defaultLayer : ~0;
    }

    private static GameObject GarantirPrefabBoss(BossProjectile projectilePrefab)
    {
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(BossModelPath);
        if (model == null)
        {
            Debug.LogError($"Modelo GLB do chefe não foi importado: {BossModelPath}");
            return null;
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath) == null)
        {
            GameObject root = new GameObject("Imperador_Rubro");
            Undo.RegisterCreatedObjectUndo(root, "Criar prefab do Imperador_Rubro");
            root.transform.localScale = Vector3.one * 2.5f;
            GameObject visual = PrefabUtility.InstantiatePrefab(model) as GameObject;
            if (visual == null)
                visual = Object.Instantiate(model);
            Undo.RegisterCreatedObjectUndo(visual, "Adicionar modelo do Imperador_Rubro");
            Bounds modelBounds = CalcularBounds(visual);
            Undo.SetTransformParent(visual.transform, root.transform, "Adicionar visual do chefe");
            visual.name = "Visual_Imperador_Rubro";
            visual.transform.localPosition = Vector3.up * Mathf.Max(0f, -modelBounds.min.y / Mathf.Max(0.001f, root.transform.localScale.y));
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            DefinirLayerRecursivo(visual.transform, LayerMask.NameToLayer("Enemy"));
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer < 0)
            {
                Undo.DestroyObjectImmediate(root);
                Debug.LogError("A layer Enemy não existe. Corrija TagManager antes de criar o chefe.");
                return null;
            }
            if (System.Array.IndexOf(InternalEditorUtility.tags, "Enemy") < 0)
                InternalEditorUtility.AddTag("Enemy");
            root.tag = "Enemy";
            root.layer = enemyLayer;
            ConfigurarComponentesBoss(root, projectilePrefab, null, null, true);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, BossPrefabPath);
            Undo.DestroyObjectImmediate(root);
            if (saved == null)
            {
                Debug.LogError("Não foi possível criar Prefabs/Imperador_Rubro.prefab.");
                return null;
            }
            AssetDatabase.SaveAssets();
        }
        else
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(BossPrefabPath);
            try
            {
                ConfigurarComponentesBoss(contents, projectilePrefab, null, null, false);
                PrefabUtility.SaveAsPrefabAsset(contents, BossPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        return AssetDatabase.LoadAssetAtPath<GameObject>(BossPrefabPath);
    }

    private static void ConfigurarComponentesBoss(GameObject root, BossProjectile projectilePrefab, Transform spawnPoint, BossHUD hud, bool useUndo)
    {
        NavMeshAgent agent = root.GetComponent<NavMeshAgent>();
        Health health = root.GetComponent<Health>();
        bool newHealth = health == null;
        ImperadorRubroAI ai = root.GetComponent<ImperadorRubroAI>();
        CapsuleCollider capsule = root.GetComponent<CapsuleCollider>();
        DamageFlash flash = root.GetComponent<DamageFlash>();
        if (useUndo)
        {
            if (agent == null) agent = Undo.AddComponent<NavMeshAgent>(root);
            if (health == null) health = Undo.AddComponent<Health>(root);
            if (ai == null) ai = Undo.AddComponent<ImperadorRubroAI>(root);
            if (capsule == null) capsule = Undo.AddComponent<CapsuleCollider>(root);
            if (flash == null) flash = Undo.AddComponent<DamageFlash>(root);
        }
        else
        {
            if (agent == null) agent = root.AddComponent<NavMeshAgent>();
            if (health == null) health = root.AddComponent<Health>();
            if (ai == null) ai = root.AddComponent<ImperadorRubroAI>();
            if (capsule == null) capsule = root.AddComponent<CapsuleCollider>();
            if (flash == null) flash = root.AddComponent<DamageFlash>();
        }

        if (useUndo)
        {
            Undo.RecordObject(agent, "Configurar navegação do chefe");
            Undo.RecordObject(health, "Configurar vida própria do chefe");
            Undo.RecordObject(ai, "Configurar IA do chefe");
            Undo.RecordObject(capsule, "Dimensionar colisão do chefe");
        }
        NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
        agent.speed = 3.1f;
        agent.acceleration = 4.5f;
        agent.angularSpeed = 160f;
        agent.radius = settings.agentRadius;
        agent.height = settings.agentHeight;
        agent.baseOffset = 0f;
        agent.stoppingDistance = 0.4f;
        agent.avoidancePriority = 20;
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        agent.autoRepath = true;
        agent.updateRotation = false;

        if (newHealth)
        {
            health.maxHealth = 650;
            health.damageResistance = 0.25f;
        }
        capsule.direction = 1;
        Bounds visualBounds = CalcularBounds(root);
        float scaleY = Mathf.Max(0.001f, Mathf.Abs(root.transform.lossyScale.y));
        float scaleXZ = Mathf.Max(0.001f, Mathf.Max(Mathf.Abs(root.transform.lossyScale.x), Mathf.Abs(root.transform.lossyScale.z)));
        capsule.height = Mathf.Max(agent.height, visualBounds.size.y) / scaleY;
        float visualRadius = Mathf.Max(visualBounds.size.x, visualBounds.size.z) * 0.28f;
        capsule.radius = Mathf.Max(agent.radius, visualRadius) / scaleXZ;
        capsule.center = Vector3.up * capsule.height * 0.5f;
        capsule.isTrigger = false;

        if (ai.energyProjectilePrefab == null)
            ai.energyProjectilePrefab = projectilePrefab;

        Transform projectilePoint = root.transform.Find("ProjectilePoint");
        GameObject furyObject = root.transform.Find("FuryGlow") != null ? root.transform.Find("FuryGlow").gameObject : null;
        if (projectilePoint == null)
        {
            GameObject point = new GameObject("ProjectilePoint");
            if (useUndo) Undo.RegisterCreatedObjectUndo(point, "Criar ponto do projétil do chefe");
            if (useUndo) Undo.SetTransformParent(point.transform, root.transform, "Adicionar ponto do projétil ao chefe");
            else point.transform.SetParent(root.transform, false);
            if (useUndo) Undo.RecordObject(point.transform, "Posicionar ponto do projétil do chefe");
            point.transform.localPosition = new Vector3(0f, 0.82f, 0.65f);
            projectilePoint = point.transform;
        }
        if (furyObject == null)
        {
            furyObject = new GameObject("FuryGlow", typeof(Light));
            if (useUndo) Undo.RegisterCreatedObjectUndo(furyObject, "Criar brilho da Fúria Rubra");
            if (useUndo) Undo.SetTransformParent(furyObject.transform, root.transform, "Adicionar brilho ao chefe");
            else furyObject.transform.SetParent(root.transform, false);
            if (useUndo) Undo.RecordObject(furyObject.transform, "Posicionar brilho da Fúria Rubra");
            furyObject.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        }
        Light furyLight = furyObject.GetComponent<Light>();
        if (useUndo)
            Undo.RecordObject(furyLight, "Configurar brilho da Fúria Rubra");
        furyLight.type = LightType.Point;
        furyLight.color = new Color(1f, 0.08f, 0.015f);
        furyLight.range = 6f;
        furyLight.intensity = 4f;
        furyLight.shadows = LightShadows.None;
        furyLight.enabled = false;
        ai.projectilePoint = projectilePoint;
        ai.furyLight = furyLight;
        ai.spawnPoint = spawnPoint;
        ai.hud = hud;
        ai.obstacleMask = 1 << LayerMask.NameToLayer("Default");
        ai.deathDelay = 2f;
        flash.health = health;

        DefinirLayerRecursivo(root.transform, LayerMask.NameToLayer("Enemy"), useUndo);
        if (System.Array.IndexOf(InternalEditorUtility.tags, "Enemy") < 0)
            InternalEditorUtility.AddTag("Enemy");
        if (useUndo)
            Undo.RecordObject(root, "Aplicar tag do chefe");
        root.tag = "Enemy";
        if (useUndo)
        {
            EditorUtility.SetDirty(agent);
            EditorUtility.SetDirty(health);
            EditorUtility.SetDirty(ai);
            EditorUtility.SetDirty(capsule);
            EditorUtility.SetDirty(flash);
        }
    }

    private static BossProjectile CriarPrefabDeEnergia()
    {
        GarantirPasta("Assets/_Project/Materials");
        GarantirPasta("Assets/_Project/Prefabs");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(ProjectileMaterialPath);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null)
            {
                Debug.LogError("Não encontrei shader para o projétil de energia do chefe.");
                return null;
            }
            material = new Material(shader);
            material.name = "BossProjectile_Rubra";
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", new Color(1f, 0.08f, 0.015f));
            if (material.HasProperty("_Color")) material.SetColor("_Color", new Color(1f, 0.08f, 0.015f));
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", new Color(1f, 0.025f, 0.002f) * 2f);
            }
            AssetDatabase.CreateAsset(material, ProjectileMaterialPath);
        }

        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectilePrefabPath);
        if (asset == null)
        {
            GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projectile.name = "BossProjectile_Rubra";
            SphereCollider collider = projectile.GetComponent<SphereCollider>();
            collider.isTrigger = true;
            Rigidbody body = projectile.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            projectile.AddComponent<BossProjectile>();
            projectile.transform.localScale = Vector3.one * 0.45f;
            projectile.GetComponent<Renderer>().sharedMaterial = material;
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(projectile, ProjectilePrefabPath);
            Object.DestroyImmediate(projectile);
            if (saved == null)
            {
                Debug.LogError("Não foi possível criar o projétil rubro do chefe.");
                return null;
            }
        }
        return AssetDatabase.LoadAssetAtPath<BossProjectile>(ProjectilePrefabPath);
    }

    private static Transform GarantirBossSpawnPoint(GameObject arena)
    {
        GameObject point = GameObject.Find("BossSpawnPoint");
        if (point == null)
        {
            point = new GameObject("BossSpawnPoint");
            Undo.RegisterCreatedObjectUndo(point, "Criar spawn fixo do chefe");
            Undo.SetTransformParent(point.transform, arena.transform, "Colocar spawn na arena do chefe");
            Undo.RecordObject(point.transform, "Definir posição fixa do chefe");
            point.transform.position = CalcularPontoCentralDoPiso(arena);
        }
        else if (point.transform.parent == null)
        {
            Undo.SetTransformParent(point.transform, arena.transform, "Vincular spawn do chefe à arena");
        }
        Undo.RecordObject(point.transform, "Alinhar spawn do chefe ao piso da arena");
        point.transform.position = CalcularPontoCentralDoPiso(arena);
        EditorUtility.SetDirty(point);
        return point.transform;
    }

    private static NavMeshSurface PrepararNavMeshBoss(GameObject arena)
    {
        Collider patioFloor = GameObject.Find("Chao_Patio") != null ? GameObject.Find("Chao_Patio").GetComponent<Collider>() : null;
        Vector3 arenaPoint = CalcularPontoCentralDoPiso(arena);
        if (patioFloor != null && patioFloor.bounds.Contains(arenaPoint))
            return null;

        GameObject surfaceObject = GameObject.Find("NavMesh_BossArena");
        if (surfaceObject == null)
        {
            surfaceObject = new GameObject("NavMesh_BossArena");
            Undo.RegisterCreatedObjectUndo(surfaceObject, "Criar NavMesh da arena do chefe");
        }
        NavMeshSurface surface = surfaceObject.GetComponent<NavMeshSurface>();
        if (surface == null)
            surface = Undo.AddComponent<NavMeshSurface>(surfaceObject);
        Bounds bounds = CalcularBounds(arena);
        Undo.RecordObject(surface, "Configurar NavMesh da arena do chefe");
        surface.collectObjects = CollectObjects.Volume;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = 1 << LayerMask.NameToLayer("Default");
        surface.agentTypeID = NavMesh.GetSettingsByIndex(0).agentTypeID;
        surfaceObject.transform.position = Vector3.zero;
        surface.center = bounds.center;
        surface.size = new Vector3(Mathf.Max(4f, bounds.size.x + 2f), Mathf.Max(8f, bounds.size.y + 8f), Mathf.Max(4f, bounds.size.z + 2f));
        EditorUtility.SetDirty(surface);
        return surface;
    }

    private static GameObject EncontrarArena()
    {
        return GameObject.Find("BossArena")
            ?? GameObject.Find("Arena_Circular")
            ?? GameObject.Find("Zona2_Patio")
            ?? GameObject.Find("Praca_Central");
    }

    private static Vector3 CalcularPontoCentralDoPiso(GameObject target)
    {
        Bounds bounds = CalcularBounds(target);
        Vector3 point = bounds.center;
        point.y = bounds.max.y;
        return point;
    }

    private static bool SpawnEstaLivre(Vector3 position, float radius, float height)
    {
        int defaultLayer = LayerMask.NameToLayer("Default");
        if (defaultLayer < 0)
            return false;
        float safeRadius = Mathf.Max(0.1f, radius * 0.9f);
        Vector3 bottom = position + Vector3.up * (safeRadius + 0.08f);
        Vector3 top = position + Vector3.up * Mathf.Max(safeRadius + 0.08f, height - safeRadius - 0.05f);
        Collider[] overlaps = Physics.OverlapCapsule(bottom, top, safeRadius, 1 << defaultLayer, QueryTriggerInteraction.Ignore);
        return overlaps.Length == 0;
    }

    private static Bounds CalcularBounds(GameObject target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }
        Collider[] colliders = target.GetComponentsInChildren<Collider>(true);
        if (colliders.Length > 0)
        {
            Bounds bounds = colliders[0].bounds;
            for (int i = 1; i < colliders.Length; i++) bounds.Encapsulate(colliders[i].bounds);
            return bounds;
        }
        return new Bounds(target.transform.position, Vector3.one * 10f);
    }

    private static void ConfigurarBossDaCena(GameObject boss, Transform spawnPoint, BossHUD hud, BossProjectile projectilePrefab)
    {
        if (boss.transform.parent != null)
            Undo.SetTransformParent(boss.transform, null, "Manter chefe como raiz da cena");
        Undo.RecordObject(boss.transform, "Posicionar chefe no BossSpawnPoint");
        boss.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
        Health health = boss.GetComponent<Health>();
        bool needsBossHealth = health == null;
        ImperadorRubroAI ai = boss.GetComponent<ImperadorRubroAI>();
        if (ai == null)
            ai = Undo.AddComponent<ImperadorRubroAI>(boss);
        if (health == null)
            health = boss.GetComponent<Health>() ?? Undo.AddComponent<Health>(boss);
        if (needsBossHealth)
        {
            health.maxHealth = 650;
            health.damageResistance = 0.25f;
        }
        ConfigurarComponentesBoss(boss, projectilePrefab, spawnPoint, hud, true);
        EditorUtility.SetDirty(boss);
        PrefabUtility.RecordPrefabInstancePropertyModifications(ai);
        PrefabUtility.RecordPrefabInstancePropertyModifications(health);
        Physics.SyncTransforms();
    }

    public static BossHUD GarantirHUD()
    {
        BossHUD existing = Object.FindAnyObjectByType<BossHUD>(FindObjectsInactive.Include);
        if (existing != null)
        {
            if (existing.healthSlider != null && existing.nameLabel != null && existing.healthLabel != null && existing.statusLabel != null)
                return existing;
            return RepararHUDExistente(existing);
        }

        GameObject root = new GameObject("BossEncounterHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup), typeof(BossHUD));
        Undo.RegisterCreatedObjectUndo(root, "Criar interface do chefe");
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        BossHUD hud = root.GetComponent<BossHUD>();
        CanvasGroup group = root.GetComponent<CanvasGroup>();
        hud.canvasGroup = group;

        GameObject panel = CriarElementoUI("BossPanel", root.transform, typeof(Image));
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 1f);
        panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -26f);
        panelRect.sizeDelta = new Vector2(760f, 128f);
        panel.GetComponent<Image>().color = new Color(0.055f, 0.018f, 0.02f, 0.92f);

        Text title = CriarTexto("BossName", panel.transform, 28, TextAnchor.MiddleCenter, Color.white);
        PosicionarTexto(title.rectTransform, new Vector2(0f, -8f), new Vector2(720f, 34f), new Vector2(0.5f, 1f));
        Text status = CriarTexto("BossStatus", panel.transform, 16, TextAnchor.MiddleCenter, new Color(1f, 0.48f, 0.28f));
        PosicionarTexto(status.rectTransform, new Vector2(0f, -40f), new Vector2(720f, 22f), new Vector2(0.5f, 1f));
        Text hpText = CriarTexto("BossHealthText", panel.transform, 14, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.82f));
        PosicionarTexto(hpText.rectTransform, new Vector2(0f, -103f), new Vector2(700f, 18f), new Vector2(0.5f, 1f));

        GameObject sliderObject = CriarElementoUI("BossHealthSlider", panel.transform, typeof(Slider));
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0.5f, 1f);
        sliderRect.anchorMax = new Vector2(0.5f, 1f);
        sliderRect.pivot = new Vector2(0.5f, 1f);
        sliderRect.anchoredPosition = new Vector2(0f, -68f);
        sliderRect.sizeDelta = new Vector2(700f, 20f);
        Slider slider = sliderObject.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        Image background = CriarImagem("Background", sliderObject.transform, new Color(0.15f, 0.045f, 0.04f, 1f));
        Stretch(background.rectTransform);
        Image fill = CriarImagem("Fill", sliderObject.transform, new Color(0.86f, 0.09f, 0.045f, 1f));
        Stretch(fill.rectTransform);
        slider.fillRect = fill.rectTransform;
        slider.targetGraphic = background;
        hud.healthSlider = slider;
        hud.nameLabel = title;
        hud.healthLabel = hpText;
        hud.statusLabel = status;
        root.SetActive(false);
        EditorUtility.SetDirty(hud);
        return hud;
    }

    private static GameObject CriarElementoUI(string name, Transform parent, System.Type component)
    {
        GameObject element = new GameObject(name, typeof(RectTransform), component);
        Undo.RegisterCreatedObjectUndo(element, "Criar interface do chefe");
        Undo.SetTransformParent(element.transform, parent, "Adicionar elemento da interface do chefe");
        return element;
    }

    private static Text CriarTexto(string name, Transform parent, int size, TextAnchor alignment, Color color)
    {
        GameObject go = CriarElementoUI(name, parent, typeof(Text));
        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private static BossHUD RepararHUDExistente(BossHUD hud)
    {
        GameObject root = hud.gameObject;
        Canvas canvas = root.GetComponent<Canvas>();
        if (canvas == null) canvas = Undo.AddComponent<Canvas>(root);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = Undo.AddComponent<CanvasScaler>(root);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        hud.canvasGroup = root.GetComponent<CanvasGroup>() ?? Undo.AddComponent<CanvasGroup>(root);

        Transform oldPanel = root.transform.Find("BossPanel");
        if (oldPanel != null) oldPanel.gameObject.SetActive(false);
        GameObject panel = CriarElementoUI("BossPanel_Reparado", root.transform, typeof(Image));
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -26f);
        panelRect.sizeDelta = new Vector2(760f, 128f);
        panel.GetComponent<Image>().color = new Color(0.055f, 0.018f, 0.02f, 0.92f);

        Text title = CriarTexto("BossName", panel.transform, 28, TextAnchor.MiddleCenter, Color.white);
        PosicionarTexto(title.rectTransform, new Vector2(0f, -8f), new Vector2(720f, 34f), new Vector2(0.5f, 1f));
        Text status = CriarTexto("BossStatus", panel.transform, 16, TextAnchor.MiddleCenter, new Color(1f, 0.48f, 0.28f));
        PosicionarTexto(status.rectTransform, new Vector2(0f, -40f), new Vector2(720f, 22f), new Vector2(0.5f, 1f));
        Text hpText = CriarTexto("BossHealthText", panel.transform, 14, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.82f));
        PosicionarTexto(hpText.rectTransform, new Vector2(0f, -103f), new Vector2(700f, 18f), new Vector2(0.5f, 1f));
        GameObject sliderObject = CriarElementoUI("BossHealthSlider", panel.transform, typeof(Slider));
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.anchorMin = sliderRect.anchorMax = new Vector2(0.5f, 1f);
        sliderRect.pivot = new Vector2(0.5f, 1f);
        sliderRect.anchoredPosition = new Vector2(0f, -68f);
        sliderRect.sizeDelta = new Vector2(700f, 20f);
        Slider slider = sliderObject.GetComponent<Slider>();
        slider.minValue = 0f; slider.maxValue = 1f; slider.interactable = false;
        slider.transition = Selectable.Transition.None;
        Image background = CriarImagem("Background", sliderObject.transform, new Color(0.15f, 0.045f, 0.04f, 1f));
        Stretch(background.rectTransform);
        Image fill = CriarImagem("Fill", sliderObject.transform, new Color(0.86f, 0.09f, 0.045f, 1f));
        Stretch(fill.rectTransform);
        slider.fillRect = fill.rectTransform;
        slider.targetGraphic = background;
        hud.healthSlider = slider;
        hud.nameLabel = title;
        hud.healthLabel = hpText;
        hud.statusLabel = status;
        root.SetActive(false);
        EditorUtility.SetDirty(hud);
        return hud;
    }

    private static Image CriarImagem(string name, Transform parent, Color color)
    {
        GameObject go = CriarElementoUI(name, parent, typeof(Image));
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        return image;
    }

    private static void PosicionarTexto(RectTransform rect, Vector2 offset, Vector2 size, Vector2 pivot)
    {
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = pivot;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void DefinirLayerRecursivo(Transform root, int layer, bool useUndo = false)
    {
        if (layer < 0)
            return;
        if (useUndo)
            Undo.RecordObject(root.gameObject, "Aplicar layer Enemy ao chefe");
        root.gameObject.layer = layer;
        foreach (Transform child in root)
            DefinirLayerRecursivo(child, layer, useUndo);
    }

    private static void GarantirPasta(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string name = System.IO.Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
