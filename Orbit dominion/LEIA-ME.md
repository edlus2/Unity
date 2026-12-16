# Orbit Dominion — LEIA-ME das melhorias

## Organização das pastas (nova)

Os modelos 3D ficam organizados assim dentro de
`Assets/Resources/Modelos3D/`:

```
Modelos3D/
  Naves/       Nave_Padrao.fbx, Nave_0_VanguardaEstelar.fbx ...
               (naves da loja, a sua e a do inimigo; nomes antigos
               NaveLider/Voo_* valem)
  Soldados/    Tropa_0_SoldadoRecruta.fbx, Tropa_2_TanqueBlindado.fbx
               ... (os 11 tipos comprados com energia na partida)
  Bases/       Base_Central.fbx, Base_Casinha.fbx
  Decoracoes/  Decoracao_Arvore.fbx, Decoracao_Cacto.fbx ... (10)
  Skins/       vazia por enquanto, reservada para as skins futuras
  Botoes/      imagens dos botões do menu (não mover)
  Retratos/    retratos de líderes e tropas (não mover)
  Poderes/     imagens dos poderes (não mover)
  Texturas/    texturas soltas <Modelo>_Color.jpg (não mover;
               se um dia mover para dentro da subpasta do modelo,
               o jogo também acha em <Subpasta>/Texturas/)
```

**Nada quebra durante a mudança:** o código procura cada modelo
primeiro na subpasta nova e, se não achar, no lugar antigo (raiz de
`Modelos3D/`). Pode mover aos poucos, pelo Unity (arrastando dentro
do Project, para o .meta ir junto) ou pelo GitHub Desktop.

### O que mover (arquivo -> pasta)

- Para `Naves/`: `NaveLider.fbx`, `Voo_0.fbx` (e os
  próximos `Voo_1..9.fbx` já nascem lá).
- Para `Soldados/`: os 10 `Tropa_*.fbx` e o `Chao_0.fbx`
  (Rover Blindado).
- Para `Bases/`: `Base_Central.fbx`, `Base_Casinha.fbx`.
- Para `Decoracoes/`: os 10 `Decoracao_*.fbx`.
- Criar `Skins/` vazia (o GitHub não guarda pasta vazia: ela aparece
  quando a primeira skin entrar, ou coloque um `LEIA-ME.txt` dentro).
- `Botoes/`, `Retratos/`, `Poderes/` e `Texturas/` ficam onde estão.

### O que pode apagar do Assets (legado, com segurança)

- `Assets/TutorialInfo/` — tutorial padrão do Unity, não é do jogo.
- `Assets/_Recovery/` — cena de recuperação antiga (0.unity).
- `Assets/Resources/Modelos3D/COLOQUE_A_NAVE_AQUI.txt.meta` — meta
  órfão, o .txt nem existe mais.
- `Assets/Modelos3D/Cratera.meta`, `Deserto.meta`, `Lua.meta`,
  `Pantano.meta`, `Planicie.meta` — metas órfãos sem as pastas.
- `Assets/Modelos3D/` (fora de Resources) só tem o `alien.fbx` de
  teste da vitrine antiga e um material; se a vitrine não usa mais,
  pode apagar a pasta inteira — confira no Unity antes (se algo ficar
  rosa/quebrado, desfaça pelo GitHub Desktop).
- `Assets/New Terrain.asset` e `New Terrain 1.asset` — terrenos
  soltos antigos; os mapas são gerados por código. Apague só depois
  de abrir o jogo e confirmar que nenhum mapa usa esses arquivos.

Não apague: `BunkerBase3/` (reserva visual das bases), `Scenes/`,
`Settings/`, `Materiais_Mapas/`, os prefabs `Tropa_Modelo`/
`Tiro_Modelo`, `Painel_Menu_Principal.prefab` (ainda citado na cena)
e nenhum `.cs` — mesmo o `NewEmptyCSharpScript.cs`, que na verdade
contém a classe `AjusteAlturaRelevo`.

## Renomeação dos arquivos (número + nome do personagem)

Para identificar fácil na pasta, os arquivos ganham número e nome:
`Nave_0_VanguardaEstelar`, `Tropa_2_TanqueBlindado` etc. (sem acento,
sem espaço). **Nada quebra durante a renomeação:** o código procura
primeiro o nome novo e depois o antigo, na subpasta certa e na raiz de
`Modelos3D/` — pode renomear aos poucos, na ordem que quiser. Renomeie
**dentro do Unity, na janela Project** (clique no arquivo, F2 ou botão
direito > Rename), para o `.meta` acompanhar sozinho. Os ids do
catálogo e o save não mudam, só os nomes de arquivo.

Ordem sugerida: 1) naves em `Naves/`, 2) tropas em `Soldados/`,
3) retratos em `Retratos/`, 4) texturas em `Texturas/` (mesmo nome do
modelo + `_Color.jpg`; a antiga também continua achada), 5) poderes
em `Poderes/` (só os de personagem, quando existirem). Modelo novo já
nasce com o nome novo.

### Naves (`Modelos3D/Naves/`)

| Nome antigo | Nome novo | Personagem |
|---|---|---|
| `Voo_0.fbx` | `Nave_0_VanguardaEstelar.fbx` | Vanguarda Estelar |
| `Voo_1.fbx` | `Nave_1_BatedoraET.fbx` | Nave Batedora ET |
| `Voo_2.fbx` | `Nave_2_MutanteAladoZumbi.fbx` | Mutante Alado Zumbi |
| `Voo_3.fbx` | `Nave_3_ComandanteGrey.fbx` | Comandante Grey |
| `Voo_4.fbx` | `Nave_4_ColossoInfectado.fbx` | Colosso Infectado |
| `Voo_5.fbx` | `Nave_5_InterceptorCiborgue.fbx` | Interceptor Ciborgue |
| `Voo_6.fbx` | `Nave_6_RainhaEnxame.fbx` | Rainha Enxame |
| `Voo_7.fbx` | `Nave_7_ArcontePlasmatico.fbx` | Arconte Plasmático |
| `Voo_8.fbx` | `Nave_8_TitaMecanicoX9.fbx` | Titã Mecânico X-9 |
| `Voo_9.fbx` | `Nave_9_ImperadorGalactico.fbx` | Imperador Galáctico |
| `NaveLider.fbx` | `Nave_Padrao.fbx` | nave padrão / inimigo |
| `Chao_ET.fbx` | `Nave_3_ComandanteGrey.fbx` | disco ET = nave de voo do personagem 3 |

