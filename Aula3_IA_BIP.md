# Aula 3 (IA) · Sentinelas com NavMesh — BIP: A Última Centelha

---

## Slide 1

*Aula 3 de 5 · Versão com IA · Claude, Gemini e ChatGPT no VS Code*

### Sentinelas com NavMesh

**Com Claude, Gemini e ChatGPT**

- Gerar a NavMesh e as rotas por prompt
- Descrever uma máquina de estados para a IA escrever
- Testar, ler os logs e balancear com ajuda da IA

---

## Slide 2

*Roteiro da aula · 4 horas*

### O que vamos fazer hoje

- **0h–1h · NavMesh e rotas:** Bake, obstáculos, waypoints e Sentinelas.
- **1h–2h · Especificar a IA:** Tabela de transições vira prompt.
- **2h–3h · Testar e entender:** Logs, Gizmos e explicação do código.
- **3h–4h · Prefab e balanceamento:** Várias Sentinelas e valores de jogo.

**Você vai precisar**

- Projeto da aula 2
- Arquivo de regras da IA na raiz
- Mapa do Pátio desenhado em casa

**Ao final:** o Pátio tem Sentinelas que patrulham, desconfiam, perseguem e atacam o Bip.

---

## Slide 3

*Prompt 1 · NavMesh*

### Onde as Sentinelas podem andar

1. **Antes, no Unity:** Package Manager › Unity Registry › **AI Navigation** › Install.
2. Depois do prompt: **Bip-project › Aula 3 › Gerar NavMesh**.
3. **Confira na Scene:** a área azul cobre o Pátio e contorna as caixas.
4. Commit: **NavMesh**.

**PROMPT · cole no chat da IA**

```text
Crie Editor/Aula3Setup.cs com o menu "Bip-project/Aula 3/Gerar NavMesh", que:
- cria (ou reaproveita) o objeto NavMesh com um NavMeshSurface (Collect Objects: All) do pacote Unity.AI.Navigation;
- adiciona NavMeshObstacle com Carve ligado em todos os objetos cujo nome começa com Caixa_;
- faz o bake chamando BuildNavMesh() e escreve no Console quantas caixas configurou.
Depois, me explique o que pode deixar uma área sem NavMesh (por exemplo, um corredor mais estreito que o agente).
```

---

## Slide 4

*Prompt 2 · Rotas*

### Waypoints e Sentinelas na cena

1. **Antes:** arraste dois modelos da Sentinela para o Pátio e deixe **os dois selecionados**.
2. Compare as rotas do prompt com o mapa que você desenhou e ajuste o texto.
3. Depois do prompt: **Bip-project › Aula 3 › Criar Rotas e Sentinelas**.
4. **Confira:** Route_A e Route_B no chão, Sentinelas com NavMeshAgent e Health.

**PROMPT · cole no chat da IA**

```text
No Aula3Setup.cs, crie o menu "Bip-project/Aula 3/Criar Rotas e Sentinelas":
- dentro de Zona2_Patio, cria Route_A (WP_A1 a WP_A4, um retângulo pelo lado esquerdo) e Route_B (WP_B1 a WP_B3, um zigue-zague pelo meio), com os pontos no chão;
- renomeia os dois objetos selecionados para Sentinela_A e Sentinela_B e coloca cada um no primeiro waypoint da sua rota;
- em cada Sentinela: tag Enemy (crie se faltar), layer Enemy, NavMeshAgent e Health 60, que desativa o objeto no OnDeath (via AddListener num script pequeno, se precisar).
Use Undo e marque a cena como alterada.
```

---

## Slide 5

*Planejar antes do prompt*

### A tabela que vira o prompt

| De | Quando | Para |
| --- | --- | --- |
| Patrulha | vê o Bip | Suspeita |
| Suspeita | ainda vê após 1 s | Perseguir |
| Suspeita | perdeu por 2 s | Retornar |
| Perseguir | a 2 m ou menos e vendo | Atacar |
| Perseguir | 4 s sem ver | Retornar |
| Atacar | Bip passou de 2,5 m | Perseguir |
| Retornar | vê o Bip | Perseguir |
| Retornar | chegou ao waypoint | Patrulha |

> **Dica:** O trabalho de design é este. Com a tabela pronta, o prompt é só a tabela escrita em frases. **IA boa não salva especificação ruim.**

> **Nota para o professor:** Faça a turma completar a tabela no quadro antes de mostrar a resposta. Depois mostre o próximo slide: o prompt é a tabela quase palavra por palavra.

---

## Slide 6

*Prompt 3 · GuardAI*

### A máquina de estados

1. Este é o prompt mais importante da aula: releia antes de enviar.
2. **Confira:** GuardAI.cs com o enum e um método por estado.
3. Console sem erros após recompilar.
4. Rode o mesmo prompt numa conversa nova e compare.

**PROMPT · cole no chat da IA**

