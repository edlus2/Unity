# Interface — kit de imagens (Lote 14, vale o zip mais recente)

Extraia o zip do kit **dentro de `Quest for Her/`** para os PNGs caírem
nesta pasta (`Assets/Resources/Interface/`), com os nomes exatos abaixo.
O código lê cada imagem por `Resources.Load("Interface/<nome>")` (sem
`.png` no código). **Sem o PNG, o jogo desenha o equivalente por
código** — nada quebra e o layout não muda. Depois de extrair, é só dar
Play de novo (o cache de imagens limpa a cada Play).

| Arquivo | Onde aparece | Formato sugerido |
|---|---|---|
| `PainelMadeira.png` | Fundo dos painéis de madeira (status, objetivo, Ações de Turno, placas do mapa do alto) | Retangular, estica para o painel; madeira com moldura dourada |
| `BotaoAcao.png` | Fundo dos botões (Ações de Turno, GIRAR ROLETA e demais botões) | Retangular; o texto e o ícone são desenhados por cima pelo código |
| `BotaoBolsa.png` | Botão BOLSA no canto esquerdo de baixo | Botão largo com ícone de mochila, **sem texto** (o código escreve BOLSA) |
| `BotaoMapa.png` | Botão VER MAPA no canto direito de baixo | Botão largo com ícone de mapa/pergaminho, **sem texto** (o código escreve VER MAPA) |
| `MolduraRoleta.png` | Moldura ornamental em volta da roleta, centro de baixo | **Fundo transparente e centro vazado** (a roleta 3D aparece no meio); engrenagens/ornamentos nas bordas |
| `IconeCasaBatalha.png` | Casa de batalha (mapa 3D e mapa do alto) | Quadrado, fundo transparente, espadas cruzadas |
| `IconeCasaBau.png` | Casa de baú | Quadrado, fundo transparente, baú de tesouro |
| `IconeCasaNeutra.png` | Casa neutra (viajante) | Quadrado, fundo transparente |
| `IconeCasaEvento.png` | Casa de evento/sorte | Quadrado, fundo transparente, estrela |
| `IconeCasaLoja.png` | Entrada do vilarejo | Quadrado, fundo transparente, casinha/loja |
| `IconeCasaArena.png` | Casa de arena | Quadrado, fundo transparente |
| `IconeCasaChefe.png` | Casa de subchefe e do chefe final | Quadrado, fundo transparente, coroa/caveira |
| `IconePortaoTrancado.png` | Cadeado dos portões de região trancados (3D, mapa do alto e placa) | Quadrado, fundo transparente, cadeado dourado |
| `CartaoEvento.png` | Cartão do evento da semana no topo direito | Retangular claro (pergaminho); o texto do evento vai por cima |
| `BotaoEquipar.png` | Botão EQUIPAR da Bolsa | Largo verde/dourado, **sem texto** (o código escreve EQUIPAR) |
| `BotaoAbaAtiva.png` | Aba, slot e linha selecionada da Bolsa | Largo âmbar/dourado, sem texto |
| `BotaoAcaoFoco.png` | Botão com foco do controle | Madeira clara com aro dourado aceso, sem texto |
| `PergaminhoBolsa.png` | Fundo do detalhe da peça na Bolsa nova (direita) | Quadrado 768, pergaminho claro com borda ornamental, **sem texto** (zip QuestForHer_Bolsa.zip) |
| `MolduraCirculoEquip.png` | Aro dos 3 círculos Arma/Escudo/Roupa da prévia da Bolsa | Quadrado 512, **fundo e centro transparentes**, aro dourado (zip QuestForHer_Bolsa.zip) |
| `MolduraPrevia.png` | (Legado) moldura antiga da prévia; a Bolsa nova não usa mais | Pode ficar na pasta, sem efeito |
| `IconeArma.png` | Slot Armas da Bolsa | Quadrado, espada em ficha de madeira/dourado |
| `IconeEscudo.png` | Slot Escudos da Bolsa | Quadrado, escudo com coração |
| `IconeRoupa.png` | Slot Roupas da Bolsa | Quadrado, capa vermelha + ombreira |
| `RetratoPai.png` | Retrato do Pai no círculo do HUD (e batalha/Bolsa/mapa) | Quadrado 1024, cantos transparentes, sem texto |
| `RetratoMae.png` | Retrato da Mãe no círculo do HUD (e batalha/Bolsa/mapa) | Quadrado 1024, cantos transparentes, sem texto |

São 25 imagens em uso (sem o IconeCajado, aposentado no Lote 14 junto com o cajado; + PergaminhoBolsa e MolduraCirculoEquip no zip QuestForHer_Bolsa.zip, extrair dentro de `Quest for Her/`). Os ícones das 30 peças ficam em `Equipamentos/<modelo>.png` (zip de ícones; os Cajado_*.png antigos podem ser apagados). Os IconeCasa*.png não são mais usados desde o Lote 12. Nome diferente do da tabela = o jogo ignora e usa o
desenho por código, então confira o nome exato (maiúsculas incluídas)
antes de subir pelo GitHub Desktop.
