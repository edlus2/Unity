using System;
using UnityEngine;

// ============================================================================
// Projetil — tiro reusado (pool), sem Instantiate/Destroy no tiroteio.
//
// Quem atira pede um projétil pronto com ObterEsfera/ObterPrefab (objeto
// inativo, já resetado), configura dono/dano/direção/cor (direto nos
// campos ou via Lancar) e ativa com Ativar() (o Lancar já ativa).
// Ao acertar ou acabar o tempo de vida, o projétil volta para a pilha do
// PoolOrbit em vez de ser destruído. Dano, velocidade, tempo de vida,
// cores e tamanhos são exatamente os de antes — inclusive a velocidade
// do prefab (22) diferente da esfera por código (24) e a da torre (32,
// aplicada por quem atira a cada disparo): os padrões de cada origem são
// capturados na criação e restaurados a cada reuso, então um tiro de
// torre a 32 nunca vaza para o próximo tiro do líder no mesmo objeto.
//
// Tipos de disparo (23/12, lote disparos por personagem): enum +
// parâmetros ADITIVOS (ConfigurarTipo antes do Ativar). O padrão
// (Comum, tudo zerado) é exatamente o tiro de sempre -- tropa,
// guarda, torre e comandante inimigo não mudam. Quem atira pode
// sobrescrever qualquer parâmetro depois do ConfigurarTipo; o
// reset do pool zera todos, então um tiro perfurante/em área/
// perseguidor nunca vaza para o próximo tiro no mesmo objeto.
// ============================================================================

// Comportamento do projétil (reutilizável por líder e, depois,
// tropas): o preset fica em Projetil.ConfigurarTipo.
public enum TipoProjetilOrbit
{
    Comum = 0,        // tiro reto de sempre
    Rapido = 1,       // pequeno e veloz (rajada)
    Perfurante = 2,   // atravessa alvos (perfuracoesRestantes)
    Area = 3,         // dano em área no impacto final
    Pesado = 4,       // grande, raio de impacto maior + área
    Perseguidor = 5,  // curva atrás do alvo (graus/s limitado)
    Ondulante = 6,    // serpenteia de lado voando
    Ricochete = 7,    // salta para outro alvo próximo ao acertar
    Fragmentavel = 8  // estilhaça em projéteis comuns no impacto
}

// Visual do tiro (24/12, referencia AirMech do Edlu): o padrao
// e FEIXE -- risco longo e brilhante com nucleo branco quente,
// nao bolinha. BOLA fica so para especial organico/pesado de
// alguns personagens (cuspe, esporo, bomba) e MISSIL para os
// guiados (enxame/lancas) e artilharia/orbital das tropas.
public enum EstiloVisualProjetil
{
    Feixe = 0,
    Bola = 1,
    Missil = 2
}

public class Projetil : MonoBehaviour
{
    public BaseController.Dono dono = BaseController.Dono.Jogador;
    public float dano = 15f;
    public float velocidade = 24f;
    public Vector3 direcao = Vector3.forward;
    public float tempoVida = 3f;
    public bool tiroAereo = false; // true = voando (só acerta naves no ar) | false = solo (acerta chão e bases)

    // ---- Parâmetros do tipo de disparo (0 = comportamento antigo) ----
    public TipoProjetilOrbit tipoProjetil = TipoProjetilOrbit.Comum;
    public float raioImpactoExtra = 0f;       // soma ao raio de acerto
    public int perfuracoesRestantes = 0;      // alvos atravessados
    public float raioArea = 0f;               // 0 = sem dano em área
    public float fracaoDanoArea = 0f;         // fração de 'dano' na área
    public float perseguirGrausPorSegundo = 0f; // 0 = não persegue
    public float alcancePerseguicao = 9f;
    public float amplitudeOnda = 0f;          // vel. lateral máx. (m/s)
    public float frequenciaOnda = 8f;         // rad/s do serpenteio
    public float faseOndaInicial = 0f;
    public int ricochetesRestantes = 0;
    public float alcanceRicochete = 7f;
    public int fragmentos = 0;                // estilhaços no impacto
    public float fracaoDanoFragmento = 0.16f; // fração de 'dano' cada um
    // (halo/rastro/impacto: fatorHaloTiro etc., acima)

    // Fatores visuais por categoria de tiro (aditivo, padrão 1 =
    // tiro de sempre de líder/torre/guarda): quem atira pode pedir
    // halo, rastro e impacto maiores (obús de veículo) ou menores
    // (tracer de infantaria) sem tocar dano, velocidade nem raio
    // de acerto. São resetados para 1 a cada reuso do pool, então
    // um tiro de veículo nunca vaza para o próximo tiro comum.
    // Baixa e "reduzir clarões" continuam cortando por cima disto
    // (ver ConfigurarRastro/AplicarVisualBrilho/Impacto).
    public EstiloVisualProjetil estiloVisual =
        EstiloVisualProjetil.Feixe;
    public float fatorHaloTiro = 1f;
    public float fatorRastroTiro = 1f;
    public float escalaImpactoTiro = 1f;

    // Pilhas do pool: esfera por código (tropa/guarda/inimigo e reserva
    // do líder/torre sem prefab) e prefab (líder/torres). Tetos altos o
    // bastante para o tiroteio inteiro reusar, sem crescer sem fim.
    public const long ChavePoolEsfera = -101;
    public const int PreaquecerEsfera = 20;
    public const int MaximoPoolEsfera = 96;
    public const int PreaquecerPrefab = 10;
    public const int MaximoPoolPrefab = 48;

    public static long ChavePoolPrefab(GameObject prefab)
    {
        // Deslocamento grande: nunca colide com as chaves negativas dos
        // tipos por código, e cada prefab tem a sua pilha.
        return 4000000000L + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(prefab);
    }

    private Color corProjetil = Color.cyan;
    private bool corDefinida = false;
    private Transform brilhoProjetil;
    private MeshRenderer renderizadorBrilho;
    private float escalaBrilhoBase = 2.1f;
    // Compensação por eixo do halo: projétil esticado (tracer
    // 0,17 x 0,62) não pode esticar o halo junto — o halo fica
    // redondo no mundo e o pulso multiplica esta compensação.
    private Vector3 compensacaoHalo = Vector3.one;
    private float fasePulso = 0f;
    private float amplitudePulso = 0.20f;
    // Alvos já acertados por ESTE tiro (perfurante/ricochete não
    // acerta o mesmo duas vezes). Referências diretas, sem
    // identidade por referencia; array fixo reusado, sem alocar.
    private readonly Component[] alvosJaAcertados = new Component[6];
    private int qtdAlvosJaAcertados = 0;
    // Buffers reutilizaveis do dano em area (snapshot sem alocar:
    // ver AplicarDanoArea). Crescem so se a batalha passar do
    // tamanho inicial e as referencias sao limpas apos o uso,
    // para o projetil do pool nao segurar tropa ja destruida.
    private TropaController[] bufferTropasArea =
        new TropaController[64];
    private GuardaNeutro[] bufferGuardasArea =
        new GuardaNeutro[16];
    private BaseController[] bufferBasesArea =
        new BaseController[16];
    // Clone unico do material do prefab (cor por tiro sem clonar
    // material a cada disparo: ver AplicarCor).
    private Material materialPrefabProprio;
    private float faseOnda = 0f;
    private Component alvoPerseguicao;
    private float timerBuscaPerseguicao = 0f;
    // Rastro macio atrás do tiro-esfera (criado uma vez na fábrica do
    // pool; o projétil de prefab mantém o rastro que já tiver). O
    // gradiente e as chaves são reusados a cada tiro, sem alocar.
    private TrailRenderer rastroProprio;
    private readonly Gradient gradienteRastro = new Gradient();
    private readonly GradientColorKey[] chavesCorRastro =
        new GradientColorKey[3];
    private readonly GradientAlphaKey[] chavesAlfaRastro =
        new GradientAlphaKey[3];
    // Pecas do missil (aletas + chama), criadas uma vez e
    // ligadas/desligadas conforme o estilo de cada tiro reusado.
    private Transform pecasMissil;
    private Transform chamaMissil;
    private MeshRenderer[] renderizadoresAletas;
    private MeshRenderer renderizadorChama;
    private float diametroVisual = 0.35f;
    private float comprimentoVisual = 0.35f;

