# Quest for Her — Jornada por Ela

RPG de tabuleiro por turnos (estilo Dokapon) em Unity, com modelos 3D.
O **Soberano das Sombras** raptou a filha do casal; você joga com o pai
(O Guardião) ou com a mãe (A Estrategista), coleta as 5 chaves derrotando
os chefes das regiões, abre o Portão das 5 Chaves ao norte e resgata a
filha no Reino das Sombras.

**Lote 3: visual no layout da referência do Edlu** — retrato + status
no topo-esquerda, Semana/Dia + bússola no topo-direita, roleta
ornamentada embaixo no meio, **BOLSA** no canto esquerdo com
equipamentos colecionáveis para equipar e **MAPA** no canto direito
com a visão do mundo do alto. Provisório desenhado por código (sem
copiar arte), trocável pelos FBX/artes definitivos. Textura do chão
por bioma é o próximo passo.

## Como abrir e jogar

1. Feche o Unity, faça **Pull** e abra esta pasta (`Quest for Her`) no
   Unity **6000.6.10f1**. Na primeira abertura ele baixa o pacote
   **Input System 1.20.1** (o mesmo do Orbit Dominion) — pode demorar e
   pedir para reiniciar o editor uma vez; aceite.
2. Abra a cena `Assets/Scenes/Principal.unity` (parece vazia de propósito:
   o jogo inteiro é construído por código ao dar Play) e aperte **Play**.
3. **Não precisa mais** mudar Active Input Handling para Both: o jogo usa
   o pacote Input System (teclado + controle Xbox de verdade).

Save antigo continua valendo: nível, itens, chaves e ouro ficam, e o
equipamento aprimorado no ferreiro vira a peça equivalente já equipada
na Bolsa.

## Controles (teclado e Xbox)

- **Menu de turno** (à esquerda): **MOVER** gira a roleta 3D;
  **EXAMINAR**, **USAR ITEM**, **DADOS** e **MAPA** são consulta e não
  gastam o turno. Cada turno completo avança um dia (Semana/Dia no HUD).
- **Só para no fim da contagem**: passar por cima de vilarejo, baú,
  arena, chefe, loja ou evento com passos restantes não dispara nada;
  o efeito é só da casa onde pousar no último passo.
- **Andar casa a casa (sem clicar)**: setas ou **WASD**; no Xbox,
  **analógico esquerdo** (flick) ou **D-pad**. Cada toque anda uma casa
  na direção apontada; casas alcançáveis brilham com seta dourada e os
  passos restantes ficam na tela.
- **Menus** (inicial, escolha, batalha, vilarejo, lojas, bolsa, baú,
  pausa): setas/WASD/analógico/D-pad movem o foco dourado,
  **A/Enter/Espaço** confirma, **B/Esc** volta. Mouse continua valendo,
  mas nada exige clique.
- **BOLSA** (canto esquerdo, **Y/LB** no Xbox, **I/B** no teclado):
  abas Itens / Equipamentos / Status. São 40 peças colecionáveis
  (10 armas, 10 escudos, 10 roupas, 10 cajados) com raridade e stats;
  batalhas, baús, arenas e chefes derrubam peças e o ferreiro vende as
  próximas. Selecione, compare com o equipado e confirme **EQUIPAR** —
  a cor da peça aparece no herói.
- **MAPA** (canto direito, **Start/RB** no Xbox, **Tab/M** no teclado):
  visão do mundo inteiro do alto, com caminhos, casas, chefes, chaves
  e marcador do herói. Rodinha/A dá zoom, direção desloca, B/Esc fecha.
- **Vilarejo por dentro**: ande livre, aproxime-se de um prédio e
  confirme com **A/Enter** para usar o serviço ou conversar em casa.
- **Rodinha do mouse**: zoom. **B/Esc** no mapa: pausa.

## O que mudou no Lote 2

- **Roleta 3D embaixo da tela** (segmentos 1–6 coloridos, ponteiro
  dourado, desacelera até o número) e andar só se movendo.
