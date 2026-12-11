using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class Aula3Setup
{
    private const string PatioName = "Zona2_Patio";
    private const string CharacterPath = "Assets/_Project/Art/Characters/Sentinela_Rubra.glb";
    private const string PrefabPath = "Assets/_Project/Prefabs/Sentinela.prefab";

    [MenuItem("BipRPG/Aula 3/Gerar NavMesh")]
    private static void GerarNavMesh()
    {
        if (!PodeAlterarCena()) return;
        int caixas = ConfigurarObstaculos();
        NavMeshSurface surface = GarantirSurface();
        surface.BuildNavMesh();
        MarcarCena(surface.gameObject);
        Debug.Log($"NavMesh do cenário gerada; {caixas} caixas configuradas para esculpir obstáculos.");
    }

    [MenuItem("BipRPG/Aula 3/Auditar e Corrigir Sentinelas")]
    public static void AuditarECorrigirSentinelas()
    {
        if (!PodeAlterarCena()) return;

        Transform patio = EncontrarPatio();
        if (patio == null) return;

        Transform[] routes =
        {
            GameObject.Find("Route_A")?.transform,
            GameObject.Find("Route_B")?.transform,
            GameObject.Find("Route_C")?.transform,
            GameObject.Find("Route_D")?.transform
        };
        string[] sentinelNames = { "Sentinela_A", "Sentinela_B", "Sentinela_C", "Sentinela_D" };
        int fixedCount = 0;
        ConfigurarObstaculos();
        NavMeshSurface surface = GarantirSurface();
        surface.BuildNavMesh();

        for (int i = 0; i < sentinelNames.Length; i++)
        {
            GameObject sentinel = GameObject.Find(sentinelNames[i]);
            if (sentinel == null || routes[i] == null)
                continue;

            Transform[] points = ObterWaypoints(routes[i]);
            if (points.Length == 0)
                continue;

            Transform spawn = GarantirSpawnPoint(patio, "SpawnPoint_" + (char)('A' + i), points[0]);
            sentinel = GarantirRaizSentinela(sentinel, sentinelNames[i], spawn.position);
            AjustarEscalaEApoiar(sentinel, points[0]);
            GuardAI guard = GarantirComponentesSentinela(sentinel);
            guard.waypoints = points;
            guard.spawnPoint = spawn;
            ConfigurarAreaDaRota(guard, points);
            PrefabUtility.RecordPrefabInstancePropertyModifications(guard);

            if (ValidarEPosicionarSpawn(sentinel, spawn, guard, points))
                fixedCount++;
        }

        ConfigurarLimitesDeCombateDoPatio();

        CorrigirPrefabSalvo();
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"Auditoria concluída: {fixedCount} Sentinelas verificadas. Revise avisos de spawn e bake no Console.");
    }

    [MenuItem("BipRPG/Aula 3/Expandir perseguição no pátio central")]
    private static void ExpandirPerseguicaoNoPatioCentral()
    {
        if (!PodeAlterarCena()) return;
        int count = ConfigurarLimitesDeCombateDoPatio();
        if (count == 0)
        {
            Debug.LogWarning("Nenhum Sentinela encontrado dentro dos limites do Chao_Patio.");
            return;
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"Perseguição habilitada por todo o pátio central para {count} Sentinelas. As rotas de patrulha individuais foram preservadas.");
    }

    [MenuItem("BipRPG/Aula 3/Corrigir ataque dos Sentinelas do Pátio")]
    private static void CorrigirAtaqueDosSentinelasDoPatio()
    {
        if (!PodeAlterarCena()) return;

        Transform patio = EncontrarPatio();
        Collider floor = GameObject.Find("Chao_Patio")?.GetComponent<Collider>();
        if (patio == null || floor == null)
        {
            Debug.LogError("Não encontrei Zona2_Patio ou o Collider Chao_Patio.");
            return;
        }

        Bounds floorBounds = floor.bounds;
        Bounds combatBounds = floorBounds;
        combatBounds.Expand(new Vector3(-2f, 0f, -2f));
        int configured = 0;

        foreach (GuardAI guard in Object.FindObjectsByType<GuardAI>(FindObjectsInactive.Exclude))
        {
            // Os Sentinelas podem estar na raiz da cena; o piso identifica a arena.
            if (!floorBounds.Contains(guard.transform.position))
                continue;

            Undo.RecordObject(guard, "Corrigir ataque do Sentinela do Pátio");
            combatBounds.center = new Vector3(combatBounds.center.x, guard.transform.position.y, combatBounds.center.z);
            combatBounds.size = new Vector3(combatBounds.size.x, 10f, combatBounds.size.z);
            guard.combatBounds = combatBounds;
            guard.viewDistance = 18f;
            guard.viewAngle = 220f;
            guard.memoryDuration = 8f;
            guard.destinationUpdateInterval = 0.22f;
            guard.destinationChangeThreshold = 0.4f;
            guard.chaseSpeed = 5.2f;
            guard.attackRange = 2.4f;
            guard.attackExitRange = 3.2f;
            guard.attackCooldown = 1.5f;
            guard.damage = 10;
            guard.obstacleMask = 1 << LayerMask.NameToLayer("Default");

            NavMeshAgent agent = guard.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                Undo.RecordObject(agent, "Ajustar perseguição do Sentinela do Pátio");
                agent.speed = guard.chaseSpeed;
                agent.acceleration = 8f;
                agent.angularSpeed = 360f;
                agent.stoppingDistance = guard.stoppingDistance;
                agent.autoRepath = true;
                EditorUtility.SetDirty(agent);
                PrefabUtility.RecordPrefabInstancePropertyModifications(agent);
            }

            EditorUtility.SetDirty(guard);
            PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
            configured++;
        }

        if (configured == 0)
        {
            Debug.LogWarning("Nenhum GuardAI encontrado dentro dos limites de Chao_Patio.");
            return;
        }

        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(patio.gameObject.scene);
        Debug.Log($"Ataque e percepção configurados em {configured} Sentinelas do Pátio. Perfil de combate alinhado ao da Vila.");
    }

    private static int ConfigurarLimitesDeCombateDoPatio()
    {
        Collider floor = GameObject.Find("Chao_Patio")?.GetComponent<Collider>();
        if (floor == null) return 0;

        Bounds floorBounds = floor.bounds;
        floorBounds.Expand(new Vector3(-2f, 0f, -2f));
        int count = 0;
        foreach (GuardAI guard in Object.FindObjectsByType<GuardAI>(FindObjectsInactive.Exclude))
        {
            Vector3 position = guard.transform.position;
            if (position.x < floor.bounds.min.x || position.x > floor.bounds.max.x
                || position.z < floor.bounds.min.z || position.z > floor.bounds.max.z)
                continue;

            Bounds pursuitBounds = floorBounds;
            pursuitBounds.center = new Vector3(floorBounds.center.x, position.y, floorBounds.center.z);
            pursuitBounds.size = new Vector3(floorBounds.size.x, 10f, floorBounds.size.z);
            Undo.RecordObject(guard, "Expandir perseguição no pátio central");
            guard.combatBounds = pursuitBounds;
            EditorUtility.SetDirty(guard);
            PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
            count++;
        }
        return count;
    }

    [MenuItem("BipRPG/Aula 3/Criar Rotas e Sentinelas")]
    private static void CriarRotasESentinelas()
    {
        if (!PodeAlterarCena()) return;
        Transform patio = EncontrarPatio();
        if (patio == null) return;

        Transform rotaA = GarantirRota(patio, "Route_A", new[]
        {
            new Vector3(-19f, 0f, 44f), new Vector3(-9f, 0f, 44f),
            new Vector3(-9f, 0f, 66f), new Vector3(-19f, 0f, 66f)
        }, new[] { "WP_A1", "WP_A2", "WP_A3", "WP_A4" });
        Transform rotaB = GarantirRota(patio, "Route_B", new[]
        {
            new Vector3(-3f, 0f, 44f), new Vector3(3f, 0f, 53f), new Vector3(-2f, 0f, 65f)
        }, new[] { "WP_B1", "WP_B2", "WP_B3" });
        Transform spawnA = GarantirSpawnPoint(patio, "SpawnPoint_A", ObterWaypoints(rotaA)[0]);
        Transform spawnB = GarantirSpawnPoint(patio, "SpawnPoint_B", ObterWaypoints(rotaB)[0]);

        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
        if (modelo == null)
        {
            Debug.LogError($"Modelo da Sentinela não encontrado: {CharacterPath}");
            return;
        }

        GarantirTagEnemy();
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        GameObject sentinelaA = GarantirSentinela("Sentinela_A", modelo, rotaA, enemyLayer);
        GameObject sentinelaB = GarantirSentinela("Sentinela_B", modelo, rotaB, enemyLayer);
        if (sentinelaA != null && sentinelaA.GetComponent<GuardAI>() != null) sentinelaA.GetComponent<GuardAI>().spawnPoint = spawnA;
        if (sentinelaB != null && sentinelaB.GetComponent<GuardAI>() != null) sentinelaB.GetComponent<GuardAI>().spawnPoint = spawnB;
        int caixas = ConfigurarObstaculos();
        NavMeshSurface surface = GarantirSurface();
        surface.BuildNavMesh();
        if (sentinelaA != null) ValidarEPosicionarSpawn(sentinelaA, spawnA, sentinelaA.GetComponent<GuardAI>(), ObterWaypoints(rotaA));
        if (sentinelaB != null) ValidarEPosicionarSpawn(sentinelaB, spawnB, sentinelaB.GetComponent<GuardAI>(), ObterWaypoints(rotaB));
        EditorSceneManager.MarkSceneDirty(patio.gameObject.scene);
        Selection.activeGameObject = sentinelaA != null ? sentinelaA : sentinelaB;
        Debug.Log($"Rotas A e B criadas, 2 Sentinelas configuradas e NavMesh atualizada com {caixas} caixas.");
    }

    [MenuItem("BipRPG/Aula 3/Ligar Sentinelas")]
    private static void LigarSentinelas()
    {
        if (!PodeAlterarCena()) return;
        Transform rotaA = GameObject.Find("Route_A")?.transform;
        Transform rotaB = GameObject.Find("Route_B")?.transform;
        int configuradas = 0;
        configuradas += LigarSentinela(GameObject.Find("Sentinela_A"), rotaA) ? 1 : 0;
        configuradas += LigarSentinela(GameObject.Find("Sentinela_B"), rotaB) ? 1 : 0;
        if (configuradas > 0)
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"GuardAI ligado em {configuradas} Sentinelas.");
    }

    [MenuItem("BipRPG/Aula 3/Criar Prefab e Mais Sentinelas")]
    private static void CriarPrefabEMaisSentinelas()
    {
        if (!PodeAlterarCena()) return;
        Transform patio = EncontrarPatio();
        GameObject sentinelaA = GameObject.Find("Sentinela_A");
        GameObject sentinelaB = GameObject.Find("Sentinela_B");
        if (patio == null || sentinelaA == null || sentinelaB == null)
        {
            Debug.LogError("Crie primeiro as rotas e as Sentinelas A e B.");
            return;
        }

        Transform rotaA = GameObject.Find("Route_A")?.transform;
        Transform rotaB = GameObject.Find("Route_B")?.transform;
        Transform[] waypointsA = ObterWaypoints(rotaA);
        Transform[] waypointsB = ObterWaypoints(rotaB);
        if (waypointsA.Length == 0 || waypointsB.Length == 0)
        {
            Debug.LogError("Route_A e Route_B precisam ter waypoints antes de criar o prefab.");
            return;
        }
        Transform spawnA = GarantirSpawnPoint(patio, "SpawnPoint_A", waypointsA[0]);
        Transform spawnB = GarantirSpawnPoint(patio, "SpawnPoint_B", waypointsB[0]);
        sentinelaA = GarantirRaizSentinela(sentinelaA, "Sentinela_A", waypointsA.Length > 0 ? waypointsA[0].position : Vector3.zero);
        sentinelaB = GarantirRaizSentinela(sentinelaB, "Sentinela_B", waypointsB.Length > 0 ? waypointsB[0].position : Vector3.zero);
        AjustarEscalaEApoiar(sentinelaA, waypointsA.Length > 0 ? waypointsA[0] : null);
        AjustarEscalaEApoiar(sentinelaB, waypointsB.Length > 0 ? waypointsB[0] : null);
        GuardAI aiA = GarantirComponentesSentinela(sentinelaA);
        GuardAI aiB = GarantirComponentesSentinela(sentinelaB);
        aiA.spawnPoint = spawnA;
        aiB.spawnPoint = spawnB;
        ConfigurarAreaDaRota(aiA, waypointsA);
        ConfigurarAreaDaRota(aiB, waypointsB);
        aiA.waypoints = null;
        aiA.spawnPoint = null;
        aiA.patrolBounds = default;
        aiA.limitToPatrolArea = false;
        EditorUtility.SetDirty(aiA);

        GarantirPasta("Assets/_Project/Prefabs");
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(sentinelaA, PrefabPath);
        aiA.waypoints = waypointsA;
        aiA.spawnPoint = spawnA;
        ConfigurarAreaDaRota(aiA, waypointsA);
        EditorUtility.SetDirty(aiA);
        if (prefab == null)
        {
            aiB.waypoints = waypointsB;
            Debug.LogError("Não foi possível salvar Prefabs/Sentinela.prefab.");
            return;
        }

        CorrigirPrefabSalvo();
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        GameObject replacementB = SubstituirPorPrefab(sentinelaB, prefab, "Sentinela_B", waypointsB);
        Transform rotaC = GarantirRota(patio, "Route_C", new[]
        {
            new Vector3(10f, 0f, 44f), new Vector3(19f, 0f, 44f),
            new Vector3(19f, 0f, 66f), new Vector3(10f, 0f, 66f)
        }, new[] { "WP_C1", "WP_C2", "WP_C3", "WP_C4" });
        Transform rotaD = GarantirRota(patio, "Route_D", new[]
        {
            new Vector3(-18f, 0f, 68f), new Vector3(-6f, 0f, 67f),
            new Vector3(6f, 0f, 68f), new Vector3(18f, 0f, 68f)
        }, new[] { "WP_D1", "WP_D2", "WP_D3", "WP_D4" });
        Transform spawnC = GarantirSpawnPoint(patio, "SpawnPoint_C", ObterWaypoints(rotaC)[0]);
        Transform spawnD = GarantirSpawnPoint(patio, "SpawnPoint_D", ObterWaypoints(rotaD)[0]);

        int enemyLayer = LayerMask.NameToLayer("Enemy");
        GameObject sentinelaC = GarantirSentinela("Sentinela_C", prefab, rotaC, enemyLayer);
        GameObject sentinelaD = GarantirSentinela("Sentinela_D", prefab, rotaD, enemyLayer);
        if (sentinelaC != null && sentinelaC.GetComponent<GuardAI>() != null) sentinelaC.GetComponent<GuardAI>().spawnPoint = spawnC;
        if (sentinelaD != null && sentinelaD.GetComponent<GuardAI>() != null) sentinelaD.GetComponent<GuardAI>().spawnPoint = spawnD;
        int caixas = ConfigurarObstaculos();
        NavMeshSurface surface = GarantirSurface();
        surface.BuildNavMesh();
        if (replacementB != null) ValidarEPosicionarSpawn(replacementB, spawnB, replacementB.GetComponent<GuardAI>(), waypointsB);
        if (sentinelaC != null) ValidarEPosicionarSpawn(sentinelaC, spawnC, sentinelaC.GetComponent<GuardAI>(), ObterWaypoints(rotaC));
        if (sentinelaD != null) ValidarEPosicionarSpawn(sentinelaD, spawnD, sentinelaD.GetComponent<GuardAI>(), ObterWaypoints(rotaD));
        EditorSceneManager.MarkSceneDirty(patio.gameObject.scene);
        Selection.activeGameObject = replacementB != null ? replacementB : sentinelaC != null ? sentinelaC : sentinelaD;
        Debug.Log($"Prefab Sentinela salvo, rotas C e D criadas, quatro guardas configurados e NavMesh atualizada com {caixas} caixas.");
    }

    private static bool PodeAlterarCena()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Pare o Play Mode antes de montar a Aula 3.");
            return false;
        }
        if (!EditorSceneManager.GetActiveScene().IsValid())
        {
            Debug.LogError("Abra a cena do jogo antes de montar a Aula 3.");
            return false;
        }
        return true;
    }

    private static Transform EncontrarPatio()
    {
        GameObject patio = GameObject.Find(PatioName);
        if (patio == null)
            Debug.LogError("Não encontrei Zona2_Patio. Abra a cena principal e monte o Greybox primeiro.");
        return patio != null ? patio.transform : null;
    }

    private static NavMeshSurface GarantirSurface()
    {
        GameObject surfaceObject = GameObject.Find("NavMesh_Patio");
        if (surfaceObject == null)
        {
            surfaceObject = new GameObject("NavMesh_Patio");
            Undo.RegisterCreatedObjectUndo(surfaceObject, "Criar NavMesh do Pátio");
        }

        NavMeshSurface surface = surfaceObject.GetComponent<NavMeshSurface>();
        if (surface == null)
            surface = Undo.AddComponent<NavMeshSurface>(surfaceObject);
        Undo.RecordObject(surface, "Configurar NavMesh do Pátio");
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = 1 << LayerMask.NameToLayer("Default");
        surface.agentTypeID = NavMesh.GetSettingsByIndex(0).agentTypeID;
        surface.minRegionArea = 1f;
        Collider floor = GameObject.Find("Chao_Patio")?.GetComponent<Collider>();
        if (floor != null)
        {
            surface.collectObjects = CollectObjects.Volume;
            surface.center = surface.transform.InverseTransformPoint(floor.bounds.center);
            surface.size = floor.bounds.size + Vector3.up * 8f;
        }
        EditorUtility.SetDirty(surface);
        return surface;
    }

    private static int ConfigurarObstaculos()
    {
        int count = 0;
        foreach (GameObject go in EncontrarObjetosDaCena())
        {
            if (!go.name.StartsWith("Caixa_"))
                continue;
            NavMeshObstacle obstacle = go.GetComponent<NavMeshObstacle>();
            if (obstacle == null)
                obstacle = Undo.AddComponent<NavMeshObstacle>(go);
            Undo.RecordObject(obstacle, "Ativar carving da caixa");
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
            obstacle.shape = NavMeshObstacleShape.Box;
            BoxCollider collider = go.GetComponent<BoxCollider>();
            if (collider != null)
                obstacle.size = collider.size;
            EditorUtility.SetDirty(obstacle);
            count++;
        }
        return count;
    }

    private static Transform GarantirRota(Transform patio, string routeName, Vector3[] positions, string[] waypointNames)
    {
        Transform route = patio.Find(routeName);
        if (route == null)
        {
            GameObject root = new GameObject(routeName);
            Undo.RegisterCreatedObjectUndo(root, "Criar rota " + routeName);
            root.transform.SetParent(patio, false);
            route = root.transform;
        }

        for (int i = 0; i < positions.Length; i++)
        {
            Transform waypoint = route.Find(waypointNames[i]);
            if (waypoint == null)
            {
                GameObject point = new GameObject(waypointNames[i]);
                Undo.RegisterCreatedObjectUndo(point, "Criar waypoint " + waypointNames[i]);
                point.transform.SetParent(route, true);
                waypoint = point.transform;
            }
            Undo.RecordObject(waypoint, "Posicionar waypoint " + waypoint.name);
            waypoint.position = positions[i];
        }
        return route;
    }

    private static GameObject GarantirSentinela(string objectName, GameObject modelOrPrefab, Transform route, int enemyLayer)
    {
        GameObject sentinel = GameObject.Find(objectName);
        if (sentinel == null)
        {
            sentinel = PrefabUtility.InstantiatePrefab(modelOrPrefab, EditorSceneManager.GetActiveScene()) as GameObject;
            if (sentinel == null)
            {
                Debug.LogError($"Não consegui criar {objectName}.");
                return null;
            }
            Undo.RegisterCreatedObjectUndo(sentinel, "Adicionar " + objectName);
            sentinel.name = objectName;
        }

        Transform[] routePoints = ObterWaypoints(route);
        sentinel = GarantirRaizSentinela(sentinel, objectName, routePoints.Length > 0 ? routePoints[0].position : Vector3.zero);
        if (routePoints.Length > 0)
            AjustarEscalaEApoiar(sentinel, routePoints[0]);

        DefinirLayerRecursivo(sentinel.transform, enemyLayer);
        sentinel.tag = "Enemy";
        GuardAI guard = GarantirComponentesSentinela(sentinel);
        guard.waypoints = routePoints;
        if (routePoints.Length > 0)
            guard.spawnPoint = GarantirSpawnPoint(EncontrarPatio(), "SpawnPoint_" + objectName.Substring(objectName.Length - 1), routePoints[0]);
        ConfigurarAreaDaRota(guard, routePoints);
        PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
        EditorUtility.SetDirty(guard);
        return sentinel;
    }

    private static GuardAI GarantirComponentesSentinela(GameObject sentinel)
    {
        LimparMovimentacaoDuplicada(sentinel);
        GarantirTagEnemy();
        int enemyLayer = LayerMask.NameToLayer("Enemy");
        DefinirLayerRecursivo(sentinel.transform, enemyLayer);
        Undo.RecordObject(sentinel, "Configurar tag Enemy da Sentinela");
        if (sentinel.tag != "Enemy") sentinel.tag = "Enemy";

        NavMeshAgent agent = sentinel.GetComponent<NavMeshAgent>();
        if (agent == null) agent = Undo.AddComponent<NavMeshAgent>(sentinel);
        Bounds bounds = CalcularBounds(sentinel);
        Undo.RecordObject(agent, "Configurar NavMeshAgent da Sentinela");
        NavMeshBuildSettings buildSettings = NavMesh.GetSettingsByIndex(0);
        agent.speed = 1.8f;
        agent.angularSpeed = 230f;
        agent.acceleration = 5f;
        agent.stoppingDistance = 0.2f;
        agent.radius = buildSettings.agentRadius;
        agent.height = buildSettings.agentHeight;
        agent.baseOffset = 0f;
        agent.autoBraking = true;
        agent.autoRepath = false;
        agent.updatePosition = true;
        agent.updateRotation = false;

        Health health = sentinel.GetComponent<Health>();
        if (health == null)
        {
            health = Undo.AddComponent<Health>(sentinel);
            health.maxHealth = 60;
        }
        Undo.RecordObject(health, "Definir vida da Sentinela");
        DisableOnDeath death = sentinel.GetComponent<DisableOnDeath>();
        if (death == null) death = Undo.AddComponent<DisableOnDeath>(sentinel);
        death.health = health;

        GuardAI guard = sentinel.GetComponent<GuardAI>();
        if (guard == null) guard = Undo.AddComponent<GuardAI>(sentinel);
        Undo.RecordObject(guard, "Configurar GuardAI");
        guard.patrolSpeed = 1.8f;
        guard.chaseSpeed = 6.2f;
        guard.viewDistance = 12f;
        guard.viewAngle = 60f;
        guard.eyeHeight = Mathf.Clamp(bounds.size.y * 0.75f, 1f, 1.8f);
        guard.attackRange = 2f;
        guard.attackExitRange = 2.5f;
        guard.attackCooldown = 1.5f;
        guard.damage = 10;
        guard.obstacleMask = 1 << LayerMask.NameToLayer("Default");
        guard.arenaPadding = 3f;
        guard.animator = sentinel.GetComponentInChildren<Animator>();
        if (guard.animator != null)
            guard.animator.applyRootMotion = false;
        EditorUtility.SetDirty(agent);
        PrefabUtility.RecordPrefabInstancePropertyModifications(agent);
        EditorUtility.SetDirty(health);
        PrefabUtility.RecordPrefabInstancePropertyModifications(health);
        EditorUtility.SetDirty(death);
        PrefabUtility.RecordPrefabInstancePropertyModifications(death);
        EditorUtility.SetDirty(guard);
        PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
        return guard;
    }

    private static bool LigarSentinela(GameObject sentinel, Transform route)
    {
        if (sentinel == null || route == null)
        {
            Debug.LogWarning("Sentinela ou rota ausente. Crie as rotas e as Sentinelas primeiro.");
            return false;
        }
        Transform[] waypoints = ObterWaypoints(route);
        sentinel = GarantirRaizSentinela(sentinel, sentinel.name, waypoints.Length > 0 ? waypoints[0].position : Vector3.zero);
        AjustarEscalaEApoiar(sentinel, waypoints.Length > 0 ? waypoints[0] : null);
        GuardAI guard = GarantirComponentesSentinela(sentinel);
        guard.waypoints = waypoints;
        if (waypoints.Length > 0)
            guard.spawnPoint = GarantirSpawnPoint(EncontrarPatio(), "SpawnPoint_" + sentinel.name.Substring(sentinel.name.Length - 1), waypoints[0]);
        ConfigurarAreaDaRota(guard, waypoints);
        PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
        EditorUtility.SetDirty(guard);
        return true;
    }

    private static GameObject SubstituirPorPrefab(GameObject original, GameObject prefab, string objectName, Transform[] route)
    {
        Vector3 position = original.transform.position;
        Quaternion rotation = original.transform.rotation;
        GameObject replacement = PrefabUtility.InstantiatePrefab(prefab, original.scene) as GameObject;
        if (replacement == null)
            return original;

        Undo.RegisterCreatedObjectUndo(replacement, "Instanciar prefab " + objectName);
        replacement.name = objectName;
        replacement.transform.SetPositionAndRotation(position, rotation);
        GuardAI guard = replacement.GetComponent<GuardAI>();
        if (guard != null)
        {
            guard.waypoints = route;
            if (route != null && route.Length > 0)
                guard.spawnPoint = GarantirSpawnPoint(EncontrarPatio(), "SpawnPoint_" + objectName.Substring(objectName.Length - 1), route[0]);
            ConfigurarAreaDaRota(guard, route);
            EditorUtility.SetDirty(guard);
            PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
        }
        Undo.DestroyObjectImmediate(original);
        return replacement;
    }

    private static void ConfigurarAreaDaRota(GuardAI guard, Transform[] waypoints)
    {
        if (guard == null || waypoints == null || waypoints.Length == 0)
            return;

        Bounds area = new Bounds(waypoints[0].position, Vector3.zero);
        for (int i = 1; i < waypoints.Length; i++)
            area.Encapsulate(waypoints[i].position);

        Vector3 min = area.min;
        Vector3 max = area.max;
        float padding = guard.arenaPadding;
        min.x -= padding;
        min.z -= padding;
        max.x += padding;
        max.z += padding;
        min.y = waypoints[0].position.y - 1f;
        max.y = waypoints[0].position.y + 4f;
        area.SetMinMax(min, max);

        Collider floor = GameObject.Find("Chao_Patio")?.GetComponent<Collider>();
        if (floor != null)
        {
            Bounds floorBounds = floor.bounds;
            min = area.min;
            max = area.max;
            min.x = Mathf.Max(min.x, floorBounds.min.x + 1f);
            max.x = Mathf.Min(max.x, floorBounds.max.x - 1f);
            min.z = Mathf.Max(min.z, floorBounds.min.z + 1f);
            max.z = Mathf.Min(max.z, floorBounds.max.z - 1f);
            area.SetMinMax(min, max);
        }

        Undo.RecordObject(guard, "Limitar Sentinela à sua rota");
        guard.patrolBounds = area;
        guard.limitToPatrolArea = true;
        EditorUtility.SetDirty(guard);
    }

    private static Transform GarantirSpawnPoint(Transform patio, string pointName, Transform waypoint)
    {
        if (patio == null || waypoint == null)
            return null;

        Transform point = patio.Find(pointName);
        if (point == null)
        {
            GameObject spawn = new GameObject(pointName);
            Undo.RegisterCreatedObjectUndo(spawn, "Criar " + pointName);
            spawn.transform.SetParent(patio, true);
            point = spawn.transform;
        }
        Undo.RecordObject(point, "Definir posição do " + pointName);
        point.SetPositionAndRotation(waypoint.position, waypoint.rotation);
        EditorUtility.SetDirty(point);
        return point;
    }

    private static bool ValidarEPosicionarSpawn(GameObject sentinel, Transform spawn, GuardAI guard, Transform[] waypoints)
    {
        if (sentinel == null || spawn == null || guard == null)
            return false;

        Physics.SyncTransforms();
        NavMeshAgent agent = sentinel.GetComponent<NavMeshAgent>();
        if (agent == null || !NavMesh.SamplePosition(spawn.position, out NavMeshHit hit, 0.75f, agent.areaMask))
        {
            Debug.LogError($"{sentinel.name}: {spawn.name} não encontra NavMesh a até 0,75 m. Confira o chão e refaça o bake.", sentinel);
            return false;
        }

        float horizontalError = Vector2.Distance(
            new Vector2(hit.position.x, hit.position.z),
            new Vector2(spawn.position.x, spawn.position.z));
        if (horizontalError > 0.35f)
        {
            Debug.LogError($"{sentinel.name}: {spawn.name} está fora da área navegável por {horizontalError:F2} m; posição preservada para revisão.", spawn);
            return false;
        }

        Vector3 capsuleBottom = hit.position + Vector3.up * (agent.radius + 0.05f);
        Vector3 capsuleTop = hit.position + Vector3.up * Mathf.Max(agent.radius + 0.05f, agent.height - agent.radius);
        Collider[] overlaps = Physics.OverlapCapsule(capsuleBottom, capsuleTop, agent.radius * 0.9f,
            1 << LayerMask.NameToLayer("Default"), QueryTriggerInteraction.Ignore);
        foreach (Collider overlap in overlaps)
        {
            if (overlap.transform == sentinel.transform || overlap.transform.IsChildOf(sentinel.transform))
            {
                continue;
            }

            Debug.LogError($"{sentinel.name}: {spawn.name} está bloqueado por {overlap.name}; posição preservada.", overlap);
            return false;
        }

        Undo.RecordObject(spawn, "Ajustar SpawnPoint ao piso navegável");
        Undo.RecordObject(sentinel.transform, "Posicionar Sentinela no SpawnPoint validado");
        spawn.position = hit.position;
        sentinel.transform.SetPositionAndRotation(hit.position, spawn.rotation);
        guard.spawnPoint = spawn;
        guard.waypoints = waypoints;
        EditorUtility.SetDirty(guard);
        PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
        Physics.SyncTransforms();

        return true;
    }

    private static void LimparMovimentacaoDuplicada(GameObject sentinel)
    {
        foreach (GuardAI childGuard in sentinel.GetComponentsInChildren<GuardAI>(true))
            if (childGuard.gameObject != sentinel)
                Undo.DestroyObjectImmediate(childGuard);

        foreach (NavMeshAgent childAgent in sentinel.GetComponentsInChildren<NavMeshAgent>(true))
            if (childAgent.gameObject != sentinel)
                Undo.DestroyObjectImmediate(childAgent);

        foreach (Rigidbody body in sentinel.GetComponentsInChildren<Rigidbody>(true))
            Undo.DestroyObjectImmediate(body);

        foreach (CharacterController controller in sentinel.GetComponentsInChildren<CharacterController>(true))
            Undo.DestroyObjectImmediate(controller);

        Animator[] animators = sentinel.GetComponentsInChildren<Animator>(true);
        for (int i = 1; i < animators.Length; i++)
        {
            Undo.RecordObject(animators[i], "Desativar Animator duplicado da Sentinela");
            animators[i].enabled = false;
        }
    }

    private static void CorrigirPrefabSalvo()
    {
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath))
            return;

        GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            foreach (GuardAI childGuard in contents.GetComponentsInChildren<GuardAI>(true))
                if (childGuard.gameObject != contents)
                    Object.DestroyImmediate(childGuard);
            foreach (NavMeshAgent childAgent in contents.GetComponentsInChildren<NavMeshAgent>(true))
                if (childAgent.gameObject != contents)
                    Object.DestroyImmediate(childAgent);
            foreach (Rigidbody body in contents.GetComponentsInChildren<Rigidbody>(true))
                Object.DestroyImmediate(body);
            foreach (CharacterController controller in contents.GetComponentsInChildren<CharacterController>(true))
                Object.DestroyImmediate(controller);

            Animator[] animators = contents.GetComponentsInChildren<Animator>(true);
            for (int i = 1; i < animators.Length; i++)
                animators[i].enabled = false;

            GuardAI guard = contents.GetComponent<GuardAI>();
            NavMeshAgent agent = contents.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
                agent.speed = 1.8f;
                agent.acceleration = 5f;
                agent.angularSpeed = 230f;
                agent.radius = settings.agentRadius;
                agent.height = settings.agentHeight;
                agent.autoRepath = false;
                agent.updateRotation = false;
            }
            if (guard != null)
            {
                guard.waypoints = null;
                guard.spawnPoint = null;
                guard.animator = contents.GetComponentInChildren<Animator>();
                if (guard.animator != null)
                    guard.animator.applyRootMotion = false;
            }
            PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static Transform[] ObterWaypoints(Transform route)
    {
        if (route == null)
            return new Transform[0];
        List<Transform> points = new List<Transform>();
        foreach (Transform child in route)
            points.Add(child);
        points.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return points.ToArray();
    }

    private static GameObject[] EncontrarObjetosDaCena()
    {
        List<GameObject> objects = new List<GameObject>();
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            ColetarRecursivo(root.transform, objects);
        return objects.ToArray();
    }

    private static void ColetarRecursivo(Transform current, List<GameObject> objects)
    {
        objects.Add(current.gameObject);
        foreach (Transform child in current)
            ColetarRecursivo(child, objects);
    }

    private static GameObject GarantirRaizSentinela(GameObject model, string objectName, Vector3 floorPosition)
    {
        if (model.transform.Find("Visual_Sentinela") != null)
            return model;
        if (model.GetComponentInChildren<Renderer>() == null)
            return model;

        Bounds modelBounds = CalcularBounds(model);
        float oldScaleY = Mathf.Max(0.001f, Mathf.Abs(model.transform.lossyScale.y));
        float pivotToFeet = (model.transform.position.y - modelBounds.min.y) / oldScaleY;
        Quaternion rotation = model.transform.rotation;
        GameObject root = new GameObject(objectName);
        Undo.RegisterCreatedObjectUndo(root, "Criar raiz de navegação de " + objectName);
        root.transform.SetPositionAndRotation(floorPosition, rotation);
        root.transform.localScale = Vector3.one * 2f;

        RemoverComponentesDoModelo<GuardAI>(model);
        RemoverComponentesDoModelo<NavMeshAgent>(model);
        RemoverComponentesDoModelo<Health>(model);
        RemoverComponentesDoModelo<DisableOnDeath>(model);
        Undo.SetTransformParent(model.transform, root.transform, "Separar visual e raiz de navegação");
        Undo.RecordObject(model, "Renomear visual da Sentinela");
        Undo.RecordObject(model.transform, "Apoiar visual da Sentinela no chão");
        model.name = "Visual_Sentinela";
        model.transform.localPosition = Vector3.up * pivotToFeet;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;
        return root;
    }

    private static void AjustarEscalaEApoiar(GameObject target, Transform waypoint)
    {
        Undo.RecordObject(target.transform, "Aplicar escala 2 à Sentinela");
        target.transform.localScale = Vector3.one * 2f;
        Vector3 position = waypoint != null ? waypoint.position : target.transform.position;
        position.y = waypoint != null ? waypoint.position.y : 0f;
        target.transform.position = position;
        Physics.SyncTransforms();

        Transform visual = target.transform.Find("Visual_Sentinela");
        if (visual != null)
        {
            Bounds bounds = CalcularBounds(target);
            float scaleY = Mathf.Max(0.001f, Mathf.Abs(target.transform.lossyScale.y));
            Undo.RecordObject(visual, "Apoiar pés da Sentinela no piso");
            visual.localPosition += Vector3.up * ((position.y - bounds.min.y) / scaleY);
        }
        Physics.SyncTransforms();
    }

    private static void RemoverComponenteDoModelo<T>(GameObject model) where T : Component
    {
        T component = model.GetComponent<T>();
        if (component != null)
            Undo.DestroyObjectImmediate(component);
    }

    private static void RemoverComponentesDoModelo<T>(GameObject model) where T : Component
    {
        foreach (T component in model.GetComponentsInChildren<T>(true))
            Undo.DestroyObjectImmediate(component);
    }

    private static Bounds CalcularBounds(GameObject target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return new Bounds(target.transform.position, Vector3.one);
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void GarantirTagEnemy()
    {
        if (System.Array.IndexOf(UnityEditorInternal.InternalEditorUtility.tags, "Enemy") < 0)
            UnityEditorInternal.InternalEditorUtility.AddTag("Enemy");
    }

    private static void DefinirLayerRecursivo(Transform root, int layer)
    {
        Undo.RecordObject(root.gameObject, "Aplicar layer Enemy");
        root.gameObject.layer = layer;
        foreach (Transform child in root)
            DefinirLayerRecursivo(child, layer);
    }

    private static void GarantirPasta(string path)
    {
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static void MarcarCena(GameObject target)
    {
        EditorSceneManager.MarkSceneDirty(target.scene);
        Selection.activeGameObject = target;
    }
}
