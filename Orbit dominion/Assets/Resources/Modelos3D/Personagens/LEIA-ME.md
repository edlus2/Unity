# Personagens

Modelos 3D dos personagens no chão (forma pousada).

## Nome dos arquivos

- Personagem animado com rig: `Personagem_<número>_<Nome>.fbx` — o número
  é o do personagem (0 a 9), igual ao da nave.
  Exemplo: `Personagem_1_BatedoraET.fbx` (personagem 1).
- Robô de uma roda (forma de chão, sem rig):
  `Chao_<número>_<Nome>.fbx` — o número é o do personagem (0 a 9),
  igual ao da nave.
  Exemplo: `Chao_0_VanguardaEstelar.fbx` (personagem 0).
- Robô de uma roda do inimigo: `Chao_Inimigo.fbx`.

## Partes do robô de uma roda

Junto do modelo inteiro vão as partes fatiadas na revisão, com o mesmo
nome + sufixo, para o código girar a roda e apontar os braços:

- `Chao_0_VanguardaEstelar_Corpo.fbx`
- `Chao_0_VanguardaEstelar_Roda.fbx`
- `Chao_0_VanguardaEstelar_BracoEsquerdo.fbx`
- `Chao_0_VanguardaEstelar_BracoDireito.fbx`
- `Chao_0_VanguardaEstelar_Pivos.txt` (eixo da roda e ombros)

O mesmo vale para o `Chao_Inimigo_*`. Não renomear nem apagar as
partes: sem elas o robô aparece inteiro, mas a roda não gira.

## Robô inimigo com rig (tronco + braços)

`Chao_Inimigo_Rig.fbx` é o tronco + braços do robô vermelho com o rig
do Tripo, já sem os ossos da parte de baixo (pernas/roda do rig
deformavam). Com esse arquivo na pasta, o jogo usa o rig para os
braços (dobra até o cotovelo) e continua pegando a roda da parte sem
rig `Chao_Inimigo_Roda.fbx`, que gira por código — não apagar o
`_Roda` nem o `_Pivos.txt`. Sem o `_Rig`, o jogo volta sozinho para
as partes fatiadas `_Corpo`/`_BracoEsquerdo`/`_BracoDireito`.

## Textura

A textura de cor vai em `../Texturas/` com o mesmo nome + `_Color.jpg`.
Exemplos: `Texturas/Personagem_1_BatedoraET_Color.jpg`,
`Texturas/Chao_0_VanguardaEstelar_Color.jpg` e
`Texturas/Chao_Inimigo_Color.jpg`. As partes e o `_Rig` usam a textura
do modelo inteiro.

## Animações dentro do FBX (personagem com rig)

Cada FBX com rig traz as animações com estes nomes: `agree`
(parado/idle), `walk` (andar) e `shoot` (atirar). Exportar do Tripo com
"Export Skeleton" ligado e "Animation stay in Place" ligado.

O robô de uma roda (`Chao_*`) não tem animações prontas: roda, corpo e
braços são movimentados por código no jogo (no inimigo, os braços pelo
rig do `Chao_Inimigo_Rig.fbx`).
