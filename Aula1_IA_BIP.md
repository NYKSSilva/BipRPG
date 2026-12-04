# &nbsp;Aula 1 (IA) · Projeto, cenário e o herói — BIP: A Última Centelha

---

## Slide 1

*Aula 1 de 5 · Versão com IA · Claude, Gemini e ChatGPT no VS Code*

### Projeto, cenário e o herói

**Com Claude, Gemini e ChatGPT**

- Configurar a IA, o Unity e o C\# no VS Code  
- Montar a cena com scripts de editor pedidos à IA  
- Construir cenário, Bip e animação só com prompts

> **Nota para o professor:** Nesta versão o aluno não digita C\#: ele descreve o comportamento e revisa o que a IA fez. Ler e entender o código continua obrigatório. É isso que separa usar IA de depender dela.

---

## Slide 2

*Roteiro da aula · 4 horas*

### O que vamos fazer hoje

- **0h–1h · VS Code \+ IA:** Extensões, ligação ao Unity e escolha da IA.  
- **1h–2h · Como trabalhar:** Scripts de editor, arquivo de regras e o ciclo do prompt.  
- **2h–3h · Cenário por prompt:** Pastas, Git, greybox e Input System.  
- **3h–4h · Bip por prompt:** Movimento, câmera, animação e revisão.

**Você vai precisar**

- Unity 6  
- VS Code  
- Conta Claude, Google ou ChatGPT  
- Extensão da IA escolhida  
- Modelos FBX

**Ao final:** o Bip anda pelo greybox, tudo construído com prompts e revisado pelo aluno.

---

## Slide 3

*Passo 1 · Extensões*

### Unity, C\# e uma das três IAs

1. **VS Code** › Extensions (Ctrl+Shift+X).  
2. Instale **Unity** (Microsoft). Ela já traz **C\# Dev Kit**, **C\#** e **.NET Install Tool**.  
3. Instale a extensão da IA escolhida (tabela ao lado) e entre com a conta dela.  
4. Os prompts das aulas são os mesmos para as três: a turma pode misturar.  
5. Desafio: rode o mesmo prompt em duas IAs e compare o código.

#### As três IAs no VS Code

As três leem e editam os arquivos do projeto, rodam comandos no terminal e pedem permissão antes de agir.

| IA | Extensão | Conta |
| :---- | :---- | :---- |
| Claude | Claude Code for VS Code (Anthropic) | Claude |
| Gemini | Gemini Code Assist (Google) | Google |
| ChatGPT | Codex (OpenAI) | ChatGPT |

---

## Slide 4

*Passo 2 · Ligar ao Unity*

### VS Code como editor de scripts

1. **Manual antes:** crie o projeto **BipRPG** (Universal 3D) no Unity Hub.  
2. **Unity** › Edit › Preferences › **External Tools** › External Script Editor: **Visual Studio Code**.  
3. Clique em **Regenerate project files**.  
4. **Unity** › Assets › **Open C\# Project**: o VS Code abre a pasta do projeto.  
5. É nessa pasta que a IA vai trabalhar.

#### Como saber que funcionou

- Duplo clique num .cs no Unity abre o VS Code  
- O IntelliSense sugere **MonoBehaviour** ao digitar  
- O chat da IA trabalha na **pasta raiz** do projeto, a que contém Assets  
- Ao voltar para o Unity, ele recompila o que a IA salvou

---

## Slide 5

*Passo 3 · A IA no VS Code*

### Quem faz o quê

1. Abra o chat da IA e escreva o pedido em português.  
2. Use o modo que **edita arquivos** (tabela ao lado).  
3. Antes de editar ou rodar comandos, a IA **pede permissão**: leia e aprove.  
4. As mudanças aparecem como **diff**: aceite ou rejeite cada uma.  
5. Use **@** para citar arquivos: **@PlayerMovement.cs**.

#### Divisão de trabalho