    // Estado do pool/reuso.
    private long chavePool = 0;      // 0 = fora do pool (objeto da cena)
    private int maximoPool = 0;
    private bool emUso = false;      // voando agora (ativo e configurado)
    private int quadroAtivacao = -1; // quadro do tiro (não anda nele)
    private float tempoRestante = 0f;
    // Padrões da origem (prefab ou esfera), capturados na criação.
    private bool padroesCapturados = false;
    private float velocidadePadrao = 24f;
    private float danoPadrao = 15f;
    private float tempoVidaPadrao = 3f;
    private Vector3 escalaPadrao = Vector3.one;
    // Componentes em cache (nada de GetComponent por tiro/quadro).
    private MeshRenderer renderizadorPrincipal;
    private Rigidbody corpoRigido;
    private Collider[] colisores;
    private TrailRenderer[] rastros;
    private ParticleSystem[] sistemasFilhos;

    void Awake()
    {
        renderizadorPrincipal = GetComponentInChildren<MeshRenderer>(true);
        corpoRigido = GetComponent<Rigidbody>();
        colisores = GetComponentsInChildren<Collider>(true);
        rastros = GetComponentsInChildren<TrailRenderer>(true);
        sistemasFilhos = GetComponentsInChildren<ParticleSystem>(true);
        Transform brilhoExistente = transform.Find("Brilho_Projetil");
        if (brilhoExistente != null)
        {
            brilhoProjetil = brilhoExistente;
            renderizadorBrilho = brilhoExistente.GetComponent<MeshRenderer>();
        }
    }

    // Compatibilidade: projétil colocado na cena ou instanciado fora do
    // pool continua funcionando como antes (ativa sozinho no Start).
    // No pool, o Ativar() de quem atirou roda antes e o Start não faz nada.
    void Start()
    {
        if (emUso) return;
        CapturarPadroes();
        AtivarInterno(false);
    }

    private void CapturarPadroes()
    {
        if (padroesCapturados) return;
        padroesCapturados = true;
        velocidadePadrao = velocidade;
        danoPadrao = dano;
        tempoVidaPadrao = tempoVida;
        escalaPadrao = transform.localScale;
    }

    // ------------------------------------------------------------- fábricas
    // Fábricas do pool: devolvem o objeto INATIVO e pronto para configurar.
    public static GameObject CriarEsferaParaPool()
    {
        GameObject esfera = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        esfera.name = "Projetil_Esfera";
        Destroy(esfera.GetComponent<Collider>());
        esfera.transform.localScale = Vector3.one * 0.35f;
        // Rastro antes do Projetil: o Awake dele já captura o
        // TrailRenderer no cache de rastros (limpeza a cada reuso).
        // Cor/largura/tempo certos são aplicados no Ativar de cada tiro.
        TrailRenderer rastro = esfera.AddComponent<TrailRenderer>();
        rastro.time = 0.14f;
        rastro.startWidth = 0.17f;
        rastro.endWidth = 0.02f;
        rastro.minVertexDistance = 0.08f;
        rastro.sharedMaterial = EfeitosOrbit.MaterialRastroProjetil();
        rastro.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        rastro.receiveShadows = false;
        Projetil p = esfera.AddComponent<Projetil>();
        p.rastroProprio = rastro;
        p.chavePool = ChavePoolEsfera;
        p.maximoPool = MaximoPoolEsfera;
        p.CapturarPadroes();
        // Halo já criado no pré-aquecimento (a cor/escala certas são
        // aplicadas no Ativar de cada tiro).
        p.GarantirBrilho();
        esfera.SetActive(false);
        return esfera;
    }

    public static GameObject CriarPrefabParaPool(GameObject prefab)
    {
        GameObject obj = Instantiate(prefab);
        // Rastro proprio tambem no prefab: sem ele o feixe do
        // lider/torre ficava so a bolinha do modelo. Se o prefab
        // ja trouxer rastro, ele e reconfigurado a cada tiro.
        TrailRenderer rastro = obj.GetComponentInChildren<TrailRenderer>(true);
        if (rastro == null)
        {
            rastro = obj.AddComponent<TrailRenderer>();
            rastro.time = 0.16f;
            rastro.startWidth = 0.20f;
            rastro.endWidth = 0.02f;
            rastro.minVertexDistance = 0.08f;
            rastro.sharedMaterial = EfeitosOrbit.MaterialRastroProjetil();
            rastro.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            rastro.receiveShadows = false;
        }
        Projetil p = obj.GetComponent<Projetil>();
        p.rastroProprio = rastro;
        if (p == null) p = obj.AddComponent<Projetil>();
        p.chavePool = ChavePoolPrefab(prefab);
        p.maximoPool = MaximoPoolPrefab;
        p.CapturarPadroes();
        obj.SetActive(false);
        return obj;
    }

    private static readonly Func<GameObject> fabricaEsfera =
        CriarEsferaParaPool;
    private static GameObject prefabEmCache;
    private static Func<GameObject> fabricaPrefabEmCache;

    // Pede um projétil-esfera inativo e resetado, na posição/rotação/
    // escala do tiro. Quem chama configura e ativa (Lancar ou Ativar).
    public static Projetil ObterEsfera(Vector3 posicao, Quaternion rotacao,
                                       float escala)
    {
        GameObject obj = PoolOrbit.Obter(ChavePoolEsfera, fabricaEsfera);
        Projetil p = obj.GetComponent<Projetil>();
        p.PrepararParaReuso(posicao, rotacao, Vector3.one * escala);
        return p;
    }

    // Idem para o projétil de prefab (escala é a do próprio prefab).
    public static Projetil ObterPrefab(GameObject prefab, Vector3 posicao,
                                       Quaternion rotacao)
    {
        if (prefabEmCache != prefab)
        {
            prefabEmCache = prefab;
            GameObject capturado = prefab;
            fabricaPrefabEmCache = () => CriarPrefabParaPool(capturado);
        }
        GameObject obj = PoolOrbit.Obter(ChavePoolPrefab(prefab),
                                         fabricaPrefabEmCache);
        Projetil p = obj.GetComponent<Projetil>();
        p.PrepararParaReuso(posicao, rotacao, p.escalaPadrao);
        return p;
    }

    // Reset completo antes de cada tiro: nenhum campo do tiro anterior
    // (dono, dano, velocidade, cor, tempo, escala, física, rastro) vaza
    // para o próximo. O objeto continua inativo até o Ativar().
    private void PrepararParaReuso(Vector3 posicao, Quaternion rotacao,
                                   Vector3 escala)
    {
        emUso = false;
        dono = BaseController.Dono.Jogador;
        dano = danoPadrao;
        velocidade = velocidadePadrao;
        direcao = Vector3.forward;
        tempoVida = tempoVidaPadrao;
        tempoRestante = tempoVidaPadrao;
        tiroAereo = false;
        corProjetil = Color.cyan;
        corDefinida = false;
        fasePulso = 0f;
        // Tipo de disparo: volta ao Comum de sempre (nada vaza).
        tipoProjetil = TipoProjetilOrbit.Comum;
        raioImpactoExtra = 0f;
        perfuracoesRestantes = 0;
        raioArea = 0f;
        fracaoDanoArea = 0f;
        perseguirGrausPorSegundo = 0f;
        alcancePerseguicao = 9f;
        amplitudeOnda = 0f;
        frequenciaOnda = 8f;
        faseOndaInicial = 0f;
        faseOnda = 0f;
        ricochetesRestantes = 0;
        alcanceRicochete = 7f;
        fragmentos = 0;
        fracaoDanoFragmento = 0.16f;
        estiloVisual = EstiloVisualProjetil.Feixe;
        fatorHaloTiro = 1f;
        fatorRastroTiro = 1f;
        escalaImpactoTiro = 1f;
        qtdAlvosJaAcertados = 0;
        for (int i = 0; i < alvosJaAcertados.Length; i++)
            alvosJaAcertados[i] = null;
        alvoPerseguicao = null;
        timerBuscaPerseguicao = 0f;

        transform.position = posicao;
        transform.rotation = rotacao;
        transform.localScale = escala;

        if (corpoRigido != null)
        {
            corpoRigido.linearVelocity = Vector3.zero;
            corpoRigido.angularVelocity = Vector3.zero;
        }
        if (colisores != null)
            for (int i = 0; i < colisores.Length; i++)
                if (colisores[i] != null) colisores[i].enabled = true;
        if (renderizadorPrincipal != null)
            renderizadorPrincipal.enabled = true;
        LimparRastrosEParticulas();
    }

