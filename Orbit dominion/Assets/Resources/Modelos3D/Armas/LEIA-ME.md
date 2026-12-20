# Armas

Modelos 3D das armas dos personagens/tropas, separados do corpo.
O código prende a arma na mão e ela segue a mira.

## Nome dos arquivos

`Arma_<número>_<Nome>.fbx` — o número é o do personagem/tropa,
igual ao da nave e do personagem. Exemplos:
- `Arma_0_SoldadoRecruta.fbx` (arma do soldado básico, tropa 0)
- `Arma_1_BatedoraET.fbx` (arma do personagem 1, Batedora ET)

## Textura

A textura de cor vai em `../Texturas/` com o mesmo nome + `_Color.jpg`.
Exemplos: `Texturas/Arma_0_SoldadoRecruta_Color.jpg` e
`Texturas/Arma_1_BatedoraET_Color.jpg`.

## Orientação

Exportar do Tripo em FBX, preset Blender, textura 2K (ou 4K, que
reduzimos aqui). Nas armas do soldado e da Batedora ET o cano aponta
para +X no arquivo, com empunhadura/carregador para baixo; o código
gira o suporte para apontar o cano na direção da mira — não zerar a
rotação importada.
