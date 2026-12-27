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
                    Vector2 dir = DirecaoDominante(analogico);
                    if (analogicoArmado || dir != ultimaDirecaoAnalogico)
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
                        if (tempoSegurando >= proximaRepeticao)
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
            Vector2 digitalDominante = digitalSegurada == Vector2.zero
                ? Vector2.zero : DirecaoDominante(digitalSegurada);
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
    }
}
