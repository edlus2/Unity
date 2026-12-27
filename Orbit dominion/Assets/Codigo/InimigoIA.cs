using UnityEngine;

public class InimigoIA : MonoBehaviour
{
    [Header("Atributos do Líder Inimigo")]
    public float vidaMaxima = 280f;
    public float vidaAtual = 280f;
    public float velocidadeVoo = 11f;
    public float velocidadeChao = 7f;
    public float alturaVoo = 5.5f;
    public float alturaChao = 1.0f;
    public float danoTiro = 18f;
    public float cadenciaTiro = 0.45f;
    public bool estaVoando = true;

    [Header("Modelo da nave (opcional)")]
    [Tooltip("Se ficar vazio, usa o mesmo modelo do jogador " +
             "(Assets/Resources/Modelos3D/NaveLider.fbx), tingido de vermelho.")]
    public GameObject modeloNaveInimigo;
    [Tooltip("Tamanho da nave pousada em relação ao voo (0,82 = 82%), " +
             "igual ao jogador: mesma nave, só menor no chão.")]
    [Range(0.5f, 1f)]
    public float escalaNavePousada = 0.82f;
    private GameObject visualModeloNave;   // nave do inimigo (voo e chão)
    // Robô de uma roda vermelho (Chao_Inimigo): forma pousada dele,
    // igual ao jogador. Sem o arquivo, pousa como mini nave menor.
    private RoboChaoOrbit roboChao;

    [Header("Renascimento")]
    public float tempoRenascimento = 5f;
    public bool estaMorto = false;
    public float tempoRestanteRenascimento = 0f;
    private float timerInvulneravel = 0f;

    // Instante do ultimo dano: a cura no posto/base so comeca
    // depois de alguns segundos sem apanhar (BaseController).
    private float instanteUltimoDano = -999f;
    public float SegundosSemDano => Time.time - instanteUltimoDano;

    // Último quadro em que um Médico curou este líder (a cura
    // de vários médicos não empilha; ver TropaController).
    public float instanteUltimaCuraMedico = -999f;

    private float cronometroTiro = 0f;
    private float cronometroCompra = 0f;
    private BaseController baseObjetivoAtual = null;
    private bool recuandoParaCurar = false;

    // ===== IA estrategica (decisao em tick, nao por quadro) =====
    // O comandante reavalia o mapa a cada intervaloDecisao
    // (0,45-1,05 s conforme dificuldade/fase): captura o posto
    // que vale mais, volta defender o dele ameacado, recua para
    // curar, usa os dois poderes e da ordens as tropas/creeps.
    // Por quadro so anda/atira. As varreduras leem o RegistroOrbit
    // e as bases da partida (sem FindObjectsByType, sem alocar
    // lista nova): desempenho pensado para o Xbox.
    public enum IntencaoIA { Capturar, Defender, RecuarCurar, AtacarCentral }
    public IntencaoIA intencaoAtual = IntencaoIA.Capturar;
    private BaseController baseDefesaAtual = null;
    private BaseController baseSegundoObjetivo = null;
    private BaseController baseCuraAtual = null;
    private float cronometroDecisao = 0f;
    private float cronometroReacaoCentral = 0f;
    private float fracaoCentralAnterior = -1f;
    private float cronometroAlvo = 0f;
    private float timerPoder1 = 0f;
    private float timerPoder2 = 0f;

    // Parametros derivados da dificuldade (0 Facil, 1 Normal,
    // 2 Avancado) + fase da Campanha (chefe da fase 5/10 pesa
    // mais). Sem opcao nova de menu: usa o que ja existe.
    private float nivelIA = 1f;
    private float intervaloDecisao = 0.75f;
    private float intervaloCompra = 6.5f;
    private float limiarRecuo = 0.28f;
    private float fracaoRetornoCura = 0.85f;
    private int maxTropasCompradas = 12;
    private float cooldownPoder1IA = 6f;
    private float cooldownPoder2IA = 14f;
    private float raioAmeaca = 20f;

    // Retrato do ultimo tick de decisao (compra/combate leem daqui
    // em vez de varrer as tropas de novo).
    private int qtdTropasCompradas = 0;
    private int qtdTropasJogador = 0;
    private int qtdPesadosJogador = 0;
    private int qtdMedicosJogador = 0;
    private int qtdMedicosInimigos = 0;
    private int qtdAliadosFeridos = 0;
    private float ameacaNoObjetivo = 0f;
    private int aliadosNoObjetivo = 0;
    private float ameacaNaDefesa = 0f;
    private int aliadosNaDefesa = 0;
    private Vector3 centroAmeacaDefesa = Vector3.zero;
    private Transform alvoTerrestreAtual = null;
    private int inimigosPertoDeMim = 0;
    private readonly int[] contagemPorTipo = new int[15]; // ids 0..14
    private readonly float[] ameacaPorBase = new float[16];
    private readonly int[] aliadosPorBase = new int[16];
    private readonly Vector3[] centroAmeacaPorBase = new Vector3[16];

    private float FracaoVida =>
        vidaMaxima > 0f ? Mathf.Clamp01(vidaAtual / vidaMaxima) : 1f;
    private bool estavaVoando = true;
    private float velocidadeVerticalSuave = 0f;
    private float inclinacaoCurvaSuave = 0f;
    private MeshRenderer mrRaizCache;

    void OnEnable() { RegistroOrbit.Inimigo = this; }
    void OnDisable()
    {
        if (RegistroOrbit.Inimigo == this) RegistroOrbit.Inimigo = null;
    }

    void Start()
    {
        vidaAtual = vidaMaxima;
        // O comandante inimigo não tem personagem do catálogo: usa o
        // padrão dele (NaveLider tingida de vermelho) voando e
        // pousado — no chão é a mesma nave, só um pouco menor e
        // assentada, igual ao jogador. Só visual; a IA não muda.
        Color vermelhoFaccao = new Color(0.95f, 0.22f, 0.18f);
        visualModeloNave = LiderController.PlugarModeloVoo(
            transform, -1, modeloNaveInimigo, vermelhoFaccao, true);
        if (visualModeloNave != null)
        {
            MeshRenderer mrRaiz = GetComponent<MeshRenderer>();
            if (mrRaiz != null) mrRaiz.enabled = false;
        }
        // Robô de chão do inimigo (se o Chao_Inimigo estiver na pasta).
        roboChao = GetComponent<RoboChaoOrbit>();
        if (roboChao == null)
            roboChao = gameObject.AddComponent<RoboChaoOrbit>();
        string caminhoRobo = ModeloOrbit.CaminhoModeloChaoInimigo();
        roboChao.Configurar(
            caminhoRobo != null
                ? caminhoRobo.Substring(caminhoRobo.LastIndexOf('/') + 1)
                : null,
            vermelhoFaccao, true, 0.25f,
            ModeloOrbit.AjusteGiro.ChaoInimigo, alturaChao,
            () => estaVoando, () => estaMorto, null, null);
        AtualizarVisibilidadeVisual();
        BarraVida3D.GarantirBarraNoObjeto(gameObject);
        EfeitosOrbit.GarantirRastroMotor(gameObject,
            () => estaVoando, () => estaMorto, new Color(1f, 0.42f, 0.20f),
            alturaChao, escalaNavePousada,
            () => roboChao != null && roboChao.RoboVisivel,
            () => roboChao != null && roboChao.TemRobo
                ? roboChao.FatorEscalaNave : 1f);
        EfeitosOrbit.GarantirFumacaDano(gameObject,
            () => vidaMaxima > 0f && !estaMorto ? vidaAtual / vidaMaxima : 1f,
            new Vector3(0f, 0.55f, -0.4f), 0.9f);
    }

    // Gira para a direção inclinando nas curvas quando voando (só visual;
    // a decisão de para onde ir continua sendo da IA, igual a antes).
    private void GirarPara(Vector3 direcao, float velocidadeGiro)
    {
        if (direcao.sqrMagnitude < 0.01f) return;
        Quaternion rotacaoAlvo = Quaternion.LookRotation(direcao, Vector3.up);
        float curvaAlvo = 0f;
        if (estaVoando)
        {
            Vector3 frenteAtual = transform.forward;
            frenteAtual.y = 0f;
            if (frenteAtual.sqrMagnitude > 0.01f)
            {
                float angulo = Vector3.SignedAngle(
                    frenteAtual.normalized, direcao, Vector3.up);
                curvaAlvo = -Mathf.Clamp(angulo * 0.55f, -24f, 24f);
            }
        }
        float suavizar = 1f - Mathf.Exp(-6.5f * Time.deltaTime);
        inclinacaoCurvaSuave = Mathf.Lerp(inclinacaoCurvaSuave, curvaAlvo, suavizar);
        float empinaTransicao = Mathf.Clamp(-velocidadeVerticalSuave * 2.4f, -13f, 13f);
        rotacaoAlvo *= Quaternion.Euler(empinaTransicao, 0f, inclinacaoCurvaSuave);
        transform.rotation = Quaternion.Slerp(
            transform.rotation, rotacaoAlvo, Time.deltaTime * velocidadeGiro);
    }

