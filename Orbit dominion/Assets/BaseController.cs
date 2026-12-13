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
    private GameObject visualCasinha;       // FBX plugado ou casinha por código
    private bool visualCasinhaEhModelo = false;
    private Vector3 escalaVisualCasinhaBase = Vector3.one;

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
        // Fumaça contínua quando a base está quase caindo (< 30% de vida).
        EfeitosOrbit.GarantirFumacaDano(gameObject,
            () => vidaMaxima > 0f ? vidaAtual / vidaMaxima : 1f,
            new Vector3(0f, ehBaseCentral ? 3.4f : 2.6f, 0f),
            ehBaseCentral ? 1.7f : 1.25f);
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
            // Visual de tropa (Soldado/Atirador alternados) na cor neutra.
            gn.tipoVisual = (i % 2 == 0) ? 0 : 1;
            gn.corFaccao = new Color(1f, 0.85f, 0.1f);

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
            tc.tipoTropa = dados.id;
        }

        Color corAlvo = (dono == Dono.Jogador && matJogador != null)
            ? matJogador.color : new Color(0.92f, 0.15f, 0.15f);
        tc.corFaccao = corAlvo;

        bool nasceuDePrefabDoInspector = dados != null && prefabsSoldados3D != null &&
            dados.id >= 0 && dados.id < prefabsSoldados3D.Length &&
            prefabsSoldados3D[dados.id] != null;
        tc.visualExterno = nasceuDePrefabDoInspector;

        if (nasceuDePrefabDoInspector)
        {
            // Prefab do Inspector: respeita o modelo/textura dele, só com um
            // tingimento suave da facção (antes trocava o material inteiro).
            ModeloOrbit.Tingir(obj, corAlvo, 0.35f);
        }
        // Sem prefab do Inspector, o Start da tropa monta o visual próprio
        // do tipo (FBX de Resources ou forma composta) já na cor da facção.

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
        EfeitosOrbit.Faiscas(origem + dir * 0.8f, corRaio, ehBaseCentral ? 10 : 7);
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
                EfeitosOrbit.ExplosaoGrande(transform.position + Vector3.up * 1.5f);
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
                // Explosão da tomada + anel de captura na cor do novo dono.
                EfeitosOrbit.Explosao(transform.position + Vector3.up * 1.2f, 1.7f, corOnda);
                EfeitosOrbit.AnelCaptura(transform.position, corOnda, 7.5f);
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
            EfeitosOrbit.AnelCaptura(transform.position, Color.yellow, 6f);
            OndaVisual.CriarOnda(transform.position, Color.yellow, 7f, 0.4f);
        }
    }

    // Visual da base, nesta ordem de prioridade:
    // 1) FBX do Edlu em Assets/Resources/Modelos3D/ (Base_Central.fbx para
    //    a base central, Base_Casinha.fbx para os postos), alinhado sozinho;
    // 2) Bunker já montado na cena (FactionColorChanger);
    // 3) prefabModeloVisualBunker ligado no Inspector;
    // 4) casinha composta por código (fallback bonito, nunca invisível).
    public void GarantirVisualBunker3D()
    {
        if (visualBunkerInstanciado)
        {
            // Base clonada (portal do modo Onda): as referências copiadas
            // apontam para o visual da base original. Reaponta para o
            // visual que veio junto no clone.
            if (visualCasinha != null && !visualCasinha.transform.IsChildOf(transform))
            {
                visualCasinha = null;
                string[] nomesVisuais =
                {
                    "Visual_Casinha_Padrao", "Modelo_Base_Casinha",
                    "Modelo_Base_Central", "Visual_BunkerBase3"
                };
                foreach (string nomeVisual in nomesVisuais)
                {
                    Transform encontrado = transform.Find(nomeVisual);
                    if (encontrado != null)
                    {
                        visualCasinha = encontrado.gameObject;
                        escalaVisualCasinhaBase = encontrado.localScale;
                        break;
                    }
                }
                colorChangerBunker = GetComponentInChildren<FactionColorChanger>(true);
            }
            return;
        }

        colorChangerBunker = GetComponentInChildren<FactionColorChanger>(true);

        // Prioridade nova (12/12/2026): o FBX do Edlu em Resources/Modelos3D/
        // vem antes do bunker antigo da cena e do prefab do Inspector.
        // Sem o arquivo, cai na ordem antiga (bunker, prefab, casinha).
        MeshRenderer mrRaizBase = GetComponent<MeshRenderer>();
        if (mrRaizBase != null) mrRaizBase.enabled = false;

        string caminhoModelo = ehBaseCentral
            ? "Modelos3D/Base_Central" : "Modelos3D/Base_Casinha";
        GameObject modelo = ModeloOrbit.Plugar(transform, caminhoModelo,
            new ModeloOrbit.Opcoes
            {
                nomeSuporte = ehBaseCentral ? "Modelo_Base_Central" : "Modelo_Base_Casinha",
                tamanhoAlvo = ehBaseCentral ? 6.0f : 4.5f,
                usarAltura = true,
                ancoragem = ModeloOrbit.Ancoragem.Base,
                giroYGraus = ehBaseCentral
                    ? ModeloOrbit.AjusteGiro.BaseCentral
                    : ModeloOrbit.AjusteGiro.Casinha,
                // A raiz da base fica 0,5 m acima do solo.
                deslocamentoY = -0.5f
            });

        if (modelo != null)
        {
            // Esconde o bunker antigo montado na cena, se houver.
            if (colorChangerBunker != null)
            {
                colorChangerBunker.gameObject.SetActive(false);
                colorChangerBunker = null;
            }
            visualCasinha = modelo;
            visualCasinhaEhModelo = true;
            escalaVisualCasinhaBase = modelo.transform.localScale;
            CriarAnelFaccaoChao();
        }
        else if (colorChangerBunker != null)
        {
            CriarAnelFaccaoChao();
        }
        else if (prefabModeloVisualBunker != null)
        {
            Quaternion rotBunker = Quaternion.Euler(rotacaoVisualBunker);
            GameObject visual = Instantiate(prefabModeloVisualBunker, transform.position, rotBunker);
            visual.name = "Visual_BunkerBase3";

            float esc = ehBaseCentral ? escalaVisualBaseCentral : escalaVisualPosto;
            visual.transform.localScale = Vector3.one * esc;

            visual.transform.SetParent(transform, true);
            visual.transform.localPosition = new Vector3(0f, alturaVisualBunker, 0f);

            foreach (Collider col in visual.GetComponentsInChildren<Collider>())
                Destroy(col);

            visualCasinha = visual;
            escalaVisualCasinhaBase = visual.transform.localScale;
            colorChangerBunker = visual.GetComponentInChildren<FactionColorChanger>(true);
            CriarAnelFaccaoChao();
        }
        else
        {
            CriarCasinhaPadrao();
            CriarAnelFaccaoChao();
        }

        visualBunkerInstanciado = true;
    }

    // Anel colorido no chão sob a base: mostra o dono de longe.
    private void CriarAnelFaccaoChao()
    {
        if (transform.Find("Faccao_AnelChao") != null) return;
        float raio = ehBaseCentral ? 3.4f : 2.7f;
        GameObject anel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        anel.name = "Faccao_AnelChao";
        Destroy(anel.GetComponent<Collider>());
        anel.transform.SetParent(transform, false);

        // Alinhado ao mundo: a raiz da base está girada 90 graus e com
        // escala 10x10x4 na cena. Filho comum virava um disco translúcido
        // gigante (a "luz grande" do teste). Aqui o anel fica plano no
        // chão, com o tamanho certo, logo abaixo da base (raiz a 0,5 m
        // do solo).
        anel.transform.rotation = Quaternion.identity;
        anel.transform.position = transform.position + Vector3.down * 0.44f;
        Vector3 compensacao = ModeloOrbit.EscalaLocalParaMundo(
            transform, Quaternion.identity, 1f);
        anel.transform.localScale = new Vector3(
            raio * 2f * compensacao.x,
            0.10f * compensacao.y,
            raio * 2f * compensacao.z);

        MeshRenderer mr = anel.GetComponent<MeshRenderer>();
        mr.sharedMaterial = ModeloOrbit.MaterialTransparente(
            new Color(1f, 0.85f, 0.1f, 0.22f));
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    // Casinha composta por código: paredes, telhado piramidal na cor da
    // facção, torre com bandeira, porta, janelas acesas e chaminé.
    // Peças com nome "Faccao_" mudam de cor ao trocar de dono.
    private void CriarCasinhaPadrao()
    {
        float escala = ehBaseCentral ? 1.18f : 0.92f;
        GameObject casinha = new GameObject("Visual_Casinha_Padrao");
        casinha.transform.SetParent(transform, false);
        // Alinhada ao mundo (a raiz da base está girada/escalada na cena):
        // em pé, pés no chão (raiz a 0,5 m do solo), sem deformar.
        casinha.transform.rotation = Quaternion.identity;
        casinha.transform.position = transform.position + Vector3.down * 0.5f;
        casinha.transform.localScale = ModeloOrbit.EscalaLocalParaMundo(
            transform, Quaternion.identity, escala);
        visualCasinha = casinha;
        visualCasinhaEhModelo = false;
        escalaVisualCasinhaBase = casinha.transform.localScale;

        Transform t = casinha.transform;
        Color parede = new Color(0.88f, 0.82f, 0.70f);
        Color madeira = new Color(0.42f, 0.28f, 0.16f);
        Color pedra = new Color(0.52f, 0.52f, 0.55f);
        Color janela = new Color(1f, 0.82f, 0.40f);

        ModeloOrbit.Parte(t, "Fundacao", PrimitiveType.Cylinder,
            new Vector3(0f, 0.12f, 0f), new Vector3(4.3f, 0.12f, 4.3f), pedra);
        ModeloOrbit.Parte(t, "Parede", PrimitiveType.Cube,
            new Vector3(0f, 1.25f, 0f), new Vector3(3.4f, 2.3f, 3.4f), parede);
        ModeloOrbit.Parte(t, "Viga_Esq", PrimitiveType.Cube,
            new Vector3(-1.72f, 1.25f, 1.72f), new Vector3(0.18f, 2.3f, 0.18f), madeira);
        ModeloOrbit.Parte(t, "Viga_Dir", PrimitiveType.Cube,
            new Vector3(1.72f, 1.25f, 1.72f), new Vector3(0.18f, 2.3f, 0.18f), madeira);
        ModeloOrbit.Parte(t, "Faccao_Faixa", PrimitiveType.Cube,
            new Vector3(0f, 2.18f, 1.72f), new Vector3(3.44f, 0.34f, 0.06f),
            new Color(1f, 0.85f, 0.1f));
        ModeloOrbit.PartePiramide(t, "Faccao_Telhado",
            new Vector3(0f, 3.05f, 0f), new Vector3(5.7f, 1.35f, 5.7f),
            Vector3.zero, new Color(1f, 0.85f, 0.1f));
        ModeloOrbit.Parte(t, "Porta", PrimitiveType.Cube,
            new Vector3(0f, 0.85f, 1.72f), new Vector3(0.95f, 1.7f, 0.08f), madeira);
        ModeloOrbit.Parte(t, "Macaneta", PrimitiveType.Sphere,
            new Vector3(0.32f, 0.85f, 1.80f), new Vector3(0.10f, 0.10f, 0.10f),
            new Color(0.85f, 0.70f, 0.25f), false, false);
        ModeloOrbit.Parte(t, "Janela_Esq", PrimitiveType.Cube,
            new Vector3(-1.05f, 1.55f, 1.72f), new Vector3(0.62f, 0.62f, 0.06f),
            janela, true, false);
        ModeloOrbit.Parte(t, "Janela_Dir", PrimitiveType.Cube,
            new Vector3(1.05f, 1.55f, 1.72f), new Vector3(0.62f, 0.62f, 0.06f),
            janela, true, false);
        ModeloOrbit.Parte(t, "Janela_Lateral", PrimitiveType.Cube,
            new Vector3(1.72f, 1.55f, 0f), new Vector3(0.06f, 0.62f, 0.62f),
            janela, true, false);
        ModeloOrbit.Parte(t, "Chamine", PrimitiveType.Cube,
            new Vector3(-1.15f, 3.35f, -0.85f), new Vector3(0.45f, 1.1f, 0.45f), pedra);

        // Torre central com bandeira da facção e luz de sinalização.
        ModeloOrbit.Parte(t, "Torre", PrimitiveType.Cylinder,
            new Vector3(0f, 3.85f, 0f), new Vector3(0.85f, 0.55f, 0.85f), parede);
        ModeloOrbit.ParteCone(t, "Faccao_TopoTorre",
            new Vector3(0f, 4.62f, 0f), new Vector3(1.25f, 0.75f, 1.25f),
            Vector3.zero, new Color(1f, 0.85f, 0.1f));
        ModeloOrbit.Parte(t, "Mastro", PrimitiveType.Cylinder,
            new Vector3(0f, 5.25f, 0f), new Vector3(0.05f, 0.42f, 0.05f),
            madeira, false, false);
        GameObject bandeira = ModeloOrbit.Parte(t, "Faccao_Bandeira",
            PrimitiveType.Cube, new Vector3(0.34f, 5.48f, 0f),
            new Vector3(0.68f, 0.36f, 0.04f), new Color(1f, 0.85f, 0.1f));
        bandeira.AddComponent<BandeiraBaseOrbit>();
        GameObject luzSinal = ModeloOrbit.Parte(t, "Luz_Sinalizacao",
            PrimitiveType.Sphere, new Vector3(0f, 5.72f, 0f),
            new Vector3(0.16f, 0.16f, 0.16f), new Color(1f, 0.85f, 0.35f),
            true, false);
        luzSinal.AddComponent<LuzSinalizacaoBaseOrbit>();
    }

    public void AtualizarStatusPorNivel()
    {
        GarantirVisualBunker3D();
        BarraVida3D.GarantirBarraNoObjeto(gameObject);

        Color corAlvo = new Color(1f, 0.85f, 0.1f);
        if (dono == Dono.Jogador)
            corAlvo = (matJogador != null) ? matJogador.color : new Color(0.12f, 0.55f, 1f);
        else if (dono == Dono.Inimigo)
            corAlvo = new Color(0.92f, 0.15f, 0.15f);

        // Base evoluída fica um pouco maior (só visual).
        if (visualCasinha != null)
        {
            float fatorNivel = 1f + (Mathf.Clamp(nivelBase, 1, 3) - 1) * 0.10f;
            visualCasinha.transform.localScale = escalaVisualCasinhaBase * fatorNivel;
        }

        // Anel do chão sempre na cor do dono atual.
        Transform anel = transform.Find("Faccao_AnelChao");
        if (anel != null)
        {
            MeshRenderer mrAnel = anel.GetComponent<MeshRenderer>();
            if (mrAnel != null)
                mrAnel.sharedMaterial = ModeloOrbit.MaterialTransparente(
                    new Color(corAlvo.r, corAlvo.g, corAlvo.b, 0.22f));
        }

        if (colorChangerBunker != null)
        {
            colorChangerBunker.SetFactionColor(corAlvo);
            return;
        }

        if (visualCasinhaEhModelo && visualCasinha != null)
        {
            // FBX do Edlu: tingimento suave, sem estragar a textura.
            ModeloOrbit.Tingir(visualCasinha, corAlvo, 0.22f);
            return;
        }

        // Casinha por código: só as peças "Faccao_" mudam de cor; parede,
        // porta e janelas mantêm as cores próprias.
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r == null) continue;
            if (!r.gameObject.name.StartsWith("Faccao_")) continue;
            if (r.gameObject.name == "Faccao_AnelChao") continue;
            r.material = ModeloOrbit.MaterialCor(corAlvo);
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
// Bandeira da casinha balançando no vento (só visual).
public class BandeiraBaseOrbit : MonoBehaviour
{
    private Vector3 escalaBase;
    private float fase;

    void Start()
    {
        escalaBase = transform.localScale;
        fase = Random.Range(0f, 6.28f);
    }

    void Update()
    {
        fase += Time.deltaTime * 5.5f;
        float onda = Mathf.Sin(fase) * 0.16f;
        transform.localRotation = Quaternion.Euler(0f, onda * 55f, onda * 18f);
        transform.localScale = new Vector3(
            escalaBase.x * (1f - Mathf.Abs(onda) * 0.35f),
            escalaBase.y, escalaBase.z);
    }
}

// Luz de sinalização no topo da torre: pisca devagar
// (com "reduzir clarões" ligado, fica acesa fraca e parada).
public class LuzSinalizacaoBaseOrbit : MonoBehaviour
{
    private MeshRenderer renderizador;
    private float fase;

    void Start()
    {
        renderizador = GetComponent<MeshRenderer>();
        fase = Random.Range(0f, 6.28f);
        OpcoesOrbit.GarantirCarregado();
    }

    void Update()
    {
        if (renderizador == null) return;
        float brilho;
        if (OpcoesOrbit.reduzirClaroes)
        {
            brilho = 0.55f;
        }
        else
        {
            fase += Time.deltaTime * 2.6f;
            brilho = 0.45f + 0.85f * (0.5f + 0.5f * Mathf.Sin(fase));
        }
        renderizador.sharedMaterial = ModeloOrbit.MaterialEmissivo(
            new Color(1f, 0.85f, 0.35f), brilho);
    }
}