Modo que edita: **Claude Code** pede permissão por padrão; no **Gemini Code Assist**, ligue **Agent**; no **Codex**, escolha **Agent**.

| A IA | Você no Unity |
| :---- | :---- |
| escreve e edita scripts C\# | clica no menu que ela criou |
| cria scripts de editor que montam a cena | aperta Play e joga |
| edita arquivos de texto (.inputactions, .gitignore) | instala pacotes no Package Manager |
| roda Git no terminal | confere a cena e os prefabs |
| lê o Editor.log e corrige erros | conta o que sentiu no jogo |

---

## Slide 6

*Passo 4 · A técnica*

### Script de editor: a cena montada por um menu

1. A IA não clica no Unity. Então ela escreve um script que **clica por você**.  
2. O script fica em **Assets/\_Project/Editor** e cria um menu **BipRPG** na barra do Unity.  
3. Você clica uma vez e a cena é montada.  
4. Errou? **Ctrl+Z** desfaz, você pede o ajuste e clica de novo.

**Exemplo do que a IA gera**

```c#
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Aula1Setup
{
    [MenuItem("BipRPG/Aula 1/Montar Greybox")]
    static void MontarGreybox()
    {
        var vila = new GameObject("Zona1_Vila");
        Undo.RegisterCreatedObjectUndo(vila, "Greybox");
        var chao = GameObject.CreatePrimitive(PrimitiveType.Cube);
        chao.name = "Chao";
        chao.transform.SetParent(vila.transform);
        chao.transform.localScale = new Vector3(40, 1, 40);
        // ... muros, caixas, arena, luzes
        EditorSceneManager.MarkSceneDirty(vila.scene);
    }
}
```

> **Nota para o professor:** Vantagem extra: o menu é reproduzível. Se a cena estragar, o aluno roda o menu numa cena nova e tem tudo de volta. É também um ótimo primeiro contato com a API do editor.

---

## Slide 7

*Passo 5 · Regras do projeto*

### Arquivo de regras: o combinado com a IA

1. Crie o arquivo na raiz do projeto, ao lado de Assets, com o nome que a sua IA lê:  
2. **CLAUDE.md** (Claude), **GEMINI.md** (Gemini) ou **AGENTS.md** (ChatGPT/Codex). O texto é o mesmo.  
3. A IA lê esse arquivo sozinha no início de cada conversa.  
4. Com as regras combinadas, os prompts das aulas ficam curtos. Faça commit dele.

> **Dica:** No Mac, o log fica em **\~/Library/Logs/Unity/Editor.log**.

**CLAUDE.md · GEMINI.md · AGENTS.md**

```
### BipRPG: regras para a IA
- Unity 6 (URP), C#. Scripts em Assets/_Project/Scripts/<Pasta>.
- Input System: InputSystem.actions.FindAction("Nome").
- Unity 6: Rigidbody.linearVelocity (não velocity).
- Um MonoBehaviour por arquivo, nome da classe = nome do arquivo.
- Campos ajustáveis: public e agrupados com [Header].
- Comentários curtos em português.
- Nunca apague ou renomeie arquivos sem me perguntar.
- Você não acessa o editor. Para montar cena, prefabs e assets,
  crie um script em Assets/_Project/Editor com
  [MenuItem("BipRPG/...")], use Undo e marque a cena alterada.
  Depois me diga qual menu clicar.
- Prefira ligar eventos por código (AddListener) a pedir cliques.
- Erros: leia %LOCALAPPDATA%\Unity\Editor\Editor.log e corrija.
- No fim, liste o que mudou e o que devo testar no Play.

### Personagens
Bip (Player, tag e layer Player) · Arcano Lumen (NPC)
Sentinela Rubra (layer Enemy) · Imperador Rubro (boss)
```

---

## Slide 8

*Passo 5 · Regras do projeto*

### Por que cada regra está no arquivo

