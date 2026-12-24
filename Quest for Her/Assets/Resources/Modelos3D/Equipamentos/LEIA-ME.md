# Equipamentos — armas, escudos, roupas e cajados (Lote 10)

O boneco do herói vem **sem arma na mão**; cada peça é um modelo separado
que o jogo encaixa num **socket** do personagem. Equipar na Bolsa troca a
peça na hora no mapa, na batalha e na prévia 3D da Bolsa — a mesma espada
em todo lugar. São 40 peças (10 por slot), nome exato em cada subpasta:

| Pasta | Peças | Onde encaixa |
|---|---|---|
| `Armas/` | 10 espadas | mão direita do Pai, costas da Mãe |
| `Escudos/` | 10 escudos | mão esquerda dos dois |
| `Roupas/` | 10 capas/mantos/armaduras | corpo (por cima do boneco) |
| `Cajados/` | 10 cajados | mão direita da Mãe, costas do Pai |

## Sockets no boneco do herói

- `SocketMaoDireita`, `SocketMaoEsquerda`, `SocketCostas`, `SocketCorpo`:
  se o FBX do herói tiver um objeto vazio (ou osso) com um desses nomes,
  a peça encaixa exatamente ali. Nomes de rig comuns também são aceitos
  (`RightHand`, `hand_r`, `mixamorig:RightHand`, `LeftHand` etc.).
- Sem socket/osso reconhecido, o código cria o socket na posição estimada
  da mão — funciona, mas a foto jogando manda: se a arma ficar torta ou
  fora da mão, avise que o ajuste é a posição/rotação do socket no código.
- **Gere o boneco só do personagem, sem espada/escudo/cajado colados**
  (senão aparecem duas armas: a colada e a equipada).

Sem FBX de uma peça, entra a provisória por código com a forma/cor dela.
