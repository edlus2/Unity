# Decoracoes — marcos trocáveis (Lote 5) e baú das casas (Lote 12)

Coloque aqui os FBX dos marcos com o nome exato abaixo. Com o
arquivo no lugar, o jogo usa o modelo 3D no mapa; sem ele, usa o
provisório por código. Tamanho e origem são normalizados pelo
código (altura alvo indicada), modelo de frente (+Z), base no chão.

## Baú das casas de baú (Lote 12, pedido de 24/12)

A estrada ficou sem ícone nenhum sobre as casas (só o ponto liso).
Quando gerar o modelo 3D do baú, coloque com este nome exato:

| Arquivo | Onde aparece | Altura alvo |
|---|---|---|
| `Bau.fbx` | Ao lado do ponto de cada casa de baú (53 casas), fora do leito da estrada, de frente para a casa | 1,15 m |

- Caminho completo: `Assets/Resources/Modelos3D/Decoracoes/Bau.fbx`
  (sem acento, B maiúsculo — é o nome que o código procura).
- Frente do baú (a tampa/fechadura) virada para +Z no modelo;
  o código gira cada baú para olhar para a casa dele.
- Base no chão; altura e origem são normalizados pelo código
  (1,15 m de altura, largura proporcional — gere um baú mais
  largo que alto, como baú de tesouro comum).
- Sem o arquivo, não aparece nada no lugar: nem ícone, nem
  provisório. Com o arquivo, entra sozinho no próximo Play,
  sem mexer em código e sem bloquear a estrada (sem collider).
- Só o baú tem esse encaixe por enquanto. Loja/arena/chefe não
  ganharam modelo sobre a casa para a estrada não voltar a
  revelar o tipo sem você pedir (arena e chefe já têm os marcos
  grandes atrás da casa).

| Arquivo | Onde aparece | Altura alvo |
|---|---|---|
| `Marco_CasaHeroi.fbx` | Casa do herói atrás do ponto inicial | 9 m |
| `Marco_CasteloLava.fbx` | Atrás do chefe do Vulcão | 15 m |
| `Marco_TemploEsfinge.fbx` | Atrás do chefe do Deserto | 13 m |
| `Marco_FarolFortaleza.fbx` | Atrás do chefe das Ilhas | 16 m |
| `Marco_ArvoreSagrada.fbx` | Atrás do chefe da Floresta | 17 m |
| `Marco_PalacioGelo.fbx` | Atrás do chefe do Gelo | 16 m |
| `Portao_Regiao.fbx` | Portão na entrada de cada região (o mesmo modelo nas 5; a grade e o cadeado por código abrem/fecham na frente) | 9,5 m |

O Portão das 5 Chaves continua em `Vilarejo/Portao_CincoChaves.fbx`
(agora no lugar certo, atrás da porta que desce ao abrir).
