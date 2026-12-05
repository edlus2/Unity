# Kit Vale Espelhado — mapas com modelos 3D

Kit pronto para o jogo Unity do Edlu (edlus2/Unity), para trocar as formas geométricas do Vale Espelhado por modelos 3D, sem quebrar os scripts que já existem.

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

1. Copie todos os arquivos deste kit para `Assets/Modelos3D/` no projeto do Edlu (o Unity gera os `.meta` ao importar).
2. Para cada obstáculo, crie um Prefab arrastando o `.obj` para a cena e depois para a pasta de Prefabs. O `GameManager` já prevê isso: se `prefabsObjetosCenario` tiver itens, ele instancia o modelo e só usa a primitiva como fallback. Hoje esse campo está vazio, por isso só aparecem cubos, esferas e cilindros.
3. No `GameManager`, na cena `SampleScene`, arraste os 5 prefabs de obstáculo para o campo `prefabsObjetosCenario`. O código já adiciona `BoxCollider` se faltar e limpa os obstáculos ao reiniciar.
4. Não mude o nome do chão (`Plane`) nem o tamanho da arena (50×50 na cena). O `GameManager` procura o `Plane` por nome.

## Como trocar a nave e o personagem

1. Em `SampleScene`, coloque a nave alienígena como filha de `Lider_Jogador` e arraste-a no campo `modeloNaveZumbi` do `LiderController` (linha 16). Comece com escala ~0,6, porque a nave tem ~5 unidades de largura.
2. Coloque o AirMech como filho de `Lider_Jogador` e arraste-o no campo `modeloCorpoTerrestre` (linha 17). Comece com escala ~1,0.
3. Mantenha a esfera antiga desativada como fallback até o teste passar.
4. O script já liga e desliga esses filhos conforme `estaVoando`. Atenção: hoje ele só mostra a nave se o líder for zumbi (`ehZumbi`). Para o jogador ET, é preciso generalizar `AtualizarVisibilidadeVisualNave()` para mostrar a nave quando estiver voando, sem depender só de `ehZumbi`.
5. O `SphereCollider` e o `Rigidbody` ficam no objeto raiz `Lider_Jogador`, não no modelo importado. Trocar a malha não quebra a lógica, desde que isso seja mantido.
6. Teste: inicie a Batalha Livre, aperte Espaço e confirme que vira disco no ar e mech no chão, e que o tiro continua saindo.

## O que este kit NÃO muda

- Não muda a tecla de transformação (hoje é Espaço no Unity; F é pegar/soltar tropa) nem a regra de captura (hoje é destruir a base até a vida zerar; no protótipo é parado 5 segundos). Essas duas decisões ainda são do Edlu.
- Não muda `GameManager`, `BaseController` nem `LiderController`. Só adiciona modelos e o passo de ligar os campos na cena.
- Não inclui `ProjectSettings/` nem `Packages/`. O repositório ainda só tem `Assets/`, então o clone sozinho não abre como projeto no Unity — isso continua no checklist P0 do diagnóstico.

## Teste rápido

1. Importe os 5 obstáculos e ligue-os em `prefabsObjetosCenario`.
2. Inicie 3 partidas de Batalha Livre e confirme que os obstáculos aparecem, têm colisão e somem ao voltar ao lobby (não duplicam).
3. Troque a nave e o mech, jogue uma partida e confirme que a captura de base e a vitória/derrota continuam funcionando.