    private void LimparRastrosEParticulas()
    {
        // Rastro proprio pode ter nascido depois do Awake
        // (prefab sem rastro): limpa ele direto tambem, senao
        // o risco do tiro anterior vaza para o proximo.
        if (rastroProprio != null) rastroProprio.Clear();
        if (rastros != null)
            for (int i = 0; i < rastros.Length; i++)
                if (rastros[i] != null) rastros[i].Clear();
        if (sistemasFilhos != null)
            for (int i = 0; i < sistemasFilhos.Length; i++)
                if (sistemasFilhos[i] != null)
                    sistemasFilhos[i].Stop(true,
                        ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    // Liga o projétil já configurado: cor (da facção se não veio cor
    // própria), halo, tempo de vida e ativação. É o antigo Start(),
    // rodando a cada tiro reusado.
    public void Ativar()
    {
        AtivarInterno(true);
    }

    private void AtivarInterno(bool aguardarQuadro)
    {
        if (emUso) return;
        emUso = true;
        // Objeto reusado ativado no meio do quadro poderia andar um
        // quadro antes do Instantiate antigo (que só tinha Update no
        // quadro seguinte): a guarda mantém o tempo do tiro igual.
        quadroAtivacao = aguardarQuadro ? Time.frameCount : -1;
        tempoRestante = tempoVida;
        fasePulso = 0f;
        faseOnda = faseOndaInicial;
        if (!corDefinida)
        {
            corProjetil = dono == BaseController.Dono.Jogador ? Color.cyan
                        : dono == BaseController.Dono.Inimigo ? new Color(1f, 0.35f, 0.2f)
                        : new Color(1f, 0.8f, 0.15f);
        }
        // Direção normalizada uma vez aqui (antes o Update normalizava
        // a cada quadro para cada tiro vivo).
        direcao = direcao.sqrMagnitude > 0.0001f
            ? direcao.normalized : Vector3.forward;
        // Feixe/missil apontam para onde voam (guarda e inimigo
        // nasciam com rotacao identidade: a esfera nao ligava,
        // o risco ligaria torto).
        transform.rotation = Quaternion.LookRotation(direcao);
        AplicarFormaVisual();
        AplicarVisualBrilho();
        ConfigurarRastro();
        gameObject.SetActive(true);
        LimparRastrosEParticulas();
        if (sistemasFilhos != null)
            for (int i = 0; i < sistemasFilhos.Length; i++)
                if (sistemasFilhos[i] != null) sistemasFilhos[i].Play();
    }

    // Rastro do tiro-esfera na cor da facção, afinando e sumindo na
    // ponta: o tiro se lê como risco de energia, não bolinha solta.
    // Na Baixa é mais curto e fraco (menos overdraw no Xbox) e
    // "reduzir clarões" amortece o alfa. Prefab sem rastro próprio
    // (rastroProprio null) fica como o prefab já era.
    private void ConfigurarRastro()
    {
        if (rastroProprio == null) return;
        OpcoesOrbit.GarantirCarregado();
        bool baixa = OpcoesOrbit.qualidadeGrafica <= 0;
        float fatorRastro = Mathf.Clamp(fatorRastroTiro, 0.4f, 1.8f);
        float tempoBase;
        float larguraBase;
        float alfaBase;
        Color corCabeca;
        Color corCauda;
        if (estiloVisual == EstiloVisualProjetil.Missil)
        {
            // Fumaca do motor: larga, cinza-clara, dura mais.
            tempoBase = baixa ? 0.28f : 0.45f;
            larguraBase = diametroVisual * 1.15f;
            alfaBase = 0.34f;
            corCabeca = Color.Lerp(corProjetil, Color.white, 0.65f);
            corCauda = new Color(0.75f, 0.78f, 0.82f);
        }
        else if (estiloVisual == EstiloVisualProjetil.Bola)
        {
            // Bola: rastro curto de energia atras da esfera.
            tempoBase = baixa ? 0.07f : 0.11f;
            larguraBase = diametroVisual * 0.85f;
            alfaBase = 0.55f;
            corCabeca = Color.Lerp(corProjetil, Color.white, 0.45f);
            corCauda = corProjetil;
        }
        else
        {
            // Feixe: cauda longa e brilhante (cabeca branco
            // quente -> cor da faccao -> some), o risco da foto.
            tempoBase = baixa ? 0.10f : 0.17f;
            larguraBase = diametroVisual * 1.70f;
            alfaBase = 0.80f;
            corCabeca = Color.Lerp(corProjetil, Color.white, 0.75f);
            corCauda = corProjetil;
        }
        rastroProprio.time = tempoBase * fatorRastro;
        rastroProprio.startWidth = Mathf.Clamp(
            larguraBase * fatorRastro, 0.07f, 0.55f);
        rastroProprio.endWidth = 0.015f;
        float alfa = alfaBase * (0.40f + 0.60f * OpcoesOrbit.FatorClaroes)
                   * (baixa ? 0.7f : 1f);
        chavesCorRastro[0] = new GradientColorKey(corCabeca, 0f);
        chavesCorRastro[1] = new GradientColorKey(corCauda, 0.35f);
        chavesCorRastro[2] = new GradientColorKey(corCauda, 1f);
        chavesAlfaRastro[0] = new GradientAlphaKey(alfa, 0f);
        chavesAlfaRastro[1] = new GradientAlphaKey(alfa * 0.55f, 0.35f);
        chavesAlfaRastro[2] = new GradientAlphaKey(0f, 1f);
        gradienteRastro.SetKeys(chavesCorRastro, chavesAlfaRastro);
        rastroProprio.colorGradient = gradienteRastro;
        rastroProprio.emitting = true;
    }

    // Forma do tiro conforme o estilo, a partir do diametro que
    // quem atirou pediu na escala (0,35 lider, 0,44 veiculo...):
    // feixe estica na direcao do voo, bola fica redonda e missil
    // vira corpo comprido com aletas e chama atras. So visual:
    // dano, velocidade e raio de acerto nao mudam.
    private void AplicarFormaVisual()
    {
        Vector3 escala = transform.localScale;
        float d = Mathf.Max(0.05f,
            Mathf.Max(Mathf.Abs(escala.x), Mathf.Abs(escala.y)));
        diametroVisual = d;
        if (estiloVisual == EstiloVisualProjetil.Bola)
        {
            comprimentoVisual = d * 1.10f;
            transform.localScale = Vector3.one * comprimentoVisual;
            diametroVisual = comprimentoVisual;
        }
        else if (estiloVisual == EstiloVisualProjetil.Missil)
        {
            float grossura = Mathf.Clamp(d * 0.80f, 0.17f, 0.42f);
            comprimentoVisual = Mathf.Clamp(d * 3.6f, 1.05f, 1.55f);
            diametroVisual = grossura;
            transform.localScale = new Vector3(grossura, grossura,
                comprimentoVisual);
        }
        else
        {
            float grossura = Mathf.Clamp(d * 0.58f, 0.09f, 0.34f);
            // Comprimento pelo ritmo do tiro: rapido risca mais
            // longe, pesado/lento risca curto e grosso.
            comprimentoVisual = Mathf.Clamp(
                velocidade * 0.085f, 1.5f, 3.3f)
                * Mathf.Clamp(fatorRastroTiro, 0.7f, 1.4f);
            diametroVisual = grossura;
            transform.localScale = new Vector3(grossura, grossura,
                comprimentoVisual);
        }
        GarantirPecasMissil();
        if (pecasMissil != null)
        {
            bool ehMissil =
                estiloVisual == EstiloVisualProjetil.Missil;
            pecasMissil.gameObject.SetActive(ehMissil);
            if (ehMissil)
            {
                // Pecas em unidades do mundo, compensando a
                // escala esticada da raiz (esfera de diametro 1).
                float gx = diametroVisual;
                float gz = comprimentoVisual;
                pecasMissil.localPosition = Vector3.zero;
                pecasMissil.localRotation = Quaternion.identity;
                pecasMissil.localScale = new Vector3(1f / gx,
                    1f / gx, 1f / gz);
                if (renderizadoresAletas != null)
                    for (int i = 0; i < renderizadoresAletas.Length; i++)
                        if (renderizadoresAletas[i] != null)
                        {
                            renderizadoresAletas[i].transform
                                .localPosition = new Vector3(0f, 0f,
                                    -comprimentoVisual * 0.36f);
                            renderizadoresAletas[i].sharedMaterial =
                                ModeloOrbit.MaterialCor(corProjetil);
                        }
                if (chamaMissil != null)
                    chamaMissil.localPosition = new Vector3(0f, 0f,
                        -comprimentoVisual * 0.62f);
                if (renderizadorChama != null)
                    renderizadorChama.sharedMaterial =
                        ModeloOrbit.MaterialEmissivo(
                            new Color(1f, 0.55f, 0.15f), 2.4f);
            }
        }
    }

    private void GarantirPecasMissil()
    {
        if (pecasMissil != null) return;
        GameObject raiz = new GameObject("Pecas_Missil");
        raiz.transform.SetParent(transform, false);
        pecasMissil = raiz.transform;
        // Duas aletas cruzadas na traseira (caixas finas).
        renderizadoresAletas = new MeshRenderer[2];
        for (int i = 0; i < 2; i++)
        {
            GameObject aleta = GameObject.CreatePrimitive(
                PrimitiveType.Cube);
            aleta.name = "Aleta_Missil_" + i;
            Destroy(aleta.GetComponent<Collider>());
            aleta.transform.SetParent(pecasMissil, false);
            aleta.transform.localPosition =
                new Vector3(0f, 0f, -comprimentoVisual * 0.36f);
            aleta.transform.localScale = i == 0
                ? new Vector3(0.62f, 0.05f, 0.38f)
                : new Vector3(0.05f, 0.62f, 0.38f);
            MeshRenderer mr = aleta.GetComponent<MeshRenderer>();
            mr.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            renderizadoresAletas[i] = mr;
        }
        // Chama do motor: esfera esticada atras do corpo.
        GameObject chama = GameObject.CreatePrimitive(
            PrimitiveType.Sphere);
        chama.name = "Chama_Missil";
        Destroy(chama.GetComponent<Collider>());
        chama.transform.SetParent(pecasMissil, false);
        chama.transform.localPosition =
            new Vector3(0f, 0f, -comprimentoVisual * 0.62f);
        chama.transform.localScale = new Vector3(0.30f, 0.30f, 0.72f);
        renderizadorChama = chama.GetComponent<MeshRenderer>();
        renderizadorChama.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        renderizadorChama.receiveShadows = false;
        chamaMissil = chama.transform;
        raiz.SetActive(false);
    }

    // Fim do tiro (impacto ou tempo de vida): volta para a pilha em vez
    // de Destroy. Fora do pool (objeto da cena), destrói como antes.
    private void DevolverAoPool()
    {
        if (!emUso) return;
        emUso = false;
        LimparRastrosEParticulas();
        if (chavePool == 0)
        {
            Destroy(gameObject);
            return;
        }
        PoolOrbit.Devolver(chavePool, gameObject, maximoPool);
    }

    // Núcleo emissivo + halo transparente pulsante ao redor do tiro.
    // Com "reduzir clarões" o núcleo emite menos, o halo fica mais
    // fraco e o pulso quase para; na Baixa o halo também enfraquece
    // (dezenas de esferas transparentes voando = overdraw no Xbox).
    private void AplicarVisualBrilho()
    {
        OpcoesOrbit.GarantirCarregado();
        float fatorClaroes = OpcoesOrbit.FatorClaroes;
        amplitudePulso = 0.20f * (0.35f + 0.65f * fatorClaroes);
        MeshRenderer mr = renderizadorPrincipal;
        if (mr != null && mr.transform == transform)
        {
            // Feixe com nucleo branco quente; missil com corpo
            // metalico tingido; bola na cor pura brilhando.
            Color corNucleo = estiloVisual
                    == EstiloVisualProjetil.Feixe
                ? Color.Lerp(corProjetil, Color.white, 0.62f)
                : estiloVisual == EstiloVisualProjetil.Missil
                    ? Color.Lerp(corProjetil,
                        new Color(0.35f, 0.37f, 0.40f), 0.55f)
                    : corProjetil;
            float brilhoNucleo = estiloVisual
                    == EstiloVisualProjetil.Feixe
                ? 2.1f + 0.6f * fatorClaroes
                : estiloVisual == EstiloVisualProjetil.Missil
                    ? 0.55f
                    : 1.35f + 0.55f * fatorClaroes;
            // sharedMaterial: o material ja e compartilhado (cache
            // do ModeloOrbit); .material clonaria um por tiro.
            mr.sharedMaterial = ModeloOrbit.MaterialEmissivo(
                corNucleo, brilhoNucleo);
        }
        else if (mr != null)
        {
            // Prefab com modelo próprio: mantém a malha, só tinge suave.
            // (Antes de criar o halo, para o halo não entrar na captura
            // de cores originais do tingimento.)
            ModeloOrbit.Tingir(gameObject, corProjetil, 0.45f);
        }

        GarantirBrilho();
        if (brilhoProjetil != null)
        {
            brilhoProjetil.localPosition = Vector3.zero;
            brilhoProjetil.localRotation = Quaternion.identity;
            // Halo com ~0,78 m no mundo, qualquer que seja a escala do
            // tiro (recalculado a cada reuso: a mesma esfera serve para
            // tropa 0,28, guarda 0,30, inimigo 0,35, torre 0,55...),
            // vezes o fator da categoria (obús maior, tracer menor;
            // só o tamanho — o alfa segue cortado por Baixa/clarões).
            // Halo no tamanho do estilo: feixe com halo esticado
            // ao longo do risco (nao uma bolha redonda no meio),
            // bola com halo redondo maior, missil so na cabeca.
            float fatorHalo = Mathf.Clamp(fatorHaloTiro, 0.4f, 1.6f);
            float haloLargura;
            float haloComprimento;
            if (estiloVisual == EstiloVisualProjetil.Feixe)
            {
                haloLargura = Mathf.Clamp(
                    diametroVisual * 3.0f, 0.42f, 0.95f) * fatorHalo;
                haloComprimento = comprimentoVisual * 0.92f;
            }
            else if (estiloVisual == EstiloVisualProjetil.Missil)
            {
                haloLargura = Mathf.Clamp(
                    diametroVisual * 2.2f, 0.40f, 0.80f) * fatorHalo;
                haloComprimento = haloLargura;
            }
            else
            {
                haloLargura = Mathf.Max(0.62f,
                    diametroVisual * 2.1f) * fatorHalo;
                haloComprimento = haloLargura;
            }
            escalaBrilhoBase = 1f;
            compensacaoHalo = new Vector3(
                haloLargura / Mathf.Max(0.01f,
                    Mathf.Abs(transform.lossyScale.x)),
                haloLargura / Mathf.Max(0.01f,
                    Mathf.Abs(transform.lossyScale.y)),
                haloComprimento / Mathf.Max(0.01f,
                    Mathf.Abs(transform.lossyScale.z)));
            brilhoProjetil.localScale = compensacaoHalo;
            if (renderizadorBrilho != null)
            {
                float alfaHalo = (estiloVisual
                        == EstiloVisualProjetil.Feixe ? 0.20f
                        : estiloVisual
                        == EstiloVisualProjetil.Missil ? 0.14f
                        : 0.28f)
                    * (0.45f + 0.55f * fatorClaroes)
                    * (OpcoesOrbit.qualidadeGrafica <= 0 ? 0.65f : 1f);
                renderizadorBrilho.sharedMaterial =
                    ModeloOrbit.MaterialTransparente(
                        new Color(corProjetil.r, corProjetil.g,
                                  corProjetil.b, alfaHalo));
                renderizadorBrilho.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                renderizadorBrilho.receiveShadows = false;
                renderizadorBrilho.enabled = true;
            }
        }
    }

    private void GarantirBrilho()
    {
        if (brilhoProjetil != null) return;
        GameObject brilho = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        brilho.name = "Brilho_Projetil";
        Destroy(brilho.GetComponent<Collider>());
        brilho.transform.SetParent(transform, false);
        brilho.transform.localPosition = Vector3.zero;
        float escalaRaiz = Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.x));
        escalaBrilhoBase = 0.78f / escalaRaiz;
        brilho.transform.localScale = Vector3.one * escalaBrilhoBase;
        renderizadorBrilho = brilho.GetComponent<MeshRenderer>();
        renderizadorBrilho.sharedMaterial = ModeloOrbit.MaterialTransparente(
            new Color(corProjetil.r, corProjetil.g, corProjetil.b, 0.28f));
        renderizadorBrilho.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        renderizadorBrilho.receiveShadows = false;
        brilhoProjetil = brilho.transform;
    }

