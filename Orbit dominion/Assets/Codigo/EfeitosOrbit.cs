using System;
using UnityEngine;

// ============================================================================
// EfeitosOrbit — efeitos visuais por código do Orbit Dominion (sem assets).
//
// Partículas geradas por código: rastro do motor (reage à velocidade real
// da nave, com luzes de ponta de asa e balanço de pouso/decolagem),
// explosões (núcleo, chamas, onda de choque, destroços e fumaça), fumaça
// de dano, faíscas de impacto, anel de captura, flash de impacto, poeira
// de pouso/decolagem e os estouros de poder/cura do líder e do Médico.
// Tudo com
// limite de quantidade para não pesar e respeitando as opções de
// acessibilidade (reduzir clarões) e a qualidade gráfica escolhida nas
// Opções (OpcoesOrbit: qualidadeGrafica 0 = Baixa corta camadas extras,
// FatorClaroes amortece os clarões).
// ============================================================================
public static class EfeitosOrbit
{
    // Limite de sistemas de partículas temporários vivos ao mesmo tempo.
    private const int MaxSistemasTemporarios = 48;
    private static int sistemasTemporariosVivos = 0;

    // Limites das peças que não são partículas: expansões transparentes
    // (flash, onda de choque, anéis — muito overdraw se empilhar) e
    // destroços sólidos voando.
    private const int MaxExpansoesVivas = 30;
    private static int expansoesVivas = 0;
    private const int MaxDestrocosVivos = 56;
    private static int destrocosVivos = 0;

    // Tetos menores SO na qualidade Baixa (padrao do Xbox): metade
    // dos sistemas/destrocos e expansoes transparentes bem menos,
    // que e onde o overdraw pesa. Media/Alta seguem nos tetos de
    // cima, sem mudanca. Trocar p/ Baixa com vivos acima do teto
    // novo so bloqueia efeito novo ate os vivos acabarem (nada e
    // cortado no meio); os tetos do pool abaixo continuam os de
    // cima, p/ Media/Alta reusarem tudo que ja foi criado.
    private const int MaxSistemasTemporariosBaixa = 24;
    private const int MaxExpansoesVivasBaixa = 16;
    private const int MaxDestrocosVivosBaixa = 28;

    private static int TetoSistemasTemporarios =>
        QualidadeBaixa ? MaxSistemasTemporariosBaixa
                       : MaxSistemasTemporarios;
    private static int TetoExpansoesVivas =>
        QualidadeBaixa ? MaxExpansoesVivasBaixa
                       : MaxExpansoesVivas;
    private static int TetoDestrocosVivos =>
        QualidadeBaixa ? MaxDestrocosVivosBaixa
                       : MaxDestrocosVivos;

    // Pool de reuso (PoolOrbit): os efeitos temporários voltam para a
    // pilha em vez de Destroy, e o próximo efeito reusa o mesmo objeto
    // com reset completo. Tetos da pilha = tetos de vivos de Media/
    // Alta (na Baixa o teto de vivos e menor, mas a pilha guarda o
    // que ja existe p/ nao recriar se a qualidade subir), então
    // a memória fica limitada ao que a batalha já podia ter vivo.
    // Quantidades, cores, durações e os cortes de qualidade/reduzir
    // clarões continuam exatamente os mesmos.
    public const long ChavePoolParticulas = -102;
    public const int PreaquecerParticulas = 14;
    public const int MaximoPoolParticulas = MaxSistemasTemporarios;
    public const long ChavePoolExpansao = -103;
    public const int PreaquecerExpansao = 10;
    public const int MaximoPoolExpansao = MaxExpansoesVivas;
    public const long ChavePoolDestroco = -104;
    public const int PreaquecerDestroco = 14;
    public const int MaximoPoolDestroco = MaxDestrocosVivos;

    // Fábricas do pool: objeto INATIVO, pronto para configurar.
    public static GameObject CriarParticulasParaPool()
    {
        GameObject obj = new GameObject("Efeito_Particulas");
        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        // Nasce tocando (playOnAwake): para e limpa já na fábrica para
        // não emitir nada ao ser ativado antes da configuração.
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        obj.AddComponent<EfeitoAutoDestruir>();
        obj.SetActive(false);
        return obj;
    }

