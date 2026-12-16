# Guia de Montagem — A Cripta do Cavaleiro (Fase01 + Menu)

Guia feito a partir dos scripts já existentes no projeto. Siga na ordem.
Unity do projeto: **6000.3.10f1** (URP).

---

## 0. Controles já programados (bom saber ao testar)

- Mover: **A/D** ou **setas**
- Pular: **Espaço / W / seta ↑**
- Dash: **Left Shift** ou **K**
- Usar item do slot: **1 / 2 / 3**
- Usar a Chave Real perto do Portão: **E**
- Pular a cutscene: **ESC**

---

## 1. Configuração geral do projeto

1. **Input System**: o projeto usa o New Input System (`Keyboard.current`). Em `Edit > Project Settings > Player > Other Settings > Active Input Handling`, deixe **Both** ou **Input System Package (New)**.
2. **Tags** (`Edit > Project Settings > Tags and Layers`): crie/garanta a tag **`Player`**. (Usada por RingCollectible, FallingBridge e a cutscene.)
3. **Layers**: crie uma layer **`Ground`** para o chão/plataformas (o PlayerController detecta o chão por essa layer).

---

## 2. O Cavaleiro (Player)

Crie o personagem e seus componentes:

1. Crie o corpo (ex.: um **Sprite** do cavaleiro, ou uma Capsule 2D). Nomeie **Player** e aplique a **Tag `Player`**.
2. Adicione os componentes:
   - **Rigidbody2D** → em *Constraints*, marque **Freeze Rotation Z** (pra não tombar). Gravity Scale ~3.
   - **Collider2D** → um **Capsule Collider 2D** (ou Box) no corpo.
   - **PlayerController** (script)
   - **PlayerHealth** (script)
   - **InventorySystem** (script)
3. Crie um filho vazio **GroundCheck**, posicionado **nos pés** do Player.
4. No **PlayerController** (Inspector):
   - **Ground Check** = arraste o `GroundCheck`.
   - **Ground Layer** = selecione **Ground**.
   - Ground Check Radius ~0.2.
5. (Opcional) crie um filho **ShieldVisual** (um círculo/efeito) e ligue no campo **Shield Visual** do `PlayerHealth`. Deixe-o desativado — o script liga quando o escudo é usado.
6. **Câmera**: para o efeito 2.5D (ver profundidade dos objetos 3D), use a Main Camera em **Perspective** (ou mantenha Orthographic se preferir o visual plano). A cutscene depois usa Cinemachine.

---

## 3. Cenário 2.5D (requisito obrigatório)

A ideia: **jogabilidade 2D no plano XY** + **objetos 3D ao redor/atrás** para dar profundidade.

### 3a. Camadas 2D (Tilemap + Sorting Layers)
1. `GameObject > 2D Object > Tilemap > Rectangular` (cria **Grid + Tilemap**).
2. Crie várias Tilemaps como filhas do Grid, uma por camada, e defina as **Sorting Layers** (`Tags and Layers > Sorting Layers`), por exemplo:
   - `Background` (parede de fundo, arcos, musgo)
   - `Ground` (chão de pedra onde se anda) ← esta recebe colisão
   - `Foreground` (detalhes na frente do jogador)
3. Abra `Window > 2D > Tile Palette`, crie uma paleta, arraste seus sprites de pedra/parede e **pinte** o cenário.
4. Na Tilemap do **chão**: adicione **Tilemap Collider 2D** + **Composite Collider 2D** (marque *Used by Composite* no Tilemap Collider) e coloque esse objeto na **Layer `Ground`**. É isso que o cavaleiro pisa.

### 3b. Volumetria 3D (Mesh + Materials + Light)
- **Portão do Trono**: um objeto **3D** (Cube/Mesh) com **Material** texturizado/emissivo — será o `gateVisual` do RoyalGate (passo 4).
- **Colunas, baú, caixas**: objetos 3D decorativos. Caixas que giram/flutuam podem levar o script **RotatingProp**.
- **Tochas**: um 3D simples + **Point Light** alaranjada. (Pra piscar, dá pra animar a intensidade depois.)
- Posicione os 3D com um pequeno deslocamento em **Z** (atrás/à frente) pra criar a sensação de profundidade.

---

## 4. Elementos de gameplay (ligando os scripts da Lorena)

Para cada um, crie o objeto, adicione um **Collider2D** e o script indicado.

| Elemento | Collider | Is Trigger? | Script | Observações |
|---|---|---|---|---|
| **Anel** (ring/moeda) | Circle 2D | **Sim** | `RingCollectible` | `value` = pontos; some ao coletar |
| **Espinhos/Fogo** | Box/Poly 2D | **Sim** | `SpikeHazard` | `damage` = dano ao tocar |
| **Mola** (impulso) | Box 2D | **Sim** | `SpringPad` | `launchForce` = força do pulo |
| **Ponte que desaba** | Box 2D (**sólido**) | **Não** | `FallingBridge` | precisa de **Rigidbody2D**; cai quando o Player pisa em cima, reaparece após `respawnDelay` |
| **Item coletável** | Circle 2D | **Sim** | `CollectibleItem` | arraste um **ItemData** (passo 5) no campo *Item Data* |
| **Portão Real** | Box 2D | **Sim** | `RoyalGate` | `gateVisual` = o mesh 3D do portão; abre com a Chave (tecla **E**) e dispara a Vitória |