    // Acerto: faíscas + flashzinho no ponto do impacto, depois volta
    // para a pilha (antes: Destroy).
    private void Impacto()
    {
        if (!emUso) return;
        // Escala da categoria: impacto de obús estoura maior, o
        // de tracer é um estalo pequeno (Faiscas/FlashImpacto já
        // cortam na Baixa e amortecem com "reduzir clarões").
        float escalaImpacto = Mathf.Clamp(escalaImpactoTiro, 0.4f, 1.8f);
        EfeitosOrbit.Faiscas(transform.position, corProjetil,
            Mathf.RoundToInt(10f * escalaImpacto));
        EfeitosOrbit.FlashImpacto(transform.position, corProjetil,
            0.85f * escalaImpacto);
        // Baque seco do acerto, baixinho e com trava/reserva de vozes
        // no SonsOrbit: textura de batalha sem virar chiado no Xbox.
        SonsOrbit.TocarPosicional(SonsOrbit.Som.Impacto,
            0.35f * Mathf.Clamp(escalaImpacto, 0.7f, 1.3f),
            transform.position);
        DevolverAoPool();
    }

    // Preset do tipo de disparo. Chamar DEPOIS de ObterEsfera/
    // ObterPrefab e ANTES do Ativar/Lancar; quem atira pode
    // sobrescrever os campos públicos depois (o líder faz isso
    // por personagem). Sem cor, vale a cor da facção de sempre.
    public void ConfigurarTipo(TipoProjetilOrbit tipo)
    {
        tipoProjetil = tipo;
        raioImpactoExtra = 0f;
        perfuracoesRestantes = 0;
        raioArea = 0f;
        fracaoDanoArea = 0f;
        perseguirGrausPorSegundo = 0f;
        alcancePerseguicao = 9f;
        amplitudeOnda = 0f;
        frequenciaOnda = 8f;
        ricochetesRestantes = 0;
        alcanceRicochete = 7f;
        fragmentos = 0;
        fracaoDanoFragmento = 0.16f;
        fatorHaloTiro = 1f;
        fatorRastroTiro = 1f;
        escalaImpactoTiro = 1f;
        switch (tipo)
        {
            case TipoProjetilOrbit.Rapido:
                raioImpactoExtra = -0.04f;
                fatorHaloTiro = 0.80f;
                fatorRastroTiro = 0.85f;
                escalaImpactoTiro = 0.75f;
                break;
            case TipoProjetilOrbit.Perfurante:
                perfuracoesRestantes = 1;
                raioImpactoExtra = 0.04f;
                fatorHaloTiro = 1.05f;
                break;
            case TipoProjetilOrbit.Area:
                raioArea = 2.2f;
                fracaoDanoArea = 0.45f;
                fatorHaloTiro = 1.25f;
                fatorRastroTiro = 1.20f;
                escalaImpactoTiro = 1.30f;
                break;
            case TipoProjetilOrbit.Pesado:
                raioImpactoExtra = 0.22f;
                raioArea = 2.6f;
                fracaoDanoArea = 0.35f;
                fatorHaloTiro = 1.45f;
                fatorRastroTiro = 1.40f;
                escalaImpactoTiro = 1.50f;
                break;
            case TipoProjetilOrbit.Perseguidor:
                perseguirGrausPorSegundo = 55f;
                alcancePerseguicao = 9f;
                break;
            case TipoProjetilOrbit.Ondulante:
                amplitudeOnda = 4.5f;
                frequenciaOnda = 8f;
                fatorHaloTiro = 1.10f;
                break;
            case TipoProjetilOrbit.Ricochete:
                ricochetesRestantes = 1;
                alcanceRicochete = 7f;
                fatorHaloTiro = 1.10f;
                break;
            case TipoProjetilOrbit.Fragmentavel:
                fragmentos = 4;
                fracaoDanoFragmento = 0.16f;
                fatorHaloTiro = 1.10f;
                break;
        }
    }

