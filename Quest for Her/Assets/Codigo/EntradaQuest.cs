using UnityEngine;
using UnityEngine.InputSystem;

namespace QuestForHer
{
    // ------------------------------------------------------------------
    // Entrada do Lote 2: pacote Input System (teclado + controle Xbox),
    // sem o Input classico -- assim nao depende de Active Input
    // Handling. Atualizar() e chamado UMA vez por frame pelo Update do
    // jogo e guarda os eventos do frame (confirmar, voltar, Start e
    // direcao discreta), para o OnGUI e as corrotinas lerem sem
    // disparar duas vezes.
    //
    // Direcao discreta (andar casa a casa / navegar menu): setas, WASD,
    // D-pad ou flick do analogico (esquerdo ou direito). Um flick =
    // um passo: o analogico precisa voltar abaixo do limiar para
    // rearmar; segurar repete com atraso (util nos menus e no
    // vilarejo). Lote 10: segurar seta/WASD/D-pad tambem repete
    // (antes so o analogico repetia -- na tela inicial e nos menus
    // o D-pad andava um item por toque, sem excecao), e o analogico
    // direito navega igual ao esquerdo (Continua, o andar livre,
    // continua so no esquerdo p/ nao mover o heroi sem querer).
    // ------------------------------------------------------------------
    public static class EntradaQuest
    {
        public static bool Confirmar;      // Enter/Espaco/botao A neste frame
        public static bool Voltar;         // Esc/botao B neste frame
        public static bool Start;          // Start/Tab/M/RB neste frame
        public static bool Bolsa;          // Y/LB/I/B neste frame (Lote 3)
        public static Vector2 Direcao;     // flick discreto (zero se nenhum)
        public static Vector2 Continua;    // direcao segurada (andar livre)
        public static float ZoomDelta;     // rodinha do mouse

        static bool analogicoArmado = true;
        static float tempoSegurando;
        static float proximaRepeticao;
        static Vector2 ultimaDirecaoAnalogico;
        static Vector2 ultimaDirecaoDigital;
        // Ultima direcao digital apertada (tecla/D-pad): segurando
        // diagonal, a repeticao segue ela, nao o desempate fixo
        // da soma dos eixos (que sempre caia no vertical).
        static Vector2 ultimaDigitalApertada;
        static float tempoDigitalSegurando;
        static float proximaRepeticaoDigital;

        // Estado estatico nao pode vazar de uma sessao de Play para a
        // outra (mesma familia do mapa roxo).
        public static void Reiniciar()
        {
            Confirmar = false;
            Voltar = false;
            Start = false;
            Bolsa = false;
            Direcao = Vector2.zero;
            Continua = Vector2.zero;
            ZoomDelta = 0f;
            analogicoArmado = true;
            tempoSegurando = 0f;
            proximaRepeticao = 0f;
            ultimaDirecaoAnalogico = Vector2.zero;
            ultimaDirecaoDigital = Vector2.zero;
            ultimaDigitalApertada = Vector2.zero;
            tempoDigitalSegurando = 0f;
            proximaRepeticaoDigital = 0f;
        }