Dica: coloque a **Chave Real** como um `CollectibleItem` com o ItemData do tipo `RoyalKey` em algum ponto da fase. O jogador pega, chega no Portão e aperta **E**.

---

## 5. Itens (ScriptableObjects)

No menu `Assets > Create > Sonic Medieval > Item Data`, crie 4 itens e preencha:

| Item | itemType | effectValue | duration | consumable |
|---|---|---|---|---|
| Poção de Vida | `HealthPotion` | 1 | — | ✔ |
| Botas de Agilidade | `SpeedBoots` | 1.5 (multiplicador) | 5 | ✔ |
| Escudo Rúnico | `RuneShield` | — | 5 | ✔ |
| Chave Real | `RoyalKey` | — | — | ✔ |

Dê um `itemName` e um `icon` (sprite) a cada um — o ícone aparece nos slots da HUD.

---

## 6. HUD (Canvas) e Inventário

1. `GameObject > UI > Canvas` (cria o EventSystem; no Canvas use **Scale With Screen Size**).
2. Crie textos **TextMeshPro** (`UI > Text - TextMeshPro`): **Rings**, **Vida**, **Timer**, **Status**.
3. Crie um objeto vazio **HUD** com o script **GameHUD** e ligue nele: Rings Text, Health Text, Timer Text, Status Text.
4. **Slots do inventário**: crie 3 objetos de slot. Cada slot é um **Button** com:
   - um **Image** (ícone), um **TMP_Text** (quantidade), um **TMP_Text** (número da tecla 1/2/3) e o próprio **Button**.
   - adicione o script **InventorySlotUI** e ligue esses 4 campos.
5. No **GameHUD**, no array **Slot UIs**, arraste os 3 slots na ordem (0,1,2). O resto (PlayerHealth/Inventory) o script acha sozinho.

---

## 7. GameManager + telas de fim

1. Objeto vazio **GameManager** com o script **GameManager**.
2. Crie dois painéis de UI no Canvas: **VictoryPanel** e **GameOverPanel** (cada um com um texto e botões). Deixe-os **desativados**.
3. No GameManager, ligue **Victory Panel** e **Game Over Panel**.
4. Nos botões desses painéis, use os métodos do GameManager no `On Click`:
   - "Reiniciar" → `GameManager > RestartLevel()`
   - "Menu" → `GameManager > LoadScene` com texto **MenuInicial**

---

## 8. Cutscene (Timeline + Cinemachine)

1. Instale **Cinemachine** pelo Package Manager (se não estiver).
2. Crie uma **Cinemachine Camera** (vcam) que acompanha o cavaleiro durante o jogo.
3. `GameObject > Timeline` (ou janela `Window > Sequencing > Timeline`): crie uma Timeline com uma trilha de câmera que percorre a cripta até o **Portão 3D** e volta ao cavaleiro.
4. Crie um objeto com **Playable Director** apontando pra essa Timeline, e adicione o script **CutsceneController** (ele já pausa o player e o timer, e tem skip no ESC).
5. Para tocar a cutscene **no fim** (ao abrir o portão), ligue esse CutsceneController no campo **Ending Cutscene** do **RoyalGate**.

---

## 9. Cena do Menu + Build Settings

1. Renomeie a `SampleScene` para **`Fase01`** (ou crie a cena de jogo com esse nome).
2. Crie uma cena **`MenuInicial`** com o **MainMenu.cs** (já está em `Assets/Scripts/UI`). Monte o Canvas com os botões Jogar/Opções/Sair e ligue no `On Click` (ver guia do menu).
3. `File > Build Settings > Add Open Scenes`: deixe a ordem **MenuInicial (0)** e **Fase01 (1)**.
4. No MenuManager, **Nome Cena Jogo** = `Fase01`.

---

## Divisão sugerida (dupla)

- **Lorena**: scripts (já feitos) + ajustes de balanceamento (dano, forças, tempos).
- **Jonas (você)**: montagem da cena 2.5D, HUD, menu, cutscene e o vídeo demonstrativo.

## Checklist de entrega
- [ ] Cena 2.5D com Tilemap (Sorting Layers) + objetos 3D (Mesh/Material/Light)
- [ ] Rigidbody2D, Colliders sólidos e Is Trigger, corrotinas (ponte, dash, escudo)
- [ ] Menu Inicial funcional + HUD (Canvas/TMP) + inventário com uso de itens
- [ ] Cutscene (Timeline/Cinemachine) integrada
- [ ] Vídeo de 1–2 min mostrando menu, cutscene, gameplay, coleta e uso de item
- [ ] Projeto zipado (Assets, Packages, ProjectSettings — **sem** Library) no Drive com acesso de editor
