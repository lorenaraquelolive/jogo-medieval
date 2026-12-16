# ⚔️ A Cripta do Cavaleiro

> Minijogo de plataforma **2.5D** feito no **Unity 6**. É uma aventura medieval rápida, no estilo Sonic, em que um cavaleiro atravessa uma cripta antiga para recuperar a **Chave Real** e abrir o **Portão do Trono**.

Projeto prático da disciplina de **Jogos 2D** da **Residência em Games (CT-TIC56 – CAPTEC / IFS)**. Atividade *"Minijogo Híbrido 2.5D no Unity 6"*, feita em dupla.

---

## 🎮 Sobre o jogo

O jogador controla um cavaleiro que corre, pula e dá *dash* pelos salões de uma cripta iluminada por tochas. No caminho ele:

- coleta **moedas de ouro** (as moedas seguidas formam combo e o som fica mais agudo);
- encontra **itens mágicos** que ficam guardados no inventário;
- desvia de **espinhos**, atravessa uma **ponte que desaba** e salta sobre **abismos**;
- usa **runas de salto** para alcançar plataformas altas e empurra caixas;
- ativa **bandeiras de checkpoint** para voltar a elas quando cai no abismo.

O objetivo é encontrar a **Chave Real** e usá-la no **Portão do Trono** no menor tempo possível.

## 🕹️ Controles

| Ação | Tecla |
|---|---|
| Mover | `A` / `D` |
| Pular | `Espaço` / `W` / `↑` |
| Dash | `Shift Esquerdo` / `K` |
| Usar item do inventário | `1` `2` `3` `4` (ou clique no slot) |
| Abrir o Portão do Trono | `E` (com a Chave Real) |
| Pausar | `P` |
| Pular cutscene | `Esc` |
| Reiniciar após Game Over | `R` |

## 🎒 Itens

| Item | Efeito |
|---|---|
| 🧪 **Poção de Vida** | Recupera corações |
| 👢 **Botas de Agilidade** | Aumenta a velocidade por alguns segundos |
| 🛡️ **Escudo Rúnico** | Bloqueia o próximo dano por alguns segundos |
| 🗝️ **Chave Real** | Abre o Portão do Trono e conclui a fase |

---

## ✅ Requisitos da atividade

| Requisito | Como foi atendido |
|---|---|
| **Cenário 2.5D: Grid, Tilemap e Tile Palette** | `Grid_Tilemaps` com 4 Tilemaps (friso de bronze, estandartes, escombros e silhuetas em primeiro plano) e a Tile Palette `Assets/Palettes/Paleta_Cripta` |
| **Sorting Layers** | `Fundo` (decoração atrás do jogador), `Default` e `Frente` (colunas escuras na frente da câmera, criando paralaxe) |
| **Elementos 3D: Mesh, Materials e Light** | Pisos, paredes, colunas, portão e trono 3D com materiais URP Lit, tochas com *Point Lights*, luz do luar com sombras e pós-processamento (Bloom, Vinheta, Color Adjustments) |
| **Física: Rigidbody2D e Colliders** | Jogador com `Rigidbody2D` + `CapsuleCollider2D`, colisores sólidos (chão, plataformas, caixa, grade do portão) e colisores **Is Trigger** (moedas, itens, espinhos, runas, checkpoints, abismo e portão) |
| **Tempo e Corrotinas** | Cronômetro da fase, abertura do portão, queda e reaparecimento da ponte, invencibilidade com piscar, tremor da câmera, efeitos de tela e animação das tochas |
| **Menu Inicial** | Cena de menu (responsabilidade da Lorena) |
| **HUD (Canvas + TextMeshPro)** | Corações de vida, contador de moedas, cronômetro, status do escudo e dicas de controle |
| **Inventário** | 4 slots com coleta, ícone, quantidade e uso por tecla ou clique (`InventorySystem` + `InventorySlotUI`) |
| **Cutscene (Timeline)** | `CutsceneController` com `PlayableDirector` e opção de pular. A Timeline da cena ainda está em montagem |