Os carros `Chao_1..9.fbx` (reserva, se forem gerados) ficam com o
nome atual por enquanto: quando virarem tropas, ganham nome próprio
de tropa, como aconteceu com o Rover.

### Tropas (`Modelos3D/Soldados/`)

| Nome antigo | Nome novo | Tropa |
|---|---|---|
| `Tropa_Soldado.fbx` | `Tropa_0_SoldadoRecruta.fbx` | Soldado Recruta |
| `Tropa_Atirador.fbx` | `Tropa_1_AtiradorPreciso.fbx` | Atirador Preciso |
| `Tropa_Tanque.fbx` | `Tropa_2_TanqueBlindado.fbx` | Tanque Blindado |
| `Tropa_Artilharia.fbx` | `Tropa_3_ArtilhariaPesada.fbx` | Artilharia Pesada |
| `Tropa_Colosso.fbx` | `Tropa_4_ColossoDeCerco.fbx` | Colosso de Cerco |
| `Tropa_Corredor.fbx` | `Tropa_5_CorredorMutante.fbx` | Corredor Mutante |
| `Tropa_Sniper.fbx` | `Tropa_6_SniperAlienigena.fbx` | Sniper Alienígena |
| `Tropa_Walker.fbx` | `Tropa_7_WalkerDePlasma.fbx` | Walker de Plasma |
| `Tropa_Orbital.fbx` | `Tropa_8_CanhaoOrbital.fbx` | Canhão Orbital |
| `Tropa_Tita.fbx` | `Tropa_9_TitaDestruidor.fbx` | Titã Destruidor |
| `Chao_0.fbx` | `Tropa_10_RoverBlindado.fbx` | Rover Blindado |

Bases (`Base_Central`, `Base_Casinha`) e decorações
(`Decoracao_Arvore` etc.) já têm nome claro e não mudam.

### Retratos, poderes e texturas

- Retratos em `Modelos3D/Retratos/`: `Lider_0.png` ->
  `Lider_0_VanguardaEstelar.png` (idem 1..9, mesmo nome da nave sem o
  prefixo `Nave_`) e `Tropa_0.png` -> `Tropa_0_SoldadoRecruta.png`
  (idem até `Tropa_10_RoverBlindado.png`, mesmo nome do modelo).
- Poderes em `Modelos3D/Poderes/`: `Poder_0_1.png` ->
  `Poder_0_VanguardaEstelar_1.png` (idem por personagem); as gerais
  `Poder_1.png`/`Poder_2.png` ficam como estão.
- Texturas em `Modelos3D/Texturas/`: mesmo nome novo do modelo +
  `_Color.jpg` (ex.: `Voo_0_Color.jpg` ->
  `Nave_0_VanguardaEstelar_Color.jpg`, `Chao_0_Color.jpg` ->
  `Tropa_10_RoverBlindado_Color.jpg`).

Em todos, o nome antigo continua funcionando como reserva — renomear
é só para organizar, sem pressa e sem risco de quebrar o jogo.

### Plano futuro: só máquinas, sem soldado-pessoa

Decisão do Edlu: daqui para frente, nada de soldado-pessoa — os
modelos de tropa serão **máquinas** (carros, caminhões, veículos),
como o Rover Blindado já é. Os modelos atuais com boneco
(Soldado, Atirador, Colosso, Corredor, Sniper...) serão substituídos
aos poucos por máquinas com nome próprio de tropa, no mesmo padrão
`Tropa_<id>_<Nome>` — sem rig, movimento por código. Ainda não
implementado: é o plano para os próximos modelos gerados.

## Como jogar (resumo)

Domine tudo: vá dominando as casinhas (postos) destruindo cada uma até a
vida zerar — ela muda de dono — e destrua a base central do outro lado
antes que ele destrua a sua. Ao morrer, contagem de **5 segundos** e você
renasce na sua base central com vida cheia (o comandante inimigo também).

Três modos: **Livre** (5 mapas × dificuldade), **Labirinto** (fases que
liberam a próxima; mini-chefe na 5, chefe final na 10) e **Onda**
(defenda a base, recorde salvo). No lobby, além de PLAY/BAG/SHOP, agora
tem **Progresso, Conquistas, Opções e Como Jogar** no mesmo estilo.

## Onde subir o modelo novo da nave

```
Assets/Resources/Modelos3D/NaveLider.fbx
```

Renomeie o FBX para `NaveLider.fbx`, coloque nessa pasta e suba pelo
GitHub Desktop. O jogo pluga sozinho como visual do líder (voando e
pousado) e do comandante inimigo (tingido de vermelho), com tamanho
ajustado automaticamente. Detalhes em
`Assets/Resources/Modelos3D/COLOQUE_A_NAVE_AQUI.txt`.

## Modelos 3D plugáveis (tropas, bases e decorações)

Além da nave, o jogo pluga sozinho qualquer modelo seu que estiver em
`Assets/Resources/Modelos3D/` com o nome exato da lista abaixo. Não precisa
se preocupar com escala nem com a origem do modelo: o jogo ajusta o tamanho,
coloca os pés no chão e preserva a orientação importada do FBX
(sistema único em `Assets/ModeloOrbit.cs`). Enquanto o FBX não estiver lá,
vale o visual composto por código — nada fica invisível.

Suba os FBX pelo GitHub Desktop, um de cada vez ou todos de uma vez,
sempre dentro de `Assets/Resources/Modelos3D/`:

> **Texturas:** o Unity nem sempre extrai a textura embutida do FBX e o
> modelo aparece branco no jogo. Por isso a textura de cor de cada modelo
> vai também solta em `Assets/Resources/Modelos3D/Texturas/`, com o nome
> `<Modelo>_Color.jpg` (ex.: `Decoracao_Cacto_Color.jpg`). O jogo aplica
> sozinho nos materiais que estiverem sem mapa. Modelo novo: coloque o
> FBX em `Modelos3D/` e a textura de cor em `Modelos3D/Texturas/`.

