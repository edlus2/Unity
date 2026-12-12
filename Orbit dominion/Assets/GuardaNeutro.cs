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

    [Header("Visual (preenchido ao nascer na casinha)")]
    public int tipoVisual = 0;
    public Color corFaccao = new Color(1f, 0.85f, 0.1f);
    private Transform visualGuarda;
    private Vector3 visualPosicaoBase;
    private float faseRespiracao = 0f;
    private float recuoTiro = 0f;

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

        GameObject visual = TropaController.CriarVisualTropa(
            transform, tipoVisual, corFaccao, compensacao);
        visualGuarda = visual.transform;
        visualPosicaoBase = new Vector3(0f, -0.5f * compensacao.y, 0f);
        visualGuarda.localPosition = visualPosicaoBase;
        faseRespiracao = Random.Range(0f, 6.28f);

        MeshRenderer mrRaiz = GetComponent<MeshRenderer>();
        if (mrRaiz != null) mrRaiz.enabled = false;
    }

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.JogoEstaAtivo()) return;

        // Respiração/balanço parado no posto + recuo ao atirar.
        if (visualGuarda != null)
        {
            faseRespiracao += Time.deltaTime * 2.2f;
            recuoTiro = Mathf.Max(0f, recuoTiro - Time.deltaTime * 7f);
            float compY = Mathf.Abs(transform.localScale.y) > 0.01f
                ? 1f / transform.localScale.y : 1f;
            visualGuarda.localPosition = visualPosicaoBase + new Vector3(
                0f, Mathf.Sin(faseRespiracao) * 0.02f * compY,
                -recuoTiro * 0.10f * compY);
            visualGuarda.localRotation = Quaternion.Euler(
                -recuoTiro * 6f, Mathf.Sin(faseRespiracao * 0.5f) * 4f, 0f);
        }

        AjustarAlturaNoRelevo();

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
        if (baseOrigem != null && baseOrigem.gameObject.activeInHierarchy && baseOrigem.dono != BaseController.Dono.Neutro)
        {
            cronometroTiro = 0f;
            MirarEAtirar(baseOrigem.transform.position);
        }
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

        foreach (TropaController t in FindObjectsByType<TropaController>(FindObjectsSortMode.None))
        {
            if (t == null || t.dono == BaseController.Dono.Neutro || t.sendoCarregada) continue;
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(t.transform.position.x, t.transform.position.z));
            if (d <= menorDist)
            {
                menorDist = d;
                melhorAlvo = t.transform;
            }
        }

        if (melhorAlvo != null) return melhorAlvo;

        LiderController liderJog = FindFirstObjectByType<LiderController>();
        if (liderJog != null && !liderJog.estaMorto && !liderJog.estaVoando)
        {
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(liderJog.transform.position.x, liderJog.transform.position.z));
            if (d <= menorDist)
            {
                menorDist = d;
                melhorAlvo = liderJog.transform;
            }
        }

        InimigoIA liderIni = FindFirstObjectByType<InimigoIA>();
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
            transform.rotation = Quaternion.LookRotation(dirPlana.normalized);

        Vector3 origem = transform.position + Vector3.up * 0.4f;
        Vector3 dirTiro = (new Vector3(posicaoAlvo.x, origem.y, posicaoAlvo.z) - origem).normalized;
        recuoTiro = 1f;
        EfeitosOrbit.Faiscas(origem + dirTiro * 0.7f, new Color(1f, 0.8f, 0.2f), 5);

        GameObject esfera = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(esfera.GetComponent<Collider>());
        esfera.transform.position = origem;
        esfera.transform.localScale = Vector3.one * 0.3f;

        SonsOrbit.Tocar(SonsOrbit.Som.Tiro, 0.12f);
        Projetil p = esfera.AddComponent<Projetil>();
        p.Lancar(dirTiro, dano, BaseController.Dono.Neutro, new Color(1f, 0.8f, 0.1f));
        p.tiroAereo = false;
    }

    public void ReceberDano(float quantia)
    {
        vidaAtual -= quantia;
        if (barraVida != null)
            barraVida.AtualizarBarra(vidaAtual, vidaMaxima);

        if (vidaAtual <= 0f)
        {
            EfeitosOrbit.Explosao(transform.position + Vector3.up * 0.4f, 1f,
                new Color(1f, 0.8f, 0.2f));
            OndaVisual.CriarOnda(transform.position, new Color(1f, 0.8f, 0.1f), 3.5f, 0.35f);
            SonsOrbit.Tocar(SonsOrbit.Som.Explosao, 0.28f);
            Destroy(gameObject);
        }
    }
}