    public void ConfigurarTipo(TipoProjetilOrbit tipo, Color cor)
    {
        ConfigurarTipo(tipo);
        corProjetil = cor;
        corDefinida = true;
    }

    private bool JaAcertou(Component alvo)
    {
        // Tiro comum (sem perfurar/ricochetear) nunca tem
        // acertados: sai sem varrer nada.
        if (qtdAlvosJaAcertados == 0) return false;
        for (int i = 0; i < qtdAlvosJaAcertados; i++)
            if (alvosJaAcertados[i] == alvo) return true;
        return false;
    }

    private void RegistrarAlvoAcertado(Component alvo)
    {
        if (alvo == null || JaAcertou(alvo)) return;
        if (qtdAlvosJaAcertados < alvosJaAcertados.Length)
            alvosJaAcertados[qtdAlvosJaAcertados++] = alvo;
    }

    private static Vector3 PosicaoDoAlvo(Component alvo)
    {
        TropaController tropa = alvo as TropaController;
        if (tropa != null) return tropa.posicaoCache;
        GuardaNeutro guarda = alvo as GuardaNeutro;
        if (guarda != null) return guarda.posicaoCache;
        return alvo.transform.position;
    }

    // Alvo válido para perseguir/ricochetear: MESMAS regras de
    // plano do impacto (aéreo só nave voando; solo só chão).
    // Base fica de fora de propósito: perseguir/ricochetear para
    // a base viraria dano garantido em estrutura.
    private bool AlvoPerseguivel(Component alvo)
    {
        if (alvo == null || JaAcertou(alvo)) return false;
        if (tiroAereo)
        {
            InimigoIA ini = alvo as InimigoIA;
            if (ini != null)
                return dono == BaseController.Dono.Jogador
                    && ini.estaVoando && !ini.estaMorto
                    && ini.gameObject.activeInHierarchy;
            LiderController jog = alvo as LiderController;
            if (jog != null)
                return dono == BaseController.Dono.Inimigo
                    && jog.estaVoando && !jog.estaMorto;
            return false;
        }
        TropaController tropa = alvo as TropaController;
        if (tropa != null)
            return tropa.dono != dono && !tropa.sendoCarregada;
        if (alvo is GuardaNeutro)
            return dono != BaseController.Dono.Neutro;
        InimigoIA iniSolo = alvo as InimigoIA;
        if (iniSolo != null)
            return dono == BaseController.Dono.Jogador
                && !iniSolo.estaVoando && !iniSolo.estaMorto
                && iniSolo.gameObject.activeInHierarchy;
        LiderController jogSolo = alvo as LiderController;
        if (jogSolo != null)
            return dono != BaseController.Dono.Jogador
                && !jogSolo.estaVoando && !jogSolo.estaMorto;
        return false;
    }

