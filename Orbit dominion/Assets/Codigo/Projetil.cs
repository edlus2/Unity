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
// ============================================================================
public class Projetil : MonoBehaviour
{
    public BaseController.Dono dono = BaseController.Dono.Jogador;
    public float dano = 15f;
    public float velocidade = 24f;
    public Vector3 direcao = Vector3.forward;
    public float tempoVida = 3f;
    public bool tiroAereo = false; // true = voando (só acerta naves no ar) | false = solo (acerta chão e bases)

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
    private float fasePulso = 0f;
    private float amplitudePulso = 0.20f;
    // Rastro macio atrás do tiro-esfera (criado uma vez na fábrica do
    // pool; o projétil de prefab mantém o rastro que já tiver). O
    // gradiente e as chaves são reusados a cada tiro, sem alocar.
    private TrailRenderer rastroProprio;
    private readonly Gradient gradienteRastro = new Gradient();
    private readonly GradientColorKey[] chavesCorRastro =
        new GradientColorKey[2];
    private readonly GradientAlphaKey[] chavesAlfaRastro =
        new GradientAlphaKey[2];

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
        rastro.material = EfeitosOrbit.MaterialRastroProjetil();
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
        Projetil p = obj.GetComponent<Projetil>();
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
        float escalaRaiz = Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.x));
        rastroProprio.time = baixa ? 0.09f : 0.14f;
        rastroProprio.startWidth = Mathf.Clamp(escalaRaiz * 0.55f, 0.12f, 0.30f);
        rastroProprio.endWidth = 0.02f;
        float alfa = 0.50f * (0.40f + 0.60f * OpcoesOrbit.FatorClaroes)
                   * (baixa ? 0.7f : 1f);
        chavesCorRastro[0] = new GradientColorKey(
            new Color(corProjetil.r, corProjetil.g, corProjetil.b), 0f);
        chavesCorRastro[1] = chavesCorRastro[0];
        chavesCorRastro[1].time = 1f;
        chavesAlfaRastro[0] = new GradientAlphaKey(alfa, 0f);
        chavesAlfaRastro[1] = new GradientAlphaKey(0f, 1f);
        gradienteRastro.SetKeys(chavesCorRastro, chavesAlfaRastro);
        rastroProprio.colorGradient = gradienteRastro;
        rastroProprio.emitting = true;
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
            mr.material = ModeloOrbit.MaterialEmissivo(
                corProjetil, 1.15f + 0.55f * fatorClaroes);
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
            // tropa 0,28, guarda 0,30, inimigo 0,35, torre 0,55...).
            float escalaRaiz = Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.x));
            escalaBrilhoBase = 0.78f / escalaRaiz;
            brilhoProjetil.localScale = Vector3.one * escalaBrilhoBase;
            if (renderizadorBrilho != null)
            {
                float alfaHalo = 0.28f * (0.45f + 0.55f * fatorClaroes)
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
        EfeitosOrbit.Faiscas(transform.position, corProjetil, 10);
        EfeitosOrbit.FlashImpacto(transform.position, corProjetil, 0.85f);
        // Baque seco do acerto, baixinho e com trava/reserva de vozes
        // no SonsOrbit: textura de batalha sem virar chiado no Xbox.
        SonsOrbit.TocarPosicional(SonsOrbit.Som.Impacto, 0.35f,
            transform.position);
        DevolverAoPool();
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
            mr.material = ModeloOrbit.MaterialEmissivo(cor, 1.7f);
        else if (mr != null)
            mr.material.color = cor;
    }

    void Update()
    {
        if (!emUso || Time.frameCount <= quadroAtivacao) return;
        if (brilhoProjetil != null)
        {
            fasePulso += Time.deltaTime * 22f;
            float pulso = escalaBrilhoBase *
                (1f + amplitudePulso * Mathf.Sin(fasePulso));
            brilhoProjetil.localScale = Vector3.one * pulso;
        }

        // Anda em subpassos de no máximo ~0,55 m conferindo impacto em
        // cada um: em quadro lento no Xbox (tiro de torre a 32 m/s =
        // mais de 1 m por quadro) o tiro não atravessa a tropa sem
        // acertar. Em quadro normal é um passo só, igual a antes.
        float distanciaQuadro = velocidade * Time.deltaTime;
        int subpassos = Mathf.Clamp(
            Mathf.CeilToInt(distanciaQuadro / 0.55f), 1, 4);
        Vector3 passo = direcao * (distanciaQuadro / subpassos);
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
                        if (dxL * dxL + dzL * dzL <= 1.6f * 1.6f)
                        {
                            liderIni.ReceberDano(dano);
                            Impacto();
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
                    if (dxL * dxL + dzL * dzL <= 1.6f * 1.6f)
                    {
                        liderJog.ReceberDano(dano);
                        Impacto();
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
        foreach (TropaController tropa in RegistroOrbit.Tropas)
        {
            if (tropa == null || tropa.dono == dono || tropa.sendoCarregada) continue;
            // posicaoCache: sem chamada nativa por candidato em
            // cada subpasso de cada projétil vivo.
            float dx = tropa.posicaoCache.x - posProj2D.x;
            float dz = tropa.posicaoCache.z - posProj2D.y;
            if (dx * dx + dz * dz <= 1.1f * 1.1f)
            {
                tropa.ReceberDano(dano);
                Impacto();
                return;
            }
        }

        // Guardas Neutros nas bases neutras
        if (dono != BaseController.Dono.Neutro)
        {
            foreach (GuardaNeutro guarda in RegistroOrbit.Guardas)
            {
                if (guarda == null) continue;
                float dx = guarda.posicaoCache.x - posProj2D.x;
                float dz = guarda.posicaoCache.z - posProj2D.y;
                if (dx * dx + dz * dz <= 1.25f * 1.25f)
                {
                    guarda.ReceberDano(dano, dono);
                    Impacto();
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
                    if (dxL * dxL + dzL * dzL <= 1.6f * 1.6f)
                    {
                        liderIni.ReceberDano(dano);
                        Impacto();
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
                if (dxL * dxL + dzL * dzL <= 1.6f * 1.6f)
                {
                    liderJog.ReceberDano(dano);
                    Impacto();
                    return;
                }
            }
        }

        // Bases adversárias ou neutras (só recebem dano de tiros no solo!)
        if (GameManager.Instance != null && GameManager.Instance.todasAsBases != null)
        {
            foreach (BaseController b in GameManager.Instance.todasAsBases)
            {
                if (b == null || !b.gameObject.activeInHierarchy || b.dono == dono) continue;
                if (GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia && !b.ehBaseCentral) continue;

                float dxB = b.transform.position.x - posProj2D.x;
                float dzB = b.transform.position.z - posProj2D.y;
                if (dxB * dxB + dzB * dzB <= 2.3f * 2.3f)
                {
                    b.ReceberDano(dano, dono);
                    Impacto();
                    return;
                }
            }
        }
    }
}