### Tropas (uma por tipo; vale para jogador, inimigo e guardas neutros)

| Arquivo | Tropa | Altura no jogo |
|---|---|---|
| `Tropa_Soldado.fbx` | Soldado Recruta | 1,30 m |
| `Tropa_Atirador.fbx` | Atirador Preciso | 1,45 m |
| `Tropa_Tanque.fbx` | Tanque Blindado | 1,05 m |
| `Tropa_Artilharia.fbx` | Artilharia Pesada | 1,35 m |
| `Tropa_Colosso.fbx` | Colosso de Cerco | 1,95 m |
| `Tropa_Corredor.fbx` | Corredor Mutante | 1,25 m |
| `Tropa_Sniper.fbx` | Sniper Alienígena | 1,60 m |
| `Tropa_Walker.fbx` | Walker de Plasma | 1,75 m |
| `Tropa_Orbital.fbx` | Canhão Orbital | 1,85 m |
| `Tropa_Tita.fbx` | Titã Destruidor | 2,45 m |

A tropa recebe um tingimento suave da cor da facção (não estraga a textura).
Se você ligar prefabs no campo `prefabsSoldados3D` da base (Inspector),
esses prefabs têm prioridade e são respeitados como estão. Já o
`prefabTropa` genérico é substituído pelo visual de cada tipo.

### Bases

| Arquivo | Onde entra | Altura no jogo |
|---|---|---|
| `Base_Casinha.fbx` | Postos (casinhas domináveis) | 4,5 m |
| `Base_Central.fbx` | Bases centrais dos dois lados | 6,0 m |

Atenção à prioridade: se a base tiver o bunker montado na cena ou o campo
`prefabModeloVisualBunker` ligado no Inspector, esse visual manda e o FBX
não entra. Para usar o seu FBX, desligue o campo do Inspector (e tire o
bunker da cena, se houver). Ao trocar de dono, a base recebe tingimento
suave da cor da facção.

### Decorações do mapa (entram no lugar da primitiva do mesmo tipo)

| Arquivo | Onde aparece |
|---|---|
| `Decoracao_Arvore.fbx` | Planície e Pântano |
| `Decoracao_Pinheiro.fbx` | Planície |
| `Decoracao_Arbusto.fbx` | Planície e Deserto |
| `Decoracao_Pedra.fbx` | Todos os mapas |
| `Decoracao_Cacto.fbx` | Deserto |
| `Decoracao_Osso.fbx` | Deserto |
| `Decoracao_Cristal.fbx` | Lua e Cratera |
| `Decoracao_Ruina.fbx` | Lua e Cratera |
| `Decoracao_Cogumelo.fbx` | Pântano |
| `Decoracao_Tronco.fbx` | Pântano e Cratera |

Lagoa, poço de lava, craterinha, flores e antena quebrada continuam só por
código (são efeitos do chão/cenário, não modelos).

### Se um modelo entrar virado

Se algum modelo ficar de costas ou de lado no jogo, é um número só:
abra `Assets/ModeloOrbit.cs`, tabela `AjusteGiro`, e mude o valor daquele
tipo (`180` vira de costas, `90`/`-90` vira de lado). Tem um valor para a
nave, um para cada tropa, um para as bases e um para as decorações.
Me avise qual ficou virado que eu ajusto para você.

## Efeitos e clima (lote visual)

- Rastro e brilho do motor das duas naves voando; explosões com partículas
  ao morrer tropa/guarda/líder e maior ao cair base/casinha; fumaça
  contínua em líder/base com menos de 30% de vida; faíscas nos impactos e
  na boca dos canhões; anel de captura ao dominar casinha; flash de dano
  na tela e vinheta de vida baixa; poeira ao pousar/decolar.
  Tudo respeita as Opções: "reduzir clarões" suaviza flash/vinheta e a
  qualidade gráfica controla a quantidade de partículas.
- Cada mapa tem clima próprio (sol, sombra, névoa, luz ambiente), nuvens
  3D se movendo devagar (menos na Lua/Cratera), lagoas com brilho animado
  na Planície/Pântano, poços de lava na Cratera, postes de luz nas
  estradas e chão com manchas, rocha nas encostas e bordas de estrada.
  Se você personalizar luz/névoa de um mapa no Inspector, a sua
  configuração manda e o clima pronto daquele mapa não entra.
- Barra de vida com moldura, gradiente, faixa do dano recente e losango
  da facção; minimapa com grade de radar, anéis nas bases e setinha da
  direção da nave; cards de tropa com faixa da cor do tipo e barrinha de
  recarga nos poderes. Nenhum modo, tela, botão ou opção novo.

## Como editar os mapas 3D

Cada partida gera o mapa por código, organizado na Hierarchy assim:

```
MapaEditavel_<nome do mapa>
  01_Relevo        terreno com morros esculpidos
  02_Estradas      estradas ligando as casinhas + faixas
  03_Casinhas      marcadores no chão sob cada base
  04_Decoracoes    árvores, pedras, cristais... (um objeto por item)
```

Os parâmetros ficam no Inspector do **GameManager**, em
*Configuração Individual dos 5 Mapas* — cada mapa tem os seus:

| Parâmetro | O que faz |
|---|---|
| `usarTerrenoGerado` | Liga/desliga morros+estradas. Desligado = chão plano antigo com a textura do `materialChao`. |
| `alturaMorros` | Altura máxima dos morros. `-1` = padrão do bioma, `0` = plano (só estradas). |
| `sementeMapa` | Desenho dos morros/decorações. `0` = automática; troque o número para mudar o mapa. |
| `quantidadeDecoracoes` | Quantos itens de decoração (árvores, cactos, cristais...). |
| `larguraEstrada` | Largura da estrada que liga as casinhas. |
| `grupoCenarioManualNaCena` | Grupo que **você** montou na cena (rochas, prédios, casinhas). Com ele ligado, as decorações automáticas daquele mapa somem para não brigar com as suas; relevo e estradas continuam. |
| `modelosExclusivos` | Prefabs/FBX seus usados como decoração no lugar das primitivas. |
| `terrainExclusivo` | Um Terrain esculpido por você na cena. Se ligado, ele manda no mapa (o gerado desliga). |

