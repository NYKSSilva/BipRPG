using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Aula4CombatSetup
{
    private const string SentinelPrefabPath = "Assets/_Project/Prefabs/Sentinela.prefab";

    [MenuItem("BipRPG/Aula 4/Preparar Mira, Combate e Vida dos Sentinelas")]
    private static void PrepararCombate()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Pare o Play Mode antes de preparar o combate.");
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Camera camera = Camera.main;
        if (player == null || camera == null)
        {
            Debug.LogError("Abra a cena principal e confirme que o Bip e a câmera MainCamera estão presentes.");
            return;
        }

        Aula3Setup.AuditarECorrigirSentinelas();
        AtualizarPrefabSentinela();
        Canvas hud = GarantirCanvasDaMira();
        GameObject reticle = GarantirReticulo(hud);
        PlayerCameraController cameraController = GarantirCamera(camera, player, reticle);
        PlayerMovement movement = ConfigurarMovimento(player, camera, cameraController);
        PlayerCombat combat = ConfigurarCombate(player, camera, cameraController);
        ConfigurarAnimator(combat.animator);
        ConfigurarSentinelasDaCena(camera);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = player;
        Debug.Log("Aula 4 preparada: spawn e NavMesh revalidados; botão direito mira, botão esquerdo dispara, Q mantém o pulso e o ataque corpo a corpo segue no teclado/controle. Salve a cena antes do Play.");
    }

    private static void AtualizarPrefabSentinela()
    {
        if (!AssetDatabase.LoadAssetAtPath<GameObject>(SentinelPrefabPath))
        {
            Debug.LogWarning("Prefab Sentinela.prefab ausente. As instâncias da cena ainda serão configuradas.");
            return;
        }

        GameObject contents = PrefabUtility.LoadPrefabContents(SentinelPrefabPath);
        try
        {
            GuardAI guard = contents.GetComponent<GuardAI>();
            NavMeshAgent agent = contents.GetComponent<NavMeshAgent>();
            Health health = contents.GetComponent<Health>();
            if (health == null)
            {
                health = contents.AddComponent<Health>();
                health.maxHealth = 60;
            }
            if (guard == null)
                guard = contents.AddComponent<GuardAI>();
            if (agent == null)
                agent = contents.AddComponent<NavMeshAgent>();

            LimparMovimentacaoExtra(contents, false);
            ConfigurarAgente(agent, false);
            ConfigurarColliderSentinela(contents, agent, false);
            ConfigurarSentinela(guard, health, contents.GetComponentInChildren<Animator>(), false);
            GarantirMorteControlada(contents, health, contents.GetComponentInChildren<Animator>(), false);
            GarantirFeedbackDeDano(contents, health, false);
            GarantirBarraDeVidaMundo(contents, health, false);

            PrefabUtility.SaveAsPrefabAsset(contents, SentinelPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static void ConfigurarSentinelasDaCena(Camera camera)
    {
        GuardAI[] guards = Object.FindObjectsByType<GuardAI>();
        foreach (GuardAI guard in guards)
        {
            if (guard == null)
                continue;

            LimparMovimentacaoExtra(guard.gameObject, true);
            NavMeshAgent agent = guard.GetComponent<NavMeshAgent>();
            if (agent == null)
                agent = Undo.AddComponent<NavMeshAgent>(guard.gameObject);
            ConfigurarAgente(agent, true);
            ConfigurarColliderSentinela(guard.gameObject, agent, true);

            Health health = guard.GetComponent<Health>();
            if (health == null)
            {
                health = Undo.AddComponent<Health>(guard.gameObject);
                health.maxHealth = 60;
            }
            ConfigurarSentinela(guard, health, guard.GetComponentInChildren<Animator>(), true);
            GarantirMorteControlada(guard.gameObject, health, guard.GetComponentInChildren<Animator>(), true);
            GarantirFeedbackDeDano(guard.gameObject, health, true);
            GarantirBarraDeVidaMundo(guard.gameObject, health, true);
        }
    }

    private static void LimparMovimentacaoExtra(GameObject sentinel, bool useUndo)
    {
        foreach (GuardAI child in sentinel.GetComponentsInChildren<GuardAI>(true))
            if (child.gameObject != sentinel)
                DestruirComUndo(child, useUndo);
        foreach (NavMeshAgent child in sentinel.GetComponentsInChildren<NavMeshAgent>(true))
            if (child.gameObject != sentinel)
                DestruirComUndo(child, useUndo);
        foreach (Rigidbody body in sentinel.GetComponentsInChildren<Rigidbody>(true))
        {
            if (!body.isKinematic && body.gameObject == sentinel)
            {
                if (useUndo)
                    Undo.RecordObject(body, "Tornar física da Sentinela compatível com NavMesh");
                body.isKinematic = true;
                body.useGravity = false;
            }
            else if (!body.isKinematic)
            {
                DestruirComUndo(body, useUndo);
            }
        }
        foreach (CharacterController controller in sentinel.GetComponentsInChildren<CharacterController>(true))
            DestruirComUndo(controller, useUndo);
    }

    private static void DestruirComUndo(Component component, bool useUndo)
    {
        if (useUndo)
            Undo.DestroyObjectImmediate(component);
        else
            Object.DestroyImmediate(component);
    }

    private static void ConfigurarAgente(NavMeshAgent agent, bool useUndo)
    {
        NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
        if (useUndo)
            Undo.RecordObject(agent, "Ajustar velocidade da Sentinela");
        agent.speed = 1.8f;
        agent.acceleration = 5f;
        agent.angularSpeed = 230f;
        agent.stoppingDistance = 0.2f;
        agent.radius = settings.agentRadius;
        agent.height = settings.agentHeight;
        agent.baseOffset = 0f;
        agent.autoBraking = true;
        agent.autoRepath = false;
        agent.updatePosition = true;
        agent.updateRotation = false;
        if (useUndo)
        {
            EditorUtility.SetDirty(agent);
            PrefabUtility.RecordPrefabInstancePropertyModifications(agent);
        }
    }

    private static void ConfigurarColliderSentinela(GameObject sentinel, NavMeshAgent agent, bool useUndo)
    {
        CapsuleCollider capsule = sentinel.GetComponent<CapsuleCollider>();
        if (capsule == null)
            capsule = useUndo ? Undo.AddComponent<CapsuleCollider>(sentinel) : sentinel.AddComponent<CapsuleCollider>();

        if (useUndo)
            Undo.RecordObject(capsule, "Configurar colisão da Sentinela");
        float scaleY = Mathf.Max(0.001f, Mathf.Abs(sentinel.transform.lossyScale.y));
        float scaleXZ = Mathf.Max(0.001f, Mathf.Max(Mathf.Abs(sentinel.transform.lossyScale.x), Mathf.Abs(sentinel.transform.lossyScale.z)));
        capsule.direction = 1;
        capsule.height = agent.height / scaleY;
        capsule.radius = agent.radius / scaleXZ;
        capsule.center = new Vector3(0f, capsule.height * 0.5f, 0f);
        capsule.isTrigger = false;
        if (useUndo)
        {
            EditorUtility.SetDirty(capsule);
            PrefabUtility.RecordPrefabInstancePropertyModifications(capsule);
        }
    }

    private static void ConfigurarSentinela(GuardAI guard, Health health, Animator animator, bool useUndo)
    {
        if (useUndo)
            Undo.RecordObject(guard, "Configurar IA da Sentinela");
        guard.patrolSpeed = 1.8f;
        guard.chaseSpeed = 6.2f;
        guard.destinationUpdateInterval = 0.25f;
        guard.destinationChangeThreshold = 0.5f;
        guard.animator = animator;
        guard.obstacleMask = 1 << LayerMask.NameToLayer("Default");
        guard.attackCooldown = 1.5f;
        if (useUndo)
        {
            EditorUtility.SetDirty(guard);
            PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
        }

        if (useUndo)
            Undo.RecordObject(health, "Configurar vida da Sentinela");
        if (health.maxHealth < 1)
            health.maxHealth = 60;
        if (useUndo)
        {
            EditorUtility.SetDirty(health);
            PrefabUtility.RecordPrefabInstancePropertyModifications(health);
        }

        if (animator != null)
        {
            if (useUndo)
                Undo.RecordObject(animator, "Desativar Root Motion da Sentinela");
            animator.applyRootMotion = false;
            if (useUndo)
                EditorUtility.SetDirty(animator);
        }
    }

    private static void GarantirMorteControlada(GameObject sentinel, Health health, Animator animator, bool useUndo)
    {
        DisableOnDeath death = sentinel.GetComponent<DisableOnDeath>();
        if (death == null)
            death = useUndo ? Undo.AddComponent<DisableOnDeath>(sentinel) : sentinel.AddComponent<DisableOnDeath>();
        if (useUndo)
            Undo.RecordObject(death, "Configurar morte da Sentinela");
        death.health = health;
        death.animator = animator;
        death.delayBeforeDisable = 0.35f;
        if (useUndo)
        {
            EditorUtility.SetDirty(death);
            PrefabUtility.RecordPrefabInstancePropertyModifications(death);
        }
    }

    private static void GarantirFeedbackDeDano(GameObject sentinel, Health health, bool useUndo)
    {
        DamageFlash flash = sentinel.GetComponent<DamageFlash>();
        if (flash == null)
            flash = useUndo ? Undo.AddComponent<DamageFlash>(sentinel) : sentinel.AddComponent<DamageFlash>();
        if (useUndo)
            Undo.RecordObject(flash, "Configurar efeito de dano da Sentinela");
        flash.health = health;
        if (useUndo)
        {
            EditorUtility.SetDirty(flash);
            PrefabUtility.RecordPrefabInstancePropertyModifications(flash);
        }
    }

    private static void GarantirBarraDeVidaMundo(GameObject sentinel, Health health, bool useUndo)
    {
        Transform existing = sentinel.transform.Find("HealthBar_World");
        GameObject root;
        if (existing == null)
        {
            root = new GameObject("HealthBar_World", typeof(RectTransform), typeof(Canvas), typeof(WorldSpaceHealthBar));
            if (useUndo)
                Undo.RegisterCreatedObjectUndo(root, "Criar barra de vida da Sentinela");
            DefinirPai(root, sentinel.transform, useUndo, "Adicionar barra de vida ao Sentinela");
            root.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one * 0.005f;
        }
        else
        {
            root = existing.gameObject;
        }

        RectTransform canvasRect = root.GetComponent<RectTransform>();
        if (useUndo)
            Undo.RecordObject(canvasRect, "Dimensionar barra de vida World Space");
        canvasRect.sizeDelta = new Vector2(180f, 18f);
        Canvas canvas = root.GetComponent<Canvas>();
        if (useUndo)
            Undo.RecordObject(canvas, "Configurar barra de vida World Space");
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 10;
        WorldSpaceHealthBar billboard = root.GetComponent<WorldSpaceHealthBar>();
        if (useUndo)
            Undo.RecordObject(billboard, "Configurar câmera da barra de vida");
        billboard.canvas = canvas;

        Transform sliderTransform = root.transform.Find("Slider");
        GameObject sliderObject;
        if (sliderTransform == null)
        {
            sliderObject = new GameObject("Slider", typeof(RectTransform), typeof(Slider), typeof(HealthBar));
            if (useUndo)
                Undo.RegisterCreatedObjectUndo(sliderObject, "Criar barra de vida da Sentinela");
            DefinirPai(sliderObject, root.transform, useUndo, "Adicionar controle de vida à barra");
        }
        else
        {
            sliderObject = sliderTransform.gameObject;
        }

        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        if (useUndo)
            Undo.RecordObject(sliderRect, "Dimensionar barra de vida");
        sliderRect.anchorMin = new Vector2(0.5f, 0.5f);
        sliderRect.anchorMax = new Vector2(0.5f, 0.5f);
        sliderRect.pivot = new Vector2(0.5f, 0.5f);
        sliderRect.sizeDelta = new Vector2(180f, 18f);
        Slider slider = sliderObject.GetComponent<Slider>();
        if (useUndo)
            Undo.RecordObject(slider, "Configurar Slider da vida");
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;

        Image background = GarantirImagem("Background", sliderObject.transform, new Color(0.08f, 0.05f, 0.06f, 0.92f), useUndo);
        AjustarImagemEsticada(background.rectTransform, Vector2.zero, Vector2.zero);
        slider.targetGraphic = background;

        Transform fillAreaTransform = sliderObject.transform.Find("Fill Area");
        GameObject fillArea;
        if (fillAreaTransform == null)
        {
            fillArea = new GameObject("Fill Area", typeof(RectTransform));
            if (useUndo)
                Undo.RegisterCreatedObjectUndo(fillArea, "Criar área de preenchimento da barra");
            DefinirPai(fillArea, sliderObject.transform, useUndo, "Adicionar área de preenchimento");
        }
        else
        {
            fillArea = fillAreaTransform.gameObject;
        }
        RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
        if (useUndo)
            Undo.RecordObject(fillAreaRect, "Ajustar preenchimento da barra");
        AjustarImagemEsticada(fillAreaRect, new Vector2(2f, 2f), new Vector2(-2f, -2f));

        Image fill = GarantirImagem("Fill", fillArea.transform, new Color(0.9f, 0.16f, 0.12f, 1f), useUndo);
        AjustarImagemEsticada(fill.rectTransform, Vector2.zero, Vector2.zero);
        slider.fillRect = fill.rectTransform;

        HealthBar healthBar = sliderObject.GetComponent<HealthBar>();
        if (useUndo)
            Undo.RecordObject(healthBar, "Ligar vida à barra");
        healthBar.slider = slider;
        healthBar.health = health;
        // Prefabs resolvem a câmera da cena em Awake; referências de cena não são salvas no asset.
        billboard.targetCamera = useUndo ? Camera.main : null;
        if (useUndo)
        {
            EditorUtility.SetDirty(canvas);
            EditorUtility.SetDirty(billboard);
            EditorUtility.SetDirty(slider);
            EditorUtility.SetDirty(healthBar);
            EditorUtility.SetDirty(root.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(root.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(billboard);
            PrefabUtility.RecordPrefabInstancePropertyModifications(slider);
            PrefabUtility.RecordPrefabInstancePropertyModifications(healthBar);
        }
    }

    private static Image GarantirImagem(string name, Transform parent, Color color, bool useUndo)
    {
        Transform existing = parent.Find(name);
        GameObject imageObject;
        if (existing == null)
        {
            imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            if (useUndo)
                Undo.RegisterCreatedObjectUndo(imageObject, "Criar imagem da interface");
            DefinirPai(imageObject, parent, useUndo, "Adicionar imagem à interface");
        }
        else
        {
            imageObject = existing.gameObject;
        }

        Image image = imageObject.GetComponent<Image>();
        if (useUndo)
            Undo.RecordObject(image, "Configurar imagem da interface");
        image.color = color;
        image.raycastTarget = false;
        if (image.sprite == null)
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        return image;
    }

    private static void AjustarImagemEsticada(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static Canvas GarantirCanvasDaMira()
    {
        Canvas[] canvases = Object.FindObjectsByType<Canvas>();
        foreach (Canvas canvas in canvases)
            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return canvas;

        GameObject root = new GameObject("HUD_Combate", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(root, "Criar HUD de combate");
        Canvas newCanvas = root.GetComponent<Canvas>();
        newCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        return newCanvas;
    }

    private static GameObject GarantirReticulo(Canvas canvas)
    {
        Transform existing = canvas.transform.Find("AimReticle");
        GameObject reticle;
        if (existing == null)
        {
            reticle = new GameObject("AimReticle", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(reticle, "Criar retículo de mira");
            DefinirPai(reticle, canvas.transform, true, "Adicionar retículo à tela");
            RectTransform root = reticle.GetComponent<RectTransform>();
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = new Vector2(32f, 32f);

            Color color = new Color(0.45f, 0.95f, 1f, 0.95f);
            CriarParteReticulo(reticle.transform, "Top", new Vector2(0f, 9f), new Vector2(2f, 7f), color);
            CriarParteReticulo(reticle.transform, "Bottom", new Vector2(0f, -9f), new Vector2(2f, 7f), color);
            CriarParteReticulo(reticle.transform, "Left", new Vector2(-9f, 0f), new Vector2(7f, 2f), color);
            CriarParteReticulo(reticle.transform, "Right", new Vector2(9f, 0f), new Vector2(7f, 2f), color);
            CriarParteReticulo(reticle.transform, "Center", Vector2.zero, new Vector2(3f, 3f), Color.white);
        }
        else
        {
            reticle = existing.gameObject;
        }
        Undo.RecordObject(reticle, "Ocultar retículo fora da mira");
        reticle.SetActive(false);
        return reticle;
    }

    private static void CriarParteReticulo(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        GameObject part = new GameObject(name, typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(part, "Criar parte do retículo");
        DefinirPai(part, parent, true, "Adicionar parte do retículo");
        RectTransform rect = part.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = part.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
    }

    private static PlayerCameraController GarantirCamera(Camera camera, GameObject player, GameObject reticle)
    {
        PlayerCameraController controller = camera.GetComponent<PlayerCameraController>();
        if (controller == null)
            controller = Undo.AddComponent<PlayerCameraController>(camera.gameObject);
        Undo.RecordObject(controller, "Configurar câmera de mira");
        Undo.RecordObject(camera.transform, "Posicionar câmera do Bip");
        CharacterController character = player.GetComponent<CharacterController>();
        controller.targetOffset = character != null ? character.center : new Vector3(0f, 0.9f, 0f);
        controller.aimTargetOffset = new Vector3(0.35f, character != null ? character.height * 0.55f : 1.1f, 0f);
        controller.aimDistance = 3.2f;
        controller.aimTransitionTime = 0.18f;
        controller.distance = 5f;
        controller.minDistance = 1.5f;
        controller.maxDistance = 8f;
        controller.followSmoothTime = 0.08f;
        controller.aimReticle = reticle;
        int playerLayer = LayerMask.NameToLayer("Player");
        controller.obstacleMask = playerLayer >= 0 ? ~(1 << playerLayer) : ~0;
        controller.SetTarget(player.transform);
        EditorUtility.SetDirty(controller);
        PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
        return controller;
    }

    private static PlayerMovement ConfigurarMovimento(GameObject player, Camera camera, PlayerCameraController cameraController)
    {
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (movement == null)
            movement = Undo.AddComponent<PlayerMovement>(player);
        Undo.RecordObject(movement, "Ajustar movimentação do Bip");
        movement.speed = 5.8f;
        movement.sprintMultiplier = 1.4f;
        movement.aimMoveMultiplier = 0.8f;
        movement.acceleration = 24f;
        movement.deceleration = 30f;
        movement.turnSpeed = 720f;
        movement.cam = camera;
        movement.cameraController = cameraController;
        if (movement.animator == null)
            movement.animator = EncontrarAnimator(player.transform);
        EditorUtility.SetDirty(movement);
        PrefabUtility.RecordPrefabInstancePropertyModifications(movement);
        return movement;
    }

    private static PlayerCombat ConfigurarCombate(GameObject player, Camera camera, PlayerCameraController cameraController)
    {
        Animator animator = EncontrarAnimator(player.transform);
        GameObject owner = animator != null ? animator.gameObject : player;
        PlayerCombat combat = player.GetComponentInChildren<PlayerCombat>(true);
        if (combat == null)
            combat = Undo.AddComponent<PlayerCombat>(owner);

        Undo.RecordObject(combat, "Configurar mira e disparo");
        combat.animator = animator;
        combat.playerRoot = player.transform;
        combat.aimCamera = camera;
        combat.cameraController = cameraController;
        combat.hitPoint = GarantirFilho(player.transform, "HitPoint", new Vector3(0f, 1f, 1f));
        combat.firePoint = GarantirFilho(player.transform, "FirePoint", new Vector3(0f, 1.1f, 0.55f));
        combat.enemyMask = 1 << LayerMask.NameToLayer("Enemy");
        combat.pulsePrefab = AssetDatabase.LoadAssetAtPath<LightPulse>("Assets/_Project/Prefabs/LightPulse.prefab");
        combat.pulseSpeed = 18f;
        combat.pulseCooldown = 0.45f;
        combat.aimRange = 80f;
        if (combat.pulsePrefab != null)
        {
            combat.pulsePrefab.lifetime = 5f;
            EditorUtility.SetDirty(combat.pulsePrefab);
        }
        EditorUtility.SetDirty(combat);
        PrefabUtility.RecordPrefabInstancePropertyModifications(combat);

        Health playerHealth = player.GetComponent<Health>();
        if (playerHealth == null)
        {
            playerHealth = Undo.AddComponent<Health>(player);
            playerHealth.maxHealth = 100;
        }
        EditorUtility.SetDirty(playerHealth);
        PrefabUtility.RecordPrefabInstancePropertyModifications(playerHealth);
        AssetDatabase.SaveAssets();
        return combat;
    }

    private static Transform GarantirFilho(Transform parent, string name, Vector3 localPosition)
    {
        Transform child = parent.Find(name);
        if (child != null)
            return child;
        GameObject created = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(created, "Criar ponto " + name);
        DefinirPai(created, parent, true, "Adicionar ponto ao personagem");
        created.transform.localPosition = localPosition;
        return created.transform;
    }

    private static void DefinirPai(GameObject child, Transform parent, bool useUndo, string undoName)
    {
        if (useUndo)
            Undo.SetTransformParent(child.transform, parent, undoName);
        else
            child.transform.SetParent(parent, false);
        child.transform.localPosition = Vector3.zero;
        child.transform.localRotation = Quaternion.identity;
        child.transform.localScale = Vector3.one;
    }

    private static Animator EncontrarAnimator(Transform root)
    {
        Animator animator = root.GetComponent<Animator>();
        return animator != null ? animator : root.GetComponentInChildren<Animator>(true);
    }

    private static void ConfigurarAnimator(Animator animator)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
            return;
        AnimatorController controller = animator.runtimeAnimatorController as AnimatorController;
        if (controller == null)
            return;

        GarantirParametro(controller, "Aim", AnimatorControllerParameterType.Bool);
        GarantirParametro(controller, "Shoot", AnimatorControllerParameterType.Trigger);
        EditorUtility.SetDirty(controller);
    }

    private static void GarantirParametro(AnimatorController controller, string name, AnimatorControllerParameterType type)
    {
        foreach (AnimatorControllerParameter parameter in controller.parameters)
            if (parameter.name == name && parameter.type == type)
                return;
        controller.AddParameter(name, type);
    }
}
