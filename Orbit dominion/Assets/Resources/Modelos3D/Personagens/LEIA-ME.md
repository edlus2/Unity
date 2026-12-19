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

## Textura

A textura de cor vai em `../Texturas/` com o mesmo nome + `_Color.jpg`.
Exemplos: `Texturas/Personagem_1_BatedoraET_Color.jpg`,
`Texturas/Chao_0_VanguardaEstelar_Color.jpg` e
`Texturas/Chao_Inimigo_Color.jpg`. As partes usam a textura do modelo
inteiro.

## Animações dentro do FBX (personagem com rig)

Cada FBX com rig traz as animações com estes nomes: `agree`
(parado/idle), `walk` (andar) e `shoot` (atirar). Exportar do Tripo com
"Export Skeleton" ligado e "Animation stay in Place" ligado.

O robô de uma roda (`Chao_*`) não tem rig nem animações: roda, corpo e
braços são movimentados por código no jogo.
