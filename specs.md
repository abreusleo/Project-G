# Agar.io S&box — Spec Driven Design Document

**Data:** 2026-05-04  
**Status:** Aprovado  
**Plataforma:** PC via S&box (Source 2 + C# 11 + .NET 9)

---

## 1. Visão Geral

Jogo multiplayer competitivo tipo agar.io rodando em S&box. Jogadores controlam esferas 3D em perspectiva top-down, crescem consumindo comida e células menores, e competem para se tornarem a maior célula da partida. Partidas de 2–16 jogadores, sem servidor dedicado (modelo host-client nativo do S&box).

**Objetivo do jogador:** Crescer ao máximo sem ser absorvido. Vence quem sobreviver mais tempo ou atingir maior massa.

---

## 2. Plataforma e Stack

| Item | Decisão |
|------|---------|
| Engine | S&box (Source 2 modificado) |
| Linguagem | C# 11 / .NET 9 |
| Perspectiva | 3D top-down, câmera ortográfica acima |
| Representação de célula | Esfera 3D (`ModelRenderer` + `SphereCollider`) |
| Rede | Host-client nativo S&box (`[Sync]`, `[Rpc]`) |
| Jogadores por partida | 2–16 |

---

## 3. Arquitetura

### 3.1 Estrutura da Scene

```
GameManager (GameObject)
├── SpawnSystem (Component)       — spawn de jogadores e respawn
├── FoodSpawner (Component)       — geração contínua de comida
├── PowerUpSpawner (Component)    — spawn e respawn de power-ups
└── Leaderboard (Component)       — ranking em tempo real

Cell (GameObject) × N            — uma por célula ativa no mundo
├── CellMovement (Component)
├── CellGrowth (Component)
├── CellSplit (Component)
├── CellAbsorption (Component)
└── SpeedBoost (Component)

Food (GameObject) × M            — partículas de comida
└── FoodPickup (Component)

PowerUp_Speed (GameObject) × K   — itens de velocidade
└── SpeedPowerUp (Component)
```

### 3.2 Autoridade de Rede

- **Host** valida toda física, colisão e absorção.
- **Cliente** faz predição local do movimento para responsividade visual.
- Divergência de posição > 50 unidades dispara correção suave via `Vector3.Lerp`.
- Nenhuma lógica de jogo é aceita de clientes sem passar pelo host.

### 3.3 Dados Sincronizados

```csharp
// Em Cell
[Sync] public float Mass { get; set; }
[Sync] public int OwnerId { get; set; }
[Sync] public bool SpeedBoostActive { get; set; }

// RPCs host → todos
[Rpc.Broadcast] void OnCellDestroyed( Guid cellId ) {}
[Rpc.Broadcast] void OnCellSpawned( Vector3 pos, float mass ) {}
[Rpc.Broadcast] void OnPlayerEliminated( int playerId ) {}

// RPCs cliente → host
[Rpc.Host] void RequestMove( Vector3 direction ) {}
[Rpc.Host] void RequestSplit( Vector3 mouseWorldPos ) {}
```

---

## 4. Componentes

### CellMovement
- **Input:** WASD → vetor de direção normalizado
- **Mouse:** usado exclusivamente como referência direcional para split/eject (raycast mouse → world space)
- **Velocidade:** `speed = baseSpeed / sqrt(mass)` — células maiores se movem mais devagar
- **Rede:** cliente aplica movimento localmente (predição), envia `RequestMove(direction)` ao host

### CellGrowth
- **Responsabilidade:** manter `Mass` e escala visual sincronizadas
- **Fórmula de escala:** `radius = sqrt(mass / π)`
- **API pública:** `AddMass(float amount)` — chamado por `CellAbsorption` e `FoodPickup`
- Atualiza `ModelRenderer` scale a cada mudança de massa

### CellSplit
- **Trigger:** tecla SPACE
- **Pré-condições:** cooldown de 200ms decorrido + massa > massa_mínima_split + células do jogador < 4
- **Direção:** `normalize(mouseWorldPos - posicaoAtual)` (raycast do cursor)
- **Célula filha:** massa = metade da original, velocidade inicial = direção × 600 u/s, desacelera por drag até velocidade normal
- **Reunificação:** células do mesmo jogador podem se reunir após 10 segundos separadas

### CellAbsorption
- **Trigger:** `OnTriggerEnter` com outro `Cell` GameObject
- **Guarda de autoridade:** só executa no host
- **Regra de absorção:** `raio_proprio > raio_outro × 1.15`
- **Se absorção válida:** chama `CellGrowth.AddMass(massa_absorvida)` → broadcast `OnCellDestroyed`
- **Se absorção inválida:** colisão física normal (esferas se empurram via Rigidbody)

### SpeedBoost
- **Estado:** `isActive` (bool), `remainingTime` (float)
- **Efeito:** multiplica velocidade do `CellMovement` por `2.0x`
- **Duração:** 5 segundos
- **API pública:** `Activate()` — chamado por `SpeedPowerUp`
- `[Sync] SpeedBoostActive` propaga efeito visual (brilho/partícula) para todos os clientes

### SpeedPowerUp *(no GameObject do item)*
- Detecta colisão com célula de jogador
- Chama `SpeedBoost.Activate()` na célula colidida via host
- Se destroi após coleta
- Agenda respawn em posição aleatória do mapa após 30 segundos

### FoodPickup *(no GameObject de comida)*
- Detecta colisão com célula de jogador
- Chama `CellGrowth.AddMass(1)` na célula colidida
- Se destroi; `FoodSpawner` mantém densidade constante de comida no mapa

---

## 5. Fluxos de Gameplay

### 5.1 Movimento
```
1. WASD → CellMovement captura direção
2. Cliente aplica localmente (predição)
3. RequestMove(direction) → host
4. Host valida velocidade máxima para a massa atual
5. Host atualiza posição → [Sync] propaga
6. Divergência > 50u → Lerp suave no cliente
```

### 5.2 Absorção
```
1. OnTriggerEnter com outra Cell
2. Guarda: só host executa
3. raio_proprio > raio_outro × 1.15?
   → Sim: AddMass + OnCellDestroyed broadcast + Leaderboard.Update()
   → Não: colisão física normal
```

### 5.3 Divisão
```
1. SPACE pressionado
2. Valida: cooldown ok + massa > mínimo + células < 4
3. RequestSplit(mouseWorldPos) → host
4. Host: direção = normalize(mouseWorldPos - posAtual)
5. Host spawna filha: pos = posAtual + direção × raio
   massa = metade, velocidade = direção × 600 u/s
6. Drag desacelera filha até velocidade normal
7. Reunificação disponível após 10s
```

### 5.4 Power-up de Velocidade
```
1. PowerUp spawna em posição aleatória
2. Colisão com célula → SpeedBoost.Activate() no host
3. [Sync] SpeedBoostActive = true → efeito visual em todos
4. Velocidade × 2.0x por 5s
5. Expirado → SpeedBoostActive = false
6. PowerUp respawna em nova posição após 30s
```

### 5.5 Morte e Respawn
```
1. Última célula do jogador absorvida
2. OnPlayerEliminated(playerId) broadcast
3. Cliente mostra tela de derrota (score + ranking)
4. Após 3s → jogador pode pedir respawn
5. SpawnSystem escolhe posição longe das células maiores
6. Nova célula com massa inicial
```

---

## 6. Regras Numéricas

| Parâmetro | Valor |
|-----------|-------|
| Massa inicial | 50 |
| Raio inicial | `sqrt(50/π)` ≈ 4 u |
| Velocidade base | 200 u/s |
| Fórmula de velocidade | `200 / sqrt(mass)` |
| Limiar de absorção | `r_self > r_other × 1.15` |
| Máximo de células por jogador | 4 |
| Cooldown de split | 200ms |
| Massa mínima para split | 36 (raio ≥ 3.4 u após divisão) |
| Velocidade de ejeção no split | 600 u/s |
| Tempo para reunificação | 10s |
| Duração do speed boost | 5s |
| Multiplicador de velocidade (boost) | 2.0x |
| Respawn do power-up | 30s |
| Cooldown de respawn do jogador | 3s |
| Limiar de correção de posição | 50 unidades |

---

## 7. Fora de Escopo (Fase 1)

- Chat entre jogadores
- Cosmetics / skins
- Servidor dedicado
- Outros tipos de power-up
- Modo treino com IA
- Persistência de ranking entre sessões

---

## 8. Critérios de Sucesso

- Movimento responsivo sem lag visual perceptível em LAN
- Absorção consistente: nunca absorve sem satisfazer a regra dos 15%
- Split direcionado corretamente ao cursor em 100% dos casos
- Speed boost ativa e expira no tempo correto em todos os clientes
- Partida de 16 jogadores sem degradação de performance visível
