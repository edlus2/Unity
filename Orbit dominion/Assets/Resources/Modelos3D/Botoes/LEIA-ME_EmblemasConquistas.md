# Emblemas das conquistas

Extrair o ZIP `OrbitDominion_EmblemasConquistas.zip` **dentro da pasta
`Orbit dominion`** (a raiz do ZIP já é `Assets/...`). Depois de extrair,
reiniciar o jogo/Unity para os emblemas aparecerem (a ausência fica em
cache). Não precisa arrastar nada no Inspector.

## O que tem aqui (120 PNGs individuais, 256×256, fundo transparente)

- `Conquista_<família>_<1-5>.png` — 20 famílias × nível 1 a 5 (100).
  Os losangos embaixo do ícone são o nível (cheios = nível atual da
  família, como aparece no card "Nv. X/5").
  Famílias: derrotar_bases, vitorias, sequencia_vitorias,
  vitorias_livre, campanha_fases, campanha_distintas,
  sobrevivencia_onda, sobrevivencia_vitorias, bases_neutras,
  bases_inimigas, bases_centrais, tropas_criadas,
  inimigos_derrotados, guardas_neutros, nave_inimiga,
  poderes_usados, cura_medico, bases_evoluidas, moedas_ganhas,
  colecionador.
- `Conquista_<id antigo>.png` — os 20 emblemas das conquistas antigas
  (primeira_vitoria, veterano, imparavel, dominador,
  senhor_das_bases, explorador_labirinto, mestre_labirinto,
  sobrevivente, muralha_viva, batalha_livre_5, magnata,
  colecionador, primeira_tropa, exercito, poder_total,
  anjo_da_guarda, fortaleza, cacador, ultima_onda, lenda_campanha).
  Servem de reserva (`idEmblema`) e completam os 8 que faltavam.

Os emblemas são branco/cinza de propósito: o jogo tinge dourado
(família concluída) ou ciano claro (em progresso), igual ao kit atual.

## Como o código procura (HUDXbox.ObterEmblemaConquista)

1. `Conquista_<família>_<NivelAtual>` (ex.: `Conquista_vitorias_3`)
2. `Conquista_<idEmblema>` (emblema antigo da família)
3. Sem PNG: ícone genérico `Icone_Conquista` do kit / estrela.

Vale na tela CONQUISTAS e nas "próximas conquistas" do Progresso.
Família nova no ProgressoOrbit: basta o PNG
`Conquista_<id da família>_<1-5>.png` nesta pasta, sem mexer no código.