| Regra no arquivo | Por que ela existe |
| :---- | :---- |
| Unity 6 (URP), C\#, scripts em \_Project/Scripts | Código da versão certa e arquivos sempre no mesmo lugar |
| InputSystem.actions.FindAction("Nome") | Usa o Input System novo; o antigo dá erro neste projeto |
| Rigidbody.linearVelocity | O nome mudou no Unity 6, e a IA tende a usar o antigo |
| Um MonoBehaviour por arquivo | Exigência do Unity para colocar o script num objeto |
| Campos public com \[Header\] | Valores ajustáveis e organizados no Inspector |
| Comentários em português | Para a turma entender o que a IA escreveu |
| Não apagar nem renomear sem perguntar | Trava de segurança: evita quebrar a cena |
| Script de editor com menu **BipRPG** | A IA não clica no Unity: ela cria o menu e você clica |
| Usar Undo e marcar a cena alterada | Ctrl+Z desfaz, e o Unity lembra de salvar |
| Ligar eventos por código (AddListener) | Menos cliques no Inspector |
| Ler o **Editor.log** | A IA não vê o Console, mas lê o log onde o Unity grava os erros |
| Listar o que mudou e o que testar | Você revisa e testa sabendo o que procurar |
| Personagens com tags e layers | Mesmos nomes em todas as aulas; os scripts sabem quem é quem |

> **Nota para o professor:** Dica de aula: peça aos alunos um prompt sem o arquivo de regras e outro com ele, e compare o código. Sem as regras, é comum a IA usar Input.GetKey (sistema antigo), Rigidbody.velocity (nome antigo) e espalhar scripts pela pasta Assets. O arquivo de regras é lido sozinho pela IA no início de cada conversa: CLAUDE.md no Claude, GEMINI.md no Gemini e AGENTS.md no Codex (ChatGPT). O conteúdo é o mesmo nos três.

---

## Slide 9

*Passo 6 · Como trabalhar*

### O ciclo de cada prompt

1. **Prompt:** o que fazer, onde e como saber que ficou pronto.  
2. **Aprovar:** leia cada pedido de permissão da IA.  
3. **Revisar:** a IA mostra o que mudou em cada arquivo (o **diff**): **verde** é linha nova, **vermelho** é linha apagada. Leia e só então clique em **Aceitar** (ou **Rejeitar**).  
4. **Unity:** volte ao editor, espere compilar e clique no menu **BipRPG**.  
5. **Testar:** Play. A IA não sente o jogo; você sente.  
6. **Corrigir:** “Leia o Editor.log e corrija o erro.”  
7. **Commit:** um commit por prompt que funcionou.

#### Prompts que sempre ajudam

- “**Explique** este script linha a linha para um iniciante.”  
- “Antes de mudar qualquer coisa, **descreva o plano**.”  
- “**Não altere** nada; só aponte os problemas.”  
- “O que eu devo **testar** no Play para saber se funcionou?”  
- “Estou vendo **isto** no Inspector: …” (descreva ou cole o erro)

> **Nota para o professor:** Regra da turma: ninguém faz commit de código que não sabe explicar. Peça que um colega aponte uma linha aleatória e o autor explique.

---

## Slide 10

*Prompt 1 · Projeto*

### Pastas, Git e .gitignore

1. **Antes:** arraste os FBX para Assets no Unity.  
2. Cole o prompt e aprove os comandos no terminal.  
3. **Depois, no Unity:** File › Save As › **\_Project/Scenes/Main**.  
4. **Confira:** pastas no Project e o commit no Source Control.

> **Dica:** Mover um asset **sem o .meta** faz o Unity perder as referências a ele.

**PROMPT · cole no chat da IA**

