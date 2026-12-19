using System;
using System.Globalization;
using UnityEngine;

// ============================================================================
// RoboChaoOrbit — forma pousada do líder: robô de uma roda (decisão do
// Edlu em 19/12). Ao pousar, a nave vira o robô Chao_<id>_<Nome> do
// personagem (Personagens/); sem esse modelo, continua a mini nave menor
// de sempre. O comandante inimigo usa o Chao_Inimigo.
//
// O modelo chega do Tripo numa peça só e a malha importada não é legível
// em runtime (Read/Write desligado), então o fatiamento por região é
// feito na revisão do modelo: o pacote traz Corpo/Roda/BracoEsquerdo/
// BracoDireito como FBX separados (mesma origem/escala do modelo inteiro)
// mais um <Nome>_Pivos.txt com eixo da roda e ombros normalizados pela
// altura. Aqui as partes são montadas em pivôs: a roda gira com a
// velocidade real, o corpo inclina nas curvas/aceleração e os braços
// apontam para a mira. Sem as partes (só o FBX inteiro), o robô aparece
// inteiro inclinando/balançando, sem girar a roda.
//
// Robô inimigo com rig (19/12): se existir <Nome>_Rig.fbx (tronco +
// braços com rig, sem os ossos da parte de baixo — a roda e as pernas
// do rig do Tripo deformavam), ele entra no lugar de Corpo+Braços e os
// braços são girados pelos ossos L/R_Upperarm e L/R_Forearm (dá até
// para dobrar o cotovelo); a roda continua vindo da parte sem rig
// <Nome>_Roda, girando por código. Sem o _Rig, vale o caminho das
// partes fatiadas de sempre (jogador Chao_0 inclusive).
//
// Transformação rápida, sem delay: apertou pousar, brilho e o robô já
// está no lugar caindo com a nave; decolou, a nave volta na hora.
// ============================================================================
public class RoboChaoOrbit : MonoBehaviour
{
    public const float AlturaRobo = 2.2f;   // metros, igual p/ todos

    private string nomeBaseModelo;
    private Color corTint = Color.white;
    private bool aplicarTint;
    private float forcaTint = 0.55f;
    private float giroYGraus;
    private float alturaChao = 1f;
    private Func<bool> estaVoando;
    private Func<bool> estaMorto;
    private Func<Vector3> direcaoMira;          // null = frente do dono
    private Func<float> segundosDesdeTiro;      // null = sem recuo

    private GameObject conjunto;                // raiz do robô (mundo)
    private Transform pivoCorpo;
    private Transform pivoRoda;
    private Transform pivoBracoEsquerdo;
    private Transform pivoBracoDireito;
    private bool temPartes;

    // Rig de tronco+braços (<Nome>_Rig.fbx), quando existir.
    private bool temRig;
    private Transform ossoBracoEsquerdo;    // L_Upperarm
    private Transform ossoAntebracoEsquerdo; // L_Forearm
    private Transform ossoMaoEsquerda;      // L_Hand
    private Transform ossoBracoDireito;     // R_Upperarm
    private Transform ossoAntebracoDireito; // R_Forearm
    private Transform ossoMaoDireita;       // R_Hand
    private Quaternion rotacaoBaseBracoE, rotacaoBaseAntebracoE;
    private Quaternion rotacaoBaseBracoD, rotacaoBaseAntebracoD;
    private Vector3 escalaBaseBracoE, escalaBaseBracoD;

    // Pivôs normalizados pela altura (padrão; o _Pivos.txt ajusta).
    private Vector3 eixoRoda = new Vector3(0f, 0.21f, 0.02f);
    private float raioRoda = 0.21f;
    private Vector3 ombroEsquerdo = new Vector3(-0.23f, 0.63f, 0.02f);
    private Vector3 ombroDireito = new Vector3(0.23f, 0.63f, 0.02f);