    public static GameObject CriarExpansaoParaPool()
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = "Efeito_Expansao";
        UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
        // Guarda a malha da esfera: o mesmo objeto reusado vira anel/
        // disco trocando a malha, e precisa voltar a ser esfera depois.
        if (malhaEsferaExpansao == null)
            malhaEsferaExpansao =
                obj.GetComponent<MeshFilter>().sharedMesh;
        MeshRenderer mr = obj.GetComponent<MeshRenderer>();
        mr.sharedMaterial = ModeloOrbit.MaterialTransparente(Color.white);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        obj.AddComponent<EfeitoExpansao>();
        obj.SetActive(false);
        return obj;
    }

    public static GameObject CriarDestrocoParaPool()
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = "Efeito_Destroco";
        UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
        MeshRenderer mr = obj.GetComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        obj.AddComponent<DestrocoOrbit>();
        obj.SetActive(false);
        return obj;
    }

    private static Mesh malhaEsferaExpansao;

    private static Mesh MalhaEsferaExpansao()
    {
        if (malhaEsferaExpansao == null)
        {
            GameObject temp =
                GameObject.CreatePrimitive(PrimitiveType.Sphere);
            malhaEsferaExpansao =
                temp.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.Destroy(temp);
        }
        return malhaEsferaExpansao;
    }

    // Expansão reusada do pool, inativa e com rotação zerada; quem
    // chama põe malha/posição/escala/campos e ativa no fim.
    private static EfeitoExpansao ObterExpansao()
    {
        GameObject obj = PoolOrbit.Obter(ChavePoolExpansao, fabricaExpansao);
        obj.transform.rotation = Quaternion.identity;
        return obj.GetComponent<EfeitoExpansao>();
    }

    private static readonly Func<GameObject> fabricaParticulas =
        CriarParticulasParaPool;
    private static readonly Func<GameObject> fabricaExpansao =
        CriarExpansaoParaPool;
    private static readonly Func<GameObject> fabricaDestroco =
        CriarDestrocoParaPool;

    // Devolução ao pool descontando do teto de vivos (uma vez só, mesmo
    // se o objeto for destruído por fora depois — ver OnDestroy deles).
    internal static void DevolverParticulas(EfeitoAutoDestruir auto)
    {
        if (auto.contado)
        {
            auto.contado = false;
            sistemasTemporariosVivos =
                Mathf.Max(0, sistemasTemporariosVivos - 1);
        }
        if (auto.particulas != null)
            auto.particulas.Stop(true,
                ParticleSystemStopBehavior.StopEmittingAndClear);
        PoolOrbit.Devolver(ChavePoolParticulas, auto.gameObject,
                           MaximoPoolParticulas);
    }

    internal static void DescontarParticulas(EfeitoAutoDestruir auto)
    {
        if (!auto.contado) return;
        auto.contado = false;
        sistemasTemporariosVivos =
            Mathf.Max(0, sistemasTemporariosVivos - 1);
    }

    internal static void DevolverExpansao(EfeitoExpansao expansao)
    {
        DescontarExpansao(expansao);
        PoolOrbit.Devolver(ChavePoolExpansao, expansao.gameObject,
                           MaximoPoolExpansao);
    }

    internal static void DescontarExpansao(EfeitoExpansao expansao)
    {
        if (!expansao.contado) return;
        expansao.contado = false;
        expansoesVivas = Mathf.Max(0, expansoesVivas - 1);
    }

    internal static void DevolverDestroco(DestrocoOrbit destroco)
    {
        DescontarDestroco(destroco);
        PoolOrbit.Devolver(ChavePoolDestroco, destroco.gameObject,
                           MaximoPoolDestroco);
    }

    internal static void DescontarDestroco(DestrocoOrbit destroco)
    {
        if (!destroco.contado) return;
        destroco.contado = false;
        destrocosVivos = Mathf.Max(0, destrocosVivos - 1);
    }

    private static bool QualidadeBaixa
    {
        get
        {
            OpcoesOrbit.GarantirCarregado();
            return OpcoesOrbit.qualidadeGrafica <= 0;
        }
    }

    // Flash vermelho na tela ao o jogador tomar dano (o HUD de batalha lê).
    private static float flashTelaAteQuando = 0f;
    private static float flashTelaInicio = 0f;
    private static float flashTelaForca = 0f;

    public static void FlashTelaDano(float forca = 1f)
    {
        OpcoesOrbit.GarantirCarregado();
        float agora = Time.unscaledTime;
        if (agora - flashTelaInicio < 0.12f) return; // não empilha a cada tiro
        flashTelaInicio = agora;
        flashTelaAteQuando = agora + 0.38f;
        flashTelaForca = Mathf.Clamp01(forca) * OpcoesOrbit.FatorClaroes;
    }

    // 0 = sem flash; sobe rápido e some suave. O HUD desenha a vinheta.
    public static float FlashTelaAlpha
    {
        get
        {
            float agora = Time.unscaledTime;
            if (agora >= flashTelaAteQuando) return 0f;
            float restante = (flashTelaAteQuando - agora) / 0.38f;
            return flashTelaForca * restante * restante;
        }
    }

    public static void LimparFlashTela()
    {
        flashTelaAteQuando = 0f;
        flashTelaForca = 0f;
    }

    // Fator de quantidade de partículas conforme a qualidade gráfica.
    private static float FatorQuantidade
    {
        get
        {
            OpcoesOrbit.GarantirCarregado();
            if (OpcoesOrbit.qualidadeGrafica <= 0) return 0.45f;
            if (OpcoesOrbit.qualidadeGrafica == 1) return 0.75f;
            return 1f;
        }
    }

    private static int Qtd(int baseQuantidade)
    {
        return Mathf.Max(2, Mathf.RoundToInt(baseQuantidade * FatorQuantidade));
    }

    // ------------------------------------------------------------------ explosões
    // Explosão comum (morte de tropa/guarda). escala 1 = tropa, 2+ = base.
    // Camadas: núcleo claro, chamas, onda de choque, destroços com
    // gravidade, fumaça e flash. Na qualidade Baixa o núcleo e as brasas
    // são cortados, a onda grande fica só com o anel e as quantidades
    // caem (FatorQuantidade/Qtd).
    public static void Explosao(Vector3 posicao, float escala = 1f, Color? corChama = null)
    {
        // Tropa (escala < 1,6) já ganha o disco da OndaVisual de quem chama:
        // aqui só a esfera da onda, sem anel no chão, para não duplicar.
        ExplosaoInterna(posicao, escala, corChama,
                        3.4f * escala, 0.42f, escala >= 1.6f);
    }

    // Explosão grande (base central destruída, líder abatido).
    public static void ExplosaoGrande(Vector3 posicao, Color? corChama = null)
    {
        // Cinematic Explosions FREE (Drive, 25/12): flipbook no
        // lugar das camadas por codigo. Sem o zip, explosao de
        // sempre. Poeira continua nos dois casos.
        if (!TentarEfeitoPrefab("Efeito_ExplosaoCinematica",
                posicao, 1f, 2.6f))
            // A onda de choque grande substitui o anel de captura que era
            // chamado aqui (mesmo raio/duração aproximados, visual novo).
            ExplosaoInterna(posicao, 2.6f, corChama, 10.5f, 0.75f, true);
        Poeira(new Vector3(posicao.x, MapaTerrenoOrbit.AlturaSolo(posicao), posicao.z), 2.2f);
    }

    private static void ExplosaoInterna(
        Vector3 posicao, float escala, Color? corChama,
        float raioOnda, float duracaoOnda, bool ondaComAnel)
    {
        escala = Mathf.Max(0.3f, escala);
        Color chama = corChama ?? new Color(1f, 0.55f, 0.15f);
        OpcoesOrbit.GarantirCarregado();
        float brilho = OpcoesOrbit.FatorClaroes;
        float raizEscala = Mathf.Sqrt(escala);

        // Núcleo: bola clara e curta que cresce (o "clarão" da explosão).
        // Cortado na Baixa e bem amolecido com "reduzir clarões".
        if (!QualidadeBaixa)
        {
            CriarBurst(posicao, new ConfigBurst
            {
                quantidade = Qtd(Mathf.RoundToInt(10f * escala)),
                duracaoVida = 0.30f * raizEscala,
                velocidade = 1.8f * escala,
                tamanho = 0.62f * escala,
                corInicio = new Color(1f, 0.96f, 0.82f,
                                      Mathf.Clamp01(0.30f + 0.65f * brilho)),
                corMeio = new Color(chama.r, chama.g, chama.b, 0.75f),
                corFim = new Color(0.85f, 0.25f, 0.05f, 0f),
                gravidade = -0.10f,
                raioEmissao = 0.22f * escala,
                crescer = 2.0f
            });
        }

        // Chamas voando: branco-amarelado -> cor da chama -> vermelho escuro,
        // girando e perdendo velocidade (arrasto) para não voar longe demais.
        CriarBurst(posicao, new ConfigBurst
        {
            quantidade = Qtd(Mathf.RoundToInt(26f * escala)),
            duracaoVida = 0.55f * raizEscala,
            velocidade = 5.5f * escala,
            tamanho = 0.42f * escala,
            corInicio = new Color(1f, 0.88f, 0.55f,
                                  Mathf.Clamp01(0.35f + 0.65f * brilho)),
            corMeio = new Color(chama.r, chama.g, chama.b, 0.90f),
            corFim = new Color(0.45f, 0.10f, 0.03f, 0f),
            gravidade = -0.15f,
            raioEmissao = 0.35f * escala,
            rotacaoGrausPorSeg = 240f,
            arrasto = 0.55f
        });

        // Onda de choque: esfera achatada expandindo + anel fino no chão.
        OndaChoqueInterna(posicao, chama, raioOnda, duracaoOnda, ondaComAnel);

        // Eco atrasado nas explosões grandes (base/líder): segundo anel
        // mais largo e fraco correndo atrás do primeiro, dando peso ao
        // estouro sem partícula nova. Na Baixa fica só a onda principal
        // (menos overdraw transparente no Xbox).
        if (escala >= 1.6f && !QualidadeBaixa)
            CriarAnelChao(posicao, chama, raioOnda * 1.25f,
                          duracaoOnda * 1.5f,
                          0.32f * (0.40f + 0.60f * brilho),
                          0.16f, true, 0.14f);

        // Destroços sólidos com gravidade (quicam no solo e somem).
        CriarDestrocos(posicao, escala, chama);

        // Brasas: pontinhos quentes que sobem e caem devagar.
        if (!QualidadeBaixa)
        {
            CriarBurst(posicao, new ConfigBurst
            {
                quantidade = Qtd(Mathf.RoundToInt(12f * escala)),
                duracaoVida = 0.85f * raizEscala,
                velocidade = 4.6f * escala,
                tamanho = 0.10f * escala,
                corInicio = new Color(1f, 0.80f, 0.35f, 1f),
                corMeio = new Color(chama.r, chama.g, chama.b, 0.9f),
                corFim = new Color(0.35f, 0.08f, 0.02f, 0f),
                gravidade = 0.85f,
                raioEmissao = 0.30f * escala,
                hemisferio = true,
                esticar = true,
                comprimentoEsticar = 1.4f
            });
        }

        // Poeira de impacto varrendo o chao (v33): nuvem
        // achatada correndo para fora, marca o raio do estouro
        // no solo. Fora da Baixa (overdraw no Xbox).
        if (!QualidadeBaixa)
        {
            CriarBurst(posicao + Vector3.up * 0.18f * escala,
            new ConfigBurst
            {
                quantidade = Qtd(Mathf.RoundToInt(16f * escala)),
                duracaoVida = 0.70f * raizEscala,
                velocidade = 4.2f * escala,
                tamanho = 0.55f * escala,
                corInicio = new Color(0.62f, 0.54f, 0.42f, 0.40f),
                corFim = new Color(0.62f, 0.54f, 0.42f, 0f),
                gravidade = -0.05f,
                raioEmissao = 0.55f * escala,
                achatarVertical = 0.22f,
                crescer = 2.0f,
                arrasto = 0.50f
            });
        }

        // Fumaça escura subindo e girando devagar.
        CriarBurst(posicao + Vector3.up * 0.3f * escala, new ConfigBurst
        {
            quantidade = Qtd(Mathf.RoundToInt(14f * escala)),
            duracaoVida = 1.45f * raizEscala, // v33: fumaca fica mais tempo
            velocidade = 1.6f * escala,
            tamanho = 0.75f * escala,
            corInicio = new Color(0.16f, 0.15f, 0.15f, 0.55f),
            corMeio = new Color(0.22f, 0.20f, 0.20f, 0.34f),
            corFim = new Color(0.28f, 0.27f, 0.27f, 0f),
            gravidade = -0.55f,
            raioEmissao = 0.45f * escala,
            crescer = 2.2f,
            rotacaoGrausPorSeg = 70f
        });

        FlashImpacto(posicao, chama, 1.6f * escala);
    }

    // Cubinhos de destroço: voam, giram, quicam no solo e encolhem no fim.
    // Contagem própria com teto global; Baixa gera metade.
    private static void CriarDestrocos(Vector3 posicao, float escala, Color chama)
    {
        OpcoesOrbit.GarantirCarregado();
        float fator = OpcoesOrbit.qualidadeGrafica <= 0 ? 0.5f
                    : OpcoesOrbit.qualidadeGrafica == 1 ? 0.75f : 1f;
        int quantidade = Mathf.Clamp(
            Mathf.RoundToInt(6f * escala * fator), 2, 16);
        float raizEscala = Mathf.Sqrt(escala);

        int tetoDestrocos = TetoDestrocosVivos;
        for (int i = 0; i < quantidade; i++)
        {
            if (destrocosVivos >= tetoDestrocos) return;

            // Cubinho reusado do pool (antes CreatePrimitive + Destroy
            // por destroço): configura tudo de novo e ativa no fim.
            GameObject obj = PoolOrbit.Obter(ChavePoolDestroco,
                                             fabricaDestroco);
            DestrocoOrbit destroco = obj.GetComponent<DestrocoOrbit>();
            obj.transform.position = posicao +
                UnityEngine.Random.insideUnitSphere * 0.30f * escala;
            float tamanho = UnityEngine.Random.Range(0.11f, 0.28f) *
                            Mathf.Pow(escala, 0.7f);
            obj.transform.localScale = new Vector3(
                tamanho,
                tamanho * UnityEngine.Random.Range(0.55f, 1f),
                tamanho * UnityEngine.Random.Range(0.7f, 1.3f));
            obj.transform.rotation = UnityEngine.Random.rotation;

            // 1 em cada 4 sai incandescente; o resto é metal/carvão escuro.
            destroco.renderizador.sharedMaterial = i % 4 == 3
                ? ModeloOrbit.MaterialEmissivo(chama, 0.7f)
                : ModeloOrbit.MaterialCor(i % 2 == 0
                    ? new Color(0.16f, 0.14f, 0.13f)
                    : new Color(0.34f, 0.27f, 0.22f));
            destroco.renderizador.enabled = true;

            float angulo = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float velHorizontal = UnityEngine.Random.Range(1.4f, 4.2f) * raizEscala;
            destroco.velocidade = new Vector3(
                Mathf.Cos(angulo) * velHorizontal,
                UnityEngine.Random.Range(3.2f, 6.8f) * raizEscala,
                Mathf.Sin(angulo) * velHorizontal);
            destroco.eixoRotacao = UnityEngine.Random.onUnitSphere;
            destroco.velocidadeRotacao = UnityEngine.Random.Range(240f, 720f);
            destroco.tempoVida = UnityEngine.Random.Range(1.0f, 1.55f);
            destrocosVivos++;
            destroco.Reiniciar();
            obj.SetActive(true);
        }
    }

    private static float ultimoFaiscas = -1f;

    // Faíscas ao um tiro acertar (e clarãozinho na boca do canhão).
    // Com limite de frequência: tiroteio pesado não vira nuvem de sistemas.
    // Duas camadas: riscos esticados na direção do voo (hemisfério para
    // cima, gravidade faz o arco) + brasinhas lentas caindo. Na Baixa,
    // só a camada principal, com menos partículas (Qtd).
    public static void Faiscas(Vector3 posicao, Color cor, int quantidade = 9)
    {
        if (Time.time - ultimoFaiscas < 0.035f) return;
        ultimoFaiscas = Time.time;
        OpcoesOrbit.GarantirCarregado();
        float brilho = 0.45f + 0.55f * OpcoesOrbit.FatorClaroes;

        CriarBurst(posicao, new ConfigBurst
        {
            quantidade = Qtd(quantidade),
            duracaoVida = 0.38f,
            velocidade = 5.0f,
            tamanho = 0.11f,
            corInicio = new Color(1f, 0.97f, 0.88f, brilho),
            corMeio = new Color(cor.r, cor.g, cor.b, 0.95f * brilho),
            corFim = new Color(1f, 0.55f, 0.15f, 0f),
            gravidade = 1.05f,
            raioEmissao = 0.12f,
            hemisferio = true,
            esticar = true,
            comprimentoEsticar = 2.2f,
            arrasto = 0.45f
        });

        // Poeirinha do impacto + clarãozinho (v33): o acerto
        // le no chao/parede, nao so nas faiscas. Flash pequeno
        // ja tem trava de frequencia propria.
        FlashImpacto(posicao, cor, 0.55f);
        if (QualidadeBaixa) return;
        CriarBurst(posicao, new ConfigBurst
        {
            quantidade = Qtd(5),
            duracaoVida = 0.45f,
            velocidade = 1.3f,
            tamanho = 0.22f,
            corInicio = new Color(0.66f, 0.58f, 0.46f, 0.35f),
            corFim = new Color(0.66f, 0.58f, 0.46f, 0f),
            gravidade = -0.10f,
            raioEmissao = 0.10f,
            achatarVertical = 0.45f,
            crescer = 1.8f
        });
        CriarBurst(posicao, new ConfigBurst
        {
            quantidade = Qtd(Mathf.Max(3, quantidade / 2)),
            duracaoVida = 0.60f,
            velocidade = 2.0f,
            tamanho = 0.075f,
            corInicio = new Color(cor.r, cor.g, cor.b, 0.9f * brilho),
            corMeio = new Color(1f, 0.75f, 0.30f, 0.7f * brilho),
            corFim = new Color(0.40f, 0.12f, 0.03f, 0f),
            gravidade = 0.70f,
            raioEmissao = 0.10f,
            hemisferio = true
        });
    }

    // Feixe de embarque/desembarque: coluna de partículas subindo do
    // soldado até a nave (embarcar, ciano) ou descendo da nave ao chão
    // (desembarcar, verde), com anel no chão. Usa o pool de partículas
    // de sempre; quantidade cai na Baixa (Qtd) e o brilho amortece com
    // "reduzir clarões".
    public static void FeixeEmbarque(Vector3 posicaoSoldado, bool subindo)
    {
        OpcoesOrbit.GarantirCarregado();
        float brilho = 0.45f + 0.55f * OpcoesOrbit.FatorClaroes;
        Color cor = subindo
            ? new Color(0.30f, 0.90f, 1f)
            : new Color(0.35f, 1f, 0.55f);
        float ySolo = MapaTerrenoOrbit.AlturaSolo(posicaoSoldado);
        Vector3 origem = new Vector3(posicaoSoldado.x,
            subindo ? ySolo + 0.3f : posicaoSoldado.y + 1.6f,
            posicaoSoldado.z);

        CriarBurst(origem, new ConfigBurst
        {
            quantidade = Qtd(26),
            duracaoVida = 0.55f,
            velocidade = subindo ? 3.2f : 1.2f,
            tamanho = 0.16f,
            corInicio = new Color(1f, 1f, 1f, 0.95f * brilho),
            corMeio = new Color(cor.r, cor.g, cor.b, 0.90f * brilho),
            corFim = new Color(cor.r, cor.g, cor.b, 0f),
            // Gravidade negativa sobe (embarque); positiva desce.
            gravidade = subindo ? -1.6f : 1.1f,
            raioEmissao = 0.45f,
            hemisferio = subindo,
            esticar = true,
            comprimentoEsticar = 2.6f
        });
        CriarAnelChao(posicaoSoldado, cor, 2.2f, 0.45f,
                      0.65f * brilho, 0f, true, 0.10f);
    }

    // Poeira ao pousar/decolar (e em explosões grandes): nuvem achatada
    // rente ao chão + anel de poeira correndo para fora, como o ar do
    // motor varrendo o solo. O anel só entra fora da Baixa e em poeira
    // de verdade (escala >= 0,8); o resto é o burst de sempre.
    public static void Poeira(Vector3 posicaoSolo, float escala = 1f)
    {
        CriarBurst(posicaoSolo + Vector3.up * 0.25f, new ConfigBurst
        {
            quantidade = Qtd(Mathf.RoundToInt(22f * escala)),
            duracaoVida = 0.85f,
            velocidade = 3.4f * escala,
            tamanho = 0.55f * escala,
            corInicio = new Color(0.72f, 0.66f, 0.55f, 0.42f),
            corFim = new Color(0.72f, 0.66f, 0.55f, 0f),
            gravidade = -0.08f,
            raioEmissao = 0.9f * escala,
            achatarVertical = 0.25f,
            crescer = 1.9f
        });

        if (escala >= 0.8f && !QualidadeBaixa)
            CriarAnelChao(posicaoSolo, new Color(0.78f, 0.70f, 0.56f),
                          3.6f * escala, 0.55f, 0.30f, 0.05f, true, 0.10f);
    }

    // Estouro do poder do líder (tiro triplo e especial): coluna de
    // faíscas subindo na cor do poder + anel no chão com eco + flash
    // suave no centro. Antes o poder era só o disco da OndaVisual e
    // passava despercebido no meio do tiroteio. Na Baixa ficam o burst
    // menor (Qtd) e o anel principal, sem eco nem flash.
    public static void Poder(Vector3 posicao, Color cor, float raio = 5f)
    {
        OpcoesOrbit.GarantirCarregado();
        float brilho = 0.45f + 0.55f * OpcoesOrbit.FatorClaroes;

        CriarBurst(posicao + Vector3.up * 0.4f, new ConfigBurst
        {
            quantidade = Qtd(30),
            duracaoVida = 0.65f,
            velocidade = 3.4f,
            tamanho = 0.15f,
            corInicio = new Color(1f, 1f, 1f, 0.95f * brilho),
            corMeio = new Color(cor.r, cor.g, cor.b, 0.90f * brilho),
            corFim = new Color(cor.r, cor.g, cor.b, 0f),
            gravidade = -0.9f, // sobe, como energia escapando da nave
            raioEmissao = 0.85f,
            hemisferio = true,
            esticar = true,
            comprimentoEsticar = 2.4f
        });

        float alfaAnel = 0.70f * brilho;
        CriarAnelChao(posicao, cor, raio, 0.55f, alfaAnel, 0f, false, 0.20f);
        if (QualidadeBaixa) return;
        CriarAnelChao(posicao, cor, raio * 0.72f, 0.55f,
                      alfaAnel * 0.5f, 0.12f, true, 0.24f);
        FlashImpacto(posicao + Vector3.up * 0.6f, cor, 1.9f);
    }

    private static float ultimoEfeitoCura = -1f;

    // Cura em área (Caminhão Médico): pontinhos verdes subindo devagar
    // dentro do raio curado, por cima do anel que quem chama já faz.
    // Com trava de frequência (quem chama repete a cada 1,2 s) e fora
    // da Baixa, onde fica só o anel de sempre.
    private static float ultimoCirculoCura = -10f;

    public static void Cura(Vector3 posicao, float raio)
    {
        // Circulo magico removido (foto 25/12: quadrado preto feio).
        if (QualidadeBaixa) return;
        if (Time.time - ultimoEfeitoCura < 0.9f) return;
        ultimoEfeitoCura = Time.time;
        OpcoesOrbit.GarantirCarregado();
        float brilho = 0.50f + 0.50f * OpcoesOrbit.FatorClaroes;
        Color verde = new Color(0.30f, 1f, 0.50f);
        float y = MapaTerrenoOrbit.AlturaSolo(posicao) + 0.35f;

        CriarBurst(new Vector3(posicao.x, y, posicao.z), new ConfigBurst
        {
            quantidade = Qtd(16),
            duracaoVida = 0.95f,
            velocidade = 1.15f,
            tamanho = 0.13f,
            corInicio = new Color(0.85f, 1f, 0.88f, 0.90f * brilho),
            corMeio = new Color(verde.r, verde.g, verde.b, 0.80f * brilho),
            corFim = new Color(verde.r, verde.g, verde.b, 0f),
            gravidade = -0.55f, // flutua para cima, sem pressa
            raioEmissao = Mathf.Max(0.6f, raio * 0.55f),
            achatarVertical = 0.20f,
            esticar = true,
            comprimentoEsticar = 1.6f
        });
    }

    private static float ultimoFlashPequeno = -1f;

    // Flash de impacto: esfera de luz que expande rápido e some
    // (respeita clarões e o teto de expansões transparentes). O flash
    // pequeno de tiro (raio < 1,1) tem trava de frequência: em tiroteio
    // pesado dezenas de esferas transparentes empilhadas viram clarão
    // contínuo e overdraw no Xbox; as faíscas continuam marcando cada
    // acerto. Flash de explosão/poder/dano no líder (raio maior) nunca
    // é cortado.
    public static void FlashImpacto(Vector3 posicao, Color cor, float raio = 1.2f)
    {
        OpcoesOrbit.GarantirCarregado();
        float alfa = 0.55f * OpcoesOrbit.FatorClaroes;
        if (alfa <= 0.02f) return;
        if (raio < 1.1f)
        {
            float intervalo = QualidadeBaixa ? 0.07f : 0.04f;
            if (Time.time - ultimoFlashPequeno < intervalo) return;
            ultimoFlashPequeno = Time.time;
        }
        CriarEsferaExpansao(posicao, cor, raio * 0.35f, raio * 2f,
                            0.22f, alfa, 1f, 1.6f, 0f);
    }

    // Onda de choque de explosão: esfera achatada expandindo e sumindo +
    // anel fino correndo pelo chão. Método novo (pode ser chamado direto).
    public static void OndaChoque(
        Vector3 posicao, Color cor, float raioFinal = 4f, float duracao = 0.45f)
    {
        OndaChoqueInterna(posicao, cor, raioFinal, duracao, true);
    }

    private static void OndaChoqueInterna(
        Vector3 posicao, Color cor, float raioFinal, float duracao, bool comAnel)
    {
        OpcoesOrbit.GarantirCarregado();
        float fator = OpcoesOrbit.FatorClaroes;

        // Esfera: alfa baixo (é volume, não clarão) e some depressa no fim.
        // Na Baixa ela é cortada (overdraw) e fica só o anel no chão.
        if (!QualidadeBaixa || !comAnel)
        {
            float alfaEsfera = 0.30f * (0.25f + 0.75f * fator);
            CriarEsferaExpansao(posicao, cor, raioFinal * 0.22f, raioFinal * 2f,
                                duracao, alfaEsfera, 0.55f, 1.35f, 0f);
        }

        if (!comAnel) return;
        float alfaAnel = 0.60f * (0.40f + 0.60f * fator);
        CriarAnelChao(posicao, cor, raioFinal, duracao * 1.15f,
                      alfaAnel, 0.03f, true, 0.18f);
    }

    // Esfera transparente que expande (flash e onda). Devolve false se o
    // teto de expansões estiver cheio.
    private static bool CriarEsferaExpansao(
        Vector3 posicao, Color cor, float tamanhoInicial, float tamanhoFinal,
        float duracao, float alfa, float escalaY, float expoenteAlfa, float atraso)
    {
        if (expansoesVivas >= TetoExpansoesVivas) return false;

        EfeitoExpansao expansao = ObterExpansao();
        GameObject obj = expansao.gameObject;
        expansao.filtro.sharedMesh = MalhaEsferaExpansao();
        obj.transform.position = posicao;
        obj.transform.localScale = new Vector3(
            tamanhoInicial, tamanhoInicial * escalaY, tamanhoInicial);

        // Reset de TODOS os campos (o objeto pode ter sido anel/disco
        // na vida anterior: soHorizontal/atraso/etc. não podem vazar).
        expansao.tamanhoFinal = tamanhoFinal;
        expansao.duracao = duracao;
        expansao.alfaInicial = alfa;
        expansao.corBase = cor;
        expansao.soHorizontal = false;
        expansao.escalaY = escalaY;
        expansao.atraso = atraso;
        expansao.expoenteAlfa = expoenteAlfa;
        expansao.suavizacaoCubica = true;
        expansoesVivas++;
        expansao.Reiniciar();
        obj.SetActive(true);
        return true;
    }

    // Anel expandindo no chão ao dominar uma casinha (e ao renascer).
    // Capricho em camadas: anel principal grosso, eco fino atrasado,
    // disco suave no centro e faíscas subindo na cor de quem dominou.
    // Na Baixa ficam os dois anéis (sem disco nem faíscas).
    public static void AnelCaptura(Vector3 posicao, Color cor, float raioFinal = 7f)
    {
        OpcoesOrbit.GarantirCarregado();
        float alfa = 0.85f * (0.45f + 0.55f * OpcoesOrbit.FatorClaroes);

        // Escudo magico removido (foto 25/12: disco azul c/ quadrado preto).
        CriarAnelChao(posicao, cor, raioFinal, 0.70f, alfa, 0f, false, 0.22f);
        CriarAnelChao(posicao, cor, raioFinal * 0.80f, 0.70f,
                      alfa * 0.55f, 0.14f, true, 0.26f);

        if (QualidadeBaixa) return;

        // Disco central bem suave, some antes dos anéis.
        CriarDiscoChao(posicao, cor, raioFinal * 0.92f, 0.50f, alfa * 0.16f);

        // Faíscas subindo em volta da casinha.
        float y = MapaTerrenoOrbit.AlturaSolo(posicao) + 0.35f;
        CriarBurst(new Vector3(posicao.x, y, posicao.z), new ConfigBurst
        {
            quantidade = Qtd(20),
            duracaoVida = 0.75f,
            velocidade = 2.4f,
            tamanho = 0.12f,
            corInicio = new Color(1f, 0.98f, 0.90f, 0.95f),
            corMeio = new Color(cor.r, cor.g, cor.b, 0.90f),
            corFim = new Color(cor.r, cor.g, cor.b, 0f),
            gravidade = -0.35f,
            raioEmissao = raioFinal * 0.32f,
            achatarVertical = 0.18f,
            esticar = true,
            comprimentoEsticar = 1.5f
        });

        // Coluna estreita subindo do centro + flash suave: dominar o
        // posto (ou renascer) se lê de longe, mesmo com a câmera longe.
        // Alfa baixo para não virar clarão; fora da Baixa só.
        CriarBurst(new Vector3(posicao.x, y, posicao.z), new ConfigBurst
        {
            quantidade = Qtd(14),
            duracaoVida = 0.80f,
            velocidade = 3.6f,
            tamanho = 0.16f,
            corInicio = new Color(1f, 1f, 1f, 0.75f),
            corMeio = new Color(cor.r, cor.g, cor.b, 0.65f),
            corFim = new Color(cor.r, cor.g, cor.b, 0f),
            gravidade = -1.1f,
            raioEmissao = 0.55f,
            hemisferio = true,
            esticar = true,
            comprimentoEsticar = 2.8f
        });
        FlashImpacto(new Vector3(posicao.x, y + 0.8f, posicao.z), cor, 2.4f);
    }

    // Um anel plano no chão (grosso ou fino) expandindo e sumindo.
    private static bool CriarAnelChao(
        Vector3 posicao, Color cor, float raioFinal, float duracao,
        float alfa, float atraso, bool fino, float alturaSobreSolo)
    {
        if (expansoesVivas >= TetoExpansoesVivas) return false;

        float y = MapaTerrenoOrbit.AlturaSolo(posicao) + alturaSobreSolo;
        EfeitoExpansao expansao = ObterExpansao();
        GameObject obj = expansao.gameObject;
        expansao.filtro.sharedMesh = fino ? MalhaAnelFino() : MalhaAnel();
        obj.transform.position = new Vector3(posicao.x, y, posicao.z);
        obj.transform.localScale = Vector3.one * 0.6f;

        expansao.tamanhoFinal = raioFinal * 2f;
        expansao.duracao = duracao;
        expansao.alfaInicial = alfa;
        expansao.corBase = cor;
        expansao.soHorizontal = true;
        expansao.escalaY = 1f;
        expansao.atraso = atraso;
        expansao.expoenteAlfa = 0.65f; // segura o brilho e some no fim
        expansao.suavizacaoCubica = false;
        expansoesVivas++;
        expansao.Reiniciar();
        obj.SetActive(true);
        return true;
    }

    // Disco plano suave no chão (centro do anel de captura).
    private static bool CriarDiscoChao(
        Vector3 posicao, Color cor, float raioFinal, float duracao, float alfa)
    {
        if (expansoesVivas >= TetoExpansoesVivas) return false;

        float y = MapaTerrenoOrbit.AlturaSolo(posicao) + 0.16f;
        EfeitoExpansao expansao = ObterExpansao();
        GameObject obj = expansao.gameObject;
        expansao.filtro.sharedMesh = MalhaDisco();
        obj.transform.position = new Vector3(posicao.x, y, posicao.z);
        obj.transform.localScale = Vector3.one * 0.6f;

        expansao.tamanhoFinal = raioFinal * 2f;
        expansao.duracao = duracao;
        expansao.alfaInicial = alfa;
        expansao.corBase = cor;
        expansao.soHorizontal = true;
        expansao.escalaY = 1f;
        expansao.atraso = 0f;
        expansao.expoenteAlfa = 1.3f;
        expansao.suavizacaoCubica = false;
        expansoesVivas++;
        expansao.Reiniciar();
        obj.SetActive(true);
        return true;
    }

    private static Mesh malhaAnel;
    private static Mesh malhaAnelFino;
    private static Mesh malhaDisco;

    // Anel plano (rosquinha achatada) de raio externo 0,5, no plano XZ.
    private static Mesh MalhaAnel()
    {
        if (malhaAnel == null) malhaAnel = CriarMalhaAnel(0.40f, "Anel_Orbit");
        return malhaAnel;
    }

    // Mesmo anel, faixa mais fina (eco da captura e onda de choque).
    private static Mesh MalhaAnelFino()
    {
        if (malhaAnelFino == null)
            malhaAnelFino = CriarMalhaAnel(0.465f, "AnelFino_Orbit");
        return malhaAnelFino;
    }

    private static Mesh CriarMalhaAnel(float raioInterno, string nome)
    {
        const int lados = 48;
        const float raioExterno = 0.5f;
        Vector3[] vertices = new Vector3[lados * 2];
        int[] triangulos = new int[lados * 6];
        for (int i = 0; i < lados; i++)
        {
            float angulo = i / (float)lados * Mathf.PI * 2f;
            float cos = Mathf.Cos(angulo);
            float sin = Mathf.Sin(angulo);
            vertices[i * 2] = new Vector3(cos * raioInterno, 0f, sin * raioInterno);
            vertices[i * 2 + 1] = new Vector3(cos * raioExterno, 0f, sin * raioExterno);
            int proximo = ((i + 1) % lados) * 2;
            int t = i * 6;
            triangulos[t] = i * 2;
            triangulos[t + 1] = proximo;
            triangulos[t + 2] = i * 2 + 1;
            triangulos[t + 3] = i * 2 + 1;
            triangulos[t + 4] = proximo;
            triangulos[t + 5] = proximo + 1;
        }
        Mesh malha = new Mesh { name = nome };
        malha.vertices = vertices;
        malha.triangles = triangulos;
        malha.RecalculateNormals();
        malha.RecalculateBounds();
        return malha;
    }

    // Disco plano cheio de raio 0,5, no plano XZ (leque de triângulos).
    private static Mesh MalhaDisco()
    {
        if (malhaDisco != null) return malhaDisco;
        const int lados = 40;
        Vector3[] vertices = new Vector3[lados + 1];
        int[] triangulos = new int[lados * 3];
        vertices[0] = Vector3.zero;
        for (int i = 0; i < lados; i++)
        {
            float angulo = i / (float)lados * Mathf.PI * 2f;
            vertices[i + 1] = new Vector3(
                Mathf.Cos(angulo) * 0.5f, 0f, Mathf.Sin(angulo) * 0.5f);
            int proximo = (i + 1) % lados;
            triangulos[i * 3] = 0;
            triangulos[i * 3 + 1] = proximo + 1;
            triangulos[i * 3 + 2] = i + 1;
        }
        malhaDisco = new Mesh { name = "Disco_Orbit" };
        malhaDisco.vertices = vertices;
        malhaDisco.triangles = triangulos;
        malhaDisco.RecalculateNormals();
        malhaDisco.RecalculateBounds();
        return malhaDisco;
    }

    // ------------------------------------------------- efeitos contínuos (anexados)
    // Rastro do motor da nave (jogador e inimigo) + brilho do motor,
    // luzes de ponta de asa e balanço visual de pouso/decolagem.
    // alturaChaoLider/escalaPousada: pousado continua a MESMA nave,
    // só menor (escalaPousada, ex.: 0,82) e assentada no solo; a
    // raiz do líder pousado fica alturaChaoLider acima do chão.
    // formaPersonagemChao/fatorTransformacaoNave: forma de chão do
    // robô de uma roda. Nessa forma o motor
    // e as luzes de asa desligam (não é mais nave) e o suporte da nave
    // encolhe/cresce com a transformação. Sem as funções (inimigo e
    // outros personagens), comportamento de sempre.
    public static void GarantirRastroMotor(
        GameObject dono, Func<bool> estaVoando, Func<bool> estaMorto, Color cor,
        float alturaChaoLider = 1f, float escalaPousada = 0.82f,
        Func<bool> formaPersonagemChao = null,
        Func<float> fatorTransformacaoNave = null)
    {
        if (dono == null || dono.GetComponent<RastroMotorOrbit>() != null) return;
        RastroMotorOrbit rastro = dono.AddComponent<RastroMotorOrbit>();
        rastro.Inicializar(estaVoando, estaMorto, cor,
            alturaChaoLider, escalaPousada,
            formaPersonagemChao, fatorTransformacaoNave);
    }

    // Fumaça contínua quando a vida está baixa (< 30%).
    // percentualVida: função que devolve 0..1. offsetLocal: de onde sai a fumaça.
    public static void GarantirFumacaDano(
        GameObject dono, Func<float> percentualVida, Vector3 offsetLocal, float escala = 1f)
    {
        if (dono == null || dono.GetComponent<FumacaDanoOrbit>() != null) return;
        FumacaDanoOrbit fumaca = dono.AddComponent<FumacaDanoOrbit>();
        fumaca.Inicializar(percentualVida, offsetLocal, escala);
    }


    // ------------------------------------------------- efeitos prefab (free)
    // Pacotes free do Drive (25/12): Cinematic Explosions, Free
    // Fire VFX URP e Magic Effects, extraidos so com o usado em
    // Resources/Modelos3D/Efeitos/Efeito_*.prefab (zip
    // OrbitDominion_TorreNeutraEfeitosFree.zip). Sem o zip, cada
    // chamada devolve false e o efeito por codigo de sempre roda.
    // Teto de vivos p/ nao empilhar overdraw no Xbox; luz, som,
    // camera, collider e script de pacote sao removidos na
    // instancia (script orfao/Cinemachine viraria erro no Play).
    private static readonly System.Collections.Generic.Dictionary<string, GameObject>
        cacheEfeitosPrefab =
            new System.Collections.Generic.Dictionary<string, GameObject>();
    private static readonly System.Collections.Generic.Dictionary<Material, Material>
        cacheMateriaisEfeito =
            new System.Collections.Generic.Dictionary<Material, Material>();
    internal static int efeitosPrefabVivos = 0;

    internal static GameObject CarregarEfeitoPrefab(string nome)
    {
        if (!cacheEfeitosPrefab.TryGetValue(nome, out GameObject prefab))
        {
            prefab = Resources.Load<GameObject>(
                "Modelos3D/Efeitos/" + nome);
            cacheEfeitosPrefab[nome] = prefab;
        }
        return prefab;
    }

    // Limpa a instancia de pacote e devolve pronta p/ tocar.
    internal static void PrepararInstanciaEfeito(GameObject obj)
    {
        foreach (Transform t in obj.GetComponentsInChildren<Transform>(true))
        {
            // Heat Distortion do Fire referencia malha/material que
            // nao vieram no recorte; Lights e luz repetida no Xbox.
            if (t.name == "Heat Distortion" || t.name == "Lights")
                t.gameObject.SetActive(false);
        }
        foreach (Light luz in obj.GetComponentsInChildren<Light>(true))
            UnityEngine.Object.Destroy(luz);
        foreach (AudioSource som in
                 obj.GetComponentsInChildren<AudioSource>(true))
            UnityEngine.Object.Destroy(som);
        foreach (Camera cam in obj.GetComponentsInChildren<Camera>(true))
            UnityEngine.Object.Destroy(cam);
        foreach (Collider col in obj.GetComponentsInChildren<Collider>(true))
            UnityEngine.Object.Destroy(col);
        foreach (MonoBehaviour script in
                 obj.GetComponentsInChildren<MonoBehaviour>(true))
            if (script != null) UnityEngine.Object.Destroy(script);
        foreach (Renderer r in obj.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            Material[] mats = r.sharedMaterials;
            bool mudou = false;
            for (int i = 0; i < mats.Length; i++)
            {
                Material convertido = MaterialEfeitoUrp(mats[i]);
                if (convertido != mats[i]) { mats[i] = convertido; mudou = true; }
            }
            if (mudou) r.sharedMaterials = mats;
        }
    }

    // Material de pacote fora do URP (Magic Effects usa
    // Particles/Standard Unlit do Built-in: rosa no URP) vira
    // URP Particles/Unlit mantendo textura/cor/blend. Shader
    // Graph URP (Fire/Explosao) passa intacto.
    private static Material MaterialEfeitoUrp(Material origem)
    {
        if (origem == null || origem.shader == null) return origem;
        string nomeShader = origem.shader.name;
        if (nomeShader.StartsWith("Universal Render Pipeline") ||
            nomeShader.StartsWith("Shader Graphs"))
            return origem;
        if (cacheMateriaisEfeito.TryGetValue(origem, out Material pronto)
            && pronto != null)
            return pronto;
        Shader shader = Shader.Find(
            "Universal Render Pipeline/Particles/Unlit");
        if (shader == null) return origem;
        Material material = new Material(shader);
        Texture tex = origem.HasProperty("_MainTex")
            ? origem.GetTexture("_MainTex") : null;
        if (tex != null && material.HasProperty("_BaseMap"))
            material.SetTexture("_BaseMap", tex);
        if (origem.HasProperty("_Color") &&
            material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", origem.GetColor("_Color"));
        if (material.HasProperty("_Surface"))
            material.SetFloat("_Surface", 1f);
        // _DstBlend 1 (One) = aditivo, o brilho do pacote.
        bool aditivo = origem.HasProperty("_DstBlend") &&
            origem.GetFloat("_DstBlend") < 1.5f;
        if (material.HasProperty("_Blend"))
            material.SetFloat("_Blend", aditivo ? 1f : 0f);
        if (material.HasProperty("_ZWrite"))
            material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = 3000;
        cacheMateriaisEfeito[origem] = material;
        return material;
    }

    private static bool TentarEfeitoPrefab(
        string nome, Vector3 posicao, float escala, float duracao)
    {
        OpcoesOrbit.GarantirCarregado();
        int teto = QualidadeBaixa ? 2 : 4;
        if (efeitosPrefabVivos >= teto) return false;
        GameObject prefab = CarregarEfeitoPrefab(nome);
        if (prefab == null) return false;
        GameObject obj = UnityEngine.Object.Instantiate(
            prefab, posicao, Quaternion.identity);
        obj.name = nome;
        obj.transform.localScale = Vector3.one * Mathf.Max(0.1f, escala);
        PrepararInstanciaEfeito(obj);
        EfeitoPrefabOrbit auto = obj.AddComponent<EfeitoPrefabOrbit>();
        auto.tempoRestante = duracao;
        efeitosPrefabVivos++;
        foreach (ParticleSystem ps in
                 obj.GetComponentsInChildren<ParticleSystem>(true))
            ps.Play(true);
        return true;
    }

    // ------------------------------------------------------------- partículas base
    // Struct (não classe): montar a configuração não aloca na pilha de
    // objetos a cada faísca/explosão. Quem chama sempre preenche
    // quantidade/duracaoVida/velocidade/tamanho/cores/gravidade/raio;
    // os campos opcionais nascem 0/false e o CriarBurst traduz 0 para o
    // padrão antigo (crescer/achatar = 1, comprimentoEsticar = 1,8).
    private struct ConfigBurst
    {
        public int quantidade;
        public float duracaoVida;
        public float velocidade;
        public float tamanho;
        public Color corInicio;
        public Color? corMeio;         // cor do meio da vida (gradiente)
        public Color corFim;
        public float gravidade;        // positivo cai, negativo sobe
        public float raioEmissao;
        public float achatarVertical;  // <1 espalha mais na horizontal
        public float crescer;          // tamanho final / inicial
        public bool hemisferio;        // emite só para cima (arco)
        public bool esticar;           // risco alinhado à velocidade
        public float comprimentoEsticar;
        public float rotacaoGrausPorSeg; // giro aleatório +/- este valor
        public float arrasto;          // 0..1, freia a partícula
    }

    private static void CriarBurst(Vector3 posicao, ConfigBurst cfg)
    {
        if (sistemasTemporariosVivos >= TetoSistemasTemporarios) return;

        // Padrões dos campos opcionais (struct nasce zerada).
        if (cfg.crescer <= 0f) cfg.crescer = 1f;
        if (cfg.achatarVertical <= 0f) cfg.achatarVertical = 1f;
        if (cfg.comprimentoEsticar <= 0f) cfg.comprimentoEsticar = 1.8f;

        // Sistema reusado do pool (antes: GameObject + ParticleSystem
        // novos a cada burst, Destroy no fim). Ativa antes de
        // configurar: o ConfigurarSistema para/limpa o sistema antes de
        // mexer em duração/loop (lição do erro no Console) e o Play só
        // vem com tudo pronto, no mesmo quadro — nada pisca errado.
        GameObject obj = PoolOrbit.Obter(ChavePoolParticulas,
                                         fabricaParticulas);
        EfeitoAutoDestruir auto = obj.GetComponent<EfeitoAutoDestruir>();
        ParticleSystem ps = auto.particulas;
        obj.transform.position = posicao;
        obj.transform.rotation = Quaternion.identity;
        obj.transform.localScale = Vector3.one;
        obj.SetActive(true);

        ConfigurarSistema(ps, cfg.corInicio, cfg.corFim, cfg.duracaoVida,
                          cfg.tamanho, cfg.gravidade, cfg.crescer,
                          cfg.corMeio, null,
                          cfg.rotacaoGrausPorSeg, cfg.arrasto, auto);
        ParticleSystem.MainModule main = ps.main;
        main.loop = false;
        main.duration = 0.12f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(cfg.velocidade * 0.45f, cfg.velocidade);
        main.maxParticles = Mathf.Max(8, cfg.quantidade * 2);

        ParticleSystem.EmissionModule emissao = ps.emission;
        emissao.enabled = true;
        emissao.rateOverTime = 0f;
        auto.bursts[0] = new ParticleSystem.Burst(0f, (short)cfg.quantidade);
        emissao.SetBursts(auto.bursts);

        ParticleSystem.ShapeModule forma = ps.shape;
        forma.enabled = true;
        forma.shapeType = cfg.hemisferio
            ? ParticleSystemShapeType.Hemisphere
            : ParticleSystemShapeType.Sphere;
        forma.radius = cfg.raioEmissao;
        forma.scale = new Vector3(1f, cfg.achatarVertical, 1f);
        forma.rotation = Vector3.zero;

        if (cfg.esticar && auto.renderizadorParticulas != null)
        {
            auto.renderizadorParticulas.renderMode =
                ParticleSystemRenderMode.Stretch;
            auto.renderizadorParticulas.lengthScale =
                cfg.comprimentoEsticar;
            auto.renderizadorParticulas.velocityScale = 0.10f;
        }

        sistemasTemporariosVivos++;
        auto.contado = true;
        auto.quadroNascimento = Time.frameCount;
        auto.tempoRestante = 0.15f + cfg.duracaoVida + 0.1f;
        ps.Play();
    }

    // Configuração comum dos sistemas (burst e contínuos).
    // corMeio/curvaTamanho/rotacao/arrasto são opcionais (gradiente de
    // 3 cores, tamanho ao longo da vida, giro e freio da partícula).
    // cache: nos bursts reusados do pool, gradiente/curva/arrays e o
    // renderizador vêm do próprio objeto (EfeitoAutoDestruir), sem
    // alocar Gradient/AnimationCurve/arrays novos a cada efeito. Nos
    // sistemas contínuos (rastro/fumaça, criados uma vez) vem null.
    internal static void ConfigurarSistema(
        ParticleSystem ps, Color corInicio, Color corFim,
        float duracaoVida, float tamanho, float gravidade, float crescer = 1f,
        Color? corMeio = null, AnimationCurve curvaTamanho = null,
        float rotacaoGrausPorSeg = 0f, float arrasto = 0f,
        EfeitoAutoDestruir cache = null)
    {
        // AddComponent<ParticleSystem> já nasce tocando (playOnAwake padrão):
        // sem parar antes, mudar duration/loop gera o erro
        // "Setting the duration while system is still playing" no Console.
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(duracaoVida * 0.65f, duracaoVida);
        main.startSize = new ParticleSystem.MinMaxCurve(tamanho * 0.7f, tamanho * 1.25f);
        main.startColor = corInicio;
        main.gravityModifier = gravidade;
        main.maxParticles = 220;

        // Cor ao longo da vida: início -> (meio) -> sumir. Com cor do meio,
        // o alfa dela manda no meio da vida (ex.: chama que esfria).
        // Sem cor do meio, a chave do meio é a mistura exata das pontas
        // (mesma reta de cor de antes) e o alfa segura até 0,55.
        ParticleSystem.ColorOverLifetimeModule corVida = ps.colorOverLifetime;
        corVida.enabled = true;
        Gradient gradiente = cache != null ? cache.gradiente : new Gradient();
        GradientColorKey[] chavesCor = cache != null
            ? cache.chavesCor : new GradientColorKey[3];
        GradientAlphaKey[] chavesAlfa = cache != null
            ? cache.chavesAlfa : new GradientAlphaKey[3];
        Color meioCor;
        float meioTempo;
        float meioAlfa;
        if (corMeio.HasValue)
        {
            meioCor = corMeio.Value;
            meioTempo = 0.45f;
            meioAlfa = meioCor.a;
        }
        else
        {
            meioCor = Color.Lerp(corInicio, corFim, 0.5f);
            meioTempo = 0.5f;
            meioAlfa = corInicio.a;
        }
        chavesCor[0] = new GradientColorKey(
            new Color(corInicio.r, corInicio.g, corInicio.b), 0f);
        chavesCor[1] = new GradientColorKey(
            new Color(meioCor.r, meioCor.g, meioCor.b), meioTempo);
        chavesCor[2] = new GradientColorKey(
            new Color(corFim.r, corFim.g, corFim.b), 1f);
        chavesAlfa[0] = new GradientAlphaKey(corInicio.a, 0f);
        chavesAlfa[1] = new GradientAlphaKey(meioAlfa,
                                            corMeio.HasValue ? 0.45f : 0.55f);
        chavesAlfa[2] = new GradientAlphaKey(corFim.a, 1f);
        gradiente.SetKeys(chavesCor, chavesAlfa);
        corVida.color = new ParticleSystem.MinMaxGradient(gradiente);

        // Tamanho ao longo da vida: DESLIGA quando não usa — no reuso, o
        // módulo ligado pela vida anterior (ex.: fumaça que crescia)
        // não pode vazar para faísca que não cresce.
        ParticleSystem.SizeOverLifetimeModule tamanhoVida =
            ps.sizeOverLifetime;
        if (curvaTamanho != null || Mathf.Abs(crescer - 1f) > 0.01f)
        {
            tamanhoVida.enabled = true;
            AnimationCurve curva = curvaTamanho;
            if (curva == null && cache != null)
            {
                curva = cache.curvaCrescer;
                if (curva.length == 0)
                {
                    curva.AddKey(0f, 1f);
                    curva.AddKey(1f, crescer);
                }
                else
                {
                    curva.MoveKey(0, new Keyframe(0f, 1f));
                    curva.MoveKey(1, new Keyframe(1f, crescer));
                }
            }
            if (curva == null)
                curva = new AnimationCurve(
                    new Keyframe(0f, 1f), new Keyframe(1f, crescer));
            tamanhoVida.size = new ParticleSystem.MinMaxCurve(1f, curva);
        }
        else
        {
            tamanhoVida.enabled = false;
        }

        // Giro aleatório da partícula (fumaça/chama rolando). O módulo
        // trabalha em radianos por segundo. Sem giro: desliga o módulo
        // e zera a rotação inicial (reset do reuso).
        ParticleSystem.RotationOverLifetimeModule rotacao =
            ps.rotationOverLifetime;
        if (rotacaoGrausPorSeg > 0.01f)
        {
            main.startRotation = new ParticleSystem.MinMaxCurve(
                0f, Mathf.PI * 2f);
            rotacao.enabled = true;
            float rad = rotacaoGrausPorSeg * Mathf.Deg2Rad;
            rotacao.z = new ParticleSystem.MinMaxCurve(-rad, rad);
        }
        else
        {
            main.startRotation = new ParticleSystem.MinMaxCurve(0f);
            rotacao.enabled = false;
        }

        // Arrasto: freia a partícula ao longo da vida sem limitar a
        // velocidade inicial (limite bem alto, só o dampen atua).
        // Sem arrasto: desliga (reset do reuso).
        ParticleSystem.LimitVelocityOverLifetimeModule limite =
            ps.limitVelocityOverLifetime;
        if (arrasto > 0.01f)
        {
            limite.enabled = true;
            limite.space = ParticleSystemSimulationSpace.World;
            limite.limit = new ParticleSystem.MinMaxCurve(60f);
            limite.dampen = Mathf.Clamp01(arrasto);
        }
        else
        {
            limite.enabled = false;
        }

        ParticleSystemRenderer renderizador = cache != null
            ? cache.renderizadorParticulas
            : ps.GetComponent<ParticleSystemRenderer>();
        if (renderizador != null)
        {
            renderizador.material = MaterialParticula();
            renderizador.renderMode = ParticleSystemRenderMode.Billboard;
            // Reset do modo esticado da vida anterior (quem estica
            // reaplica logo depois, no CriarBurst).
            renderizador.lengthScale = 1f;
            renderizador.velocityScale = 0f;
            renderizador.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderizador.receiveShadows = false;
            renderizador.enabled = true;
        }
    }

    private static Material materialParticula;

    // Mesmo material macio das partículas para o rastro do projétil
    // (Projetil): Sprites/Default respeita a cor/alfa do gradiente do
    // TrailRenderer e a bolinha suave vira um risco macio, sem asset.
    internal static Material MaterialRastroProjetil()
    {
        return MaterialParticula();
    }

    private static Material MaterialParticula()
    {
        if (materialParticula != null) return materialParticula;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        materialParticula = new Material(shader)
        {
            name = "Material_Particulas_Orbit",
            mainTexture = TexturaCirculoSuave()
        };
        return materialParticula;
    }

    private static Texture2D texturaCirculo;

    // Bolinha macia desenhada por código (sem asset de textura).
    private static Texture2D TexturaCirculoSuave()
    {
        if (texturaCirculo != null) return texturaCirculo;
        const int tamanho = 64;
        texturaCirculo = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false);
        texturaCirculo.name = "CirculoSuave_Orbit";
        for (int y = 0; y < tamanho; y++)
        {
            for (int x = 0; x < tamanho; x++)
            {
                float dx = (x / (float)(tamanho - 1)) * 2f - 1f;
                float dy = (y / (float)(tamanho - 1)) * 2f - 1f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alfa = Mathf.Clamp01(1f - dist);
                alfa = alfa * alfa * (3f - 2f * alfa);
                texturaCirculo.SetPixel(x, y, new Color(1f, 1f, 1f, alfa));
            }
        }
        texturaCirculo.Apply();
        return texturaCirculo;
    }
}