Dicas:

- Durante o Play, o objeto `MapaEditavel_*` mostra os mesmos parâmetros
  no Inspector e tem o botão de contexto **Regenerar mapa** (clique
  direito no componente) para testar valores sem reiniciar.
- As unidades (líder, tropas, guardas, projéteis de chão) seguem a
  altura do relevo automaticamente. Perto das casinhas e ao longo das
  estradas o terreno é aplainado para dar para lutar e dominar.
- Decorações não têm colisor (não travam as tropas). Se quiser colisão
  num objeto seu, adicione o Collider no prefab dele.

### Textura do chão de verdade (imagem externa, opcional)

O chão nasce pintado por código (grama/terra/crateras/asfalto), mas dá para
trocar o detalhe por uma imagem de verdade, igual às naves: é só colocar o
arquivo em `Assets/Resources/Modelos3D/Texturas/` e subir. Sem o arquivo,
fica a pintura por código, sem quebrar nada.

| Arquivo | Onde entra |
|---|---|
| `Chao_Planicie.jpg` | chão do Mapa 1 (Planície) |
| `Chao_Deserto.jpg` | chão do Mapa 2 (Deserto) |
| `Chao_Lua.jpg` | chão do Mapa 3 (Base Lunar) |
| `Chao_Pantano.jpg` | chão do Mapa 4 (Pântano) |
| `Chao_Cratera.jpg` | chão do Mapa 5 (Cratera) |
| `Chao_Estrada.jpg` | estrada de todos os mapas |
| `Chao_Estrada_Planicie.jpg` (etc.) | estrada só daquele mapa (tem prioridade) |

Como a imagem deve ser:

- **Chão:** 1024×1024 (ou 2048×2048), **repetível/sem emenda** (tileable),
  só a textura do solo vista de cima (grama, areia, regolito...), sem
  estrada, sem base, sem texto. O jogo repete a imagem a cada 12 m e mistura
  com a pintura por código: clareiras de terra, crateras, acostamento e
  rocha das encostas continuam aparecendo por cima.
- **Estrada:** 512×512 (ou 1024×1024), repetível na vertical, já com a
  estrada desenhada: asfalto/terra no meio, faixa branca nas bordas e
  tracejado no centro. Repete a cada 9 m ao longo do traçado.
- Nome sem acento e sem espaço, exatamente como na tabela. Pode colocar um
  mapa de cada vez e testar.

## Progresso, conquistas e patente

Moedas, itens comprados e fases liberadas continuam no save antigo
(PlayerPrefs do `PerfilManager`) — nada foi apagado. Progresso,
recordes, patente e conquistas usam chaves novas (`Orbit_*`) em
`Assets/ProgressoOrbit.cs`. Opções (volumes, qualidade, reduzir
tremida/clarões, texto maior, alto contraste) ficam em
`Assets/SonsOrbit.cs` (`OpcoesOrbit`) e salvam sozinhas.

## Sons

Todos sintetizados por código em `Assets/SonsOrbit.cs` — nenhum arquivo
de áudio: tiro, tiro pesado, explosão, alerta, captura, contagem,
renascer, poder, dano, compra, vitória, derrota, cliques e música de
fundo em loop. Volumes na tela de Opções.

- **Clique em todos os botões** (14/12/2026): todo botão do jogo toca o
  mesmo som de clique das configurações ao ser apertado (mouse ou
  controle) — lobby, modos, Bolsa, Loja, Progresso, Conquistas, Opções,
  Como Jogar, pausa, fim de partida e botões da batalha.
- **Dois temas de música** (14/12/2026): o menu tem o tema calmo de
  sempre e a batalha ganhou um tema próprio, mais tenso e ritmado
  (baixo ostinato, bateria marcada e riff). Ao voltar ao lobby ou na
  tela de fim, volta o tema do menu. A camada de tensão de base sob
  ataque continua entrando por cima do tema de batalha.

## Lote visual de 13/12/2026 (só visual, sem modo/opção novo)

- **Mapas**: céu com gradiente e sol por bioma (Lua escura, Cratera
  avermelhada), nuvens andando com o vento do bioma (sem nuvens na Lua e
  na qualidade Baixa), lagoas brilhando/ondulando e sombra suave com
  resolução por qualidade. Ao voltar ao lobby, céu e sol da cena voltam.
- **Efeitos**: explosão com onda de choque, destroços que quicam, faíscas
  em arco, rastro do motor em jato e anel de captura em camadas. Tetos de
  performance e "reduzir clarões" respeitados.
- **Tropas**: marcha proporcional à velocidade sem afundar os pés, recuo
  suave ao atirar, giro suave para o alvo e sombra de contato no chão
  (tropas e guardas neutros).
- **Bases**: bandeira tremulando e luz de topo na cor do dono, luzes de
  pouso ao redor e fumaça abaixo de 30% de vida — sem esconder a textura
  do modelo. Ao dominar, tudo troca de cor junto.
- **Batalha**: barra de vida com faixa amarela de dano recente e pulso ao
  levar dano; minimapa de radar com varredura, anéis e vida das bases;
  alerta de base sob ataque com distância, vida da base e anel sobre ela
  quando está na tela.

## Lote nave/menu/som/fim (13/12/2026)

Só visual, efeitos, som e polimento — modos, menu, regras e economia
intactos.

- **Nave**: inclina nas curvas, balança ao pousar e decolar, luzes de
  ponta de asa piscando (vermelha/verde) e rastro do motor que cresce
  com a velocidade. Vale para você e para o inimigo.
- **Menu e lobby**: fundo animado combinando com os mapas (a sua arte
  continua, com um véu leve por cima), botões com brilho no mouse e no
  foco do controle, vitrine 3D girando suave.
