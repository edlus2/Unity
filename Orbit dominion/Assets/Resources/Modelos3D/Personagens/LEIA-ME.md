# Personagens — robô de chão INTEIRO (uma peça só)

Decisão do Edlu (19/12): NÃO dividir o boneco. O robô de chão entra
inteiro, do jeito que veio do Tripo, igual aos tanques soldados.
A roda não gira e os braços não mexem por código.

## Arquivos

- `Chao_<número>_<Nome>.fbx` — robô de chão do personagem
  (ex.: `Chao_0_VanguardaEstelar.fbx`), arma já apontando para a frente.
- `Chao_Inimigo.fbx` — robô vermelho do comandante inimigo, inteiro.
- Textura de cor em `../Texturas/<Nome>_Color.jpg`.

## Apagar os antigos (com o .meta de cada um)

Em `Personagens/`, apagar as partes fatiadas e o rig antigos:

- `Chao_0_VanguardaEstelar_Corpo.fbx`
- `Chao_0_VanguardaEstelar_Roda.fbx`
- `Chao_0_VanguardaEstelar_BracoEsquerdo.fbx`
- `Chao_0_VanguardaEstelar_BracoDireito.fbx`
- `Chao_0_VanguardaEstelar_Pivos.txt`
- `Chao_Inimigo_Corpo.fbx`, `Chao_Inimigo_Roda.fbx`,
  `Chao_Inimigo_BracoEsquerdo.fbx`, `Chao_Inimigo_BracoDireito.fbx`,
  `Chao_Inimigo_Pivos.txt`, `Chao_Inimigo_Rig.fbx`

Mesmo se ficarem na pasta, o código novo ignora todos eles — apagar é
só para não confundir. NÃO apagar `Personagem_1_BatedoraET.fbx`
(soldado ET usa) nem os FBX inteiros `Chao_*`.

Extrair o zip dentro da pasta `Orbit dominion` (não na raiz do repo).
