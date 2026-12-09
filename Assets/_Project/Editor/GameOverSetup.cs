using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class GameOverSetup
{
    private const string CanvasName = "BipRPG_GameOverCanvas";
    private const string SystemsName = "BipRPG_GameplaySystems";
    private const int BipMaxHealth = Aula2Setup.BipMaxHealth;

    [MenuItem("BipRPG/Gameplay/Corrigir Game Over e Vida do Bip")]
    private static void Configure()
    {
        if (EditorApplication.isPlaying || !EditorSceneManager.GetActiveScene().IsValid())
        {
            Debug.LogError("Abra a cena do jogo e pare o Play Mode antes de configurar o Dash e o Game Over.");
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null)
        {
            Debug.LogError("Não encontrei o Bip com a tag Player na cena aberta.");
            return;
        }

        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (movement == null) movement = player.GetComponentInChildren<PlayerMovement>(true);
        Health health = player.GetComponent<Health>();
        if (health == null) health = player.GetComponentInChildren<Health>(true);
        if (movement == null || health == null)
        {
            Debug.LogError("O Bip precisa ter PlayerMovement e Health antes de configurar o Game Over.", player);
            return;
        }
        ConfigurarVidaEBarra(health);

        GameObject systems = GameObject.Find(SystemsName);
        if (systems == null)
        {
            systems = new GameObject(SystemsName);
            Undo.RegisterCreatedObjectUndo(systems, "Criar sistemas da partida");
        }
        MatchStatistics statistics = systems.GetComponent<MatchStatistics>();
        if (statistics == null) statistics = Undo.AddComponent<MatchStatistics>(systems);
        GameOverManager manager = systems.GetComponent<GameOverManager>();
        if (manager == null) manager = Undo.AddComponent<GameOverManager>(systems);

        Canvas canvas = FindOrCreateCanvas();
        GameOverUI ui = canvas.GetComponent<GameOverUI>();
        if (ui == null) ui = Undo.AddComponent<GameOverUI>(canvas.gameObject);
        MontarPainel(canvas.transform, ui);

        PlayerCombat combat = player.GetComponentInChildren<PlayerCombat>(true);
        Camera mainCamera = Camera.main;
        PlayerCameraController cameraController = mainCamera != null ? mainCamera.GetComponent<PlayerCameraController>() : null;
        Undo.RecordObject(manager, "Ligar Game Over ao Bip");
        manager.playerHealth = health;
        manager.playerMovement = movement;
        manager.playerCombat = combat;
        manager.playerCamera = cameraController;
        manager.statistics = statistics;
        manager.gameOverUI = ui;
        EditorUtility.SetDirty(manager);

        EnsureBuildScene(EditorSceneManager.GetActiveScene());
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"Game Over reorganizado; vida máxima do Bip: {BipMaxHealth}. Salve a cena antes de testar.", systems);
    }

    private static void ConfigurarVidaEBarra(Health health)
    {
        Undo.RecordObject(health, "Aumentar vida máxima do Bip");
        health.maxHealth = BipMaxHealth;
        EditorUtility.SetDirty(health);

        HealthBar healthBar = null;
        foreach (HealthBar candidate in Object.FindObjectsByType<HealthBar>(FindObjectsInactive.Exclude))
            if (candidate.health == health)
            {
                healthBar = candidate;
                break;
            }
        if (healthBar == null)
        {
            foreach (Canvas candidateCanvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                Transform namedBar = candidateCanvas.transform.Find("HealthBar");
                if (namedBar == null) continue;
                healthBar = namedBar.GetComponent<HealthBar>();
                if (healthBar != null) break;
            }
        }
        if (healthBar == null)
        {
            Debug.LogWarning("Vida do Bip ajustada, mas não encontrei uma HealthBar na HUD para redimensionar.", health);
            return;
        }

        Undo.RecordObject(healthBar, "Ligar barra de vida do Bip");
        healthBar.health = health;
        if (healthBar.slider == null)
            healthBar.slider = healthBar.GetComponent<Slider>();
        RectTransform barRect = healthBar.GetComponent<RectTransform>();
        if (barRect != null)
        {
            Undo.RecordObject(barRect, "Aumentar barra de vida do Bip");
            barRect.sizeDelta = new Vector2(380f, 36f);
            barRect.localScale = Vector3.one;
            barRect.localRotation = Quaternion.identity;
        }

        Image background = healthBar.transform.Find("Background")?.GetComponent<Image>();
        if (background != null) background.color = Cor("071A33");
        Image fill = healthBar.transform.Find("Fill Area/Fill")?.GetComponent<Image>();
        if (fill != null) fill.color = Cor("43C6E8");

        Transform valueTransform = healthBar.transform.Find("ValueText");
        GameObject valueObject;
        if (valueTransform == null)
        {
            valueObject = CriarObjetoUI("ValueText", healthBar.transform);
            Undo.AddComponent<Outline>(valueObject).effectColor = Cor("071A33");
        }
        else valueObject = valueTransform.gameObject;
        RectTransform valueRect = valueObject.GetComponent<RectTransform>();
        valueRect.anchorMin = Vector2.zero;
        valueRect.anchorMax = Vector2.one;
        valueRect.pivot = new Vector2(0.5f, 0.5f);
        valueRect.offsetMin = new Vector2(4f, 1f);
        valueRect.offsetMax = new Vector2(-4f, -1f);
        valueRect.localScale = Vector3.one;
        Text valueText = valueObject.GetComponent<Text>();
        if (valueText == null) valueText = Undo.AddComponent<Text>(valueObject);
        valueText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        valueText.fontSize = 18;
        valueText.fontStyle = FontStyle.Bold;
        valueText.color = Cor("EAF7FF");
        valueText.alignment = TextAnchor.MiddleCenter;
        valueText.horizontalOverflow = HorizontalWrapMode.Overflow;
        valueText.verticalOverflow = VerticalWrapMode.Overflow;
        valueText.raycastTarget = false;
        healthBar.valueText = valueText;
        valueText.text = $"{BipMaxHealth} / {BipMaxHealth}";
        EditorUtility.SetDirty(healthBar);
        if (healthBar.slider != null)
        {
            EditorUtility.SetDirty(healthBar.slider);
            PrefabUtility.RecordPrefabInstancePropertyModifications(healthBar.slider);
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(healthBar);
    }

    private static Canvas FindOrCreateCanvas()
    {
        GameObject canvasObject = GameObject.Find(CanvasName);
        Canvas canvas;
        if (canvasObject == null)
        {
            canvasObject = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Criar interface de Game Over");
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }
        else
        {
            canvas = canvasObject.GetComponent<Canvas>();
            if (canvas == null) canvas = Undo.AddComponent<Canvas>(canvasObject);
            if (canvasObject.GetComponent<CanvasScaler>() == null) Undo.AddComponent<CanvasScaler>(canvasObject);
            if (canvasObject.GetComponent<GraphicRaycaster>() == null) Undo.AddComponent<GraphicRaycaster>(canvasObject);
        }
        Undo.RecordObject(canvas, "Configurar Canvas de Game Over");
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        CanvasScaler canvasScaler = canvas.GetComponent<CanvasScaler>();
        Undo.RecordObject(canvasScaler, "Adaptar Game Over à resolução");
        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        canvasScaler.matchWidthOrHeight = 0.5f;
        EnsureEventSystem();
        return canvas;
    }

    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(eventObject, "Criar EventSystem para interface");
            eventSystem = eventObject.GetComponent<EventSystem>();
        }

        if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
            Undo.AddComponent<InputSystemUIInputModule>(eventSystem.gameObject);
        StandaloneInputModule oldModule = eventSystem.GetComponent<StandaloneInputModule>();
        if (oldModule != null && oldModule.enabled)
        {
            Undo.RecordObject(oldModule, "Migrar EventSystem para Input System");
            oldModule.enabled = false;
        }
    }

    private static void MontarPainel(Transform canvas, GameOverUI ui)
    {
        Undo.RegisterFullObjectHierarchyUndo(canvas.gameObject, "Redesenhar interface de Game Over");
        Transform panelTransform = canvas.Find("GameOverPanel");
        GameObject panel;
        if (panelTransform == null)
        {
            panel = CriarObjetoUI("GameOverPanel", canvas);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Undo.AddComponent<Image>(panel).color = Cor("071A33");
        }
        else panel = panelTransform.gameObject;
        Normalizar(panel.GetComponent<RectTransform>());
        Image panelImage = panel.GetComponent<Image>();
        if (panelImage == null) panelImage = Undo.AddComponent<Image>(panel);
        panelImage.color = Cor("071A33");
        DesativarLayouts(panel, null, false);

        Transform frameTransform = panel.transform.Find("Frame");
        GameObject frame = frameTransform != null ? frameTransform.gameObject : CriarObjetoUI("Frame", panel.transform);
        RectTransform frameRect = frame.GetComponent<RectTransform>();
        frameRect.anchorMin = new Vector2(0.5f, 0.5f);
        frameRect.anchorMax = new Vector2(0.5f, 0.5f);
        frameRect.pivot = new Vector2(0.5f, 0.5f);
        frameRect.anchoredPosition = Vector2.zero;
        frameRect.sizeDelta = new Vector2(1120f, 1010f);
        Normalizar(frameRect);
        Image frameImage = frame.GetComponent<Image>();
        if (frameImage == null) frameImage = Undo.AddComponent<Image>(frame);
        frameImage.color = Cor("0B2D50");
        DesativarLayouts(frame, null, false);
        Outline frameOutline = frame.GetComponent<Outline>();
        if (frameOutline == null) frameOutline = Undo.AddComponent<Outline>(frame);
        frameOutline.effectColor = Cor("1261A0");
        frameOutline.effectDistance = new Vector2(2f, -2f);

        Text title = EnsureText(frame.transform, "Title", new Vector2(0f, -56f), new Vector2(1000f, 82f), 64, Cor("43C6E8"), FontStyle.Bold);
        title.text = "GAME OVER";
        Text subtitle = EnsureText(frame.transform, "Subtitle", new Vector2(0f, -122f), new Vector2(1000f, 52f), 30, Cor("EAF7FF"), FontStyle.Bold);
        subtitle.text = "VOCÊ FOI DERROTADO";

        Transform legacyStats = frame.transform.Find("Statistics");
        Text oldStatsText = legacyStats != null ? legacyStats.GetComponent<Text>() : null;
        if (oldStatsText != null)
            oldStatsText.gameObject.SetActive(false);

        GameObject viewport = EnsureRect(frame.transform, "StatsViewport");
        SetRect(viewport.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -170f), new Vector2(1000f, 620f), new Vector2(0.5f, 1f));
        Image viewportImage = viewport.GetComponent<Image>();
        if (viewportImage == null) viewportImage = Undo.AddComponent<Image>(viewport);
        viewportImage.color = Cor("071A33");
        if (viewport.GetComponent<RectMask2D>() == null) Undo.AddComponent<RectMask2D>(viewport);
        ScrollRect scroll = viewport.GetComponent<ScrollRect>();
        if (scroll == null) scroll = Undo.AddComponent<ScrollRect>(viewport);
        DesativarLayouts(viewport, null, false);

        GameObject content = EnsureRect(viewport.transform, "StatsContent");
        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;
        Normalizar(contentRect);
        VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
        if (layout == null) layout = Undo.AddComponent<VerticalLayoutGroup>(content);
        layout.padding = new RectOffset(14, 14, 14, 14);
        layout.spacing = 10f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = Undo.AddComponent<ContentSizeFitter>(content);
        DesativarLayouts(content, layout, true);
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        string[] cardNames = { "PerformanceCard", "ShotsCard", "DamageCard", "EliminationsCard" };
        string[] categories = { "DESEMPENHO", "DISPAROS", "DANO", "ELIMINAÇÕES" };
        Text[] sectionTexts = new Text[cardNames.Length];
        Text[] sectionTitleTexts = new Text[cardNames.Length];
        for (int i = 0; i < cardNames.Length; i++)
        {
            GameObject card = EnsureRect(content.transform, cardNames[i]);
            Image cardImage = card.GetComponent<Image>();
            if (cardImage == null) cardImage = Undo.AddComponent<Image>(card);
            cardImage.color = Cor("0B2D50");
            Outline cardOutline = card.GetComponent<Outline>();
            if (cardOutline == null) cardOutline = Undo.AddComponent<Outline>(card);
            cardOutline.effectColor = Cor("1261A0");
            cardOutline.effectDistance = new Vector2(1f, -1f);
            LayoutElement element = card.GetComponent<LayoutElement>();
            if (element == null) element = Undo.AddComponent<LayoutElement>(card);
            float cardHeight = 184f;
            element.minHeight = cardHeight;
            element.preferredHeight = cardHeight;
            element.flexibleHeight = 0f;
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0f, 1f);
            cardRect.anchorMax = new Vector2(1f, 1f);
            cardRect.pivot = new Vector2(0.5f, 1f);
            cardRect.anchoredPosition = Vector2.zero;
            cardRect.sizeDelta = new Vector2(0f, cardHeight);
            Normalizar(cardRect);

            VerticalLayoutGroup cardLayout = card.GetComponent<VerticalLayoutGroup>();
            if (cardLayout == null) cardLayout = Undo.AddComponent<VerticalLayoutGroup>(card);
            DesativarLayouts(card, cardLayout, false);
            cardLayout.padding = new RectOffset(22, 22, 14, 14);
            cardLayout.spacing = 7f;
            cardLayout.childAlignment = TextAnchor.UpperLeft;
            cardLayout.childControlWidth = true;
            cardLayout.childControlHeight = true;
            cardLayout.childForceExpandWidth = true;
            cardLayout.childForceExpandHeight = false;

            Transform oldSection = card.transform.Find("Section");
            if (oldSection != null)
                oldSection.gameObject.SetActive(false);

            Text titleText = EnsureText(card.transform, "CategoryTitle", Vector2.zero, Vector2.zero, 26, Cor("43C6E8"), FontStyle.Bold);
            ConfigurarFilhoDoCartao(titleText, 34f, TextAnchor.MiddleLeft, Cor("43C6E8"));
            titleText.text = categories[i];
            Text valueText = EnsureText(card.transform, "CategoryValues", Vector2.zero, Vector2.zero, 22, Cor("EAF7FF"), FontStyle.Normal);
            ConfigurarFilhoDoCartao(valueText, 112f, TextAnchor.UpperLeft, Cor("EAF7FF"));
            sectionTitleTexts[i] = titleText;
            sectionTexts[i] = valueText;
        }
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 32f;
        scroll.verticalScrollbar = null;

        Button restart = EnsureButton(frame.transform, "RestartButton", "JOGAR NOVAMENTE", new Vector2(0f, 136f), new Vector2(440f, 74f), Cor("168BCE"), Cor("43C6E8"), Cor("1261A0"), 28);
        Button exit = EnsureButton(frame.transform, "ExitButton", "SAIR", new Vector2(0f, 54f), new Vector2(360f, 58f), Cor("0B2D50"), Cor("1261A0"), Cor("071A33"), 24);

        Undo.RecordObject(ui, "Configurar tela de Game Over");
        ui.panel = panel;
        ui.statsText = oldStatsText;
        ui.sectionTexts = sectionTexts;
        ui.sectionTitleTexts = sectionTitleTexts;
        ui.restartButton = restart;
        ui.exitButton = exit;
        panel.SetActive(false);
        EditorUtility.SetDirty(ui);
    }

    private static Text EnsureText(Transform parent, string name, Vector2 position, Vector2 size, int fontSize, Color color, FontStyle style)
    {
        Transform existing = parent.Find(name);
        GameObject textObject = existing != null ? existing.gameObject : CriarObjetoUI(name, parent);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        SetRect(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), position, size, new Vector2(0.5f, 0.5f));
        Text text = textObject.GetComponent<Text>();
        if (text == null) text = Undo.AddComponent<Text>(textObject);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.color = color;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.resizeTextForBestFit = false;
        text.supportRichText = true;
        text.raycastTarget = false;
        return text;
    }

    private static void ConfigurarFilhoDoCartao(Text text, float height, TextAnchor alignment, Color color)
    {
        RectTransform rect = text.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, height);
        Normalizar(rect);

        LayoutElement layout = text.GetComponent<LayoutElement>();
        if (layout == null) layout = Undo.AddComponent<LayoutElement>(text.gameObject);
        ContentSizeFitter fitter = text.GetComponent<ContentSizeFitter>();
        if (fitter != null && fitter.enabled)
        {
            Undo.RecordObject(fitter, "Desativar ajuste antigo do texto");
            fitter.enabled = false;
        }
        layout.minHeight = height;
        layout.preferredHeight = height;
        layout.flexibleHeight = 0f;

        text.alignment = alignment;
        text.color = color;
        text.lineSpacing = 1.05f;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = false;
        text.supportRichText = false;
        text.raycastTarget = false;
    }

    private static void DesativarLayouts(GameObject target, LayoutGroup keep, bool keepContentSizeFitter)
    {
        foreach (LayoutGroup group in target.GetComponents<LayoutGroup>())
        {
            if (group == keep || !group.enabled) continue;
            Undo.RecordObject(group, "Desativar layout antigo conflitante");
            group.enabled = false;
        }

        ContentSizeFitter fitter = target.GetComponent<ContentSizeFitter>();
        if (!keepContentSizeFitter && fitter != null && fitter.enabled)
        {
            Undo.RecordObject(fitter, "Desativar ajuste de tamanho conflitante");
            fitter.enabled = false;
        }
    }

    private static Button EnsureButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Color normal, Color hover, Color pressed, int fontSize)
    {
        GameObject buttonObject = EnsureRect(parent, name);
        SetRect(buttonObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), position, size, new Vector2(0.5f, 0.5f));
        Image image = buttonObject.GetComponent<Image>();
        if (image == null) image = Undo.AddComponent<Image>(buttonObject);
        image.color = normal;
        Button button = buttonObject.GetComponent<Button>();
        if (button == null) button = Undo.AddComponent<Button>(buttonObject);
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = normal;
        colors.highlightedColor = hover;
        colors.pressedColor = pressed;
        colors.selectedColor = hover;
        colors.disabledColor = Cor("1261A0");
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.12f;
        button.colors = colors;

        GameObject labelObject = EnsureRect(buttonObject.transform, "Label");
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        SetRect(labelRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
        labelRect.offsetMin = new Vector2(12f, 6f);
        labelRect.offsetMax = new Vector2(-12f, -6f);
        Text text = labelObject.GetComponent<Text>();
        if (text == null) text = Undo.AddComponent<Text>(labelObject);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = label;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.color = Cor("EAF7FF");
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.resizeTextForBestFit = false;
        text.supportRichText = false;
        text.raycastTarget = false;
        labelRect.SetAsLastSibling();
        return button;
    }

    private static GameObject EnsureRect(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            Normalizar(existing.GetComponent<RectTransform>());
            return existing.gameObject;
        }
        return CriarObjetoUI(name, parent);
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Vector2 pivot)
    {
        if (rect == null) return;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Normalizar(rect);
    }

    private static void Normalizar(RectTransform rect)
    {
        if (rect == null) return;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    private static Color Cor(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }

    private static GameObject CriarObjetoUI(string name, Transform parent)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(child, "Criar elemento da interface de Game Over");
        Undo.SetTransformParent(child.transform, parent, "Organizar interface de Game Over");
        child.transform.localScale = Vector3.one;
        return child;
    }

    private static void EnsureBuildScene(Scene scene)
    {
        if (string.IsNullOrEmpty(scene.path)) return;
        EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
        foreach (EditorBuildSettingsScene entry in current)
            if (entry.path == scene.path) return;

        EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[current.Length + 1];
        current.CopyTo(updated, 0);
        updated[current.Length] = new EditorBuildSettingsScene(scene.path, true);
        EditorBuildSettings.scenes = updated;
    }
}
