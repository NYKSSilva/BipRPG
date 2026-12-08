using System;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

public static class Aula1Setup
{
    private const string ArtPath = "Assets/_Project/Art/Characters";
    private const string PlayerRootName = "Bip_PlayerRoot";
    private const string ControllerPath = ArtPath + "/Bip.controller";

    [MenuItem("BipRPG/Aula 1/Montar Greybox")]
    private static void MontarGreybox()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.IsPreviewScene(EditorSceneManager.GetActiveScene()))
            return;

        GameObject root = CriarGrupo("Greybox_BipRPG");
        GameObject vila = CriarGrupo("Zona1_Vila", root.transform);
        GameObject patio = CriarGrupo("Zona2_Patio", root.transform);
        GameObject forja = CriarGrupo("Zona3_Forja", root.transform);

        Material cinza = CriarMaterial("Greybox_Cinza", new Color(0.38f, 0.42f, 0.46f));
        Material claro = CriarMaterial("Greybox_Pedra", new Color(0.55f, 0.57f, 0.58f));
        Material vermelho = CriarMaterial("Greybox_Vermelho", new Color(0.65f, 0.08f, 0.06f));

        CriarCubo("Chao_Vila", vila.transform, new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), cinza);
        GameObject praca = CriarCilindro("Praca_Central", vila.transform, new Vector3(0f, 0.02f, 0f), new Vector3(12f, 0.08f, 12f), claro);
        ConfigurarColisorPlanoDaPraca(praca);
        CriarCubo("Corredor_Vila_Patio", root.transform, new Vector3(0f, -0.5f, 30f), new Vector3(6f, 1f, 20f), cinza);

        CriarCubo("Chao_Patio", patio.transform, new Vector3(0f, -0.5f, 55f), new Vector3(50f, 1f, 30f), cinza);
        CriarCubo("Muro_Oeste", patio.transform, new Vector3(-25f, 1.5f, 55f), new Vector3(1f, 3f, 30f), claro);
        CriarCubo("Muro_Leste", patio.transform, new Vector3(25f, 1.5f, 55f), new Vector3(1f, 3f, 30f), claro);
        CriarTrechoMuro("Muro_Norte", patio.transform, 40f, claro);
        CriarTrechoMuro("Muro_Sul", patio.transform, 70f, claro);
        CriarCubo("Corredor_Patio_Forja", root.transform, new Vector3(0f, -0.5f, 73f), new Vector3(6f, 1f, 6f), cinza);

        for (int i = 0; i < 10; i++)
        {
            int coluna = i % 5;
            int linha = i / 5;
            float x = -16f + coluna * 8f;
            float z = 49f + linha * 12f;
            CriarCubo($"Caixa_{i + 1:00}", patio.transform, new Vector3(x, 0.75f, z), new Vector3(1.5f, 1.5f, 1.5f), claro);
        }

        CriarCilindro("Arena_Circular", forja.transform, new Vector3(0f, -0.45f, 91f), new Vector3(30f, 0.1f, 30f), cinza);
        CriarCubo("Chao_Forja", forja.transform, new Vector3(0f, -0.55f, 91f), new Vector3(34f, 0.2f, 34f), cinza);
        Vector3[] pilares = { new(-10f, 2.5f, 81f), new(10f, 2.5f, 81f), new(-10f, 2.5f, 101f), new(10f, 2.5f, 101f) };
        for (int i = 0; i < pilares.Length; i++)
            CriarCubo($"Pilar_{i + 1:00}", forja.transform, pilares[i], new Vector3(2f, 5f, 2f), claro);

        CriarCubo("Portal_Forja_Esquerda", forja.transform, new Vector3(-4f, 2f, 71f), new Vector3(1f, 4f, 1f), vermelho);
        CriarCubo("Portal_Forja_Direita", forja.transform, new Vector3(4f, 2f, 71f), new Vector3(1f, 4f, 1f), vermelho);
        CriarCubo("Portal_Forja_Topo", forja.transform, new Vector3(0f, 4f, 71f), new Vector3(9f, 1f, 1f), vermelho);

        Light direcional = UnityEngine.Object.FindAnyObjectByType<Light>();
        if (direcional != null && direcional.type == LightType.Directional)
        {
            Undo.RecordObject(direcional, "Ajustar luz da cena");
            direcional.color = new Color(0.72f, 0.82f, 1f);
            EditorUtility.SetDirty(direcional);
        }

        GameObject luzObjeto = new GameObject("Luz_Forja_Vermelha");
        Undo.RegisterCreatedObjectUndo(luzObjeto, "Criar luz vermelha da Forja");
        luzObjeto.transform.SetParent(forja.transform);
        luzObjeto.transform.position = new Vector3(0f, 5f, 91f);
        Light luz = Undo.AddComponent<Light>(luzObjeto);
        luz.type = LightType.Point;
        luz.color = new Color(1f, 0.12f, 0.06f);
        luz.range = 24f;
        luz.intensity = 5f;

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("Greybox criado: Vila, Pátio com 10 caixas e Forja com pilares.");
    }

    [MenuItem("BipRPG/Aula 1/Corrigir Praça Central")]
    private static void CorrigirPracaCentral()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Pare o Play Mode antes de corrigir a praça.");
            return;
        }

        GameObject praca = GameObject.Find("Praca_Central");
        if (praca == null)
        {
            Debug.LogError("Não encontrei Praca_Central na cena aberta. Monte o Greybox primeiro.");
            return;
        }

        if (!ConfigurarColisorPlanoDaPraca(praca))
            return;
        EditorSceneManager.MarkSceneDirty(praca.scene);
        Selection.activeGameObject = praca;
        Debug.Log("Praça Central corrigida: colisor cilíndrico substituído por colisor plano da malha visível.");
    }

    private static bool ConfigurarColisorPlanoDaPraca(GameObject praca)
    {
        MeshFilter meshFilter = praca.GetComponent<MeshFilter>();
        if (meshFilter == null || meshFilter.sharedMesh == null)
        {
            Debug.LogError("Praca_Central precisa de uma malha visível para criar o colisor plano.", praca);
            return false;
        }

        CapsuleCollider capsule = praca.GetComponent<CapsuleCollider>();
        if (capsule != null)
            Undo.DestroyObjectImmediate(capsule);

        MeshCollider collider = praca.GetComponent<MeshCollider>();
        if (collider == null)
            collider = Undo.AddComponent<MeshCollider>(praca);

        Undo.RecordObject(collider, "Ajustar colisor plano da praça");
        collider.sharedMesh = meshFilter.sharedMesh;
        collider.convex = false;
        EditorUtility.SetDirty(collider);
        return true;
    }

    [MenuItem("BipRPG/Aula 1/Configurar Bip", true)]
    private static bool ValidarBipSelecionado() => Selection.activeGameObject != null && PodeConfigurarBip(Selection.activeGameObject);

    [MenuItem("BipRPG/Aula 1/Configurar Bip")]
    private static void ConfigurarBip()
    {
        GameObject selecionado = Selection.activeGameObject;
        if (selecionado == null || !selecionado.scene.IsValid())
            return;

        if (!PodeConfigurarBip(selecionado))
        {
            Debug.LogError("O objeto selecionado não parece ser o modelo Bip. Use BipRPG > Aula 1 > Adicionar Bip à Cena.");
            return;
        }

        GameObject bip = EncontrarRaizJogador(selecionado);
        bool jaConfigurado = bip != selecionado || bip.name == PlayerRootName;
        Transform visualExistente = jaConfigurado ? EncontrarVisual(bip.transform) : null;
        if (!jaConfigurado)
        {
            Renderer[] renderersOriginais = selecionado.GetComponentsInChildren<Renderer>(true);
            if (renderersOriginais.Length == 0)
            {
                Debug.LogError("O objeto selecionado não contém Renderer. Selecione a instância visual do Bip na cena.");
                return;
            }

            Bounds boundsOriginais = CalcularBounds(renderersOriginais);
            if (!BoundsParecePersonagem(boundsOriginais))
            {
                Debug.LogError("O objeto selecionado é grande demais para ser o Bip. Selecione o modelo do personagem, não o cenário.");
                return;
            }
            float chaoY = EncontrarAlturaDoChao(boundsOriginais, selecionado.transform);
            Quaternion rotacao = selecionado.transform.rotation;
            Vector3 posicaoPivo = new Vector3(boundsOriginais.center.x, chaoY, boundsOriginais.center.z);

            bip = new GameObject(PlayerRootName);
            Undo.RegisterCreatedObjectUndo(bip, "Criar raiz de movimento do Bip");
            bip.transform.SetPositionAndRotation(posicaoPivo, rotacao);

            CharacterController antigoController = selecionado.GetComponent<CharacterController>();
            PlayerMovement antigoMovement = selecionado.GetComponent<PlayerMovement>();
            float velocidadeAntiga = antigoMovement != null ? antigoMovement.speed : 5f;
            float corridaAntiga = antigoMovement != null ? antigoMovement.sprintMultiplier : 1.6f;
            float puloAntigo = antigoMovement != null ? antigoMovement.jumpHeight : 1.2f;
            float gravidadeAntiga = antigoMovement != null ? antigoMovement.gravity : -20f;
            Camera cameraAntiga = antigoMovement != null ? antigoMovement.cam : null;
            Animator animatorAntigo = antigoMovement != null ? antigoMovement.animator : null;

            Undo.SetTransformParent(selecionado.transform, bip.transform, "Agrupar visual e movimento do Bip");
            Vector3 ajusteLocal = bip.transform.InverseTransformVector(Vector3.up * (chaoY - boundsOriginais.min.y));
            Undo.RecordObject(selecionado.transform, "Alinhar os pés do Bip ao chão");
            selecionado.transform.localPosition += ajusteLocal;

            if (antigoController != null)
                Undo.DestroyObjectImmediate(antigoController);
            if (antigoMovement != null)
                Undo.DestroyObjectImmediate(antigoMovement);

            PlayerMovement novoMovement = Undo.AddComponent<PlayerMovement>(bip);
            novoMovement.speed = velocidadeAntiga;
            novoMovement.sprintMultiplier = corridaAntiga;
            novoMovement.jumpHeight = puloAntigo;
            novoMovement.gravity = gravidadeAntiga;
            novoMovement.cam = cameraAntiga != null ? cameraAntiga : Camera.main;
            novoMovement.animator = animatorAntigo;
            visualExistente = EncontrarVisual(bip.transform);
        }

        if (visualExistente == null)
        {
            Debug.LogError("Não encontrei o modelo visual dentro da raiz do Bip.");
            return;
        }

        int playerLayer = ObterOuCriarLayer("Player");
        GarantirTagPlayer();
        Undo.RecordObject(bip, "Configurar raiz do Bip");
        bip.tag = "Player";
        DefinirLayerRecursivo(bip.transform, playerLayer);

        Renderer[] renderers = bip.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogError("O Bip precisa ter pelo menos um Renderer para dimensionar o CharacterController.");
            return;
        }
        Bounds bounds = CalcularBounds(renderers);
        if (!BoundsParecePersonagem(bounds))
        {
            Debug.LogError("O modelo visual selecionado não parece ser o Bip. O cenário não pode ficar dentro do jogador.");
            return;
        }
        float altura = Mathf.Max(0.25f, bounds.size.y);
        float alturaDoChao = EncontrarAlturaDoChao(bounds, bip.transform);
        float ajusteAltura = alturaDoChao - bounds.min.y;
        if (Mathf.Abs(ajusteAltura) > 0.005f)
        {
            Undo.RecordObject(bip.transform, "Apoiar o Bip no chão");
            bip.transform.position += Vector3.up * ajusteAltura;
            Physics.SyncTransforms();
            bounds = CalcularBounds(bip.GetComponentsInChildren<Renderer>(true));
        }

        float largura = Mathf.Max(bounds.size.x, bounds.size.z);
        float raioMaximo = Mathf.Max(0.08f, altura * 0.45f);
        float raio = Mathf.Clamp(largura * 0.48f, 0.08f, raioMaximo);
        float alturaCapsula = Mathf.Max(altura, raio * 2f + 0.02f);

        CharacterController characterController = bip.GetComponent<CharacterController>();
        if (characterController == null)
            characterController = Undo.AddComponent<CharacterController>(bip);
        Undo.RecordObject(characterController, "Ajustar CharacterController do Bip");
        characterController.height = alturaCapsula;
        characterController.radius = raio;
        characterController.center = bip.transform.InverseTransformPoint(bounds.center);
        characterController.skinWidth = Mathf.Clamp(raio * 0.1f, 0.01f, 0.04f);
        characterController.stepOffset = Mathf.Min(0.25f, alturaCapsula * 0.25f);
        characterController.slopeLimit = 45f;
        characterController.minMoveDistance = 0.001f;

        PlayerMovement movement = bip.GetComponent<PlayerMovement>();
        if (movement == null)
            movement = Undo.AddComponent<PlayerMovement>(bip);
        Undo.RecordObject(movement, "Ligar movimento e animação do Bip");
        movement.cam = movement.cam != null ? movement.cam : Camera.main;
        movement.animator = EncontrarAnimatorVisual(bip.transform, visualExistente);
        ConfigurarAcoesDeEntrada();

        EditorSceneManager.MarkSceneDirty(bip.scene);
        Selection.activeGameObject = bip;
        Debug.Log($"Bip configurado sobre o chão. Altura visual: {altura:F2} m; CharacterController: altura {characterController.height:F2} m, raio {characterController.radius:F2} m, centro {characterController.center}.");
    }

    private static void ConfigurarAcoesDeEntrada()
    {
        const string caminhoAcoes = "Assets/InputSystem_Actions.inputactions";
        InputActionAsset acoes = AssetDatabase.LoadAssetAtPath<InputActionAsset>(caminhoAcoes);
        if (acoes == null)
        {
            Debug.LogWarning($"Arquivo de controles não encontrado: {caminhoAcoes}.");
            return;
        }

        string[] necessarias = { "Move", "Jump", "Look", "Attack", "Interact", "Pulse" };
        InputActionAsset atuais = InputSystem.actions;
        bool possuiTodas = atuais != null;
        foreach (string nome in necessarias)
            possuiTodas &= atuais != null && atuais.FindAction(nome, false) != null;

        if (!possuiTodas)
        {
            InputSystem.actions = acoes;
            Debug.Log("Ações globais do projeto ligadas a InputSystem_Actions (WASD, Espaço, mouse e combate).");
        }
    }

    [MenuItem("BipRPG/Aula 1/Adicionar Bip à Cena")]
    public static void AdicionarBipNaCena()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Pare o Play Mode antes de adicionar ou reparar o Bip.");
            return;
        }

        if (!EditorSceneManager.GetActiveScene().IsValid())
        {
            Debug.LogError("Abra uma cena antes de adicionar o Bip.");
            return;
        }

        string caminhoModelo = ArtPath + "/Bip.glb";
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(caminhoModelo);
        if (modelo == null)
        {
            Debug.LogError($"O modelo não foi importado como GameObject: {caminhoModelo}. Aguarde a importação e tente novamente.");
            return;
        }

        GameObject existente = EncontrarJogadorComModelo();
        if (existente != null)
        {
            Selection.activeGameObject = existente;
            ConfigurarBip();
            CriarAnimatorDoBip();
            ConfigurarCameraAula2();
            return;
        }

        GameObject raizAntiga = GameObject.Find(PlayerRootName);
        if (raizAntiga != null)
        {
            SepararCenarioDaRaizDoJogador(raizAntiga);
            Undo.RecordObject(raizAntiga.transform, "Reposicionar raiz do Bip");
            raizAntiga.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            raizAntiga.transform.localScale = Vector3.one;
            if (!AdicionarModeloComoFilho(raizAntiga, modelo, EditorSceneManager.GetActiveScene()))
                return;
            Selection.activeGameObject = raizAntiga;
            ConfigurarBip();
            CriarAnimatorDoBip();
            ConfigurarCameraAula2();
            return;
        }

        GameObject instancia = PrefabUtility.InstantiatePrefab(modelo, EditorSceneManager.GetActiveScene()) as GameObject;
        if (instancia == null)
        {
            Debug.LogError("Não foi possível criar uma instância do modelo Bip.glb na cena.");
            return;
        }

        Undo.RegisterCreatedObjectUndo(instancia, "Adicionar Bip à cena");
        instancia.transform.position = Vector3.zero;
        Selection.activeGameObject = instancia;
        ConfigurarBip();
        CriarAnimatorDoBip();
        ConfigurarCameraAula2();
    }

    private static void ConfigurarCameraAula2()
    {
        Type setupType = typeof(Aula1Setup).Assembly.GetType("Aula2Setup");
        setupType?.GetMethod("ConfigurarCameraDoBip")?.Invoke(null, null);
    }

    [MenuItem("BipRPG/Aula 1/Criar Animator do Bip", true)]
    private static bool ValidarAnimator() => Selection.activeGameObject != null && PodeConfigurarBip(Selection.activeGameObject);

    [MenuItem("BipRPG/Aula 1/Criar Animator do Bip")]
    private static void CriarAnimatorDoBip()
    {
        GameObject bip = Selection.activeGameObject != null ? EncontrarRaizJogador(Selection.activeGameObject) : null;
        if (bip == null || bip.GetComponent<PlayerMovement>() == null)
        {
            Debug.LogError("Configure o Bip primeiro com BipRPG > Aula 1 > Configurar Bip.");
            return;
        }

        Transform visual = EncontrarVisual(bip.transform);
        if (visual == null)
        {
            Debug.LogError("Não encontrei o modelo visual do Bip para animar.");
            return;
        }

        GarantirPasta(ArtPath);
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }

        GarantirParametroSpeed(controller);
        AnimationClip idle = EncontrarClip("Bip", "idle", "parad", "stand");
        AnimationClip walk = EncontrarClip("Bip", "walk", "andar");
        AnimationClip run = EncontrarClip("Bip", "run", "corr", "jog");

        bool idleProcedural = idle == null || AssetDatabase.GetAssetPath(idle).EndsWith("Bip_Idle_Auto.anim", StringComparison.OrdinalIgnoreCase);
        bool walkProcedural = walk == null || AssetDatabase.GetAssetPath(walk).EndsWith("Bip_Walk_Auto.anim", StringComparison.OrdinalIgnoreCase);
        bool runProcedural = run == null || AssetDatabase.GetAssetPath(run).EndsWith("Bip_Run_Auto.anim", StringComparison.OrdinalIgnoreCase);
        bool geradasProceduralmente = idleProcedural || walkProcedural || runProcedural;
        if (idleProcedural)
            idle = CriarOuAtualizarClipProcedural("Bip_Idle_Auto", visual, 2f);
        if (walkProcedural)
            walk = CriarOuAtualizarClipProcedural("Bip_Walk_Auto", visual, 1f);
        if (runProcedural)
            run = CriarOuAtualizarClipProcedural("Bip_Run_Auto", visual, 0.55f);

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        BlendTree locomocao = EncontrarBlendTree(controller);
        if (locomocao == null)
        {
            locomocao = new BlendTree { name = "Bip_Locomocao", blendType = BlendTreeType.Simple1D };
            AssetDatabase.AddObjectToAsset(locomocao, controller);
        }
        locomocao.blendType = BlendTreeType.Simple1D;
        locomocao.blendParameter = "Speed";
        locomocao.useAutomaticThresholds = false;
        locomocao.minThreshold = 0f;
        locomocao.maxThreshold = 1f;
        locomocao.children = new[]
        {
            new ChildMotion { motion = idle, threshold = 0f, timeScale = 1f },
            new ChildMotion { motion = walk, threshold = 0.5f, timeScale = 1f },
            new ChildMotion { motion = run, threshold = 1f, timeScale = 1f }
        };

        AnimatorState locomocaoState = EncontrarEstado(machine, locomocao);
        if (locomocaoState == null)
            locomocaoState = machine.AddState("Locomocao");
        locomocaoState.motion = locomocao;
        machine.defaultState = locomocaoState;

        Animator animator = EncontrarAnimatorVisual(bip.transform, visual);
        Undo.RecordObject(animator, "Atribuir Animator do Bip");
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        PlayerMovement movement = bip.GetComponent<PlayerMovement>();
        if (movement != null)
        {
            Undo.RecordObject(movement, "Ligar Animator ao movimento");
            movement.animator = animator;
        }

        EditorSceneManager.MarkSceneDirty(bip.scene);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(locomocao);
        AssetDatabase.SaveAssets();
        Debug.Log(geradasProceduralmente
            ? "Animator configurado. Como o Bip.glb não tem rig nem clipes, os clipes ausentes foram criados como animações genéricas do visual."
            : "Animator do Bip configurado com Blend Tree Idle/Walk/Run.");
    }

    private static void CriarTrechoMuro(string nome, Transform pai, float z, Material material)
    {
        CriarCubo(nome + "_Esquerda", pai, new Vector3(-14f, 1.5f, z), new Vector3(22f, 3f, 1f), material);
        CriarCubo(nome + "_Direita", pai, new Vector3(14f, 1.5f, z), new Vector3(22f, 3f, 1f), material);
    }

    private static GameObject CriarGrupo(string nome, Transform pai = null)
    {
        GameObject objeto = new GameObject(nome);
        Undo.RegisterCreatedObjectUndo(objeto, "Criar " + nome);
        if (pai != null)
            objeto.transform.SetParent(pai);
        return objeto;
    }

    private static GameObject CriarCubo(string nome, Transform pai, Vector3 posicao, Vector3 escala, Material material)
    {
        GameObject objeto = GameObject.CreatePrimitive(PrimitiveType.Cube);
        objeto.name = nome;
        Undo.RegisterCreatedObjectUndo(objeto, "Criar " + nome);
        objeto.transform.SetParent(pai);
        objeto.transform.position = posicao;
        objeto.transform.localScale = escala;
        objeto.GetComponent<Renderer>().sharedMaterial = material;
        return objeto;
    }

    private static GameObject CriarCilindro(string nome, Transform pai, Vector3 posicao, Vector3 escala, Material material)
    {
        GameObject objeto = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        objeto.name = nome;
        Undo.RegisterCreatedObjectUndo(objeto, "Criar " + nome);
        objeto.transform.SetParent(pai);
        objeto.transform.position = posicao;
        objeto.transform.localScale = escala;
        objeto.GetComponent<Renderer>().sharedMaterial = material;
        return objeto;
    }

    private static Material CriarMaterial(string nome, Color cor)
    {
        GarantirPasta("Assets/_Project/Materials");
        string path = "Assets/_Project/Materials/" + nome + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { color = cor };
            AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }

    private static void GarantirPasta(string caminho)
    {
        string[] partes = caminho.Split('/');
        string atual = partes[0];
        for (int i = 1; i < partes.Length; i++)
        {
            string proxima = atual + "/" + partes[i];
            if (!AssetDatabase.IsValidFolder(proxima))
                AssetDatabase.CreateFolder(atual, partes[i]);
            atual = proxima;
        }
    }

    private static AnimationClip EncontrarClip(string modelo, params string[] termos)
    {
        string[] guids = AssetDatabase.FindAssets(modelo, new[] { ArtPath });
        foreach (string guid in guids)
        {
            string caminho = AssetDatabase.GUIDToAssetPath(guid);
            if (!System.IO.Path.GetFileNameWithoutExtension(caminho).StartsWith(modelo, StringComparison.OrdinalIgnoreCase))
                continue;

            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(caminho))
            {
                if (!(asset is AnimationClip clip))
                    continue;
                string nome = clip.name.ToLowerInvariant();
                foreach (string termo in termos)
                    if (nome.Contains(termo))
                        return clip;
            }
        }
        return null;
    }

    private static GameObject EncontrarRaizJogador(GameObject selecionado)
    {
        PlayerMovement movimento = selecionado.GetComponentInParent<PlayerMovement>();
        if (movimento != null && movimento.name == PlayerRootName)
            return movimento.gameObject;
        return selecionado;
    }

    private static bool PodeConfigurarBip(GameObject selecionado)
    {
        GameObject candidato = EncontrarRaizJogador(selecionado);
        if (candidato.name == PlayerRootName)
            return TemBoundsDePersonagem(candidato);

        string caminhoPrefab = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(selecionado);
        bool assetBip = caminhoPrefab == ArtPath + "/Bip.glb";
        bool nomeBip = selecionado.name.StartsWith("Bip", StringComparison.OrdinalIgnoreCase);
        return (assetBip || nomeBip) && TemBoundsDePersonagem(selecionado);
    }

    private static bool TemBoundsDePersonagem(GameObject objeto)
    {
        Renderer[] renderers = objeto.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return false;
        return BoundsParecePersonagem(CalcularBounds(renderers));
    }

    private static bool BoundsParecePersonagem(Bounds bounds)
    {
        return bounds.size.y >= 0.1f && bounds.size.y <= 4f &&
               bounds.size.x <= 4f && bounds.size.z <= 4f;
    }

    private static GameObject EncontrarJogadorComModelo()
    {
        PlayerMovement[] movimentos = UnityEngine.Object.FindObjectsByType<PlayerMovement>();
        foreach (PlayerMovement movimento in movimentos)
        {
            GameObject raiz = EncontrarRaizJogador(movimento.gameObject);
            if (raiz.name == PlayerRootName && TemBoundsDePersonagem(raiz))
                return raiz;
        }
        return null;
    }

    private static void SepararCenarioDaRaizDoJogador(GameObject raiz)
    {
        for (int i = raiz.transform.childCount - 1; i >= 0; i--)
        {
            Transform filho = raiz.transform.GetChild(i);
            if (filho.name.StartsWith("Bip", StringComparison.OrdinalIgnoreCase) && TemBoundsDePersonagem(filho.gameObject))
                continue;

            Undo.SetTransformParent(filho, null, "Separar cenário do jogador");
            if (filho.name != "Greybox_BipRPG")
                continue;

            RemoverComponente<CharacterController>(filho.gameObject);
            RemoverComponente<PlayerMovement>(filho.gameObject);
            RemoverComponente<Animator>(filho.gameObject);
            RestaurarLayersDoCenario(filho);

            Undo.RecordObject(filho.gameObject, "Restaurar grupo do cenário");
            if (filho.CompareTag("Player"))
                filho.tag = "Untagged";
            Undo.RecordObject(filho, "Restaurar posição do cenário");
            filho.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            filho.localScale = Vector3.one;
        }
        EditorSceneManager.MarkSceneDirty(raiz.scene);
    }

    private static bool AdicionarModeloComoFilho(GameObject raiz, GameObject modelo, UnityEngine.SceneManagement.Scene cena)
    {
        GameObject instancia = PrefabUtility.InstantiatePrefab(modelo, cena) as GameObject;
        if (instancia == null)
        {
            Debug.LogError("Não foi possível criar uma instância do modelo Bip.glb.");
            return false;
        }

        Undo.RegisterCreatedObjectUndo(instancia, "Adicionar modelo Bip");
        instancia.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Renderer[] renderers = instancia.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Undo.DestroyObjectImmediate(instancia);
            Debug.LogError("Bip.glb foi importado, mas não contém Renderer visível.");
            return false;
        }

        Bounds bounds = CalcularBounds(renderers);
        float chaoY = EncontrarAlturaDoChao(bounds, raiz.transform);
        Undo.RecordObject(raiz.transform, "Posicionar Bip no início da Vila");
        raiz.transform.SetPositionAndRotation(new Vector3(bounds.center.x, chaoY, bounds.center.z), Quaternion.identity);
        raiz.transform.localScale = Vector3.one;
        Undo.SetTransformParent(instancia.transform, raiz.transform, "Anexar modelo ao Bip");
        Vector3 ajuste = raiz.transform.InverseTransformVector(Vector3.up * (chaoY - bounds.min.y));
        Undo.RecordObject(instancia.transform, "Apoiar Bip no chão");
        instancia.transform.localPosition += ajuste;
        return true;
    }

    private static void RestaurarLayersDoCenario(Transform raiz)
    {
        if (raiz.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            Undo.RecordObject(raiz.gameObject, "Restaurar layer do cenário");
            raiz.gameObject.layer = 0;
        }
        foreach (Transform filho in raiz)
            RestaurarLayersDoCenario(filho);
    }

    private static void RemoverComponente<T>(GameObject objeto) where T : Component
    {
        T componente = objeto.GetComponent<T>();
        if (componente != null)
            Undo.DestroyObjectImmediate(componente);
    }

    private static Transform EncontrarVisual(Transform raiz)
    {
        foreach (Transform filho in raiz)
            if (filho.GetComponentInChildren<Renderer>(true) != null)
                return filho;

        return raiz.GetComponentInChildren<Renderer>(true) != null ? raiz : null;
    }

    private static Bounds CalcularBounds(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static float EncontrarAlturaDoChao(Bounds bounds, Transform modelo)
    {
        Vector3 origem = new Vector3(bounds.center.x, bounds.max.y + 2f, bounds.center.z);
        RaycastHit[] hits = Physics.RaycastAll(origem, Vector3.down, 100f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float menorDistancia = float.MaxValue;
        float altura = 0f;
        foreach (RaycastHit hit in hits)
        {
            Transform atingido = hit.collider.transform;
            if (atingido == modelo || atingido.IsChildOf(modelo))
                continue;
            if (hit.distance < menorDistancia)
            {
                menorDistancia = hit.distance;
                altura = hit.point.y;
            }
        }
        return altura;
    }

    private static Animator EncontrarAnimatorVisual(Transform raiz, Transform visual)
    {
        Animator animator = visual.GetComponent<Animator>();
        if (animator != null)
            return animator;

        Animator anterior = visual.GetComponentInChildren<Animator>(true);
        if (anterior == null)
            anterior = raiz.GetComponent<Animator>();

        animator = Undo.AddComponent<Animator>(visual.gameObject);
        if (anterior != null)
        {
            animator.avatar = anterior.avatar;
            animator.runtimeAnimatorController = anterior.runtimeAnimatorController;
            animator.applyRootMotion = anterior.applyRootMotion;
            animator.cullingMode = anterior.cullingMode;
            animator.updateMode = anterior.updateMode;
            Undo.DestroyObjectImmediate(anterior);
        }
        return animator;
    }

    private static void GarantirParametroSpeed(AnimatorController controller)
    {
        foreach (AnimatorControllerParameter parametro in controller.parameters)
        {
            if (parametro.name != "Speed")
                continue;
            if (parametro.type != AnimatorControllerParameterType.Float)
                Debug.LogError("O parâmetro Speed existente no Bip.controller precisa ser do tipo Float.");
            return;
        }
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
    }

    private static AnimatorState EncontrarEstado(AnimatorStateMachine maquina, BlendTree blendTree)
    {
        foreach (ChildAnimatorState item in maquina.states)
            if (item.state.motion == blendTree)
                return item.state;
        return null;
    }

    private static AnimationClip CriarOuAtualizarClipProcedural(string nome, Transform visual, float duracao)
    {
        string caminho = ArtPath + "/" + nome + ".anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(caminho);
        bool novo = clip == null;
        if (novo)
            clip = new AnimationClip { name = nome };
        else
            Undo.RecordObject(clip, "Atualizar animação procedural " + nome);

        clip.ClearCurves();
        clip.frameRate = 30f;

        float baseY = visual.localPosition.y;
        Keyframe[] posicaoKeys = { new Keyframe(0f, baseY), new Keyframe(duracao, baseY) };
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Transform), "m_LocalPosition.y"), new AnimationCurve(posicaoKeys));

        AnimationClipSettings configuracoes = AnimationUtility.GetAnimationClipSettings(clip);
        configuracoes.loopTime = true;
        configuracoes.loopBlend = true;
        AnimationUtility.SetAnimationClipSettings(clip, configuracoes);

        if (novo)
            AssetDatabase.CreateAsset(clip, caminho);
        else
            EditorUtility.SetDirty(clip);
        return clip;
    }

    private static BlendTree EncontrarBlendTree(AnimatorController controller)
    {
        foreach (ChildAnimatorState state in controller.layers[0].stateMachine.states)
            if (state.state.motion is BlendTree tree)
                return tree;
        return null;
    }

    private static void GarantirTagPlayer()
    {
        if (Array.IndexOf(UnityEditorInternal.InternalEditorUtility.tags, "Player") >= 0)
            return;
        UnityEngine.Object tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
        Undo.RecordObject(tagManager, "Criar tag Player");
        UnityEditorInternal.InternalEditorUtility.AddTag("Player");
    }

    private static int ObterOuCriarLayer(string nome)
    {
        string[] layers = UnityEditorInternal.InternalEditorUtility.layers;
        for (int i = 0; i < layers.Length; i++)
            if (layers[i] == nome)
                return LayerMask.NameToLayer(nome);

        UnityEngine.Object tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
        SerializedObject serialized = new SerializedObject(tagManager);
        SerializedProperty array = serialized.FindProperty("layers");
        for (int i = 8; i < array.arraySize; i++)
        {
            SerializedProperty layer = array.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(layer.stringValue))
            {
                Undo.RecordObject(tagManager, "Criar layer " + nome);
                layer.stringValue = nome;
                serialized.ApplyModifiedProperties();
                return i;
            }
        }
        Debug.LogError("Não há slots de layer livres para criar Player.");
        return 0;
    }

    private static void DefinirLayerRecursivo(Transform transformacao, int layer)
    {
        Undo.RecordObject(transformacao.gameObject, "Aplicar layer Player");
        transformacao.gameObject.layer = layer;
        foreach (Transform filho in transformacao)
            DefinirLayerRecursivo(filho, layer);
    }
}
