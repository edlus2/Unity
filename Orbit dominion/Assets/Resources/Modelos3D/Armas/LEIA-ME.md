# Armas

Modelos 3D das armas dos personagens, separados do corpo.
O código prende a arma na mão do personagem e ela segue a mira.

## Nome dos arquivos

`Arma_<número>_<Nome>.fbx` — o número é o do personagem (0 a 9),
igual ao da nave e do personagem. Exemplo: `Arma_1_BatedoraET.fbx`
(arma do personagem 1, Batedora ET).

## Textura

A textura de cor vai em `../Texturas/` com o mesmo nome + `_Color.jpg`.
Exemplo: `Texturas/Arma_1_BatedoraET_Color.jpg`.

## Orientação

Exportar do Tripo em FBX, preset Blender, textura 2K (ou 4K, que
reduzimos aqui). Na arma da Batedora ET o cano aponta para +X no
arquivo, com a empunhadura para baixo; o código gira o suporte para
apontar o cano na direção da mira — não zerar a rotação importada.
