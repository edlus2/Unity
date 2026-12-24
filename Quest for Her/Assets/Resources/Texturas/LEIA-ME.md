# Texturas pintadas — Quest for Her (correção da estrada, vale este zip)

Extrair o `QuestForHer_Texturas.zip` **dentro da pasta `Quest for Her`**
(igual ao Orbit Dominion): os PNGs caem em `Assets/Resources/Texturas/`.
Sem extrair, o jogo continua funcionando com a textura gerada por código
(fallback do `TexturasQuest.cs`) — só fica menos bonito.

Todas são tileáveis (sem emenda), sem texto dentro da imagem. No Console,
cada textura do kit que entrar aparece como `[Quest for Her] Textura do
kit: <nome>` — se não aparecer, o zip não foi extraído no lugar certo.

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
| `Estrada_Terra.png` | Estrada de terra com borda de pedra (vilarejo, deserto, floresta) |
| `Estrada_Pedra.png` | Estrada de paralelepípedo (vulcão, gelo, sombras) |
| `Madeira_Ponte.png` | Tábuas das pontes |
| `Calcamento_Praca.png` | Calçamento da praça do vilarejo interno |

Tamanhos: chão/água 1024×1024; estrada/ponte/praça/emissivos 512×512.
Para trocar uma textura depois, é só substituir o PNG pelo mesmo nome —
o código não muda.