```
1. Crie em Assets/_Project as pastas: Art/Characters, Data, Editor, Materials, Prefabs, Scenes e Scripts com Core, Player, AI, Boss e UI.
2. Mova os FBX que estão soltos em Assets para Art/Characters, sempre junto com o arquivo .meta de cada um.
3. Crie na raiz um .gitignore para Unity (Library, Temp, Obj, Build, Builds, Logs, UserSettings, .vs, *.csproj, *.sln).
4. Inicialize o Git e faça o commit "Projeto inicial".
No fim, mostre a árvore de pastas criada.
```

---

## Slide 11

*Prompt 2 · Teste do ciclo*

### A IA escreve, o Unity roda, a IA lê

1. Arraste o **HelloBip** para a Main Camera e aperte Play por alguns segundos.  
2. Saia do Play e cole o segundo prompt: “Leia o Editor.log e me diga a mensagem.”  
3. Se ele achar a mensagem, o ciclo completo funciona.  
4. Bônus: breakpoint no Debug.Log e **F5** › Attach to Unity.

**PROMPT · cole no chat da IA**

```
Crie Assets/_Project/Scripts/HelloBip.cs que escreve no Console "Olá, Bip! A IA está conectada." no Start.
Me diga em qual objeto devo colocar o script.

(depois do Play)
Leia o Editor.log e me diga exatamente a mensagem do HelloBip que apareceu.
```

> **Nota para o professor:** Este teste ensina o ciclo da aula inteira: a IA não vê o Unity, mas lê o log que o Unity escreve. Peça para apagar o HelloBip no fim.

---

## Slide 12

*Prompt 3 · Cenário*

### Greybox das três zonas

1. Volte ao Unity, espere compilar e clique em **BipRPG › Aula 1 › Montar Greybox**.  
2. **Confira na Scene:** três zonas ligadas por corredor e portão.  
3. Não gostou? “Deixe o Pátio 10 m mais largo” e rode o menu de novo depois do **Ctrl+Z**.  
4. Salve a cena e faça o commit.

**PROMPT · cole no chat da IA**

```
Crie Assets/_Project/Editor/Aula1Setup.cs com o menu "BipRPG/Aula 1/Montar Greybox", que monta na cena aberta, com cubos e cilindros cinza:
- Zona1_Vila: chão de 40 × 40 m com uma praça circular no centro.
- Corredor de 6 m de largura e 20 m até a Zona 2.
- Zona2_Patio: 50 × 30 m, muros de 3 m nas bordas e 10 caixas de 1,5 m chamadas Caixa_01 a Caixa_10.
- Portão de 6 m de largura até a Zona 3.
- Zona3_Forja: arena circular de 30 m de diâmetro com 4 pilares de 2 × 2 × 5 m.
Agrupe cada zona num objeto vazio. Ajuste a Directional Light para um tom azulado e crie uma Point Light vermelha na Forja. Use Undo e marque a cena como alterada.
```

---

## Slide 13

*Prompt 4 · Controles*

### Ação Pulse no Input System

1. **Antes, no Unity:** Project Settings › Player › Active Input Handling \= **Input System Package**.  
2. O **.inputactions** é um arquivo de texto (JSON): a IA edita direto.  
3. **Confira:** abra InputSystem\_Actions e veja **Pulse** no mapa Player.

**PROMPT · cole no chat da IA**

```
Edite Assets/InputSystem_Actions.inputactions (é JSON):
- no mapa Player, adicione a ação Pulse do tipo Button;
- bindings: <Keyboard>/q e <Mouse>/rightButton, no grupo Keyboard&Mouse;
- gere ids novos (GUID) e não altere mais nada no arquivo.
Depois me mostre uma tabela com as ações do mapa Player e seus bindings de teclado e mouse.
```

---

## Slide 14

*Prompt 5 · O Bip*

### Movimento do herói

1. **Antes:** arraste o modelo do Bip para o início da Vila e deixe-o **selecionado**.  
2. Depois do prompt: **BipRPG › Aula 1 › Configurar Bip**.  
3. **Confira no Play:** WASD anda, Espaço pula, o Bip vira para onde anda.  
4. Pergunte à IA: “Explique o PlayerMovement linha a linha para um iniciante.”