- **Som**: tiro com timbre próprio por tipo de tropa, explosão com
  grave, sirene de alerta de base mais clara e música que ganha
  bateria/baixo enquanto sua base está sob ataque (volta ao normal
  sozinha). Volume e mudo das opções valem para tudo.
- **Fim de partida**: câmera lenta breve no golpe final, confete na
  vitória e tela de fim mais bonita com as mesmas estatísticas e
  botões. Na derrota, sem confete e tom sóbrio.

## Lote botões/retratos/nave por personagem (13/12/2026)

Só visual — os 3 modos, as opções do menu, as regras, a economia e a
IA continuam intactos.

### Botões do menu com imagem

Todos os botões do lobby agora têm o mesmo tamanho (320×82) e o mesmo
estilo, em duas colunas: PLAY, BAG, SHOP e PROGRESSO à esquerda;
CONQUISTAS, OPÇÕES e COMO JOGAR à direita. As imagens são PNG **sem
texto dentro** (o código escreve o texto por cima, com sombra), nesta
pasta:

```
Assets/Resources/Botoes/
  Botao_Play.png        Botao_Bag.png         Botao_Shop.png
  Botao_Progresso.png   Botao_Conquistas.png  Botao_Opcoes.png
  Botao_ComoJogar.png   Botao_Voltar.png
```

`Botao_Voltar.png` vale para todos os botões "VOLTAR" das telas.
Enquanto um arquivo não estiver lá, vale o botão atual (a arte antiga
do Inspector no PLAY/BAG/SHOP/VOLTAR, ou o botão desenhado por código
nos demais). O brilho de foco do mouse/controle continua igual.

### Retratos nos cards da loja e da bolsa

PNG quadrados nesta pasta, pelo número (id) do catálogo:

```
Assets/Resources/Retratos/
  Lider_0.png ... Lider_9.png   (personagens)
  Tropa_0.png ... Tropa_9.png   (tropas)
```

Entram nos cards da loja e da bolsa (e também nas miniaturas da
esquadra e nas prévias). Sem o arquivo, vale o ícone do Inspector e,
sem ele, o quadrado colorido de sempre. Skins não mudaram.

### Nave girando na bolsa + voo por personagem, pousado menor

A vitrine da bolsa (e das prévias de modo) mostra a **nave do jogo
girando**: o modelo de voo do personagem equipado, ou a `NaveLider`
padrão. Sem modelo de nave na pasta, volta a vitrine antiga da cena.
A vitrine continua sendo só o modelo de voo.

**Voando**, cada personagem usa o modelo próprio dele em
`Assets/Resources/Modelos3D/`, pelo id do personagem:

| Id | Personagem | Voando |
|---|---|---|
| 0 | Vanguarda Estelar | `Voo_0.fbx` |
| 1 | Nave Batedora ET | `Voo_1.fbx` |
| 2 | Mutante Alado Zumbi | `Voo_2.fbx` |
| 3 | Comandante Grey | `Voo_3.fbx` |
| 4 | Colosso Infectado | `Voo_4.fbx` |
| 5 | Interceptor Ciborgue | `Voo_5.fbx` |
| 6 | Rainha Enxame | `Voo_6.fbx` |
| 7 | Arconte Plasmático | `Voo_7.fbx` |
| 8 | Titã Mecânico X-9 | `Voo_8.fbx` |
| 9 | Imperador Galáctico | `Voo_9.fbx` |

**Pousado continua a mesma nave do personagem, só um pouco menor**
(82% do tamanho de voo, parâmetro `escalaNavePousada` no
`LiderController` e no `InimigoIA`), encolhendo suave junto com a
descida e assentando a base no solo; decolando, volta ao tamanho
normal. Voando, todas têm a mesma largura/tamanho (≈2,6 m). Não há
mais troca para navinha de ET nem carro no pouso — o disco ET é só
a nave de voo do personagem 3 (Comandante Grey,
`Nave_3_ComandanteGrey.fbx`). Vale para o jogador **e para o
comandante inimigo** (mesma nave dele, menor pousado, tingida de
vermelho).

Prioridade do modelo: `Nave_<id>_<Nome>.fbx` (antigo `Voo_<id>`) se
existir, senão o campo do Inspector, senão `Nave_Padrao.fbx`
(antiga `NaveLider`). Só visual, com a frente alinhada à mira nos
dois estados. O alinhamento é o sistema único do `ModeloOrbit`
(suporte alinhado ao mundo, tamanho automático ≈2,6 m voando). Se
algum entrar virado, o ajuste é um número na tabela `VooPorLider`
do `AjusteGiro` em `Assets/ModeloOrbit.cs`. A textura de cor solta
segue a regra de sempre: `Modelos3D/Texturas/Voo_0_Color.jpg` etc.
O caminho antigo da troca de modelo no chão ficou dormente no
código (`PlugarModeloChao`/`CaminhoModeloChaoLider`), caso um dia
volte.

#### Carros viram tropas

O primeiro carro já virou tropa: o `Chao_0.fbx` (em `Soldados/`) é o
**Rover Blindado**, 11º tipo do catálogo, comprável na loja por 250
moedas — energia 95 e 4,5 s de criação na partida, rápido e
resistente (entre o Corredor e o Tanque). O retrato dele é
`Modelos3D/Retratos/Tropa_10.png`. Os próximos carros (`Chao_1..9`)
seguem o mesmo caminho quando forem gerados, cada um com nome
próprio de tropa.

### Cards da esquadra (tela Livre)

Cada slot virou um retângulo em pé: retrato da tropa no topo, nome
logo abaixo e, embaixo, dividido em dois — custo de energia com o
ícone de raio desenhado por código e, abaixo dele, o tempo de
criação. Clique ou [A] troca igual a antes (gaveta e tooltip de
atributos continuam). Na tela Onda, as linhas da esquadra ganharam o
retrato e o mesmo raio, sem mudar tamanho nenhum; o Labirinto não
mostra a esquadra e ficou como estava.

## Limpeza pendente (só você, pelo GitHub Desktop)

O envio de texto não apaga arquivos do repositório. Quando puder, apague:

- `Assets/_Recovery/0.unity` (resto de recuperação do Unity)
- `Assets/TutorialInfo/` (template)
- `Assets/Painel_Menu_Principal.prefab` e o objeto dele na cena
  (menu antigo sem ações — confira antes se nada aponta para ele)

E as texturas gigantes/duplicadas (≈156 MB) vale comprimir no seu PC —
é o que mais pesa no repositório.

### Imagens dos poderes (batalha)

As caixas Poder 1 (Tiro Triplo) e Poder 2 (Especial) mostram imagem
à esquerda do nome/recarga. Extraia `OrbitDominion_Poderes.zip`
dentro de `Assets/Resources/Modelos3D/` (cria `Modelos3D/Poderes/`
com `Poder_1.png` e `Poder_2.png`, as imagens gerais).

Cada personagem pode ter imagem própria depois, sem mudar código:
coloque na mesma pasta `Poder_<id>_1.png` e `Poder_<id>_2.png`
(id do personagem: 0 Vanguarda Estelar, 1 Nave Batedora ET,
2 Mutante Alado Zumbi, 3 Comandante Grey, 4 Colosso Infectado,
5 Interceptor Ciborgue, 6 Rainha Enxame, 7 Arconte Plasmático,
8 Titã Mecânico X-9, 9 Imperador Galáctico). O jogo procura primeiro
a do personagem equipado e, se não tiver, usa a geral. Imagem
quadrada, sem texto dentro (o código escreve nome e recarga).

## Criar soldados no controle (14/12/2026)

No Xbox faltava botão para gerar soldado (só tinha teclado/clique).
Agora, na batalha: **D-pad ←/→ troca o card selecionado** e
**D-pad ↑ cria o soldado selecionado** (mesma fila/energia de sempre,
com som de compra — ou som de "não deu" se faltar energia/fila cheia).
Teclado continua igual: teclas 4–8 criam direto, TAB/Z e clique também.

## Layout das telas (14/12/2026)
Bolsa, Loja, Progresso, Conquistas, Opções, Como Jogar e as telas dos
modos usam o mesmo fundo claro do hangar do lobby (Fundo_Lobby) e
painéis de vidro claro, com botões todos iguais e borda ciano só no
mouse/foco do controle — sem amarelo permanente. Pausa e fim de
partida usam os mesmos botões do menu. Nada de regra/preço mudou.

## Auditoria de controle Xbox (14/12/2026)

Conferidas todas as ações do jogo no controle. O que faltava e foi
corrigido: **D-pad não navegava nos menus** (só o analógico esquerdo;
os eixos legados Horizontal/Vertical não são o D-pad) — agora D-pad e
analógico navegam, um passo por toque no D-pad. **Ordens das tropas**
eram só teclado 1/2/3 — agora **D-pad ↓ alterna
Avançar/Seguir/Defender** (nome escrito no HUD, som e anel na cor da
ordem). **Evoluir base** era só tecla E — agora **L3** (clique do
analógico esquerdo) perto da base. **Iniciar a onda já no preparo**
era só Enter — agora **View**. Na tela do modo **Onda**, trocar
comandante/skin e abrir a Bolsa eram só no clique — agora têm foco
(→ entra no painel direito, ↑↓ navega, A confirma, LB/RB volta/avança
comandante/skin; o mesmo LB/RB vale no Livre). No **Livre**, os botões
"Abrir Bolsa Completa" e "Voltar" e, em Escolher Modo, o "Voltar ao
Lobby" não eram alcançáveis pelo foco — agora são. No preparo do
Onda o direcional mudava o mapa que iniciava sem mudar o destaque na
tela — corrigido. Na **pausa**, B continua o jogo, e nenhum botão da
batalha responde com a pausa aberta (antes A/B vazavam como
pousar/poder e o D-pad criava soldado pausado); o toque que inicia a
partida/despausa também não vaza mais para a batalha. A/B/LB/RB/Start
e os botões da batalha agora são lidos pelo legado **e** pelo
InputSystem (mesmo botão físico), como reserva no UWP. Textos de Como
Jogar, pausa, HUD de batalha e dicas das telas atualizados. Teclado e
mouse continuam iguais. Ao soltar o analógico direito no Xbox, a nave
mantém a última mira (antes voltava para a posição parada do mouse).

Mapa final — menus: D-pad/analógico esquerdo navega, A confirma,
B volta, LB/RB troca aba (Bolsa/Loja), nível (Labirinto) e
personagem/skin ◄► (preparos). Batalha: analógico esquerdo move,
analógico direito mira e atira, X atira na mira, A voa/pousa,
B poder 1, Y poder 2, LB seleciona tropas próximas, RB
pega/solta tropa, D-pad ←→ troca card, D-pad ↑ cria soldado,
D-pad ↓ alterna ordem, L3 evolui base, LT/RT zoom, View inicia a
onda já no preparo, Start pausa (A/B continua, foco + A sai).
Fim de partida: direcional troca, A confirma, B volta ao lobby.
Tela inicial: A inicia.

## Tela de carregamento (14/12/2026)

Ao **iniciar a partida** (Livre, Labirinto, Onda e Próxima Fase) e ao
**sair dela de volta ao lobby** (pela pausa ou pelo fim de partida),
aparece a tela de carregamento: imagem de nave aleatória ao fundo,
barra embaixo e dica aleatória abaixo da barra (troca a cada ~2,5 s
se demorar). A barra mede o trabalho real — a geração do mapa e da
textura do chão agora roda em etapas atrás da tela, sem congelar a
interface (era o travamento no começo da partida no Xbox); na saída,
mede a desmontagem da partida/restauração do lobby, com um tempo
mínimo curto (~0,6 s) só para a tela não piscar. Durante o
carregamento nenhum botão responde; o controle libera quando termina.

**Artes das naves (você cria e adiciona depois):** coloque as 10
imagens em `Orbit dominion/Assets/Resources/Modelos3D/Carregamento/`
com os nomes exatos `Carregamento_0` até `Carregamento_9` (um por
personagem, na ordem do catálogo), em **.jpg ou .png**, tamanho
sugerido **1920x1080**, **sem texto dentro da imagem** (título, barra
e dicas são escritos pelo código por cima). É só jogar os arquivos na
pasta e subir pelo GitHub Desktop — o jogo sorteia entre as que
existirem (pode adicionar aos poucos). Enquanto a pasta estiver
vazia, a tela usa como reserva o retrato aleatório de personagem
sobre o fundo claro do lobby. Se adicionar imagens com o jogo
aberto, reinicie o jogo para elas entrarem no sorteio.