    private bool voandoAnterior = true;
    private bool estadoInicializado;
    private float timerTransformacao;           // 0,16 s de "pop"
    private bool transformandoParaRobo;
    private Vector3 posicaoAnterior;
    private bool temPosicaoAnterior;
    private Vector3 velocidadeSuave;
    private float anguloRodaGraus;
    private float inclinacaoFrenteGraus;
    private float inclinacaoLadoGraus;
    private float anguloBracoGraus = 72f;
    private float sinalBraco = 1f;   // -1 quando o modelo entra girado 180
    private float faseBalanco;

    public bool TemRobo => conjunto != null;
    public bool RoboVisivel => TemRobo && estaVoando != null &&
        !estaVoando() && (estaMorto == null || !estaMorto()) &&
        GameManager.Instance != null && GameManager.Instance.JogoEstaAtivo();
    public bool NaveOculta => RoboVisivel;

    // Escala da nave na transformação (RastroMotorOrbit): some no pouso
    // e volta crescendo rápido na decolagem, sem delay.
    public float FatorEscalaNave
    {
        get
        {
            if (!TemRobo) return 1f;
            if (RoboVisivel) return 0.02f;
            if (timerTransformacao > 0f && !transformandoParaRobo)
            {
                float t = 1f - timerTransformacao / 0.16f;
                return Mathf.Lerp(0.35f, 1f, t * t);
            }
            return 1f;
        }
    }

    public void Configurar(string nomeBase, Color tint, bool usarTint,
        float forcaDoTint, float giroY, float alturaChaoDono,
        Func<bool> voando, Func<bool> morto,
        Func<Vector3> mira, Func<float> desdeTiro)
    {
        corTint = tint;
        aplicarTint = usarTint;
        forcaTint = forcaDoTint;
        giroYGraus = giroY;
        alturaChao = alturaChaoDono;
        estaVoando = voando;
        estaMorto = morto;
        direcaoMira = mira;
        segundosDesdeTiro = desdeTiro;

        if (nomeBaseModelo == nomeBase && (conjunto != null ||
            string.IsNullOrEmpty(nomeBase)))
            return;
        nomeBaseModelo = nomeBase;
        Desmontar();
        if (!string.IsNullOrEmpty(nomeBaseModelo))
            Montar();
    }

    private void Desmontar()
    {
        if (conjunto != null) Destroy(conjunto);
        conjunto = null;
        pivoCorpo = pivoRoda = null;
        pivoBracoEsquerdo = pivoBracoDireito = null;
        temPartes = false;
        temRig = false;
        ossoBracoEsquerdo = ossoAntebracoEsquerdo = ossoMaoEsquerda = null;
        ossoBracoDireito = ossoAntebracoDireito = ossoMaoDireita = null;
        estadoInicializado = false;
    }

    void OnDestroy() { Desmontar(); }

    private ModeloOrbit.Opcoes OpcoesParte(string nomeSuporte)
    {
        return new ModeloOrbit.Opcoes
        {
            nomeSuporte = nomeSuporte,
            tamanhoAlvo = AlturaRobo,
            usarAltura = true,
            ancoragem = ModeloOrbit.Ancoragem.Base,
            giroYGraus = giroYGraus,
            aplicarTint = aplicarTint,
            corTint = corTint,
            forcaTint = forcaTint
        };
    }