    // Mesma nave do inimigo voando e pousado (pousado ela só encolhe
    // suave e assenta no solo, via RastroMotorOrbit). Morto, some
    // tudo. Só visual.
    private void AtualizarVisibilidadeVisual()
    {
        // Pousado na forma robô, a nave some na hora (transformação
        // rápida, sem delay, igual ao jogador).
        bool mostrarVoo = visualModeloNave != null && !estaMorto &&
            !(roboChao != null && roboChao.NaveOculta);

        if (visualModeloNave != null && visualModeloNave.activeSelf != mostrarVoo)
            visualModeloNave.SetActive(mostrarVoo);

        if (visualModeloNave != null ||
            (roboChao != null && roboChao.TemRobo))
        {
            if (mrRaizCache == null) mrRaizCache = GetComponent<MeshRenderer>();
            if (mrRaizCache != null && mrRaizCache.enabled)
                mrRaizCache.enabled = false;
        }
    }

    private void DefinirVisivel(bool visivel)
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            r.enabled = visivel;
        if (visivel)
        {
            // Reaplica a visibilidade da nave e mantém a malha
            // primitiva da raiz escondida.
            AtualizarVisibilidadeVisual();
        }
    }

    public void AplicarFaccao(GameManager.Faccao faccao, Material mat)
    {
        MeshRenderer mr = GetComponentInChildren<MeshRenderer>();
        if (mr != null && mat != null)
            mr.material = mat;
        BarraVida3D.GarantirBarraNoObjeto(gameObject);
    }

    void Update()
    {
        AtualizarVisibilidadeVisual();
        if (GameManager.Instance == null || !GameManager.Instance.JogoEstaAtivo()) return;

        if (timerInvulneravel > 0f) timerInvulneravel -= Time.deltaTime;

        // Morto: some por 5 segundos (respiro para o jogador) e volta na base dele.
        if (estaMorto)
        {
            tempoRestanteRenascimento -= Time.deltaTime;
            if (tempoRestanteRenascimento <= 0f)
                RenascerNaBase();
            return;
        }

        float dt = Time.deltaTime;
        cronometroTiro += dt;
        cronometroCompra += dt;
        cronometroDecisao += dt;
        cronometroAlvo += dt;
        if (timerPoder1 > 0f) timerPoder1 -= dt;
        if (timerPoder2 > 0f) timerPoder2 -= dt;

        // Compra reforcos na Base Central Inimiga (composicao e
        // custo real do catalogo: ver TentarComprarReforco).
        if (cronometroCompra >= intervaloCompra)
        {
            cronometroCompra = 0f;
            TentarComprarReforco();
        }

        // Decisao estrategica em tick. Se as tropas tomaram o
        // objetivo enquanto ele voava ate la, reavalia na hora em
        // vez de pousar num posto que ja e dele.
        // IA v35: central tomando dano de verdade entre ticks
        // reavalia na hora (defesa nao espera o intervalo inteiro).
        cronometroReacaoCentral += dt;
        if (cronometroReacaoCentral >= 0.25f &&
            intencaoAtual != IntencaoIA.Defender &&
            GameManager.Instance.todasAsBases != null)
        {
            cronometroReacaoCentral = 0f;
            foreach (BaseController b in
                GameManager.Instance.todasAsBases)
            {
                if (b == null || !b.ehBaseCentral ||
                    b.dono != BaseController.Dono.Inimigo ||
                    b.vidaMaxima <= 0f) continue;
                float fracao = b.vidaAtual / b.vidaMaxima;
                if (fracaoCentralAnterior >= 0f &&
                    fracaoCentralAnterior - fracao >= 0.03f)
                    cronometroDecisao = intervaloDecisao;
                fracaoCentralAnterior = fracao;
                break;
            }
        }
        bool objetivoJaTomado = intencaoAtual == IntencaoIA.Capturar &&
            baseObjetivoAtual != null &&
            baseObjetivoAtual.dono == BaseController.Dono.Inimigo;
        if (cronometroDecisao >= intervaloDecisao || objetivoJaTomado)
        {
            cronometroDecisao = 0f;
            AvaliarEstrategia();
        }

        if (recuandoParaCurar)
        {
            intencaoAtual = IntencaoIA.RecuarCurar;
            ExecutarRecuoParaBaseCentral();
            return;
        }

        // Emergencia entre ticks: vida despencou e o poder de cura
        // esta em recarga -> recua ja, sem esperar o proximo tick.
        if (FracaoVida <= 0.15f && timerPoder2 > 0f)
        {
            baseCuraAtual = EscolherBaseCura();
            if (baseCuraAtual != null)
            {
                recuandoParaCurar = true;
                intencaoAtual = IntencaoIA.RecuarCurar;
                ExecutarRecuoParaBaseCentral();
                return;
            }
        }

        ExecutarMovimentoECombate();
    }

    // Chamado pelo GameManager ao montar a partida: zera a
    // intencao/objetivos/recargas da partida anterior (o objeto do
    // comandante e reusado) e rele dificuldade/modo/fase atuais.
    public void ReiniciarParaPartida()
    {
        // Se ele morreu na partida anterior e ela acabou antes
        // dos 5 s, os renderers ficaram desligados
        // (DefinirVisivel(false) na morte) e ninguém religava:
        // comandante invisível atirando na partida seguinte.
        DefinirVisivel(true);
        Debug.Log("[Orbit] Melhorias v35: FPS batalha (animacao longe cortada), IA foca ferido e reage a central sob dano, sons com queda por distancia.");
        timerInvulneravel = 0f;
        instanteUltimoDano = -999f;
        instanteUltimaCuraMedico = -999f;
        estavaVoando = true;
        velocidadeVerticalSuave = 0f;
        inclinacaoCurvaSuave = 0f;
        AtualizarParametrosDificuldade();
        intencaoAtual = IntencaoIA.Capturar;
        baseObjetivoAtual = null;
        baseDefesaAtual = null;
        baseSegundoObjetivo = null;
        baseCuraAtual = null;
        alvoTerrestreAtual = null;
        recuandoParaCurar = false;
        cronometroDecisao = intervaloDecisao; // decide no 1o quadro
        cronometroAlvo = 1f;
        cronometroCompra = intervaloCompra * 0.35f;
        cronometroTiro = 0f;
        timerPoder1 = 3f;  // sem poder gratis no primeiro segundo
        timerPoder2 = 8f;
        qtdTropasCompradas = 0;
        qtdTropasJogador = 0;
        qtdMedicosInimigos = 0;
        qtdAliadosFeridos = 0;
        inimigosPertoDeMim = 0;
        for (int i = 0; i < contagemPorTipo.Length; i++)
            contagemPorTipo[i] = 0;
    }

    // Dificuldade por modo/fase, sem opcao nova: Facil reage
    // devagar, compra devagar, exercito menor, recua tarde e
    // poderes com recarga longa; Avancado e fases finais da
    // Campanha (mini-chefe 5, chefe 10) fazem o contrario, ate
    // igualar as recargas do jogador (6 s / 12 s) no chefe final.
    private void AtualizarParametrosDificuldade()
    {
        float nivel = Mathf.Clamp(GameManager.dificuldadeAtual, 0, 2);
        if (GameManager.modoSelecionado ==
            GameManager.ModoJogo.CampanhaFases)
        {
            nivel += (GameManager.faseCampanhaAtual - 1) * 0.14f;
            if (GameManager.faseCampanhaAtual == 5) nivel += 0.35f;
            if (GameManager.faseCampanhaAtual == 10) nivel += 0.70f;
        }
        nivelIA = Mathf.Clamp(nivel, 0f, 3.6f);
        float t = Mathf.Clamp01(nivelIA / 3f);
        intervaloDecisao = Mathf.Lerp(1.05f, 0.45f, t);
        intervaloCompra = Mathf.Lerp(7.2f, 4.8f, t);
        limiarRecuo = Mathf.Lerp(0.18f, 0.38f, t);
        fracaoRetornoCura = Mathf.Lerp(0.78f, 0.92f, t);
        maxTropasCompradas = Mathf.Clamp(
            Mathf.RoundToInt(Mathf.Lerp(9f, 18f, t)), 9, 18);
        cooldownPoder1IA = Mathf.Lerp(8f, 5.5f, t);
        cooldownPoder2IA = Mathf.Lerp(18f, 12f, t);
        raioAmeaca = Mathf.Lerp(18f, 24f, t);
    }

    // Recuo para curar: voa para a base própria escolhida (posto
    // perto cura mais devagar que a central, mas às vezes está a
    // meio caminho) atirando em quem persegue, sem parar de fugir.
    private void ExecutarRecuoParaBaseCentral()
    {
        BaseController destino = (baseCuraAtual != null &&
            baseCuraAtual.dono == BaseController.Dono.Inimigo &&
            baseCuraAtual.gameObject.activeInHierarchy)
            ? baseCuraAtual : EscolherBaseCura();
        if (destino == null)
        {
            recuandoParaCurar = false;
            return;
        }
        baseCuraAtual = destino;

        estaVoando = true;
        Vector3 destinoPos = destino.transform.position;
        float dist = DistXZ(transform.position, destinoPos);
        Vector3 dirDestino = DirXZ(destinoPos - transform.position);
        if (dist > 2.2f && dirDestino.sqrMagnitude > 0.01f)
            transform.position += dirDestino *
                (velocidadeVoo * 1.15f) * Time.deltaTime;

        LiderController liderJog = RegistroOrbit.Lider;
        bool perseguidor = liderJog != null && !liderJog.estaMorto &&
            liderJog.estaVoando &&
            DistXZ(transform.position, liderJog.transform.position) <= 11f;
        if (perseguidor)
        {
            Vector3 dirJog = DirXZ(
                liderJog.transform.position - transform.position);
            GirarPara(dirJog, 12f);
            if (timerPoder1 <= 0f && FracaoVida < 0.30f)
                UsarPoder1TiroTriplo(dirJog, true);
            else if (cronometroTiro >= cadenciaTiro)
            {
                cronometroTiro = 0f;
                Disparar(dirJog, true);
            }
        }
        else if (dirDestino.sqrMagnitude > 0.01f)
        {
            GirarPara(dirDestino, 12f);
        }

        AjustarAltitude();
    }

    // Base própria para curar: distância pesada pela taxa de cura
    // (posto cura 18/s, central 45/s no BaseController) e pela
    // ameaça em volta dela no último tick. Null = nenhuma base
    // própria (aí não há para onde recuar).
    private BaseController EscolherBaseCura()
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.todasAsBases == null) return null;
        BaseController[] bases = GameManager.Instance.todasAsBases;
        BaseController melhor = null;
        float melhorCusto = float.MaxValue;
        for (int i = 0; i < bases.Length; i++)
        {
            BaseController b = bases[i];
            if (b == null || !b.gameObject.activeInHierarchy ||
                b.dono != BaseController.Dono.Inimigo) continue;
            float custo = DistXZ(transform.position,
                    b.transform.position) *
                (b.ehBaseCentral ? 1f : 1.5f);
            if (i < ameacaPorBase.Length)
                custo += ameacaPorBase[i] * 6f;
            if (custo < melhorCusto)
            {
                melhorCusto = custo;
                melhor = b;
            }
        }
        return melhor;
    }

    private BaseController ObterMinhaBaseCentral()
    {
        if (GameManager.Instance == null || GameManager.Instance.todasAsBases == null) return null;
        foreach (BaseController b in GameManager.Instance.todasAsBases)
        {
            if (b != null && b.ehBaseCentral && b.dono == BaseController.Dono.Inimigo)
                return b;
        }
        return null;
    }

    // =================================================================
    // TICK DE DECISÃO (a cada intervaloDecisao)
    //
    // Uma varredura nas tropas + uma nas bases monta o retrato:
    // ameaça/aliados em volta de cada base, composição dos dois
    // exércitos e feridos. Daí saem, nesta ordem: defender base
    // própria ameaçada > terminar captura quase pronta > capturar
    // o posto que mais vale > empurrar a central do jogador quando
    // já domina os postos (ou ela está quase caindo). Recuo/cura e
    // ordens às tropas/creeps também nascem aqui.
    // =================================================================
    private void AvaliarEstrategia()
    {
        AtualizarParametrosDificuldade();
        if (GameManager.Instance == null ||
            GameManager.Instance.todasAsBases == null) return;
        BaseController[] bases = GameManager.Instance.todasAsBases;
        int nBases = Mathf.Min(bases.Length, ameacaPorBase.Length);
        for (int i = 0; i < nBases; i++)
        {
            ameacaPorBase[i] = 0f;
            aliadosPorBase[i] = 0;
            centroAmeacaPorBase[i] = Vector3.zero;
        }
        qtdTropasCompradas = 0;
        qtdTropasJogador = 0;
        qtdPesadosJogador = 0;
        qtdMedicosJogador = 0;
        qtdMedicosInimigos = 0;
        qtdAliadosFeridos = 0;
        inimigosPertoDeMim = 0;
        for (int i = 0; i < contagemPorTipo.Length; i++)
            contagemPorTipo[i] = 0;

        float raioAmeaca2 = raioAmeaca * raioAmeaca;
        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null || t.sendoCarregada) continue;
            float fracTropa = t.vidaMaxima > 0f
                ? t.vidaAtual / t.vidaMaxima : 1f;
            if (t.dono == BaseController.Dono.Inimigo)
            {
                if (!t.ehCreepAutomatico)
                {
                    // Estrutura fixa nao ocupa vaga do exercito
                    // movel (tem teto proprio na compra: 2+2).
                    if (!t.EhEstrutura) qtdTropasCompradas++;
                    if (t.tipoTropa >= 0 &&
                        t.tipoTropa < contagemPorTipo.Length)
                        contagemPorTipo[t.tipoTropa]++;
                    if (t.tipoTropa == TropaController.IdTropaMedico)
                        qtdMedicosInimigos++;
                    if (fracTropa < 0.55f) qtdAliadosFeridos++;
                }
            }
            else if (t.dono == BaseController.Dono.Jogador)
            {
                qtdTropasJogador++;
                if (EhPesado(t.tipoTropa)) qtdPesadosJogador++;
                if (t.tipoTropa == TropaController.IdTropaMedico)
                    qtdMedicosJogador++;
                if (DistXZ(transform.position,
                        t.transform.position) <= 10f)
                    inimigosPertoDeMim++;
            }

            for (int i = 0; i < nBases; i++)
            {
                BaseController b = bases[i];
                if (b == null || !b.gameObject.activeInHierarchy)
                    continue;
                float dx = t.transform.position.x - b.transform.position.x;
                float dz = t.transform.position.z - b.transform.position.z;
                if (dx * dx + dz * dz > raioAmeaca2) continue;
                if (t.dono == BaseController.Dono.Jogador)
                {
                    float peso = (t.ehCreepAutomatico ? 0.7f : 1f) +
                        (EhPesado(t.tipoTropa) ||
                         t.tipoTropa ==
                             TropaController.IdTropaTorreFixa
                             ? 0.5f : 0f);
                    ameacaPorBase[i] += peso;
                    centroAmeacaPorBase[i] += t.transform.position * peso;
                }
                else if (t.dono == BaseController.Dono.Inimigo)
                {
                    aliadosPorBase[i]++;
                }
            }
        }

        // O líder do jogador também é ameaça (pesa como 2,5 tropas).
        LiderController liderJog = RegistroOrbit.Lider;
        if (liderJog != null && !liderJog.estaMorto)
        {
            float raioLider = raioAmeaca + 4f;
            for (int i = 0; i < nBases; i++)
            {
                BaseController b = bases[i];
                if (b == null || !b.gameObject.activeInHierarchy)
                    continue;
                if (DistXZ(liderJog.transform.position,
                        b.transform.position) <= raioLider)
                {
                    ameacaPorBase[i] += 2.5f;
                    centroAmeacaPorBase[i] +=
                        liderJog.transform.position * 2.5f;
                }
            }
            if (DistXZ(transform.position,
                    liderJog.transform.position) <= 10f)
                inimigosPertoDeMim++;
        }
        for (int i = 0; i < nBases; i++)
            if (ameacaPorBase[i] > 0.01f)
                centroAmeacaPorBase[i] /= ameacaPorBase[i];

        // ---- defesa: base própria ameaçada ----
        BaseController minhaCentral = null;
        BaseController centralJogador = null;
        float ameacaCentralJogador = 0f;
        int aliadosCentralJogador = 0;
        BaseController melhorDefesa = null;
        float melhorScoreDefesa = float.MinValue;
        float ameacaMelhorDefesa = 0f;
        int aliadosMelhorDefesa = 0;
        Vector3 centroMelhorDefesa = Vector3.zero;
        for (int i = 0; i < bases.Length; i++)
        {
            BaseController b = bases[i];
            if (b == null || !b.gameObject.activeInHierarchy) continue;
            if (b.ehBaseCentral &&
                b.dono == BaseController.Dono.Inimigo)
                minhaCentral = b;
            if (b.ehBaseCentral &&
                b.dono == BaseController.Dono.Jogador)
            {
                centralJogador = b;
                if (i < nBases)
                {
                    ameacaCentralJogador = ameacaPorBase[i];
                    aliadosCentralJogador = aliadosPorBase[i];
                }
            }
            if (b.dono != BaseController.Dono.Inimigo || i >= nBases)
                continue;
            float fracBase = b.vidaMaxima > 0f
                ? b.vidaAtual / b.vidaMaxima : 1f;
            // Fácil demora a perceber o ataque ao posto; central
            // ameaçada todo nível defende.
            float limiarAmeaca = b.ehBaseCentral ? 1.5f
                : Mathf.Lerp(3.5f, 2.0f, Mathf.Clamp01(nivelIA / 2f));
            if (fracBase < 0.6f) limiarAmeaca -= 0.7f;
            if (ameacaPorBase[i] < limiarAmeaca) continue;
            float score = ameacaPorBase[i] * 10f +
                (1f - fracBase) * 30f +
                (b.ehBaseCentral ? 60f : 0f) -
                aliadosPorBase[i] * 4f -
                DistXZ(transform.position, b.transform.position) * 0.15f;
            if (score > melhorScoreDefesa)
            {
                melhorScoreDefesa = score;
                melhorDefesa = b;
                ameacaMelhorDefesa = ameacaPorBase[i];
                aliadosMelhorDefesa = aliadosPorBase[i];
                centroMelhorDefesa = centroAmeacaPorBase[i];
            }
        }

        // ---- captura: posto que mais vale (não só o mais perto) ----
        BaseController melhorPosto = null;
        BaseController segundoPosto = null;
        float melhorScorePosto = float.MinValue;
        float segundoScorePosto = float.MinValue;
        float ameacaMelhorPosto = 0f;
        int aliadosMelhorPosto = 0;
        int postosInimigos = 0;
        // Fácil vai no mais perto; nível alto pesa valor/defesa.
        float pesoDistancia = Mathf.Lerp(0.85f, 0.5f,
            Mathf.Clamp01(nivelIA / 2f));
        for (int i = 0; i < bases.Length; i++)
        {
            BaseController b = bases[i];
            if (b == null || !b.gameObject.activeInHierarchy ||
                b.ehBaseCentral) continue;
            if (b.dono == BaseController.Dono.Inimigo)
            {
                postosInimigos++;
                continue;
            }
            int guardasVivos = 0;
            if (b.defensoresVivos != null)
                foreach (GuardaNeutro g in b.defensoresVivos)
                    if (g != null) guardasVivos++;
            float fracBase = b.vidaMaxima > 0f
                ? b.vidaAtual / b.vidaMaxima : 1f;
            float score = 100f
                - DistXZ(transform.position, b.transform.position) *
                    pesoDistancia
                // Roubar posto do jogador corta a renda dele.
                + (b.dono == BaseController.Dono.Jogador ? 34f : 18f)
                // Posto neutralizado/em disputa: captura em
                // 4 s com infantaria no anel (ou recaptura do
                // proprio, que os guardas/jogador neutralizaram)
                // vale mais que comecar outro posto do zero.
                + (b.postoNeutralizado ? 55f : 0f)
                + (b.postoNeutralizado &&
                   b.donoAntesNeutralizacao ==
                       BaseController.Dono.Inimigo ? 20f : 0f)
                - (i < nBases ? ameacaPorBase[i] * 7f : 0f)
                - guardasVivos * 6f
                + (1f - fracBase) * 45f
                + (i < nBases ? aliadosPorBase[i] * 5f : 0f)
                // Teimosia: não troca de alvo a cada tick.
                + (b == baseObjetivoAtual ? 12f : 0f);
            if (minhaCentral != null)
                score -= DistXZ(minhaCentral.transform.position,
                    b.transform.position) * 0.08f;
            if (score > melhorScorePosto)
            {
                segundoPosto = melhorPosto;
                segundoScorePosto = melhorScorePosto;
                melhorPosto = b;
                melhorScorePosto = score;
                ameacaMelhorPosto = i < nBases ? ameacaPorBase[i] : 0f;
                aliadosMelhorPosto = i < nBases ? aliadosPorBase[i] : 0;
            }
            else if (score > segundoScorePosto)
            {
                segundoPosto = b;
                segundoScorePosto = score;
            }
        }

        // ---- empurrão na central do jogador ----
        bool querCentral = false;
        if (centralJogador != null)
        {
            float fracCentral = centralJogador.vidaMaxima > 0f
                ? centralJogador.vidaAtual / centralJogador.vidaMaxima
                : 1f;
            if (melhorPosto == null) querCentral = true;
            else if (fracCentral < 0.35f) querCentral = true;
            else if (postosInimigos >= 2 && qtdTropasCompradas >= 7 &&
                     fracCentral < 0.8f && nivelIA >= 1f)
                querCentral = true;
        }

        // Quase tomando um posto, não abandona por posto próprio
        // ameaçado (central própria ameaçada sempre chama).
        bool terminandoCaptura = !querCentral && melhorPosto != null &&
            (melhorPosto.postoNeutralizado ||
             (melhorPosto.vidaMaxima > 0f &&
              melhorPosto.vidaAtual <
                  melhorPosto.vidaMaxima * 0.22f)) &&
            DistXZ(transform.position,
                melhorPosto.transform.position) < 17f;
        bool defender = melhorDefesa != null &&
            !(terminandoCaptura && !melhorDefesa.ehBaseCentral);

        baseDefesaAtual = defender ? melhorDefesa : null;
        ameacaNaDefesa = defender ? ameacaMelhorDefesa : 0f;
        aliadosNaDefesa = defender ? aliadosMelhorDefesa : 0;
        centroAmeacaDefesa = centroMelhorDefesa;
        baseObjetivoAtual = querCentral ? centralJogador : melhorPosto;
        baseSegundoObjetivo = (!querCentral && segundoPosto != null)
            ? segundoPosto : null;
        ameacaNoObjetivo = querCentral
            ? ameacaCentralJogador : ameacaMelhorPosto;
        aliadosNoObjetivo = querCentral
            ? aliadosCentralJogador : aliadosMelhorPosto;

        IntencaoIA intencaoTropas = defender ? IntencaoIA.Defender
            : (querCentral ? IntencaoIA.AtacarCentral
                           : IntencaoIA.Capturar);

        // ---- recuar para curar (poder de cura antes, se der) ----
        float fracVida = FracaoVida;
        if (!recuandoParaCurar && fracVida <= limiarRecuo)
        {
            if (timerPoder2 <= 0f && fracVida > 0.16f)
            {
                // Cura do poder primeiro; se não bastar, o próximo
                // tick (poder em recarga) manda recuar.
                UsarPoder2Cura();
            }
            else
            {
                baseCuraAtual = EscolherBaseCura();
                recuandoParaCurar = baseCuraAtual != null;
            }
        }
        else if (recuandoParaCurar)
        {
            if (fracVida >= fracaoRetornoCura)
            {
                recuandoParaCurar = false;
                baseCuraAtual = null;
                cronometroDecisao = intervaloDecisao;
            }
            else if (baseCuraAtual == null ||
                     baseCuraAtual.dono != BaseController.Dono.Inimigo ||
                     !baseCuraAtual.gameObject.activeInHierarchy)
            {
                baseCuraAtual = EscolherBaseCura();
                if (baseCuraAtual == null) recuandoParaCurar = false;
            }
            else if (fracVida < 0.16f && timerPoder2 <= 0f)
            {
                UsarPoder2Cura();
            }
        }
        intencaoAtual = recuandoParaCurar
            ? IntencaoIA.RecuarCurar : intencaoTropas;

        // Poder 2 ofensivo: cercado no chão, leque radial.
        if (!recuandoParaCurar && timerPoder2 <= 0f && !estaVoando &&
            inimigosPertoDeMim >= 3 && fracVida > limiarRecuo)
            UsarPoder2Radial();

        DarOrdensAsTropas(intencaoTropas);
    }

    // Ordens do comandante às tropas dele (creeps incluídos):
    // defensores no posto/central ameaçados, ferido recua para o
    // Médico/posto próprio, escolta pesada no empurrão final,
    // resto avança focado no objetivo — com segunda frente (ET e
    // 1 em cada 3) quando o exército e o nível permitem.
    private void DarOrdensAsTropas(IntencaoIA intencaoTropas)
    {
        bool segundaFrente = baseSegundoObjetivo != null &&
            qtdTropasCompradas >= 8 && nivelIA >= 0.8f &&
            intencaoTropas == IntencaoIA.Capturar;
        bool querEscolta = intencaoTropas == IntencaoIA.AtacarCentral ||
            (baseDefesaAtual != null && baseDefesaAtual.ehBaseCentral);

        // Defensores: os mais perto da base ameaçada, em leque
        // virado para de onde vem o ataque. Médico não defende
        // sozinho (ele cura quem está defendendo, avançando).
        if (baseDefesaAtual != null)
        {
            int necessarios = Mathf.Clamp(
                Mathf.CeilToInt(ameacaNaDefesa) -
                aliadosNaDefesa / 2, 2, 6);
            // Quem ja defende esta base conta na vaga: sem isto,
            // cada tick chamava necessarios defensores A MAIS ate
            // o exercito inteiro virar defesa.
            int jaDefendendo = 0;
            foreach (TropaController t in RegistroOrbit.Tropas)
            {
                if (ElegivelParaOrdem(t) &&
                    t.ordemAtual == TropaController.OrdemTropa.Defender &&
                    DistXZ(t.PontoDefesaAtual,
                        baseDefesaAtual.transform.position) < 9f)
                    jaDefendendo++;
            }
            for (int vaga = jaDefendendo; vaga < necessarios; vaga++)
            {
                TropaController melhor = null;
                float menorDist2 = 34f * 34f;
                foreach (TropaController t in RegistroOrbit.Tropas)
                {
                    if (!ElegivelParaOrdem(t) ||
                        t.tipoTropa == TropaController.IdTropaMedico ||
                        CapturandoPostoObjetivo(t))
                        continue;
                    if (t.ordemAtual == TropaController.OrdemTropa.Defender &&
                        DistXZ(t.PontoDefesaAtual,
                            baseDefesaAtual.transform.position) < 9f)
                        continue; // já está defendendo esta base
                    float dx = t.transform.position.x -
                        baseDefesaAtual.transform.position.x;
                    float dz = t.transform.position.z -
                        baseDefesaAtual.transform.position.z;
                    float d2 = dx * dx + dz * dz;
                    float fracTropa = t.vidaMaxima > 0f
                        ? t.vidaAtual / t.vidaMaxima : 1f;
                    if (fracTropa < 0.28f && d2 > 12f * 12f) continue;
                    if (d2 < menorDist2)
                    {
                        menorDist2 = d2;
                        melhor = t;
                    }
                }
                if (melhor == null) break;
                melhor.baseObjetivoIA = null;
                melhor.DefinirPontoDefesa(
                    PontoDefesaPara(vaga, necessarios));
            }
        }

        // Refúgio do ferido: Médico aliado, senão base própria.
        Vector3? posMedico = null;
        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t != null && !t.sendoCarregada &&
                t.dono == BaseController.Dono.Inimigo &&
                t.tipoTropa == TropaController.IdTropaMedico)
            {
                posMedico = t.transform.position;
                break;
            }
        }

        int escoltas = 0;
        int indiceAvanco = 0;
        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null || t.sendoCarregada ||
                t.dono != BaseController.Dono.Inimigo) continue;
            if (t.EhEstrutura) continue; // fixa: sem ordem

            if (t.ehCreepAutomatico)
            {
                // Creep continua marchando sozinho; nível alto foca
                // a marcha no objetivo do comandante.
                t.ordemAtual = TropaController.OrdemTropa.Avancar;
                // Creep conta na captura (tipo 0): posto em
                // disputa e objetivo dele em qualquer nivel
                // (e o destrave da IA sem infantaria comprada).
                t.baseObjetivoIA = nivelIA >= 1.2f ||
                    (baseObjetivoAtual != null &&
                     baseObjetivoAtual.postoNeutralizado)
                    ? baseObjetivoAtual : null;
                continue;
            }
            if (t.tipoTropa == TropaController.IdTropaMedico)
            {
                // Médico: a lógica dele já busca ferido/frente.
                t.ordemAtual = TropaController.OrdemTropa.Avancar;
                t.baseObjetivoIA = baseObjetivoAtual;
                continue;
            }
            if (baseDefesaAtual != null &&
                t.ordemAtual == TropaController.OrdemTropa.Defender &&
                DistXZ(t.PontoDefesaAtual,
                    baseDefesaAtual.transform.position) < 9f)
                continue; // defensor designado acima

            BaseController postoCapturando =
                PostoEmDisputaCapturando(t);
            if (postoCapturando != null)
            {
                t.ordemAtual = TropaController.OrdemTropa.Avancar;
                t.baseObjetivoIA = postoCapturando;
                continue;
            }

            float fracTropa = t.vidaMaxima > 0f
                ? t.vidaAtual / t.vidaMaxima : 1f;
            if (fracTropa < 0.28f)
            {
                Vector3? refugio = posMedico;
                if (!refugio.HasValue)
                {
                    BaseController basePropria =
                        BasePropriaMaisPerto(t.transform.position);
                    if (basePropria != null)
                        refugio = basePropria.transform.position +
                            DirXZ(t.transform.position -
                                basePropria.transform.position) * 5f;
                }
                if (refugio.HasValue &&
                    DistXZ(t.transform.position, refugio.Value) < 40f)
                {
                    t.baseObjetivoIA = null;
                    t.DefinirPontoDefesa(refugio.Value);
                    continue;
                }
            }

            if (querEscolta && escoltas < 2 &&
                (EhPesado(t.tipoTropa) || t.tipoTropa == 10) &&
                DistXZ(t.transform.position, transform.position) < 32f)
            {
                t.ordemAtual = TropaController.OrdemTropa.Seguir;
                t.baseObjetivoIA = null;
                escoltas++;
                continue;
            }

            // Avanço focado (também libera defensor antigo e
            // ferido já curado pelo Médico).
            t.ordemAtual = TropaController.OrdemTropa.Avancar;
            indiceAvanco++;
            bool vaiSegundaFrente = segundaFrente &&
                (t.tipoTropa == 11 || indiceAvanco % 3 == 0);
            t.baseObjetivoIA = vaiSegundaFrente
                ? baseSegundoObjetivo : baseObjetivoAtual;
        }
    }

    // Infantaria ja dentro do anel do posto-objetivo em
    // disputa: nao puxar p/ defesa/escolta/refugio de ferido
    // no meio da captura (o progresso pausaria/decaiia e a
    // IA podia nunca completar a captura).
    private BaseController PostoEmDisputaCapturando(
        TropaController t)
    {
        if (t == null || !t.EhInfantariaCaptura) return null;
        if (baseObjetivoAtual != null &&
            baseObjetivoAtual.postoNeutralizado &&
            DistXZ(t.transform.position,
                baseObjetivoAtual.transform.position) <=
                BaseController.RaioCapturaPosto)
            return baseObjetivoAtual;
        if (baseSegundoObjetivo != null &&
            baseSegundoObjetivo.postoNeutralizado &&
            DistXZ(t.transform.position,
                baseSegundoObjetivo.transform.position) <=
                BaseController.RaioCapturaPosto)
            return baseSegundoObjetivo;
        return null;
    }

    private bool CapturandoPostoObjetivo(TropaController t)
    {
        return PostoEmDisputaCapturando(t) != null;
    }

    private bool ElegivelParaOrdem(TropaController t)
    {
        // Estrutura fixa nunca recebe ordem (fica onde a IA a
        // colocou ao comprar; ver PosicionarEstruturaIA).
        return t != null && !t.sendoCarregada &&
            !t.ehCreepAutomatico && !t.EhEstrutura &&
            t.dono == BaseController.Dono.Inimigo;
    }

    private BaseController BasePropriaMaisPerto(Vector3 posicao)
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.todasAsBases == null) return null;
        BaseController melhor = null;
        float menorDist = float.MaxValue;
        foreach (BaseController b in GameManager.Instance.todasAsBases)
        {
            if (b == null || !b.gameObject.activeInHierarchy ||
                b.dono != BaseController.Dono.Inimigo) continue;
            float d = DistXZ(posicao, b.transform.position);
            if (d < menorDist)
            {
                menorDist = d;
                melhor = b;
            }
        }
        return melhor;
    }

    // Ponto de defesa em leque: fora do corpo da base, virado
    // para o centro da ameaça, vagas lado a lado.
    private Vector3 PontoDefesaPara(int vaga, int totalVagas)
    {
        Vector3 basePos = baseDefesaAtual.transform.position;
        Vector3 dirAmeaca = DirXZ(centroAmeacaDefesa - basePos);
        if (dirAmeaca.sqrMagnitude < 0.01f)
            dirAmeaca = basePos.x > 0f ? Vector3.left : Vector3.right;
        Vector3 perpendicular =
            new Vector3(-dirAmeaca.z, 0f, dirAmeaca.x);
        float lateral = (vaga - (totalVagas - 1) * 0.5f) * 3.2f;
        Vector3 ponto = basePos + dirAmeaca * 6.5f +
            perpendicular * lateral;
        ponto.y = basePos.y;
        return ponto;
    }

    // =================================================================
    // COMPRA DE REFORÇOS: composição variada pelo custo REAL do
    // catálogo (antes: 90 fixo por qualquer tipo 0..4, Colosso de
    // 220 saía por 90). Papéis: linha/ET/Rover capturam, alcance
    // (Atirador/Sniper/Artilharia/Orbital) responde a pesado,
    // pesado segura defesa/empurrão, Médico entra com exército
    // formado (nunca sozinho, teto 1-2). Torre/Gerador (13/14)
    // entram de vez em quando no Normal em diante (teto 2+2,
    // fora da vaga do exercito movel). Id 5 (Corredor
    // Exclusivo) fica fora: é exclusivo do jogador.
    // =================================================================
    private void TentarComprarReforco()
    {
        BaseController baseCentralIni = ObterMinhaBaseCentral();
        if (baseCentralIni == null) return;

        // Evoluir a própria central com o excedente (Normal em
        // diante; Fácil continua casual): exército de pé e
        // energia sobrando além de uma reserva para reforço.
        // Sem isto o jogador evoluía renda/torre/vida e a IA
        // ficava no nível 1 a partida inteira.
        if (nivelIA >= 1f && baseCentralIni.nivelBase < 3)
        {
            int tropasMinimas = baseCentralIni.nivelBase == 1
                ? (nivelIA >= 2f ? 5 : 6)
                : (nivelIA >= 2f ? 8 : 9);
            int reserva = nivelIA >= 2f ? 80 : 120;
            if (qtdTropasCompradas >= tropasMinimas &&
                GameManager.Instance.recursosInimigo >=
                    BaseController.CustoEvolucao(
                        baseCentralIni.nivelBase) + reserva &&
                baseCentralIni.EvoluirBaseInimiga())
                return;
        }
        if (PerfilManager.Instance == null ||
            PerfilManager.Instance.catalogoTropas.Count == 0) return;

        // Limite de manutencao (upkeep): a IA respeita o teto
        // dela, mesma formula do jogador (12 + 4 por posto dela
        // + 4 por gerador dela solto; GameManager). Vale junto
        // com o teto de exercito por dificuldade
        // (maxTropasCompradas 9..18): o que apertar primeiro
        // manda. No teto, movel novo nao entra -- mas estrutura
        // fixa nao conta, entao ela ainda pode encomendar
        // Torre/Gerador (gerador solto aumenta o teto dela),
        // respeitado o teto proprio de 2+2 da escolha. Perder
        // posto/gerador e ficar acima do teto: nada morre, so
        // nao compra movel ate baixar. Sobrevivencia nao passa
        // por aqui (horda do portal e isenta).
        bool soEstruturas =
            qtdTropasCompradas >= maxTropasCompradas ||
            (GameManager.Instance != null &&
             !GameManager.Instance.CabeUnidadeMovel(
                 BaseController.Dono.Inimigo));

        int tipo = EscolherTipoReforco(soEstruturas);
        if (tipo < 0) return;
        DadosTropaCatalogo dados = DadosDoTipo(tipo);
        if (dados == null) return;

        if (GameManager.Instance.recursosInimigo <
            dados.custoEnergiaPartida)
        {
            // Quase lá para o pesado e exército de pé: junta a
            // energia em vez de gastar num soldadinho qualquer.
            if (dados.custoEnergiaPartida >= 170 &&
                GameManager.Instance.recursosInimigo >=
                    dados.custoEnergiaPartida - 80 &&
                qtdTropasCompradas >= 5)
            {
                cronometroCompra =
                    Mathf.Max(0f, intervaloCompra - 1.2f);
                return;
            }
            // Exército pequeno não espera: compra linha acessível.
            // No teto de manutencao/dificuldade nao: a alternativa
            // e movel e furaria o limite -- junta a energia para
            // a estrutura escolhida em vez de trocar por soldado.
            if (soEstruturas) return;
            int alternativa = -1;
            if (GameManager.Instance.recursosInimigo >= 75 &&
                PermitidoTipo(11)) alternativa = 11;
            else if (GameManager.Instance.recursosInimigo >= 50)
                alternativa = 0;
            if (alternativa < 0 || qtdTropasCompradas >= 7) return;
            tipo = alternativa;
            dados = DadosDoTipo(tipo);
            if (dados == null || GameManager.Instance.recursosInimigo <
                dados.custoEnergiaPartida) return;
        }

        GameManager.Instance.recursosInimigo -=
            dados.custoEnergiaPartida;
        int indice = IndiceCatalogo(tipo);
        TropaController criada = indice >= 0
            ? baseCentralIni.SpawnarUnidadePorTipo(indice) : null;
        // Estrutura nasce na central e a IA nao embarca: ela
        // "solta" a estrutura num ponto de defesa/renda ao
        // redor da central dela (equivalente ao embarcar+soltar
        // do jogador, sem a viagem).
        if (criada != null && criada.EhEstrutura)
            PosicionarEstruturaIA(criada, baseCentralIni);
        // Retrato local até o próximo tick (não estoura o teto
        // comprando duas vezes com a contagem velha). Estrutura
        // nao ocupa vaga do exercito movel.
        if (!TropaController.EhEstruturaDoTipo(tipo))
            qtdTropasCompradas++;
        if (tipo >= 0 && tipo < contagemPorTipo.Length)
            contagemPorTipo[tipo]++;
        if (tipo == TropaController.IdTropaMedico)
            qtdMedicosInimigos++;
    }

    // Ponto da estrutura da IA: Torre na frente da central
    // (virada p/ a central do jogador, a 7,5 m, vagas lado a
    // lado) e Gerador atras/lateral (protegido, rendendo).
    // O Resolver de obstaculos da propria tropa a empurra p/
    // fora se cair dentro de decoracao/base.
    private void PosicionarEstruturaIA(TropaController estrutura,
        BaseController baseCentralIni)
    {
        Vector3 origem = baseCentralIni.transform.position;
        Vector3 rumo = Vector3.zero;
        if (GameManager.Instance != null &&
            GameManager.Instance.todasAsBases != null)
        {
            foreach (BaseController b in
                GameManager.Instance.todasAsBases)
            {
                if (b != null && b.ehBaseCentral &&
                    b.dono == BaseController.Dono.Jogador)
                {
                    rumo = b.transform.position - origem;
                    break;
                }
            }
        }
        rumo.y = 0f;
        if (rumo.sqrMagnitude < 0.01f) rumo = -origem;
        rumo.y = 0f;
        if (rumo.sqrMagnitude < 0.01f) rumo = Vector3.left;
        rumo.Normalize();
        Vector3 lateral = new Vector3(-rumo.z, 0f, rumo.x);
        int jaTem = contagemPorTipo[estrutura.tipoTropa];
        Vector3 ponto = estrutura.tipoTropa ==
                TropaController.IdTropaTorreFixa
            ? origem + rumo * 7.5f +
                lateral * ((jaTem - 0.5f) * 5f)
            : origem - rumo * 5.5f +
                lateral * (6.5f + jaTem * 4.5f);
        ponto.y = MapaTerrenoOrbit.AlturaSolo(ponto) + 0.5f;
        estrutura.transform.position = ponto;
        estrutura.posicaoCache = ponto;
        estrutura.ordemAtual = TropaController.OrdemTropa.Defender;
        estrutura.baseObjetivoIA = null;
    }

    // Quem pode entrar no exército inimigo neste nível/fase.
    private bool PermitidoTipo(int tipo)
    {
        switch (tipo)
        {
            case 0: case 1: case 11: return true;
            case 2: return nivelIA >= 0.5f || qtdTropasCompradas >= 5;
            case 10: return nivelIA >= 0.5f;
            case 3: case 6: return nivelIA >= 1f;
            case 12: return nivelIA >= 1f || qtdTropasCompradas >= 8;
            // Walker/Colosso entram já no Normal e Orbital/Titã
            // no Avançado do Livre (antes só apareciam em fase
            // alta da Campanha: no Livre o exército inimigo
            // nunca tinha os pesados que o jogador tem).
            case 7: case 4: return nivelIA >= 1f;
            case 8: return nivelIA >= 2f;
            case 9: return nivelIA >= 2f;
            // Estruturas fixas: Normal em diante (Facil fica
            // casual, sem torre/gerador).
            case 13: case 14: return nivelIA >= 1f;
            default: return false; // 5 exclusivo e desconhecidos
        }
    }

    // soEstruturas=true quando o exercito movel bateu no teto
    // (manutencao ou dificuldade): so Torre/Gerador concorrem,
    // que nao ocupam vaga do teto.
    private int EscolherTipoReforco(bool soEstruturas = false)
    {
        int linha = contagemPorTipo[0] + contagemPorTipo[11] +
            contagemPorTipo[10];
        // Captura por infantaria: sem 2+ infantaria de
        // captura (0/1/6/11) a IA neutraliza e nao domina.
        // Objetivo ja em disputa e sem infantaria: Soldado
        // direto (sempre permitido e barato). No teto
        // (soEstruturas) nao da p/ comprar movel: quem
        // destrava e o creep automatico (conta na captura)
        // marchando p/ o posto, sem deadlock.
        int infantariaCaptura = contagemPorTipo[0] +
            contagemPorTipo[1] + contagemPorTipo[6] +
            contagemPorTipo[11];
        bool precisaInfantariaCaptura =
            infantariaCaptura <
                BaseController.InfantariaMinimaCaptura;
        if (!soEstruturas && precisaInfantariaCaptura &&
            baseObjetivoAtual != null &&
            baseObjetivoAtual.postoNeutralizado)
            return 0;
        int melhorTipo = -1;
        float melhorScore = float.MinValue;
        for (int tipo = 0; tipo <= 14; tipo++)
        {
            if (!PermitidoTipo(tipo)) continue;
            if (soEstruturas &&
                !TropaController.EhEstruturaDoTipo(tipo)) continue;
            if (tipo == TropaController.IdTropaMedico)
            {
                if (qtdTropasCompradas < 5) continue;
                int maxMedicos = (qtdTropasCompradas >= 11 &&
                    nivelIA >= 1f) ? 2 : 1;
                if (qtdMedicosInimigos >= maxMedicos) continue;
            }
            // Orbital/Titã só com exército formado (não estreiam
            // como primeira compra do Avançado).
            if (tipo == 8 && qtdTropasCompradas < 6) continue;
            if (tipo == 9 && qtdTropasCompradas < 8) continue;
            // Estrutura ocasional: exercito de pe primeiro e
            // teto de 2 torres + 2 geradores (sem travar a
            // composicao movel nem virar parede de torre).
            if (TropaController.EhEstruturaDoTipo(tipo))
            {
                if (qtdTropasCompradas < 5) continue;
                if (contagemPorTipo[tipo] >= 2) continue;
            }
            DadosTropaCatalogo dados = DadosDoTipo(tipo);
            if (dados == null) continue;

            // Fácil sorteia mais (composição menos afiada).
            float score = Random.Range(0f, nivelIA < 0.5f ? 18f : 10f);
            score -= contagemPorTipo[tipo] * 14f; // variedade
            score -= dados.custoEnergiaPartida * 0.04f;

            bool ehLinha = tipo == 0 || tipo == 11 || tipo == 10;
            bool ehAlcance = tipo == 1 || tipo == 6 ||
                tipo == 3 || tipo == 8;
            bool ehPesadoTipo = EhPesado(tipo);
            if (intencaoAtual == IntencaoIA.Defender)
            {
                if (ehPesadoTipo) score += 22f;
                if (ehAlcance) score += 14f;
                if (ehLinha) score += 4f;
            }
            else if (intencaoAtual == IntencaoIA.AtacarCentral)
            {
                if (ehPesadoTipo) score += 24f;
                if (tipo == 3 || tipo == 8) score += 18f;
                if (tipo == TropaController.IdTropaMedico) score += 20f;
            }
            else
            {
                if (ehLinha) score += 18f;
                if (ehAlcance) score += 8f;
                if (ehPesadoTipo) score += 6f;
            }

            // Resposta ao exército do jogador.
            if (qtdPesadosJogador >= 3 && ehAlcance) score += 20f;
            if (qtdTropasJogador >= 8 && ehPesadoTipo) score += 12f;
            if (qtdMedicosJogador > 0 && (tipo == 6 || tipo == 11))
                score += 16f; // caçar o Médico dele

            if (tipo == TropaController.IdTropaMedico)
            {
                if (qtdMedicosInimigos == 0) score += 48f;
                if (qtdAliadosFeridos >= 3) score += 30f;
            }
            if (tipo == 11)
            {
                score += 10f; // ET rápido: captura e segunda frente
                if (baseSegundoObjetivo != null) score += 10f;
            }
            if (tipo == TropaController.IdTropaTorreFixa)
            {
                // Torre vale defendendo; capturando, so a
                // primeira (ponto de apoio), sem insistir.
                if (intencaoAtual == IntencaoIA.Defender)
                    score += 26f;
                else if (contagemPorTipo[tipo] == 0)
                    score += 8f;
            }
            if (tipo == TropaController.IdTropaGerador)
            {
                // Gerador vale com a partida longa pela frente:
                // primeiro com exercito formado; o segundo so
                // com exercito grande.
                if (contagemPorTipo[tipo] == 0 &&
                    qtdTropasCompradas >= 6)
                    score += 20f;
                else if (qtdTropasCompradas >= 10)
                    score += 10f;
            }
            if (ehLinha && linha < 3) score += 14f;
            // Manter sempre 2+ infantaria de captura no
            // exercito (senao posto neutralizado nao vira dela).
            if (precisaInfantariaCaptura &&
                TropaController.EhInfantariaCapturaDoTipo(tipo))
                score += 45f;
            // Pesado caro com exército ainda pequeno espera a vez.
            if (qtdTropasCompradas < 4 &&
                dados.custoEnergiaPartida >= 170)
                score -= 40f;

            if (score > melhorScore)
            {
                melhorScore = score;
                melhorTipo = tipo;
            }
        }
        return melhorTipo;
    }

    private DadosTropaCatalogo DadosDoTipo(int tipo)
    {
        if (PerfilManager.Instance == null) return null;
        foreach (DadosTropaCatalogo d in
            PerfilManager.Instance.catalogoTropas)
            if (d != null && d.id == tipo) return d;
        return null;
    }

    private int IndiceCatalogo(int tipo)
    {
        if (PerfilManager.Instance == null) return -1;
        for (int i = 0; i <
            PerfilManager.Instance.catalogoTropas.Count; i++)
        {
            DadosTropaCatalogo d =
                PerfilManager.Instance.catalogoTropas[i];
            if (d != null && d.id == tipo) return i;
        }
        return -1;
    }

    private static bool EhPesado(int tipo)
    {
        return tipo == 2 || tipo == 4 || tipo == 7 || tipo == 9;
    }

    // =================================================================
    // MOVIMENTO E COMBATE (por quadro, decisão já tomada no tick)
    // Voando só acerta o líder do jogador no ar (mesma regra dele):
    // para bater em tropa/base, pousa. Não pousa sozinho e
    // machucado no meio de defesa forte: orbita fora do alcance da
    // torre esperando os aliados chegarem.
    // =================================================================
    private void ExecutarMovimentoECombate()
    {
        BaseController destinoBase =
            (intencaoAtual == IntencaoIA.Defender &&
             baseDefesaAtual != null)
                ? baseDefesaAtual : baseObjetivoAtual;

        LiderController liderJog = RegistroOrbit.Lider;
        bool liderVivo = liderJog != null && !liderJog.estaMorto;
        float distLider = liderVivo
            ? DistXZ(transform.position, liderJog.transform.position)
            : 999f;
        float fracLider = liderVivo && liderJog.vidaMaxima > 0f
            ? liderJog.vidaAtual / liderJog.vidaMaxima : 1f;

        // Duelo aéreo: persegue líder machucado, orbita atirando.
        float raioDuelo = (fracLider < 0.30f && FracaoVida > 0.45f)
            ? 17f : 13f;
        bool liderPertoDoFoco = liderVivo && (destinoBase == null ||
            DistXZ(liderJog.transform.position,
                destinoBase.transform.position) < 22f);
        if (liderVivo && liderJog.estaVoando &&
            distLider <= raioDuelo &&
            (liderPertoDoFoco || distLider < 10f))
        {
            estaVoando = true;
            Vector3 dirJog = DirXZ(
                liderJog.transform.position - transform.position);
            GirarPara(dirJog, 10f);
            Vector3 movimento = Vector3.zero;
            if (distLider > 9f) movimento += dirJog;
            else if (distLider < 6f) movimento -= dirJog;
            movimento += new Vector3(-dirJog.z, 0f, dirJog.x) * 0.35f;
            if (movimento.sqrMagnitude > 0.01f)
                transform.position += movimento.normalized *
                    velocidadeVoo * Time.deltaTime;
            AjustarAltitude();
            if (timerPoder1 <= 0f && distLider <= 11f &&
                (fracLider < 0.45f || inimigosPertoDeMim >= 2))
                UsarPoder1TiroTriplo(dirJog, true);
            else if (cronometroTiro >= cadenciaTiro)
            {
                cronometroTiro = 0f;
                Disparar(dirJog, true);
            }
            return;
        }

        if (destinoBase == null)
        {
            estaVoando = true;
            AjustarAltitude();
            return;
        }

        Vector3 foco = (intencaoAtual == IntencaoIA.Defender &&
            baseDefesaAtual != null)
            ? PontoDefesaPara(0, 1)
            : destinoBase.transform.position;
        float distBase = DistXZ(transform.position,
            destinoBase.transform.position);
        float distFoco = DistXZ(transform.position, foco);

        bool aguardarReforco = intencaoAtual == IntencaoIA.Capturar &&
            ameacaNoObjetivo >= 4f && aliadosNoObjetivo < 2 &&
            FracaoVida < 0.6f && nivelIA >= 0.8f;

        if (distBase > 10.5f || aguardarReforco)
        {
            estaVoando = true;
            // Aguardando: orbita fora da torre do posto (12 m) ou
            // da central (15 m) até os aliados encostarem.
            float distanciaParar = aguardarReforco
                ? (destinoBase.ehBaseCentral ? 16f : 13.5f) : 10.5f;
            Vector3 dirFoco = DirXZ(foco - transform.position);
            if (distFoco > distanciaParar)
            {
                GirarPara(dirFoco, 10f);
                transform.position += dirFoco *
                    velocidadeVoo * Time.deltaTime;
            }
            else if (aguardarReforco &&
                     dirFoco.sqrMagnitude > 0.01f)
            {
                Vector3 tangente =
                    new Vector3(-dirFoco.z, 0f, dirFoco.x);
                GirarPara(tangente, 8f);
                transform.position += tangente *
                    (velocidadeVoo * 0.55f) * Time.deltaTime;
            }
            AjustarAltitude();
            return;
        }

        // Pousado: anda no chão mantendo distância de tiro, recua
        // se o alvo colar, atira no alvo prioritário ou na base.
        estaVoando = false;
        if (cronometroAlvo >= 0.25f)
        {
            cronometroAlvo = 0f;
            AtualizarAlvoTerrestre(11f);
        }
        Transform alvo = (alvoTerrestreAtual != null &&
            DistXZ(transform.position,
                alvoTerrestreAtual.position) <= 14f)
            ? alvoTerrestreAtual : null;
        Vector3 pontoTiro = alvo != null
            ? alvo.position : destinoBase.transform.position;
        Vector3 dirTiro = DirXZ(pontoTiro - transform.position);

        Vector3 movimentoChao = Vector3.zero;
        if (alvo != null &&
            DistXZ(transform.position, alvo.position) < 3.5f)
            movimentoChao = -dirTiro;
        else if (intencaoAtual == IntencaoIA.Defender)
        {
            if (distFoco > 2.5f)
                movimentoChao = DirXZ(foco - transform.position);
        }
        else if (distBase > 8f)
            movimentoChao = DirXZ(
                destinoBase.transform.position - transform.position);
        if (movimentoChao.sqrMagnitude > 0.01f)
            transform.position += movimentoChao.normalized *
                velocidadeChao * Time.deltaTime;

        if (dirTiro.sqrMagnitude > 0.01f)
        {
            GirarPara(dirTiro, 12f);
            if (destinoBase.postoNeutralizado && alvo == null)
            {
                // Posto em disputa e invulneravel e o
                // comandante nao conta na captura: guarda a
                // infantaria dele sem gastar tiro no posto.
            }
            else if (timerPoder1 <= 0f && inimigosPertoDeMim >= 2 &&
                alvo != null)
                UsarPoder1TiroTriplo(dirTiro, false);
            else if (cronometroTiro >= cadenciaTiro)
            {
                cronometroTiro = 0f;
                Disparar(dirTiro, false);
            }
        }
        AjustarAltitude();
    }

    // Alvo de chão prioritário (varredura a cada 0,25 s pousado):
    // Médico do jogador primeiro, depois quem atira de longe e
    // quem está quase morrendo; guarda neutro e líder pousado
    // entram na conta. Antes era só o guarda/tropa mais perto.
    private void AtualizarAlvoTerrestre(float raio)
    {
        alvoTerrestreAtual = null;
        float melhorScore = float.MinValue;
        int perto = 0;

        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null || t.sendoCarregada ||
                t.dono != BaseController.Dono.Jogador) continue;
            float dist = DistXZ(transform.position,
                t.transform.position);
            if (dist <= 10f) perto++;
            if (dist > raio) continue;
            float fracTropa = t.vidaMaxima > 0f
                ? t.vidaAtual / t.vidaMaxima : 1f;
            float score = PesoTipoAlvo(t.tipoTropa) +
                (1f - fracTropa) * 30f - dist * 1.6f;
            if (score > melhorScore)
            {
                melhorScore = score;
                alvoTerrestreAtual = t.transform;
            }
        }

        foreach (GuardaNeutro g in RegistroOrbit.Guardas)
        {
            if (g == null) continue;
            float dist = DistXZ(transform.position,
                g.transform.position);
            if (dist <= 10f) perto++;
            if (dist > raio) continue;
            float fracGuarda = g.vidaMaxima > 0f
                ? g.vidaAtual / g.vidaMaxima : 1f;
            float score = 26f + (1f - fracGuarda) * 25f - dist * 1.6f;
            if (score > melhorScore)
            {
                melhorScore = score;
                alvoTerrestreAtual = g.transform;
            }
        }

        LiderController liderJog = RegistroOrbit.Lider;
        if (liderJog != null && !liderJog.estaMorto &&
            !liderJog.estaVoando)
        {
            float dist = DistXZ(transform.position,
                liderJog.transform.position);
            if (dist <= raio)
            {
                float fracLider = liderJog.vidaMaxima > 0f
                    ? liderJog.vidaAtual / liderJog.vidaMaxima : 1f;
                float score = 48f + (1f - fracLider) * 30f -
                    dist * 1.6f;
                if (score > melhorScore)
                {
                    melhorScore = score;
                    alvoTerrestreAtual = liderJog.transform;
                }
            }
        }

        inimigosPertoDeMim = perto;
    }

    private static float PesoTipoAlvo(int tipo)
    {
        switch (tipo)
        {
            case 12: return 55f; // Médico: corta a cura dele
            case 14: return 40f; // Gerador: corta a renda dele
            case 13: return 30f; // Torre Fixa: defesa de ponto
            case 6: case 8: return 34f; // Sniper/Orbital
            case 3: return 30f; // Artilharia
            case 1: return 22f; // Atirador
            case 11: return 18f; // ET
            case 2: case 4: case 7: case 9: return 8f; // pesados
            default: return 12f;
        }
    }

    // ===== Poderes do comandante (espelho dos do jogador) =====
    // Poder 1: tiro triplo igual ao do líder (dano 1,3x/1,2x/1,2x,
    // leque de 18 graus), usado com alvo agrupado/machucado ou
    // fugindo de perseguidor. Poder 2: cura 25% dele + 35 nas
    // tropas perto, ou leque radial de 8 tiros quando cercado no
    // chão. Recargas por dificuldade (ver parâmetros).
    private void UsarPoder1TiroTriplo(Vector3 dirCentral, bool aereo)
    {
        if (timerPoder1 > 0f) return;
        timerPoder1 = cooldownPoder1IA;
        cronometroTiro = 0f;
        SonsOrbit.Tocar(SonsOrbit.Som.TiroPesado, 0.55f);
        Disparar(dirCentral, aereo, 1.3f);
        Disparar(Quaternion.Euler(0f, -18f, 0f) * dirCentral,
            aereo, 1.2f);
        Disparar(Quaternion.Euler(0f, 18f, 0f) * dirCentral,
            aereo, 1.2f);
        OndaVisual.CriarOnda(transform.position,
            new Color(1f, 0.45f, 0.20f), 4.5f, 0.35f);
    }

    private void UsarPoder2Cura()
    {
        if (timerPoder2 > 0f) return;
        timerPoder2 = cooldownPoder2IA;
        vidaAtual = Mathf.Min(vidaMaxima,
            vidaAtual + vidaMaxima * 0.25f);
        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null || t.sendoCarregada ||
                t.dono != BaseController.Dono.Inimigo) continue;
            if (DistXZ(transform.position,
                    t.transform.position) <= 8.5f)
                t.vidaAtual = Mathf.Min(t.vidaMaxima,
                    t.vidaAtual + 35f);
        }
        SonsOrbit.Tocar(SonsOrbit.Som.Poder, 0.8f);
        OndaVisual.CriarOnda(transform.position,
            new Color(0.35f, 0.95f, 0.45f), 8.5f, 0.55f);
    }

    private void UsarPoder2Radial()
    {
        if (timerPoder2 > 0f) return;
        timerPoder2 = cooldownPoder2IA;
        SonsOrbit.Tocar(SonsOrbit.Som.Poder, 0.8f);
        OndaVisual.CriarOnda(transform.position,
            new Color(1f, 0.35f, 0.20f), 8f, 0.5f);
        for (int i = 0; i < 8; i++)
        {
            Vector3 dir = Quaternion.Euler(0f, i * 45f, 0f) *
                Vector3.forward;
            Disparar(dir, estaVoando, 1.1f);
        }
    }

    private static float DistXZ(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    private static Vector3 DirXZ(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 0.01f ? v.normalized : Vector3.zero;
    }

    private void AjustarAltitude()
    {
        // Poeira quando a IA decide pousar/decolar (transição suave igual
        // à do jogador, com SmoothDamp).
        if (estaVoando != estavaVoando)
        {
            estavaVoando = estaVoando;
            Vector3 solo = new Vector3(transform.position.x,
                MapaTerrenoOrbit.AlturaSolo(transform.position), transform.position.z);
            EfeitosOrbit.Poeira(solo, 1.1f);
        }

        float alturaSolo = MapaTerrenoOrbit.AlturaSolo(transform.position);
        float alvoY = alturaSolo + (estaVoando ? alturaVoo : alturaChao);
        Vector3 pos = transform.position;
        // Com robô de chão, pouso/decolagem rápidos, sem delay.
        float tempoTransicao = roboChao != null && roboChao.TemRobo
            ? (estaVoando ? 0.28f : 0.16f) : 0.42f;
        pos.y = Mathf.SmoothDamp(pos.y, alvoY,
            ref velocidadeVerticalSuave, tempoTransicao, Mathf.Infinity,
            Time.deltaTime);

        Vector2 tamanho = GameManager.Instance != null
            ? GameManager.Instance.TamanhoMapaAtual()
            : new Vector2(180f, 126f);
        // Mesmo limite do jogador: linha da cerca (5,2 m da borda).
        pos.x = Mathf.Clamp(pos.x, -tamanho.x * 0.5f + 5.2f, tamanho.x * 0.5f - 5.2f);
        pos.z = Mathf.Clamp(pos.z, -tamanho.y * 0.5f + 5.2f, tamanho.y * 0.5f - 5.2f);

        // Mesma regra do jogador: pousado desliza ao redor de
        // decoração/base, voando passa por cima. Ele pousa perto da
        // base objetivo (a até 8,5 m), fora do raio de bloqueio
        // dela, então continua atirando normalmente.
        if (!estaVoando)
            pos = ObstaculosOrbit.Resolver(pos, 0.85f, Time.deltaTime);

        transform.position = pos;
    }

    private void Disparar(Vector3 dirPlana, bool aereo,
        float multiplicadorDano = 1f)
    {
        if (dirPlana.sqrMagnitude < 0.01f) dirPlana = transform.forward;
        float alturaTiro = transform.position.y;
        SonsOrbit.Tocar(SonsOrbit.Som.Tiro, 0.16f);
        Vector3 origem = roboChao != null && roboChao.RoboVisivel
            ? roboChao.PosicaoTiro()
            : new Vector3(transform.position.x, alturaTiro, transform.position.z) + dirPlana * 1.1f;
        EfeitosOrbit.Faiscas(origem, new Color(1f, 0.40f, 0.20f), 4);

        // Projétil reusado do pool (antes CreatePrimitive + Destroy).
        Projetil p = Projetil.ObterEsfera(origem, Quaternion.identity, 0.35f);
        p.Lancar(dirPlana, danoTiro * multiplicadorDano, BaseController.Dono.Inimigo, new Color(1f, 0.25f, 0.2f));
        p.tiroAereo = aereo;
    }

    public void ReceberDano(float quantia)
    {
        if (estaMorto || timerInvulneravel > 0f) return;

        vidaAtual -= quantia;
        instanteUltimoDano = Time.time;
        EfeitosOrbit.FlashImpacto(transform.position, new Color(1f, 0.45f, 0.25f), 1.5f);
        if (vidaAtual <= 0f)
        {
            vidaAtual = 0f;
            estaMorto = true;
            // Conquista: nave inimiga derrubada (só o lado do
            // jogador atinge o líder inimigo; a trava de
            // estaMorto no topo conta uma vez por morte).
            ProgressoOrbit.RegistrarNaveInimigaDerrubada();
            tempoRestanteRenascimento = tempoRenascimento;
            recuandoParaCurar = false;
            EfeitosOrbit.ExplosaoGrande(transform.position, new Color(1f, 0.40f, 0.18f));
            SonsOrbit.Tocar(SonsOrbit.Som.ExplosaoGrande, 0.8f);
            OndaVisual.CriarOnda(transform.position, Color.red, 8f, 0.5f);
            DefinirVisivel(false);
        }
    }

    private void RenascerNaBase()
    {
        estaMorto = false;
        vidaAtual = vidaMaxima;
        estaVoando = true;
        timerInvulneravel = 2f;

        BaseController minhaBase = ObterMinhaBaseCentral();
        Vector3 posicaoBase = minhaBase != null
            ? minhaBase.transform.position
            : new Vector3((GameManager.Instance != null ? GameManager.Instance.tamanhoMundoMapa.x : 120f) * 0.36f, 0f, 0f);
        transform.position = new Vector3(
            posicaoBase.x - 3.5f,
            MapaTerrenoOrbit.AlturaSolo(posicaoBase) + alturaVoo,
            posicaoBase.z);
        transform.rotation = Quaternion.LookRotation(Vector3.left, Vector3.up);
        velocidadeVerticalSuave = 0f;
        estavaVoando = true;
        intencaoAtual = IntencaoIA.Capturar;
        baseObjetivoAtual = null;
        baseDefesaAtual = null;
        baseSegundoObjetivo = null;
        baseCuraAtual = null;
        alvoTerrestreAtual = null;
        cronometroDecisao = intervaloDecisao;
        timerPoder1 = Mathf.Max(timerPoder1, 2f);
        DefinirVisivel(true);
        EfeitosOrbit.AnelCaptura(transform.position, new Color(1f, 0.3f, 0.25f), 6f);
        OndaVisual.CriarOnda(transform.position, new Color(1f, 0.3f, 0.25f), 7f, 0.5f);
    }
}