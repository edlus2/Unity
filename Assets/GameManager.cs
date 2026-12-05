using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public enum Faccao { ETs, Zumbis }
    public enum ModoJogo { BatalhaLivre, CampanhaFases, Sobrevivencia }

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

    [Header("Dimensões do Mapa para o Minimapa e Arena")]
    public Vector2 tamanhoMundoMapa = new Vector2(120f, 84f);

    [Header("Objetos 3D do Cenário (Arraste seus FBX/OBJ aqui - opcional)")]
    public GameObject[] prefabsObjetosCenario;

    [Header("Kit Vale Espelhado (carrega sozinho da pasta Resources/ValeEspelhado se o campo acima estiver vazio)")]
    public bool carregarObstaculosDoKit = true;
    public string pastaKitObstaculos = "ValeEspelhado";
    private static readonly string[] nomesObstaculosKit = { "Pedra_Grande", "Pinheiro", "Ruina_Pilar", "Cristal", "Barricada" };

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

    private bool jogoEmAndamento = false;
    private bool partidaFinalizada = false;
    private string mensagemFinal = "";

    void Awake()
    {
        Instance = this;
        if (todasAsBases != null)
            basesOriginaisDaCena = new List<BaseController>(todasAsBases);
        CarregarObstaculosDoKit();
    }

    // Liga o kit Vale Espelhado sem precisar arrastar nada no Inspector:
    // se prefabsObjetosCenario estiver vazio, busca os 5 obstáculos em
    // Assets/Resources/ValeEspelhado/. Se não achar nenhum, o mapa continua
    // funcionando com as formas geométricas de antes (fallback).
    private void CarregarObstaculosDoKit()
    {
        if (!carregarObstaculosDoKit) return;
        if (prefabsObjetosCenario != null && prefabsObjetosCenario.Length > 0) return;

        var lista = new List<GameObject>();
        foreach (string nome in nomesObstaculosKit)
        {
            GameObject modelo = Resources.Load<GameObject>(pastaKitObstaculos + "/" + nome);
            if (modelo != null)
                lista.Add(modelo);
        }

        if (lista.Count > 0)
        {
            prefabsObjetosCenario = lista.ToArray();
        }
        else
        {
            Debug.LogWarning("[Vale Espelhado] Kit de obstáculos não encontrado em Resources/" + pastaKitObstaculos + ". O mapa vai usar formas geométricas até os modelos serem importados.");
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
        int temaMapa = (modoSelecionado == ModoJogo.BatalhaLivre) ? mapaBatalhaLivreAtual
                     : (modoSelecionado == ModoJogo.Sobrevivencia) ? mapaSobrevivenciaAtual
                     : (faseCampanhaAtual % 5);

        Color[] coresTerreno = new Color[]
        {
            new Color(0.36f, 0.52f, 0.34f), // 0: Planície Verde
            new Color(0.74f, 0.60f, 0.36f), // 1: Deserto Dourado
            new Color(0.28f, 0.32f, 0.42f), // 2: Base Lunar Azulada
            new Color(0.32f, 0.22f, 0.38f), // 3: Pântano Tóxico
            new Color(0.35f, 0.16f, 0.14f)  // 4: Cratera Vulcânica
        };

        Color[] coresObstaculos = new Color[]
        {
            new Color(0.42f, 0.44f, 0.40f),
            new Color(0.58f, 0.42f, 0.22f),
            new Color(0.55f, 0.65f, 0.80f),
            new Color(0.25f, 0.78f, 0.35f),
            new Color(0.95f, 0.35f, 0.10f)
        };

        float metadeX = tamanhoMundoMapa.x * 0.5f;
        float metadeZ = tamanhoMundoMapa.y * 0.5f;

        // 1. Ajusta o tamanho físico do Plane para acompanhar tamanhoMundoMapa
        GameObject chao = GameObject.Find("Plane");
        if (chao != null)
        {
            chao.transform.localScale = new Vector3((tamanhoMundoMapa.x + 24f) / 10f, 1f, (tamanhoMundoMapa.y + 24f) / 10f);
            MeshRenderer mrChao = chao.GetComponent<MeshRenderer>();
            if (mrChao != null) mrChao.material.color = coresTerreno[temaMapa % coresTerreno.Length];
        }

        // 2. Cria as 4 barreiras de limite onde o personagem/tropas não atravessam
        CriarParedeLimite("Limite_Norte", new Vector3(0f, 2f, metadeZ + 1f), new Vector3(tamanhoMundoMapa.x + 4f, 4f, 2f));
        CriarParedeLimite("Limite_Sul", new Vector3(0f, 2f, -metadeZ - 1f), new Vector3(tamanhoMundoMapa.x + 4f, 4f, 2f));
        CriarParedeLimite("Limite_Leste", new Vector3(metadeX + 1f, 2f, 0f), new Vector3(2f, 4f, tamanhoMundoMapa.y + 4f));
        CriarParedeLimite("Limite_Oeste", new Vector3(-metadeX - 1f, 2f, 0f), new Vector3(2f, 4f, tamanhoMundoMapa.y + 4f));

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

                Vector3[] layoutEscolhido = formacoesPostos[temaMapa % formacoesPostos.Length];
                for (int i = 0; i < postosAtivos.Count; i++)
                {
                    postosAtivos[i].transform.position = layoutEscolhido[i % layoutEscolhido.Length];
                }
            }
        }

        listaBases.RemoveAll(b => b == null || !b.gameObject.activeInHierarchy);
        todasAsBases = listaBases.ToArray();

        GerarCenarioProcedural(temaMapa, coresObstaculos[temaMapa % coresObstaculos.Length]);
    }

    private void CriarParedeLimite(string nome, Vector3 posicao, Vector3 escala)
    {
        GameObject parede = GameObject.CreatePrimitive(PrimitiveType.Cube);
        parede.name = nome;
        parede.transform.position = posicao;
        parede.transform.localScale = escala;

        MeshRenderer mr = parede.GetComponent<MeshRenderer>();
        if (mr != null)
            mr.material.color = new Color(0.14f, 0.16f, 0.20f);

        elementosMapaGerado.Add(parede);
    }

    private void GerarCenarioProcedural(int temaMapa, Color corElemento)
    {
        float limX = (tamanhoMundoMapa.x * 0.5f) - 8f;
        float limZ = (tamanhoMundoMapa.y * 0.5f) - 8f;
        int quantidadeElementos = 22 + (temaMapa * 4);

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
                    if (Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(b.transform.position.x, b.transform.position.z)) < 14f)
                    {
                        posicaoValida = false;
                        break;
                    }
                }
                if (posicaoValida) break;
            }

            if (!posicaoValida) continue;

            if (prefabsObjetosCenario != null && prefabsObjetosCenario.Length > 0)
            {
                GameObject modelo = prefabsObjetosCenario[Random.Range(0, prefabsObjetosCenario.Length)];
                if (modelo != null)
                {
                    GameObject inst = Instantiate(modelo, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                    inst.name = "ObjetoCenario_" + i;
                    if (inst.GetComponentInChildren<Collider>() == null)
                        inst.AddComponent<BoxCollider>();
                    elementosMapaGerado.Add(inst);
                    continue;
                }
            }

            PrimitiveType tipoForma = PrimitiveType.Cube;
            Vector3 escala = Vector3.one;

            if (temaMapa == 0)
            {
                tipoForma = (i % 2 == 0) ? PrimitiveType.Sphere : PrimitiveType.Cube;
                escala = (i % 2 == 0) ? new Vector3(3.2f, 2.0f, 3.0f) : new Vector3(4.5f, 1.8f, 1.4f);
            }
            else if (temaMapa == 1)
            {
                tipoForma = PrimitiveType.Cube;
                escala = new Vector3(2.4f, Random.Range(2.0f, 4.2f), 2.4f);
            }
            else if (temaMapa == 2)
            {
                tipoForma = (i % 2 == 0) ? PrimitiveType.Cylinder : PrimitiveType.Cube;
                escala = (i % 2 == 0) ? new Vector3(2.6f, 2.2f, 2.6f) : new Vector3(5.0f, 1.2f, 2.2f);
            }
            else if (temaMapa == 3)
            {
                tipoForma = PrimitiveType.Capsule;
                escala = new Vector3(1.6f, Random.Range(2.2f, 3.8f), 1.6f);
            }
            else
            {
                tipoForma = (i % 3 == 0) ? PrimitiveType.Cylinder : PrimitiveType.Sphere;
                escala = new Vector3(3.4f, Random.Range(1.8f, 3.4f), 3.4f);
            }

            GameObject obj = GameObject.CreatePrimitive(tipoForma);
            obj.name = "ElementoMapa_" + temaMapa + "_" + i;
            obj.transform.position = new Vector3(pos.x, escala.y * 0.45f, pos.z);
            obj.transform.localScale = escala;
            obj.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            MeshRenderer mr = obj.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                float variacao = Random.Range(0.85f, 1.15f);
                mr.material.color = new Color(
                    Mathf.Clamp01(corElemento.r * variacao),
                    Mathf.Clamp01(corElemento.g * variacao),
                    Mathf.Clamp01(corElemento.b * variacao)
                );
            }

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