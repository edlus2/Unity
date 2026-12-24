# Interface — kit de imagens (Lote 6)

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

São 14 imagens. Nome diferente do da tabela = o jogo ignora e usa o
desenho por código, então confira o nome exato (maiúsculas incluídas)
antes de subir pelo GitHub Desktop.
