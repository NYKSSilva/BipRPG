# Aula 2 (IA) · O mago Lumen, diálogo e combate — BIP: A Última Centelha

---

## Slide 1

*Aula 2 de 5 · Versão com IA · Claude, Gemini e ChatGPT no VS Code*

### O mago Lumen e os ataques do Bip

**Com Claude, Gemini e ChatGPT**

- Pedir sistemas reutilizáveis: vida e diálogo
- Montar interface e NPC com menus de editor
- Depurar com a IA sem perder o controle

---

## Slide 2

*Roteiro da aula · 4 horas*

### O que vamos fazer hoje

- **0h–1h · Vida:** Health reutilizável e barra de vida.
- **1h–2h · Diálogo:** Dados, caixa de diálogo e QuestFlags.
- **2h–3h · Lumen:** Trigger, “Pressione E” e conversa.
- **3h–4h · Combate:** Golpe, Pulso de Luz, Dummy e debug.

**Você vai precisar**

- Projeto da aula 1
- Arquivo de regras da IA na raiz
- Modelo do Lumen
- TextMeshPro

**Ao final:** o Bip conversa com o Lumen, ganha o Pulso de Luz e derruba o boneco de treino.

---

## Slide 3

*Prompt 1 · Vida*

### Health e barra de vida

1. Depois do prompt: **BipRPG › Aula 2 › Criar Barra de Vida**.
2. **Confira:** Health no Bip e a barra no canto superior esquerdo.
3. Pergunte à IA: “Por que OnChanged é um UnityEvent e não um método comum?”
4. Commit: **Vida**.

**PROMPT · cole no chat da IA**

```text
Crie Scripts/Core/Health.cs, reutilizável por Bip, inimigos e boss:
- maxHealth (100), invulnerable e Current (só leitura fora da classe);
- UnityEvent<int, int> OnChanged (atual, máximo) e UnityEvent OnDeath;
- TakeDamage(int) ignora dano se invulnerável ou já morto; Heal(int) limitado ao máximo.
Crie Scripts/UI/HealthBar.cs, que escuta OnChanged e atualiza um Slider de 0 a 1.
Crie Editor/Aula2Setup.cs com o menu "BipRPG/Aula 2/Criar Barra de Vida": adiciona Health ao objeto com tag Player, cria um Canvas (Scale With Screen Size, 1920 × 1080) com um Slider sem handle no canto superior esquerdo, preenchimento ciano, com HealthBar já ligado ao Health do Bip.
```

---

## Slide 4

*Prompt 2 · Diálogo (dados)*

### Falas como asset

1. Depois do prompt: **BipRPG › Aula 2 › Criar Falas do Lumen**.
2. **Confira:** o asset Lumen_Intro em _Project/Data com as três falas.
3. Edite uma fala você mesmo no Inspector: é para isso que ele existe.
4. Pergunte à IA: “O que é um ScriptableObject e por que usar um aqui?”

**PROMPT · cole no chat da IA**

```text
Crie:
- Scripts/Core/QuestFlags.cs: classe estática com os bools HasLightPulse e BossDefeated.
- Scripts/Core/DialogueData.cs: ScriptableObject (menu BipRPG/Dialogue) com speakerName, uma lista de falas com TextArea e o bool unlocksLightPulse.
- No Aula2Setup.cs, o menu "BipRPG/Aula 2/Criar Falas do Lumen", que cria Assets/_Project/Data/Lumen_Intro.asset com speakerName "Arcano Lumen", unlocksLightPulse marcado e estas falas:
"Bip! Você ainda brilha azul."
"O Imperador Rubro roubou o Núcleo Aurora."
"Leve o Pulso de Luz. Use quando ele baixar a guarda."
```

---

## Slide 5

*Prompt 3 · Diálogo (tela)*

### A caixa de diálogo

1. **Antes, no Unity:** Window › TextMeshPro › **Import TMP Essential Resources**.
2. Depois do prompt: **BipRPG › Aula 2 › Criar Caixa de Diálogo**.
3. **Confira:** DialoguePanel desligado no Canvas e o DialogueUI com todos os campos preenchidos.
4. Peça para a IA explicar como o **Busy** resolve o problema do E.

**PROMPT · cole no chat da IA**

```text
Crie Scripts/UI/DialogueUI.cs com uma instância estática Instance:
- Open(DialogueData) mostra o painel, desliga o PlayerMovement do Bip e exibe a primeira fala;
- a ação Interact avança as falas; depois da última fecha o painel, religa o Bip e, se unlocksLightPulse, liga QuestFlags.HasLightPulse;
- propriedade Busy: verdadeira com o painel aberto ou no mesmo quadro em que ele abriu ou fechou.
No Aula2Setup.cs, crie o menu "BipRPG/Aula 2/Criar Caixa de Diálogo": no Canvas, o DialoguePanel na parte de baixo da tela com os textos TMP NameText e LineText, e um objeto DialogueUI com tudo ligado (inclusive o PlayerMovement do Bip). O painel começa desligado.
```

---

## Slide 6

*Prompt 4 · Lumen*

### Pressione E para conversar

1. **Antes:** arraste o Lumen para a praça da Vila e deixe-o **selecionado**.
2. Depois do prompt: **BipRPG › Aula 2 › Configurar Lumen**.
3. **Play:** chegue perto, aperte E e leia as três falas.
4. Saia do Play e peça: “Leia o Editor.log e veja se houve erro.”

