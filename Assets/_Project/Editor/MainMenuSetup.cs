using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class MainMenuSetup
{
    private const string CanvasName = "BipRPG_MainMenuCanvas";
    private const string RootName = "MainMenuRoot";

    [MenuItem("BipRPG/UI/Configurar Menu Inicial")]
    private static void Configure()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || !scene.IsValid() || string.IsNullOrEmpty(scene.path))
        {
            Debug.LogError("Abra a cena principal do jogo e pare o Play Mode antes de configurar o menu.");
            return;
        }

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null || player.scene != scene)
        {
            Debug.LogError("A cena aberta não contém o Bip com a tag Player. Abra a cena de gameplay antes de configurar o menu.");
            return;
        }

        Canvas canvas = EnsureCanvas();
        MainMenuUI ui = canvas.GetComponent<MainMenuUI>();
        if (ui == null) ui = Undo.AddComponent<MainMenuUI>(canvas.gameObject);
        MontarInterface(canvas.transform, ui);

        GameOverManager gameOver = Object.FindAnyObjectByType<GameOverManager>();
        if (gameOver != null)
        {
            Undo.RecordObject(gameOver, "Retornar ao menu após Game Over");
            gameOver.mainMenuSceneName = scene.name;
            EditorUtility.SetDirty(gameOver);
        }

        GarantirCenaInicial(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Menu inicial configurado na cena '{scene.name}'. Salve a cena para manter a alteração.", canvas);
    }

    private static Canvas EnsureCanvas()
    {
        GameObject canvasObject = GameObject.Find(CanvasName);
        Canvas canvas;
        if (canvasObject == null)
        {
            canvasObject = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasObject, "Criar Canvas do menu inicial");
            canvas = canvasObject.GetComponent<Canvas>();
        }
        else
        {
            canvas = canvasObject.GetComponent<Canvas>();
            if (canvas == null) canvas = Undo.AddComponent<Canvas>(canvasObject);
            if (canvasObject.GetComponent<CanvasScaler>() == null) Undo.AddComponent<CanvasScaler>(canvasObject);
            if (canvasObject.GetComponent<GraphicRaycaster>() == null) Undo.AddComponent<GraphicRaycaster>(canvasObject);
        }

        Undo.RecordObject(canvas, "Configurar Canvas do menu inicial");
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        Undo.RecordObject(scaler, "Adaptar menu inicial à resolução");
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        EnsureEventSystem();
        return canvas;
    }

    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(eventObject, "Criar EventSystem do menu");
            eventSystem = eventObject.GetComponent<EventSystem>();
        }
        if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
            Undo.AddComponent<InputSystemUIInputModule>(eventSystem.gameObject);
        StandaloneInputModule oldModule = eventSystem.GetComponent<StandaloneInputModule>();
        if (oldModule != null && oldModule.enabled)
        {
            Undo.RecordObject(oldModule, "Usar Input System no menu");
            oldModule.enabled = false;
        }
    }

    private static void MontarInterface(Transform canvas, MainMenuUI ui)
    {
        GameObject root = EnsureRect(canvas, RootName);
        SetRect(root.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
        Image background = EnsureImage(root);
        background.color = Cor("071A33");

        GameObject main = EnsurePanel(root.transform, "MainPanel");
        Transform oldOptionsTransform = root.transform.Find("OptionsPanel");
        GameObject oldOptions = oldOptionsTransform != null ? oldOptionsTransform.gameObject : null;
        if (oldOptions != null)
        {
            Undo.RecordObject(oldOptions, "Desativar painel de opções temporariamente removido");
            oldOptions.SetActive(false);
        }
        GameObject credits = EnsurePanel(root.transform, "CreditsPanel");
        GameObject instructions = EnsurePanel(root.transform, "InstructionsPanel");
        ConfigurarMainPanel(main.transform, out Button play, out Button openInstructions, out Button openCredits, out Button exit);
        ConfigurarCreditsPanel(credits.transform, out Text creditsText, out Button creditsBack);
        ConfigurarInstructionsPanel(instructions.transform, out Text instructionsText, out Button instructionsBack);

        List<Behaviour> gameplay = ColetarGameplay(ui.gameObject.scene);
        Undo.RecordObject(ui, "Ligar navegação do menu inicial");
        ui.menuRoot = root;
        ui.mainPanel = main;
        ui.creditsPanel = credits;
        ui.instructionsPanel = instructions;
        ui.playButton = play;
        ui.creditsButton = openCredits;
        ui.instructionsButton = openInstructions;
        ui.exitButton = exit;
        ui.creditsBackButton = creditsBack;
        ui.instructionsBackButton = instructionsBack;
        ui.creditsText = creditsText;
        ui.instructionsText = instructionsText;
        ui.gameplayBehaviours = gameplay.ToArray();
        main.SetActive(true);
        credits.SetActive(false);
        instructions.SetActive(false);
        EditorUtility.SetDirty(ui);
    }

    private static void ConfigurarMainPanel(Transform panel, out Button play, out Button instructions, out Button credits, out Button exit)
    {
        GameObject frame = EnsureFrame(panel, "MainFrame");
        EnsureOutline(frame, Cor("1261A0"));
        Transform oldOptionsButton = frame.transform.Find("OptionsButton");
        if (oldOptionsButton != null)
        {
            Undo.RecordObject(oldOptionsButton.gameObject, "Remover botão de opções do menu");
            oldOptionsButton.gameObject.SetActive(false);
        }
        MakeText(frame.transform, "GameTitle", "BipRPG", new Vector2(0f, 300f), new Vector2(700f, 100f), 82, Cor("43C6E8"), FontStyle.Bold);
        MakeText(frame.transform, "Tagline", "A aventura de Bip começa aqui", new Vector2(0f, 232f), new Vector2(700f, 48f), 26, Cor("EAF7FF"), FontStyle.Normal);
        play = MakeButton(frame.transform, "PlayButton", "JOGAR", new Vector2(0f, 80f), new Vector2(480f, 76f), Cor("168BCE"), Cor("43C6E8"), Cor("1261A0"), 29);
        instructions = MakeButton(frame.transform, "InstructionsButton", "COMO JOGAR", new Vector2(0f, -20f), new Vector2(480f, 76f), Cor("0B2D50"), Cor("1261A0"), Cor("071A33"), 26);
        credits = MakeButton(frame.transform, "CreditsButton", "CRÉDITOS", new Vector2(0f, -120f), new Vector2(480f, 76f), Cor("0B2D50"), Cor("1261A0"), Cor("071A33"), 26);
        exit = MakeButton(frame.transform, "ExitButton", "SAIR", new Vector2(0f, -220f), new Vector2(480f, 76f), Cor("0B2D50"), Cor("1261A0"), Cor("071A33"), 26);
        MakeText(frame.transform, "QuickControls", "WASD mover  •  ESPAÇO pular  •  SHIFT correr  •  C dash  •  mouse mirar e disparar", new Vector2(0f, -320f), new Vector2(760f, 34f), 16, Cor("A8E8FF"), FontStyle.Normal);
        MakeText(frame.transform, "VersionNote", "BipRPG  •  Projeto em desenvolvimento", new Vector2(0f, -390f), new Vector2(700f, 30f), 16, Cor("A8E8FF"), FontStyle.Normal);
    }

    private static void ConfigurarCreditsPanel(Transform panel, out Text creditsText, out Button back)
    {
        GameObject frame = EnsureFrame(panel, "CreditsFrame");
        EnsureOutline(frame, Cor("1261A0"));
        MakeText(frame.transform, "CreditsTitle", "CRÉDITOS", new Vector2(0f, 320f), new Vector2(700f, 78f), 54, Cor("43C6E8"), FontStyle.Bold);
        creditsText = MakeText(frame.transform, "CreditsContent",
            "BipRPG\nProjeto de jogo em desenvolvimento\n\nDesenvolvimento: Nicolly Silva\nArte: Eduardo Seiji",
            new Vector2(0f, 35f), new Vector2(650f, 320f), 26, Cor("EAF7FF"), FontStyle.Normal);
        creditsText.alignment = TextAnchor.MiddleCenter;
        back = MakeButton(frame.transform, "CreditsBackButton", "VOLTAR", new Vector2(0f, -325f), new Vector2(360f, 66f), Cor("0B2D50"), Cor("1261A0"), Cor("071A33"), 25);
    }

    private static void ConfigurarInstructionsPanel(Transform panel, out Text instructionsText, out Button back)
    {
        GameObject frame = EnsureFrame(panel, "InstructionsFrame");
        EnsureOutline(frame, Cor("1261A0"));
        MakeText(frame.transform, "InstructionsTitle", "COMO JOGAR", new Vector2(0f, 320f), new Vector2(700f, 78f), 54, Cor("43C6E8"), FontStyle.Bold);
        instructionsText = MakeText(frame.transform, "InstructionsContent",
            "MOVIMENTO\nW A S D ou SETAS — mover\nMouse — girar a câmera\nESPAÇO — pular\nSHIFT ESQUERDO — correr\nC — dash\n\nCOMBATE\nBOTÃO DIREITO — mirar\nBOTÃO ESQUERDO — disparar\nENTER — ataque corpo a corpo\nQ — Pulso de Luz (após desbloquear)\n\nINTERAÇÃO\nE — interagir e avançar diálogos\n\nCONTROLE\nAnalógico esquerdo — mover · analógico direito — câmera\nA — pular · X — ataque · Y — interagir\nDash, mira e disparo ainda não têm botões de controle configurados.\n\nO disparo e a tecla Q usam o Pulso de Luz, disponível após desbloqueá-lo.",
            new Vector2(0f, -5f), new Vector2(700f, 620f), 22, Cor("EAF7FF"), FontStyle.Normal);
        instructionsText.alignment = TextAnchor.MiddleLeft;
        instructionsText.lineSpacing = 1.08f;
        back = MakeButton(frame.transform, "InstructionsBackButton", "VOLTAR", new Vector2(0f, -375f), new Vector2(360f, 64f), Cor("0B2D50"), Cor("1261A0"), Cor("071A33"), 25);
    }

    private static GameObject EnsurePanel(Transform root, string name)
    {
        GameObject panel = EnsureRect(root, name);
        SetRect(panel.GetComponent<RectTransform>(), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
        EnsureImage(panel).color = new Color(0f, 0f, 0f, 0f);
        return panel;
    }

    private static GameObject EnsureFrame(Transform panel, string name)
    {
        GameObject frame = EnsureRect(panel, name);
        SetRect(frame.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 900f), new Vector2(0.5f, 0.5f));
        EnsureImage(frame).color = Cor("0B2D50");
        return frame;
    }

    private static void EnsureOutline(GameObject target, Color color)
    {
        Outline outline = target.GetComponent<Outline>();
        if (outline == null) outline = Undo.AddComponent<Outline>(target);
        outline.effectColor = color;
        outline.effectDistance = new Vector2(2f, -2f);
    }

    private static Text MakeText(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, Color color, FontStyle style)
    {
        GameObject go = EnsureRect(parent, name);
        SetRect(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size, new Vector2(0.5f, 0.5f));
        Text text = go.GetComponent<Text>();
        if (text == null) text = Undo.AddComponent<Text>(go);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.resizeTextForBestFit = false;
        text.supportRichText = false;
        text.raycastTarget = false;
        return text;
    }

    private static Button MakeButton(Transform parent, string name, string label, Vector2 position, Vector2 size,
        Color normal, Color hover, Color pressed, int fontSize)
    {
        GameObject go = EnsureRect(parent, name);
        SetRect(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size, new Vector2(0.5f, 0.5f));
        Image image = EnsureImage(go);
        image.color = Color.white;
        Button button = go.GetComponent<Button>();
        if (button == null) button = Undo.AddComponent<Button>(go);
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
        Text labelText = MakeText(go.transform, "Label", label, Vector2.zero, Vector2.zero, fontSize, Cor("EAF7FF"), FontStyle.Bold);
        RectTransform labelRect = labelText.GetComponent<RectTransform>();
        SetRect(labelRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
        labelRect.offsetMin = new Vector2(10f, 6f);
        labelRect.offsetMax = new Vector2(-10f, -6f);
        return button;
    }

    private static List<Behaviour> ColetarGameplay(Scene scene)
    {
        List<Behaviour> results = new List<Behaviour>();
        HashSet<Behaviour> unique = new HashSet<Behaviour>();
        Adicionar(Object.FindObjectsByType<PlayerMovement>(FindObjectsInactive.Include), scene, results, unique);
        Adicionar(Object.FindObjectsByType<PlayerCombat>(FindObjectsInactive.Include), scene, results, unique);
        Adicionar(Object.FindObjectsByType<PlayerCameraController>(FindObjectsInactive.Include), scene, results, unique);
        Adicionar(Object.FindObjectsByType<GuardAI>(FindObjectsInactive.Include), scene, results, unique);
        Adicionar(Object.FindObjectsByType<ImperadorRubroAI>(FindObjectsInactive.Include), scene, results, unique);
        Adicionar(Object.FindObjectsByType<ArenaBossEncounter>(FindObjectsInactive.Include), scene, results, unique);
        return results;
    }

    private static void Adicionar<T>(T[] components, Scene scene, List<Behaviour> output, HashSet<Behaviour> unique) where T : Behaviour
    {
        foreach (T component in components)
            if (component != null && component.gameObject.scene == scene && unique.Add(component))
                output.Add(component);
    }

    private static GameObject EnsureRect(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            RectTransform rect = existing.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.localScale = Vector3.one;
                rect.localRotation = Quaternion.identity;
            }
            return existing.gameObject;
        }

        GameObject go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Criar elemento do menu inicial");
        Undo.SetTransformParent(go.transform, parent, "Organizar menu inicial");
        return go;
    }

    private static Image EnsureImage(GameObject go)
    {
        Image image = go.GetComponent<Image>();
        if (image == null) image = Undo.AddComponent<Image>(go);
        return image;
    }

    private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Vector2 pivot)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    private static Color Cor(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }

    private static void GarantirCenaInicial(Scene scene)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        int currentIndex = scenes.FindIndex(entry => entry.path == scene.path);
        EditorBuildSettingsScene activeEntry = currentIndex >= 0
            ? scenes[currentIndex]
            : new EditorBuildSettingsScene(scene.path, true);
        activeEntry.enabled = true;
        if (currentIndex >= 0) scenes.RemoveAt(currentIndex);
        scenes.Insert(0, activeEntry);
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