// Expande e some (flash, onda de choque, anéis e disco de captura).
// Campos novos são opcionais: atraso (eco), escalaY (esfera achatada),
// expoenteAlfa (<1 segura o brilho, >1 some depressa), suavizacaoCubica
// (arranca rápido, como onda). Objeto reusado do pool: ao
// terminar volta para a pilha em vez de Destroy.
public class EfeitoExpansao : MonoBehaviour
{
    public float tamanhoFinal = 3f;
    public float duracao = 0.3f;
    public float alfaInicial = 0.6f;
    public Color corBase = Color.white;
    public bool soHorizontal = false;
    public float escalaY = 1f;
    public float atraso = 0f;
    public float expoenteAlfa = 1f;
    public bool suavizacaoCubica = false;

    // Reuso (pool): filtro/renderizador em cache, material próprio
    // criado uma vez e contador de teto descontado uma vez só.
    internal MeshFilter filtro;
    internal bool contado = false;
    private int quadroNascimento = -1;
    private float tempo = 0f;
    private float tamanhoInicial;
    private MeshRenderer renderizador;
    private Material materialProprio;

    void Awake()
    {
        filtro = GetComponent<MeshFilter>();
        renderizador = GetComponent<MeshRenderer>();
        if (renderizador != null && renderizador.sharedMaterial != null)
        {
            // Material próprio: o alfa muda a cada quadro sem sujar o
            // cache compartilhado. Criado uma vez e reusado a vida toda
            // do objeto (a cor/alfa de cada efeito é aplicada no
            // Reiniciar e a cada quadro do Update).
            materialProprio = new Material(renderizador.sharedMaterial);
            renderizador.material = materialProprio;
        }
    }

