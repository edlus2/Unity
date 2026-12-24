# Roupas (capa/manto/armadura sobreposta) — nomes exatos dos FBX (Lote 10)

Coloque cada FBX com o **nome exato** nesta pasta (`Assets/Resources/Modelos3D/Equipamentos/Roupas/`).
No jogo a peça encaixa: **corpo, por cima do boneco** (socket — ver `../LEIA-ME.md`).
Sem o arquivo, o jogo usa a peça provisória por código (forma/cor do tier), sem quebrar nada.
Trocar a peça = só jogar o FBX aqui com o nome certo e dar Push; nenhum código muda.
Equipar outra peça na Bolsa troca na hora no mapa, na batalha e na prévia da Bolsa.

## Convenções

- Modelo **sozinho** da camada vestível (capa/manto/armadura que vai **por cima** do boneco), frente para **+Z**, em pé. O código centraliza no tronco (socket do corpo) e normaliza a altura (~1,55 m). Não precisa de corpo dentro.
- Se preferir, roupa também pode ser só cor/material no corpo depois — mas o FBX aqui já troca na Bolsa/mapa/batalha/prévia.
- Texturas PNG/JPG junto do FBX, na mesma pasta.

## Arquivos (10)

- `Roupa_0_Viagem.fbx` — Roupa de Viagem (tier 0)
- `Roupa_1_ArmaduraCouro.fbx` — Armadura de Couro (tier 1)
- `Roupa_2_MantoCinzas.fbx` — Manto de Cinzas (tier 2)
- `Roupa_3_MantoOasis.fbx` — Manto do Oásis (tier 3)
- `Roupa_4_CapaMares.fbx` — Capa das Marés (tier 4)
- `Roupa_5_MantoFloresta.fbx` — Manto da Floresta (tier 5)
- `Roupa_6_MantoNeveEterna.fbx` — Manto de Neve Eterna (tier 6)
- `Roupa_7_ArmaduraRunica.fbx` — Armadura Rúnica (tier 7)
- `Roupa_8_ArmaduraReal.fbx` — Armadura Real (tier 8)
- `Roupa_9_MantoAmanhecer.fbx` — Manto do Amanhecer (tier 9)
