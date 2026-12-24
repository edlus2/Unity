# Heróis — nomes exatos dos FBX (Lote 2)

Coloque o FBX com o nome exato nesta pasta (`Assets/Resources/Modelos3D/Herois/`).
Sem o arquivo, o jogo usa o modelo provisório chibi por código.
Guia visual: `personagens-chefes-referencia.png` (família).

- `Heroi_Pai.fbx` — O Pai (O Guardião): cabelo preto curto, armadura prata,
  capa e lenço vermelhos. **Sem espada/escudo colados** (Lote 10): as peças equipadas encaixam nos sockets.
- `Heroi_Mae.fbx` — A Mãe (A Estrategista): pele morena, cabelo castanho
  cacheado volumoso com folhinha verde, roupa e capa verdes.
  **Sem cajado/arco colados** (Lote 10): as peças equipadas encaixam nos sockets.
- `Filha.fbx` — A Filha (bebê): cabelo castanho com laço verde, vestido
  verde, lenço vermelho, ursinho.

## Sockets de equipamento (Lote 10)

Gere o boneco **só do personagem, sem arma na mão**: espada, escudo,
cajado e roupa são modelos separados em `../Equipamentos/` e o jogo
encaixa a peça equipada na Bolsa. Se o modelo tiver objetos vazios
(ou ossos) chamados `SocketMaoDireita`, `SocketMaoEsquerda`,
`SocketCostas` e `SocketCorpo`, a peça encaixa exatamente ali;
nomes de rig comuns (`RightHand`, `hand_r`, `mixamorig:RightHand`,
`LeftHand`...) também são aceitos. Sem socket reconhecido, o código
cria um na posição estimada da mão. Pai: espada na mão direita,
escudo na esquerda, cajado diagonal nas costas. Mãe: cajado na mão
direita, escudo na esquerda, espada diagonal nas costas. Roupa vai
por cima do corpo (capa/manto/armadura). Detalhe em
`../Equipamentos/LEIA-ME.md`.
