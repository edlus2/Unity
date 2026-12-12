using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public enum Faccao { ETs, Zumbis }
    public enum ModoJogo { BatalhaLivre, CampanhaFases, Sobrevivencia }

    [System.Serializable]
    public class ConfiguracaoMapaIndividual
    {
        public string nomeMapa = "Mapa 1: Planície";

        [Header("Tamanho Exclusivo deste Mapa (Largura X, Comprimento Z)")]
        public Vector2 tamanhoMapa = new Vector2(180f, 126f);

        [Header("Terrain Esculpido Exclusivo deste Mapa (Opcional)")]
        [Tooltip("Arraste aqui o objeto Terrain esculpido na cena para este mapa")]
        public Terrain terrainExclusivo;

        [Header("Chão e Paredes (Textura / Material PBR — Usado se não houver Terrain)")]
        [Tooltip("Arraste aqui um Material com textura de areia, grama, lua, pântano ou lava")]
        public Material materialChao;
        [Tooltip("Quantas vezes a textura se repete no chão para não ficar esticada")]
        public Vector2 repeticaoTexturaChao = new Vector2(18f, 12f);
        public Color corTonalidadeChao = Color.white;
        public Material materialParedesLimite;

        [Header("Modelos 3D Exclusivos deste Mapa (Prefabs / FBX)")]
        public GameObject[] modelosExclusivos;
        public int quantidadeObjetos = 35;
        public Vector2 escalaMinMaxObjetos = new Vector2(0.9f, 1.4f);

        [Header("Cenário Manual Opcional (Grupo montado na cena para este mapa)")]
        [Tooltip("Se você quiser montar rochas/prédios na mão na cena dentro de um objeto vazio, arraste-o aqui")]
        public GameObject grupoCenarioManualNaCena;

        [Header("Iluminação e Clima do Mapa")]
        public Color corLuzDirecional = Color.white;
        public float intensidadeLuz = 1.1f;
        public bool ativarNeblina = false;
        public Color corNeblina = Color.gray;
    }

    public static ModoJogo modoSelecionado = ModoJogo.BatalhaLivre;
    public static int mapaBatalhaLivreAtual = 0;
    public static int dificuldadeAtual = 1;
    public static int faseCampanhaAtual = 1;
    public static int mapaSobrevivenciaAtual = 0;

    [Header("Nomes das Cenas Opcionais (Deixe vazio para usar Gerador de Mapas 3D)")]
    public string[] cenasBatalhaLivre = new string[5];
    public string cenaMiniChefeCampanha = "";
    public string cenaChefeCampanha = "";
    public string[] cenasSobrevivencia = new string[5];

    [Header("Dimensões Ativas do Mapa Atual (Atualizado automaticamente pelo mapa escolhido)")]
    public Vector2 tamanhoMundoMapa = new Vector2(180f, 126f);

    [Header("Configuração Individual dos 5 Mapas (Edite cada um separado!)")]
    public ConfiguracaoMapaIndividual[] configuracoesDos5Mapas = new ConfiguracaoMapaIndividual[5];

    [Header("Facções da Partida")]
    public Faccao faccaoJogador = Faccao.ETs;
    public Faccao faccaoInimigo = Faccao.Zumbis;

    [Header("Materiais das Facções")]
    public Material matETs;
    public Material matZumbis;
    public Material matNeutro;

    [Header("Telas e Textos (UI Antiga - Desativada)")]
    public GameObject painelMenuInicial;
    public GameObject painelFimDeJogo;
    public Text textoResultado;
    public Text textoRecursos;

    [Header("Economia da Partida")]
    public int recursosJogador = 150;
    public int recursosInimigo = 150;
    private float cronometroRenda = 0f;

    [Header("Modo Sobrevivência (Preparo Antes de Cada Onda)")]
    public int ondaAtual = 0;
    public int totalOndasSobrevivencia = 10;
    public bool emFaseDePreparo = false;
    public float tempoPreparoInicial = 25f;
    public float tempoPreparoEntreOndas = 15f;
    public float tempoPreparoRestante = 25f;

    [Header("Bases do Mapa")]
    public BaseController[] todasAsBases;
    private List<BaseController> basesOriginaisDaCena = new List<BaseController>();
    private List<GameObject> elementosMapaGerado = new List<GameObject>();
    private GameObject chaoPlaneOriginal;

    private bool jogoEmAndamento = false;
    private bool partidaFinalizada = false;
    private string mensagemFinal = "";

    void Awake()
    {
        Instance = this;
        if (todasAsBases != null)
            basesOriginaisDaCena = new List<BaseController>(todasAsBases);

        chaoPlaneOriginal = GameObject.Find("Plane");
        GarantirConfiguracoesDos5Mapas();
    }

    private void GarantirConfiguracoesDos5Mapas()
    {
        string[] nomesPadrao = {
            "Mapa 1: Planície",
            "Mapa 2: Deserto",
            "Mapa 3: Base Lunar",
            "Mapa 4: Pântano",
            "Mapa 5: Cratera"
        };

        Color[] coresPadrao = {
            new Color(0.36f, 0.52f, 0.34f),
            new Color(0.78f, 0.62f, 0.36f),
            new Color(0.32f, 0.36f, 0.45f),
            new Color(0.28f, 0.34f, 0.24f),
            new Color(0.35f, 0.16f, 0.14f)
        };

        if (configuracoesDos5Mapas == null || configuracoesDos5Mapas.Length < 5)
            configuracoesDos5Mapas = new ConfiguracaoMapaIndividual[5];

        for (int i = 0; i < 5; i++)
        {
            if (configuracoesDos5Mapas[i] == null)
                configuracoesDos5Mapas[i] = new ConfiguracaoMapaIndividual();

            if (string.IsNullOrEmpty(configuracoesDos5Mapas[i].nomeMapa))
                configuracoesDos5Mapas[i].nomeMapa = nomesPadrao[i];

            if (configuracoesDos5Mapas[i].tamanhoMapa == Vector2.zero)
                configuracoesDos5Mapas[i].tamanhoMapa = new Vector2(180f, 126f);

            if (configuracoesDos5Mapas[i].materialChao == null && configuracoesDos5Mapas[i].corTonalidadeChao == Color.white)
                configuracoesDos5Mapas[i].corTonalidadeChao = coresPadrao[i];
        }
    }

    void Start()
    {
        Time.timeScale = 0f;
        jogoEmAndamento = false;
        partidaFinalizada = false;

        if (painelMenuInicial != null) painelMenuInicial.SetActive(false);
        if (painelFimDeJogo != null) painelFimDeJogo.SetActive(false);

        AtualizarVisualVitrineLider();
    }

    // Calcula a cor ativa do Personagem: se estiver com a Skin Padrão (id 0), usa a cor própria do Personagem; senão usa a cor da Skin
    public Color ObterCorAtivaDoJogador(DadosLider liderEq, DadosSkin skinEq)
    {
        if (skinEq != null && skinEq.id > 0)
            return skinEq.corSkin;

        Color[] coresDos10Personagens = new Color[]
        {
            new Color(0.15f, 0.85f, 0.25f), // 0: ET Verde
            new Color(0.58f, 0.20f, 0.88f), // 1: Zumbi Roxo
            new Color(0.15f, 0.55f, 0.98f), // 2: Ciborgue Azul
            new Color(0.95f, 0.45f, 0.10f), // 3: Mutante Laranja
            new Color(0.10f, 0.85f, 0.85f), // 4: Comandante Ciano
            new Color(0.92f, 0.80f, 0.15f), // 5: Imperador Dourado
            new Color(0.90f, 0.22f, 0.65f), // 6: Psíquico Magenta
            new Color(0.45f, 0.95f, 0.30f), // 7: Tóxico Lima
            new Color(0.75f, 0.82f, 0.90f), // 8: Espectro Prata
            new Color(0.85f, 0.18f, 0.32f)  // 9: Senhor Carmesim
        };

        int idx = (liderEq != null) ? Mathf.Clamp(liderEq.id, 0, coresDos10Personagens.Length - 1) : 0;
        return coresDos10Personagens[idx];
    }

    public void AtualizarVisualVitrineLider()
    {
        if (PerfilManager.Instance == null) return;
        DadosLider liderEq = PerfilManager.Instance.ObterLiderEquipado();
        DadosSkin skinEq = PerfilManager.Instance.ObterSkinEquipada();
        Color corJogador = ObterCorAtivaDoJogador(liderEq, skinEq);

        if (matETs != null) matETs.color = corJogador;
        if (matZumbis != null) matZumbis.color = new Color(0.92f, 0.15f, 0.15f); // Inimigo sempre Vermelho
        if (matNeutro != null) matNeutro.color = new Color(1f, 0.85f, 0.1f);    // Neutro sempre Amarelo

        LiderController liderJog = FindFirstObjectByType<LiderController>();
        if (liderJog != null)
            liderJog.AplicarDadosDoPerfil(liderEq, skinEq, matETs);

        if (todasAsBases != null)
        {
            foreach (BaseController b in todasAsBases)
            {
                if (b == null) continue;
                b.matJogador = matETs;
                b.matInimigo = matZumbis;
                b.matNeutro = matNeutro;
                b.AtualizarStatusPorNivel();
            }
        }
    }

    void Update()
    {
        if (!jogoEmAndamento) return;

        if (modoSelecionado == ModoJogo.Sobrevivencia)
        {
            if (emFaseDePreparo)
            {
                tempoPreparoRestante -= Time.deltaTime;

                if (tempoPreparoRestante <= 0f || Input.GetKeyDown(KeyCode.Return))
                {
                    emFaseDePreparo = false;
                    ondaAtual++;
                    LancarOndaSobrevivencia();
                }
                return;
            }

            cronometroRenda += Time.deltaTime;
            if (cronometroRenda >= 1f)
            {
                cronometroRenda = 0f;
                recursosJogador += 14;
            }

            int inimigosVivos = ContarInimigosVivosNaArena();
            if (inimigosVivos == 0)
            {
                if (ondaAtual >= totalOndasSobrevivencia)
                {
                    VencerSobrevivenciaCompleta();
                    return;
                }
                else
                {
                    int bonusOnda = 100 + ondaAtual * 30;
                    recursosJogador += bonusOnda;
                    emFaseDePreparo = true;
                    tempoPreparoRestante = tempoPreparoEntreOndas;
                    OndaVisual.CriarOnda(Vector3.zero, Color.green, 14f, 0.5f);
                }
            }
            return;
        }

        cronometroRenda += Time.deltaTime;
        if (cronometroRenda >= 1f)
        {
            cronometroRenda = 0f;
            GerarRendaDasBases();
        }
    }

    // Executa DEPOIS do movimento das tropas e guardas para que todos subam e desçam os morros sem atravessar o chão
    // Executa DEPOIS do movimento das tropas, guardas e líderes para que todos acompanhem o relevo do Terrain
    void LateUpdate()
    {
        if (!jogoEmAndamento) return;

        Terrain terrenoAtual = Terrain.activeTerrain;
        if (terrenoAtual == null || !terrenoAtual.gameObject.activeInHierarchy)
            terrenoAtual = FindFirstObjectByType<Terrain>();

        if (terrenoAtual == null) return;

        float baseTerrainY = terrenoAtual.transform.position.y;

        // 1. Tropas no solo
        foreach (TropaController t in FindObjectsByType<TropaController>(FindObjectsSortMode.None))
        {
            if (t == null || t.sendoCarregada) continue;
            float ySolo = terrenoAtual.SampleHeight(t.transform.position) + baseTerrainY;
            Vector3 p = t.transform.position;
            p.y = ySolo + 0.5f;
            t.transform.position = p;
        }

        // 2. Guardas neutros no solo
        foreach (GuardaNeutro g in FindObjectsByType<GuardaNeutro>(FindObjectsSortMode.None))
        {
            if (g == null) continue;
            float ySolo = terrenoAtual.SampleHeight(g.transform.position) + baseTerrainY;
            Vector3 p = g.transform.position;
            p.y = ySolo + 0.5f;
            g.transform.position = p;
        }

        // 3. Nave / Líder do Jogador (altura instantânea acima do morro, sem atraso de Lerp)
        LiderController liderJog = FindFirstObjectByType<LiderController>();
        if (liderJog != null && liderJog.gameObject.activeInHierarchy)
        {
            float ySolo = terrenoAtual.SampleHeight(liderJog.transform.position) + baseTerrainY;
            Vector3 p = liderJog.transform.position;
            p.y = liderJog.estaVoando ? (ySolo + liderJog.alturaVoo) : (ySolo + 0.85f);
            liderJog.transform.position = p;
        }

        // 4. Nave / Líder Inimigo (compara a altura relativa ao chão local, e não ao Y=0)
        InimigoIA liderIni = FindFirstObjectByType<InimigoIA>();
        if (liderIni != null && liderIni.gameObject.activeInHierarchy)
        {
            float ySolo = terrenoAtual.SampleHeight(liderIni.transform.position) + baseTerrainY;
            Vector3 p = liderIni.transform.position;
            bool estaVoandoIni = (p.y - ySolo) > 1.8f;
            p.y = estaVoandoIni ? (ySolo + liderIni.alturaVoo) : (ySolo + 0.85f);
            liderIni.transform.position = p;
        }

        // 5. Projéteis terrestres
        foreach (Projetil proj in FindObjectsByType<Projetil>(FindObjectsSortMode.None))
        {
            if (proj == null || proj.tiroAereo) continue;
            float ySolo = terrenoAtual.SampleHeight(proj.transform.position) + baseTerrainY;
            Vector3 p = proj.transform.position;
            if (p.y < ySolo + 0.6f)
            {
                p.y = ySolo + 0.6f;
                proj.transform.position = p;
            }
        }
    }

    private int ContarInimigosVivosNaArena()
    {
        int vivos = 0;
        foreach (TropaController t in FindObjectsByType<TropaController>(FindObjectsSortMode.None))
        {
            if (t != null && t.dono == BaseController.Dono.Inimigo) vivos++;
        }
        return vivos;
    }

    public string ObterTituloModoAtual()
    {
        string[] nomesDif = { "Fácil", "Normal", "Avançado" };
        if (modoSelecionado == ModoJogo.CampanhaFases)
        {
            string tagChefe = (faseCampanhaAtual == 5) ? " [MINI-CHEFE]" : (faseCampanhaAtual == 10 ? " [CHEFE FINAL]" : "");
            return "TORRE (" + nomesDif[dificuldadeAtual] + ") — FASE " + faseCampanhaAtual + "/10" + tagChefe;
        }
        if (modoSelecionado == ModoJogo.Sobrevivencia)
        {
            if (emFaseDePreparo)
            {
                int segPrep = Mathf.CeilToInt(tempoPreparoRestante);
                int proxOnda = ondaAtual + 1;
                return "PREPARO ONDA " + proxOnda + "/" + totalOndasSobrevivencia + " (" + segPrep + "s) — POSICIONE SEUS SOLDADOS! [Enter: Iniciar Já]";
            }
            int vivos = ContarInimigosVivosNaArena();
            return "SOBREVIVÊNCIA (Mapa " + (mapaSobrevivenciaAtual + 1) + ") — ONDA " + ondaAtual + "/" + totalOndasSobrevivencia + " (Inimigos: " + vivos + ")";
        }
        return "BATALHA LIVRE — Mapa " + (mapaBatalhaLivreAtual + 1) + " (" + nomesDif[dificuldadeAtual] + ")";
    }

    public void IniciarModoBatalhaLivre(int mapaIndex, int dificuldade)
    {
        modoSelecionado = ModoJogo.BatalhaLivre;
        mapaBatalhaLivreAtual = mapaIndex;
        dificuldadeAtual = dificuldade;

        if (cenasBatalhaLivre != null && mapaIndex < cenasBatalhaLivre.Length && !string.IsNullOrEmpty(cenasBatalhaLivre[mapaIndex]))
        {
            SceneManager.LoadScene(cenasBatalhaLivre[mapaIndex]);
            return;
        }
        IniciarPartidaComPerfil();
    }

    public void IniciarModoCampanha(int nivelDificuldade, int fase)
    {
        modoSelecionado = ModoJogo.CampanhaFases;
        dificuldadeAtual = nivelDificuldade;
        faseCampanhaAtual = fase;

        if (fase == 5 && !string.IsNullOrEmpty(cenaMiniChefeCampanha))
        {
            SceneManager.LoadScene(cenaMiniChefeCampanha);
            return;
        }
        if (fase == 10 && !string.IsNullOrEmpty(cenaChefeCampanha))
        {
            SceneManager.LoadScene(cenaChefeCampanha);
            return;
        }
        IniciarPartidaComPerfil();
    }

    public void IniciarModoSobrevivencia(int mapaIndex)
    {
        modoSelecionado = ModoJogo.Sobrevivencia;
        mapaSobrevivenciaAtual = mapaIndex;
        ondaAtual = 0;
        emFaseDePreparo = true;
        tempoPreparoRestante = tempoPreparoInicial;

        if (cenasSobrevivencia != null && mapaIndex < cenasSobrevivencia.Length && !string.IsNullOrEmpty(cenasSobrevivencia[mapaIndex]))
        {
            SceneManager.LoadScene(cenasSobrevivencia[mapaIndex]);
            return;
        }
        IniciarPartidaComPerfil();
    }

    private void IniciarPartidaComPerfil()
    {
        LimparUnidadesEProjeteisDaArena();

        recursosJogador = (modoSelecionado == ModoJogo.Sobrevivencia) ? 450 : 160;
        recursosInimigo = 150;
        cronometroRenda = 0f;

        DadosLider liderEq = PerfilManager.Instance.ObterLiderEquipado();
        DadosSkin skinEq = PerfilManager.Instance.ObterSkinEquipada();
        Color corJogador = ObterCorAtivaDoJogador(liderEq, skinEq);

        faccaoJogador = (liderEq.faccaoTag == "Zumbi") ? Faccao.Zumbis : Faccao.ETs;
        faccaoInimigo = (faccaoJogador == Faccao.ETs) ? Faccao.Zumbis : Faccao.ETs;

        if (matETs != null) matETs.color = corJogador;
        if (matZumbis != null) matZumbis.color = new Color(0.92f, 0.15f, 0.15f);
        if (matNeutro != null) matNeutro.color = new Color(1f, 0.85f, 0.1f);

        Material matJog = matETs;
        Material matIni = matZumbis;

        ConfigurarMapaPorModo();

        foreach (BaseController b in todasAsBases)
        {
            if (b == null || !b.gameObject.activeInHierarchy) continue;
            b.matJogador = matJog;
            b.matInimigo = matIni;
            b.matNeutro = matNeutro;
            b.nivelBase = 1;
            b.construindoTropa = false;
            b.tropaEmConstrucao = null;
            b.tropasProntasNaBase.Clear();
            b.filaEsperaConstrucao.Clear();
            b.vidaAtual = b.vidaMaxima;
            b.AtualizarStatusPorNivel();

            if (b.dono == BaseController.Dono.Neutro && !b.ehBaseCentral)
            {
                b.CriarDefensoresNeutros(4);
            }
        }

        float distBaseSpawn = (tamanhoMundoMapa.x * 0.5f) * 0.72f;

        LiderController liderJog = FindFirstObjectByType<LiderController>();
        if (liderJog != null)
        {
            Vector3 posSpawnJog = (modoSelecionado == ModoJogo.Sobrevivencia)
                ? new Vector3(0f, liderJog.alturaVoo, 0f)
                : new Vector3(-distBaseSpawn, liderJog.alturaVoo, 0f);

            liderJog.transform.position = posSpawnJog;
            liderJog.transform.rotation = Quaternion.identity;
            liderJog.estaVoando = true;
            liderJog.tropasCarregadas.Clear();
            liderJog.AplicarDadosDoPerfil(liderEq, skinEq, matJog);
        }

        InimigoIA liderIni = FindFirstObjectByType<InimigoIA>();
        if (liderIni != null)
        {
            if (modoSelecionado == ModoJogo.Sobrevivencia)
            {
                liderIni.gameObject.SetActive(false);
            }
            else
            {
                liderIni.gameObject.SetActive(true);
                liderIni.transform.position = new Vector3(distBaseSpawn, liderIni.alturaVoo, 0f);
                liderIni.AplicarFaccao(faccaoInimigo, matIni);

                float multDif = 1f + dificuldadeAtual * 0.35f;
                if (modoSelecionado == ModoJogo.CampanhaFases)
                {
                    multDif += (faseCampanhaAtual - 1) * 0.1f;
                    if (faseCampanhaAtual == 5) multDif *= 1.35f;
                    if (faseCampanhaAtual == 10) multDif *= 1.75f;
                }
                liderIni.vidaMaxima = 280f * multDif;
                liderIni.vidaAtual = liderIni.vidaMaxima;
                recursosInimigo = Mathf.RoundToInt(140 * multDif);
            }
        }

        Time.timeScale = 1f;
        jogoEmAndamento = true;
        partidaFinalizada = false;
    }

    private void LimparUnidadesEProjeteisDaArena()
    {
        foreach (TropaController t in FindObjectsByType<TropaController>(FindObjectsSortMode.None))
            if (t != null) Destroy(t.gameObject);

        foreach (GuardaNeutro g in FindObjectsByType<GuardaNeutro>(FindObjectsSortMode.None))
            if (g != null) Destroy(g.gameObject);

        foreach (Projetil p in FindObjectsByType<Projetil>(FindObjectsSortMode.None))
            if (p != null) Destroy(p.gameObject);

        foreach (BaseController b in FindObjectsByType<BaseController>(FindObjectsSortMode.None))
        {
            if (b != null && (b.name.StartsWith("Posto_Extra_") || b.name.StartsWith("Portal_Invasao_")))
                Destroy(b.gameObject);
        }

        for (int i = elementosMapaGerado.Count - 1; i >= 0; i--)
        {
            if (elementosMapaGerado[i] != null)
                Destroy(elementosMapaGerado[i]);
        }
        elementosMapaGerado.Clear();
    }

    private void ConfigurarMapaPorModo()
    {
        GarantirConfiguracoesDos5Mapas();

        int temaMapa = (modoSelecionado == ModoJogo.BatalhaLivre) ? mapaBatalhaLivreAtual
                     : (modoSelecionado == ModoJogo.Sobrevivencia) ? mapaSobrevivenciaAtual
                     : (faseCampanhaAtual % 5);

        int idxMapa = Mathf.Clamp(temaMapa, 0, configuracoesDos5Mapas.Length - 1);
        ConfiguracaoMapaIndividual cfg = configuracoesDos5Mapas[idxMapa];

        // Aplica o tamanho individual deste mapa (usado também pelo Minimapa e IA!)
        tamanhoMundoMapa = (cfg.tamanhoMapa.x > 20f && cfg.tamanhoMapa.y > 20f)
            ? cfg.tamanhoMapa
            : new Vector2(180f, 126f);

        float metadeX = tamanhoMundoMapa.x * 0.5f;
        float metadeZ = tamanhoMundoMapa.y * 0.5f;

        // 1. Ativa apenas o Grupo Manual deste mapa (se você montou objetos na cena) e desativa os outros 4
        for (int i = 0; i < configuracoesDos5Mapas.Length; i++)
        {
            if (configuracoesDos5Mapas[i].grupoCenarioManualNaCena != null)
                configuracoesDos5Mapas[i].grupoCenarioManualNaCena.SetActive(i == idxMapa);
        }

        // 2. Alterna o Terrain esculpido deste mapa (se configurado) ou usa o Plane antigo como fallback
        bool usandoTerrainProprio = (cfg.terrainExclusivo != null);
        for (int i = 0; i < configuracoesDos5Mapas.Length; i++)
        {
            if (configuracoesDos5Mapas[i].terrainExclusivo != null)
                configuracoesDos5Mapas[i].terrainExclusivo.gameObject.SetActive(i == idxMapa);
        }

        if (chaoPlaneOriginal == null) chaoPlaneOriginal = GameObject.Find("Plane");
        if (chaoPlaneOriginal != null)
        {
            if (usandoTerrainProprio)
            {
                chaoPlaneOriginal.SetActive(false);
            }
            else
            {
                chaoPlaneOriginal.SetActive(true);
                chaoPlaneOriginal.transform.localScale = new Vector3((tamanhoMundoMapa.x + 24f) / 10f, 1f, (tamanhoMundoMapa.y + 24f) / 10f);
                MeshRenderer mrChao = chaoPlaneOriginal.GetComponent<MeshRenderer>();
                if (mrChao != null)
                {
                    if (cfg.materialChao != null)
                    {
                        mrChao.material = new Material(cfg.materialChao);
                        mrChao.material.mainTextureScale = cfg.repeticaoTexturaChao;
                        if (mrChao.material.HasProperty("_BaseMap"))
                            mrChao.material.SetTextureScale("_BaseMap", cfg.repeticaoTexturaChao);
                    }
                    mrChao.material.color = cfg.corTonalidadeChao;
                }
            }
        }

        // 3. Iluminação e Neblina exclusivas do bioma
        Light luzSol = FindFirstObjectByType<Light>();
        if (luzSol != null && luzSol.type == LightType.Directional)
        {
            luzSol.color = cfg.corLuzDirecional;
            luzSol.intensity = cfg.intensidadeLuz;
        }
        RenderSettings.fog = cfg.ativarNeblina;
        if (cfg.ativarNeblina)
        {
            RenderSettings.fogColor = cfg.corNeblina;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = Mathf.Max(tamanhoMundoMapa.x, tamanhoMundoMapa.y) * 1.1f;
        }

        // 4. Cria as 4 barreiras de limite com o material do mapa
        CriarParedeLimite("Limite_Norte", new Vector3(0f, 2f, metadeZ + 1f), new Vector3(tamanhoMundoMapa.x + 4f, 4f, 2f), cfg.materialParedesLimite);
        CriarParedeLimite("Limite_Sul", new Vector3(0f, 2f, -metadeZ - 1f), new Vector3(tamanhoMundoMapa.x + 4f, 4f, 2f), cfg.materialParedesLimite);
        CriarParedeLimite("Limite_Leste", new Vector3(metadeX + 1f, 2f, 0f), new Vector3(2f, 4f, tamanhoMundoMapa.y + 4f), cfg.materialParedesLimite);
        CriarParedeLimite("Limite_Oeste", new Vector3(-metadeX - 1f, 2f, 0f), new Vector3(2f, 4f, tamanhoMundoMapa.y + 4f), cfg.materialParedesLimite);

        // 5. Posiciona Bases Centrais e Postos proporcionalmente ao novo tamanho do mapa
        List<BaseController> listaBases = new List<BaseController>(basesOriginaisDaCena);
        BaseController modeloPosto = null;
        BaseController baseCentralJogador = null;
        BaseController baseCentralInimiga = null;

        foreach (BaseController b in listaBases)
        {
            if (b == null) continue;
            if (!b.ehBaseCentral)
            {
                if (modeloPosto == null) modeloPosto = b;

                if (modoSelecionado == ModoJogo.Sobrevivencia)
                {
                    b.defensoresVivos.Clear();
                    b.gameObject.SetActive(false);
                }
                else
                {
                    b.gameObject.SetActive(true);
                    b.dono = BaseController.Dono.Neutro;
                    b.vidaMaxima = 450f;
                    b.vidaAtual = 450f;
                    b.defensoresVivos.Clear();
                }
            }
            else
            {
                if (b.transform.position.x < 0f) baseCentralJogador = b;
                else baseCentralInimiga = b;
            }
        }

        float distBase = metadeX * 0.72f;
        float distPostoX = metadeX * 0.30f;
        float distPostoZ = metadeZ * 0.55f;

        if (modoSelecionado == ModoJogo.Sobrevivencia)
        {
            if (baseCentralJogador != null)
            {
                baseCentralJogador.gameObject.SetActive(true);
                baseCentralJogador.dono = BaseController.Dono.Jogador;
                baseCentralJogador.transform.position = new Vector3(0f, 0.5f, 0f);
                baseCentralJogador.vidaMaxima = 2500f;
                baseCentralJogador.vidaAtual = 2500f;
            }
            if (baseCentralInimiga != null)
                baseCentralInimiga.gameObject.SetActive(false);

            if (modeloPosto != null)
            {
                Vector3[] bordas = new Vector3[]
                {
                    new Vector3(-distBase, 0.5f,  distPostoZ),
                    new Vector3( distBase, 0.5f,  distPostoZ),
                    new Vector3(-distBase, 0.5f, -distPostoZ),
                    new Vector3( distBase, 0.5f, -distPostoZ)
                };

                int qtdPortais = Mathf.Clamp(2 + mapaSobrevivenciaAtual, 2, 4);

                for (int i = 0; i < qtdPortais; i++)
                {
                    GameObject portal = Instantiate(modeloPosto.gameObject, bordas[i], Quaternion.identity);
                    portal.name = "Portal_Invasao_" + (i + 1);
                    portal.SetActive(true);

                    BaseController bc = portal.GetComponent<BaseController>();
                    bc.dono = BaseController.Dono.Inimigo;
                    bc.ehBaseCentral = false;
                    bc.vidaMaxima = 999999f;
                    bc.vidaAtual = 999999f;
                    bc.defensoresVivos.Clear();
                    listaBases.Add(bc);
                }
            }
        }
        else
        {
            if (baseCentralJogador != null)
            {
                baseCentralJogador.gameObject.SetActive(true);
                baseCentralJogador.dono = BaseController.Dono.Jogador;
                baseCentralJogador.transform.position = new Vector3(-distBase, 0.5f, 0f);
                baseCentralJogador.vidaMaxima = 2500f;
                baseCentralJogador.vidaAtual = 2500f;
            }
            if (baseCentralInimiga != null)
            {
                baseCentralInimiga.gameObject.SetActive(true);
                baseCentralInimiga.dono = BaseController.Dono.Inimigo;
                baseCentralInimiga.transform.position = new Vector3(distBase, 0.5f, 0f);
                float multBase = (modoSelecionado == ModoJogo.CampanhaFases && (faseCampanhaAtual == 5 || faseCampanhaAtual == 10)) ? 1.6f : 1f;
                baseCentralInimiga.vidaMaxima = 2500f * multBase;
                baseCentralInimiga.vidaAtual = baseCentralInimiga.vidaMaxima;
            }

            List<BaseController> postosAtivos = new List<BaseController>();
            foreach (BaseController b in listaBases)
                if (b != null && !b.ehBaseCentral && b.gameObject.activeInHierarchy) postosAtivos.Add(b);

            if (postosAtivos.Count > 0)
            {
                Vector3[][] formacoesPostos = new Vector3[][]
                {
                    new Vector3[] { new Vector3(-distPostoX, 0.5f,  distPostoZ), new Vector3( distPostoX, 0.5f, -distPostoZ), new Vector3(0f, 0.5f, 0f) },
                    new Vector3[] { new Vector3(0f, 0.5f,  distPostoZ * 1.15f),  new Vector3(0f, 0.5f, -distPostoZ * 1.15f),  new Vector3(0f, 0.5f, 0f) },
                    new Vector3[] { new Vector3(-distPostoX, 0.5f, -distPostoZ), new Vector3( distPostoX, 0.5f,  distPostoZ), new Vector3(0f, 0.5f, distPostoZ) },
                    new Vector3[] { new Vector3(-distPostoX, 0.5f,  0f),         new Vector3( distPostoX, 0.5f,  0f),         new Vector3(0f, 0.5f, -distPostoZ) },
                    new Vector3[] { new Vector3(-distPostoX * 1.2f, 0.5f, distPostoZ), new Vector3(distPostoX * 1.2f, 0.5f, distPostoZ), new Vector3(0f, 0.5f, -distPostoZ) }
                };

                Vector3[] layoutEscolhido = formacoesPostos[idxMapa % formacoesPostos.Length];
                for (int i = 0; i < postosAtivos.Count; i++)
                {
                    postosAtivos[i].transform.position = layoutEscolhido[i % layoutEscolhido.Length];
                }
            }
        }

        listaBases.RemoveAll(b => b == null || !b.gameObject.activeInHierarchy);
        todasAsBases = listaBases.ToArray();

        // Ajusta a altura Y das bases e portais conforme o relevo do Terrain ativo
        if (usandoTerrainProprio)
        {
            foreach (BaseController b in todasAsBases)
            {
                if (b == null) continue;
                float alturaChao = cfg.terrainExclusivo.SampleHeight(b.transform.position) + cfg.terrainExclusivo.transform.position.y;
                b.transform.position = new Vector3(b.transform.position.x, alturaChao + 0.5f, b.transform.position.z);
            }
        }

        GerarCenarioProcedural(idxMapa, cfg);
    }

    private void CriarParedeLimite(string nome, Vector3 posicao, Vector3 escala, Material matParede)
    {
        GameObject parede = GameObject.CreatePrimitive(PrimitiveType.Cube);
        parede.name = nome;
        parede.transform.position = posicao;
        parede.transform.localScale = escala;

        MeshRenderer mr = parede.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            if (matParede != null)
                mr.material = matParede;
            else
                mr.material.color = new Color(0.14f, 0.16f, 0.20f);
        }

        elementosMapaGerado.Add(parede);
    }

    private void GerarCenarioProcedural(int idxMapa, ConfiguracaoMapaIndividual cfg)
    {
        bool temModelosExclusivos = (cfg.modelosExclusivos != null && cfg.modelosExclusivos.Length > 0);
        int quantidadeElementos = cfg.quantidadeObjetos;

        if (!temModelosExclusivos && quantidadeElementos <= 0) return;

        float limX = (tamanhoMundoMapa.x * 0.5f) - 10f;
        float limZ = (tamanhoMundoMapa.y * 0.5f) - 10f;

        for (int i = 0; i < quantidadeElementos; i++)
        {
            Vector3 pos = Vector3.zero;
            bool posicaoValida = false;

            for (int tentativa = 0; tentativa < 25; tentativa++)
            {
                float rx = Random.Range(-limX, limX);
                float rz = Random.Range(-limZ, limZ);
                pos = new Vector3(rx, 0f, rz);

                posicaoValida = true;
                foreach (BaseController b in todasAsBases)
                {
                    if (b == null) continue;
                    if (Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(b.transform.position.x, b.transform.position.z)) < 16f)
                    {
                        posicaoValida = false;
                        break;
                    }
                }
                if (posicaoValida) break;
            }

            if (!posicaoValida) continue;

            float alturaRelevo = (cfg.terrainExclusivo != null)
                ? cfg.terrainExclusivo.SampleHeight(pos) + cfg.terrainExclusivo.transform.position.y
                : 0f;

            if (temModelosExclusivos)
            {
                GameObject modelo = cfg.modelosExclusivos[Random.Range(0, cfg.modelosExclusivos.Length)];
                if (modelo != null)
                {
                    Vector3 posFinal = new Vector3(pos.x, alturaRelevo, pos.z);
                    GameObject inst = Instantiate(modelo, posFinal, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                    inst.name = "ObjetoMapa_" + (idxMapa + 1) + "_" + i;

                    float esc = Random.Range(cfg.escalaMinMaxObjetos.x, cfg.escalaMinMaxObjetos.y);
                    inst.transform.localScale *= esc;

                    if (inst.GetComponentInChildren<Collider>() == null)
                        inst.AddComponent<BoxCollider>();

                    elementosMapaGerado.Add(inst);
                    continue;
                }
            }

            // Fallback caso ainda não tenha colocado modelos 3D nesse mapa
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = "PlaceholderMapa_" + (idxMapa + 1) + "_" + i;
            Vector3 escala = new Vector3(2.8f, Random.Range(1.8f, 3.6f), 2.8f);
            obj.transform.position = new Vector3(pos.x, alturaRelevo + escala.y * 0.45f, pos.z);
            obj.transform.localScale = escala;
            obj.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            elementosMapaGerado.Add(obj);
        }
    }

    private void LancarOndaSobrevivencia()
    {
        List<BaseController> portais = new List<BaseController>();
        foreach (BaseController b in todasAsBases)
            if (b != null && b.dono == BaseController.Dono.Inimigo) portais.Add(b);

        if (portais.Count == 0) return;

        int totalInimigos = 2 + ondaAtual * 2 + (ondaAtual / 2);

        for (int i = 0; i < totalInimigos; i++)
        {
            BaseController portalEscolhido = portais[i % portais.Count];
            int tipoMaximo = Mathf.Clamp((ondaAtual - 1) / 2, 0, 4);
            int tipo = Random.Range(0, tipoMaximo + 1);
            portalEscolhido.SpawnarUnidadePorTipo(tipo);
        }

        if (ondaAtual == 5 || ondaAtual == 10)
        {
            int qtdChefes = (ondaAtual == 10) ? 3 : 1;
            for (int c = 0; c < qtdChefes; c++)
                portais[c % portais.Count].SpawnarUnidadePorTipo(4);
        }
    }

    private void GerarRendaDasBases()
    {
        foreach (BaseController b in todasAsBases)
        {
            if (b == null) continue;
            int ganho = (b.ehBaseCentral ? 18 : 10) * b.nivelBase;
            if (b.dono == BaseController.Dono.Jogador) recursosJogador += ganho;
            else if (b.dono == BaseController.Dono.Inimigo) recursosInimigo += ganho;
        }
    }

    private void VencerSobrevivenciaCompleta()
    {
        int moedasGanhas = 500 + mapaSobrevivenciaAtual * 100;
        if (ondaAtual > PerfilManager.Instance.recordeOndasSobrevivencia)
            PerfilManager.Instance.recordeOndasSobrevivencia = ondaAtual;

        PerfilManager.Instance.AdicionarMoedas(moedasGanhas);
        FinalizarPartida("SOBREVIVÊNCIA CONCLUÍDA!\nVocê resistiu a todas as " + totalOndasSobrevivencia + " ondas!\nRecompensa: +" + moedasGanhas + " MOEDAS!");
    }

    public void VoltarAoLobby()
    {
        LimparUnidadesEProjeteisDaArena();
        jogoEmAndamento = false;
        partidaFinalizada = false;
        Time.timeScale = 0f;

        HUDXbox hud = GetComponent<HUDXbox>();
        if (hud == null) hud = FindFirstObjectByType<HUDXbox>();
        if (hud != null) hud.ForcarLobby();
    }

    public void ReiniciarJogo() => VoltarAoLobby();
    public bool JogoEstaAtivo() => jogoEmAndamento;
    public bool PartidaJaTerminou() => partidaFinalizada;
    public string ObterMensagemFinal() => mensagemFinal;

    public void BaseCentralDestruida(BaseController.Dono donoDaBaseDestruida)
    {
        if (!jogoEmAndamento) return;

        OndaVisual.CriarOnda(Vector3.zero, Color.yellow, 25f, 0.7f);

        if (donoDaBaseDestruida == BaseController.Dono.Inimigo)
        {
            int moedasGanhas = 120 + dificuldadeAtual * 50;
            string textoExtraBrinde = "";

            if (modoSelecionado == ModoJogo.CampanhaFases)
            {
                moedasGanhas = 100 + (dificuldadeAtual * 60) + (faseCampanhaAtual * 25);

                if (faseCampanhaAtual == 5)
                {
                    moedasGanhas += 150;
                    if (!PerfilManager.Instance.PossuiSkin(3))
                    {
                        PerfilManager.Instance.DesbloquearSkinGratis(3);
                        textoExtraBrinde = "\nRECOMPENSA DO MINI-CHEFE: Skin 'Ouro Imperial' desbloqueada!";
                    }
                }
                else if (faseCampanhaAtual == 10)
                {
                    moedasGanhas += 350;
                    if (!PerfilManager.Instance.PossuiTropa(5))
                    {
                        PerfilManager.Instance.DesbloquearTropaGratis(5);
                        textoExtraBrinde = "\nRECOMPENSA DO CHEFE FINAL: Tropa exclusiva 'Corredor Mutante' desbloqueada!";
                    }
                    string[] nomesNiveis = { "Fácil", "Normal", "Avançado" };
                    if (dificuldadeAtual < 2)
                        textoExtraBrinde += "\nNÍVEL DESBLOQUEADO: Modo " + nomesNiveis[dificuldadeAtual + 1] + " agora está liberado!";
                }

                PerfilManager.Instance.RegistrarVitoriaFaseTorre(dificuldadeAtual, faseCampanhaAtual);
            }

            PerfilManager.Instance.AdicionarMoedas(moedasGanhas);
            FinalizarPartida("VITÓRIA!\nRecompensa: +" + moedasGanhas + " MOEDAS!" + textoExtraBrinde);
        }
        else if (donoDaBaseDestruida == BaseController.Dono.Jogador)
        {
            int moedasConsolacao = (modoSelecionado == ModoJogo.Sobrevivencia) ? (ondaAtual * 45) : 35;
            if (modoSelecionado == ModoJogo.Sobrevivencia && ondaAtual > PerfilManager.Instance.recordeOndasSobrevivencia)
                PerfilManager.Instance.recordeOndasSobrevivencia = ondaAtual;

            PerfilManager.Instance.AdicionarMoedas(moedasConsolacao);
            FinalizarPartida((modoSelecionado == ModoJogo.Sobrevivencia
                ? "BASE DESTRUÍDA! Você resistiu até a Onda " + ondaAtual + " de " + totalOndasSobrevivencia + "!"
                : "DERROTA! Sua Base Central caiu.")
                + "\nVocê recebeu +" + moedasConsolacao + " MOEDAS!");
        }
    }

    private void FinalizarPartida(string mensagem)
    {
        jogoEmAndamento = false;
        partidaFinalizada = true;
        mensagemFinal = mensagem;
        Time.timeScale = 0f;
    }
}