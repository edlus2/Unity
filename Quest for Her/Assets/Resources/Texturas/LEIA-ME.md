# Texturas pintadas — Quest for Her (Lote 12, vale este zip)

Extrair o `QuestForHer_Texturas.zip` **dentro da pasta `Quest for Her`**
(igual ao Orbit Dominion): os PNGs caem em `Assets/Resources/Texturas/`.
Vale só o kit mais recente: extrair por cima substitui os PNGs antigos
(mesmos nomes). Depois é **Push** no GitHub Desktop. Sem extrair, o jogo
continua funcionando com a textura gerada por código (fallback do
`TexturasQuest.cs`, também melhorado no Lote 12) — só fica menos bonito.

Lote 12 (pedido do Edlu: "melhorar textura do mapa ainda podemos
melhorar mais que isso"): cada chão ganhou três escalas de detalhe —
mancha grande de sol/sombra, variação média e detalhe fino agrupado
(flores/pedrinhas/folhas em grupinhos, não confete espalhado) — para a
repetição não ficar óbvia. Grama do vilarejo mais funda e menos
verde-limão, com tufos em leque; floresta com serapilheira e musgo;
deserto e ilhas com duna modulada (a listra aparece e some), ripple
fino e pedras/conchas agrupadas; vulcão e sombras em placas de pedra
com lava/roxo só em parte das juntas (sem o veio neon em tudo); gelo
em placas grandes com menos branco estourado; água turquesa mais
funda, sem o azul neon; estrada de terra com sulcos de roda
ondulados, pedrinhas agrupadas, tufinhos no centro/borda e pedras de
borda maiores e irregulares — sem faixa branca/acostamento; estrada
de pedra e calçamento em placas irregulares com junta de terra;
ponte com veios ondulados e tom variado por tábua. Todas tileáveis
(sem emenda no eixo que repete; estrada/ponte repetem ao longo),
sem texto dentro da imagem. No Console, cada textura do kit que
entrar aparece como `[Quest for Her] Textura do kit: <nome>` — se não
aparecer, o zip não foi extraído no lugar certo.

| Arquivo | Onde aparece |
|---|---|
| `Chao_Vilarejo.png` | Grama do vilarejo e do centro do mapa |
| `Chao_Floresta.png` | Chão da Floresta Anciã |
| `Chao_Deserto.png` | Areia do Deserto |
| `Chao_Ilhas.png` | Areia clara das Ilhas da Tempestade |
| `Chao_Vulcao.png` | Basalto em placas com lava nas juntas do Vulcão |
| `Lava_Emissivo.png` | Brilho das juntas de lava (par do Chao_Vulcao) |
| `Chao_Gelo.png` | Placas de gelo/neve do Reino de Gelo |
| `Chao_Sombras.png` | Placas roxas rachadas do Reino das Sombras |
| `Sombras_Emissivo.png` | Brilho violeta das juntas (par do Chao_Sombras) |
| `Agua_Rio.png` | Rio, mar das ilhas, oásis e lagos |
| `Estrada_Terra.png` | Estrada de terra com borda de pedra (vilarejo, deserto, floresta) |
| `Estrada_Pedra.png` | Estrada de placas de pedra (vulcão, gelo, sombras) |
| `Madeira_Ponte.png` | Tábuas das pontes |
| `Calcamento_Praca.png` | Calçamento da praça do vilarejo interno |

Tamanhos: chão/água 1024×1024; estrada/ponte/praça/emissivos 512×512.
Para trocar uma textura depois, é só substituir o PNG pelo mesmo nome —
o código não muda.
