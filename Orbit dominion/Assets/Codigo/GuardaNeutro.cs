using UnityEngine;

public class GuardaNeutro : MonoBehaviour
{
    public float vidaMaxima = 95f;
    public float vidaAtual = 95f;
    public float dano = 14f;
    public float alcance = 8.5f;
    public float cadenciaTiro = 1.1f;
    public BaseController baseOrigem;

    private float cronometroTiro = 0f;
    private BarraVida3D barraVida;

    [Header("Visual (preenchido ao nascer no posto avançado)")]
    public int tipoVisual = 0;
    // true quando o visual e a torre Tower Defence (zip free);
    // barra de vida e boca do canhao sobem junto.
    public bool ehTorreNeutra = false;
    public Color corFaccao = new Color(1f, 0.85f, 0.1f);
    private Transform visualGuarda;
    private Vector3 visualPosicaoBase;
    private float faseRespiracao = 0f;
    private float recuoTiro = 0f;
    private float tempoDesdeTiro = 999f;
    private Transform sombraContato;
    private float diametroSombra = 1f;
    // Rumo do último alvo: o corpo gira suave até ele (antes era giro seco
    // no quadro do tiro). O projétil já sai na direção real do alvo, então
    // o giro é só visual e não muda o combate.
    private Quaternion rumoDesejado = Quaternion.identity;
    private bool rumoDefinido = false;

    // Posição em cache para as buscas de alvo/impacto (ver
    // TropaController.posicaoCache).
    public Vector3 posicaoCache;

    void Awake()
    {
        // Antes de qualquer Start (a barra de vida le isto p/
        // nascer na altura da torre, nao dentro dela).
        ehTorreNeutra = ModeloOrbit.ExisteModelo(
            "Modelos3D/Bases/" + ModeloOrbit.NomeTorreNeutra);
    }

    void OnEnable()
    {
        posicaoCache = transform.position;
        RegistroOrbit.Registrar(this);
    }
    void OnDisable() { RegistroOrbit.Remover(this); }

    void Start()
    {
        vidaAtual = vidaMaxima;
        AplicarVisual();
        AjustarAlturaNoRelevo();

        barraVida = GetComponentInChildren<BarraVida3D>();
        if (barraVida == null)
        {
            BarraVida3D.GarantirBarraNoObjeto(gameObject);
            barraVida = GetComponentInChildren<BarraVida3D>();
        }
        if (barraVida != null)
        {
            barraVida.CriarBarra(new Color(1f, 0.75f, 0.1f), 1.2f);
            barraVida.AtualizarBarra(vidaAtual, vidaMaxima);
        }
    }

    // Mesmo visual das tropas (FBX do tipo ou forma composta), cor neutra.
    private void AplicarVisual()
    {
        Vector3 escalaRaiz = transform.localScale;
        Vector3 compensacao = new Vector3(
            Mathf.Abs(escalaRaiz.x) > 0.01f ? 1f / escalaRaiz.x : 1f,
            Mathf.Abs(escalaRaiz.y) > 0.01f ? 1f / escalaRaiz.y : 1f,
            Mathf.Abs(escalaRaiz.z) > 0.01f ? 1f / escalaRaiz.z : 1f);

        // Torre Tower Defence defendendo o posto neutro (pedido
        // 25/12): mesmo guarda (vida/dano/alcance/cadencia), so o
        // visual troca. Sem o zip extraido, volta a tropa de antes.
        GameObject torre = ModeloOrbit.Plugar(
            transform, "Modelos3D/Bases/" + ModeloOrbit.NomeTorreNeutra,
            new ModeloOrbit.Opcoes
            {
                nomeSuporte = "Visual_TorreNeutra",
                nomeModelo = ModeloOrbit.NomeTorreNeutra,
                tamanhoAlvo = 2.4f,
                usarAltura = true,
                ancoragem = ModeloOrbit.Ancoragem.Base,
                aplicarTint = false
            });
        ehTorreNeutra = torre != null;
        GameObject visual = ehTorreNeutra ? torre
            : TropaController.CriarVisualTropa(
                transform, tipoVisual, corFaccao, compensacao);
        visualGuarda = visual.transform;
        visualPosicaoBase = new Vector3(0f,
            -(ehTorreNeutra ? 0.72f : 0.5f) * compensacao.y, 0f); // torre enterrada 0,22: nao flutua
        visualGuarda.localPosition = visualPosicaoBase;
        faseRespiracao = Random.Range(0f, 6.28f);

        // Mesma sombra de contato das tropas (disco suave no chão).
        diametroSombra = ehTorreNeutra ? 1.9f
            : TropaController.DiametroSombraDoTipo(tipoVisual);
        sombraContato = TropaController.CriarSombraContato(
            transform, diametroSombra);
        rumoDesejado = transform.rotation;
        rumoDefinido = true;

        MeshRenderer mrRaiz = GetComponent<MeshRenderer>();
        if (mrRaiz != null) mrRaiz.enabled = false;
    }

