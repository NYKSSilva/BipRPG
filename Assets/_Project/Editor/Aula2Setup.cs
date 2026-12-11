using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class Aula2Setup
{
    public const int BipMaxHealth = 120;
    private const string DataPath = "Assets/_Project/Data";
    private const string PrefabPath = "Assets/_Project/Prefabs";
    private const string CharacterPath = "Assets/_Project/Art/Characters";

    [MenuItem("BipRPG/Aula 2/Montar Aula 2")]
    private static void MontarAula2()
    {
        if (EditorApplication.isPlaying)
            return;

        Aula1Setup.AdicionarBipNaCena();
        GameObject player = EncontrarPlayer();
        if (player == null)
        {
            Debug.LogError("Não foi possível localizar o Bip. Confira se Bip.glb foi importado e tente novamente.");
            return;
        }

        ConfigurarCameraDoBip();
        Health health = GarantirHealth(player, BipMaxHealth);
        Canvas canvas = GarantirCanvas();
        GarantirBarraDeVida(canvas, health);
        DialogueData dialogue = GarantirDialogo();
        DialogueUI dialogueUI = GarantirCaixaDeDialogo(canvas, player.GetComponent<PlayerMovement>());
        GameObject lumen = GarantirLumen(canvas, dialogue, dialogueUI);
        PrepararCombate(player);
        CriarDummy();
        EditorSceneManager.MarkSceneDirty(player.scene);
        Selection.activeGameObject = player;
        Debug.Log("Aula 2 montada: vida, diálogo com Lumen, combate, Dummy e câmera orbitante. Salve a cena antes do Play.");
    }

    [MenuItem("BipRPG/Aula 2/Criar Barra de Vida")]
    private static void MenuBarra()
    {
        GameObject player = EncontrarPlayer();
        if (player == null) { Debug.LogError("Adicione o Bip à cena primeiro."); return; }
        GarantirBarraDeVida(GarantirCanvas(), GarantirHealth(player, BipMaxHealth));
        MarcarCena(player);
    }

    [MenuItem("BipRPG/Aula 2/Criar Falas do Lumen")]
    private static void MenuDialogo() => GarantirDialogo();

    [MenuItem("BipRPG/Aula 2/Criar Caixa de Diálogo")]
    private static void MenuCaixa()
    {
        GameObject player = EncontrarPlayer();
        if (player == null) { Debug.LogError("Adicione o Bip à cena primeiro."); return; }
        GarantirCaixaDeDialogo(GarantirCanvas(), player.GetComponent<PlayerMovement>());
        MarcarCena(player);
    }

    [MenuItem("BipRPG/Aula 2/Configurar Lumen")]
    private static void MenuLumen()
    {
        GameObject player = EncontrarPlayer();
        if (player == null) { Debug.LogError("Adicione o Bip à cena primeiro."); return; }
        DialogueData dialogue = GarantirDialogo();
        Canvas canvas = GarantirCanvas();
        DialogueUI ui = GarantirCaixaDeDialogo(canvas, player.GetComponent<PlayerMovement>());
        GarantirLumen(canvas, dialogue, ui);
        MarcarCena(player);
    }

    [MenuItem("BipRPG/Aula 2/Preparar Combate")]
    private static void MenuCombate()
    {
        GameObject player = EncontrarPlayer();
        if (player == null) { Debug.LogError("Adicione o Bip à cena primeiro."); return; }
        PrepararCombate(player);
        MarcarCena(player);
    }

    [MenuItem("BipRPG/Aula 2/Criar Dummy")]
    private static void MenuDummy() => CriarDummy();

    [MenuItem("BipRPG/Aula 2/Configurar Câmera do Bip")]
    public static void ConfigurarCameraDoBip()
    {
        if (EditorApplication.isPlaying)
            return;
        GameObject player = EncontrarPlayer();
        Camera camera = Camera.main;
        if (player == null || camera == null)
            return;

        PlayerCameraController orbit = camera.GetComponent<PlayerCameraController>();
        if (orbit == null)
            orbit = Undo.AddComponent<PlayerCameraController>(camera.gameObject);
        Undo.RecordObject(camera.transform, "Posicionar câmera no Bip");
        Undo.RecordObject(orbit, "Configurar câmera orbitante do Bip");
        CharacterController controller = player.GetComponent<CharacterController>();
        orbit.targetOffset = controller != null ? controller.center : new Vector3(0f, 0.9f, 0f);
        orbit.SetTarget(player.transform);
        orbit.distance = 5f;
        orbit.minDistance = 2f;
        orbit.maxDistance = 8f;
        orbit.sensitivity = 0.12f;
        orbit.followSmoothTime = 0.08f;
        orbit.obstacleMask = ~(1 << LayerMask.NameToLayer("Player"));

        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (movement != null)
        {
            Undo.RecordObject(movement, "Ligar câmera à movimentação do Bip");
            movement.cam = camera;
        }
        EditorSceneManager.MarkSceneDirty(player.scene);
    }

    private static Health GarantirHealth(GameObject target, int maxHealth)
    {
        Health health = target.GetComponent<Health>();
        if (health == null)
            health = Undo.AddComponent<Health>(target);
        Undo.RecordObject(health, "Configurar vida");
        health.maxHealth = maxHealth;
        EditorUtility.SetDirty(health);
        return health;
    }

    private static Canvas GarantirCanvas()
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas != null)
            return canvas;

        GameObject root = new GameObject("HUD_BipRPG", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(root, "Criar HUD BipRPG");
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        return canvas;
    }

    private static void GarantirBarraDeVida(Canvas canvas, Health health)
    {
        Transform existing = canvas.transform.Find("HealthBar");
        if (existing != null)
        {
            HealthBar known = existing.GetComponent<HealthBar>();
            if (known != null) { known.health = health; known.slider = existing.GetComponent<Slider>(); EditorUtility.SetDirty(known); return; }
        }

        GameObject bar = new GameObject("HealthBar", typeof(RectTransform), typeof(Slider), typeof(HealthBar));
        Undo.RegisterCreatedObjectUndo(bar, "Criar barra de vida");
        bar.transform.SetParent(canvas.transform, false);
        RectTransform rect = bar.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(30f, -30f);
        rect.sizeDelta = new Vector2(320f, 28f);
        Slider slider = bar.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.interactable = false;
        GameObject background = CriarImagem("Background", bar.transform, new Color(0.08f, 0.1f, 0.14f, 0.9f));
        ConfigurarPreenchimento(background.GetComponent<RectTransform>(), false);
        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(bar.transform, false);
        RectTransform fillRect = fillArea.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(3f, 3f); fillRect.offsetMax = new Vector2(-3f, -3f);
        GameObject fill = CriarImagem("Fill", fillArea.transform, new Color(0.1f, 0.85f, 1f));
        ConfigurarPreenchimento(fill.GetComponent<RectTransform>(), true);
        slider.fillRect = fill.GetComponent<RectTransform>();
        HealthBar healthBar = bar.GetComponent<HealthBar>();
        healthBar.slider = slider; healthBar.health = health;
        EditorUtility.SetDirty(healthBar);
    }

    private static void ConfigurarPreenchimento(RectTransform rect, bool fill)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = fill ? Vector2.one : Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static DialogueData GarantirDialogo()
    {
        GarantirPasta(DataPath);
        DialogueData dialogue = AssetDatabase.LoadAssetAtPath<DialogueData>(DataPath + "/Lumen_Intro.asset");
        if (dialogue != null)
            return dialogue;

        dialogue = ScriptableObject.CreateInstance<DialogueData>();
        dialogue.speakerName = "Arcano Lumen";
        dialogue.unlocksLightPulse = true;
        dialogue.lines = new List<DialogueLine>
        {
            new DialogueLine { text = "Bip! Você ainda brilha azul." },
            new DialogueLine { text = "O Imperador Rubro roubou o Núcleo Aurora." },
            new DialogueLine { text = "Leve o Pulso de Luz. Use quando ele baixar a guarda." }
        };
        AssetDatabase.CreateAsset(dialogue, DataPath + "/Lumen_Intro.asset");
        AssetDatabase.SaveAssets();
        return dialogue;
    }

    private static DialogueUI GarantirCaixaDeDialogo(Canvas canvas, PlayerMovement movement)
    {
        DialogueUI ui = Object.FindAnyObjectByType<DialogueUI>();
        if (ui == null)
        {
            GameObject owner = new GameObject("DialogueUI");
            Undo.RegisterCreatedObjectUndo(owner, "Criar sistema de diálogo");
            ui = Undo.AddComponent<DialogueUI>(owner);
        }
        Transform panelTransform = canvas.transform.Find("DialoguePanel");
        GameObject panel;
        if (panelTransform == null)
        {
            panel = CriarImagem("DialoguePanel", canvas.transform, new Color(0.025f, 0.045f, 0.09f, 0.94f));
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.08f, 0.04f); rect.anchorMax = new Vector2(0.92f, 0.28f);
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            CriarTexto("NameText", panel.transform, "Arcano Lumen", 30, TextAnchor.UpperLeft, new Vector2(30f, -20f), new Vector2(-60f, 50f));
            CriarTexto("LineText", panel.transform, "", 25, TextAnchor.UpperLeft, new Vector2(30f, -75f), new Vector2(-60f, 140f));
        }
        else panel = panelTransform.gameObject;

        ui.panel = panel;
        ui.nameText = panel.transform.Find("NameText")?.GetComponent<Text>();
        ui.lineText = panel.transform.Find("LineText")?.GetComponent<Text>();
        ui.playerMovement = movement;
        ui.objectivePrompt = GarantirObjetivoInicial(canvas);
        panel.SetActive(false);
        EditorUtility.SetDirty(ui);
        return ui;
    }

    private static GameObject GarantirLumen(Canvas canvas, DialogueData dialogue, DialogueUI ui)
    {
        GameObject lumen = GameObject.Find("Arcano_Lumen");
        if (lumen == null)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath + "/Arcano_Lumen.glb");
            if (model == null)
            {
                Debug.LogWarning("Arcano_Lumen.glb não encontrado; importe o modelo na pasta Art/Characters para criar o NPC.");
                return null;
            }
            lumen = PrefabUtility.InstantiatePrefab(model, EditorSceneManager.GetActiveScene()) as GameObject;
            if (lumen == null) return null;
            Undo.RegisterCreatedObjectUndo(lumen, "Adicionar Arcano Lumen");
            lumen.name = "Arcano_Lumen";
            lumen.transform.position = new Vector3(3f, 0f, 2f);
            AlinharPelosAoChao(lumen);
        }

        SphereCollider trigger = lumen.GetComponent<SphereCollider>();
        if (trigger == null) trigger = Undo.AddComponent<SphereCollider>(lumen);
        trigger.isTrigger = true;
        trigger.radius = 2.5f;
        Rigidbody body = lumen.GetComponent<Rigidbody>();
        if (body == null) body = Undo.AddComponent<Rigidbody>(lumen);
        body.isKinematic = true; body.useGravity = false;
        Interactable interactable = lumen.GetComponent<Interactable>();
        if (interactable == null) interactable = Undo.AddComponent<Interactable>(lumen);
        interactable.dialogue = dialogue;
        interactable.prompt = GarantirPrompt(canvas);
        interactable.lookPivot = lumen.transform;
        interactable.turnSpeed = 540f;
        interactable.lookYawOffset = 0f;
        EditorUtility.SetDirty(interactable);
        return lumen;
    }

    private static Text GarantirPrompt(Canvas canvas)
    {
        Transform found = canvas.transform.Find("InteractPrompt");
        if (found != null)
        {
            Text existing = found.GetComponent<Text>();
            if (existing != null) existing.text = "Pressione E para falar com Arcano Lumen";
            return existing;
        }
        Text prompt = CriarTexto("InteractPrompt", canvas.transform, "Pressione E para falar com Arcano Lumen", 26, TextAnchor.MiddleCenter, new Vector2(-240f, 90f), new Vector2(480f, 60f));
        RectTransform rect = prompt.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f); rect.anchorMax = new Vector2(0.5f, 0f);
        prompt.gameObject.SetActive(false);
        return prompt;
    }

    private static GameObject GarantirObjetivoInicial(Canvas canvas)
    {
        Transform found = canvas.transform.Find("ObjectivePrompt");
        GameObject panel;
        if (found == null)
            panel = CriarImagem("ObjectivePrompt", canvas.transform, new Color(0.025f, 0.07f, 0.13f, 0.9f));
        else
            panel = found.gameObject;

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 1f);
        panelRect.pivot = new Vector2(0.5f, 1f);
        panelRect.anchoredPosition = new Vector2(0f, -28f);
        panelRect.sizeDelta = new Vector2(900f, 72f);
        Image panelImage = panel.GetComponent<Image>();
        if (panelImage != null) panelImage.raycastTarget = false;

        Transform textTransform = panel.transform.Find("ObjectiveText");
        Text objective = textTransform != null ? textTransform.GetComponent<Text>() : null;
        if (objective == null)
            objective = CriarTexto("ObjectiveText", panel.transform, "", 23, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero);
        RectTransform textRect = objective.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.offsetMin = new Vector2(18f, 6f);
        textRect.offsetMax = new Vector2(-18f, -6f);
        objective.text = "OBJETIVO: Vá até o Arcano Lumen e pressione E para conversar.";
        objective.fontSize = 23;
        objective.fontStyle = FontStyle.Bold;
        objective.alignment = TextAnchor.MiddleCenter;
        objective.color = new Color(0.66f, 0.91f, 1f);
        objective.raycastTarget = false;
        panel.SetActive(true);
        return panel;
    }

    private static void PrepararCombate(GameObject player)
    {
        int enemyLayer = GarantirLayer("Enemy");
        Transform visual = EncontrarAnimator(player.transform)?.transform;
        if (visual == null) visual = player.transform;
        Transform hit = EncontrarOuCriarFilho(player.transform, "HitPoint", new Vector3(0f, 1f, 1f));
        Transform fire = EncontrarOuCriarFilho(player.transform, "FirePoint", new Vector3(0f, 1.1f, 0.55f));

        PlayerCombat combat = visual.GetComponent<PlayerCombat>();
        if (combat == null) combat = Undo.AddComponent<PlayerCombat>(visual.gameObject);
        combat.animator = visual.GetComponent<Animator>();
        combat.hitPoint = hit; combat.firePoint = fire;
        combat.enemyMask = 1 << enemyLayer;
        combat.pulsePrefab = GarantirPrefabPulso();
        EditorUtility.SetDirty(combat);
        ConfigurarAttackAnimator(combat.animator);
    }

    private static LightPulse GarantirPrefabPulso()
    {
        GarantirPasta(PrefabPath);
        LightPulse saved = AssetDatabase.LoadAssetAtPath<LightPulse>(PrefabPath + "/LightPulse.prefab");
        if (saved != null) return saved;
        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphere.name = "LightPulse";
        sphere.transform.localScale = Vector3.one * 0.4f;
        Collider collider = sphere.GetComponent<Collider>();
        collider.isTrigger = true;
        Rigidbody body = sphere.AddComponent<Rigidbody>();
        body.useGravity = false;
        LightPulse pulse = sphere.AddComponent<LightPulse>();
        pulse.damage = 15; pulse.lifetime = 3f;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader);
        material.name = "LightPulse_Cyan";
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", new Color(0.1f, 0.85f, 1f));
        if (material.HasProperty("_Color")) material.SetColor("_Color", new Color(0.1f, 0.85f, 1f));
        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(0.05f, 0.8f, 1f) * 3f);
        }
        AssetDatabase.CreateAsset(material, PrefabPath + "/LightPulse_Cyan.mat");
        sphere.GetComponent<Renderer>().sharedMaterial = material;
        PrefabUtility.SaveAsPrefabAsset(sphere, PrefabPath + "/LightPulse.prefab");
        Object.DestroyImmediate(sphere);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<LightPulse>(PrefabPath + "/LightPulse.prefab");
    }

    private static void ConfigurarAttackAnimator(Animator animator)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
            return;
        AnimatorController controller = animator.runtimeAnimatorController as AnimatorController;
        if (controller == null) return;
        bool hasAttack = false;
        foreach (AnimatorControllerParameter parameter in controller.parameters)
            if (parameter.name == "Attack" && parameter.type == AnimatorControllerParameterType.Trigger) hasAttack = true;
        if (!hasAttack) controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        AnimatorState locomotion = null;
        Vector3 locomotionPosition = Vector3.zero;
        foreach (ChildAnimatorState state in machine.states)
            if (state.state.motion is BlendTree) { locomotion = state.state; locomotionPosition = state.position; break; }
        if (locomotion == null) return;

        AnimationClip attackClip = CriarOuAtualizarClipAtaque(animator.transform);
        AnimatorState attackState = null;
        foreach (ChildAnimatorState state in machine.states)
            if (state.state.name == "Ataque") { attackState = state.state; break; }
        if (attackState == null)
            attackState = machine.AddState("Ataque", new Vector3(locomotionPosition.x + 240f, locomotionPosition.y, 0f));
        attackState.motion = attackClip;

        bool hasAttackTransition = false;
        foreach (AnimatorStateTransition transition in machine.anyStateTransitions)
            if (transition.destinationState == attackState) hasAttackTransition = true;
        if (!hasAttackTransition)
        {
            AnimatorStateTransition enter = machine.AddAnyStateTransition(attackState);
            enter.hasExitTime = false;
            enter.duration = 0.08f;
            enter.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        }

        bool hasReturn = false;
        foreach (AnimatorStateTransition transition in attackState.transitions)
            if (transition.destinationState == locomotion) hasReturn = true;
        if (!hasReturn)
        {
            AnimatorStateTransition exit = attackState.AddTransition(locomotion);
            exit.hasExitTime = true;
            exit.exitTime = 0.95f;
            exit.duration = 0.12f;
        }
        EditorUtility.SetDirty(controller);
    }

    private static AnimationClip CriarOuAtualizarClipAtaque(Transform visual)
    {
        string path = CharacterPath + "/Bip_Attack_Auto.anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool isNew = clip == null;
        if (isNew)
            clip = new AnimationClip { name = "Bip_Attack_Auto", frameRate = 30f };
        else
            Undo.RecordObject(clip, "Remover inclinação do ataque do Bip");

        clip.ClearCurves();
        float baseY = visual.localPosition.y;
        AnimationCurve posicaoEstavel = AnimationCurve.Constant(0f, 0.7f, baseY);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "m_LocalPosition.y"), posicaoEstavel);
        AnimationEvent hit = new AnimationEvent { time = 0.28f, functionName = "DealMeleeDamage" };
        AnimationUtility.SetAnimationEvents(clip, new[] { hit });
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        if (isNew)
            AssetDatabase.CreateAsset(clip, path);
        else
            EditorUtility.SetDirty(clip);
        return clip;
    }

    private static void CriarDummy()
    {
        GameObject dummy = GameObject.Find("Dummy_Treino");
        if (dummy == null)
        {
            dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Undo.RegisterCreatedObjectUndo(dummy, "Criar Dummy de treino");
            dummy.name = "Dummy_Treino";
            dummy.transform.position = new Vector3(5f, 1f, 5f);
        }
        dummy.layer = GarantirLayer("Enemy");
        Health health = dummy.GetComponent<Health>();
        if (health == null) health = Undo.AddComponent<Health>(dummy);
        health.maxHealth = 60;
        DisableOnDeath disable = dummy.GetComponent<DisableOnDeath>();
        if (disable == null) disable = Undo.AddComponent<DisableOnDeath>(dummy);
        disable.health = health;
        EditorUtility.SetDirty(health); EditorUtility.SetDirty(disable);
        EditorSceneManager.MarkSceneDirty(dummy.scene);
    }

    private static int GarantirLayer(string name)
    {
        for (int i = 8; i < 32; i++)
            if (LayerMask.LayerToName(i) == name) return i;
        SerializedObject tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tags.FindProperty("layers");
        for (int i = 8; i < 32; i++)
        {
            SerializedProperty entry = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(entry.stringValue)) { entry.stringValue = name; tags.ApplyModifiedProperties(); return i; }
        }
        Debug.LogError("Não há slots de layer vazios para criar Enemy.");
        return 0;
    }

    private static GameObject EncontrarPlayer()
    {
        GameObject tagged = GameObject.FindGameObjectWithTag("Player");
        if (tagged != null && tagged.GetComponent<PlayerMovement>() != null) return tagged;
        PlayerMovement movement = Object.FindAnyObjectByType<PlayerMovement>();
        return movement != null ? movement.gameObject : null;
    }

    private static Animator EncontrarAnimator(Transform root)
    {
        foreach (Animator animator in root.GetComponentsInChildren<Animator>(true))
            return animator;
        return null;
    }

    private static Transform EncontrarOuCriarFilho(Transform parent, string name, Vector3 position)
    {
        Transform child = parent.Find(name);
        if (child != null) return child;
        GameObject go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, "Criar " + name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        return go.transform;
    }

    private static GameObject CriarImagem(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(go, "Criar interface " + name);
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        return go;
    }

    private static Text CriarTexto(string name, Transform parent, string value, int size, TextAnchor align, Vector2 offset, Vector2 dimensions)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        Undo.RegisterCreatedObjectUndo(go, "Criar texto " + name);
        go.transform.SetParent(parent, false);
        Text text = go.GetComponent<Text>();
        text.text = value; text.fontSize = size; text.alignment = align;
        text.color = Color.white; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f); rect.anchoredPosition = offset; rect.sizeDelta = dimensions;
        return text;
    }

    private static void AlinharPelosAoChao(GameObject target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        target.transform.position -= new Vector3(0f, bounds.min.y, 0f);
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
