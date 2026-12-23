# Orbit Dominion — Imagens de Especial (20)

Geradas em 23/12/2026 a partir do catálogo real de líderes
(`Assets/PerfilManager.cs`, ids 0–9). Como ainda não existia
`orbit-dominion-disparos/LEIA-ME-disparos.md`, os especiais foram
definidos por tema do personagem: **_1 = especial de ataque
temático** e **_2 = Poder 2 já descrito no catálogo**
(`descricaoPoder2`). São artes de poder (ícone quadrado, sem texto
dentro, fundo escuro vidro + moldura ciano padrão do jogo, margem
segura sem corte); o código segue tabela própria.

## Onde extrair

Extrair `OrbitDominion_Especiais.zip` **dentro da pasta
`Orbit dominion`** (a raiz do projeto Unity). O zip já traz a
estrutura:

```
Assets/Resources/Modelos3D/Especiais/Especial_<id>_<Nome>_1.png
Assets/Resources/Modelos3D/Especiais/Especial_<id>_<Nome>_2.png
Assets/Resources/Modelos3D/Especiais/LEIA-ME-especiais.md
```

Caminho destino no Unity: `Assets/Resources/Modelos3D/Especiais/`
(carregável via `Resources.Load<Sprite>("Modelos3D/Especiais/Especial_0_VanguardaEstelar_1")` etc.).

## Tabela personagem → especiais

| id | Personagem | _1 (ataque) | _2 (Poder 2 do catálogo) |
|---|---|---|---|
| 0 | Vanguarda Estelar | Salva Estelar (mísseis azuis) | Turbo + Cura Média |
| 1 | Nave Batedora ET | Pulso de Abdução (raio trator) | Super Velocidade + Cura |
| 2 | Mutante Alado Zumbi | Nuvem Tóxica | Cura Horda |
| 3 | Comandante Grey | Sobrecarga Psíquica | Cura Telepática (Sobrecarga + Cura) |
| 4 | Colosso Infectado | Veneno Mortal | Regeneração |
| 5 | Interceptor Ciborgue | Mísseis Interceptor | Propulsão Máxima + Reparo (nanobots) |
| 6 | Rainha Enxame | Esporos Ácidos | Cura Massiva |
| 7 | Arconte Plasmático | Fúria de Plasma | Escudo Plasmático |
| 8 | Titã Mecânico X-9 | Punho Sísmico | Blindagem Pesada + Reparo |
| 9 | Imperador Galáctico | Supernova Imperial | Poder Supremo Completo |

## Arquivos

- `Especial_0_VanguardaEstelar_1.png` / `_2.png`
- `Especial_1_NaveBatedoraET_1.png` / `_2.png`
- `Especial_2_MutanteAladoZumbi_1.png` / `_2.png`
- `Especial_3_ComandanteGrey_1.png` / `_2.png`
- `Especial_4_ColossoInfectado_1.png` / `_2.png`
- `Especial_5_InterceptorCiborgue_1.png` / `_2.png`
- `Especial_6_RainhaEnxame_1.png` / `_2.png`
- `Especial_7_ArcontePlasmatico_1.png` / `_2.png`
- `Especial_8_TitaMecanicoX9_1.png` / `_2.png`
- `Especial_9_ImperadorGalactico_1.png` / `_2.png`

Nada foi enviado ao GitHub; envio só após aprovação do Edlu.
