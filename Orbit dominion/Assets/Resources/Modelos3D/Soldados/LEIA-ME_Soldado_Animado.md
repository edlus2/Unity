# Soldado animado (robô azul do Tripo) — tropa 0

Extrair o zip **dentro da pasta `Orbit dominion`** (não na raiz do
repositório). Ele substitui o modelo antigo do Soldado Recruta pelo
mesmo nome de sempre — o robô azul é o **soldado básico**, não o sniper:

- `Assets/Resources/Modelos3D/Soldados/Tropa_0_SoldadoRecruta.fbx`
  (robô azul com rig; clips `walk` = andando e o clip de mira
  "Full body shot of a standing character aiming a sniper rifle..."
  = parado mirando / atirando — o código SoldadoRecrutaOrbit toca os
  clips sozinho, não precisa criar Animator)
- `Assets/Resources/Modelos3D/Texturas/Tropa_0_SoldadoRecruta_Color.jpg`

O Sniper Alienígena (tropa 6) não muda.

## Arma (depois)

Quando gerar a arma do soldado no Tripo, mandar o zip para revisão.
O nome que o código já procura é:

- `Assets/Resources/Modelos3D/Armas/Arma_0_SoldadoRecruta.fbx`
- `Assets/Resources/Modelos3D/Texturas/Arma_0_SoldadoRecruta_Color.jpg`

Sem a arma o soldado funciona igual, só sem a arma na mão. Com a arma
na pasta, ela entra sozinha presa na mão direita.
