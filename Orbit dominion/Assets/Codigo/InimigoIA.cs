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

    private float cronometroTiro = 0f;
    private float cronometroCompra = 0f;
    private BaseController baseObjetivoAtual = null;
    private bool recuandoParaCurar = false;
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

        cronometroTiro += Time.deltaTime;
        cronometroCompra += Time.deltaTime;

        // 1. Compra reforços na Base Central Inimiga
        if (cronometroCompra >= 5.5f)
        {
            cronometroCompra = 0f;
            TentarComprarReforco();
        }

        // 2. Verifica estado de saúde: se chegar a 20% ou menos da vida, recua para a Base Central!
        if (!recuandoParaCurar && vidaAtual <= vidaMaxima * 0.20f)
        {
            recuandoParaCurar = true;
        }
        else if (recuandoParaCurar && vidaAtual >= vidaMaxima * 0.85f)
        {
            recuandoParaCurar = false;
        }

        if (recuandoParaCurar)
        {
            ExecutarRecuoParaBaseCentral();
            return;
        }

        // 3. Escolhe o próximo alvo estratégico (domina todos os postos antes da Base Central do Jogador)
        AtualizarObjetivoEstrategico();

        // 4. Movimenta e combate
        ExecutarMovimentoECombate();
    }

    private void ExecutarRecuoParaBaseCentral()
    {
        BaseController minhaBaseCentral = ObterMinhaBaseCentral();
        if (minhaBaseCentral == null)
        {
            recuandoParaCurar = false;
            return;
        }

        estaVoando = true;
        Vector3 destinoBase = minhaBaseCentral.transform.position;
        float dist = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(destinoBase.x, destinoBase.z));

        if (dist > 2.2f)
        {
            Vector3 dir = (destinoBase - transform.position);
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
            {
                GirarPara(dir.normalized, 12f);
                transform.position += dir.normalized * (velocidadeVoo * 1.15f) * Time.deltaTime;
            }
        }

        AjustarAltitude();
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

    private void TentarComprarReforco()
    {
        BaseController baseCentralIni = ObterMinhaBaseCentral();
        if (baseCentralIni == null) return;

        int custoTropa = 90;
        if (GameManager.Instance.recursosInimigo >= custoTropa)
        {
            GameManager.Instance.recursosInimigo -= custoTropa;
            int tipo = Random.Range(0, Mathf.Clamp(2 + GameManager.dificuldadeAtual, 2, 5));
            baseCentralIni.SpawnarUnidadePorTipo(tipo);
        }
    }

    private void AtualizarObjetivoEstrategico()
    {
        if (GameManager.Instance.todasAsBases == null) return;

        BaseController melhorPosto = null;
        float menorDistPosto = 9999f;
        BaseController baseCentralJogador = null;

        foreach (BaseController b in GameManager.Instance.todasAsBases)
        {
            if (b == null || !b.gameObject.activeInHierarchy) continue;

            if (b.ehBaseCentral && b.dono == BaseController.Dono.Jogador)
            {
                baseCentralJogador = b;
                continue;
            }

            if (!b.ehBaseCentral && b.dono != BaseController.Dono.Inimigo)
            {
                float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(b.transform.position.x, b.transform.position.z));
                if (d < menorDistPosto)
                {
                    menorDistPosto = d;
                    melhorPosto = b;
                }
            }
        }

        if (melhorPosto != null)
            baseObjetivoAtual = melhorPosto;
        else
            baseObjetivoAtual = baseCentralJogador;
    }

    private void ExecutarMovimentoECombate()
    {
        LiderController liderJog = RegistroOrbit.Lider;
        float distLiderJog = (liderJog != null)
            ? Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(liderJog.transform.position.x, liderJog.transform.position.z))
            : 999f;

        if (liderJog != null && !liderJog.estaMorto && liderJog.estaVoando && distLiderJog <= 13f)
        {
            estaVoando = true;
            Vector3 dirJog = (liderJog.transform.position - transform.position);
            dirJog.y = 0f;
            if (dirJog.sqrMagnitude > 0.01f)
            {
                GirarPara(dirJog.normalized, 10f);
                if (distLiderJog > 8f)
                    transform.position += dirJog.normalized * velocidadeVoo * Time.deltaTime;
            }

            AjustarAltitude();
            if (cronometroTiro >= cadenciaTiro)
            {
                cronometroTiro = 0f;
                Disparar(dirJog.normalized, true);
            }
            return;
        }

        if (baseObjetivoAtual == null) return;

        Vector3 alvoPos = baseObjetivoAtual.transform.position;
        float distBase = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(alvoPos.x, alvoPos.z));

        if (distBase > 8.5f)
        {
            estaVoando = true;
            Vector3 dir = (alvoPos - transform.position);
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
            {
                GirarPara(dir.normalized, 10f);
                transform.position += dir.normalized * velocidadeVoo * Time.deltaTime;
            }
        }
        else
        {
            estaVoando = false;

            Vector3 pontoAlvoTiro = alvoPos;
            Transform unidadePerto = BuscarUnidadeTerrestrePerto(10f);
            if (unidadePerto != null)
                pontoAlvoTiro = unidadePerto.position;

            Vector3 dirTiro = (pontoAlvoTiro - transform.position);
            dirTiro.y = 0f;
            if (dirTiro.sqrMagnitude > 0.01f)
            {
                GirarPara(dirTiro.normalized, 12f);
                if (cronometroTiro >= cadenciaTiro)
                {
                    cronometroTiro = 0f;
                    Disparar(dirTiro.normalized, false);
                }
            }
        }

        AjustarAltitude();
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
        pos.x = Mathf.Clamp(pos.x, -tamanho.x * 0.5f + 2f, tamanho.x * 0.5f - 2f);
        pos.z = Mathf.Clamp(pos.z, -tamanho.y * 0.5f + 2f, tamanho.y * 0.5f - 2f);

        // Mesma regra do jogador: pousado desliza ao redor de
        // decoração/base, voando passa por cima. Ele pousa perto da
        // base objetivo (a até 8,5 m), fora do raio de bloqueio
        // dela, então continua atirando normalmente.
        if (!estaVoando)
            pos = ObstaculosOrbit.Resolver(pos, 0.85f, Time.deltaTime);

        transform.position = pos;
    }

    private Transform BuscarUnidadeTerrestrePerto(float raio)
    {
        Transform maisPerto = null;
        float menorDist = raio;

        // Registro pronto + distância ao quadrado (roda por quadro
        // enquanto o comandante está perto da base objetivo).
        float menorDist2 = menorDist * menorDist;
        float meuX = transform.position.x;
        float meuZ = transform.position.z;
        foreach (GuardaNeutro g in RegistroOrbit.Guardas)
        {
            if (g == null) continue;
            float dx = g.transform.position.x - meuX;
            float dz = g.transform.position.z - meuZ;
            float d2 = dx * dx + dz * dz;
            if (d2 < menorDist2)
            {
                menorDist2 = d2;
                maisPerto = g.transform;
            }
        }

        if (maisPerto != null) return maisPerto;

        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null || t.dono != BaseController.Dono.Jogador || t.sendoCarregada) continue;
            float dx = t.transform.position.x - meuX;
            float dz = t.transform.position.z - meuZ;
            float d2 = dx * dx + dz * dz;
            if (d2 < menorDist2)
            {
                menorDist2 = d2;
                maisPerto = t.transform;
            }
        }

        return maisPerto;
    }

    private void Disparar(Vector3 dirPlana, bool aereo)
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
        p.Lancar(dirPlana, danoTiro, BaseController.Dono.Inimigo, new Color(1f, 0.25f, 0.2f));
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
        DefinirVisivel(true);
        EfeitosOrbit.AnelCaptura(transform.position, new Color(1f, 0.3f, 0.25f), 6f);
        OndaVisual.CriarOnda(transform.position, new Color(1f, 0.3f, 0.25f), 7f, 0.5f);
    }
}