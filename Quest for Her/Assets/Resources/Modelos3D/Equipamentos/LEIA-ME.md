# Equipamentos — armas, escudos e roupas (Lote 14, sem cajado)

O boneco do herói vem **sem arma na mão**; cada peça é um modelo separado
que o jogo encaixa num **socket** do personagem. Equipar na Bolsa troca a
peça na hora no mapa, na batalha e na prévia 3D da Bolsa — a mesma espada
em todo lugar. São **30 peças** (10 por slot), nome exato em cada subpasta.
Não há cajado: a Magia vem do nível + arma encantada + roupa/amuleto.

| Pasta | Peças | Onde encaixa |
|---|---|---|
| `Armas/` | 10 espadas | mão direita dos dois heróis |
| `Escudos/` | 10 escudos | mão esquerda dos dois |
| `Roupas/` | 10 capas/mantos/armaduras | corpo (por cima do boneco) |

## Sockets no boneco do herói

- `SocketMaoDireita`, `SocketMaoEsquerda`, `SocketCorpo`:
  se o FBX do herói tiver um objeto vazio (ou osso) com um desses nomes,
  a peça encaixa exatamente ali. Nomes de rig comuns também são aceitos
  (`RightHand`, `hand_r`, `mixamorig:RightHand`, `LeftHand` etc.).
- Sem socket/osso reconhecido, o código cria o socket na posição estimada
  da mão — funciona, mas a foto jogando manda: se a arma ficar torta ou
  fora da mão, avise que o ajuste é a posição/rotação do socket no código.
- **Gere o boneco só do personagem, sem espada/escudo colados**
  (senão aparecem duas armas: a colada e a equipada).

Sem FBX de uma peça, entra a provisória por código com a forma/cor dela.
A pasta `Cajados/` foi aposentada no Lote 14 e pode ser apagada.