        public static void Atualizar()
        {
            Confirmar = false;
            Voltar = false;
            Start = false;
            Bolsa = false;
            Direcao = Vector2.zero;
            Continua = Vector2.zero;
            ZoomDelta = 0f;

            Keyboard teclado = Keyboard.current;
            Gamepad controle = Gamepad.current;
            Mouse mouse = Mouse.current;

            if (mouse != null)
                ZoomDelta = mouse.scroll.ReadValue().y;

            Vector2 continua = Vector2.zero;
            Vector2 discreta = Vector2.zero;
            Vector2 digitalSegurada = Vector2.zero;

            if (teclado != null)
            {
                if (teclado.enterKey.wasPressedThisFrame ||
                    teclado.numpadEnterKey.wasPressedThisFrame ||
                    teclado.spaceKey.wasPressedThisFrame)
                    Confirmar = true;
                if (teclado.escapeKey.wasPressedThisFrame)
                    Voltar = true;
                if (teclado.tabKey.wasPressedThisFrame ||
                    teclado.mKey.wasPressedThisFrame)
                    Start = true;
                if (teclado.iKey.wasPressedThisFrame ||
                    teclado.bKey.wasPressedThisFrame)
                    Bolsa = true;

                if (teclado.upArrowKey.isPressed || teclado.wKey.isPressed)
                { continua += Vector2.up; digitalSegurada += Vector2.up; }
                if (teclado.downArrowKey.isPressed || teclado.sKey.isPressed)
                { continua += Vector2.down; digitalSegurada += Vector2.down; }
                if (teclado.leftArrowKey.isPressed || teclado.aKey.isPressed)
                { continua += Vector2.left; digitalSegurada += Vector2.left; }
                if (teclado.rightArrowKey.isPressed || teclado.dKey.isPressed)
                { continua += Vector2.right; digitalSegurada += Vector2.right; }

                if (teclado.upArrowKey.wasPressedThisFrame || teclado.wKey.wasPressedThisFrame)
                    discreta = Vector2.up;
                else if (teclado.downArrowKey.wasPressedThisFrame || teclado.sKey.wasPressedThisFrame)
                    discreta = Vector2.down;
                else if (teclado.leftArrowKey.wasPressedThisFrame || teclado.aKey.wasPressedThisFrame)
                    discreta = Vector2.left;
                else if (teclado.rightArrowKey.wasPressedThisFrame || teclado.dKey.wasPressedThisFrame)
                    discreta = Vector2.right;
            }
            // Ate aqui discreta so pode ter vindo do digital
            // (teclado); o D-pad captura de novo mais abaixo.
            if (discreta != Vector2.zero)
                ultimaDigitalApertada = discreta;

            if (controle != null)
            {
                if (controle.buttonSouth.wasPressedThisFrame)
                    Confirmar = true;
                if (controle.buttonEast.wasPressedThisFrame)
                    Voltar = true;
                if (controle.startButton.wasPressedThisFrame ||
                    controle.rightShoulder.wasPressedThisFrame)
                    Start = true;
                if (controle.buttonNorth.wasPressedThisFrame ||
                    controle.leftShoulder.wasPressedThisFrame)
                    Bolsa = true;

                if (controle.dpad.up.isPressed)
                { continua += Vector2.up; digitalSegurada += Vector2.up; }
                if (controle.dpad.down.isPressed)
                { continua += Vector2.down; digitalSegurada += Vector2.down; }
                if (controle.dpad.left.isPressed)
                { continua += Vector2.left; digitalSegurada += Vector2.left; }
                if (controle.dpad.right.isPressed)
                { continua += Vector2.right; digitalSegurada += Vector2.right; }

                if (discreta == Vector2.zero)
                {
                    if (controle.dpad.up.wasPressedThisFrame) discreta = Vector2.up;
                    else if (controle.dpad.down.wasPressedThisFrame) discreta = Vector2.down;
                    else if (controle.dpad.left.wasPressedThisFrame) discreta = Vector2.left;
                    else if (controle.dpad.right.wasPressedThisFrame) discreta = Vector2.right;
                }
                if (discreta != Vector2.zero)
                    ultimaDigitalApertada = discreta;

                Vector2 analogico = controle.leftStick.ReadValue();
                if (analogico.magnitude > 0.25f)
                    continua += analogico;
                // Direito so navega (discreta); quem manda e o de
                // maior magnitude, p/ um nao cancelar o outro.
                Vector2 analogicoDireito = controle.rightStick.ReadValue();
                if (analogicoDireito.magnitude > analogico.magnitude)
                    analogico = analogicoDireito;

                // Flick do analogico: limiar alto para disparar, baixo
                // para rearmar. Segurando, repete apos atraso.
                if (analogico.magnitude < 0.30f)
                {
                    analogicoArmado = true;
                    tempoSegurando = 0f;
                    ultimaDirecaoAnalogico = Vector2.zero;
                }
                else if (analogico.magnitude > 0.60f)
                {
                    // Histerese: perto da diagonal (45 graus) o ruido
                    // do stick nao troca o eixo a cada frame; so
                    // troca se o outro eixo passar com folga.
                    Vector2 dir = DirecaoDominanteComHisterese(
                        analogico, ultimaDirecaoAnalogico);
                    if (analogicoArmado)
                    {
                        if (discreta == Vector2.zero) discreta = dir;
                        analogicoArmado = false;
                        ultimaDirecaoAnalogico = dir;
                        tempoSegurando = 0f;
                        proximaRepeticao = 0.45f;
                    }
                    else
                    {
                        tempoSegurando += Time.deltaTime;
                        if (dir != ultimaDirecaoAnalogico)
                        {
                            // Troca de direcao segurada so dispara
                            // apos um intervalo minimo do ultimo
                            // passo: sem isso, oscilar na diagonal
                            // virava um passo por frame, sem o
                            // ritmo de repeticao. Se a direcao nova
                            // se mantiver, dispara ao fechar 0,18 s.
                            if (tempoSegurando >= 0.18f)
                            {
                                if (discreta == Vector2.zero)
                                    discreta = dir;
                                ultimaDirecaoAnalogico = dir;
                                tempoSegurando = 0f;
                                proximaRepeticao = 0.45f;
                            }
                        }
                        else if (tempoSegurando >= proximaRepeticao)
                        {
                            if (discreta == Vector2.zero) discreta = dir;
                            proximaRepeticao = tempoSegurando + 0.22f;
                        }
                    }
                }
            }

            // Repeticao ao segurar seta/WASD/D-pad: mesmo ritmo do
            // analogico (0,45 s de atraso, depois a cada 0,22 s).
            // Toque novo (discreta ja veio do wasPressed) zera o
            // relogio; trocar de direcao segurada tambem.
            // Segurando diagonal, manda a ultima direcao apertada
            // que continua segurada (soltar a outra nao zera o
            // relogio nem volta a repeticao p/ o vertical).
            Vector2 digitalDominante;
            if (digitalSegurada == Vector2.zero)
            {
                digitalDominante = Vector2.zero;
                ultimaDigitalApertada = Vector2.zero;
            }
            else if (ultimaDigitalApertada != Vector2.zero &&
                     ((ultimaDigitalApertada == Vector2.up &&
                       digitalSegurada.y > 0f) ||
                      (ultimaDigitalApertada == Vector2.down &&
                       digitalSegurada.y < 0f) ||
                      (ultimaDigitalApertada == Vector2.left &&
                       digitalSegurada.x < 0f) ||
                      (ultimaDigitalApertada == Vector2.right &&
                       digitalSegurada.x > 0f)))
                digitalDominante = ultimaDigitalApertada;
            else
                digitalDominante = DirecaoDominante(digitalSegurada);
            if (digitalDominante == Vector2.zero ||
                digitalDominante != ultimaDirecaoDigital)
            {
                ultimaDirecaoDigital = digitalDominante;
                tempoDigitalSegurando = 0f;
                proximaRepeticaoDigital = 0.45f;
            }
            else if (discreta == Vector2.zero)
            {
                tempoDigitalSegurando += Time.deltaTime;
                if (tempoDigitalSegurando >= proximaRepeticaoDigital)
                {
                    discreta = digitalDominante;
                    proximaRepeticaoDigital =
                        tempoDigitalSegurando + 0.22f;
                }
            }

            if (continua.sqrMagnitude > 1f) continua.Normalize();
            Continua = continua;
            Direcao = discreta;
        }

