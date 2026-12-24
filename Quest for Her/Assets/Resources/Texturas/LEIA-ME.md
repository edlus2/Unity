<<<<<<< HEAD
# Texturas pintadas — Quest for Her (Lote 13, vale este zip)

Extrair o `QuestForHer_Texturas.zip` **dentro da pasta `Quest for Her`**
(igual ao Orbit Dominion): os PNGs caem em `Assets/Resources/Texturas/`.
Vale só o kit mais recente: extrair por cima substitui os PNGs antigos
(mesmos nomes). Depois é **Push** no GitHub Desktop. Sem extrair, o jogo
continua funcionando com a textura gerada por código (fallback do
`TexturasQuest.cs`, também atualizado no Lote 13) — só fica menos bonito.

Lote 13 (foto-alvo do Edlu, "melhore um pouco"): estrada de terra bege
arenosa com meio-fio de pedra cinza segmentado dos dois lados (pedra
com junta escura, sem faixa branca/acostamento), sulco de roda bem mais
fraco (o forte lia madeira), pedras chatas no leito; estrada de pedra
ganhou o mesmo meio-fio, mais fundo; grama do vilarejo amarelada de
sol, menos verde-limão, flores só em canteirinhos (sem confete). As
outras 11 texturas são as mesmas do Lote 12. Todas tileáveis (sem
emenda no eixo que repete; estrada repete ao longo), sem texto dentro
da imagem. No Console, cada textura do kit que entrar aparece como
`[Quest for Her] Textura do kit: <nome>` — se não aparecer, o zip não
foi extraído no lugar certo.
=======
# Texturas pintadas — Quest for Her (Lote 7)

Extrair o `QuestForHer_Texturas.zip` **dentro da pasta `Quest for Her`**
(igual ao Orbit Dominion): os PNGs caem em `Assets/Resources/Texturas/`.
Sem extrair, o jogo continua funcionando com a textura gerada por código
(fallback do `TexturasQuest.cs`) — só fica menos bonito.

Todas são tileáveis (sem emenda), sem texto dentro da imagem. No Console,
cada textura do kit que entrar aparece como `[Quest for Her] Textura do
kit: <nome>` — se não aparecer, o zip não foi extraído no lugar certo.
>>>>>>> cc3f4c1193ec04448adea36f7033b99e68852efb

| Arquivo | Onde aparece |
|---|---|
| `Chao_Vilarejo.png` | Grama do vilarejo e do centro do mapa |
| `Chao_Floresta.png` | Chão da Floresta Anciã |
| `Chao_Deserto.png` | Areia do Deserto |
| `Chao_Ilhas.png` | Areia clara das Ilhas da Tempestade |
| `Chao_Vulcao.png` | Basalto com veios de lava do Vulcão |
| `Lava_Emissivo.png` | Brilho dos veios de lava (par do Chao_Vulcao) |
| `Chao_Gelo.png` | Neve/gelo do Reino de Gelo |
| `Chao_Sombras.png` | Chão roxo rachado do Reino das Sombras |
| `Sombras_Emissivo.png` | Brilho violeta das rachaduras (par do Chao_Sombras) |
| `Agua_Rio.png` | Rio, mar das ilhas, oásis e lagos |
<<<<<<< HEAD
| `Estrada_Terra.png` | Estrada de terra bege com meio-fio de pedra (vilarejo, deserto, floresta) |
| `Estrada_Pedra.png` | Estrada de placas de pedra com meio-fio (vulcão, gelo, sombras) |
=======
| `Estrada_Terra.png` | Estrada de terra com borda de pedra (vilarejo, deserto, floresta) |
| `Estrada_Pedra.png` | Estrada de paralelepípedo (vulcão, gelo, sombras) |
>>>>>>> cc3f4c1193ec04448adea36f7033b99e68852efb
| `Madeira_Ponte.png` | Tábuas das pontes |
| `Calcamento_Praca.png` | Calçamento da praça e da junção das casas |

Tamanhos: chão/água 1024×1024; estrada/ponte/praça/emissivos 512×512.
Para trocar uma textura depois, é só substituir o PNG pelo mesmo nome —
o código não muda.
