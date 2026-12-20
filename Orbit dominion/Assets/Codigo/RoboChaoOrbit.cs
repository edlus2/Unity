using System;
using UnityEngine;

// ============================================================================
// RoboChaoOrbit — forma pousada do líder: robô de uma roda (decisão do
// Edlu em 19/12). Ao pousar, a nave vira o robô Chao_<id>_<Nome> do
// personagem (Personagens/); sem esse modelo, continua a mini nave menor
// de sempre. O comandante inimigo usa o Chao_Inimigo.
//
// MODELO INTEIRO, UMA PEÇA SÓ (decisão do Edlu em 19/12, depois da foto
// do robô deformado): NÃO dividir o boneco. Nada de partes fatiadas
// (_Corpo/_Roda/_Braco*), nada de _Pivos.txt, nada de rig (_Rig) —
// mesmo se esses arquivos antigos continuarem na pasta, nada aqui
// carrega eles. A roda NÃO gira e os braços NÃO mexem: o FBX entra do
// jeito que veio do Tripo, igual aos tanques soldados, que também são
// modelo inteiro andando/virando como um bloco só. O conjunto só
// acompanha o dono e encara a mira.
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
    private Func<float> segundosDesdeTiro;      // mantido p/ compatibilidade

    private GameObject conjunto;                // raiz do robô (mundo)

    private bool voandoAnterior = true;
    private bool estadoInicializado;
    private float timerTransformacao;           // 0,16 s de "pop"
    private bool transformandoParaRobo;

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
        estadoInicializado = false;
    }

    void OnDestroy() { Desmontar(); }

    private void Montar()
    {
        conjunto = new GameObject("RoboChao_" + nomeBaseModelo);
        PosicionarConjunto();
        // Ativo durante a montagem (medir limites de objeto inativo
        // pode devolver caixa vazia); o LateUpdate esconde se preciso.

        // Só o FBX inteiro Chao_* (uma peça), do jeito que veio.
        // Partes fatiadas, _Pivos.txt e _Rig antigos são ignorados.
        GameObject robo = ModeloOrbit.Plugar(conjunto.transform,
            "Modelos3D/" + nomeBaseModelo,
            new ModeloOrbit.Opcoes
            {
                nomeSuporte = "Robo_Inteiro",
                tamanhoAlvo = AlturaRobo,
                usarAltura = true,
                ancoragem = ModeloOrbit.Ancoragem.Base,
                giroYGraus = giroYGraus,
                aplicarTint = aplicarTint,
                corTint = corTint,
                forcaTint = forcaTint
            });
        if (robo == null)
        {
            // Sem modelo: sem robô (vale a mini nave de sempre).
            Destroy(conjunto);
            conjunto = null;
            return;
        }
        conjunto.SetActive(RoboVisivel);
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

    private void PosicionarConjunto()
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

    // De onde sai o tiro na forma robô: na frente do modelo inteiro,
    // na altura da arma já apontada para a frente no FBX.
    public Vector3 PosicaoTiro()
    {
        Vector3 frente = FrenteAtual();
        Vector3 basePos = conjunto != null
            ? conjunto.transform.position
            : transform.position - Vector3.up * alturaChao;
        return basePos + Vector3.up * (AlturaRobo * 0.62f) + frente * 0.85f;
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
        if (!visivel) return;

        // Modelo inteiro acompanhando o dono e encarando a mira,
        // sem inclinar, sem balançar, sem girar roda/braço: igual
        // aos tanques soldados.
        PosicionarConjunto();

        // Pop rápido da transformação (cresce em 0,16 s).
        float escala = 1f;
        if (timerTransformacao > 0f && transformandoParaRobo)
        {
            float t = 1f - timerTransformacao / 0.16f;
            escala = Mathf.Lerp(0.55f, 1f, 1f - (1f - t) * (1f - t));
        }
        conjunto.transform.localScale = Vector3.one * escala;
    }
}