```text
Crie Scripts/AI/GuardAI.cs, uma máquina de estados com enum GuardState { Patrol, Suspicious, Chase, Attack, Return } e um switch no Update:
- Patrol: segue os waypoints em loop (patrolSpeed 2). Vê o Bip → Suspicious.
- Suspicious: para e vira para a última posição vista. Ainda vê após 1 s → Chase. Perdeu por 2 s → Return.
- Chase: vai até a última posição vista (chaseSpeed 4,5). A 2 m e vendo → Attack. 4 s sem ver → Return.
- Attack: vira para o Bip e dá 10 de dano a cada 1,5 s via Health. Bip além de 2,5 m → Chase.
- Return: volta ao waypoint atual. Vê o Bip → Chase. Chegou → Patrol.
Visão: até 12 m, cone de 60°, Linecast dos olhos (1,5 m) contra obstacleMask, que nunca inclui o Player.
Toda troca passa por ChangeState(next) com Debug.Log "nome: antigo -> novo". Envie o float Speed ao Animator. Desenhe o cone em OnDrawGizmosSelected. Campos ajustáveis públicos com [Header].
```

---

## Slide 7

*Prompt 4 · Ligar e observar*

### A IA lê os logs, você joga

1. Depois do prompt: **Bip-project › Aula 3 › Ligar Sentinelas**.
2. Aperte Play por uns 15 segundos, entre no cone de uma Sentinela e saia do Play.
3. Cole o segundo prompt: a IA lê as trocas de estado no Editor.log.
4. Selecione uma Sentinela para ver o cone amarelo na Scene. Commit: **Sentinelas**.

**PROMPT · cole no chat da IA**

```text
No Aula3Setup.cs, crie o menu "Bip-project/Aula 3/Ligar Sentinelas": adiciona GuardAI à Sentinela_A e à Sentinela_B, liga os waypoints de Route_A e Route_B e configura obstacleMask só com a layer Default.

(depois do Play)
Leia o Editor.log e me mostre as trocas de estado de cada Sentinela. Alguma ficou parada? Se sim, investigue a causa antes de alterar algo.
```

---

## Slide 8

*Prompt 5 · Entender o código*

### Peça para a IA ensinar

1. Peça para a IA **não alterar arquivos**: ela só lê e explica.
2. Responda as perguntas que a IA fizer, sem olhar o código.
3. Errou alguma? Peça para ela explicar de outro jeito.
4. Tarefa: cada aluno explica CanSeePlayer para um colega.

**PROMPT · só leitura, sem alterar arquivos**

```text
Explique o GuardAI.cs para um iniciante em programação:
1. O que é um enum e por que usamos um aqui.
2. Por que o CanSeePlayer testa distância, depois ângulo e só depois o Linecast.
3. Por que o Attack usa 2,5 m para voltar a perseguir, se o alcance é 2 m.
No fim, me faça 3 perguntas para verificar se entendi.
```

> **Nota para o professor:** O terceiro item é a folga que evita o guarda alternar entre Atacar e Perseguir sem parar no limite. É um bom exemplo de detalhe que a IA acerta mas o aluno não percebe.

---

## Slide 9

*Prompt 6 · Prefab e balanceamento*

### Várias Sentinelas, números de jogo

1. Depois do prompt: **Bip-project › Aula 3 › Criar Prefab e Mais Sentinelas**.
2. **Confira:** Prefabs/Sentinela.prefab e quatro Sentinelas no Pátio.
3. Leia a tabela de valores que a IA sugeriu. Você concorda?
4. Escolha os valores **você**, aplique no prefab e jogue. Regra: chaseSpeed menor que a velocidade do Bip (5).

**PROMPT · cole no chat da IA**

```text
No Aula3Setup.cs, crie o menu "Bip-project/Aula 3/Criar Prefab e Mais Sentinelas":
- salva a Sentinela_A como Assets/_Project/Prefabs/Sentinela.prefab (PrefabUtility) e troca a Sentinela_B por uma instância dele, mantendo a rota;
- cria mais duas instâncias com rotas novas, Route_C e Route_D, cobrindo o fundo do Pátio.
Depois, sugira valores para um modo Fácil e um Normal de viewDistance, viewAngle, chaseSpeed, attackCooldown e damage, numa tabela, explicando o efeito de cada um no jogador. Não aplique os valores.
```

---

## Slide 10

*Fechamento*

### Teste final e entregável

#### Checklist da aula

- NavMesh cobre o Pátio e contorna as caixas
- Quatro Sentinelas patrulham suas rotas
- Ao ver o Bip: desconfiam, perseguem e atacam
- Perdem o Bip atrás de um muro e voltam à rota
- Você explica o CanSeePlayer sem olhar o código
- Commit **Aula 3 concluída**

#### Se algo der errado

- **Sentinela parada:** fora da área azul. Rode o Gerar NavMesh de novo
- **Nunca vê o Bip:** obstacleMask com a layer Player. Peça para conferir
- **A IA mudou o que não devia:** rejeite o diff e repita com “só isto”
- **Código diferente a cada conversa:** normal; compare com a tabela de transições

**Entregável:** Pátio com quatro Sentinelas que patrulham, desconfiam, perseguem e atacam.
