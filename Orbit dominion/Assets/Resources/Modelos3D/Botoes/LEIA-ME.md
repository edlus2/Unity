# Pasta Botoes

Aqui ficam as imagens dos botões do menu (arquivos `.png`, sem texto
dentro — o jogo escreve o nome por cima).

## Kit desenhado do lobby (novo)

Extrair o `OrbitDominion_BotoesDesenhados.zip` dentro de
`Modelos3D/` (os arquivos caem nesta pasta `Botoes/`), fazer Push
pelo GitHub Desktop e reiniciar o jogo (a ausência fica em cache).

- `Aba_Normal.png` / `Aba_Focada.png` — abas da barra superior
  (INÍCIO, BOLSA, LOJA, PROGRESSO, CONQUISTAS)
- `BotaoJogar_Normal.png` / `BotaoJogar_Focado.png` — JOGAR grande
  do lobby (o ícone e o texto são do código, por cima)
- `BotaoPadrao_Normal.png` / `BotaoPadrao_Focado.png` — botão comum
  das telas (guardado para as próximas telas)
- `Painel_Normal.png` / `Painel_Focado.png` — painel/card de vidro
  (guardado para as próximas telas)
- `Logo_Icone.png` — ícone da logo na barra superior (só o ícone,
  sem o nome ao lado)
- `BotaoVoltar_Normal.png` / `BotaoVoltar_Focado.png` — botão VOLTAR
  desenhado e mais curto, círculo vermelho vazio à esquerda (o código
  escreve B no controle ou ESC no PC dentro do círculo e VOLTAR na
  placa); usado na tela de modos, dentro dos modos (Livre, Campanha
  e Sobrevivência), Opções e Como Jogar
- `BotaoSelecionar_Normal.png` / `BotaoSelecionar_Focado.png` — botão
  SELECIONAR desenhado, círculo verde vazio à esquerda (o código
  escreve A no controle ou Enter no PC dentro do círculo e
  SELECIONAR na placa); usado nos 3 cards da tela de modos
- Botões com a escrita já pintada na imagem (o jogo só escolhe a
  imagem pelo último dispositivo, sem escrever por cima e sem
  achatar): `BotaoSelecionarA_Normal/Focado.png` (A SELECIONAR,
  controle), `BotaoSelecionarEnter_Normal/Focado.png` (Enter
  SELECIONAR, PC), `BotaoVoltarB_Normal/Focado.png` (B VOLTAR,
  controle) e `BotaoVoltarESC_Normal/Focado.png` (ESC VOLTAR, PC).
  São os usados de verdade; os de círculo vazio acima ficam de
  reserva (fallback) se essas imagens faltarem

- Peças da tela BOLSA (layout da referência): `CardBolsa_Normal.png` /
  `CardBolsa_Focado.png` (card do inventário), `Cadeado.png` (slot
  vazio/bloqueado) e `BotaoEquipar_Normal.png` /
  `BotaoEquipar_Focado.png` (botão verde EQUIPAR/EQUIPADO dos
  detalhes; o texto é do código, por cima).

Sem esses arquivos o jogo usa o desenho atual por código (fallback),
sem erro. Normal = vidro escuro; Focado = aceso no hover/foco do
controle. Nenhum destaque permanente.

## Botões com ícone (kit antigo, continua valendo)

- `Botao_Play.png` — PLAY
- `Botao_Bag.png` — BAG (bolsa)
- `Botao_Shop.png` — SHOP (loja)
- `Botao_Progresso.png` — PROGRESSO
- `Botao_Conquistas.png` — CONQUISTAS
- `Botao_Opcoes.png` — OPÇÕES
- `Botao_ComoJogar.png` — COMO JOGAR
- `Botao_Voltar.png` — VOLTAR (todas as telas)

Esses nomes já estão certos e não mudam.

**Renomear:** sempre dentro do Unity, na janela Project, para o
arquivo `.meta` acompanhar. Sem acento e sem espaço no nome.

- `CardLoja_Normal.png` / `CardLoja_Focado.png` — card alto da Loja (selo de raridade, retrato, nome e preço por código).

- `CardProgresso_Normal.png` / `CardProgresso_Focado.png` — card largo do Progresso (patente atual, grade de patentes, estatísticas e próximas conquistas; textos e barras por código).

- `CardConquista_Normal.png` / `CardConquista_Focado.png` — card largo
  das Conquistas (também usado nos filtros e na pílula de %).
