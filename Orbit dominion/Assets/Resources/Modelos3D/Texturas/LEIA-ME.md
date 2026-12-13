# Pasta Texturas

Aqui ficam as texturas soltas dos modelos (arquivos `.jpg`), porque o Unity nem sempre tira a textura de dentro do FBX. O jogo aplica a textura solta quando o modelo vem sem cor.

## Nome certo de cada arquivo

É o **nome do modelo + `_Color.jpg`**:

- `Nave_0_VanguardaEstelar_Color.jpg`, `Nave_1_BatedoraET_Color.jpg` ... até `Nave_9_ImperadorGalactico_Color.jpg`
- `Nave_Padrao_Color.jpg` e `Chao_NavinhaET_Color.jpg`
- `Tropa_0_SoldadoRecruta_Color.jpg` até `Tropa_10_RoverBlindado_Color.jpg`
- `Base_Central_Color.jpg` e `Base_Casinha_Color.jpg`
- `Decoracao_Arvore_Color.jpg`, `Decoracao_Cacto_Color.jpg` etc. (uma por decoração)

Nomes antigos também aceitos (ex.: `Voo_0_Color.jpg`, `Chao_0_Color.jpg`, `Tropa_Tanque_Color.jpg`). Ao renomear um modelo, renomeie a textura junto, com o mesmo nome novo.

**Renomear:** sempre dentro do Unity, na janela Project, para o arquivo `.meta` acompanhar. Sem acento e sem espaço no nome.

## Textura do chão (opcional)

Também moram aqui as imagens do chão de verdade, quando você gerar/baixar:

- `Chao_Planicie.jpg`, `Chao_Deserto.jpg`, `Chao_Lua.jpg`, `Chao_Pantano.jpg`, `Chao_Cratera.jpg` — solo de cada mapa, 1024×1024 repetível/sem emenda, só a textura vista de cima.
- `Chao_Estrada.jpg` — estrada de todos os mapas, 512×512 repetível na vertical, já com faixas desenhadas. `Chao_Estrada_Planicie.jpg` (etc.) vale só para aquele mapa.

Sem esses arquivos, o chão é pintado por código normalmente.