## Lobby novo (referência do Edlu, 14/12/2026)

Layout inicial refeito a partir da imagem de referência dele: fundo
novo de hangar claro com janelão para o espaço/planeta à direita e
plataforma holográfica circular no chão (pintura, sem texto/logo/
botões/nave dentro da imagem), logo metálica grande no topo
esquerdo, cápsulas de status no topo direito (moedas/patente/nível/
conquistas com ícone), coluna de 7 botões de vidro escuro
translúcido com borda ciano e ícone à esquerda (destaque só no
foco/hover, nada permanente), nave equipada girando grande sobre a
plataforma, sem painel de vidro, nome do personagem em ciano
maiúsculo + skin acima da nave e dica de controles no rodapé.
Navegação/controle iguais; os 3 modos continuam só após JOGAR.

**Para trocar o fundo:** extraia o ZIP dentro de
`Orbit dominion/Assets/Resources/Modelos3D/` — ele substitui
`Lobby/Fundo_Lobby.jpg` (1920x1080). O código já carrega esse nome;
sem a imagem nova, o lobby usa o fundo anterior com o layout novo
(a nave pode não cair exatamente sobre uma plataforma).

## AirMech: repetir/cancelar, cura no posto e creeps (15/12/2026)

Primeiros 3 itens do estudo do AirMech, a pedido do Edlu:

- **Repetir/cancelar construção**: [R3] toque repete a última tropa
  encomendada (vale também para encomenda por clique no card);
  segurar [R3] por 0,6 s cancela a última da fila — ou a que está
  construindo, se a fila estiver vazia — devolvendo a energia
  inteira. Teclado: [V] repete (o [R] já é o Poder 1) e
  [Backspace] cancela. Tropas já prontas na base não cancelam.
- **Cura no posto**: casinha dominada cura a nave pousada/pairando
  sobre ela a 18 de vida/s (base central continua 45/s) e cada
  tropa embarcada a 12/s, com feixe verde. A cura só começa após
  3 segundos sem sofrer dano, para não virar invencibilidade
  trocando tiro em cima do posto. A IA inimiga usa a mesma regra
  (ela já recuava para a central; agora um posto dela também cura).
- **Creeps automáticos** (só Livre/Labirinto, fora do Onda): cada
  base central solta um soldadinho a cada 12 s, sem custo, com
  teto de 6 vivos por lado. É a tropa leve (tipo 0) com 80% de
  vida/dano e cor da facção clareada; marcha sozinho para a
  casinha mais próxima, não entra na fila, não obedece ordens nem
  embarca. Isso substitui o spawn antigo, em que toda base
  dominada soltava tropa a cada 8 s sem teto nenhum.

## HUD de batalha estilo AirMech (15/12/2026)

Layout da partida reorganizado a partir da imagem de referência que
o Edlu mandou, só com dados reais do jogo: barras de vida das duas
fortalezas no topo (azul a sua, vermelha a inimiga) com placa
central de energia + renda por segundo; cartões do jogador
(retrato, nome, patente/nível, vida da nave) e do inimigo nos
cantos superiores; fila de construção vertical à esquerda (5
vagas: prontas primeiro com retrato na cor cheia e "PRONTA" até
embarcar, construindo/esperando com retrato cinza apagado,
segundos restantes e barrinha na que está construindo, e
"Prontos: n/5" embaixo); cards do baralho
no rodapé direito com custo, tempo e quantidade viva em campo
(xN), poderes ao lado; minimapa no rodapé esquerdo com o tempo da
partida e barrinha azul/vermelha proporcional à vida das
fortalezas acima dele. Alertas, pausa e controles iguais.

## Obstáculos sólidos (15/12/2026)

Unidade terrestre não atravessa mais modelo 3D: decorações grandes
(árvore e pinheiro pelo tronco, pedra, cacto, osso, cristal, ruína,
tronco caído, antena e modelos exclusivos do mapa) e as bases
(central e casinhas, inclusive portais do Onda) bloqueiam tropas,
creeps, guardas e a nave pousada — elas deslizam/contornam ao
redor. Nave voando passa por cima. Arbusto, cogumelo, flor, lagoa,
craterinha e poço de lava continuam atravessáveis de propósito
(são baixos/rasos). O raio de bloqueio da base é menor que o
alcance de ataque mais curto e que o raio de cura/evolução, então
atacar, capturar, curar e evoluir continuam funcionando. Grupo de
cenário manual montado na cena não entra no registro (só decoração
gerada e bases). Rampas/pontes ficam para depois, como o Edlu
pediu — o relevo não foi mexido.

## Lista de sugestões aplicada (15/12/2026)

- HUD de batalha com menos texto: rodapé virou uma linha curta
  (ordem atual + 4 ações); explicação completa continua na pausa
  e no Como Jogar. Avisos de preparo/prontos encurtados.
- Alerta de ataque compacto no canto direito, semitransparente,
  com distância e barrinha de vida; som, seta de borda e pulso
  no minimapa continuam.
- "Casinha" virou "Posto Avançado" em todos os textos visíveis
  (nomes internos de código/arquivo, ex.: Base_Casinha, ficam).
- Pós-processamento URP por código (PosProcessamentoOrbit.cs):
  bloom leve só nos brilhos fortes + saturação/contraste suaves.
  Baixa = sem bloom; Média/Alta = bloom leve; reduzir clarões
  amortece. Interface não é afetada.
- Prompts híbridos: o jogo detecta o último dispositivo usado
  (controle x teclado/mouse) e troca os textos de botão nas
  dicas do HUD e dos menus principais.
- Tropas embarcadas: só um contador discreto "EMBARCADAS n/5"
  abaixo do cartão do jogador (a fileira de quadrados foi
  removida a pedido do Edlu).
