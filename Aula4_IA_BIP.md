# Aula 4 (IA) · O Imperador Rubro e sua árvore de estados — BIP: A Última Centelha

---

## Slide 1

*Aula 4 de 5 · Versão com IA · Claude, Gemini e ChatGPT no VS Code*

### O Imperador Rubro

**Árvore de estados por prompt**

- Dividir um sistema grande em prompts pequenos
- Especificar duas fases e a janela de punição
- Revisar o código da IA procurando estados presos

---

## Slide 2

*Roteiro da aula · 4 horas*

### O que vamos fazer hoje

- **0h–1h · Ajustes e base:** Health, IStunnable, IState e BossController.
- **1h–2h · Fase 1:** Despertar, Perseguir, Escudo, Investida, Atordoado.
- **2h–3h · Fase 2:** Rugido, Espinhos, Invocar e Morte.
- **3h–4h · Montar e revisar:** Cena de teste, Animator e revisão.

**Você vai precisar**

- Projeto da aula 3
- Arquivo de regras da IA na raiz
- Prefab da Sentinela
- Modelo do boss

**Ao final:** o boss completo, com duas fases, funcionando numa cena de teste.

---

## Slide 3

*Planejamento*

### A árvore de estados que os prompts vão seguir

| Estado | Classe | Entra quando | Sai para |
| --- | --- | --- | --- |
| Adormecido | SleepState | início da cena | Despertar (wakeUp) |
| Despertar | AwakenState | wakeUp = true | Perseguir |
| Perseguir | ChaseState | padrão das duas fases | escolhe um ataque |
| Golpe de Escudo | ShieldBashState | Bip a 4 m ou menos | Perseguir (1,4 s) |
| Investida | ChargeState | Bip a 10 m ou mais | Recuperar |
| Recuperar | RecoverState | fim da Investida | Perseguir (1,5 s) |
| Atordoado | StunState | Pulso durante Recuperar | Perseguir (3 s) |
| Rugido | RoarState | vida chega a 50% | Perseguir (Fase 2) |
| Chuva de Espinhos | SpikeRainState | Fase 2, a cada 8 s | Perseguir |
| Invocar | SummonState | Fase 2, uma vez | Perseguir |
| Morte | DeathState | vida = 0 | fim |

> **Nota para o professor:** Por que vários prompts e não um só: um pedido gigante gera código gigante que ninguém revisa. Prompts pequenos geram partes que cabem numa revisão.

---

## Slide 4

*Prompt 1 · Ajustes*

### Preparar Health e o Pulso de Luz

1. “Sem mudar mais nada” limita o tamanho da alteração.
2. **Confira o diff** dos dois arquivos editados: só as linhas pedidas mudaram?
3. IStunnable.cs foi criado em Scripts/Core.

**PROMPT · cole no chat da IA**

```text
Faça três ajustes, sem mudar mais nada:
1. Health.cs: novo campo damageMultiplier (padrão 1); TakeDamage multiplica o dano por ele, arredondando para inteiro.
2. Crie Scripts/Core/IStunnable.cs: interface com o método void TryStun().
3. LightPulse.cs: ao acertar algo que implemente IStunnable, chame TryStun() antes de destruir o projétil.
Mostre o que mudou em cada arquivo.
```

---

## Slide 5

*Prompt 2 · Arquitetura*

### Padrão State e BossController

1. **Confira:** IState.cs, BossState.cs e BossController.cs em Scripts/Boss.
2. Os estados ainda não existem: a IA pode criar classes provisórias para compilar.
3. Pergunte à IA: “Desenhe em texto como o BossController chama os estados.”

**PROMPT · cole no chat da IA**

```text
Crie a base do boss em Scripts/Boss, no padrão State:
- IState: Enter(), Tick(), Exit().
- BossState (abstrata): guarda o BossController e um cronômetro time; Tick() soma o tempo e chama OnTick(); atalhos Go(IState) e ChaseAfter(segundos), que volta a perseguir após o tempo.
- BossController (implementa IStunnable), com campos públicos em [Header]: Animator, Health, NavMeshAgent, player; shieldRange 4, chargeRange 10, chargeSpeed 14, chargeCooldown 6, spikeCooldown 8, shieldDamage 20, chargeDamage 30; prefabs de espinho, guarda e núcleo; summonPoints; wakeUp; awakenTime 2.
Propriedades Phase, CanBeStunned, Summoned, NextCharge e NextSpikes. ChangeState com Debug.Log do nome. Com 50% de vida na Fase 1 → Fase 2 e Rugido. OnDeath → Morte. TryStun só se CanBeStunned. Métodos FacePlayer e HitPlayer(dano, alcance). Teclas só no Editor: F1 acorda, F2 tira 50 de vida, F3 atordoa.
Os estados virão depois: crie classes vazias provisórias para compilar.
```

---

## Slide 6

*Prompt 3 · Fase 1*

### Despertar, perseguir e atacar

1. **Confira:** BossStates.cs com sete classes.
2. A ordem dos ataques no ChaseState segue o prompt?
3. A Investida avisa 1 s antes de avançar?
4. Commit: **Boss fase 1**.

**PROMPT · cole no chat da IA**

