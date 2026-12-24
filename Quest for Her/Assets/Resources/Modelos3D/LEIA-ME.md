# Modelos 3D do Quest for Her

Coloque aqui os FBX definitivos (Tripo). O jogo procura cada modelo pelo
**nome exato** abaixo; se o arquivo não existir, usa um modelo provisório
feito com primitivas, sem quebrar nada. Trocar o modelo = só jogar o FBX
na pasta certa com o nome certo. Nenhum código precisa mudar.

## Convenções

- Modelo **olhando para a frente (+Z)**, pés no chão (origem no Y=0).
- O código normaliza a altura sozinho (herói/monstro comum ~1,9 m,
  chefe/elite ~3,4 m) e centraliza a origem. Se algum modelo entrar
  de costas, avise: o ajuste é um número só em `Assets/Codigo/ModelosQuest.cs`
  (`RotacaoModeloY`).
- Texturas: deixe os PNG/JPG do FBX junto do arquivo, na mesma pasta.

## Herois/ (2)

- `Heroi_Pai.fbx`
- `Heroi_Mae.fbx`

## Monstros/ (24)

- `Monstro_Deserto_BandidoDasDunas.fbx`
- `Monstro_Deserto_EscorpiaoDeAreia.fbx`
- `Monstro_Deserto_MumiaErrante.fbx`
- `Monstro_Deserto_SerpenteDoOasis.fbx`
- `Monstro_Floresta_AranhaAncia.fbx`
- `Monstro_Floresta_CogumeloVivo.fbx`
- `Monstro_Floresta_EspiritoDaMata.fbx`
- `Monstro_Floresta_LoboMusgoso.fbx`
- `Monstro_Gelo_BonecoAmaldicoado.fbx`
- `Monstro_Gelo_CorujaGlacial.fbx`
- `Monstro_Gelo_LoboDeGelo.fbx`
- `Monstro_Gelo_YetiJovem.fbx`
- `Monstro_Ilhas_CaranguejoTempestuoso.fbx`
- `Monstro_Ilhas_EnguiaEletrica.fbx`
- `Monstro_Ilhas_PirataAfogado.fbx`
- `Monstro_Ilhas_SereiaSombria.fbx`
- `Monstro_Sombras_CavaleiroSombrio.fbx`
- `Monstro_Sombras_CultistaSombrio.fbx`
- `Monstro_Sombras_Espectro.fbx`
- `Monstro_Sombras_Gargula.fbx`
- `Monstro_Vulcao_GoblinDeBrasa.fbx`
- `Monstro_Vulcao_GolemDeCinzas.fbx`
- `Monstro_Vulcao_MorcegoDeLava.fbx`
- `Monstro_Vulcao_SalamandraIgnea.fbx`

## Chefes/ (11) — subchefes, chefe final e elites das arenas

- `Arena_Deserto_Elite.fbx`
- `Arena_Floresta_Elite.fbx`
- `Arena_Gelo_Elite.fbx`
- `Arena_Ilhas_Elite.fbx`
- `Arena_Vulcao_Elite.fbx`
- `Chefe_Deserto.fbx`
- `Chefe_Final.fbx`
- `Chefe_Floresta.fbx`
- `Chefe_Gelo.fbx`
- `Chefe_Ilhas.fbx`
- `Chefe_Vulcao.fbx`

## Vilarejo/ (2, decorativos)

- `Vilarejo_Centro.fbx` (marco no centro do vilarejo, ~6 m)
- `Portao_CincoChaves.fbx` (marco junto ao portão, ~9 m; a porta que
  abre continua sendo a do código)

## Decoracoes/

Marcos trocáveis do mapa (casa do herói, castelo/templo/farol/árvore/
palácio atrás dos chefes, portão de região) e, desde o Lote 12, o
baú 3D das casas de baú: `Bau.fbx` (1,15 m, ao lado do ponto da
casa, fora da estrada; sem o arquivo não aparece nada no lugar —
a estrada ficou sem ícone sobre as casas). Nomes exatos, frente e
tamanhos no `LEIA-ME.md` dentro de `Decoracoes/`.

## Equipamentos/ (40 — Lote 10)

Armas, escudos, roupas e cajados são modelos **separados** do boneco:
o herói vem sem arma na mão e o jogo encaixa a peça equipada num
socket (`SocketMaoDireita`, `SocketMaoEsquerda`, `SocketCostas`,
`SocketCorpo`). Equipar na Bolsa troca na hora no mapa, na batalha
e na prévia da Bolsa. Nomes exatos (10 por pasta) e convenções de
cada peça nos LEIA-ME de `Equipamentos/Armas/`, `Equipamentos/Escudos/`,
`Equipamentos/Roupas/` e `Equipamentos/Cajados/`; sockets e onde cada
peça encaixa em `Equipamentos/LEIA-ME.md`. Sem o FBX de uma peça,
entra a provisória por código com a forma/cor dela.