    // Prepara uma nova vida (campos já configurados por quem chamou):
    // relógio zerado, tamanho inicial da escala atual, cor/alfa
    // aplicados e visibilidade conforme o atraso.
    internal void Reiniciar()
    {
        tempo = 0f;
        quadroNascimento = Time.frameCount;
        tamanhoInicial = transform.localScale.x;
        contado = true;
        if (renderizador != null)
        {
            if (materialProprio == null &&
                renderizador.sharedMaterial != null)
            {
                materialProprio =
                    new Material(renderizador.sharedMaterial);
                renderizador.material = materialProprio;
            }
            if (materialProprio != null)
                materialProprio.color = new Color(
                    corBase.r, corBase.g, corBase.b, alfaInicial);
            renderizador.enabled = atraso <= 0f;
        }
    }

    void Update()
    {
        // Não expande no quadro em que nasceu (igual ao objeto novo de
        // antes, cujo Update só rodava no quadro seguinte).
        if (Time.frameCount <= quadroNascimento) return;
        tempo += Time.deltaTime;
        if (tempo < atraso) return;
        if (renderizador != null && !renderizador.enabled)
            renderizador.enabled = true;

        float t = duracao > 0f ? Mathf.Clamp01((tempo - atraso) / duracao) : 1f;
        float restante = 1f - t;
        float suave = suavizacaoCubica
            ? 1f - restante * restante * restante
            : 1f - restante * restante;
        float tamanho = Mathf.Lerp(tamanhoInicial, tamanhoFinal, suave);
        transform.localScale = soHorizontal
            ? new Vector3(tamanho, 1f, tamanho)
            : new Vector3(tamanho, tamanho * escalaY, tamanho);

        if (materialProprio != null)
        {
            float alfa = alfaInicial * Mathf.Pow(restante, expoenteAlfa);
            materialProprio.color =
                new Color(corBase.r, corBase.g, corBase.b, alfa);
        }

        if (t >= 1f)
            EfeitosOrbit.DevolverExpansao(this);
    }

