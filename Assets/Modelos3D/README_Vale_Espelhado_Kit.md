# Kit Vale Espelhado — mapas com modelos 3D

Kit pronto para o jogo Unity do Edlu (edlus2/Unity), para trocar as formas geométricas do Vale Espelhado por modelos 3D, sem quebrar os scripts que já existem.

## Ligação automática (novo — não precisa arrastar nada no Inspector)

Os scripts já foram alterados para ligar o kit sozinhos:

- `GameManager.cs` — em `Awake()`, se `prefabsObjetosCenario` estiver vazio, ele carrega os 5 obstáculos de `Assets/Resources/ValeEspelhado/` (`CarregarObstaculosDoKit()`). Se o kit não estiver lá, o mapa continua com as formas geométricas de antes.
- `LiderController.cs` — em `Start()`, se os campos de nave/mech estiverem vazios, ele instancia a nave alienígena e o AirMech de `Assets/Resources/ValeEspelhado/` como filhos do `Lider_Jogador` (`CarregarVisuaisDoKit()`). A nave agora aparece para qualquer líder quando estiver voando, não só para o zumbi. A esfera antiga continua como fallback se o kit não estiver importado, e o `SphereCollider` e o `Rigidbody` ficam no objeto raiz, não no modelo.
- A cópia em `Assets/Resources/ValeEspelhado/` é a que o jogo carrega em tempo de execução. A cópia em `Assets/Modelos3D/` é a fonte para editar. Se trocar um modelo, troque nas duas pastas.
- A textura `AlienAbductionShip_Color.jpg` ainda não está no repositório (o envio pelo GitHub só aceita texto). Copie ela para as duas pastas pelo GitHub Desktop ou pelo site, para a nave ficar com as cores certas.

## O que vem neste kit

### Obstáculos novos (5 modelos low-poly, Y up, origem no chão)
| Arquivo | O que é | Vértices / faces |
|---|---|---|
| `Pedra_Grande.obj` | Pedra grande irregular | 204 / 400 |
| `Pinheiro.obj` | Pinheiro com tronco e 3 copas | 46 / 76 |
| `Ruina_Pilar.obj` | Pilar de ruína quebrado, com base | 32 / 48 |
| `Cristal.obj` | Cristal ciano com 3 pontas | 18 / 24 |
| `Barricada.obj` | Barricada de madeira e metal | 56 / 84 |

Cada um vem com seu `.mtl` com as cores. Todos validados: contam os vértices e as faces acima.

### Nave e personagem (já prontos, reunidos aqui)
| Arquivo | O que é | Uso no jogo |
|---|---|---|
| `AlienAbductionShip.obj` + `.mtl` + `AlienAbductionShip_Color.jpg` | Nave alienígena de abdução, disco ciano e cinza escuro, 6.532 vértices, 5.063 faces, ~5,07 de largura | Modo Nave do jogador |
| `AirMech.obj` + `.mtl` | AirMech low-poly, 1.502 vértices, 2.888 faces, ~2,4 de altura | Modo Mech do jogador, no chão |
| `ET_Alien.obj` + `.mtl` | ET low-poly, 1.552 vértices, 3.048 faces, ~2 de altura | Piloto dentro da cúpula, ou líder alternativo |

## Como importar no Unity

1. Puxe as mudanças do GitHub no projeto do Edlu (o Unity gera os `.meta` ao importar).
2. Não precisa mais arrastar os obstáculos no Inspector: o `GameManager` carrega os 5 modelos de `Assets/Resources/ValeEspelhado/` sozinho. Se quiser ligar à mão, o campo `prefabsObjetosCenario` continua valendo e tem prioridade.
3. Não precisa mais arrastar a nave e o mech no Inspector: o `LiderController` instancia os dois sozinho. Se quiser ligar à mão, os campos `modeloNave` / `modeloMech` (ou os antigos `modeloNaveZumbi` / `modeloCorpoTerrestre`) continuam valendo e têm prioridade.
4. Não mude o nome do chão (`Plane`) nem o tamanho da arena (50×50 na cena). O `GameManager` procura o `Plane` por nome.

## Como trocar a nave e o personagem

A troca agora é automática: voando aparece a nave alienígena (escala ~0,6, porque ela tem ~5 unidades de largura), no chão aparece o AirMech (escala ~1,0). O `SphereCollider` e o `Rigidbody` ficam no objeto raiz `Lider_Jogador`, não no modelo importado.
Teste: inicie a Batalha Livre, aperte Espaço e confirme que vira disco no ar e mech no chão, e que o tiro continua saindo.

## O que este kit NÃO muda

- Não muda a tecla de transformação (hoje é Espaço no Unity; F é pegar/soltar tropa) nem a regra de captura (hoje é destruir a base até a vida zerar; no protótipo é parado 5 segundos). Essas duas decisões ainda são do Edlu.
- Muda `GameManager.cs` e `LiderController.cs` só para ligar o kit automaticamente, com fallback para o comportamento antigo. Não muda `BaseController`, nem as regras do jogo.
- Não inclui `ProjectSettings/` nem `Packages/`. O repositório ainda só tem `Assets/`, então o clone sozinho não abre como projeto no Unity — isso continua no checklist P0 do diagnóstico.

## Teste rápido

1. Importe os 5 obstáculos e ligue-os em `prefabsObjetosCenario`.
2. Inicie 3 partidas de Batalha Livre e confirme que os obstáculos aparecem, têm colisão e somem ao voltar ao lobby (não duplicam).
3. Troque a nave e o mech, jogue uma partida e confirme que a captura de base e a vitória/derrota continuam funcionando.
