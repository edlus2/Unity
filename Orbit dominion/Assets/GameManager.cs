using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Registro das unidades vivas da partida (otimização Xbox One):
// tropas/guardas/líderes se registram no OnEnable e saem no OnDisable,
// então quem precisa varrer as unidades (mira das tropas, impacto dos
// projéteis, relevo no LateUpdate, radar) lê esta lista pronta em vez
// de chamar FindObjectsByType/FindFirstObjectByType a cada quadro —
// cada busca dessas varre a cena inteira e aloca um array novo, e com
// dezenas de tropas + projéteis por quadro isso pesava no Xbox.
// A semântica é a mesma da busca antiga: só entra quem está ativo na
// hierarquia (OnEnable/OnDisable acompanham o SetActive), e quem chama
// continua conferindo dono/sendoCarregada/estaMorto como antes.
public static class RegistroOrbit
{
    public static readonly List<TropaController> Tropas =
        new List<TropaController>(64);
    public static readonly List<GuardaNeutro> Guardas =
        new List<GuardaNeutro>(16);
    public static LiderController Lider;
    public static InimigoIA Inimigo;

    public static void Registrar(TropaController t)
    {
        if (t != null && !Tropas.Contains(t)) Tropas.Add(t);
    }

    public static void Remover(TropaController t)
    {
        Tropas.Remove(t);
    }

    public static void Registrar(GuardaNeutro g)
    {
        if (g != null && !Guardas.Contains(g)) Guardas.Add(g);
    }