    private void Montar()
    {
        LerPivos();
        // Modelo girado 180 (se algum Chao_* futuro precisar): as
        // partes plugam viradas, então os pivôs espelham junto
        // (x/z negados, ombros trocam de lado) e o giro dos braços
        // inverte o sinal, senão eles apontariam para trás.
        sinalBraco = 1f;
        if (Mathf.Cos(giroYGraus * Mathf.Deg2Rad) < 0f)
        {
            sinalBraco = -1f;
            eixoRoda = new Vector3(-eixoRoda.x, eixoRoda.y, -eixoRoda.z);
            ombroEsquerdo = new Vector3(-ombroEsquerdo.x,
                ombroEsquerdo.y, -ombroEsquerdo.z);
            ombroDireito = new Vector3(-ombroDireito.x,
                ombroDireito.y, -ombroDireito.z);
        }
        // Pivô EXATO no ombro do _Pivos.txt: deslocar o pivô para
        // dentro fazia a raiz do braço orbitar fora da junta e
        // parecer deformada/descolada (foto de 19/12). Para a mão
        // ficar perto do corpo, o braço é encurtado com escala
        // uniforme em volta do ombro (EncurtarBraco), sem deformar.
        conjunto = new GameObject("RoboChao_" + nomeBaseModelo);
        PosicionarConjunto(0f);
        // Ativo durante a montagem (medir limites de objeto inativo
        // pode devolver caixa vazia); o LateUpdate esconde se preciso.

        // As partes têm os mesmos limites do modelo inteiro (fatiadas na
        // revisão), então cada uma pluga alinhada igual ao todo e depois
        // é reparentada para o pivô dela sem mudar de lugar. O _Rig
        // (tronco+braços) também mantém os limites do modelo inteiro
        // (triangulozinhos nos cantos), então pluga igual ao Corpo.
        GameObject corpo = null;
        GameObject roda = null;
        temRig = false;

        // 1) Rig de tronco+braços, se o pacote dele foi extraído.
        corpo = ModeloOrbit.Plugar(conjunto.transform,
            "Modelos3D/" + nomeBaseModelo + "_Rig",
            OpcoesParte("Robo_Rig"));
        if (corpo != null)
        {
            roda = ModeloOrbit.Plugar(conjunto.transform,
                "Modelos3D/" + nomeBaseModelo + "_Roda",
                OpcoesParte("Robo_Roda"));
            temRig = roda != null && AcharOssosBracos(corpo.transform);
            if (!temRig)
            {
                // Rig sem roda ou sem os ossos esperados: cai para as
                // partes fatiadas, sem erro.
                Destroy(corpo);
                if (roda != null) Destroy(roda);
                corpo = null;
                roda = null;
            }
        }

        // 2) Partes fatiadas sem rig (caminho de sempre).
        if (corpo == null)
        {
            corpo = ModeloOrbit.Plugar(conjunto.transform,
                "Modelos3D/" + nomeBaseModelo + "_Corpo",
                OpcoesParte("Robo_Corpo"));
            roda = corpo != null
                ? ModeloOrbit.Plugar(conjunto.transform,
                    "Modelos3D/" + nomeBaseModelo + "_Roda",
                    OpcoesParte("Robo_Roda"))
                : null;
        }
        temPartes = corpo != null && roda != null;

        if (!temPartes)
        {
            if (corpo != null) Destroy(corpo);
            if (roda != null) Destroy(roda);
            corpo = ModeloOrbit.Plugar(conjunto.transform,
                "Modelos3D/" + nomeBaseModelo,
                OpcoesParte("Robo_Inteiro"));
            if (corpo == null)
            {
                // Sem modelo: sem robô (vale a mini nave de sempre).
                Destroy(conjunto);
                conjunto = null;
                return;
            }
        }

        pivoCorpo = CriarPivo("Pivo_Corpo", eixoRoda);
        corpo.transform.SetParent(pivoCorpo, true);

        if (temPartes)
        {
            pivoRoda = CriarPivo("Pivo_Roda", eixoRoda);
            roda.transform.SetParent(pivoRoda, true);

            // Com rig, os braços já estão no modelo (ossos); as
            // partes _Braco* só entram no caminho sem rig.
            GameObject bracoE = temRig ? null : ModeloOrbit.Plugar(conjunto.transform,
                "Modelos3D/" + nomeBaseModelo + "_BracoEsquerdo",
                OpcoesParte("Robo_BracoEsquerdo"));
            if (bracoE != null)
            {
                pivoBracoEsquerdo = CriarPivo(
                    "Pivo_BracoEsquerdo", ombroEsquerdo);
                pivoBracoEsquerdo.SetParent(pivoCorpo, true);
                bracoE.transform.SetParent(pivoBracoEsquerdo, true);
                EncurtarBraco(bracoE.transform);
            }
            GameObject bracoD = temRig ? null
                : ModeloOrbit.Plugar(conjunto.transform,
                "Modelos3D/" + nomeBaseModelo + "_BracoDireito",
                OpcoesParte("Robo_BracoDireito"));
            if (bracoD != null)
            {
                pivoBracoDireito = CriarPivo(
                    "Pivo_BracoDireito", ombroDireito);
                pivoBracoDireito.SetParent(pivoCorpo, true);
                bracoD.transform.SetParent(pivoBracoDireito, true);
                EncurtarBraco(bracoD.transform);
            }
        }
        conjunto.SetActive(RoboVisivel);
    }

