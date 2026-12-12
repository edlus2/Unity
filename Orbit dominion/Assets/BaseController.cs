using System.Collections.Generic;
using UnityEngine;

public class BaseController : MonoBehaviour
{
    public enum Dono { Neutro, Jogador, Inimigo }

    [Header("Identificação da Base")]
    public Dono dono = Dono.Neutro;
    public bool ehBaseCentral = false;
    public int nivelBase = 1;

    [Header("Vida e Regeneração")]
    public float vidaMaxima = 500f;
    public float vidaAtual = 500f;
    public float tempoSemDanoParaCurar = 10f;
    public float taxaCuraPorSegundo = 35f;
    private float cronometroSemDano = 0f;
    private float cronometroEfeitoCura = 0f;

    [Header("Cura do Líder na Base Central")]
    public float raioCuraLider = 5.5f;
    public float curaLiderPorSegundo = 45f;
    private float cronometroFeixeLider = 0f;

    [Header("Defesa Anti-Rush (Torre / Raio)")]
    public float alcanceTorre = 15f;
    public float cadenciaTorre = 1.1f;
    public float danoTorreBaseCentral = 45f;
    public float danoTorrePosto = 18f;
    private float cronometroTorre = 0f;

    [Header("Materiais")]
    public Material matJogador;
    public Material matInimigo;
    public Material matNeutro;

    [Header("Novo Modelo 3D da Base (Arraste o Prefab Bunker_Base3)")]
    public GameObject prefabModeloVisualBunker;
    public float escalaVisualBaseCentral = 55f;
    public float escalaVisualPosto = 38f;
    public Vector3 rotacaoVisualBunker = new Vector3(-90f, 0f, 0f);
    public float alturaVisualBunker = -0.5f;

    private FactionColorChanger colorChangerBunker;
    private bool visualBunkerInstanciado = false;

    [Header("Prefabs de Unidades e Defensores")]
    public GameObject prefabTropa;
    public GameObject[] prefabsSoldados3D = new GameObject[10];
    public GameObject prefabProjetil;
    public List<GuardaNeutro> defensoresVivos = new List<GuardaNeutro>();

    [Header("Fila de Construção na Base (1 Ativa + 4 em Espera = 5 Vagas)")]
    public const int MAX_FILA_ESPERA = 4;
    public const int MAX_TROPAS_PRONTAS = 5;
    public bool construindoTropa = false;
    public DadosTropaCatalogo tropaEmConstrucao;
    public float tempoConstrucaoRestante = 0f;
    public float tempoConstrucaoTotal = 1f;
    public List<DadosTropaCatalogo> filaEsperaConstrucao = new List<DadosTropaCatalogo>();
    public List<DadosTropaCatalogo> tropasProntasNaBase = new List<DadosTropaCatalogo>();

    private float cronometroSpawn = 0f;
    public float intervaloSpawn = 8f;