    void OnDestroy()
    {
        // Destruído de verdade (teto do pool/cena): desconta do limite
        // se ainda estava contado e libera o material próprio.
        EfeitosOrbit.DescontarExpansao(this);
        if (materialProprio != null) Destroy(materialProprio);
    }
}

// Fim da vida do burst de partículas: devolve o sistema ao pool
// (antes: Destroy) e desconta do contador de limite. Também guarda os
// caches reusados a cada configuração do sistema (gradiente, curva,
// arrays de chaves/burst e renderizador), para o reuso não alocar.
public class EfeitoAutoDestruir : MonoBehaviour
{
    public float tempoRestante = 1f;
    internal bool contado = false;
    internal int quadroNascimento = -1;
    internal ParticleSystem particulas;
    internal ParticleSystemRenderer renderizadorParticulas;
    internal readonly Gradient gradiente = new Gradient();
    internal readonly GradientColorKey[] chavesCor =
        new GradientColorKey[3];
    internal readonly GradientAlphaKey[] chavesAlfa =
        new GradientAlphaKey[3];
    internal readonly AnimationCurve curvaCrescer = new AnimationCurve();
    internal readonly ParticleSystem.Burst[] bursts =
        new ParticleSystem.Burst[1];

    void Awake()
    {
        particulas = GetComponent<ParticleSystem>();
        renderizadorParticulas =
            GetComponent<ParticleSystemRenderer>();
    }