    // Encurta o braço 20% com escala UNIFORME em volta do pivô do
    // ombro: posição e escala locais multiplicadas pelo mesmo fator
    // encolhem a malha em direção ao ombro, sem achatar nem esticar
    // (a raiz continua colada na junta, a mão vem para perto).
    private static void EncurtarBraco(Transform braco)
    {
        const float fator = 0.80f;
        braco.localPosition *= fator;
        braco.localScale *= fator;
    }

    // Ossos dos braços do _Rig (nomes do rig do Tripo). Guarda a
    // rotação/escala de repouso (T-pose importada) para o LateUpdate
    // girar a partir dela a cada quadro, sem acumular giro.
    private bool AcharOssosBracos(Transform raiz)
    {
        ossoBracoEsquerdo = AcharOsso(raiz, "L_Upperarm");
        ossoAntebracoEsquerdo = AcharOsso(raiz, "L_Forearm");
        ossoMaoEsquerda = AcharOsso(raiz, "L_Hand");
        ossoBracoDireito = AcharOsso(raiz, "R_Upperarm");
        ossoAntebracoDireito = AcharOsso(raiz, "R_Forearm");
        ossoMaoDireita = AcharOsso(raiz, "R_Hand");
        if (ossoBracoEsquerdo == null || ossoAntebracoEsquerdo == null ||
            ossoBracoDireito == null || ossoAntebracoDireito == null)
            return false;
        rotacaoBaseBracoE = ossoBracoEsquerdo.localRotation;
        rotacaoBaseAntebracoE = ossoAntebracoEsquerdo.localRotation;
        rotacaoBaseBracoD = ossoBracoDireito.localRotation;
        rotacaoBaseAntebracoD = ossoAntebracoDireito.localRotation;
        escalaBaseBracoE = ossoBracoEsquerdo.localScale;
        escalaBaseBracoD = ossoBracoDireito.localScale;
        return true;
    }

    private static Transform AcharOsso(Transform raiz, string nome)
    {
        if (raiz == null) return null;
        foreach (Transform filho in
                 raiz.GetComponentsInChildren<Transform>(true))
        {
            if (filho.name == nome) return filho;
        }
        return null;
    }

    // Gira um osso (já de volta ao repouso) para o segmento
    // osso->filho apontar na direção desejada do mundo, misturando
    // pelo fator (0 = repouso, 1 = direção cheia). Trabalhar com a
    // direção do mundo evita depender do eixo local que o rig do
    // Tripo escolheu para cada osso.
    private static void ApontarOsso(Transform osso, Transform filho,
        Vector3 direcaoDesejada, float fator)
    {
        if (osso == null || filho == null) return;
        Vector3 atual = filho.position - osso.position;
        if (atual.sqrMagnitude < 0.000001f ||
            direcaoDesejada.sqrMagnitude < 0.000001f) return;
        Quaternion giro = Quaternion.FromToRotation(
            atual.normalized, direcaoDesejada.normalized);
        giro = Quaternion.Slerp(Quaternion.identity, giro,
            Mathf.Clamp01(fator));
        osso.rotation = giro * osso.rotation;
    }

