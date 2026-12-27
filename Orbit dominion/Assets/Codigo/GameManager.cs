using System.Collections;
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
        [Tooltip("Ligado: o mapa nasce com relevo de morros, estradas ligando os postos avançados e decorações do bioma. " +
                 "Desligado: volta ao chão plano antigo com a textura do materialChao.")]
        public bool usarTerrenoGerado = true;
        [Tooltip("Altura máxima dos morros. -1 = altura padrão do bioma. 0 = plano (só estradas).")]
        public float alturaMorros = -1f;
        [Tooltip("Semente do desenho dos morros/decorações. 0 = automática por mapa. Troque para mudar o mapa.")]
        public int sementeMapa = 0;
        [Tooltip("Quantidade de decorações (árvores, pedras, cristais...). Some se houver grupoCenarioManualNaCena.")]
        public int quantidadeDecoracoes = 90;
        [Tooltip("Largura da estrada que liga os postos avançados.")]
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

    // ---- Campanha: regras num lugar só (HUD e partida leem daqui,
    // para o card da preparação nunca prometer bioma/recompensa
    // diferentes dos da batalha) ----
    public const int TotalFasesCampanha = 30;

    // Fase -> mapa/bioma: 1 Planície, 2 Deserto, 3 Base Lunar,
    // 4 Pântano, 5 Cratera (mini-chefe), 6..10 repete a volta e
    // o chefe final (10) cai na Cratera de novo. Antes era
    // fase % 5: a Fase 1 caía no Deserto e os chefes (5/10) na
    // Planície, diferente do card da tela de preparação.
    // 6 mapas proprios de chefe/subchefe (indices 5..10):
    // subchefe nas fases 5/15/25, chefe nas 10/20/30, cada
    // um com mapa unico. Fases comuns giram os 5 mapas.
    public static readonly string[] NomesMapasChefe = {
        "Arena Sombria do Subchefe", "Trono da Cratera do Chefe",
        "Deserto do Eclipse do Subchefe", "Base Lunar Negra do Chefe",
        "Pantano Venenoso do Subchefe", "Nucleo Vulcanico do Chefe Final" };
    public static int IndiceMapaCampanha(int fase)
    {
        int f = Mathf.Clamp(fase, 1, TotalFasesCampanha);
        if (f % 5 == 0) return 4 + f / 5;
        return (f - 1) % 5;
    }
    public static bool EhSubchefeCampanha(int fase) => fase % 10 == 5;
    public static bool EhChefeCampanha(int fase) => fase % 10 == 0 && fase > 0;

    // Marcador das fases de chefe (5 mini, 10 final): hoje é a
    // base/IA/comandante reforçados; chefe de verdade (modelo
    // próprio, 6 chefes) é plano futuro estacionado do Edlu —
    // quando ele mandar, é aqui que o gancho entra (os campos
    // cenaMiniChefeCampanha/cenaChefeCampanha já existem, vazios).
    public static bool EhFaseChefeCampanha(int fase) =>
        fase > 0 && fase % 5 == 0;

    // Moedas da vitória na Campanha: base por dificuldade/fase +
    // bônus de chefe. Repetir fase já concluída paga 40%
    // (arredondado de 5 em 5): avançar vale mais que farmar a
    // Fase 1, e o card mostra este mesmo número.
    public static int RecompensaMoedasCampanha(
        int dificuldade, int fase, bool primeiraVez)
    {
        int dif = Mathf.Clamp(dificuldade, 0, 2);
        int f = Mathf.Clamp(fase, 1, TotalFasesCampanha);
        int total = 100 + dif * 60 + f * 25;
        if (EhSubchefeCampanha(f)) total += 150;
        else if (EhChefeCampanha(f)) total += 350;
        if (!primeiraVez)
            total = Mathf.Max(25, Mathf.RoundToInt(total * 0.4f / 5f) * 5);
        return total;
    }

    // Moedas do Modo Livre num lugar só (preparação e fim de
    // partida leem daqui, para a pílula/faixa da tela nunca
    // prometerem valor diferente do pago): vitória por
    // dificuldade e consolação da derrota acompanhando a
    // dificuldade (antes era 35 fixo: cair no Avançado pagava
    // o mesmo que cair no Fácil).
    public static int RecompensaMoedasLivre(int dificuldade) =>
        120 + Mathf.Clamp(dificuldade, 0, 2) * 50;

    public static int ConsolacaoMoedasLivre(int dificuldade) =>
        25 + Mathf.Clamp(dificuldade, 0, 2) * 10;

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
    // Bônus de energia da última onda vencida (o HUD mostra no
    // preparo seguinte; 0 no preparo inicial).
    public int bonusEnergiaUltimaOnda = 0;
    // Total de inimigos da onda atual (com chefes) e fila de
    // nascimento escalonado: a onda inteira nascia num quadro só
    // (30 FBX de uma vez na onda 10 = engasgo no Xbox e bolo
    // grudado no portal). Agora entra 1 a cada 0,3 s; quem ainda
    // não nasceu conta como restante, então a onda nunca fecha
    // no meio do nascimento.
    public int totalInimigosOndaAtual = 0;
    private readonly List<int> tiposPendentesOnda =
        new List<int>(32);
    private readonly List<BaseController> portaisPendentesOnda =
        new List<BaseController>(32);
    private float cronometroSpawnOnda = 0f;
    private const float IntervaloSpawnOnda = 0.3f;

    [Header("Bases do Mapa")]
    public BaseController[] todasAsBases;
    private List<BaseController> basesOriginaisDaCena = new List<BaseController>();
    // Identidade das duas centrais da cena (esquerda = jogador,
    // direita = inimigo), guardada no Awake. Sem isto a partida
    // identificava as centrais pela posição X atual — e depois
    // de uma Sobrevivência (central do jogador movida para o
    // centro do mapa, x = 0) o próximo Livre/Campanha tratava a
    // central do jogador como inimiga e a deixava no meio do
    // mapa, sem reposicionar nem reativar o dono certo.
    private BaseController baseCentralJogadorOriginal;
    private BaseController baseCentralInimigaOriginal;
    private List<GameObject> elementosMapaGerado = new List<GameObject>();
    private GameObject chaoPlaneOriginal;

    private bool jogoEmAndamento = false;
    private bool partidaFinalizada = false;
    private string mensagemFinal = "";

    // Alerta de base sob ataque (HUD: banner + minimapa + seta na borda)
    private BaseController baseSobAtaque;
    private float alertaBaseAteQuando = 0f;

    // Aviso curto de limite de manutencao (upkeep) recusando uma
    // encomenda manual: o HUD desenha a plaquinha padrao acima
    // dos cards por alguns segundos (sem tela nova). Guardado
    // aqui porque quem recusa e a base (BaseController) e quem
    // desenha e o HUD; a fila automatica nao registra aviso
    // (espera calada, igual a sem energia).
    public float avisoManutencaoAteQuando = 0f;
    public int avisoManutencaoUsadas = 0;
    public int avisoManutencaoTeto = 0;

    public void RegistrarAvisoLimiteManutencao(
        int usadas, int teto)
    {
        if (!jogoEmAndamento) return;
        avisoManutencaoUsadas = usadas;
        avisoManutencaoTeto = teto;
        avisoManutencaoAteQuando = Time.unscaledTime + 2.8f;
    }

    // Aviso curto da captura por infantaria (neutralizou /
    // dominou / perdeu / recuperou): mesma plaquinha do HUD
    // do limite de manutencao, texto por chave no
    // IdiomaOrbit (PT/EN/ES). Quem registra e o
    // BaseController; positivo pinta a faixa de ciano,
    // negativo de vermelho.
    public string avisoCapturaChave = "";
    public bool avisoCapturaPositivo = true;
    public float avisoCapturaAteQuando = 0f;

    public void RegistrarAvisoCaptura(string chave, bool positivo)
    {
        if (!jogoEmAndamento || string.IsNullOrEmpty(chave)) return;
        avisoCapturaChave = chave;
        avisoCapturaPositivo = positivo;
        avisoCapturaAteQuando = Time.unscaledTime + 3.4f;
    }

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

    // Tela de carregamento ao INICIAR a partida (todos os modos e a
    // Próxima Fase) e ao SAIR dela de volta ao lobby (pausa e fim de
    // partida incluídos): a geração do mapa/textura do chão, que
    // antes travava a entrada num quadro só (principalmente no Xbox),
    // agora roda fatiada em corrotina atrás da tela do HUD; na saída,
    // a desmontagem da partida/restauração do lobby vai em etapas do
    // mesmo jeito. Enquanto Carregando estiver ligado:
    // jogoEmAndamento fica desligado (nenhuma unidade/HUD de batalha
    // responde), o relógio fica em 0, pausa/sair/iniciar de novo são
    // bloqueados e o controle só é liberado quando o trabalho
    // termina de verdade.
    public bool Carregando { get; private set; }
    // true quando o carregamento é a volta ao lobby (título da tela).
    public bool CarregandoParaLobby { get; private set; }
    // Fração real já gerada (0..1), nunca anda para trás.
    public float ProgressoCarregamento { get; private set; }
    // Nome da etapa atual ("Pintando o chão do bioma..." etc.).
    public string EtapaCarregamento { get; private set; } = "";
    // Entrada: "Modo Livre — Mapa 1" / "Modo Campanha — Fase 3/10" /
    // "Modo Sobrevivência — Mapa 2". Saída: "Voltando ao lobby".
    public string DescricaoCarregamento { get; private set; } = "";
    // Muda a cada carregamento: o HUD usa para sortear uma nave/dica
    // novas uma única vez por tela (não a cada quadro).
    public int SorteioCarregamento { get; private set; }

    private void DefinirProgressoCarregamento(float fracao, string etapa)
    {
        ProgressoCarregamento = Mathf.Max(ProgressoCarregamento,
            Mathf.Clamp01(fracao));
        if (!string.IsNullOrEmpty(etapa))
            EtapaCarregamento = etapa;
    }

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

    // Posto neutralizado/capturado nao esta mais "sob
    // ataque": sem limpar, o banner ficava apontando p/ um
    // posto ja em disputa (ou ja do outro dono) por ate 4 s.
    public void LimparAlertaBase(BaseController b)
    {
        if (b != null && baseSobAtaque == b)
        {
            baseSobAtaque = null;
            alertaBaseAteQuando = 0f;
        }
    }

    public Vector2 TamanhoMapaAtual() => tamanhoMundoMapa;

    public string NomeModoAtual()
    {
        if (modoSelecionado == ModoJogo.CampanhaFases) return "Campanha";
        if (modoSelecionado == ModoJogo.Sobrevivencia) return "Sobrevivência";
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
        if (modoSelecionado == ModoJogo.CampanhaFases &&
            faseCampanhaAtual < TotalFasesCampanha)
            IniciarModoCampanha(dificuldadeAtual, faseCampanhaAtual + 1);
    }

    void Awake()
    {
        Instance = this;
        GarantirUmAudioListener();
        if (todasAsBases != null)
            basesOriginaisDaCena = new List<BaseController>(todasAsBases);

        List<BaseController> centraisDaCena = new List<BaseController>();
        foreach (BaseController b in basesOriginaisDaCena)
            if (b != null && b.ehBaseCentral) centraisDaCena.Add(b);
        centraisDaCena.Sort((a, b) =>
            a.transform.position.x.CompareTo(b.transform.position.x));
        if (centraisDaCena.Count > 0)
            baseCentralJogadorOriginal = centraisDaCena[0];
        if (centraisDaCena.Count > 1)
            baseCentralInimigaOriginal =
                centraisDaCena[centraisDaCena.Count - 1];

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
        if (skinEq != null && skinEq.numeroSkin > 0)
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

        // Gerando o mapa atrás da tela de carregamento: nada de renda,
        // preparo de onda ou fim de partida até liberar o controle.
        if (Carregando) return;

        if (!jogoEmAndamento) return;

        if (modoSelecionado == ModoJogo.Sobrevivencia)
        {
            if (emFaseDePreparo)
            {
                tempoPreparoRestante -= Time.deltaTime;

                // [View] no controle (ou Enter) inicia a onda ja.
                // A trava é o deltaTime, não o timeScale: o Enter
                // que confirma CONTINUAR na pausa despausa no HUD
                // e, se este Update rodasse depois no mesmo quadro,
                // o mesmo toque lançava a onda sem querer. No
                // quadro em que despausa o deltaTime ainda é 0.
                Gamepad controlePreparo = Gamepad.current;
                // Enter do teclado numerico e [View] pelo legado
                // tambem valem (mesmo padrao dual dos outros botoes).
                bool iniciarJa = Input.GetKeyDown(KeyCode.Return)
                    || Input.GetKeyDown(KeyCode.KeypadEnter)
                    || Input.GetKeyDown(KeyCode.JoystickButton6)
                    || (controlePreparo != null
                        && controlePreparo.selectButton.wasPressedThisFrame);
                if (tempoPreparoRestante <= 0f
                    || (iniciarJa && Time.deltaTime > 0f))
                {
                    ondaAtual++;
                    if (LancarOndaSobrevivencia())
                    {
                        emFaseDePreparo = false;
                        ProgressoOrbit.RegistrarOndaAlcancada(ondaAtual);
                        SonsOrbit.Tocar(SonsOrbit.Som.Alerta, 0.8f);
                    }
                    else
                    {
                        // Sem portal em campo (cena sem posto): não
                        // finge onda vazia vencida nem entrega a
                        // vitória de graça; volta ao preparo e
                        // tenta de novo em 5 s.
                        ondaAtual--;
                        tempoPreparoRestante = 5f;
                        Debug.LogWarning("[Orbit] Sobrevivência sem " +
                            "portal de invasão em campo; onda adiada.");
                    }
                }
                // Gerador solto rende tambem no preparo (ele ja
                // foi pago e o preparo e finito: esperar rende
                // um pouco, comecar ja rende a onda). A renda da
                // base continua 0 aqui, como sempre.
                cronometroRenda += Time.deltaTime;
                if (cronometroRenda >= 1f)
                {
                    cronometroRenda = 0f;
                    recursosJogador += RendaGeradoresPorSegundo(
                        BaseController.Dono.Jogador);
                }
                return;
            }

            ProcessarSpawnOndaPendente();

            cronometroRenda += Time.deltaTime;
            if (cronometroRenda >= 1f)
            {
                cronometroRenda = 0f;
                recursosJogador += RendaSobrevivenciaPorSegundo()
                    + RendaGeradoresPorSegundo(
                        BaseController.Dono.Jogador);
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
                    bonusEnergiaUltimaOnda = bonusOnda;
                    recursosJogador += bonusOnda;
                    SonsOrbit.Tocar(SonsOrbit.Som.Compra, 0.7f);
                    emFaseDePreparo = true;
                    tempoPreparoRestante = Mathf.Max(1f, tempoPreparoEntreOndas);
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

    // Executa DEPOIS do movimento. No terreno gerado, tropas e
    // guardas já acompanham o relevo no próprio Update
    // (AjustarAlturaNoRelevo, mesma fórmula) — repetir a varredura
    // aqui custava uma segunda passagem por todas as unidades a
    // cada quadro. Só no Terrain exclusivo do mapa (manual, sem
    // terreno gerado) esta passagem continua necessária, porque o
    // AjustarAlturaNoRelevo delas só conhece o terreno gerado.
    void LateUpdate()
    {
        if (!jogoEmAndamento) return;
        if (!MapaTerrenoOrbit.TerrenoAtivo && terrainExclusivoAtivo == null) return;

        if (terrainExclusivoAtivo != null)
        {
            foreach (TropaController t in RegistroOrbit.Tropas)
            {
                if (t == null || t.sendoCarregada) continue;
                Vector3 p = t.transform.position;
                p.y = Mathf.MoveTowards(p.y, AlturaSoloAtual(p) + 0.5f,
                    3.5f * Time.deltaTime);
                t.transform.position = p;
            }

            foreach (GuardaNeutro g in RegistroOrbit.Guardas)
            {
                if (g == null) continue;
                Vector3 p = g.transform.position;
                p.y = Mathf.MoveTowards(p.y, AlturaSoloAtual(p) + 0.5f,
                    3.5f * Time.deltaTime);
                g.transform.position = p;
            }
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

    // Contagem com cache de 0,25 s: era varrida a cada quadro no
    // Update da Sobrevivência E a cada OnGUI pelo título do modo.
    // O fim da onda atrasa no máximo esse tick. LancarOnda-
    // Sobrevivencia invalida o cache para a onda nova não nascer
    // "já vencida" com a contagem zerada do preparo.
    private int inimigosVivosCache = 0;
    private float proximaContagemInimigos = 0f;

    // Restantes da onda = vivos em campo + ainda na fila de
    // nascimento escalonado. É esta conta que fecha a onda e que
    // o HUD mostra (barra vermelha/cartão/título).
    private int ContarInimigosVivosNaArena()
    {
        if (Time.time < proximaContagemInimigos)
            return inimigosVivosCache + tiposPendentesOnda.Count;
        proximaContagemInimigos = Time.time + 0.25f;
        int vivos = 0;
        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t != null && t.dono == BaseController.Dono.Inimigo) vivos++;
        }
        inimigosVivosCache = vivos;
        return vivos + tiposPendentesOnda.Count;
    }

    public int InimigosRestantesSobrevivencia() =>
        ContarInimigosVivosNaArena();

    // Renda da Sobrevivência: a da base central nos outros modos
    // (18, +50% por nível: 18/27/36), só durante a onda — no
    // preparo continua 0, para esperar não virar farm e o
    // [View]/Enter seguir valendo. Antes era 14 fixo: menos que
    // a central do Livre e evoluir a base não rendia nada aqui
    // (sem postos para dominar, a central é a única renda).
    public int RendaSobrevivenciaPorSegundo()
    {
        if (todasAsBases != null)
        {
            foreach (BaseController b in todasAsBases)
            {
                if (b != null && b.ehBaseCentral &&
                    b.dono == BaseController.Dono.Jogador)
                    return 18 + 9 * (Mathf.Clamp(b.nivelBase, 1, 3) - 1);
            }
        }
        return 18;
    }

    // Nascimento escalonado da onda (1 a cada 0,3 s, na ordem e
    // nos portais sorteados no lançamento).
    private void ProcessarSpawnOndaPendente()
    {
        if (tiposPendentesOnda.Count == 0) return;
        cronometroSpawnOnda += Time.deltaTime;
        while (tiposPendentesOnda.Count > 0 &&
               cronometroSpawnOnda >= IntervaloSpawnOnda)
        {
            cronometroSpawnOnda -= IntervaloSpawnOnda;
            int tipo = tiposPendentesOnda[0];
            BaseController portal = portaisPendentesOnda[0];
            tiposPendentesOnda.RemoveAt(0);
            portaisPendentesOnda.RemoveAt(0);
            if (portal != null)
                portal.SpawnarUnidadePorTipo(tipo);
        }
    }

    private void LimparOndaPendente()
    {
        tiposPendentesOnda.Clear();
        portaisPendentesOnda.Clear();
        cronometroSpawnOnda = 0f;
    }

    // Sem alocar array novo a cada chamada (o HUD chama por OnGUI).
    private static readonly string[] NomesDificuldade =
        { "Fácil", "Normal", "Avançado" };

    // Título em cache: o HUD pede por OnGUI (2+ vezes por quadro)
    // e a string só muda quando um destes campos muda.
    private string tituloModoCache = null;
    private ModoJogo tituloModoCacheModo;
    private int tituloModoCacheA = int.MinValue;
    private int tituloModoCacheB = int.MinValue;
    private int tituloModoCacheC = int.MinValue;
    private bool tituloModoCachePreparo = false;

    public string ObterTituloModoAtual()
    {
        string[] nomesDif = NomesDificuldade;
        if (modoSelecionado == ModoJogo.CampanhaFases)
        {
            if (tituloModoCache != null &&
                tituloModoCacheModo == modoSelecionado &&
                tituloModoCacheA == faseCampanhaAtual &&
                tituloModoCacheB == dificuldadeAtual)
                return tituloModoCache;
            string tagChefe = EhSubchefeCampanha(faseCampanhaAtual) ? " [SUBCHEFE]" : (EhChefeCampanha(faseCampanhaAtual) ? " [CHEFE]" : "");
            tituloModoCache = "CAMPANHA (" + nomesDif[Mathf.Clamp(dificuldadeAtual, 0, 2)] + ") — FASE " + faseCampanhaAtual + "/" + TotalFasesCampanha + tagChefe;
            tituloModoCacheModo = modoSelecionado;
            tituloModoCacheA = faseCampanhaAtual;
            tituloModoCacheB = dificuldadeAtual;
            tituloModoCacheC = int.MinValue;
            return tituloModoCache;
        }
        if (modoSelecionado == ModoJogo.Sobrevivencia)
        {
            if (emFaseDePreparo)
            {
                int segPrep = Mathf.CeilToInt(tempoPreparoRestante);
                int proxOnda = ondaAtual + 1;
                if (tituloModoCache != null &&
                    tituloModoCacheModo == modoSelecionado &&
                    tituloModoCacheA == proxOnda &&
                    tituloModoCacheB == segPrep &&
                    tituloModoCacheC == totalOndasSobrevivencia &&
                    tituloModoCachePreparo)
                    return tituloModoCache;
                // Sem prompt aqui: a caixa de preparo do HUD já
                // mostra [View] ou [Enter] pelo último dispositivo;
                // este título mostrava os dois sempre.
                tituloModoCache = "PREPARO ONDA " + proxOnda + "/" + totalOndasSobrevivencia + " (" + segPrep + "s) — POSICIONE SEUS SOLDADOS!";
                tituloModoCacheModo = modoSelecionado;
                tituloModoCacheA = proxOnda;
                tituloModoCacheB = segPrep;
                tituloModoCacheC = totalOndasSobrevivencia;
                tituloModoCachePreparo = true;
                return tituloModoCache;
            }
            int vivos = ContarInimigosVivosNaArena();
            if (tituloModoCache != null &&
                tituloModoCacheModo == modoSelecionado &&
                tituloModoCacheA == ondaAtual &&
                tituloModoCacheB == vivos &&
                tituloModoCacheC == mapaSobrevivenciaAtual &&
                !tituloModoCachePreparo)
                return tituloModoCache;
            tituloModoCache = "SOBREVIVÊNCIA (Mapa " + (mapaSobrevivenciaAtual + 1) + ") — ONDA " + ondaAtual + "/" + totalOndasSobrevivencia + " (Inimigos: " + vivos + ")";
            tituloModoCacheModo = modoSelecionado;
            tituloModoCacheA = ondaAtual;
            tituloModoCacheB = vivos;
            tituloModoCacheC = mapaSobrevivenciaAtual;
            tituloModoCachePreparo = false;
            return tituloModoCache;
        }
        if (tituloModoCache != null &&
            tituloModoCacheModo == modoSelecionado &&
            tituloModoCacheA == mapaBatalhaLivreAtual &&
            tituloModoCacheB == dificuldadeAtual)
            return tituloModoCache;
        tituloModoCache = "LIVRE — Mapa " + (mapaBatalhaLivreAtual + 1) + " (" + nomesDif[Mathf.Clamp(dificuldadeAtual, 0, 2)] + ")";
        tituloModoCacheModo = modoSelecionado;
        tituloModoCacheA = mapaBatalhaLivreAtual;
        tituloModoCacheB = dificuldadeAtual;
        tituloModoCacheC = int.MinValue;
        return tituloModoCache;
    }

    public void IniciarModoBatalhaLivre(int mapaIndex, int dificuldade)
    {
        // Já gerando uma partida: ignora (clique/toque repetido não
        // reinicia a geração nem troca o modo no meio dela).
        if (Carregando) return;
        CancelarCameraLentaGolpeFinal();
        modoSelecionado = ModoJogo.BatalhaLivre;
        // Trava de sanidade igual à da Campanha/Sobrevivência:
        // mapa/dificuldade fora da faixa quebravam o título da
        // batalha (índice da dificuldade) e a cena opcional
        // (índice negativo passava no teste de tamanho).
        mapaBatalhaLivreAtual = Mathf.Clamp(mapaIndex, 0, 4);
        mapaIndex = mapaBatalhaLivreAtual;
        dificuldadeAtual = Mathf.Clamp(dificuldade, 0, 2);

        if (cenasBatalhaLivre != null && mapaIndex < cenasBatalhaLivre.Length && !string.IsNullOrEmpty(cenasBatalhaLivre[mapaIndex]))
        {
            SceneManager.LoadScene(cenasBatalhaLivre[mapaIndex]);
            return;
        }
        IniciarPartidaComPerfil();
    }

    public void IniciarModoCampanha(int nivelDificuldade, int fase)
    {
        if (Carregando) return;
        CancelarCameraLentaGolpeFinal();
        modoSelecionado = ModoJogo.CampanhaFases;
        // Trava de sanidade: fase/dificuldade fora da faixa (save
        // antigo, chamada errada) não podem quebrar título, IA
        // nem o registro de desbloqueio.
        dificuldadeAtual = Mathf.Clamp(nivelDificuldade, 0, 2);
        faseCampanhaAtual = Mathf.Clamp(fase, 1, TotalFasesCampanha);
        fase = faseCampanhaAtual;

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
        if (Carregando) return;
        CancelarCameraLentaGolpeFinal();
        modoSelecionado = ModoJogo.Sobrevivencia;
        mapaSobrevivenciaAtual = Mathf.Clamp(mapaIndex, 0, 4);
        mapaIndex = mapaSobrevivenciaAtual;
        totalOndasSobrevivencia =
            Mathf.Max(1, totalOndasSobrevivencia);
        ondaAtual = 0;
        emFaseDePreparo = true;
        tempoPreparoRestante = Mathf.Max(1f, tempoPreparoInicial);
        bonusEnergiaUltimaOnda = 0;
        totalInimigosOndaAtual = 0;
        LimparOndaPendente();

        if (cenasSobrevivencia != null && mapaIndex < cenasSobrevivencia.Length && !string.IsNullOrEmpty(cenasSobrevivencia[mapaIndex]))
        {
            SceneManager.LoadScene(cenasSobrevivencia[mapaIndex]);
            return;
        }
        IniciarPartidaComPerfil();
    }

    // " • Mapa 5: Cratera" da fase atual (vazio se a configuração
    // do mapa ainda não existir): a tela de carregamento mostra
    // o bioma que a batalha vai gerar de verdade.
    private string NomeMapaCampanhaAtual()
    {
        GarantirConfiguracoesDos5Mapas();
        int idx = IndiceMapaCampanha(faseCampanhaAtual);
        if (idx >= 5) return " \u2022 " + NomesMapasChefe[idx - 5];
        if (configuracoesDos5Mapas == null ||
            idx >= configuracoesDos5Mapas.Length ||
            configuracoesDos5Mapas[idx] == null ||
            string.IsNullOrEmpty(configuracoesDos5Mapas[idx].nomeMapa))
            return "";
        return " • " + configuracoesDos5Mapas[idx].nomeMapa;
    }

    // Nome do mapa do Livre como está na configuração dele
    // ("Mapa 3: Base Lunar"); vazio se ainda não existir.
    private string NomeMapaLivreAtual()
    {
        GarantirConfiguracoesDos5Mapas();
        int idx = Mathf.Clamp(mapaBatalhaLivreAtual, 0, 4);
        if (configuracoesDos5Mapas == null ||
            idx >= configuracoesDos5Mapas.Length ||
            configuracoesDos5Mapas[idx] == null ||
            string.IsNullOrEmpty(configuracoesDos5Mapas[idx].nomeMapa))
            return "Mapa " + (idx + 1);
        return configuracoesDos5Mapas[idx].nomeMapa;
    }

    private string NomeDificuldadeAtual() =>
        NomesDificuldade[Mathf.Clamp(dificuldadeAtual, 0, 2)];

    // Ponto único de entrada de partida (Livre, Labirinto, Onda e
    // Próxima Fase passam por aqui): liga a tela de carregamento na
    // hora e gera a partida em etapas na corrotina abaixo. O HUD lê
    // Carregando/ProgressoCarregamento/EtapaCarregamento e
    // desenha a nave aleatória, a barra e a dica.
    private void IniciarPartidaComPerfil()
    {
        if (Carregando) return;
        CancelarCameraLentaGolpeFinal();

        // Contadores de conquista/progresso salvam com trava
        // durante a partida; entrar em outra (próxima fase sem
        // passar pelo lobby) grava o que ficou pendente.
        ProgressoOrbit.SalvarAgora();

        Carregando = true;
        CarregandoParaLobby = false;
        ProgressoCarregamento = 0f;
        EtapaCarregamento = "Preparando a partida...";
        DescricaoCarregamento =
            modoSelecionado == ModoJogo.CampanhaFases
                ? "Modo Campanha — Fase " + faseCampanhaAtual + "/" +
                  TotalFasesCampanha + NomeMapaCampanhaAtual() +
                  (EhSubchefeCampanha(faseCampanhaAtual) ? " (Subchefe)"
                   : EhChefeCampanha(faseCampanhaAtual)
                       ? " (Chefe Final)" : "")
                : modoSelecionado == ModoJogo.Sobrevivencia
                    ? "Modo Sobrevivência — Mapa " + (mapaSobrevivenciaAtual + 1)
                    : "Modo Livre — " + NomeMapaLivreAtual() +
                      " (" + NomeDificuldadeAtual() + ")";
        SorteioCarregamento++;

        // Congelado e sem partida ativa durante a geração: nenhuma
        // unidade, renda, preparo de onda ou HUD de batalha responde
        // até a rotina liberar no fim.
        jogoEmAndamento = false;
        partidaFinalizada = false;
        Time.timeScale = 0f;

        StartCoroutine(RotinaIniciarPartidaComPerfil());
    }

    // A mesma montagem de partida de sempre, fatiada com yield entre
    // as etapas (progresso real entre parênteses): limpar a arena
    // (0,04), perfil/materiais (0,06), mapa inteiro — relevo, textura
    // do chão, estradas, decorações — (0,06–0,88, via
    // ConfigurarMapaPorModoRotina), bases/defensores (0,93),
    // comandantes (0,97) e liberação do controle (1).
    private IEnumerator RotinaIniciarPartidaComPerfil()
    {
        // Dois quadros de respiro antes do primeiro trecho pesado:
        // garante que a tela de carregamento já desenhou (o clique que
        // iniciou pode ter vindo do OnGUI, com o menu ainda na tela).
        yield return null;
        yield return null;

        LimparUnidadesEProjeteisDaArena();
        DefinirProgressoCarregamento(0.04f, "Limpando a arena...");
        // Um quadro para os Destroy acima acontecerem de verdade
        // antes de montar a partida nova por cima.
        yield return null;

        baseSobAtaque = null;
        alertaBaseAteQuando = 0f;
        avisoManutencaoAteQuando = 0f;
        avisoManutencaoUsadas = 0;
        avisoManutencaoTeto = 0;
        avisoCapturaChave = "";
        avisoCapturaPositivo = true;
        avisoCapturaAteQuando = 0f;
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

        DefinirProgressoCarregamento(0.06f, "Preparando o mapa...");
        IEnumerator rotinaMapa = ConfigurarMapaPorModoRotina();
        while (rotinaMapa.MoveNext())
            yield return rotinaMapa.Current;

        // Bases de volta ao estado inicial + defensores dos postos
        // neutros (plugar os modelos pode custar: respiro por base se
        // o trecho passar do orçamento, igual à geração do mapa).
        DefinirProgressoCarregamento(0.88f, "Chamando os defensores...");
        float inicioTrecho = Time.realtimeSinceStartup;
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
            // Cronômetros/última encomenda da partida anterior
            // não vazam para esta (creep/torre nascendo no
            // primeiro segundo, [R3] repetindo tropa velha).
            b.ReiniciarCronometrosPartida();
            b.AtualizarStatusPorNivel();

            if (b.dono == BaseController.Dono.Neutro && !b.ehBaseCentral)
            {
                b.CriarDefensoresNeutros(4);
                // Campanha: guarda do posto acompanha a fase
                // (+5% de vida/dano por fase; Fase 10 = +45%).
                // Antes era o mesmo guarda da Fase 1 até a 10.
                if (modoSelecionado == ModoJogo.CampanhaFases)
                {
                    float multGuarda = 1f +
                        Mathf.Min(faseCampanhaAtual - 1, 19) * 0.05f;
                    foreach (GuardaNeutro g in b.defensoresVivos)
                    {
                        if (g == null) continue;
                        g.vidaMaxima *= multGuarda;
                        g.vidaAtual = g.vidaMaxima;
                        g.dano *= multGuarda;
                    }
                }
            }

            if (Time.realtimeSinceStartup - inicioTrecho > 0.012f)
            {
                yield return null;
                inicioTrecho = Time.realtimeSinceStartup;
            }
        }
        DefinirProgressoCarregamento(0.93f, "Posicionando os comandantes...");
        yield return null;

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
            liderJog.ReiniciarParaPartida();
            liderJog.AplicarDadosDoPerfil(liderEq, skinEq, matJog);
        }
        DefinirProgressoCarregamento(0.97f, "Posicionando os comandantes...");
        yield return null;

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

                // Dificuldade crescente sem degrau absurdo: antes
                // a Fase 10 multiplicava 1,75x por cima de tudo
                // (comandante com 4,55x de vida e 637 de energia
                // inicial no Avançado — exército instantâneo).
                // Agora a fase soma 0,09 e o chefe multiplica
                // 1,15x (mini) / 1,25x (final); a energia inicial
                // acompanha só 60% do multiplicador.
                float multDif = 1f + dificuldadeAtual * 0.35f;
                if (modoSelecionado == ModoJogo.CampanhaFases)
                {
                    multDif += Mathf.Min(faseCampanhaAtual - 1, 19) * 0.09f;
                    if (EhSubchefeCampanha(faseCampanhaAtual)) multDif *= 1.15f;
                    if (EhChefeCampanha(faseCampanhaAtual))
                        multDif *= 1.25f;
                }
                liderIni.vidaMaxima = 280f * multDif;
                liderIni.vidaAtual = liderIni.vidaMaxima;
                recursosInimigo = Mathf.RoundToInt(
                    140f * (1f + (multDif - 1f) * 0.6f));
                // IA inimiga: zera intenção/objetivos/recargas da
                // partida anterior e relê dificuldade/fase atuais.
                liderIni.ReiniciarParaPartida();
            }
        }

        // Barra cheia por um quadro e só então libera: relógio,
        // partida ativa e fim do carregamento no mesmo instante, para
        // o HUD trocar da tela de carregamento direto para a batalha
        // (sem piscar menu/HUD de batalha antes da hora).
        DefinirProgressoCarregamento(1f, "Pronto!");
        yield return null;

        Time.timeScale = 1f;
        jogoEmAndamento = true;
        partidaFinalizada = false;
        Carregando = false;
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

    // Monta o mapa do modo em etapas atrás da tela de carregamento
    // (progresso geral da partida): preparo/clima/posições das bases
    // até 0,10, geração do terreno (ou dos modelos exclusivos) de
    // 0,10 a 0,84 e assentamento/orientação/paredes até 0,88. A
    // montagem é a mesma de sempre, na mesma ordem — só fatiada.
    private IEnumerator ConfigurarMapaPorModoRotina()
    {
        GarantirConfiguracoesDos5Mapas();

        int temaMapa = (modoSelecionado == ModoJogo.BatalhaLivre) ? mapaBatalhaLivreAtual
                     : (modoSelecionado == ModoJogo.Sobrevivencia) ? mapaSobrevivenciaAtual
                     : IndiceMapaCampanha(faseCampanhaAtual);

        int idxMapa = Mathf.Clamp(temaMapa >= 5 ? MapaTerrenoOrbit.BiomaBaseMapaChefe(temaMapa) : temaMapa, 0, configuracoesDos5Mapas.Length - 1);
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
            MapaTerrenoOrbit.AplicarClimaBioma(temaMapa);
        }

        // 4. Posiciona Bases Centrais e Postos proporcionalmente ao novo tamanho do mapa
        List<BaseController> listaBases = new List<BaseController>(basesOriginaisDaCena);
        BaseController modeloPosto = null;
        // Centrais pela identidade guardada no Awake (ver campo):
        // a posição X atual mente depois da Sobrevivência.
        BaseController baseCentralJogador =
            baseCentralJogadorOriginal != null &&
            listaBases.Contains(baseCentralJogadorOriginal)
                ? baseCentralJogadorOriginal : null;
        BaseController baseCentralInimiga =
            baseCentralInimigaOriginal != null &&
            listaBases.Contains(baseCentralInimigaOriginal)
                ? baseCentralInimigaOriginal : null;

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
                    // Campanha: posto neutro aguenta mais a cada
                    // fase (+4%/fase, Fase 10 = 612). Dominado, a
                    // vida cheia vale para quem tomou (os dois
                    // lados) — fora da Campanha volta aos 450.
                    b.vidaMaxima = modoSelecionado == ModoJogo.CampanhaFases
                        ? 450f * (1f + Mathf.Min(faseCampanhaAtual - 1, 19) * 0.04f)
                        : 450f;
                    b.vidaAtual = b.vidaMaxima;
                    b.defensoresVivos.Clear();
                }
            }
            else if (b != baseCentralJogador && b != baseCentralInimiga)
            {
                // Central fora do registro do Awake (cena mexida
                // em tempo de execução): vale a posição X, como
                // antes, só para quem ainda não tem dono certo.
                if (b.transform.position.x < 0f &&
                    baseCentralJogador == null)
                    baseCentralJogador = b;
                else if (baseCentralInimiga == null)
                    baseCentralInimiga = b;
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

                // Frentes por mapa como a tela de preparação
                // promete (2/2/3/3/4): antes era 2+mapa (2/3/4/4/4)
                // e os Mapas 2–4 cercavam por mais lados do que o
                // card dizia, com a mesma quantidade de inimigos.
                int qtdPortais = mapaSobrevivenciaAtual <= 1 ? 2
                    : mapaSobrevivenciaAtual >= 4 ? 4 : 3;

                for (int i = 0; i < qtdPortais; i++)
                {
                    // Mesma rotacao/escala da raiz do modelo (a
                    // cena tem a raiz girada 90 graus, escala
                    // 8x8x3): clone com rotacao identidade
                    // compensava diferente e nascia distinto dos
                    // postos originais (foto 25/12 21:43).
                    GameObject portal = Instantiate(modeloPosto.gameObject, bordas[i], modeloPosto.transform.rotation);
                    portal.transform.localScale = modeloPosto.transform.localScale;
                    portal.name = "Portal_Invasao_" + (i + 1);
                    portal.SetActive(true);

                    BaseController bc = portal.GetComponent<BaseController>();
                    bc.PrepararClonePosto();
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
                // Base central inimiga da Campanha cresce com a
                // fase (+3,5%/fase) com reforço extra nos chefes,
                // em vez de pular de 2500 para 4000 só na 5 e na
                // 10: Fase 5 = 3175, Fase 10 = 3838.
                float multBase = 1f;
                if (modoSelecionado == ModoJogo.CampanhaFases)
                {
                    multBase = 1f + Mathf.Min(faseCampanhaAtual - 1, 19) * 0.035f;
                    if (EhSubchefeCampanha(faseCampanhaAtual)) multBase += 0.13f;
                    else if (EhChefeCampanha(faseCampanhaAtual))
                        multBase += 0.22f;
                }
                baseCentralInimiga.vidaMaxima = 2500f * multBase;
                baseCentralInimiga.vidaAtual = baseCentralInimiga.vidaMaxima;
            }

            List<BaseController> postosAtivos = new List<BaseController>();
            foreach (BaseController b in listaBases)
                if (b != null && !b.ehBaseCentral && b.gameObject.activeInHierarchy) postosAtivos.Add(b);

            // 5 bases neutras em todos os mapas (foto 25/12
            // 19:47, item 5): a cena tem 3 postos; os que faltam
            // nascem como clone do modelo, com nome Posto_Extra_
            // (a limpeza da arena ja apaga os clones entre
            // partidas, igual aos portais da Sobrevivencia).
            // Sobrevivencia nao entra aqui: la os postos sao os
            // portais da horda, na quantidade da tela de preparo.
            if (modeloPosto != null)
            {
                int numeroExtra = 1;
                while (postosAtivos.Count < 5)
                {
                    // Mesma rotacao/escala da raiz do modelo:
                    // os 2 extras tem que nascer identicos aos
                    // 3 postos da cena (foto 25/12 21:43).
                    GameObject extra = Instantiate(
                        modeloPosto.gameObject,
                        new Vector3(0f, 0.5f, 0f),
                        modeloPosto.transform.rotation);
                    extra.transform.localScale =
                        modeloPosto.transform.localScale;
                    extra.name = "Posto_Extra_" + numeroExtra++;
                    extra.SetActive(true);
                    BaseController bcExtra =
                        extra.GetComponent<BaseController>();
                    bcExtra.PrepararClonePosto();
                    bcExtra.ehBaseCentral = false;
                    bcExtra.dono = BaseController.Dono.Neutro;
                    bcExtra.vidaMaxima =
                        modoSelecionado == ModoJogo.CampanhaFases
                        ? 450f * (1f + Mathf.Min(faseCampanhaAtual - 1, 19) * 0.04f)
                        : 450f;
                    bcExtra.vidaAtual = bcExtra.vidaMaxima;
                    bcExtra.defensoresVivos.Clear();
                    postosAtivos.Add(bcExtra);
                    listaBases.Add(bcExtra);
                }
            }

            if (postosAtivos.Count > 0)
            {
                // 5 postos simetricos (2 de cada lado + centro),
                // com a identidade de cada mapa no desenho:
                // Planicie em X, Lua em cruz, Pantano em losango
                // aberto. Simetria = nenhum lado nasce com posto
                // a mais; o centro e o disputado.
                Vector3[][] formacoesPostos = new Vector3[][]
                {
                    new Vector3[] { new Vector3(-distPostoX, 0.5f,  distPostoZ), new Vector3( distPostoX, 0.5f, -distPostoZ), new Vector3(-distPostoX, 0.5f, -distPostoZ), new Vector3( distPostoX, 0.5f,  distPostoZ), new Vector3(0f, 0.5f, 0f) },
                    new Vector3[] { new Vector3(0f, 0.5f, 0f), new Vector3(-distPostoX, 0.5f, distPostoZ), new Vector3(distPostoX, 0.5f, -distPostoZ), new Vector3(-distPostoX, 0.5f, -distPostoZ), new Vector3(distPostoX, 0.5f, distPostoZ) },
                    new Vector3[] { new Vector3(-distPostoX, 0.5f, 0f), new Vector3( distPostoX, 0.5f, 0f), new Vector3(0f, 0.5f,  distPostoZ * 1.15f), new Vector3(0f, 0.5f, -distPostoZ * 1.15f), new Vector3(0f, 0.5f, 0f) },
                    new Vector3[] { new Vector3(-distPostoX * 1.15f, 0.5f,  distPostoZ * 0.8f), new Vector3( distPostoX * 1.15f, 0.5f, -distPostoZ * 0.8f), new Vector3(-distPostoX * 1.15f, 0.5f, -distPostoZ * 0.8f), new Vector3( distPostoX * 1.15f, 0.5f,  distPostoZ * 0.8f), new Vector3(0f, 0.5f, 0f) },
                    new Vector3[] { new Vector3(0f, 0.5f, 0f), new Vector3(-distPostoX * 1.05f, 0.5f, distPostoZ * 0.82f), new Vector3(distPostoX * 1.05f, 0.5f, distPostoZ * 0.82f), new Vector3(-distPostoX * 1.05f, 0.5f, -distPostoZ * 0.82f), new Vector3(distPostoX * 1.05f, 0.5f, -distPostoZ * 0.82f) }
                };

                Vector3[] layoutEscolhido = formacoesPostos[idxMapa % formacoesPostos.Length];
                // Mapa 5 (cratera): centro no fundo + 4 na parede
                // interna, mais para dentro que antes (foto
                // 25/12: base da parede com metade voando -- a
                // posicao antiga caia na parte mais ingreme).
                for (int i = 0; i < postosAtivos.Count; i++)
                {
                    postosAtivos[i].transform.position = layoutEscolhido[i % layoutEscolhido.Length];
                }
            }
        }

        listaBases.RemoveAll(b => b == null || !b.gameObject.activeInHierarchy);
        todasAsBases = listaBases.ToArray();

        DefinirProgressoCarregamento(0.10f,
            "Preparando " + (temaMapa >= 5 ? NomesMapasChefe[temaMapa - 5] : cfg.nomeMapa) + "...");
        yield return null;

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
            int semente = temaMapa >= 5 ? 7000 + temaMapa * 311 : (cfg.sementeMapa != 0 ? cfg.sementeMapa : 1000 + idxMapa * 137);
            int qtdDecoracoes = cfg.quantidadeDecoracoes > 0 ? cfg.quantidadeDecoracoes : 90;
            float larguraEstrada = cfg.larguraEstrada > 0.5f ? cfg.larguraEstrada : 5f;
            // Grupo manual ligado = Edlu montou o cenário na mão: sem decoração automática.
            bool gerarDecoracoes = cfg.grupoCenarioManualNaCena == null;

            // Cratera de base removida (25/12 20:27): nao
            // sorteia mais base nenhuma p/ cratera.
            Vector3? posicaoBaseCratera = null;

            // Geração fatiada atrás da tela de carregamento: o
            // progresso do mapa (0..1) entra na faixa 0,10–0,84 da
            // barra geral, com o nome da etapa vindo da geração.
            IEnumerator rotinaTerreno = MapaTerrenoOrbit.GerarRotina(
                temaMapa, temaMapa >= 5 ? NomesMapasChefe[temaMapa - 5] : cfg.nomeMapa, tamanhoMundoMapa,
                alturaMorros, semente, qtdDecoracoes, larguraEstrada,
                gerarDecoracoes, cfg.modelosExclusivos, cfg.escalaMinMaxObjetos,
                Color.white, posicoesCasinhas,
                (fracaoMapa, etapaMapa) => DefinirProgressoCarregamento(
                    0.10f + 0.74f * fracaoMapa, etapaMapa),
                mapaGerado =>
                {
                    if (mapaGerado != null)
                        elementosMapaGerado.Add(mapaGerado);
                },
                posicaoBaseCratera);
            while (rotinaTerreno.MoveNext())
                yield return rotinaTerreno.Current;
        }
        else if (cfg.modelosExclusivos != null && cfg.modelosExclusivos.Length > 0)
        {
            // Sem terreno gerado, mas com modelos exclusivos: espalha
            // os modelos em lotes, na mesma faixa da barra.
            IEnumerator rotinaCenario =
                GerarCenarioProceduralRotina(idxMapa, cfg);
            while (rotinaCenario.MoveNext())
                yield return rotinaCenario.Current;
        }

        // 6. Casinhas assentadas no relevo (gerado ou Terrain exclusivo)
        foreach (BaseController b in todasAsBases)
        {
            if (b == null) continue;
            float alturaChao = AlturaSoloAtual(b.transform.position);
            // Mapa 2: posto do meio assenta SOBRE a plataforma da ponte
            // (topo em y=1,17), nunca embaixo do tabuleiro (foto 19/12).
            if (idxMapa == 1 && !b.ehBaseCentral &&
                Mathf.Abs(b.transform.position.x) < 2f &&
                Mathf.Abs(b.transform.position.z) < 2f)
                alturaChao = 1.17f;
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

        // 7. Barreiras de limite na linha da CERCA (25/12
        // 20:27: "diminui o limite e ir ate a cerca"): a cerca
        // das bordas fica a 5,2 m da borda do mapa
        // (MapaTerrenoOrbit.CriarBordasMapa) e as pedras
        // grandes ficam fora, atras dela. Parede invisivel
        // com a face interna exatamente na cerca.
        const float recuoCerca = 5.2f;
        CriarParedeLimite("Limite_Norte", new Vector3(0f, AlturaSoloAtual(new Vector3(0f, 0f, metadeZ - recuoCerca)) + 2f, metadeZ - recuoCerca + 1f), new Vector3(tamanhoMundoMapa.x, 4f, 2f), cfg.materialParedesLimite);
        CriarParedeLimite("Limite_Sul", new Vector3(0f, AlturaSoloAtual(new Vector3(0f, 0f, -metadeZ + recuoCerca)) + 2f, -metadeZ + recuoCerca - 1f), new Vector3(tamanhoMundoMapa.x, 4f, 2f), cfg.materialParedesLimite);
        CriarParedeLimite("Limite_Leste", new Vector3(metadeX - recuoCerca + 1f, AlturaSoloAtual(new Vector3(metadeX - recuoCerca, 0f, 0f)) + 2f, 0f), new Vector3(2f, 4f, tamanhoMundoMapa.y), cfg.materialParedesLimite);
        CriarParedeLimite("Limite_Oeste", new Vector3(-metadeX + recuoCerca - 1f, AlturaSoloAtual(new Vector3(-metadeX + recuoCerca, 0f, 0f)) + 2f, 0f), new Vector3(2f, 4f, tamanhoMundoMapa.y), cfg.materialParedesLimite);

        DefinirProgressoCarregamento(0.88f, "Ajustando as bases no relevo...");
        yield return null;
    }

    private void CriarParedeLimite(string nome, Vector3 posicao, Vector3 escala, Material matParede)
    {
        // Limite invisível: a parede continua existindo como
        // colisor, mas sem desenho nenhum. A faixinha ciano que
        // marcava a borda saiu (foto 25/12: "tira as bordas dessa
        // cor meio azul, deixa transparente") — vale para os
        // 5 mapas; o bloqueio continua igual.
        GameObject parede = GameObject.CreatePrimitive(PrimitiveType.Cube);
        parede.name = nome;
        parede.transform.position = posicao;
        parede.transform.localScale = escala;

        MeshRenderer mr = parede.GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;

        elementosMapaGerado.Add(parede);
    }

    // Espalha os modelos exclusivos do mapa (só quando o terreno gerado está
    // desligado — com ele ligado, os modelos entram como decoração do mapa).
    // Os 35 cubos placeholder antigos foram removidos. Em lotes atrás da
    // tela de carregamento (faixa 0,10–0,84 da barra, como o terreno).
    private IEnumerator GerarCenarioProceduralRotina(int idxMapa, ConfiguracaoMapaIndividual cfg)
    {
        if (cfg.modelosExclusivos == null || cfg.modelosExclusivos.Length == 0)
            yield break;
        int quantidadeElementos = cfg.quantidadeObjetos > 0 ? cfg.quantidadeObjetos : 35;
        float inicioTrecho = Time.realtimeSinceStartup;

        float limX = (tamanhoMundoMapa.x * 0.5f) - 10f;
        float limZ = (tamanhoMundoMapa.y * 0.5f) - 10f;

        for (int i = 0; i < quantidadeElementos; i++)
        {
            if (i > 0 && Time.realtimeSinceStartup - inicioTrecho > 0.012f)
            {
                DefinirProgressoCarregamento(
                    0.10f + 0.74f * i / quantidadeElementos,
                    "Espalhando os modelos do mapa...");
                yield return null;
                inicioTrecho = Time.realtimeSinceStartup;
            }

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
            // Sólido para unidade terrestre, como as decorações do
            // terreno gerado (limpo junto com o mapa na saída).
            ObstaculosOrbit.RegistrarDecoracao(posFinal, 1.2f * esc);
            elementosMapaGerado.Add(grupo);
        }
        DefinirProgressoCarregamento(0.84f, "Modelos do mapa prontos!");
    }

    // Devolve false sem portal em campo (quem chama adia a onda
    // em vez de vencer uma onda vazia). A composição entra na
    // fila de nascimento escalonado, na mesma ordem de antes.
    private bool LancarOndaSobrevivencia()
    {
        proximaContagemInimigos = 0f; // força recontar já com a onda em campo
        List<BaseController> portais = new List<BaseController>();
        foreach (BaseController b in todasAsBases)
            if (b != null && b.dono == BaseController.Dono.Inimigo) portais.Add(b);

        if (portais.Count == 0) return false;

        int totalInimigos = 2 + ondaAtual * 2 + (ondaAtual / 2);

        // Composição variada por onda (antes: sorteio só entre os
        // tipos 0..4): padrão fixo que gira, com linha/ET rápido,
        // atiradores de alcance, pesados e, da onda 6, Caminhão
        // Médico curando a horda (teto de 1, 2 na onda final,
        // para não virar parede de cura). A QUANTIDADE total da
        // onda não muda; só quem vem. Ids do catálogo: 0 Soldado,
        // 1 Atirador, 2 Tanque, 3 Artilharia, 4 Colosso, 6 Sniper,
        // 7 Walker, 8 Orbital, 9 Titã, 10 Rover, 11 ET, 12 Médico.
        // Revisão 23/12 (picos de HP da onda): a 3 estreava 2
        // Tanques de uma vez (HP 440 -> 845, +92%) e agora estreia
        // 1 (710); a 7 tinha 4 Walkers (2370) e fica com 3 (2215);
        // a 9 tinha 4 Colossos (3350) e fica com 3 (3250). Totais
        // de inimigos iguais; só um pesado de cada vira linha.
        int[] padraoOnda;
        switch (ondaAtual)
        {
            case 1:  padraoOnda = new int[] { 0, 0, 11, 0 }; break;
            case 2:  padraoOnda = new int[] { 0, 1, 0, 11 }; break;
            case 3:  padraoOnda = new int[] { 0, 11, 1, 0, 2 }; break;
            case 4:  padraoOnda = new int[] { 0, 10, 1, 11, 2 }; break;
            case 5:  padraoOnda = new int[] { 0, 6, 2, 11, 1, 10 }; break;
            case 6:  padraoOnda = new int[] { 0, 3, 11, 2, 12, 1 }; break;
            case 7:  padraoOnda = new int[] { 0, 7, 6, 11, 3, 2 }; break;
            case 8:  padraoOnda = new int[] { 0, 8, 11, 7, 1, 12, 3 }; break;
            case 9:  padraoOnda = new int[] { 7, 0, 6, 11, 4, 3, 10 }; break;
            default: padraoOnda = new int[] { 7, 0, 8, 11, 6, 3, 12, 2 }; break;
        }
        int maxMedicosOnda = ondaAtual >= 9 ? 2 : 1;
        int medicosNaOnda = 0;

        LimparOndaPendente();
        // Primeiro nascimento já no quadro seguinte; depois, 1 a
        // cada IntervaloSpawnOnda (ver ProcessarSpawnOndaPendente).
        cronometroSpawnOnda = IntervaloSpawnOnda;

        for (int i = 0; i < totalInimigos; i++)
        {
            BaseController portalEscolhido = portais[i % portais.Count];
            int tipo = padraoOnda[i % padraoOnda.Length];
            if (tipo == TropaController.IdTropaMedico)
            {
                if (medicosNaOnda >= maxMedicosOnda)
                    tipo = 11; // médico extra vira ET de linha
                else
                    medicosNaOnda++;
            }
            tiposPendentesOnda.Add(tipo);
            portaisPendentesOnda.Add(portalEscolhido);
        }

        if (ondaAtual == 5 || ondaAtual == 10)
        {
            int qtdChefes = (ondaAtual == 10) ? 3 : 1;
            for (int c = 0; c < qtdChefes; c++)
            {
                // Onda final: 1 Titã liderando 2 Colossos (mesma
                // quantidade de chefes de antes, chefe de verdade).
                // Chefes entram por último na fila: chegam atrás
                // da horda, não grudados nela no portal.
                int tipoChefe = (ondaAtual == 10 && c == 0) ? 9 : 4;
                tiposPendentesOnda.Add(tipoChefe);
                portaisPendentesOnda.Add(portais[c % portais.Count]);
            }
        }

        totalInimigosOndaAtual = tiposPendentesOnda.Count;
        // Prova no Console de que a onda lançou (spawn/portal):
        // sem esta linha, o problema é antes (preparo/portal);
        // com ela e ninguém chegando, é marcha/ordem da tropa.
        Debug.Log("[Orbit] Onda " + ondaAtual + " lancada: " +
            totalInimigosOndaAtual + " inimigos em " +
            portais.Count + " portais, marchando para a central.");
        return true;
    }

    // =====================================================
    // LIMITE DE MANUTENCAO (upkeep, estudo AirMech)
    // Teto de unidades MOVEIS por lado:
    //   12 de base
    //   + 4 por Posto Avancado dominado (Livre/Campanha;
    //     na Sobrevivencia nao ha posto do jogador -- os
    //     postos sao portais da horda -- entao esse bonus
    //     nao entra e o teto do jogador e base + geradores)
    //   + 4 por Gerador de Energia (id 14) vivo e SOLTO no
    //     campo (embarcado/pronto na base/na fila ainda nao
    //     aumenta o teto, igual a renda dele: so solto rende
    //     e so solto sustenta tropa a mais).
    // Contam no teto: tropas moveis vivas em campo +
    // embarcadas (continuam no RegistroOrbit, contam uma
    // vez so) + prontas na base central + construindo + na
    // fila de espera -- enfileirar nao fura o teto.
    // NAO contam: estruturas fixas (Torre 13/Gerador 14, em
    // qualquer estado -- construir Gerador no teto e a saida
    // para aumentar o teto), creeps automaticos da central
    // (gratis, teto proprio de 6 vivos) e a horda da
    // Sobrevivencia (inimigos da onda nascem pelo portal sem
    // passar por encomenda nenhuma: isentos por construcao).
    // Perder posto/gerador e ficar ACIMA do teto: nada morre
    // nem e desmontado; so nao encomenda movel novo ate a
    // contagem baixar do teto (morte/reciclar libera vaga).
    // A IA inimiga usa a mesma formula com os postos e
    // geradores dela (InimigoIA.TentarComprarReforco), alem
    // do teto de exercito por dificuldade que ja existia.
    // Numeros vetaveis num lugar so, abaixo.
    // =====================================================
    public const int TetoManutencaoBase = 12;
    public const int BonusManutencaoPorPosto = 4;
    public const int BonusManutencaoPorGerador = 4;

    // Conta usadas e teto numa passagem so por lista (o HUD
    // le a cada OnGUI; varrer tropas/bases 2x por leitura era
    // peso a toa no Xbox). Prontas/fila so existem na central
    // do jogador; a IA nasce direto em campo, entao para ela
    // a conta e so as vivas -- a mesma funcao serve os dois.
    public void ContagemManutencao(BaseController.Dono dono,
        out int usadas, out int teto)
    {
        usadas = 0;
        teto = TetoManutencaoBase;
        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null || t.dono != dono ||
                t.vidaAtual <= 0f) continue;
            if (t.tipoTropa == TropaController.IdTropaGerador)
            {
                if (!t.sendoCarregada)
                    teto += BonusManutencaoPorGerador;
            }
            else if (!t.ehCreepAutomatico && !t.EhEstrutura)
            {
                usadas++;
            }
        }
        if (todasAsBases != null)
        {
            foreach (BaseController b in todasAsBases)
            {
                if (b == null || b.dono != dono) continue;
                if (!b.ehBaseCentral)
                {
                    if (modoSelecionado !=
                            ModoJogo.Sobrevivencia &&
                        b.gameObject.activeInHierarchy)
                        teto += BonusManutencaoPorPosto;
                    continue;
                }
                if (b.construindoTropa &&
                    b.tropaEmConstrucao != null &&
                    !TropaController.EhEstruturaDoTipo(
                        b.tropaEmConstrucao.id))
                    usadas++;
                foreach (DadosTropaCatalogo d in
                    b.filaEsperaConstrucao)
                    if (d != null &&
                        !TropaController.EhEstruturaDoTipo(d.id))
                        usadas++;
                foreach (DadosTropaCatalogo d in
                    b.tropasProntasNaBase)
                    if (d != null &&
                        !TropaController.EhEstruturaDoTipo(d.id))
                        usadas++;
            }
        }
    }

    public int TetoManutencao(BaseController.Dono dono)
    {
        ContagemManutencao(dono, out _, out int teto);
        return teto;
    }

    public int UnidadesManutencao(BaseController.Dono dono)
    {
        ContagemManutencao(dono, out int usadas, out _);
        return usadas;
    }

    // Cabe mais uma unidade movel deste lado? Estrutura
    // sempre cabe (nao conta); quem chama confere o tipo.
    public bool CabeUnidadeMovel(BaseController.Dono dono)
    {
        ContagemManutencao(dono, out int usadas, out int teto);
        return usadas < teto;
    }

    // Renda dos Geradores de Energia (tropa 14) de um lado:
    // +3/s por gerador vivo e solto no chao. Embarcado ou
    // ainda pronto na base nao rende; destruido, sai da conta
    // no tick seguinte (o RegistroOrbit ja nao o tem). Vale
    // nos 3 modos: Livre/Campanha entra no GerarRendaDasBases
    // (os dois lados, a IA tambem constroi) e na
    // Sobrevivencia soma na renda da onda e no preparo.
    public int RendaGeradoresPorSegundo(BaseController.Dono dono)
    {
        int total = 0;
        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t != null && t.dono == dono &&
                t.tipoTropa == TropaController.IdTropaGerador &&
                !t.sendoCarregada && t.vidaAtual > 0f)
                total += TropaController.EnergiaGeradorPorSegundo;
        }
        return total;
    }

    // =====================================================
    // BONUS DE DOMINANCIA dos postos (estudo AirMech)
    // Quem domina MAIS Postos Avancados que o adversario
    // ganha renda extra progressiva, igual p/ os dois lados
    // (jogador e IA, no mesmo tick de 1 s da renda):
    //   +2 de energia/s por posto a mais,
    //   contando no maximo 2 postos de diferenca
    //   (teto de +4/s: 2x0, 3x0 e 3x1 pagam o mesmo +4).
    // Empate (0x0, 1x1...) = bonus 0 p/ os dois: desligado.
    // O teto e o numero pequeno sao de proposito: o posto
    // ja rende 10/s e da +4 no limite de tropas, entao a
    // dominancia e um tempero visivel, nao uma segunda
    // renda que vira bola de neve irreversivel -- quem esta
    // atras recupera neutralizando 1 posto (o bonus do
    // outro cai na hora, ver abaixo).
    // Conta como dominado so o posto ATIVO, fora da base
    // central, com dono Jogador/Inimigo e NAO neutralizado:
    // posto neutralizado/em disputa/recuperando (captura
    // por infantaria) tem dono Neutro e postoNeutralizado
    // ligado, entao nao conta p/ ninguem ate a captura
    // completar. Na Sobrevivencia o bonus e sempre 0:
    // la os postos sao portais da horda, nao dominaveis.
    // Sem save/conquista novos: e so renda da partida.
    // Numeros vetaveis num lugar so, abaixo.
    // =====================================================
    public const int BonusDominanciaPorPostoAMais = 2;
    public const int DiferencaMaximaDominancia = 2;

    // Postos dominados de cada lado (0 e 0 na Sobrevivencia:
    // portal nao e posto dominado de ninguem).
    public void ContagemPostosDominados(
        out int postosJogador, out int postosInimigo)
    {
        postosJogador = 0;
        postosInimigo = 0;
        if (modoSelecionado == ModoJogo.Sobrevivencia ||
            todasAsBases == null)
            return;
        foreach (BaseController b in todasAsBases)
        {
            if (b == null || b.ehBaseCentral ||
                b.postoNeutralizado ||
                !b.gameObject.activeInHierarchy ||
                b.name.StartsWith("Portal_"))
                continue;
            if (b.dono == BaseController.Dono.Jogador)
                postosJogador++;
            else if (b.dono == BaseController.Dono.Inimigo)
                postosInimigo++;
        }
    }

    // Bonus de renda (energia/s) deste lado agora: 0 em
    // empate, na Sobrevivencia e p/ dono Neutro.
    public int BonusDominanciaPorSegundo(BaseController.Dono dono)
    {
        if (dono == BaseController.Dono.Neutro) return 0;
        ContagemPostosDominados(
            out int postosJogador, out int postosInimigo);
        int diferenca = dono == BaseController.Dono.Jogador
            ? postosJogador - postosInimigo
            : postosInimigo - postosJogador;
        if (diferenca <= 0) return 0;
        return Mathf.Min(diferenca, DiferencaMaximaDominancia)
            * BonusDominanciaPorPostoAMais;
    }

    private void GerarRendaDasBases()
    {
        foreach (BaseController b in todasAsBases)
        {
            if (b == null) continue;
            // Balanceamento 22/12: renda +50% por nível da base
            // (antes dobrava/triplicava: central nível 3 = 54/s,
            // um Titã a cada ~5 s de renda). Central 18/27/36,
            // posto 10/15/20 por segundo.
            int ganhoBase = b.ehBaseCentral ? 18 : 10;
            int ganho = ganhoBase
                + ganhoBase / 2 * (Mathf.Clamp(b.nivelBase, 1, 3) - 1);
            if (b.dono == BaseController.Dono.Jogador) recursosJogador += ganho;
            else if (b.dono == BaseController.Dono.Inimigo) recursosInimigo += ganho;
        }
        // Geradores soltos dos dois lados, no mesmo tick de 1 s.
        recursosJogador += RendaGeradoresPorSegundo(
            BaseController.Dono.Jogador);
        recursosInimigo += RendaGeradoresPorSegundo(
            BaseController.Dono.Inimigo);
        // Bonus de dominancia (postos a mais que o adversario,
        // teto +4/s; empate = 0). So aqui: GerarRendaDasBases
        // so roda no Livre/Campanha -- na Sobrevivencia a
        // renda e a da onda e portal nao conta.
        recursosJogador += BonusDominanciaPorSegundo(
            BaseController.Dono.Jogador);
        recursosInimigo += BonusDominanciaPorSegundo(
            BaseController.Dono.Inimigo);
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
            "Modo Sobrevivência — Mapa " + (mapaSobrevivenciaAtual + 1) + "  •  Ondas vencidas: " + ondaAtual + "/" + totalOndasSobrevivencia +
            "\nRecorde de ondas: " + Mathf.Max(PerfilManager.Instance.recordeOndasSobrevivencia, ProgressoOrbit.melhorOnda));
    }

    // Sair da partida (pausa, fim de partida ou ReiniciarJogo) também
    // passa pela tela de carregamento: a desmontagem vai em etapas
    // reais com yield entre elas e a barra mede esse trabalho. Como
    // desmontar é leve, há um tempo mínimo curto (~0,6 s) só para a
    // tela não piscar — a barra espera parada em 0,90 nesse respiro,
    // sem fingir progresso.
    public void VoltarAoLobby()
    {
        // Já carregando (entrando ou saindo): ignora, para não
        // desmontar por cima de uma geração em andamento.
        if (Carregando) return;
        CancelarCameraLentaGolpeFinal();
        // Fila de nascimento da onda morre com a partida (sair no
        // meio da onda não pode vazar inimigo para a próxima).
        LimparOndaPendente();

        // Contadores de conquista/progresso salvam com trava
        // durante a partida; sair para o lobby grava o resto.
        ProgressoOrbit.SalvarAgora();

        Carregando = true;
        CarregandoParaLobby = true;
        ProgressoCarregamento = 0f;
        EtapaCarregamento = "Encerrando a partida...";
        DescricaoCarregamento = "Voltando ao lobby";
        SorteioCarregamento++;

        jogoEmAndamento = false;
        partidaFinalizada = false;
        Time.timeScale = 0f;

        StartCoroutine(RotinaVoltarAoLobby());
    }

    private IEnumerator RotinaVoltarAoLobby()
    {
        float inicioSaida = Time.unscaledTime;

        // Dois quadros para a tela de carregamento desenhar antes de
        // começar a desmontar (o clique pode ter vindo do OnGUI).
        yield return null;
        yield return null;

        // 1) Tropas, guardas, projéteis, bases extras/portais, paredes
        //    e o mapa gerado inteiro (LimparUnidades... já destrói o
        //    terreno via MapaTerrenoOrbit.Limpar).
        DefinirProgressoCarregamento(0.15f, "Recolhendo as tropas...");
        LimparUnidadesEProjeteisDaArena();
        DefinirProgressoCarregamento(0.45f, "Desmontando o mapa...");
        // Um quadro para os Destroy acontecerem de verdade.
        yield return null;

        // 2) Céu/clima de volta ao padrão do lobby e flash de tela limpo.
        MapaTerrenoOrbit.RestaurarClimaPadrao();
        EfeitosOrbit.LimparFlashTela();
        DefinirProgressoCarregamento(0.70f, "Restaurando o céu do hangar...");
        yield return null;

        // 3) Chão plano de volta para o fundo do lobby/vitrine e o HUD
        //    de volta ao lobby (a vitrine repluga a nave equipada aqui).
        if (chaoPlaneOriginal == null) chaoPlaneOriginal = GameObject.Find("Plane");
        if (chaoPlaneOriginal != null) chaoPlaneOriginal.SetActive(true);

        HUDXbox hud = GetComponent<HUDXbox>();
        if (hud == null) hud = FindFirstObjectByType<HUDXbox>();
        if (hud != null) hud.ForcarLobby();
        DefinirProgressoCarregamento(0.90f, "Preparando o lobby...");
        yield return null;

        // Tempo mínimo curto anti-piscada (o trabalho real já acabou;
        // a barra fica parada em 0,90 durante este respiro).
        while (Time.unscaledTime - inicioSaida < 0.6f)
            yield return null;

        DefinirProgressoCarregamento(1f, "Pronto!");
        yield return null;

        Carregando = false;
        CarregandoParaLobby = false;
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
            int moedasGanhas = RecompensaMoedasLivre(dificuldadeAtual);
            string textoExtraBrinde = "";

            bool primeiraVezCampanha = false;
            if (modoSelecionado == ModoJogo.CampanhaFases)
            {
                // Primeira vez x repetição decide recompensa e
                // textos (antes repetir anunciava "próxima fase
                // liberada" e "nível desbloqueado" de novo).
                primeiraVezCampanha =
                    !PerfilManager.Instance.FaseCampanhaJaConcluida(
                        dificuldadeAtual, faseCampanhaAtual);
                moedasGanhas = RecompensaMoedasCampanha(
                    dificuldadeAtual, faseCampanhaAtual,
                    primeiraVezCampanha);

                // Brinde confere a posse REAL do save: no modo de
                // teste (tudo grátis) PossuiSkin/PossuiTropa já
                // respondem "sim" e o desbloqueio nunca era
                // gravado — ao desligar o grátis, o brinde sumia.
                if (faseCampanhaAtual == 5)
                {
                    if (!PerfilManager.Instance.PossuiSkinReal(3))
                    {
                        PerfilManager.Instance.DesbloquearSkinGratis(3);
                        textoExtraBrinde = "\nRECOMPENSA DO MINI-CHEFE: Skin Imperial da Vanguarda Estelar desbloqueada!";
                    }
                }
                else if (faseCampanhaAtual == TotalFasesCampanha)
                {
                    if (!PerfilManager.Instance.PossuiTropaReal(5))
                    {
                        PerfilManager.Instance.DesbloquearTropaGratis(5);
                        textoExtraBrinde = "\nRECOMPENSA DO CHEFE FINAL: Tropa exclusiva Corredor Mutante desbloqueada!";
                    }
                    string[] nomesNiveis = { "Fácil", "Normal", "Avançado" };
                    if (primeiraVezCampanha && dificuldadeAtual < 2)
                        textoExtraBrinde += "\nNÍVEL DESBLOQUEADO: Modo " + nomesNiveis[dificuldadeAtual + 1] + " agora está liberado!";
                }

                PerfilManager.Instance.RegistrarVitoriaFaseLabirinto(dificuldadeAtual, faseCampanhaAtual);
            }

            PerfilManager.Instance.AdicionarMoedas(moedasGanhas);
            proximaFaseDisponivel = (modoSelecionado == ModoJogo.CampanhaFases && faseCampanhaAtual < TotalFasesCampanha);

            string detalhe = modoSelecionado == ModoJogo.CampanhaFases
                ? "Modo Campanha — Fase " + faseCampanhaAtual + "/" + TotalFasesCampanha +
                  (proximaFaseDisponivel
                      ? (primeiraVezCampanha
                          ? "\nPróxima fase liberada: " + (faseCampanhaAtual + 1)
                          : "\nPróxima fase: " + (faseCampanhaAtual + 1) + " (já liberada; repetir paga 40%)")
                      : (primeiraVezCampanha
                          ? "\nVocê fechou este nível da Campanha!"
                          : "\nNível já concluído (repetir paga 40%)."))
                : "Modo Livre — " + NomeMapaLivreAtual() +
                  " (" + NomeDificuldadeAtual() + ")";
            detalhe += "\nPostos avançados dominados (total): " + ProgressoOrbit.basesDominadas;

            FinalizarPartida("VITÓRIA!" + textoExtraBrinde, true, moedasGanhas, detalhe);
        }
        else if (donoDaBaseDestruida == BaseController.Dono.Jogador)
        {
            // Consolação da Campanha acompanha fase/dificuldade
            // (Fase 1 Fácil = 28, Fase 10 Avançado = 75): cair
            // no chefe não paga o mesmo que cair na estreia.
            int moedasConsolacao = (modoSelecionado == ModoJogo.Sobrevivencia)
                ? (ondaAtual * 45)
                : (modoSelecionado == ModoJogo.CampanhaFases
                    ? 25 + faseCampanhaAtual * 3 + dificuldadeAtual * 10
                    : ConsolacaoMoedasLivre(dificuldadeAtual));
            if (modoSelecionado == ModoJogo.Sobrevivencia && ondaAtual > PerfilManager.Instance.recordeOndasSobrevivencia)
                PerfilManager.Instance.recordeOndasSobrevivencia = ondaAtual;

            PerfilManager.Instance.AdicionarMoedas(moedasConsolacao);

            string detalhe = modoSelecionado == ModoJogo.Sobrevivencia
                ? "Modo Sobrevivência — Mapa " + (mapaSobrevivenciaAtual + 1) + "  •  Resistiu até a onda " + ondaAtual + "/" + totalOndasSobrevivencia +
                  "\nRecorde de ondas: " + Mathf.Max(PerfilManager.Instance.recordeOndasSobrevivencia, ProgressoOrbit.melhorOnda)
                : modoSelecionado == ModoJogo.CampanhaFases
                    ? "Modo Campanha — Fase " + faseCampanhaAtual + "/" + TotalFasesCampanha +
                      (EhFaseChefeCampanha(faseCampanhaAtual)
                          ? "\nChefe reforçado: domine os postos, evolua sua base e só então ataque a central."
                          : "\nDomine os postos avançados antes de atacar a base central.")
                    : "Modo Livre — " + NomeMapaLivreAtual() +
                      " (" + NomeDificuldadeAtual() + ")" +
                      "\nDomine os postos avançados e evolua suas bases antes de atacar a central inimiga.";

            FinalizarPartida(
                modoSelecionado == ModoJogo.Sobrevivencia
                    ? "BASE DESTRUÍDA! Você resistiu até a Onda " + ondaAtual + " de " + totalOndasSobrevivencia + "!"
                    : "DERROTA! Sua Base Central caiu.",
                false, moedasConsolacao, detalhe);
        }
    }

    private void FinalizarPartida(string mensagem, bool vitoria, int moedasGanhas, string detalhe)
    {
        // Idempotente: segundo fechamento da mesma partida não
        // conta partida/XP/conquista de novo no save. A próxima
        // partida zera partidaFinalizada ao iniciar.
        if (partidaFinalizada) return;
        // Derrota no meio do nascimento escalonado: a fila não
        // continua atrás da tela de fim.
        LimparOndaPendente();
        jogoEmAndamento = false;
        partidaFinalizada = true;
        mensagemFinal = mensagem;
        vitoriaUltimaPartida = vitoria;
        moedasGanhasUltimaPartida = moedasGanhas;
        detalheFimPartida = detalhe;

        int modo = modoSelecionado == ModoJogo.CampanhaFases ? 1
                 : modoSelecionado == ModoJogo.Sobrevivencia ? 2 : 0;
        ProgressoOrbit.RegistrarFimDePartida(vitoria, modo, moedasGanhas, ondaAtual,
            modo == 1 ? faseCampanhaAtual : 0,
            modo == 2 ? 0 : dificuldadeAtual);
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