    // Inimigo perseguível mais perto da origem (e, se pedir, na
    // frente do tiro: perseguidor não faz meia-volta).
    private bool AcharAlvoMaisProximo(Vector3 origem, float alcance,
                                      bool exigirFrente,
                                      out Component alvo)
    {
        alvo = null;
        float melhorDist2 = alcance * alcance;
        // Candidatos: tropas, guardas e os dois líderes.
        // Laço por índice, sem enumerador: se a lista mudar no
        // meio da varredura, não estoura "Collection was modified".
        for (int i = 0; i < RegistroOrbit.Tropas.Count; i++)
        {
            TropaController tropa = RegistroOrbit.Tropas[i];
            if (tropa == null || !AlvoPerseguivel(tropa)) continue;
            float d2 = Dist2Plana(origem, tropa.posicaoCache);
            if (d2 < melhorDist2 && FrenteOk(origem,
                    tropa.posicaoCache, exigirFrente))
            { melhorDist2 = d2; alvo = tropa; }
        }
        for (int i = 0; i < RegistroOrbit.Guardas.Count; i++)
        {
            GuardaNeutro guarda = RegistroOrbit.Guardas[i];
            if (guarda == null || !AlvoPerseguivel(guarda)) continue;
            float d2 = Dist2Plana(origem, guarda.posicaoCache);
            if (d2 < melhorDist2 && FrenteOk(origem,
                    guarda.posicaoCache, exigirFrente))
            { melhorDist2 = d2; alvo = guarda; }
        }
        InimigoIA ini = RegistroOrbit.Inimigo;
        if (ini != null && AlvoPerseguivel(ini))
        {
            float d2 = Dist2Plana(origem, ini.transform.position);
            if (d2 < melhorDist2 && FrenteOk(origem,
                    ini.transform.position, exigirFrente))
            { melhorDist2 = d2; alvo = ini; }
        }
        LiderController jog = RegistroOrbit.Lider;
        if (jog != null && AlvoPerseguivel(jog))
        {
            float d2 = Dist2Plana(origem, jog.transform.position);
            if (d2 < melhorDist2 && FrenteOk(origem,
                    jog.transform.position, exigirFrente))
            { melhorDist2 = d2; alvo = jog; }
        }
        return alvo != null;
    }

    private static float Dist2Plana(Vector3 a, Vector3 b)
    {
        float dx = b.x - a.x;
        float dz = b.z - a.z;
        return dx * dx + dz * dz;
    }

    private bool FrenteOk(Vector3 origem, Vector3 posAlvo,
                          bool exigirFrente)
    {
        if (!exigirFrente) return true;
        Vector3 paraAlvo = new Vector3(posAlvo.x - origem.x, 0f,
                                       posAlvo.z - origem.z);
        return paraAlvo.sqrMagnitude < 0.01f
            || Vector3.Dot(direcao, paraAlvo.normalized) > 0.15f;
    }

    // Curva limitada atrás do alvo (busca em tick de 0,08 s: são
    // poucos projéteis perseguidores vivos, mas a varredura de
    // tropas não precisa rodar a cada quadro no Xbox).
    private void AtualizarPerseguicao(float dt)
    {
        if (perseguirGrausPorSegundo <= 0f) return;
        timerBuscaPerseguicao -= dt;
        if (timerBuscaPerseguicao <= 0f)
        {
            timerBuscaPerseguicao = 0.08f;
            if (!AlvoPerseguivel(alvoPerseguicao))
                AcharAlvoMaisProximo(transform.position,
                    alcancePerseguicao, true, out alvoPerseguicao);
        }
        if (!AlvoPerseguivel(alvoPerseguicao))
        {
            alvoPerseguicao = null;
            return;
        }
        Vector3 posAlvo = PosicaoDoAlvo(alvoPerseguicao);
        Vector3 paraAlvo = new Vector3(
            posAlvo.x - transform.position.x, 0f,
            posAlvo.z - transform.position.z);
        if (paraAlvo.sqrMagnitude < 0.01f) return;
        direcao = Vector3.RotateTowards(direcao,
            paraAlvo.normalized,
            perseguirGrausPorSegundo * Mathf.Deg2Rad * dt, 0f)
            .normalized;
        transform.rotation = Quaternion.LookRotation(direcao);
    }

    // Dano em área do impacto FINAL (quem levou o tiro direto não
    // leva a área junto). Mesmas regras de plano/dono do impacto;
    // base só no tiro de solo e fora da Sobrevivência, como antes.
    // O anel visual é o OndaChoque de sempre (Baixa corta a esfera,
    // "reduzir clarões" amortece o alfa).
    private void AplicarDanoArea(Component excluir)
    {
        if (raioArea <= 0f || fracaoDanoArea <= 0f) return;
        float danoArea = dano * fracaoDanoArea;
        float raio2 = raioArea * raioArea;
        Vector3 centro = transform.position;
        EfeitosOrbit.OndaChoque(centro, corProjetil, raioArea, 0.40f);
        if (tiroAereo)
        {
            InimigoIA ini = RegistroOrbit.Inimigo;
            if (dono == BaseController.Dono.Jogador && ini != null
                && ini != excluir && ini.estaVoando && !ini.estaMorto
                && Dist2Plana(centro, ini.transform.position) <= raio2)
                ini.ReceberDano(danoArea);
            LiderController jog = RegistroOrbit.Lider;
            if (dono == BaseController.Dono.Inimigo && jog != null
                && jog != excluir && jog.estaVoando && !jog.estaMorto
                && Dist2Plana(centro, jog.transform.position) <= raio2)
                jog.ReceberDano(danoArea);
            return;
        }
        // Snapshot da lista num buffer reutilizavel (antes
        // ToArray()/Clone() alocando a cada explosao): o dano em
        // area pode matar a tropa, e a morte remove ela de
        // RegistroOrbit.Tropas na hora -- sem o snapshot, o laco
        // estourava "Collection was modified" (Console 24/12,
        // RegistrarImpacto -> AplicarDanoArea). A semantica e a
        // mesma da copia: quem entra/sai da lista durante o dano
        // nao muda quem este impacto alcanca.
        int qtdTropasArea = RegistroOrbit.Tropas.Count;
        if (bufferTropasArea.Length < qtdTropasArea)
            Array.Resize(ref bufferTropasArea, qtdTropasArea);
        RegistroOrbit.Tropas.CopyTo(bufferTropasArea);
        for (int i = 0; i < qtdTropasArea; i++)
        {
            TropaController tropa = bufferTropasArea[i];
            if (tropa == null || tropa == excluir
                || tropa.dono == dono || tropa.sendoCarregada) continue;
            if (Dist2Plana(centro, tropa.posicaoCache) <= raio2)
                tropa.ReceberDano(danoArea);
        }
        Array.Clear(bufferTropasArea, 0, qtdTropasArea);
        if (dono != BaseController.Dono.Neutro)
        {
            int qtdGuardasArea = RegistroOrbit.Guardas.Count;
            if (bufferGuardasArea.Length < qtdGuardasArea)
                Array.Resize(ref bufferGuardasArea, qtdGuardasArea);
            RegistroOrbit.Guardas.CopyTo(bufferGuardasArea);
            for (int i = 0; i < qtdGuardasArea; i++)
            {
                GuardaNeutro guarda = bufferGuardasArea[i];
                if (guarda == null || guarda == excluir) continue;
                if (Dist2Plana(centro, guarda.posicaoCache) <= raio2)
                    guarda.ReceberDano(danoArea, dono);
            }
            Array.Clear(bufferGuardasArea, 0, qtdGuardasArea);
        }
        InimigoIA iniSolo = RegistroOrbit.Inimigo;
        if (dono == BaseController.Dono.Jogador && iniSolo != null
            && iniSolo != excluir && !iniSolo.estaVoando
            && !iniSolo.estaMorto
            && Dist2Plana(centro, iniSolo.transform.position) <= raio2)
            iniSolo.ReceberDano(danoArea);
        LiderController jogSolo = RegistroOrbit.Lider;
        if (dono != BaseController.Dono.Jogador && jogSolo != null
            && jogSolo != excluir && !jogSolo.estaVoando
            && !jogSolo.estaMorto
            && Dist2Plana(centro, jogSolo.transform.position) <= raio2)
            jogSolo.ReceberDano(danoArea);
        if (GameManager.Instance != null
            && GameManager.Instance.todasAsBases != null)
        {
            // Mesmo snapshot em buffer das tropas/guardas acima
            // (antes Clone() do array a cada explosao).
            BaseController[] basesArea =
                GameManager.Instance.todasAsBases;
            int qtdBasesArea = basesArea.Length;
            if (bufferBasesArea.Length < qtdBasesArea)
                Array.Resize(ref bufferBasesArea, qtdBasesArea);
            Array.Copy(basesArea, bufferBasesArea, qtdBasesArea);
            for (int i = 0; i < qtdBasesArea; i++)
            {
                BaseController b = bufferBasesArea[i];
                if (b == null || b == excluir
                    || !b.gameObject.activeInHierarchy
                    || b.dono == dono
                    // Posto neutralizado/em disputa: invulneravel
                    // (captura e por infantaria no anel).
                    || b.postoNeutralizado) continue;
                if (GameManager.modoSelecionado
                        == GameManager.ModoJogo.Sobrevivencia
                    && !b.ehBaseCentral) continue;
                if (Dist2Plana(centro, b.transform.position) <= raio2)
                    b.ReceberDano(danoArea, dono);
            }
            Array.Clear(bufferBasesArea, 0, qtdBasesArea);
        }
    }