    private Transform CriarPivo(string nome, Vector3 pivoNormalizado)
    {
        GameObject pivo = new GameObject(nome);
        pivo.transform.SetParent(conjunto.transform, false);
        pivo.transform.localPosition = pivoNormalizado * AlturaRobo;
        return pivo.transform;
    }

    private void LerPivos()
    {
        eixoRoda = new Vector3(0f, 0.21f, 0.02f);
        raioRoda = 0.21f;
        ombroEsquerdo = new Vector3(-0.23f, 0.63f, 0.02f);
        ombroDireito = new Vector3(0.23f, 0.63f, 0.02f);

        TextAsset texto = null;
        string[] caminhos =
        {
            "Modelos3D/Personagens/" + nomeBaseModelo + "_Pivos",
            "Modelos3D/personagens/" + nomeBaseModelo + "_Pivos",
            "Modelos3D/" + nomeBaseModelo + "_Pivos"
        };
        foreach (string caminho in caminhos)
        {
            texto = Resources.Load<TextAsset>(caminho);
            if (texto != null) break;
        }
        if (texto == null) return;

        foreach (string linhaBruta in texto.text.Split('\n'))
        {
            string linha = linhaBruta.Trim();
            int igual = linha.IndexOf('=');
            if (igual <= 0 || linha.StartsWith("#")) continue;
            string chave = linha.Substring(0, igual).Trim();
            string valor = linha.Substring(igual + 1).Trim();
            if (chave == "raioRoda")
            {
                if (float.TryParse(valor, NumberStyles.Float,
                        CultureInfo.InvariantCulture, out float raio))
                    raioRoda = Mathf.Clamp(raio, 0.05f, 0.6f);
                continue;
            }
            string[] partes = valor.Split(',');
            if (partes.Length != 3) continue;
            Vector3 vetor;
            if (!float.TryParse(partes[0], NumberStyles.Float,
                    CultureInfo.InvariantCulture, out vetor.x) ||
                !float.TryParse(partes[1], NumberStyles.Float,
                    CultureInfo.InvariantCulture, out vetor.y) ||
                !float.TryParse(partes[2], NumberStyles.Float,
                    CultureInfo.InvariantCulture, out vetor.z))
                continue;
            if (chave == "eixoRoda") eixoRoda = vetor;
            else if (chave == "ombroEsquerdo") ombroEsquerdo = vetor;
            else if (chave == "ombroDireito") ombroDireito = vetor;
        }
    }

    private Vector3 FrenteAtual()
    {
        Vector3 frente = direcaoMira != null
            ? direcaoMira() : transform.forward;
        frente.y = 0f;
        if (frente.sqrMagnitude < 0.01f) frente = transform.forward;
        frente.y = 0f;
        return frente.sqrMagnitude > 0.01f
            ? frente.normalized : Vector3.forward;
    }

    private void PosicionarConjunto(float dt)
    {
        if (conjunto == null) return;
        Vector3 pos = transform.position;
        float solo = MapaTerrenoOrbit.AlturaSolo(pos);
        // Cai junto com a nave na descida rápida e assenta no solo.
        pos.y = Mathf.Max(solo, pos.y - alturaChao);
        conjunto.transform.position = pos;
        Vector3 frente = FrenteAtual();
        float rumo = Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;
        conjunto.transform.rotation = Quaternion.Euler(0f, rumo, 0f);
    }

    // De onde sai o tiro na forma robô: entre as mãos, na mira.
    public Vector3 PosicaoTiro()
    {
        Vector3 frente = FrenteAtual();
        float alturaOmbro = (ombroEsquerdo.y + ombroDireito.y) * 0.5f
            * AlturaRobo;
        Vector3 basePos = conjunto != null
            ? conjunto.transform.position
            : transform.position - Vector3.up * alturaChao;
        return basePos + Vector3.up * alturaOmbro + frente * 0.68f;
    }

