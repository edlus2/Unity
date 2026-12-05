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

    [Header("Visual do Inimigo (kit Vale Espelhado)")]
    public GameObject modeloInimigo; // AirMech — arraste aqui no Inspector se quiser ligar à mão
    public float escalaModelo = 1.0f;
    public string pastaKitInimigo = "ValeEspelhado";
    private MeshRenderer meshRaiz;
    private Material matInimigoAtual;

    private float cronometroTiro = 0f;
    private float cronometroCompra = 0f;
    private BaseController baseObjetivoAtual = null;
    private bool recuandoParaCurar = false;

    void Start()
    {
        vidaAtual = vidaMaxima;
        meshRaiz = GetComponent<MeshRenderer>();
        CarregarVisualDoKit();
        BarraVida3D.GarantirBarraNoObjeto(gameObject);
    }

    // Liga o kit Vale Espelhado sem precisar arrastar nada no Inspector:
    // se o campo modeloInimigo estiver vazio, instancia o AirMech de
    // Assets/Resources/ValeEspelhado/ como filho do líder inimigo e esconde
    // a esfera da raiz. Se o kit não estiver importado, nada muda: o inimigo
    // continua sendo a esfera. Não mexe na IA, só no visual.
    private void CarregarVisualDoKit()
    {
        if (modeloInimigo == null)
        {
            GameObject modelo = Resources.Load<GameObject>(pastaKitInimigo + "/AirMech");
            if (modelo == null)
            {
                Debug.LogWarning("[Vale Espelhado] Modelo AirMech não encontrado em Resources/" + pastaKitInimigo + ". O inimigo continua sendo a esfera.");
                return;
            }

            GameObject filho = Instantiate(modelo, transform);
            filho.name = "Corpo_Mech_Inimigo";
            filho.transform.localPosition = Vector3.zero;
            filho.transform.localRotation = Quaternion.identity;
            // O Lider_Inimigo tem escala (1,5; 0,7; 1,5) na cena, que achataria o
            // modelo filho. Compensa por eixo para o modelo ficar no tamanho certo.
            Vector3 escalaPai = transform.localScale;
            filho.transform.localScale = new Vector3(
                escalaModelo / (Mathf.Approximately(escalaPai.x, 0f) ? 1f : escalaPai.x),
                escalaModelo / (Mathf.Approximately(escalaPai.y, 0f) ? 1f : escalaPai.y),
                escalaModelo / (Mathf.Approximately(escalaPai.z, 0f) ? 1f : escalaPai.z));
            modeloInimigo = filho;
        }

        if (meshRaiz == null)
            meshRaiz = GetComponent<MeshRenderer>();
        if (meshRaiz != null)
            meshRaiz.enabled = false;

        if (matInimigoAtual != null)
            AplicarMaterialNoModelo(matInimigoAtual);
    }

    public void AplicarFaccao(GameManager.Faccao faccao, Material mat)
    {
        matInimigoAtual = mat;
        if (modeloInimigo != null)
        {
            // O mech do inimigo fica com o material vermelho da facção,
            // para se distinguir do mech do jogador.
            AplicarMaterialNoModelo(mat);
        }
        else
        {
            if (meshRaiz == null)
                meshRaiz = GetComponent<MeshRenderer>();
            if (meshRaiz != null && mat != null)
                meshRaiz.material = mat;
        }
        BarraVida3D.GarantirBarraNoObjeto(gameObject);
    }

    private void AplicarMaterialNoModelo(Material mat)
    {
        if (mat == null || modeloInimigo == null) return;
        foreach (MeshRenderer mr in modeloInimigo.GetComponentsInChildren<MeshRenderer>())
        {
            if (mr != null)
                mr.material = mat;
        }
    }

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.JogoEstaAtivo()) return;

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
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 12f);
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
        LiderController liderJog = FindFirstObjectByType<LiderController>();
        float distLiderJog = (liderJog != null)
            ? Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(liderJog.transform.position.x, liderJog.transform.position.z))
            : 999f;

        if (liderJog != null && liderJog.estaVoando && distLiderJog <= 13f)
        {
            estaVoando = true;
            Vector3 dirJog = (liderJog.transform.position - transform.position);
            dirJog.y = 0f;
            if (dirJog.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirJog.normalized), Time.deltaTime * 10f);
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
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 10f);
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
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirTiro.normalized), Time.deltaTime * 12f);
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
        float alvoY = estaVoando ? alturaVoo : alturaChao;
        Vector3 pos = transform.position;
        pos.y = Mathf.Lerp(pos.y, alvoY, Time.deltaTime * 10f);
        pos.x = Mathf.Clamp(pos.x, -29f, 29f);
        pos.z = Mathf.Clamp(pos.z, -19f, 19f);
        transform.position = pos;
    }

    private Transform BuscarUnidadeTerrestrePerto(float raio)
    {
        Transform maisPerto = null;
        float menorDist = raio;

        foreach (GuardaNeutro g in FindObjectsByType<GuardaNeutro>(FindObjectsSortMode.None))
        {
            if (g == null) continue;
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(g.transform.position.x, g.transform.position.z));
            if (d < menorDist)
            {
                menorDist = d;
                maisPerto = g.transform;
            }
        }

        if (maisPerto != null) return maisPerto;

        foreach (TropaController t in FindObjectsByType<TropaController>(FindObjectsSortMode.None))
        {
            if (t == null || t.dono != BaseController.Dono.Jogador || t.sendoCarregada) continue;
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(t.transform.position.x, t.transform.position.z));
            if (d < menorDist)
            {
                menorDist = d;
                maisPerto = t.transform;
            }
        }

        return maisPerto;
    }

    private void Disparar(Vector3 dirPlana, bool aereo)
    {
        if (dirPlana.sqrMagnitude < 0.01f) dirPlana = transform.forward;
        float alturaTiro = aereo ? alturaVoo : 0.8f;
        Vector3 origem = new Vector3(transform.position.x, alturaTiro, transform.position.z) + dirPlana * 1.1f;

        GameObject esfera = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(esfera.GetComponent<Collider>());
        esfera.transform.position = origem;
        esfera.transform.localScale = Vector3.one * 0.35f;

        Projetil p = esfera.AddComponent<Projetil>();
        p.Lancar(dirPlana, danoTiro, BaseController.Dono.Inimigo, new Color(1f, 0.25f, 0.2f));
        p.tiroAereo = aereo;
    }

    public void ReceberDano(float quantia)
    {
        vidaAtual -= quantia;
        if (vidaAtual <= 0f)
        {
            vidaAtual = vidaMaxima;
            recuandoParaCurar = false;
            estaVoando = true;
            transform.position = new Vector3(22f, alturaVoo, 0f);
            OndaVisual.CriarOnda(transform.position, Color.red, 8f, 0.5f);
        }
    }
}