- **Mapa gigante e espaçoso**: 423 casas em lugares mais aleatórios —
  Vilarejo 60, Vulcão 67, Deserto 69, Ilhas da Tempestade 66,
  Floresta Anciã 64, Reino de Gelo 65, Reino das Sombras 32. Caminhos
  claros ligando círculos bem espaçados, câmera mais de cima com o
  herói grande sobre a casa, HUD de status no topo (ataque, defesa,
  HP/MP, ouro, chaves, semana/dia) e menu de turno à esquerda.
  Casa comum = batalha (maioria).
- **Roletinha do baú**: 8 resultados (ouro, poções, elixir, equipamento,
  giro extra, armadilha, nada, tesouro) com destaque desacelerando.
- **Vilarejo por dentro**: casinha com placa "Vilarejo Inicial" no mapa;
  dentro, andar livre entre mercado, ferreiro, hospedaria, taverna,
  banco e a casa do herói, com conversa com a esposa/esposo que muda
  conforme as chaves. Saída volta à casa do vilarejo no mapa.
- **Start = mapa-múndi** estilizado com marcador "VOCÊ ESTÁ AQUI".
- **Família e chefes da referência** (chibi, cores vivas): Pai de cabelo
  preto, capa/lenço vermelhos, escudo de madeira com coração prateado;
  Mãe de pele morena, cabelo cacheado com folhinha, capa verde, arco e
  cajado de estrela; Filha de vestido/laço verdes e ursinho. Chefes:
  Senhor das Brasas, Faraó das Dunas, Kraken Capitão, Guardião
  Silvestre, Cavaleiro Glacial, Soberano das Sombras. **10 monstros por
  região** com os nomes da referência (+10 nas Sombras), stats em escada.
- **Visual**: céu claro, sol quente, biomas distintos (lava brilhando,
  oásis, mar turquesa com ilhas, árvore sagrada gigante, cristais de
  gelo, sombras roxas), marcos grandes, interface madeira/dourado.
  Provisório por código até os FBX — sem promessa de igualar a imagem.

## Lote 5

- **Batalha em outro local**: caiu em casa de batalha/arena/chefe,
  fade para uma arena separada vista de lado (herói à esquerda,
  monstro à direita, chão e fundo do bioma), painéis dos dois no
  topo, comandos ATACAR/MAGIA/DEFENDER/ITEM/FUGIR e narração
  embaixo, animações de golpe/magia, dano subindo, crítico e
  banner de chefe. Volta ao mapa na mesma casa.
- **Caminhos ligando os pontos**: estrada larga com borda ligando
  casa a casa, setas nas bifurcações, ligação possível acesa ao
  andar, rastro brilhante do turno e linhas contínuas no Mapa do alto.
- **Marcos trocáveis**: FBX em `Modelos3D/Decoracoes/` (nomes no
  LEIA-ME de lá) entram sozinhos; sem arquivo, provisório por código.
- **História encenada**: abertura do rapto (pulável com B/Esc),
  conversa com cada chefe, chave brilhando ao conquistar,
  fechaduras do portão acendendo e resgate com a família reunida.

## Continua funcionando

Batalha por turnos, arenas com recompensa única, mercado, ferreiro,
hospedaria, taverna (missões + dicas), banco, bolsa/status, loja
ambulante, eventos, 5 chaves → portão → rota final → resgate, save
automático e sons sintetizados.

## Estrutura

```
Quest for Her/
  Assets/Codigo/   DadosQuest, EntradaQuest (Input System), MapaQuest,
                   ModelosQuest, RoletaQuest, SonsQuest, JogoQuestForHer
                   (+ Interface/Vilarejo/Batalha/Historia)
  Assets/Scenes/Principal.unity
  Assets/Resources/Mapa/mapa.json        grafo das 423 casas
  Assets/Resources/Modelos3D/            FBX (nomes nos LEIA-ME de lá)
  Packages/manifest.json                 módulos + Input System 1.20.1
```

## O que mudou no Lote 3

- HUD no layout da referência: retrato circular do pai/mãe com selo de
  nível, nome/título, HP, Magia, ouro; Semana/Dia e bússola no outro
  canto; ataque/defesa/magia e chaves sob o retrato, sem corte.
- Roleta embaixo no meio com aro dourado ornamentado, contas, gema,
  engrenagens e título ROLETA — presente sem cobrir herói/caminho.