    void Update()
    {
        posicaoCache = transform.position;
        if (GameManager.Instance == null || !GameManager.Instance.JogoEstaAtivo()) return;

        // Respiração/balanço parado no posto + recuo ao atirar (mesma
        // curva suave das tropas, só no visual) + giro suave ao alvo.
        float dt = Time.deltaTime;
        if (tempoDesdeTiro < 10f) tempoDesdeTiro += dt;
        recuoTiro = TropaController.CurvaRecuoTiro(tempoDesdeTiro, 0.30f);
        faseRespiracao += dt * 2.2f;

        if (rumoDefinido)
            transform.rotation = TropaController.GirarSuave(
                transform.rotation, rumoDesejado, 450f, dt);

        float respiro = 0.5f + 0.5f * Mathf.Sin(faseRespiracao);
        if (visualGuarda != null)
        {
            Vector3 escalaRaiz = transform.localScale;
            float compX = Mathf.Abs(escalaRaiz.x) > 0.01f
                ? 1f / escalaRaiz.x : 1f;
            float compY = Mathf.Abs(escalaRaiz.y) > 0.01f
                ? 1f / escalaRaiz.y : 1f;
            float compZ = Mathf.Abs(escalaRaiz.z) > 0.01f
                ? 1f / escalaRaiz.z : 1f;
            // Olhar varrendo o posto, que firma enquanto o recuo dura;
            // o respiro só levanta (pés nunca afundam no chão).
            if (ehTorreNeutra)
            {
                // Torre fixa: sem respiro/varredura, so o recuo
                // seco do tiro (o giro ao alvo e da raiz).
                visualGuarda.localPosition = visualPosicaoBase +
                    new Vector3(0f, 0f, -recuoTiro * 0.10f * compZ);
                visualGuarda.localRotation = Quaternion.Euler(
                    -recuoTiro * 3f, 0f, 0f);
            }
            else
            {
                float varredura = Mathf.Sin(faseRespiracao * 0.5f)
                    * 3.5f * (1f - 0.7f * Mathf.Clamp01(recuoTiro));
                visualGuarda.localPosition = visualPosicaoBase + new Vector3(
                    Mathf.Sin(faseRespiracao * 0.5f) * 0.015f * compX,
                    (respiro * 0.018f + Mathf.Max(recuoTiro, 0f) * 0.018f) * compY,
                    -recuoTiro * 0.12f * compZ);
                visualGuarda.localRotation = Quaternion.Euler(
                    -recuoTiro * 6f + Mathf.Sin(faseRespiracao) * 0.4f,
                    varredura,
                    Mathf.Sin(faseRespiracao * 0.5f) * 0.6f);
            }
        }
        if (sombraContato != null)
            TropaController.PosicionarSombraContato(
                sombraContato, diametroSombra, respiro * 0.4f, 0f);

        AjustarAlturaNoRelevo();

        // Guarda é estacionário, mas também não fica dentro de
        // modelo: se o posto dele cair sobre uma decoração/base,
        // desliza para fora (nasce a 3,68 m do centro da casinha,
        // fora do raio de bloqueio dela, então no caso normal
        // nada muda).
        transform.position = ObstaculosOrbit.Resolver(
            transform.position, 0.40f, dt);

        cronometroTiro += Time.deltaTime;
        if (cronometroTiro < cadenciaTiro) return;

        // 1. Prioridade: atira em tropas ou líderes pousados no solo que estejam dentro do alcance
        Transform alvoUnidade = BuscarUnidadeNoSoloNoAlcance();
        if (alvoUnidade != null)
        {
            cronometroTiro = 0f;
            MirarEAtirar(alvoUnidade.position);
            return;
        }

        // 2. Se a base de origem foi capturada (não é mais Neutra), os guardas restantes
        //    atiram na própria base até recuperá-la de volta para Neutra!
        //    Captura por infantaria: com o posto NEUTRALIZADO
        //    (dono Neutro, em disputa) este passo nao roda --
        //    o guarda defende atirando na infantaria que
        //    captura (passo 1, alcance 8,5 m cobre o anel de
        //    6 m); ele nao conta como infantaria nem pausa o
        //    progresso, contesta no tiro. Se a captura
        //    completar com guarda vivo, vale a regra antiga:
        //    ele atira no posto (40% de HP) ate neutralizar
        //    de novo -- matar os guardas continua valendo.
        if (baseOrigem != null && baseOrigem.gameObject.activeInHierarchy && baseOrigem.dono != BaseController.Dono.Neutro)
        {
            cronometroTiro = 0f;
            MirarEAtirar(baseOrigem.transform.position);
            return;
        }

        // Sem alvo: reavalia em 0,25 s em vez de varrer todas as
        // tropas a cada quadro com o cronômetro vencido (12
        // guardas varrendo o exército inteiro por quadro).
        cronometroTiro = Mathf.Max(0f, cadenciaTiro - 0.25f);
    }