        static Vector2 DirecaoDominante(Vector2 v)
        {
            // Um vetor neutro nao deve virar um passo para baixo.
            // Os chamadores atuais filtram zero, mas esta guarda mantem
            // o helper seguro se outro fluxo passar a reutiliza-lo.
            if (v == Vector2.zero) return Vector2.zero;
            if (Mathf.Abs(v.x) > Mathf.Abs(v.y))
                return v.x > 0f ? Vector2.right : Vector2.left;
            return v.y > 0f ? Vector2.up : Vector2.down;
        }

        // Dominante do analogico com histerese em relacao a direcao
        // atual: o outro eixo so assume se passar do atual por
        // margem (x1,25). Sem direcao atual, dominante comum.
        static Vector2 DirecaoDominanteComHisterese(Vector2 v,
                                                    Vector2 atual)
        {
            if (atual == Vector2.left || atual == Vector2.right)
            {
                if (Mathf.Abs(v.y) > Mathf.Abs(v.x) * 1.25f)
                    return v.y > 0f ? Vector2.up : Vector2.down;
                return v.x > 0f ? Vector2.right : Vector2.left;
            }
            if (atual == Vector2.up || atual == Vector2.down)
            {
                if (Mathf.Abs(v.x) > Mathf.Abs(v.y) * 1.25f)
                    return v.x > 0f ? Vector2.right : Vector2.left;
                return v.y > 0f ? Vector2.up : Vector2.down;
            }
            return DirecaoDominante(v);
        }
    }
}
