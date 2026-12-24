# Orbit Dominion

Jogo 3D de ação e estratégia em tempo real, feito em **Unity (C#)** por **Edgar Peixoto**.
Você pilota uma nave líder, domina os **Postos Avançados** do mapa, constrói e comanda
suas tropas e derruba a **base central** adversária — voando ou pousado, em forma de robô de chão.

> 🚧 **Em desenvolvimento ativo.** Hoje tudo está liberado/grátis para teste
> (naves, skins, tropas e poderes); preços e desbloqueios definitivos serão definidos depois.
> O jogo é pensado primeiro para **videogame (Xbox)**, com suporte completo a PC.

---

## 🎮 Modos de jogo

| Modo | Como funciona |
| --- | --- |
| **Livre** | Batalha contra a IA inimiga em 5 mapas/biomas, em 3 dificuldades. Domine os Postos Avançados e derrube a base central adversária. |
| **Campanha** | Fases em sequência com dificuldade crescente, recompensas e brindes de chefe. |
| **Sobrevivência** | Defenda sua base central de **10 ondas** de inimigos que marcham dos portais até você. |

## ✨ Destaques

- **10 personagens/naves**, cada um com tiro próprio, **Poder 1** e **Poder 2** próprios
  (feixe na maioria, bola no orgânico/pesado, míssil no guiado) e **3 skins próprias por nave**.
- **13 tropas** — infantaria com rajada de tiros, veículos com obús pesado e o
  **Caminhão Médico**, que não atira e cura os aliados ao redor.
- **Ordens para as tropas:** Avançar, Seguir, Defender e **Patrulhar**, além de
  **reciclar unidade** (devolve parte da energia) e **fila de construção automática**.
- **Estruturas compráveis — Torre Fixa e Gerador de Energia:** constrói na base,
  embarca na nave e solta fixa onde quiser (reembarcar reposiciona; ordem não move
  estrutura). A Torre atira sozinha e o Gerador rende **+3 de energia/s**.
  O modelo 3D definitivo ainda será gerado no Tripo; por enquanto o visual é
  provisório, feito por código.
- **Limite de manutenção:** teto de **12** unidades móveis, **+4 por Posto Avançado
  dominado** e **+4 por Gerador solto** em campo (Torre, Gerador e soldadinhos
  automáticos não contam no limite).
- **Captura por infantaria:** destrua o Posto Avançado até neutralizar e mantenha
  **2 ou mais infantaria dentro do anel por 4 s** para dominar.
- **Bônus de dominância:** quem tem mais Postos Avançados ganha **+2 de energia/s
  por posto a mais** que o adversário, com teto de **+4/s**.
- **Renascimento pago (opcional):** ao cair, a contagem de 5 s continua grátis;
  quem quiser acelerar paga energia da partida (**20 por segundo** que falta).
- **Mapas gerados por código** em 5 biomas fotográficos (Planície, Deserto, Lua, Pântano
  e Cratera), com estradas curvas ligando as bases, ponte sobre cânion e cratera com rampa.
- **Bases por personagem** e fundação na cor da facção de quem domina cada posto.
- **Progressão:** patentes por XP, **conquistas em 20 famílias com níveis 1–5**
  (com porcentagem e recompensa de XP/moedas), **3 desafios diários** na aba
  Conquistas (recompensa de XP + moedas), Loja e Bolsa.
- **IA inimiga** que captura postos por valor, defende, recua para curar, usa poderes
  e monta a composição contra o seu exército.
- **3 idiomas:** Português (Brasil), English e Español — inclusive arte da tela
  inicial e das placas de carregamento.
- **Acessibilidade:** texto maior, alto contraste, reduzir tremida e reduzir clarões.
- **Qualidade gráfica** Baixa/Média/Alta (URP), com a Baixa otimizada para o Xbox.

## 🕹️ Controles

### Controle (Xbox)

| Botão | Ação |
| --- | --- |
| Analógico esquerdo | Mover a nave / navegar nos menus |
| Analógico direito | Mirar e atirar |
| **A** | Voar / pousar (transformar); morto, renascer já pagando energia |
| **X** | Atirar na mira |
| **B** / **Y** | Poder 1 / Poder 2 |
| **LB** | Selecionar tropas próximas (segurar: reciclar unidade) |
| **RB** | Pegar / soltar tropas (até 5 embarcadas) |
| D-pad **← →** | Trocar o card de tropa |
| D-pad **↑** | Criar tropa (segurar: fila automática) |
| D-pad **↓** | Trocar a ordem das tropas (Avançar, Seguir, Defender, Patrulhar) |
| **L3** | Evoluir a base |
| **R3** | Repetir a última construção (segurar: cancelar) |
| **LT** / **RT** | Zoom |
| **View** | Iniciar a onda (Sobrevivência) |
| **Start** | Pausar |

### PC

| Tecla | Ação |
| --- | --- |
| **WASD** / setas | Mover a nave |
| Mouse | Mirar e atirar |
| **Espaço** | Voar / pousar (transformar); morto, renascer já pagando energia |
| **F** | Pegar / soltar tropas |
| **Q** (segurar) | Reciclar unidade |
| **G** | Ordem Patrulhar (teclas **1/2/3**: Avançar, Seguir, Defender) |
| **C** / clique direito no card | Fila de construção automática |
| **V** / **Backspace** | Repetir / cancelar a última construção |
| **Enter** | Iniciar a onda (Sobrevivência) |

## 🛠️ Tecnologia

- **Unity 6000.6.10f1** · Universal Render Pipeline (URP) · Input System · uGUI
- Código em C# em `Orbit dominion/Assets/Codigo/`
- Modelos 3D próprios (FBX) em `Orbit dominion/Assets/Resources/Modelos3D/`,
  organizados por tipo (naves, bases, soldados, decorações, retratos, especiais…)
- Mapas, terreno, estradas, efeitos e sons gerados/sintetizados por código
- Build de teste rodando no **Xbox** (Dev Mode / UWP, 1920×1080)

## 📂 Estrutura do repositório

```text
Unity/
└── Orbit dominion/          ← projeto Unity
    └── Assets/
        ├── Codigo/           ← todo o código C# do jogo
        ├── Scenes/           ← cena principal
        └── Resources/
            └── Modelos3D/    ← modelos, texturas, retratos e artes por tipo
```

## ▶️ Como abrir o projeto

1. Clone este repositório.
2. Abra a pasta **`Orbit dominion`** no Unity Hub (Unity **6000.6.10f1**).
3. Abra a cena em `Assets/Scenes` e aperte **Play**.

## 👤 Autor

**Edgar Peixoto** — Analista de Sistemas, pós-graduado em Gestão de TI,
cursando Engenharia de Software e maker (Steel Core 3D).

- 🌐 Portfólio: <https://edlus2.github.io/portfolio_pessoal/>
- 🚀 Página do jogo: <https://edlus2.github.io/portfolio_pessoal/orbit-dominion/>
- 📓 Diário de Aprendizado: <https://edlus2.github.io/portfolio_pessoal/diario/>
- ✉️ E-mail: edgar.ludis2@gmail.com