    void Update()
    {
        if (!contado || Time.frameCount <= quadroNascimento) return;
        tempoRestante -= Time.deltaTime;
        if (tempoRestante <= 0f)
            EfeitosOrbit.DevolverParticulas(this);
    }

    void OnDestroy()
    {
        EfeitosOrbit.DescontarParticulas(this);
    }
}

// Destroço sólido de explosão: voa com gravidade, gira, quica no solo
// (perdendo força) e encolhe até sumir. Sem física/collider: barato.
public class DestrocoOrbit : MonoBehaviour
{
    public Vector3 velocidade;
    public Vector3 eixoRotacao = Vector3.up;
    public float velocidadeRotacao = 360f; // graus por segundo
    public float tempoVida = 1.2f;

    internal MeshRenderer renderizador;
    internal bool contado = false;
    private int quadroNascimento = -1;
    private float tempo = 0f;
    private Vector3 escalaInicial;

    void Awake()
    {
        renderizador = GetComponent<MeshRenderer>();
    }

    // Nova vida do destroço reusado: relógio zerado e escala inicial da
    // escala configurada (o encolhimento do fim parte dela).
    internal void Reiniciar()
    {
        tempo = 0f;
        quadroNascimento = Time.frameCount;
        escalaInicial = transform.localScale;
        contado = true;
    }

    void Update()
    {
        if (Time.frameCount <= quadroNascimento) return;
        float dt = Time.deltaTime;
        tempo += dt;
        if (tempo >= tempoVida)
        {
            EfeitosOrbit.DevolverDestroco(this);
            return;
        }

        velocidade.y -= 13.5f * dt; // gravidade um pouco mais pesada
        Vector3 posicao = transform.position + velocidade * dt;

        float solo = MapaTerrenoOrbit.AlturaSolo(posicao) +
                     escalaInicial.y * 0.5f;
        if (posicao.y < solo)
        {
            posicao.y = solo;
            if (velocidade.y < -1.2f)
            {
                velocidade.y = -velocidade.y * 0.38f; // quique
                velocidade.x *= 0.65f;
                velocidade.z *= 0.65f;
                velocidadeRotacao *= 0.6f;
            }
            else
            {
                // Assentado: desliza e para de girar aos poucos.
                velocidade.y = 0f;
                float freio = Mathf.Max(0f, 1f - 6f * dt);
                velocidade.x *= freio;
                velocidade.z *= freio;
                velocidadeRotacao *= freio;
            }
        }
        transform.position = posicao;
        transform.Rotate(eixoRotacao, velocidadeRotacao * dt, Space.World);

        // Encolhe nos últimos 0,25 s em vez de sumir de repente.
        float restante = tempoVida - tempo;
        if (restante < 0.25f)
            transform.localScale = escalaInicial * (restante / 0.25f);
    }

    void OnDestroy()
    {
        EfeitosOrbit.DescontarDestroco(this);
    }
}

// Rastro do motor + brilho pulsante atrás da nave, luzes de ponta de asa
// (vermelha à esquerda, verde à direita, com strobe duplo) e balanço
// visual de voo/pouso/decolagem. É o mesmo componente no jogador
// (LiderController) e no inimigo (InimigoIA): tudo é derivado do
// movimento real do transform (velocidade horizontal/vertical medida
// quadro a quadro), então funciona igual nos dois sem mexer na IA.
// Nada aqui altera posição/rotação de gameplay: o balanço mexe só no
// suporte do modelo FBX ("Modelo_Nave_Lider"), e o resto são partículas
// e emissivos filhos. Respeita qualidade gráfica e as opções de reduzir
// clarões/tremida.
public class RastroMotorOrbit : MonoBehaviour
{
    private Func<bool> estaVoando;
    private Func<bool> estaMorto;
    private Func<bool> formaPersonagemChao;
    private Func<float> fatorTransformacaoNave;
    private Color cor;
    private Color corQuente;
    private ParticleSystem particulas;
    private GameObject brilhoMotor;   // núcleo emissivo
    private GameObject haloMotor;     // halo transparente em volta
    private MeshRenderer renderizadorBrilho;
    private float fasePulso;
    private float ultimaIntensidadeBrilho = -1f;
    private float intensidadeMotorSuave = 0f; // liga/desliga sem corte seco

    // Luzes de ponta de asa (emissivo + halo, sem PointLight).
    private GameObject luzAsaEsquerda;
    private GameObject luzAsaDireita;
    private GameObject haloAsaEsquerda;
    private GameObject haloAsaDireita;
    private MeshRenderer renderizadorLuzEsquerda;
    private MeshRenderer renderizadorLuzDireita;
    private Vector3 escalaLuzAsa;
    private Vector3 escalaHaloAsa;
    private float faseLuz;
    private float brilhoStrobeSuave = 0f;
    private float ultimaIntensidadeLuz = -1f;
    private bool luzParadaAplicada = false;

    // Velocidade real medida do transform (vale para jogador e inimigo,
    // já inclui turbo, peso das tropas e recuo da IA).
    private Vector3 posicaoAnterior;
    private bool temPosicaoAnterior = false;
    private Vector3 velocidadeHorizontalSuave = Vector3.zero;
    private float velocidadeVerticalRealSuave = 0f;
    private float fatorVelocidadeSuave = 0f;

    // Balanço visual: mola amortecida no suporte do modelo (pouso/
    // decolagem) + flutuação suave pairando.
    private Transform suporteModelo;
    private Vector3 suportePosicaoBase;
    private Quaternion suporteRotacaoBase;
    private Vector3 suporteEscalaBase = Vector3.one;
    private float suporteMeiaAltura = 0.5f;  // metade da altura do modelo (mundo)
    private float alturaChaoLider = 1f;
    private float escalaPousada = 0.82f;
    private float fatorEscalaAtual = 1f;     // 1 voando, escalaPousada no chão
    private bool fatorEscalaInicializado = false;
    private float timerBuscaSuporte = 0f;
    private float molaY = 0f;
    private float molaVelocidadeY = 0f;
    private float faseHover = 0f;
    private float amplitudeHoverSuave = 0f;
    private bool voandoAnterior = false;
    private bool estadoVooInicializado = false;
    private float picoDescida = 0f;
    private bool pousoArmado = false;

    public void Inicializar(Func<bool> voando, Func<bool> morto, Color corRastro,
        float alturaChao = 1f, float escalaNavePousada = 0.82f,
        Func<bool> personagemChao = null,
        Func<float> fatorTransformacao = null)
    {
        estaVoando = voando;
        estaMorto = morto;
        formaPersonagemChao = personagemChao;
        fatorTransformacaoNave = fatorTransformacao;
        cor = corRastro;
        alturaChaoLider = Mathf.Max(0.1f, alturaChao);
        escalaPousada = Mathf.Clamp(escalaNavePousada, 0.5f, 1f);
        faseLuz = UnityEngine.Random.Range(0f, 1.6f);
        faseHover = UnityEngine.Random.Range(0f, 6.28f);
        posicaoAnterior = transform.position;
        temPosicaoAnterior = true;

        GameObject emissor = new GameObject("Efeito_RastroMotor");
        emissor.transform.SetParent(transform, false);
        emissor.transform.localPosition = new Vector3(0f, -0.05f, -1.25f);

        // Gradiente de 3 cores: nasce quase branco (quente), passa pela cor
        // da facção e some escurecendo. Tamanho: nasce fino, engrossa um
        // pouco e afina na ponta, como chama de motor.
        corQuente = Color.Lerp(cor, Color.white, 0.65f);
        Color corFria = Color.Lerp(cor, Color.black, 0.45f);
        AnimationCurve curvaTamanho = new AnimationCurve(
            new Keyframe(0f, 0.55f),
            new Keyframe(0.25f, 1.05f),
            new Keyframe(0.65f, 1.30f),
            new Keyframe(1f, 0.30f));
        particulas = emissor.AddComponent<ParticleSystem>();
        EfeitosOrbit.ConfigurarSistema(
            particulas,
            new Color(corQuente.r, corQuente.g, corQuente.b, 0.85f),
            new Color(corFria.r, corFria.g, corFria.b, 0f),
            0.55f, 0.38f, 0f, 1f,
            new Color(cor.r, cor.g, cor.b, 0.55f), curvaTamanho);

        ParticleSystem.MainModule main = particulas.main;
        main.loop = true;
        main.duration = 1f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
        main.maxParticles = 150;

        ParticleSystem.EmissionModule emissao = particulas.emission;
        emissao.rateOverTime = 0f;

        // Cone estreito apontando para trás (-Z local): jato, não nuvem.
        ParticleSystem.ShapeModule forma = particulas.shape;
        forma.shapeType = ParticleSystemShapeType.Cone;
        forma.angle = 16f;
        forma.radius = 0.14f;
        forma.rotation = new Vector3(0f, 180f, 0f);

        // Brilho do motor: núcleo emissivo claro + halo transparente da cor
        // da facção, os dois pulsando juntos na traseira.
        brilhoMotor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        brilhoMotor.name = "Efeito_BrilhoMotor";
        Destroy(brilhoMotor.GetComponent<Collider>());
        brilhoMotor.transform.SetParent(transform, false);
        brilhoMotor.transform.localPosition = new Vector3(0f, -0.05f, -1.3f);
        brilhoMotor.transform.localScale = Vector3.one * 0.40f;
        renderizadorBrilho = brilhoMotor.GetComponent<MeshRenderer>();
        renderizadorBrilho.sharedMaterial =
            ModeloOrbit.MaterialEmissivo(corQuente, 2.0f);
        renderizadorBrilho.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        renderizadorBrilho.receiveShadows = false;

        haloMotor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        haloMotor.name = "Efeito_HaloMotor";
        Destroy(haloMotor.GetComponent<Collider>());
        haloMotor.transform.SetParent(transform, false);
        haloMotor.transform.localPosition = new Vector3(0f, -0.05f, -1.34f);
        haloMotor.transform.localScale = Vector3.one * 0.78f;
        MeshRenderer mrHalo = haloMotor.GetComponent<MeshRenderer>();
        mrHalo.sharedMaterial = ModeloOrbit.MaterialTransparente(
            new Color(cor.r, cor.g, cor.b, 0.30f));
        mrHalo.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        mrHalo.receiveShadows = false;

        // Luzes de navegação nas pontas das asas: vermelha à esquerda
        // (-X) e verde à direita (+X), como avião de verdade. A raiz do
        // líder tem escala achatada (1,5 / 0,7 / 1,5 na cena), então
        // posição e tamanho são compensados pela escala do pai para a
        // luz sair redonda e no lugar certo no mundo (o modelo da nave
        // tem 2,6 m na maior dimensão: pontas perto de +-1,2 m).
        Vector3 escalaPai = transform.lossyScale;
        escalaLuzAsa = new Vector3(
            0.17f / Mathf.Max(Mathf.Abs(escalaPai.x), 0.01f),
            0.17f / Mathf.Max(Mathf.Abs(escalaPai.y), 0.01f),
            0.17f / Mathf.Max(Mathf.Abs(escalaPai.z), 0.01f));
        escalaHaloAsa = escalaLuzAsa * 2.6f;
        luzAsaEsquerda = CriarLuzAsa("Efeito_LuzAsaEsquerda",
            new Color(1f, 0.16f, 0.12f), -1f,
            out renderizadorLuzEsquerda, out haloAsaEsquerda);
        luzAsaDireita = CriarLuzAsa("Efeito_LuzAsaDireita",
            new Color(0.15f, 1f, 0.35f), 1f,
            out renderizadorLuzDireita, out haloAsaDireita);

        particulas.Play();
    }