    // Estilhaços do impacto final: projéteis COMUNS curtos em
    // volta (sem área/fragmento de novo, sem corrente).
    private void LancarFragmentos()
    {
        if (fragmentos <= 0 || fracaoDanoFragmento <= 0f) return;
        int qtd = Mathf.Clamp(fragmentos, 1, 8);
        for (int i = 0; i < qtd; i++)
        {
            Vector3 dirFrag = Quaternion.Euler(0f,
                i * (360f / qtd) + 22f, 0f) * Vector3.forward;
            Projetil frag = ObterEsfera(
                transform.position + dirFrag * 0.55f,
                Quaternion.LookRotation(dirFrag), 0.23f);
            frag.ConfigurarTipo(TipoProjetilOrbit.Comum, corProjetil);
            frag.dono = dono;
            frag.dano = dano * fracaoDanoFragmento;
            frag.direcao = dirFrag;
            frag.velocidade = Mathf.Max(10f, velocidade * 0.72f);
            frag.tempoVida = 0.55f;
            frag.tiroAereo = tiroAereo;
            frag.fatorHaloTiro = 0.75f;
            frag.Ativar();
        }
    }

    // Registra um acerto já com o dano direto aplicado. Devolve
    // true sempre (para a checagem deste subpasso): ou o tiro
    // acabou (área + fragmentos + impacto), ou perfurou/
    // ricocheteou e continua voando sem reacertar o mesmo alvo.
    // Base sempre para o tiro (estrutura não perfura nem salta).
    private bool RegistrarImpacto(Component alvo, bool ehBase)
    {
        if (!ehBase && ricochetesRestantes > 0)
        {
            RegistrarAlvoAcertado(alvo);
            Component proximo;
            if (AcharAlvoMaisProximo(transform.position,
                    alcanceRicochete, false, out proximo))
            {
                ricochetesRestantes--;
                Vector3 posProximo = PosicaoDoAlvo(proximo);
                Vector3 novaDir = new Vector3(
                    posProximo.x - transform.position.x, 0f,
                    posProximo.z - transform.position.z);
                if (novaDir.sqrMagnitude > 0.01f)
                {
                    direcao = novaDir.normalized;
                    transform.rotation =
                        Quaternion.LookRotation(direcao);
                    alvoPerseguicao = null;
                    EfeitosOrbit.Faiscas(transform.position,
                        corProjetil, 6);
                    return true;
                }
            }
        }
        if (!ehBase && perfuracoesRestantes > 0)
        {
            RegistrarAlvoAcertado(alvo);
            perfuracoesRestantes--;
            EfeitosOrbit.Faiscas(transform.position, corProjetil, 6);
            return true;
        }
        AplicarDanoArea(alvo);
        LancarFragmentos();
        Impacto();
        return true;
    }

    public void Lancar(Vector3 dir, float danoProj, BaseController.Dono donoProj)
    {
        direcao = dir.normalized;
        dano = danoProj;
        dono = donoProj;
        tiroAereo = (transform.position.y - MapaTerrenoOrbit.AlturaSolo(transform.position) > 2.5f);
        Ativar();
    }

    public void Lancar(Vector3 dir, BaseController.Dono donoProj, float danoProj)
    {
        direcao = dir.normalized;
        dano = danoProj;
        dono = donoProj;
        tiroAereo = (transform.position.y - MapaTerrenoOrbit.AlturaSolo(transform.position) > 2.5f);
        Ativar();
    }

    public void Lancar(Vector3 dir, float danoProj, BaseController.Dono donoProj, Color corProj)
    {
        direcao = dir.normalized;
        dano = danoProj;
        dono = donoProj;
        tiroAereo = (transform.position.y - MapaTerrenoOrbit.AlturaSolo(transform.position) > 2.5f);
        AplicarCor(corProj);
        Ativar();
    }

    public void Lancar(Vector3 dir, BaseController.Dono donoProj, float danoProj, Color corProj)
    {
        direcao = dir.normalized;
        dano = danoProj;
        dono = donoProj;
        tiroAereo = (transform.position.y - MapaTerrenoOrbit.AlturaSolo(transform.position) > 2.5f);
        AplicarCor(corProj);
        Ativar();
    }

    public void Lancar(Vector3 dir, float velProj, float danoProj, BaseController.Dono donoProj)
    {
        direcao = dir.normalized;
        velocidade = velProj;
        dano = danoProj;
        dono = donoProj;
        tiroAereo = (transform.position.y - MapaTerrenoOrbit.AlturaSolo(transform.position) > 2.5f);
        Ativar();
    }

    private void AplicarCor(Color cor)
    {
        corProjetil = cor;
        corDefinida = true;
        MeshRenderer mr = renderizadorPrincipal;
        if (mr != null && mr.transform == transform)
            // sharedMaterial: material do cache compartilhado,
            // sem o clone que .material fazia a cada tiro.
            mr.sharedMaterial =
                ModeloOrbit.MaterialEmissivo(cor, 1.7f);
        else if (mr != null)
        {
            // Prefab: a cor vai num clone UNICO deste projetil do
            // pool (criado na primeira vez e reusado nos tiros
            // seguintes), nao num clone novo por disparo nem no
            // material compartilhado do prefab (que tingiria
            // todos os tiros dele de uma vez).
            if (materialPrefabProprio == null)
                materialPrefabProprio = mr.sharedMaterial != null
                    ? new Material(mr.sharedMaterial)
                    : ModeloOrbit.MaterialCor(cor);
            materialPrefabProprio.color = cor;
            mr.sharedMaterial = materialPrefabProprio;
        }
    }

    void Update()
    {
        if (!emUso || Time.frameCount <= quadroAtivacao) return;
        if (brilhoProjetil != null)
        {
            fasePulso += Time.deltaTime * 22f;
            float pulso = escalaBrilhoBase *
                (1f + amplitudePulso * Mathf.Sin(fasePulso));
            brilhoProjetil.localScale = compensacaoHalo * pulso;
        }
        if (chamaMissil != null
            && estiloVisual == EstiloVisualProjetil.Missil)
        {
            float tremula = 0.85f + 0.30f * Mathf.Sin(
                Time.time * 55f + fasePulso * 7f);
            chamaMissil.localScale = new Vector3(0.30f, 0.30f,
                0.72f * tremula);
        }

        AtualizarPerseguicao(Time.deltaTime);

        // Anda em subpassos de no máximo ~0,55 m conferindo impacto em
        // cada um: em quadro lento no Xbox (tiro de torre a 32 m/s =
        // mais de 1 m por quadro) o tiro não atravessa a tropa sem
        // acertar. Em quadro normal é um passo só, igual a antes.
        float distanciaQuadro = velocidade * Time.deltaTime;
        int subpassos = Mathf.Clamp(
            Mathf.CeilToInt(distanciaQuadro / 0.55f), 1, 4);
        Vector3 passo = direcao * (distanciaQuadro / subpassos);
        // Serpenteio lateral (Ondulante): velocidade de lado em
        // cosseno; amplitude 0 = passo reto de sempre.
        if (amplitudeOnda > 0f)
        {
            faseOnda += Time.deltaTime * frequenciaOnda;
            Vector3 lateral = Vector3.Cross(Vector3.up, direcao);
            passo += lateral * (Mathf.Cos(faseOnda) * amplitudeOnda
                * Time.deltaTime / subpassos);
            // Risco alinhado ao movimento real (serpenteio).
            if (passo.sqrMagnitude > 0.000001f)
                transform.rotation =
                    Quaternion.LookRotation(passo.normalized);
        }
        for (int i = 0; i < subpassos && emUso; i++)
        {
            transform.position += passo;

            // Tiro de chão acompanha o relevo (não enterra no morro nem flutua).
            if (!tiroAereo)
            {
                Vector3 p = transform.position;
                p.y = Mathf.Lerp(p.y, MapaTerrenoOrbit.AlturaSolo(p) + 0.8f, Time.deltaTime * 14f);
                transform.position = p;
            }

            VerificarImpactoPorProximidade();
        }

        // Tempo de vida contado aqui (antes era Destroy(gameObject,
        // tempoVida) no Start): acabou, volta para a pilha sem efeito,
        // igual ao sumiço silencioso de antes.
        if (emUso)
        {
            tempoRestante -= Time.deltaTime;
            if (tempoRestante <= 0f) DevolverAoPool();
        }
    }

