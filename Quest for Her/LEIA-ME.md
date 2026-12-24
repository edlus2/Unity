# Quest for Her — Jornada por Ela

RPG de tabuleiro por turnos (estilo Dokapon) em Unity, com modelos 3D.
O **Soberano das Sombras** raptou a filha do casal; você joga com o pai
(O Guardião) ou com a mãe (A Estrategista), coleta as 5 chaves derrotando
os chefes das regiões, abre o Portão das 5 Chaves ao norte e resgata a
filha no Reino das Sombras.

**Lote 2: sem clicar para andar, mapa gigante, vilarejo por dentro,
Start = mapa-múndi e visual caprichado provisório** (primitivas por
código, trocáveis pelos FBX definitivos).

## Como abrir e jogar

1. Feche o Unity, faça **Pull** e abra esta pasta (`Quest for Her`) no
   Unity **6000.6.10f1**. Na primeira abertura ele baixa o pacote
   **Input System 1.20.1** (o mesmo do Orbit Dominion) — pode demorar e
   pedir para reiniciar o editor uma vez; aceite.
2. Abra a cena `Assets/Scenes/Principal.unity` (parece vazia de propósito:
   o jogo inteiro é construído por código ao dar Play) e aperte **Play**.
3. **Não precisa mais** mudar Active Input Handling para Both: o jogo usa
   o pacote Input System (teclado + controle Xbox de verdade).

Save antigo continua valendo (nível, itens, chaves e ouro
ficam); só a posição volta ao Vilarejo Inicial, porque o mapa novo tem
casas diferentes.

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
- **Start** (controle) ou **Tab/M**: abre/fecha o **mapa-múndi** com
  regiões, chefes, chaves e onde você está.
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
                   (+ Interface/Vilarejo/Batalha)
  Assets/Scenes/Principal.unity
  Assets/Resources/Mapa/mapa.json        grafo das 423 casas
  Assets/Resources/Modelos3D/            FBX (nomes nos LEIA-ME de lá)
  Packages/manifest.json                 módulos + Input System 1.20.1
```

## Checklist de teste (Lote 2)

1. Console sem erros; se pedir reiniciar pelo Input System, aceite.
2. Entrar, sair do Play e entrar de novo: mapa sem roxo/magenta.
3. Menu de turno: Examinar/Usar/Dados/Mapa não gastam o dia; Mover
   gira a roleta pequena e colorida; andar só com setas/WASD e
   analógico/D-pad, sem parar ao passar pelo vilarejo com passos
   restantes — só pousando no fim da contagem.
4. Baú: roletinha desacelera e aplica o resultado.
5. Vilarejo por dentro: andar, usar serviço, conversar em casa, sair.
6. Start/Tab/M: mapa-múndi abre/fecha, marcador na região certa.
7. Tamanho na tela/TV legível. Foto de defeito/Console ajuda a corrigir.
