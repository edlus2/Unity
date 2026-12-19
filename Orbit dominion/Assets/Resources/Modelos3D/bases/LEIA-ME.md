# Bases

Modelos 3D das bases do Orbit Dominion.

## Nome dos arquivos

- Base central atual (vale para os dois lados e como reserva):
  `Base_Central.fbx`
- Posto Avançado neutro capturável: `Base_Casinha.fbx`
  (o nome do arquivo continua "Casinha"; na tela aparece
  "Posto Avançado").
- Base própria de cada personagem:
  `Base_<número>_<Nome>.fbx` — o número é o do personagem
  (0 a 9), igual ao da nave (`Nave_<número>_<Nome>.fbx`) e ao
  robô de chão (`Chao_<número>_<Nome>.fbx`).
  Exemplo: `Base_0_VanguardaEstelar.fbx` (personagem 0).

## Como o jogo usa

A base central DO JOGADOR usa a base do personagem equipado
(`Base_<número>_<Nome>.fbx`) se o arquivo existir nesta pasta.
Sem o arquivo, continua a `Base_Central.fbx` de sempre.
A base central do inimigo e os Postos Avançados não mudam:
inimigo usa `Base_Central.fbx` e posto usa `Base_Casinha.fbx`.

A frente da base (entrada) deve apontar para +Z no arquivo:
o jogo gira a base sozinho para encarar a base adversária.
O código normaliza o tamanho (pegada de 7 m na base do
personagem), então não precisa se preocupar com a escala
da exportação. Assentar o modelo no zero (pés no chão).

## Textura

A textura de cor vai em `../Texturas/` com o mesmo nome +
`_Color.jpg`. Exemplos: `Texturas/Base_Central_Color.jpg`,
`Texturas/Base_Casinha_Color.jpg` e
`Texturas/Base_0_VanguardaEstelar_Color.jpg`.

Detalhe azul preso na textura (sem material separado chamado
`FactionColor`) não troca de cor limpo: na base do jogador
fica certo, que é onde a base do personagem aparece.
