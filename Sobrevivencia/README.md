# Sobrevivência na Floresta — jogo 3D em Unity (v1)

Jogo de sobrevivência em primeira pessoa: você acorda numa floresta depois da
queda de um avião, junta recursos, constrói uma casa com muros e sobrevive aos
ataques da noite — zumbis, ETs e lobos.

**Versão 1, feita do zero. Todos os visuais são placeholders com primitivas do
Unity (cubos, cilindros, esferas) e materiais de cor simples — o Edlu vai
trocar cada um pelos modelos 3D dele depois. Sem áudio nesta versão.**

## Como abrir no Unity

1. Unity **2022.3 LTS** (render pipeline embutido, sem pacotes extras).
2. No Unity Hub: **Open > Add project from disk** e escolha a pasta do projeto.
3. Na primeira abertura o Unity importa tudo e pode pedir para confirmar a
   versão — confirme.
4. Abra a cena **`Assets/Scenes/Main.unity`**.
5. Aperte **Play**. (Se a cena não estiver em *File > Build Settings*, adicione
   ela lá uma vez: *Add Open Scenes*.)
6. Para compilar o jogo (build): *File > Build Settings*, adicione a cena
   `Main` e clique em *Build*.

> A cena é mínima de propósito: só **Main Camera** + **Bootstrap**
> (com o `GameManager`). Todo o resto — terreno, árvores, avião, jogador,
> inimigos, HUD — é construído por código em runtime pelo `GameManager`.

## Objetivo e regras

- **Sobreviva o máximo de noites possível.** Não há "vitória" final: cada
  noite sobrevivida é uma vitória.
- **Vida, fome e sede** caem com o tempo. Fome ou sede zerada tira vida.
  Coma com **Q** e beba com **R**.
- **Colete recursos**: árvores dão **madeira**, pedras dão **pedra**,
  arbustos dão **comida** (frutas), o lago dá **água**.
- **Construa antes da noite**: muros e construções têm HP e os inimigos os
  atacam. Sem proteção, eles vão direto em você.
- **Ciclo dia/noite**: um dia completo dura 4 minutos. Os ataques só
  acontecem à noite.
- **Eventos da noite** (avisados na tela, em ciclo, cada vez com mais inimigos):
  - Noite 1: **ATAQUE ZUMBI!** — zumbis lentos, corpo a corpo.
  - Noite 2: **INVASÃO ET!** — ETs rápidos, atiram projéteis de energia.
  - Noite 3: **MATILHA DE LOBOS!** — lobos muito rápidos, corpo a corpo
    (deixam carne ao morrer).
  - Depois o ciclo repete: zumbis, ETs, lobos...
- **Sobreviver à noite** dá +2 comida e +2 água.
- **Game over**: vida zerada (ataque, fome ou sede). Tela de fim com
  **JOGAR DE NOVO** e **MENU INICIAL**.

## Controles

| Tecla | Ação |
|---|---|
| WASD / Setas | Mover |
| Mouse | Olhar |
| Shift | Correr |
| E | Coletar (madeira, pedra, frutas, água) |
| Clique esquerdo | Atacar com o machado (também derruba árvores e pedras) |
| Q | Comer (+30 fome) |
| R | Beber (+35 sede) |
| B | Abrir/fechar o modo construir |
| 1 a 4 | Escolher peça (parede de madeira, parede de pedra, chão, telhado) |
| R (construindo) | Girar a peça |
| Clique (construindo) | Colocar a peça |
| Botão direito (construindo) | Sair do modo construir |
| Esc | Voltar ao menu |

## Custos de construção

| Peça | Custo | HP |
|---|---|---|
| Parede de madeira | 5 madeira | 60 |
| Parede de pedra | 8 pedra | 140 |
| Chão | 4 madeira | 40 |
| Telhado | 6 madeira | 40 |

## Estrutura do projeto

