# Orbit Dominion — LEIA-ME das melhorias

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

## Limpeza pendente (só você, pelo GitHub Desktop)

O envio de texto não apaga arquivos do repositório. Quando puder, apague:

- `Assets/_Recovery/0.unity` (resto de recuperação do Unity)
- `Assets/TutorialInfo/` (template)
- `Assets/Painel_Menu_Principal.prefab` e o objeto dele na cena
  (menu antigo sem ações — confira antes se nada aponta para ele)

E as texturas gigantes/duplicadas (≈156 MB) vale comprimir no seu PC —
é o que mais pesa no repositório.
