# Quest for Her — Jornada por Ela

RPG de tabuleiro por turnos (estilo Dokapon) em Unity, com modelos 3D.
O Chefe das Sombras raptou a filha do casal; você joga com o pai ou com a
mãe, coleta as 5 chaves derrotando os subchefes das regiões, abre o
Portão das 5 Chaves ao norte e resgata a filha no Reino das Sombras.

**Lote 1: base jogável completa do início ao fim, com visual provisório**
(modelos de primitivas gerados por código, trocáveis pelos FBX definitivos).

## Como abrir e jogar

1. No **Unity Hub**, clique em **Add** (ou Open) e selecione esta pasta
   (`Quest for Her`). Use o Unity **6000.6.10f1**.
2. Abra a cena `Assets/Scenes/Principal.unity`.
   A cena parece vazia de propósito: o jogo inteiro (mapa, câmera, luz,
   herói) é construído por código ao dar Play.
3. Aperte **Play**. Tela inicial → Novo Jogo → escolha Pai ou Mãe.
4. Na primeira abertura o Unity cria as pastas `Library/`, os arquivos
   `.meta` e o restante de `ProjectSettings/` — isso é normal.

Se o teclado não responder no Play: **Edit → Project Settings → Player →
Active Input Handling** e deixe em **Both** (ou Input Manager/Old).
O jogo usa o Input clássico.

## Controles

- **Mouse**: botões de tudo (roleta, caminhos, vilarejo, batalha).
- **Espaço / Enter / botão A do controle**: girar a roleta e confirmar caminho.
- **Setas ou WASD**: escolher a direção nas bifurcações; **teclas 1–9**: escolher direto.
- **Rodinha do mouse**: zoom da câmera.
- **Esc**: pausa (continuar, como jogar, salvar e voltar ao título).

## O que já funciona (Lote 1)

- Tela inicial (Novo Jogo / Continuar / Como Jogar) e escolha pai ou mãe.
- Mapa-mundi único em 3D seguindo a referência: Vilarejo Inicial no centro,
  Vulcão (sudoeste), Deserto (noroeste), Ilhas da Tempestade (sul),
  Floresta Anciã (sudeste), Reino de Gelo (nordeste) e Reino das Sombras
  (norte, atrás do Portão das 5 Chaves). Câmera acompanha o herói.
- 155 casas ligadas em grafo, com bifurcações e loops em cada região:
  batalha (X), evento (?), baú ($), loja ambulante (L), entrada do
  vilarejo (V), arena (A), subchefe (C), portão (P).
- Roleta 1–6 animada, movimento casa a casa, escolha de caminho nas
  bifurcações e opção de entrar no vilarejo ao passar por uma entrada.
- Batalha por turnos: atacar, magia (MP), defender, item, fugir
  (sem fuga contra subchefe, arena e chefe final). Monstros próprios de
  cada região, fraqueza físico/magia, veneno, XP, nível, ouro.
  Derrota: volta ao vilarejo perdendo 30% do ouro carregado (banco protege).
- Vilarejo completo: mercado, ferreiro (arma/escudo/cajado/armadura
  aprimoráveis), hospedaria, taverna (missões + dicas de fraqueza),
  banco (depositar/sacar) e bolsa/status.
- Arena opcional em cada bioma: horda de 3 combates + elite, recompensa
  única (equipamento lendário + habilidade permanente). Perder volta ao
  vilarejo com penalidade; recompensa não repete.
- 5 subchefes → 5 chaves (Fogo, Areia, Tempestades, Natureza, Gelo);
  portão só abre com as 5 (animação da porta descendo, permanente no save);
  rota final com inimigos fortes; Chefe das Sombras; tela de resgate.
- Save automático (PlayerPrefs): posição, stats, inventário, equipamentos,
  ouro/banco, chaves, arenas, missões e portão. Continuar na tela inicial.
- Sons sintetizados por código (roleta, passo, golpe, magia, moeda,
  vitória, derrota, chave, portão).

## O que é provisório (para decidir/refinar depois)

- **Visual**: terreno, casas, castelos, árvores e personagens são
  primitivas coloridas. Os FBX definitivos entram em
  `Assets/Resources/Modelos3D/` (ver o LEIA-ME de lá com os nomes exatos).
- **Batalha em detalhe**: stats do pai/mãe, monstros, preços, recompensas,
  fraquezas e nomes de monstros/chefes são valores de partida.
- Interface em IMGUI (botões simples), sem arte de menu ainda.
- Sem música de fundo (só efeitos), sem animação de rig nos modelos.

## Estrutura

```
Quest for Her/
  Assets/
    Codigo/                  todo o código C# (só aqui)
      DadosQuest.cs          catálogos, stats, save, regras
      MapaQuest.cs           mapa 3D gerado por código
      ModelosQuest.cs        modelos provisórios + carga de FBX
      SonsQuest.cs           sons sintetizados
      JogoQuestForHer.cs     núcleo: telas, roleta, movimento, save
      JogoQuestForHer.Interface.cs   HUD e menus (OnGUI)
      JogoQuestForHer.Vilarejo.cs    vilarejo e loja ambulante
      JogoQuestForHer.Batalha.cs     batalha por turnos
    Scenes/Principal.unity   cena simples (o jogo sobe por código)
    Resources/
      Mapa/mapa.json         grafo das 155 casas
      Modelos3D/             pastas dos FBX (ver LEIA-ME lá dentro)
  Packages/manifest.json     só módulos internos do Unity, sem pacotes externos
  ProjectSettings/ProjectVersion.txt   Unity 6000.6.10f1
```

## Checklist de teste (primeiro Play)

1. Console sem erros vermelhos ao abrir o projeto e ao dar Play.
2. Tela inicial aparece sobre o mapa; Novo Jogo → escolher Pai (depois testar Mãe).
3. Roleta gira, herói anda casa a casa; numa bifurcação aparecem os botões
   de caminho com direção e destino.
4. Cair numa casa X abre batalha; atacar/magia/defender/item/fugir funcionam;
   vitória dá ouro/XP e volta ao mapa.
5. Entrar no vilarejo (casa V ou botão), comprar uma poção, aprimorar algo
   no ferreiro, dormir na hospedaria, aceitar missão na taverna,
   depositar e sacar no banco.
6. Loja ambulante numa casa L; bolsa/status pelo botão no mapa.
7. Arena (casa A): aceitar o desafio, vencer a horda e pegar a recompensa;
   conferir que a habilidade aparece na bolsa.
8. Derrotar um subchefe (comece pelo Vulcão) e receber a chave; HUD mostra a chave acesa.
9. Ir ao portão sem as 5 chaves: mensagem do que falta. (Com as 5: porta abre.)
10. Fechar e reabrir o Play: Continuar volta de onde parou.
11. Foto de qualquer coisa virada, cortada ou erro no Console ajuda a corrigir.