```
Assets/
  Scenes/
    Main.unity            Cena mínima (Main Camera + Bootstrap)
  Scripts/
    GameManager.cs        Bootstrap: cria tudo em runtime, estados Menu/Jogando/GameOver
    Inventory.cs          Inventário (madeira, pedra, comida, água)
    SurvivalStats.cs      Vida, fome e sede
    PlayerController.cs   Primeira pessoa: mover, olhar, coletar, machado, teclas
    Gatherable.cs         Nó de recurso (árvore, pedra, arbusto, lago)
    WorldBuilder.cs       Mundo em runtime: chão, lago, árvores, pedras, avião
    DayNightCycle.cs      Sol, relógio, dia/noite
    BuildSystem.cs        Modo construir, fantasma, peças e custos
    Buildable.cs          Peça construída (HP, pode ser destruída)
    Enemy.cs              Zumbi, ET e lobo (IA: perseguir e atacar)
    Projectile.cs         Projétil de energia do ET
    WaveManager.cs        Ondas/eventos da noite
    UIManager.cs          Menu, HUD, painel de construção, game over (tudo por código)
ProjectSettings/          Configuração mínima (Unity 2022.3 LTS)
Packages/manifest.json    Só pacotes embutidos (UGUI p/ interface)
```

## Onde trocar os placeholders por modelos 3D

Cada ponto de troca está marcado no código com **"PONTO DE TROCA (modelos 3D)"**.
Resumo:

| O que trocar | Onde | Como |
|---|---|---|
| Árvore | `WorldBuilder.cs` → `CreateTree()` | Substitua tronco+copa pelo prefab da árvore; mantenha o `Gatherable` no objeto raiz |
| Pedra | `WorldBuilder.cs` → `CreateRocks()` | Substitua a esfera pelo prefab da pedra; mantenha o `Gatherable` |
| Arbusto | `WorldBuilder.cs` → `CreateBush()` | Substitua as esferas pelo prefab do arbusto com frutas; mantenha o `Gatherable` |
| Lago | `WorldBuilder.cs` → `CreateLake()` | Substitua o cilindro pelo modelo/lago; mantenha o `Gatherable` (água infinita) |
| Avião destruído | `WorldBuilder.cs` → `CreatePlaneWreck()` | Substitua fuselagem/asas/cauda pelo modelo do avião caído |
| Chão | `WorldBuilder.cs` → `CreateGround()` | Substitua o plano por terreno com textura (ou um Terrain) |
| Machado | `PlayerController.cs` → `CreateAxe()` | Substitua as caixas pelo modelo do machado preso à câmera |
| Peças de construção | `BuildSystem.cs` → `CreatePiece()` | Um prefab por peça (parede madeira, parede pedra, chão, telhado); mantenha o `Buildable` |
| Zumbi / ET / Lobo | `Enemy.cs` → `BuildBody()` / `BuildWolfBody()` | Um prefab por criatura; mantenha o `Enemy` e um colisor no corpo |
| Projétil do ET | `Projectile.cs` → `Start()` | Substitua a esfera pelo modelo do projétil de energia |

**Regra geral**: o componente de comportamento (`Gatherable`, `Buildable`,
`Enemy`) fica no objeto **raiz** do modelo; os colisores do modelo é que
recebem o raycast do jogador (o código usa `GetComponentInParent`).

## O que NÃO foi testado

Não há Unity nesta máquina, então **o jogo não foi rodado nem testado
jogando**. O que foi validado aqui:

- Sintaxe e estrutura de todos os scripts (revisão + checagem automatizada
  de chaves/parênteses e de referências entre scripts).
- Cena `Main.unity` bem formada e com o GUID do `GameManager` correto.
- `ProjectSettings/` e `Packages/manifest.json` consistentes com Unity 2022.3 LTS.
- Todos os scripts referenciados existem com seus `.meta`.

**O Edlu precisa testar no Unity dele**: abrir o projeto, apertar Play e
conferir menu, movimento, coleta, construção, ciclo dia/noite, ondas e
game over — e reportar qualquer erro do console.

## O que ficou para a próxima versão

- Áudio (passos, machado, coleta, construção, rugidos, música).
- Mais criaturas e mais eventos (ex.: ataque de ursos, tempestade).
- Sistema de fome/sede com fogueira para cozinhar; cura com plantas.
- Salvar/carregar progresso (save).
- Mais mapas/áreas (caverna, praia) e progressão (ferramentas melhores).
- Modelos 3D do Edlu no lugar dos placeholders (ver tabela acima).
- Polimento: inimigos desviarem de árvores, portas nas construções,
  inventário com limite, minimapa.