    private GameObject CriarLuzAsa(
        string nome, Color corLuz, float lado,
        out MeshRenderer renderizador, out GameObject halo)
    {
        Vector3 escalaPai = transform.lossyScale;
        Vector3 posicaoLocal = new Vector3(
            lado * 1.18f / Mathf.Max(Mathf.Abs(escalaPai.x), 0.01f),
            0.10f / Mathf.Max(Mathf.Abs(escalaPai.y), 0.01f),
            -0.18f / Mathf.Max(Mathf.Abs(escalaPai.z), 0.01f));

        GameObject luz = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        luz.name = nome;
        Destroy(luz.GetComponent<Collider>());
        luz.transform.SetParent(transform, false);
        luz.transform.localPosition = posicaoLocal;
        luz.transform.localScale = escalaLuzAsa;
        renderizador = luz.GetComponent<MeshRenderer>();
        renderizador.sharedMaterial = ModeloOrbit.MaterialEmissivo(corLuz, 1.2f);
        renderizador.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        renderizador.receiveShadows = false;

        halo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        halo.name = nome + "_Halo";
        Destroy(halo.GetComponent<Collider>());
        halo.transform.SetParent(transform, false);
        halo.transform.localPosition = posicaoLocal;
        halo.transform.localScale = escalaHaloAsa;
        MeshRenderer mrHalo = halo.GetComponent<MeshRenderer>();
        mrHalo.sharedMaterial = ModeloOrbit.MaterialTransparente(
            new Color(corLuz.r, corLuz.g, corLuz.b, 0.28f));
        mrHalo.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        mrHalo.receiveShadows = false;
        return luz;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        bool morto = estaMorto != null && estaMorto();
        bool voando = estaVoando != null && estaVoando();
        bool partidaAtiva = GameManager.Instance != null &&
                            GameManager.Instance.JogoEstaAtivo();
        OpcoesOrbit.GarantirCarregado();

        AtualizarVelocidadeReal(dt, morto, partidaAtiva);
        float alturaAcimaSolo = transform.position.y -
            MapaTerrenoOrbit.AlturaSolo(transform.position);

        // Motor ligado voando e durante a descida/subida da transição
        // (antes cortava no instante do pouso, com a nave ainda no ar).
        // Pousada no chão (altura ~1 m) ele desliga suave.
        bool formaPersonagem = formaPersonagemChao != null &&
            formaPersonagemChao();
        bool motorLigado = partidaAtiva && !morto && !formaPersonagem &&
            (voando || alturaAcimaSolo > 1.55f ||
             Mathf.Abs(velocidadeVerticalRealSuave) > 0.9f);
        intensidadeMotorSuave = Mathf.MoveTowards(
            intensidadeMotorSuave, motorLigado ? 1f : 0f, dt * 5f);

        AtualizarMola(dt, voando, morto, partidaAtiva, alturaAcimaSolo);
        AtualizarRastro();
        AtualizarBrilhoMotor(dt);
        AtualizarLuzesAsa(dt, partidaAtiva && !morto && !formaPersonagem,
            voando);
        AplicarBalancoVisual(dt, voando, motorLigado);
    }

    // Mede a velocidade de verdade pelo deslocamento do transform.
    // Teleporte (renascer na base) é ignorado para não gerar pico falso.
    private void AtualizarVelocidadeReal(float dt, bool morto, bool partidaAtiva)
    {
        if (!temPosicaoAnterior || dt <= 0.0001f)
        {
            posicaoAnterior = transform.position;
            temPosicaoAnterior = true;
            return;
        }

        Vector3 deslocamento = transform.position - posicaoAnterior;
        posicaoAnterior = transform.position;
        if (deslocamento.magnitude > 3.5f)
        {
            velocidadeHorizontalSuave = Vector3.zero;
            velocidadeVerticalRealSuave = 0f;
            fatorVelocidadeSuave = 0f;
            molaY = 0f;
            molaVelocidadeY = 0f;
            pousoArmado = false;
            picoDescida = 0f;
            return;
        }

        Vector3 velocidadeHorizontal = new Vector3(
            deslocamento.x, 0f, deslocamento.z) / dt;
        float velocidadeVertical = deslocamento.y / dt;
        if (morto || !partidaAtiva)
        {
            velocidadeHorizontal = Vector3.zero;
            velocidadeVertical = 0f;
        }

        float suavizarH = 1f - Mathf.Exp(-8f * dt);
        velocidadeHorizontalSuave = Vector3.Lerp(
            velocidadeHorizontalSuave, velocidadeHorizontal, suavizarH);
        float suavizarV = 1f - Mathf.Exp(-10f * dt);
        velocidadeVerticalRealSuave = Mathf.Lerp(
            velocidadeVerticalRealSuave, velocidadeVertical, suavizarV);

        // 13,5 m/s ~ voo rápido (jogador 14, turbo passa disso e satura).
        float fatorAlvo = Mathf.Clamp01(
            velocidadeHorizontalSuave.magnitude / 13.5f);
        fatorVelocidadeSuave = Mathf.Lerp(
            fatorVelocidadeSuave, fatorAlvo, 1f - Mathf.Exp(-5f * dt));
    }

    // 0 pairando/pousada, 1 em voo rápido ou subindo forte na decolagem.
    private float FatorMotor
    {
        get
        {
            float subida = Mathf.Clamp01(
                Mathf.Abs(velocidadeVerticalRealSuave) / 6f);
            return Mathf.Clamp01(fatorVelocidadeSuave + subida * 0.25f);
        }
    }