    private void VerificarImpactoPorProximidade()
    {
        Vector2 posProj2D = new Vector2(transform.position.x, transform.position.z);
        // Raios de acerto ao quadrado calculados UMA vez aqui
        // (antes Max/multiplicacao por candidato, a cada subpasso
        // de cada projetil vivo). Mesmos valores de sempre.
        float raioLider = Mathf.Max(0.4f, 1.6f + raioImpactoExtra);
        float raioLider2 = raioLider * raioLider;
        float raioTropa = Mathf.Max(0.35f, 1.1f + raioImpactoExtra);
        float raioTropa2 = raioTropa * raioTropa;
        float raioGuarda = Mathf.Max(0.4f, 1.25f + raioImpactoExtra);
        float raioGuarda2 = raioGuarda * raioGuarda;
        float raioBase = Mathf.Max(0.6f, 2.3f + raioImpactoExtra);
        float raioBase2 = raioBase * raioBase;

        // =========================================================================
        // 1. TIRO AÉREO (DISPARADO VOANDO): Passa por cima de tudo no chão e bases!
        //    Só acerta outra nave/líder que também esteja voando no ar.
        // =========================================================================
        if (tiroAereo)
        {
            if (dono == BaseController.Dono.Jogador)
            {
                InimigoIA liderIni = RegistroOrbit.Inimigo;
                if (liderIni != null && liderIni.gameObject.activeInHierarchy)
                {
                    bool iniVoando = liderIni.estaVoando && !liderIni.estaMorto;
                    if (iniVoando)
                    {
                        float dxL = liderIni.transform.position.x - posProj2D.x;
                        float dzL = liderIni.transform.position.z - posProj2D.y;
                        // JaAcertou so depois da distancia (e so se
                        // este tiro ja acertou alguem): candidato
                        // longe nem paga a varredura dos acertados.
                        if (dxL * dxL + dzL * dzL <= raioLider2
                            && (qtdAlvosJaAcertados == 0
                                || !JaAcertou(liderIni)))
                        {
                            liderIni.ReceberDano(dano);
                            RegistrarImpacto(liderIni, false);
                            return;
                        }
                    }
                }
            }
            else if (dono == BaseController.Dono.Inimigo)
            {
                LiderController liderJog = RegistroOrbit.Lider;
                if (liderJog != null && !liderJog.estaMorto && liderJog.estaVoando)
                {
                    float dxL = liderJog.transform.position.x - posProj2D.x;
                    float dzL = liderJog.transform.position.z - posProj2D.y;
                    if (dxL * dxL + dzL * dzL <= raioLider2
                        && (qtdAlvosJaAcertados == 0
                            || !JaAcertou(liderJog)))
                    {
                        liderJog.ReceberDano(dano);
                        RegistrarImpacto(liderJog, false);
                        return;
                    }
                }
            }
            return; // Ignora tropas, guardas e bases enquanto o tiro estiver no plano aéreo
        }

        // =========================================================================
        // 2. TIRO NO SOLO (DISPARADO NO CHÃO): Acerta tropas, guardas, bases e
        //    líderes que também estejam no solo. Passa por baixo de naves voando!
        // =========================================================================

        // Tropas adversárias no chão (registro pronto, distância ao
        // quadrado: isto roda a cada quadro para cada projétil vivo)
        for (int i = 0; i < RegistroOrbit.Tropas.Count; i++)
        {
            TropaController tropa = RegistroOrbit.Tropas[i];
            if (tropa == null || tropa.dono == dono || tropa.sendoCarregada)
                continue;
            // posicaoCache: sem chamada nativa por candidato em
            // cada subpasso de cada projétil vivo. JaAcertou so
            // depois da distancia (e so se ja houve acertado):
            // a ordem dos candidatos e o primeiro acerto sao os
            // mesmos, so nao se varre acertados p/ quem esta longe.
            float dx = tropa.posicaoCache.x - posProj2D.x;
            float dz = tropa.posicaoCache.z - posProj2D.y;
            if (dx * dx + dz * dz <= raioTropa2
                && (qtdAlvosJaAcertados == 0 || !JaAcertou(tropa)))
            {
                tropa.ReceberDano(dano);
                RegistrarImpacto(tropa, false);
                return;
            }
        }

        // Guardas Neutros nas bases neutras
        if (dono != BaseController.Dono.Neutro)
        {
            for (int i = 0; i < RegistroOrbit.Guardas.Count; i++)
            {
                GuardaNeutro guarda = RegistroOrbit.Guardas[i];
                if (guarda == null) continue;
                float dx = guarda.posicaoCache.x - posProj2D.x;
                float dz = guarda.posicaoCache.z - posProj2D.y;
                if (dx * dx + dz * dz <= raioGuarda2
                    && (qtdAlvosJaAcertados == 0
                        || !JaAcertou(guarda)))
                {
                    guarda.ReceberDano(dano, dono);
                    RegistrarImpacto(guarda, false);
                    return;
                }
            }
        }

        // Líderes (apenas se estiverem pousados no solo!)
        if (dono == BaseController.Dono.Jogador)
        {
            InimigoIA liderIni = RegistroOrbit.Inimigo;
            if (liderIni != null && liderIni.gameObject.activeInHierarchy)
            {
                bool iniNoChao = !liderIni.estaVoando && !liderIni.estaMorto;
                if (iniNoChao)
                {
                    float dxL = liderIni.transform.position.x - posProj2D.x;
                    float dzL = liderIni.transform.position.z - posProj2D.y;
                    if (dxL * dxL + dzL * dzL <= raioLider2
                        && (qtdAlvosJaAcertados == 0
                            || !JaAcertou(liderIni)))
                    {
                        liderIni.ReceberDano(dano);
                        RegistrarImpacto(liderIni, false);
                        return;
                    }
                }
            }
        }
        else
        {
            LiderController liderJog = RegistroOrbit.Lider;
            if (liderJog != null && !liderJog.estaMorto && !liderJog.estaVoando)
            {
                float dxL = liderJog.transform.position.x - posProj2D.x;
                float dzL = liderJog.transform.position.z - posProj2D.y;
                if (dxL * dxL + dzL * dzL <= raioLider2
                    && (qtdAlvosJaAcertados == 0
                        || !JaAcertou(liderJog)))
                {
                    liderJog.ReceberDano(dano);
                    RegistrarImpacto(liderJog, false);
                    return;
                }
            }
        }

        // Bases adversárias ou neutras (só recebem dano de tiros no solo!)
        if (GameManager.Instance != null && GameManager.Instance.todasAsBases != null)
        {
            for (int i = 0;
                 i < GameManager.Instance.todasAsBases.Length; i++)
            {
                BaseController b = GameManager.Instance.todasAsBases[i];
                // Posto neutralizado/em disputa: o tiro atravessa
                // (invulneravel; pode acertar a infantaria que
                // captura atras dele, que e a contestacao).
                if (b == null || !b.gameObject.activeInHierarchy || b.dono == dono || b.postoNeutralizado) continue;
                if (GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia && !b.ehBaseCentral) continue;

                float dxB = b.transform.position.x - posProj2D.x;
                float dzB = b.transform.position.z - posProj2D.y;
                if (dxB * dxB + dzB * dzB <= raioBase2)
                {
                    b.ReceberDano(dano, dono);
                    RegistrarImpacto(b, true);
                    return;
                }
            }
        }
    }
}