- Emblemas das 12 conquistas (um por conquista, sem texto; o jogo
  tinge dourado quando concluída e ciano em progresso):
  `Conquista_primeira_vitoria.png`, `Conquista_veterano.png`,
  `Conquista_imparavel.png`, `Conquista_dominador.png`,
  `Conquista_senhor_das_bases.png`,
  `Conquista_explorador_labirinto.png`,
  `Conquista_mestre_labirinto.png`, `Conquista_sobrevivente.png`,
  `Conquista_muralha_viva.png`, `Conquista_batalha_livre_5.png`,
  `Conquista_magnata.png` e `Conquista_colecionador.png`.

- Peças das OPÇÕES (layout da referência): `CardOpcao_Normal.png` /
  `CardOpcao_Focado.png` (linha de opção), `PlacaSecaoOpcoes.png`
  (plaquinha ÁUDIO / VÍDEO & GRÁFICOS / ACESSIBILIDADE) e
  `EngrenagemOpcoes.png` (emblema do título; o jogo tinge ciano).
  Slider, toggle e segmentos de qualidade são desenho por código.

- Peças do COMO JOGAR (layout da referência): `CardGuia_Normal.png` /
  `CardGuia_Focado.png` (cards e linhas do guia tático) e emblemas
  tingíveis (o jogo tinge ciano): `Guia_Interrogacao.png` (título),
  `Guia_Alvo.png` (OBJETIVO), `Guia_Controle.png` (VOAR & COMBATE),
  `Guia_Pessoas.png` (COMANDO DE SOLDADOS), `Guia_Bussola.png`
  (MODO LIVRE), `Guia_Bandeira.png` (CAMPANHA), `Guia_Escudo.png`
  (SOBREVIVÊNCIA) e `Guia_Alerta.png` (RESTAURAÇÃO). Caixinhas de
  tecla são desenho por código.

- Peças das telas dos MODOS (Livre, Campanha e Sobrevivência, layout
  das referências): `CardModo_Normal.png` / `CardModo_Focado.png`
  (linha de mapa, seletores de personagem/skin, recorde e linhas da
  esquadra), `CardFase_Normal.png` / `CardFase_Focado.png` (card de
  fase da Campanha) e `BotaoIniciar_Normal.png` /
  `BotaoIniciar_Focado.png` (botão grande INICIAR/JOGAR FASE, verde
  no nosso padrão; o texto e o [A]/[Enter] são do código, por cima).
  As artes dos mapas ficam na pasta vizinha `Cenarios/`
  (`Cenario_Planicie.png`, `Cenario_Deserto.png`,
  `Cenario_BaseLunar.png`, `Cenario_Pantano.png` e
  `Cenario_Cratera.png`), com LEIA-ME próprio lá dentro.
- PlacaTituloModo.png — placa do título das telas de modo
- Dificuldade/recompensa do Modo Livre: `BotaoDifFacil_Normal/Focado/Selecionado.png`,
  `BotaoDifNormal_Normal/Focado/Selecionado.png` e
  `BotaoDifDificil_Normal/Focado/Selecionado.png` (verde/amarelo/vermelho,
  vidro escuro com moldura da cor; texto é do código por cima),
  `PilulaRecompensa.png` (faixa dourada da recompensa) e
  `FaixaCenarioModo.png` (trapézio embaixo do cenário com
  dificuldade/recompensa). Sem os PNGs cai no desenho por código.
- `BotaoFechar_Normal.png` / `BotaoFechar_Focado.png` — botão X de
  fechar desenhado (círculo escuro azulado, anel azul/ciano, X claro no
  meio; focado com brilho). Sem os PNGs cai no X por código.

- Pausa: `BotaoContinuar_Normal/Focado.png` (verde), `BotaoSairLobby_Normal/Focado.png` (vermelho), `FaixaControlesPausa.png` e `IconeBotaoA/B.png`. Sem os PNGs cai no desenho por código.

- Fim de partida: `EmblemaVitoria.png` / `EmblemaDerrota.png` (asas,
  estrelas e placa; título é do código), `CaixaRecompensaFim.png` e
  `BotaoLobbyDourado_Normal/Focado.png`. Sem os PNGs cai no desenho
  por código. `BotaoIniciar_Focado.png` com brilho reduzido (hover
  sem estourar).