    private void AtualizarRastro()
    {
        if (particulas == null) return;
        float fator = FatorMotor;

        // Quantidade, tamanho, vida e velocidade das partículas crescem
        // com a velocidade: pairando é um fiozinho, rápido é um jato.
        // (startSize/startSpeed/startLifetime podem mudar com o sistema
        // tocando; só duration/loop é que não podem.)
        ParticleSystem.EmissionModule emissao = particulas.emission;
        float taxaBase = OpcoesOrbit.qualidadeGrafica <= 0 ? 16f
                       : OpcoesOrbit.qualidadeGrafica == 1 ? 28f : 40f;
        emissao.rateOverTime =
            taxaBase * (0.50f + 0.85f * fator) * intensidadeMotorSuave;

        ParticleSystem.MainModule main = particulas.main;
        float tamanho = 0.38f * (0.82f + 0.50f * fator);
        main.startSize = new ParticleSystem.MinMaxCurve(
            tamanho * 0.7f, tamanho * 1.25f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(
            0.5f + 0.9f * fator, 1.2f + 2.2f * fator);
        float vida = 0.42f + 0.28f * fator;
        main.startLifetime = new ParticleSystem.MinMaxCurve(
            vida * 0.65f, vida);

        // As partículas ficam para trás no mundo, contra o movimento real
        // (não só contra o bico: voando de lado o rastro acompanha) e
        // descem um pouco quando a nave sobe.
        ParticleSystem.VelocityOverLifetimeModule velocidade =
            particulas.velocityOverLifetime;
        velocidade.enabled = true;
        velocidade.space = ParticleSystemSimulationSpace.World;
        Vector3 frente = transform.forward;
        frente.y = 0f;
        if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
        frente.Normalize();
        Vector3 direcaoTras = -frente;
        float velocidadeReal = velocidadeHorizontalSuave.magnitude;
        if (velocidadeReal > 1f)
        {
            direcaoTras = -(velocidadeHorizontalSuave / velocidadeReal * 0.65f
                            + frente * 0.35f);
            if (direcaoTras.sqrMagnitude > 0.01f)
                direcaoTras.Normalize();
            else
                direcaoTras = -frente;
        }
        float forcaTras = 2.4f + velocidadeReal * 0.32f + fator * 1.2f;
        Vector3 paraTras = direcaoTras * forcaTras;
        paraTras.y = -velocidadeVerticalRealSuave * 0.35f;
        velocidade.x = paraTras.x;
        velocidade.y = paraTras.y;
        velocidade.z = paraTras.z;
    }

    private void AtualizarBrilhoMotor(float dt)
    {
        if (brilhoMotor == null) return;
        bool visivel = intensidadeMotorSuave > 0.03f;
        if (brilhoMotor.activeSelf != visivel)
            brilhoMotor.SetActive(visivel);
        // Na qualidade Baixa o halo transparente do motor fica desligado
        // (é overdraw colado na nave o tempo todo, igual aos halos das
        // asas); o núcleo emissivo continua marcando o motor.
        bool haloVisivel = visivel && OpcoesOrbit.qualidadeGrafica > 0;
        if (haloMotor != null && haloMotor.activeSelf != haloVisivel)
            haloMotor.SetActive(haloVisivel);
        if (!visivel) return;

        float fator = FatorMotor;
        // Pulso com duas frequências (menos mecânico), amolecido pela
        // opção "reduzir clarões". O tamanho e o brilho do núcleo
        // crescem com a velocidade e somem suave ao pousar.
        float fatorClaroes = 0.70f + 0.30f * OpcoesOrbit.FatorClaroes;
        fasePulso += dt * (11f + 7f * fator);
        float pulso = 0.07f * Mathf.Sin(fasePulso)
                    + 0.03f * Mathf.Sin(fasePulso * 2.7f);
        float escala = (0.34f + 0.20f * fator + pulso) *
                       fatorClaroes * (0.35f + 0.65f * intensidadeMotorSuave);
        brilhoMotor.transform.localScale = Vector3.one * escala;
        if (haloMotor != null)
            haloMotor.transform.localScale =
                Vector3.one * escala * (1.8f + 0.5f * fator);

        if (renderizadorBrilho != null)
        {
            float intensidade = 1.5f + 1.7f * fator;
            if (Mathf.Abs(intensidade - ultimaIntensidadeBrilho) >= 0.1f)
            {
                ultimaIntensidadeBrilho = intensidade;
                renderizadorBrilho.sharedMaterial =
                    ModeloOrbit.MaterialEmissivo(corQuente, intensidade);
            }
        }
    }

    private void AtualizarLuzesAsa(float dt, bool visivel, bool voando)
    {
        if (luzAsaEsquerda == null || luzAsaDireita == null) return;
        bool mostrarHalo = visivel && OpcoesOrbit.qualidadeGrafica > 0;
        if (luzAsaEsquerda.activeSelf != visivel)
            luzAsaEsquerda.SetActive(visivel);
        if (luzAsaDireita.activeSelf != visivel)
            luzAsaDireita.SetActive(visivel);
        if (haloAsaEsquerda != null && haloAsaEsquerda.activeSelf != mostrarHalo)
            haloAsaEsquerda.SetActive(mostrarHalo);
        if (haloAsaDireita != null && haloAsaDireita.activeSelf != mostrarHalo)
            haloAsaDireita.SetActive(mostrarHalo);
        if (!visivel) return;

        // Com "reduzir clarões" ou na qualidade Baixa: acesas fracas e
        // paradas (aplica uma vez, sem trocar material a cada quadro).
        if (OpcoesOrbit.reduzirClaroes || OpcoesOrbit.qualidadeGrafica <= 0)
        {
            if (luzParadaAplicada) return;
            luzParadaAplicada = true;
            ultimaIntensidadeLuz = -1f;
            if (renderizadorLuzEsquerda != null)
                renderizadorLuzEsquerda.sharedMaterial =
                    ModeloOrbit.MaterialEmissivo(
                        new Color(1f, 0.16f, 0.12f), 0.8f);
            if (renderizadorLuzDireita != null)
                renderizadorLuzDireita.sharedMaterial =
                    ModeloOrbit.MaterialEmissivo(
                        new Color(0.15f, 1f, 0.35f), 0.8f);
            luzAsaEsquerda.transform.localScale = escalaLuzAsa;
            luzAsaDireita.transform.localScale = escalaLuzAsa;
            return;
        }
        luzParadaAplicada = false;

        // Strobe duplo a cada 1,6 s (dois clarões curtos), com um brilho
        // de fundo constante; pousada pisca mais fraco que voando.
        float ciclo = (Time.time + faseLuz) % 1.6f;
        bool clarao = ciclo < 0.07f || (ciclo > 0.16f && ciclo < 0.23f);
        float alvoStrobe = clarao ? 1f : 0f;
        brilhoStrobeSuave = Mathf.Lerp(brilhoStrobeSuave, alvoStrobe,
            1f - Mathf.Exp(-28f * dt));
        float forca = voando ? 1f : 0.55f;
        float intensidade = (0.55f + 2.4f * brilhoStrobeSuave) * forca;

        if (Mathf.Abs(intensidade - ultimaIntensidadeLuz) >= 0.1f)
        {
            ultimaIntensidadeLuz = intensidade;
            if (renderizadorLuzEsquerda != null)
                renderizadorLuzEsquerda.sharedMaterial =
                    ModeloOrbit.MaterialEmissivo(
                        new Color(1f, 0.16f, 0.12f), intensidade);
            if (renderizadorLuzDireita != null)
                renderizadorLuzDireita.sharedMaterial =
                    ModeloOrbit.MaterialEmissivo(
                        new Color(0.15f, 1f, 0.35f), intensidade);
        }

        float escala = 1f + 0.35f * brilhoStrobeSuave * forca;
        luzAsaEsquerda.transform.localScale = escalaLuzAsa * escala;
        luzAsaDireita.transform.localScale = escalaLuzAsa * escala;
        if (mostrarHalo)
        {
            float escalaHalo = 1f + 0.8f * brilhoStrobeSuave * forca;
            if (haloAsaEsquerda != null)
                haloAsaEsquerda.transform.localScale =
                    escalaHaloAsa * escalaHalo;
            if (haloAsaDireita != null)
                haloAsaDireita.transform.localScale =
                    escalaHaloAsa * escalaHalo;
        }
    }

    // Mola do balanço: impulso para cima ao decolar e "amortecedor"
    // afundando e voltando ao tocar o chão, proporcional à descida.
    private void AtualizarMola(
        float dt, bool voando, bool morto, bool partidaAtiva,
        float alturaAcimaSolo)
    {
        float fatorTremida = OpcoesOrbit.reduzirTremida ? 0.35f : 1f;

        if (!estadoVooInicializado)
        {
            estadoVooInicializado = true;
            voandoAnterior = voando;
        }
        else if (partidaAtiva && !morto)
        {
            if (voando && !voandoAnterior && alturaAcimaSolo < 2.2f)
            {
                // Decolagem: leve impulso visual para cima.
                molaVelocidadeY += 1.15f * fatorTremida;
                pousoArmado = false;
                picoDescida = 0f;
            }
            voandoAnterior = voando;
        }

        if (partidaAtiva && !morto && !voando)
        {
            if (velocidadeVerticalRealSuave < -1.6f)
            {
                picoDescida = Mathf.Max(
                    picoDescida, -velocidadeVerticalRealSuave);
                pousoArmado = true;
            }
            if (pousoArmado && alturaAcimaSolo <= 1.30f)
            {
                // Toque no chão: afunda um pouco e volta balançando.
                molaVelocidadeY -= Mathf.Clamp(
                    picoDescida * 0.38f, 0.75f, 1.9f) * fatorTremida;
                pousoArmado = false;
                picoDescida = 0f;
            }
        }
        else if (voando && alturaAcimaSolo > 2f)
        {
            pousoArmado = false;
            picoDescida = 0f;
        }

        if (morto)
        {
            molaY = Mathf.MoveTowards(molaY, 0f, dt * 1.5f);
            molaVelocidadeY = 0f;
            return;
        }
        if (dt <= 0.0001f) return;

        // Mola amortecida (passo limitado para não explodir em quadro
        // lento): balança ~2 vezes e assenta em menos de 1 segundo.
        float passo = Mathf.Min(dt, 0.05f);
        float aceleracao = -60f * molaY - 7.5f * molaVelocidadeY;
        molaVelocidadeY += aceleracao * passo;
        molaY = Mathf.Clamp(molaY + molaVelocidadeY * passo, -0.22f, 0.22f);
    }

    // Aplica mola + flutuação pairando só no suporte do modelo FBX.
    // Sem modelo (visual primitivo), não há suporte e nada se move:
    // rastro e luzes continuam funcionando na raiz.
    private void AplicarBalancoVisual(float dt, bool voando, bool motorLigado)
    {
        if (suporteModelo == null)
        {
            timerBuscaSuporte -= dt;
            if (timerBuscaSuporte > 0f) return;
            timerBuscaSuporte = 0.5f;
            suporteModelo = transform.Find("Modelo_Voo_Lider");
            if (suporteModelo == null)
                suporteModelo = transform.Find("Modelo_Nave_Lider");
            if (suporteModelo == null) return;
            // Suporte (re)plugado: guarda a base sem escala de pouso
            // (posição/rotação/escala de voo) e mede a altura do
            // modelo para assentar a base no solo quando pousar.
            suportePosicaoBase = suporteModelo.localPosition;
            suporteRotacaoBase = suporteModelo.localRotation;
            suporteEscalaBase = suporteModelo.localScale;
            suporteMeiaAltura = MedirMeiaAlturaSuporte();
            if (!fatorEscalaInicializado)
            {
                fatorEscalaInicializado = true;
                fatorEscalaAtual = voando ? 1f : escalaPousada;
            }
        }

        // Mesma nave pousado, só menor: o fator de escala desliza
        // junto com a descida/subida (mesma suavidade do SmoothDamp
        // da altura), sem pulo, e o assentamento acompanha o fator.
        float fatorAlvo = voando ? 1f : escalaPousada;
        fatorEscalaAtual = Mathf.Lerp(fatorEscalaAtual, fatorAlvo,
            1f - Mathf.Exp(-4.5f * dt));
        if (Mathf.Abs(fatorEscalaAtual - fatorAlvo) < 0.001f)
            fatorEscalaAtual = fatorAlvo;
        // Transformação nave <-> personagem (Batedora ET): encolhe a
        // nave até sumir no pouso e cresce de volta na decolagem, por
        // cima da escala de pouso de sempre.
        float fatorTransformacao = fatorTransformacaoNave != null
            ? Mathf.Clamp(fatorTransformacaoNave(), 0.02f, 1f) : 1f;
        suporteModelo.localScale = suporteEscalaBase *
            (fatorEscalaAtual * fatorTransformacao);
        float progressoPouso = escalaPousada < 0.999f
            ? Mathf.Clamp01((1f - fatorEscalaAtual) / (1f - escalaPousada))
            : 0f;
        // Centro da nave pousada: base a 5 cm do solo. A raiz fica
        // alturaChaoLider acima do chão, então o suporte desce a
        // diferença (se a nave for alta, o deslocamento sobe em vez
        // de afundar no solo).
        float assentamentoY = progressoPouso *
            (0.05f + suporteMeiaAltura * escalaPousada - alturaChaoLider);

        // Flutuação suave pairando, menor em velocidade (a nave "firme"
        // no voo rápido) e bem menor com "reduzir tremida".
        faseHover += dt * (2.2f + 1.5f * fatorVelocidadeSuave);
        float amplitudeAlvo = (voando && motorLigado)
            ? 0.045f * (1f - 0.65f * fatorVelocidadeSuave) *
              OpcoesOrbit.FatorTremida
            : 0f;
        amplitudeHoverSuave = Mathf.Lerp(amplitudeHoverSuave, amplitudeAlvo,
            1f - Mathf.Exp(-4f * dt));
        float fracaoHover = Mathf.Clamp01(amplitudeHoverSuave / 0.045f);
        float bob = Mathf.Sin(faseHover) * amplitudeHoverSuave;

        float deslocamentoY = molaY + bob;
        // Nariz abaixa ao afundar no pouso e empina ao sair na decolagem;
        // rolagemzinha acompanhando a mola e a flutuação.
        float pitch = Mathf.Clamp(-molaVelocidadeY * 3.2f, -5f, 6.5f)
                    + Mathf.Cos(faseHover) * 1.2f * fracaoHover;
        float roll = Mathf.Clamp(molaY * 22f, -3.5f, 3.5f)
                   + Mathf.Sin(faseHover * 0.83f + 1.3f) * 0.9f * fracaoHover;

        float escalaY = Mathf.Max(Mathf.Abs(transform.lossyScale.y), 0.01f);
        suporteModelo.localPosition = suportePosicaoBase +
            Vector3.up * ((deslocamentoY + assentamentoY) / escalaY);
        suporteModelo.localRotation = suporteRotacaoBase *
            Quaternion.Euler(pitch, 0f, roll);
    }

    // Metade da altura do modelo no mundo (sem a escala de pouso),
    // para assentar a base da nave no solo. Sem renderizador, usa
    // um valor típico de nave (1 m de altura).
    private float MedirMeiaAlturaSuporte()
    {
        Bounds limites = new Bounds();
        bool primeiro = true;
        foreach (Renderer r in
                 suporteModelo.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || r is ParticleSystemRenderer) continue;
            if (primeiro)
            {
                limites = r.bounds;
                primeiro = false;
            }
            else
            {
                limites.Encapsulate(r.bounds);
            }
        }
        return primeiro ? 0.5f : Mathf.Max(0.05f, limites.size.y * 0.5f);
    }
}

// Fumaça escura contínua quando a vida cai abaixo de 30% (líder e bases).
public class FumacaDanoOrbit : MonoBehaviour
{
    private Func<float> percentualVida;
    private ParticleSystem particulas;
    private Transform emissorFumaca;
    private GameObject fogoPrefab;
    private float escala = 1f;
    private float cronometroBrasas = 0f;

    public void Inicializar(Func<float> percentual, Vector3 offsetLocal, float escalaFumaca)
    {
        percentualVida = percentual;
        escala = Mathf.Max(0.3f, escalaFumaca);

        GameObject emissor = new GameObject("Efeito_FumacaDano");
        emissor.transform.SetParent(transform, false);
        emissor.transform.localPosition = offsetLocal;
        emissorFumaca = emissor.transform;

        particulas = emissor.AddComponent<ParticleSystem>();
        EfeitosOrbit.ConfigurarSistema(
            particulas,
            new Color(0.14f, 0.13f, 0.13f, 0.55f),
            new Color(0.30f, 0.29f, 0.29f, 0f),
            1.5f, 0.55f * escala, -0.65f, 2.6f);

        ParticleSystem.MainModule main = particulas.main;
        main.loop = true;
        main.duration = 1f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f * escala, 1.5f * escala);
        main.maxParticles = 70;

        ParticleSystem.EmissionModule emissao = particulas.emission;
        emissao.rateOverTime = 0f;

        ParticleSystem.ShapeModule forma = particulas.shape;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 0.35f * escala;

        particulas.Play();

        // Free Fire VFX URP (Drive, 25/12): chama de verdade
        // junto da fumaca quando a vida esta baixa. Sem o zip,
        // fica so a fumaca de sempre. Nasce desligado.
        GameObject prefabFogo =
            EfeitosOrbit.CarregarEfeitoPrefab("Efeito_Fogo");
        if (prefabFogo != null)
        {
            fogoPrefab = Instantiate(prefabFogo, emissor.transform);
            fogoPrefab.name = "Efeito_Fogo";
            fogoPrefab.transform.localPosition = Vector3.zero;
            fogoPrefab.transform.localRotation = Quaternion.identity;
            // Escala de mundo: raiz de base pode vir escalada.
            fogoPrefab.transform.localScale =
                ModeloOrbit.EscalaLocalParaMundo(
                    emissor.transform, Quaternion.identity, 0.75f * escala);
            EfeitosOrbit.PrepararInstanciaEfeito(fogoPrefab);
            fogoPrefab.SetActive(false);
        }
    }

    void Update()
    {
        if (particulas == null || percentualVida == null) return;
        float pct = Mathf.Clamp01(percentualVida());
        bool partidaAtiva = GameManager.Instance != null && GameManager.Instance.JogoEstaAtivo();

        ParticleSystem.EmissionModule emissao = particulas.emission;
        if (!partidaAtiva || pct >= 0.30f || pct <= 0f)
        {
            emissao.rateOverTime = 0f;
            if (fogoPrefab != null && fogoPrefab.activeSelf)
                fogoPrefab.SetActive(false);
            return;
        }
        if (fogoPrefab != null && !fogoPrefab.activeSelf)
        {
            fogoPrefab.SetActive(true);
            foreach (ParticleSystem ps in
                     fogoPrefab.GetComponentsInChildren<ParticleSystem>(true))
                ps.Play(true);
        }

        // Quanto menor a vida, mais fumaça.
        float intensidade = 1f - (pct / 0.30f);
        OpcoesOrbit.GarantirCarregado();
        float taxaBase = OpcoesOrbit.qualidadeGrafica <= 0 ? 7f : 14f;
        emissao.rateOverTime = taxaBase * (0.35f + intensidade);

        // Vida crítica (< 16%): brasinhas estalam de vez em quando no
        // meio da fumaça (fora da Baixa e com a trava global das
        // faíscas, então nunca vira chuva de sistemas).
        cronometroBrasas -= Time.deltaTime;
        if (pct < 0.16f && cronometroBrasas <= 0f &&
            OpcoesOrbit.qualidadeGrafica > 0 && emissorFumaca != null)
        {
            cronometroBrasas = UnityEngine.Random.Range(0.45f, 0.95f);
            EfeitosOrbit.Faiscas(emissorFumaca.position,
                                 new Color(1f, 0.55f, 0.15f), 3);
        }
    }
}

// Vida curta dos efeitos prefab free: conta no teto global e
// destroi no fim (prefab de pacote nao volta p/ pool).
public class EfeitoPrefabOrbit : MonoBehaviour
{
    public float tempoRestante = 2f;
    private bool descontado = false;

    void Update()
    {
        tempoRestante -= Time.deltaTime;
        if (tempoRestante <= 0f) Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (descontado) return;
        descontado = true;
        EfeitosOrbit.efeitosPrefabVivos =
            Mathf.Max(0, EfeitosOrbit.efeitosPrefabVivos - 1);
    }
}