**PROMPT · cole no chat da IA**

```
Crie Scripts/Player/PlayerMovement.cs:
- anda com a ação Move relativa à câmera (ignorando o Y da câmera), velocidade 5;
- vira suavemente para a direção do movimento;
- pula com Jump (altura 1,2 m) só no chão, com gravidade -20;
- campos public: speed, jumpHeight, gravity, cam (se vazio, usa Camera.main) e animator;
- envia ao Animator o float Speed (0 parado, 1 correndo) com suavização, só se houver animator.
No Aula1Setup.cs, crie o menu "BipRPG/Aula 1/Configurar Bip", que no objeto selecionado: põe a tag Player, cria a layer Player se faltar e a aplica, adiciona um CharacterController ajustado ao tamanho do modelo e o PlayerMovement.
```

> **Nota para o professor:** Peça para alunos rodarem este mesmo prompt duas vezes, em conversas novas, e compararem o código. É uma ótima conversa sobre leitura de código.

---

## Slide 15

*Passo 7 · Câmera*

### Às vezes clicar é mais rápido

1. Package Manager › Unity Registry › **Cinemachine** › Install.  
2. GameObject › Cinemachine › Targeted Cameras › **FreeLook Camera**.  
3. **Tracking Target**: arraste o Bip.  
4. Add Extension › **Cinemachine Deoccluder**.  
5. Play: o mouse gira a câmera e o Bip anda para onde ela aponta.

#### Quando não pedir à IA

Depois, pergunte à IA: “O PlayerMovement continua usando a câmera certa com a Cinemachine? Explique por quê.”

- Instalar pacotes: o Package Manager resolve versões sozinho  
- Ações de 3 ou 4 cliques que você só faz uma vez  
- Ajustes visuais: enquadramento, cor, luz, posição  
- Testar o jogo: só você sente se está bom

---

## Slide 16

*Prompt 6 · Animação*

### Parado, andando, correndo

1. Com o Bip selecionado: **BipRPG › Aula 1 › Criar Animator do Bip**.  
2. **Confira:** Animator do Bip com a Blend Tree e o parâmetro Speed.  
3. No Play, a animação acompanha a velocidade.  
4. Leia a lista de pendências que a IA deixou no Console.

**PROMPT · cole no chat da IA**

```
No Aula1Setup.cs, crie o menu "BipRPG/Aula 1/Criar Animator do Bip", que:
- cria Assets/_Project/Art/Characters/Bip.controller com o parâmetro float Speed e uma Blend Tree 1D: Idle em 0, Andar em 0.5, Correr em 1;
- procura os clipes no FBX do Bip pelo nome (idle, walk, run e variações em português); clipe que não achar fica vazio e vira um aviso no Console;
- atribui o controller ao Animator do objeto selecionado e liga esse Animator no campo animator do PlayerMovement.
Use a API UnityEditor.Animations.
```

---

## Slide 17

*Fechamento*

### Teste final e entregável

#### Checklist da aula

- Extensão da IA, Unity, C\# Dev Kit e C\# instalados  
- VS Code abre os scripts e a IA vê o projeto  
- Arquivo de regras na raiz e commit feito  
- Greybox montado pelo menu BipRPG  
- O Bip anda, pula, vira, com câmera e animação  
- Você consegue **explicar** o PlayerMovement

#### Se algo der errado

- **Menu BipRPG não aparece:** erro de compilação. “Leia o Editor.log e corrija”  
- **A IA não acha o projeto:** abra a pasta raiz (a que tem Assets) no VS Code  
- **A IA mexeu no que não devia:** rejeite o diff ou Source Control › Discard  
- **Menu rodou duas vezes:** Ctrl+Z ou apague os objetos duplicados

**Entregável:** cena Main com o Bip andando pelo greybox, construída com prompts e versionada no Git.