- Bolsa com equipamentos colecionáveis e equipáveis (efeito real nos
  stats e cor no herói); ferreiro vende peças; drops em batalha/baú/
  arena/chefes.
- Mapa do alto com o mundo inteiro projetado das casas reais, zoom e
  deslocamento.
- Casas ovais com aro bronze e ícone do tipo; herói sobre pedestal
  dourado com brilho. Chão sem textura nova neste lote (próximo passo).

## Checklist de teste (Lote 3)

1. Console sem erros; se pedir reiniciar pelo Input System, aceite.
2. Entrar, sair do Play e entrar de novo: mapa sem roxo/magenta.
3. HUD novo: retrato, HP/Magia, ouro, Semana/Dia, bússola e chaves
   sem corte nem duplicação (mapa, batalha, vilarejo, lojas, pausa).
4. Roleta embaixo no meio: bonita e sem esconder herói/casas; Mover
   gira, andar só com setas/WASD e analógico/D-pad, sem parar ao
   passar pelo vilarejo com passos restantes.
5. BOLSA (canto/Y/LB/I): abas, selecionar peça, comparar e EQUIPAR;
   stats mudam e a cor aparece no herói. Ferreiro vende peça nova.
6. MAPA (canto/Start/RB/Tab): mundo inteiro do alto, zoom com
   rodinha/A, deslocar com direção, marcador no herói.
7. Baú, vilarejo por dentro e conversa em casa continuam; tamanho na
   tela/TV legível. Foto de defeito/Console ajuda a corrigir.

## Lote 4 (frente Vida no Mapa)

- **Evento da semana**: toda semana (7 dias de viagem) tem um evento,
  anunciado em painel ao começar e indicado no HUD ao lado da
  Semana/Dia (e no EXAMINAR/DADOS). São 6, sorteados sem repetir o da
  semana anterior, com efeito real: **Feira no Vilarejo** (mercado,
  ferreiro e hospedaria com 20% de desconto), **Chuva Abençoada**
  (pousar em casa neutra/evento cura 15% do HP), **Vento a Favor**
  (roleta +1, soma com o Passo Leve), **Noite dos Monstros** (monstros
  comuns e horda de arena com +15% de HP/ataque e +50% de ouro/XP;
  chefes não mudam), **Semana da Fortuna** (baú com menos armadilha/
  vazio, mais tesouro/equipamento e +50% no ouro) e **Estrelas
  Cadentes** (+25% de XP nas vitórias).
- **Missões da taverna de verdade**: quadro com **3 missões
  oferecidas**, aceite **até 2** por vez. Objetivos: derrotar monstros
  (por região ou qualquer), vencer arena, obter chave, abrir baús,
  conversar em casa, visitar o vilarejo (esses dois contam 1x por dia)
  e coletar ouro. Progresso no HUD, EXAMINAR, DADOS e Bolsa; ao
  completar, a missão fica **PRONTA** e a recompensa (ouro, item e às
  vezes equipamento) só sai ao **ENTREGAR na taverna** — aí o quadro
  ganha missão nova. Dá para desistir (volta ao quadro zerada).
  Save antigo migra: a missão que estava ativa continua com o
  progresso que tinha.
- **Viajantes nas casas azuis**: quem está em cada casa neutra muda por
  casa e por semana, com nome, fala e bonequinho próprio ao lado do
  herói: **Seu Bento** (mercador, itens básicos a preço de estrada),
  **Lina** (ferreira viajante, uma peça de equipamento da região 10%
  abaixo do ferreiro), **Dona Rosa** (curandeira, cura 50% de HP/MP e
  tira veneno, itens a preço justo) e **Tomé** (bardo, dica de fraqueza
  da região grátis, canção que recupera MP e pergaminho). Botão
  contextual **FALAR COM...** no menu de turno, tudo no controle.
- **Música e ambiente por bioma** (sintetizados por código, sem
  arquivos): tema calmo com variação para título, vilarejo, Vulcão,
  Deserto, Ilhas, Floresta, Gelo, Sombras e batalha, com crossfade ao
  trocar de região/tela e volume baixo atrás dos efeitos. Liga/desliga
  na **pausa** (B/Esc no mapa → MÚSICA: LIGADA/DESLIGADA); a escolha
  fica salva.