    void Start()
    {
        GarantirVisualBunker3D();
        AtualizarStatusPorNivel();
        BarraVida3D.GarantirBarraNoObjeto(gameObject);
    }

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.JogoEstaAtivo()) return;

        // 1. Regeneração da própria Base Central após 10 segundos sem sofrer dano
        if (ehBaseCentral && dono != Dono.Neutro && vidaAtual < vidaMaxima && vidaAtual > 0f)
        {
            cronometroSemDano += Time.deltaTime;
            if (cronometroSemDano >= tempoSemDanoParaCurar)
            {
                vidaAtual = Mathf.Min(vidaMaxima, vidaAtual + taxaCuraPorSegundo * Time.deltaTime);
                cronometroEfeitoCura += Time.deltaTime;
                if (cronometroEfeitoCura >= 1.2f)
                {
                    cronometroEfeitoCura = 0f;
                    OndaVisual.CriarOnda(transform.position + Vector3.up * 0.5f, Color.green, 5.5f, 0.35f);
                }
            }
        }

        // 2. Estação de Cura do Líder com luz verde
        if (ehBaseCentral && dono != Dono.Neutro)
        {
            CurarLiderEmCimaDaBase();
        }

        // 3. Processa construção atual e puxa automaticamente a próxima da fila de espera (até 5 espaços)
        if (dono == Dono.Jogador && ehBaseCentral)
        {
            if (construindoTropa && tropaEmConstrucao != null)
            {
                tempoConstrucaoRestante -= Time.deltaTime;
                if (tempoConstrucaoRestante <= 0f)
                {
                    if (tropasProntasNaBase.Count < MAX_TROPAS_PRONTAS)
                    {
                        tropasProntasNaBase.Add(tropaEmConstrucao);
                        OndaVisual.CriarOnda(transform.position + Vector3.up, Color.green, 5f, 0.45f);
                        construindoTropa = false;
                        tropaEmConstrucao = null;
                    }
                    else
                    {
                        tempoConstrucaoRestante = 0f;
                    }
                }
            }

            if (!construindoTropa && filaEsperaConstrucao.Count > 0 && tropasProntasNaBase.Count < MAX_TROPAS_PRONTAS)
            {
                DadosTropaCatalogo proxima = filaEsperaConstrucao[0];
                filaEsperaConstrucao.RemoveAt(0);
                IniciarProducaoImediata(proxima);
            }
        }

        // 4. Defesa automática da torre da base
        cronometroTorre += Time.deltaTime;
        if (dono != Dono.Neutro && cronometroTorre >= cadenciaTorre)
        {
            AtirarEmInimigoProximo();
        }

        // 5. Bloqueio de spawn automático no Modo Sobrevivência
        if (GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia)
            return;

        // 6. Spawn automático apenas nos modos Batalha Livre e Torre
        if (dono != Dono.Neutro)
        {
            cronometroSpawn += Time.deltaTime;
            if (cronometroSpawn >= intervaloSpawn)
            {
                cronometroSpawn = 0f;
                SpawnarUnidadePorTipo(0);
            }
        }
    }

    private void IniciarProducaoImediata(DadosTropaCatalogo dadosTropa)
    {
        tropaEmConstrucao = dadosTropa;
        tempoConstrucaoTotal = Mathf.Max(1f, dadosTropa.tempoConstrucao);
        tempoConstrucaoRestante = tempoConstrucaoTotal;
        construindoTropa = true;
    }

    public bool EncomendarConstrucaoTropa(DadosTropaCatalogo dadosTropa)
    {
        if (dadosTropa == null) return false;

        int emProducaoOuFila = (construindoTropa ? 1 : 0) + filaEsperaConstrucao.Count;
        int totalOcupado = emProducaoOuFila + tropasProntasNaBase.Count;

        if (emProducaoOuFila >= (1 + MAX_FILA_ESPERA)) return false;
        if (totalOcupado >= MAX_TROPAS_PRONTAS) return false;

        if (GameManager.Instance.recursosJogador < dadosTropa.custoEnergiaPartida)
            return false;

        GameManager.Instance.recursosJogador -= dadosTropa.custoEnergiaPartida;

        if (!construindoTropa)
            IniciarProducaoImediata(dadosTropa);
        else
            filaEsperaConstrucao.Add(dadosTropa);

        return true;
    }

    public TropaController RetirarTropaProntaDaBase()
    {
        if (tropasProntasNaBase.Count == 0) return null;

        DadosTropaCatalogo pronta = tropasProntasNaBase[0];
        tropasProntasNaBase.RemoveAt(0);

        GameObject obj = CriarObjetoTropa(pronta, transform.position + Vector3.up * 0.5f);
        if (obj == null) return null;

        TropaController tc = obj.GetComponent<TropaController>();
        if (tc != null && GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia)
            tc.ordemAtual = TropaController.OrdemTropa.Defender;

        return tc;
    }

    private void CurarLiderEmCimaDaBase()
    {
        cronometroFeixeLider += Time.deltaTime;

        if (dono == Dono.Jogador)
        {
            LiderController liderJog = FindFirstObjectByType<LiderController>();
            if (liderJog != null && !liderJog.estaMorto && liderJog.vidaAtual < liderJog.vidaMaxima)
            {
                float dist = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(liderJog.transform.position.x, liderJog.transform.position.z));
                if (dist <= raioCuraLider)
                {
                    liderJog.vidaAtual = Mathf.Min(liderJog.vidaMaxima, liderJog.vidaAtual + curaLiderPorSegundo * Time.deltaTime);
                    if (cronometroFeixeLider >= 0.18f)
                    {
                        cronometroFeixeLider = 0f;
                        FeixeCuraBase.Criar(transform.position + Vector3.up * 1.2f, liderJog.transform);
                    }
                }
            }
        }
        else if (dono == Dono.Inimigo)
        {
            InimigoIA liderIni = FindFirstObjectByType<InimigoIA>();
            if (liderIni != null && !liderIni.estaMorto && liderIni.gameObject.activeInHierarchy && liderIni.vidaAtual < liderIni.vidaMaxima)
            {
                float dist = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(liderIni.transform.position.x, liderIni.transform.position.z));
                if (dist <= raioCuraLider)
                {
                    liderIni.vidaAtual = Mathf.Min(liderIni.vidaMaxima, liderIni.vidaAtual + curaLiderPorSegundo * Time.deltaTime);
                    if (cronometroFeixeLider >= 0.18f)
                    {
                        cronometroFeixeLider = 0f;
                        FeixeCuraBase.Criar(transform.position + Vector3.up * 1.2f, liderIni.transform);
                    }
                }
            }
        }
    }

    public void CriarDefensoresNeutros(int quantidade = 4)
    {
        for (int i = defensoresVivos.Count - 1; i >= 0; i--)
        {
            if (defensoresVivos[i] != null)
                Destroy(defensoresVivos[i].gameObject);
        }
        defensoresVivos.Clear();

        if (dono != Dono.Neutro || ehBaseCentral) return;

        Vector3[] pontas = new Vector3[]
        {
            new Vector3(-2.6f, 0.5f,  2.6f),
            new Vector3( 2.6f, 0.5f,  2.6f),
            new Vector3(-2.6f, 0.5f, -2.6f),
            new Vector3( 2.6f, 0.5f, -2.6f)
        };

        int total = Mathf.Clamp(quantidade, 1, 4);
        for (int i = 0; i < total; i++)
        {
            Vector3 posGuarda = transform.position + pontas[i];
            posGuarda.y = MapaTerrenoOrbit.AlturaSolo(posGuarda) + 0.85f;

            GameObject objGuarda = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            objGuarda.name = "GuardaNeutro_" + gameObject.name + "_" + (i + 1);
            objGuarda.transform.position = posGuarda;
            objGuarda.transform.localScale = new Vector3(0.85f, 0.85f, 0.85f);

            MeshRenderer mr = objGuarda.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                if (matNeutro != null) mr.sharedMaterial = matNeutro;
                mr.material.color = new Color(1f, 0.85f, 0.1f);
            }

            GuardaNeutro gn = objGuarda.AddComponent<GuardaNeutro>();
            gn.vidaMaxima = 95f;
            gn.dano = 14f;
            gn.alcance = 8.5f;
            gn.baseOrigem = this;

            BarraVida3D.GarantirBarraNoObjeto(objGuarda);
            defensoresVivos.Add(gn);
        }
    }

    public void SpawnarUnidadePorTipo(int tipoIndex)
    {
        DadosTropaCatalogo dados = null;
        if (PerfilManager.Instance != null && tipoIndex >= 0 && tipoIndex < PerfilManager.Instance.catalogoTropas.Count)
            dados = PerfilManager.Instance.catalogoTropas[tipoIndex];

        Vector3 offset = new Vector3(Random.Range(-1.8f, 1.8f), 0.5f, Random.Range(-1.8f, 1.8f));
        CriarObjetoTropa(dados, transform.position + offset);
    }

    private GameObject CriarObjetoTropa(DadosTropaCatalogo dados, Vector3 posicaoSpawn)
    {
        GameObject obj = null;

        if (dados != null && prefabsSoldados3D != null && dados.id >= 0 && dados.id < prefabsSoldados3D.Length && prefabsSoldados3D[dados.id] != null)
        {
            obj = Instantiate(prefabsSoldados3D[dados.id], posicaoSpawn, Quaternion.identity);
        }
        else if (prefabTropa != null)
        {
            obj = Instantiate(prefabTropa, posicaoSpawn, Quaternion.identity);
        }
        else
        {
            TropaController modelo = FindFirstObjectByType<TropaController>();
            if (modelo != null)
                obj = Instantiate(modelo.gameObject, posicaoSpawn, Quaternion.identity);
            else
            {
                obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                obj.transform.position = posicaoSpawn;
                obj.AddComponent<TropaController>();
            }
        }

        if (obj == null) return null;

        TropaController tc = obj.GetComponent<TropaController>();
        if (tc == null) tc = obj.AddComponent<TropaController>();

        tc.dono = dono;
        if (dados != null)
        {
            tc.vidaMaxima = dados.vidaBase * (1f + (nivelBase - 1) * 0.15f);
            tc.vidaAtual = tc.vidaMaxima;
            tc.dano = dados.danoBase * (1f + (nivelBase - 1) * 0.15f);
            tc.velocidade = dados.velocidade;
            tc.alcanceAtaque = dados.alcance;
            tc.cadenciaAtaque = dados.cadencia;
            obj.transform.localScale = dados.escala;
        }

        Material matAlvo = (dono == Dono.Jogador) ? matJogador : matInimigo;
        Color corAlvo = (dono == Dono.Jogador && matJogador != null) ? matJogador.color : new Color(0.92f, 0.15f, 0.15f);

        foreach (Renderer r in obj.GetComponentsInChildren<Renderer>())
        {
            if (r == null || r.gameObject.name.Contains("BarraVida")) continue;
            if (matAlvo != null) r.sharedMaterial = matAlvo;
            r.material.color = corAlvo;
        }

        BarraVida3D.GarantirBarraNoObjeto(obj);
        return obj;
    }

    private void AtirarEmInimigoProximo()
    {
        float raioAtual = ehBaseCentral ? alcanceTorre : (alcanceTorre * 0.8f);
        float menorDist = raioAtual;
        Transform alvoAlvo = null;

        foreach (TropaController t in FindObjectsByType<TropaController>(FindObjectsSortMode.None))
        {
            if (t == null || t.dono == dono || t.sendoCarregada) continue;
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(t.transform.position.x, t.transform.position.z));
            if (d < menorDist)
            {
                menorDist = d;
                alvoAlvo = t.transform;
            }
        }

        if (alvoAlvo == null)
        {
            foreach (GuardaNeutro g in FindObjectsByType<GuardaNeutro>(FindObjectsSortMode.None))
            {
                if (g == null) continue;
                float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(g.transform.position.x, g.transform.position.z));
                if (d < menorDist)
                {
                    menorDist = d;
                    alvoAlvo = g.transform;
                }
            }
        }

        float danoDisparo = (ehBaseCentral ? danoTorreBaseCentral : danoTorrePosto) * nivelBase;
        Vector3 origem = transform.position + Vector3.up * 0.9f;

        if (alvoAlvo != null)
        {
            cronometroTorre = 0f;
            DispararRaioOuProjetil(origem, alvoAlvo.position, danoDisparo);
            return;
        }

        if (ehBaseCentral)
        {
            if (dono == Dono.Inimigo)
            {
                LiderController liderJog = FindFirstObjectByType<LiderController>();
                if (liderJog != null && !liderJog.estaVoando)
                {
                    float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(liderJog.transform.position.x, liderJog.transform.position.z));
                    if (d <= raioAtual)
                    {
                        cronometroTorre = 0f;
                        DispararRaioOuProjetil(origem, liderJog.transform.position, danoDisparo);
                    }
                }
            }
            else if (dono == Dono.Jogador)
            {
                InimigoIA liderIni = FindFirstObjectByType<InimigoIA>();
                if (liderIni != null && liderIni.gameObject.activeInHierarchy && liderIni.transform.position.y <= 2.5f)
                {
                    float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(liderIni.transform.position.x, liderIni.transform.position.z));
                    if (d <= raioAtual)
                    {
                        cronometroTorre = 0f;
                        DispararRaioOuProjetil(origem, liderIni.transform.position, danoDisparo);
                    }
                }
            }
        }
    }

    private void DispararRaioOuProjetil(Vector3 origem, Vector3 destino, float danoProj)
    {
        Vector3 dir = (new Vector3(destino.x, origem.y, destino.z) - origem).normalized;
        Color corRaio = (dono == Dono.Jogador && matJogador != null) ? matJogador.color : new Color(1f, 0.25f, 0.1f);

        OndaVisual.CriarOnda(origem, corRaio, ehBaseCentral ? 4.5f : 2.8f, 0.25f);
        SonsOrbit.Tocar(SonsOrbit.Som.TiroPesado, ehBaseCentral ? 0.35f : 0.22f);

        if (prefabProjetil != null)
        {
            GameObject proj = Instantiate(prefabProjetil, origem, Quaternion.LookRotation(dir));
            Projetil p = proj.GetComponent<Projetil>();
            if (p != null)
            {
                p.dono = dono;
                p.dano = danoProj;
                p.velocidade = 32f;
                p.direcao = dir;
                p.tiroAereo = false;
            }
        }
        else
        {
            GameObject esfera = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(esfera.GetComponent<Collider>());
            esfera.transform.position = origem;
            esfera.transform.localScale = Vector3.one * (ehBaseCentral ? 0.55f : 0.35f);
            MeshRenderer mr = esfera.GetComponent<MeshRenderer>();
            if (mr != null) mr.material.color = corRaio;

            Projetil p = esfera.AddComponent<Projetil>();
            p.dono = dono;
            p.dano = danoProj;
            p.velocidade = 32f;
            p.direcao = dir;
            p.tiroAereo = false;
        }
    }

    public void ReceberDano(float quantia, Dono atacante)
    {
        if (atacante == dono) return;

        cronometroSemDano = 0f;

        // Alerta "base sob ataque" (banner + minimapa + seta na borda).
        if (dono == Dono.Jogador && GameManager.Instance != null)
            GameManager.Instance.RegistrarBaseSobAtaque(this);

        vidaAtual -= quantia;
        if (vidaAtual <= 0f)
        {
            if (ehBaseCentral)
            {
                vidaAtual = 0f;
                SonsOrbit.Tocar(SonsOrbit.Som.ExplosaoGrande, 1f);
                CameraIsometrica.Tremer(0.6f);
                GameManager.Instance.BaseCentralDestruida(dono);
            }
            else
            {
                bool eraDoJogador = dono == Dono.Jogador;
                dono = atacante;
                vidaAtual = vidaMaxima;
                AtualizarStatusPorNivel();
                Color corOnda = (atacante == Dono.Neutro) ? new Color(1f, 0.85f, 0.1f)
                              : (atacante == Dono.Jogador && matJogador != null) ? matJogador.color
                              : new Color(0.92f, 0.15f, 0.15f);
                OndaVisual.CriarOnda(transform.position, corOnda, 8f, 0.5f);

                if (atacante == Dono.Jogador)
                {
                    // Dominou uma casinha!
                    SonsOrbit.Tocar(SonsOrbit.Som.Captura, 0.9f);
                    ProgressoOrbit.RegistrarCapturaCasinha();
                }
                else if (eraDoJogador)
                {
                    SonsOrbit.Tocar(SonsOrbit.Som.Alerta, 0.9f);
                    CameraIsometrica.Tremer(0.3f);
                }
                else
                {
                    SonsOrbit.Tocar(SonsOrbit.Som.Explosao, 0.5f);
                }
            }
        }
    }

    public void EvoluirBase()
    {
        if (nivelBase >= 3) return;
        int custoUpgrade = 150 * nivelBase;
        if (GameManager.Instance.recursosJogador >= custoUpgrade)
        {
            GameManager.Instance.recursosJogador -= custoUpgrade;
            nivelBase++;
            vidaMaxima += 400f;
            vidaAtual = vidaMaxima;
            AtualizarStatusPorNivel();
            SonsOrbit.Tocar(SonsOrbit.Som.Compra, 0.8f);
            OndaVisual.CriarOnda(transform.position, Color.yellow, 7f, 0.4f);
        }
    }

    public void GarantirVisualBunker3D()
    {
        if (visualBunkerInstanciado) return;

        colorChangerBunker = GetComponentInChildren<FactionColorChanger>(true);

        if (colorChangerBunker != null)
        {
            // A malha antiga da raiz apontava para um modelo que não está mais
            // no projeto: com o bunker presente, ela fica sempre escondida.
            MeshRenderer mrRaiz = GetComponent<MeshRenderer>();
            if (mrRaiz != null) mrRaiz.enabled = false;
        }
        else if (prefabModeloVisualBunker != null)
        {
            MeshRenderer mrAntigo = GetComponent<MeshRenderer>();
            if (mrAntigo != null) mrAntigo.enabled = false;

            // Instancia aplicando a rotação configurada no Inspector para ficar em pé
            Quaternion rotBunker = Quaternion.Euler(rotacaoVisualBunker);
            GameObject visual = Instantiate(prefabModeloVisualBunker, transform.position, rotBunker);
            visual.name = "Visual_BunkerBase3";

            float esc = ehBaseCentral ? escalaVisualBaseCentral : escalaVisualPosto;
            visual.transform.localScale = Vector3.one * esc;

            visual.transform.SetParent(transform, true);
            visual.transform.localPosition = new Vector3(0f, alturaVisualBunker, 0f);

            foreach (Collider col in visual.GetComponentsInChildren<Collider>())
                Destroy(col);

            colorChangerBunker = visual.GetComponentInChildren<FactionColorChanger>(true);
        }
        else
        {
            // Sem prefab de bunker ligado: casinha padrão feita por código,
            // para a base nunca ficar invisível/quebrada.
            MeshRenderer mrAntigo = GetComponent<MeshRenderer>();
            if (mrAntigo != null) mrAntigo.enabled = false;
            CriarCasinhaPadrao();
        }

        visualBunkerInstanciado = true;
    }

    private void CriarCasinhaPadrao()
    {
        float escala = ehBaseCentral ? 1.35f : 1f;
        GameObject casinha = new GameObject("Visual_Casinha_Padrao");
        casinha.transform.SetParent(transform, false);
        casinha.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        casinha.transform.localScale = Vector3.one * escala;

        CriarParteCasinha(casinha.transform, "Parede", PrimitiveType.Cube,
            new Vector3(0f, 1.1f, 0f), new Vector3(3.4f, 2.2f, 3.4f), Vector3.zero);
        CriarParteCasinha(casinha.transform, "Telhado", PrimitiveType.Cube,
            new Vector3(0f, 2.75f, 0f), new Vector3(2.9f, 0.55f, 2.9f), new Vector3(0f, 45f, 0f));
        CriarParteCasinha(casinha.transform, "Torre", PrimitiveType.Cylinder,
            new Vector3(0f, 3.6f, 0f), new Vector3(0.8f, 0.9f, 0.8f), Vector3.zero);
        CriarParteCasinha(casinha.transform, "Porta", PrimitiveType.Cube,
            new Vector3(0f, 0.8f, 1.72f), new Vector3(0.9f, 1.6f, 0.08f), Vector3.zero);
    }

    private void CriarParteCasinha(Transform pai, string nome, PrimitiveType tipo,
                                   Vector3 posicao, Vector3 escala, Vector3 rotacao)
    {
        GameObject parte = GameObject.CreatePrimitive(tipo);
        parte.name = nome;
        Destroy(parte.GetComponent<Collider>());
        parte.transform.SetParent(pai, false);
        parte.transform.localPosition = posicao;
        parte.transform.localScale = escala;
        parte.transform.localRotation = Quaternion.Euler(rotacao);
    }

    public void AtualizarStatusPorNivel()
    {
        GarantirVisualBunker3D();
        BarraVida3D.GarantirBarraNoObjeto(gameObject);

        Color corAlvo = new Color(1f, 0.85f, 0.1f);
        Material matAlvo = matNeutro;

        if (dono == Dono.Jogador)
        {
            matAlvo = matJogador;
            corAlvo = (matJogador != null) ? matJogador.color : new Color(0.12f, 0.55f, 1f);
        }
        else if (dono == Dono.Inimigo)
        {
            matAlvo = matInimigo;
            corAlvo = new Color(0.92f, 0.15f, 0.15f);
        }

        if (colorChangerBunker != null)
        {
            colorChangerBunker.SetFactionColor(corAlvo);
            return;
        }

        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r == null || r.gameObject.name.Contains("BarraVida")) continue;
            if (matAlvo != null) r.sharedMaterial = matAlvo;
            r.material.color = corAlvo;
        }
    }
}

public class FeixeCuraBase : MonoBehaviour
{
    private Transform alvoNave;
    private float velocidade = 18f;

    public static void Criar(Vector3 origemBase, Transform alvo)
    {
        if (alvo == null) return;
        GameObject esfera = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(esfera.GetComponent<Collider>());
        esfera.transform.position = origemBase + new Vector3(Random.Range(-0.9f, 0.9f), 0f, Random.Range(-0.9f, 0.9f));
        esfera.transform.localScale = Vector3.one * 0.34f;

        MeshRenderer mr = esfera.GetComponent<MeshRenderer>();
        if (mr != null)
            mr.material.color = new Color(0.15f, 1f, 0.35f);

        FeixeCuraBase feixe = esfera.AddComponent<FeixeCuraBase>();
        feixe.alvoNave = alvo;
    }

    void Update()
    {
        if (alvoNave == null)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = Vector3.MoveTowards(transform.position, alvoNave.position, velocidade * Time.deltaTime);
        if (Vector3.Distance(transform.position, alvoNave.position) <= 0.6f)
        {
            Destroy(gameObject);
        }
    }
}