    void LateUpdate()
    {
        if (conjunto == null || estaVoando == null) return;
        float dt = Time.deltaTime;
        bool voando = estaVoando();
        bool visivel = RoboVisivel;

        if (!estadoInicializado)
        {
            estadoInicializado = true;
            voandoAnterior = voando;
            posicaoAnterior = transform.position;
            temPosicaoAnterior = true;
        }
        else if (voando != voandoAnterior)
        {
            voandoAnterior = voando;
            if (GameManager.Instance != null &&
                GameManager.Instance.JogoEstaAtivo() &&
                (estaMorto == null || !estaMorto()))
            {
                // Brilho na hora, sem delay: robô/nave trocam já.
                timerTransformacao = 0.16f;
                transformandoParaRobo = !voando;
                Color cor = aplicarTint ? corTint : Color.cyan;
                EfeitosOrbit.FlashImpacto(
                    transform.position, cor, 2.0f);
                EfeitosOrbit.Faiscas(transform.position, cor, 10);
            }
        }
        if (timerTransformacao > 0f)
            timerTransformacao = Mathf.Max(0f, timerTransformacao - dt);

        if (conjunto.activeSelf != visivel)
            conjunto.SetActive(visivel);
        if (!visivel)
        {
            posicaoAnterior = transform.position;
            temPosicaoAnterior = true;
            velocidadeSuave = Vector3.zero;
            return;
        }

        PosicionarConjunto(dt);

        // Pop rápido da transformação (cresce em 0,16 s).
        float escala = 1f;
        if (timerTransformacao > 0f && transformandoParaRobo)
        {
            float t = 1f - timerTransformacao / 0.16f;
            escala = Mathf.Lerp(0.55f, 1f, 1f - (1f - t) * (1f - t));
        }
        conjunto.transform.localScale = Vector3.one * escala;

        // Velocidade real do dono (vale p/ jogador e IA).
        Vector3 velocidade = Vector3.zero;
        if (temPosicaoAnterior && dt > 0.0001f)
        {
            Vector3 deslocamento = transform.position - posicaoAnterior;
            if (deslocamento.magnitude < 3.5f)
                velocidade = new Vector3(
                    deslocamento.x, 0f, deslocamento.z) / dt;
        }
        posicaoAnterior = transform.position;
        temPosicaoAnterior = true;
        velocidadeSuave = Vector3.Lerp(velocidadeSuave, velocidade,
            1f - Mathf.Exp(-9f * dt));

        Vector3 frente = FrenteAtual();
        Vector3 direita = Vector3.Cross(Vector3.up, frente);
        float velFrente = Vector3.Dot(velocidadeSuave, frente);
        float velLado = Vector3.Dot(velocidadeSuave, direita);
        float velocidadeTotal = velocidadeSuave.magnitude;

        // Roda gira com a velocidade para a frente (raio real do pneu).
        if (pivoRoda != null && dt > 0.0001f)
        {
            float raioMundo = Mathf.Max(0.1f, raioRoda * AlturaRobo);
            anguloRodaGraus += velFrente / raioMundo * Mathf.Rad2Deg * dt;
            anguloRodaGraus %= 360f;
            pivoRoda.localRotation =
                Quaternion.Euler(anguloRodaGraus, 0f, 0f);
        }

        // Corpo inclina: para a frente acelerando/andando, deita na
        // curva/deslize lateral. Balanço leve da suspensão andando.
        float suavizar = 1f - Mathf.Exp(-7f * dt);
        float frenteAlvo = Mathf.Clamp(velFrente * 1.15f, -9f, 13f);
        float ladoAlvo = Mathf.Clamp(-velLado * 1.25f, -13f, 13f);
        inclinacaoFrenteGraus = Mathf.Lerp(
            inclinacaoFrenteGraus, frenteAlvo, suavizar);
        inclinacaoLadoGraus = Mathf.Lerp(
            inclinacaoLadoGraus, ladoAlvo, suavizar);
        faseBalanco += dt * (2f + velocidadeTotal * 1.6f);
        float balanco = Mathf.Sin(faseBalanco) * 0.02f *
            Mathf.Clamp01(velocidadeTotal / 6f);
        if (pivoCorpo != null)
        {
            pivoCorpo.localRotation = Quaternion.Euler(
                inclinacaoFrenteGraus, 0f, inclinacaoLadoGraus);
            Vector3 posPivo = eixoRoda * AlturaRobo;
            posPivo.y += balanco;
            pivoCorpo.localPosition = posPivo;
        }

        // Braços para a frente, seguindo a mira (o conjunto já encara a
        // mira); recuo rápido ao atirar e balanço leve andando.
        bool atirando = segundosDesdeTiro != null &&
            segundosDesdeTiro() < 0.25f;
        // Bem para a frente, mãos perto do corpo: com o braço
        // encurtado, 72°/78° deixam a mão junto ao tronco e
        // apontando para a mira, sem abrir para os lados.
        float bracoAlvo = atirando ? 78f : 72f;
        anguloBracoGraus = Mathf.Lerp(anguloBracoGraus, bracoAlvo,
            1f - Mathf.Exp(-14f * dt));
        float pitchBraco = -4f + Mathf.Sin(faseBalanco * 0.5f) * 2f *
            Mathf.Clamp01(velocidadeTotal / 6f) + (atirando ? 7f : 0f);
        if (temRig)
        {
            // Braços pelo rig: volta ao repouso e aponta os ossos
            // para a frente/mira, mãos perto do corpo (mesma medida
            // do caminho sem rig: encurtar 20% + bem para a frente).
            // O cotovelo dobra apontando o antebraço mais para a
            // frente que o braço. Recuo/balanço entram no pitch.
            float fator = Mathf.Clamp01(anguloBracoGraus / 90f);
            Vector3 direitaMundo = Vector3.Cross(Vector3.up, frente);
            float desce = 0.30f - pitchBraco * 0.012f;
            ossoBracoEsquerdo.localRotation = rotacaoBaseBracoE;
            ossoAntebracoEsquerdo.localRotation = rotacaoBaseAntebracoE;
            ossoBracoDireito.localRotation = rotacaoBaseBracoD;
            ossoAntebracoDireito.localRotation = rotacaoBaseAntebracoD;
            ossoBracoEsquerdo.localScale = escalaBaseBracoE * 0.80f;
            ossoBracoDireito.localScale = escalaBaseBracoD * 0.80f;
            ApontarOsso(ossoBracoEsquerdo, ossoAntebracoEsquerdo,
                frente + direitaMundo * 0.18f - Vector3.up * desce,
                fator);
            ApontarOsso(ossoBracoDireito, ossoAntebracoDireito,
                frente - direitaMundo * 0.18f - Vector3.up * desce,
                fator);
            Vector3 frenteAntebraco =
                frente - Vector3.up * (desce * 0.45f);
            ApontarOsso(ossoAntebracoEsquerdo, ossoMaoEsquerda,
                frenteAntebraco, fator);
            ApontarOsso(ossoAntebracoDireito, ossoMaoDireita,
                frenteAntebraco, fator);
            return;
        }
        // Sinal invertido em relação à primeira versão: na foto do
        // teste de 19/12 os braços dos dois robôs (jogador e inimigo,
        // mesmo código) ficavam para trás com o sinal antigo. Com
        // este sinal eles giram para a frente/mira.
        if (pivoBracoDireito != null)
            pivoBracoDireito.localRotation =
                Quaternion.AngleAxis(pitchBraco, Vector3.right) *
                Quaternion.AngleAxis(sinalBraco * anguloBracoGraus,
                    Vector3.up);
        if (pivoBracoEsquerdo != null)
            pivoBracoEsquerdo.localRotation =
                Quaternion.AngleAxis(pitchBraco, Vector3.right) *
                Quaternion.AngleAxis(-sinalBraco * anguloBracoGraus,
                    Vector3.up);
    }
}