- Feixe de luz ao embarcar (ciano, subindo) e desembarcar
  (verde, descendo), usando o pool de partículas.

## Sistema de patentes (15/12/2026)

25 patentes, como na imagem do Edlu: 5 categorias (Recruta, Elite,
Tenente, Capitão, General), cada uma com níveis 1 a 5. Sobe pelo XP
acumulado que já existia (`Orbit_Prog_XP`: +10 por posto dominado,
+100 por vitória, +30 por derrota) — save intacto, ninguém perde XP.
XP acumulado que cada patente pede:

| Categoria | Nv. 1 | Nv. 2 | Nv. 3 | Nv. 4 | Nv. 5 |
|---|---|---|---|---|---|
| Recruta | 0 | 50 | 120 | 220 | 350 |
| Elite | 520 | 730 | 990 | 1300 | 1670 |
| Tenente | 2100 | 2600 | 3180 | 3850 | 4620 |
| Capitão | 5500 | 6500 | 7650 | 8950 | 10400 |
| General | 12000 | 13800 | 15800 | 18000 | 20500 |

Ícone pequeno + nome (ex.: "Elite Nv. 3") na cápsula do lobby (a
cápsula ao lado virou XP acumulado), no cartão do jogador na
batalha e na tela Progresso, que também mostra a barra até a
próxima patente e a grade das 25 (alcançadas acesas, atual com
borda ciano, futuras apagadas).

Ícones (opcionais): PNGs em `Modelos3D/Patentes/` com nome
`Patente_<Categoria>_<nivel>.png`, categoria sem acento:
`Patente_Recruta_1` … `Patente_Recruta_5`, `Patente_Elite_1` …,
`Patente_Tenente_1` …, `Patente_Capitao_1` …, `Patente_General_1`
… `Patente_General_5`. Sem o arquivo, vale o ícone/símbolo atual
(fallback), sem erro. Depois de extrair os ícones, reiniciar o
jogo para aparecerem (a ausência fica em cache). Para mudar o
ritmo de subida, mexer só na tabela `XpNecessarioPatentes` em
`Assets/ProgressoOrbit.cs`.

## Lobby limpo, logo menor e qualidade (2026-12-15)
- Rodapé de dica de controles removido do lobby (sem nada embaixo;
  prompts da partida intactos).
- Logo do topo do lobby ~22% menor.
- Qualidade por código: imagens carregadas com filtragem trilinear
  + anisotrópica; Média/Alta ganham anisotrópica forçada, LOD mais
  longe, textura em resolução cheia, sombras suaves e escala de
  render 1,1 (Média) / 1,25 (Alta). Baixa intacta (Xbox nasce Baixa).

## Tela de modos nova (2026-12-15)
- Estilo da referencia do Edlu: placa central "MODOS DE JOGO" com
  "ORBIT DOMINION" pequeno acima, 3 cards de vidro escuro com
  moldura ciano e cantoneiras, arte no topo, nome, subtitulo,
  descricao, "Dificuldade:" com estrelas (Livre 2, Labirinto 3,
  Onda 5) e botao dentro do card.
- Prompts dentro dos botoes: "[A] SELECIONAR" / "[Enter] SELECIONAR"
  e "[B] VOLTAR" / "[ESC] VOLTAR" (trocam pelo ultimo dispositivo).
  Sem linha de instrucoes solta e sem a barra de informacoes do topo
  nessa tela; VOLTAR embaixo, centralizado. Fundo do hangar
  escurecido atras dos cards. Atalho da Bolsa discreto no canto
  superior direito.

## Lobby novo + nomes dos modos (2026-12-15)
- Modos renomeados nos textos visíveis: LIVRE, CAMPANHA (antes
  Labirinto) e SOBREVIVÊNCIA (antes Onda). Lógica e save intactos
  (chaves internas continuam as mesmas). "Onda/ondas" continua
  valendo para as hordas dentro da Sobrevivência.
- Tela de modos sem o botão "Trocar Personagem / Skin na Bolsa"
  do canto (troca continua na Bolsa e nas telas de preparo).
- Lobby no estilo da referência: barra superior escura com logo
  pequena, navegação no topo (INÍCIO, BOLSA, LOJA, PROGRESSO,
  CONQUISTAS; OPÇÕES/COMO JOGAR como ícones à direita), patente
  com ícone+nome+barrinha de XP, moedas e conquistas; nave
  equipada grande à direita sobre a plataforma; cartão embaixo à
  esquerda com personagem, skin, classe, barras
  VELOCIDADE/ESCUDO/POTÊNCIA (valores reais do personagem) e
  PERSONALIZAR NA BOLSA; JOGAR grande embaixo à direita com
  "PARTIDA RÁPIDA", levando à tela de modos. Foco só no item
  focado, sem destaque permanente. Fundo continua o
  Fundo_Lobby.jpg que o Edlu extrai em Modelos3D/Lobby/.

## Abas deslizantes da barra superior (2026-12-16)
- INÍCIO, BOLSA, LOJA, PROGRESSO e CONQUISTAS viraram abas com a
  barra superior fixa nas 5: passar o mouse sobre o item (trava
  curta de ~0,12 s), clicar ou apertar LB/RB no controle desliza
  o conteúdo para o lado (~0,35 s, direção conforme o lado; nas
  pontas gira circular: CONQUISTAS -> INÍCIO continua deslizando
  para a esquerda). [B]/VOLTAR/X voltam deslizando para o INÍCIO
  e PERSONALIZAR NA BOLSA desliza para a Bolsa.
- Durante o deslize nenhum botão responde; ao chegar, o foco da
  aba nova nasce resetado (grade no primeiro item, rolagem no
  topo) e o D-pad navega dentro da aba. "Reduzir tremida" ligado
  troca direto, sem deslize.
- LB/RB agora são das abas do topo: a categoria interna da
  Bolsa/Loja (Personagem/Soldados/Skins) troca no [Y] do controle
  ou [Q/E] do teclado. OPÇÕES/COMO JOGAR (ícones) e JOGAR (modos)
  continuam abrindo suas telas sem deslizar. O fundo do hangar e
  a barra ficam parados; quem arrasta é o conteúdo.