```text
Em Scripts/Boss/BossStates.cs, implemente seguindo a árvore de estados:
- SleepState: espera wakeUp → Awaken.
- AwakenState: invulnerável, trigger Awaken; após awakenTime → Chase.
- ChaseState: persegue o Bip e escolhe nesta ordem: até shieldRange → ShieldBash; Fase 2 sem invocação → Summon; Fase 2 com espinhos prontos → SpikeRain; a chargeRange ou mais com investida pronta → Charge (1 na Fase 1, 2 na Fase 2).
- ShieldBashState: para, trigger Strike, dano uma vez em 0,6 s (alcance 4,5); volta em 1,4 s.
- ChargeState(n): mira no Bip por 1 s (aviso), avança reto com agent.Move a chargeSpeed até 1,8 s, dano uma vez ao encostar; repete se n > 1, senão Recover.
- RecoverState: 1,5 s com CanBeStunned ligado; ao sair, desliga.
- StunState: 3 s parado, trigger Stunned, damageMultiplier 2 (volta a 1 ao sair).
Remova as classes provisórias que estes substituem.
```

---

## Slide 7

*Prompt 4 · Fase 2*

### Rugido, espinhos, invocar, morte

1. **Confira:** SpikeMarker.cs criado e nenhuma classe provisória sobrando.
2. Console sem erros.
3. Commit: **Boss fase 2**.

**PROMPT · cole no chat da IA**

```text
Complete BossStates.cs com:
- RoarState: 2 s parado e invulnerável, trigger Roar.
- SpikeRainState: para, trigger Slam, cria 5 marcadores em pontos aleatórios num raio de 4 m em volta do Bip, agenda NextSpikes com spikeCooldown e volta em 1,2 s.
- SummonState: trigger Summon, cria uma Sentinela em cada summonPoint patrulhando os próprios summonPoints, marca Summoned e volta em 1,5 s.
- DeathState: para, trigger Death, QuestFlags.BossDefeated = true e cria o núcleo 1 m acima do boss.
Crie também Scripts/Boss/SpikeMarker.cs: espera 1 s (aviso), liga o visual dos espinhos, dá 15 de dano ao Player num raio de 1,2 m e se destrói em 0,6 s.
Remova as classes provisórias restantes. Quando eu voltar ao Unity, leia o Editor.log e confirme que não há erros de compilação.
```

---

## Slide 8

*Prompt 5 · Montar*

### O boss na cena de teste

1. **Antes:** File › Save As › **BossTest**. Apague tudo menos a Forja e o Bip. Arraste o modelo do Imperador para o centro e deixe-o **selecionado**.
2. Depois do prompt: **BipRPG › Aula 4 › Montar Boss**.
3. **Confira:** NavMeshAgent, Health 500, collider e BossController preenchido.
4. Leia os avisos no Console: clipes ausentes ficam para quando a arte chegar.

**PROMPT · cole no chat da IA**

```text
Crie Editor/Aula4Setup.cs com o menu "BipRPG/Aula 4/Montar Boss", que no objeto selecionado:
- adiciona NavMeshAgent (speed 3,5), Health 500, CapsuleCollider e BossController no mesmo objeto, com as referências ligadas e player = objeto com tag Player;
- cria os prefabs SpikeMarker (cilindro vermelho achatado sem collider, com filho Spikes desligado e o script SpikeMarker) e Nucleo (esfera ciano emissiva) em Prefabs, e liga no BossController;
- cria 2 SummonPoints na arena e liga o prefab Sentinela;
- cria Boss.controller com os triggers Awaken, Strike, Charge, Stunned, Roar, Slam, Summon e Death, cada um com transição de Any State para um estado com o clipe do FBX (sem clipe: estado vazio e aviso no Console);
- refaz o bake da NavMesh da cena.
```

---

## Slide 9

*Prompt 6 · Revisar*

### Procurar estados presos

1. Primeiro jogue na BossTest: **F1** acorda, chegue perto, afaste-se, use o Pulso na Recuperar, **F2** duas vezes.
2. Depois use este prompt só para leitura: nada é alterado.
3. Corrija só o que você entendeu e concorda.
4. Commit: **Aula 4 concluída**.

**PROMPT · só leitura, sem alterar arquivos**

```text
Revise BossController.cs e BossStates.cs procurando:
1. Estados sem saída, que podem prender o boss.
2. Lugares onde agent.isStopped fica true e nunca volta a false.
3. Ataques sem aviso de pelo menos 1 s.
4. Situações em que a Morte e o Rugido podem acontecer ao mesmo tempo.
Não altere nada. Para cada problema, mostre a linha, explique o risco e proponha a correção.
```

> **Nota para o professor:** A regra de design da batalha, todo ataque avisa pelo menos 1 s antes, vira um critério de revisão de código. É assim que o game designer revisa trabalho de IA sem ler cada linha.

---

## Slide 10

*Fechamento*

### Teste final e entregável

#### Checklist da aula

- O boss dorme até F1 ou wakeUp
- Golpe de Escudo de perto, Investida de longe
- Pulso na Recuperar atordoa e o dano dobra
- Em 50% de vida: Rugido e Fase 2
- Espinhos avisam e Sentinelas aparecem uma vez
- Revisão feita e problemas corrigidos

#### Se algo der errado

- **Boss parado:** “leia o Editor.log e mostre o último estado registrado”
- **Pulso não atordoa:** collider em outro objeto que não o do BossController
- **A IA reescreveu tudo:** rejeite o diff e peça “mude só o ChargeState”
- **Animação não troca:** nomes de trigger diferentes no código e no Animator

**Entregável:** boss com duas fases e todos os estados testados na cena BossTest.