---

## 🛠️ Tecnologias

- **Unity 6** (`6000.6.5f1`), Universal Render Pipeline (URP)
- **Input System** (novo sistema de entrada)
- **2D Tilemap** + **Tile Palette**
- **TextMeshPro** / uGUI
- **Timeline**
- C#

## 🚀 Como abrir e jogar

1. Clone o repositório:
   ```bash
   git clone https://github.com/lorenaraquelolive/jogo-medieval.git
   ```
2. No **Unity Hub**, clique em **Add → Add project from disk** e escolha a pasta `jogo-medieval`.
3. Abra o projeto com o **Unity 6000.6.5f1** (ou outra versão compatível do Unity 6).
4. Abra a cena `Assets/Scenes/Fase01.unity` e aperte **Play** ▶️.

### Recriar a fase por código (opcional)

A fase inteira pode ser reconstruída automaticamente pelo menu do editor:

**`Cripta do Cavaleiro → Montar Jogo Completo (apaga a cena)`**

O construtor (`Assets/Editor/LevelBuilder.cs`) faz tudo isto e salva o resultado em `Fase01.unity`:

- cria materiais, tiles, Tile Palette, itens e perfil de pós-processamento;
- configura as layers e as Sorting Layers;
- monta cenário, jogador, HUD e sistemas.

> ⚠️ Esse comando **apaga todos os objetos da cena aberta** antes de montar.

---

## 📁 Estrutura do projeto

```
Assets/
├── Art/            # Tiles, ícones de UI e texturas
├── Audio/          # Efeitos sonoros e ambientação da cripta
├── Editor/         # LevelBuilder (monta a fase por código)
├── Items/          # ScriptableObjects dos itens (ItemData)
├── Materials/      # Materiais gerados e materiais de física 2D
├── Palettes/       # Tile Palette "Paleta_Cripta"
├── Scenes/         # Fase01 (fase principal)
├── Scripts/
│   ├── Core/       # GameManager, CameraFollow, CutsceneController
│   ├── Inventory/  # ItemData, InventorySystem, CollectibleItem
│   ├── Level/      # Portão, ponte, espinhos, runas, moedas
│   ├── Player/     # PlayerController, PlayerHealth
│   ├── Polish/     # Game feel: FX, sons, checkpoints, pausa, telas de fim
│   └── UI/         # GameHUD, InventorySlotUI
├── Settings/       # URP e perfil de pós-processamento
├── Sprites/        # Cavaleiro e ícones dos itens
└── Textures/       # Texturas de pedra e bronze
```

## ✨ Game feel

- *Squash & stretch* ao pular e aterrissar, poeira ao tocar o chão e rastro no *dash*
- Câmera com antecipação do movimento e tremor ao receber dano
- Partículas ao coletar moedas e itens e brasas saindo das tochas
- Flash vermelho na tela ao tomar dano e efeitos de cura e escudo
- Sons para cada ação e uma ambientação da cripta em loop
- Tela de abertura com o título da fase, pausa e telas de **Vitória** e **Game Over** com estatísticas (moedas e tempo)

---

## 👥 Equipe

| Integrante | Papel |
|---|---|
| **Lorena** ([lorenaraquelolive](https://github.com/lorenaraquelolive)) | Programação da jogabilidade (jogador, itens, obstáculos, GameManager) e Menu Inicial |
| **Jonas Gabriel dos Santos Ribeiro** | Montagem do cenário 2.5D, Tilemaps, iluminação, HUD, inventário visual, efeitos, áudio e cutscene |

## 📦 Entrega

O projeto é entregue compactado em `.zip` com as pastas **`Assets`**, **`Packages`** e **`ProjectSettings`**, sem a pasta `Library`. Junto vai um vídeo de 1 a 2 minutos mostrando a jogabilidade.

---

<sub>Projeto acadêmico, sem fins comerciais. Toda a arte e os sons foram criados para este projeto.</sub>