**PROMPT · cole no chat da IA**

```text
Crie Scripts/Core/Interactable.cs: com o Player dentro do trigger e o DialogueUI sem Busy, mostra o texto de aviso; ao apertar Interact, esconde o texto e abre o diálogo do campo dialogue.
No Aula2Setup.cs, crie o menu "BipRPG/Aula 2/Configurar Lumen", que no objeto selecionado:
- adiciona um SphereCollider trigger de raio 2,5;
- cria no Canvas o texto "Pressione E para conversar", desligado;
- adiciona o Interactable com esse texto e o asset Lumen_Intro já ligados.
```

---

## Slide 7

*Prompt 5 · Combate*

### Golpe e Pulso de Luz

1. Depois do prompt: **BipRPG › Aula 2 › Preparar Combate**.
2. **Confira:** HitPoint e FirePoint filhos do Bip e o prefab **LightPulse** em Prefabs.
3. PlayerCombat precisa estar no **mesmo objeto do Animator**, senão o Animation Event não acha o método.
4. Pergunte à IA: “Por que linearVelocity e não velocity?”

**PROMPT · cole no chat da IA**

```text
Crie Scripts/Player/PlayerCombat.cs:
- Attack dispara o trigger Attack no Animator;
- método público DealMeleeDamage() para Animation Event: OverlapSphere em HitPoint, raio 0,8, só a layer Enemy, 20 de dano via Health;
- Pulse atira o Pulso de Luz só se QuestFlags.HasLightPulse, com recarga de 2 s, instanciando o prefab em FirePoint com linearVelocity 18 para frente.
Crie Scripts/Player/LightPulse.cs: 15 de dano, some em 3 s, ignora o Player e outros triggers, some ao bater.
No Aula2Setup.cs, menu "BipRPG/Aula 2/Preparar Combate": cria a layer Enemy se faltar; cria no Bip os filhos HitPoint (1 m à frente, altura do peito) e FirePoint (peito); cria o prefab LightPulse (esfera 0,4 ciano emissiva, collider trigger, Rigidbody sem gravidade); adiciona PlayerCombat no objeto do Animator do Bip com tudo ligado.
```

---

## Slide 8

*Prompt 6 · Treino*

### Boneco de treino e Animation Event

1. Peça à IA: “No Aula2Setup.cs, crie o menu **Criar Dummy**: Capsule na Vila, layer Enemy, Health 60, que se desativa no OnDeath via AddListener. E adicione ao Animator do Bip o trigger Attack com transição de Any State para o clipe de ataque.”
2. Rode o menu e confira o Dummy e o Animator.
3. O **Animation Event** você faz à mão (ao lado): eventos de clipes dentro do FBX ficam no Import Settings.

#### Animation Event à mão

**Play:** fale com o Lumen, golpeie e atire no Dummy até ele sumir.

- Selecione o FBX do Bip › Inspector › aba **Animation**
- Escolha o clipe de ataque e abra **Events**
- Arraste a agulha até o quadro do impacto (~40% do clipe)
- Clique em **Add Event** › Function: **DealMeleeDamage**
- **Apply** no fim do Inspector

---

## Slide 9

*Prompt 7 · Depurar com a IA*

### Investigar antes de consertar

1. Use este modelo sempre que algo não funcionar.
2. **“Antes de alterar”** obriga a IA a diagnosticar primeiro.
3. Ela vai pedir para você conferir coisas no Inspector: responda com o que vê.
4. Confirme com um **breakpoint** no TakeDamage (F5 › Attach to Unity). Só então: “Aplique a correção”.

**PROMPT · modelo para depurar**

```text
O golpe do Bip não está tirando vida do Dummy.
Antes de alterar qualquer arquivo:
1. Leia o Editor.log.
2. Leia @PlayerCombat.cs, @Health.cs e @Aula2Setup.cs.
3. Liste as possíveis causas, da mais provável para a menos provável, com a evidência de cada uma.
4. Me diga o que conferir no Inspector para confirmar cada causa.
5. Proponha a correção, mas não aplique ainda.
```

> **Nota para o professor:** Causas comuns: Dummy fora da layer Enemy, Animation Event com nome errado, PlayerCombat em outro objeto que não o do Animator, HitPoint longe demais.

---

## Slide 10

*Fechamento*

### Teste final e entregável

#### Checklist da aula

- Barra de vida reage ao dano
- Lumen mostra 'Pressione E' e conversa até o fim
- Pulso de Luz só funciona depois do diálogo
- Golpe e Pulso derrubam o Dummy
- Você explica Health, DialogueUI e PlayerCombat
- Commit **Aula 2 concluída**

#### Se algo der errado

- **E abre e fecha na hora:** peça para revisar a lógica do Busy
- **Menu criou objetos duplicados:** Ctrl+Z, ou peça para o menu checar se já existem
- **Textos TMP rosados ou vazios:** faltou importar o TMP Essential Resources
- **Conversa longa e confusa:** abra uma conversa nova e cole o prompt de novo

**Entregável:** o Bip conversa com o Lumen, ganha o Pulso de Luz e derruba o boneco de treino.