    public static void Remover(GuardaNeutro g)
    {
        Guardas.Remove(g);
    }
}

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

        [Header("Terreno Gerado Editável (morros + estradas + decorações)")]
        [Tooltip("Ligado: o mapa nasce com relevo de morros, estradas ligando as casinhas e decorações do bioma. " +
                 "Desligado: volta ao chão plano antigo com a textura do materialChao.")]
        public bool usarTerrenoGerado = true;
        [Tooltip("Altura máxima dos morros. -1 = altura padrão do bioma. 0 = plano (só estradas).")]
        public float alturaMorros = -1f;
        [Tooltip("Semente do desenho dos morros/decorações. 0 = automática por mapa. Troque para mudar o mapa.")]
        public int sementeMapa = 0;
        [Tooltip("Quantidade de decorações (árvores, pedras, cristais...). Some se houver grupoCenarioManualNaCena.")]
        public int quantidadeDecoracoes = 90;
        [Tooltip("Largura da estrada que liga as casinhas.")]
        public float larguraEstrada = 5f;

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

    // Alerta de base sob ataque (HUD: banner + minimapa + seta na borda)
    private BaseController baseSobAtaque;
    private float alertaBaseAteQuando = 0f;

    // Tela de fim detalhada
    public bool vitoriaUltimaPartida = false;
    public int moedasGanhasUltimaPartida = 0;
    public string detalheFimPartida = "";
    public bool proximaFaseDisponivel = false;

    // Câmera lenta breve no golpe final: o tempo desacelera por menos de
    // 1 s (tempo real) e depois congela como sempre para a tela de fim.
    // O painel/confete do HUD só aparecem quando ela termina.
    private bool cameraLentaAtiva = false;
    private float duracaoCameraLenta = 0f;
    private float tempoRestanteCameraLenta = 0f;
    private float escalaCameraLenta = 0.25f;
    private float fixedDeltaOriginal = 0.02f;
    private float instantePainelFim = -100f;

    public bool CameraLentaGolpeFinalAtiva => cameraLentaAtiva;

    // 0 no golpe final, 1 quando a tela de fim pode aparecer.
    public float ProgressoCameraLentaGolpeFinal =>
        cameraLentaAtiva && duracaoCameraLenta > 0.01f
            ? Mathf.Clamp01(1f - tempoRestanteCameraLenta / duracaoCameraLenta)
            : 1f;

    // Segundos (tempo real) desde que o painel de fim apareceu; negativo
    // durante a câmera lenta. O HUD usa isto para o confete/entrada.
    public float SegundosDesdePainelFim => Time.unscaledTime - instantePainelFim;

    private Terrain terrainExclusivoAtivo;

    public BaseController BaseSobAtaqueAtual =>
        (baseSobAtaque != null && Time.time < alertaBaseAteQuando) ? baseSobAtaque : null;

    public void RegistrarBaseSobAtaque(BaseController baseAtacada)
    {
        if (!jogoEmAndamento || baseAtacada == null) return;
        baseSobAtaque = baseAtacada;
        alertaBaseAteQuando = Time.time + 4f;
        SonsOrbit.Tocar(SonsOrbit.Som.Alerta, 0.65f);
    }

    public Vector2 TamanhoMapaAtual() => tamanhoMundoMapa;

    public string NomeModoAtual()
    {
        if (modoSelecionado == ModoJogo.CampanhaFases) return "Labirinto";
        if (modoSelecionado == ModoJogo.Sobrevivencia) return "Onda";
        return "Livre";
    }

    // Altura do chão de verdade: terreno gerado, ou Terrain exclusivo do mapa.
    public float AlturaSoloAtual(Vector3 posicao)
    {
        if (terrainExclusivoAtivo != null)
            return terrainExclusivoAtivo.SampleHeight(posicao) + terrainExclusivoAtivo.transform.position.y;
        return MapaTerrenoOrbit.AlturaSolo(posicao);
    }

    public void IniciarProximaFaseLabirinto()
    {
        if (modoSelecionado == ModoJogo.CampanhaFases && faseCampanhaAtual < 10)
            IniciarModoCampanha(dificuldadeAtual, faseCampanhaAtual + 1);
    }

    void Awake()
    {
        Instance = this;
        GarantirUmAudioListener();
        if (todasAsBases != null)
            basesOriginaisDaCena = new List<BaseController>(todasAsBases);

        chaoPlaneOriginal = GameObject.Find("Plane");
        GarantirConfiguracoesDos5Mapas();
    }

    // A cena tem AudioListener na Main Camera e na CamVitrine3D: o Unity
    // reclama ("There are 2 audio listeners in the scene") e o som pode
    // sair dobrado. Mantém só o da câmera principal.
    private void GarantirUmAudioListener()
    {
        AudioListener[] ouvintes =
            FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (ouvintes.Length <= 1) return;

        AudioListener manter = null;
        if (Camera.main != null)
            manter = Camera.main.GetComponent<AudioListener>();
        if (manter == null)
            manter = ouvintes[0];

        foreach (AudioListener ouvinte in ouvintes)
        {
            if (ouvinte != null && ouvinte != manter)
                ouvinte.enabled = false;
        }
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

            // Mapas 2 a 5 estavam com 22x16 na cena (tamanho da repetição de
            // textura colado no campo errado): corrige para o tamanho real.
            if (configuracoesDos5Mapas[i].tamanhoMapa.x <= 20f || configuracoesDos5Mapas[i].tamanhoMapa.y <= 20f)
                configuracoesDos5Mapas[i].tamanhoMapa = new Vector2(180f, 126f);

            if (configuracoesDos5Mapas[i].materialChao == null && configuracoesDos5Mapas[i].corTonalidadeChao == Color.white)
                configuracoesDos5Mapas[i].corTonalidadeChao = coresPadrao[i];
        }
    }

    void Start()
    {
        CancelarCameraLentaGolpeFinal();
        Time.timeScale = 0f;
        jogoEmAndamento = false;
        partidaFinalizada = false;

        if (painelMenuInicial != null) painelMenuInicial.SetActive(false);
        if (painelFimDeJogo != null) painelFimDeJogo.SetActive(false);

        OpcoesOrbit.GarantirCarregado();
        ProgressoOrbit.GarantirCarregado();
        SonsOrbit.IniciarMusica();

        AtualizarVisualVitrineLider();
    }

    // Calcula a cor ativa do Personagem: se estiver com a Skin Padrão (id 0), usa a cor própria do Personagem; senão usa a cor da Skin
    public Color ObterCorAtivaDoJogador(DadosLider liderEq, DadosSkin skinEq)
    {
        if (skinEq != null && skinEq.id > 0)
            return skinEq.corSkin;

        // Cores na ordem do catálogo do PerfilManager:
        Color[] coresDos10Personagens = new Color[]
        {
            new Color(0.20f, 0.55f, 1.00f), // 0: Vanguarda Estelar (azul)
            new Color(0.25f, 0.90f, 0.35f), // 1: Nave Batedora ET (verde)
            new Color(0.58f, 0.20f, 0.88f), // 2: Mutante Alado Zumbi (roxo)
            new Color(0.75f, 0.80f, 0.88f), // 3: Comandante Grey (prata)
            new Color(0.35f, 0.75f, 0.20f), // 4: Colosso Infectado (verde tóxico)
            new Color(0.10f, 0.85f, 0.90f), // 5: Interceptor Ciborgue (ciano)
            new Color(0.90f, 0.25f, 0.65f), // 6: Rainha Enxame (magenta)
            new Color(0.55f, 0.35f, 1.00f), // 7: Arconte Plasmático (violeta)
            new Color(0.95f, 0.55f, 0.15f), // 8: Titã Mecânico X-9 (laranja)
            new Color(0.95f, 0.80f, 0.15f)  // 9: Imperador Galáctico (dourado)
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
        // A câmera lenta roda em tempo real, mesmo com a partida encerrada.
        if (cameraLentaAtiva)
            AtualizarCameraLentaGolpeFinal();

        if (!jogoEmAndamento) return;

        if (modoSelecionado == ModoJogo.Sobrevivencia)
        {
            if (emFaseDePreparo)
            {
                tempoPreparoRestante -= Time.deltaTime;

                // [View] no controle (ou Enter) inicia a onda ja;
                // com a pausa aberta (timeScale 0) nao dispara.
                Gamepad controlePreparo = Gamepad.current;
                bool iniciarJa = Input.GetKeyDown(KeyCode.Return)
                    || (controlePreparo != null
                        && controlePreparo.selectButton.wasPressedThisFrame);
                if (tempoPreparoRestante <= 0f
                    || (iniciarJa && Time.timeScale > 0f))
                {
                    emFaseDePreparo = false;
                    ondaAtual++;
                    ProgressoOrbit.RegistrarOndaAlcancada(ondaAtual);
                    SonsOrbit.Tocar(SonsOrbit.Som.Alerta, 0.8f);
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
                    SonsOrbit.Tocar(SonsOrbit.Som.Compra, 0.7f);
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

    // Executa DEPOIS do movimento: tropas/guardas acompanham o relevo.
    // Só age quando há terreno de verdade (gerado ou Terrain exclusivo do
    // mapa) — no chão plano antigo ninguém flutua nem afunda.
    void LateUpdate()
    {
        if (!jogoEmAndamento) return;
        if (!MapaTerrenoOrbit.TerrenoAtivo && terrainExclusivoAtivo == null) return;

        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null || t.sendoCarregada) continue;
            Vector3 p = t.transform.position;
            p.y = AlturaSoloAtual(p) + 0.5f;
            t.transform.position = p;
        }

        foreach (GuardaNeutro g in RegistroOrbit.Guardas)
        {
            if (g == null) continue;
            Vector3 p = g.transform.position;
            p.y = AlturaSoloAtual(p) + 0.5f;
            g.transform.position = p;
        }

        // Líderes: o movimento já mira a altura do relevo; aqui só impede
        // afundar no morro. O mínimo é o mesmo voando ou pousado para a
        // decolagem subir suave (sem teleportar para a altura de voo).
        LiderController liderJog = RegistroOrbit.Lider;
        if (liderJog != null && !liderJog.estaMorto && liderJog.gameObject.activeInHierarchy)
        {
            Vector3 p = liderJog.transform.position;
            float minimo = AlturaSoloAtual(p) + 0.85f;
            if (p.y < minimo)
            {
                p.y = minimo;
                liderJog.transform.position = p;
            }
        }

        InimigoIA liderIni = RegistroOrbit.Inimigo;
        if (liderIni != null && !liderIni.estaMorto && liderIni.gameObject.activeInHierarchy)
        {
            Vector3 p = liderIni.transform.position;
            float minimo = AlturaSoloAtual(p) + 0.85f;
            if (p.y < minimo)
            {
                p.y = minimo;
                liderIni.transform.position = p;
            }
        }
    }

    private int ContarInimigosVivosNaArena()
    {
        int vivos = 0;
        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t != null && t.dono == BaseController.Dono.Inimigo) vivos++;
        }
        return vivos;
    }

    // Sem alocar array novo a cada chamada (o HUD chama por OnGUI).
    private static readonly string[] NomesDificuldade =
        { "Fácil", "Normal", "Avançado" };

    public string ObterTituloModoAtual()
    {
        string[] nomesDif = NomesDificuldade;
        if (modoSelecionado == ModoJogo.CampanhaFases)
        {
            string tagChefe = (faseCampanhaAtual == 5) ? " [MINI-CHEFE]" : (faseCampanhaAtual == 10 ? " [CHEFE FINAL]" : "");
            return "LABIRINTO (" + nomesDif[dificuldadeAtual] + ") — FASE " + faseCampanhaAtual + "/10" + tagChefe;
        }
        if (modoSelecionado == ModoJogo.Sobrevivencia)
        {
            if (emFaseDePreparo)
            {
                int segPrep = Mathf.CeilToInt(tempoPreparoRestante);
                int proxOnda = ondaAtual + 1;
                return "PREPARO ONDA " + proxOnda + "/" + totalOndasSobrevivencia + " (" + segPrep + "s) — POSICIONE SEUS SOLDADOS! [View/Enter: Iniciar Já]";
            }
            int vivos = ContarInimigosVivosNaArena();
            return "ONDA (Mapa " + (mapaSobrevivenciaAtual + 1) + ") — ONDA " + ondaAtual + "/" + totalOndasSobrevivencia + " (Inimigos: " + vivos + ")";
        }
        return "LIVRE — Mapa " + (mapaBatalhaLivreAtual + 1) + " (" + nomesDif[dificuldadeAtual] + ")";
    }

    public void IniciarModoBatalhaLivre(int mapaIndex, int dificuldade)
    {
        CancelarCameraLentaGolpeFinal();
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
        CancelarCameraLentaGolpeFinal();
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
        CancelarCameraLentaGolpeFinal();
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
        CancelarCameraLentaGolpeFinal();
        LimparUnidadesEProjeteisDaArena();

        baseSobAtaque = null;
        alertaBaseAteQuando = 0f;
        vitoriaUltimaPartida = false;
        moedasGanhasUltimaPartida = 0;
        detalheFimPartida = "";
        proximaFaseDisponivel = false;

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
                ? new Vector3(0f, 0f, 0f)
                : new Vector3(-distBaseSpawn, 0f, 0f);
            posSpawnJog.y = AlturaSoloAtual(posSpawnJog) + liderJog.alturaVoo;

            liderJog.transform.position = posSpawnJog;
            liderJog.transform.rotation = Quaternion.LookRotation(Vector3.right, Vector3.up);
            liderJog.estaVoando = true;
            liderJog.estaMorto = false;
            liderJog.tempoRestanteRenascimento = 0f;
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
                liderIni.estaMorto = false;
                liderIni.tempoRestanteRenascimento = 0f;
                liderIni.estaVoando = true;
                Vector3 posSpawnIni = new Vector3(distBaseSpawn, 0f, 0f);
                posSpawnIni.y = AlturaSoloAtual(posSpawnIni) + liderIni.alturaVoo;
                liderIni.transform.position = posSpawnIni;
                liderIni.transform.rotation = Quaternion.LookRotation(Vector3.left, Vector3.up);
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
        SonsOrbit.IniciarMusica();
        SonsOrbit.Tocar(SonsOrbit.Som.Confirmar, 0.7f);
    }

    private void LimparUnidadesEProjeteisDaArena()
    {
        // De trás para frente: o Destroy tira a unidade do registro
        // (OnDisable) e a lista encolhe durante a varredura.
        for (int i = RegistroOrbit.Tropas.Count - 1; i >= 0; i--)
        {
            TropaController t = RegistroOrbit.Tropas[i];
            if (t != null) Destroy(t.gameObject);
        }

        for (int i = RegistroOrbit.Guardas.Count - 1; i >= 0; i--)
        {
            GuardaNeutro g = RegistroOrbit.Guardas[i];
            if (g != null) Destroy(g.gameObject);
        }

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
        MapaTerrenoOrbit.Limpar();
        terrainExclusivoAtivo = null;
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

        // 2. Chão do mapa: Terrain exclusivo esculpido (se ligado neste mapa)
        //    > terreno gerado com morros/estradas > Plane plano antigo.
        bool usandoTerrainProprio = (cfg.terrainExclusivo != null);
        bool usandoTerrenoGerado = cfg.usarTerrenoGerado && !usandoTerrainProprio;
        terrainExclusivoAtivo = usandoTerrainProprio ? cfg.terrainExclusivo : null;

        for (int i = 0; i < configuracoesDos5Mapas.Length; i++)
        {
            if (configuracoesDos5Mapas[i].terrainExclusivo != null)
                configuracoesDos5Mapas[i].terrainExclusivo.gameObject.SetActive(i == idxMapa);
        }

        // Terrain solto na cena, sem estar ligado a mapa nenhum: esconde,
        // para não brigar com o chão de verdade (era ele que fazia as
        // unidades flutuarem/afundarem).
        foreach (Terrain terrenoSolto in FindObjectsByType<Terrain>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            bool ligadoAAlgumMapa = false;
            foreach (ConfiguracaoMapaIndividual c in configuracoesDos5Mapas)
                if (c.terrainExclusivo == terrenoSolto) ligadoAAlgumMapa = true;
            if (!ligadoAAlgumMapa)
                terrenoSolto.gameObject.SetActive(false);
        }

        if (chaoPlaneOriginal == null) chaoPlaneOriginal = GameObject.Find("Plane");
        if (chaoPlaneOriginal != null)
        {
            if (usandoTerrainProprio || usandoTerrenoGerado)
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

        // 3. Iluminação e Neblina exclusivas do bioma.
        // Se a luz/névoa deste mapa estiver no padrão do Inspector, entra o
        // clima pronto do bioma (sol, sombra, névoa e ambiente por mapa).
        // Se o Edlu personalizar qualquer valor, a configuração dele manda.
        bool climaPersonalizado = cfg.corLuzDirecional != Color.white ||
                                  !Mathf.Approximately(cfg.intensidadeLuz, 1.1f) ||
                                  cfg.ativarNeblina;
        if (climaPersonalizado)
        {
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
        }
        else
        {
            MapaTerrenoOrbit.AplicarClimaBioma(idxMapa);
        }

        // 4. Posiciona Bases Centrais e Postos proporcionalmente ao novo tamanho do mapa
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

        // 5. Terreno editável: morros esculpidos + estradas ligando as
        //    casinhas + decorações do bioma, tudo organizado na Hierarchy
        //    (MapaEditavel_* > 01_Relevo / 02_Estradas / 03_Casinhas / 04_Decoracoes).
        if (usandoTerrenoGerado)
        {
            List<Vector3> posicoesCasinhas = new List<Vector3>();
            foreach (BaseController b in todasAsBases)
                if (b != null) posicoesCasinhas.Add(b.transform.position);

            float[] alturaPadraoBioma = { 4.5f, 6f, 3.5f, 2.5f, 7f };
            float alturaMorros = cfg.alturaMorros >= 0f
                ? cfg.alturaMorros
                : alturaPadraoBioma[Mathf.Clamp(idxMapa, 0, alturaPadraoBioma.Length - 1)];
            int semente = cfg.sementeMapa != 0 ? cfg.sementeMapa : 1000 + idxMapa * 137;
            int qtdDecoracoes = cfg.quantidadeDecoracoes > 0 ? cfg.quantidadeDecoracoes : 90;
            float larguraEstrada = cfg.larguraEstrada > 0.5f ? cfg.larguraEstrada : 5f;
            // Grupo manual ligado = Edlu montou o cenário na mão: sem decoração automática.
            bool gerarDecoracoes = cfg.grupoCenarioManualNaCena == null;

            GameObject mapaGerado = MapaTerrenoOrbit.Gerar(
                idxMapa, cfg.nomeMapa, tamanhoMundoMapa,
                alturaMorros, semente, qtdDecoracoes, larguraEstrada,
                gerarDecoracoes, cfg.modelosExclusivos, cfg.escalaMinMaxObjetos,
                Color.white, posicoesCasinhas);
            if (mapaGerado != null)
                elementosMapaGerado.Add(mapaGerado);
        }
        else if (cfg.modelosExclusivos != null && cfg.modelosExclusivos.Length > 0)
        {
            // Sem terreno gerado, mas com modelos exclusivos: espalha os modelos.
            GerarCenarioProcedural(idxMapa, cfg);
        }

        // 6. Casinhas assentadas no relevo (gerado ou Terrain exclusivo)
        foreach (BaseController b in todasAsBases)
        {
            if (b == null) continue;
            float alturaChao = AlturaSoloAtual(b.transform.position);
            b.transform.position = new Vector3(b.transform.position.x, alturaChao + 0.5f, b.transform.position.z);
        }

        // 6b. Fachada de cada base apontando para onde importa, pelas
        // posições reais desta partida: central de frente para a
        // central oposta (no Onda, para o portal mais perto), posto
        // de frente para o centro do mapa (o do centro, para a base
        // do jogador). Só visual; trocar de dono não muda a frente.
        BaseController centralJog = null;
        BaseController centralIni = null;
        foreach (BaseController b in todasAsBases)
        {
            if (b == null || !b.ehBaseCentral) continue;
            if (b.dono == BaseController.Dono.Jogador) centralJog = b;
            else if (b.dono == BaseController.Dono.Inimigo) centralIni = b;
        }
        foreach (BaseController b in todasAsBases)
        {
            if (b == null) continue;
            Vector3 alvoFrente;
            if (b.ehBaseCentral)
            {
                BaseController oposta = (b == centralJog) ? centralIni : centralJog;
                if (oposta != null)
                {
                    alvoFrente = oposta.transform.position;
                }
                else
                {
                    // Sem central oposta (Onda): olha para a outra base
                    // mais perto (portal de invasão).
                    alvoFrente = b.transform.position + Vector3.right;
                    float menorDist = float.MaxValue;
                    foreach (BaseController outra in todasAsBases)
                    {
                        if (outra == null || outra == b) continue;
                        float dist = Vector3.Distance(
                            b.transform.position, outra.transform.position);
                        if (dist < menorDist)
                        {
                            menorDist = dist;
                            alvoFrente = outra.transform.position;
                        }
                    }
                }
            }
            else
            {
                alvoFrente = Vector3.zero;
                Vector3 posPlana = b.transform.position;
                posPlana.y = 0f;
                if (posPlana.sqrMagnitude < 1f && centralJog != null)
                    alvoFrente = centralJog.transform.position;
            }
            b.OrientarFrentePara(alvoFrente);
        }

        // 7. Barreiras de limite, na altura do relevo de cada lado
        CriarParedeLimite("Limite_Norte", new Vector3(0f, AlturaSoloAtual(new Vector3(0f, 0f, metadeZ)) + 2f, metadeZ + 1f), new Vector3(tamanhoMundoMapa.x + 4f, 4f, 2f), cfg.materialParedesLimite);
        CriarParedeLimite("Limite_Sul", new Vector3(0f, AlturaSoloAtual(new Vector3(0f, 0f, -metadeZ)) + 2f, -metadeZ - 1f), new Vector3(tamanhoMundoMapa.x + 4f, 4f, 2f), cfg.materialParedesLimite);
        CriarParedeLimite("Limite_Leste", new Vector3(metadeX + 1f, AlturaSoloAtual(new Vector3(metadeX, 0f, 0f)) + 2f, 0f), new Vector3(2f, 4f, tamanhoMundoMapa.y + 4f), cfg.materialParedesLimite);
        CriarParedeLimite("Limite_Oeste", new Vector3(-metadeX - 1f, AlturaSoloAtual(new Vector3(-metadeX, 0f, 0f)) + 2f, 0f), new Vector3(2f, 4f, tamanhoMundoMapa.y + 4f), cfg.materialParedesLimite);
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

    // Espalha os modelos exclusivos do mapa (só quando o terreno gerado está
    // desligado — com ele ligado, os modelos entram como decoração do mapa).
    // Os 35 cubos placeholder antigos foram removidos.
    private void GerarCenarioProcedural(int idxMapa, ConfiguracaoMapaIndividual cfg)
    {
        if (cfg.modelosExclusivos == null || cfg.modelosExclusivos.Length == 0) return;
        int quantidadeElementos = cfg.quantidadeObjetos > 0 ? cfg.quantidadeObjetos : 35;

        float limX = (tamanhoMundoMapa.x * 0.5f) - 10f;
        float limZ = (tamanhoMundoMapa.y * 0.5f) - 10f;

        for (int i = 0; i < quantidadeElementos; i++)
        {
            Vector3 pos = Vector3.zero;
            bool posicaoValida = false;

            for (int tentativa = 0; tentativa < 25; tentativa++)
            {
                pos = new Vector3(Random.Range(-limX, limX), 0f, Random.Range(-limZ, limZ));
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

            GameObject modelo = cfg.modelosExclusivos[Random.Range(0, cfg.modelosExclusivos.Length)];
            if (modelo == null) continue;

            Vector3 posFinal = new Vector3(pos.x, AlturaSoloAtual(pos), pos.z);
            GameObject grupo = new GameObject("ObjetoMapa_" + (idxMapa + 1) + "_" + i);
            grupo.transform.position = posFinal;
            grupo.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            float esc = Random.Range(cfg.escalaMinMaxObjetos.x, cfg.escalaMinMaxObjetos.y);
            grupo.transform.localScale = Vector3.one * esc;
            ModeloOrbit.PlugarPrefab(grupo.transform, modelo,
                new ModeloOrbit.Opcoes
                {
                    nomeSuporte = "ObjetoMapa_Plugado",
                    manterTamanhoOriginal = true,
                    ancoragem = ModeloOrbit.Ancoragem.Base
                });
            elementosMapaGerado.Add(grupo);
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
        FinalizarPartida(
            "ONDA CONCLUÍDA!\nVocê resistiu a todas as " + totalOndasSobrevivencia + " ondas!",
            true, moedasGanhas,
            "Modo Onda — Mapa " + (mapaSobrevivenciaAtual + 1) + "  •  Ondas vencidas: " + ondaAtual + "/" + totalOndasSobrevivencia +
            "\nRecorde de ondas: " + Mathf.Max(PerfilManager.Instance.recordeOndasSobrevivencia, ProgressoOrbit.melhorOnda));
    }

    public void VoltarAoLobby()
    {
        CancelarCameraLentaGolpeFinal();
        LimparUnidadesEProjeteisDaArena();
        jogoEmAndamento = false;
        partidaFinalizada = false;
        Time.timeScale = 0f;
        MapaTerrenoOrbit.RestaurarClimaPadrao();
        EfeitosOrbit.LimparFlashTela();

        // Chão plano de volta para o fundo do lobby/vitrine.
        if (chaoPlaneOriginal == null) chaoPlaneOriginal = GameObject.Find("Plane");
        if (chaoPlaneOriginal != null) chaoPlaneOriginal.SetActive(true);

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

                PerfilManager.Instance.RegistrarVitoriaFaseLabirinto(dificuldadeAtual, faseCampanhaAtual);
            }

            PerfilManager.Instance.AdicionarMoedas(moedasGanhas);
            proximaFaseDisponivel = (modoSelecionado == ModoJogo.CampanhaFases && faseCampanhaAtual < 10);

            string detalhe = modoSelecionado == ModoJogo.CampanhaFases
                ? "Modo Labirinto — Fase " + faseCampanhaAtual + "/10" +
                  (proximaFaseDisponivel ? "\nPróxima fase liberada: " + (faseCampanhaAtual + 1) : "\nVocê fechou este nível do Labirinto!")
                : "Modo Livre — Mapa " + (mapaBatalhaLivreAtual + 1);
            detalhe += "\nCasinhas dominadas (total): " + ProgressoOrbit.basesDominadas;

            FinalizarPartida("VITÓRIA!" + textoExtraBrinde, true, moedasGanhas, detalhe);
        }
        else if (donoDaBaseDestruida == BaseController.Dono.Jogador)
        {
            int moedasConsolacao = (modoSelecionado == ModoJogo.Sobrevivencia) ? (ondaAtual * 45) : 35;
            if (modoSelecionado == ModoJogo.Sobrevivencia && ondaAtual > PerfilManager.Instance.recordeOndasSobrevivencia)
                PerfilManager.Instance.recordeOndasSobrevivencia = ondaAtual;

            PerfilManager.Instance.AdicionarMoedas(moedasConsolacao);

            string detalhe = modoSelecionado == ModoJogo.Sobrevivencia
                ? "Modo Onda — Mapa " + (mapaSobrevivenciaAtual + 1) + "  •  Resistiu até a onda " + ondaAtual + "/" + totalOndasSobrevivencia +
                  "\nRecorde de ondas: " + Mathf.Max(PerfilManager.Instance.recordeOndasSobrevivencia, ProgressoOrbit.melhorOnda)
                : modoSelecionado == ModoJogo.CampanhaFases
                    ? "Modo Labirinto — Fase " + faseCampanhaAtual + "/10\nDomine as casinhas antes de atacar a base central."
                    : "Modo Livre — Mapa " + (mapaBatalhaLivreAtual + 1);

            FinalizarPartida(
                modoSelecionado == ModoJogo.Sobrevivencia
                    ? "BASE DESTRUÍDA! Você resistiu até a Onda " + ondaAtual + " de " + totalOndasSobrevivencia + "!"
                    : "DERROTA! Sua Base Central caiu.",
                false, moedasConsolacao, detalhe);
        }
    }

    private void FinalizarPartida(string mensagem, bool vitoria, int moedasGanhas, string detalhe)
    {
        jogoEmAndamento = false;
        partidaFinalizada = true;
        mensagemFinal = mensagem;
        vitoriaUltimaPartida = vitoria;
        moedasGanhasUltimaPartida = moedasGanhas;
        detalheFimPartida = detalhe;

        int modo = modoSelecionado == ModoJogo.CampanhaFases ? 1
                 : modoSelecionado == ModoJogo.Sobrevivencia ? 2 : 0;
        ProgressoOrbit.RegistrarFimDePartida(vitoria, modo, moedasGanhas, ondaAtual);
        SonsOrbit.Tocar(vitoria ? SonsOrbit.Som.Vitoria : SonsOrbit.Som.Derrota, 0.95f);

        // Golpe final em câmera lenta breve; ao terminar, congela em 0
        // como antes e a tela de fim aparece. Na derrota é mais curto e
        // menos lento (tom sóbrio, sem comemoração).
        IniciarCameraLentaGolpeFinal(vitoria);
    }

    private void IniciarCameraLentaGolpeFinal(bool vitoria)
    {
        OpcoesOrbit.GarantirCarregado();

        duracaoCameraLenta = vitoria ? 0.95f : 0.55f;
        escalaCameraLenta = vitoria ? 0.22f : 0.40f;

        // Acessibilidade/qualidade: efeito mais curto e suave.
        if (OpcoesOrbit.reduzirTremida)
        {
            duracaoCameraLenta *= 0.55f;
            escalaCameraLenta = Mathf.Min(0.55f, escalaCameraLenta + 0.18f);
        }
        if (OpcoesOrbit.qualidadeGrafica <= 0)
            duracaoCameraLenta *= 0.8f;

        if (duracaoCameraLenta <= 0.05f)
        {
            cameraLentaAtiva = false;
            instantePainelFim = Time.unscaledTime;
            Time.timeScale = 0f;
            return;
        }

        // Só captura o valor original fora do efeito (nunca o já reduzido).
        if (!cameraLentaAtiva)
            fixedDeltaOriginal = Time.fixedDeltaTime > 0.0001f ? Time.fixedDeltaTime : 0.02f;
        tempoRestanteCameraLenta = duracaoCameraLenta;
        instantePainelFim = Time.unscaledTime + duracaoCameraLenta;
        cameraLentaAtiva = true;
        // Começa em 1 e o Update desacelera suave até a escala lenta.
        Time.timeScale = 1f;
        Time.fixedDeltaTime = fixedDeltaOriginal;
    }

    private void AtualizarCameraLentaGolpeFinal()
    {
        tempoRestanteCameraLenta -= Time.unscaledDeltaTime;

        if (tempoRestanteCameraLenta <= 0f)
        {
            cameraLentaAtiva = false;
            tempoRestanteCameraLenta = 0f;
            instantePainelFim = Time.unscaledTime;
            Time.fixedDeltaTime = fixedDeltaOriginal;
            Time.timeScale = 0f;
            return;
        }

        // Entra rápido no lento, segura e desacelera até o congelamento
        // da tela de fim (sem salto brusco de velocidade).
        float progresso = ProgressoCameraLentaGolpeFinal;
        float escala;
        if (progresso < 0.15f)
            escala = Mathf.Lerp(1f, escalaCameraLenta, progresso / 0.15f);
        else if (progresso > 0.70f)
            escala = Mathf.Lerp(escalaCameraLenta, 0f, (progresso - 0.70f) / 0.30f);
        else
            escala = escalaCameraLenta;

        Time.timeScale = escala;
        Time.fixedDeltaTime = fixedDeltaOriginal * Mathf.Max(escala, 0.01f);
    }

    // Cancela a câmera lenta e devolve o relógio ao estado certo:
    // congelado (0) se a partida já terminou (lobby/tela de fim), normal
    // (1) se há partida em andamento. Quem chama ainda define o
    // timeScale do seu fluxo logo em seguida. Sem isto, sair/reiniciar
    // no meio do efeito poderia congelar a partida seguinte.
    private void CancelarCameraLentaGolpeFinal()
    {
        if (!cameraLentaAtiva) return;
        cameraLentaAtiva = false;
        tempoRestanteCameraLenta = 0f;
        Time.fixedDeltaTime = fixedDeltaOriginal;
        Time.timeScale = partidaFinalizada ? 0f : 1f;
    }

    void OnDisable()
    {
        // Se o objeto for desligado no meio do efeito, o Update para:
        // restaura o relógio aqui para o jogo nunca ficar preso no lento.
        CancelarCameraLentaGolpeFinal();
    }
}