    private void AjustarAlturaNoRelevo()
    {
        // Segue o relevo gerado do mapa (morros/estradas). Sem terreno
        // gerado, AlturaSolo é 0 e a unidade fica no chão plano de antes.
        // (Antes lia o Terrain solto da cena, que não era o chão do mapa.)
        Vector3 p = transform.position;
        p.y = MapaTerrenoOrbit.AlturaSolo(p) + 0.5f;
        transform.position = p;
    }

    private Transform BuscarUnidadeNoSoloNoAlcance()
    {
        Transform melhorAlvo = null;
        float menorDist = alcance;

        float menorDist2 = menorDist * menorDist;
        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null || t.dono == BaseController.Dono.Neutro || t.sendoCarregada) continue;
            float dx = t.posicaoCache.x - posicaoCache.x;
            float dz = t.posicaoCache.z - posicaoCache.z;
            float d2 = dx * dx + dz * dz;
            if (d2 <= menorDist2)
            {
                menorDist2 = d2;
                melhorAlvo = t.transform;
            }
        }
        menorDist = Mathf.Sqrt(menorDist2);

        if (melhorAlvo != null) return melhorAlvo;

        LiderController liderJog = RegistroOrbit.Lider;
        if (liderJog != null && !liderJog.estaMorto && !liderJog.estaVoando)
        {
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(liderJog.transform.position.x, liderJog.transform.position.z));
            if (d <= menorDist)
            {
                menorDist = d;
                melhorAlvo = liderJog.transform;
            }
        }

        InimigoIA liderIni = RegistroOrbit.Inimigo;
        if (liderIni != null && liderIni.gameObject.activeInHierarchy && !liderIni.estaVoando && !liderIni.estaMorto)
        {
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(liderIni.transform.position.x, liderIni.transform.position.z));
            if (d <= menorDist)
            {
                menorDist = d;
                melhorAlvo = liderIni.transform;
            }
        }

        return melhorAlvo;
    }

    private void MirarEAtirar(Vector3 posicaoAlvo)
    {
        Vector3 dirPlana = posicaoAlvo - transform.position;
        dirPlana.y = 0f;
        if (dirPlana.sqrMagnitude > 0.01f)
        {
            rumoDesejado = Quaternion.LookRotation(dirPlana.normalized);
            rumoDefinido = true;
        }

        // Boca do canhao: na torre, na altura das armas dela.
        Vector3 origem = transform.position +
            Vector3.up * (ehTorreNeutra ? 1.45f : 0.4f);
        Vector3 dirTiro = (new Vector3(posicaoAlvo.x, origem.y, posicaoAlvo.z) - origem).normalized;
        tempoDesdeTiro = 0f;
        EfeitosOrbit.Faiscas(origem + dirTiro *
            (ehTorreNeutra ? 1.05f : 0.7f), new Color(1f, 0.8f, 0.2f), 5);

        // Mesmo timbre por tipo das tropas (guarda é Soldado/Atirador).
        SonsOrbit.TocarTiroTropa(tipoVisual, 0.30f);
        // Projétil reusado do pool (antes CreatePrimitive + Destroy).
        Projetil p = Projetil.ObterEsfera(origem, Quaternion.identity, 0.3f);
        p.Lancar(dirTiro, dano, BaseController.Dono.Neutro, new Color(1f, 0.8f, 0.1f));
        p.tiroAereo = false;
    }

    private bool morteJaContada = false;

    public void ReceberDano(float quantia) =>
        ReceberDano(quantia, BaseController.Dono.Neutro);

    // atacante: quem atirou (Projetil). Conquista de guardas
    // neutros só conta morte pelo lado do jogador; guarda
    // morto pelo inimigo (ele também ataca posto neutro) não.
    public void ReceberDano(float quantia,
        BaseController.Dono atacante)
    {
        vidaAtual -= quantia;
        if (barraVida != null)
            barraVida.AtualizarBarra(vidaAtual, vidaMaxima);

        if (vidaAtual <= 0f)
        {
            if (!morteJaContada)
            {
                morteJaContada = true;
                if (atacante == BaseController.Dono.Jogador)
                    ProgressoOrbit.RegistrarGuardaNeutroDerrotado();
            }
            EfeitosOrbit.Explosao(transform.position + Vector3.up * 0.4f, 1f,
                new Color(1f, 0.8f, 0.2f));
            OndaVisual.CriarOnda(transform.position, new Color(1f, 0.8f, 0.1f), 3.5f, 0.35f);
            SonsOrbit.Tocar(SonsOrbit.Som.Explosao, 0.28f);
            Destroy(gameObject);
        }
    }
}