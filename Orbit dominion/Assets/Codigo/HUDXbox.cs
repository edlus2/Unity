using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

public class HUDXbox : MonoBehaviour
{
    public enum TelaMenu { Titulo, Lobby, EscolherModo, PrepBatalhaLivre, PrepCampanha, PrepSobrevivencia, Bolsa, Loja, Progresso, Conquistas, Opcoes, ComoJogar }
    public TelaMenu telaAtual = TelaMenu.Titulo;

    [Header("Imagens de Fundo Opcionais (Arraste PNG/JPG aqui)")]
    public Texture2D imagemFundoTitulo;
    public Texture2D imagemFundoMenus;

    [Header("Botões Personalizados do Lobby")]
    // Prioridade: PNG sem texto em Assets/Resources/Botoes/
    // (Botao_Play, Botao_Bag, Botao_Shop, Botao_Progresso,
    // Botao_Conquistas, Botao_Opcoes, Botao_ComoJogar, Botao_Voltar)
    // com o texto escrito pelo código por cima. Sem o arquivo lá,
    // vale a textura destes campos do Inspector (arte antiga) e, sem
    // ela também, o botão desenhado por código de sempre.
    public Texture2D texBotaoPlay;
    public Texture2D texBotaoBag;
    public Texture2D texBotaoShop;

    [Header("Imagens de Fundo dos 3 Cards de Modo (Verticais - Opcional)")]
    public Texture2D imgCardBatalhaLivre;
    public Texture2D imgCardTorreFases;
    public Texture2D imgCardSobrevivencia;

    [Header("Botões Personalizados da Tela Escolher Modo (Opcional)")]
    public Texture2D texBotaoTrocarBolsa;
    public Texture2D texBotaoSelecionarCard;
    public Texture2D texBotaoVoltarModo;

    [Header("Imagens de Preview dos 5 Mapas e Botão Iniciar (Opcional)")]
    public Texture2D[] imagensMapasBatalhaLivre = new Texture2D[5];
    [Header("Vitrine 3D nos Painéis")]
    public RenderTexture texturaVitrine3D; // Arraste aqui o arquivo RT_VitrinePersonagem
    public GameObject[] modelosLideres3D;  // Arraste aqui os modelos 3D filhos de PalcoVitrine3D (0, 1, 2...)

    public Texture2D texBotaoIniciarBatalha;

    [Header("Ícones dos Itens da Loja e Bolsa (Arraste PNGs aqui quando quiser)")]
    // Retratos: prioridade para Assets/Resources/Retratos/
    // (Lider_0..Lider_9.png e Tropa_0..Tropa_9.png, pelo id do
    // catálogo). Sem o arquivo lá, vale o ícone destes campos e, sem
    // ele também, o quadrado colorido de sempre. Skins não mudam.
    public Texture2D[] iconesPersonagens = new Texture2D[10];
    public Texture2D[] iconesSoldados = new Texture2D[15]; // ids 0..14
    public Texture2D[] iconesSkins = new Texture2D[10];

    private int abaBolsa = 0; // 0 = Personagem, 1 = Soldados, 2 = Skins
    private int abaLoja = 0;  // 0 = Personagem, 1 = Soldados, 2 = Skins
    private int filtroConquistas = 0; // 0 = Todas, 1 = Em progresso, 2 = Concluídas
    private Vector2 scrollPosConquistas = Vector2.zero; // rolagem da grade (20 famílias)
    private int slotBolsaSelecionado = 0;
    private int slotAbertoParaTroca = -1;

    // Estado da janela de confirmação de compra na Loja
    private bool confirmandoCompra = false;
    private int compraTipoAba = 0; // 0 = Personagem, 1 = Soldado, 2 = Skin
    private int compraItemId = -1;
    private string compraItemNome = "";
    private int compraItemPreco = 0;

    private int difSelecionada = 0;        // Campanha
    // Dificuldade do Livre separada da Campanha e lembrada na
    // sessão: antes entrar no Livre resetava para Fácil toda
    // vez (mapa/personagem/skin/esquadra ficavam, só a
    // dificuldade voltava) e a escolha da Campanha vazava.
    private int difLivreSelecionada = 0;
    private int mapaLivreSelecionado = 0;
    private int mapaSobSelecionado = 0;
    private int mapaSobrevSelecionado = 0;
    private int faseSelecionada = 1;

    private Vector2 scrollPos = Vector2.zero;
    private bool jogoPausado = false;

    private GUIStyle estiloTitulo;
    private GUIStyle estiloLogoPrincipal;
    private GUIStyle estiloLogoSubtitulo;
    private GUIStyle estiloPiscando;
    private GUIStyle estiloCardNormal;
    private GUIStyle estiloCardSelecionado;
    private GUIStyle estiloCardComprado;
    private GUIStyle estiloCardEquipado;
    private GUIStyle estiloPoderPronto;
    private GUIStyle estiloPoderRecarga;
    private GUIStyle estiloPainel;
    private GUIStyle estiloPainelTransparente;
    private GUIStyle estiloBotaoGrande;
    private GUIStyle estiloHeaderTexto;
    private Texture2D texBranca;
    private Texture2D texBrilhoCircular;
    private Texture2D texRaioEnergia; // raio desenhado por código (cards da esquadra)
    private bool estilosCriados = false;

    // Cronômetro da partida para a barra acima do minimapa (estilo
    // AirMech): zera a cada entrada/saída (SorteioCarregamento muda)
    // e usa Time.time, então a pausa não conta.
    private int sorteioCronometroPartida = -1;
    private float inicioCronometroPartida = 0f;

    // Cache das imagens de Resources (botões e retratos), inclusive
    // dos arquivos que ainda não existem, para não procurar de novo
    // a cada quadro do OnGUI.
    private readonly Dictionary<string, Texture2D> cacheImagensResources =
        new Dictionary<string, Texture2D>();

    // Kit visual do lobby (opcional): imagens extraídas em
    // Assets/Resources/Modelos3D/Lobby/ com estes nomes exatos:
    // Logo_OrbitDominion.png, Icone_Moeda.png, Icone_Patente.png,
    // Icone_Nivel.png, Icone_Conquista.png e Fundo_Lobby.jpg
    // (fundo 1920x1080 do lobby e da tela dos 3 modos; sem ele,
    // vale o fundo atual). Os botões NÃO usam fundo pintado do kit:
    // são os do kit antigo de sempre (Modelos3D/Botoes/Botao_Play,
    // Botao_Bag, Botao_Shop etc.), todos iguais. Sem o kit, o lobby
    // mantém o visual desenhado por código de sempre.
    // Fonte opcional no mesmo lugar: FonteLobby.ttf (ou .otf); se
    // existir, vale só para os textos do lobby. Como o carregamento é
    // preguiçoso e cacheado (inclusive a ausência), depois de extrair
    // o kit é preciso reiniciar o jogo para ele aparecer.
    private Font fonteLobby;
    private bool fonteLobbyProcurada = false;

    // Vitrine 3D: nave do jogo (Voo_<id> do personagem equipado, ou a
    // NaveLider padrão) plugada no PalcoVitrine3D, inclinada e
    // flutuando (sem giro 360). Sem o
    // modelo, vale a vitrine antiga (modelosLideres3D da cena).
    private GameObject vitrineModeloNave;
    private string vitrineCaminhoAtual;
    private bool vitrineIndisponivel; // sem palco/modelo válido: não tenta de novo
    // O que a vitrine está mostrando agora (bolsa: nave equipada;
    // loja: item focado). Trocar a chave troca o modelo uma vez só,
    // não a cada quadro. vitrineTintSujo marca que o modelo atual
    // foi tingido (prévia de skin) e precisa replugar para voltar
    // às cores originais ao sair da loja.
    private string vitrineChaveAtual;
    private bool vitrineTintSujo;
    // A vitrine mostra nave (pose inclinada flutuando) ou tropa da
    // loja (em pe, so flutuando de leve)? Definido ao plugar.
    private bool vitrineEhNave = true;
    // Pose/posicao originais dos modelos antigos da cena, para
    // aplicar a pose nova sem acumular giro a cada quadro.
    private readonly Dictionary<GameObject, Vector3> posBaseAntigosVitrine =
        new Dictionary<GameObject, Vector3>();
    private readonly Dictionary<GameObject, Quaternion> rotBaseAntigosVitrine =
        new Dictionary<GameObject, Quaternion>();

    private Vector3[] estrelas;
    private Vector2[] posicoesBrilho;
    private float[] velocidadesBrilho;
    private const int QtdBrilhosLobby = 24;

    // Controle de foco para Controle Xbox / Teclado em todas as telas
    private int indiceBotaoLobby = 0;       // 0 = JOGAR, 1 = BOLSA, 2 = LOJA, 3..6 demais
    private int focoEscolherModo = 0;       // 0..2 = Modos, 3 = Abrir Bolsa, 4 = Voltar
    private int focoBatalhaLivre = 0;       // 0..4 = Mapas, 5..7 = Dif, 8 = Líder, 9 = Skin, 10..14 = Slots, 15 = Iniciar, 17 = Voltar
    private int focoGavetaTropa = 0;        // Índice dentro da gaveta aberta
    private int focoTorreNivel = 0;         // 0..2 = Fácil, Normal, Avançado
    private int focoSobrevivencia = 0;      // 0..4 = Mapas, 5 = Comandante, 6 = Skin, 8 = Iniciar, 9 = Voltar
    private int focoGradeIndex = 0;         // Índice do item focado na grade (Bolsa/Loja)
    private bool focoNaBarraSlotsBolsa = false; // Alterna foco entre grade e slots na aba Soldados
    private int focoPopupCompra = 0;        // 0 = SIM, 1 = NÃO
    private int focoPausa = 0;              // 0 = CONTINUAR, 1 = SAIR
    private int focoOpcoes = 0;             // linha focada na tela de Opções
    private int focoFim = 0;                // 0 = Próxima Fase (se houver), 1 = Lobby

    // Abas deslizantes da barra superior (INÍCIO, BOLSA, LOJA,
    // PROGRESSO, CONQUISTAS): trocar de aba desliza o conteúdo
    // para o lado (~0,35 s) em vez de apagar e aparecer. A barra
    // fica fixa; quem desliza é o conteúdo embaixo dela.
    private TelaMenu abaSaindo = TelaMenu.Lobby;
    private TelaMenu abaEntrando = TelaMenu.Lobby;
    private float inicioTransicaoAba = -10f;
    private int direcaoTransicaoAba = 1;    // +1 avança, -1 volta
    private const float DuracaoTransicaoAba = 0.35f;
    private float travaHoverAbaAte = 0f;
    private int hoverAbaCandidata = -1;
    private float hoverAbaDesde = 0f;
    private bool mouseMoveuDesdeTrocaAba = false;

    private float tempoProximoNav = 0f;
    private Vector3 ultimaPosMouse;
    // Mouse sobre card/PAUSA da HUD de batalha (atualizado no
    // OnGUI): o LiderController le para o clique no HUD nao
    // virar tiro. Estatico para nao buscar o HUD por quadro.
    public static bool mouseSobreHudBatalha = false;

    // Vitrine 3D: a nave NAO gira mais 360. Fica quase retinha,
    // bico para a esquerda e um pouco para o meio (frente visivel
    // e um pouco do outro lado, pedido do Edlu em 19/12),
    // flutuando: sobe e desce devagar, amplitude pequena.
    // Guinada +22 (antes +38, inclinada demais); sinal positivo
    // porque a camera da vitrine olha de frente (z = +1,2,
    // olhando -Z). Arfagem 5 e rolagem -4: so um toque de
    // inclinacao, sem mergulhar a ponta.
    private static readonly Quaternion PoseNaveVitrine =
        Quaternion.Euler(0f, 22f, 0f) * Quaternion.Euler(5f, 0f, -4f);
    private const float AlturaBaseVitrine = 0.45f;
    private bool luzesVitrineProntas;

    // Confete da vitória (desenhado no OnGUI, funciona com timeScale 0).
    private const int QtdMaxConfete = 110;
    private Vector4[] confeteDados;   // x inicial, velocidade, fase, tamanho
    private int[] confeteCor;
    private float[] confeteGiro;

    // Tela de carregamento (iniciar partida e voltar ao lobby): arte
    // de nave aleatória ao fundo, barra embaixo medindo o progresso
    // real da geração/desmontagem (GameManager.ProgressoCarregamento,
    // suavizada só no desenho, nunca acima do real) e dica aleatória
    // abaixo da barra, trocando a cada ~2,5 s se demorar.
    // Arte: primeiro as imagens próprias do Edlu em
    // Resources/Modelos3D/Carregamento/Carregamento_0..9 (.jpg ou
    // .png, sorteio entre as que existirem); enquanto a pasta estiver
    // vazia, vale o retrato aleatório de personagem
    // (Modelos3D/Retratos/Lider_*) sobre o fundo claro do lobby.
    private int sorteioCarregamentoVisto = -1;
    private Texture2D arteCarregamento;
    private bool arteCarregamentoTelaCheia; // arte própria 1920x1080
    private string nomeNaveCarregamento = "";
    private int dicaCarregamentoIndice;
    private float proximaTrocaDicaCarregamento;
    private float progressoExibidoCarregamento;
    // Gradientes suaves do carregamento em textura única (véu sobre
    // a arte, fundo reserva sem arte e barra): gerados uma vez e
    // reaproveitados. O véu só é refeito se a força dele mudar
    // (arte em tela cheia/reserva ou alto contraste).
    private Texture2D texVeuCarregamento;
    private float veuCarregamentoGerado = -1f;
    private Texture2D texFundoReservaCarregamento;
    private Texture2D texTrilhoBarraCarregamento;
    private Texture2D texPreenchimentoBarraCarregamento;

    // Dicas reais do jogo (mesmas informações do Como Jogar).
    private static readonly string[] DicasCarregamento =
    {
        "Domine os postos avançados: destrua um até a vida zerar para neutralizar e deixe 2+ infantaria (Soldado, Atirador, Corredor, Sniper ET, ET ou soldadinhos) dentro do anel por 4s. Ele rende energia e +4 no limite de tropas.",
        "No controle, [D-pad ←→] troca o card do soldado e [D-pad ↑] cria o soldado selecionado.",
        "[D-pad ↓] alterna a ordem das tropas: Avançar, Seguir, Defender ou Patrulhar. Segurar [D-pad ↑] liga a fila automática do card.",
        "[A] voa e pousa: voando você atira em naves; pousado, atira no chão e nos postos avançados.",
        "[RB] pega um soldado por toque (até 5 embarcados) e solta todos de uma vez. Embarque na base central.",
        "[B] é o tiro triplo e [Y] é o poder especial do seu personagem. Guarde o especial para a base inimiga.",
        "Perto de um posto avançado seu, [L3] evolui a base: ela rende mais energia e fica mais forte.",
        "Zoom da câmera: [LT] aproxima e [RT] afasta. [Start] pausa a partida e [B] continua.",
        "Na Sobrevivência, [View] inicia a onda já, sem esperar a contagem terminar.",
        "Se você morrer, renasce na sua base após 5 segundos. Cure-se voando sobre a sua base central.",
        "Fique de olho no radar: a seta vermelha na borda da tela aponta para a sua base sob ataque.",
        "[LB] seleciona os soldados perto de você, para dar ordens só para eles.",
        "[R3] repete a última encomenda de soldado; segurar [R3] cancela a última da fila e devolve a energia.",
        "Sua base central solta soldadinhos automáticos que marcham para os postos avançados. Cure-se sobre um posto avançado seu, sem apanhar por 3 segundos.",
        "Reciclar: segure [LB] perto de um soldado seu para marcar e segure de novo para confirmar. Devolve metade do custo conforme a vida dele.",
        "Torre Fixa e Gerador são estruturas: construa na base, embarque e solte onde quiser. A Torre atira sozinha e o Gerador rende +3 de energia/s; ordem não move estrutura, reembarque para reposicionar.",
        "Limite de tropas: você sustenta 12 soldados, +4 por Posto Avançado dominado e +4 por Gerador solto no campo. Torre, Gerador e soldadinhos automáticos não contam no limite."
    };

    // Mesmas dicas com as teclas do PC (prompt pelo último
    // dispositivo, padrão do lobby): quem joga no teclado não
    // recebe dica só de botão do controle. Mapeamento conferido
    // na tabela de controles da pausa/Como Jogar.
    private static readonly string[] DicasCarregamentoPc =
    {
        "Domine os postos avançados: destrua um até a vida zerar para neutralizar e deixe 2+ infantaria (Soldado, Atirador, Corredor, Sniper ET, ET ou soldadinhos) dentro do anel por 4s. Ele rende energia e +4 no limite de tropas.",
        "No teclado, [TAB] ou o scroll troca o card do soldado e [Z] (ou [4]–[8]) cria o soldado selecionado.",
        "As teclas [1], [2] e [3] dão as ordens das tropas e [G] manda patrulhar. [C] liga a fila automática do card selecionado.",
        "[ESPAÇO] voa e pousa: voando você atira em naves; pousado, atira no chão e nos postos avançados.",
        "[F] pega um soldado por toque (até 5 embarcados) e solta todos de uma vez. Embarque na base central.",
        "[R] é o tiro triplo e [T] é o poder especial do seu personagem. Guarde o especial para a base inimiga.",
        "Perto de um posto avançado seu, [E] evolui a base: ela rende mais energia e fica mais forte.",
        "Zoom da câmera: o scroll aproxima e afasta. [ESC] pausa e continua a partida.",
        "Na Sobrevivência, [Enter] inicia a onda já, sem esperar a contagem terminar.",
        "Se você morrer, renasce na sua base após 5 segundos. Cure-se voando sobre a sua base central.",
        "Fique de olho no radar: a seta vermelha na borda da tela aponta para a sua base sob ataque.",
        "[Q] seleciona os soldados próximos de você, para dar ordens só para eles.",
        "[V] repete a última encomenda de soldado; [Backspace] cancela a última da fila e devolve a energia.",
        "Sua base central solta soldadinhos automáticos que marcham para os postos avançados. Cure-se sobre um posto avançado seu, sem apanhar por 3 segundos.",
        "Reciclar: segure [Q] perto de um soldado seu para marcar e segure de novo para confirmar. Devolve metade do custo conforme a vida dele.",
        "Torre Fixa e Gerador são estruturas: construa na base, embarque e solte onde quiser. A Torre atira sozinha e o Gerador rende +3 de energia/s; ordem não move estrutura, reembarque para reposicionar.",
        "Limite de tropas: você sustenta 12 soldados, +4 por Posto Avançado dominado e +4 por Gerador solto no campo. Torre, Gerador e soldadinhos automáticos não contam no limite."
    };

    // ---- Dicas contextuais na batalha (sem tela/modo novo) ----
    // Ensinam dentro da HUD que ja existe: uma plaquinha discreta de
    // vidro escuro/moldura ciano acima dos cards, uma dica por vez,
    // so quando o contexto aparece (soldado pronto, base perto com
    // energia p/ evoluir, posto avancado perto etc.). Ao fazer a
    // acao uma vez, a dica e marcada aprendida no save (chaves novas
    // "Orbit_Dica_*", sem opcao nova de menu) e nunca mais volta.
    // Teto de seguranca: so nas 3 primeiras partidas contadas a
    // partir da primeira vez que o sistema roda (base salva), para
    // nao virar ruido de quem ja joga. Prompts pelo ultimo
    // dispositivo (Btn), textos curtos em pt-BR, mesmas informacoes
    // do Como Jogar e das dicas de carregamento.
    // Indices: 0 transformar, 1 criar tropa, 2 embarcar/soltar,
    // 3 dominar Posto Avancado, 4 poderes, 5 evoluir base, 6 ordens,
    // 7 reciclar unidade.
    private const int QtdDicasContextuais = 8;
    private const float TempoMaximoDicaPorPartida = 9f;
    private const float PausaEntreDicas = 4f;
    // Dica de carregamento correspondente a cada dica contextual
    // (indices de DicasCarregamento/DicasCarregamentoPc).
    private static readonly int[] DicaCarregamentoDaContextual =
        { 3, 1, 4, 0, 5, 6, 2, 14 };
    private bool dicasContextuaisCarregadas = false;
    private int dicasAprendidasMascara = 0;
    private int dicasPartidasBase = 0;
    private int sorteioDicasPartida = -1;
    private float inicioDicasPartida = 0f;
    private int dicaAtual = -1;
    private float dicaAtualDesde = 0f;
    private float proximaDicaEm = 0f;
    private readonly float[] dicaTempoMostradoNaPartida =
        new float[QtdDicasContextuais];
    // Buffers reaproveitados (OnGUI roda varias vezes por quadro;
    // nada de alocar array a cada chamada no Xbox).
    private readonly bool[] dicaAprendeuBuffer =
        new bool[QtdDicasContextuais];
    private readonly int[] dicaPrioridadeBuffer =
        new int[QtdDicasContextuais];

    void Start()
    {
        InicializarBrilhosLobby();
        OpcoesOrbit.GarantirCarregado();
        ProgressoOrbit.GarantirCarregado();
        SonsOrbit.IniciarMusica();
    }

    private void InicializarBrilhosLobby()
    {
        if (posicoesBrilho != null) return;

        posicoesBrilho = new Vector2[QtdBrilhosLobby];
        velocidadesBrilho = new float[QtdBrilhosLobby];
        for (int i = 0; i < QtdBrilhosLobby; i++)
        {
            posicoesBrilho[i] = new Vector2(Random.Range(0.05f, 0.95f), Random.Range(0.08f, 0.92f));
            velocidadesBrilho[i] = Random.Range(0.8f, 2.0f);
        }
    }

    public void ForcarLobby()
    {
        jogoPausado = false;
        slotAbertoParaTroca = -1;
        confirmandoCompra = false;
        indiceBotaoLobby = 0;
        // Foco do fim de partida nao vaza para a proxima: sem
        // isto, um fim sem proxima fase (foco forcado no Lobby)
        // deixava o [A] do fim seguinte indo ao lobby.
        focoFim = 0;
        telaAtual = TelaMenu.Lobby;
        if (GameManager.Instance != null) GameManager.Instance.AtualizarVisualVitrineLider();
    }

    // Imagem de Assets/Resources/<caminho> (sem extensão), com cache.
    // Devolve null se o arquivo ainda não estiver lá — aí quem chamou
    // usa o visual atual (fallback), sem erro.
    private Texture2D ObterImagemResources(string caminho)
    {
        if (string.IsNullOrEmpty(caminho)) return null;
        if (cacheImagensResources.TryGetValue(caminho, out Texture2D emCache))
            return emCache;
        Texture2D textura = Resources.Load<Texture2D>(caminho);
        if (textura == null)
        {
            // PNG importado como Sprite (2D/UI): usa a textura dele.
            Sprite sprite = Resources.Load<Sprite>(caminho);
            if (sprite != null) textura = sprite.texture;
        }
        if (textura != null)
        {
            // Qualidade: filtragem trilinear + anisotrópica nas
            // imagens carregadas (logo, ícones, fundos, retratos)
            // para não serrilhar/borrar ao escalar na tela.
            textura.filterMode = FilterMode.Trilinear;
            textura.anisoLevel = 8;
            textura.mipMapBias = -0.25f;
        }
        cacheImagensResources[caminho] = textura;
        return textura;
    }

    // Imagem do kit do lobby: Resources/Modelos3D/Lobby/<nome>.png,
    // preguiçosa e cacheada pelo ObterImagemResources (a ausência
    // também fica em cache, então não procura a cada quadro). Null
    // quando o arquivo não foi extraído: quem chamou usa o fallback.
    private Texture2D ObterImagemLobby(string nome)
    {
        return ObterImagemResources("Modelos3D/Lobby/" + nome);
    }

    // Arte dos cards da tela MODOS DE JOGO. Antes ela vivia só nos
    // campos do Inspector apontando para PNGs soltos em Assets/Scenes/
    // (Modo_1..3); na limpeza de 19/12 esses PNGs foram apagados e os
    // cards ficaram vazios. Agora a arte mora em Resources, na pasta
    // organizada Modelos3D/Modos/ (Modo_Livre/Modo_Campanha/
    // Modo_Sobrevivencia, aceita tambem Modo_1..3), e o campo do
    // Inspector continua como reserva se ainda estiver ligado.
    private Texture2D ObterArteModo(int indiceModo, Texture2D reservaInspector)
    {
        string[] nomes = { "Modo_Livre", "Modo_Campanha", "Modo_Sobrevivencia" };
        int i = Mathf.Clamp(indiceModo, 0, 2);
        Texture2D arte = ObterImagemResources("Modelos3D/Modos/" + nomes[i]);
        if (arte == null)
            arte = ObterImagemResources("Modelos3D/Modos/Modo_" + (i + 1));
        return arte != null ? arte : reservaInspector;
    }

    // Kit de ícones novo (opcional): PNGs em
    // Resources/Modelos3D/Icones/ (Icone_Moeda, Icone_Energia,
    // Icone_Vida, Icone_Escudo, Icone_Ataque, Icone_Tempo,
    // Icone_Conquista, Icone_Opcoes, Icone_Bolsa, Icone_Loja,
    // Icone_Jogar, Icone_Nave), carregados sem extensão e com o
    // mesmo cache preguiçoso (a ausência também fica em cache).
    // Null quando o arquivo não foi extraído: quem chamou mantém o
    // desenho/símbolo atual (fallback), sem erro. Como o cache
    // guarda a ausência, depois de extrair o kit é preciso
    // reiniciar o jogo para os ícones aparecerem.
    private Texture2D ObterIconeKit(string nome)
    {
        return ObterImagemResources("Modelos3D/Icones/" + nome);
    }

    // Kit de botões desenhados (opcional): PNGs sem texto em
    // Resources/Modelos3D/Botoes/ (Aba_Normal, Aba_Focada,
    // BotaoJogar_Normal, BotaoJogar_Focado, BotaoPadrao_Normal,
    // BotaoPadrao_Focado, Painel_Normal, Painel_Focado,
    // BotaoVoltar_Normal, BotaoVoltar_Focado,
    // BotaoSelecionar_Normal, BotaoSelecionar_Focado e os pintados
    // BotaoSelecionarA/Enter_Normal/Focado, BotaoVoltarB/ESC_Normal/Focado), mesmo
    // cache preguiçoso. Null quando o arquivo não foi extraído:
    // quem chamou mantém o desenho atual por código (fallback),
    // sem erro. Depois de extrair o kit é preciso reiniciar o
    // jogo para as peças aparecerem (ausência em cache).
    private Texture2D ObterBotaoDesenhado(string nome)
    {
        return ObterImagemResources("Modelos3D/Botoes/" + nome);
    }

    // Emblema da conquista (kit de emblemas, 23/12): primeiro o
    // da família no nível atual, PNG individual em
    // Resources/Modelos3D/Botoes/Conquista_<familia>_<1-5>.png
    // (losangos embaixo = nível; branco/cinza tingível, o card
    // tinge dourado/ciano). Sem ele (pacote não extraído), cai
    // para o emblema antigo Conquista_<idEmblema>.png; sem
    // nenhum, null e quem chamou usa o ícone/estrela de sempre.
    private Texture2D ObterEmblemaConquista(string idFamilia,
        int nivel, string idEmblema)
    {
        if (!string.IsNullOrEmpty(idFamilia) && nivel >= 1)
        {
            Texture2D porNivel = ObterBotaoDesenhado(
                "Conquista_" + idFamilia + "_" +
                Mathf.Clamp(nivel, 1, 5));
            if (porNivel != null) return porNivel;
        }
        if (!string.IsNullOrEmpty(idEmblema))
            return ObterBotaoDesenhado("Conquista_" + idEmblema);
        return null;
    }

    // Ícones das patentes (sistema de 25: Recruta/Elite/Tenente/
    // Capitão/General, Nv. 1 a 5): PNGs em
    // Resources/Modelos3D/Patentes/Patente_<Categoria>_<nivel>
    // (categoria sem acento, ex.: Patente_Elite_3, Patente_Capitao_5),
    // mesmo cache preguiçoso. Null sem o arquivo: quem chamou usa o
    // ícone/símbolo atual (fallback). Depois de extrair os ícones é
    // preciso reiniciar o jogo para aparecerem (ausência em cache).
    private Texture2D ObterIconePatente(int indice)
    {
        return ObterImagemResources("Modelos3D/Patentes/" +
            ProgressoOrbit.ArquivoIconePatenteIndice(indice));
    }

    private Texture2D ObterIconePatenteAtual()
    {
        return ObterIconePatente(ProgressoOrbit.IndicePatente);
    }

    // Desenha o ícone do kit cabendo na área (proporção mantida).
    // Devolve false se o arquivo não existir, para o chamador usar
    // o fallback de sempre.
    private bool DesenharIconeKit(Rect area, string nome)
    {
        Texture2D icone = ObterIconeKit(nome);
        if (icone == null) return false;
        Color corAnt = GUI.color;
        GUI.color = Color.white;
        GUI.DrawTexture(area, icone, ScaleMode.ScaleToFit, true);
        GUI.color = corAnt;
        return true;
    }

    // Linha "ícone + texto" centrada na área (tempo de criação dos
    // cards). Sem o ícone do kit, desenha só o texto de sempre.
    private void DesenharTextoComIconeKit(Rect area, string nomeIcone,
        string texto, string textoComIcone, GUIStyle estilo)
    {
        texto = IdiomaOrbit.Traduzir(texto); // idioma (IdiomaOrbit)
        textoComIcone = IdiomaOrbit.Traduzir(textoComIcone);
        Texture2D icone = ObterIconeKit(nomeIcone);
        int tamOriginalIcone = estilo.fontSize;
        int tamMinimoIcone = Mathf.Max(9, Mathf.RoundToInt(
            tamOriginalIcone / OpcoesOrbit.FatorTexto));
        if (icone == null)
        {
            AjustarFonteParaCaber(estilo, texto, area.width,
                tamMinimoIcone);
            GUI.Label(area, texto, estilo);
            estilo.fontSize = tamOriginalIcone;
            return;
        }
        float tamIcone = Mathf.Min(area.height, 16f);
        // Com "texto maior" o conjunto icone+texto encolhe para
        // caber na area em vez de vazar dos dois lados.
        AjustarFonteParaCaber(estilo, textoComIcone,
            area.width - tamIcone - 4f, tamMinimoIcone);
        conteudoMedirTexto.text = textoComIcone;
        float largTexto = estilo.CalcSize(conteudoMedirTexto).x;
        float inicioX = area.center.x - (tamIcone + 4f + largTexto) * 0.5f;
        Color corAnt = GUI.color;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(inicioX,
            area.center.y - tamIcone * 0.5f, tamIcone, tamIcone),
            icone, ScaleMode.ScaleToFit, true);
        GUI.color = corAnt;
        TextAnchor alinhamentoAnt = estilo.alignment;
        estilo.alignment = TextAnchor.MiddleLeft;
        GUI.Label(new Rect(inicioX + tamIcone + 4f, area.y,
            largTexto + 2f, area.height), textoComIcone, estilo);
        estilo.alignment = alinhamentoAnt;
        estilo.fontSize = tamOriginalIcone;
    }

    // Fonte opcional do lobby (FonteLobby.ttf/.otf na pasta do kit),
    // carregada uma única vez. Só é aceita se tiver os acentos que o
    // lobby usa; sem ela (ou sem acento), vale a fonte padrão.
    private Font ObterFonteLobby()
    {
        if (fonteLobbyProcurada) return fonteLobby;
        fonteLobbyProcurada = true;
        Font candidata = Resources.Load<Font>("Modelos3D/Lobby/FonteLobby");
        if (candidata != null &&
            candidata.HasCharacter('A') && candidata.HasCharacter('Í') &&
            candidata.HasCharacter('Ç') && candidata.HasCharacter('Õ') &&
            candidata.HasCharacter('•'))
            fonteLobby = candidata;
        return fonteLobby;
    }

    // Cópia de estilo só para textos do lobby: aplica a fonte opcional
    // do kit (se houver), desliga rich text (nome de nave com "<" não
    // vira marcação) e corta o excesso dentro da área em vez de vazar
    // por cima dos vizinhos.
    private GUIStyle CriarEstiloLobby(GUIStyle estiloBase)
    {
        GUIStyle estilo = new GUIStyle(estiloBase);
        Font fonte = ObterFonteLobby();
        if (fonte != null) estilo.font = fonte;
        estilo.richText = false;
        estilo.clipping = TextClipping.Clip;
        estilo.normal.background = null;
        estilo.hover.background = null;
        estilo.active.background = null;
        estilo.focused.background = null;
        return estilo;
    }

    // Tamanho de fonte respeitando a opcao "texto maior"
    // (OpcoesOrbit.FatorTexto: 1 ou 1,22). Toda fonte fixa das
    // telas passa por aqui; antes ~107 tamanhos escritos na mao
    // (Modos, Preparacoes, Progresso, Conquistas, Bolsa, Loja...)
    // ignoravam a opcao e nao cresciam.
    private static int FonteTexto(float tamanhoBase)
    {
        return Mathf.Max(1,
            Mathf.RoundToInt(tamanhoBase * OpcoesOrbit.FatorTexto));
    }

    // Label que nao corta com "texto maior": se o texto ampliado
    // nao couber na largura (linha unica) ou na altura da faixa
    // (inclui texto com quebra de linha), a fonte encolhe so ate
    // caber -- nunca abaixo do tamanho base, que ja cabia antes
    // da opcao. Com a opcao desligada nada muda. O tamanho do
    // estilo e restaurado no fim: estilos reaproveitados em grade
    // (celula de patente, card de conquista...) nao ficam menores
    // para o item seguinte. Texto ja traduzido por quem chama.
    private void DesenharLabelCaber(Rect area, string texto,
        GUIStyle estilo)
    {
        if (estilo == null)
        {
            GUI.Label(area, texto);
            return;
        }
        int tamOriginal = estilo.fontSize;
        int tamMinimo = Mathf.Max(9, Mathf.RoundToInt(
            tamOriginal / OpcoesOrbit.FatorTexto));
        if (!estilo.wordWrap)
            AjustarFonteParaCaber(estilo, texto, area.width, tamMinimo);
        conteudoMedirTexto.text = texto;
        while (estilo.fontSize > tamMinimo &&
               estilo.CalcHeight(conteudoMedirTexto,
                   Mathf.Max(1f, area.width)) >
                   area.height * 1.18f + 2f)
            estilo.fontSize--;
        GUI.Label(area, texto, estilo);
        estilo.fontSize = tamOriginal;
    }

    // Texto do lobby: UMA escrita so, sem sombra deslocada
    // (a copia borrava/duplicava a letra sob a escala da tela).
    private void DesenharLabelLobby(Rect area, string texto, GUIStyle estilo)
    {
        // Idioma: todo texto do lobby/menus passa por aqui.
        // DesenharLabelCaber encolhe a fonte ampliada onde a
        // grade e densa, em vez de cortar a letra.
        DesenharLabelCaber(area, IdiomaOrbit.Traduzir(texto), estilo);
    }

    // Encolhe a fonte do estilo até o texto caber na largura dada
    // (nunca abaixo do mínimo), para janela estreita/texto maior não
    // cortarem nem estourarem o layout.
    private void AjustarFonteParaCaber(GUIStyle estilo, string texto,
        float larguraMaxima, int fonteMinima)
    {
        conteudoMedirTexto.text = texto;
        while (estilo.fontSize > fonteMinima &&
               estilo.CalcSize(conteudoMedirTexto).x > larguraMaxima)
            estilo.fontSize--;
    }

    // Retrato do personagem: Resources/Retratos/Lider_<id>.png, senão
    // o ícone do Inspector, senão null (quadrado colorido de sempre).
    private Texture2D ObterRetratoLider(int liderId)
    {
        // Nome novo Lider_<id>_<Nome>; antigo Lider_<id> como reserva.
        string nomeNovo = ModeloOrbit.NomeArquivoRetratoLider(liderId);
        Texture2D retrato = (nomeNovo != null)
            ? ObterImagemResources("Modelos3D/Retratos/" + nomeNovo) : null;
        if (retrato == null)
            retrato = ObterImagemResources("Modelos3D/Retratos/Lider_" + liderId);
        if (retrato != null) return retrato;
        return (iconesPersonagens != null && liderId >= 0 &&
                liderId < iconesPersonagens.Length)
            ? iconesPersonagens[liderId] : null;
    }

    // Retrato da tropa: Resources/Retratos/Tropa_<id>.png, senão o
    // ícone do Inspector, senão null (emblema de sempre).
    // Cache por id dos retratos/imagens mais pedidos no HUD de batalha
    // (null também fica em cache: sem arquivo, não procura de novo).
    private readonly Texture2D[] cacheRetratoTropa = new Texture2D[16];
    private readonly bool[] cacheRetratoTropaPronto = new bool[16];
    private readonly Texture2D[] cacheImagemPoder = new Texture2D[32];
    private readonly bool[] cacheImagemPoderPronto = new bool[32];

    private Texture2D ObterRetratoTropa(int tropaId)
    {
        if (tropaId >= 0 && tropaId < cacheRetratoTropa.Length &&
            cacheRetratoTropaPronto[tropaId])
            return cacheRetratoTropa[tropaId];
        Texture2D resultado = ObterRetratoTropaSemCache(tropaId);
        if (tropaId >= 0 && tropaId < cacheRetratoTropa.Length)
        {
            cacheRetratoTropa[tropaId] = resultado;
            cacheRetratoTropaPronto[tropaId] = true;
        }
        return resultado;
    }

    private Texture2D ObterRetratoTropaSemCache(int tropaId)
    {
        // Nome novo Tropa_<id>_<Nome>; antigo Tropa_<id> como reserva.
        string nomeNovo = ModeloOrbit.NomeArquivoRetratoTropa(tropaId);
        Texture2D retrato = (nomeNovo != null)
            ? ObterImagemResources("Modelos3D/Retratos/" + nomeNovo) : null;
        if (retrato == null)
            retrato = ObterImagemResources("Modelos3D/Retratos/Tropa_" + tropaId);
        // Caminhão Médico (tropa 12): retrato próprio
        // Retratos/Tropa_12_CaminhaoMedico.png quando existir;
        // sem ele, emblema verde da paleta (sem reaproveitar outro).
        // ET (tropa 11): retrato próprio Tropa_11_ET.png (reserva
        // Tropa_11.png); sem ele, reaproveita o do personagem 1.
        if (retrato == null && tropaId == SoldadoETOrbit.IdTropa)
            retrato = ObterRetratoLider(1); // personagem Batedora ET
        if (retrato != null) return retrato;
        return (iconesSoldados != null && tropaId >= 0 &&
                tropaId < iconesSoldados.Length)
            ? iconesSoldados[tropaId] : null;
    }

    // Retrato do comandante inimigo (cartao superior direito da
    // batalha): Modelos3D/Retratos/Comandante_Inimigo.png; reservas
    // Retrato_Inimigo e Inimigo na mesma pasta. Sem arquivo, null e
    // o cartao volta ao icone/sigla de sempre (X).
    private Texture2D ObterRetratoInimigo()
    {
        Texture2D retrato = ObterImagemResources(
            "Modelos3D/Retratos/Comandante_Inimigo");
        if (retrato == null)
            retrato = ObterImagemResources(
                "Modelos3D/Retratos/Retrato_Inimigo");
        if (retrato == null)
            retrato = ObterImagemResources(
                "Modelos3D/Retratos/Inimigo");
        return retrato;
    }

    // Imagem do poder: primeiro a do personagem equipado
    // (Modelos3D/Poderes/Poder_<liderId>_1.png ou _2.png), senão a
    // geral (Poder_1.png / Poder_2.png), senão null (caixa de sempre).
    // Assim cada personagem pode ganhar imagem própria depois, sem
    // mudar código: é só colocar o arquivo com esse nome na pasta.
    private Texture2D ObterImagemPoder(int liderId, int numeroPoder)
    {
        int chavePoder = liderId * 2 + (numeroPoder - 1);
        if (chavePoder >= 0 && chavePoder < cacheImagemPoder.Length &&
            cacheImagemPoderPronto[chavePoder])
            return cacheImagemPoder[chavePoder];
        Texture2D resultado = ObterImagemPoderSemCache(liderId, numeroPoder);
        if (chavePoder >= 0 && chavePoder < cacheImagemPoder.Length)
        {
            cacheImagemPoder[chavePoder] = resultado;
            cacheImagemPoderPronto[chavePoder] = true;
        }
        return resultado;
    }

    // Artes dos especiais (zip OrbitDominion_Especiais, extraido
    // dentro de Orbit dominion): nomes reais dos 20 arquivos em
    // Modelos3D/Especiais/. Tabela explicita porque o nome do
    // personagem 1 no arquivo (NaveBatedoraET) difere do catalogo.
    private static readonly string[] NomesEspecialPorLider =
    {
        "Especial_0_VanguardaEstelar", "Especial_1_NaveBatedoraET",
        "Especial_2_MutanteAladoZumbi", "Especial_3_ComandanteGrey",
        "Especial_4_ColossoInfectado", "Especial_5_InterceptorCiborgue",
        "Especial_6_RainhaEnxame", "Especial_7_ArcontePlasmatico",
        "Especial_8_TitaMecanicoX9", "Especial_9_ImperadorGalactico"
    };

    private Texture2D ObterImagemPoderSemCache(int liderId, int numeroPoder)
    {
        // 1) Arte do especial do personagem/poder (Especiais/).
        if (liderId >= 0 && liderId < NomesEspecialPorLider.Length)
        {
            Texture2D especial = ObterImagemResources(
                "Modelos3D/Especiais/" + NomesEspecialPorLider[liderId] +
                "_" + numeroPoder);
            if (especial != null) return especial;
        }
        // 2) Nome Poder_<id>_<Nome>_<n> em Poderes/; antigo depois.
        string nomeNovo = ModeloOrbit.NomeArquivoPoderLider(
            liderId, numeroPoder);
        Texture2D imagem = (nomeNovo != null)
            ? ObterImagemResources("Modelos3D/Poderes/" + nomeNovo) : null;
        if (imagem != null) return imagem;
        imagem = ObterImagemResources(
            "Modelos3D/Poderes/Poder_" + liderId + "_" + numeroPoder);
        if (imagem != null) return imagem;
        // 3) Geral Poder_1/_2; sem nada, null (caixa de sempre).
        return ObterImagemResources("Modelos3D/Poderes/Poder_" + numeroPoder);
    }

    // Textura do botão Voltar: Resources/Botoes/Botao_Voltar.png
    // (sem texto dentro; o código escreve por cima), senão a arte do
    // Inspector de sempre.
    private Texture2D TexturaBotaoVoltar()
    {
        Texture2D textura = ObterImagemResources("Modelos3D/Botoes/Botao_Voltar");
        return textura != null ? textura : texBotaoVoltarModo;
    }

    // Pluga a nave do jogo no palco da vitrine (PalcoVitrine3D): o
    // modelo de voo do personagem equipado (Nave_<id>_<Nome>.fbx) ou
    // a nave padrão (Nave_Padrao.fbx). Troca sozinha quando o
    // personagem muda na bolsa. Sem modelo nenhum, vitrineModeloNave
    // fica null e a vitrine antiga da cena (modelosLideres3D)
    // continua valendo.
    private void GarantirModeloVitrineNave(int liderId)
    {
        PerfilManager perfil = PerfilManager.Instance;
        DadosSkin skin = (perfil != null &&
            perfil.ObterLiderEquipado().id == liderId)
            ? perfil.ObterSkinEquipada() : null;
        int numeroSkin = skin != null ? skin.numeroSkin : 0;
        string caminhoSkin =
            ModeloOrbit.CaminhoModeloSkinLider(liderId, numeroSkin);
        GarantirModeloVitrineGenerica(
            caminhoSkin ?? ModeloOrbit.CaminhoModeloVooLider(liderId),
            ModeloOrbit.AjusteGiro.GiroVoo(liderId),
            "nave-" + liderId + "-skin-" + numeroSkin, -1,
            numeroSkin > 0 && caminhoSkin == null,
            skin != null ? skin.corSkin : Color.white, true);
    }

    // Vitrine da loja: mostra flutuando o modelo do item focado na
    // grade (mouse ou controle), para ver antes de comprar.
    // Personagem: nave dele. Soldados: modelo da tropa. Skins: nave
    // do personagem equipado tingida com a cor da skin focada.
    private void GarantirModeloVitrineLoja(PerfilManager perfil)
    {
        if (perfil == null) return;
        string caminho;
        float giro;
        string chave;
        int tipoTropaPrimitivo;
        bool aplicarTint;
        Color corTint;
        ResolverItemFocadoLoja(perfil, out caminho, out giro, out chave,
            out tipoTropaPrimitivo, out aplicarTint, out corTint, out _);
        GarantirModeloVitrineGenerica(caminho, giro, chave,
            tipoTropaPrimitivo, aplicarTint, corTint, abaLoja != 1);
    }

    // Traduz aba + foco da loja no modelo que a vitrine deve mostrar.
    // A ordem é a mesma da grade desenhada (soldados sem preço de
    // loja ficam fora, igual aos cards).
    private void ResolverItemFocadoLoja(PerfilManager perfil,
        out string caminho, out float giro, out string chave,
        out int tipoTropaPrimitivo, out bool aplicarTint, out Color corTint,
        out string nomeItem)
    {
        caminho = null;
        giro = 0f;
        chave = "loja-vazia";
        tipoTropaPrimitivo = -1;
        aplicarTint = false;
        corTint = Color.white;
        nomeItem = "";

        if (abaLoja == 0 && perfil.catalogoLideres.Count > 0)
        {
            int idx = Mathf.Clamp(focoGradeIndex, 0,
                perfil.catalogoLideres.Count - 1);
            DadosLider lider = perfil.catalogoLideres[idx];
            // Prévia com a skin lembrada desta nave (FBX da
            // skin ou nave tingida), igual à vitrine da Bolsa.
            DadosSkin skinLider = perfil.ObterSkinDoLider(lider.id);
            int numeroSkinLider = skinLider != null
                ? skinLider.numeroSkin : 0;
            string caminhoSkinLider = ModeloOrbit
                .CaminhoModeloSkinLider(lider.id, numeroSkinLider);
            caminho = caminhoSkinLider
                ?? ModeloOrbit.CaminhoModeloVooLider(lider.id);
            giro = ModeloOrbit.AjusteGiro.GiroVoo(lider.id);
            chave = "loja-lider-" + lider.id + "-skin-" + numeroSkinLider;
            aplicarTint = numeroSkinLider > 0 && caminhoSkinLider == null;
            corTint = skinLider != null ? skinLider.corSkin : Color.white;
            nomeItem = lider.nome;
        }
        else if (abaLoja == 1)
        {
            int totalVendaveis = 0;
            foreach (DadosTropaCatalogo tr in perfil.catalogoTropas)
                if (tr.precoLoja < 9999) totalVendaveis++;
            if (totalVendaveis == 0) return;
            int idx = Mathf.Clamp(focoGradeIndex, 0, totalVendaveis - 1);
            DadosTropaCatalogo tropa = null;
            int posicao = 0;
            foreach (DadosTropaCatalogo tr in perfil.catalogoTropas)
            {
                if (tr.precoLoja >= 9999) continue;
                if (posicao == idx) { tropa = tr; break; }
                posicao++;
            }
            if (tropa == null) return;
            if (tropa.id >= 0 &&
                tropa.id < ModeloOrbit.NomesTropaPorTipo.Length)
            {
                string candidato = "Modelos3D/" +
                    ModeloOrbit.NomesTropaPorTipo[tropa.id];
                if (ModeloOrbit.ExisteModelo(candidato))
                    caminho = candidato;
            }
            giro = ModeloOrbit.AjusteGiro.GiroTropa(tropa.id);
            chave = "loja-tropa-" + tropa.id;
            // Sem FBX da tropa, a vitrine monta a forma primitiva
            // dela (a mesma da batalha), em vez de ficar vazia.
            tipoTropaPrimitivo = tropa.id;
            nomeItem = tropa.nome;
        }
        else if (abaLoja == 2 && perfil.SkinsDoLiderEquipado().Count > 0)
        {
            int idx = Mathf.Clamp(focoGradeIndex, 0,
                perfil.SkinsDoLiderEquipado().Count - 1);
            DadosSkin skin = perfil.SkinsDoLiderEquipado()[idx];
            DadosLider liderEq = perfil.ObterLiderEquipado();
            caminho = ModeloOrbit.CaminhoModeloSkinLider(
                liderEq.id, skin.numeroSkin)
                ?? ModeloOrbit.CaminhoModeloVooLider(liderEq.id);
            giro = ModeloOrbit.AjusteGiro.GiroVoo(liderEq.id);
            chave = "loja-skin-" + liderEq.id + "-" + skin.id;
            aplicarTint = skin.numeroSkin > 0 &&
                ModeloOrbit.CaminhoModeloSkinLider(
                    liderEq.id, skin.numeroSkin) == null;
            corTint = skin.corSkin;
            nomeItem = skin.nome;
        }
    }

    // Núcleo da vitrine: um modelo só no palco, trocado apenas
    // quando a chave muda (seleção/personagem). Mesmo modelo com
    // outra cor (navegar nas skins) só retinge, sem replugar.
    private void GarantirModeloVitrineGenerica(string caminho, float giro,
        string chave, int tipoTropaPrimitivo, bool aplicarTint, Color corTint,
        bool ehNave)
    {
        vitrineEhNave = ehNave;
        if (chave == vitrineChaveAtual &&
            (vitrineModeloNave != null || caminho == null ||
             vitrineIndisponivel))
        {
            if (vitrineModeloNave != null &&
                !vitrineModeloNave.activeSelf)
                vitrineModeloNave.SetActive(true);
            return;
        }

        // Mesmo FBX já plugado: só a cor muda (prévia de skin).
        if (vitrineModeloNave != null && caminho != null &&
            caminho == vitrineCaminhoAtual && aplicarTint)
        {
            ModeloOrbit.Tingir(vitrineModeloNave, corTint, 0.55f);
            vitrineTintSujo = true;
            vitrineChaveAtual = chave;
            return;
        }

        if (vitrineModeloNave != null)
        {
            vitrineModeloNave.SetActive(false);
            Destroy(vitrineModeloNave);
            vitrineModeloNave = null;
        }
        vitrineChaveAtual = chave;
        vitrineCaminhoAtual = caminho;
        vitrineTintSujo = false;
        vitrineIndisponivel = false;
        if (caminho == null && tipoTropaPrimitivo < 0) return;

        Transform palco = ObterPalcoVitrine();
        if (palco == null)
        {
            vitrineIndisponivel = true;
            return;
        }
        GarantirLuzesVitrine(palco);

        // A câmera da vitrine (CamVitrine3D) fica pertinho do palco
        // (z = 1,2, na altura y = 0,5): o modelo entra menor que na
        // batalha e centrado na altura da câmera, senão estoura o
        // enquadramento da RenderTexture. O giro é num pivô no centro
        // do modelo, para girar no lugar mesmo se a origem do FBX
        // vier deslocada.
        GameObject pivo = new GameObject("Vitrine_Pivo_Nave");
        pivo.transform.SetParent(palco, false);
        pivo.transform.localPosition = new Vector3(0f, AlturaBaseVitrine, 0f);
        pivo.transform.localRotation = Quaternion.identity;
        pivo.transform.localScale = Vector3.one;

        // Batedora ET e Soldado: vitrine pelo visual animado da
        // batalha (idle/mirando), não pelo FBX cru em pose de
        // descanso.
        GameObject suporte = (caminho != null &&
                tipoTropaPrimitivo != SoldadoETOrbit.IdTropa &&
                tipoTropaPrimitivo != SoldadoRecrutaOrbit.IdTropa)
            ? ModeloOrbit.Plugar(pivo.transform, caminho,
                new ModeloOrbit.Opcoes
                {
                    nomeSuporte = "Vitrine_Nave_Lider",
                    tamanhoAlvo = ehNave ? 1.26f : 0.85f,
                    usarAltura = false,
                    ancoragem = ModeloOrbit.Ancoragem.Centro,
                    giroYGraus = giro
                })
            : null;

        if (suporte == null && tipoTropaPrimitivo >= 0)
        {
            // Tropa sem FBX: forma primitiva da batalha, encolhida
            // para o enquadramento da vitrine e centrada no pivô.
            bool ehSoldadoAnimado =
                tipoTropaPrimitivo == SoldadoETOrbit.IdTropa ||
                tipoTropaPrimitivo == SoldadoRecrutaOrbit.IdTropa;
            GameObject visual = TropaController.CriarVisualTropa(
                pivo.transform, tipoTropaPrimitivo,
                new Color(0.20f, 0.55f, 1.00f),
                ehSoldadoAnimado
                    ? new Vector3(0.5f, 0.5f, 0.5f)
                    : new Vector3(0.34f, 0.34f, 0.34f),
                null, ehSoldadoAnimado ? 0.82f : -1f);
            if (visual != null)
            {
                visual.transform.localPosition = new Vector3(0f, -0.25f, 0f);
                suporte = visual;
            }
        }

        if (suporte == null)
        {
            Destroy(pivo);
            vitrineIndisponivel = true;
            return;
        }
        vitrineModeloNave = pivo;
        AjustarEnquadramentoVitrine(pivo, palco, ehNave);
        if (aplicarTint)
        {
            ModeloOrbit.Tingir(vitrineModeloNave, corTint, 0.55f);
            vitrineTintSujo = true;
        }
    }

    // Enquadramento por largura/altura projetada: a nave tem que
    // PREENCHER a vitrine (foto do Edlu 20/12: algumas naves novas
    // apareciam pequenas no lobby, porque a maior dimensao delas e
    // o comprimento/profundidade e a silhueta projetada ficava
    // miuda; o fit antigo so encolhia, nunca aumentava). Agora o
    // fator e resolvido para a silhueta ocupar ~92% do quadro,
    // aumentando ou diminuindo, com busca binaria que ja conta a
    // perspectiva (a frente amplia ao aproximar da camera).
    // NAO le vertices do modelo importado: FBX do Tripo vem com
    // Read/Write desligado e acessar sharedMesh.vertices gera erro
    // no Console ("isReadable is false"). Amostra a superficie do
    // elipsoide inscrito nos bounds locais de cada malha (bounds e
    // acessivel sem Read/Write), que aproxima bem a silhueta real
    // sem o exagero dos cantos vazios da caixa envolvente.
    // Tropa (ehNave=false) continua so encolhendo se passar do
    // quadro, para nao virar gigante na loja.
    private void AjustarEnquadramentoVitrine(GameObject pivo,
        Transform palco, bool ehNave)
    {
        if (pivo == null || palco == null) return;
        pivo.transform.localRotation = ehNave
            ? PoseNaveVitrine : Quaternion.identity;
        pivo.transform.localScale = Vector3.one;

        float aspecto = (texturaVitrine3D != null &&
                texturaVitrine3D.height > 0)
            ? (float)texturaVitrine3D.width / texturaVitrine3D.height
            : 1f;
        float tanVertical = Mathf.Tan(30f * Mathf.Deg2Rad); // FOV 60
        float tanHorizontal = tanVertical * Mathf.Max(0.5f, aspecto);
        const float limite = 0.92f;

        // Amostras da silhueta em coordenadas do palco (pivo em
        // y = AlturaBaseVitrine, camera em y = 0,5 / z = 1,2).
        var amostras = new System.Collections.Generic.List<Vector3>();
        foreach (MeshFilter filtro in
                 pivo.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filtro == null || filtro.sharedMesh == null) continue;
            Bounds caixa = filtro.sharedMesh.bounds;
            for (int a = 0; a < 24; a++)
            {
                float theta = a * Mathf.PI * 2f / 24f;
                for (int b = 0; b <= 12; b++)
                {
                    float phi = b * Mathf.PI / 12f;
                    Vector3 direcao = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta),
                        Mathf.Cos(phi),
                        Mathf.Sin(phi) * Mathf.Sin(theta));
                    Vector3 pontoLocal = caixa.center +
                        Vector3.Scale(caixa.extents, direcao);
                    Vector3 mundo = filtro.transform
                        .TransformPoint(pontoLocal);
                    amostras.Add(palco.InverseTransformPoint(mundo));
                }
            }
        }

        // Personagem com rig (SkinnedMeshRenderer) nao tem
        // MeshFilter: usa os bounds de mundo do renderer, tambem
        // sem ler vertices.
        foreach (SkinnedMeshRenderer pele in
                 pivo.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (pele == null) continue;
            Bounds caixa = pele.bounds;
            for (int a = 0; a < 24; a++)
            {
                float theta = a * Mathf.PI * 2f / 24f;
                for (int b = 0; b <= 12; b++)
                {
                    float phi = b * Mathf.PI / 12f;
                    Vector3 direcao = new Vector3(
                        Mathf.Sin(phi) * Mathf.Cos(theta),
                        Mathf.Cos(phi),
                        Mathf.Sin(phi) * Mathf.Sin(theta));
                    Vector3 mundo = caixa.center +
                        Vector3.Scale(caixa.extents, direcao);
                    amostras.Add(palco.InverseTransformPoint(mundo));
                }
            }
        }
        if (amostras.Count == 0) return;

        // Maior ocupacao do quadro com o pivo escalado por fator
        // (escala em torno do centro do pivo, com perspectiva).
        System.Func<float, float> ocupacao = fator =>
        {
            float maior = 0f;
            for (int i = 0; i < amostras.Count; i++)
            {
                Vector3 q = amostras[i];
                float x = q.x * fator;
                float y = AlturaBaseVitrine +
                    (q.y - AlturaBaseVitrine) * fator;
                float z = q.z * fator;
                float distancia = 1.2f - z;
                if (distancia < 0.25f) distancia = 0.25f;
                float nx = Mathf.Abs(x) /
                    (distancia * tanHorizontal);
                float ny = Mathf.Abs(y - 0.5f) /
                    (distancia * tanVertical);
                if (nx > maior) maior = nx;
                if (ny > maior) maior = ny;
            }
            return maior;
        };

        float ocupacaoAtual = ocupacao(1f);
        if (ocupacaoAtual <= 0.0001f) return;
        if (!ehNave && ocupacaoAtual <= limite) return;

        // Busca binaria do fator que encosta no limite. Nave pode
        // crescer ate 2,6x (as pequenas da foto); tropa so encolhe.
        float minimo = 0.30f;
        float maximo = ehNave ? 2.60f : 1f;
        if (ocupacao(maximo) <= limite)
        {
            pivo.transform.localScale = Vector3.one * maximo;
            return;
        }
        for (int i = 0; i < 24; i++)
        {
            float meio = (minimo + maximo) * 0.5f;
            if (ocupacao(meio) > limite) maximo = meio;
            else minimo = meio;
        }
        pivo.transform.localScale = Vector3.one * minimo;
    }

    // Luzes proprias da vitrine: o palco fica longe da cena
    // (y = -50) e a luz direcional da batalha nao clareava a
    // nave, que aparecia escura no lobby. Duas pontuais de
    // alcance curto (nao vazam para a batalha): chave quente
    // na frente/cima e preenchimento azulado do outro lado.
    private void GarantirLuzesVitrine(Transform palco)
    {
        if (luzesVitrineProntas || palco == null) return;
        luzesVitrineProntas = true;
        CriarLuzVitrine(palco, "LuzVitrineChave",
            new Vector3(0.55f, 1.15f, 0.85f),
            new Color(1f, 0.97f, 0.90f), 1.6f);
        CriarLuzVitrine(palco, "LuzVitrinePreenchimento",
            new Vector3(-0.70f, 0.60f, 0.70f),
            new Color(0.55f, 0.80f, 1f), 0.8f);
    }

    private static void CriarLuzVitrine(Transform palco, string nome,
        Vector3 posicao, Color cor, float intensidade)
    {
        if (palco.Find(nome) != null) return;
        GameObject obj = new GameObject(nome);
        obj.transform.SetParent(palco, false);
        obj.transform.localPosition = posicao;
        Light luz = obj.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = cor;
        luz.intensity = intensidade;
        luz.range = 4f;
        luz.shadows = LightShadows.None;
    }

    private Transform ObterPalcoVitrine()
    {
        // O palco é o pai dos modelos da vitrine ligados no Inspector.
        if (modelosLideres3D != null)
        {
            foreach (GameObject modelo in modelosLideres3D)
            {
                if (modelo != null && modelo.scene.IsValid() &&
                    modelo.transform.parent != null)
                    return modelo.transform.parent;
            }
        }
        GameObject palco = GameObject.Find("PalcoVitrine3D");
        return palco != null ? palco.transform : null;
    }

    // Pose e flutuacao da vitrine 3D (sem giro 360). Roda no
    // Update (1x por quadro, tempo real) — o OnGUI pode rodar várias
    // vezes por quadro e fazia o modelo girar em solavancos.
    private void AtualizarRotacaoVitrine()
    {
        bool vitrineVisivel = GameManager.Instance != null
            && !GameManager.Instance.JogoEstaAtivo()
            && !GameManager.Instance.PartidaJaTerminou()
            && (telaAtual == TelaMenu.Lobby
                || telaAtual == TelaMenu.EscolherModo
                || telaAtual == TelaMenu.PrepBatalhaLivre
                || telaAtual == TelaMenu.PrepCampanha
                || telaAtual == TelaMenu.PrepSobrevivencia
                || telaAtual == TelaMenu.Bolsa
                || telaAtual == TelaMenu.Loja);

        // Modelo plugado no palco: na loja, o item focado (para ver
        // antes de comprar); nas outras telas, a nave do personagem
        // equipado. Ao sair da loja a chave muda e a vitrine volta
        // sozinha para a nave equipada, sem vazar modelo tingido.
        if (vitrineVisivel && !TransicaoAbaAtiva()
            && PerfilManager.Instance != null)
        {
            if (telaAtual == TelaMenu.Loja)
                GarantirModeloVitrineLoja(PerfilManager.Instance);
            else
                GarantirModeloVitrineNave(
                    PerfilManager.Instance.ObterLiderEquipado().id);
        }

        if (!vitrineVisivel) return;
        GarantirLuzesVitrine(ObterPalcoVitrine());

        // Flutuacao: sobe e desce devagar em volta do meio, sem
        // descer nem subir muito (amplitude pequena). Com "reduzir
        // tremida" ligado, balanca ainda menos.
        float amplitude = OpcoesOrbit.reduzirTremida ? 0.015f : 0.035f;
        float flutua = Mathf.Sin(Time.unscaledTime * 1.4f) * amplitude;

        // Modelo plugado: nave inclinada em 3/4 (bico a esquerda);
        // tropa da loja fica em pe. A pose vai no pivo DEPOIS do
        // plugue: o suporte nasce alinhado ao mundo e herda a
        // inclinacao do pivo sem ser cancelada.
        if (vitrineModeloNave != null && vitrineModeloNave.activeSelf)
        {
            vitrineModeloNave.transform.localRotation = vitrineEhNave
                ? PoseNaveVitrine
                : Quaternion.identity;
            vitrineModeloNave.transform.localPosition =
                new Vector3(0f, AlturaBaseVitrine + flutua, 0f);
        }

        // Vitrine antiga da cena (fallback sem FBX): mesma pose e
        // flutuacao sobre a posicao/rotacao originais do modelo.
        if (modelosLideres3D == null) return;
        foreach (GameObject modelo in modelosLideres3D)
        {
            if (modelo == null || !modelo.activeSelf ||
                !modelo.scene.IsValid())
                continue;
            if (!posBaseAntigosVitrine.ContainsKey(modelo))
            {
                posBaseAntigosVitrine[modelo] = modelo.transform.localPosition;
                rotBaseAntigosVitrine[modelo] = modelo.transform.localRotation;
            }
            modelo.transform.localRotation =
                PoseNaveVitrine * rotBaseAntigosVitrine[modelo];
            modelo.transform.localPosition =
                posBaseAntigosVitrine[modelo] + Vector3.up * flutua;
        }
    }

    private Vector2 LerDirecaoMenu()
    {
        // D-pad do controle: os eixos legados Horizontal/Vertical sao
        // o analogico esquerdo (e WASD/setas), nao o D-pad — sem isto
        // o D-pad nao navegava em menu nenhum. Um passo por toque
        // (wasPressedThisFrame, sem repetir segurando); o analogico
        // mantem a repeticao de 0,20 s de sempre abaixo.
        Gamepad controleMenu = Gamepad.current;
        if (controleMenu != null)
        {
            Vector2 dirDpad = Vector2.zero;
            if (controleMenu.dpad.up.wasPressedThisFrame) dirDpad = Vector2.up;
            else if (controleMenu.dpad.down.wasPressedThisFrame) dirDpad = Vector2.down;
            else if (controleMenu.dpad.left.wasPressedThisFrame) dirDpad = Vector2.left;
            else if (controleMenu.dpad.right.wasPressedThisFrame) dirDpad = Vector2.right;
            if (dirDpad != Vector2.zero)
            {
                tempoProximoNav = Time.unscaledTime + 0.20f;
                return dirDpad;
            }
        }

        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");

        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) x = -1f;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) x = 1f;
        if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) y = 1f;
        if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) y = -1f;

        // Reserva do analogico esquerdo pelo InputSystem (mesmo
        // padrao do movimento na batalha): se o eixo legado nao
        // responder no UWP, o analogico ainda navega nos menus.
        if (Mathf.Abs(x) < 0.35f && Mathf.Abs(y) < 0.35f
            && controleMenu != null)
        {
            Vector2 stickMenu = controleMenu.leftStick.ReadValue();
            if (stickMenu.magnitude > 0.35f)
            {
                x = stickMenu.x;
                y = stickMenu.y;
            }
        }

        if (Mathf.Abs(x) < 0.35f) x = 0f;
        if (Mathf.Abs(y) < 0.35f) y = 0f;

        if (x == 0f && y == 0f)
        {
            tempoProximoNav = 0f;
            return Vector2.zero;
        }

        if (Time.unscaledTime < tempoProximoNav)
            return Vector2.zero;

        tempoProximoNav = Time.unscaledTime + 0.20f;
        return new Vector2(Mathf.Sign(x) * (x != 0f ? 1f : 0f), Mathf.Sign(y) * (y != 0f ? 1f : 0f));
    }

    // A/B/LB/RB pelo legado (JoystickButton*) E pelo InputSystem
    // (buttonSouth/East, left/rightShoulder): e o mesmo botao fisico,
    // o OU so garante o funcionamento se um dos caminhos nao mapear
    // no UWP. Retorna bool, entao nao dispara a acao duas vezes.
    private bool ConfirmarPressionado()
    {
        Gamepad c = Gamepad.current;
        return Input.GetKeyDown(KeyCode.JoystickButton0) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
            || (c != null && c.buttonSouth.wasPressedThisFrame);
    }

    private bool VoltarPressionado()
    {
        Gamepad c = Gamepad.current;
        return Input.GetKeyDown(KeyCode.JoystickButton1) || Input.GetKeyDown(KeyCode.Escape)
            || (c != null && c.buttonEast.wasPressedThisFrame);
    }

    private bool AbaAnteriorPressionada()
    {
        Gamepad c = Gamepad.current;
        return Input.GetKeyDown(KeyCode.JoystickButton4) || Input.GetKeyDown(KeyCode.Q)
            || (c != null && c.leftShoulder.wasPressedThisFrame);
    }

    private bool ProximaAbaPressionada()
    {
        Gamepad c = Gamepad.current;
        return Input.GetKeyDown(KeyCode.JoystickButton5) || Input.GetKeyDown(KeyCode.E)
            || (c != null && c.rightShoulder.wasPressedThisFrame);
    }

    // Só os ombros (LB/RB), sem Q/E: nas 5 abas da barra superior
    // eles trocam de aba deslizando. Q/E continuam nas categorias
    // internas da Bolsa/Loja e nas telas de preparo.
    private bool OmbroAnteriorPressionado()
    {
        Gamepad c = Gamepad.current;
        return Input.GetKeyDown(KeyCode.JoystickButton4)
            || (c != null && c.leftShoulder.wasPressedThisFrame);
    }

    private bool OmbroProximoPressionado()
    {
        Gamepad c = Gamepad.current;
        return Input.GetKeyDown(KeyCode.JoystickButton5)
            || (c != null && c.rightShoulder.wasPressedThisFrame);
    }

    // Categoria interna da Bolsa/Loja (Personagem/Soldados/Skins):
    // [Y] no controle avança (gira as 3), [Q/E] no teclado.
    private bool CategoriaAnteriorPressionada()
    {
        return Input.GetKeyDown(KeyCode.Q);
    }

    private bool CategoriaProximaPressionada()
    {
        Gamepad c = Gamepad.current;
        return Input.GetKeyDown(KeyCode.JoystickButton3)
            || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Tab)
            || (c != null && c.buttonNorth.wasPressedThisFrame);
    }

    // ---- Carrossel de abas da barra superior ----
    private static bool EhAbaCarrossel(TelaMenu tela)
    {
        return tela == TelaMenu.Lobby || tela == TelaMenu.Bolsa
            || tela == TelaMenu.Loja || tela == TelaMenu.Progresso
            || tela == TelaMenu.Conquistas;
    }

    private static int IndiceAbaCarrossel(TelaMenu tela)
    {
        switch (tela)
        {
            case TelaMenu.Lobby: return 0;
            case TelaMenu.Bolsa: return 1;
            case TelaMenu.Loja: return 2;
            case TelaMenu.Progresso: return 3;
            case TelaMenu.Conquistas: return 4;
            default: return -1;
        }
    }

    private static TelaMenu TelaDaAbaCarrossel(int indice)
    {
        switch (((indice % 5) + 5) % 5)
        {
            case 1: return TelaMenu.Bolsa;
            case 2: return TelaMenu.Loja;
            case 3: return TelaMenu.Progresso;
            case 4: return TelaMenu.Conquistas;
            default: return TelaMenu.Lobby;
        }
    }

    private bool TransicaoAbaAtiva()
    {
        return Time.unscaledTime - inicioTransicaoAba
            < DuracaoTransicaoAba;
    }

    private void ResetarFocoAba(TelaMenu destino)
    {
        // Sublinhado/foco da barra acompanha a aba ativa.
        int[] navIndices = { 7, 1, 2, 3, 4 };
        int idx = IndiceAbaCarrossel(destino);
        if (idx >= 0) indiceBotaoLobby = navIndices[idx];
        focoGradeIndex = 0;
        focoNaBarraSlotsBolsa = false;
        scrollPos = Vector2.zero;
        slotAbertoParaTroca = -1;
        if (destino == TelaMenu.Loja) confirmandoCompra = false;
    }

    // Troca de aba deslizando. direcaoForcada != 0 manda no sentido
    // (volta circular: CONQUISTAS -> INÍCIO desliza para a esquerda,
    // como quem continua avançando). Fora do carrossel, troca seca.
    private bool TrocarAbaDeslizante(TelaMenu destino,
        int direcaoForcada = 0)
    {
        if (destino == telaAtual) return false;
        if (!EhAbaCarrossel(destino) || !EhAbaCarrossel(telaAtual))
        {
            telaAtual = destino;
            return true;
        }
        if (TransicaoAbaAtiva()) return false;

        abaSaindo = telaAtual;
        abaEntrando = destino;
        direcaoTransicaoAba = direcaoForcada != 0
            ? (direcaoForcada > 0 ? 1 : -1)
            : (IndiceAbaCarrossel(destino)
                > IndiceAbaCarrossel(telaAtual) ? 1 : -1);
        telaAtual = destino;
        ResetarFocoAba(destino);
        mouseMoveuDesdeTrocaAba = false;
        hoverAbaCandidata = -1;
        travaHoverAbaAte = Time.unscaledTime + DuracaoTransicaoAba + 0.10f;
        // "Reduzir tremida" ligado: sem deslize, troca direta.
        inicioTransicaoAba = OpcoesOrbit.reduzirTremida
            ? Time.unscaledTime - DuracaoTransicaoAba
            : Time.unscaledTime;
        SonsOrbit.Tocar(SonsOrbit.Som.Foco, 0.75f);
        return true;
    }

    private void TrocarAbaVizinha(int delta)
    {
        int atual = IndiceAbaCarrossel(telaAtual);
        if (atual < 0) return;
        TrocarAbaDeslizante(
            TelaDaAbaCarrossel(atual + delta), delta);
    }

    // ---- Prompts híbridos: último dispositivo usado manda nos textos ----
    // true = controle (botões Xbox), false = teclado/mouse (teclas PC).
    // Nasce em controle se houver um ligado (Xbox/PC com controle) e
    // troca sozinho ao primeiro toque do outro lado.
    private bool ultimoFoiControle = true;
    private Vector3 posMouseDispositivo = Vector3.zero;
    private bool posMouseDispositivoValida = false;

    private string Btn(string controle, string pc)
    {
        return ultimoFoiControle ? controle : pc;
    }

    private void AtualizarDispositivo()
    {
        Gamepad c = Gamepad.current;
        if (c != null)
        {
            bool tocou = c.buttonSouth.wasPressedThisFrame
                || c.buttonEast.wasPressedThisFrame
                || c.buttonNorth.wasPressedThisFrame
                || c.buttonWest.wasPressedThisFrame
                || c.leftShoulder.wasPressedThisFrame
                || c.rightShoulder.wasPressedThisFrame
                || c.leftStickButton.wasPressedThisFrame
                || c.rightStickButton.wasPressedThisFrame
                || c.startButton.wasPressedThisFrame
                || c.selectButton.wasPressedThisFrame
                || c.dpad.up.wasPressedThisFrame
                || c.dpad.down.wasPressedThisFrame
                || c.dpad.left.wasPressedThisFrame
                || c.dpad.right.wasPressedThisFrame
                || c.leftStick.ReadValue().sqrMagnitude > 0.04f
                || c.rightStick.ReadValue().sqrMagnitude > 0.04f
                || c.leftTrigger.ReadValue() > 0.2f
                || c.rightTrigger.ReadValue() > 0.2f;
            if (tocou) ultimoFoiControle = true;
        }

        Keyboard teclado = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool pcTocou = (teclado != null && teclado.anyKey.wasPressedThisFrame)
            || (mouse != null && (mouse.leftButton.wasPressedThisFrame
                || mouse.rightButton.wasPressedThisFrame
                || mouse.middleButton.wasPressedThisFrame
                || Mathf.Abs(mouse.scroll.ReadValue().y) > 0.01f));
        Vector3 posMouse = Input.mousePosition;
        if (posMouseDispositivoValida
            && (posMouse - posMouseDispositivo).sqrMagnitude > 9f)
            pcTocou = true;
        posMouseDispositivo = posMouse;
        posMouseDispositivoValida = true;
        if (pcTocou) ultimoFoiControle = false;
        if (c == null && !pcTocou) ultimoFoiControle = false;
    }

    void Update()
    {
        AtualizarDispositivo();
        if (GameManager.Instance == null
            || !GameManager.Instance.JogoEstaAtivo())
            mouseSobreHudBatalha = false;
        PosProcessamentoOrbit.Aplicar();
        if (TelaInicialAnimada.telaInicialAberta) return;
        if (GameManager.Instance == null) return;

        PerfilManager perfil = GarantirPerfil();

        // Tela de carregamento (entrando na partida ou voltando ao
        // lobby): nenhum botão responde — nem menu, nem pausa, nem
        // fim de partida — até o GameManager liberar.
        if (GameManager.Instance.Carregando)
        {
            AtualizarTelaCarregamento(perfil);
            return;
        }

        AtualizarRotacaoVitrine();

        if (!GameManager.Instance.JogoEstaAtivo() && !jogoPausado)
        {
            if (GameManager.Instance.PartidaJaTerminou())
            {
                // Durante a câmera lenta do golpe final (< 1 s) nenhum
                // botão responde: o painel de fim ainda nem apareceu.
                if (GameManager.Instance.CameraLentaGolpeFinalAtiva)
                    return;
                Vector2 dirFim = LerDirecaoMenu();
                if (dirFim.x != 0f || dirFim.y != 0f)
                {
                    focoFim = 1 - focoFim;
                    SonsOrbit.Tocar(SonsOrbit.Som.Foco, 0.75f);
                }

                if (ConfirmarPressionado())
                {
                    SonsOrbit.Tocar(SonsOrbit.Som.Confirmar, 0.7f);
                    if (focoFim == 0 && GameManager.Instance.proximaFaseDisponivel)
                        GameManager.Instance.IniciarProximaFaseLabirinto();
                    else
                        GameManager.Instance.VoltarAoLobby();
                }
                else if (VoltarPressionado())
                {
                    SonsOrbit.Tocar(SonsOrbit.Som.Voltar, 0.7f);
                    GameManager.Instance.VoltarAoLobby();
                }
                return;
            }

            ProcessarNavegacaoMenus(perfil);
            return;
        }

        Gamepad controlePausa = Gamepad.current;
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7)
            || (controlePausa != null && controlePausa.startButton.wasPressedThisFrame))
        {
            AlternarPausa();
            return;
        }

        if (jogoPausado)
        {
            // [B] volta direto ao jogo (padrao de videogame); o
            // LiderController ignora esse toque ao despausar, entao
            // nao vaza como Poder 1.
            if (VoltarPressionado())
            {
                SonsOrbit.Tocar(SonsOrbit.Som.Voltar, 0.45f);
                AlternarPausa();
                return;
            }

            Vector2 dir = LerDirecaoMenu();
            if (dir.x != 0f || dir.y != 0f)
            {
                focoPausa = 1 - focoPausa;
                SonsOrbit.Tocar(SonsOrbit.Som.Foco, 0.75f);
            }

            if (ConfirmarPressionado())
            {
                SonsOrbit.Tocar(SonsOrbit.Som.Confirmar, 0.45f);
                if (focoPausa == 0)
                    AlternarPausa();
                else
                {
                    Time.timeScale = 1f;
                    jogoPausado = false;
                    GameManager.Instance.VoltarAoLobby();
                }
            }
        }
    }

    private void ProcessarNavegacaoMenus(PerfilManager perfil)
    {
        Vector2 dir = LerDirecaoMenu();
        bool confirmar = ConfirmarPressionado();
        bool voltar = VoltarPressionado();

        // Abas deslizantes: durante o deslize nenhum botão responde
        // (trava anti-troca-repetida); LB/RB trocam para a aba
        // vizinha (circular) e [B] volta deslizando para o INÍCIO.
        if (EhAbaCarrossel(telaAtual))
        {
            if (TransicaoAbaAtiva()) return;
            if (!confirmandoCompra)
            {
                if (OmbroProximoPressionado())
                {
                    TrocarAbaVizinha(1);
                    return;
                }
                if (OmbroAnteriorPressionado())
                {
                    TrocarAbaVizinha(-1);
                    return;
                }
                if (telaAtual != TelaMenu.Lobby
                    && (voltar || (confirmar
                        && telaAtual == TelaMenu.Progresso)))
                {
                    SonsOrbit.Tocar(SonsOrbit.Som.Voltar, 0.45f);
                    TrocarAbaDeslizante(TelaMenu.Lobby);
                    return;
                }
            }
        }

        if (confirmar) SonsOrbit.Tocar(SonsOrbit.Som.Confirmar, 0.45f);
        else if (voltar) SonsOrbit.Tocar(SonsOrbit.Som.Voltar, 0.45f);
        else if (dir.x != 0f || dir.y != 0f) SonsOrbit.Tocar(SonsOrbit.Som.Foco, 0.75f);

        if (telaAtual == TelaMenu.Titulo)
        {
            if (confirmar)
            {
                perfil.CarregarPerfil();
                indiceBotaoLobby = 0;
                telaAtual = TelaMenu.Lobby;
                GameManager.Instance.AtualizarVisualVitrineLider();
            }
            return;
        }

        if (telaAtual == TelaMenu.Lobby)
        {
            // Lobby novo: navegação no topo + cartão + JOGAR.
            // Ordem do foco seguindo o visual: INÍCIO, BOLSA, LOJA,
            // PROGRESSO, CONQUISTAS, OPÇÕES, COMO JOGAR, JOGAR.
            // (PERSONALIZAR NA BOLSA saiu do cartão a pedido do
            // Edlu; a Bolsa continua na aba do topo.)
            int[] ordemFocoLobby = { 7, 1, 2, 3, 4, 5, 6, 0 };
            int posFocoLobby = System.Array.IndexOf(
                ordemFocoLobby, indiceBotaoLobby);
            if (posFocoLobby < 0) posFocoLobby = 7;
            if (dir.y < 0f || dir.x > 0f)
                posFocoLobby = (posFocoLobby + 1) % ordemFocoLobby.Length;
            else if (dir.y > 0f || dir.x < 0f)
                posFocoLobby = (posFocoLobby + ordemFocoLobby.Length - 1)
                    % ordemFocoLobby.Length;
            indiceBotaoLobby = ordemFocoLobby[posFocoLobby];

            if (confirmar)
            {
                if (indiceBotaoLobby == 0)
                {
                    focoEscolherModo = 0;
                    telaAtual = TelaMenu.EscolherModo;
                }
                else if (indiceBotaoLobby == 1)
                {
                    abaBolsa = 0;
                    TrocarAbaDeslizante(TelaMenu.Bolsa);
                }
                else if (indiceBotaoLobby == 2)
                {
                    abaLoja = 0;
                    TrocarAbaDeslizante(TelaMenu.Loja);
                }
                else if (indiceBotaoLobby == 3)
                    TrocarAbaDeslizante(TelaMenu.Progresso);
                else if (indiceBotaoLobby == 4)
                    TrocarAbaDeslizante(TelaMenu.Conquistas);
                else if (indiceBotaoLobby == 5) { focoOpcoes = 0; telaAtual = TelaMenu.Opcoes; }
                else if (indiceBotaoLobby == 6) telaAtual = TelaMenu.ComoJogar;
                // 7 = INÍCIO: já está no lobby.
            }
            return;
        }

        // Conquistas: [Y] no controle / [Q/E] no teclado gira o
        // filtro (Todas / Em progresso / Concluídas = família
        // no Nv. 5) e D-pad cima/baixo rola a grade (20
        // famílias; no mouse é a
        // roda, pela ScrollView). Voltar é [B]/ESC ou LB/RB
        // nas abas (tratado acima). Nenhum botão novo.
        if (telaAtual == TelaMenu.Conquistas)
        {
            if (CategoriaAnteriorPressionada())
            {
                filtroConquistas = (filtroConquistas + 2) % 3;
                scrollPosConquistas = Vector2.zero;
            }
            else if (CategoriaProximaPressionada())
            {
                filtroConquistas = (filtroConquistas + 1) % 3;
                scrollPosConquistas = Vector2.zero;
            }
            if (dir.y < 0f)
                scrollPosConquistas.y += 96f;
            else if (dir.y > 0f)
                scrollPosConquistas.y =
                    Mathf.Max(0f, scrollPosConquistas.y - 96f);
            return;
        }

        // Telas novas do lobby: Progresso / Como Jogar só voltam.
        if (telaAtual == TelaMenu.Progresso || telaAtual == TelaMenu.ComoJogar)
        {
            if (voltar || confirmar)
                telaAtual = TelaMenu.Lobby;
            return;
        }

        if (telaAtual == TelaMenu.Opcoes)
        {
            const int totalOpcoes = 8; // 7 de sempre + idioma
            if (voltar)
            {
                OpcoesOrbit.Salvar();
                telaAtual = TelaMenu.Lobby;
                return;
            }
            if (dir.y < 0f) focoOpcoes = (focoOpcoes + 1) % totalOpcoes;
            else if (dir.y > 0f) focoOpcoes = (focoOpcoes + totalOpcoes - 1) % totalOpcoes;
            else if (dir.x != 0f)
                AjustarOpcao(focoOpcoes, dir.x > 0f ? 1 : -1);
            if (confirmar)
                AjustarOpcao(focoOpcoes, 1);
            return;
        }

        if (telaAtual == TelaMenu.EscolherModo)
        {
            if (voltar)
            {
                telaAtual = TelaMenu.Lobby;
                return;
            }

            if (dir.y > 0f && focoEscolherModo == 3) focoEscolherModo = 1;
            else if (dir.y < 0f && focoEscolherModo < 3) focoEscolherModo = 3;
            else if (dir.x > 0f && focoEscolherModo < 3) focoEscolherModo = (focoEscolherModo + 1) % 3;
            else if (dir.x < 0f && focoEscolherModo < 3) focoEscolherModo = (focoEscolherModo + 2) % 3;

            if (confirmar)
            {
                if (focoEscolherModo == 0)
                {
                    focoBatalhaLivre = 0;
                    slotAbertoParaTroca = -1;
                    telaAtual = TelaMenu.PrepBatalhaLivre;
                }
                else if (focoEscolherModo == 1)
                {
                    // Continua de onde parou: maior nível já
                    // liberado, na fase atual dele (antes sempre
                    // voltava ao Fácil e exigia trocar de aba).
                    difSelecionada = perfil.NivelTorreEstaLiberado(2) ? 2
                        : (perfil.NivelTorreEstaLiberado(1) ? 1 : 0);
                    focoTorreNivel = difSelecionada;
                    faseSelecionada = Mathf.Clamp(
                        perfil.faseCampanhaDesbloqueada[difSelecionada], 1, 30);
                    telaAtual = TelaMenu.PrepCampanha;
                }
                else if (focoEscolherModo == 2)
                {
                    focoSobrevivencia = mapaSobrevSelecionado;
                    telaAtual = TelaMenu.PrepSobrevivencia;
                }
                else if (focoEscolherModo == 3)
                {
                    telaAtual = TelaMenu.Lobby;
                }
            }
            return;
        }

        if (telaAtual == TelaMenu.PrepBatalhaLivre)
        {
            // Se a gaveta de escolha de soldado estiver aberta
            if (slotAbertoParaTroca >= 0 && slotAbertoParaTroca < 5)
            {
                if (voltar)
                {
                    slotAbertoParaTroca = -1;
                    return;
                }

                List<DadosTropaCatalogo> disponiveis = new List<DadosTropaCatalogo>();
                foreach (var tr in perfil.catalogoTropas)
                    if (perfil.PossuiTropa(tr.id)) disponiveis.Add(tr);

                if (disponiveis.Count > 0)
                {
                    if (dir.x > 0f) focoGavetaTropa = (focoGavetaTropa + 1) % disponiveis.Count;
                    else if (dir.x < 0f) focoGavetaTropa = (focoGavetaTropa - 1 + disponiveis.Count) % disponiveis.Count;
                    else if (dir.y < 0f) focoGavetaTropa = Mathf.Min(disponiveis.Count - 1, focoGavetaTropa + 5);
                    else if (dir.y > 0f) focoGavetaTropa = Mathf.Max(0, focoGavetaTropa - 5);

                    if (confirmar)
                    {
                        DadosTropaCatalogo escolhida = disponiveis[Mathf.Clamp(focoGavetaTropa, 0, disponiveis.Count - 1)];
                        if (ObterSlotOndeTropaEstaEquipada(perfil, escolhida.id) == -1)
                        {
                            perfil.EquiparTropaNoSlot(slotAbertoParaTroca, escolhida.id);
                            slotAbertoParaTroca = -1;
                        }
                    }
                }
                return;
            }

            if (voltar)
            {
                telaAtual = TelaMenu.EscolherModo;
                return;
            }

            // Mapeamento de foco: 0..4 Mapas | 5..7 Dificuldade | 8 Líder | 9 Skin | 10..14 Slots | 15 Iniciar
            // Esquerda/direita no seletor volta/avança (igual às
            // setas do mouse), sem sair do foco.
            if ((focoBatalhaLivre == 8 || focoBatalhaLivre == 9) &&
                dir.x != 0f)
            {
                if (focoBatalhaLivre == 8)
                {
                    if (dir.x < 0f) TrocarAnteriorLiderDesbloqueado(perfil);
                    else TrocarProximoLiderDesbloqueado(perfil);
                }
                else
                {
                    if (dir.x < 0f) TrocarAnteriorSkinDesbloqueada(perfil);
                    else TrocarProximaSkinDesbloqueada(perfil);
                }
                dir.x = 0f;
                // Diagonal (analogico/WASD): um gesto, uma acao.
                // Sem isto trocava o personagem E movia o foco.
                dir.y = 0f;
            }
            if (dir.y < 0f)
            {
                if (focoBatalhaLivre < 4) focoBatalhaLivre++;
                else if (focoBatalhaLivre == 4) focoBatalhaLivre = 5;
                else if (focoBatalhaLivre >= 5 && focoBatalhaLivre <= 7) focoBatalhaLivre = 10;
                else if (focoBatalhaLivre == 8) focoBatalhaLivre = 9;
                else if (focoBatalhaLivre == 9) focoBatalhaLivre = 14;
                else if (focoBatalhaLivre >= 10 && focoBatalhaLivre <= 14) focoBatalhaLivre = 15;
            }
            else if (dir.y > 0f)
            {
                if (focoBatalhaLivre == 15) focoBatalhaLivre = 12;
                else if (focoBatalhaLivre == 17) focoBatalhaLivre = 10;
                else if (focoBatalhaLivre >= 10 && focoBatalhaLivre <= 12) focoBatalhaLivre = 5;
                else if (focoBatalhaLivre == 13 || focoBatalhaLivre == 14) focoBatalhaLivre = 9;
                else if (focoBatalhaLivre >= 5 && focoBatalhaLivre <= 7) focoBatalhaLivre = 4;
                else if (focoBatalhaLivre > 0 && focoBatalhaLivre <= 4) focoBatalhaLivre--;
                else if (focoBatalhaLivre == 9) focoBatalhaLivre = 8;
            }
            else if (dir.x > 0f)
            {
                if (focoBatalhaLivre >= 0 && focoBatalhaLivre <= 4) focoBatalhaLivre = 8;
                else if (focoBatalhaLivre == 5 || focoBatalhaLivre == 6) focoBatalhaLivre++;
                else if (focoBatalhaLivre == 7) focoBatalhaLivre = 9;
                else if (focoBatalhaLivre == 17) focoBatalhaLivre = 15;
                else if (focoBatalhaLivre >= 10 && focoBatalhaLivre < 14) focoBatalhaLivre++;
            }
            else if (dir.x < 0f)
            {
                if (focoBatalhaLivre == 8) focoBatalhaLivre = 0;
                else if (focoBatalhaLivre == 9) focoBatalhaLivre = 7;
                else if (focoBatalhaLivre == 15) focoBatalhaLivre = 17;
                else if (focoBatalhaLivre == 6 || focoBatalhaLivre == 7) focoBatalhaLivre--;
                else if (focoBatalhaLivre > 10 && focoBatalhaLivre <= 14) focoBatalhaLivre--;
            }

            // [LB]/[RB] (teclado Q/E) voltam/avancam personagem ou
            // skin quando o foco esta neles: o [A] so avancava.
            if (focoBatalhaLivre == 8 && AbaAnteriorPressionada())
                TrocarAnteriorLiderDesbloqueado(perfil);
            else if (focoBatalhaLivre == 8 && ProximaAbaPressionada())
                TrocarProximoLiderDesbloqueado(perfil);
            else if (focoBatalhaLivre == 9 && AbaAnteriorPressionada())
                TrocarAnteriorSkinDesbloqueada(perfil);
            else if (focoBatalhaLivre == 9 && ProximaAbaPressionada())
                TrocarProximaSkinDesbloqueada(perfil);

            if (confirmar)
            {
                if (focoBatalhaLivre >= 0 && focoBatalhaLivre <= 4)
                    mapaLivreSelecionado = focoBatalhaLivre;
                else if (focoBatalhaLivre >= 5 && focoBatalhaLivre <= 7)
                    difLivreSelecionada = focoBatalhaLivre - 5;
                else if (focoBatalhaLivre == 8)
                    TrocarProximoLiderDesbloqueado(perfil);
                else if (focoBatalhaLivre == 9)
                    TrocarProximaSkinDesbloqueada(perfil);
                else if (focoBatalhaLivre >= 10 && focoBatalhaLivre <= 14)
                {
                    slotAbertoParaTroca = focoBatalhaLivre - 10;
                    focoGavetaTropa = 0;
                }
                else if (focoBatalhaLivre == 15)
                {
                    GameManager.Instance.IniciarModoBatalhaLivre(mapaLivreSelecionado, difLivreSelecionada);
                }
                else if (focoBatalhaLivre == 17)
                {
                    telaAtual = TelaMenu.EscolherModo;
                }
            }
            return;
        }

        if (telaAtual == TelaMenu.PrepCampanha)
        {
            if (voltar)
            {
                telaAtual = TelaMenu.EscolherModo;
                return;
            }

            int maxDesbloqueada = Mathf.Clamp(
                perfil.faseCampanhaDesbloqueada[Mathf.Clamp(difSelecionada, 0, 2)], 1, 30);

            // Seta só anda na grade: na borda ela para (antes
            // pulava de nível e perdia a fase escolhida). Trocar
            // de nível é LB/RB ou clique na aba.
            if (dir.x > 0f)
            {
                if (faseSelecionada < maxDesbloqueada) faseSelecionada++;
            }
            else if (dir.x < 0f)
            {
                if (faseSelecionada > 1) faseSelecionada--;
            }
            else if (dir.y < 0f)
            {
                if (faseSelecionada + 5 <= maxDesbloqueada) faseSelecionada += 5;
            }
            else if (dir.y > 0f)
            {
                if (faseSelecionada - 5 >= 1) faseSelecionada -= 5;
            }

            if (AbaAnteriorPressionada())
            {
                int ant = (difSelecionada + 2) % 3;
                if (perfil.NivelTorreEstaLiberado(ant))
                {
                    difSelecionada = ant;
                    faseSelecionada = perfil.faseCampanhaDesbloqueada[difSelecionada];
                }
            }
            else if (ProximaAbaPressionada())
            {
                int prox = (difSelecionada + 1) % 3;
                if (perfil.NivelTorreEstaLiberado(prox))
                {
                    difSelecionada = prox;
                    faseSelecionada = perfil.faseCampanhaDesbloqueada[difSelecionada];
                }
            }

            if (confirmar)
            {
                GameManager.Instance.IniciarModoCampanha(difSelecionada, faseSelecionada);
            }
            return;
        }

        if (telaAtual == TelaMenu.PrepSobrevivencia)
        {
            if (voltar)
            {
                telaAtual = TelaMenu.EscolherModo;
                return;
            }

            // Foco: 0..4 Mapas | 5 Comandante | 6 Skin |
            // 8 Iniciar | 9 Voltar. Antes so os mapas tinham foco e
            // trocar comandante/skin era so no clique.
            // mapaSobSelecionado (desenhado) e mapaSobrevSelecionado
            // (iniciado) andam juntos: antes o direcional mudava o
            // mapa que iniciava sem mudar o destaque na tela.
            if ((focoSobrevivencia == 5 || focoSobrevivencia == 6) &&
                dir.x != 0f)
            {
                if (focoSobrevivencia == 5)
                {
                    if (dir.x < 0f) TrocarAnteriorLiderDesbloqueado(perfil);
                    else TrocarProximoLiderDesbloqueado(perfil);
                }
                else
                {
                    if (dir.x < 0f) TrocarAnteriorSkinDesbloqueada(perfil);
                    else TrocarProximaSkinDesbloqueada(perfil);
                }
                dir.x = 0f;
                dir.y = 0f; // diagonal: um gesto, uma acao
            }
            if (focoSobrevivencia <= 4)
            {
                if (dir.y < 0f)
                    focoSobrevivencia = (focoSobrevivencia + 1) % 5;
                else if (dir.y > 0f)
                    focoSobrevivencia = (focoSobrevivencia + 4) % 5;
                else if (dir.x > 0f)
                    focoSobrevivencia = 5;
                if (focoSobrevivencia <= 4)
                {
                    mapaSobrevSelecionado = focoSobrevivencia;
                    mapaSobSelecionado = focoSobrevivencia;
                }
            }
            else if (focoSobrevivencia == 5)
            {
                if (dir.y < 0f) focoSobrevivencia = 6;
                else if (dir.x < 0f) focoSobrevivencia = mapaSobrevSelecionado;
            }
            else if (focoSobrevivencia == 6)
            {
                if (dir.y > 0f) focoSobrevivencia = 5;
                else if (dir.y < 0f) focoSobrevivencia = 8;
                else if (dir.x < 0f) focoSobrevivencia = mapaSobrevSelecionado;
            }
            else if (focoSobrevivencia == 8)
            {
                if (dir.y > 0f) focoSobrevivencia = 6;
                else if (dir.x < 0f) focoSobrevivencia = 9;
            }
            else if (focoSobrevivencia == 9)
            {
                if (dir.y > 0f) focoSobrevivencia = 4;
                else if (dir.x > 0f) focoSobrevivencia = 8;
            }

            if (focoSobrevivencia == 5 && AbaAnteriorPressionada())
                TrocarAnteriorLiderDesbloqueado(perfil);
            else if (focoSobrevivencia == 5 && ProximaAbaPressionada())
                TrocarProximoLiderDesbloqueado(perfil);
            else if (focoSobrevivencia == 6 && AbaAnteriorPressionada())
                TrocarAnteriorSkinDesbloqueada(perfil);
            else if (focoSobrevivencia == 6 && ProximaAbaPressionada())
                TrocarProximaSkinDesbloqueada(perfil);

            if (confirmar)
            {
                if (focoSobrevivencia <= 4 || focoSobrevivencia == 8)
                    GameManager.Instance.IniciarModoSobrevivencia(mapaSobrevSelecionado);
                else if (focoSobrevivencia == 5)
                    TrocarProximoLiderDesbloqueado(perfil);
                else if (focoSobrevivencia == 6)
                    TrocarProximaSkinDesbloqueada(perfil);
                else if (focoSobrevivencia == 9)
                    telaAtual = TelaMenu.EscolherModo;
            }
            return;
        }

        if (telaAtual == TelaMenu.Bolsa)
        {
            if (voltar)
            {
                telaAtual = TelaMenu.Lobby;
                return;
            }

            if (CategoriaAnteriorPressionada())
            {
                abaBolsa = (abaBolsa + 2) % 3;
                focoGradeIndex = 0;
                focoNaBarraSlotsBolsa = false;
                scrollPos = Vector2.zero;
                return;
            }
            if (CategoriaProximaPressionada())
            {
                abaBolsa = (abaBolsa + 1) % 3;
                focoGradeIndex = 0;
                focoNaBarraSlotsBolsa = false;
                scrollPos = Vector2.zero;
                return;
            }

            int totalItens = ObterTotalItensBolsa(perfil, abaBolsa);
            // focoGradeIndex é compartilhado Bolsa/Loja: nunca
            // deixar o índice fora da grade atual (confirmar
            // morto ou salto ao trocar de tela/categoria).
            if (totalItens > 0)
                focoGradeIndex = Mathf.Clamp(focoGradeIndex, 0, totalItens - 1);

            if (abaBolsa == 1 && focoNaBarraSlotsBolsa)
            {
                if (dir.x > 0f) slotBolsaSelecionado = (slotBolsaSelecionado + 1) % 5;
                else if (dir.x < 0f) slotBolsaSelecionado = (slotBolsaSelecionado + 4) % 5;
                else if (dir.y > 0f) focoNaBarraSlotsBolsa = false;
                // [A] confirma o slot escolhido e volta para a grade.
                if (confirmar) focoNaBarraSlotsBolsa = false;
                return;
            }

            if (totalItens > 0)
            {
                // Grade da Bolsa: 4 colunas (layout da referência).
                if (dir.x > 0f) focoGradeIndex = (focoGradeIndex + 1) % totalItens;
                else if (dir.x < 0f) focoGradeIndex = (focoGradeIndex - 1 + totalItens) % totalItens;
                else if (dir.y < 0f)
                {
                    if (focoGradeIndex + 4 < totalItens)
                        focoGradeIndex += 4;
                    // Última fileira incompleta (ex.: 13 tropas):
                    // descer cai no último item, não trava.
                    else if (focoGradeIndex / 4 < (totalItens - 1) / 4)
                        focoGradeIndex = totalItens - 1;
                    else if (abaBolsa == 1)
                        focoNaBarraSlotsBolsa = true;
                }
                else if (dir.y > 0f && focoGradeIndex - 4 >= 0)
                {
                    focoGradeIndex -= 4;
                }

                // Rolagem acompanha o foco so quando o direcional
                // move: sobrescrever todo quadro matava a roda do
                // mouse na Bolsa (snap de volta imediato).
                if (dir.x != 0f || dir.y != 0f)
                {
                    int linhaFocada = focoGradeIndex / 4;
                    scrollPos.y = Mathf.Max(0f, (linhaFocada - 1) * 190f);
                }

                if (confirmar)
                {
                    ExecutarAcaoItemBolsa(perfil, abaBolsa, focoGradeIndex);
                }
            }
            return;
        }

        if (telaAtual == TelaMenu.Loja)
        {
            if (confirmandoCompra)
            {
                if (voltar)
                {
                    confirmandoCompra = false;
                    return;
                }

                if (dir.x != 0f || dir.y != 0f)
                    focoPopupCompra = 1 - focoPopupCompra;

                if (confirmar)
                {
                    // Sem saldo, [A] no SIM (desabilitado) não
                    // fecha o popup como se fosse NÃO.
                    if (focoPopupCompra == 0 && perfil.moedas < compraItemPreco)
                        return;
                    if (focoPopupCompra == 0)
                    {
                        if (compraTipoAba == 0)
                        {
                            perfil.ComprarLider(compraItemId);
                            GameManager.Instance.AtualizarVisualVitrineLider();
                        }
                        else if (compraTipoAba == 1)
                        {
                            perfil.ComprarTropa(compraItemId);
                        }
                        else if (compraTipoAba == 2)
                        {
                            perfil.ComprarSkin(compraItemId);
                            GameManager.Instance.AtualizarVisualVitrineLider();
                        }
                    }
                    confirmandoCompra = false;
                }
                return;
            }

            if (voltar)
            {
                telaAtual = TelaMenu.Lobby;
                return;
            }

            if (CategoriaAnteriorPressionada())
            {
                abaLoja = (abaLoja + 2) % 3;
                focoGradeIndex = 0;
                scrollPos = Vector2.zero;
                return;
            }
            if (CategoriaProximaPressionada())
            {
                abaLoja = (abaLoja + 1) % 3;
                focoGradeIndex = 0;
                scrollPos = Vector2.zero;
                return;
            }

            int totalItens = ObterTotalItensLoja(perfil, abaLoja);
            if (totalItens > 0)
                focoGradeIndex = Mathf.Clamp(focoGradeIndex, 0, totalItens - 1);
            if (totalItens > 0)
            {
                if (dir.x > 0f) focoGradeIndex = (focoGradeIndex + 1) % totalItens;
                else if (dir.x < 0f) focoGradeIndex = (focoGradeIndex - 1 + totalItens) % totalItens;
                // Última fileira incompleta (12 soldados): descer
                // cai no último item, não trava no meio da grade.
                else if (dir.y < 0f && focoGradeIndex + 5 < totalItens) focoGradeIndex += 5;
                else if (dir.y < 0f && focoGradeIndex / 5 < (totalItens - 1) / 5)
                    focoGradeIndex = totalItens - 1;
                else if (dir.y > 0f && focoGradeIndex - 5 >= 0) focoGradeIndex -= 5;

                // Idem Bolsa: so no passo do direcional, senao a
                // roda do mouse nao rola a Loja.
                if (dir.x != 0f || dir.y != 0f)
                {
                    int linhaFocada = focoGradeIndex / 5;
                    scrollPos.y = Mathf.Max(0f, (linhaFocada - 1) * 330f);
                }

                if (confirmar)
                {
                    ExecutarAcaoItemLoja(perfil, abaLoja, focoGradeIndex);
                }
            }
        }
    }

    private int ObterTotalItensBolsa(PerfilManager perfil, int aba)
    {
        int count = 0;
        if (aba == 0)
        {
            foreach (var l in perfil.catalogoLideres) if (perfil.PossuiLider(l.id)) count++;
        }
        else if (aba == 1)
        {
            foreach (var tr in perfil.catalogoTropas) if (perfil.PossuiTropa(tr.id)) count++;
        }
        else
        {
            foreach (var sk in perfil.SkinsDoLiderEquipado()) if (perfil.PossuiSkin(sk.id)) count++;
        }
        return count;
    }

    private void ExecutarAcaoItemBolsa(PerfilManager perfil, int aba, int indice)
    {
        int idx = 0;
        if (aba == 0)
        {
            foreach (var l in perfil.catalogoLideres)
            {
                if (!perfil.PossuiLider(l.id)) continue;
                if (idx == indice)
                {
                    perfil.EquiparLider(l.id);
                    GameManager.Instance.AtualizarVisualVitrineLider();
                    return;
                }
                idx++;
            }
        }
        else if (aba == 1)
        {
            foreach (var tr in perfil.catalogoTropas)
            {
                if (!perfil.PossuiTropa(tr.id)) continue;
                if (idx == indice)
                {
                    // Já no esquadrão: troca de posição com a da
                    // posição selecionada (swap no PerfilManager).
                    perfil.EquiparTropaNoSlot(slotBolsaSelecionado, tr.id);
                    return;
                }
                idx++;
            }
        }
        else
        {
            foreach (var sk in perfil.SkinsDoLiderEquipado())
            {
                if (!perfil.PossuiSkin(sk.id)) continue;
                if (idx == indice)
                {
                    perfil.EquiparSkin(sk.id);
                    GameManager.Instance.AtualizarVisualVitrineLider();
                    return;
                }
                idx++;
            }
        }
    }

    private int ObterTotalItensLoja(PerfilManager perfil, int aba)
    {
        if (aba == 0) return perfil.catalogoLideres.Count;
        if (aba == 2) return perfil.SkinsDoLiderEquipado().Count;

        int count = 0;
        foreach (var tr in perfil.catalogoTropas)
            if (tr.precoLoja < 9999) count++;
        return count;
    }

    // Ação do item focado/clicado na Loja. Sem posse: abre a
    // confirmação de compra de sempre. Com posse (compra real
    // ou tudo liberado no teste): nave/skin equipa direto aqui
    // mesmo — antes, no modo de teste, a Loja inteira era um
    // beco sem saída ("COMPRADO" em tudo e clique morto).
    // Soldado com posse vai para a Bolsa já focado nele, para
    // o Edlu escolher a posição do esquadrão (equipar daqui
    // sobrescreveria uma posição sem ele ver qual).
    private void ExecutarAcaoItemLoja(PerfilManager perfil, int aba, int indice)
    {
        int id = -1;
        bool possui = false;
        bool equipado = false;
        if (aba == 0 && indice >= 0 && indice < perfil.catalogoLideres.Count)
        {
            id = perfil.catalogoLideres[indice].id;
            possui = perfil.PossuiLider(id);
            equipado = perfil.liderEquipadoId == id;
        }
        else if (aba == 1)
        {
            int idx = 0;
            foreach (var tr in perfil.catalogoTropas)
            {
                if (tr.precoLoja >= 9999) continue;
                if (idx == indice)
                {
                    id = tr.id;
                    possui = perfil.PossuiTropa(id);
                    equipado =
                        ObterSlotOndeTropaEstaEquipada(perfil, id) != -1;
                    break;
                }
                idx++;
            }
        }
        else if (aba == 2 && indice >= 0 &&
            indice < perfil.SkinsDoLiderEquipado().Count)
        {
            id = perfil.SkinsDoLiderEquipado()[indice].id;
            possui = perfil.PossuiSkin(id);
            equipado = perfil.skinEquipadaId == id;
        }
        if (id < 0 || equipado) return;
        if (!possui)
        {
            AbrirConfirmacaoItemLoja(perfil, aba, indice);
            return;
        }
        if (aba == 0)
        {
            perfil.EquiparLider(id);
            GameManager.Instance.AtualizarVisualVitrineLider();
        }
        else if (aba == 2)
        {
            perfil.EquiparSkin(id);
            GameManager.Instance.AtualizarVisualVitrineLider();
        }
        else
        {
            int focoBolsa = 0;
            foreach (var tr in perfil.catalogoTropas)
            {
                if (!perfil.PossuiTropa(tr.id)) continue;
                if (tr.id == id) break;
                focoBolsa++;
            }
            if (!TrocarAbaDeslizante(TelaMenu.Bolsa)) return;
            abaBolsa = 1;
            focoGradeIndex = focoBolsa;
            focoNaBarraSlotsBolsa = false;
            scrollPos = Vector2.zero;
        }
    }

    private void AbrirConfirmacaoItemLoja(PerfilManager perfil, int aba, int indice)
    {
        if (aba == 0 && indice >= 0 && indice < perfil.catalogoLideres.Count)
        {
            var l = perfil.catalogoLideres[indice];
            if (perfil.PossuiLider(l.id)) return;
            confirmandoCompra = true;
            focoPopupCompra = 0;
            compraTipoAba = 0;
            compraItemId = l.id;
            compraItemNome = l.nome;
            compraItemPreco = l.preco;
        }
        else if (aba == 1)
        {
            int idx = 0;
            foreach (var tr in perfil.catalogoTropas)
            {
                if (tr.precoLoja >= 9999) continue;
                if (idx == indice)
                {
                    if (perfil.PossuiTropa(tr.id)) return;
                    confirmandoCompra = true;
                    focoPopupCompra = 0;
                    compraTipoAba = 1;
                    compraItemId = tr.id;
                    compraItemNome = tr.nomeCurto;
                    compraItemPreco = tr.precoLoja;
                    return;
                }
                idx++;
            }
        }
        else if (aba == 2 && indice >= 0 && indice < perfil.SkinsDoLiderEquipado().Count)
        {
            var sk = perfil.SkinsDoLiderEquipado()[indice];
            if (perfil.PossuiSkin(sk.id)) return;
            confirmandoCompra = true;
            focoPopupCompra = 0;
            compraTipoAba = 2;
            compraItemId = sk.id;
            compraItemNome = sk.nome;
            compraItemPreco = sk.preco;
        }
    }

    // 0 Música, 1 Efeitos, 2 Qualidade, 3 Tremida, 4 Clarões, 5 Texto maior, 6 Alto contraste, 7 Idioma
    private void AjustarOpcao(int indice, int direcao)
    {
        OpcoesOrbit.GarantirCarregado();
        float volMusicaAntes = OpcoesOrbit.volumeMusica;
        float volEfeitosAntes = OpcoesOrbit.volumeEfeitos;
        int qualidadeAntes = OpcoesOrbit.qualidadeGrafica;
        switch (indice)
        {
            case 0:
                OpcoesOrbit.volumeMusica = Mathf.Clamp01(OpcoesOrbit.volumeMusica + direcao * 0.1f);
                break;
            case 1:
                OpcoesOrbit.volumeEfeitos = Mathf.Clamp01(OpcoesOrbit.volumeEfeitos + direcao * 0.1f);
                break;
            case 2:
                OpcoesOrbit.qualidadeGrafica = Mathf.Clamp(OpcoesOrbit.qualidadeGrafica + direcao, 0, 2);
                break;
            case 3:
                OpcoesOrbit.reduzirTremida = !OpcoesOrbit.reduzirTremida;
                break;
            case 4:
                OpcoesOrbit.reduzirClaroes = !OpcoesOrbit.reduzirClaroes;
                break;
            case 5:
                OpcoesOrbit.textoMaior = !OpcoesOrbit.textoMaior;
                estilosCriados = false; // recria os estilos com a fonte maior/menor
                break;
            case 6:
                OpcoesOrbit.altoContraste = !OpcoesOrbit.altoContraste;
                estilosCriados = false;
                break;
            case 7:
                // Idioma: gira pt-BR <-> English e salva na hora
                // (chave propria, ver IdiomaOrbit).
                IdiomaOrbit.Alternar(direcao);
                break;
        }
        // Volume/qualidade já no limite: nada mudou, então nada de
        // salvar/reaplicar qualidade nem clique de sucesso — o som
        // é o de negado, para o jogador saber que bateu no teto
        // (antes o clique igual ao de ajuste escondia o limite).
        bool mudou = indice >= 3
            || OpcoesOrbit.volumeMusica != volMusicaAntes
            || OpcoesOrbit.volumeEfeitos != volEfeitosAntes
            || OpcoesOrbit.qualidadeGrafica != qualidadeAntes;
        if (!mudou)
        {
            SonsOrbit.Tocar(SonsOrbit.Som.Negado, 0.55f);
            return;
        }
        OpcoesOrbit.Salvar();
        SonsOrbit.AtualizarVolumes();
        SonsOrbit.Tocar(SonsOrbit.Som.Clique, 0.6f);
    }

    private PerfilManager GarantirPerfil()
    {
        if (PerfilManager.Instance != null) return PerfilManager.Instance;
        PerfilManager existente = FindFirstObjectByType<PerfilManager>();
        if (existente != null) return existente;
        return gameObject.AddComponent<PerfilManager>();
    }

    private int ObterSlotOndeTropaEstaEquipada(PerfilManager perfil, int tropaId)
    {
        for (int i = 0; i < perfil.slotsTropasEquipadas.Length; i++)
        {
            if (perfil.slotsTropasEquipadas[i] == tropaId)
                return i;
        }
        return -1;
    }

    private void CriarEstilos()
    {
        if (estilosCriados) return;
        estilosCriados = true;
        // Estilos recriados (texto maior/alto contraste): o estilo de
        // batalha reaproveitado nasce de novo a partir do header novo.
        estiloTextoBatalhaCache = null;

        texBranca = new Texture2D(1, 1);
        texBranca.SetPixel(0, 0, Color.white);
        texBranca.Apply();

        int tamBrilho = 32;
        texBrilhoCircular = new Texture2D(tamBrilho, tamBrilho, TextureFormat.RGBA32, false);
        float centro = (tamBrilho - 1) * 0.5f;
        for (int y = 0; y < tamBrilho; y++)
        {
            for (int x = 0; x < tamBrilho; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(centro, centro)) / centro;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 2.4f);
                texBrilhoCircular.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        texBrilhoCircular.Apply();

        texRaioEnergia = GerarTexturaRaioEnergia();

        estrelas = new Vector3[90];
        Random.State estadoAnterior = Random.state;
        Random.InitState(42);
        for (int i = 0; i < estrelas.Length; i++)
        {
            estrelas[i] = new Vector3(Random.value, Random.value, Random.Range(1.5f, 4.5f));
        }
        Random.state = estadoAnterior;

        estiloTitulo = new GUIStyle(GUI.skin.box);
        estiloTitulo.fontSize = FonteTexto(15f);
        estiloTitulo.fontStyle = FontStyle.Bold;
        estiloTitulo.normal.textColor = Color.white;

        estiloHeaderTexto = new GUIStyle(GUI.skin.label);
        estiloHeaderTexto.fontSize = FonteTexto(15f);
        estiloHeaderTexto.fontStyle = FontStyle.Bold;
        estiloHeaderTexto.alignment = TextAnchor.MiddleCenter;
        estiloHeaderTexto.normal.textColor = Color.white;

        estiloLogoPrincipal = new GUIStyle(GUI.skin.label);
        estiloLogoPrincipal.fontSize = FonteTexto(54f);
        estiloLogoPrincipal.fontStyle = FontStyle.Bold;
        estiloLogoPrincipal.alignment = TextAnchor.MiddleCenter;
        estiloLogoPrincipal.normal.textColor = Color.white;

        estiloLogoSubtitulo = new GUIStyle(GUI.skin.label);
        estiloLogoSubtitulo.fontSize = FonteTexto(24f);
        estiloLogoSubtitulo.fontStyle = FontStyle.Bold;
        estiloLogoSubtitulo.alignment = TextAnchor.MiddleCenter;
        estiloLogoSubtitulo.normal.textColor = new Color(0.25f, 0.90f, 1f);

        estiloPiscando = new GUIStyle(GUI.skin.label);
        estiloPiscando.fontSize = FonteTexto(18f);
        estiloPiscando.fontStyle = FontStyle.Bold;
        estiloPiscando.alignment = TextAnchor.MiddleCenter;
        estiloPiscando.normal.textColor = new Color(1f, 0.92f, 0.35f);

        estiloCardNormal = new GUIStyle(GUI.skin.label);
        estiloCardNormal.fontSize = FonteTexto(13f);
        estiloCardNormal.alignment = TextAnchor.MiddleCenter;
        estiloCardNormal.normal.textColor = Color.white;

        estiloCardSelecionado = new GUIStyle(GUI.skin.box);
        estiloCardSelecionado.fontSize = FonteTexto(13f);
        estiloCardSelecionado.fontStyle = FontStyle.Bold;
        estiloCardSelecionado.alignment = TextAnchor.MiddleCenter;
        estiloCardSelecionado.normal.textColor = Color.yellow;

        estiloCardComprado = new GUIStyle(GUI.skin.box);
        estiloCardComprado.fontSize = FonteTexto(12f);
        estiloCardComprado.fontStyle = FontStyle.Bold;
        estiloCardComprado.alignment = TextAnchor.MiddleCenter;
        estiloCardComprado.normal.textColor = new Color(0.65f, 0.65f, 0.65f);

        estiloCardEquipado = new GUIStyle(GUI.skin.box);
        estiloCardEquipado.fontSize = FonteTexto(12f);
        estiloCardEquipado.fontStyle = FontStyle.Bold;
        estiloCardEquipado.alignment = TextAnchor.MiddleCenter;
        estiloCardEquipado.normal.textColor = new Color(0.25f, 1f, 0.45f);

        estiloPoderPronto = new GUIStyle(GUI.skin.box);
        estiloPoderPronto.fontSize = FonteTexto(14f);
        estiloPoderPronto.fontStyle = FontStyle.Bold;
        estiloPoderPronto.alignment = TextAnchor.MiddleCenter;
        estiloPoderPronto.normal.textColor = Color.green;

        estiloPoderRecarga = new GUIStyle(GUI.skin.box);
        estiloPoderRecarga.fontSize = FonteTexto(14f);
        estiloPoderRecarga.alignment = TextAnchor.MiddleCenter;
        estiloPoderRecarga.normal.textColor = Color.gray;

        estiloPainel = new GUIStyle(GUI.skin.box);
        estiloPainel.fontSize = FonteTexto(19f);
        estiloPainel.fontStyle = FontStyle.Bold;
        estiloPainel.alignment = TextAnchor.UpperCenter;
        estiloPainel.normal.textColor = Color.white;

        estiloPainelTransparente = new GUIStyle(GUI.skin.label);
        estiloPainelTransparente.fontSize = FonteTexto(20f);
        estiloPainelTransparente.fontStyle = FontStyle.Bold;
        estiloPainelTransparente.alignment = TextAnchor.UpperCenter;
        estiloPainelTransparente.normal.textColor = Color.white;

        estiloBotaoGrande = new GUIStyle(GUI.skin.button);
        estiloBotaoGrande.fontSize = FonteTexto(16f);
        estiloBotaoGrande.fontStyle = FontStyle.Bold;

        // Acessibilidade: cada estilo base acima ja nasce com
        // FonteTexto (texto maior), sem pos-escalonamento.

        if (OpcoesOrbit.altoContraste)
        {
            estiloPainelTransparente.normal.textColor = new Color(1f, 0.95f, 0.35f);
            estiloHeaderTexto.normal.textColor = new Color(1f, 0.98f, 0.80f);
            estiloCardNormal.normal.textColor = Color.white;
        }
    }

    public void AlternarPausa()
    {
        // Sem pausa durante o carregamento (entrando ou saindo): o
        // relógio já está em 0 e quem libera é o fim da geração.
        if (GameManager.Instance != null && GameManager.Instance.Carregando)
            return;

        // Sem pausa na tela de fim / câmera lenta do golpe final: mexer
        // no timeScale aqui quebraria o efeito e o congelamento do fim.
        if (GameManager.Instance != null && GameManager.Instance.PartidaJaTerminou())
            return;

        jogoPausado = !jogoPausado;
        focoPausa = 0;
        Time.timeScale = jogoPausado ? 0f : 1f;
    }

    void OnGUI()
    {
        if (TelaInicialAnimada.telaInicialAberta) return;

        if (GameManager.Instance == null) return;

        // Otimizacao Xbox: na batalha/pausa, pula a passagem
        // Layout do OnGUI (ela repetia o HUD inteiro -- centenas
        // de DrawTexture/Label e as varreduras de bases/tropas --
        // sem desenhar nada na tela). So vale no ramo que cai em
        // DesenharHUDBatalha: carregamento e fim de partida ficam
        // de fora, e menu e "!ativo && !fim && !pausado", logo o
        // resto e "ativo || pausado". Menus/carregamento/fim
        // seguem desenhando em todas as passagens, como antes.
        // Cliques nao mudam: PAUSA, cards (criar e clique direito
        // do AUTO) e Continuar/Sair da pausa respondem nas
        // passagens de mouse (MouseDown/MouseUp), que nao sao
        // Layout; o desenho continua no Repaint. Nao ha GUILayout
        // neste HUD (posicoes sao Rect fixos), entao nada depende
        // do registro de controles da passagem Layout.
        // mouseSobreHudBatalha e ultimaPosMouse continuam
        // atualizados no Repaint/mouse, que sao as passagens que
        // o LiderController e o hover da pausa enxergam.
        if (Event.current.type == EventType.Layout
            && !GameManager.Instance.Carregando
            && !GameManager.Instance.PartidaJaTerminou()
            && (GameManager.Instance.JogoEstaAtivo() || jogoPausado))
            return;

        PerfilManager perfil = GarantirPerfil();
        // Conquista baseada em dado que o save já tinha
        // desbloqueia ao abrir (com aviso), sem esperar evento.
        ProgressoOrbit.VerificarConquistasAgora();
        CriarEstilos();
        InicializarBrilhosLobby();

        float baseLargura = 1280f;
        float baseAltura = 720f;
        float escala = Mathf.Min(Screen.width / baseLargura, Screen.height / baseAltura);
        if (escala <= 0.01f) escala = 1f;

        float w = Screen.width / escala;
        float h = Screen.height / escala;

        Matrix4x4 matrizAnterior = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(escala, escala, 1f));

        // Tela de carregamento por cima de tudo (menu, fim de partida,
        // pausa e batalha): enquanto gera/desmonta, é só ela.
        if (GameManager.Instance.Carregando)
        {
            DesenharTelaCarregamento(w, h, perfil);
            ultimaPosMouse = Input.mousePosition;
            GUI.matrix = matrizAnterior;
            return;
        }

        if (!GameManager.Instance.JogoEstaAtivo() && !GameManager.Instance.PartidaJaTerminou() && !jogoPausado)
        {
            // Fundo novo do lobby/modos: Modelos3D/Lobby/Fundo_Lobby
            // (Fundo_Lobby.jpg 1920x1080) se existir; sem ele, vale o
            // fundo atual (imagemFundoMenus ou o espacial por código).
            // Fundo claro do hangar em TODAS as telas do menu (lobby,
            // modos, bolsa, loja, progresso, conquistas, opções e
            // como jogar), para o conjunto ficar no mesmo estilo.
            Texture2D fundoLobby = telaAtual != TelaMenu.Titulo
                ? ObterImagemLobby("Fundo_Lobby") : null;
            if (fundoLobby != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(0f, 0f, w, h), fundoLobby, ScaleMode.ScaleAndCrop);
                // Véu leve só para leitura (mais forte no alto
                // contraste, dentro do próprio método), sem apagar
                // a arte nova.
                DesenharVeuAnimadoMenus(w, h,
                    telaAtual == TelaMenu.Lobby ? 0.12f : 0.35f);
                DesenharBrilhosHangar(w, h);
            }
            else if (imagemFundoMenus != null && telaAtual != TelaMenu.Titulo)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(0f, 0f, w, h), imagemFundoMenus, ScaleMode.ScaleAndCrop);
                // Véu animado bem leve sobre a arte dele (não apaga nada):
                // gradiente azul-petróleo combinando com os mapas.
                DesenharVeuAnimadoMenus(w, h, 0.55f);
                DesenharBrilhosHangar(w, h);
            }
            else if (telaAtual != TelaMenu.Titulo)
            {
                DesenharFundoEspacial(w, h, null, false);
            }

            DesenharMenusPrincipais(w, h, perfil);
            DesenharToastConquista(w, h, h - 58f);

            ultimaPosMouse = Input.mousePosition;
            GUI.matrix = matrizAnterior;
            return;
        }

        if (GameManager.Instance.PartidaJaTerminou())
        {
            bool vitoria = GameManager.Instance.vitoriaUltimaPartida;

            // Câmera lenta do golpe final: só a vinheta sobre a cena,
            // sem painel e sem botões clicáveis por cima da batalha.
            if (GameManager.Instance.CameraLentaGolpeFinalAtiva)
            {
                DesenharVinhetaGolpeFinal(w, h, vitoria,
                    GameManager.Instance.ProgressoCameraLentaGolpeFinal);
                ultimaPosMouse = Input.mousePosition;
                GUI.matrix = matrizAnterior;
                return;
            }

            bool temProximaFase = GameManager.Instance.proximaFaseDisponivel;
            if (!temProximaFase) focoFim = 1;

            float tempoFim = Mathf.Max(0f, GameManager.Instance.SegundosDesdePainelFim);
            Color corAcentoFim = vitoria
                ? new Color(1f, 0.85f, 0.25f)
                : new Color(0.78f, 0.36f, 0.33f);

            // Escurece a cena congelada atrás do painel (na derrota um
            // pouco mais, tom sóbrio) com gradiente nas cores do fim.
            DesenharGradienteVertical(new Rect(0f, 0f, w, h),
                new Color(0.02f, 0.03f, 0.07f, vitoria ? 0.52f : 0.66f),
                new Color(0.03f, 0.05f, 0.05f, vitoria ? 0.62f : 0.74f), 16);

            // Confete atrás do painel também (a festa ocupa a tela toda).
            if (vitoria)
                DesenharConfeteVitoria(w, h, tempoFim, 0.75f);

            float largFim = Mathf.Min(780f, w - 32f);
            float altFim = Mathf.Min(600f, h - 24f);
            float escFim = altFim / 600f;

            // Entrada suave do painel (sobe e assenta); sem movimento se
            // "reduzir tremida" estiver ligado.
            float progressoEntrada = Mathf.Clamp01(tempoFim / 0.35f);
            float entradaSuave = 1f - Mathf.Pow(1f - progressoEntrada, 3f);
            float deslocamentoEntrada = OpcoesOrbit.reduzirTremida
                ? 0f
                : (1f - entradaSuave) * 26f;
            Rect boxFim = new Rect((w - largFim) / 2f,
                (h - altFim) / 2f + deslocamentoEntrada, largFim, altFim);

            // Brilho dourado atrás do painel só na vitória.
            if (vitoria && texBrilhoCircular != null)
            {
                float pulsoBrilho = OpcoesOrbit.reduzirClaroes
                    ? 0.30f
                    : 0.32f + 0.10f * Mathf.Sin(Time.unscaledTime * 2.2f);
                GUI.color = new Color(1f, 0.82f, 0.25f,
                    pulsoBrilho * entradaSuave * (OpcoesOrbit.altoContraste ? 0.5f : 1f));
                GUI.DrawTexture(new Rect(boxFim.x - 90f, boxFim.y - 70f,
                    largFim + 180f, altFim + 140f), texBrilhoCircular);
                GUI.color = Color.white;
            }

            DesenharPainelVidroEscuro(boxFim, corAcentoFim);
            DesenharBordaRetangulo(boxFim,
                new Color(corAcentoFim.r, corAcentoFim.g, corAcentoFim.b, 0.85f), 2f);
            DesenharCantoneiras(boxFim, corAcentoFim, 26f, 3f);

            if (vitoria)
                DesenharConfeteVitoria(w, h, tempoFim, 0.45f);

            // Dados reais: modo/mapa e estatisticas vem do detalhe que
            // o GameManager monta; recompensas extras (mini-chefe etc.)
            // vem nas linhas seguintes da mensagem final. Nada inventado.
            string[] linhasDetalhe = (GameManager.Instance.detalheFimPartida ?? "")
                .Split('\n');
            string modoMapaFim = linhasDetalhe.Length > 0 ? linhasDetalhe[0] : "";
            string statsFim = "";
            for (int i = 1; i < linhasDetalhe.Length; i++)
                if (linhasDetalhe[i].Trim().Length > 0)
                    statsFim += (statsFim.Length > 0 ? "\n" : "") + linhasDetalhe[i].Trim();
            string[] linhasMsg = (GameManager.Instance.ObterMensagemFinal() ?? "")
                .Split('\n');
            for (int i = 1; i < linhasMsg.Length; i++)
                if (linhasMsg[i].Trim().Length > 0)
                    statsFim += (statsFim.Length > 0 ? "\n" : "") + linhasMsg[i].Trim();
            if (statsFim.Length == 0)
                statsFim = "Postos Avançados Dominados (total): " +
                    ProgressoOrbit.basesDominadas;

            // Emblema desenhado (asas + estrelas + placa) sobre o topo.
            float embW = largFim * 0.94f;
            float embH = embW * 340f / 1024f;
            Rect rectEmblema = new Rect(boxFim.center.x - embW / 2f,
                boxFim.y - 22f * escFim, embW, embH);
            if (IdiomaOrbit.EhIngles || !DesenharPecaKit(vitoria ? "EmblemaVitoria" : "EmblemaDerrota",
                    rectEmblema))
            {
                // Fallback: placa simples na cor do resultado.
                Rect placaTit = new Rect(boxFim.center.x - 230f,
                    boxFim.y + 18f * escFim, 460f, 96f * escFim);
                GUI.color = new Color(0.04f, 0.07f, 0.12f, 0.95f);
                GUI.DrawTexture(placaTit, texBranca);
                GUI.color = Color.white;
                DesenharBordaRetangulo(placaTit, corAcentoFim, 2f);
            }

            GUIStyle estiloFimTitulo = new GUIStyle(estiloPainelTransparente);
            estiloFimTitulo.fontSize = Mathf.RoundToInt(38f * escFim * OpcoesOrbit.FatorTexto);
            estiloFimTitulo.alignment = TextAnchor.MiddleCenter;
            estiloFimTitulo.normal.textColor = vitoria
                ? new Color(1f, 0.88f, 0.38f)
                : new Color(0.95f, 0.58f, 0.52f);
            float tituloY = rectEmblema.y + embH * 0.30f;
            GUI.Label(new Rect(boxFim.x + 90f, tituloY, largFim - 180f, 48f * escFim),
                IdiomaOrbit.Traduzir(vitoria ? "★ VITÓRIA! ★" : "DERROTA"), estiloFimTitulo);

            GUIStyle estiloFimSub = new GUIStyle(estiloHeaderTexto);
            estiloFimSub.fontSize = Mathf.RoundToInt(17f * escFim * OpcoesOrbit.FatorTexto);
            estiloFimSub.alignment = TextAnchor.MiddleCenter;
            estiloFimSub.normal.textColor = new Color(0.45f, 0.88f, 1f);
            GUI.Label(new Rect(boxFim.x + 90f, tituloY + 46f * escFim,
                    largFim - 180f, 26f * escFim),
                IdiomaOrbit.Traduzir(vitoria ? "MISSÃO CONCLUÍDA" : "MISSÃO NÃO CONCLUÍDA"), estiloFimSub);

            float yFim = rectEmblema.yMax + 4f * escFim;

            // Modo / mapa da partida.
            GUIStyle estiloFimModo = new GUIStyle(estiloHeaderTexto);
            estiloFimModo.fontSize = Mathf.RoundToInt(18f * escFim * OpcoesOrbit.FatorTexto);
            estiloFimModo.alignment = TextAnchor.MiddleCenter;
            estiloFimModo.wordWrap = false;
            AjustarFonteParaCaber(estiloFimModo, modoMapaFim.ToUpper(),
                largFim - 120f, 12);
            GUI.Label(new Rect(boxFim.x + 40f, yFim, largFim - 80f, 28f * escFim),
                IdiomaOrbit.Traduzir(modoMapaFim.ToUpper()), estiloFimModo);
            yFim += 36f * escFim;

            // Recompensa da partida (caixa dourada desenhada).
            Rect caixaRec = new Rect(boxFim.x + 56f, yFim,
                largFim - 112f, 112f * escFim);
            if (!DesenharPecaKit("CaixaRecompensaFim", caixaRec))
            {
                GUI.color = new Color(0.10f, 0.09f, 0.04f, 0.92f);
                GUI.DrawTexture(caixaRec, texBranca);
                GUI.color = Color.white;
                DesenharBordaRetangulo(caixaRec, corAcentoFim, 1.5f);
            }
            GUIStyle estiloFimRotulo = new GUIStyle(estiloHeaderTexto);
            estiloFimRotulo.fontSize = Mathf.RoundToInt(14f * escFim * OpcoesOrbit.FatorTexto);
            estiloFimRotulo.alignment = TextAnchor.MiddleCenter;
            estiloFimRotulo.normal.textColor = new Color(0.92f, 0.86f, 0.70f);
            GUI.Label(new Rect(caixaRec.x, caixaRec.y + 8f * escFim,
                    caixaRec.width, 22f * escFim),
                IdiomaOrbit.Traduzir("RECOMPENSA DA PARTIDA"), estiloFimRotulo);

            GUIStyle estiloFimMoedas = new GUIStyle(estiloHeaderTexto);
            estiloFimMoedas.fontSize = Mathf.RoundToInt(30f * escFim * OpcoesOrbit.FatorTexto);
            estiloFimMoedas.alignment = TextAnchor.MiddleCenter;
            estiloFimMoedas.wordWrap = false;
            estiloFimMoedas.normal.textColor = vitoria
                ? new Color(1f, 0.86f, 0.32f)
                : new Color(0.90f, 0.84f, 0.72f);
            string txtMoedasFim = "MOEDAS GANHAS: +" +
                GameManager.Instance.moedasGanhasUltimaPartida;
            AjustarFonteParaCaber(estiloFimMoedas, txtMoedasFim,
                caixaRec.width - 150f, 14);
            GUI.Label(new Rect(caixaRec.x, caixaRec.y + 32f * escFim,
                    caixaRec.width, 42f * escFim), IdiomaOrbit.Traduzir(txtMoedasFim), estiloFimMoedas);
            float tamMoeda = 38f * escFim;
            DesenharIconeKit(new Rect(caixaRec.x + 34f,
                caixaRec.y + 34f * escFim, tamMoeda, tamMoeda), "Icone_Moeda");
            DesenharIconeKit(new Rect(caixaRec.xMax - 34f - tamMoeda,
                caixaRec.y + 34f * escFim, tamMoeda, tamMoeda), "Icone_Moeda");

            GUIStyle estiloFimSaldo = new GUIStyle(estiloHeaderTexto);
            estiloFimSaldo.fontSize = Mathf.RoundToInt(17f * escFim * OpcoesOrbit.FatorTexto);
            estiloFimSaldo.alignment = TextAnchor.MiddleCenter;
            estiloFimSaldo.normal.textColor = new Color(1f, 0.90f, 0.52f);
            GUI.Label(new Rect(caixaRec.x, caixaRec.yMax - 34f * escFim,
                    caixaRec.width, 26f * escFim),
                IdiomaOrbit.Traduzir("SALDO TOTAL: " + perfil.moedas + " MOEDAS"), estiloFimSaldo);
            yFim = caixaRec.yMax + 12f * escFim;

            // Estatisticas reais da partida.
            Rect caixaStats = new Rect(boxFim.x + 56f, yFim,
                largFim - 112f, 96f * escFim);
            GUI.color = new Color(0.03f, 0.07f, 0.13f, 0.82f);
            GUI.DrawTexture(caixaStats, texBranca);
            GUI.color = Color.white;
            DesenharBordaRetangulo(caixaStats,
                new Color(0.35f, 0.80f, 1f, 0.45f), 1f);
            GUI.Label(new Rect(caixaStats.x, caixaStats.y + 6f * escFim,
                    caixaStats.width, 22f * escFim),
                IdiomaOrbit.Traduzir("ESTATÍSTICAS DE COMBATE"), estiloFimRotulo);
            GUIStyle estiloFimTexto = new GUIStyle(estiloHeaderTexto);
            estiloFimTexto.fontSize = Mathf.RoundToInt(16f * escFim * OpcoesOrbit.FatorTexto);
            estiloFimTexto.fontStyle = FontStyle.Normal;
            estiloFimTexto.alignment = TextAnchor.UpperCenter;
            GUI.Label(new Rect(caixaStats.x + 16f, caixaStats.y + 30f * escFim,
                    caixaStats.width - 32f, caixaStats.height - 36f * escFim),
                IdiomaOrbit.Traduzir(statsFim), estiloFimTexto);

            float btnY = boxFim.yMax - 86f * escFim;
            float btnH = 54f * escFim;
            if (temProximaFase)
            {
                Rect btnProxima = new Rect(boxFim.x + 56f, btnY, 320f, btnH);
                if (btnProxima.Contains(Event.current.mousePosition) && MouseMexeu()) focoFim = 0;
                if (DesenharBotaoLobbyDourado(btnProxima,
                        Btn("PRÓXIMA FASE ► [A]", "PRÓXIMA FASE ► [Enter]"), focoFim == 0))
                    GameManager.Instance.IniciarProximaFaseLabirinto();

                Rect btnLobby = new Rect(boxFim.xMax - 376f, btnY, 320f, btnH);
                if (btnLobby.Contains(Event.current.mousePosition) && MouseMexeu()) focoFim = 1;
                if (DesenharBotaoLobbyDourado(btnLobby,
                        Btn("VOLTAR AO LOBBY [B]", "VOLTAR AO LOBBY [ESC]"), focoFim == 1))
                    GameManager.Instance.VoltarAoLobby();
            }
            else
            {
                Rect btnLobby = new Rect(boxFim.center.x - 230f, btnY, 460f, btnH);
                if (btnLobby.Contains(Event.current.mousePosition) && MouseMexeu()) focoFim = 1;
                if (DesenharBotaoLobbyDourado(btnLobby,
                        Btn("VOLTAR AO LOBBY [A]", "VOLTAR AO LOBBY [Enter]"), focoFim == 1))
                    GameManager.Instance.VoltarAoLobby();
            }

            GUIStyle estiloFimRodape = new GUIStyle(estiloHeaderTexto);
            estiloFimRodape.fontSize = Mathf.RoundToInt(13f * escFim * OpcoesOrbit.FatorTexto);
            estiloFimRodape.fontStyle = FontStyle.Normal;
            estiloFimRodape.alignment = TextAnchor.MiddleCenter;
            estiloFimRodape.normal.textColor = new Color(0.75f, 0.85f, 0.92f);
            GUI.Label(new Rect(boxFim.x, boxFim.yMax - 26f * escFim,
                    largFim, 20f * escFim),
                IdiomaOrbit.Traduzir("Progresso Salvo"),
                estiloFimRodape);

            // Conquista/patente da vitória aparece aqui também
            // (antes o aviso só existia na batalha e expirava
            // atrás deste painel).
            DesenharToastConquista(w, h, h - 58f);

            ultimaPosMouse = Input.mousePosition;
            GUI.matrix = matrizAnterior;
            return;
        }

        DesenharHUDBatalha(w, h, perfil);
        ultimaPosMouse = Input.mousePosition;
        GUI.matrix = matrizAnterior;
    }

    // Sorteia a arte e a dica uma única vez por carregamento (o
    // GameManager muda SorteioCarregamento a cada entrada/saída).
    private void PrepararTelaCarregamento(PerfilManager perfil)
    {
        if (GameManager.Instance == null) return;
        if (sorteioCarregamentoVisto ==
            GameManager.Instance.SorteioCarregamento)
            return;
        sorteioCarregamentoVisto =
            GameManager.Instance.SorteioCarregamento;

        progressoExibidoCarregamento = 0f;
        dicaCarregamentoIndice =
            Random.Range(0, DicasCarregamento.Length);
        // Entrando na partida (nao voltando ao lobby), a primeira
        // dica do carregamento e a da proxima acao que o jogador
        // ainda nao aprendeu na batalha; as trocas seguintes seguem
        // aleatorias como antes. Quem ja aprendeu tudo (ou passou
        // do teto de partidas) continua so no sorteio de sempre.
        if (!GameManager.Instance.CarregandoParaLobby)
        {
            GarantirDicasContextuaisCarregadas();
            if (DicasContextuaisAtivas())
            {
                for (int i = 0; i < QtdDicasContextuais; i++)
                {
                    if ((dicasAprendidasMascara & (1 << i)) == 0)
                    {
                        dicaCarregamentoIndice =
                            DicaCarregamentoDaContextual[i];
                        break;
                    }
                }
            }
        }
        proximaTrocaDicaCarregamento = Time.unscaledTime + 2.5f;

        arteCarregamento = null;
        arteCarregamentoTelaCheia = false;
        nomeNaveCarregamento = "";

        // 1) Arte própria do Edlu: Modelos3D/Carregamento/
        //    Carregamento_0..9 (.jpg ou .png — o Resources.Load sem
        //    extensão resolve os dois). Sorteio entre as que existirem;
        //    a ausência também fica em cache, então sondar os 10
        //    caminhos a cada carregamento é barato. (Se ele adicionar
        //    as imagens com o jogo aberto, vale reiniciar o jogo.)
        List<int> artesExistentes = new List<int>(10);
        for (int i = 0; i < 10; i++)
        {
            if (ObterImagemResources(
                    "Modelos3D/Carregamento/Carregamento_" + i) != null)
                artesExistentes.Add(i);
        }
        if (artesExistentes.Count > 0)
        {
            int idArte = artesExistentes[
                Random.Range(0, artesExistentes.Count)];
            arteCarregamento = ObterImagemResources(
                "Modelos3D/Carregamento/Carregamento_" + idArte);
            arteCarregamentoTelaCheia = true;
            nomeNaveCarregamento = NomeLiderCarregamento(perfil, idArte);
            return;
        }

        // 2) Reserva enquanto a pasta estiver vazia: retrato aleatório
        //    de personagem sobre o fundo claro do lobby. Se o sorteado
        //    não tiver retrato, tenta os seguintes antes de desistir.
        int idRetrato = Random.Range(0, 10);
        for (int k = 0; k < 10 && arteCarregamento == null; k++)
        {
            int id = (idRetrato + k) % 10;
            arteCarregamento = ObterRetratoLider(id);
            if (arteCarregamento != null)
                nomeNaveCarregamento =
                    NomeLiderCarregamento(perfil, id);
        }
    }

    private string NomeLiderCarregamento(PerfilManager perfil, int liderId)
    {
        if (perfil == null || perfil.catalogoLideres == null) return "";
        foreach (DadosLider lider in perfil.catalogoLideres)
            if (lider != null && lider.id == liderId)
                return lider.nome;
        return "";
    }

    // Barra suavizada em direção ao progresso real (nunca acima dele
    // nem andando para trás) e rotação das dicas em tempo real, pois
    // o relógio do jogo fica em 0 durante o carregamento.
    private void AtualizarTelaCarregamento(PerfilManager perfil)
    {
        PrepararTelaCarregamento(perfil);

        float progressoReal =
            GameManager.Instance.ProgressoCarregamento;
        if (progressoReal >= 0.999f)
        {
            progressoExibidoCarregamento = 1f;
        }
        else
        {
            float suavizacao =
                1f - Mathf.Exp(-7f * Time.unscaledDeltaTime);
            progressoExibidoCarregamento +=
                (progressoReal - progressoExibidoCarregamento) *
                suavizacao;
            if (progressoExibidoCarregamento > progressoReal)
                progressoExibidoCarregamento = progressoReal;
        }

        if (Time.unscaledTime >= proximaTrocaDicaCarregamento)
        {
            int novaDica = Random.Range(0, DicasCarregamento.Length - 1);
            if (novaDica >= dicaCarregamentoIndice) novaDica++;
            dicaCarregamentoIndice = novaDica;
            proximaTrocaDicaCarregamento = Time.unscaledTime + 2.5f;
        }
    }

    // Gradiente vertical suave em textura única (4x256, bilinear),
    // só para a tela de carregamento. Antes o véu e a barra usavam
    // o DesenharGradienteVertical fatiado (16+16 faixas no véu):
    // cada faixa tem cor chapada (salto de alpha de até ~0,04 de
    // uma para a outra) e altura+1 para não deixar fresta, então a
    // faixa seguinte redesenhava 1 unidade por cima da anterior e,
    // com alpha < 1, essa linha era composta duas vezes e ficava
    // bem mais escura — as linhas/cortes horizontais atravessando
    // a imagem de fundo na foto do teste. Nos menus o mesmo helper
    // roda com alpha bem menor e a linha quase não aparece; no
    // carregamento o véu chega a 0,62 e ela gritava. Com a textura
    // única desenhada de uma vez, o alpha varia pixel a pixel, sem
    // faixa, sem sobreposição e sem linha. (SetPixel conta y de
    // baixo para cima: y = 0 é a base, y = altura-1 é o topo.)
    private static Texture2D CriarTexturaGradienteSuaveCarregamento(
        Color corTopo, Color corBase)
    {
        const int largura = 4;
        const int altura = 256;
        Texture2D textura = new Texture2D(largura, altura,
            TextureFormat.RGBA32, false);
        Color[] pixels = new Color[largura * altura];
        for (int y = 0; y < altura; y++)
        {
            float fracaoDoTopo = 1f - (float)y / (altura - 1);
            Color cor = Color.Lerp(corTopo, corBase, fracaoDoTopo);
            for (int x = 0; x < largura; x++)
                pixels[y * largura + x] = cor;
        }
        textura.SetPixels(pixels);
        textura.filterMode = FilterMode.Bilinear;
        textura.wrapMode = TextureWrapMode.Clamp;
        textura.Apply();
        return textura;
    }

    // Véu do carregamento já combinado numa textura só: o gradiente
    // da tela toda (alpha 0,34 no topo -> 0,05 na base) composto
    // com o reforço da metade de baixo (0 aos 45% da altura ->
    // veuBase na base), na mesma cor escura de sempre. O alpha
    // combinado é 1-(1-a1)(1-a2), igual ao de desenhar os dois
    // gradientes um sobre o outro, só que sem as faixas.
    private Texture2D ObterVeuCarregamento(float veuBase)
    {
        if (texVeuCarregamento != null &&
            Mathf.Abs(veuCarregamentoGerado - veuBase) < 0.001f)
            return texVeuCarregamento;
        if (texVeuCarregamento != null)
            Destroy(texVeuCarregamento);
        veuCarregamentoGerado = veuBase;

        const int largura = 4;
        const int altura = 256;
        texVeuCarregamento = new Texture2D(largura, altura,
            TextureFormat.RGBA32, false);
        Color[] pixels = new Color[largura * altura];
        for (int y = 0; y < altura; y++)
        {
            // t = 0 no topo da tela, 1 na base.
            float t = 1f - (float)y / (altura - 1);
            float alphaTelaToda = Mathf.Lerp(0.34f, 0.05f, t);
            float alphaReforco = t <= 0.45f
                ? 0f
                : Mathf.Lerp(0f, veuBase, (t - 0.45f) / 0.55f);
            float alpha = 1f -
                (1f - alphaTelaToda) * (1f - alphaReforco);
            Color cor = new Color(0.02f, 0.05f, 0.10f, alpha);
            for (int x = 0; x < largura; x++)
                pixels[y * largura + x] = cor;
        }
        texVeuCarregamento.SetPixels(pixels);
        texVeuCarregamento.filterMode = FilterMode.Bilinear;
        texVeuCarregamento.wrapMode = TextureWrapMode.Clamp;
        texVeuCarregamento.Apply();
        return texVeuCarregamento;
    }

    // Tela de carregamento no padrão visual atual: fundo claro/vidro,
    // borda ciano, sem amarelo permanente. Arte da nave ao fundo, véu
    // claro para leitura, título discreto no topo e, embaixo, a barra
    // (vidro claro, preenchimento ciano) com a dica logo abaixo dela.
    private void DesenharTelaCarregamento(float w, float h,
        PerfilManager perfil)
    {
        PrepararTelaCarregamento(perfil);
        Color corAnterior = GUI.color;
        Color corCiano = new Color(0.18f, 0.85f, 1f);

        // Fundo: arte própria em tela cheia, ou fundo claro do lobby
        // (Fundo_Lobby; sem ele, a arte dos menus; sem ela também, um
        // gradiente claro de hangar) com o retrato por cima.
        if (arteCarregamento != null && arteCarregamentoTelaCheia)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0f, 0f, w, h), arteCarregamento,
                ScaleMode.ScaleAndCrop);
        }
        else
        {
            Texture2D fundoLobby = ObterImagemLobby("Fundo_Lobby");
            if (fundoLobby != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(0f, 0f, w, h), fundoLobby,
                    ScaleMode.ScaleAndCrop);
            }
            else if (imagemFundoMenus != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(0f, 0f, w, h),
                    imagemFundoMenus, ScaleMode.ScaleAndCrop);
            }
            else
            {
                if (texFundoReservaCarregamento == null)
                    texFundoReservaCarregamento =
                        CriarTexturaGradienteSuaveCarregamento(
                            new Color(0.03f, 0.06f, 0.12f, 1f),
                            new Color(0.02f, 0.10f, 0.14f, 1f));
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(0f, 0f, w, h),
                    texFundoReservaCarregamento);
            }
            DesenharBrilhosHangar(w, h);
        }

        // Véu escuro (padrão desenhado): quase nada no topo (a nave
        // aparece) e mais forte embaixo, para a barra e a dica
        // lerem sobre qualquer arte. Antes era véu claro e lavava
        // o fundo escuro novo do lobby.
        float veuBase = arteCarregamentoTelaCheia ? 0.62f : 0.42f;
        if (OpcoesOrbit.altoContraste) veuBase *= 1.25f;
        // Véu em textura única suave (ver ObterVeuCarregamento):
        // os dois gradientes fatiados de antes desenhavam as
        // linhas horizontais sobre a arte de fundo.
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(0f, 0f, w, h),
            ObterVeuCarregamento(veuBase));

        // Sem quadro embaixo (pedido 22/12): so a barra e a dica.
        float larguraBarra = Mathf.Min(920f, w - 160f);
        Rect barra = new Rect((w - larguraBarra) / 2f, h - 104f,
            larguraBarra, 20f);

        // Retrato da nave (reserva) grande entre o título e a barra,
        // com brilho ciano suave atrás.
        if (arteCarregamento != null && !arteCarregamentoTelaCheia)
        {
            Rect areaNave = new Rect(w * 0.10f, 238f, w * 0.80f,
                Mathf.Max(120f, barra.y - 260f));
            if (texBrilhoCircular != null)
            {
                float pulso = OpcoesOrbit.reduzirClaroes
                    ? 0.20f
                    : 0.22f + 0.06f *
                      Mathf.Sin(Time.unscaledTime * 1.8f);
                GUI.color = new Color(corCiano.r, corCiano.g,
                    corCiano.b, pulso);
                float tamBrilho = Mathf.Min(areaNave.width,
                    areaNave.height) * 1.15f;
                GUI.DrawTexture(new Rect(
                    areaNave.center.x - tamBrilho / 2f,
                    areaNave.center.y - tamBrilho / 2f,
                    tamBrilho, tamBrilho), texBrilhoCircular);
            }
            GUI.color = Color.white;
            GUI.DrawTexture(areaNave, arteCarregamento,
                ScaleMode.ScaleToFit, true);
        }

        // Titulo: placa desenhada (imagem, escrita ja pintada, sem
        // pontinhos — pedido 22/12). Sem o arquivo extraido, cai
        // para a placa de vidro com texto, tambem sem pontinhos.
        // Placa pintada por idioma: em English tenta a _EN
        // ("LOADING MATCH"/"RETURNING TO LOBBY") e, sem ela, cai
        // para a placa pt-BR; sem nenhuma, placa de vidro abaixo.
        string nomePlacaCarga = GameManager.Instance.CarregandoParaLobby
            ? "Modelos3D/Carregamento/Placa_VoltandoLobby"
            : "Modelos3D/Carregamento/Placa_CarregandoPartida";
        Texture2D placaTitulo = IdiomaOrbit.EhIngles
            ? ObterImagemResources(nomePlacaCarga + IdiomaOrbit.SufixoArte)
            : null;
        if (placaTitulo == null)
            placaTitulo = ObterImagemResources(nomePlacaCarga);
        float larguraTitulo = Mathf.Min(700f, w - 72f);
        float alturaTitulo = placaTitulo != null
            ? larguraTitulo * 0.25f : 72f;
        Rect capsulaTitulo = new Rect((w - larguraTitulo) / 2f, 16f,
            larguraTitulo, alturaTitulo);
        if (placaTitulo != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(capsulaTitulo, placaTitulo,
                ScaleMode.StretchToFill, true);
        }
        else
        {
            DesenharPainelVidroEscuro(capsulaTitulo, corCiano);
            DesenharCantoneiras(capsulaTitulo,
                new Color(0.35f, 0.92f, 1f, 0.90f), 20f, 3f);
            GUIStyle estiloTituloCarga =
                CriarEstiloLobby(estiloHeaderTexto);
            estiloTituloCarga.fontSize =
                Mathf.RoundToInt(30f * OpcoesOrbit.FatorTexto);
            estiloTituloCarga.alignment = TextAnchor.MiddleCenter;
            estiloTituloCarga.normal.textColor = Color.white;
            DesenharLabelLobby(capsulaTitulo,
                GameManager.Instance.CarregandoParaLobby
                    ? "VOLTANDO AO LOBBY" : "CARREGANDO A PARTIDA",
                estiloTituloCarga);
        }

        GUIStyle estiloSubtituloCarga =
            CriarEstiloLobby(estiloHeaderTexto);
        estiloSubtituloCarga.fontSize =
            Mathf.RoundToInt(14f * OpcoesOrbit.FatorTexto);
        estiloSubtituloCarga.fontStyle = FontStyle.Bold;
        estiloSubtituloCarga.alignment = TextAnchor.MiddleCenter;
        estiloSubtituloCarga.normal.textColor =
            new Color(0.62f, 0.92f, 1f);
        string subtitulo = GameManager.Instance.DescricaoCarregamento;
        if (!string.IsNullOrEmpty(nomeNaveCarregamento))
            subtitulo += "  \u2022  " + nomeNaveCarregamento;
        AjustarFonteParaCaber(estiloSubtituloCarga, subtitulo,
            larguraTitulo, 9);
        DesenharLabelLobby(
            new Rect(capsulaTitulo.x, capsulaTitulo.yMax + 6f,
                capsulaTitulo.width, 24f),
            subtitulo, estiloSubtituloCarga);

        // Barra mais bonita, sem quadro em volta: halo ciano suave
        // atras, trilho de vidro escuro, preenchimento em gradiente
        // com brilho no topo, varredura de luz e ponta brilhando.
        if (texBrilhoCircular != null && !OpcoesOrbit.reduzirClaroes)
        {
            GUI.color = new Color(corCiano.r, corCiano.g, corCiano.b,
                0.16f);
            GUI.DrawTexture(new Rect(barra.x - 30f, barra.y - 26f,
                barra.width + 60f, barra.height + 52f),
                texBrilhoCircular);
        }
        // Trilho e preenchimento também em gradiente suave de
        // textura única: fatiados em 6/8 faixas eles tinham o
        // mesmo degrau de cor (e, no trilho com alpha 0,88, a
        // linha de sobreposição) dentro da barra.
        if (texTrilhoBarraCarregamento == null)
            texTrilhoBarraCarregamento =
                CriarTexturaGradienteSuaveCarregamento(
                    new Color(0.05f, 0.14f, 0.24f, 0.88f),
                    new Color(0.01f, 0.05f, 0.10f, 0.88f));
        GUI.color = Color.white;
        GUI.DrawTexture(barra, texTrilhoBarraCarregamento);
        float larguraPreenchida =
            (barra.width - 6f) * progressoExibidoCarregamento;
        if (larguraPreenchida > 0.5f)
        {
            if (texPreenchimentoBarraCarregamento == null)
                texPreenchimentoBarraCarregamento =
                    CriarTexturaGradienteSuaveCarregamento(
                        new Color(0.62f, 0.98f, 1f),
                        new Color(0.04f, 0.55f, 0.98f));
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(barra.x + 3f, barra.y + 3f,
                    larguraPreenchida, barra.height - 6f),
                texPreenchimentoBarraCarregamento);
            // Brilho fino no topo do preenchimento.
            GUI.color = new Color(1f, 1f, 1f, 0.45f);
            GUI.DrawTexture(new Rect(barra.x + 3f, barra.y + 3f,
                larguraPreenchida, 3f), texBranca);
            // Varredura de luz correndo pela parte preenchida.
            if (!OpcoesOrbit.reduzirClaroes && larguraPreenchida > 60f)
            {
                float ciclo = (Time.unscaledTime * 0.45f) % 1f;
                float luzX = barra.x + 3f + ciclo * larguraPreenchida;
                GUI.color = new Color(1f, 1f, 1f,
                    0.28f * Mathf.Sin(ciclo * Mathf.PI));
                GUI.DrawTexture(new Rect(luzX - 26f, barra.y + 3f, 52f,
                    barra.height - 6f), texBranca);
            }
            // Ponta brilhando.
            if (texBrilhoCircular != null)
            {
                float tamPonta = 74f;
                GUI.color = new Color(corCiano.r, corCiano.g, corCiano.b,
                    OpcoesOrbit.reduzirClaroes ? 0.35f : 0.60f);
                GUI.DrawTexture(new Rect(
                    barra.x + 3f + larguraPreenchida - tamPonta / 2f,
                    barra.center.y - tamPonta / 2f, tamPonta, tamPonta),
                    texBrilhoCircular);
            }
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(barra.x + 1f + larguraPreenchida,
                barra.y + 2f, 3f, barra.height - 4f), texBranca);
        }
        GUI.color = Color.white;
        DesenharBordaRetangulo(barra,
            new Color(corCiano.r, corCiano.g, corCiano.b, 0.80f), 2f);

        // Dica aleatória abaixo da barra, com entrada/saída suave ao
        // trocar (tempo real; sem movimento se reduzir clarões).
        float alphaDica = 1f;
        if (!OpcoesOrbit.reduzirClaroes)
        {
            float restante = proximaTrocaDicaCarregamento -
                             Time.unscaledTime;
            alphaDica = Mathf.Clamp01(
                Mathf.Min(restante, 2.5f - restante) / 0.35f);
        }
        GUIStyle estiloDica = new GUIStyle(estiloHeaderTexto);
        estiloDica.fontSize =
            Mathf.RoundToInt(16f * OpcoesOrbit.FatorTexto);
        estiloDica.fontStyle = FontStyle.Normal;
        estiloDica.alignment = TextAnchor.UpperCenter;
        estiloDica.wordWrap = true;
        estiloDica.normal.textColor =
            new Color(0.90f, 0.97f, 1f, alphaDica);
        Rect areaDica = new Rect(barra.x - 40f, barra.yMax + 14f,
            barra.width + 80f, 44f);
        // Uma escrita só, sem sombra deslocada (padrão do lobby);
        // a dica troca controle/teclado pelo último dispositivo.
        string[] dicas = ultimoFoiControle
            ? DicasCarregamento : DicasCarregamentoPc;
        GUI.Label(areaDica,
            IdiomaOrbit.Traduzir("DICA: " + dicas[dicaCarregamentoIndice % dicas.Length]),
            estiloDica);

        GUI.color = corAnterior;
    }

    // Vinheta breve durante a câmera lenta do golpe final: bordas
    // douradas na vitória, avermelhadas e sóbrias na derrota. Entra e
    // sai suave com o progresso do efeito (sem clarão).
    private void DesenharVinhetaGolpeFinal(float w, float h, bool vitoria, float progresso)
    {
        if (texBranca == null) return;

        float envelope = Mathf.Sin(Mathf.Clamp01(progresso) * Mathf.PI);
        float forca = envelope * (OpcoesOrbit.reduzirClaroes ? 0.35f : 1f);
        Color cor = vitoria
            ? new Color(1f, 0.82f, 0.25f)
            : new Color(0.75f, 0.28f, 0.25f);

        Color corAnterior = GUI.color;
        int faixas = OpcoesOrbit.qualidadeGrafica <= 0 ? 4 : 7;
        float espessuraTotal = 90f;
        for (int i = 0; i < faixas; i++)
        {
            float fracao = (float)i / faixas;
            float alpha = (1f - fracao) * (vitoria ? 0.20f : 0.26f) * forca;
            GUI.color = new Color(cor.r, cor.g, cor.b, alpha);
            float margem = fracao * espessuraTotal;
            float esp = espessuraTotal / faixas + 1f;
            GUI.DrawTexture(new Rect(0f, margem, w, esp), texBranca);
            GUI.DrawTexture(new Rect(0f, h - margem - esp, w, esp), texBranca);
            GUI.DrawTexture(new Rect(margem, 0f, esp, h), texBranca);
            GUI.DrawTexture(new Rect(w - margem - esp, 0f, esp, h), texBranca);
        }
        GUI.color = corAnterior;
    }

    private void GarantirDadosConfete()
    {
        if (confeteDados != null) return;

        confeteDados = new Vector4[QtdMaxConfete];
        confeteCor = new int[QtdMaxConfete];
        confeteGiro = new float[QtdMaxConfete];

        Random.State estadoAnterior = Random.state;
        Random.InitState(20261213);
        for (int i = 0; i < QtdMaxConfete; i++)
        {
            confeteDados[i] = new Vector4(
                Random.value,                       // x inicial (0..1)
                Random.Range(150f, 300f),           // velocidade de queda
                Random.Range(0f, Mathf.PI * 2f),    // fase do balanço
                Random.Range(6f, 12f));             // tamanho
            confeteCor[i] = Random.Range(0, 5);
            confeteGiro[i] = Random.Range(-260f, 260f);
        }
        Random.state = estadoAnterior;
    }

    // Confete da vitória caindo por alguns segundos e desvanecendo.
    // Desenhado no OnGUI (tempo real), então funciona com o jogo
    // congelado na tela de fim e não depende de ParticleSystem.
    private void DesenharConfeteVitoria(float w, float h, float tempoFim, float intensidade)
    {
        if (texBranca == null) return;

        const float duracaoConfete = 4.6f;
        if (tempoFim < 0f || tempoFim > duracaoConfete) return;
        GarantirDadosConfete();

        bool reduzir = OpcoesOrbit.reduzirClaroes;
        int qtd = OpcoesOrbit.qualidadeGrafica <= 0 ? 35
                : OpcoesOrbit.qualidadeGrafica == 1 ? 70
                : QtdMaxConfete;
        if (reduzir) qtd /= 2;

        float fadeFinal = Mathf.Clamp01((duracaoConfete - tempoFim) / 1.1f);
        float alphaBase = intensidade * fadeFinal * (reduzir ? 0.55f : 0.95f);
        float velocidadeTempo = reduzir ? 0.7f : 1f;

        Color[] coresConfete =
        {
            new Color(1f, 0.85f, 0.25f),    // dourado
            new Color(0.25f, 0.90f, 1f),    // ciano
            new Color(0.35f, 0.95f, 0.50f), // verde
            new Color(1f, 0.45f, 0.70f),    // rosa
            new Color(0.65f, 0.50f, 1f)     // roxo
        };

        Color corAnterior = GUI.color;
        Matrix4x4 matrizAnterior = GUI.matrix;

        for (int i = 0; i < qtd; i++)
        {
            Vector4 dados = confeteDados[i];
            float queda = (tempoFim * velocidadeTempo * dados.y + i * 53f) % (h + 60f);
            float y = -30f + queda;
            float x = dados.x * w + Mathf.Sin(tempoFim * 2.2f + dados.z) * 26f;
            float tam = dados.w;
            // A largura aparente oscila com o giro, como papel virando.
            float largura = tam * (0.35f + 0.65f * Mathf.Abs(Mathf.Sin(tempoFim * 3f + dados.z)));
            Rect pedaco = new Rect(x - largura * 0.5f, y - tam * 0.5f, largura, tam * 0.62f);

            Color cor = coresConfete[confeteCor[i] % coresConfete.Length];
            GUI.color = new Color(cor.r, cor.g, cor.b, alphaBase);

            if (OpcoesOrbit.qualidadeGrafica > 0 && !reduzir)
            {
                GUI.matrix = matrizAnterior;
                GUIUtility.RotateAroundPivot(confeteGiro[i] * tempoFim, pedaco.center);
                GUI.DrawTexture(pedaco, texBranca);
                GUI.matrix = matrizAnterior;
            }
            else
            {
                GUI.DrawTexture(pedaco, texBranca);
            }
        }

        GUI.matrix = matrizAnterior;
        GUI.color = corAnterior;
    }

    private bool MouseMexeu()
    {
        return (Input.mousePosition - ultimaPosMouse).sqrMagnitude > 1f;
    }

    // Ícone de energia desenhado por código: um raio amarelo gerado
    // pixel a pixel (polígono), sem depender de glifo de fonte nem de
    // arquivo de imagem. Usado nos cards da esquadra.
    private Texture2D GerarTexturaRaioEnergia()
    {
        int largura = 24;
        int altura = 32;
        // Contorno do raio em coordenadas 0..1 (y = 0 no topo).
        Vector2[] contorno =
        {
            new Vector2(0.58f, 0.00f),
            new Vector2(0.14f, 0.56f),
            new Vector2(0.42f, 0.56f),
            new Vector2(0.30f, 1.00f),
            new Vector2(0.86f, 0.42f),
            new Vector2(0.56f, 0.42f)
        };

        Texture2D textura = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
        for (int y = 0; y < altura; y++)
        {
            for (int x = 0; x < largura; x++)
            {
                // SetPixel conta y de baixo para cima; o contorno, do topo.
                Vector2 ponto = new Vector2(
                    (x + 0.5f) / largura,
                    1f - (y + 0.5f) / altura);
                bool dentro = false;
                for (int i = 0, j = contorno.Length - 1; i < contorno.Length; j = i++)
                {
                    Vector2 a = contorno[i];
                    Vector2 b = contorno[j];
                    if ((a.y > ponto.y) != (b.y > ponto.y) &&
                        ponto.x < (b.x - a.x) * (ponto.y - a.y) / (b.y - a.y) + a.x)
                        dentro = !dentro;
                }
                textura.SetPixel(x, y, dentro
                    ? new Color(1f, 0.85f, 0.20f, 1f)
                    : new Color(0f, 0f, 0f, 0f));
            }
        }
        textura.Apply();
        return textura;
    }

    // Raio + custo de energia centrados na área (ícone à esquerda do
    // número), no estilo dos cards da esquadra.
    // Estilo de texto dos cards/poderes da batalha: sem padding da skin
    // e sem corte (clipping Overflow), senão o topo da letra some nas
    // caixinhas baixas (foto do teste: "PODER 1" e "5. Colosso"
    // cortados). Respeita a opção de texto maior; quem chama encolhe a
    // fonte com EncolherFonteParaCaber para caber na largura.
    // Um único estilo reaproveitado: quem chama desenha o texto na hora
    // e só depois pede o próximo, então reconfigurar o mesmo objeto não
    // muda nada na tela — só para de alocar GUIStyle a cada texto.
    private GUIStyle estiloTextoBatalhaCache;
    private static RectOffset rectOffsetZeroCache;
    private static RectOffset RectOffsetZero =>
        rectOffsetZeroCache ??= new RectOffset(0, 0, 0, 0);
    private readonly int[] qtdVivaPorTipo = new int[16];

    private GUIStyle EstiloTextoBatalha(int tamanhoBase, Color cor,
        bool negrito = true)
    {
        if (estiloTextoBatalhaCache == null)
            estiloTextoBatalhaCache = new GUIStyle(estiloHeaderTexto);
        GUIStyle estilo = estiloTextoBatalhaCache;
        estilo.fontSize = Mathf.RoundToInt(tamanhoBase * OpcoesOrbit.FatorTexto);
        estilo.fontStyle = negrito ? FontStyle.Bold : FontStyle.Normal;
        estilo.alignment = TextAnchor.MiddleLeft;
        estilo.normal.textColor = cor;
        // RectOffset em cache: alocar dois por texto desenhado, a
        // cada OnGUI, era lixo constante no Xbox.
        estilo.padding = RectOffsetZero;
        estilo.margin = RectOffsetZero;
        estilo.clipping = TextClipping.Overflow;
        estilo.wordWrap = false;
        return estilo;
    }

    private static readonly GUIContent conteudoMedirTexto = new GUIContent();

    private static void EncolherFonteParaCaber(GUIStyle estilo, string texto,
        float larguraMax, int tamanhoMinimo)
    {
        conteudoMedirTexto.text = texto;
        while (estilo.fontSize > tamanhoMinimo &&
               estilo.CalcSize(conteudoMedirTexto).x > larguraMax)
            estilo.fontSize--;
    }

    private void DesenharCustoEnergia(Rect area, int custo, int tamanhoFonte)
    {
        Color corAnt = GUI.color;
        float iconeW = area.height * 0.62f;
        float iconeH = area.height * 0.82f;
        float textoW = 44f;
        float inicioX = area.center.x - (iconeW + 4f + textoW) * 0.5f;

        // Ícone de energia do kit novo; sem ele, o raio por código.
        Texture2D iconeEnergia = ObterIconeKit("Icone_Energia");
        if (iconeEnergia != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(inicioX,
                area.center.y - iconeH * 0.5f, iconeW, iconeH),
                iconeEnergia, ScaleMode.ScaleToFit, true);
        }
        else if (texRaioEnergia != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(inicioX,
                area.center.y - iconeH * 0.5f, iconeW, iconeH),
                texRaioEnergia, ScaleMode.StretchToFill, true);
        }

        GUIStyle estiloCusto = EstiloTextoBatalha(tamanhoFonte,
            new Color(1f, 0.85f, 0.25f));
        GUI.Label(new Rect(inicioX + iconeW + 4f, area.y, textoW, area.height),
            custo.ToString(CultureInfo.InvariantCulture), estiloCusto);
        GUI.color = corAnt;
    }

    // Card de tropa em pé, o mesmo em todo lugar: retrato no topo,
    // nome, custo de energia (raio + número) e tempo de criação
    // embaixo. Usado nas posições da esquadra (tela Livre) e na
    // gaveta "ESCOLHA O SOLDADO PARA A POSIÇÃO", iguais nos dois.
    private void DesenharCardTropaEmPe(Rect area, DadosTropaCatalogo tSlot,
        Color corFundo, Color corNome, string rotuloCanto,
        bool focado, bool dourado)
    {
        float k = area.height / 134f;

        GUI.color = corFundo;
        GUI.DrawTexture(area, texBranca);
        GUI.color = Color.white;

        Texture2D texTropa = ObterRetratoTropa(tSlot.id);
        Rect areaRetrato = new Rect(area.x + 8f * k, area.y + 8f * k,
            area.width - 16f * k, 62f * k);
        if (texTropa != null)
        {
            GUI.DrawTexture(areaRetrato, texTropa, ScaleMode.ScaleToFit);
        }
        else
        {
            Rect areaEmblema = new Rect(areaRetrato.center.x - 24f * k,
                areaRetrato.center.y - 22f * k, 48f * k, 44f * k);
            GUI.color = new Color(0.18f, 0.72f, 0.95f, 0.25f);
            GUI.DrawTexture(areaEmblema, texBranca);
            GUI.color = Color.white;
            DesenharBordaRetangulo(areaEmblema,
                new Color(0.25f, 0.85f, 1f, 0.65f), 1.5f);

            GUIStyle stSigla = new GUIStyle(estiloHeaderTexto);
            stSigla.fontSize = Mathf.Max(10, FonteTexto(18f * k));
            stSigla.normal.textColor = new Color(0.75f, 0.96f, 1f);
            string sigla = string.IsNullOrEmpty(tSlot.nomeCurto) ? "?"
                : tSlot.nomeCurto.Substring(0,
                    Mathf.Min(2, tSlot.nomeCurto.Length)).ToUpper();
            DesenharLabelCaber(areaRetrato, sigla, stSigla);
        }

        if (!string.IsNullOrEmpty(rotuloCanto))
        {
            GUIStyle stCanto = new GUIStyle(estiloHeaderTexto);
            stCanto.fontSize = Mathf.Max(9, FonteTexto(10f * k));
            stCanto.alignment = TextAnchor.MiddleLeft;
            stCanto.normal.textColor = new Color(0.65f, 0.88f, 1f);
            DesenharLabelCaber(new Rect(area.x + 6f * k, area.y + 3f * k,
                area.width - 10f * k, 15f * k), IdiomaOrbit.Traduzir(rotuloCanto), stCanto);
        }

        GUIStyle stNome = new GUIStyle(estiloHeaderTexto);
        stNome.fontSize = Mathf.Max(10, FonteTexto(13f * k));
        stNome.normal.textColor = corNome;
        DesenharLabelCaber(new Rect(area.x + 4f, area.y + 72f * k,
            area.width - 8f, 20f * k), IdiomaOrbit.Traduzir(tSlot.nomeCurto), stNome);

        GUI.color = new Color(0.25f, 0.85f, 1f, 0.35f);
        GUI.DrawTexture(new Rect(area.x + 10f * k, area.y + 94f * k,
            area.width - 20f * k, 1f), texBranca);
        GUI.color = Color.white;

        DesenharCustoEnergia(
            new Rect(area.x + 6f, area.y + 96f * k,
                area.width - 12f, 19f * k),
            tSlot.custoEnergiaPartida,
            Mathf.Max(10, Mathf.RoundToInt(13f * k)));

        GUIStyle stTempo = new GUIStyle(estiloHeaderTexto);
        stTempo.fontSize = Mathf.Max(9, FonteTexto(11f * k));
        stTempo.fontStyle = FontStyle.Normal;
        stTempo.normal.textColor = new Color(0.70f, 0.90f, 1f);
        string tempoCardEmPe = tSlot.tempoConstrucao.ToString("0.0",
            CultureInfo.InvariantCulture) + "s";
        DesenharTextoComIconeKit(
            new Rect(area.x + 4f, area.y + 115f * k,
                area.width - 8f, 17f * k),
            "Icone_Tempo", "Tempo: " + tempoCardEmPe,
            "Tempo: " + tempoCardEmPe, stTempo);

        DesenharBordaRetangulo(area, dourado ? Color.yellow
            : (focado ? new Color(0.25f, 0.92f, 1f, 0.95f)
                      : new Color(0.25f, 0.65f, 0.85f, 0.35f)), 1.5f);
        DesenharBordaFoco(area, focado, dourado);
    }

    // Borda + brilho do botão focado (controle/teclado) ou sob o mouse.
    // É o ponto central: todos os botões que chamam daqui ganham o
    // brilho sem mudar formato, posição nem opção nenhuma.
    private void DesenharBordaFoco(Rect area, bool focado, bool dourado = false)
    {
        if (!focado || texBranca == null) return;

        Color corAnterior = GUI.color;
        bool reduzir = OpcoesOrbit.reduzirClaroes;
        float pulso = reduzir
            ? 0.90f
            : 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 4.5f);
        Color corBase = dourado
            ? new Color(1f, 0.85f, 0.20f)
            : new Color(0.25f, 0.95f, 1f);
        Color corBorda = new Color(corBase.r, corBase.g, corBase.b, pulso);

        // Halo suave em volta (camadas que desvanecem). Qualidade baixa
        // usa menos camadas; reduzir clarões/alto contraste abaixa o halo
        // e mantém a borda bem visível.
        float forcaHalo = (reduzir ? 0.35f : 1f) * (OpcoesOrbit.altoContraste ? 0.45f : 1f);
        int camadasHalo = OpcoesOrbit.qualidadeGrafica <= 0 ? 1 : 3;
        for (int camada = camadasHalo; camada >= 1; camada--)
        {
            float margem = 4f + camada * 5f;
            float alphaHalo = 0.16f * pulso * forcaHalo / camada;
            DesenharBordaRetangulo(
                new Rect(area.x - margem, area.y - margem,
                    area.width + margem * 2f, area.height + margem * 2f),
                new Color(corBase.r, corBase.g, corBase.b, alphaHalo), 5f);
        }

        // Sem brilho desenhado por cima da área: ele lavava o texto do
        // botão no hover (nome borrado). O destaque fica só no halo e
        // na borda, fora do texto.

        Rect rBorda = new Rect(area.x - 4f, area.y - 4f, area.width + 8f, area.height + 8f);
        DesenharBordaRetangulo(rBorda, corBorda, OpcoesOrbit.altoContraste ? 4f : 3f);

        // Cantoneiras de destaque sci-fi nos 4 cantos
        GUI.color = dourado ? new Color(1f, 0.95f, 0.55f, 1f) : new Color(0.65f, 1f, 1f, 1f);
        float canto = Mathf.Min(14f, area.width * 0.25f);
        float esp = 4f;
        GUI.DrawTexture(new Rect(rBorda.x, rBorda.y, canto, esp), texBranca);
        GUI.DrawTexture(new Rect(rBorda.x, rBorda.y, esp, canto), texBranca);
        GUI.DrawTexture(new Rect(rBorda.x + rBorda.width - canto, rBorda.y, canto, esp), texBranca);
        GUI.DrawTexture(new Rect(rBorda.x + rBorda.width - esp, rBorda.y, esp, canto), texBranca);
        GUI.DrawTexture(new Rect(rBorda.x, rBorda.y + rBorda.height - esp, canto, esp), texBranca);
        GUI.DrawTexture(new Rect(rBorda.x, rBorda.y + rBorda.height - canto, esp, canto), texBranca);
        GUI.DrawTexture(new Rect(rBorda.x + rBorda.width - canto, rBorda.y + rBorda.height - esp, canto, esp), texBranca);
        GUI.DrawTexture(new Rect(rBorda.x + rBorda.width - esp, rBorda.y + rBorda.height - canto, esp, canto), texBranca);

        GUI.color = corAnterior;
    }

    private void DesenharBrilhosHangar(float w, float h)
    {
        if (posicoesBrilho == null || texBrilhoCircular == null) return;

        Color corAnterior = GUI.color;
        bool reduzir = OpcoesOrbit.reduzirClaroes;
        float fatorAlpha = (reduzir ? 0.35f : 1f) * (OpcoesOrbit.altoContraste ? 0.45f : 1f);
        float t = Time.unscaledTime;

        // Dois halos de "nebulosa" passeando bem devagar atrás dos
        // painéis: ciano (céu/lua) e verde-petróleo (planície/pântano),
        // combinando com os biomas dos mapas sem cobrir a arte.
        float pulsoHolograma = reduzir ? 0.16f : 0.14f + 0.08f * Mathf.Sin(t * 1.6f);
        GUI.color = new Color(0.25f, 0.92f, 1f, pulsoHolograma * fatorAlpha);
        GUI.DrawTexture(new Rect(
            w * (0.56f + 0.03f * Mathf.Sin(t * 0.11f)),
            h * (0.40f + 0.02f * Mathf.Cos(t * 0.09f)),
            w * 0.30f, h * 0.38f), texBrilhoCircular);

        GUI.color = new Color(0.20f, 0.85f, 0.55f, pulsoHolograma * 0.7f * fatorAlpha);
        GUI.DrawTexture(new Rect(
            w * (0.04f + 0.02f * Mathf.Cos(t * 0.08f)),
            h * (0.58f + 0.02f * Mathf.Sin(t * 0.10f)),
            w * 0.26f, h * 0.34f), texBrilhoCircular);

        // Partículas leves flutuando (deriva lenta + cintilação suave).
        int qtd = OpcoesOrbit.qualidadeGrafica <= 0 ? QtdBrilhosLobby / 2
                : OpcoesOrbit.qualidadeGrafica == 1 ? (QtdBrilhosLobby * 3) / 4
                : QtdBrilhosLobby;
        for (int i = 0; i < qtd; i++)
        {
            float onda = (Mathf.Sin(t * velocidadesBrilho[i] * (reduzir ? 0.5f : 1f) + i * 1.37f) + 1f) * 0.5f;
            float alpha = Mathf.Pow(onda, 2.0f) * 0.70f * fatorAlpha;
            float tamanho = (i % 3 == 0) ? 18f : 11f;

            if (i % 4 == 0)
                GUI.color = new Color(1f, 0.75f, 0.25f, alpha * 0.8f);
            else
                GUI.color = new Color(0.35f, 0.95f, 1f, alpha);

            float derivaX = Mathf.Sin(t * 0.16f + i * 2.1f) * 14f;
            float derivaY = Mathf.Cos(t * 0.12f + i * 1.6f) * 10f;
            float px = posicoesBrilho[i].x * w - (tamanho * 0.5f) + derivaX;
            float py = posicoesBrilho[i].y * h - (tamanho * 0.5f) + derivaY;
            GUI.DrawTexture(new Rect(px, py, tamanho, tamanho), texBrilhoCircular);
        }

        GUI.color = corAnterior;
    }

    // Gradiente vertical em faixas (sem textura nova): topo -> base.
    private void DesenharGradienteVertical(Rect area, Color corTopo, Color corBase, int faixas)
    {
        if (texBranca == null || faixas <= 0) return;
        Color corAnterior = GUI.color;
        float alturaFaixa = area.height / faixas;
        for (int i = 0; i < faixas; i++)
        {
            float fracao = faixas == 1 ? 0f : (float)i / (faixas - 1);
            GUI.color = Color.Lerp(corTopo, corBase, fracao);
            // +1 de altura evita fresta entre faixas.
            GUI.DrawTexture(new Rect(area.x, area.y + i * alturaFaixa,
                area.width, alturaFaixa + 1f), texBranca);
        }
        GUI.color = corAnterior;
    }

    // Véu animado sobre a arte de fundo dos menus: escurece um pouco as
    // bordas (leitura dos botões) e traz um respiro de luz azul-petróleo
    // bem lento. Intensidade baixa para nunca apagar a arte dele.
    private void DesenharVeuAnimadoMenus(float w, float h, float intensidade)
    {
        if (texBranca == null) return;
        bool reduzir = OpcoesOrbit.reduzirClaroes;
        float respiro = reduzir ? 0.85f : 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 0.45f);
        float forca = intensidade * respiro * (OpcoesOrbit.altoContraste ? 1.35f : 1f);

        DesenharGradienteVertical(new Rect(0f, 0f, w, h),
            new Color(0.02f, 0.05f, 0.11f, 0.34f * forca),
            new Color(0.02f, 0.10f, 0.10f, 0.42f * forca),
            OpcoesOrbit.qualidadeGrafica <= 0 ? 10 : 20);
    }

    // Botão do lobby: TODOS do mesmo jeito, inclusive o JOGAR.
    // Vale o botão antigo do kit de sempre, sem nenhum fundo
    // pintado por cima/misturado: PNG sem texto de
    // Todo botão do jogo passa por aqui: ao clicar (mouse/toque), toca o
    // mesmo som de clique das configurações (Som.Clique). Antes só as
    // configurações e a navegação por controle faziam som; o clique do
    // mouse nos botões era mudo. O volume/mudo das opções já é respeitado
    // dentro de SonsOrbit.Tocar, e a trava de repetição dele evita som
    // dobrado quando o clique também dispara outro som (ex.: opções).
    private bool BotaoComSom(Rect area, GUIContent conteudo, GUIStyle estilo)
    {
        bool clicou = GUI.Button(area, conteudo, estilo);
        if (clicou) SonsOrbit.Tocar(SonsOrbit.Som.Clique, 0.6f);
        return clicou;
    }

    private bool BotaoComSom(Rect area, string texto, GUIStyle estilo)
    {
        bool clicou = GUI.Button(area, IdiomaOrbit.Traduzir(texto), estilo);
        if (clicou) SonsOrbit.Tocar(SonsOrbit.Som.Clique, 0.6f);
        return clicou;
    }

    private bool BotaoComSom(Rect area, string texto)
    {
        bool clicou = GUI.Button(area, IdiomaOrbit.Traduzir(texto));
        if (clicou) SonsOrbit.Tocar(SonsOrbit.Som.Clique, 0.6f);
        return clicou;
    }

    private bool DesenharBotaoCustomizado(Rect area, Texture2D textura, string texto, bool focado, int indiceFocoModo)
    {
        texto = IdiomaOrbit.Traduzir(texto); // idioma
        bool hover = !ultimoFoiControle
            && area.Contains(Event.current.mousePosition);
        if (hover && MouseMexeu() && indiceFocoModo >= 0)
            focoEscolherModo = indiceFocoModo;

        bool clicou = BotaoComSom(area, GUIContent.none, GUIStyle.none);

        Color corAnt = GUI.color;
        if (textura != null)
        {
            GUI.color = (hover || focado) ? new Color(1.18f, 1.18f, 1.18f, 1f) : Color.white;
            GUI.DrawTexture(area, textura, ScaleMode.StretchToFill);
            GUI.color = Color.white;
        }
        else
        {
            GUI.color = (hover || focado) ? new Color(0.14f, 0.26f, 0.38f, 0.95f) : new Color(0.08f, 0.14f, 0.22f, 0.90f);
            GUI.DrawTexture(area, texBranca);
            // Moldura ciano discreta fora do foco; forte só no
            // foco/hover (antes era forte permanente em todo botão).
            DesenharBordaRetangulo(area, new Color(0.20f, 0.85f, 1f,
                (hover || focado) ? 0.95f : 0.45f), 2f);
            GUI.color = Color.white;
        }

        // Borda de foco antes do texto: nada é desenhado por cima da
        // letra (era o que borrava o nome no hover).
        DesenharBordaFoco(area, focado || hover);

        // Botões do kit (Botao_*.png) têm ícone à esquerda: o texto
        // centra só na área à direita dele, igual ao lobby.
        bool comIconeKit = textura != null &&
            textura.name != null && textura.name.StartsWith("Botao_");
        Rect areaTextoBtn = comIconeKit
            ? new Rect(area.x + area.width * 0.22f, area.y,
                area.width * 0.75f, area.height)
            : area;

        GUIStyle estiloTxtBtn = new GUIStyle();
        estiloTxtBtn.font = estiloHeaderTexto.font;
        estiloTxtBtn.fontSize = Mathf.RoundToInt(14f * OpcoesOrbit.FatorTexto);
        estiloTxtBtn.fontStyle = FontStyle.Bold;
        estiloTxtBtn.alignment = TextAnchor.MiddleCenter;
        while (estiloTxtBtn.fontSize > 10 &&
               estiloTxtBtn.CalcSize(new GUIContent(texto)).x > areaTextoBtn.width - 8f)
            estiloTxtBtn.fontSize--;

        estiloTxtBtn.normal.textColor = (hover || focado) ? new Color(0.85f, 1f, 1f) : Color.white;
        GUI.Label(areaTextoBtn, texto, estiloTxtBtn);
        GUI.color = corAnt;
        return clicou;
    }

    // Retângulo centrado na área com a proporção da textura
    // (ScaleToFit manual): imagem pintada nunca achata.
    private Rect RectProporcional(Rect area, Texture2D tex)
    {
        float escala = Mathf.Min(area.width / tex.width,
            area.height / tex.height);
        float w = tex.width * escala;
        float h = tex.height * escala;
        return new Rect(area.x + (area.width - w) / 2f,
            area.y + (area.height - h) / 2f, w, h);
    }

    // Botão VOLTAR desenhado (BotaoVoltar_Normal/Focado, peça
    // pintada 960x256): placa escura ciano com círculo vermelho
    // vazio à esquerda; o código escreve B (controle) ou ESC
    // (PC) dentro do círculo e VOLTAR na placa, trocando pelo
    // último dispositivo. Sem os PNGs, cai no botão de sempre.
    private bool DesenharBotaoVoltarDesenhado(Rect area, bool focado,
        int indiceFocoModo)
    {
        bool hover = !ultimoFoiControle
            && area.Contains(Event.current.mousePosition);
        // Escrita já pintada na imagem (B no controle, ESC no PC):
        // só desenha a peça certa, sem texto por cima e sem achatar.
        string nomePintado = ultimoFoiControle
            ? "BotaoVoltarB" : "BotaoVoltarESC";
        Texture2D texPintado = (hover || focado)
            ? (ObterBotaoDesenhado(nomePintado + "_Focado") ??
               ObterBotaoDesenhado(nomePintado + "_Normal"))
            : ObterBotaoDesenhado(nomePintado + "_Normal");
        // Em English a peca pintada (VOLTAR na arte) nao serve:
        // cai no desenho por codigo, que escreve BACK.
        if (texPintado != null && !IdiomaOrbit.EhIngles)
        {
            if (hover && MouseMexeu() && indiceFocoModo >= 0)
                focoEscolherModo = indiceFocoModo;
            bool clicouPintado = BotaoComSom(area, GUIContent.none,
                GUIStyle.none);
            Color corAntPintado = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(RectProporcional(area, texPintado),
                texPintado, ScaleMode.StretchToFill, true);
            GUI.color = corAntPintado;
            return clicouPintado;
        }
        Texture2D texVoltar = (hover || focado)
            ? (ObterBotaoDesenhado("BotaoVoltar_Focado") ??
               ObterBotaoDesenhado("BotaoVoltar_Normal"))
            : ObterBotaoDesenhado("BotaoVoltar_Normal");
        if (texVoltar == null)
            return DesenharBotaoCustomizado(area, TexturaBotaoVoltar(),
                Btn("[B] VOLTAR", "[ESC] VOLTAR"), focado, indiceFocoModo);

        if (hover && MouseMexeu() && indiceFocoModo >= 0)
            focoEscolherModo = indiceFocoModo;
        bool clicou = BotaoComSom(area, GUIContent.none, GUIStyle.none);

        Color corAnt = GUI.color;
        GUI.color = Color.white;
        GUI.DrawTexture(RectProporcional(area, texVoltar), texVoltar, ScaleMode.StretchToFill, true);

        // Letra dentro do círculo vermelho (centro a ~14,2% da
        // largura da peça; ESC menor para caber).
        GUIStyle estiloCirculo = new GUIStyle();
        estiloCirculo.font = estiloHeaderTexto.font;
        estiloCirculo.fontStyle = FontStyle.Bold;
        estiloCirculo.alignment = TextAnchor.MiddleCenter;
        estiloCirculo.fontSize = Mathf.RoundToInt(
            area.height * (ultimoFoiControle ? 0.42f : 0.28f)
            * OpcoesOrbit.FatorTexto);
        estiloCirculo.normal.textColor = Color.white;
        Rect areaCirculo = new Rect(area.x, area.y,
            area.width * 0.284f, area.height);
        GUI.Label(areaCirculo, Btn("B", "ESC"), estiloCirculo);

        // VOLTAR centrado na placa, à direita do círculo.
        GUIStyle estiloVoltar = new GUIStyle();
        estiloVoltar.font = estiloHeaderTexto.font;
        estiloVoltar.fontStyle = FontStyle.Bold;
        estiloVoltar.alignment = TextAnchor.MiddleCenter;
        estiloVoltar.fontSize = Mathf.RoundToInt(
            17f * OpcoesOrbit.FatorTexto);
        Rect areaTextoVoltar = new Rect(area.x + area.width * 0.28f,
            area.y, area.width * 0.68f, area.height);
        estiloVoltar.normal.textColor = (hover || focado)
            ? new Color(0.85f, 1f, 1f) : Color.white;
        GUI.Label(areaTextoVoltar, IdiomaOrbit.Traduzir("VOLTAR"), estiloVoltar);
        GUI.color = corAnt;
        return clicou;
    }

    // Botão SELECIONAR desenhado (BotaoSelecionar_Normal/Focado,
    // peça pintada 960x256): placa escura ciano com círculo verde
    // vazio à esquerda; o código escreve A (controle) ou Enter
    // (PC) dentro do círculo e SELECIONAR na placa, trocando pelo
    // último dispositivo. Só desenho: o clique é do card inteiro.
    // Devolve false sem os PNGs, para o chamador usar o fallback.
    private bool DesenharBotaoSelecionarDesenhado(Rect area, bool focado)
    {
        // Escrita já pintada na imagem (A no controle, Enter no
        // PC): só desenha a peça certa, sem texto por cima e sem
        // achatar. Só desenho: o clique é do card inteiro.
        string nomePintado = ultimoFoiControle
            ? "BotaoSelecionarA" : "BotaoSelecionarEnter";
        Texture2D texPintado = focado
            ? (ObterBotaoDesenhado(nomePintado + "_Focado") ??
               ObterBotaoDesenhado(nomePintado + "_Normal"))
            : ObterBotaoDesenhado(nomePintado + "_Normal");
        // Idem SELECIONAR pintado: em English, codigo escreve SELECT.
        if (texPintado != null && !IdiomaOrbit.EhIngles)
        {
            Color corAntPintado = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(RectProporcional(area, texPintado),
                texPintado, ScaleMode.StretchToFill, true);
            GUI.color = corAntPintado;
            return true;
        }
        Texture2D texSel = focado
            ? (ObterBotaoDesenhado("BotaoSelecionar_Focado") ??
               ObterBotaoDesenhado("BotaoSelecionar_Normal"))
            : ObterBotaoDesenhado("BotaoSelecionar_Normal");
        if (texSel == null) return false;

        Color corAnt = GUI.color;
        GUI.color = Color.white;
        GUI.DrawTexture(RectProporcional(area, texSel), texSel, ScaleMode.StretchToFill, true);

        // Letra dentro do círculo verde (centro a ~13,8% da
        // largura da peça; Enter menor para caber).
        GUIStyle estiloCirculo = new GUIStyle();
        estiloCirculo.font = estiloHeaderTexto.font;
        estiloCirculo.fontStyle = FontStyle.Bold;
        estiloCirculo.alignment = TextAnchor.MiddleCenter;
        estiloCirculo.fontSize = Mathf.RoundToInt(
            area.height * (ultimoFoiControle ? 0.42f : 0.26f)
            * OpcoesOrbit.FatorTexto);
        estiloCirculo.normal.textColor = Color.white;
        Rect areaCirculo = new Rect(area.x, area.y,
            area.width * 0.276f, area.height);
        GUI.Label(areaCirculo, Btn("A", "Enter"), estiloCirculo);

        // SELECIONAR centrado na placa, à direita do círculo.
        GUIStyle estiloSel = new GUIStyle();
        estiloSel.font = estiloHeaderTexto.font;
        estiloSel.fontStyle = FontStyle.Bold;
        estiloSel.alignment = TextAnchor.MiddleCenter;
        estiloSel.fontSize = Mathf.RoundToInt(
            16f * OpcoesOrbit.FatorTexto);
        Rect areaTextoSel = new Rect(area.x + area.width * 0.28f,
            area.y, area.width * 0.68f, area.height);
        estiloSel.normal.textColor = focado
            ? new Color(0.85f, 1f, 1f) : Color.white;
        GUI.Label(areaTextoSel, IdiomaOrbit.Traduzir("SELECIONAR"), estiloSel);
        GUI.color = corAnt;
        return true;
    }

    // Cantoneiras em L nos 4 cantos: aproxima a moldura chanfrada
    // sci-fi da referencia usando so retangulos (codigo, nao pintura).
    private void DesenharCantoneiras(Rect r, Color cor, float comp, float esp)
    {
        Color ant = GUI.color;
        GUI.color = cor;
        GUI.DrawTexture(new Rect(r.x, r.y, comp, esp), texBranca);
        GUI.DrawTexture(new Rect(r.x, r.y, esp, comp), texBranca);
        GUI.DrawTexture(new Rect(r.xMax - comp, r.y, comp, esp), texBranca);
        GUI.DrawTexture(new Rect(r.xMax - esp, r.y, esp, comp), texBranca);
        GUI.DrawTexture(new Rect(r.x, r.yMax - esp, comp, esp), texBranca);
        GUI.DrawTexture(new Rect(r.x, r.yMax - comp, esp, comp), texBranca);
        GUI.DrawTexture(new Rect(r.xMax - comp, r.yMax - esp, comp, esp), texBranca);
        GUI.DrawTexture(new Rect(r.xMax - esp, r.yMax - comp, esp, comp), texBranca);
        GUI.color = ant;
    }

    private bool DesenharCardModoVertical(Rect area, int indiceModo, string tituloModo, string subtitulo, string descricao, int dificuldade, Texture2D imgFundoCard)
    {
        tituloModo = IdiomaOrbit.Traduzir(tituloModo); // idioma
        subtitulo = IdiomaOrbit.Traduzir(subtitulo);
        descricao = IdiomaOrbit.Traduzir(descricao);
        bool hover = area.Contains(Event.current.mousePosition);
        if (hover && MouseMexeu())
            focoEscolherModo = indiceModo;

        bool selecionado = (focoEscolherModo == indiceModo);
        bool destaque = selecionado || hover;

        // Card focado cresce um pouco, como o destacado da referencia.
        Rect r = selecionado
            ? new Rect(area.x - 5f, area.y - 7f, area.width + 10f, area.height + 12f)
            : area;

        bool clicouCard = BotaoComSom(r, GUIContent.none, GUIStyle.none);

        Color corAnt = GUI.color;
        Color corDestaque = new Color(0.30f, 0.92f, 1f);

        // 1. Vidro escuro do card (referencia), um pouco mais claro
        // no foco; alto contraste escurece mais para ler o texto.
        GUI.color = OpcoesOrbit.altoContraste
            ? new Color(0.02f, 0.05f, 0.09f, 0.98f)
            : (destaque
                ? new Color(0.05f, 0.13f, 0.22f, 0.96f)
                : new Color(0.03f, 0.08f, 0.15f, 0.94f));
        GUI.DrawTexture(r, texBranca);

        // 2. Arte do modo no topo do card, com moldura propria.
        Rect arte = new Rect(r.x + 14f, r.y + 14f, r.width - 28f, r.height * 0.40f);
        if (imgFundoCard != null)
        {
            GUI.color = destaque ? Color.white : new Color(0.88f, 0.92f, 0.97f, 0.96f);
            GUI.DrawTexture(arte, imgFundoCard, ScaleMode.ScaleAndCrop);
        }
        else
        {
            GUI.color = new Color(0.08f, 0.20f, 0.32f, 0.90f);
            GUI.DrawTexture(arte, texBranca);
            if (texBrilhoCircular != null)
            {
                float pulsoOrb = OpcoesOrbit.reduzirClaroes
                    ? 0.30f
                    : 0.30f + 0.14f * Mathf.Sin(Time.unscaledTime * 2.5f + indiceModo);
                float ladoOrb = Mathf.Min(arte.width, arte.height) * 0.8f;
                GUI.color = new Color(corDestaque.r, corDestaque.g, corDestaque.b, pulsoOrb);
                GUI.DrawTexture(new Rect(arte.center.x - ladoOrb * 0.5f,
                    arte.center.y - ladoOrb * 0.5f, ladoOrb, ladoOrb), texBrilhoCircular);
            }
        }
        GUI.color = Color.white;
        DesenharBordaRetangulo(arte,
            new Color(corDestaque.r, corDestaque.g, corDestaque.b, destaque ? 0.85f : 0.40f), 1.5f);

        float textoY = arte.yMax + 10f;

        // 3. Nome grande do modo em ciano, como na referencia.
        GUIStyle estiloTituloCard = new GUIStyle(estiloPainelTransparente);
        estiloTituloCard.fontSize = Mathf.RoundToInt(30f * OpcoesOrbit.FatorTexto);
        estiloTituloCard.alignment = TextAnchor.MiddleCenter;
        estiloTituloCard.normal.textColor = destaque
            ? new Color(0.55f, 0.97f, 1f)
            : new Color(0.35f, 0.88f, 1f);
        DesenharLabelCaber(new Rect(r.x + 10f, textoY, r.width - 20f, 40f), tituloModo, estiloTituloCard);

        // 4. Subtitulo em caixa alta.
        GUIStyle estiloSub = new GUIStyle(estiloHeaderTexto);
        estiloSub.fontSize = Mathf.RoundToInt(15f * OpcoesOrbit.FatorTexto);
        estiloSub.alignment = TextAnchor.MiddleCenter;
        estiloSub.normal.textColor = Color.white;
        DesenharLabelCaber(new Rect(r.x + 12f, textoY + 42f, r.width - 24f, 24f), subtitulo, estiloSub);

        // 5. Descricao curta.
        GUIStyle estiloDesc = new GUIStyle(estiloHeaderTexto);
        estiloDesc.fontSize = Mathf.RoundToInt(13.5f * OpcoesOrbit.FatorTexto);
        estiloDesc.fontStyle = FontStyle.Normal;
        estiloDesc.alignment = TextAnchor.UpperCenter;
        estiloDesc.wordWrap = true;
        estiloDesc.normal.textColor = new Color(0.90f, 0.95f, 1f);
        DesenharLabelCaber(new Rect(r.x + 24f, textoY + 70f, r.width - 48f, 62f), descricao, estiloDesc);

        // 6. Dificuldade com estrelas (cheias douradas, vazias apagadas).
        string estrelas = "";
        for (int e = 0; e < 5; e++)
            estrelas += e < dificuldade
                ? "<color=#FFC93C>★</color>"
                : "<color=#5A6B7D>☆</color>";
        GUIStyle estiloDif = new GUIStyle(estiloHeaderTexto);
        estiloDif.fontSize = Mathf.RoundToInt(15f * OpcoesOrbit.FatorTexto);
        estiloDif.fontStyle = FontStyle.Normal;
        estiloDif.alignment = TextAnchor.MiddleCenter;
        estiloDif.richText = true;
        estiloDif.normal.textColor = new Color(0.92f, 0.96f, 1f);
        DesenharLabelCaber(new Rect(r.x + 12f, r.yMax - 122f, r.width - 24f, 28f),
            IdiomaOrbit.Traduzir("Dificuldade:  ") + estrelas, estiloDif);

        // 7. Botao SELECIONAR dentro do card, com o prompt na frente
        // ([A] no controle, [Enter] no teclado) — nada de dica solta.
        Rect rodape = new Rect(r.x + 25f, r.yMax - 84f, r.width - 50f, 72f);
        if (!DesenharBotaoSelecionarDesenhado(rodape, destaque))
        {
        GUI.color = destaque
            ? new Color(0.10f, 0.34f, 0.48f, 0.97f)
            : new Color(0.05f, 0.14f, 0.24f, 0.95f);
        GUI.DrawTexture(rodape, texBranca);
        GUI.color = Color.white;
        DesenharBordaRetangulo(rodape,
            new Color(corDestaque.r, corDestaque.g, corDestaque.b, destaque ? 1f : 0.55f),
            destaque ? 2.5f : 1.5f);
        DesenharCantoneiras(rodape,
            new Color(corDestaque.r, corDestaque.g, corDestaque.b, destaque ? 1f : 0.6f), 14f, 2.5f);

        GUIStyle estiloRodape = new GUIStyle(estiloHeaderTexto);
        estiloRodape.fontSize = Mathf.RoundToInt(16f * OpcoesOrbit.FatorTexto);
        estiloRodape.alignment = TextAnchor.MiddleCenter;
        estiloRodape.normal.textColor = destaque ? Color.white : new Color(0.85f, 0.93f, 1f);
        DesenharLabelCaber(rodape, IdiomaOrbit.Traduzir(Btn("[A] SELECIONAR", "[Enter] SELECIONAR")), estiloRodape);
        }

        // 8. Moldura do card: ciano forte no focado (com halo),
        // discreta nos outros; cantoneiras chanfradas por cima.
        DesenharBordaRetangulo(r,
            new Color(corDestaque.r, corDestaque.g, corDestaque.b,
                destaque ? 1f : 0.38f), destaque ? 3f : 1.5f);
        DesenharCantoneiras(r,
            new Color(corDestaque.r, corDestaque.g, corDestaque.b, destaque ? 1f : 0.55f),
            26f, destaque ? 3.5f : 2.5f);
        DesenharBordaFoco(r, destaque);

        GUI.color = corAnt;
        return clicouCard;
    }

    private void DesenharPainelVidroEscuro(Rect area, Color corDestaque)
    {
        Color corAnt = GUI.color;
        // Vidro escuro do padrão desenhado (auditoria de layout
        // 17/12: era vidro claro azulado e lavava o texto branco;
        // alto contraste escurece um pouco mais).
        GUI.color = OpcoesOrbit.altoContraste
            ? new Color(0.02f, 0.05f, 0.09f, 0.98f)
            : new Color(0.04f, 0.10f, 0.18f, 0.94f);
        GUI.DrawTexture(area, texBranca);

        // Barra superior discreta na cor de destaque da tela
        GUI.color = new Color(corDestaque.r, corDestaque.g, corDestaque.b, 0.55f);
        GUI.DrawTexture(new Rect(area.x, area.y, area.width, 3f), texBranca);

        // Alto contraste: borda do painel bem mais presente (só
        // escurecer o vidro de 0,94 para 0,98 quase não se via,
        // inclusive na própria tela de Opções ao ligar a opção).
        DesenharBordaRetangulo(area,
            new Color(0.30f, 0.85f, 1f,
                OpcoesOrbit.altoContraste ? 0.90f : 0.45f),
            OpcoesOrbit.altoContraste ? 2.5f : 1.5f);
        GUI.color = corAnt;
    }

    // Arte pintada do cenario de cada bioma (kit novo em
    // Modelos3D/Cenarios/Cenario_<Bioma>.png); sem o arquivo usa a
    // imagem de mapa da cena, se houver, e senao o desenho por codigo.
    private Texture2D ObterCenarioBioma(int indice)
    {
        string[] nomes = { "Planicie", "Deserto", "BaseLunar",
            "Pantano", "Cratera" };
        int i = Mathf.Clamp(indice, 0, 4);
        Texture2D arte = ObterImagemResources(
            "Modelos3D/Cenarios/Cenario_" + nomes[i]);
        if (arte != null) return arte;
        if (imagensMapasBatalhaLivre != null &&
            i < imagensMapasBatalhaLivre.Length)
            return imagensMapasBatalhaLivre[i];
        return null;
    }

    // Placa desenhada dos modos (CardModo/CardFase do kit); sem o PNG
    // cai no vidro escuro por codigo. Foco/hover acende, sem dourado
    // permanente.
    private void DesenharPlacaModo(Rect area, bool focada, bool fase = false)
    {
        string baseNome = fase ? "CardFase" : "CardModo";
        Texture2D placa = focada
            ? (ObterBotaoDesenhado(baseNome + "_Focado") ??
               ObterBotaoDesenhado(baseNome + "_Normal"))
            : ObterBotaoDesenhado(baseNome + "_Normal");
        Color corAnt = GUI.color;
        if (placa != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(area, placa, ScaleMode.StretchToFill, true);
        }
        else
        {
            GUI.color = focada
                ? new Color(0.10f, 0.30f, 0.44f, 0.96f)
                : new Color(0.05f, 0.14f, 0.24f, 0.92f);
            GUI.DrawTexture(area, texBranca);
            GUI.color = Color.white;
            DesenharBordaRetangulo(area,
                new Color(0.30f, 0.85f, 1f, focada ? 0.85f : 0.35f), 1.4f);
        }
        GUI.color = corAnt;
    }

    // Peca desenhada do kit (dificuldade/recompensa); false sem PNG.
    private bool DesenharPecaKit(string nome, Rect area)
    {
        Texture2D peca = ObterBotaoDesenhado(nome);
        if (peca == null) return false;
        Color corAnt = GUI.color;
        GUI.color = Color.white;
        GUI.DrawTexture(area, peca, ScaleMode.StretchToFill, true);
        GUI.color = corAnt;
        return true;
    }


    // Botao X de fechar desenhado (peca do kit); fallback antigo.
    private bool DesenharBotaoFecharX(Rect area)
    {
        bool hover = area.Contains(Event.current.mousePosition);
        Texture2D peca = ObterBotaoDesenhado(hover ? "BotaoFechar_Focado" : "BotaoFechar_Normal");
        if (peca == null)
            return DesenharBotaoCustomizado(area, null, "X", hover, -1);
        bool clicou = BotaoComSom(area, GUIContent.none, GUIStyle.none);
        Color corAnt = GUI.color;
        GUI.color = Color.white;
        GUI.DrawTexture(area, peca, ScaleMode.ScaleToFit, true);
        GUI.color = corAnt;
        return clicou;
    }

    // Barra de titulo das telas de modo (layout das referencias):
    // titulo a esquerda, guia de controles a direita, X pra voltar.
    // Devolve true se clicou no X.
    private bool DesenharTituloModo(float w, string titulo)
    {
        float margem = Mathf.Clamp(w * 0.016f, 14f, 28f);
        // Placa desenhada centrada no topo (referencia): titulo no
        // meio, X separado a direita, sem barra de informacao.
        float largPlaca = Mathf.Clamp(w * 0.58f, 460f, 860f);
        Rect barra = new Rect((w - largPlaca) / 2f, 10f, largPlaca, 50f);
        Texture2D placaTit = ObterBotaoDesenhado("PlacaTituloModo");
        if (placaTit != null)
        {
            Color corAntTit = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(barra, placaTit, ScaleMode.StretchToFill, true);
            GUI.color = corAntTit;
        }
        else DesenharPlacaModo(barra, false);
        GUIStyle stTit = new GUIStyle(estiloHeaderTexto);
        stTit.fontSize = FonteTexto(21f);
        stTit.alignment = TextAnchor.MiddleCenter;
        stTit.normal.textColor = new Color(0.70f, 0.97f, 1f);
        AjustarFonteParaCaber(stTit, titulo, barra.width - 150f, 13);
        DesenharLabelCaber(barra, IdiomaOrbit.Traduzir(titulo), stTit);
        Rect btnX = new Rect(w - margem - 44f, 11f, 44f, 44f);
        return DesenharBotaoFecharX(btnX);
    }

    private void DesenharPreviewCentralBatalhaLivre(Rect area, PerfilManager perfil, string nomeMapa, string nomeDif, Color corDif)
    {
        Color corAnt = GUI.color;

        // 1. Base escura do visor central
        GUI.color = new Color(0.03f, 0.06f, 0.10f, 0.94f);
        GUI.DrawTexture(area, texBranca);

        // 2. Plano de fundo dinâmico do Mapa selecionado
        Texture2D texMapa = ObterCenarioBioma(mapaLivreSelecionado);

        if (texMapa != null)
        {
            GUI.color = new Color(1.12f, 1.12f, 1.12f, 1f);
            GUI.DrawTexture(new Rect(area.x + 3f, area.y + 3f, area.width - 6f, area.height - 6f), texMapa, ScaleMode.ScaleAndCrop);
        }
        else
        {
            Color[] coresBioma =
            {
            new Color(0.15f, 0.45f, 0.28f), // Planície
            new Color(0.55f, 0.36f, 0.16f), // Deserto
            new Color(0.22f, 0.32f, 0.50f), // Base Lunar
            new Color(0.24f, 0.42f, 0.22f), // Pântano
            new Color(0.45f, 0.20f, 0.18f)  // Cratera
        };
            Color cb = coresBioma[Mathf.Clamp(mapaLivreSelecionado, 0, coresBioma.Length - 1)];
            GUI.color = new Color(cb.r, cb.g, cb.b, 0.55f);
            GUI.DrawTexture(new Rect(area.x + 4f, area.y + 4f, area.width - 8f, area.height - 8f), texBranca);
        }

        // Veu claro leve (fundo mais claro, pedido do Edlu): so
        // clareia a arte, sem escurecer o cenario.
        GUI.color = new Color(0.85f, 0.95f, 1f, 0.10f);
        GUI.DrawTexture(area, texBranca);

        // 3. Aura holográfica e Modelo 3D / Sprite do Personagem + Skin no centro
        float cx = area.x + area.width * 0.50f;
        float cy = area.y + area.height * 0.52f;

        DadosLider liderEq = perfil.ObterLiderEquipado();
        DadosSkin skinEq = perfil.ObterSkinEquipada();

        if (texBrilhoCircular != null)
        {
            float pulso = 0.45f + 0.15f * Mathf.Sin(Time.unscaledTime * 3f);
            GUI.color = new Color(corDif.r, corDif.g, corDif.b, pulso);
            float raioAura = Mathf.Min(area.width, area.height) * 0.34f;
            GUI.DrawTexture(new Rect(cx - raioAura, cy - raioAura, raioAura * 2f, raioAura * 2f), texBrilhoCircular);
        }

        // Sem barra/plataforma sob a nave (parecia barra de vida
        // verde; Edlu pediu para tirar em 19/12).

        Texture texModelo3D = ObterTexturaVitrine3D();
        Texture2D texPersonagem = ObterRetratoLider(liderEq.id);

        if (texModelo3D != null)
        {
            GUI.color = Color.white;
            float ladoNav = Mathf.Min(area.width * 0.52f, area.height * 0.66f);
            GUI.DrawTexture(new Rect(cx - ladoNav / 2f, cy - ladoNav * 0.55f, ladoNav, ladoNav), texModelo3D, ScaleMode.ScaleToFit, true);
        }
        else if (texPersonagem != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(cx - 72f, cy - 82f, 144f, 152f), texPersonagem, ScaleMode.ScaleToFit);
        }
        else
        {
            // Silhueta holográfica tingida com a cor da Skin equipada enquanto não houver modelo/sprite
            GUI.color = new Color(skinEq.corSkin.r, skinEq.corSkin.g, skinEq.corSkin.b, 0.85f);
            GUI.DrawTexture(new Rect(cx - 42f, cy - 58f, 84f, 118f), texBranca);
            GUI.color = Color.white;
            DesenharBordaRetangulo(new Rect(cx - 42f, cy - 58f, 84f, 118f), Color.white, 2f);
        }

        // 4. Faixa superior com nome do Mapa
        GUI.color = new Color(0.02f, 0.05f, 0.09f, 0.82f);
        GUI.DrawTexture(new Rect(area.x + 2f, area.y + 2f, area.width - 4f, 34f), texBranca);
        GUI.color = Color.white;

        GUIStyle stTopoMapa = new GUIStyle(estiloHeaderTexto);
        stTopoMapa.fontSize = FonteTexto(14f);
        stTopoMapa.normal.textColor = new Color(0.85f, 0.96f, 1f);
        DesenharLabelCaber(new Rect(area.x, area.y + 4f, area.width, 30f), IdiomaOrbit.Traduzir("CENÁRIO: " + nomeMapa.ToUpper()), stTopoMapa);

        // 5. Faixa inferior com Dificuldade e Recompensa em Moedas
        // (valor da fórmula única do GameManager, o mesmo pago
        // na vitória; a derrota paga a consolação menor).
        // Faixa trapezio desenhada centrada (referencia); sem o PNG
        // cai na faixa escura por codigo.
        float largFaixa = Mathf.Min(area.width * 0.82f, 760f);
        Rect rFaixa = new Rect(area.center.x - largFaixa / 2f,
            area.yMax - 44f, largFaixa, 42f);
        if (!DesenharPecaKit("FaixaCenarioModo", rFaixa))
        {
            GUI.color = new Color(0.02f, 0.05f, 0.09f, 0.86f);
            GUI.DrawTexture(new Rect(area.x + 2f, area.yMax - 40f, area.width - 4f, 38f), texBranca);
            GUI.color = Color.white;
        }

        // Grupo dificuldade + recompensa centrado na faixa (acima da
        // esquadra), medindo o texto real em vez de posicoes fixas.
        GUIStyle stRodapeMapa = new GUIStyle(estiloHeaderTexto);
        stRodapeMapa.fontSize = FonteTexto(14f);
        stRodapeMapa.alignment = TextAnchor.MiddleLeft;
        stRodapeMapa.normal.textColor = new Color(0.85f, 0.93f, 1f);
        GUIStyle stDifFaixa = new GUIStyle(stRodapeMapa);
        stDifFaixa.normal.textColor = corDif;
        GUIStyle stRecFaixa = new GUIStyle(stRodapeMapa);
        stRecFaixa.normal.textColor = new Color(1f, 0.82f, 0.30f);
        string txtDifRotulo = "DIFICULDADE: ";
        string txtDifNome = nomeDif.ToUpper();
        string txtRecFaixa = "•  VITÓRIA: +"
            + GameManager.RecompensaMoedasLivre(difLivreSelecionada)
            + " MOEDAS";
        conteudoMedirTexto.text = txtDifRotulo;
        float largRotulo = stRodapeMapa.CalcSize(conteudoMedirTexto).x;
        conteudoMedirTexto.text = txtDifNome;
        float largDif = stDifFaixa.CalcSize(conteudoMedirTexto).x;
        conteudoMedirTexto.text = txtRecFaixa;
        float largRec = stRecFaixa.CalcSize(conteudoMedirTexto).x;
        float largIconeRec = ObterIconeKit("Icone_Moeda") != null
            ? 20f : 0f;
        float largGrupo = largRotulo + largDif + 26f
            + largIconeRec + largRec;
        float xGrupo = rFaixa.center.x - largGrupo / 2f;
        float yFaixaTxt = rFaixa.y + 4f;
        DesenharLabelCaber(new Rect(xGrupo, yFaixaTxt, largRotulo + 2f, 34f),
            IdiomaOrbit.Traduzir(txtDifRotulo), stRodapeMapa);
        DesenharLabelCaber(new Rect(xGrupo + largRotulo, yFaixaTxt,
            largDif + 2f, 34f), IdiomaOrbit.Traduzir(txtDifNome), stDifFaixa);
        DesenharTextoComIconeKit(new Rect(
            xGrupo + largRotulo + largDif + 26f, yFaixaTxt,
            largIconeRec + largRec + 2f, 34f),
            "Icone_Moeda", txtRecFaixa, txtRecFaixa, stRecFaixa);

        // Moldura trabalhada: borda dupla + cantoneiras.
        DesenharBordaRetangulo(area, new Color(0.35f, 0.90f, 1f, 0.90f), 2.5f);
        DesenharBordaRetangulo(new Rect(area.x + 5f, area.y + 5f,
            area.width - 10f, area.height - 10f),
            new Color(0.35f, 0.90f, 1f, 0.35f), 1f);
        DesenharCantoneiras(area, new Color(0.55f, 0.96f, 1f, 0.95f), 26f, 3f);
        GUI.color = corAnt;
    }

    private void DesenharPreviewCentralSobrevivencia(Rect area, PerfilManager perfil, string nomeMapa, string descFrentes, Color corCerco)
    {
        Color corAnt = GUI.color;

        GUI.color = new Color(0.03f, 0.05f, 0.09f, 0.95f);
        GUI.DrawTexture(area, texBranca);

        Texture2D texMapa = ObterCenarioBioma(mapaSobSelecionado);

        if (texMapa != null)
        {
            GUI.color = new Color(1.12f, 1.12f, 1.12f, 1f);
            GUI.DrawTexture(new Rect(area.x + 3f, area.y + 3f, area.width - 6f, area.height - 6f), texMapa, ScaleMode.ScaleAndCrop);
        }

        // Veu leve (cenario claro igual ao Modo Livre)
        GUI.color = new Color(1f, 1f, 1f, 0.10f);
        GUI.DrawTexture(area, texBranca);

        float cx = area.x + area.width * 0.5f;
        float cy = area.y + area.height * 0.48f;

        DadosLider liderEq = perfil.ObterLiderEquipado();
        DadosSkin skinEq = perfil.ObterSkinEquipada();

        if (texBrilhoCircular != null)
        {
            float pulso = 0.48f + 0.16f * Mathf.Sin(Time.unscaledTime * 3.5f);
            GUI.color = new Color(corCerco.r, corCerco.g, corCerco.b, pulso);
            float raioAura = Mathf.Min(area.width, area.height) * 0.34f;
            GUI.DrawTexture(new Rect(cx - raioAura, cy - raioAura, raioAura * 2f, raioAura * 2f), texBrilhoCircular);
        }

        // Sem barra sob a nave, igual ao Modo Livre.

        Texture texModelo3D = ObterTexturaVitrine3D();
        Texture2D texPersonagem = ObterRetratoLider(liderEq.id);

        if (texModelo3D != null)
        {
            GUI.color = Color.white;
            float ladoNav = Mathf.Min(area.width * 0.52f, area.height * 0.66f);
            GUI.DrawTexture(new Rect(cx - ladoNav / 2f, cy - ladoNav * 0.55f, ladoNav, ladoNav), texModelo3D, ScaleMode.ScaleToFit, true);
        }
        else if (texPersonagem != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(cx - 80f, cy - 92f, 160f, 168f), texPersonagem, ScaleMode.ScaleToFit);
        }
        else
        {
            GUI.color = new Color(skinEq.corSkin.r, skinEq.corSkin.g, skinEq.corSkin.b, 0.88f);
            GUI.DrawTexture(new Rect(cx - 46f, cy - 64f, 92f, 128f), texBranca);
            GUI.color = Color.white;
            DesenharBordaRetangulo(new Rect(cx - 46f, cy - 64f, 92f, 128f), Color.white, 2f);
        }

        // Faixa superior
        GUI.color = new Color(0.02f, 0.04f, 0.08f, 0.84f);
        GUI.DrawTexture(new Rect(area.x + 2f, area.y + 2f, area.width - 4f, 36f), texBranca);
        GUI.color = Color.white;

        GUIStyle stTopo = new GUIStyle(estiloHeaderTexto);
        stTopo.fontSize = FonteTexto(14f);
        stTopo.normal.textColor = new Color(1f, 0.85f, 0.75f);
        DesenharLabelCaber(new Rect(area.x, area.y + 4f, area.width, 32f), IdiomaOrbit.Traduzir("ARENA DE CERCO: " + nomeMapa.ToUpper()), stTopo);

        // Faixa inferior trapezio desenhada centrada, igual ao
        // Modo Livre; sem o PNG cai na faixa escura por codigo.
        float largFaixaSob = Mathf.Min(area.width * 0.82f, 760f);
        Rect rFaixaSob = new Rect(area.center.x - largFaixaSob / 2f,
            area.yMax - 44f, largFaixaSob, 42f);
        if (!DesenharPecaKit("FaixaCenarioModo", rFaixaSob))
        {
            GUI.color = new Color(0.02f, 0.04f, 0.08f, 0.88f);
            GUI.DrawTexture(new Rect(area.x + 2f, area.yMax - 40f, area.width - 4f, 38f), texBranca);
            GUI.color = Color.white;
        }
        GUIStyle stRodape = new GUIStyle(estiloHeaderTexto);
        stRodape.fontSize = FonteTexto(14f);
        stRodape.alignment = TextAnchor.MiddleLeft;
        stRodape.normal.textColor = corCerco;
        GUIStyle stOndas = new GUIStyle(stRodape);
        stOndas.normal.textColor = new Color(1f, 0.82f, 0.30f);
        string txtFrentes = descFrentes.ToUpper();
        // São 10 ondas com vitória no fim, não infinitas.
        int totalOndasPreview = GameManager.Instance != null
            ? GameManager.Instance.totalOndasSobrevivencia : 10;
        string txtOndas = "|   " + totalOndasPreview + " ONDAS";
        conteudoMedirTexto.text = txtFrentes;
        float largFrentes = stRodape.CalcSize(conteudoMedirTexto).x;
        conteudoMedirTexto.text = txtOndas;
        float largOndas = stOndas.CalcSize(conteudoMedirTexto).x;
        float xGrupoSob = rFaixaSob.center.x
            - (largFrentes + 26f + largOndas) / 2f;
        DesenharLabelCaber(new Rect(xGrupoSob, rFaixaSob.y + 4f,
            largFrentes + 2f, 34f), IdiomaOrbit.Traduzir(txtFrentes), stRodape);
        DesenharLabelCaber(new Rect(xGrupoSob + largFrentes + 26f,
            rFaixaSob.y + 4f, largOndas + 2f, 34f), IdiomaOrbit.Traduzir(txtOndas), stOndas);

        // Moldura trabalhada igual ao Modo Livre.
        DesenharBordaRetangulo(area, new Color(0.35f, 0.90f, 1f, 0.90f), 2.5f);
        DesenharBordaRetangulo(new Rect(area.x + 5f, area.y + 5f,
            area.width - 10f, area.height - 10f),
            new Color(0.35f, 0.90f, 1f, 0.35f), 1f);
        DesenharCantoneiras(area, new Color(0.55f, 0.96f, 1f, 0.95f), 26f, 3f);
        GUI.color = corAnt;
    }

    private MaterialPropertyBlock propBlockVitrine;

    // Textura da vitrine 3D (bolsa e prévias de modo). Quem aparece
    // flutuando no palco é a nave do jogo: o modelo de voo do
    // personagem equipado (Nave_<id>_<Nome>.fbx) ou a nave padrão,
    // nas cores dela mesma, igual à batalha. Sem modelo de nave na
    // pasta, volta a vitrine antiga da cena (modelosLideres3D,
    // tingida pela skin). Sem nada disso, devolve null e quem chamou
    // mostra o retrato do personagem.
    private Texture ObterTexturaVitrine3D()
    {
        if (texturaVitrine3D == null) return null;
        PerfilManager perfil = PerfilManager.Instance;
        if (perfil == null) return null;
        DadosLider liderEq = perfil.ObterLiderEquipado();
        GarantirModeloVitrineNave(liderEq.id);
        return TexturaVitrineComFallbackAntigo(
            liderEq.id, perfil.ObterSkinEquipada().corSkin);
    }

    // Textura da vitrine da loja: o modelo do item focado, já
    // plugado pelo Update (GarantirModeloVitrineLoja). Sem FBX,
    // personagem/skin caem na vitrine antiga da cena e soldado
    // devolve null (quem desenha mostra o retrato da tropa).
    private Texture ObterTexturaVitrineLoja(PerfilManager perfil)
    {
        if (texturaVitrine3D == null || perfil == null) return null;
        GarantirModeloVitrineLoja(perfil);
        if (vitrineModeloNave != null)
        {
            if (!vitrineModeloNave.activeSelf)
                vitrineModeloNave.SetActive(true);
            EsconderModelosAntigosVitrine();
            return texturaVitrine3D;
        }
        if (abaLoja == 1) return null;
        int liderAntigo;
        Color corAntiga;
        if (abaLoja == 0 && perfil.catalogoLideres.Count > 0)
        {
            int idx = Mathf.Clamp(focoGradeIndex, 0,
                perfil.catalogoLideres.Count - 1);
            liderAntigo = perfil.catalogoLideres[idx].id;
            corAntiga = perfil.ObterSkinEquipada().corSkin;
        }
        else
        {
            liderAntigo = perfil.ObterLiderEquipado().id;
            corAntiga = (perfil.SkinsDoLiderEquipado().Count > 0)
                ? perfil.SkinsDoLiderEquipado()[Mathf.Clamp(focoGradeIndex, 0,
                    perfil.SkinsDoLiderEquipado().Count - 1)].corSkin
                : perfil.ObterSkinEquipada().corSkin;
        }
        return TexturaVitrineComFallbackAntigo(liderAntigo, corAntiga);
    }

    private void EsconderModelosAntigosVitrine()
    {
        // Esconde os modelos antigos do palco para não aparecerem
        // junto com o modelo plugado na RenderTexture.
        if (modelosLideres3D == null) return;
        foreach (GameObject modelo in modelosLideres3D)
        {
            if (modelo != null && modelo.scene.IsValid() &&
                modelo.activeSelf)
                modelo.SetActive(false);
        }
    }

    // RenderTexture da vitrine: modelo plugado se houver; senão o
    // modelo antigo da cena do personagem dado, tingido pela cor
    // dada; senão null.
    private Texture TexturaVitrineComFallbackAntigo(
        int liderIdAntigo, Color corSkinAntiga)
    {
        if (vitrineModeloNave != null)
        {
            if (!vitrineModeloNave.activeSelf)
                vitrineModeloNave.SetActive(true);
            EsconderModelosAntigosVitrine();
            return texturaVitrine3D;
        }

        if (modelosLideres3D == null || modelosLideres3D.Length == 0)
            return null;

        if (propBlockVitrine == null)
            propBlockVitrine = new MaterialPropertyBlock();

        bool algumAtivo = false;

        for (int i = 0; i < modelosLideres3D.Length; i++)
        {
            GameObject modelo = modelosLideres3D[i];
            if (modelo == null) continue;

            // Ignora se alguém arrastou um asset da pasta Project em vez do objeto da Hierarchy
            if (!modelo.scene.IsValid()) continue;

            bool ativo = (i == liderIdAntigo) ||
                (liderIdAntigo >= modelosLideres3D.Length && i == 0);
            if (modelo.activeSelf != ativo)
                modelo.SetActive(ativo);

            if (ativo)
            {
                algumAtivo = true;
                // A pose/flutuacao fica no Update
                // (AtualizarRotacaoVitrine): aqui dentro do OnGUI
                // rodaria varias vezes por quadro.
                Renderer[] rends = modelo.GetComponentsInChildren<Renderer>();
                foreach (var r in rends)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(propBlockVitrine);
                    propBlockVitrine.SetColor("_BaseColor", corSkinAntiga);
                    propBlockVitrine.SetColor("_Color", corSkinAntiga);
                    r.SetPropertyBlock(propBlockVitrine);
                }
            }
        }

        return algumAtivo ? texturaVitrine3D : null;
    }


    // Seletor lateral no layout da referencia do Modo Livre: titulo
    // pequeno, nome em destaque, setas nas bordas e pilula opcional
    // (raridade). O retrato/amostra e desenhado por cima a esquerda
    // (recuoEsquerda). Foco do Modo Livre (focoBatalhaLivre).
    private int DesenharSeletorModoLivre(Rect area, string titulo,
        string nome, string pilula, int indiceFoco, float recuoEsquerda)
    {
        bool hover = !ultimoFoiControle
            && area.Contains(Event.current.mousePosition);
        if (hover && MouseMexeu()) focoBatalhaLivre = indiceFoco;
        bool focado = (focoBatalhaLivre == indiceFoco);
        bool clicou = BotaoComSom(area, GUIContent.none, GUIStyle.none);
        // Seta esquerda volta, direita (e o meio) avança.
        int direcaoClique = !clicou ? 0
            : (Event.current.mousePosition.x < area.x + area.width * 0.25f
                ? -1 : 1);
        DesenharPlacaModo(area, hover || focado);

        GUIStyle stSeta = new GUIStyle(estiloHeaderTexto);
        stSeta.fontSize = FonteTexto(15f);
        stSeta.normal.textColor = new Color(0.45f, 0.85f, 1f);
        DesenharLabelCaber(new Rect(area.x + 2f, area.y, 20f, area.height),
            "◄", stSeta);
        DesenharLabelCaber(new Rect(area.xMax - 22f, area.y, 20f, area.height),
            "►", stSeta);

        float textoX = area.x + 24f + recuoEsquerda;
        float textoW = area.width - 50f - recuoEsquerda;
        bool temPilula = !string.IsNullOrEmpty(pilula);
        // Com pilula (raridade), titulo e nome sobem e a pilula
        // ganha faixa propria embaixo: antes ela caia a 72% da
        // altura, por cima do nome (COMUM sobre "Padrao Azul
        // Cobalto" na foto do Edlu).
        float titY = area.y + area.height * (temPilula ? 0.08f : 0.20f);
        float titH = area.height * (temPilula ? 0.24f : 0.34f);
        float nomeY = area.y + area.height * (temPilula ? 0.32f : 0.44f);
        float pilY = area.yMax - 24f;
        float nomeH = temPilula
            ? Mathf.Max(16f, pilY - 2f - nomeY)
            : area.height * 0.38f;
        GUIStyle stTit = new GUIStyle(estiloHeaderTexto);
        stTit.fontSize = FonteTexto(11f);
        stTit.fontStyle = FontStyle.Normal;
        stTit.alignment = TextAnchor.MiddleLeft;
        stTit.normal.textColor = new Color(0.62f, 0.78f, 0.90f);
        AjustarFonteParaCaber(stTit, titulo, textoW, 8);
        DesenharLabelCaber(new Rect(textoX, titY, textoW, titH), IdiomaOrbit.Traduzir(titulo), stTit);

        GUIStyle stNome = new GUIStyle(estiloHeaderTexto);
        stNome.fontSize = FonteTexto(15f);
        stNome.alignment = TextAnchor.MiddleLeft;
        stNome.normal.textColor = Color.white;
        AjustarFonteParaCaber(stNome, nome, textoW, 9);
        DesenharLabelCaber(new Rect(textoX, nomeY, textoW, nomeH), IdiomaOrbit.Traduzir(nome), stNome);

        if (temPilula)
        {
            float largPil = 62f;
            Rect rPil = new Rect(textoX, pilY, largPil, 18f);
            Color corAnt = GUI.color;
            GUI.color = new Color(0.04f, 0.10f, 0.18f, 0.92f);
            GUI.DrawTexture(rPil, texBranca);
            GUI.color = corAnt;
            DesenharBordaRetangulo(rPil,
                new Color(0.45f, 0.80f, 1f, 0.55f), 1f);
            GUIStyle stPil = new GUIStyle(estiloHeaderTexto);
            stPil.fontSize = FonteTexto(9f);
            stPil.normal.textColor = new Color(0.80f, 0.92f, 1f);
            DesenharLabelCaber(rPil, IdiomaOrbit.Traduzir(pilula), stPil);
        }
        return direcaoClique;
    }

    // Card largo da esquadra (layout da referencia): posição no canto,
    // retrato a esquerda, nome em cima, custo de energia e tempo a
    // direita. Dados reais do catalogo.
    private void DesenharCardTropaLargo(Rect area, DadosTropaCatalogo tSlot,
        Color corFundo, string rotuloCanto, bool focado)
    {
        GUI.color = corFundo;
        GUI.DrawTexture(area, texBranca);
        GUI.color = Color.white;

        GUIStyle stCanto = new GUIStyle(estiloHeaderTexto);
        stCanto.fontSize = FonteTexto(9f);
        stCanto.alignment = TextAnchor.MiddleLeft;
        stCanto.normal.textColor = new Color(0.65f, 0.88f, 1f);
        DesenharLabelCaber(new Rect(area.x + 7f, area.y + 2f,
            area.width - 14f, 14f), IdiomaOrbit.Traduzir(rotuloCanto), stCanto);

        float ladoRetrato = Mathf.Min(area.height - 22f,
            area.width * 0.36f);
        Rect areaRetrato = new Rect(area.x + 6f,
            area.y + 16f + (area.height - 22f - ladoRetrato) * 0.5f,
            ladoRetrato, ladoRetrato);
        Texture2D texTropa = ObterRetratoTropa(tSlot.id);
        if (texTropa != null)
            GUI.DrawTexture(areaRetrato, texTropa,
                ScaleMode.ScaleToFit, true);
        else
        {
            GUI.color = new Color(0.18f, 0.72f, 0.95f, 0.25f);
            GUI.DrawTexture(areaRetrato, texBranca);
            GUI.color = Color.white;
            GUIStyle stSigla = new GUIStyle(estiloHeaderTexto);
            stSigla.fontSize = FonteTexto(16f);
            stSigla.normal.textColor = new Color(0.75f, 0.96f, 1f);
            string sigla = string.IsNullOrEmpty(tSlot.nomeCurto) ? "?"
                : tSlot.nomeCurto.Substring(0,
                    Mathf.Min(2, tSlot.nomeCurto.Length)).ToUpper();
            DesenharLabelCaber(areaRetrato, sigla, stSigla);
        }

        float textoX = areaRetrato.xMax + 6f;
        float textoW = area.xMax - 8f - textoX;
        GUIStyle stNome = new GUIStyle(estiloHeaderTexto);
        stNome.fontSize = FonteTexto(15f);
        stNome.alignment = TextAnchor.MiddleLeft;
        stNome.normal.textColor = Color.white;
        AjustarFonteParaCaber(stNome, tSlot.nomeCurto, textoW, 9);
        DesenharLabelCaber(new Rect(textoX, area.y + area.height * 0.16f,
            textoW, area.height * 0.30f), IdiomaOrbit.Traduzir(tSlot.nomeCurto), stNome);

        DesenharCustoEnergia(new Rect(area.xMax - 82f,
            area.y + area.height * 0.46f, 74f, area.height * 0.24f),
            tSlot.custoEnergiaPartida, 14);

        GUIStyle stTempo = new GUIStyle(estiloHeaderTexto);
        stTempo.fontSize = FonteTexto(11f);
        stTempo.fontStyle = FontStyle.Normal;
        stTempo.alignment = TextAnchor.MiddleRight;
        stTempo.normal.textColor = new Color(0.70f, 0.90f, 1f);
        string tempoTxt = "Tempo: " + tSlot.tempoConstrucao.ToString(
            "0.0", CultureInfo.InvariantCulture) + "s";
        DesenharLabelCaber(new Rect(textoX, area.y + area.height * 0.72f,
            textoW, area.height * 0.24f), IdiomaOrbit.Traduzir(tempoTxt), stTempo);

        DesenharBordaRetangulo(area, focado
            ? new Color(0.25f, 0.92f, 1f, 0.95f)
            : new Color(0.25f, 0.65f, 0.85f, 0.35f), 1.5f);
        DesenharBordaFoco(area, focado, false);
    }

    private int DesenharBotaoSeletorLateral(Rect area, string titulo, string subtitulo, int indiceFoco, bool focadoForcado = false, float recuoEsquerda = 0f)
    {
        bool hover = !ultimoFoiControle
            && area.Contains(Event.current.mousePosition);
        if (hover && MouseMexeu() && indiceFoco >= 0) focoBatalhaLivre = indiceFoco;
        bool focado = focadoForcado || (indiceFoco >= 0 && focoBatalhaLivre == indiceFoco);
        bool clicou = BotaoComSom(area, GUIContent.none, GUIStyle.none);
        int direcaoClique = !clicou ? 0
            : (Event.current.mousePosition.x < area.x + area.width * 0.25f
                ? -1 : 1);
        DesenharPlacaModo(area, hover || focado);
        // recuoEsquerda: espaço do retrato/amostra desenhado por
        // cima à esquerda, para o texto não passar por baixo dele.
        float textoX = area.x + 8f + recuoEsquerda;
        float textoW = area.width - 16f - recuoEsquerda;
        GUIStyle stTitulo = new GUIStyle(estiloHeaderTexto);
        stTitulo.fontSize = FonteTexto(13f);
        stTitulo.normal.textColor = Color.white;
        AjustarFonteParaCaber(stTitulo, titulo, textoW, 9);
        DesenharLabelCaber(new Rect(textoX, area.y + area.height * 0.08f,
            textoW, area.height * 0.42f), IdiomaOrbit.Traduzir(titulo), stTitulo);
        GUIStyle stSub = new GUIStyle(estiloHeaderTexto);
        stSub.fontSize = FonteTexto(11f);
        stSub.fontStyle = FontStyle.Normal;
        stSub.normal.textColor = new Color(0.65f, 0.90f, 1f);
        AjustarFonteParaCaber(stSub, "(" + subtitulo + ")", textoW, 8);
        DesenharLabelCaber(new Rect(textoX, area.y + area.height * 0.52f,
            textoW, area.height * 0.40f),
            "(" + IdiomaOrbit.Traduzir(subtitulo) + ")", stSub);
        return direcaoClique;
    }

    // Botao desenhado da pausa (verde CONTINUAR / vermelho SAIR),
    // icone A/B no controle e prompt de tecla no PC.
    private bool DesenharBotaoPausa(Rect area, string pecaBase,
        string texto, string letraControle, string promptPc, bool focado)
    {
        texto = IdiomaOrbit.Traduzir(texto); // idioma
        bool hover = !ultimoFoiControle
            && area.Contains(Event.current.mousePosition);
        bool clicou = BotaoComSom(area, GUIContent.none, GUIStyle.none);
        Texture2D placa = (hover || focado)
            ? (ObterBotaoDesenhado(pecaBase + "_Focado")
               ?? ObterBotaoDesenhado(pecaBase + "_Normal"))
            : ObterBotaoDesenhado(pecaBase + "_Normal");
        Color corAnt = GUI.color;
        if (placa != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(area, placa, ScaleMode.StretchToFill, true);
        }
        else
        {
            GUI.color = new Color(0.05f, 0.14f, 0.20f, 0.95f);
            GUI.DrawTexture(area, texBranca);
            DesenharBordaRetangulo(area,
                new Color(0.30f, 0.90f, 0.70f,
                    (hover || focado) ? 0.95f : 0.55f), 2f);
            GUI.color = Color.white;
        }
        GUIStyle stBtn = new GUIStyle(estiloHeaderTexto);
        stBtn.fontSize = FonteTexto(18f);
        stBtn.fontStyle = FontStyle.Bold;
        stBtn.alignment = TextAnchor.MiddleCenter;
        stBtn.normal.textColor = Color.white;
        if (ultimoFoiControle)
        {
            Texture2D icone = ObterBotaoDesenhado(
                "IconeBotao" + letraControle);
            float largTxt = stBtn.CalcSize(new GUIContent(texto)).x;
            float xIni = area.x + (area.width - largTxt - 42f) / 2f;
            if (icone != null)
                GUI.DrawTexture(new Rect(xIni,
                    area.y + (area.height - 32f) / 2f, 32f, 32f),
                    icone, ScaleMode.ScaleToFit, true);
            DesenharLabelCaber(new Rect(xIni + 42f, area.y,
                largTxt + 4f, area.height), texto, stBtn);
        }
        else
        {
            string txt = promptPc + "  " + texto;
            stBtn.wordWrap = false;
            AjustarFonteParaCaber(stBtn, txt, area.width - 60f, 12);
            DesenharLabelCaber(area, txt, stBtn);
        }
        GUI.color = corAnt;
        return clicou;
    }

    // Botao dourado do fim de partida (peca do kit); fallback codigo.
    private bool DesenharBotaoLobbyDourado(Rect area, string texto, bool focado)
    {
        texto = IdiomaOrbit.Traduzir(texto); // idioma
        bool hover = !ultimoFoiControle
            && area.Contains(Event.current.mousePosition);
        bool clicou = BotaoComSom(area, GUIContent.none, GUIStyle.none);
        Texture2D placa = (hover || focado)
            ? (ObterBotaoDesenhado("BotaoLobbyDourado_Focado") ??
               ObterBotaoDesenhado("BotaoLobbyDourado_Normal"))
            : ObterBotaoDesenhado("BotaoLobbyDourado_Normal");
        Color corAnt = GUI.color;
        if (placa != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(area, placa, ScaleMode.StretchToFill, true);
        }
        else
        {
            GUI.color = (hover || focado)
                ? new Color(0.32f, 0.24f, 0.06f, 0.97f)
                : new Color(0.22f, 0.17f, 0.05f, 0.95f);
            GUI.DrawTexture(area, texBranca);
            DesenharBordaRetangulo(area,
                new Color(1f, 0.80f, 0.28f, (hover || focado) ? 1f : 0.75f), 2f);
            GUI.color = Color.white;
        }
        GUIStyle stBtn = new GUIStyle(estiloHeaderTexto);
        stBtn.fontSize = FonteTexto(17f);
        stBtn.fontStyle = FontStyle.Bold;
        stBtn.alignment = TextAnchor.MiddleCenter;
        stBtn.wordWrap = false;
        AjustarFonteParaCaber(stBtn, texto, area.width - 70f, 12);
        // Uma escrita so, sem sombra deslocada (duplicava/borrava).
        stBtn.normal.textColor = new Color(1f, 0.94f, 0.78f);
        DesenharLabelCaber(area, texto, stBtn);
        GUI.color = corAnt;
        return clicou;
    }

    private bool DesenharBotaoIniciarDestaque(Rect area, string texto, bool focado)
    {
        texto = IdiomaOrbit.Traduzir(texto); // idioma
        bool hover = !ultimoFoiControle
            && area.Contains(Event.current.mousePosition);
        bool clicou = BotaoComSom(area, GUIContent.none, GUIStyle.none);
        Texture2D placa = (hover || focado)
            ? (ObterBotaoDesenhado("BotaoIniciar_Focado") ??
               ObterBotaoDesenhado("BotaoIniciar_Normal"))
            : ObterBotaoDesenhado("BotaoIniciar_Normal");
        Color corAnt = GUI.color;
        if (placa != null)
        {
            // Hover/foco sem estourar: tint levemente abaixo do branco
            // (a peca focada ja e so um pouco mais clara que a normal).
            GUI.color = (hover || focado)
                ? new Color(0.94f, 0.98f, 0.96f, 1f) : Color.white;
            GUI.DrawTexture(area, placa, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
        }
        else if (texBotaoIniciarBatalha != null)
        {
            GUI.color = (hover || focado)
                ? new Color(1.18f, 1.18f, 1.18f, 1f) : Color.white;
            GUI.DrawTexture(area, texBotaoIniciarBatalha,
                ScaleMode.StretchToFill);
            GUI.color = Color.white;
        }
        else
        {
            GUI.color = (hover || focado)
                ? new Color(0.10f, 0.42f, 0.30f, 0.96f)
                : new Color(0.07f, 0.30f, 0.24f, 0.94f);
            GUI.DrawTexture(area, texBranca);
            DesenharBordaRetangulo(area,
                new Color(0.30f, 0.95f, 0.60f,
                    (hover || focado) ? 0.95f : 0.55f), 2f);
            GUI.color = Color.white;
        }
        GUIStyle stBtn = new GUIStyle(estiloHeaderTexto);
        stBtn.fontSize = FonteTexto(17f);
        stBtn.fontStyle = FontStyle.Bold;
        stBtn.alignment = TextAnchor.MiddleCenter;
        string txtBtnIniciar = Btn("[A]  ", "[Enter]  ") + texto;
        stBtn.wordWrap = false;
        AjustarFonteParaCaber(stBtn, txtBtnIniciar, area.width - 56f, 12);
        // Uma escrita so, sem sombra deslocada (duplicava/borrava).
        stBtn.normal.textColor = Color.white;
        DesenharLabelCaber(area, txtBtnIniciar, stBtn);
        GUI.color = corAnt;
        return clicou;
    }

    // Rótulo de atributo do tooltip: ícone do kit + nome, ou o
    // símbolo de texto de sempre quando o ícone não existir.
    private void DesenharRotuloAtributo(Rect rTip, float yLinha,
        float hLinha, string nomeIcone, string rotuloSimbolo,
        GUIStyle estilo)
    {
        rotuloSimbolo = IdiomaOrbit.Traduzir(rotuloSimbolo); // idioma
        Texture2D icone = ObterIconeKit(nomeIcone);
        if (icone == null)
        {
            DesenharLabelCaber(new Rect(rTip.x + 12f, yLinha, 130f, hLinha),
                rotuloSimbolo, estilo);
            return;
        }
        float tamIcone = Mathf.Min(hLinha - 2f, 16f);
        Color corAnt = GUI.color;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(rTip.x + 12f,
            yLinha + (hLinha - tamIcone) * 0.5f, tamIcone, tamIcone),
            icone, ScaleMode.ScaleToFit, true);
        GUI.color = corAnt;
        string nomeAtributo = rotuloSimbolo.Substring(
            rotuloSimbolo.IndexOf(' ') + 1);
        DesenharLabelCaber(new Rect(rTip.x + 12f + tamIcone + 5f, yLinha,
            130f - tamIcone - 5f, hLinha), nomeAtributo, estilo);
    }

    private void DesenharTooltipAtributosTropa(Rect rectSlot, DadosTropaCatalogo tropa, float larguraTela)
    {
        if (tropa == null) return;

        float tipW = 248f;
        float tipH = 146f;
        float tipX = Mathf.Clamp(rectSlot.center.x - tipW * 0.5f, 20f, larguraTela - tipW - 20f);
        float tipY = rectSlot.y - tipH - 8f;
        // Card na fileira de cima (Loja no controle): tooltip
        // nasce abaixo do card em vez de sair da tela/cobrir
        // a barra de abas.
        if (tipY < 8f) tipY = rectSlot.yMax + 8f;

        Rect rTip = new Rect(tipX, tipY, tipW, tipH);
        Color corAnt = GUI.color;

        // Fundo escuro com borda luminosa sci-fi
        GUI.color = new Color(0.03f, 0.06f, 0.11f, 0.97f);
        GUI.DrawTexture(rTip, texBranca);

        GUI.color = new Color(0.22f, 0.90f, 1f, 0.95f);
        GUI.DrawTexture(new Rect(rTip.x, rTip.y, rTip.width, 3f), texBranca);
        DesenharBordaRetangulo(rTip, new Color(0.22f, 0.90f, 1f, 0.90f), 1.5f);
        GUI.color = Color.white;

        // Nome da tropa
        GUIStyle stNomeTip = new GUIStyle(estiloHeaderTexto);
        stNomeTip.fontSize = FonteTexto(13f);
        stNomeTip.normal.textColor = new Color(0.35f, 0.95f, 1f);
        string tituloTip = tropa.nomeCurto.ToUpper();
        if (!string.IsNullOrEmpty(tropa.classificacao))
            tituloTip += "  •  " + tropa.classificacao.ToUpper();
        DesenharLabelCaber(new Rect(rTip.x + 8f, rTip.y + 6f, rTip.width - 16f, 22f), IdiomaOrbit.Traduzir(tituloTip), stNomeTip);

        // Valores de combate REAIS do catálogo (balanceamento
        // 22/12: antes vida/ataque/defesa eram inventados a partir
        // do custo de energia e não batiam com a tropa em campo).
        // "Defesa" não existe como atributo: a linha mostra o
        // alcance (rótulo trocado abaixo).
        int energia = tropa.custoEnergiaPartida;
        int vida = Mathf.RoundToInt(tropa.vidaBase);
        int ataque = Mathf.RoundToInt(tropa.danoBase);
        string alcance = tropa.alcance.ToString("0.#",
            CultureInfo.InvariantCulture) + "m";
        string velocidade = tropa.velocidade.ToString("0.#",
            CultureInfo.InvariantCulture);

        GUIStyle stLinhaEsq = new GUIStyle(estiloHeaderTexto);
        stLinhaEsq.fontSize = FonteTexto(12f);
        stLinhaEsq.fontStyle = FontStyle.Normal;
        stLinhaEsq.alignment = TextAnchor.MiddleLeft;
        stLinhaEsq.normal.textColor = new Color(0.82f, 0.90f, 0.96f);

        GUIStyle stLinhaDir = new GUIStyle(estiloHeaderTexto);
        stLinhaDir.fontSize = FonteTexto(12f);
        stLinhaDir.alignment = TextAnchor.MiddleRight;

        float yLinha = rTip.y + 32f;
        float hLinha = 20f;

        DesenharRotuloAtributo(rTip, yLinha, hLinha, "Icone_Energia", "⚡ Energia:", stLinhaEsq);
        stLinhaDir.normal.textColor = new Color(1f, 0.85f, 0.25f);
        // Tempo com a casa decimal real (F0 arredondava 4,5s
        // do Atirador/Rover para "4s" e 5,5s do Médico p/ "6s").
        DesenharLabelCaber(new Rect(rTip.x + 12f, yLinha, rTip.width - 24f, hLinha), energia + " (" + tropa.tempoConstrucao.ToString("0.#", CultureInfo.InvariantCulture) + "s)", stLinhaDir);

        yLinha += hLinha;
        DesenharRotuloAtributo(rTip, yLinha, hLinha, "Icone_Vida", "♥ Vida:", stLinhaEsq);
        stLinhaDir.normal.textColor = new Color(0.30f, 0.95f, 0.50f);
        DesenharLabelCaber(new Rect(rTip.x + 12f, yLinha, rTip.width - 24f, hLinha), vida.ToString(), stLinhaDir);

        yLinha += hLinha;
        bool ehMedicoTip = tropa.id == TropaController.IdTropaMedico;
        bool ehGeradorTip = tropa.id == TropaController.IdTropaGerador;
        DesenharRotuloAtributo(rTip, yLinha, hLinha, "Icone_Ataque",
            ehMedicoTip ? "✚ Cura:"
                : ehGeradorTip ? "⚡ Gera:" : "⚔ Ataque:", stLinhaEsq);
        stLinhaDir.normal.textColor = ehMedicoTip
            ? new Color(0.30f, 0.95f, 0.50f)
            : ehGeradorTip
                ? new Color(1f, 0.85f, 0.25f)
                : new Color(1f, 0.42f, 0.35f);
        // Dano por tiro + dano por segundo real (dano/cadência):
        // só o dano/tiro escondia que o Sniper (34 a cada 1,5s)
        // bate menos por segundo que o número sugere.
        string textoAtaque = ataque.ToString();
        if (tropa.cadencia > 0f)
            textoAtaque += " (" + (tropa.danoBase / tropa.cadencia)
                .ToString("0.#", CultureInfo.InvariantCulture) + "/s)";
        DesenharLabelCaber(new Rect(rTip.x + 12f, yLinha, rTip.width - 24f, hLinha),
            ehMedicoTip
                ? Mathf.RoundToInt(
                    TropaController.FracaoCuraMedicoPorSegundo * 100f) + "%/s"
                : ehGeradorTip
                    ? "+" + TropaController.EnergiaGeradorPorSegundo
                        + "/s"
                    : textoAtaque, stLinhaDir);

        yLinha += hLinha;
        // No Médico o "alcance" do catálogo é o raio de cura.
        DesenharRotuloAtributo(rTip, yLinha, hLinha, "Icone_Escudo",
            ehMedicoTip ? "◎ Raio cura:" : "◎ Alcance:", stLinhaEsq);
        stLinhaDir.normal.textColor = new Color(0.40f, 0.80f, 1f);
        DesenharLabelCaber(new Rect(rTip.x + 12f, yLinha, rTip.width - 24f, hLinha),
            ehGeradorTip ? "—" : alcance, stLinhaDir);

        yLinha += hLinha;
        DesenharLabelCaber(new Rect(rTip.x + 12f, yLinha, 130f, hLinha), IdiomaOrbit.Traduzir("» Velocidade:"), stLinhaEsq);
        stLinhaDir.normal.textColor = Color.white;
        // Estrutura fixa: velocidade 0 vira "Fixa" (o numero
        // sozinho parecia atributo quebrado).
        DesenharLabelCaber(new Rect(rTip.x + 12f, yLinha, rTip.width - 24f, hLinha),
            TropaController.EhEstruturaDoTipo(tropa.id)
                ? IdiomaOrbit.Traduzir("Fixa") : velocidade,
            stLinhaDir);

        GUI.color = corAnt;
    }

    private void DesenharFundoEspacial(float w, float h, Texture2D imagemCustom, bool mostrarGradeTatica)
    {
        if (imagemCustom != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0f, 0f, w, h), imagemCustom, ScaleMode.ScaleAndCrop);
            // Só um véu leve animado sobre a arte dele (nunca apaga).
            DesenharVeuAnimadoMenus(w, h, 0.8f);
            DesenharBrilhosHangar(w, h);
            GUI.color = Color.white;
            return;
        }

        bool reduzir = OpcoesOrbit.reduzirClaroes;
        float t = Time.unscaledTime;
        float fatorAlpha = (reduzir ? 0.4f : 1f) * (OpcoesOrbit.altoContraste ? 0.5f : 1f);

        // Gradiente de fundo nas cores dos mapas: azul-noite no topo
        // (Base Lunar), roxo-azulado no meio e verde-petróleo embaixo
        // (Planície/Pântano), com um respiro de luz bem lento.
        float respiro = reduzir ? 0f : 0.03f * Mathf.Sin(t * 0.4f);
        DesenharGradienteVertical(new Rect(0f, 0f, w, h),
            new Color(0.03f, 0.05f, 0.12f, 1f),
            new Color(0.03f, 0.13f + respiro, 0.12f, 1f),
            OpcoesOrbit.qualidadeGrafica <= 0 ? 12 : 24);

        // Nebulosas suaves passeando devagar (ciano, roxo e verde).
        if (texBrilhoCircular != null)
        {
            GUI.color = new Color(0.16f, 0.45f, 0.85f, 0.30f * fatorAlpha);
            GUI.DrawTexture(new Rect(w * (0.08f + 0.03f * Mathf.Sin(t * 0.07f)),
                h * 0.02f, w * 0.55f, h * 0.55f), texBrilhoCircular);
            GUI.color = new Color(0.45f, 0.20f, 0.70f, 0.24f * fatorAlpha);
            GUI.DrawTexture(new Rect(w * (0.48f + 0.03f * Mathf.Cos(t * 0.06f)),
                h * 0.10f, w * 0.50f, h * 0.50f), texBrilhoCircular);
            GUI.color = new Color(0.15f, 0.65f, 0.40f, 0.20f * fatorAlpha);
            GUI.DrawTexture(new Rect(w * 0.30f,
                h * (0.52f + 0.02f * Mathf.Sin(t * 0.08f)),
                w * 0.45f, h * 0.42f), texBrilhoCircular);
        }

        // Estrelas cintilando com deriva lateral lenta (parallax: as
        // maiores andam um pouco mais). Quantidade conforme a qualidade.
        if (estrelas != null)
        {
            int qtdEstrelas = OpcoesOrbit.qualidadeGrafica <= 0 ? estrelas.Length / 2
                            : OpcoesOrbit.qualidadeGrafica == 1 ? (estrelas.Length * 3) / 4
                            : estrelas.Length;
            for (int i = 0; i < qtdEstrelas; i++)
            {
                float cintila = reduzir
                    ? 0.75f
                    : 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * estrelas[i].z * 0.6f + i));
                float tam = (i % 4 == 0) ? 3f : 2f;
                float deriva = reduzir ? 0f : (t * (2f + tam * 1.5f) + i * 37f) % (w + 8f);
                float px = (estrelas[i].x * w + deriva) % (w + 8f) - 4f;
                GUI.color = new Color(0.85f, 0.95f, 1f, cintila * (OpcoesOrbit.altoContraste ? 0.55f : 1f));
                GUI.DrawTexture(new Rect(px, estrelas[i].y * h, tam, tam), texBranca);
            }
        }

        if (mostrarGradeTatica)
        {
            float horizonteY = h * 0.66f;
            DesenharGradienteVertical(new Rect(0f, horizonteY, w, h - horizonteY),
                new Color(0.05f, 0.14f, 0.20f, 0.88f),
                new Color(0.02f, 0.06f, 0.10f, 0.92f), 8);

            float brilhoHorizonte = reduzir ? 0.30f : 0.26f + 0.10f * Mathf.Sin(t * 1.8f);
            GUI.color = new Color(0.15f, 0.75f, 1f, brilhoHorizonte);
            GUI.DrawTexture(new Rect(0f, horizonteY, w, 2f), texBranca);

            GUI.color = new Color(0.15f, 0.75f, 1f, 0.16f * fatorAlpha + 0.06f);
            for (int l = 1; l <= 5; l++)
            {
                float ly = horizonteY + Mathf.Pow(l / 5f, 1.5f) * (h - horizonteY);
                GUI.DrawTexture(new Rect(0f, ly, w, 1f), texBranca);
            }
            for (int c = 0; c <= 12; c++)
            {
                float cx = (w / 12f) * c;
                GUI.DrawTexture(new Rect(cx, horizonteY, 1f, h - horizonteY), texBranca);
            }
        }

        GUI.color = Color.white;
    }

    private void DesenharTextoComSombra(Rect area, string texto, GUIStyle estiloBase)
    {
        texto = IdiomaOrbit.Traduzir(texto); // idioma
        // Faixa sutil escura atrás do texto para dar leitura perfeita sem duplicar a fonte
        Color corAnt = GUI.color;
        GUI.color = new Color(0.02f, 0.05f, 0.10f, 0.55f);
        float largFaixa = Mathf.Min(680f, area.width);
        GUI.DrawTexture(new Rect(area.center.x - largFaixa * 0.5f, area.y + 3f, largFaixa, area.height - 6f), texBranca);
        GUI.color = corAnt;

        GUIStyle estiloLimpo = new GUIStyle(estiloBase);
        estiloLimpo.normal.background = null;
        estiloLimpo.hover.background = null;
        estiloLimpo.active.background = null;
        estiloLimpo.focused.background = null;

        // Desenha o texto UMA ÚNICA VEZ (100% nítido, sem duplicação)
        DesenharLabelCaber(area, texto, estiloLimpo);
    }

    private void DesenharBordaRetangulo(Rect r, Color cor, float espessura)
    {
        Color ant = GUI.color;
        GUI.color = cor;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width, espessura), texBranca);
        GUI.DrawTexture(new Rect(r.x, r.y + r.height - espessura, r.width, espessura), texBranca);
        GUI.DrawTexture(new Rect(r.x, r.y, espessura, r.height), texBranca);
        GUI.DrawTexture(new Rect(r.x + r.width - espessura, r.y, espessura, r.height), texBranca);
        GUI.color = ant;
    }

    // =============================================================
    // LOBBY (referência do Edlu): barra superior escura com logo
    // pequena à esquerda, navegação no topo (INÍCIO, BOLSA, LOJA,
    // PROGRESSO, CONQUISTAS; OPÇÕES e COMO JOGAR como ícones à
    // direita), patente com ícone+nome+barrinha de XP, moedas e
    // conquistas na barra; nave equipada grande à direita sobre a
    // plataforma; cartão embaixo à esquerda com personagem, skin,
    // classe e barras de atributo (sem PERSONALIZAR NA BOLSA,
    // removido a pedido do Edlu); JOGAR grande embaixo à direita
    // (PARTIDA RÁPIDA) -> tela de modos.
    // Índices de foco: 0 JOGAR, 1 BOLSA, 2 LOJA, 3 PROGRESSO,
    // 4 CONQUISTAS, 5 OPÇÕES, 6 COMO JOGAR, 7 INÍCIO.
    // Foco visível só no focado, sem destaque
    // permanente (INÍCIO só sublinha quando focado).
    // =============================================================
    private bool DesenharItemNavTopo(Rect area, string texto, int indice,
        bool ativa = false)
    {
        bool hover = area.Contains(Event.current.mousePosition);
        if (hover && MouseMexeu() && !TransicaoAbaAtiva())
            indiceBotaoLobby = indice;
        bool focado = indiceBotaoLobby == indice;
        bool clicou = BotaoComSom(area, GUIContent.none, GUIStyle.none);

        // Placa desenhada da aba (kit Botoes/Aba_*), quando o PNG
        // existir: normal no vidro escuro, focada acesa no foco/
        // hover; a aba ativa sem foco ganha só um tom ciano leve
        // (o sublinhado continua marcando onde está). Sem o kit,
        // fica o texto direto na barra, como antes (fallback).
        // Só o desenho muda: clique, hover, foco e o deslize das
        // abas continuam exatamente os mesmos.
        Texture2D placaAba = (focado || hover)
            ? (ObterBotaoDesenhado("Aba_Focada") ??
               ObterBotaoDesenhado("Aba_Normal"))
            : ObterBotaoDesenhado("Aba_Normal");
        if (placaAba != null)
        {
            Rect areaPlaca = new Rect(area.x + 3f, area.y + 8f,
                area.width - 6f, area.height - 16f);
            Color corAntPlaca = GUI.color;
            GUI.color = ativa && !focado && !hover
                ? new Color(0.80f, 0.97f, 1f, 1f) : Color.white;
            GUI.DrawTexture(areaPlaca, placaAba,
                ScaleMode.StretchToFill, true);
            GUI.color = corAntPlaca;
        }

        GUIStyle st = CriarEstiloLobby(estiloHeaderTexto);
        st.fontSize = Mathf.RoundToInt(16f * OpcoesOrbit.FatorTexto);
        st.alignment = TextAnchor.MiddleCenter;
        st.normal.textColor = focado || hover || ativa ? Color.white
            : new Color(0.78f, 0.86f, 0.94f);
        AjustarFonteParaCaber(st, texto, area.width - 8f, 10);
        DesenharLabelLobby(area, texto, st);

        if (focado || hover || ativa)
        {
            Color corAnt = GUI.color;
            GUI.color = new Color(0.25f, 0.90f, 1f,
                ativa && !focado && !hover ? 0.55f : 0.95f);
            GUI.DrawTexture(new Rect(area.x + 8f, area.yMax - 3f,
                area.width - 16f, 3f), texBranca);
            GUI.color = corAnt;
        }
        return clicou;
    }

    private bool DesenharIconeNavTopo(Rect area, string simbolo,
        Texture2D icone, int indice)
    {
        bool hover = area.Contains(Event.current.mousePosition);
        if (hover && MouseMexeu() && !TransicaoAbaAtiva())
            indiceBotaoLobby = indice;
        bool focado = indiceBotaoLobby == indice;
        bool clicou = BotaoComSom(area, GUIContent.none, GUIStyle.none);

        Color corAnt = GUI.color;
        GUI.color = focado || hover
            ? new Color(0.10f, 0.28f, 0.42f, 0.95f)
            : new Color(0.05f, 0.11f, 0.19f, 0.85f);
        GUI.DrawTexture(area, texBranca);
        GUI.color = Color.white;
        DesenharBordaRetangulo(area, new Color(0.25f, 0.85f, 1f,
            focado || hover ? 0.95f : 0.40f), 1.5f);

        if (icone != null)
        {
            float tam = Mathf.Min(area.width, area.height) * 0.78f;
            GUI.DrawTexture(new Rect(area.center.x - tam / 2f,
                area.center.y - tam / 2f, tam, tam),
                icone, ScaleMode.ScaleToFit, true);
        }
        else
        {
            GUIStyle st = CriarEstiloLobby(estiloHeaderTexto);
            st.fontSize = Mathf.RoundToInt(20f * OpcoesOrbit.FatorTexto);
            st.alignment = TextAnchor.MiddleCenter;
            st.normal.textColor = focado || hover ? Color.white
                : new Color(0.80f, 0.90f, 1f);
            DesenharLabelLobby(area, simbolo, st);
        }
        GUI.color = corAnt;
        return clicou;
    }

    private void DesenharBarraAtributo(Rect area, string rotulo,
        float fracao)
    {
        GUIStyle st = CriarEstiloLobby(estiloHeaderTexto);
        st.fontSize = Mathf.RoundToInt(12f * OpcoesOrbit.FatorTexto);
        st.alignment = TextAnchor.MiddleLeft;
        st.normal.textColor = new Color(0.80f, 0.90f, 1f);
        float largRotulo = Mathf.Min(118f, area.width * 0.40f);
        AjustarFonteParaCaber(st, rotulo, largRotulo, 8);
        DesenharLabelLobby(new Rect(area.x, area.y, largRotulo,
            area.height), rotulo, st);

        // Barrinha segmentada (10 blocos) com os valores reais do
        // personagem normalizados pelo maior do catálogo.
        int blocos = 10;
        float x0 = area.x + largRotulo + 4f;
        float largTotal = area.width - largRotulo - 4f;
        float largBloco = (largTotal - (blocos - 1) * 3f) / blocos;
        int acesos = Mathf.Clamp(
            Mathf.RoundToInt(fracao * blocos), 1, blocos);
        Color corAnt = GUI.color;
        for (int i = 0; i < blocos; i++)
        {
            GUI.color = i < acesos
                ? new Color(0.35f, 0.85f, 1f, 0.95f)
                : new Color(0.35f, 0.55f, 0.75f, 0.28f);
            GUI.DrawTexture(new Rect(x0 + i * (largBloco + 3f),
                area.y + area.height * 0.28f, largBloco,
                area.height * 0.44f), texBranca);
        }
        GUI.color = corAnt;
    }

    // Barra superior fixa das 5 abas (não desliza; o conteúdo em
    //baixo dela é que arrasta para o lado na troca).
    private void DesenharBarraSuperiorAbas(float w, PerfilManager perfil)
    {
        Color corAnt = GUI.color;
        float margem = 40f;
        // ---- Barra superior escura ----
        float altBarra = 64f;
        Rect barra = new Rect(0f, 0f, w, altBarra);
        GUI.color = new Color(0.02f, 0.05f, 0.10f,
            OpcoesOrbit.altoContraste ? 0.97f : 0.88f);
        GUI.DrawTexture(barra, texBranca);
        GUI.color = new Color(0.25f, 0.85f, 1f, 0.55f);
        GUI.DrawTexture(new Rect(0f, altBarra - 2f, w, 2f), texBranca);
        GUI.color = Color.white;

        // Logo à esquerda: só o ícone desenhado
        // (Modelos3D/Botoes/Logo_Icone.png), cabendo inteiro
        // dentro da barra com margem (antes passava da barra e
        // cortava em cima — foto do Edlu 18/12),
        // sem o nome ORBIT DOMINION ao lado (pedido do Edlu).
        // Sem o ícone, cai no logo antigo ou no nome em texto.
        float xNav = margem;
        Texture2D logoIcone = ObterBotaoDesenhado("Logo_Icone");
        Texture2D logoLobby = ObterImagemLobby("Logo_OrbitDominion");
        if (logoIcone != null && logoIcone.width > 0
            && logoIcone.height > 0)
        {
            float altIcone = altBarra - 10f;
            float largIcone = altIcone * logoIcone.width
                / logoIcone.height;
            Rect areaIcone = new Rect(margem - 14f,
                (altBarra - altIcone) * 0.5f, largIcone, altIcone);
            // Brilho ciano atrás do emblema.
            GUI.color = new Color(0.10f, 0.75f, 1f, 0.35f);
            GUI.DrawTexture(new Rect(areaIcone.x - 3f,
                areaIcone.y - 3f, areaIcone.width + 6f,
                areaIcone.height + 6f), logoIcone,
                ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
            GUI.DrawTexture(areaIcone, logoIcone,
                ScaleMode.StretchToFill, true);
            xNav = margem - 14f + largIcone + 26f;
        }
        else if (logoLobby != null && logoLobby.width > 0)
        {
            float altLogo = altBarra - 14f;
            float largLogo = altLogo * logoLobby.width / logoLobby.height;
            largLogo = Mathf.Min(largLogo, 230f);
            altLogo = largLogo * logoLobby.height / logoLobby.width;
            Rect areaLogo = new Rect(margem,
                (altBarra - altLogo) * 0.5f, largLogo, altLogo);
            GUI.color = new Color(0f, 0f, 0f, 0.50f);
            GUI.DrawTexture(new Rect(areaLogo.x + 2f, areaLogo.y + 2f,
                areaLogo.width, areaLogo.height), logoLobby,
                ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
            GUI.DrawTexture(areaLogo, logoLobby,
                ScaleMode.StretchToFill, true);
            xNav = margem + largLogo + 26f;
        }
        else
        {
            GUIStyle stLogo = CriarEstiloLobby(estiloHeaderTexto);
            stLogo.fontSize = Mathf.RoundToInt(21f * OpcoesOrbit.FatorTexto);
            stLogo.alignment = TextAnchor.MiddleLeft;
            stLogo.normal.textColor = Color.white;
            DesenharLabelLobby(new Rect(margem, 0f, 250f, altBarra),
                "ORBIT DOMINION", stLogo);
            xNav = margem + 256f;
        }

        // Navegação no topo: passar o mouse (com trava curta) ou
        // clicar desliza para a aba; LB/RB fazem o mesmo no
        // controle (ProcessarNavegacaoMenus).
        string[] navTextos = { "INÍCIO", "BOLSA", "LOJA",
            "PROGRESSO", "CONQUISTAS" };
        int[] navIndices = { 7, 1, 2, 3, 4 };
        int abaAtiva = IndiceAbaCarrossel(telaAtual);
        if (MouseMexeu()) mouseMoveuDesdeTrocaAba = true;
        int hoverAgora = -1;
        float largNav = Mathf.Clamp((w * 0.62f - xNav) / 5f, 86f, 150f);
        for (int i = 0; i < navTextos.Length; i++)
        {
            Rect areaNav = new Rect(xNav + i * largNav, 0f,
                largNav, altBarra);
            if (areaNav.Contains(Event.current.mousePosition))
                hoverAgora = i;
            if (DesenharItemNavTopo(areaNav, navTextos[i],
                    navIndices[i], i == abaAtiva))
                TrocarAbaDeslizante(TelaDaAbaCarrossel(i));
        }

        // Hover troca de aba depois de ~0,12 s parado sobre o item,
        // só se o mouse mexeu desde a última troca (senão o mouse
        // parado sobre a barra faria a tela ir e voltar sozinha).
        if (hoverAgora < 0 || hoverAgora == abaAtiva
            || !mouseMoveuDesdeTrocaAba || TransicaoAbaAtiva()
            || Time.unscaledTime < travaHoverAbaAte)
        {
            hoverAbaCandidata = -1;
        }
        else if (hoverAbaCandidata != hoverAgora)
        {
            hoverAbaCandidata = hoverAgora;
            hoverAbaDesde = Time.unscaledTime;
        }
        else if (Time.unscaledTime - hoverAbaDesde >= 0.12f)
        {
            TrocarAbaDeslizante(TelaDaAbaCarrossel(hoverAgora));
        }

        // Direita da barra: patente + moedas/conquistas + ícones.
        float xDir = w - margem;
        Rect areaComo = new Rect(xDir - 44f, 10f, 44f, 44f);
        if (DesenharIconeNavTopo(areaComo, "?",
                ObterBotaoDesenhado("Guia_Interrogacao"), 6)
            && !TransicaoAbaAtiva())
            telaAtual = TelaMenu.ComoJogar;
        Rect areaOpcoes = new Rect(xDir - 96f, 10f, 44f, 44f);
        if (DesenharIconeNavTopo(areaOpcoes, "⚙",
                ObterIconeKit("Icone_Opcoes"), 5)
            && !TransicaoAbaAtiva())
        {
            focoOpcoes = 0;
            telaAtual = TelaMenu.Opcoes;
        }

        // Moedas e conquistas empilhadas (ícone + número).
        GUIStyle stNum = CriarEstiloLobby(estiloHeaderTexto);
        stNum.fontSize = Mathf.RoundToInt(15f * OpcoesOrbit.FatorTexto);
        stNum.alignment = TextAnchor.MiddleLeft;
        stNum.normal.textColor = Color.white;
        float xNums = xDir - 96f - 118f;
        Texture2D icMoeda = ObterIconeKit("Icone_Moeda") ??
            ObterImagemLobby("Icone_Moeda");
        Texture2D icConq = ObterIconeKit("Icone_Conquista") ??
            ObterImagemLobby("Icone_Conquista");
        if (icMoeda != null)
            GUI.DrawTexture(new Rect(xNums, 8f, 22f, 22f), icMoeda,
                ScaleMode.ScaleToFit, true);
        DesenharLabelLobby(new Rect(xNums + 26f, 6f, 92f, 26f),
            perfil.moedas.ToString("N0",
                CultureInfo.GetCultureInfo("pt-BR")), stNum);
        if (icConq != null)
            GUI.DrawTexture(new Rect(xNums, 34f, 22f, 22f), icConq,
                ScaleMode.ScaleToFit, true);
        DesenharLabelLobby(new Rect(xNums + 26f, 32f, 92f, 26f),
            ProgressoOrbit.TotalConquistasDesbloqueadas + "/" +
            ProgressoOrbit.TotalNiveisConquistas, stNum);

        // Patente: ícone + nome + barrinha de XP até a próxima.
        float largPat = 210f;
        Rect capsPat = new Rect(xNums - largPat - 16f, 9f,
            largPat, altBarra - 18f);
        GUI.color = new Color(0.03f, 0.08f, 0.15f, 0.85f);
        GUI.DrawTexture(capsPat, texBranca);
        GUI.color = Color.white;
        DesenharBordaRetangulo(capsPat,
            new Color(0.25f, 0.80f, 1f, 0.45f), 1f);
        Texture2D icPat = ObterIconePatenteAtual() ??
            ObterImagemLobby("Icone_Patente");
        float xTextoPat = capsPat.x + 10f;
        if (icPat != null)
        {
            GUI.DrawTexture(new Rect(capsPat.x + 7f,
                capsPat.y + 5f, 36f, 36f), icPat,
                ScaleMode.ScaleToFit, true);
            xTextoPat = capsPat.x + 50f;
        }
        GUIStyle stPat = CriarEstiloLobby(estiloHeaderTexto);
        stPat.fontSize = Mathf.RoundToInt(15f * OpcoesOrbit.FatorTexto);
        stPat.alignment = TextAnchor.MiddleLeft;
        stPat.normal.textColor = Color.white;
        AjustarFonteParaCaber(stPat, ProgressoOrbit.NomePatente,
            capsPat.xMax - xTextoPat - 8f, 10);
        DesenharLabelLobby(new Rect(xTextoPat, capsPat.y + 2f,
            capsPat.xMax - xTextoPat - 8f, 24f),
            ProgressoOrbit.NomePatente, stPat);
        Rect barraXp = new Rect(xTextoPat, capsPat.yMax - 13f,
            capsPat.xMax - xTextoPat - 10f, 6f);
        GUI.color = new Color(0.30f, 0.50f, 0.70f, 0.35f);
        GUI.DrawTexture(barraXp, texBranca);
        GUI.color = new Color(0.35f, 0.85f, 1f, 0.95f);
        GUI.DrawTexture(new Rect(barraXp.x, barraXp.y,
            barraXp.width * ProgressoOrbit.ProgressoPatente,
            barraXp.height), texBranca);
        GUI.color = Color.white;
        GUI.color = corAnt;
    }


    // Cartao de status do lider no mesmo formato do cartao da
    // tela inicial/lobby (nome grande, Skin - Classe e barras
    // VELOCIDADE/ESCUDO/POTENCIA reais), sem PERSONALIZAR.
    private void DesenharCartaoStatusLider(Rect cartao,
        DadosLider liderEq, DadosSkin skinEq)
    {
        DesenharPlacaModo(cartao, false);
        DesenharCantoneiras(cartao,
            new Color(0.35f, 0.92f, 1f, 0.8f), 16f, 2.5f);
        float pad = 14f;
        float largUtil = cartao.width - pad * 2f;
        float altUtil = cartao.height - 16f;
        float altCab = Mathf.Clamp(altUtil * 0.12f, 10f, 18f);
        float altNome = Mathf.Clamp(altUtil * 0.23f, 16f, 36f);
        float altSub = Mathf.Clamp(altUtil * 0.14f, 12f, 24f);
        float altBarra = Mathf.Clamp(
            (altUtil - altCab - altNome - altSub) / 3f, 9f, 26f);
        float y = cartao.y + 8f;

        GUIStyle stCab = CriarEstiloLobby(estiloHeaderTexto);
        stCab.fontSize = FonteTexto(11f);
        stCab.alignment = TextAnchor.MiddleLeft;
        stCab.normal.textColor = new Color(0.75f, 0.95f, 1f);
        DesenharLabelLobby(new Rect(cartao.x + pad, y, largUtil,
            altCab), "STATUS DO LÍDER ATIVO", stCab);
        y += altCab;

        GUIStyle stNome = CriarEstiloLobby(estiloHeaderTexto);
        stNome.fontSize = Mathf.RoundToInt(27f * OpcoesOrbit.FatorTexto);
        stNome.alignment = TextAnchor.MiddleLeft;
        stNome.normal.textColor = Color.white;
        AjustarFonteParaCaber(stNome, liderEq.nome.ToUpper(),
            largUtil, 13);
        DesenharLabelLobby(new Rect(cartao.x + pad, y, largUtil,
            altNome), liderEq.nome.ToUpper(), stNome);
        y += altNome;

        GUIStyle stSub = CriarEstiloLobby(estiloHeaderTexto);
        stSub.fontSize = Mathf.RoundToInt(14f * OpcoesOrbit.FatorTexto);
        stSub.alignment = TextAnchor.MiddleLeft;
        stSub.normal.textColor = new Color(0.72f, 0.88f, 1f);
        string classe = liderEq.faccaoTag == "Inicial"
            ? "Caça Estelar" : liderEq.faccaoTag;
        string textoSub = "Skin: " + skinEq.nome +
            "   •   Classe: " + classe;
        AjustarFonteParaCaber(stSub, textoSub, largUtil, 9);
        DesenharLabelLobby(new Rect(cartao.x + pad, y, largUtil,
            altSub), textoSub, stSub);
        y += altSub;

        DesenharBarraAtributo(new Rect(cartao.x + pad, y,
            largUtil, altBarra), "VELOCIDADE",
            liderEq.velocidadeVoo / 18.5f);
        DesenharBarraAtributo(new Rect(cartao.x + pad, y + altBarra,
            largUtil, altBarra), "ESCUDO",
            liderEq.vidaMaxima / 540f);
        DesenharBarraAtributo(new Rect(cartao.x + pad,
            y + altBarra * 2f, largUtil, altBarra), "POTÊNCIA",
            liderEq.danoTiro / 48f);
    }

    private void DesenharLobbyNovo(float w, float h, PerfilManager perfil)
    {
        slotAbertoParaTroca = -1;
        DadosLider liderEq = perfil.ObterLiderEquipado();
        DadosSkin skinEq = perfil.ObterSkinEquipada();
        Color corAnt = GUI.color;
        float margem = 40f;

        float altBarra = 64f; // barra desenhada por cima, fixa

        // ---- Nave equipada grande à direita sobre a plataforma ----
        float cxNave = w * 0.70f;
        float largVitrine = Mathf.Min(w * 0.52f, 820f);
        Rect vitrine = new Rect(cxNave - largVitrine / 2f,
            altBarra + h * 0.06f, largVitrine, h * 0.58f);
        DesenharVitrineGrandeLobby(vitrine, perfil, liderEq, skinEq);

        // ---- Cartão do personagem embaixo à esquerda ----
        float largCartao = Mathf.Clamp(w * 0.34f, 380f, 520f);
        float altCartao = 196f;
        Rect cartao = new Rect(margem, h - margem - altCartao,
            largCartao, altCartao);
        GUI.color = new Color(0.02f, 0.06f, 0.12f,
            OpcoesOrbit.altoContraste ? 0.94f : 0.78f);
        GUI.DrawTexture(cartao, texBranca);
        GUI.color = Color.white;
        DesenharBordaRetangulo(cartao,
            new Color(0.30f, 0.85f, 1f, 0.65f), 1.5f);
        DesenharCantoneiras(cartao,
            new Color(0.35f, 0.92f, 1f, 0.95f), 20f, 3f);

        GUIStyle stNome = CriarEstiloLobby(estiloHeaderTexto);
        stNome.fontSize = Mathf.RoundToInt(27f * OpcoesOrbit.FatorTexto);
        stNome.alignment = TextAnchor.MiddleLeft;
        stNome.normal.textColor = Color.white;
        AjustarFonteParaCaber(stNome, liderEq.nome.ToUpper(),
            cartao.width - 44f, 14);
        DesenharLabelLobby(new Rect(cartao.x + 22f, cartao.y + 16f,
            cartao.width - 44f, 36f), liderEq.nome.ToUpper(), stNome);

        GUIStyle stSub = CriarEstiloLobby(estiloHeaderTexto);
        stSub.fontSize = Mathf.RoundToInt(14f * OpcoesOrbit.FatorTexto);
        stSub.alignment = TextAnchor.MiddleLeft;
        stSub.normal.textColor = new Color(0.72f, 0.88f, 1f);
        string classe = liderEq.faccaoTag == "Inicial"
            ? "Caça Estelar" : liderEq.faccaoTag;
        string textoSub = "Skin: " + skinEq.nome +
            "   •   Classe: " + classe;
        AjustarFonteParaCaber(stSub, textoSub, cartao.width - 44f, 10);
        DesenharLabelLobby(new Rect(cartao.x + 22f, cartao.y + 54f,
            cartao.width - 44f, 24f), textoSub, stSub);

        // Atributos reais normalizados pelo maior do catálogo
        // (velocidadeVoo máx. 18,5; vidaMaxima máx. 540;
        // danoTiro máx. 48 — conferidos no PerfilManager).
        float yBarra = cartao.y + 92f;
        DesenharBarraAtributo(new Rect(cartao.x + 22f, yBarra,
            cartao.width - 44f, 26f), "VELOCIDADE",
            liderEq.velocidadeVoo / 18.5f);
        DesenharBarraAtributo(new Rect(cartao.x + 22f, yBarra + 30f,
            cartao.width - 44f, 26f), "ESCUDO",
            liderEq.vidaMaxima / 540f);
        DesenharBarraAtributo(new Rect(cartao.x + 22f, yBarra + 60f,
            cartao.width - 44f, 26f), "POTÊNCIA",
            liderEq.danoTiro / 48f);

        // ---- JOGAR grande embaixo à direita ----
        float largJogar = Mathf.Clamp(w * 0.24f, 300f, 400f);
        float altJogar = 96f;
        Rect btnJogar = new Rect(w - margem - largJogar,
            h - margem - altJogar, largJogar, altJogar);
        bool hoverJogar = btnJogar.Contains(Event.current.mousePosition);
        if (hoverJogar && MouseMexeu()) indiceBotaoLobby = 0;
        bool focadoJogar = indiceBotaoLobby == 0;
        bool clicouJogar = BotaoComSom(btnJogar,
            GUIContent.none, GUIStyle.none);
        // Placa desenhada do JOGAR (kit Botoes/BotaoJogar_*),
        // quando o PNG existir: normal no vidro escuro, focada
        // acesa no foco/hover, com ícone e texto do código por
        // cima. Sem o kit, fica o retângulo desenhado por código,
        // como antes (fallback). Clique e foco não mudam.
        Texture2D placaJogar = (focadoJogar || hoverJogar)
            ? (ObterBotaoDesenhado("BotaoJogar_Focado") ??
               ObterBotaoDesenhado("BotaoJogar_Normal"))
            : ObterBotaoDesenhado("BotaoJogar_Normal");
        if (placaJogar != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(btnJogar, placaJogar,
                ScaleMode.StretchToFill, true);
        }
        else
        {
            GUI.color = focadoJogar || hoverJogar
                ? new Color(0.08f, 0.30f, 0.45f, 0.95f)
                : new Color(0.03f, 0.12f, 0.22f, 0.88f);
            GUI.DrawTexture(btnJogar, texBranca);
            GUI.color = Color.white;
            DesenharBordaRetangulo(btnJogar, new Color(0.30f, 0.90f, 1f,
                focadoJogar || hoverJogar ? 1f : 0.55f), 2f);
            DesenharCantoneiras(btnJogar, new Color(0.35f, 0.95f, 1f,
                focadoJogar || hoverJogar ? 1f : 0.65f), 24f, 3f);
        }
        DesenharBordaFoco(btnJogar, focadoJogar || hoverJogar);

        Texture2D icJogar = ObterIconeKit("Icone_Jogar");
        float xTextoJogar = btnJogar.x + 28f;
        if (icJogar != null)
        {
            GUI.DrawTexture(new Rect(btnJogar.x + 22f,
                btnJogar.center.y - 26f, 52f, 52f), icJogar,
                ScaleMode.ScaleToFit, true);
            xTextoJogar = btnJogar.x + 88f;
        }
        GUIStyle stJogar = CriarEstiloLobby(estiloHeaderTexto);
        stJogar.fontSize = Mathf.RoundToInt(38f * OpcoesOrbit.FatorTexto);
        stJogar.alignment = TextAnchor.MiddleLeft;
        stJogar.normal.textColor = Color.white;
        DesenharLabelLobby(new Rect(xTextoJogar, btnJogar.y + 10f,
            btnJogar.xMax - xTextoJogar - 16f, 48f), "JOGAR", stJogar);
        GUIStyle stRapida = CriarEstiloLobby(estiloHeaderTexto);
        stRapida.fontSize = Mathf.RoundToInt(14f * OpcoesOrbit.FatorTexto);
        stRapida.alignment = TextAnchor.MiddleLeft;
        stRapida.normal.textColor = new Color(0.65f, 0.90f, 1f);
        DesenharLabelLobby(new Rect(xTextoJogar + 2f,
            btnJogar.yMax - 34f,
            btnJogar.xMax - xTextoJogar - 16f, 24f),
            "P A R T I D A   R Á P I D A", stRapida);

        if (clicouJogar)
        {
            focoEscolherModo = 0;
            telaAtual = TelaMenu.EscolherModo;
        }

        GUI.color = corAnt;
    }

    // Painel de vidro leve e mais claro, borda ciano discreta e a
    // nave equipada flutuando bem grande sobre plataforma holográfica
    // de anéis ciano. No alto contraste o fundo volta a escurecer
    // para o texto continuar legível sobre qualquer fundo.
    private void DesenharVitrineGrandeLobby(Rect area, PerfilManager perfil,
        DadosLider liderEq, DadosSkin skinEq)
    {
        Color corAnt = GUI.color;
        bool reduzir = OpcoesOrbit.reduzirClaroes;
        float t = Time.unscaledTime;

        // Sem painel: a nave fica direto no hangar, sobre a
        // plataforma pintada no fundo (referência). No alto
        // contraste, um véu escuro leve atrás só para leitura.
        if (OpcoesOrbit.altoContraste)
        {
            GUI.color = new Color(0.04f, 0.09f, 0.16f, 0.55f);
            GUI.DrawTexture(area, texBranca);
            GUI.color = Color.white;
        }

        // Área da nave: quase o painel inteiro.
        Rect areaNave = new Rect(area.x + 20f, area.y + 10f,
            area.width - 40f, area.height - 20f);
        float cx = areaNave.center.x;
        float basePlataforma = areaNave.yMax - areaNave.height * 0.10f;

        // Halo atrás da nave + plataforma holográfica (anéis achatados).
        if (texBrilhoCircular != null)
        {
            float pulso = reduzir ? 0.30f
                : 0.30f + 0.10f * Mathf.Sin(t * 1.8f);
            float halo = Mathf.Min(areaNave.width, areaNave.height) * 1.05f;
            GUI.color = new Color(0.20f, 0.75f, 1f,
                pulso * (OpcoesOrbit.altoContraste ? 0.6f : 1f));
            GUI.DrawTexture(new Rect(cx - halo / 2f,
                areaNave.center.y - halo / 2f, halo, halo), texBrilhoCircular);

            float largPlat = areaNave.width * 0.72f;
            for (int anel = 0; anel < 3; anel++)
            {
                float f = 1f - anel * 0.22f;
                float altAnel = largPlat * f * 0.16f;
                GUI.color = new Color(0.25f, 0.90f, 1f,
                    (0.55f - anel * 0.13f) *
                    (OpcoesOrbit.altoContraste ? 0.7f : 1f));
                GUI.DrawTexture(new Rect(cx - largPlat * f / 2f,
                    basePlataforma - altAnel / 2f,
                    largPlat * f, altAnel), texBrilhoCircular);
            }
        }
        GUI.color = Color.white;

        Texture texModelo3D = ObterTexturaVitrine3D();
        Texture2D texRetrato = ObterRetratoLider(liderEq.id);
        if (texModelo3D != null)
        {
            GUI.DrawTexture(areaNave, texModelo3D,
                ScaleMode.ScaleToFit, true);
        }
        else if (texRetrato != null)
        {
            float lado = Mathf.Min(areaNave.width, areaNave.height) * 0.92f;
            GUI.DrawTexture(new Rect(cx - lado / 2f,
                areaNave.center.y - lado / 2f, lado, lado),
                texRetrato, ScaleMode.ScaleToFit);
        }

        GUI.color = corAnt;
    }

    private void DesenharConteudoAba(TelaMenu tela, float w, float h,
        PerfilManager perfil)
    {
        switch (tela)
        {
            case TelaMenu.Bolsa:
                DesenharTelaBolsaEstiloGrade(w, h, perfil);
                break;
            case TelaMenu.Loja:
                DesenharTelaLojaEstiloGrade(w, h, perfil);
                break;
            case TelaMenu.Progresso:
                DesenharTelaProgresso(w, h, perfil);
                break;
            case TelaMenu.Conquistas:
                DesenharTelaConquistas(w, h, perfil);
                break;
            default:
                DesenharLobbyNovo(w, h, perfil);
                break;
        }
    }

    // As 5 abas com a barra fixa por cima e o conteúdo deslizando:
    // durante a transição desenha a aba saindo e a entrando lado a
    // lado (só nesses ~0,35 s são 2 telas; fora isso, 1). O fundo
    // do hangar e a barra ficam parados; quem arrasta é o conteúdo.
    private void DesenharAbasDeslizantes(float w, float h,
        PerfilManager perfil)
    {
        Matrix4x4 matrizBase = GUI.matrix;
        if (TransicaoAbaAtiva())
        {
            // Clique/arrasto durante o deslize não acerta botão
            // nenhum das duas telas (estão deslocadas).
            EventType tipo = Event.current.type;
            if (tipo == EventType.MouseDown || tipo == EventType.MouseUp
                || tipo == EventType.MouseDrag
                || tipo == EventType.ScrollWheel)
                Event.current.Use();

            float progresso = Mathf.Clamp01(
                (Time.unscaledTime - inicioTransicaoAba)
                / DuracaoTransicaoAba);
            float suave = progresso * progresso
                * (3f - 2f * progresso);
            float deslocSaindo = -direcaoTransicaoAba * w * suave;
            float deslocEntrando = direcaoTransicaoAba * w
                * (1f - suave);

            GUI.matrix = matrizBase * Matrix4x4.TRS(
                new Vector3(deslocSaindo, 0f, 0f),
                Quaternion.identity, Vector3.one);
            DesenharConteudoAba(abaSaindo, w, h, perfil);

            GUI.matrix = matrizBase * Matrix4x4.TRS(
                new Vector3(deslocEntrando, 0f, 0f),
                Quaternion.identity, Vector3.one);
            DesenharConteudoAba(abaEntrando, w, h, perfil);

            GUI.matrix = matrizBase;
        }
        else
        {
            DesenharConteudoAba(telaAtual, w, h, perfil);
        }

        DesenharBarraSuperiorAbas(w, perfil);
    }

    private void DesenharMenusPrincipais(float w, float h, PerfilManager perfil)
    {
        if (telaAtual == TelaMenu.Titulo)
        {
            DesenharFundoEspacial(w, h, imagemFundoTitulo, true);

            Rect moldura = new Rect((w - 760f) / 2f, (h - 420f) / 2f, 760f, 420f);
            GUI.color = new Color(0.04f, 0.08f, 0.16f, 0.78f);
            GUI.DrawTexture(moldura, texBranca);
            DesenharBordaRetangulo(moldura, new Color(0.20f, 0.85f, 1f, 0.55f), 2f);
            DesenharCantoneiras(moldura,
                new Color(0.35f, 0.92f, 1f, 0.90f), 26f, 3f);

            DesenharTextoComSombra(new Rect(moldura.x, moldura.y + 42f, moldura.width, 70f), "ORBIT DOMINION", estiloLogoPrincipal);
            DesenharTextoComSombra(new Rect(moldura.x, moldura.y + 112f, moldura.width, 40f), "ETs  &  MUTANTES", estiloLogoSubtitulo);

            DesenharLabelCaber(new Rect(moldura.x + 60f, moldura.y + 165f, moldura.width - 120f, 30f),
                IdiomaOrbit.Traduzir("Ação • Estratégia em Tempo Real • Conquista de Bases"), estiloCardNormal);

            Rect btnIniciar = new Rect((w - 380f) / 2f, moldura.y + 225f, 380f, 64f);
            // Botão verde do kit desenhado (antes era o botão cinza
            // padrão do Unity, fora do padrão, com halo permanente).
            if (DesenharBotaoIniciarDestaque(btnIniciar,
                    "INICIAR JOGO", true))
            {
                perfil.CarregarPerfil();
                telaAtual = TelaMenu.Lobby;
                GameManager.Instance.AtualizarVisualVitrineLider();
            }

            return;
        }

        // INÍCIO/BOLSA/LOJA/PROGRESSO/CONQUISTAS: abas deslizantes
        // com a barra superior fixa.
        if (EhAbaCarrossel(telaAtual))
        {
            DesenharAbasDeslizantes(w, h, perfil);
            return;
        }

        // Sem barra superior MOEDAS/PATENTE/CONQUISTAS/RECORDE
        // (pedido do Edlu): só a informação da página.

        if (telaAtual == TelaMenu.EscolherModo)
        {
            slotAbertoParaTroca = -1;

            // Fundo do hangar escurecido atras, para os cards de
            // vidro escuro destacarem (como na referencia).
            Color corAntModos = GUI.color;
            GUI.color = new Color(0.01f, 0.03f, 0.07f,
                OpcoesOrbit.altoContraste ? 0.78f : 0.58f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), texBranca);
            GUI.color = corAntModos;

            // Placa central do titulo: ORBIT DOMINION pequeno acima
            // e MODOS DE JOGO grande dentro da placa.
            float largPlaca = 560f;
            Rect placa = new Rect((w - largPlaca) / 2f, 30f, largPlaca, 68f);
            // Placa desenhada do kit atrás do título (BotaoPadrao);
            // sem o PNG, fica a placa de vidro por código.
            Texture2D texPlacaTitulo =
                ObterBotaoDesenhado("BotaoPadrao_Normal");
            if (texPlacaTitulo != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(placa.x - 8f, placa.y - 6f,
                    placa.width + 16f, placa.height + 12f),
                    texPlacaTitulo, ScaleMode.StretchToFill, true);
            }
            else
            {
                GUI.color = new Color(0.03f, 0.09f, 0.16f, 0.92f);
                GUI.DrawTexture(placa, texBranca);
                GUI.color = Color.white;
                DesenharBordaRetangulo(placa, new Color(0.30f, 0.92f, 1f, 0.90f), 2f);
                DesenharCantoneiras(placa, new Color(0.30f, 0.92f, 1f, 1f), 22f, 3f);
            }

            GUIStyle estiloNomeJogo = new GUIStyle(estiloHeaderTexto);
            estiloNomeJogo.fontSize = Mathf.RoundToInt(13f * OpcoesOrbit.FatorTexto);
            estiloNomeJogo.alignment = TextAnchor.MiddleCenter;
            estiloNomeJogo.normal.textColor = new Color(0.75f, 0.93f, 1f);
            DesenharLabelCaber(new Rect(placa.x, 8f, placa.width, 22f),
                "O R B I T   D O M I N I O N", estiloNomeJogo);

            GUIStyle estiloTituloModos = new GUIStyle(estiloPainelTransparente);
            estiloTituloModos.fontSize = Mathf.RoundToInt(34f * OpcoesOrbit.FatorTexto);
            estiloTituloModos.alignment = TextAnchor.MiddleCenter;
            estiloTituloModos.normal.textColor = new Color(0.55f, 0.97f, 1f);
            DesenharLabelCaber(placa, IdiomaOrbit.Traduzir("MODOS DE JOGO"), estiloTituloModos);

            // 3 cards verticais de vidro escuro, centralizados.
            float largCard = 330f;
            float espaco = 36f;
            float totalLarg = largCard * 3f + espaco * 2f;
            float startX = (w - totalLarg) / 2f;
            float posY = 118f;
            float altCard = h - posY - 88f;

            if (DesenharCardModoVertical(
                new Rect(startX, posY, largCard, altCard),
                0,
                "LIVRE",
                "BATALHA PERSONALIZADA",
                "5 mapas diferentes, escolha a dificuldade e ganhe recompensa em moedas.",
                2,
                ObterArteModo(0, imgCardBatalhaLivre)))
            {
                focoBatalhaLivre = 0;
                telaAtual = TelaMenu.PrepBatalhaLivre;
            }

            if (DesenharCardModoVertical(
                new Rect(startX + largCard + espaco, posY, largCard, altCard),
                1,
                "CAMPANHA",
                "MODO HISTÓRIA",
                "Fácil, Normal e Avançado: 30 fases por nível, subchefe e chefe a cada 5, cada um com mapa próprio.",
                3,
                ObterArteModo(1, imgCardTorreFases)))
            {
                // Continua de onde parou (maior nível liberado).
                difSelecionada = perfil.NivelTorreEstaLiberado(2) ? 2
                    : (perfil.NivelTorreEstaLiberado(1) ? 1 : 0);
                faseSelecionada = Mathf.Clamp(
                    perfil.faseCampanhaDesbloqueada[difSelecionada], 1, 30);
                telaAtual = TelaMenu.PrepCampanha;
            }

            if (DesenharCardModoVertical(
                new Rect(startX + (largCard + espaco) * 2f, posY, largCard, altCard),
                2,
                "SOBREVIVÊNCIA",
                "DEFESA DE BASE",
                "Prepare-se antes de cada onda em 5 mapas de cerco e bata o seu recorde.",
                5,
                ObterArteModo(2, imgCardSobrevivencia)))
            {
                focoSobrevivencia = mapaSobrevSelecionado;
                telaAtual = TelaMenu.PrepSobrevivencia;
            }

            // VOLTAR embaixo, centralizado, com o prompt na frente
            // dentro do botao ([B] controle / [ESC] teclado).
            Rect btnVoltarLobby = new Rect((w - 210f) / 2f, h - 76f, 210f, 68f);
            if (DesenharBotaoVoltarDesenhado(btnVoltarLobby,
                focoEscolherModo == 3, 3))
                telaAtual = TelaMenu.Lobby;
        }

        else if (telaAtual == TelaMenu.PrepBatalhaLivre)
        {
            // Layout da referencia (sem barra superior nem guia WASD):
            // esquerda, cenario no centro, personagem/skin/status a
            // direita, esquadra 5 slots embaixo, INICIAR grande e
            // VOLTAR pintado. Tudo proporcional: nao corta em
            // nenhuma resolucao (antes era fixo e estourava em 720p).
            if (DesenharTituloModo(w, "MODO LIVRE — CONFIGURAR PARTIDA"))
                telaAtual = TelaMenu.EscolherModo;

            DadosLider liderEq = perfil.ObterLiderEquipado();
            DadosSkin skinEq = perfil.ObterSkinEquipada();

            float margemX = Mathf.Clamp(w * 0.016f, 14f, 28f);
            float painelY = 68f;
            float rodapeH = 54f;
            float slotsH = Mathf.Clamp(h * 0.185f, 118f, 176f);
            float painelH = h - painelY - slotsH - rodapeH - 22f;
            float latLarg = Mathf.Clamp(w * 0.215f, 236f, 360f);
            float slotsY = painelY + painelH + 8f;

            GUIStyle estiloSecao = new GUIStyle(estiloHeaderTexto);
            estiloSecao.fontSize = FonteTexto(15f);
            estiloSecao.alignment = TextAnchor.MiddleCenter;
            estiloSecao.normal.textColor = new Color(0.75f, 0.96f, 1f);

            // ---------- esquerda: 1. selecao de mapa + dificuldade ----------
            Rect painelEsq = new Rect(margemX, painelY, latLarg, painelH);
            DesenharPainelVidroEscuro(painelEsq, new Color(0.18f, 0.85f, 1f));
            DesenharCantoneiras(painelEsq, new Color(0.35f, 0.92f, 1f, 0.8f), 20f, 2.5f);
            DesenharLabelCaber(new Rect(painelEsq.x, painelEsq.y + 6f, painelEsq.width, 24f),
                IdiomaOrbit.Traduzir("1. SELEÇÃO DE MAPA"), estiloSecao);

            string[] nomesMapas = { "Mapa 1: Planície", "Mapa 2: Deserto", "Mapa 3: Base Lunar", "Mapa 4: Pântano", "Mapa 5: Cratera" };
            float areaMapasY = painelEsq.y + 34f;
            float altMapa = (painelEsq.yMax - 10f - areaMapasY - 4f * 7f) / 5f;
            for (int m = 0; m < 5; m++)
            {
                Rect rMapa = new Rect(painelEsq.x + 12f,
                    areaMapasY + m * (altMapa + 7f),
                    painelEsq.width - 24f, altMapa);
                bool hoverM = rMapa.Contains(Event.current.mousePosition);
                if (hoverM && MouseMexeu()) focoBatalhaLivre = m;
                bool selM = (mapaLivreSelecionado == m);
                bool focadoM = (focoBatalhaLivre == m);
                if (BotaoComSom(rMapa, GUIContent.none, GUIStyle.none))
                {
                    mapaLivreSelecionado = m;
                    focoBatalhaLivre = m;
                }
                DesenharPlacaModo(rMapa, focadoM || hoverM);
                Texture2D arteMapa = ObterCenarioBioma(m);
                if (arteMapa != null)
                {
                    Color corAntMapa = GUI.color;
                    GUI.color = selM || focadoM || hoverM
                        ? Color.white
                        : new Color(0.82f, 0.86f, 0.92f, 1f);
                    GUI.DrawTexture(new Rect(rMapa.x + 3f, rMapa.y + 3f,
                        rMapa.width - 6f, rMapa.height - 6f), arteMapa,
                        ScaleMode.ScaleAndCrop);
                    // Faixa escura embaixo pra o nome ler sobre a arte.
                    GUI.color = new Color(0.02f, 0.05f, 0.09f, 0.62f);
                    GUI.DrawTexture(new Rect(rMapa.x + 3f,
                        rMapa.yMax - 33f, rMapa.width - 6f, 30f),
                        texBranca);
                    GUI.color = corAntMapa;
                }
                GUIStyle stItem = new GUIStyle(estiloHeaderTexto);
                stItem.fontSize = FonteTexto(14f);
                stItem.alignment = TextAnchor.MiddleLeft;
                stItem.normal.textColor = Color.white;
                AjustarFonteParaCaber(stItem, nomesMapas[m],
                    rMapa.width - 52f, 10);
                DesenharLabelCaber(new Rect(rMapa.x + 12f, rMapa.yMax - 33f,
                    rMapa.width - 52f, 30f), IdiomaOrbit.Traduzir(nomesMapas[m]), stItem);
                if (selM)
                {
                    GUIStyle stCheck = new GUIStyle(estiloHeaderTexto);
                    stCheck.fontSize = FonteTexto(18f);
                    stCheck.normal.textColor = new Color(0.35f, 1f, 0.55f);
                    DesenharLabelCaber(new Rect(rMapa.xMax - 36f,
                        rMapa.yMax - 34f, 28f, 30f), "✓", stCheck);
                    DesenharBordaRetangulo(rMapa,
                        new Color(0.45f, 0.95f, 1f, 0.95f), 2f);
                }
                if (focadoM)
                {
                    GUIStyle stSetaMapa = new GUIStyle(estiloHeaderTexto);
                    stSetaMapa.fontSize = FonteTexto(16f);
                    stSetaMapa.normal.textColor =
                        new Color(0.45f, 0.95f, 1f);
                    DesenharLabelCaber(new Rect(rMapa.x - 4f, rMapa.y,
                        16f, rMapa.height), "►", stSetaMapa);
                }
            }

            Rect painelDif = new Rect(margemX, slotsY, latLarg, slotsH);
            DesenharPainelVidroEscuro(painelDif, new Color(0.18f, 0.85f, 1f));
            DesenharCantoneiras(painelDif,
                new Color(0.35f, 0.92f, 1f, 0.8f), 18f, 2.5f);
            float difY = painelDif.y + 6f;
            GUIStyle stDifTit = new GUIStyle(estiloSecao);
            stDifTit.fontSize = FonteTexto(13f);
            DesenharLabelCaber(new Rect(painelDif.x, difY, painelDif.width, 20f),
                IdiomaOrbit.Traduzir("DIFICULDADE"), stDifTit);
            string[] nomesDif = { "FÁCIL", "NORMAL", "AVANÇADO" };
            Color[] coresDif =
            {
                new Color(0.22f, 0.90f, 0.48f),
                new Color(0.95f, 0.78f, 0.25f),
                new Color(1.00f, 0.35f, 0.30f)
            };
            float largDif = (painelDif.width - 24f - 8f) / 3f;
            float altDif = Mathf.Clamp(slotsH - 74f, 28f, 44f);
            for (int d = 0; d < 3; d++)
            {
                Rect rDif = new Rect(painelDif.x + 12f + d * (largDif + 4f),
                    difY + 26f, largDif, altDif);
                bool hoverD = rDif.Contains(Event.current.mousePosition);
                if (hoverD && MouseMexeu()) focoBatalhaLivre = 5 + d;
                bool selD = (difLivreSelecionada == d);
                if (BotaoComSom(rDif, GUIContent.none, GUIStyle.none))
                {
                    difLivreSelecionada = d;
                    focoBatalhaLivre = 5 + d;
                }
                // Botao desenhado por dificuldade/estado (kit novo);
                // sem PNG cai na placa + tinta por codigo.
                string[] sufixosDif = { "Facil", "Normal", "Dificil" };
                bool focD = focoBatalhaLivre == 5 + d || hoverD;
                string estadoDif = selD ? "Selecionado"
                    : (focD ? "Focado" : "Normal");
                if (!DesenharPecaKit("BotaoDif" + sufixosDif[d]
                        + "_" + estadoDif, rDif))
                {
                    DesenharPlacaModo(rDif, focD);
                    if (selD)
                    {
                        Color corAntDif = GUI.color;
                        GUI.color = new Color(coresDif[d].r, coresDif[d].g,
                            coresDif[d].b, 0.30f);
                        GUI.DrawTexture(new Rect(rDif.x + 3f, rDif.y + 3f,
                            rDif.width - 6f, rDif.height - 6f), texBranca);
                        GUI.color = corAntDif;
                        DesenharBordaRetangulo(rDif, coresDif[d], 2.5f);
                    }
                }
                GUIStyle stDif = new GUIStyle(estiloHeaderTexto);
                stDif.fontSize = FonteTexto(13f);
                stDif.normal.textColor = selD ? Color.white
                    : coresDif[d];
                string txtDifBtn = (selD ? "✓ " : "") + nomesDif[d];
                AjustarFonteParaCaber(stDif, txtDifBtn,
                    rDif.width - 6f, 9);
                DesenharLabelCaber(rDif, IdiomaOrbit.Traduzir(txtDifBtn), stDif);
            }
            Rect rPilRec = new Rect(painelDif.x + 12f,
                difY + 30f + altDif, painelDif.width - 24f, 30f);
            if (!DesenharPecaKit("PilulaRecompensa", rPilRec))
            {
                Color corAntRec = GUI.color;
                GUI.color = new Color(0.16f, 0.11f, 0.02f, 0.92f);
                GUI.DrawTexture(rPilRec, texBranca);
                GUI.color = corAntRec;
                DesenharBordaRetangulo(rPilRec,
                    new Color(1f, 0.80f, 0.30f, 0.75f), 1.5f);
            }
            GUIStyle stRecomp = new GUIStyle(estiloHeaderTexto);
            stRecomp.fontSize = FonteTexto(13f);
            stRecomp.fontStyle = FontStyle.Normal;
            stRecomp.normal.textColor = new Color(1f, 0.88f, 0.45f);
            string txtRecomp = "Vitória: +"
                + GameManager.RecompensaMoedasLivre(
                    difLivreSelecionada) + " MOEDAS";
            DesenharTextoComIconeKit(rPilRec,
                "Icone_Moeda", txtRecomp, txtRecomp, stRecomp);

            // ---------- centro: cenario ----------
            float centroX = painelEsq.xMax + 14f;
            float centroLarg = w - (margemX + latLarg + 14f) * 2f;
            Rect painelCentro = new Rect(centroX, painelY, centroLarg, painelH);
            DesenharPreviewCentralBatalhaLivre(painelCentro, perfil,
                nomesMapas[mapaLivreSelecionado],
                nomesDif[difLivreSelecionada], coresDif[difLivreSelecionada]);
            DesenharCantoneiras(painelCentro,
                new Color(0.35f, 0.92f, 1f, 0.8f), 20f, 2.5f);

            // ---------- direita: 2. personagem e skin ----------
            Rect painelDir = new Rect(w - margemX - latLarg, painelY, latLarg, painelH);
            DesenharPainelVidroEscuro(painelDir, new Color(0.18f, 0.85f, 1f));
            DesenharCantoneiras(painelDir, new Color(0.35f, 0.92f, 1f, 0.8f), 20f, 2.5f);
            DesenharLabelCaber(new Rect(painelDir.x, painelDir.y + 6f, painelDir.width, 24f),
                IdiomaOrbit.Traduzir("2. PERSONAGEM E SKIN"), estiloSecao);

            // Sem ABRIR BOLSA (pedido do Edlu): os 3 blocos que
            // sobram dividem a altura toda, sem buraco.
            float linhaDirH = (painelH - 40f - 2f * 10f) / 3f;
            Rect rBtnPers = new Rect(painelDir.x + 12f, painelDir.y + 34f,
                painelDir.width - 24f, linhaDirH);
            int dirPers = DesenharSeletorModoLivre(rBtnPers,
                "TROCAR PERSONAGEM", liderEq.nome, null, 8, 58f);
            if (dirPers < 0) TrocarAnteriorLiderDesbloqueado(perfil);
            else if (dirPers > 0) TrocarProximoLiderDesbloqueado(perfil);
            Texture2D retratoPers = ObterRetratoLider(liderEq.id);
            if (retratoPers != null)
                GUI.DrawTexture(new Rect(rBtnPers.x + 24f,
                    rBtnPers.y + 6f, 52f, rBtnPers.height - 12f),
                    retratoPers, ScaleMode.ScaleToFit, true);

            Rect rBtnSkin = new Rect(painelDir.x + 12f,
                rBtnPers.yMax + 10f, painelDir.width - 24f, linhaDirH);
            string raridadeSkin = skinEq.preco <= 0 ? "COMUM"
                : (skinEq.preco <= 250 ? "RARA"
                : (skinEq.preco <= 650 ? "ÉPICA" : "LENDÁRIA"));
            int dirSkin = DesenharSeletorModoLivre(rBtnSkin,
                "TROCAR SKIN", skinEq.nome, raridadeSkin, 9, 58f);
            if (dirSkin < 0) TrocarAnteriorSkinDesbloqueada(perfil);
            else if (dirSkin > 0) TrocarProximaSkinDesbloqueada(perfil);
            Color corAntSkin = GUI.color;
            GUI.color = skinEq.corSkin;
            float ladoAmostra = Mathf.Min(44f, rBtnSkin.height - 24f);
            Rect rAmostraSkin = new Rect(rBtnSkin.x + 28f,
                rBtnSkin.center.y - ladoAmostra * 0.5f,
                ladoAmostra, ladoAmostra);
            GUI.DrawTexture(rAmostraSkin, texBranca);
            GUI.color = corAntSkin;
            DesenharBordaRetangulo(rAmostraSkin,
                new Color(1f, 1f, 1f, 0.5f), 1f);

            Rect rInfoEquip = new Rect(painelDir.x + 12f,
                rBtnSkin.yMax + 10f, painelDir.width - 24f, linhaDirH);
            // Mesmo cartao da tela inicial, sem PERSONALIZAR.
            DesenharCartaoStatusLider(rInfoEquip, liderEq, skinEq);
            // ---------- embaixo: esquadra 5 slots largos ----------
            // Painel da esquadra cobre centro+direita; a caixa da
            // dificuldade ocupa o canto esquerdo, como na referencia.
            float largGrupo = w - margemX - centroX;
            Rect painelSlots = new Rect(centroX, slotsY,
                largGrupo, slotsH);
            DesenharPainelVidroEscuro(painelSlots, new Color(0.18f, 0.85f, 1f));
            DesenharCantoneiras(painelSlots,
                new Color(0.35f, 0.92f, 1f, 0.8f), 18f, 2.5f);
            GUIStyle stTituloSlots = new GUIStyle(estiloHeaderTexto);
            stTituloSlots.fontSize = FonteTexto(13f);
            stTituloSlots.alignment = TextAnchor.MiddleLeft;
            stTituloSlots.normal.textColor = new Color(0.85f, 0.96f, 1f);
            DesenharLabelCaber(new Rect(painelSlots.x + 14f, painelSlots.y + 4f,
                painelSlots.width - 28f, 20f),
                IdiomaOrbit.Traduzir("≫ ESQUADRA DE COMBATE"),
                stTituloSlots);

            float largSlot = (largGrupo - 36f - 4f * 12f) / 5f;
            float altSlot = slotsH - 34f;
            int slotParaTooltip = -1;
            Rect rectSlotTooltip = Rect.zero;
            for (int s = 0; s < 5; s++)
            {
                DadosTropaCatalogo tSlot = perfil.ObterTropaNoSlot(s);
                Rect rSlot = new Rect(painelSlots.x + 18f +
                    s * (largSlot + 12f), painelSlots.y + 26f,
                    largSlot, altSlot);
                bool hoverS = rSlot.Contains(Event.current.mousePosition);
                if (hoverS && MouseMexeu()) focoBatalhaLivre = 10 + s;
                bool focadoS = (focoBatalhaLivre == 10 + s);
                bool abertoS = (slotAbertoParaTroca == s);
                // Tooltip so com o mouse SOBRE o slot ou com o foco
                // do CONTROLE nele. Antes bastava o foco guardado:
                // no PC o mouse saia do slot, o foco ficava e o
                // tooltip (SOLDADO) continuava aberto na tela.
                if (hoverS || (focadoS && ultimoFoiControle
                        && slotAbertoParaTroca == -1))
                {
                    slotParaTooltip = s;
                    rectSlotTooltip = rSlot;
                }
                if (BotaoComSom(rSlot, GUIContent.none, GUIStyle.none))
                {
                    focoBatalhaLivre = 10 + s;
                    slotAbertoParaTroca = abertoS ? -1 : s;
                    focoGavetaTropa = 0;
                }
                DesenharCardTropaLargo(rSlot, tSlot,
                    abertoS ? new Color(0.14f, 0.36f, 0.52f, 0.96f)
                        : ((focadoS || hoverS)
                            ? new Color(0.12f, 0.28f, 0.42f, 0.96f)
                            : new Color(0.05f, 0.09f, 0.15f, 0.94f)),
                    "POSIÇÃO " + (s + 1),
                    focadoS || abertoS);
            }

            // ---------- rodape: VOLTAR pintado + INICIAR grande ----------
            float rodapeY = h - rodapeH - 6f;
            Rect btnVoltarBL = new Rect(margemX, rodapeY - 4f, 196f, 56f);
            bool hoverVoltarBL = btnVoltarBL.Contains(Event.current.mousePosition);
            if (hoverVoltarBL && MouseMexeu()) focoBatalhaLivre = 17;
            if (DesenharBotaoVoltarDesenhado(btnVoltarBL,
                hoverVoltarBL || focoBatalhaLivre == 17, -1))
                telaAtual = TelaMenu.EscolherModo;

            Rect btnIniciarBL = new Rect((w - 460f) / 2f, rodapeY,
                460f, 48f);
            bool hoverIniciarBL = btnIniciarBL.Contains(Event.current.mousePosition);
            if (hoverIniciarBL && MouseMexeu()) focoBatalhaLivre = 15;
            if (DesenharBotaoIniciarDestaque(btnIniciarBL,
                "INICIAR MODO LIVRE!",
                focoBatalhaLivre == 15 || hoverIniciarBL))
                GameManager.Instance.IniciarModoBatalhaLivre(
                    mapaLivreSelecionado, difLivreSelecionada);

            if (slotParaTooltip >= 0 && slotAbertoParaTroca == -1)
            {
                DadosTropaCatalogo tropaTip =
                    perfil.ObterTropaNoSlot(slotParaTooltip);
                DesenharTooltipAtributosTropa(rectSlotTooltip, tropaTip, w);
            }

            // =========================================================
            // GAVETA DE TROCA RÁPIDA DE SOLDADO (QUANDO UM SLOT É CLICADO)
            // =========================================================
            if (slotAbertoParaTroca >= 0 && slotAbertoParaTroca < 5)
            {
                List<DadosTropaCatalogo> disponiveis = new List<DadosTropaCatalogo>();
                foreach (var tr in perfil.catalogoTropas)
                    if (perfil.PossuiTropa(tr.id)) disponiveis.Add(tr);

                // Mesmo card em pé da esquadra de baixo (retrato,
                // nome, energia e tempo), um para cada soldado
                // escolhível. Quem já está num slot aparece apagado
                // com o número do slot e não clica.
                float cardWGav = 116f;
                float cardHGav = 134f;
                float espacoGav = 10f;
                float larguraCards = disponiveis.Count * cardWGav
                    + Mathf.Max(0, disponiveis.Count - 1) * espacoGav;
                if (larguraCards > w - 150f && disponiveis.Count > 0)
                {
                    cardWGav = (w - 150f
                        - (disponiveis.Count - 1) * espacoGav)
                        / disponiveis.Count;
                    cardHGav = cardWGav * 134f / 116f;
                    larguraCards = disponiveis.Count * cardWGav
                        + (disponiveis.Count - 1) * espacoGav;
                }
                float gavetaW = larguraCards + 36f;
                float gavetaH = cardHGav + 52f;
                Rect rGaveta = new Rect((w - gavetaW) / 2f,
                    slotsY - gavetaH - 10f, gavetaW, gavetaH);

                GUI.color = new Color(0.04f, 0.09f, 0.16f, 0.97f);
                GUI.DrawTexture(rGaveta, texBranca);
                DesenharBordaRetangulo(rGaveta,
                    new Color(0.30f, 0.90f, 1f, 0.80f), 2f);
                GUI.color = Color.white;

                GUIStyle stTitGav = new GUIStyle(estiloHeaderTexto);
                stTitGav.fontSize = FonteTexto(13f);
                stTitGav.normal.textColor = new Color(0.75f, 0.96f, 1f);
                DesenharLabelCaber(new Rect(rGaveta.x, rGaveta.y + 8f,
                    rGaveta.width, 24f),
                    IdiomaOrbit.Traduzir("ESCOLHA O SOLDADO PARA A POSIÇÃO "
                    + (slotAbertoParaTroca + 1)
                    + Btn(" ([B] Fechar)", " ([ESC] Fechar)")), stTitGav);

                for (int i = 0; i < disponiveis.Count; i++)
                {
                    DadosTropaCatalogo tr = disponiveis[i];
                    int slotJa = ObterSlotOndeTropaEstaEquipada(perfil, tr.id);
                    bool jaEquipada = (slotJa != -1);

                    Rect rCardTropa = new Rect(
                        rGaveta.x + 18f + i * (cardWGav + espacoGav),
                        rGaveta.y + 38f, cardWGav, cardHGav);
                    bool hoverCard = rCardTropa.Contains(
                        Event.current.mousePosition);
                    if (hoverCard && MouseMexeu())
                        focoGavetaTropa = i;
                    bool focadoCard = (focoGavetaTropa == i);

                    if (!jaEquipada &&
                        BotaoComSom(rCardTropa, GUIContent.none, GUIStyle.none))
                    {
                        perfil.EquiparTropaNoSlot(slotAbertoParaTroca, tr.id);
                        slotAbertoParaTroca = -1;
                    }

                    DesenharCardTropaEmPe(rCardTropa, tr,
                        jaEquipada
                            ? new Color(0.05f, 0.07f, 0.10f, 0.94f)
                            : ((focadoCard || hoverCard)
                                ? new Color(0.12f, 0.28f, 0.42f, 0.96f)
                                : new Color(0.05f, 0.09f, 0.15f, 0.94f)),
                        jaEquipada ? new Color(0.55f, 0.60f, 0.65f)
                            : Color.white,
                        jaEquipada ? ("POSIÇÃO " + (slotJa + 1)) : "EQUIPAR",
                        focadoCard, false);

                    if (jaEquipada)
                    {
                        // Apaga o card de quem já está equipado.
                        GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.45f);
                        GUI.DrawTexture(rCardTropa, texBranca);
                        GUI.color = Color.white;
                    }
                }
            }
        }

        else if (telaAtual == TelaMenu.PrepCampanha)
        {
            // Layout da referencia: titulo+guia, niveis
            // Facil/Normal/Avancado, faixa de desbloqueio, grade
            // 5x2 de fases (cadeado, mini-chefe, chefe final),
            // VOLTAR pintado e JOGAR FASE grande. Proporcional,
            // sem cortar e sem dourado permanente.
            if (DesenharTituloModo(w, "CAMPANHA — SELEÇÃO DE FASE"))
                telaAtual = TelaMenu.EscolherModo;

            float margemX = Mathf.Clamp(w * 0.016f, 14f, 28f);
            float janW = Mathf.Min(w - margemX * 2f, 1240f);
            Rect janelaTorre = new Rect((w - janW) / 2f, 68f, janW,
                h - 68f - 14f);
            DesenharPainelVidroEscuro(janelaTorre, new Color(0.18f, 0.85f, 1f));
            DesenharCantoneiras(janelaTorre,
                new Color(0.35f, 0.92f, 1f, 0.8f), 24f, 3f);
            float pad = 22f;
            float conteudoW = janW - pad * 2f;

            string[] niveis = { "1. MODO FÁCIL", "2. MODO NORMAL", "3. MODO AVANÇADO" };
            Color[] coresNiveis =
            {
                new Color(0.22f, 0.90f, 0.48f),
                new Color(0.20f, 0.85f, 1.00f),
                new Color(1.00f, 0.35f, 0.28f)
            };
            float espacoAba = 14f;
            float largAba = (conteudoW - espacoAba * 2f) / 3f;
            Texture2D texCadeado = ObterBotaoDesenhado("Cadeado");
            for (int n = 0; n < 3; n++)
            {
                bool nivelLiberado = perfil.NivelTorreEstaLiberado(n);
                bool nivelAtivo = (difSelecionada == n);
                Rect rNivel = new Rect(janelaTorre.x + pad +
                    n * (largAba + espacoAba), janelaTorre.y + 16f,
                    largAba, 46f);
                bool hoverN = rNivel.Contains(Event.current.mousePosition);
                GUI.enabled = nivelLiberado;
                if (BotaoComSom(rNivel, GUIContent.none, GUIStyle.none) && nivelLiberado)
                {
                    difSelecionada = n;
                    faseSelecionada = perfil.faseCampanhaDesbloqueada[difSelecionada];
                }
                GUI.enabled = true;
                DesenharPlacaModo(rNivel, nivelAtivo || (hoverN && nivelLiberado));
                if (nivelAtivo)
                    DesenharBordaRetangulo(rNivel, coresNiveis[n], 2f);
                if (!nivelLiberado && texCadeado != null)
                {
                    Color corAntCad = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, 0.7f);
                    GUI.DrawTexture(new Rect(rNivel.x + 12f,
                        rNivel.center.y - 11f, 22f, 22f), texCadeado,
                        ScaleMode.ScaleToFit, true);
                    GUI.color = corAntCad;
                }
                GUIStyle stNiv = new GUIStyle(estiloHeaderTexto);
                stNiv.fontSize = FonteTexto(14f);
                stNiv.normal.textColor = !nivelLiberado
                    ? new Color(0.50f, 0.54f, 0.58f)
                    : (nivelAtivo ? Color.white
                        : new Color(0.80f, 0.86f, 0.92f));
                DesenharLabelCaber(rNivel, IdiomaOrbit.Traduzir(nivelLiberado
                    ? ((nivelAtivo ? "► " : "") + niveis[n])
                    : (niveis[n] + " [BLOQUEADO]")), stNiv);
            }

            string dicaDesbloqueio =
                (perfil.nivelCampanhaConcluido[difSelecionada] &&
                 difSelecionada < 2)
                ? "Nível concluído! O " +
                  niveis[difSelecionada + 1].Substring(3) +
                  " já está liberado — troque na aba acima" +
                  Btn(" (LB/RB).", ".")
                : !perfil.NivelTorreEstaLiberado(1)
                ? "Complete a Fase 30 do Modo Fácil para liberar o Modo Normal!"
                : (!perfil.NivelTorreEstaLiberado(2)
                    ? "Complete a Fase 30 do Modo Normal para liberar o Modo Avançado!"
                    : "Todos os níveis desbloqueados! Subchefe e chefe a cada 5 fases, mapa próprio de cada um.");
            Rect rDica = new Rect(janelaTorre.x + pad,
                janelaTorre.y + 72f, conteudoW, 30f);
            if (!DesenharPecaKit("FaixaCenarioModo", rDica))
                DesenharPlacaModo(rDica, false);
            GUIStyle stDica = new GUIStyle(estiloHeaderTexto);
            stDica.fontSize = FonteTexto(12f);
            stDica.fontStyle = FontStyle.Normal;
            stDica.normal.textColor = new Color(1f, 0.88f, 0.45f);
            DesenharLabelCaber(rDica, IdiomaOrbit.Traduzir("⚠ " + dicaDesbloqueio), stDica);

            int maxDesbloqueada = Mathf.Clamp(
                perfil.faseCampanhaDesbloqueada[Mathf.Clamp(difSelecionada, 0, 2)], 1, 30);
            string[] nomesCenarios = { "Planície", "Deserto", "Base Lunar", "Pântano", "Cratera" };
            float gradeY = janelaTorre.y + 114f;
            float rodapeH = 62f;
            float altGrade = janelaTorre.yMax - rodapeH - 10f - gradeY;
            float espacoCard = 12f;
            float largCardFase = (conteudoW - espacoCard * 4f) / 5f;
            float altCardFase = (altGrade - espacoCard) / 2f;

            int paginaCampanha = Mathf.Clamp((faseSelecionada - 1) / 10, 0, 2);
            for (int f = paginaCampanha * 10 + 1; f <= paginaCampanha * 10 + 10; f++)
            {
                int col = (f - 1) % 5;
                int lin = ((f - 1) % 10) / 5;
                bool liberada = (f <= maxDesbloqueada);
                bool selecionada = (faseSelecionada == f);
                bool ehMiniChefe = GameManager.EhSubchefeCampanha(f);
                bool ehChefeFinal = GameManager.EhChefeCampanha(f);
                bool faseConcluida =
                    perfil.FaseCampanhaJaConcluida(difSelecionada, f);
                // Mesmo mapa que a batalha gera (regra única).
                int idxMapa = GameManager.IndiceMapaCampanha(f);
                Rect rFase = new Rect(
                    janelaTorre.x + pad + col * (largCardFase + espacoCard),
                    gradeY + lin * (altCardFase + espacoCard),
                    largCardFase, altCardFase);
                bool hoverF = rFase.Contains(Event.current.mousePosition);
                if (liberada && hoverF && MouseMexeu())
                    faseSelecionada = f;
                GUI.enabled = liberada;
                if (BotaoComSom(rFase, GUIContent.none, GUIStyle.none) && liberada)
                    faseSelecionada = f;
                GUI.enabled = true;

                DesenharPlacaModo(rFase, selecionada || (hoverF && liberada), true);
                Color corCardTema = ehChefeFinal
                    ? new Color(1f, 0.35f, 0.30f)
                    : (ehMiniChefe ? new Color(1f, 0.78f, 0.25f)
                        : new Color(0.25f, 0.90f, 0.55f));
                if (selecionada)
                {
                    DesenharBordaRetangulo(rFase, corCardTema, 2.5f);
                    DesenharCantoneiras(rFase, corCardTema, 16f, 3f);
                }

                GUIStyle stNumFase = new GUIStyle(estiloHeaderTexto);
                stNumFase.fontSize = FonteTexto(16f);
                stNumFase.normal.textColor = !liberada
                    ? new Color(0.50f, 0.54f, 0.58f) : Color.white;
                DesenharLabelCaber(new Rect(rFase.x + 6f, rFase.y + 6f,
                    rFase.width - 12f, 24f),
                    IdiomaOrbit.Traduzir("FASE " + f + (liberada
                        ? ": " + (idxMapa >= 5 ? GameManager.NomesMapasChefe[idxMapa - 5] : nomesCenarios[idxMapa]).ToUpperInvariant()
                        : "")), stNumFase);

                float meioY = rFase.y + 34f;
                float meioH = rFase.height - 34f - 34f;
                if (liberada)
                {
                    Texture2D arteFase = ObterCenarioBioma(idxMapa >= 5 ? MapaTerrenoOrbit.BiomaBaseMapaChefe(idxMapa) : idxMapa);
                    if (arteFase != null)
                        GUI.DrawTexture(new Rect(rFase.x + 8f, meioY,
                            rFase.width - 16f, meioH * 0.72f), arteFase,
                            ScaleMode.ScaleAndCrop);
                    GUIStyle stRecompFase = new GUIStyle(estiloHeaderTexto);
                    stRecompFase.fontSize = FonteTexto(11f);
                    stRecompFase.fontStyle = FontStyle.Normal;
                    stRecompFase.normal.textColor =
                        new Color(1f, 0.88f, 0.45f);
                    Rect rPilFase = new Rect(rFase.x + 10f,
                        meioY + meioH * 0.72f + 1f, rFase.width - 20f,
                        Mathf.Max(20f, meioH * 0.28f - 2f));
                    DesenharPecaKit("PilulaRecompensa", rPilFase);
                    // Valor real da vitória (com bônus de chefe;
                    // repetir fase concluída paga 40%).
                    DesenharLabelCaber(rPilFase,
                        IdiomaOrbit.Traduzir((faseConcluida ? "Repetir: +" : "Recompensa: +") +
                        GameManager.RecompensaMoedasCampanha(
                            difSelecionada, f, !faseConcluida) +
                        " Moedas"), stRecompFase);
                }
                else if (texCadeado != null)
                {
                    float ladoCad = Mathf.Min(meioH * 0.72f, 64f);
                    Color corAntCad = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, 0.75f);
                    GUI.DrawTexture(new Rect(
                        rFase.center.x - ladoCad / 2f,
                        meioY + (meioH - ladoCad) / 2f, ladoCad, ladoCad),
                        texCadeado, ScaleMode.ScaleToFit, true);
                    GUI.color = corAntCad;
                }

                Rect rSelo = new Rect(rFase.x + 8f, rFase.yMax - 30f,
                    rFase.width - 16f, 22f);
                string nomeSelo = !liberada ? "SeloFase_Cinza"
                    : (ehChefeFinal ? "SeloFase_Vermelho"
                    : (ehMiniChefe ? "SeloFase_Dourado" : "SeloFase_Verde"));
                if (!DesenharPecaKit(nomeSelo, rSelo))
                {
                    Color corAntSelo = GUI.color;
                    GUI.color = !liberada
                        ? new Color(0.12f, 0.14f, 0.18f, 0.85f)
                        : new Color(corCardTema.r * 0.35f,
                            corCardTema.g * 0.35f, corCardTema.b * 0.35f, 0.92f);
                    GUI.DrawTexture(rSelo, texBranca);
                    GUI.color = corAntSelo;
                }
                GUIStyle stSelo = new GUIStyle(estiloHeaderTexto);
                stSelo.fontSize = FonteTexto(11f);
                stSelo.normal.textColor = !liberada
                    ? new Color(0.60f, 0.64f, 0.68f)
                    : (selecionada ? Color.white : corCardTema);
                string txtSelo = !liberada
                    ? ("BLOQUEADA" + (ehMiniChefe ? " • MINI-CHEFE"
                        : (ehChefeFinal ? " • CHEFE FINAL" : "")))
                    : (ehChefeFinal
                        ? (faseConcluida ? "CHEFE FINAL ✓" : "CHEFE FINAL")
                        : (ehMiniChefe
                            ? (faseConcluida ? "MINI-CHEFE ✓" : "MINI-CHEFE")
                            : (faseConcluida
                                ? (selecionada ? "► CONCLUÍDA" : "✓ CONCLUÍDA")
                                : (selecionada ? "► PRONTA" : "LIBERADA"))));
                DesenharLabelCaber(rSelo, IdiomaOrbit.Traduzir(txtSelo), stSelo);
            }

            float rodapeY = janelaTorre.yMax - rodapeH + 4f;
            Rect btnVoltarTorre = new Rect(janelaTorre.x + pad,
                rodapeY - 4f, 196f, 56f);
            bool hoverVoltarTorre = btnVoltarTorre.Contains(Event.current.mousePosition);
            if (DesenharBotaoVoltarDesenhado(btnVoltarTorre,
                hoverVoltarTorre, -1))
                telaAtual = TelaMenu.EscolherModo;

            Rect btnJogarFase = new Rect((w - 460f) / 2f,
                rodapeY, 460f, 48f);
            bool hoverJogarFase = btnJogarFase.Contains(Event.current.mousePosition);
            string labelJogar = "JOGAR FASE " + faseSelecionada +
                " (" + niveis[difSelecionada].Substring(3) + ")";
            if (DesenharBotaoIniciarDestaque(btnJogarFase, labelJogar,
                hoverJogarFase || ultimoFoiControle))
                GameManager.Instance.IniciarModoCampanha(
                    difSelecionada, faseSelecionada);
        }

        else if (telaAtual == TelaMenu.PrepSobrevivencia)
        {
            // Layout da referencia: titulo+guia, mapa de cerco +
            // recorde a esquerda, arena no centro, defesa/esquadra
            // a direita, INICIAR grande e VOLTAR pintado.
            // Proporcional, sem cortar, sem dourado permanente.
            if (DesenharTituloModo(w, "SOBREVIVÊNCIA — ARENA DE CERCO"))
                telaAtual = TelaMenu.EscolherModo;

            DadosLider liderEq = perfil.ObterLiderEquipado();
            DadosSkin skinEq = perfil.ObterSkinEquipada();

            float margemX = Mathf.Clamp(w * 0.016f, 14f, 28f);
            float painelY = 68f;
            float rodapeH = 54f;
            float painelH = h - painelY - rodapeH - 18f;
            float latLarg = Mathf.Clamp(w * 0.225f, 248f, 330f);

            string[] nomesMapasSob =
            {
                "Mapa 1: Planície", "Mapa 2: Deserto", "Mapa 3: Base Lunar",
                "Mapa 4: Pântano", "Mapa 5: Cratera"
            };
            string[] descFrentesSob =
            {
                "2 Frentes • Cerco Padrão", "2 Frentes • Calor Intenso",
                "3 Frentes • Baixa Gravidade", "3 Frentes • Névoa Tóxica",
                "4 Frentes • Cerco Extremo"
            };
            Color[] coresCerco =
            {
                new Color(0.25f, 0.90f, 0.55f), new Color(1.00f, 0.78f, 0.22f),
                new Color(0.25f, 0.85f, 1.00f), new Color(0.65f, 0.95f, 0.30f),
                new Color(1.00f, 0.30f, 0.25f)
            };
            Color corCercoAtual = coresCerco[Mathf.Clamp(mapaSobSelecionado, 0, 4)];

            GUIStyle estiloSecao = new GUIStyle(estiloHeaderTexto);
            estiloSecao.fontSize = FonteTexto(15f);
            estiloSecao.alignment = TextAnchor.MiddleCenter;
            estiloSecao.normal.textColor = new Color(0.75f, 0.96f, 1f);

            // ---------- esquerda: 1. mapa de cerco + recorde ----------
            Rect painelEsq = new Rect(margemX, painelY, latLarg, painelH);
            DesenharPainelVidroEscuro(painelEsq, new Color(0.18f, 0.85f, 1f));
            DesenharCantoneiras(painelEsq, new Color(0.35f, 0.92f, 1f, 0.8f), 20f, 2.5f);
            DesenharLabelCaber(new Rect(painelEsq.x, painelEsq.y + 6f, painelEsq.width, 24f),
                IdiomaOrbit.Traduzir("1. MAPA DE CERCO"), estiloSecao);

            float altRecorde = Mathf.Clamp(painelH * 0.13f, 52f, 68f);
            float mapasY = painelEsq.y + 34f;
            float altMapa = (painelEsq.yMax - altRecorde - 14f - mapasY - 4f * 7f) / 5f;
            for (int m = 0; m < 5; m++)
            {
                Rect rMapaSob = new Rect(painelEsq.x + 12f,
                    mapasY + m * (altMapa + 7f),
                    painelEsq.width - 24f, altMapa);
                bool hoverM = rMapaSob.Contains(Event.current.mousePosition);
                if (hoverM && MouseMexeu())
                {
                    mapaSobSelecionado = m;
                    mapaSobrevSelecionado = m;
                    focoSobrevivencia = m;
                }
                bool selM = (mapaSobSelecionado == m);
                if (BotaoComSom(rMapaSob, GUIContent.none, GUIStyle.none))
                {
                    mapaSobSelecionado = m;
                    mapaSobrevSelecionado = m;
                    focoSobrevivencia = m;
                }
                DesenharPlacaModo(rMapaSob, selM || hoverM);
                if (selM)
                    DesenharBordaRetangulo(rMapaSob, coresCerco[m], 2f);
                Texture2D arteMapa = ObterCenarioBioma(m);
                float textoMapaX = rMapaSob.x + 12f;
                if (arteMapa != null)
                {
                    float largArte = Mathf.Min(84f, rMapaSob.width * 0.32f);
                    GUI.DrawTexture(new Rect(rMapaSob.xMax - largArte - 4f,
                        rMapaSob.y + 4f, largArte, rMapaSob.height - 8f),
                        arteMapa, ScaleMode.ScaleAndCrop);
                }
                GUIStyle stTitMapa = new GUIStyle(estiloHeaderTexto);
                stTitMapa.fontSize = FonteTexto(14f);
                stTitMapa.alignment = TextAnchor.MiddleLeft;
                stTitMapa.normal.textColor = selM ? Color.white
                    : new Color(0.84f, 0.88f, 0.94f);
                DesenharLabelCaber(new Rect(textoMapaX, rMapaSob.y + 4f,
                    rMapaSob.width - 110f, rMapaSob.height * 0.48f),
                    IdiomaOrbit.Traduzir((selM ? "► " : "") + nomesMapasSob[m]), stTitMapa);
                GUIStyle stSubMapa = new GUIStyle(estiloHeaderTexto);
                stSubMapa.fontSize = FonteTexto(11f);
                stSubMapa.fontStyle = FontStyle.Normal;
                stSubMapa.alignment = TextAnchor.MiddleLeft;
                stSubMapa.normal.textColor = selM ? coresCerco[m]
                    : new Color(0.62f, 0.70f, 0.78f);
                DesenharLabelCaber(new Rect(textoMapaX,
                    rMapaSob.y + rMapaSob.height * 0.52f,
                    rMapaSob.width - 110f, rMapaSob.height * 0.42f),
                    IdiomaOrbit.Traduzir(descFrentesSob[m]), stSubMapa);
            }

            Rect rRecorde = new Rect(painelEsq.x + 12f,
                painelEsq.yMax - altRecorde - 8f,
                painelEsq.width - 24f, altRecorde);
            DesenharPlacaModo(rRecorde, false);
            GUIStyle stRec = new GUIStyle(estiloHeaderTexto);
            stRec.fontSize = FonteTexto(13f);
            stRec.normal.textColor = new Color(1f, 0.88f, 0.35f);
            // Recorde é o maior dos dois saves (sair no meio da
            // onda grava só o do ProgressoOrbit) e a recompensa
            // mostrada é a real deste mapa (vitória 500 + 100 por
            // mapa; o "+25 por onda" antigo não existia no código).
            DesenharLabelCaber(rRecorde,
                IdiomaOrbit.Traduzir("★ RECORDE: " + Mathf.Max(
                    perfil.recordeOndasSobrevivencia,
                    ProgressoOrbit.melhorOnda) +
                " ONDAS\nVitória neste mapa: " +
                (500 + mapaSobSelecionado * 100) + " moedas"), stRec);

            // ---------- centro: arena ----------
            float centroX = painelEsq.xMax + 14f;
            float centroLarg = w - (margemX + latLarg + 14f) * 2f;
            Rect painelCentro = new Rect(centroX, painelY, centroLarg, painelH);
            DesenharPreviewCentralSobrevivencia(painelCentro, perfil,
                nomesMapasSob[mapaSobSelecionado],
                descFrentesSob[mapaSobSelecionado], corCercoAtual);
            DesenharCantoneiras(painelCentro,
                new Color(0.35f, 0.92f, 1f, 0.8f), 20f, 2.5f);

            // ---------- direita: 2. defesa e esquadra ----------
            Rect painelDir = new Rect(w - margemX - latLarg, painelY, latLarg, painelH);
            DesenharPainelVidroEscuro(painelDir, new Color(0.18f, 0.85f, 1f));
            DesenharCantoneiras(painelDir, new Color(0.35f, 0.92f, 1f, 0.8f), 20f, 2.5f);
            DesenharLabelCaber(new Rect(painelDir.x, painelDir.y + 6f, painelDir.width, 24f),
                IdiomaOrbit.Traduzir("2. DEFESA E ESQUADRA"), estiloSecao);

            float altSeletor = Mathf.Clamp(painelH * 0.13f, 52f, 72f);
            Rect rBtnLiderSob = new Rect(painelDir.x + 12f,
                painelDir.y + 34f, painelDir.width - 24f, altSeletor);
            if (rBtnLiderSob.Contains(Event.current.mousePosition) && MouseMexeu())
                focoSobrevivencia = 5;
            int dirLiderSob = DesenharBotaoSeletorLateral(rBtnLiderSob,
                "◄ TROCAR COMANDANTE ►", liderEq.nome, -1,
                focoSobrevivencia == 5, 52f);
            if (dirLiderSob < 0) TrocarAnteriorLiderDesbloqueado(perfil);
            else if (dirLiderSob > 0) TrocarProximoLiderDesbloqueado(perfil);
            Texture2D retratoLider = ObterRetratoLider(liderEq.id);
            if (retratoLider != null)
                GUI.DrawTexture(new Rect(rBtnLiderSob.x + 6f,
                    rBtnLiderSob.y + 4f, 44f, rBtnLiderSob.height - 8f),
                    retratoLider, ScaleMode.ScaleToFit, true);

            string raridadeSkin = skinEq.preco <= 0 ? "COMUM"
                : (skinEq.preco <= 250 ? "RARA"
                : (skinEq.preco <= 650 ? "ÉPICA" : "LENDÁRIA"));
            Rect rBtnSkinSob = new Rect(painelDir.x + 12f,
                rBtnLiderSob.yMax + 8f, painelDir.width - 24f, altSeletor);
            if (rBtnSkinSob.Contains(Event.current.mousePosition) && MouseMexeu())
                focoSobrevivencia = 6;
            int dirSkinSob = DesenharBotaoSeletorLateral(rBtnSkinSob,
                "◄ TROCAR SKIN ►", skinEq.nome + " • " + raridadeSkin, -1,
                focoSobrevivencia == 6, 38f);
            if (dirSkinSob < 0) TrocarAnteriorSkinDesbloqueada(perfil);
            else if (dirSkinSob > 0) TrocarProximaSkinDesbloqueada(perfil);
            Color corAntSkin = GUI.color;
            GUI.color = skinEq.corSkin;
            GUI.DrawTexture(new Rect(rBtnSkinSob.x + 10f,
                rBtnSkinSob.center.y - 11f, 22f, 22f), texBranca);
            GUI.color = corAntSkin;

            GUIStyle stSubEsquadra = new GUIStyle(estiloHeaderTexto);
            stSubEsquadra.fontSize = FonteTexto(12f);
            stSubEsquadra.normal.textColor = new Color(0.80f, 0.92f, 1f);
            float esquadraTitY = rBtnSkinSob.yMax + 10f;
            DesenharLabelCaber(new Rect(painelDir.x + 12f, esquadraTitY,
                painelDir.width - 24f, 20f),
                IdiomaOrbit.Traduzir("ESQUADRA EQUIPADA (5 POSIÇÕES)"), stSubEsquadra);

            float linhasY = esquadraTitY + 24f;
            // Sem EDITAR ESQUADRA NA BOLSA (pedido do Edlu): as 5
            // linhas dividem a altura toda, sem buraco.
            float altLinha = (painelDir.yMax - 12f - linhasY - 4f * 6f) / 5f;
            int slotTipSob = -1;
            Rect rectTipSob = Rect.zero;
            for (int s = 0; s < 5; s++)
            {
                DadosTropaCatalogo trS = perfil.ObterTropaNoSlot(s);
                Rect rLinhaSlot = new Rect(painelDir.x + 12f,
                    linhasY + s * (altLinha + 6f),
                    painelDir.width - 24f, altLinha);
                bool hoverSlot = rLinhaSlot.Contains(Event.current.mousePosition);
                if (hoverSlot)
                {
                    slotTipSob = s;
                    rectTipSob = rLinhaSlot;
                }
                DesenharPlacaModo(rLinhaSlot, hoverSlot);
                Texture2D texRetratoLinha = ObterRetratoTropa(trS.id);
                float nomeX = rLinhaSlot.x + 10f;
                if (texRetratoLinha != null)
                {
                    GUI.DrawTexture(new Rect(rLinhaSlot.x + 4f,
                        rLinhaSlot.y + 2f, 30f, rLinhaSlot.height - 4f),
                        texRetratoLinha, ScaleMode.ScaleToFit, true);
                    nomeX = rLinhaSlot.x + 40f;
                }
                GUIStyle stLinha = new GUIStyle(estiloHeaderTexto);
                stLinha.fontSize = FonteTexto(12f);
                stLinha.alignment = TextAnchor.MiddleLeft;
                stLinha.normal.textColor = Color.white;
                DesenharLabelCaber(new Rect(nomeX, rLinhaSlot.y,
                        rLinhaSlot.xMax - 78f - nomeX, rLinhaSlot.height),
                    IdiomaOrbit.Traduzir((s + 1) + ". " + trS.nomeCurto), stLinha);
                DesenharCustoEnergia(new Rect(rLinhaSlot.xMax - 76f,
                    rLinhaSlot.y + 4f, 70f, rLinhaSlot.height - 8f),
                    trS.custoEnergiaPartida, 12);
            }

            // ---------- rodape ----------
            float rodapeY = h - rodapeH - 6f;
            Rect btnVoltarSob = new Rect(margemX, rodapeY - 4f, 196f, 56f);
            bool hoverVoltarSob = btnVoltarSob.Contains(Event.current.mousePosition);
            if (hoverVoltarSob && MouseMexeu()) focoSobrevivencia = 9;
            if (DesenharBotaoVoltarDesenhado(btnVoltarSob,
                hoverVoltarSob || focoSobrevivencia == 9, -1))
                telaAtual = TelaMenu.EscolherModo;

            Rect btnIniciarSob = new Rect((w - 460f) / 2f, rodapeY,
                460f, 48f);
            bool hoverIniciarSob = btnIniciarSob.Contains(Event.current.mousePosition);
            if (hoverIniciarSob && MouseMexeu()) focoSobrevivencia = 8;
            if (DesenharBotaoIniciarDestaque(btnIniciarSob,
                "INICIAR SOBREVIVÊNCIA!",
                hoverIniciarSob || focoSobrevivencia == 8))
                GameManager.Instance.IniciarModoSobrevivencia(mapaSobSelecionado);

            if (slotTipSob >= 0)
                DesenharTooltipAtributosTropa(rectTipSob,
                    perfil.ObterTropaNoSlot(slotTipSob), w);
        }

        else if (telaAtual == TelaMenu.Bolsa)
        {
            DesenharTelaBolsaEstiloGrade(w, h, perfil);
        }
        else if (telaAtual == TelaMenu.Loja)
        {
            DesenharTelaLojaEstiloGrade(w, h, perfil);
        }
        else if (telaAtual == TelaMenu.Progresso)
        {
            DesenharTelaProgresso(w, h, perfil);
        }
        else if (telaAtual == TelaMenu.Conquistas)
        {
            DesenharTelaConquistas(w, h, perfil);
        }
        else if (telaAtual == TelaMenu.Opcoes)
        {
            DesenharTelaOpcoes(w, h, perfil);
        }
        else if (telaAtual == TelaMenu.ComoJogar)
        {
            DesenharTelaComoJogar(w, h, perfil);
        }
    }

    // ------------------------------------------------------------------
    // Telas novas do menu completo (mesmo estilo visual do lobby dele)
    // ------------------------------------------------------------------
    private void DesenharBarraProgresso(Rect area, float percentual, Color cor)
    {
        Color corAnt = GUI.color;
        GUI.color = new Color(0.07f, 0.14f, 0.22f, 0.95f);
        GUI.DrawTexture(area, texBranca);
        float larguraPreenchida = area.width * Mathf.Clamp01(percentual);
        if (larguraPreenchida > 1f)
        {
            GUI.color = cor;
            GUI.DrawTexture(new Rect(area.x, area.y, larguraPreenchida, area.height), texBranca);
        }
        GUI.color = Color.white;
        DesenharBordaRetangulo(area, new Color(1f, 1f, 1f, 0.30f), 1.5f);
        GUI.color = corAnt;
    }

    private Rect PainelTelaNova(float w, float h, string titulo, Color corTema,
        bool mostrarVoltar = true)
    {
        // Nas abas deslizantes a barra superior fixa ocupa o topo:
        // título e painel descem para baixo dela. Progresso e
        // Conquistas não têm botão Voltar (volta é LB/RB no
        // controle ou mouse nas abas); Opções e Como Jogar, fora
        // do carrossel, mantêm o VOLTAR desenhado embaixo.
        bool naAba = EhAbaCarrossel(telaAtual);
        float tituloY = naAba ? 70f : 62f;
        float painelY = naAba ? 112f : 104f;
        DesenharTextoComSombra(new Rect(0f, tituloY, w, 36f),
            titulo, estiloPainelTransparente);
        Rect painel = new Rect((w - 880f) / 2f, painelY, 880f,
            h - painelY - (mostrarVoltar ? 70f : 18f));
        DesenharPainelVidroEscuro(painel, corTema);

        if (mostrarVoltar)
        {
            Rect btnVoltar = new Rect((w - 210f) / 2f, h - 70f, 210f, 66f);
            if (DesenharBotaoVoltarDesenhado(btnVoltar, false, -1))
            {
                if (naAba) TrocarAbaDeslizante(TelaMenu.Lobby);
                else telaAtual = TelaMenu.Lobby;
            }
        }
        return painel;
    }

    // Tela PROGRESSO no layout da referência do Edlu: patente atual
    // grande + barra de XP no topo, grade 5x5 das patentes, cards de
    // estatísticas (só dados reais do save) e próximas conquistas com
    // barra real. Padrão visual nosso (kit desenhado), sem Voltar
    // grande (volta é LB/RB ou mouse nas abas) e sem cortar: painel
    // com margem e alturas proporcionais à janela.
    private void DesenharTelaProgresso(float w, float h, PerfilManager perfil)
    {
        ProgressoOrbit.GarantirCarregado();
        Color corTema = new Color(0.18f, 0.85f, 1f);
        float margemJanela = Mathf.Clamp(w * 0.016f, 14f, 28f);
        float largJanela = Mathf.Min(w - margemJanela * 2f, 1240f);
        Rect janela = new Rect((w - largJanela) / 2f, 70f,
            largJanela, h - 70f - 16f);
        DesenharPainelVidroEscuro(janela, corTema);
        DesenharCantoneiras(janela,
            new Color(0.35f, 0.92f, 1f, 0.85f), 26f, 3f);

        GUIStyle stTitulo = CriarEstiloLobby(estiloHeaderTexto);
        stTitulo.fontSize = FonteTexto(22f);
        stTitulo.alignment = TextAnchor.MiddleCenter;
        stTitulo.normal.textColor = new Color(0.55f, 0.95f, 1f);
        DesenharLabelLobby(new Rect(janela.x + 60f, janela.y + 8f,
            janela.width - 120f, 34f), "PROGRESSO E RECORDES", stTitulo);


        float pad = 22f;
        float conteudoX = janela.x + pad;
        float conteudoW = janela.width - pad * 2f;
        float y = janela.y + 48f;
        float alturaUtil = janela.yMax - 14f - y;

        // Alturas proporcionais com minimo que caiba texto+barra
        // sem sobrepor (foto do Edlu: barra por cima das letras).
        float altTopo = Mathf.Clamp(alturaUtil * 0.20f, 102f, 132f);
        float altGradeTitulo = 26f;
        float altGrade = alturaUtil * 0.30f;
        float altBaixo = alturaUtil - altTopo - altGradeTitulo - altGrade - 24f;

        int indicePatente = ProgressoOrbit.IndicePatente;
        int xpAtual = ProgressoOrbit.xp;
        int xpProxima = ProgressoOrbit.PatenteMaxima
            ? xpAtual
            : ProgressoOrbit.XpNecessarioPatenteIndice(indicePatente + 1);

        // ---------- topo: patente atual grande + XP + barra ----------
        Rect cardTopo = new Rect(conteudoX, y, conteudoW, altTopo);
        DesenharPlacaProgresso(cardTopo, false);
        Texture2D iconePatente = ObterIconePatenteAtual();
        float ladoIcone = altTopo - 22f;
        if (iconePatente != null)
        {
            Color corAntI = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(cardTopo.x + 16f,
                cardTopo.y + (altTopo - ladoIcone) / 2f,
                ladoIcone, ladoIcone), iconePatente,
                ScaleMode.ScaleToFit, true);
            GUI.color = corAntI;
        }
        float textoTopoX = cardTopo.x + 28f + ladoIcone;
        GUIStyle stPatenteGrande = CriarEstiloLobby(estiloHeaderTexto);
        stPatenteGrande.fontSize = FonteTexto(30f);
        stPatenteGrande.alignment = TextAnchor.MiddleLeft;
        stPatenteGrande.normal.textColor = Color.white;
        float faixaNomeH = altTopo * 0.38f;
        DesenharLabelLobby(new Rect(textoTopoX, cardTopo.y + 4f,
            cardTopo.width - (textoTopoX - cardTopo.x) - 220f, faixaNomeH),
            (iconePatente != null ? "" : "★ ") +
            ProgressoOrbit.NomePatente.ToUpperInvariant(), stPatenteGrande);

        GUIStyle stXp = CriarEstiloLobby(estiloHeaderTexto);
        stXp.fontSize = FonteTexto(22f);
        stXp.alignment = TextAnchor.MiddleRight;
        stXp.normal.textColor = new Color(0.55f, 0.95f, 1f);
        DesenharLabelLobby(new Rect(cardTopo.xMax - 270f,
            cardTopo.y + 4f, 244f, faixaNomeH),
            ProgressoOrbit.PatenteMaxima
                ? "XP: " + xpAtual
                : "XP: " + xpAtual + " / " + xpProxima, stXp);

        Rect barraXp = new Rect(textoTopoX,
            cardTopo.y + faixaNomeH + 8f,
            cardTopo.xMax - 26f - textoTopoX, 13f);
        DesenharBarraProgresso(barraXp, ProgressoOrbit.ProgressoPatente,
            new Color(0.25f, 0.90f, 1f));

        GUIStyle stFaltam = CriarEstiloLobby(estiloHeaderTexto);
        stFaltam.fontSize = FonteTexto(15f);
        stFaltam.fontStyle = FontStyle.Normal;
        stFaltam.alignment = TextAnchor.MiddleLeft;
        stFaltam.normal.textColor = new Color(0.85f, 0.93f, 1f);
        DesenharLabelCaber(new Rect(textoTopoX, barraXp.yMax + 5f,
            barraXp.width,
            Mathf.Max(16f, cardTopo.yMax - barraXp.yMax - 9f)),
            IdiomaOrbit.Traduzir(ProgressoOrbit.PatenteMaxima
                ? "Patente máxima alcançada: General Nv. 5!"
                : "Faltam " + ProgressoOrbit.XpParaProximaPatente +
                    " XP para " + ProgressoOrbit.NomeProximaPatente),
            stFaltam);
        y += altTopo + 10f;

        // ---------- grade 5x5 das patentes ----------
        GUIStyle stSub = CriarEstiloLobby(estiloHeaderTexto);
        stSub.fontSize = FonteTexto(17f);
        stSub.alignment = TextAnchor.MiddleLeft;
        stSub.normal.textColor = new Color(0.55f, 0.95f, 1f);
        DesenharLabelLobby(new Rect(conteudoX, y, conteudoW, altGradeTitulo),
            "PATENTES (" + (indicePatente + 1) + "/" +
            ProgressoOrbit.TotalPatentes + ")", stSub);
        y += altGradeTitulo;

        Color[] coresCategoria =
        {
            new Color(0.85f, 0.50f, 0.22f), // Recruta bronze
            new Color(0.55f, 0.65f, 0.78f), // Elite prata
            new Color(0.20f, 0.85f, 0.75f), // Tenente teal
            new Color(0.65f, 0.40f, 0.95f), // Capitão roxo
            new Color(0.95f, 0.75f, 0.25f)  // General dourado
        };
        Texture2D texCadeado = ObterBotaoDesenhado("Cadeado");
        float espGrade = 7f;
        float largCelula = (conteudoW - espGrade * 4f) / 5f;
        float altCelula = (altGrade - espGrade * 4f) / 5f;
        GUIStyle stCelulaNome = CriarEstiloLobby(estiloHeaderTexto);
        stCelulaNome.fontSize = Mathf.Clamp(
            FonteTexto(altCelula * 0.40f), 10, FonteTexto(14f));
        stCelulaNome.alignment = TextAnchor.MiddleLeft;
        GUIStyle stCelulaXp = CriarEstiloLobby(estiloHeaderTexto);
        stCelulaXp.fontSize = Mathf.Clamp(
            FonteTexto(altCelula * 0.34f), 9, FonteTexto(12f));
        stCelulaXp.fontStyle = FontStyle.Normal;
        stCelulaXp.alignment = TextAnchor.MiddleLeft;

        for (int i = 0; i < ProgressoOrbit.TotalPatentes; i++)
        {
            int coluna = i % 5;
            int linhaGrade = i / 5;
            Rect celula = new Rect(
                conteudoX + coluna * (largCelula + espGrade),
                y + linhaGrade * (altCelula + espGrade),
                largCelula, altCelula);
            bool alcancada = i <= indicePatente;
            bool atual = i == indicePatente;
            Color corCat = coresCategoria[linhaGrade];

            DesenharPlacaProgresso(celula, atual);
            Color corAntC = GUI.color;
            GUI.color = new Color(corCat.r, corCat.g, corCat.b,
                alcancada ? 0.20f : 0.08f);
            GUI.DrawTexture(celula, texBranca);
            GUI.color = corAntC;
            DesenharBordaRetangulo(celula,
                atual ? new Color(0.30f, 0.95f, 1f, 0.98f)
                : new Color(corCat.r, corCat.g, corCat.b,
                    alcancada ? 0.65f : 0.30f),
                atual ? 2.5f : 1.2f);
            if (atual) DesenharCantoneiras(celula,
                new Color(0.35f, 0.95f, 1f, 0.95f), 14f, 2.5f);

            Texture2D iconeCelula = ObterIconePatente(i);
            float ladoIc = Mathf.Min(altCelula - 10f, 40f);
            float textoCelX = celula.x + 10f;
            if (iconeCelula != null)
            {
                Color corAntIc = GUI.color;
                GUI.color = alcancada
                    ? Color.white
                    : new Color(0.45f, 0.50f, 0.58f, 0.55f);
                GUI.DrawTexture(new Rect(celula.x + 7f,
                    celula.center.y - ladoIc / 2f, ladoIc, ladoIc),
                    iconeCelula, ScaleMode.ScaleToFit, true);
                GUI.color = corAntIc;
                textoCelX = celula.x + 14f + ladoIc;
            }
            float largTextoCel = celula.xMax - textoCelX - 26f;
            stCelulaNome.normal.textColor = alcancada
                ? Color.white
                : new Color(0.62f, 0.70f, 0.80f, 0.90f);
            DesenharLabelCaber(new Rect(textoCelX,
                celula.y + altCelula * 0.06f, largTextoCel,
                altCelula * 0.44f),
                IdiomaOrbit.Traduzir((iconeCelula != null ? "" : (alcancada ? "★ " : "☆ ")) +
                ProgressoOrbit.NomePatenteIndice(i)), stCelulaNome);
            stCelulaXp.normal.textColor = alcancada
                ? new Color(0.70f, 0.95f, 0.85f)
                : new Color(0.55f, 0.65f, 0.78f, 0.90f);
            DesenharLabelCaber(new Rect(textoCelX,
                celula.y + altCelula * 0.52f, largTextoCel,
                altCelula * 0.42f),
                IdiomaOrbit.Traduzir(ProgressoOrbit.XpNecessarioPatenteIndice(i) + " XP" +
                (atual ? "  • ATUAL" : "")), stCelulaXp);

            if (!alcancada)
            {
                Rect areaCadeado = new Rect(celula.xMax - 26f,
                    celula.center.y - 9f, 18f, 18f);
                if (texCadeado != null)
                {
                    Color corAntCad = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, 0.75f);
                    GUI.DrawTexture(areaCadeado, texCadeado,
                        ScaleMode.ScaleToFit, true);
                    GUI.color = corAntCad;
                }
                else
                {
                    GUIStyle stCad = CriarEstiloLobby(estiloHeaderTexto);
                    stCad.fontSize = FonteTexto(13f);
                    stCad.alignment = TextAnchor.MiddleCenter;
                    stCad.normal.textColor = new Color(0.70f, 0.78f, 0.88f);
                    DesenharLabelCaber(areaCadeado, "🔒", stCad);
                }
            }
        }
        y += altGrade + 14f;

        // ---------- baixo: estatísticas + próximas conquistas ----------
        float largStats = conteudoW * 0.58f;
        float largConq = conteudoW - largStats - 18f;
        float xConq = conteudoX + largStats + 18f;

        DesenharLabelLobby(new Rect(conteudoX, y, largStats, 26f),
            "ESTATÍSTICAS GERAIS", stSub);
        DesenharLabelLobby(new Rect(xConq, y, largConq, 26f),
            "PRÓXIMAS CONQUISTAS", stSub);
        float yCards = y + 30f;
        float altCards = altBaixo - 30f;

        int recordeOndas = Mathf.Max(perfil.recordeOndasSobrevivencia,
            ProgressoOrbit.melhorOnda);
        // Só dados reais do save (ProgressoOrbit + PerfilManager).
        // Coleção mostra a compra REAL, não o "tudo liberado" do
        // modo de teste (que continua valendo na Bolsa/Loja).
        string[] titulosStats =
        {
            "Partidas: " + ProgressoOrbit.partidas,
            "Sequência: " + ProgressoOrbit.sequenciaVitorias,
            "Campanha",
            "Sobrevivência",
            "Moedas Ganhas: " + ProgressoOrbit.moedasGanhasTotal,
            "Postos Dominados: " + ProgressoOrbit.basesDominadas,
            "Tropas Criadas: " + ProgressoOrbit.tropasCriadas,
            "Cura do Médico: " + ProgressoOrbit.curaMedicoTotal,
            "Conquistas: " +
                ProgressoOrbit.TotalConquistasDesbloqueadas + "/" +
                ProgressoOrbit.TotalNiveisConquistas + " níveis"
        };
        string[] detalhesStats =
        {
            "Vitórias: " + ProgressoOrbit.vitorias +
                "  •  Derrotas: " + ProgressoOrbit.derrotas +
                "  •  Livre: " + ProgressoOrbit.vitoriasLivre,
            "Maior sequência: " + ProgressoOrbit.maiorSequencia,
            perfil.FasesCampanhaConcluidasDistintas() +
                "/30 fases concluídas  •  " +
                ProgressoOrbit.fasesLabirintoVencidas + " vitórias",
            "Recorde: " + recordeOndas + " ondas  •  Vitórias: " +
                ProgressoOrbit.vitoriasSobrevivencia,
            "Saldo atual: " + perfil.moedas + " moedas",
            "postos avançados no total",
            "Poderes usados: " + ProgressoOrbit.poderesUsados +
                "  •  Bases evoluídas: " +
                ProgressoOrbit.basesEvoluidas,
            "Inimigos derrotados: " +
                ProgressoOrbit.inimigosDerrotados,
            "Personagens: " + perfil.QuantidadeLideresCompradosReais() +
                "/" + perfil.catalogoLideres.Count +
                "  •  Soldados: " +
                perfil.QuantidadeTropasCompradasReais() + "/" +
                perfil.catalogoTropas.Count + "  •  Skins: " +
                perfil.QuantidadeSkinsCompradasReais() + "/30"
        };
        string[] iconesStats =
        {
            "Icone_Jogar", "Icone_Energia", "Icone_Conquista",
            "Icone_Tempo", "Icone_Moeda", "Icone_Escudo",
            "Icone_Ataque", "Icone_Vida", "Icone_Conquista"
        };

        float espCard = 8f;
        float largCard = (largStats - espCard * 2f) / 3f;
        float altCard = (altCards - espCard * 2f) / 3f;
        GUIStyle stCardTitulo = CriarEstiloLobby(estiloHeaderTexto);
        stCardTitulo.fontSize = FonteTexto(14f);
        stCardTitulo.alignment = TextAnchor.MiddleLeft;
        stCardTitulo.normal.textColor = Color.white;
        GUIStyle stCardDetalhe = CriarEstiloLobby(estiloHeaderTexto);
        stCardDetalhe.fontSize = FonteTexto(12f);
        stCardDetalhe.fontStyle = FontStyle.Normal;
        stCardDetalhe.alignment = TextAnchor.MiddleLeft;
        stCardDetalhe.wordWrap = true;
        stCardDetalhe.normal.textColor = new Color(0.80f, 0.90f, 1f);

        for (int i = 0; i < titulosStats.Length; i++)
        {
            int coluna = i % 3;
            int linhaCard = i / 3;
            Rect card = new Rect(
                conteudoX + coluna * (largCard + espCard),
                yCards + linhaCard * (altCard + espCard),
                largCard, altCard);
            DesenharPlacaProgresso(card, false);
            float textoCardX = card.x + 12f;
            if (DesenharIconeKit(new Rect(card.x + 10f,
                card.y + 10f, 22f, 22f), iconesStats[i]))
                textoCardX = card.x + 40f;
            float faixaTitCard = Mathf.Clamp(card.height * 0.46f, 20f, 28f);
            DesenharLabelCaber(new Rect(textoCardX, card.y + 3f,
                card.xMax - textoCardX - 8f, faixaTitCard),
                IdiomaOrbit.Traduzir(titulosStats[i]), stCardTitulo);
            DesenharLabelCaber(new Rect(card.x + 12f, card.y + 3f + faixaTitCard,
                card.width - 24f,
                Mathf.Max(14f, card.height - faixaTitCard - 7f)),
                IdiomaOrbit.Traduzir(detalhesStats[i]), stCardDetalhe);
        }

        // Próximas conquistas: as mais perto de completar, barra real.
        var proximas = ProgressoOrbit.ConquistasQuaseProntas(3);
        float altConq = proximas.Count > 0
            ? (altCards - espCard * (proximas.Count - 1)) / proximas.Count
            : altCards;
        GUIStyle stConqNome = CriarEstiloLobby(estiloHeaderTexto);
        stConqNome.fontSize = FonteTexto(15f);
        stConqNome.alignment = TextAnchor.MiddleLeft;
        stConqNome.normal.textColor = Color.white;
        GUIStyle stConqDesc = CriarEstiloLobby(estiloHeaderTexto);
        stConqDesc.fontSize = FonteTexto(12f);
        stConqDesc.fontStyle = FontStyle.Normal;
        stConqDesc.alignment = TextAnchor.MiddleLeft;
        stConqDesc.normal.textColor = new Color(0.82f, 0.90f, 1f);
        GUIStyle stConqNum = CriarEstiloLobby(estiloHeaderTexto);
        stConqNum.fontSize = FonteTexto(14f);
        stConqNum.alignment = TextAnchor.MiddleCenter;
        stConqNum.normal.textColor = new Color(0.55f, 1f, 0.70f);

        if (proximas.Count == 0)
        {
            Rect card = new Rect(xConq, yCards, largConq, altCards);
            DesenharPlacaProgresso(card, false);
            DesenharLabelCaber(new Rect(card.x + 16f, card.center.y - 16f,
                card.width - 32f, 32f),
                IdiomaOrbit.Traduzir("Todas as famílias no nível 5! ★"), stConqNome);
        }
        for (int i = 0; i < proximas.Count; i++)
        {
            ProgressoOrbit.FamiliaConquista c = proximas[i];
            Rect card = new Rect(xConq,
                yCards + i * (altConq + espCard), largConq, altConq);
            DesenharPlacaProgresso(card, false);
            float textoConqX = card.x + 14f;
            // Emblema próprio da família/nível; sem o PNG,
            // ícone genérico de conquista do kit.
            Texture2D emblemaProxima = ObterEmblemaConquista(
                c.id, c.NivelAtual, c.idEmblema);
            if (emblemaProxima != null)
            {
                Color corAntP = GUI.color;
                GUI.color = new Color(0.65f, 0.88f, 1f);
                GUI.DrawTexture(new Rect(card.x + 12f,
                    card.y + 12f, 26f, 26f), emblemaProxima,
                    ScaleMode.ScaleToFit, true);
                GUI.color = corAntP;
                textoConqX = card.x + 48f;
            }
            else if (DesenharIconeKit(new Rect(card.x + 12f,
                card.y + 12f, 26f, 26f), "Icone_Conquista"))
                textoConqX = card.x + 48f;
            // Tres faixas proprias dentro do card: nome+numero,
            // barra e descricao (antes a barra caia por cima do
            // nome/descricao em tela baixa).
            float faixaNome = Mathf.Clamp(card.height * 0.36f, 20f, 28f);
            float faixaBarra = 11f;
            DesenharLabelCaber(new Rect(textoConqX, card.y + 3f,
                card.xMax - textoConqX - 132f, faixaNome),
                IdiomaOrbit.Traduzir(c.nome + "  Nv. " + c.NivelAtual + "/5"), stConqNome);
            DesenharLabelCaber(new Rect(card.xMax - 128f, card.y + 3f, 116f,
                faixaNome),
                c.Progresso + "/" + c.MetaAtual + " • " +
                c.PercentualAtual + "%", stConqNum);
            float barraY = card.y + 5f + faixaNome;
            DesenharBarraProgresso(new Rect(card.x + 14f, barraY,
                card.width - 28f, faixaBarra),
                c.FracaoAtual,
                new Color(0.25f, 0.90f, 0.45f));
            DesenharLabelCaber(new Rect(textoConqX, barraY + faixaBarra + 3f,
                card.xMax - textoConqX - 12f,
                Mathf.Max(14f, card.yMax - barraY - faixaBarra - 7f)),
                IdiomaOrbit.Traduzir(c.DescricaoAtual + "  (+" +
                c.ProximoNivel.recompensaXp + " XP, +" +
                c.ProximoNivel.recompensaMoedas + " moedas)"),
                stConqDesc);
        }
    }

    // Placa do kit desenhado para os cards do Progresso; sem o PNG,
    // vidro escuro por código (fallback), sem erro.
    private void DesenharPlacaProgresso(Rect area, bool focada)
    {
        Texture2D placa = focada
            ? (ObterBotaoDesenhado("CardProgresso_Focado") ??
               ObterBotaoDesenhado("CardProgresso_Normal"))
            : ObterBotaoDesenhado("CardProgresso_Normal");
        Color corAnt = GUI.color;
        if (placa != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(area, placa, ScaleMode.StretchToFill, true);
        }
        else
        {
            GUI.color = focada
                ? new Color(0.08f, 0.28f, 0.40f, 0.96f)
                : new Color(0.05f, 0.15f, 0.25f, 0.92f);
            GUI.DrawTexture(area, texBranca);
            GUI.color = Color.white;
            DesenharBordaRetangulo(area,
                new Color(0.30f, 0.85f, 1f, focada ? 0.80f : 0.35f), 1.2f);
        }
        GUI.color = corAnt;
    }

    // Tela CONQUISTAS no layout da referência do Edlu: título +
    // NÍVEIS COMPLETOS n/100 + % + barra no topo, filtros TODAS
    // / EM PROGRESSO / CONCLUÍDAS (família no Nv. 5) funcionais
    // ([Y] no controle, [Q/E] no teclado e clique do mouse) e
    // grade de 2 colunas com as 20 famílias (emblema, nome,
    // nível atual, descrição da próxima meta, recompensa em XP
    // + moedas, bolinhas dos níveis, barra segmentada real,
    // atual/meta e %). A grade rola (roda do mouse / D-pad
    // cima-baixo) com card em altura legível, igual à Bolsa/Loja.
    // Dados/nomes/valores são os do ProgressoOrbit, sem inventar.
    // Padrão visual nosso, sem Voltar grande e sem cortar.
    private void DesenharTelaConquistas(float w, float h, PerfilManager perfil)
    {
        ProgressoOrbit.GarantirCarregado();
        Color corTema = new Color(0.18f, 0.85f, 1f);
        float margemJanela = Mathf.Clamp(w * 0.016f, 14f, 28f);
        float largJanela = Mathf.Min(w - margemJanela * 2f, 1240f);
        Rect janela = new Rect((w - largJanela) / 2f, 70f,
            largJanela, h - 70f - 16f);
        DesenharPainelVidroEscuro(janela, corTema);
        DesenharCantoneiras(janela,
            new Color(0.35f, 0.92f, 1f, 0.85f), 26f, 3f);

        int total = ProgressoOrbit.TotalNiveisConquistas;
        int completas = ProgressoOrbit.TotalConquistasDesbloqueadas;
        float fracao = total > 0 ? completas / (float)total : 0f;
        int percentual = Mathf.RoundToInt(fracao * 100f);

        float pad = 22f;
        float conteudoX = janela.x + pad;
        float conteudoW = janela.width - pad * 2f;

        // ---------- topo: título + completas/%/barra + X ----------
        Texture2D emblemaTitulo =
            ObterBotaoDesenhado("Conquista_primeira_vitoria");
        float tituloX = conteudoX;
        if (emblemaTitulo != null)
        {
            Color corAntT = GUI.color;
            GUI.color = new Color(0.45f, 0.95f, 1f);
            GUI.DrawTexture(new Rect(conteudoX, janela.y + 10f, 34f, 34f),
                emblemaTitulo, ScaleMode.ScaleToFit, true);
            GUI.color = corAntT;
            tituloX = conteudoX + 44f;
        }
        GUIStyle stTitulo = CriarEstiloLobby(estiloHeaderTexto);
        stTitulo.fontSize = FonteTexto(26f);
        stTitulo.alignment = TextAnchor.MiddleLeft;
        stTitulo.normal.textColor = new Color(0.55f, 0.95f, 1f);
        DesenharLabelLobby(new Rect(tituloX, janela.y + 8f, 340f, 38f),
            (emblemaTitulo != null ? "" : "★ ") + "CONQUISTAS", stTitulo);

        float largCompletas = Mathf.Min(420f, conteudoW * 0.40f);
        float completasX = janela.xMax - pad - largCompletas;
        GUIStyle stCompletas = CriarEstiloLobby(estiloHeaderTexto);
        stCompletas.fontSize = FonteTexto(16f);
        stCompletas.alignment = TextAnchor.MiddleLeft;
        stCompletas.normal.textColor = new Color(0.85f, 0.94f, 1f);
        AjustarFonteParaCaber(stCompletas,
            "NÍVEIS COMPLETOS: 100 / 100  (20/20 famílias no Nv. 5)",
            largCompletas - 64f, 11);
        DesenharLabelCaber(new Rect(completasX, janela.y + 8f,
            largCompletas - 64f, 24f),
            IdiomaOrbit.Traduzir("NÍVEIS COMPLETOS: " + completas + " / " + total +
            "  (" + ProgressoOrbit.TotalFamiliasConcluidas +
            "/20 famílias no Nv. 5)"), stCompletas);
        GUIStyle stPercentual = CriarEstiloLobby(estiloHeaderTexto);
        stPercentual.fontSize = FonteTexto(14f);
        stPercentual.alignment = TextAnchor.MiddleCenter;
        stPercentual.normal.textColor = new Color(0.55f, 0.95f, 1f);
        Rect pilula = new Rect(completasX + largCompletas - 58f,
            janela.y + 9f, 54f, 22f);
        DesenharPlacaConquista(pilula, false);
        DesenharLabelCaber(pilula, percentual + "%", stPercentual);
        DesenharBarraProgresso(new Rect(completasX, janela.y + 36f,
            largCompletas, 10f), fracao, new Color(0.30f, 0.90f, 1f));


        // ---------- filtros ----------
        string[] nomesFiltro = { "TODAS", "EM PROGRESSO", "CONCLUÍDAS" };
        float filtroY = janela.y + 56f;
        float filtroX = conteudoX;
        GUIStyle stFiltro = CriarEstiloLobby(estiloHeaderTexto);
        stFiltro.fontSize = FonteTexto(14f);
        stFiltro.alignment = TextAnchor.MiddleCenter;
        for (int i = 0; i < nomesFiltro.Length; i++)
        {
            float largFiltro = i == 0 ? 104f : 168f;
            Rect areaFiltro = new Rect(filtroX, filtroY, largFiltro, 32f);
            bool selecionado = filtroConquistas == i;
            bool hoverFiltro =
                areaFiltro.Contains(Event.current.mousePosition);
            DesenharPlacaConquista(areaFiltro, selecionado || hoverFiltro);
            if (selecionado)
                DesenharBordaRetangulo(areaFiltro,
                    new Color(0.35f, 0.95f, 1f, 0.95f), 2f);
            stFiltro.normal.textColor = selecionado
                ? Color.white
                : new Color(0.72f, 0.84f, 0.94f);
            DesenharLabelCaber(areaFiltro, IdiomaOrbit.Traduzir(nomesFiltro[i]), stFiltro);
            if (BotaoComSom(areaFiltro, GUIContent.none, GUIStyle.none))
            {
                filtroConquistas = i;
                scrollPosConquistas = Vector2.zero;
            }
            filtroX += largFiltro + 12f;
        }

        // ---------- grade 2 colunas ----------
        var filtradas = new System.Collections.Generic.List<
            ProgressoOrbit.FamiliaConquista>();
        foreach (ProgressoOrbit.FamiliaConquista c in
            ProgressoOrbit.Conquistas)
        {
            if (filtroConquistas == 1 && c.Concluida) continue;
            if (filtroConquistas == 2 && !c.Concluida) continue;
            filtradas.Add(c);
        }

        float gradeY = filtroY + 44f;
        float gradeH = janela.yMax - 14f - gradeY;
        int linhas = Mathf.Max(1, (filtradas.Count + 1) / 2);
        float espGrade = 10f;
        // Card em altura fixa legível; o que passar da janela
        // rola (16 px reservados para a barra de rolagem).
        float largCard = (conteudoW - 16f - espGrade) / 2f;
        float altCard = 96f;
        float alturaConteudoGrade =
            linhas * altCard + (linhas - 1) * espGrade;
        // Desafios diários (24/12): sem tela nova — no filtro
        // TODAS, o topo da grade rolável ganha o cabeçalho +
        // os 3 cards de hoje e as famílias descem; nos outros
        // filtros a grade fica só com as famílias, como antes.
        bool mostrarDesafios = filtroConquistas == 0;
        float alturaDesafios = mostrarDesafios
            ? 30f + 2f * altCard + espGrade + 14f : 0f;
        alturaConteudoGrade += alturaDesafios;

        if (filtradas.Count == 0 && !mostrarDesafios)
        {
            GUIStyle stVazio = CriarEstiloLobby(estiloHeaderTexto);
            stVazio.fontSize = FonteTexto(18f);
            stVazio.alignment = TextAnchor.MiddleCenter;
            stVazio.normal.textColor = new Color(0.85f, 0.93f, 1f);
            DesenharLabelCaber(new Rect(conteudoX, gradeY + gradeH / 2f - 20f,
                conteudoW, 40f),
                IdiomaOrbit.Traduzir(filtroConquistas == 2
                    ? "Nenhuma família no nível 5 ainda — siga evoluindo!"
                    : "Todas as famílias no nível 5! ★"), stVazio);
            return;
        }

        GUIStyle stNome = CriarEstiloLobby(estiloHeaderTexto);
        stNome.fontSize = FonteTexto(17f);
        stNome.alignment = TextAnchor.MiddleLeft;
        GUIStyle stDesc = CriarEstiloLobby(estiloHeaderTexto);
        stDesc.fontSize = FonteTexto(13f);
        stDesc.fontStyle = FontStyle.Normal;
        stDesc.alignment = TextAnchor.MiddleLeft;
        stDesc.normal.textColor = new Color(0.82f, 0.90f, 1f);
        GUIStyle stRecompensa = CriarEstiloLobby(estiloHeaderTexto);
        stRecompensa.fontSize = FonteTexto(14f);
        stRecompensa.alignment = TextAnchor.MiddleRight;
        stRecompensa.normal.textColor = new Color(1f, 0.82f, 0.35f);
        GUIStyle stConcluida = CriarEstiloLobby(estiloHeaderTexto);
        stConcluida.fontSize = FonteTexto(13f);
        stConcluida.alignment = TextAnchor.MiddleRight;
        stConcluida.normal.textColor = new Color(0.45f, 1f, 0.60f);
        GUIStyle stContagem = CriarEstiloLobby(estiloHeaderTexto);
        stContagem.fontSize = FonteTexto(14f);
        stContagem.alignment = TextAnchor.MiddleRight;
        stContagem.normal.textColor = Color.white;
        GUIStyle stNiveis = CriarEstiloLobby(estiloHeaderTexto);
        stNiveis.fontSize = FonteTexto(13f);
        stNiveis.fontStyle = FontStyle.Normal;
        stNiveis.alignment = TextAnchor.MiddleLeft;
        stNiveis.normal.textColor = new Color(0.82f, 0.90f, 1f);

        scrollPosConquistas = GUI.BeginScrollView(
            new Rect(conteudoX, gradeY, conteudoW, gradeH),
            scrollPosConquistas,
            new Rect(0f, 0f, conteudoW - 16f, alturaConteudoGrade));

        if (mostrarDesafios)
            DesenharCardsDesafios(conteudoW - 16f, largCard,
                altCard, espGrade);

        for (int i = 0; i < filtradas.Count; i++)
        {
            ProgressoOrbit.FamiliaConquista c = filtradas[i];
            bool feita = c.Concluida;
            int coluna = i % 2;
            int linha = i / 2;
            Rect card = new Rect(
                coluna * (largCard + espGrade),
                alturaDesafios + linha * (altCard + espGrade),
                largCard, altCard);

            DesenharPlacaConquista(card, feita);
            if (feita)
            {
                Color corAntV = GUI.color;
                GUI.color = new Color(0.15f, 0.85f, 0.40f, 0.14f);
                GUI.DrawTexture(card, texBranca);
                GUI.color = corAntV;
                DesenharBordaRetangulo(card,
                    new Color(0.40f, 1f, 0.55f, 0.90f), 2f);
            }

            // Emblema da família no nível atual (kit de
            // emblemas; fallback p/ o PNG antigo da família);
            // sem PNG, ícone de conquista do kit (fallback).
            float ladoEmblema = Mathf.Min(altCard - 14f, 68f);
            Rect areaEmblema = new Rect(card.x + 14f,
                card.center.y - ladoEmblema / 2f,
                ladoEmblema, ladoEmblema);
            Texture2D emblema = ObterEmblemaConquista(
                c.id, c.NivelAtual, c.idEmblema);
            float textoX = card.x + 16f;
            if (emblema != null)
            {
                Color corAntE = GUI.color;
                GUI.color = feita
                    ? new Color(1f, 0.85f, 0.40f)
                    : new Color(0.65f, 0.88f, 1f);
                GUI.DrawTexture(areaEmblema, emblema,
                    ScaleMode.ScaleToFit, true);
                GUI.color = corAntE;
                textoX = areaEmblema.xMax + 14f;
            }
            else if (DesenharIconeKit(areaEmblema, "Icone_Conquista"))
            {
                textoX = areaEmblema.xMax + 14f;
            }
            float largTexto = card.xMax - textoX - 16f;

            // Quatro faixas próprias no card de 96: nome+nível e
            // recompensa, descrição da próxima meta, bolinhas
            // dos níveis + próxima meta, barra + atual/meta e %.
            float nomeH = 24f;
            float nomeY = card.y + 4f;
            float descY = nomeY + nomeH + 1f;
            float descH = 19f;
            float niveisY = descY + descH + 2f;
            float niveisH = 18f;
            float barraH = 11f;
            float barraY = card.yMax - barraH - 8f;
            stDesc.fontSize = FonteTexto(13f);
            stRecompensa.fontSize = FonteTexto(13f);
            stContagem.fontSize = FonteTexto(14f);

            // Linha do nome: estrela + família + nível atual |
            // recompensa do próximo nível (XP + moedas; no
            // teste as moedas creditam no saldo real).
            float recompensaW = 196f;
            string textoNome = (feita ? "★ " : "☆ ") + c.nome +
                "  Nv. " + c.NivelAtual + "/5";
            stNome.fontSize = FonteTexto(17f);
            stNome.normal.textColor = Color.white;
            AjustarFonteParaCaber(stNome, textoNome,
                largTexto - recompensaW - 10f, 10);
            DesenharLabelCaber(new Rect(textoX, nomeY,
                largTexto - recompensaW - 10f, nomeH),
                IdiomaOrbit.Traduzir(textoNome), stNome);
            Rect areaRecompensa = new Rect(
                card.xMax - 16f - recompensaW, nomeY,
                recompensaW, nomeH);
            if (feita)
            {
                DesenharLabelCaber(areaRecompensa, IdiomaOrbit.Traduzir("✓ CONCLUÍDA"),
                    stConcluida);
            }
            else
            {
                if (!DesenharIconeKit(new Rect(areaRecompensa.x,
                        areaRecompensa.y + 2f, 20f, 20f),
                        "Icone_Moeda"))
                    areaRecompensa.x -= 24f;
                string textoRecompensa = "+" +
                    c.ProximoNivel.recompensaXp + " XP • +" +
                    c.ProximoNivel.recompensaMoedas +
                    (PerfilManager.TudoGratisParaTeste
                        ? " NO SALDO" : " MOEDAS");
                AjustarFonteParaCaber(stRecompensa,
                    textoRecompensa, recompensaW - 24f, 10);
                DesenharLabelCaber(areaRecompensa, IdiomaOrbit.Traduzir(textoRecompensa),
                    stRecompensa);
            }

            stDesc.wordWrap = false;
            AjustarFonteParaCaber(stDesc, c.DescricaoAtual,
                largTexto, 9);
            DesenharLabelCaber(new Rect(textoX, descY, largTexto, descH),
                IdiomaOrbit.Traduzir(c.DescricaoAtual), stDesc);

            // Bolinhas dos 5 níveis (cheias = já desbloqueados)
            // + texto da próxima meta.
            float bolinha = 13f;
            float espBolinha = 5f;
            Color corAntB = GUI.color;
            for (int n = 0; n < c.niveis.Length; n++)
            {
                Rect areaBolinha = new Rect(
                    textoX + n * (bolinha + espBolinha),
                    niveisY + (niveisH - 9f) / 2f, bolinha, 9f);
                GUI.color = n < c.NivelConcluido
                    ? new Color(0.35f, 0.95f, 0.50f)
                    : (n == c.NivelConcluido
                        ? new Color(0.30f, 0.85f, 1f)
                        : new Color(0.10f, 0.22f, 0.34f, 0.95f));
                GUI.DrawTexture(areaBolinha, texBranca);
            }
            GUI.color = corAntB;
            float textoNiveisX = textoX +
                c.niveis.Length * (bolinha + espBolinha) + 8f;
            stNiveis.fontSize = FonteTexto(13f);
            string textoNiveis = feita
                ? "Família completa: meta final " + c.MetaAtual
                : c.NivelConcluido + "/5 níveis • próximo Nv. " +
                    c.NivelAtual + ": meta " + c.MetaAtual;
            AjustarFonteParaCaber(stNiveis, textoNiveis,
                card.xMax - 16f - textoNiveisX, 9);
            DesenharLabelCaber(new Rect(textoNiveisX, niveisY,
                card.xMax - 16f - textoNiveisX, niveisH),
                IdiomaOrbit.Traduzir(textoNiveis), stNiveis);

            // Barra segmentada real + atual/meta e porcentagem.
            float contagemW = 150f;
            DesenharBarraSegmentadaConquista(
                new Rect(textoX, barraY,
                    largTexto - contagemW - 10f, barraH),
                c.FracaoAtual, feita);
            DesenharLabelCaber(new Rect(card.xMax - 16f - contagemW,
                barraY - 5f, contagemW, 22f),
                c.Progresso + " / " + c.MetaAtual + " • " +
                c.PercentualAtual + "%",
                stContagem);
        }

        GUI.EndScrollView();
    }

    // Cards dos 3 desafios de hoje no topo da grade da aba
    // CONQUISTAS (filtro TODAS): mesmo card/barra segmentada
    // das famílias, sem tela nem botão novo. Cabeçalho de
    // 30 + 2 linhas de card (3 desafios em 2 colunas) + 14
    // de respiro = a alturaDesafios que a grade reserva.
    private void DesenharCardsDesafios(float largConteudo,
        float largCard, float altCard, float espGrade)
    {
        var desafios = ProgressoOrbit.DesafiosAtivos;

        GUIStyle stTituloDesafio = CriarEstiloLobby(estiloHeaderTexto);
        stTituloDesafio.fontSize = FonteTexto(17f);
        stTituloDesafio.alignment = TextAnchor.MiddleLeft;
        stTituloDesafio.normal.textColor =
            new Color(0.55f, 0.95f, 1f);
        DesenharLabelCaber(new Rect(0f, 0f, largConteudo * 0.45f, 28f),
            IdiomaOrbit.T("desafio.titulo") + "  (" +
            ProgressoOrbit.DesafiosConcluidosHoje + "/" +
            desafios.Count + ")", stTituloDesafio);
        GUIStyle stSubDesafio = CriarEstiloLobby(estiloHeaderTexto);
        stSubDesafio.fontSize = FonteTexto(13f);
        stSubDesafio.fontStyle = FontStyle.Normal;
        stSubDesafio.alignment = TextAnchor.MiddleRight;
        stSubDesafio.normal.textColor = new Color(0.82f, 0.90f, 1f);
        DesenharLabelCaber(new Rect(largConteudo * 0.45f, 0f,
            largConteudo * 0.55f, 28f),
            IdiomaOrbit.T("desafio.subtitulo"), stSubDesafio);

        GUIStyle stNomeD = CriarEstiloLobby(estiloHeaderTexto);
        stNomeD.fontSize = FonteTexto(17f);
        stNomeD.alignment = TextAnchor.MiddleLeft;
        stNomeD.normal.textColor = Color.white;
        GUIStyle stDescD = CriarEstiloLobby(estiloHeaderTexto);
        stDescD.fontSize = FonteTexto(13f);
        stDescD.fontStyle = FontStyle.Normal;
        stDescD.alignment = TextAnchor.MiddleLeft;
        stDescD.normal.textColor = new Color(0.82f, 0.90f, 1f);
        GUIStyle stRecompensaD = CriarEstiloLobby(estiloHeaderTexto);
        stRecompensaD.fontSize = FonteTexto(13f);
        stRecompensaD.alignment = TextAnchor.MiddleRight;
        stRecompensaD.normal.textColor = new Color(1f, 0.82f, 0.35f);
        GUIStyle stFeitoD = CriarEstiloLobby(estiloHeaderTexto);
        stFeitoD.fontSize = FonteTexto(13f);
        stFeitoD.alignment = TextAnchor.MiddleRight;
        stFeitoD.normal.textColor = new Color(0.45f, 1f, 0.60f);
        GUIStyle stContagemD = CriarEstiloLobby(estiloHeaderTexto);
        stContagemD.fontSize = FonteTexto(14f);
        stContagemD.alignment = TextAnchor.MiddleRight;
        stContagemD.normal.textColor = Color.white;

        for (int i = 0; i < desafios.Count; i++)
        {
            ProgressoOrbit.DesafioAtivo d = desafios[i];
            int coluna = i % 2;
            int linha = i / 2;
            Rect card = new Rect(
                coluna * (largCard + espGrade),
                30f + linha * (altCard + espGrade),
                largCard, altCard);

            DesenharPlacaConquista(card, d.concluido);
            if (d.concluido)
            {
                Color corAntD = GUI.color;
                GUI.color = new Color(0.15f, 0.85f, 0.40f, 0.14f);
                GUI.DrawTexture(card, texBranca);
                GUI.color = corAntD;
                DesenharBordaRetangulo(card,
                    new Color(0.40f, 1f, 0.55f, 0.90f), 2f);
            }

            float ladoIcone = Mathf.Min(altCard - 14f, 68f);
            Rect areaIcone = new Rect(card.x + 14f,
                card.center.y - ladoIcone / 2f,
                ladoIcone, ladoIcone);
            float textoX = card.x + 16f;
            if (DesenharIconeKit(areaIcone, "Icone_Conquista"))
                textoX = areaIcone.xMax + 14f;
            float largTexto = card.xMax - textoX - 16f;

            float nomeH = 24f;
            float nomeY = card.y + 4f;
            float descY = nomeY + nomeH + 1f;
            float descH = 19f;
            float barraH = 11f;
            float barraY = card.yMax - barraH - 8f;

            float recompensaW = 196f;
            string textoNome = (d.concluido ? "★ " : "☆ ") +
                d.definicao.Nome;
            stNomeD.fontSize = FonteTexto(17f);
            AjustarFonteParaCaber(stNomeD, textoNome,
                largTexto - recompensaW - 10f, 10);
            DesenharLabelCaber(new Rect(textoX, nomeY,
                largTexto - recompensaW - 10f, nomeH),
                textoNome, stNomeD);
            Rect areaRecompensa = new Rect(
                card.xMax - 16f - recompensaW, nomeY,
                recompensaW, nomeH);
            if (d.concluido)
            {
                DesenharLabelCaber(areaRecompensa,
                    IdiomaOrbit.T("desafio.concluido"), stFeitoD);
            }
            else
            {
                if (!DesenharIconeKit(new Rect(areaRecompensa.x,
                        areaRecompensa.y + 2f, 20f, 20f),
                        "Icone_Moeda"))
                    areaRecompensa.x -= 24f;
                string textoRecompensa = "+" +
                    d.definicao.recompensaXp + " XP • +" +
                    d.definicao.recompensaMoedas +
                    (PerfilManager.TudoGratisParaTeste
                        ? " NO SALDO" : " MOEDAS");
                AjustarFonteParaCaber(stRecompensaD,
                    textoRecompensa, recompensaW - 24f, 10);
                DesenharLabelCaber(areaRecompensa,
                    IdiomaOrbit.Traduzir(textoRecompensa),
                    stRecompensaD);
            }

            stDescD.wordWrap = false;
            AjustarFonteParaCaber(stDescD, d.definicao.Descricao,
                largTexto, 9);
            DesenharLabelCaber(new Rect(textoX, descY,
                largTexto, descH), d.definicao.Descricao, stDescD);

            float contagemW = 150f;
            DesenharBarraSegmentadaConquista(
                new Rect(textoX, barraY,
                    largTexto - contagemW - 10f, barraH),
                d.Fracao, d.concluido);
            DesenharLabelCaber(new Rect(
                card.xMax - 16f - contagemW, barraY - 5f,
                contagemW, 22f),
                d.progresso + " / " + d.definicao.meta + " • " +
                d.Percentual + "%", stContagemD);
        }
    }

    // Placa do kit desenhado para os cards/filtros das Conquistas;
    // sem o PNG, vidro escuro por código (fallback), sem erro.
    private void DesenharPlacaConquista(Rect area, bool focada)
    {
        Texture2D placa = focada
            ? (ObterBotaoDesenhado("CardConquista_Focado") ??
               ObterBotaoDesenhado("CardConquista_Normal"))
            : ObterBotaoDesenhado("CardConquista_Normal");
        Color corAnt = GUI.color;
        if (placa != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(area, placa, ScaleMode.StretchToFill, true);
        }
        else
        {
            GUI.color = focada
                ? new Color(0.08f, 0.28f, 0.40f, 0.96f)
                : new Color(0.05f, 0.15f, 0.25f, 0.92f);
            GUI.DrawTexture(area, texBranca);
            GUI.color = Color.white;
            DesenharBordaRetangulo(area,
                new Color(0.30f, 0.85f, 1f, focada ? 0.80f : 0.35f), 1.2f);
        }
        GUI.color = corAnt;
    }

    // Barra de progresso em segmentos (12 blocos), como na
    // referência: verde cheia quando concluída, ciano no caminho.
    private void DesenharBarraSegmentadaConquista(Rect area,
        float percentual, bool concluida)
    {
        const int segmentos = 12;
        float esp = 3f;
        float largSeg = (area.width - esp * (segmentos - 1)) / segmentos;
        int cheios = concluida
            ? segmentos
            : Mathf.RoundToInt(Mathf.Clamp01(percentual) * segmentos);
        if (!concluida && percentual > 0f && cheios == 0) cheios = 1;
        Color corAnt = GUI.color;
        for (int i = 0; i < segmentos; i++)
        {
            Rect seg = new Rect(area.x + i * (largSeg + esp), area.y,
                largSeg, area.height);
            GUI.color = i < cheios
                ? (concluida
                    ? new Color(0.35f, 0.95f, 0.50f)
                    : new Color(0.30f, 0.85f, 1f))
                : new Color(0.10f, 0.22f, 0.34f, 0.95f);
            GUI.DrawTexture(seg, texBranca);
        }
        GUI.color = corAnt;
    }

    // Tela OPÇÕES no layout da referência do Edlu: painel com
    // margem (sem cortar), título OPÇÕES — CONFIGURAÇÕES com
    // engrenagem, seções ÁUDIO (sliders de música/efeitos com %),
    // VÍDEO & GRÁFICOS (qualidade Baixa/Média/Alta em segmentos —
    // não existe Ultra no jogo) e ACESSIBILIDADE & CONFORTO
    // (tremida, clarões, texto maior, alto contraste com toggle).
    // Só as 7 opções reais de sempre, salvando como hoje
    // (AjustarOpcao). Foco com ▶, setas ◀ ▶, guia no rodapé
    // trocando PC/controle e VOLTAR pintado embaixo (Opções
    // mantém, fora do carrossel). Padrão visual nosso: linhas
    // CardOpcao e plaquinha de seção do kit desenhado; slider,
    // toggle e segmentos por código; sem os PNGs, vidro escuro.
    private void DesenharTelaOpcoes(float w, float h, PerfilManager perfil)
    {
        OpcoesOrbit.GarantirCarregado();
        Color corTema = new Color(0.18f, 0.85f, 1f);
        float margemJanela = Mathf.Clamp(w * 0.016f, 14f, 28f);
        float largJanela = Mathf.Min(w - margemJanela * 2f, 1120f);
        Rect janela = new Rect((w - largJanela) / 2f, 14f,
            largJanela, h - 14f - 84f);
        DesenharPainelVidroEscuro(janela, corTema);
        DesenharCantoneiras(janela,
            new Color(0.35f, 0.92f, 1f, 0.85f), 26f, 3f);

        // ---------- título + guia + X ----------
        GUIStyle stTitulo = CriarEstiloLobby(estiloHeaderTexto);
        stTitulo.fontSize = Mathf.RoundToInt(26f * OpcoesOrbit.FatorTexto);
        stTitulo.alignment = TextAnchor.MiddleCenter;
        stTitulo.normal.textColor = new Color(0.55f, 0.95f, 1f);
        string tituloOpcoes = "OPÇÕES — CONFIGURAÇÕES";
        Texture2D engrenagem = ObterBotaoDesenhado("EngrenagemOpcoes");
        float largTitulo = 520f;
        float tituloX = janela.center.x - largTitulo / 2f;
        if (engrenagem != null)
        {
            Color corAntG = GUI.color;
            GUI.color = new Color(0.55f, 0.95f, 1f);
            GUI.DrawTexture(new Rect(tituloX - 6f, janela.y + 12f,
                36f, 36f), engrenagem, ScaleMode.ScaleToFit, true);
            GUI.color = corAntG;
        }
        else if (!DesenharIconeKit(new Rect(tituloX - 6f,
            janela.y + 12f, 36f, 36f), "Icone_Opcoes"))
        {
            tituloOpcoes = "⚙ " + tituloOpcoes;
        }
        AjustarFonteParaCaber(stTitulo, tituloOpcoes,
            largTitulo - 34f, 12);
        DesenharLabelLobby(new Rect(tituloX + 34f, janela.y + 8f,
            largTitulo - 34f, 40f), tituloOpcoes, stTitulo);



        // ---------- dados reais (7 de sempre + idioma) ----------
        string[] nomesQualidade = { "Baixa", "Média", "Alta" };
        string[] rotulos =
        {
            "Volume da música",
            "Volume dos efeitos",
            "Qualidade gráfica",
            "Reduzir tremida da câmera",
            "Reduzir clarões",
            "Texto maior",
            "Alto contraste",
            "Idioma / Language"
        };
        bool[] ligados =
        {
            false, false, false,
            OpcoesOrbit.reduzirTremida,
            OpcoesOrbit.reduzirClaroes,
            OpcoesOrbit.textoMaior,
            OpcoesOrbit.altoContraste,
            false // idioma: segmentos, nao toggle
        };
        float[] volumes =
        {
            OpcoesOrbit.volumeMusica,
            OpcoesOrbit.volumeEfeitos
        };

        float pad = 28f;
        float conteudoX = janela.x + pad;
        float conteudoW = janela.width - pad * 2f;
        float topoConteudo = janela.y + 56f;
        float rodapeH = 10f;
        float alturaUtil = janela.yMax - rodapeH - topoConteudo;
        // 4 cabeçalhos de seção + 8 linhas (idioma entrou) +
        // respiros; a linha encolhe em tela baixa p/ caber.
        float altSecao = Mathf.Clamp(alturaUtil * 0.066f, 24f, 30f);
        float espLinha = 8f;
        float espSecao = 14f;
        float altLinha = Mathf.Clamp(
            (alturaUtil - altSecao * 4f - espLinha * 4f -
                espSecao * 3f) / 8f, 22f, 60f);
        float alturaTotal = altSecao * 4f + altLinha * 8f +
            espLinha * 4f + espSecao * 3f;
        float y = topoConteudo +
            Mathf.Max(0f, (alturaUtil - alturaTotal) / 2f);

        GUIStyle stSecao = CriarEstiloLobby(estiloHeaderTexto);
        stSecao.fontSize = Mathf.RoundToInt(15f * OpcoesOrbit.FatorTexto);
        stSecao.alignment = TextAnchor.MiddleCenter;
        stSecao.normal.textColor = new Color(0.55f, 0.95f, 1f);
        GUIStyle stRotulo = CriarEstiloLobby(estiloHeaderTexto);
        stRotulo.fontSize = Mathf.RoundToInt(18f * OpcoesOrbit.FatorTexto);
        stRotulo.alignment = TextAnchor.MiddleLeft;
        GUIStyle stValor = CriarEstiloLobby(estiloHeaderTexto);
        stValor.fontSize = Mathf.RoundToInt(18f * OpcoesOrbit.FatorTexto);
        stValor.alignment = TextAnchor.MiddleCenter;
        stValor.normal.textColor = Color.white;
        GUIStyle stSegmento = CriarEstiloLobby(estiloHeaderTexto);
        stSegmento.fontSize = Mathf.RoundToInt(16f * OpcoesOrbit.FatorTexto);
        stSegmento.alignment = TextAnchor.MiddleCenter;

        string[] secoes = { "ÁUDIO", "VÍDEO & GRÁFICOS",
            "ACESSIBILIDADE & CONFORTO", "IDIOMA / LANGUAGE" };
        int[] linhasPorSecao = { 2, 1, 4, 1 };
        int indice = 0;
        for (int s = 0; s < secoes.Length; s++)
        {
            // Plaquinha da seção + linha até a direita (referência).
            float largPlaquinha = s == 2 ? 300f : s == 3 ? 260f : 210f;
            Rect plaquinha = new Rect(conteudoX, y, largPlaquinha,
                altSecao - 4f);
            Texture2D texPlaquinha =
                ObterBotaoDesenhado("PlacaSecaoOpcoes");
            Color corAntP = GUI.color;
            if (texPlaquinha != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(plaquinha, texPlaquinha,
                    ScaleMode.StretchToFill, true);
            }
            else
            {
                GUI.color = new Color(0.05f, 0.15f, 0.25f, 0.92f);
                GUI.DrawTexture(plaquinha, texBranca);
                GUI.color = Color.white;
                DesenharBordaRetangulo(plaquinha,
                    new Color(0.30f, 0.85f, 1f, 0.45f), 1.2f);
            }
            GUI.color = new Color(0.30f, 0.85f, 1f, 0.35f);
            GUI.DrawTexture(new Rect(plaquinha.xMax + 10f,
                plaquinha.center.y - 1f,
                conteudoX + conteudoW - plaquinha.xMax - 10f, 2f),
                texBranca);
            GUI.color = corAntP;
            DesenharLabelLobby(plaquinha, secoes[s], stSecao);
            y += altSecao;

            for (int l = 0; l < linhasPorSecao[s]; l++, indice++)
            {
                Rect linha = new Rect(conteudoX, y, conteudoW, altLinha);
                // Hover só conta no mouse/teclado (como nas outras
                // telas): com o controle mandando, o mouse parado
                // sobre uma linha acendia uma segunda linha além da
                // focada e o jogador não sabia onde estava.
                bool hover = !ultimoFoiControle
                    && linha.Contains(Event.current.mousePosition);
                if (hover && MouseMexeu()) focoOpcoes = indice;
                bool focado = focoOpcoes == indice;

                float controleX = linha.x + linha.width * 0.46f;
                float controleW = linha.xMax - 18f - controleX;

                if (BotaoComSom(linha, GUIContent.none, GUIStyle.none))
                {
                    focoOpcoes = indice;
                    Vector2 clique = Event.current.mousePosition;
                    if (indice < 2)
                    {
                        // Clique na trilha posiciona o volume;
                        // nas setas, passo de 10% (como hoje).
                        float trilhaW = controleW - 118f;
                        if (clique.x >= controleX &&
                            clique.x <= controleX + trilhaW)
                        {
                            float novo = Mathf.Clamp01(
                                (clique.x - controleX) / trilhaW);
                            if (indice == 0)
                                OpcoesOrbit.volumeMusica = novo;
                            else
                                OpcoesOrbit.volumeEfeitos = novo;
                            OpcoesOrbit.Salvar();
                            SonsOrbit.AtualizarVolumes();
                        }
                        else
                        {
                            AjustarOpcao(indice,
                                clique.x < linha.center.x ? -1 : 1);
                        }
                    }
                    else if (indice == 2)
                    {
                        int segmento = Mathf.Clamp(Mathf.FloorToInt(
                            (clique.x - controleX) /
                            (controleW / 3f)), 0, 2);
                        if (clique.x >= controleX &&
                            segmento != OpcoesOrbit.qualidadeGrafica)
                        {
                            OpcoesOrbit.qualidadeGrafica = segmento;
                            OpcoesOrbit.Salvar();
                            SonsOrbit.AtualizarVolumes();
                        }
                        else if (clique.x < controleX)
                        {
                            AjustarOpcao(indice, -1);
                        }
                    }
                    else if (indice == 7)
                    {
                        // Idioma em segmentos (pt-BR | English);
                        // clique no segmento escolhe, no rotulo volta.
                        int segmento = Mathf.Clamp(Mathf.FloorToInt(
                            (clique.x - controleX) /
                            (controleW /
                                IdiomaOrbit.QuantidadeDisponivel)),
                            0, IdiomaOrbit.QuantidadeDisponivel - 1);
                        if (clique.x >= controleX)
                            IdiomaOrbit.Definir(
                                (IdiomaOrbitTipo)segmento);
                        else
                            AjustarOpcao(indice, -1);
                    }
                    else
                    {
                        AjustarOpcao(indice, 1);
                    }
                }

                DesenharPlacaOpcao(linha, focado || hover);
                if (focado) DesenharCantoneiras(linha,
                    new Color(0.45f, 0.97f, 1f, 0.95f), 18f, 3f);

                // No alto contraste a linha focada ganha o amarelo
                // claro do resto do jogo: branco contra azul quase
                // branco não distinguia o foco nessa tela.
                stRotulo.normal.textColor = focado
                    ? (OpcoesOrbit.altoContraste
                        ? new Color(1f, 0.95f, 0.35f) : Color.white)
                    : new Color(0.90f, 0.95f, 1f);
                DesenharLabelLobby(new Rect(linha.x + 22f, linha.y,
                    controleX - linha.x - 30f, linha.height),
                    (focado ? "▶ " : "    ") + rotulos[indice],
                    stRotulo);

                if (indice < 2)
                {
                    // Slider: trilha + preenchimento + botão
                    // hexagonal aproximado por losango, ◀ % ▶.
                    float trilhaW = controleW - 118f;
                    Rect trilha = new Rect(controleX,
                        linha.center.y - 4f, trilhaW, 8f);
                    Color corAntS = GUI.color;
                    GUI.color = new Color(0.08f, 0.18f, 0.28f, 0.98f);
                    GUI.DrawTexture(trilha, texBranca);
                    GUI.color = new Color(0.30f, 0.88f, 1f);
                    GUI.DrawTexture(new Rect(trilha.x, trilha.y,
                        trilha.width * Mathf.Clamp01(volumes[indice]),
                        trilha.height), texBranca);
                    GUI.color = Color.white;
                    DesenharBordaRetangulo(trilha,
                        new Color(0.35f, 0.90f, 1f, 0.55f), 1f);
                    float botaoCx = trilha.x +
                        trilha.width * Mathf.Clamp01(volumes[indice]);
                    float ladoBotao = 20f;
                    GUI.color = new Color(0.10f, 0.35f, 0.50f, 1f);
                    GUI.DrawTexture(new Rect(botaoCx - ladoBotao / 2f,
                        linha.center.y - ladoBotao / 2f,
                        ladoBotao, ladoBotao), texBranca);
                    GUI.color = Color.white;
                    DesenharBordaRetangulo(new Rect(
                        botaoCx - ladoBotao / 2f,
                        linha.center.y - ladoBotao / 2f,
                        ladoBotao, ladoBotao),
                        new Color(0.55f, 0.97f, 1f), 2f);
                    GUI.color = corAntS;
                    GUI.Label(new Rect(trilha.xMax + 8f, linha.y,
                        110f, linha.height),
                        "◀ " + Mathf.RoundToInt(
                            volumes[indice] * 100f) + "% ▶", stValor);
                }
                else if (indice == 2)
                {
                    // Qualidade em 3 segmentos (Baixa/Média/Alta;
                    // sem Ultra, que não existe no jogo).
                    float segW = controleW / 3f;
                    for (int q = 0; q < 3; q++)
                    {
                        float altSegQ = Mathf.Min(34f, altLinha - 2f);
                        Rect seg = new Rect(controleX + q * segW,
                            linha.center.y - altSegQ / 2f,
                            segW - 4f, altSegQ);
                        bool escolhido =
                            OpcoesOrbit.qualidadeGrafica == q;
                        Color corAntQ = GUI.color;
                        GUI.color = escolhido
                            ? new Color(0.10f, 0.42f, 0.58f, 0.98f)
                            : new Color(0.05f, 0.13f, 0.22f, 0.92f);
                        GUI.DrawTexture(seg, texBranca);
                        GUI.color = Color.white;
                        DesenharBordaRetangulo(seg, escolhido
                            ? new Color(0.45f, 0.97f, 1f, 0.98f)
                            : new Color(0.30f, 0.70f, 0.90f, 0.40f),
                            escolhido ? 2f : 1.2f);
                        GUI.color = corAntQ;
                        stSegmento.normal.textColor = escolhido
                            ? Color.white
                            : new Color(0.72f, 0.84f, 0.94f);
                        GUI.Label(seg, IdiomaOrbit.Traduzir(escolhido
                            ? "◀ " + nomesQualidade[q] + " ▶"
                            : nomesQualidade[q]), stSegmento);
                    }
                }
                else if (indice == 7)
                {
                    // Idioma: segmentos com o nome no proprio
                    // idioma; espanhol depois entra sozinho aqui
                    // ao subir QuantidadeDisponivel (IdiomaOrbit).
                    float segW = controleW /
                        IdiomaOrbit.QuantidadeDisponivel;
                    float altSeg = Mathf.Min(34f, altLinha - 2f);
                    for (int q = 0;
                        q < IdiomaOrbit.QuantidadeDisponivel; q++)
                    {
                        Rect seg = new Rect(controleX + q * segW,
                            linha.center.y - altSeg / 2f,
                            segW - 4f, altSeg);
                        bool escolhido =
                            (int)IdiomaOrbit.Atual == q;
                        Color corAntI = GUI.color;
                        GUI.color = escolhido
                            ? new Color(0.10f, 0.42f, 0.58f, 0.98f)
                            : new Color(0.05f, 0.13f, 0.22f, 0.92f);
                        GUI.DrawTexture(seg, texBranca);
                        GUI.color = Color.white;
                        DesenharBordaRetangulo(seg, escolhido
                            ? new Color(0.45f, 0.97f, 1f, 0.98f)
                            : new Color(0.30f, 0.70f, 0.90f, 0.40f),
                            escolhido ? 2f : 1.2f);
                        GUI.color = corAntI;
                        stSegmento.normal.textColor = escolhido
                            ? Color.white
                            : new Color(0.72f, 0.84f, 0.94f);
                        string nomeIdioma =
                            IdiomaOrbit.NomeExibicao(
                                (IdiomaOrbitTipo)q);
                        GUI.Label(seg, escolhido
                            ? "◀ " + nomeIdioma + " ▶"
                            : nomeIdioma, stSegmento);
                    }
                }
                else
                {
                    // Toggle: pílula + botão, ◀ LIGADO/DESLIGADO ▶.
                    bool ligado = ligados[indice];
                    Rect pilula = new Rect(controleX,
                        linha.center.y - 14f, 66f, 28f);
                    Color corAntT = GUI.color;
                    GUI.color = ligado
                        ? new Color(0.10f, 0.55f, 0.35f, 0.98f)
                        : new Color(0.35f, 0.14f, 0.16f, 0.95f);
                    GUI.DrawTexture(pilula, texBranca);
                    GUI.color = Color.white;
                    DesenharBordaRetangulo(pilula, ligado
                        ? new Color(0.45f, 1f, 0.65f, 0.90f)
                        : new Color(0.90f, 0.55f, 0.55f, 0.55f), 1.5f);
                    float ladoBotao = 22f;
                    float botaoX = ligado
                        ? pilula.xMax - ladoBotao - 3f
                        : pilula.x + 3f;
                    GUI.color = new Color(0.92f, 0.97f, 1f);
                    GUI.DrawTexture(new Rect(botaoX,
                        linha.center.y - ladoBotao / 2f,
                        ladoBotao, ladoBotao), texBranca);
                    GUI.color = corAntT;
                    GUI.Label(new Rect(pilula.xMax + 18f, linha.y,
                        controleW - 84f, linha.height),
                        IdiomaOrbit.Traduzir("◀ " + (ligado ? "LIGADO" : "DESLIGADO") +
                        " ▶"), stValor);
                }

                y += altLinha + (l < linhasPorSecao[s] - 1
                    ? espLinha : espSecao);
            }
        }


        // ---------- VOLTAR pintado embaixo (Opções mantém) ----------
        Rect btnVoltar = new Rect((w - 210f) / 2f, h - 76f, 210f, 66f);
        if (DesenharBotaoVoltarDesenhado(btnVoltar, false, -1))
        {
            OpcoesOrbit.Salvar();
            telaAtual = TelaMenu.Lobby;
        }
    }

    // Placa do kit desenhado para as linhas das Opções; sem o
    // PNG, vidro escuro por código (fallback), sem erro.
    private void DesenharPlacaOpcao(Rect area, bool focada)
    {
        Texture2D placa = focada
            ? (ObterBotaoDesenhado("CardOpcao_Focado") ??
               ObterBotaoDesenhado("CardOpcao_Normal"))
            : ObterBotaoDesenhado("CardOpcao_Normal");
        Color corAnt = GUI.color;
        if (placa != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(area, placa, ScaleMode.StretchToFill, true);
        }
        else
        {
            GUI.color = focada
                ? new Color(0.08f, 0.28f, 0.40f, 0.96f)
                : new Color(0.05f, 0.15f, 0.25f, 0.92f);
            GUI.DrawTexture(area, texBranca);
            GUI.color = Color.white;
            DesenharBordaRetangulo(area,
                new Color(0.30f, 0.85f, 1f, focada ? 0.80f : 0.35f), 1.2f);
        }
        GUI.color = corAnt;
    }

    // Tela COMO JOGAR no layout da referência do Edlu (foto de
    // 17/12): título COMO JOGAR — GUIA TÁTICO e 3 colunas —
    // OBJETIVO + MODOS DE JOGO; VOAR & COMBATE com as teclas em
    // caixinhas + RESTAURAÇÃO; COMANDO DE SOLDADOS + REGRAS DE
    // COMBATE + MENUS & NAVEGAÇÃO. Textos conferidos com os
    // controles reais do código (LiderController/CameraIsometrica):
    // a pintura errava o R3/V (V repete, Backspace cancela) e
    // omitia pausa/View/creeps, que entraram nas regras/menus.
    // Padrão visual nosso (kit desenhado), sem cortar e com o
    // VOLTAR pintado embaixo (fora do carrossel, como Opções).
    private void DesenharTelaComoJogar(float w, float h, PerfilManager perfil)
    {
        Color corTema = new Color(0.18f, 0.85f, 1f);
        float margemJanela = Mathf.Clamp(w * 0.016f, 14f, 28f);
        float largJanela = Mathf.Min(w - margemJanela * 2f, 1400f);
        Rect janela = new Rect((w - largJanela) / 2f, 14f,
            largJanela, h - 14f - 80f);
        DesenharPainelVidroEscuro(janela, corTema);
        DesenharCantoneiras(janela,
            new Color(0.35f, 0.92f, 1f, 0.85f), 26f, 3f);

        // ---------- título + guia + X ----------
        GUIStyle stTitulo = CriarEstiloLobby(estiloHeaderTexto);
        stTitulo.fontSize = Mathf.RoundToInt(26f * OpcoesOrbit.FatorTexto);
        stTitulo.alignment = TextAnchor.MiddleCenter;
        stTitulo.normal.textColor = new Color(0.55f, 0.95f, 1f);
        string tituloGuia = "COMO JOGAR — GUIA TÁTICO";
        float largTitulo = 560f;
        float tituloX = janela.center.x - largTitulo / 2f;
        if (!DesenharEmblemaGuia(new Rect(tituloX - 6f, janela.y + 12f,
                36f, 36f), "Guia_Interrogacao"))
            tituloGuia = "?  " + tituloGuia;
        AjustarFonteParaCaber(stTitulo, tituloGuia,
            largTitulo - 34f, 12);
        DesenharLabelLobby(new Rect(tituloX + 34f, janela.y + 8f,
            largTitulo - 34f, 40f), tituloGuia, stTitulo);



        // ---------- 3 colunas proporcionais, sem cortar ----------
        float pad = 22f;
        float gap = 16f;
        float colW = (janela.width - pad * 2f - gap * 2f) / 3f;
        float topo = janela.y + 56f;
        float rodapeH = 10f;
        float alturaUtil = janela.yMax - rodapeH - topo;
        float escala = Mathf.Clamp(alturaUtil / 760f, 0.68f, 1f);

        GUIStyle stSecao = CriarEstiloLobby(estiloHeaderTexto);
        stSecao.fontSize = Mathf.RoundToInt(19f * escala *
            OpcoesOrbit.FatorTexto);
        stSecao.alignment = TextAnchor.MiddleLeft;
        stSecao.normal.textColor = new Color(0.55f, 0.95f, 1f);
        GUIStyle stTexto = CriarEstiloLobby(estiloHeaderTexto);
        stTexto.fontSize = Mathf.RoundToInt(15f * escala *
            OpcoesOrbit.FatorTexto);
        stTexto.fontStyle = FontStyle.Normal;
        stTexto.alignment = TextAnchor.UpperLeft;
        stTexto.wordWrap = true;
        stTexto.normal.textColor = new Color(0.93f, 0.97f, 1f);
        GUIStyle stModo = CriarEstiloLobby(estiloHeaderTexto);
        stModo.fontSize = Mathf.RoundToInt(18f * escala *
            OpcoesOrbit.FatorTexto);
        stModo.alignment = TextAnchor.MiddleLeft;
        stModo.normal.textColor = new Color(0.55f, 0.95f, 1f);

        float altCab = 34f * escala + 6f;

        // ===== coluna 1: OBJETIVO + MODOS DE JOGO =====
        float x1 = janela.x + pad;
        float altObjetivo = alturaUtil * 0.30f;
        Rect cardObjetivo = new Rect(x1, topo, colW, altObjetivo);
        DesenharPlacaGuia(cardObjetivo, false);
        DesenharCabecalhoGuia(cardObjetivo, "Guia_Alvo", "OBJETIVO",
            stSecao, escala);
        DesenharLabelLobby(new Rect(cardObjetivo.x + 18f,
            cardObjetivo.y + altCab, colW - 36f,
            altObjetivo - altCab - 12f),
            "Domine tudo! Neutralize postos avançados destruindo-os " +
            "até a vida zerar e capture com 2+ infantaria dentro do " +
            "anel por 4s (eles geram energia). Destrua a base central " +
            "inimiga antes que destruam a sua!",
            stTexto);

        Rect cardModos = new Rect(x1, topo + altObjetivo + gap, colW,
            alturaUtil - altObjetivo - gap);
        DesenharPlacaGuia(cardModos, false);
        DesenharLabelLobby(new Rect(cardModos.x + 18f, cardModos.y + 8f,
            colW - 36f, altCab - 8f), "MODOS DE JOGO", stSecao);
        string[] emblemasModo =
            { "Guia_Bussola", "Guia_Bandeira", "Guia_Escudo" };
        string[] nomesModo =
            { "MODO LIVRE", "CAMPANHA", "SOBREVIVÊNCIA" };
        string[] descModo =
        {
            "5 mapas, escolha a dificuldade.",
            "30 fases por nível, subchefe e chefe a cada 5 fases, cada um com mapa próprio único.",
            "Defenda sua base de ondas e bata recordes."
        };
        float altModo = (cardModos.height - altCab - 28f) / 3f;
        for (int m = 0; m < 3; m++)
        {
            Rect linhaModo = new Rect(cardModos.x + 14f,
                cardModos.y + altCab + m * (altModo + 8f),
                colW - 28f, altModo - 8f);
            DesenharPlacaGuia(linhaModo, false);
            float lado = Mathf.Min(linhaModo.height - 16f, 56f * escala);
            DesenharEmblemaGuia(new Rect(linhaModo.x + 14f,
                linhaModo.center.y - lado / 2f, lado, lado),
                emblemasModo[m]);
            DesenharLabelLobby(new Rect(linhaModo.x + lado + 26f,
                linhaModo.y + 8f, linhaModo.width - lado - 40f,
                26f * escala + 6f), nomesModo[m], stModo);
            DesenharLabelLobby(new Rect(linhaModo.x + lado + 26f,
                linhaModo.y + 36f * escala + 8f,
                linhaModo.width - lado - 40f,
                linhaModo.height - 44f * escala - 12f),
                descModo[m], stTexto);
        }

        // ===== coluna 2: VOAR & COMBATE + RESTAURAÇÃO =====
        float x2 = x1 + colW + gap;
        float altRestauracao = alturaUtil * 0.16f;
        Rect cardVoar = new Rect(x2, topo, colW,
            alturaUtil - altRestauracao - gap);
        DesenharPlacaGuia(cardVoar, false);
        DesenharCabecalhoGuia(cardVoar, "Guia_Controle",
            "VOAR & COMBATE", stSecao, escala);
        string[] teclasVoar =
        {
            "ESPAÇO / A", "F / RB", "R / B", "T / Y", "LT/RT / Scroll", "L3 / E"
        };
        string[] textosVoar =
        {
            "Voar e Pousar (no chão ataca chão/postos, no ar ataca naves).",
            "Embarcar e Soltar até 5 soldados.",
            "Tiro triplo.",
            "Poder especial do personagem.",
            "Zoom da câmera (LT aproxima, RT afasta).",
            "Evoluir base central ou posto avançado próximo."
        };
        float altLinhaVoar = (cardVoar.height - altCab - 28f) / 6f;
        for (int i = 0; i < 6; i++)
        {
            Rect linha = new Rect(cardVoar.x + 14f,
                cardVoar.y + altCab + i * (altLinhaVoar + 6f),
                colW - 28f, altLinhaVoar - 6f);
            DesenharLinhaGuia(linha, teclasVoar[i], textosVoar[i],
                stTexto, escala);
        }

        Rect cardRestauracao = new Rect(x2,
            topo + cardVoar.height + gap, colW, altRestauracao);
        DesenharPlacaGuia(cardRestauracao, false);
        float ladoAlerta = Mathf.Min(altRestauracao - 20f, 40f * escala);
        if (!DesenharEmblemaGuia(new Rect(cardRestauracao.x + 14f,
                cardRestauracao.y + 12f, ladoAlerta, ladoAlerta),
                "Guia_Alerta"))
            ladoAlerta = 0f;
        GUIStyle stRestauracao = CriarEstiloLobby(stTexto);
        stRestauracao.fontStyle = FontStyle.Bold;
        DesenharLabelLobby(new Rect(cardRestauracao.x + ladoAlerta + 24f,
            cardRestauracao.y + 12f,
            colW - ladoAlerta - 42f, altRestauracao - 24f),
            "RESTAURAÇÃO: cure-se sobre a base central (rápido) ou " +
            "sobre postos dominados (devagar, cura também os " +
            "embarcados) — só após 3s sem sofrer dano.",
            stRestauracao);

        // ===== coluna 3: COMANDO + REGRAS + MENUS =====
        float x3 = x2 + colW + gap;
        Rect cardComando = new Rect(x3, topo, colW, alturaUtil);
        DesenharPlacaGuia(cardComando, false);
        DesenharCabecalhoGuia(cardComando, "Guia_Pessoas",
            "COMANDO DE SOLDADOS", stSecao, escala);
        string[] teclasComando =
        {
            "D-pad / TAB", "D-pad ▲ / Z, 4–8", "R3 / V", "D-pad ▼ / 1–3, G", "Q / LB"
        };
        string[] textosComando =
        {
            "Trocar card de soldado.",
            "Criar soldado (clique no card). Segurar D-pad ▲, [C] ou clique direito no card: fila automática (selo AUTO).",
            "Repetir última encomenda; segurar R3 cancela e desliga o AUTO daquela tropa (teclado: Backspace).",
            "Ordens: Avançar • Seguir • Defender • Patrulhar (teclado: 1/2/3 e G patrulha).",
            "Selecionar soldados próximos. Segurar [Q]/[LB] perto de um seu marca para reciclar; segurar de novo confirma e devolve metade do custo conforme a vida."
        };
        float y3 = cardComando.y + altCab;
        float altLinhaComando = alturaUtil * 0.060f;
        for (int i = 0; i < 5; i++)
        {
            Rect linha = new Rect(cardComando.x + 14f, y3,
                colW - 28f, altLinhaComando - 6f);
            DesenharLinhaGuia(linha, teclasComando[i],
                textosComando[i], stTexto, escala);
            y3 += altLinhaComando;
        }

        y3 += 8f;
        DesenharLabelLobby(new Rect(cardComando.x + 18f, y3,
            colW - 36f, altCab - 8f), "REGRAS DE COMBATE", stSecao);
        y3 += altCab;
        float altRegras = alturaUtil * 0.14f;
        DesenharLabelLobby(new Rect(cardComando.x + 18f, y3,
            colW - 36f, altRegras),
            "• Renasce em 5s na base central se morrer. Comandante " +
            "inimigo também renasce.\n" +
            "• Fique atento ao radar (canto inferior esquerdo) e ao " +
            "alerta de base sob ataque!\n" +
            "• No Livre e na Campanha, as bases centrais soltam " +
            "soldadinhos automáticos de tempos em tempos.\n" +
            "• Torre Fixa e Gerador: estruturas que você embarca " +
            "e solta onde quiser. A Torre atira sozinha; o " +
            "Gerador rende +3 de energia/s. Ordem não move " +
            "estrutura — reembarque para reposicionar.",
            stTexto);
        y3 += altRegras + 6f;

        DesenharLabelLobby(new Rect(cardComando.x + 18f, y3,
            colW - 36f, altCab - 8f), "MENUS & NAVEGAÇÃO", stSecao);
        y3 += altCab;
        float altLinhaMenu = (cardComando.yMax - 14f - y3) / 3f;
        DesenharLinhaGuia(new Rect(cardComando.x + 14f, y3,
            colW - 28f, altLinhaMenu - 6f), "LB / RB",
            "Trocar abas do topo; na Bolsa/Loja/Conquistas, [Y] ou [Q/E] troca a categoria/filtro.",
            stTexto, escala);
        DesenharLinhaGuia(new Rect(cardComando.x + 14f,
            y3 + altLinhaMenu, colW - 28f, altLinhaMenu - 6f),
            "D-pad / Analógico",
            "Navegar (WASD/setas no PC), [A/Enter] Confirmar, [B/ESC] Voltar.", stTexto, escala);
        DesenharLinhaGuia(new Rect(cardComando.x + 14f,
            y3 + altLinhaMenu * 2f, colW - 28f, altLinhaMenu - 6f),
            "Start / ESC",
            "Pausa na batalha; na Sobrevivência, " +
            "[View / Enter] inicia a onda já.", stTexto, escala);


        // ---------- VOLTAR pintado embaixo (Como Jogar mantém) ----------
        Rect btnVoltar = new Rect((w - 210f) / 2f, h - 76f, 210f, 66f);
        if (DesenharBotaoVoltarDesenhado(btnVoltar, false, -1))
            telaAtual = TelaMenu.Lobby;
    }

    // Placa do kit desenhado para os cards/linhas do guia; sem o
    // PNG, vidro escuro por código (fallback), sem erro.
    private void DesenharPlacaGuia(Rect area, bool focada)
    {
        Texture2D placa = focada
            ? (ObterBotaoDesenhado("CardGuia_Focado") ??
               ObterBotaoDesenhado("CardGuia_Normal"))
            : ObterBotaoDesenhado("CardGuia_Normal");
        Color corAnt = GUI.color;
        if (placa != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(area, placa, ScaleMode.StretchToFill, true);
        }
        else
        {
            GUI.color = focada
                ? new Color(0.08f, 0.28f, 0.40f, 0.96f)
                : new Color(0.05f, 0.15f, 0.25f, 0.92f);
            GUI.DrawTexture(area, texBranca);
            GUI.color = Color.white;
            DesenharBordaRetangulo(area,
                new Color(0.30f, 0.85f, 1f, focada ? 0.80f : 0.35f), 1.2f);
        }
        GUI.color = corAnt;
    }

    // Emblema do guia (Guia_*.png tingível); false se faltar.
    private bool DesenharEmblemaGuia(Rect area, string nome)
    {
        Texture2D emblema = ObterBotaoDesenhado(nome);
        if (emblema == null) return false;
        Color corAnt = GUI.color;
        GUI.color = new Color(0.55f, 0.95f, 1f);
        GUI.DrawTexture(area, emblema, ScaleMode.ScaleToFit, true);
        GUI.color = corAnt;
        return true;
    }

    // Cabeçalho de seção do guia: emblema + título + linha.
    private void DesenharCabecalhoGuia(Rect card, string emblema,
        string titulo, GUIStyle stSecao, float escala)
    {
        float lado = 34f * escala + 6f;
        float xTexto = card.x + 18f;
        if (DesenharEmblemaGuia(new Rect(card.x + 16f, card.y + 8f,
                lado, lado), emblema))
            xTexto += lado + 10f;
        DesenharLabelLobby(new Rect(xTexto, card.y + 8f,
            card.xMax - xTexto - 14f, lado), titulo, stSecao);
        Color corAnt = GUI.color;
        GUI.color = new Color(0.30f, 0.85f, 1f, 0.35f);
        GUI.DrawTexture(new Rect(card.x + 18f, card.y + lado + 12f,
            card.width - 36f, 2f), texBranca);
        GUI.color = corAnt;
    }

    // Linha do guia: caixinha com a tecla/botão + texto ao lado.
    private void DesenharLinhaGuia(Rect linha, string tecla,
        string texto, GUIStyle stTexto, float escala)
    {
        DesenharPlacaGuia(linha, false);
        GUIStyle stTecla = CriarEstiloLobby(estiloHeaderTexto);
        stTecla.fontSize = Mathf.RoundToInt(14f * escala *
            OpcoesOrbit.FatorTexto);
        stTecla.alignment = TextAnchor.MiddleCenter;
        stTecla.wordWrap = false;
        stTecla.normal.textColor = Color.white;
        float largTecla = Mathf.Clamp(
            stTecla.CalcSize(new GUIContent(tecla)).x + 22f,
            64f, linha.width * 0.42f);
        float altTecla = Mathf.Min(linha.height - 14f, 34f * escala + 6f);
        Rect caixinha = new Rect(linha.x + 12f,
            linha.center.y - altTecla / 2f, largTecla, altTecla);
        Color corAnt = GUI.color;
        GUI.color = new Color(0.04f, 0.12f, 0.20f, 0.98f);
        GUI.DrawTexture(caixinha, texBranca);
        GUI.color = Color.white;
        DesenharBordaRetangulo(caixinha,
            new Color(0.45f, 0.92f, 1f, 0.85f), 1.5f);
        GUI.color = corAnt;
        GUI.Label(caixinha, IdiomaOrbit.Traduzir(tecla), stTecla);
        GUIStyle stLinha = CriarEstiloLobby(stTexto);
        stLinha.alignment = TextAnchor.MiddleLeft;
        DesenharLabelLobby(new Rect(caixinha.xMax + 12f, linha.y + 4f,
            linha.xMax - caixinha.xMax - 24f, linha.height - 8f),
            texto, stLinha);
    }

    // Raridade derivada do preço (não existe campo no
    // catálogo), UMA escala só para Bolsa e Loja: antes o
    // mesmo item era RARA/ÉPICA na Bolsa e COMUM/RARO na Loja
    // (ex.: Rover 250, Sniper 300, Titã 850). A escala que
    // fica é a da Loja (referência do Edlu), em
    // RaridadeLojaPorPreco/CorRaridadeLoja.
    private string RaridadePorPreco(int preco) =>
        RaridadeLojaPorPreco(preco);

    private Color CorRaridade(string raridade) =>
        CorRaridadeLoja(raridade);

    // Barra de atributo da coluna de detalhes: rótulo, 10 blocos
    // segmentados e o valor real à direita (igual à referência).
    private void DesenharBarraDetalheBolsa(Rect area, string rotulo,
        float fracao, string valor)
    {
        GUIStyle st = CriarEstiloLobby(estiloHeaderTexto);
        st.fontSize = Mathf.RoundToInt(12f * OpcoesOrbit.FatorTexto);
        st.alignment = TextAnchor.MiddleLeft;
        st.normal.textColor = new Color(0.82f, 0.92f, 1f);
        DesenharLabelLobby(new Rect(area.x, area.y, 92f, area.height),
            rotulo, st);

        GUIStyle stVal = CriarEstiloLobby(estiloHeaderTexto);
        stVal.fontSize = Mathf.RoundToInt(13f * OpcoesOrbit.FatorTexto);
        stVal.alignment = TextAnchor.MiddleRight;
        stVal.normal.textColor = Color.white;
        DesenharLabelLobby(new Rect(area.xMax - 52f, area.y, 52f,
            area.height), valor, stVal);

        int blocos = 10;
        float x0 = area.x + 96f;
        float largTotal = area.width - 96f - 58f;
        float largBloco = (largTotal - (blocos - 1) * 3f) / blocos;
        int acesos = Mathf.Clamp(
            Mathf.RoundToInt(Mathf.Clamp01(fracao) * blocos), 1, blocos);
        Color corAnt = GUI.color;
        for (int i = 0; i < blocos; i++)
        {
            GUI.color = i < acesos
                ? new Color(0.35f, 0.85f, 1f, 0.95f)
                : new Color(0.35f, 0.55f, 0.75f, 0.28f);
            GUI.DrawTexture(new Rect(x0 + i * (largBloco + 3f),
                area.y + area.height * 0.30f, largBloco,
                area.height * 0.40f), texBranca);
        }
        GUI.color = corAnt;
    }

    // BOLSA no layout da referência do Edlu (foto de 17/12):
    // painel grande; esquerda = categorias + EQUIPAMENTO ATIVO
    // (vitrine 3D flutuando da nave equipada) + nome/skin/raridade
    // + ESQUADRÃO ATIVO (5 miniaturas); centro = INVENTÁRIO
    // [n/total] em grade 4 colunas com retrato/nome/EQUIPADO e
    // cadeado nos slots vazios; direita = DETALHES DO ITEM com
    // vitrine, classe·raridade, 4 barras com valores reais do
    // catálogo/código (sem atributo inventado),
    // descrição, botão verde EQUIPADO/EQUIPAR e rodapé pequeno
    // A SELECIONAR / B VOLTAR. Padrão visual do kit desenhado
    // (CardBolsa/BotaoEquipar/Cadeado/BotaoPadrao em
    // Modelos3D/Botoes/); sem os PNGs, desenho por código.
    // O que é pintura na referência e NÃO vem daqui: os retratos
    // pintados dos cards (usamos os retratos reais do jogo), a
    // plataforma holográfica desenhada (a nossa é a vitrine 3D
    // flutuando + anéis por código) e a fonte (a do jogo).
    private void DesenharTelaBolsaEstiloGrade(float w, float h, PerfilManager perfil)
    {
        Color corTemaBolsa = new Color(0.18f, 0.85f, 1f);
        // Painel sempre com margem nas laterais e embaixo, em
        // qualquer proporção (a foto do Edlu cortava nos cantos).
        float margemJanela = Mathf.Clamp(w * 0.016f, 14f, 28f);
        float largJanela = Mathf.Min(w - margemJanela * 2f, 1460f);
        Rect janela = new Rect((w - largJanela) / 2f, 70f,
            largJanela, h - 70f - 16f);
        // Colunas proporcionais à largura do painel (antes eram
        // fixas 300/324 e apertavam/cortavam em tela estreita).
        float largColEsq = Mathf.Clamp(janela.width * 0.235f, 238f, 300f);
        float largColDir = Mathf.Clamp(janela.width * 0.255f, 258f, 324f);
        DesenharPainelVidroEscuro(janela, corTemaBolsa);
        DesenharCantoneiras(janela,
            new Color(0.35f, 0.92f, 1f, 0.85f), 26f, 3f);



        // ---------- dados da categoria atual (só itens possuídos) ----------
        List<int> ids = new List<int>();
        List<string> nomes = new List<string>();
        List<bool> equipados = new List<bool>();
        List<string> textoPlaquinha = new List<string>();
        List<Color> coresEmblema = new List<Color>();
        List<Texture2D> icones = new List<Texture2D>();
        List<Color> tintsIcone = new List<Color>();
        List<DadosTropaCatalogo> tropasRef = new List<DadosTropaCatalogo>();
        int totalCatalogo = 0;

        Color[] paletaPersonagens =
        {
            new Color(0.20f, 0.55f, 1.00f), new Color(0.25f, 0.90f, 0.35f),
            new Color(0.58f, 0.20f, 0.88f), new Color(0.75f, 0.80f, 0.88f),
            new Color(0.35f, 0.75f, 0.20f), new Color(0.10f, 0.85f, 0.90f),
            new Color(0.90f, 0.25f, 0.65f), new Color(0.55f, 0.35f, 1.00f),
            new Color(0.95f, 0.55f, 0.15f), new Color(0.95f, 0.80f, 0.15f)
        };
        Color[] paletaSoldados =
        {
            new Color(0.30f, 0.65f, 0.95f), new Color(0.35f, 0.90f, 0.55f),
            new Color(0.55f, 0.60f, 0.70f), new Color(0.95f, 0.60f, 0.20f),
            new Color(0.85f, 0.35f, 0.25f), new Color(0.45f, 0.95f, 0.30f),
            new Color(0.25f, 0.90f, 0.85f), new Color(0.65f, 0.40f, 0.95f),
            new Color(0.95f, 0.85f, 0.30f), new Color(0.95f, 0.30f, 0.55f),
            new Color(0.40f, 0.75f, 0.85f), new Color(0.30f, 0.95f, 0.80f),
            new Color(0.25f, 0.90f, 0.45f), // 12 Caminhão Médico: verde
            new Color(0.35f, 0.80f, 0.95f), // 13 Torre Fixa: aço ciano
            new Color(1.00f, 0.85f, 0.25f)  // 14 Gerador: amarelo energia
        };

        if (abaBolsa == 0)
        {
            totalCatalogo = perfil.catalogoLideres.Count;
            foreach (var l in perfil.catalogoLideres)
            {
                if (!perfil.PossuiLider(l.id)) continue;
                bool eq = (perfil.liderEquipadoId == l.id);
                ids.Add(l.id);
                nomes.Add(l.nome);
                equipados.Add(eq);
                textoPlaquinha.Add(eq ? "EQUIPADO" : "");
                coresEmblema.Add(paletaPersonagens[
                    Mathf.Clamp(l.id, 0, paletaPersonagens.Length - 1)]);
                icones.Add(ObterRetratoLider(l.id));
                tintsIcone.Add(Color.white);
                tropasRef.Add(null);
            }
        }
        else if (abaBolsa == 1)
        {
            totalCatalogo = perfil.catalogoTropas.Count;
            foreach (var tr in perfil.catalogoTropas)
            {
                if (!perfil.PossuiTropa(tr.id)) continue;
                int slotJa = ObterSlotOndeTropaEstaEquipada(perfil, tr.id);
                bool jaEquipado = (slotJa != -1);
                ids.Add(tr.id);
                nomes.Add(tr.nomeCurto);
                equipados.Add(jaEquipado);
                // Só "EQUIPADO": com o slot o texto ficava largo
                // demais pra plaquinha do card e cortava (foto dele).
                textoPlaquinha.Add(jaEquipado ? "EQUIPADO" : "");
                coresEmblema.Add(paletaSoldados[
                    Mathf.Clamp(tr.id, 0, paletaSoldados.Length - 1)]);
                icones.Add(ObterRetratoTropa(tr.id));
                tintsIcone.Add(Color.white);
                tropasRef.Add(tr);
            }
        }
        else
        {
            totalCatalogo = perfil.SkinsDoLiderEquipado().Count;
            foreach (var sk in perfil.SkinsDoLiderEquipado())
            {
                if (!perfil.PossuiSkin(sk.id)) continue;
                bool eq = (perfil.skinEquipadaId == sk.id);
                ids.Add(sk.id);
                nomes.Add(sk.nome);
                equipados.Add(eq);
                textoPlaquinha.Add(eq ? "EQUIPADO" : "");
                coresEmblema.Add(sk.corSkin);
                icones.Add(ObterRetratoLider(perfil.liderEquipadoId));
                tintsIcone.Add(sk.numeroSkin > 0
                    ? Color.Lerp(Color.white, sk.corSkin, 0.55f)
                    : Color.white);
                tropasRef.Add(null);
            }
        }

        if (ids.Count > 0)
            focoGradeIndex = Mathf.Clamp(focoGradeIndex, 0, ids.Count - 1);
        else
            focoGradeIndex = 0;

        DadosLider liderEq = perfil.ObterLiderEquipado();
        DadosSkin skinEq = perfil.ObterSkinEquipada();
        DadosTropaCatalogo tropaHoverBolsa = null;
        Rect rectHoverBolsaTela = Rect.zero;

        // ---------- coluna esquerda ----------
        Rect colEsq = new Rect(janela.x + 14f, janela.y + 44f,
            largColEsq, janela.height - 58f);
        DesenharPainelVidroEscuro(colEsq, new Color(0.16f, 0.65f, 0.90f));
        DesenharCantoneiras(colEsq,
            new Color(0.35f, 0.92f, 1f, 0.70f), 20f, 2.5f);

        GUIStyle stTitCol = CriarEstiloLobby(estiloHeaderTexto);
        stTitCol.fontSize = FonteTexto(17f);
        stTitCol.alignment = TextAnchor.MiddleLeft;
        stTitCol.normal.textColor = Color.white;
        Texture2D icBolsa = ObterIconeKit("Icone_Bolsa");
        float xTit = colEsq.x + 16f;
        if (icBolsa != null)
        {
            GUI.DrawTexture(new Rect(xTit, colEsq.y + 10f, 24f, 24f),
                icBolsa, ScaleMode.ScaleToFit, true);
            xTit += 32f;
        }
        DesenharLabelLobby(new Rect(xTit, colEsq.y + 8f,
            colEsq.width - (xTit - colEsq.x) - 10f, 28f),
            "BOLSA DE EQUIPE", stTitCol);

        string[] categorias =
        {
            "1. NAVES / PERSONAGEM", "2. SOLDADOS", "3. SKINS DA NAVE"
        };
        for (int c = 0; c < 3; c++)
        {
            bool selecionada = (abaBolsa == c);
            Rect btnCat = new Rect(colEsq.x + 14f,
                colEsq.y + 46f + c * 54f, colEsq.width - 28f, 46f);
            bool hoverCat = btnCat.Contains(Event.current.mousePosition);

            if (BotaoComSom(btnCat, GUIContent.none, GUIStyle.none))
            {
                abaBolsa = c;
                focoGradeIndex = 0;
                focoNaBarraSlotsBolsa = false;
                scrollPos = Vector2.zero;
            }

            Texture2D placaCat = (selecionada || hoverCat)
                ? (ObterBotaoDesenhado("BotaoPadrao_Focado")
                    ?? ObterBotaoDesenhado("BotaoPadrao_Normal"))
                : ObterBotaoDesenhado("BotaoPadrao_Normal");
            if (placaCat != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(btnCat, placaCat,
                    ScaleMode.StretchToFill, true);
            }
            else
            {
                GUI.color = selecionada
                    ? new Color(0.12f, 0.42f, 0.58f, 0.96f)
                    : (hoverCat ? new Color(0.10f, 0.22f, 0.34f, 0.92f)
                        : new Color(0.05f, 0.09f, 0.15f, 0.90f));
                GUI.DrawTexture(btnCat, texBranca);
                GUI.color = Color.white;
                DesenharBordaRetangulo(btnCat,
                    selecionada ? corTemaBolsa
                        : new Color(1f, 1f, 1f, 0.16f),
                    selecionada ? 2f : 1f);
            }
            DesenharBordaFoco(btnCat, hoverCat);

            GUIStyle stCat = CriarEstiloLobby(estiloHeaderTexto);
            stCat.fontSize = FonteTexto(14f);
            stCat.normal.textColor = selecionada
                ? Color.white : new Color(0.78f, 0.86f, 0.94f);
            AjustarFonteParaCaber(stCat,
                (selecionada ? "► " : "") + categorias[c],
                btnCat.width - 24f, 10);
            DesenharLabelLobby(btnCat,
                (selecionada ? "► " : "") + categorias[c], stCat);
        }

        // EQUIPAMENTO ATIVO: vitrine 3D flutuando da nave equipada
        float yEq = colEsq.y + 46f + 3 * 54f + 8f;
        GUIStyle stTitEq = CriarEstiloLobby(estiloHeaderTexto);
        stTitEq.fontSize = FonteTexto(12f);
        stTitEq.normal.textColor = new Color(0.55f, 0.92f, 1f);
        DesenharLabelLobby(new Rect(colEsq.x + 14f, yEq,
            colEsq.width - 28f, 20f), "EQUIPAMENTO ATIVO", stTitEq);

        // Rodapé da coluna: nome/skin/raridade + ESQUADRÃO ATIVO
        float altRodapeEsq = 150f;
        Rect areaVitrineEsq = new Rect(colEsq.x + 14f, yEq + 22f,
            colEsq.width - 28f,
            colEsq.yMax - altRodapeEsq - (yEq + 22f));
        if (areaVitrineEsq.height > 60f)
        {
            float cxEq = areaVitrineEsq.center.x;
            float basePlat = areaVitrineEsq.yMax
                - areaVitrineEsq.height * 0.10f;
            if (texBrilhoCircular != null)
            {
                float pulso = 0.35f + 0.12f
                    * Mathf.Sin(Time.unscaledTime * 3f);
                GUI.color = new Color(skinEq.corSkin.r,
                    skinEq.corSkin.g, skinEq.corSkin.b, pulso);
                float halo = Mathf.Min(areaVitrineEsq.width,
                    areaVitrineEsq.height) * 1.05f;
                GUI.DrawTexture(new Rect(cxEq - halo / 2f,
                    areaVitrineEsq.center.y - halo / 2f, halo, halo),
                    texBrilhoCircular);
                float largPlat = areaVitrineEsq.width * 0.78f;
                for (int anel = 0; anel < 3; anel++)
                {
                    float f = 1f - anel * 0.22f;
                    float altAnel = largPlat * f * 0.16f;
                    GUI.color = new Color(0.25f, 0.90f, 1f,
                        0.55f - anel * 0.13f);
                    GUI.DrawTexture(new Rect(cxEq - largPlat * f / 2f,
                        basePlat - altAnel / 2f, largPlat * f, altAnel),
                        texBrilhoCircular);
                }
                GUI.color = Color.white;
            }

            Texture texModelo3D = ObterTexturaVitrine3D();
            Texture2D texLiderAtivo = ObterRetratoLider(liderEq.id);
            if (texModelo3D != null)
            {
                GUI.DrawTexture(areaVitrineEsq, texModelo3D,
                    ScaleMode.ScaleToFit, true);
            }
            else if (texLiderAtivo != null)
            {
                GUI.DrawTexture(areaVitrineEsq, texLiderAtivo,
                    ScaleMode.ScaleToFit);
            }
            else
            {
                Rect rSilhueta = new Rect(cxEq - 32f,
                    areaVitrineEsq.center.y - 44f, 64f, 88f);
                GUI.color = new Color(skinEq.corSkin.r,
                    skinEq.corSkin.g, skinEq.corSkin.b, 0.88f);
                GUI.DrawTexture(rSilhueta, texBranca);
                GUI.color = Color.white;
                DesenharBordaRetangulo(rSilhueta, Color.white, 1.5f);
            }
        }

        float infoY = colEsq.yMax - altRodapeEsq + 4f;
        GUIStyle stNomeEq = CriarEstiloLobby(estiloHeaderTexto);
        stNomeEq.fontSize = FonteTexto(16f);
        stNomeEq.normal.textColor = Color.white;
        AjustarFonteParaCaber(stNomeEq, liderEq.nome,
            colEsq.width - 28f, 11);
        DesenharLabelLobby(new Rect(colEsq.x + 14f, infoY,
            colEsq.width - 28f, 22f), liderEq.nome, stNomeEq);

        GUIStyle stSkinEq = CriarEstiloLobby(estiloHeaderTexto);
        stSkinEq.fontSize = FonteTexto(12f);
        stSkinEq.fontStyle = FontStyle.Normal;
        stSkinEq.normal.textColor = new Color(0.72f, 0.88f, 1f);
        DesenharLabelLobby(new Rect(colEsq.x + 14f, infoY + 22f,
            colEsq.width - 28f, 18f), "Skin: " + skinEq.nome, stSkinEq);

        string raridadeEq = RaridadePorPreco(liderEq.preco);
        GUIStyle stRar = CriarEstiloLobby(estiloHeaderTexto);
        stRar.fontSize = FonteTexto(11f);
        stRar.normal.textColor = CorRaridade(raridadeEq);
        float largRar = stRar.CalcSize(new GUIContent(raridadeEq)).x + 22f;
        Rect rRar = new Rect(colEsq.center.x - largRar / 2f,
            infoY + 42f, largRar, 20f);
        GUI.color = new Color(0.04f, 0.10f, 0.18f, 0.90f);
        GUI.DrawTexture(rRar, texBranca);
        GUI.color = Color.white;
        DesenharBordaRetangulo(rRar, CorRaridade(raridadeEq), 1.2f);
        DesenharLabelLobby(rRar, raridadeEq, stRar);

        // ESQUADRÃO ATIVO: 5 miniaturas do baralho equipado
        float yEsq = infoY + 70f;
        GUIStyle stTitEsq = CriarEstiloLobby(estiloHeaderTexto);
        stTitEsq.fontSize = FonteTexto(12f);
        stTitEsq.normal.textColor = new Color(0.55f, 0.92f, 1f);
        DesenharLabelLobby(new Rect(colEsq.x + 14f, yEsq,
            colEsq.width - 28f, 18f), "ESQUADRÃO ATIVO", stTitEsq);

        float miniY = yEsq + 20f;
        float espacoMini = 6f;
        float largMini = (colEsq.width - 28f - espacoMini * 4f) / 5f;
        float altMini = colEsq.yMax - 12f - miniY;
        for (int s = 0; s < 5; s++)
        {
            DadosTropaCatalogo tMini = perfil.ObterTropaNoSlot(s);
            Rect rMini = new Rect(colEsq.x + 14f
                + s * (largMini + espacoMini), miniY, largMini, altMini);
            bool hoverMini = rMini.Contains(Event.current.mousePosition);
            bool slotAlvo = (abaBolsa == 1 && slotBolsaSelecionado == s);

            if (hoverMini)
            {
                tropaHoverBolsa = tMini;
                rectHoverBolsaTela = rMini;
            }
            if (BotaoComSom(rMini, GUIContent.none, GUIStyle.none))
            {
                slotBolsaSelecionado = s;
                abaBolsa = 1;
                focoNaBarraSlotsBolsa = true;
            }

            GUI.color = slotAlvo
                ? new Color(0.10f, 0.30f, 0.42f, 0.96f)
                : new Color(0.06f, 0.10f, 0.16f, 0.95f);
            GUI.DrawTexture(rMini, texBranca);
            GUI.color = Color.white;

            Texture2D texMini = ObterRetratoTropa(tMini.id);
            if (texMini != null)
            {
                GUI.DrawTexture(new Rect(rMini.x + 3f, rMini.y + 3f,
                    rMini.width - 6f, rMini.height - 6f),
                    texMini, ScaleMode.ScaleToFit);
            }
            else
            {
                GUIStyle stSiglaMini = CriarEstiloLobby(estiloHeaderTexto);
                stSiglaMini.fontSize = FonteTexto(11f);
                stSiglaMini.normal.textColor =
                    new Color(0.75f, 0.95f, 1f);
                string siglaM = string.IsNullOrEmpty(tMini.nomeCurto)
                    ? "?" : tMini.nomeCurto.Substring(0,
                        Mathf.Min(2, tMini.nomeCurto.Length)).ToUpper();
                DesenharLabelLobby(rMini, siglaM, stSiglaMini);
            }
            DesenharBordaRetangulo(rMini, slotAlvo
                ? corTemaBolsa : new Color(0.20f, 0.82f, 1f, 0.45f),
                slotAlvo ? 2f : 1f);
            DesenharBordaFoco(rMini, hoverMini
                || (focoNaBarraSlotsBolsa && slotAlvo));
        }

        // ---------- coluna direita: DETALHES DO ITEM ----------
        Rect colDir = new Rect(janela.xMax - 14f - largColDir,
            janela.y + 44f, largColDir, janela.height - 58f);
        DesenharPainelVidroEscuro(colDir, new Color(0.16f, 0.65f, 0.90f));
        DesenharCantoneiras(colDir,
            new Color(0.35f, 0.92f, 1f, 0.70f), 20f, 2.5f);

        GUIStyle stTitDir = CriarEstiloLobby(estiloHeaderTexto);
        stTitDir.fontSize = FonteTexto(15f);
        stTitDir.normal.textColor = Color.white;
        DesenharLabelLobby(new Rect(colDir.x + 14f, colDir.y + 8f,
            colDir.width - 28f, 26f), "DETALHES DO ITEM", stTitDir);
        GUI.color = new Color(0.30f, 0.85f, 1f, 0.45f);
        GUI.DrawTexture(new Rect(colDir.x + 14f, colDir.y + 38f,
            colDir.width - 28f, 1.5f), texBranca);
        GUI.color = Color.white;

        // Dados do item focado (só valores reais do catálogo/
        // código: nada de atributo inventado tipo "escudos").
        string detNome = "—";
        string detClasseRaridade = "";
        string detDescricao = "";
        string detTextoBotao = "EQUIPAR";
        bool detEquipado = false;
        bool detPodeEquipar = false;
        Color detTintRetrato = Color.white;
        string[] detRotulos =
            { "BLINDAGEM", "VELOCIDADE", "POTÊNCIA", "VEL. CHÃO" };
        Texture2D detRetrato = null;
        float[] detFracoes = new float[4];
        string[] detValores = { "", "", "", "" };

        if (ids.Count > 0 && abaBolsa == 0)
        {
            DadosLider l = null;
            foreach (var cand in perfil.catalogoLideres)
                if (cand.id == ids[focoGradeIndex]) l = cand;
            if (l != null)
            {
                detNome = l.nome.ToUpper();
                string classe = l.faccaoTag == "Inicial"
                    ? "NAVE DE ASSALTO" : l.faccaoTag.ToUpper();
                detClasseRaridade = classe + "  •  "
                    + RaridadePorPreco(l.preco);
                DadosSkin skinDoFocado = perfil.ObterSkinDoLider(l.id);
                detDescricao = "Poder especial: " + l.descricaoPoder2
                    + ". Skin desta nave: "
                    + (skinDoFocado != null ? skinDoFocado.nome : "Padrão")
                    + ".";
                detEquipado = equipados[focoGradeIndex];
                detPodeEquipar = !detEquipado;
                detTextoBotao = detEquipado ? "EQUIPADO" : "EQUIPAR";
                detRetrato = ObterRetratoLider(l.id);
                detFracoes[0] = l.vidaMaxima / 540f;
                detValores[0] = Mathf.RoundToInt(l.vidaMaxima).ToString();
                detFracoes[1] = l.velocidadeVoo / 18.5f;
                detValores[1] = l.velocidadeVoo.ToString("0.#",
                    CultureInfo.InvariantCulture);
                detFracoes[2] = l.danoTiro / 48f;
                detValores[2] = Mathf.RoundToInt(l.danoTiro).ToString();
                // 4ª barra era "ESCUDOS" inventado (60% da vida,
                // atributo que não existe): velocidade de chão
                // real do LiderController (voo x 0,62).
                float velChao = l.velocidadeVoo * 0.62f;
                detFracoes[3] = velChao / (18.5f * 0.62f);
                detValores[3] = velChao.ToString("0.#",
                    CultureInfo.InvariantCulture);
            }
        }
        else if (ids.Count > 0 && abaBolsa == 1)
        {
            DadosTropaCatalogo tr = tropasRef[focoGradeIndex];
            if (tr != null)
            {
                detNome = tr.nome.ToUpper();
                detClasseRaridade = (string.IsNullOrEmpty(tr.classificacao)
                    ? "TROPA" : tr.classificacao.ToUpper()) + "  •  "
                    + RaridadePorPreco(tr.precoLoja);
                detDescricao = "Custa " + tr.custoEnergiaPartida
                    + " de energia e leva "
                    + tr.tempoConstrucao.ToString("0.#",
                        CultureInfo.InvariantCulture)
                    + "s para construir. "
                    + (tr.id == TropaController.IdTropaMedico
                        ? "Não atira: cura aliados em "
                            + tr.alcance.ToString("0.#",
                                CultureInfo.InvariantCulture) + "m."
                        : tr.id == TropaController.IdTropaTorreFixa
                            ? "Estrutura fixa: embarque e solte onde "
                                + "quiser. Atira sozinha em inimigo a "
                                + tr.alcance.ToString("0.#",
                                    CultureInfo.InvariantCulture)
                                + "m; ordem não a move."
                            : tr.id ==
                                TropaController.IdTropaGerador
                                ? "Estrutura fixa: embarque e solte "
                                    + "onde quiser. Gera +"
                                    + TropaController
                                        .EnergiaGeradorPorSegundo
                                    + " de energia/s enquanto vivo; "
                                    + "ordem não a move."
                                : "Alcance "
                                    + tr.alcance.ToString("0.#",
                                        CultureInfo.InvariantCulture)
                                    + ".");
                detEquipado = equipados[focoGradeIndex];
                int slotJaDet = ObterSlotOndeTropaEstaEquipada(perfil, tr.id);
                detPodeEquipar = slotJaDet != slotBolsaSelecionado;
                detTextoBotao = !detPodeEquipar
                    ? "EQUIPADO"
                    : ((slotJaDet != -1 ? "MOVER P/ POSIÇÃO "
                        : "EQUIPAR NA POSIÇÃO ")
                        + (slotBolsaSelecionado + 1));
                detRetrato = ObterRetratoTropa(tr.id);
                detFracoes[0] = tr.vidaBase / 380f;
                detValores[0] = Mathf.RoundToInt(tr.vidaBase).ToString();
                detFracoes[1] = tr.velocidade / 7.2f;
                detValores[1] =
                    TropaController.EhEstruturaDoTipo(tr.id)
                        ? "Fixa"
                        : tr.velocidade.ToString("0.#",
                            CultureInfo.InvariantCulture);
                if (tr.id == TropaController.IdTropaGerador)
                {
                    // Barra de "dano" do gerador mostra a renda.
                    detRotulos[2] = "ENERGIA/S";
                    detFracoes[2] =
                        TropaController.EnergiaGeradorPorSegundo
                            / 10f;
                    detValores[2] = "+"
                        + TropaController.EnergiaGeradorPorSegundo
                        + "/s";
                }
                else if (tr.id == TropaController.IdTropaMedico)
                {
                    // Barra de "dano" do médico mostra a cura %/s.
                    detRotulos[2] = "CURA";
                    detFracoes[2] =
                        TropaController.FracaoCuraMedicoPorSegundo / 0.15f;
                    detValores[2] = Mathf.RoundToInt(
                        TropaController.FracaoCuraMedicoPorSegundo
                            * 100f) + "%/s";
                }
                else
                {
                    // Dano por segundo real (dano/cadência), não
                    // só dano/tiro: compara Sniper x Atirador etc.
                    detRotulos[2] = "DANO/S";
                    float dps = tr.cadencia > 0f
                        ? tr.danoBase / tr.cadencia : tr.danoBase;
                    detFracoes[2] = dps / 46f; // Titã: maior DPS
                    detValores[2] = dps.ToString("0.#",
                        CultureInfo.InvariantCulture);
                }
                // 4ª barra era "ESCUDOS" inventado (50% da vida):
                // alcance real (no Médico, o raio de cura).
                detRotulos[3] = tr.id == TropaController.IdTropaMedico
                    ? "RAIO CURA" : "ALCANCE";
                detFracoes[3] = tr.alcance / 15f;
                detValores[3] =
                    tr.id == TropaController.IdTropaGerador
                        ? "—"
                        : tr.alcance.ToString("0.#",
                            CultureInfo.InvariantCulture) + "m";
            }
        }
        else if (ids.Count > 0)
        {
            DadosSkin sk = null;
            foreach (var cand in perfil.catalogoSkins)
                if (cand.id == ids[focoGradeIndex]) sk = cand;
            if (sk != null)
            {
                detNome = sk.nome.ToUpper();
                detClasseRaridade = "COSMÉTICO  •  "
                    + RaridadePorPreco(sk.preco);
                detDescricao = "Visual aplicado à nave equipada ("
                    + liderEq.nome + "). As barras são as da nave.";
                detEquipado = equipados[focoGradeIndex];
                detPodeEquipar = !detEquipado;
                detTextoBotao = detEquipado ? "EQUIPADO" : "EQUIPAR";
                detRetrato = icones[focoGradeIndex];
                detTintRetrato = tintsIcone[focoGradeIndex];
                detFracoes[0] = liderEq.vidaMaxima / 540f;
                detValores[0] =
                    Mathf.RoundToInt(liderEq.vidaMaxima).ToString();
                detFracoes[1] = liderEq.velocidadeVoo / 18.5f;
                detValores[1] = liderEq.velocidadeVoo.ToString("0.#",
                    CultureInfo.InvariantCulture);
                detFracoes[2] = liderEq.danoTiro / 48f;
                detValores[2] =
                    Mathf.RoundToInt(liderEq.danoTiro).ToString();
                float velChaoSkin = liderEq.velocidadeVoo * 0.62f;
                detFracoes[3] = velChaoSkin / (18.5f * 0.62f);
                detValores[3] = velChaoSkin.ToString("0.#",
                    CultureInfo.InvariantCulture);
            }
        }

        // Vitrine do item focado: o 3D é a nave EQUIPADA, então
        // só entra quando o focado é ela (ou a skin equipada);
        // nave/skin focada diferente mostra o retrato dela
        // (skin tingida), senão o detalhe mentia a prévia.
        // Soldado mostra o retrato grande, como sempre.
        float altVitrineDir = Mathf.Clamp(colDir.height * 0.27f,
            118f, 260f);
        Rect areaVitrineDir = new Rect(colDir.x + 18f, colDir.y + 46f,
            colDir.width - 36f, altVitrineDir);
        {
            float cxDir = areaVitrineDir.center.x;
            float basePlat = areaVitrineDir.yMax
                - areaVitrineDir.height * 0.10f;
            if (texBrilhoCircular != null)
            {
                float pulso = 0.35f + 0.12f
                    * Mathf.Sin(Time.unscaledTime * 3f);
                GUI.color = new Color(0.25f, 0.85f, 1f, pulso);
                float halo = Mathf.Min(areaVitrineDir.width,
                    areaVitrineDir.height) * 1.05f;
                GUI.DrawTexture(new Rect(cxDir - halo / 2f,
                    areaVitrineDir.center.y - halo / 2f, halo, halo),
                    texBrilhoCircular);
                float largPlat = areaVitrineDir.width * 0.78f;
                for (int anel = 0; anel < 3; anel++)
                {
                    float f = 1f - anel * 0.22f;
                    float altAnel = largPlat * f * 0.16f;
                    GUI.color = new Color(0.25f, 0.90f, 1f,
                        0.55f - anel * 0.13f);
                    GUI.DrawTexture(new Rect(cxDir - largPlat * f / 2f,
                        basePlat - altAnel / 2f, largPlat * f, altAnel),
                        texBrilhoCircular);
                }
                GUI.color = Color.white;
            }

            Texture texVitrineDir = (abaBolsa != 1 && detEquipado)
                ? ObterTexturaVitrine3D() : null;
            if (texVitrineDir != null)
            {
                GUI.DrawTexture(areaVitrineDir, texVitrineDir,
                    ScaleMode.ScaleToFit, true);
            }
            else if (detRetrato != null)
            {
                GUI.color = detTintRetrato;
                GUI.DrawTexture(areaVitrineDir, detRetrato,
                    ScaleMode.ScaleToFit);
                GUI.color = Color.white;
            }
            else if (ids.Count > 0)
            {
                Color corEmb = coresEmblema[focoGradeIndex];
                Rect rEmb = new Rect(cxDir - 46f,
                    areaVitrineDir.center.y - 46f, 92f, 92f);
                GUI.color = new Color(corEmb.r, corEmb.g, corEmb.b, 0.85f);
                GUI.DrawTexture(rEmb, texBranca);
                GUI.color = Color.white;
                DesenharBordaRetangulo(rEmb, Color.white, 1.5f);
            }
        }

        float yDet = areaVitrineDir.yMax + 10f;
        GUIStyle stDetNome = CriarEstiloLobby(estiloHeaderTexto);
        stDetNome.fontSize = FonteTexto(20f);
        stDetNome.normal.textColor = Color.white;
        AjustarFonteParaCaber(stDetNome, detNome, colDir.width - 36f, 12);
        DesenharLabelLobby(new Rect(colDir.x + 18f, yDet,
            colDir.width - 36f, 28f), detNome, stDetNome);

        GUIStyle stDetClasse = CriarEstiloLobby(estiloHeaderTexto);
        stDetClasse.fontSize = FonteTexto(12f);
        stDetClasse.normal.textColor = new Color(0.55f, 0.92f, 1f);
        AjustarFonteParaCaber(stDetClasse, detClasseRaridade,
            colDir.width - 62f, 8);
        float largClasse = Mathf.Min(colDir.width - 36f,
            stDetClasse.CalcSize(
            new GUIContent(detClasseRaridade)).x + 26f);
        Rect rClasse = new Rect(colDir.center.x - largClasse / 2f,
            yDet + 30f, largClasse, 22f);
        GUI.color = new Color(0.04f, 0.12f, 0.22f, 0.92f);
        GUI.DrawTexture(rClasse, texBranca);
        GUI.color = Color.white;
        DesenharBordaRetangulo(rClasse,
            new Color(0.30f, 0.85f, 1f, 0.70f), 1.2f);
        DesenharLabelLobby(rClasse, detClasseRaridade, stDetClasse);

        float yBarra = yDet + 66f;
        for (int b = 0; b < 4; b++)
        {
            DesenharBarraDetalheBolsa(new Rect(colDir.x + 18f,
                yBarra + b * 30f, colDir.width - 36f, 26f),
                detRotulos[b], detFracoes[b], detValores[b]);
        }

        GUIStyle stDetDesc = CriarEstiloLobby(estiloHeaderTexto);
        stDetDesc.fontSize = FonteTexto(13f);
        stDetDesc.fontStyle = FontStyle.Normal;
        stDetDesc.alignment = TextAnchor.UpperLeft;
        stDetDesc.wordWrap = true;
        stDetDesc.normal.textColor = new Color(0.82f, 0.90f, 0.98f);
        float yDesc = yBarra + 4 * 30f + 8f;
        float altDesc = Mathf.Max(40f,
            colDir.yMax - 118f - yDesc);
        DesenharLabelLobby(new Rect(colDir.x + 18f, yDesc,
            colDir.width - 36f, altDesc), detDescricao, stDetDesc);

        // Botão verde EQUIPADO/EQUIPAR (clique equipa o focado;
        // no controle é o [A] de sempre).
        Rect btnEquipar = new Rect(colDir.x + 18f, colDir.yMax - 104f,
            colDir.width - 36f, 52f);
        bool hoverEquipar = btnEquipar.Contains(Event.current.mousePosition);
        bool clicouEquipar = BotaoComSom(btnEquipar,
            GUIContent.none, GUIStyle.none);
        Texture2D placaEquipar = (hoverEquipar && detPodeEquipar)
            ? (ObterBotaoDesenhado("BotaoEquipar_Focado")
                ?? ObterBotaoDesenhado("BotaoEquipar_Normal"))
            : ObterBotaoDesenhado("BotaoEquipar_Normal");
        if (placaEquipar != null)
        {
            GUI.color = !detPodeEquipar
                ? new Color(0.75f, 0.85f, 0.80f, 0.92f) : Color.white;
            GUI.DrawTexture(btnEquipar, placaEquipar,
                ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
        }
        else
        {
            GUI.color = !detPodeEquipar
                ? new Color(0.08f, 0.42f, 0.24f, 0.95f)
                : (hoverEquipar
                    ? new Color(0.12f, 0.62f, 0.34f, 0.97f)
                    : new Color(0.09f, 0.50f, 0.28f, 0.95f));
            GUI.DrawTexture(btnEquipar, texBranca);
            GUI.color = Color.white;
            DesenharBordaRetangulo(btnEquipar,
                new Color(0.35f, 1f, 0.60f, 0.90f), 1.8f);
        }
        DesenharBordaFoco(btnEquipar, hoverEquipar && detPodeEquipar);
        GUIStyle stEquipar = CriarEstiloLobby(estiloHeaderTexto);
        stEquipar.fontSize = FonteTexto(17f);
        stEquipar.normal.textColor = !detPodeEquipar
            ? new Color(0.75f, 1f, 0.85f) : Color.white;
        AjustarFonteParaCaber(stEquipar, detTextoBotao,
            btnEquipar.width - 24f, 11);
        DesenharLabelLobby(btnEquipar, detTextoBotao, stEquipar);
        if (clicouEquipar && ids.Count > 0 && detPodeEquipar)
            ExecutarAcaoItemBolsa(perfil, abaBolsa, focoGradeIndex);

        // Rodapé pequeno: A SELECIONAR / B VOLTAR (sem Voltar grande)
        float yRodape = colDir.yMax - 40f;
        float largPrompt = (colDir.width - 44f) / 2f;
        DesenharPromptPequenoBolsa(new Rect(colDir.x + 14f, yRodape,
            largPrompt, 28f), Btn("A", "Enter"),
            new Color(0.15f, 0.75f, 0.35f), "SELECIONAR");
        DesenharPromptPequenoBolsa(new Rect(
            colDir.xMax - 14f - largPrompt, yRodape,
            largPrompt, 28f), Btn("B", "ESC"),
            new Color(0.85f, 0.22f, 0.22f), "VOLTAR");

        // ---------- centro: INVENTÁRIO ----------
        Rect colCentro = new Rect(colEsq.xMax + 12f, janela.y + 44f,
            colDir.x - colEsq.xMax - 24f, janela.height - 58f);
        DesenharPainelVidroEscuro(colCentro,
            new Color(0.16f, 0.65f, 0.90f));
        DesenharCantoneiras(colCentro,
            new Color(0.35f, 0.92f, 1f, 0.70f), 20f, 2.5f);

        GUIStyle stTitInv = CriarEstiloLobby(estiloHeaderTexto);
        stTitInv.fontSize = FonteTexto(15f);
        stTitInv.alignment = TextAnchor.MiddleLeft;
        stTitInv.normal.textColor = Color.white;
        DesenharLabelLobby(new Rect(colCentro.x + 16f, colCentro.y + 8f,
            colCentro.width - 32f, 26f),
            "INVENTÁRIO  [" + ids.Count + "/" + totalCatalogo + "]",
            stTitInv);
        GUI.color = new Color(0.30f, 0.85f, 1f, 0.45f);
        GUI.DrawTexture(new Rect(colCentro.x + 16f, colCentro.y + 38f,
            colCentro.width - 32f, 1.5f), texBranca);
        GUI.color = Color.white;

        // Grade 4 colunas; slots vazios até fechar 4 fileiras
        // (16) ganham cadeado, igual à referência.
        int colunas = 4;
        float espaco = 12f;
        Rect viewPortBolsa = new Rect(colCentro.x + 14f,
            colCentro.y + 48f, colCentro.width - 28f,
            colCentro.height - 62f);
        int totalSlots = Mathf.Max(16, ids.Count);
        int totalLinhas = Mathf.CeilToInt(totalSlots / (float)colunas);
        // Card cabe na largura E na altura: 4 fileiras inteiras
        // sem cortar embaixo (rolagem só se passar de 16 itens).
        float largCard = (viewPortBolsa.width - 16f
            - (colunas - 1) * espaco) / colunas;
        float altMaxCard = (viewPortBolsa.height
            - 3f * espaco - 14f) / 4f;
        float altCard = Mathf.Min(largCard * 1.12f, altMaxCard);
        largCard = Mathf.Min(largCard, altCard / 1.12f);
        float alturaConteudo = totalLinhas * (altCard + espaco) + 18f;
        float xGrade = Mathf.Max(0f, (viewPortBolsa.width - 16f
            - (colunas * largCard + (colunas - 1) * espaco)) / 2f);
        // Passo fixo do controle (190px/linha) pode passar do
        // conteúdo e cortar a grade: prende no máximo real
        // (4 fileiras cabem inteiras = rolagem zero).
        scrollPos.y = Mathf.Clamp(scrollPos.y, 0f,
            Mathf.Max(0f, alturaConteudo - viewPortBolsa.height));
        scrollPos = GUI.BeginScrollView(viewPortBolsa, scrollPos,
            new Rect(0f, 0f, viewPortBolsa.width - 16f,
                alturaConteudo));

        Texture2D texCardNormal = ObterBotaoDesenhado("CardBolsa_Normal");
        Texture2D texCardFocado = ObterBotaoDesenhado("CardBolsa_Focado")
            ?? texCardNormal;
        Texture2D texCadeado = ObterBotaoDesenhado("Cadeado");

        for (int i = 0; i < totalSlots; i++)
        {
            int col = i % colunas;
            int lin = i / colunas;
            Rect rectCard = new Rect(xGrade + col * (largCard + espaco),
                lin * (altCard + espaco), largCard, altCard);
            bool vazio = i >= ids.Count;

            if (vazio)
            {
                if (texCardNormal != null)
                {
                    GUI.color = new Color(0.55f, 0.65f, 0.75f, 0.75f);
                    GUI.DrawTexture(rectCard, texCardNormal,
                        ScaleMode.StretchToFill, true);
                    GUI.color = Color.white;
                }
                else
                {
                    GUI.color = new Color(0.05f, 0.09f, 0.15f, 0.90f);
                    GUI.DrawTexture(rectCard, texBranca);
                    GUI.color = Color.white;
                    DesenharBordaRetangulo(rectCard,
                        new Color(0.30f, 0.50f, 0.65f, 0.40f), 1.2f);
                }
                float ladoCad = Mathf.Min(largCard, altCard) * 0.42f;
                Rect rCad = new Rect(rectCard.center.x - ladoCad / 2f,
                    rectCard.center.y - ladoCad / 2f, ladoCad, ladoCad);
                if (texCadeado != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.80f);
                    GUI.DrawTexture(rCad, texCadeado,
                        ScaleMode.ScaleToFit, true);
                    GUI.color = Color.white;
                }
                else
                {
                    GUIStyle stCad = CriarEstiloLobby(estiloHeaderTexto);
                    stCad.fontSize = FonteTexto(22f);
                    stCad.normal.textColor =
                        new Color(0.55f, 0.68f, 0.80f);
                    DesenharLabelLobby(rCad, "🔒", stCad);
                }
                continue;
            }

            bool hoverCard = rectCard.Contains(Event.current.mousePosition);
            if (hoverCard && MouseMexeu())
            {
                focoGradeIndex = i;
                focoNaBarraSlotsBolsa = false;
            }
            if (hoverCard && abaBolsa == 1 && tropasRef[i] != null)
            {
                tropaHoverBolsa = tropasRef[i];
                rectHoverBolsaTela = new Rect(
                    viewPortBolsa.x + rectCard.x - scrollPos.x,
                    viewPortBolsa.y + rectCard.y - scrollPos.y,
                    rectCard.width, rectCard.height);
            }
            bool focadoCard = !focoNaBarraSlotsBolsa
                && (focoGradeIndex == i || hoverCard);

            bool clicouCard = BotaoComSom(rectCard,
                GUIContent.none, GUIStyle.none);

            Texture2D placaCard = focadoCard
                ? texCardFocado : texCardNormal;
            if (placaCard != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(rectCard, placaCard,
                    ScaleMode.StretchToFill, true);
            }
            else
            {
                GUI.color = focadoCard
                    ? new Color(0.12f, 0.24f, 0.36f, 0.96f)
                    : new Color(0.07f, 0.11f, 0.18f, 0.94f);
                GUI.DrawTexture(rectCard, texBranca);
                GUI.color = Color.white;
                DesenharBordaRetangulo(rectCard, equipados[i]
                    ? new Color(0.25f, 1f, 0.48f, 0.95f)
                    : new Color(0.20f, 0.85f, 1f, 0.80f), 2f);
            }
            if (equipados[i])
                DesenharBordaRetangulo(new Rect(rectCard.x + 3f,
                    rectCard.y + 3f, rectCard.width - 6f,
                    rectCard.height - 6f),
                    new Color(0.25f, 1f, 0.48f, 0.95f), 2f);

            // Retrato + faixa do nome embaixo
            float altFaixaNome = 26f;
            Rect areaRetrato = new Rect(rectCard.x + 10f,
                rectCard.y + 10f, rectCard.width - 20f,
                rectCard.height - altFaixaNome - 18f);
            if (icones[i] != null)
            {
                GUI.color = tintsIcone[i];
                GUI.DrawTexture(areaRetrato, icones[i],
                    ScaleMode.ScaleToFit);
                GUI.color = Color.white;
            }
            else
            {
                Color corEmb = coresEmblema[i];
                GUI.color = new Color(corEmb.r, corEmb.g, corEmb.b, 0.26f);
                GUI.DrawTexture(areaRetrato, texBranca);
                GUI.color = corEmb;
                float ladoEmb = Mathf.Min(areaRetrato.width,
                    areaRetrato.height) * 0.52f;
                GUI.DrawTexture(new Rect(
                    areaRetrato.center.x - ladoEmb / 2f,
                    areaRetrato.center.y - ladoEmb / 2f,
                    ladoEmb, ladoEmb), texBranca);
                GUI.color = Color.white;
            }

            Rect faixaNome = new Rect(rectCard.x + 4f,
                rectCard.yMax - altFaixaNome - 4f,
                rectCard.width - 8f, altFaixaNome);
            GUI.color = new Color(0.02f, 0.04f, 0.08f, 0.85f);
            GUI.DrawTexture(faixaNome, texBranca);
            GUI.color = Color.white;
            GUIStyle stNomeCard = CriarEstiloLobby(estiloHeaderTexto);
            stNomeCard.fontSize = FonteTexto(12f);
            stNomeCard.normal.textColor = Color.white;
            AjustarFonteParaCaber(stNomeCard, nomes[i],
                faixaNome.width - 10f, 9);
            DesenharLabelLobby(faixaNome, nomes[i], stNomeCard);

            // Plaquinha EQUIPADO sobre a borda de baixo do card
            if (!string.IsNullOrEmpty(textoPlaquinha[i]))
            {
                GUIStyle stPlaq = CriarEstiloLobby(estiloHeaderTexto);
                stPlaq.fontSize = FonteTexto(11f);
                stPlaq.normal.textColor = new Color(0.35f, 1f, 0.55f);
                // Plaquinha nunca mais larga que o card (não invade
                // o vizinho nem corta em tela estreita).
                AjustarFonteParaCaber(stPlaq, textoPlaquinha[i],
                    rectCard.width - 30f, 9);
                float largPlaq = Mathf.Min(rectCard.width - 8f,
                    stPlaq.CalcSize(
                    new GUIContent(textoPlaquinha[i])).x + 22f);
                Rect rPlaq = new Rect(rectCard.center.x - largPlaq / 2f,
                    rectCard.yMax - 11f, largPlaq, 22f);
                GUI.color = new Color(0.05f, 0.22f, 0.13f, 0.97f);
                GUI.DrawTexture(rPlaq, texBranca);
                GUI.color = Color.white;
                DesenharBordaRetangulo(rPlaq,
                    new Color(0.25f, 1f, 0.48f, 0.95f), 1.5f);
                DesenharLabelLobby(rPlaq, textoPlaquinha[i], stPlaq);
            }

            DesenharBordaFoco(rectCard, focadoCard);

            // Tropa já equipada em outra posição: clique move
            // (troca de posição), igual ao botão de detalhes.
            bool podeClicarCard = !equipados[i] || (abaBolsa == 1 &&
                ObterSlotOndeTropaEstaEquipada(perfil, ids[i])
                    != slotBolsaSelecionado);
            if (clicouCard && podeClicarCard)
                ExecutarAcaoItemBolsa(perfil, abaBolsa, i);
        }

        GUI.EndScrollView();

        if (tropaHoverBolsa != null)
            DesenharTooltipAtributosTropa(rectHoverBolsaTela,
                tropaHoverBolsa, w);
    }

    // Prompt pequeno do rodapé de detalhes: círculo colorido com
    // a tecla/botão + texto (A SELECIONAR / B VOLTAR).
    private void DesenharPromptPequenoBolsa(Rect area, string tecla,
        Color corCirculo, string texto)
    {
        float lado = area.height;
        Rect rCirc = new Rect(area.x, area.y, lado, lado);
        if (texBrilhoCircular != null)
        {
            GUI.color = corCirculo;
            GUI.DrawTexture(rCirc, texBrilhoCircular);
            GUI.color = Color.white;
        }
        else
        {
            GUI.color = corCirculo;
            GUI.DrawTexture(rCirc, texBranca);
            GUI.color = Color.white;
        }
        GUIStyle stTecla = CriarEstiloLobby(estiloHeaderTexto);
        stTecla.fontSize = FonteTexto(tecla.Length > 1 ? 9f : 13f);
        stTecla.normal.textColor = Color.white;
        DesenharLabelLobby(rCirc, tecla, stTecla);

        GUIStyle stTexto = CriarEstiloLobby(estiloHeaderTexto);
        stTexto.fontSize = FonteTexto(13f);
        stTexto.alignment = TextAnchor.MiddleLeft;
        stTexto.normal.textColor = Color.white;
        DesenharLabelLobby(new Rect(area.x + lado + 8f, area.y,
            area.width - lado - 8f, area.height), texto, stTexto);
    }

    // Raridade derivada do preço (selo no topo do card da
    // Loja, igual à referência; a Bolsa usa a mesma escala):
    // até 250 COMUM, até 500 RARO, até 700 ÉPICO, até 1300
    // LENDÁRIO, acima MÍTICO (Corredor exclusivo, 9999).
    private string RaridadeLojaPorPreco(int preco)
    {
        if (preco <= 250) return "COMUM";
        if (preco <= 500) return "RARO";
        if (preco <= 700) return "ÉPICO";
        if (preco <= 1300) return "LENDÁRIO";
        return "MÍTICO";
    }

    private Color CorRaridadeLoja(string raridade)
    {
        if (raridade == "MÍTICO") return new Color(1f, 0.35f, 0.30f);
        if (raridade == "LENDÁRIO") return new Color(1f, 0.72f, 0.22f);
        if (raridade == "ÉPICO") return new Color(0.78f, 0.45f, 1f);
        if (raridade == "RARO") return new Color(0.30f, 0.80f, 1f);
        return new Color(0.45f, 0.95f, 0.60f);
    }

    // LOJA no layout da referência do Edlu (foto de 17/12):
    // esquerda = LOJA GALÁCTICA + categorias + VITRINE 3D flutuando
    // do focado (nome/classe/COMPRADO ou preço) + SALDO
    // DISPONÍVEL; direita = PRODUTOS DISPONÍVEIS em grade de
    // 5 colunas, cards altos com selo de raridade no topo,
    // retrato real, nome e preço/COMPRADO; focado com borda
    // forte na cor da raridade + plaquinha COMPRAR. Padrão do
    // kit desenhado (CardLoja/BotaoPadrao/BotaoEquipar em
    // Modelos3D/Botoes/); sem os PNGs, desenho por código.
    // Pintura que NÃO vem daqui: retratos pintados da referência
    // (usamos os reais), plataforma holográfica (vitrine 3D +
    // anéis por código) e a fonte (a do jogo).
    private void DesenharTelaLojaEstiloGrade(float w, float h, PerfilManager perfil)
    {
        Color corTemaLoja = new Color(0.18f, 0.85f, 1f);
        // Painel com margem nas laterais e embaixo, igual à Bolsa.
        float margemJanela = Mathf.Clamp(w * 0.016f, 14f, 28f);
        float largJanela = Mathf.Min(w - margemJanela * 2f, 1460f);
        Rect janela = new Rect((w - largJanela) / 2f, 70f,
            largJanela, h - 70f - 16f);
        float largColEsq = Mathf.Clamp(janela.width * 0.235f, 238f, 300f);
        DesenharPainelVidroEscuro(janela, corTemaLoja);
        DesenharCantoneiras(janela,
            new Color(0.35f, 0.92f, 1f, 0.85f), 26f, 3f);



        // ---------- dados da categoria atual ----------
        List<int> ids = new List<int>();
        List<string> nomes = new List<string>();
        List<string> classes = new List<string>();
        List<int> precos = new List<int>();
        List<bool> comprados = new List<bool>();
        // Posse REAL (save) x só liberado no teste, e equipado:
        // o card diz EQUIPADO / NA COLEÇÃO / LIBERADO (TESTE),
        // em vez de "COMPRADO" cinza em tudo no modo de teste.
        List<bool> reais = new List<bool>();
        List<bool> equipadosLoja = new List<bool>();
        List<Color> coresEmblema = new List<Color>();
        List<Texture2D> icones = new List<Texture2D>();
        List<Color> tintsIcone = new List<Color>();
        List<DadosTropaCatalogo> tropasRef = new List<DadosTropaCatalogo>();

        Color[] paletaPersonagens =
        {
            new Color(0.20f, 0.55f, 1.00f), new Color(0.25f, 0.90f, 0.35f),
            new Color(0.58f, 0.20f, 0.88f), new Color(0.75f, 0.80f, 0.88f),
            new Color(0.35f, 0.75f, 0.20f), new Color(0.10f, 0.85f, 0.90f),
            new Color(0.90f, 0.25f, 0.65f), new Color(0.55f, 0.35f, 1.00f),
            new Color(0.95f, 0.55f, 0.15f), new Color(0.95f, 0.80f, 0.15f)
        };
        Color[] paletaSoldados =
        {
            new Color(0.30f, 0.65f, 0.95f), new Color(0.35f, 0.90f, 0.55f),
            new Color(0.55f, 0.60f, 0.70f), new Color(0.95f, 0.60f, 0.20f),
            new Color(0.85f, 0.35f, 0.25f), new Color(0.45f, 0.95f, 0.30f),
            new Color(0.25f, 0.90f, 0.85f), new Color(0.65f, 0.40f, 0.95f),
            new Color(0.95f, 0.85f, 0.30f), new Color(0.95f, 0.30f, 0.55f),
            new Color(0.40f, 0.75f, 0.85f), new Color(0.30f, 0.95f, 0.80f),
            new Color(0.25f, 0.90f, 0.45f), // 12 Caminhão Médico: verde
            new Color(0.35f, 0.80f, 0.95f), // 13 Torre Fixa: aço ciano
            new Color(1.00f, 0.85f, 0.25f)  // 14 Gerador: amarelo energia
        };

        if (abaLoja == 0)
        {
            foreach (var l in perfil.catalogoLideres)
            {
                ids.Add(l.id);
                nomes.Add(l.nome);
                // Stats reais na vitrine (antes a Loja não
                // mostrava número nenhum da nave, nem no mouse).
                classes.Add((l.faccaoTag == "Inicial"
                    ? "NAVE DE ASSALTO" : l.faccaoTag.ToUpper())
                    + "  •  VIDA " + Mathf.RoundToInt(l.vidaMaxima)
                    + "  •  DANO " + Mathf.RoundToInt(l.danoTiro)
                    + "  •  VEL " + l.velocidadeVoo.ToString("0.#",
                        CultureInfo.InvariantCulture));
                precos.Add(l.preco);
                comprados.Add(perfil.PossuiLider(l.id));
                reais.Add(perfil.PossuiLiderReal(l.id));
                equipadosLoja.Add(perfil.liderEquipadoId == l.id);
                coresEmblema.Add(paletaPersonagens[
                    Mathf.Clamp(l.id, 0, paletaPersonagens.Length - 1)]);
                icones.Add(ObterRetratoLider(l.id));
                tintsIcone.Add(Color.white);
                tropasRef.Add(null);
            }
        }
        else if (abaLoja == 1)
        {
            foreach (var tr in perfil.catalogoTropas)
            {
                if (tr.precoLoja >= 9999) continue;
                ids.Add(tr.id);
                nomes.Add(tr.nomeCurto);
                classes.Add((string.IsNullOrEmpty(tr.classificacao)
                    ? "SOLDADO" : tr.classificacao.ToUpper())
                    + "  •  " + tr.custoEnergiaPartida + " ENERGIA"
                    + "  •  VIDA " + Mathf.RoundToInt(tr.vidaBase));
                precos.Add(tr.precoLoja);
                comprados.Add(perfil.PossuiTropa(tr.id));
                reais.Add(perfil.PossuiTropaReal(tr.id));
                equipadosLoja.Add(
                    ObterSlotOndeTropaEstaEquipada(perfil, tr.id) != -1);
                coresEmblema.Add(paletaSoldados[
                    Mathf.Clamp(tr.id, 0, paletaSoldados.Length - 1)]);
                icones.Add(ObterRetratoTropa(tr.id));
                tintsIcone.Add(Color.white);
                tropasRef.Add(tr);
            }
        }
        else
        {
            foreach (var sk in perfil.SkinsDoLiderEquipado())
            {
                ids.Add(sk.id);
                nomes.Add(sk.nome);
                // De qual nave é a skin (só as 4 da equipada
                // aparecem; sem o nome, trocar de nave trocava
                // a grade sem explicação).
                classes.Add("SKIN DE "
                    + perfil.ObterLiderEquipado().nome.ToUpper());
                precos.Add(sk.preco);
                comprados.Add(perfil.PossuiSkin(sk.id));
                reais.Add(perfil.PossuiSkinReal(sk.id));
                equipadosLoja.Add(perfil.skinEquipadaId == sk.id);
                coresEmblema.Add(sk.corSkin);
                // iconesSkins era do sistema antigo (10 skins,
                // índice = id): com id novo (0..93) quase tudo
                // caía no emblema vazio. Retrato da nave
                // equipada tingido com a cor da skin.
                icones.Add(ObterRetratoLider(perfil.liderEquipadoId));
                tintsIcone.Add(sk.numeroSkin > 0
                    ? Color.Lerp(Color.white, sk.corSkin, 0.55f)
                    : Color.white);
                tropasRef.Add(null);
            }
        }

        if (ids.Count > 0)
            focoGradeIndex = Mathf.Clamp(focoGradeIndex, 0, ids.Count - 1);
        else
            focoGradeIndex = 0;
        int focado = ids.Count > 0 ? focoGradeIndex : -1;

        // ---------- coluna esquerda ----------
        Rect colEsq = new Rect(janela.x + 14f, janela.y + 44f,
            largColEsq, janela.height - 58f);
        DesenharPainelVidroEscuro(colEsq, new Color(0.16f, 0.65f, 0.90f));
        DesenharCantoneiras(colEsq,
            new Color(0.35f, 0.92f, 1f, 0.70f), 20f, 2.5f);

        GUIStyle stTitCol = CriarEstiloLobby(estiloHeaderTexto);
        stTitCol.fontSize = FonteTexto(17f);
        stTitCol.normal.textColor = Color.white;
        DesenharLabelLobby(new Rect(colEsq.x + 14f, colEsq.y + 8f,
            colEsq.width - 28f, 28f), "LOJA GALÁCTICA", stTitCol);

        string[] categorias =
        {
            "1. PERSONAGEM", "2. SOLDADOS", "3. SKINS DA NAVE"
        };
        for (int c = 0; c < 3; c++)
        {
            bool selecionada = (abaLoja == c);
            Rect btnCat = new Rect(colEsq.x + 14f,
                colEsq.y + 46f + c * 54f, colEsq.width - 28f, 46f);
            bool hoverCat = btnCat.Contains(Event.current.mousePosition);

            GUI.enabled = !confirmandoCompra;
            if (BotaoComSom(btnCat, GUIContent.none, GUIStyle.none)
                && !confirmandoCompra)
            {
                abaLoja = c;
                focoGradeIndex = 0;
                scrollPos = Vector2.zero;
            }
            GUI.enabled = true;

            Texture2D placaCat = (selecionada || hoverCat)
                ? (ObterBotaoDesenhado("BotaoPadrao_Focado")
                    ?? ObterBotaoDesenhado("BotaoPadrao_Normal"))
                : ObterBotaoDesenhado("BotaoPadrao_Normal");
            if (placaCat != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(btnCat, placaCat,
                    ScaleMode.StretchToFill, true);
            }
            else
            {
                GUI.color = selecionada
                    ? new Color(0.12f, 0.42f, 0.58f, 0.96f)
                    : (hoverCat ? new Color(0.10f, 0.22f, 0.34f, 0.92f)
                        : new Color(0.05f, 0.09f, 0.15f, 0.90f));
                GUI.DrawTexture(btnCat, texBranca);
                GUI.color = Color.white;
                DesenharBordaRetangulo(btnCat,
                    selecionada ? corTemaLoja
                        : new Color(1f, 1f, 1f, 0.16f),
                    selecionada ? 2f : 1f);
            }
            DesenharBordaFoco(btnCat, hoverCat);

            GUIStyle stCat = CriarEstiloLobby(estiloHeaderTexto);
            stCat.fontSize = FonteTexto(14f);
            stCat.normal.textColor = selecionada
                ? Color.white : new Color(0.78f, 0.86f, 0.94f);
            AjustarFonteParaCaber(stCat,
                (selecionada ? "► " : "") + categorias[c],
                btnCat.width - 24f, 10);
            DesenharLabelLobby(btnCat,
                (selecionada ? "► " : "") + categorias[c], stCat);
        }

        // VITRINE 3D do focado + nome/classe/COMPRADO ou preço
        float yVit = colEsq.y + 46f + 3 * 54f + 8f;
        float altSaldo = 64f;
        Rect boxVitrine = new Rect(colEsq.x + 14f, yVit,
            colEsq.width - 28f,
            colEsq.yMax - altSaldo - 22f - yVit);
        if (boxVitrine.height >= 120f)
        {
            DesenharPainelVidroEscuro(boxVitrine,
                new Color(0.16f, 0.65f, 0.90f));
            GUIStyle stTitVit = CriarEstiloLobby(estiloHeaderTexto);
            stTitVit.fontSize = FonteTexto(12f);
            stTitVit.normal.textColor = new Color(0.55f, 0.92f, 1f);
            DesenharLabelLobby(new Rect(boxVitrine.x + 10f,
                boxVitrine.y + 6f, boxVitrine.width - 20f, 20f),
                "VITRINE 3D", stTitVit);

            float altInfoVit = 74f;
            Rect areaModelo = new Rect(boxVitrine.x + 10f,
                boxVitrine.y + 28f, boxVitrine.width - 20f,
                boxVitrine.height - 28f - altInfoVit);
            if (texBrilhoCircular != null && areaModelo.height > 40f)
            {
                float pulso = 0.35f + 0.12f
                    * Mathf.Sin(Time.unscaledTime * 3f);
                GUI.color = new Color(0.25f, 0.90f, 1f, pulso);
                float halo = Mathf.Min(areaModelo.width,
                    areaModelo.height) * 1.05f;
                GUI.DrawTexture(new Rect(areaModelo.center.x - halo / 2f,
                    areaModelo.center.y - halo / 2f, halo, halo),
                    texBrilhoCircular);
                float largPlat = areaModelo.width * 0.78f;
                float basePlat = areaModelo.yMax
                    - areaModelo.height * 0.08f;
                for (int anel = 0; anel < 3; anel++)
                {
                    float f = 1f - anel * 0.22f;
                    float altAnel = largPlat * f * 0.16f;
                    GUI.color = new Color(0.25f, 0.90f, 1f,
                        0.55f - anel * 0.13f);
                    GUI.DrawTexture(new Rect(
                        areaModelo.center.x - largPlat * f / 2f,
                        basePlat - altAnel / 2f, largPlat * f, altAnel),
                        texBrilhoCircular);
                }
                GUI.color = Color.white;
            }

            Texture texVitrine = ObterTexturaVitrineLoja(perfil);
            if (texVitrine != null)
            {
                GUI.DrawTexture(areaModelo, texVitrine,
                    ScaleMode.ScaleToFit, true);
            }
            else if (focado >= 0 && icones[focado] != null)
            {
                GUI.DrawTexture(areaModelo, icones[focado],
                    ScaleMode.ScaleToFit);
            }

            if (focado >= 0)
            {
                float infoY = boxVitrine.yMax - altInfoVit + 2f;
                GUIStyle stNomeVit = CriarEstiloLobby(estiloHeaderTexto);
                stNomeVit.fontSize = FonteTexto(15f);
                stNomeVit.normal.textColor = Color.white;
                AjustarFonteParaCaber(stNomeVit, nomes[focado],
                    boxVitrine.width - 20f, 11);
                DesenharLabelLobby(new Rect(boxVitrine.x + 10f, infoY,
                    boxVitrine.width - 20f, 22f),
                    nomes[focado], stNomeVit);

                GUIStyle stClasseVit = CriarEstiloLobby(estiloHeaderTexto);
                stClasseVit.fontSize = FonteTexto(11f);
                stClasseVit.normal.textColor = new Color(0.62f, 0.88f, 1f);
                AjustarFonteParaCaber(stClasseVit, classes[focado],
                    boxVitrine.width - 20f, 8);
                DesenharLabelLobby(new Rect(boxVitrine.x + 10f,
                    infoY + 22f, boxVitrine.width - 20f, 18f),
                    classes[focado], stClasseVit);

                string textoVit = equipadosLoja[focado]
                    ? "✓ EQUIPADO"
                    : (comprados[focado]
                        ? (reais[focado]
                            ? "✓ NA COLEÇÃO" : "✓ LIBERADO (TESTE)")
                        : (precos[focado] + " MOEDAS"));
                Color corVit = comprados[focado]
                    ? new Color(0.35f, 1f, 0.55f)
                    : (perfil.moedas >= precos[focado]
                        ? new Color(1f, 0.90f, 0.35f)
                        : new Color(1f, 0.45f, 0.40f));
                GUIStyle stVit = CriarEstiloLobby(estiloHeaderTexto);
                stVit.fontSize = FonteTexto(12f);
                stVit.normal.textColor = corVit;
                float largVit = stVit.CalcSize(
                    new GUIContent(textoVit)).x + 26f;
                Rect rVit = new Rect(boxVitrine.center.x - largVit / 2f,
                    infoY + 42f, largVit, 24f);
                GUI.color = new Color(0.04f, 0.12f, 0.16f, 0.95f);
                GUI.DrawTexture(rVit, texBranca);
                GUI.color = Color.white;
                DesenharBordaRetangulo(rVit, corVit, 1.5f);
                DesenharLabelLobby(rVit, textoVit, stVit);
            }
        }

        // SALDO DISPONÍVEL
        Rect boxMoedas = new Rect(colEsq.x + 14f,
            colEsq.yMax - altSaldo - 12f, colEsq.width - 28f, altSaldo);
        DesenharPainelVidroEscuro(boxMoedas,
            new Color(0.16f, 0.65f, 0.90f));
        DesenharIconeKit(new Rect(boxMoedas.x + 12f,
            boxMoedas.center.y - 17f, 34f, 34f), "Icone_Moeda");
        GUIStyle stSaldoTit = CriarEstiloLobby(estiloHeaderTexto);
        stSaldoTit.fontSize = FonteTexto(11f);
        stSaldoTit.alignment = TextAnchor.MiddleLeft;
        stSaldoTit.normal.textColor = new Color(0.72f, 0.90f, 1f);
        string tituloSaldo = PerfilManager.TudoGratisParaTeste
            ? "MODO TESTE — TUDO LIBERADO" : "SALDO DISPONÍVEL";
        AjustarFonteParaCaber(stSaldoTit, tituloSaldo,
            boxMoedas.width - 66f, 8);
        DesenharLabelLobby(new Rect(boxMoedas.x + 56f,
            boxMoedas.y + 8f, boxMoedas.width - 66f, 18f),
            tituloSaldo, stSaldoTit);
        GUIStyle stSaldo = CriarEstiloLobby(estiloHeaderTexto);
        stSaldo.fontSize = FonteTexto(19f);
        stSaldo.alignment = TextAnchor.MiddleLeft;
        stSaldo.normal.textColor = new Color(1f, 0.90f, 0.35f);
        DesenharLabelLobby(new Rect(boxMoedas.x + 56f,
            boxMoedas.y + 26f, boxMoedas.width - 66f, 30f),
            perfil.moedas + " MOEDAS", stSaldo);

        // ---------- direita: PRODUTOS DISPONÍVEIS ----------
        Rect areaGrade = new Rect(colEsq.xMax + 12f, janela.y + 44f,
            janela.xMax - 14f - (colEsq.xMax + 12f),
            janela.height - 58f);
        DesenharPainelVidroEscuro(areaGrade,
            new Color(0.16f, 0.65f, 0.90f));
        DesenharCantoneiras(areaGrade,
            new Color(0.35f, 0.92f, 1f, 0.70f), 20f, 2.5f);

        GUIStyle stTitGrade = CriarEstiloLobby(estiloHeaderTexto);
        stTitGrade.fontSize = FonteTexto(15f);
        stTitGrade.alignment = TextAnchor.MiddleLeft;
        stTitGrade.normal.textColor = Color.white;
        DesenharLabelLobby(new Rect(areaGrade.x + 16f,
            areaGrade.y + 8f, areaGrade.width - 32f, 26f),
            "PRODUTOS DISPONÍVEIS", stTitGrade);
        GUI.color = new Color(0.30f, 0.85f, 1f, 0.45f);
        GUI.DrawTexture(new Rect(areaGrade.x + 16f, areaGrade.y + 38f,
            areaGrade.width - 32f, 1.5f), texBranca);
        GUI.color = Color.white;

        // Grade 5 colunas, cards altos (proporção 1:1,5); as
        // 2 fileiras cabem inteiras sem cortar (rolagem só se
        // passar de 10 itens).
        int colunas = 5;
        float espaco = 12f;
        Rect viewPortLoja = new Rect(areaGrade.x + 14f,
            areaGrade.y + 48f, areaGrade.width - 28f,
            areaGrade.height - 62f);
        int totalLinhas = Mathf.Max(1,
            Mathf.CeilToInt(ids.Count / (float)colunas));
        float largCard = (viewPortLoja.width - 16f
            - (colunas - 1) * espaco) / colunas;
        float altMaxCard = (viewPortLoja.height - espaco - 30f) / 2f;
        float altCard = Mathf.Min(largCard * 1.5f, altMaxCard);
        largCard = Mathf.Min(largCard, altCard / 1.5f);
        float alturaConteudo = totalLinhas * (altCard + espaco) + 12f;
        float xGrade = Mathf.Max(0f, (viewPortLoja.width - 16f
            - (colunas * largCard + (colunas - 1) * espaco)) / 2f);

        DadosTropaCatalogo tropaHoverLoja = null;
        Rect rectHoverLojaTela = Rect.zero;
        // Tooltip do focado no controle (sem mouse não havia
        // stats do soldado na Loja; jogo é primeiro videogame).
        DadosTropaCatalogo tropaFocadaLoja = null;
        Rect rectFocadoLojaTela = Rect.zero;

        // Passo fixo do controle (330px/linha) pode passar do
        // conteúdo e cortar a grade: prende no máximo real.
        scrollPos.y = Mathf.Clamp(scrollPos.y, 0f,
            Mathf.Max(0f, alturaConteudo - viewPortLoja.height));
        scrollPos = GUI.BeginScrollView(viewPortLoja, scrollPos,
            new Rect(0f, 0f, viewPortLoja.width - 16f,
                alturaConteudo));

        Texture2D texCardNormal = ObterBotaoDesenhado("CardLoja_Normal")
            ?? ObterBotaoDesenhado("CardBolsa_Normal");
        Texture2D texCardFocado = ObterBotaoDesenhado("CardLoja_Focado")
            ?? ObterBotaoDesenhado("CardBolsa_Focado")
            ?? texCardNormal;
        Texture2D texComprar = ObterBotaoDesenhado("BotaoEquipar_Focado")
            ?? ObterBotaoDesenhado("BotaoEquipar_Normal");

        for (int i = 0; i < ids.Count; i++)
        {
            int col = i % colunas;
            int lin = i / colunas;
            Rect rectCard = new Rect(xGrade + col * (largCard + espaco),
                6f + lin * (altCard + espaco), largCard, altCard);
            bool jaComprado = comprados[i];
            string raridade = RaridadeLojaPorPreco(precos[i]);
            Color corRar = CorRaridadeLoja(raridade);

            bool hoverCard = !confirmandoCompra
                && rectCard.Contains(Event.current.mousePosition);
            if (hoverCard && MouseMexeu())
                focoGradeIndex = i;
            bool focadoCard = !confirmandoCompra
                && (focoGradeIndex == i || hoverCard);

            if (hoverCard && abaLoja == 1 && tropasRef[i] != null)
            {
                tropaHoverLoja = tropasRef[i];
                rectHoverLojaTela = new Rect(
                    viewPortLoja.x + rectCard.x - scrollPos.x,
                    viewPortLoja.y + rectCard.y - scrollPos.y,
                    rectCard.width, rectCard.height);
            }
            if (focoGradeIndex == i && abaLoja == 1 && tropasRef[i] != null)
            {
                tropaFocadaLoja = tropasRef[i];
                rectFocadoLojaTela = new Rect(
                    viewPortLoja.x + rectCard.x - scrollPos.x,
                    viewPortLoja.y + rectCard.y - scrollPos.y,
                    rectCard.width, rectCard.height);
            }

            bool clicouCard = BotaoComSom(rectCard,
                GUIContent.none, GUIStyle.none);

            Texture2D placaCard = focadoCard
                ? texCardFocado : texCardNormal;
            if (placaCard != null)
            {
                // Sem apagar o card de quem já tem: no teste
                // tudo ficava cinza/desabilitado. O estado vai
                // no selo e na faixa de baixo.
                GUI.color = Color.white;
                GUI.DrawTexture(rectCard, placaCard,
                    ScaleMode.StretchToFill, true);
            }
            else
            {
                GUI.color = focadoCard
                    ? new Color(0.12f, 0.24f, 0.36f, 0.96f)
                    : new Color(0.07f, 0.11f, 0.18f, 0.94f);
                GUI.DrawTexture(rectCard, texBranca);
                GUI.color = Color.white;
            }
            // Borda na cor da raridade (forte no focado)
            DesenharBordaRetangulo(new Rect(rectCard.x + 3f,
                rectCard.y + 3f, rectCard.width - 6f,
                rectCard.height - 6f),
                new Color(corRar.r, corRar.g, corRar.b,
                    focadoCard ? 1f : 0.55f),
                focadoCard ? 2.5f : 1.5f);

            // Selo de raridade no topo
            GUIStyle stSelo = CriarEstiloLobby(estiloHeaderTexto);
            stSelo.fontSize = FonteTexto(11f);
            stSelo.normal.textColor = jaComprado
                ? new Color(0.35f, 1f, 0.55f) : corRar;
            string textoSelo = equipadosLoja[i] ? "EQUIPADO"
                : (jaComprado
                    ? (reais[i] ? "NA COLEÇÃO" : "LIBERADO (TESTE)")
                    : raridade);
            AjustarFonteParaCaber(stSelo, textoSelo,
                rectCard.width - 52f, 8);
            float largSelo = Mathf.Min(rectCard.width - 24f,
                stSelo.CalcSize(new GUIContent(textoSelo)).x + 28f);
            Rect rSelo = new Rect(rectCard.center.x - largSelo / 2f,
                rectCard.y + 10f, largSelo, 22f);
            GUI.color = new Color(0.03f, 0.08f, 0.14f, 0.95f);
            GUI.DrawTexture(rSelo, texBranca);
            GUI.color = Color.white;
            DesenharBordaRetangulo(rSelo,
                jaComprado ? new Color(0.25f, 1f, 0.48f) : corRar, 1.5f);
            DesenharLabelLobby(rSelo, textoSelo, stSelo);

            // Retrato real
            float altNome = 24f;
            float altPreco = 28f;
            Rect areaRetrato = new Rect(rectCard.x + 10f,
                rectCard.y + 40f, rectCard.width - 20f,
                rectCard.height - 40f - altNome - altPreco - 16f);
            if (icones[i] != null)
            {
                GUI.color = tintsIcone[i];
                GUI.DrawTexture(areaRetrato, icones[i],
                    ScaleMode.ScaleToFit);
                GUI.color = Color.white;
            }
            else
            {
                Color corEmb = coresEmblema[i];
                GUI.color = new Color(corEmb.r, corEmb.g, corEmb.b, 0.26f);
                GUI.DrawTexture(areaRetrato, texBranca);
                GUI.color = corEmb;
                float ladoEmb = Mathf.Min(areaRetrato.width,
                    areaRetrato.height) * 0.52f;
                GUI.DrawTexture(new Rect(
                    areaRetrato.center.x - ladoEmb / 2f,
                    areaRetrato.center.y - ladoEmb / 2f,
                    ladoEmb, ladoEmb), texBranca);
                GUI.color = Color.white;
            }

            // Nome
            Rect faixaNome = new Rect(rectCard.x + 6f,
                rectCard.yMax - altPreco - altNome - 10f,
                rectCard.width - 12f, altNome);
            GUIStyle stNomeCard = CriarEstiloLobby(estiloHeaderTexto);
            stNomeCard.fontSize = FonteTexto(12f);
            stNomeCard.normal.textColor = Color.white;
            AjustarFonteParaCaber(stNomeCard, nomes[i],
                faixaNome.width - 8f, 9);
            DesenharLabelLobby(faixaNome, nomes[i], stNomeCard);

            // Preço / COMPRADO
            bool podePagar = perfil.moedas >= precos[i];
            Rect rPreco = new Rect(rectCard.x + 12f,
                rectCard.yMax - altPreco - 8f,
                rectCard.width - 24f, altPreco);
            GUI.color = jaComprado
                ? new Color(0.05f, 0.22f, 0.13f, 0.95f)
                : new Color(0.04f, 0.10f, 0.16f, 0.95f);
            GUI.DrawTexture(rPreco, texBranca);
            GUI.color = Color.white;
            DesenharBordaRetangulo(rPreco, jaComprado
                ? new Color(0.25f, 1f, 0.48f, 0.90f)
                : new Color(corRar.r, corRar.g, corRar.b, 0.80f), 1.5f);
            GUIStyle stPreco = CriarEstiloLobby(estiloHeaderTexto);
            stPreco.fontSize = FonteTexto(12f);
            stPreco.normal.textColor = jaComprado
                ? new Color(0.35f, 1f, 0.55f)
                : (podePagar ? new Color(1f, 0.90f, 0.35f)
                    : new Color(1f, 0.45f, 0.40f));
            string textoPreco = equipadosLoja[i]
                ? "✓ EQUIPADO"
                : (jaComprado
                    ? (reais[i]
                        ? "✓ NA COLEÇÃO" : "✓ LIBERADO (TESTE)")
                    : (precos[i] + " MOEDAS"));
            AjustarFonteParaCaber(stPreco, textoPreco,
                rPreco.width - 30f, 9);
            DesenharLabelLobby(rPreco, textoPreco, stPreco);
            if (!jaComprado)
                DesenharIconeKit(new Rect(rPreco.x + 7f,
                    rPreco.center.y - 9f, 18f, 18f), "Icone_Moeda");

            DesenharBordaFoco(rectCard, focadoCard);

            // Plaquinha de ação sobre a borda de baixo do
            // focado: COMPRAR (sem posse), EQUIPAR (nave/skin
            // com posse) ou BOLSA (soldado com posse, p/
            // escolher a posição). Equipado: faixa já diz.
            if (focadoCard && !equipadosLoja[i])
            {
                Rect rComprar = new Rect(rectCard.center.x - 58f,
                    rectCard.yMax - 13f, 116f, 26f);
                if (texComprar != null)
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(rComprar, texComprar,
                        ScaleMode.StretchToFill, true);
                }
                else
                {
                    GUI.color = new Color(0.08f, 0.55f, 0.28f, 0.97f);
                    GUI.DrawTexture(rComprar, texBranca);
                    GUI.color = Color.white;
                    DesenharBordaRetangulo(rComprar,
                        new Color(0.35f, 1f, 0.55f), 1.5f);
                }
                GUIStyle stComprar = CriarEstiloLobby(estiloHeaderTexto);
                stComprar.fontSize = FonteTexto(12f);
                stComprar.normal.textColor = Color.white;
                string acaoPlaquinha = !jaComprado ? "COMPRAR"
                    : (abaLoja == 1 ? "BOLSA" : "EQUIPAR");
                string textoPlaquinhaLoja =
                    Btn("A  ", "Enter  ") + acaoPlaquinha;
                AjustarFonteParaCaber(stComprar, textoPlaquinhaLoja,
                    rComprar.width - 12f, 9);
                DesenharLabelLobby(rComprar,
                    textoPlaquinhaLoja, stComprar);
            }

            if (clicouCard && !confirmandoCompra)
                ExecutarAcaoItemLoja(perfil, abaLoja, i);
        }

        GUI.EndScrollView();

        if (tropaHoverLoja != null && !confirmandoCompra)
            DesenharTooltipAtributosTropa(rectHoverLojaTela,
                tropaHoverLoja, w);
        else if (ultimoFoiControle && tropaFocadaLoja != null
            && !confirmandoCompra)
            DesenharTooltipAtributosTropa(rectFocadoLojaTela,
                tropaFocadaLoja, w);

        // Popup de Confirmação de Compra
        if (confirmandoCompra)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.74f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), texBranca);
            GUI.color = Color.white;

            Rect popup = new Rect((w - 640f) / 2f, (h - 285f) / 2f, 640f, 285f);
            DesenharPainelVidroEscuro(popup, corTemaLoja);
            DesenharCantoneiras(popup,
                new Color(0.35f, 0.92f, 1f, 0.85f), 20f, 2.5f);

            bool temSaldo = perfil.moedas >= compraItemPreco;
            GUIStyle stTitPop = new GUIStyle(estiloHeaderTexto);
            stTitPop.fontSize = FonteTexto(18f);
            stTitPop.normal.textColor = temSaldo ? Color.white : new Color(1f, 0.45f, 0.40f);
            DesenharLabelCaber(new Rect(popup.x + 20f, popup.y + 18f, popup.width - 40f, 30f),
                IdiomaOrbit.Traduzir(temSaldo ? "CONFIRMAR AQUISIÇÃO" : "MOEDAS INSUFICIENTES"), stTitPop);

            GUIStyle stDescPop = new GUIStyle(estiloHeaderTexto);
            stDescPop.fontSize = FonteTexto(14f);
            stDescPop.fontStyle = FontStyle.Normal;
            stDescPop.normal.textColor = Color.white;
            string pergunta = temSaldo
                ? ("Deseja gastar " + compraItemPreco + " moedas\npara desbloquear \"" + compraItemNome + "\"?")
                : ("Este item custa " + compraItemPreco + " moedas,\nmas você possui apenas " + perfil.moedas + " moedas.");
            DesenharLabelCaber(new Rect(popup.x + 24f, popup.y + 62f, popup.width - 48f, 84f), IdiomaOrbit.Traduzir(pergunta), stDescPop);

            Rect btnSim = new Rect(popup.x + 45f, popup.y + 190f, 262f, 56f);
            if (btnSim.Contains(Event.current.mousePosition) && MouseMexeu()) focoPopupCompra = 0;

            GUI.enabled = temSaldo;
            if (DesenharBotaoIniciarDestaque(btnSim, "SIM, COMPRAR", temSaldo && focoPopupCompra == 0))
            {
                if (compraTipoAba == 0)
                {
                    perfil.ComprarLider(compraItemId);
                    GameManager.Instance.AtualizarVisualVitrineLider();
                }
                else if (compraTipoAba == 1)
                {
                    perfil.ComprarTropa(compraItemId);
                }
                else if (compraTipoAba == 2)
                {
                    perfil.ComprarSkin(compraItemId);
                    GameManager.Instance.AtualizarVisualVitrineLider();
                }
                confirmandoCompra = false;
            }
            GUI.enabled = true;

            Rect btnNao = new Rect(popup.x + 333f, popup.y + 190f, 262f, 56f);
            if (btnNao.Contains(Event.current.mousePosition) && MouseMexeu()) focoPopupCompra = 1;

            if (DesenharBotaoCustomizado(btnNao, TexturaBotaoVoltar(), Btn("NÃO [B]", "NÃO [ESC]"), focoPopupCompra == 1, -1))
            {
                confirmandoCompra = false;
            }
        }
    }

    private void TrocarProximoLiderDesbloqueado(PerfilManager perfil)
    {
        for (int i = 1; i <= perfil.catalogoLideres.Count; i++)
        {
            int cand = (perfil.liderEquipadoId + i) % perfil.catalogoLideres.Count;
            if (perfil.PossuiLider(cand))
            {
                perfil.EquiparLider(cand);
                GameManager.Instance.AtualizarVisualVitrineLider();
                return;
            }
        }
    }

    private void TrocarProximaSkinDesbloqueada(PerfilManager perfil)
    {
        TrocarSkinDesbloqueada(perfil, 1);
    }

    private void TrocarAnteriorLiderDesbloqueado(PerfilManager perfil)
    {
        int total = perfil.catalogoLideres.Count;
        for (int i = 1; i <= total; i++)
        {
            int cand = ((perfil.liderEquipadoId - i) % total + total) % total;
            if (perfil.PossuiLider(cand))
            {
                perfil.EquiparLider(cand);
                GameManager.Instance.AtualizarVisualVitrineLider();
                return;
            }
        }
    }

    private void TrocarAnteriorSkinDesbloqueada(PerfilManager perfil)
    {
        TrocarSkinDesbloqueada(perfil, -1);
    }

    // Só gira entre as 4 skins (padrão + 3) da nave equipada.
    private void TrocarSkinDesbloqueada(PerfilManager perfil, int direcao)
    {
        List<DadosSkin> skins = perfil.SkinsDoLiderEquipado();
        if (skins.Count == 0) return;
        int atual = skins.FindIndex(x => x.id == perfil.skinEquipadaId);
        if (atual < 0) atual = 0;
        for (int i = 1; i <= skins.Count; i++)
        {
            int cand = ((atual + direcao * i) % skins.Count
                + skins.Count) % skins.Count;
            if (perfil.PossuiSkin(skins[cand].id))
            {
                perfil.EquiparSkin(skins[cand].id);
                GameManager.Instance.AtualizarVisualVitrineLider();
                return;
            }
        }
    }

    private void DesenharHUDBatalha(float w, float h, PerfilManager perfil)
    {
        mouseSobreHudBatalha = false;
        LiderController lider = RegistroOrbit.Lider;
        if (lider == null) return;

        DadosLider liderEq = perfil.ObterLiderEquipado();

        // ===== HUD de batalha no estilo da referência (AirMech) =====
        // Topo: barras de vida das fortalezas (azul sua, vermelha a
        // inimiga) com placa central de energia + renda/s; cartões
        // do jogador e do inimigo nos cantos. Só dados reais do jogo.
        BaseController baseCentralJogTopo = null;
        BaseController baseCentralIniTopo = null;
        int rendaPorSegundo = 0;
        if (GameManager.Instance.todasAsBases != null)
        {
            foreach (BaseController b in GameManager.Instance.todasAsBases)
            {
                if (b == null) continue;
                if (b.ehBaseCentral && b.dono == BaseController.Dono.Jogador)
                    baseCentralJogTopo = b;
                if (b.ehBaseCentral && b.dono == BaseController.Dono.Inimigo)
                    baseCentralIniTopo = b;
                if (b.dono == BaseController.Dono.Jogador)
                {
                    // Mesma conta do GameManager (+50% por
                    // nivel; antes o HUD multiplicava pelo nivel
                    // e mostrava renda maior que a real).
                    int ganhoBase = b.ehBaseCentral ? 18 : 10;
                    rendaPorSegundo += ganhoBase + ganhoBase / 2 *
                        (Mathf.Clamp(b.nivelBase, 1, 3) - 1);
                }
            }
        }
        bool modoOndaTopo =
            GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia;
        if (modoOndaTopo)
            rendaPorSegundo = GameManager.Instance.emFaseDePreparo
                ? 0
                : GameManager.Instance.RendaSobrevivenciaPorSegundo();
        // Geradores soltos entram na renda mostrada nos 3 modos
        // (na Sobrevivencia rendem ate no preparo).
        rendaPorSegundo += GameManager.Instance
            .RendaGeradoresPorSegundo(BaseController.Dono.Jogador);
        // Bonus de dominancia: entra na renda mostrada (e a
        // mesma conta do tick no GameManager) e aparece na
        // linha da renda da placa; o do inimigo tambem, p/
        // o jogador ver a vantagem do outro lado. Empate e
        // Sobrevivencia dao 0 e a placa fica como sempre.
        int bonusDominanciaJogador = GameManager.Instance
            .BonusDominanciaPorSegundo(BaseController.Dono.Jogador);
        int bonusDominanciaInimigo = GameManager.Instance
            .BonusDominanciaPorSegundo(BaseController.Dono.Inimigo);
        rendaPorSegundo += bonusDominanciaJogador;

        // Sobrevivência: sem base central inimiga, a barra
        // vermelha do topo era uma faixa vazia. Agora ela mostra
        // a onda: cheia no lançamento, esvaziando conforme os
        // inimigos restantes (em campo + ainda nascendo) caem.
        int restantesOndaTopo = 0;
        int totalOndaTopo = 0;
        float fracaoOndaTopo = 0f;
        string textoOndaTopo = null;
        if (modoOndaTopo)
        {
            totalOndaTopo =
                GameManager.Instance.totalInimigosOndaAtual;
            restantesOndaTopo = GameManager.Instance
                .InimigosRestantesSobrevivencia();
            if (GameManager.Instance.emFaseDePreparo)
            {
                fracaoOndaTopo = 1f;
                textoOndaTopo = "PRÓXIMA ONDA " +
                    (GameManager.Instance.ondaAtual + 1) + "/" +
                    GameManager.Instance.totalOndasSobrevivencia;
            }
            else
            {
                fracaoOndaTopo = totalOndaTopo > 0
                    ? Mathf.Clamp01((float)restantesOndaTopo /
                        totalOndaTopo)
                    : 0f;
                textoOndaTopo = "ONDA " +
                    GameManager.Instance.ondaAtual + "/" +
                    GameManager.Instance.totalOndasSobrevivencia +
                    "  •  " + restantesOndaTopo + " inimigos";
            }
        }

        float centroTopo = w * 0.5f;
        float largPlacaEnergia = 150f;
        float largBarraFortaleza = Mathf.Max(120f,
            centroTopo - largPlacaEnergia * 0.5f - 306f);
        DesenharBarraFortaleza(
            new Rect(centroTopo - largPlacaEnergia * 0.5f - 8f - largBarraFortaleza,
                12f, largBarraFortaleza, 20f),
            baseCentralJogTopo, true);
        DesenharBarraFortaleza(
            new Rect(centroTopo + largPlacaEnergia * 0.5f + 8f,
                12f, largBarraFortaleza, 20f),
            baseCentralIniTopo, false,
            modoOndaTopo ? fracaoOndaTopo : -1f, textoOndaTopo);

        // Placa central: energia atual grande + renda por segundo
        // + tropas/teto de manutencao (upkeep) na terceira linha.
        Rect placaEnergia = new Rect(centroTopo - largPlacaEnergia * 0.5f,
            6f, largPlacaEnergia, 62f);
        DesenharPainelVidroEscuro(placaEnergia, new Color(0.30f, 0.90f, 1f));
        GUIStyle stEnergiaTopo = EstiloTextoBatalha(20,
            new Color(1f, 0.88f, 0.35f));
        stEnergiaTopo.alignment = TextAnchor.MiddleCenter;
        // Ícone de energia do kit à esquerda do número (se existir,
        // o número centra no espaço restante; sem ele, como antes).
        bool temIconeEnergiaTopo = DesenharIconeKit(
            new Rect(placaEnergia.x + 9f, placaEnergia.y + 5f, 21f, 21f),
            "Icone_Energia");
        GUI.Label(new Rect(
                placaEnergia.x + (temIconeEnergiaTopo ? 26f : 0f),
                placaEnergia.y + 2f,
                placaEnergia.width - (temIconeEnergiaTopo ? 26f : 0f), 26f),
            GameManager.Instance.recursosJogador.ToString(
                CultureInfo.InvariantCulture), stEnergiaTopo);
        // Renda em verde; com a dominancia do inimigo ativa,
        // a linha fica avermelhada (o +renda ja inclui o
        // bonus do jogador, quando e dele).
        GUIStyle stRendaTopo = EstiloTextoBatalha(12,
            bonusDominanciaInimigo > 0
                ? new Color(1f, 0.62f, 0.45f)
                : new Color(0.55f, 0.95f, 0.75f));
        stRendaTopo.alignment = TextAnchor.MiddleCenter;
        string textoRendaTopo = IdiomaOrbit.Traduzir(
            "+" + rendaPorSegundo + "/s  ENERGIA");
        if (bonusDominanciaJogador > 0)
            textoRendaTopo += " · " + IdiomaOrbit.Formatar(
                "hud.dominanciaJogador", bonusDominanciaJogador);
        else if (bonusDominanciaInimigo > 0)
            textoRendaTopo += " · " + IdiomaOrbit.Formatar(
                "hud.dominanciaInimiga", bonusDominanciaInimigo);
        EncolherFonteParaCaber(stRendaTopo, textoRendaTopo,
            placaEnergia.width - 8f, 9);
        GUI.Label(new Rect(placaEnergia.x, placaEnergia.y + 27f,
                placaEnergia.width, 17f),
            textoRendaTopo, stRendaTopo);

        // Limite de manutencao (upkeep): unidades moveis que
        // contam (vivas + embarcadas + prontas + fila) sobre o
        // teto atual (12 + 4/posto + 4/gerador solto; na
        // Sobrevivencia, sem postos). Discreto na placa da
        // energia; ambar encostando no teto e vermelho no teto
        // (ou acima, ao perder posto/gerador -- nada morre, so
        // nao encomenda movel ate baixar). Texto encolhe p/
        // caber com texto maior, sem cortar.
        GameManager.Instance.ContagemManutencao(
            BaseController.Dono.Jogador,
            out int tropasManutencao, out int tetoManutencao);
        Color corManutencao = tropasManutencao >= tetoManutencao
            ? new Color(1f, 0.42f, 0.36f)
            : tropasManutencao >= tetoManutencao - 2
                ? new Color(1f, 0.78f, 0.30f)
                : new Color(0.70f, 0.90f, 1f);
        GUIStyle stManutencaoTopo = EstiloTextoBatalha(12,
            corManutencao);
        stManutencaoTopo.alignment = TextAnchor.MiddleCenter;
        string textoManutencao = IdiomaOrbit.Formatar(
            "hud.tropasManutencao",
            tropasManutencao, tetoManutencao);
        EncolherFonteParaCaber(stManutencaoTopo, textoManutencao,
            placaEnergia.width - 12f, 9);
        GUI.Label(new Rect(placaEnergia.x, placaEnergia.y + 43f,
                placaEnergia.width, 17f),
            textoManutencao, stManutencaoTopo);

        // Título do modo discreto abaixo da placa central.
        GUIStyle stModoTopo = EstiloTextoBatalha(11,
            new Color(0.80f, 0.92f, 1f, 0.90f), false);
        stModoTopo.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(centroTopo - 220f, 70f, 440f, 18f),
            IdiomaOrbit.Traduzir(GameManager.Instance.ObterTituloModoAtual()), stModoTopo);

        // Cartões dos cantos superiores.
        ProgressoOrbit.GarantirCarregado();
        Texture2D iconePatenteBatalha = ObterIconePatenteAtual();
        DesenharCartaoComandante(new Rect(12f, 8f, 282f, 62f),
            ObterRetratoLider(liderEq.id), liderEq.nome,
            (iconePatenteBatalha != null ? "" : "★ ") +
                ProgressoOrbit.NomePatente,
            lider.vidaMaxima > 0f ? lider.vidaAtual / lider.vidaMaxima : 0f,
            true, iconePatenteBatalha);
        InimigoIA inimigoTopo = RegistroOrbit.Inimigo;
        DesenharCartaoComandante(new Rect(w - 294f, 8f, 282f, 62f),
            ObterRetratoInimigo(),
            modoOndaTopo ? "Ondas Inimigas" : "Comandante Inimigo",
            modoOndaTopo
                ? textoOndaTopo
                : "Base central inimiga",
            modoOndaTopo
                ? fracaoOndaTopo
                : (inimigoTopo != null && inimigoTopo.vidaMaxima > 0f)
                    ? inimigoTopo.vidaAtual / inimigoTopo.vidaMaxima : 0f,
            false);

        // Tropas embarcadas: só um contador discreto abaixo do cartão
        // do jogador (a fileira de 5 quadrados com retrato foi removida
        // a pedido do Edlu — não ficou boa e encavalava na fila).
        {
            int embarcadas = lider.tropasCarregadas != null
                ? lider.tropasCarregadas.Count : 0;
            GUIStyle stEmb = EstiloTextoBatalha(11,
                new Color(0.75f, 0.94f, 1f, 0.95f), false);
            GUI.Label(new Rect(12f, 72f, 220f, 16f),
                IdiomaOrbit.Traduzir("EMBARCADAS " + embarcadas + "/5"
                + (embarcadas > 0
                    ? "  (-" + (embarcadas * 8) + "% vel.)" : "")), stEmb);
        }

        // Abaixo do titulo do modo (placa de energia cresceu
        // com a linha TROPAS/teto): preparo/prontos nao encavalam.
        float statusY = 92f;

        if (GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia && GameManager.Instance.emFaseDePreparo)
        {
            int proxOnda = GameManager.Instance.ondaAtual + 1;
            // Bônus da onda vencida entra no texto (antes a
            // energia subia sem aviso nenhum).
            string textoBonusOnda =
                GameManager.Instance.bonusEnergiaUltimaOnda > 0
                    ? "   •   +" +
                      GameManager.Instance.bonusEnergiaUltimaOnda +
                      " energia da onda " +
                      GameManager.Instance.ondaAtual
                    : "";
            string textoPreparo = IdiomaOrbit.Traduzir(
                "PREPARO — ONDA " + proxOnda + " em " +
                Mathf.CeilToInt(GameManager.Instance.tempoPreparoRestante)
                + "s   " + Btn("[View] iniciar já", "[Enter] iniciar já")
                + textoBonusOnda);
            // Copia local: encolhe p/ caber com texto maior sem
            // mudar o estilo base compartilhado.
            GUIStyle stPreparo = new GUIStyle(estiloCardSelecionado);
            EncolherFonteParaCaber(stPreparo, textoPreparo, 624f, 10);
            GUI.Box(new Rect((w - 640f) / 2f, statusY, 640f, 34f),
                textoPreparo, stPreparo);
            statusY += 42f;
        }


        BaseController baseJog = null;
        if (GameManager.Instance.todasAsBases != null)
        {
            foreach (BaseController b in GameManager.Instance.todasAsBases)
            {
                if (b != null && b.ehBaseCentral && b.dono == BaseController.Dono.Jogador)
                {
                    baseJog = b;
                    break;
                }
            }
        }

        if (baseJog != null)
        {
            if (baseJog.tropasProntasNaBase.Count > 0)
            {
                string textoProntos = IdiomaOrbit.Traduzir(
                    "★ PRONTOS " + baseJog.tropasProntasNaBase.Count +
                    "/5 — " + Btn("[RB] embarcar", "[F] embarcar"));
                GUIStyle stProntos = new GUIStyle(estiloPoderPronto);
                EncolherFonteParaCaber(stProntos, textoProntos,
                    364f, 10);
                GUI.Box(new Rect((w - 380f) / 2f, statusY, 380f, 32f),
                    textoProntos, stProntos);
                statusY += 38f;
            }
        }

        Rect rectPausaHud = new Rect(w - 162f, 76f, 150f, 30f);
        if (rectPausaHud.Contains(Event.current.mousePosition))
            mouseSobreHudBatalha = true;
        // Com estilo proprio (texto maior) e encolhendo p/ caber:
        // sem estilo usava a fonte padrao da skin, que ignora a
        // opcao de acessibilidade.
        GUIStyle stPausaHud = new GUIStyle(estiloBotaoGrande);
        string textoPausaHud = Btn("PAUSA [Start]", "PAUSA [ESC]");
        EncolherFonteParaCaber(stPausaHud,
            IdiomaOrbit.Traduzir(textoPausaHud), 142f, 11);
        if (BotaoComSom(rectPausaHud, textoPausaHud, stPausaHud))
            AlternarPausa();

        // Botao provisorio MAPA TODO embaixo do PAUSA (25/12
        // 20:27): alterna zoom mostrando o mapa inteiro /
        // zoom normal. So p/ teste, sai depois.
        Rect rectMapaTodo = new Rect(w - 162f, 110f, 150f, 30f);
        if (rectMapaTodo.Contains(Event.current.mousePosition))
            mouseSobreHudBatalha = true;
        GUIStyle stMapaTodo = new GUIStyle(estiloBotaoGrande);
        string textoMapaTodo = CameraIsometrica.ZoomMapaTodoAtivo
            ? "ZOOM NORMAL" : "MAPA TODO";
        EncolherFonteParaCaber(stMapaTodo,
            IdiomaOrbit.Traduzir(textoMapaTodo), 142f, 11);
        if (BotaoComSom(rectMapaTodo, textoMapaTodo, stMapaTodo))
            CameraIsometrica.AlternarZoomMapaTodo();

        // Fila de construção vertical à esquerda (estilo referência).
        DesenharFilaConstrucao(baseJog);

        // Minimapa no rodapé esquerdo, com tempo da partida acima.
        DesenharTempoPartida(new Rect(12f, h - 196f, 216f, 26f),
            baseCentralJogTopo, baseCentralIniTopo);
        DesenharMinimapa(12f, h - 166f, 216f, 154f, lider);

        string tropaAtual = lider.ObterNomeTropaAtual();

        // Quantidade viva por tipo numa passagem só (antes cada um
        // dos 5 cards varria todas as tropas, a cada OnGUI).
        System.Array.Clear(qtdVivaPorTipo, 0, qtdVivaPorTipo.Length);
        foreach (TropaController tc in RegistroOrbit.Tropas)
        {
            if (tc != null && tc.dono == BaseController.Dono.Jogador
                && !tc.ehCreepAutomatico &&
                tc.tipoTropa >= 0 && tc.tipoTropa < qtdVivaPorTipo.Length)
                qtdVivaPorTipo[tc.tipoTropa]++;
        }

        float largCard = 104f;
        float inicioX = w - 12f - 5f * largCard - 4f * 6f - 2f * 98f - 12f;
        float posY = h - 96f;
        float altCard = 82f;

        for (int i = 0; i < 5; i++)
        {
            DadosTropaCatalogo tSlot = perfil.ObterTropaNoSlot(i);
            bool selecionada = tropaAtual.StartsWith((i + 1).ToString());
            Rect areaCard = new Rect(inicioX + i * (largCard + 8f), posY, largCard, altCard);
            if (areaCard.Contains(Event.current.mousePosition))
                mouseSobreHudBatalha = true;

            // Clique direito no card: liga/desliga a fila
            // automatica daquela tropa (selo AUTO no rodape).
            if (!jogoPausado &&
                Event.current.type == EventType.MouseDown &&
                Event.current.button == 1 &&
                areaCard.Contains(Event.current.mousePosition))
            {
                lider.AlternarFilaAutomaticaTropa(tSlot);
                Event.current.Use();
            }

            if (!jogoPausado && BotaoComSom(areaCard, GUIContent.none, GUIStyle.none))
            {
                if (baseJog != null)
                    baseJog.EncomendarConstrucaoTropa(tSlot);
            }

            // Card da partida no mesmo estilo da esquadra: retrato da
            // tropa à esquerda e, à direita, nome, energia (raio +
            // custo) e tempo de criação. Leitura rápida em batalha.
            Color corAntCard = GUI.color;
            GUI.color = selecionada
                ? new Color(0.10f, 0.26f, 0.20f, 0.96f)
                : new Color(0.05f, 0.09f, 0.15f, 0.94f);
            GUI.DrawTexture(areaCard, texBranca);
            GUI.color = corAntCard;

            Color corTipo = TropaController.CorDoTipo(tSlot.id);
            GUI.color = new Color(corTipo.r, corTipo.g, corTipo.b, 0.95f);
            GUI.DrawTexture(new Rect(areaCard.x + 3f, areaCard.y + 3f,
                areaCard.width - 6f, 5f), texBranca);
            GUI.color = Color.white;

            Texture2D texTropaBatalha = ObterRetratoTropa(tSlot.id);
            Rect areaRetratoBatalha = new Rect(areaCard.x + 5f,
                areaCard.y + 12f, 42f, 42f);
            if (texTropaBatalha != null)
            {
                GUI.DrawTexture(areaRetratoBatalha, texTropaBatalha,
                    ScaleMode.ScaleToFit);
            }
            else
            {
                GUIStyle stSiglaBatalha = EstiloTextoBatalha(15,
                    new Color(0.75f, 0.96f, 1f));
                stSiglaBatalha.alignment = TextAnchor.MiddleCenter;
                string siglaBatalha = string.IsNullOrEmpty(tSlot.nomeCurto)
                    ? "?" : tSlot.nomeCurto.Substring(0,
                        Mathf.Min(2, tSlot.nomeCurto.Length)).ToUpper();
                GUI.Label(areaRetratoBatalha, siglaBatalha, stSiglaBatalha);
            }

            float textoX = areaCard.x + 50f;
            float textoW = areaCard.width - 54f;

            // Nome inteiro (com o marcador de seleção na conta da
            // largura): encolhe a fonte até caber, sem cortar o topo.
            string nomeCardBatalha = (selecionada ? "► " : "") +
                (i + 1) + "." + tSlot.nomeCurto;
            GUIStyle stNomeBatalha = EstiloTextoBatalha(12,
                selecionada ? Color.yellow : Color.white);
            EncolherFonteParaCaber(stNomeBatalha, nomeCardBatalha, textoW, 8);
            GUI.Label(new Rect(textoX, areaCard.y + 7f, textoW, 20f),
                IdiomaOrbit.Traduzir(nomeCardBatalha), stNomeBatalha);

            DesenharCustoEnergia(
                new Rect(textoX - 6f, areaCard.y + 28f, textoW + 6f, 17f),
                tSlot.custoEnergiaPartida, 12);

            string tempoCardBatalha = "Tempo: " +
                tSlot.tempoConstrucao.ToString("0.0",
                    CultureInfo.InvariantCulture) + "s";
            GUIStyle stTempoBatalha = EstiloTextoBatalha(11,
                new Color(0.70f, 0.90f, 1f), false);
            EncolherFonteParaCaber(stTempoBatalha, tempoCardBatalha, textoW, 8);
            // Com o ícone de tempo, só os segundos (card estreito).
            DesenharTextoComIconeKit(
                new Rect(textoX, areaCard.y + 45f, textoW, 17f),
                "Icone_Tempo", tempoCardBatalha,
                tSlot.tempoConstrucao.ToString("0.0",
                    CultureInfo.InvariantCulture) + "s",
                stTempoBatalha);

            // Quantidade viva dessa tropa em campo (canto do retrato),
            // da contagem única feita antes do laço dos cards.
            int qtdViva = (tSlot.id >= 0 &&
                    tSlot.id < qtdVivaPorTipo.Length)
                ? qtdVivaPorTipo[tSlot.id] : 0;
            GUIStyle stQtd = EstiloTextoBatalha(12, Color.white);
            stQtd.alignment = TextAnchor.MiddleCenter;
            Rect areaQtd = new Rect(areaCard.x + 3f, areaCard.y + 40f, 26f, 18f);
            Color corAntQtd = GUI.color;
            GUI.color = new Color(0.02f, 0.05f, 0.09f, 0.88f);
            GUI.DrawTexture(areaQtd, texBranca);
            GUI.color = corAntQtd;
            GUI.Label(areaQtd, "x" + qtdViva, stQtd);

            // Rodapé do card: no selecionado, o botão do controle que
            // cria o soldado; nos outros, a tecla que cria direto.
            GUIStyle stTeclaBatalha = EstiloTextoBatalha(10,
                selecionada ? Color.yellow : new Color(0.65f, 0.88f, 1f),
                selecionada);
            string rodapeCardBatalha = selecionada
                ? Btn("[D-Pad ↑] Criar", "[Z] Criar")
                : Btn("[D-Pad ←→]", "[Tecla " + (i + 4) + "]");
            bool filaAutoCard = baseJog != null &&
                baseJog.FilaAutomaticaLigada(tSlot);
            EncolherFonteParaCaber(stTeclaBatalha, rodapeCardBatalha,
                areaCard.width - (filaAutoCard ? 46f : 8f), 8);
            GUI.Label(new Rect(areaCard.x + 4f, areaCard.y + 62f,
                areaCard.width - (filaAutoCard ? 46f : 8f), 17f),
                IdiomaOrbit.Traduzir(rodapeCardBatalha), stTeclaBatalha);
            if (filaAutoCard)
            {
                // Selo discreto da fila automatica: plaquinha de
                // vidro escuro/moldura ciano no canto do rodape.
                Rect seloAuto = new Rect(areaCard.xMax - 40f,
                    areaCard.y + 61f, 36f, 17f);
                Color corAntSelo = GUI.color;
                GUI.color = new Color(0.03f, 0.14f, 0.20f, 0.95f);
                GUI.DrawTexture(seloAuto, texBranca);
                GUI.color = corAntSelo;
                DesenharBordaRetangulo(seloAuto,
                    new Color(0.30f, 0.95f, 1f, 0.95f), 1.2f);
                GUIStyle stSeloAuto = EstiloTextoBatalha(10,
                    new Color(0.65f, 0.97f, 1f));
                stSeloAuto.alignment = TextAnchor.MiddleCenter;
                GUI.Label(seloAuto, IdiomaOrbit.Traduzir("AUTO"),
                    stSeloAuto);
            }

            if (selecionada)
            {
                float pulsoCard = OpcoesOrbit.reduzirClaroes
                    ? 0.95f
                    : 0.70f + 0.30f * Mathf.Sin(Time.unscaledTime * 6f);
                DesenharBordaRetangulo(areaCard,
                    new Color(0.30f, 0.95f, 1f, pulsoCard), 2.5f);
            }
            else
            {
                DesenharBordaRetangulo(areaCard,
                    new Color(0.25f, 0.65f, 0.85f, 0.35f), 1.5f);
            }
        }

        // Rodapé curto (detalhe completo na pausa e no Como Jogar):
        // ordem atual + 4 ações em chips, conforme o dispositivo.
        GUIStyle stDicaBatalha = EstiloTextoBatalha(12,
            new Color(0.82f, 0.93f, 1f, 0.92f), false);
        stDicaBatalha.alignment = TextAnchor.MiddleRight;
        GUI.Label(new Rect(240f, posY - 24f, w - 252f, 20f),
            IdiomaOrbit.Traduzir(lider.ObterOrdemAtualTexto() + "  "
            + Btn("[D-Pad ↓] ordem · segurar [D-Pad ↑] auto · [RB] embarcar/soltar",
                  "[1/2/3/G] ordem · [C] auto · [F] embarcar/soltar · [V] repetir")),
            stDicaBatalha);

        string cd1 = lider.ObterCooldownPoder1();
        string cd2 = lider.ObterCooldownPoder2();

        DesenharAlertasBatalha(w, h, lider);

        // Barra de progresso de captura sobre posto
        // neutralizado/em disputa (infantaria no anel).
        DesenharProgressoCapturaPostos(w, h);

        Rect caixaPoder1 = new Rect(w - 208f, posY, 96f, altCard);
        Rect caixaPoder2 = new Rect(w - 108f, posY, 96f, altCard);
        DadosLider dadosEq = perfil.ObterLiderEquipado();
        DesenharCaixaPoder(caixaPoder1, perfil.liderEquipadoId, 1,
            Btn("PODER 1 [B]", "PODER 1 [R]"),
            dadosEq.descricaoPoder1, cd1);
        DesenharCaixaPoder(caixaPoder2, perfil.liderEquipadoId, 2,
            Btn("PODER 2 [Y]", "PODER 2 [T]"),
            dadosEq.descricaoPoder2, cd2);

        // Acabamento dos poderes: borda (dourada quando pronto) e barrinha
        // de recarga no rodapé da própria caixa.
        DesenharAcabamentoPoder(caixaPoder1, lider.FracaoCooldownPoder1, cd1 == "PRONTO");
        DesenharAcabamentoPoder(caixaPoder2, lider.FracaoCooldownPoder2, cd2 == "PRONTO");

        // Flash de dano + vinheta de vida baixa (respeita "reduzir clarões").
        DesenharFlashDanoBatalha(w, h, lider);

        // Dica contextual discreta (primeiras partidas, some ao
        // aprender a acao). Antes da pausa para o painel cobrir.
        DesenharDicasContextuais(w, h, perfil, lider, baseJog);

        // Confirmacao de reciclagem (mesma plaquinha das dicas,
        // faixa laranja): so aparece entre marcar e confirmar.
        DesenharConfirmacaoReciclagem(w, h, lider);

        // Aviso de limite de manutencao (mesma plaquinha, faixa
        // ambar/vermelha): so quando uma encomenda manual e
        // recusada pelo teto; desenhado por ultimo, manda na
        // faixa sobre dica/confirmacao.
        DesenharAvisoLimiteManutencao(w, h);

        // Aviso da captura por infantaria (neutralizou /
        // dominou / perdeu): mesma plaquinha, por ultimo.
        DesenharAvisoCaptura(w, h);

        if (jogoPausado)
        {
            GUI.color = new Color(0.02f, 0.04f, 0.08f, 0.55f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), texBranca);
            GUI.color = Color.white;

            // Pausa no padrao da referencia (18/12): painel grande de
            // vidro escuro, titulo, faixa de controles, 2 colunas e
            // botoes desenhados. So layout: regras/foco iguais.
            float largPausa = Mathf.Min(1180f, w - 36f);
            float altPausa = Mathf.Min(700f, h - 36f);
            Rect caixaPausa = new Rect((w - largPausa) / 2f,
                (h - altPausa) / 2f, largPausa, altPausa);
            DesenharPainelVidroEscuro(caixaPausa, new Color(0.18f, 0.85f, 1f));
            DesenharCantoneiras(caixaPausa,
                new Color(0.45f, 0.95f, 1f, 0.95f), 30f, 3.5f);

            GUIStyle stTitPausa = new GUIStyle(estiloHeaderTexto);
            stTitPausa.fontSize = Mathf.RoundToInt(
                Mathf.Clamp(altPausa * 0.055f, 24f, 40f)
                * OpcoesOrbit.FatorTexto);
            stTitPausa.fontStyle = FontStyle.Bold;
            stTitPausa.alignment = TextAnchor.MiddleCenter;
            stTitPausa.normal.textColor = new Color(0.65f, 0.95f, 1f);
            GUI.Label(new Rect(caixaPausa.x + 20f, caixaPausa.y + 14f,
                caixaPausa.width - 40f, 52f), IdiomaOrbit.Traduzir("JOGO PAUSADO"), stTitPausa);

            Rect rFaixaPausa = new Rect(
                caixaPausa.x + caixaPausa.width * 0.24f,
                caixaPausa.y + 72f, caixaPausa.width * 0.52f, 40f);
            if (!DesenharPecaKit("FaixaControlesPausa", rFaixaPausa))
                DesenharPainelVidroEscuro(rFaixaPausa,
                    new Color(0.18f, 0.85f, 1f));
            GUIStyle stFaixaPausa = new GUIStyle(estiloHeaderTexto);
            stFaixaPausa.fontSize = Mathf.RoundToInt(17f
                * OpcoesOrbit.FatorTexto);
            stFaixaPausa.fontStyle = FontStyle.Bold;
            stFaixaPausa.alignment = TextAnchor.MiddleCenter;
            stFaixaPausa.normal.textColor = new Color(0.75f, 0.97f, 1f);
            AjustarFonteParaCaber(stFaixaPausa,
                "CONTROLES XBOX E TECLADO", rFaixaPausa.width - 90f, 11);
            GUI.Label(rFaixaPausa, IdiomaOrbit.Traduzir("CONTROLES XBOX E TECLADO"),
                stFaixaPausa);

            // Controles REAIS conferidos no codigo (LiderController,
            // GameManager, CameraIsometrica); a foto omitia
            // [Backspace], teclas [4]-[8] e o scroll de trocar card.
            string[,] colEsq = {
                { "Mover Líder", "Analógico Esquerdo / [WASD]" },
                { "Mirar e Atirar", "2º Analógico / Mouse + Botão Esq." },
                { "Voar / Pousar", "[A] / [ESPAÇO] (voando só acerta naves)" },
                { "Tiro Triplo (Poder 1)", "[B] / [R]" },
                { "Especial do Líder (Poder 2)", "[Y] / [T]" },
                { "Atirar Parado (Mira)", "[X] / [J]" },
                { "Zoom da Câmera", "[LT] Aproxima · [RT] Afasta / [Scroll]" },
            };
            string[,] colDir = {
                { "Selecionar Tropas", "[LB] / [Q]" },
                { "Embarcar / Soltar", "[RB] / [F] (até 5 soldados)" },
                { "Escolher Soldado", "[D-Pad ◄/►] / [TAB] ou Scroll" },
                { "Criar Soldado", "[D-Pad ▲] / [Z] ou [4]–[8] (segurar ▲ / [C]: fila AUTO)" },
                { "Repetir / Cancelar", "[R3] Toque/Segurar / [V] / [Backspace]" },
                { "Reciclar Soldado", "[LB] Segurar 2x / [Q] Segurar 2x" },
                { "Ordens (Avançar/Seguir/Def./Patrulha)", "[D-Pad ▼] / [1] [2] [3] [G]" },
                { "Evoluir Base", "[L3] / [E]" },
                { "Sobrevivência (Pronto)", "[View] Inicia onda / [Enter]" },
                { "Pausa / Continuar", "[Start/ESC] pausa · [B/ESC] continua" },
            };
            float yCol = caixaPausa.y + 132f;
            float largCol = (caixaPausa.width - 110f) / 2f;
            float xEsq = caixaPausa.x + 40f;
            float xDir = caixaPausa.x + 70f + largCol;
            float altLinha = Mathf.Clamp(
                (altPausa - 330f) / 10f, 24f, 40f);
            GUIStyle stSecPausa = new GUIStyle(estiloHeaderTexto);
            stSecPausa.fontSize = Mathf.RoundToInt(18f
                * OpcoesOrbit.FatorTexto);
            stSecPausa.fontStyle = FontStyle.Bold;
            stSecPausa.alignment = TextAnchor.MiddleLeft;
            stSecPausa.normal.textColor = new Color(0.65f, 0.95f, 1f);
            GUI.Label(new Rect(xEsq, yCol, largCol, 30f),
                IdiomaOrbit.Traduzir("COMBATE & MOVIMENTAÇÃO"), stSecPausa);
            GUI.Label(new Rect(xDir, yCol, largCol, 30f),
                IdiomaOrbit.Traduzir("GESTÃO DE TROPAS & SISTEMA"), stSecPausa);
            GUI.color = new Color(0.30f, 0.85f, 1f, 0.35f);
            GUI.DrawTexture(new Rect(xEsq, yCol + 32f, largCol, 1.5f),
                texBranca);
            GUI.DrawTexture(new Rect(xDir, yCol + 32f, largCol, 1.5f),
                texBranca);
            GUI.DrawTexture(new Rect(caixaPausa.x
                + caixaPausa.width / 2f, yCol + 6f, 1.5f,
                altLinha * 10f + 30f), texBranca);
            GUI.color = Color.white;

            GUIStyle stRotPausa = new GUIStyle(estiloHeaderTexto);
            stRotPausa.fontSize = Mathf.RoundToInt(15f
                * OpcoesOrbit.FatorTexto);
            stRotPausa.fontStyle = FontStyle.Normal;
            stRotPausa.alignment = TextAnchor.MiddleLeft;
            stRotPausa.normal.textColor = new Color(0.92f, 0.96f, 1f);
            GUIStyle stValPausa = new GUIStyle(stRotPausa);
            stValPausa.normal.textColor = new Color(0.80f, 0.93f, 1f);
            for (int c = 0; c < 2; c++)
            {
                string[,] col = c == 0 ? colEsq : colDir;
                float xCol = c == 0 ? xEsq : xDir;
                for (int i = 0; i < col.GetLength(0); i++)
                {
                    float yL = yCol + 42f + i * altLinha;
                    GUI.Label(new Rect(xCol, yL, largCol * 0.46f,
                        altLinha), IdiomaOrbit.Traduzir(col[i, 0]), stRotPausa);
                    GUIStyle stV = new GUIStyle(stValPausa);
                    stV.wordWrap = false;
                    AjustarFonteParaCaber(stV, col[i, 1],
                        largCol * 0.54f, 10);
                    GUI.Label(new Rect(xCol + largCol * 0.46f, yL,
                        largCol * 0.54f, altLinha), IdiomaOrbit.Traduzir(col[i, 1]), stV);
                }
            }

            float largBtnPausa = Mathf.Min(330f,
                (caixaPausa.width - 140f) / 2f);
            float yBtnPausa = caixaPausa.yMax - 104f;
            Rect btnContinuar = new Rect(caixaPausa.x
                + caixaPausa.width / 2f - largBtnPausa - 14f,
                yBtnPausa, largBtnPausa, 54f);
            if (btnContinuar.Contains(Event.current.mousePosition)
                && MouseMexeu()) focoPausa = 0;
            if (DesenharBotaoPausa(btnContinuar, "BotaoContinuar",
                "CONTINUAR", "A", "[Enter]", focoPausa == 0))
                AlternarPausa();

            Rect btnSair = new Rect(caixaPausa.x
                + caixaPausa.width / 2f + 14f,
                yBtnPausa, largBtnPausa, 54f);
            if (btnSair.Contains(Event.current.mousePosition)
                && MouseMexeu()) focoPausa = 1;
            if (DesenharBotaoPausa(btnSair, "BotaoSairLobby",
                "SAIR PARA O LOBBY", "A", "[Enter]", focoPausa == 1))
            {
                Time.timeScale = 1f;
                jogoPausado = false;
                GameManager.Instance.VoltarAoLobby();
            }

            GUIStyle stRodPausa = new GUIStyle(estiloHeaderTexto);
            stRodPausa.fontSize = Mathf.RoundToInt(13f
                * OpcoesOrbit.FatorTexto);
            stRodPausa.fontStyle = FontStyle.Normal;
            stRodPausa.alignment = TextAnchor.MiddleCenter;
            stRodPausa.normal.textColor = new Color(0.75f, 0.85f, 0.95f);
            GUI.Label(new Rect(caixaPausa.x + 20f,
                caixaPausa.yMax - 42f, caixaPausa.width - 40f, 26f),
                IdiomaOrbit.Traduzir("O jogo salva automaticamente"),
                stRodPausa);
        }
    }

    // Barra de vida de uma fortaleza (topo, estilo referência):
    // azul a sua (enche da direita para a esquerda, rumo ao centro),
    // vermelha a inimiga. Na Sobrevivência (sem central inimiga)
    // quem chama passa fracaoManual/textoManual com o progresso
    // da onda, em vez da faixa vazia de antes.
    private void DesenharBarraFortaleza(Rect area, BaseController baseCentral,
        bool doJogador, float fracaoManual = -1f,
        string textoManual = null)
    {
        float fracao = fracaoManual >= 0f
            ? Mathf.Clamp01(fracaoManual)
            : (baseCentral != null && baseCentral.vidaMaxima > 0f)
                ? Mathf.Clamp01(baseCentral.vidaAtual / baseCentral.vidaMaxima)
                : 0f;
        Color corAnt = GUI.color;
        GUI.color = new Color(0.02f, 0.04f, 0.08f, 0.88f);
        GUI.DrawTexture(area, texBranca);
        float largCheia = (area.width - 4f) * fracao;
        GUI.color = doJogador
            ? new Color(0.15f, 0.55f, 1f, 0.95f)
            : new Color(0.92f, 0.22f, 0.20f, 0.95f);
        float xCheia = doJogador
            ? area.x + area.width - 2f - largCheia
            : area.x + 2f;
        GUI.DrawTexture(new Rect(xCheia, area.y + 2f, largCheia,
            area.height - 4f), texBranca);
        GUI.color = corAnt;
        DesenharBordaRetangulo(area,
            OpcoesOrbit.altoContraste
                ? new Color(1f, 1f, 1f, 0.90f)
                : new Color(0.75f, 0.90f, 1f, 0.55f), 1.5f);
        if (textoManual != null || baseCentral != null)
        {
            GUIStyle stVida = EstiloTextoBatalha(11, Color.white);
            stVida.alignment = TextAnchor.MiddleCenter;
            GUI.Label(area,
                textoManual != null
                    ? IdiomaOrbit.Traduzir(textoManual)
                    : Mathf.CeilToInt(Mathf.Max(0f, baseCentral.vidaAtual)) + "/" +
                      Mathf.CeilToInt(baseCentral.vidaMaxima), stVida);
        }
    }

    // Cartão do comandante num canto superior: retrato (ou sigla),
    // nome, patente/nível e barra de vida da nave.
    private void DesenharCartaoComandante(Rect area, Texture2D retrato,
        string nome, string detalhe, float fracaoVida, bool doJogador,
        Texture2D iconeDetalhe = null)
    {
        DesenharPainelVidroEscuro(area, doJogador
            ? new Color(0.25f, 0.75f, 1f)
            : new Color(1f, 0.40f, 0.35f));
        Rect areaRetrato = new Rect(
            doJogador ? area.x + 6f : area.xMax - 56f,
            area.y + 6f, 50f, 50f);
        if (retrato != null)
        {
            GUI.DrawTexture(areaRetrato, retrato, ScaleMode.ScaleToFit);
        }
        else if (!DesenharIconeKit(areaRetrato, "Icone_Nave"))
        {
            GUIStyle stSigla = EstiloTextoBatalha(18,
                new Color(1f, 0.65f, 0.60f));
            stSigla.alignment = TextAnchor.MiddleCenter;
            GUI.Label(areaRetrato, doJogador ? "★" : "✖", stSigla);
        }
        float textoX = doJogador ? area.x + 62f : area.x + 10f;
        float textoW = area.width - 72f;
        GUIStyle stNome = EstiloTextoBatalha(14, Color.white);
        stNome.alignment = doJogador
            ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
        EncolherFonteParaCaber(stNome, nome, textoW, 9);
        GUI.Label(new Rect(textoX, area.y + 4f, textoW, 20f), IdiomaOrbit.Traduzir(nome), stNome);
        GUIStyle stDetalhe = EstiloTextoBatalha(11,
            new Color(0.75f, 0.90f, 1f), false);
        stDetalhe.alignment = stNome.alignment;
        // Ícone pequeno da patente antes do nome dela (jogador);
        // sem o arquivo, o detalhe já traz o símbolo ★ (fallback).
        float deslocaDetalhe = 0f;
        if (iconeDetalhe != null)
        {
            float tamIconeDetalhe = 17f;
            Color corAntIcone = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(textoX, area.y + 23f,
                tamIconeDetalhe, tamIconeDetalhe), iconeDetalhe,
                ScaleMode.ScaleToFit, true);
            GUI.color = corAntIcone;
            deslocaDetalhe = tamIconeDetalhe + 4f;
        }
        EncolherFonteParaCaber(stDetalhe, detalhe,
            textoW - deslocaDetalhe, 8);
        GUI.Label(new Rect(textoX + deslocaDetalhe, area.y + 23f,
            textoW - deslocaDetalhe, 17f), IdiomaOrbit.Traduzir(detalhe), stDetalhe);
        Rect barraVida = new Rect(textoX, area.y + 43f, textoW, 11f);
        Color corAnt = GUI.color;
        GUI.color = new Color(0.02f, 0.04f, 0.08f, 0.90f);
        GUI.DrawTexture(barraVida, texBranca);
        GUI.color = fracaoVida > 0.30f
            ? new Color(0.25f, 0.90f, 0.45f, 0.95f)
            : new Color(0.95f, 0.30f, 0.25f, 0.95f);
        float largVida = (barraVida.width - 2f) * Mathf.Clamp01(fracaoVida);
        GUI.DrawTexture(new Rect(
            doJogador ? barraVida.x + 1f
                      : barraVida.xMax - 1f - largVida,
            barraVida.y + 1f, largVida, barraVida.height - 2f), texBranca);
        GUI.color = corAnt;
        DesenharBordaRetangulo(barraVida,
            new Color(1f, 1f, 1f, OpcoesOrbit.altoContraste ? 0.85f : 0.40f),
            1f);
    }

    // Fila de construção vertical à esquerda: 5 vagas no total.
    // Prontas primeiro (retrato na cor cheia, ficam até embarcar),
    // depois a que está construindo (retrato cinza/apagado +
    // segundos restantes + barrinha) e as esperando (cinza).
    private void DesenharFilaConstrucao(BaseController baseJog)
    {
        float x = 12f;
        float y = 114f;
        float tam = 56f;
        GUIStyle stFilaTitulo = EstiloTextoBatalha(10,
            new Color(0.75f, 0.92f, 1f, 0.90f));
        GUI.Label(new Rect(x, y - 18f, 150f, 16f),
            IdiomaOrbit.Traduzir(baseJog != null &&
                baseJog.TemFilaAutomatica
                ? "CONSTRUÇÃO · AUTO" : "CONSTRUÇÃO"), stFilaTitulo);
        for (int i = 0; i < 5; i++)
        {
            Rect vaga = new Rect(x, y + i * (tam + 6f), tam, tam);
            DadosTropaCatalogo dados = null;
            bool pronta = false;
            bool construindo = false;
            if (baseJog != null)
            {
                int qtdProntas = baseJog.tropasProntasNaBase.Count;
                if (i < qtdProntas)
                {
                    dados = baseJog.tropasProntasNaBase[i];
                    pronta = dados != null;
                }
                else if (i == qtdProntas && baseJog.construindoTropa)
                {
                    dados = baseJog.tropaEmConstrucao;
                    construindo = dados != null;
                }
                else
                {
                    int idxFila = i - qtdProntas -
                        (baseJog.construindoTropa ? 1 : 0);
                    if (idxFila >= 0 &&
                        idxFila < baseJog.filaEsperaConstrucao.Count)
                        dados = baseJog.filaEsperaConstrucao[idxFila];
                }
            }
            Color corAnt = GUI.color;
            GUI.color = pronta
                ? new Color(0.04f, 0.16f, 0.14f, 0.96f)
                : dados != null
                    ? new Color(0.05f, 0.12f, 0.20f, 0.94f)
                    : new Color(0.03f, 0.06f, 0.10f, 0.55f);
            GUI.DrawTexture(vaga, texBranca);
            GUI.color = corAnt;
            DesenharBordaRetangulo(vaga, pronta
                ? new Color(0.35f, 1f, 0.65f, 0.95f)
                : construindo
                    ? new Color(0.30f, 0.95f, 1f, 0.95f)
                    : new Color(0.30f, 0.70f, 0.90f,
                        dados != null ? 0.60f : 0.25f),
                pronta || construindo ? 2f : 1.2f);
            if (dados == null) continue;
            Texture2D retrato = ObterRetratoTropa(dados.id);
            if (retrato != null)
            {
                // Construindo: clareia aos poucos conforme o tempo
                // passa (pedido 20/12), nao so no fim. Esperando:
                // cinza. Pronta: cor cheia.
                float progressoFila = (construindo &&
                        baseJog.tempoConstrucaoTotal > 0f)
                    ? 1f - Mathf.Clamp01(
                        baseJog.tempoConstrucaoRestante /
                        baseJog.tempoConstrucaoTotal) : 0f;
                if (construindo)
                    GUI.color = Color.Lerp(
                        new Color(0.42f, 0.45f, 0.48f, 0.80f),
                        Color.white, progressoFila);
                else if (!pronta)
                    GUI.color = new Color(0.42f, 0.45f, 0.48f, 0.80f);
                GUI.DrawTexture(new Rect(vaga.x + 4f, vaga.y + 4f,
                    tam - 8f, tam - 22f), retrato, ScaleMode.ScaleToFit);
                GUI.color = corAnt;
                if (!pronta)
                {
                    GUI.color = new Color(0.02f, 0.04f, 0.06f,
                        construindo ? 0.35f * (1f - progressoFila) : 0.35f);
                    GUI.DrawTexture(new Rect(vaga.x + 4f, vaga.y + 4f,
                        tam - 8f, tam - 22f), texBranca);
                    GUI.color = corAnt;
                }
            }
            GUIStyle stVaga = EstiloTextoBatalha(12,
                pronta ? new Color(0.45f, 1f, 0.65f)
                : construindo ? new Color(0.65f, 0.97f, 1f)
                : new Color(0.75f, 0.80f, 0.85f));
            stVaga.alignment = TextAnchor.MiddleCenter;
            string textoVaga = pronta
                ? "PRONTA"
                : construindo
                    ? baseJog.tempoConstrucaoRestante.ToString("0.0",
                        CultureInfo.InvariantCulture) + "s"
                    : dados.nomeCurto;
            EncolherFonteParaCaber(stVaga, textoVaga, tam - 4f, 8);
            GUI.Label(new Rect(vaga.x + 2f, vaga.yMax - 19f, tam - 4f, 17f),
                IdiomaOrbit.Traduzir(textoVaga), stVaga);
            if (construindo && baseJog.tempoConstrucaoTotal > 0f)
            {
                float progresso = 1f - Mathf.Clamp01(
                    baseJog.tempoConstrucaoRestante /
                    baseJog.tempoConstrucaoTotal);
                GUI.color = new Color(0.30f, 0.95f, 1f, 0.95f);
                GUI.DrawTexture(new Rect(vaga.x + 2f, vaga.yMax - 4f,
                    (tam - 4f) * progresso, 3.5f), texBranca);
                GUI.color = corAnt;
            }
            if (pronta)
            {
                GUI.color = new Color(0.35f, 1f, 0.65f, 0.95f);
                GUI.DrawTexture(new Rect(vaga.x + 2f, vaga.yMax - 4f,
                    tam - 4f, 3.5f), texBranca);
                GUI.color = corAnt;
            }
        }
        if (baseJog != null)
        {
            GUIStyle stProntos = EstiloTextoBatalha(11,
                new Color(0.45f, 1f, 0.65f));
            GUI.Label(new Rect(x, y + 5f * (tam + 6f) + 2f, 150f, 18f),
                IdiomaOrbit.Traduzir("Prontos: " + baseJog.tropasProntasNaBase.Count + "/5"),
                stProntos);
        }
    }

    // Tempo da partida acima do minimapa, com barrinha azul/vermelha
    // proporcional à vida das duas fortalezas (como na referência).
    private void DesenharTempoPartida(Rect area,
        BaseController baseJog, BaseController baseIni)
    {
        if (sorteioCronometroPartida !=
            GameManager.Instance.SorteioCarregamento)
        {
            sorteioCronometroPartida =
                GameManager.Instance.SorteioCarregamento;
            inicioCronometroPartida = Time.time;
        }
        float decorrido = Mathf.Max(0f, Time.time - inicioCronometroPartida);
        int minutos = Mathf.FloorToInt(decorrido / 60f);
        int segundos = Mathf.FloorToInt(decorrido % 60f);
        Color corAnt = GUI.color;
        GUI.color = new Color(0.02f, 0.04f, 0.08f, 0.88f);
        GUI.DrawTexture(area, texBranca);
        float fracJog = (baseJog != null && baseJog.vidaMaxima > 0f)
            ? Mathf.Clamp01(baseJog.vidaAtual / baseJog.vidaMaxima) : 0f;
        float fracIni = (baseIni != null && baseIni.vidaMaxima > 0f)
            ? Mathf.Clamp01(baseIni.vidaAtual / baseIni.vidaMaxima) : 0f;
        float soma = fracJog + fracIni;
        float propJog = soma > 0.01f ? fracJog / soma : 0.5f;
        GUI.color = new Color(0.15f, 0.55f, 1f, 0.95f);
        GUI.DrawTexture(new Rect(area.x + 2f, area.yMax - 7f,
            (area.width - 4f) * propJog, 5f), texBranca);
        GUI.color = new Color(0.92f, 0.22f, 0.20f, 0.95f);
        GUI.DrawTexture(new Rect(
            area.x + 2f + (area.width - 4f) * propJog, area.yMax - 7f,
            (area.width - 4f) * (1f - propJog), 5f), texBranca);
        GUI.color = corAnt;
        DesenharBordaRetangulo(area,
            new Color(0.75f, 0.90f, 1f, 0.45f), 1.2f);
        GUIStyle stTempo = EstiloTextoBatalha(14, Color.white);
        stTempo.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(area.x, area.y, area.width, area.height - 7f),
            minutos.ToString("0", CultureInfo.InvariantCulture) + ":" +
            segundos.ToString("00", CultureInfo.InvariantCulture), stTempo);
    }

    // Caixa de poder com imagem: imagem do poder à esquerda e, à
    // direita, nome, tecla e recarga. Sem imagem, caixa de sempre.
    // A imagem vem de Modelos3D/Poderes/ (ver ObterImagemPoder):
    // Poder_<liderId>_1/_2.png por personagem, senão Poder_1/_2.png.
    private void DesenharCaixaPoder(Rect caixa, int liderId, int numeroPoder,
        string titulo, string nomePoder, string cooldown)
    {
        bool pronto = cooldown == "PRONTO";
        titulo = IdiomaOrbit.Traduzir(titulo); // idioma (pronto ja conferido acima)
        nomePoder = IdiomaOrbit.Traduzir(nomePoder).ToUpperInvariant();
        cooldown = IdiomaOrbit.Traduzir(cooldown);
        Texture2D imagem = ObterImagemPoder(liderId, numeroPoder);
        if (imagem == null)
        {
            GUIStyle stCaixaPoder = new GUIStyle(
                pronto ? estiloPoderPronto : estiloPoderRecarga);
            stCaixaPoder.padding = new RectOffset(4, 4, 4, 4);
            stCaixaPoder.clipping = TextClipping.Clip;
            stCaixaPoder.wordWrap = false;
            EncolherFonteParaCaber(stCaixaPoder, titulo, caixa.width - 8f, 9);
            EncolherFonteParaCaber(stCaixaPoder, nomePoder, caixa.width - 8f, 9);
            GUI.Box(caixa, titulo + "\n" + nomePoder + "\n(" + cooldown + ")",
                stCaixaPoder);
            return;
        }

        Color corAnt = GUI.color;
        GUI.color = pronto
            ? new Color(0.08f, 0.20f, 0.12f, 0.96f)
            : new Color(0.05f, 0.09f, 0.15f, 0.94f);
        GUI.DrawTexture(caixa, texBranca);
        GUI.color = Color.white;

        // Caixa estreita (rodapé direito): imagem em cima, textos
        // centrados embaixo. Caixa larga: imagem à esquerda.
        bool estreita = caixa.width < 120f;
        // Em recarga a imagem apaga um pouco, sem sumir.
        if (!pronto) GUI.color = new Color(0.55f, 0.60f, 0.65f, 1f);
        GUI.DrawTexture(estreita
            ? new Rect(caixa.x + (caixa.width - 34f) * 0.5f, caixa.y + 3f, 34f, 34f)
            : new Rect(caixa.x + 6f, caixa.y + 10f, 48f, 48f),
            imagem, ScaleMode.ScaleToFit);
        GUI.color = Color.white;

        float textoX = estreita ? caixa.x + 3f : caixa.x + 58f;
        float textoW = estreita ? caixa.width - 6f : caixa.width - 62f;
        float textoY = estreita ? caixa.y + 36f : caixa.y;

        GUIStyle stTituloPoder = EstiloTextoBatalha(11,
            new Color(0.70f, 0.90f, 1f));
        EncolherFonteParaCaber(stTituloPoder, titulo, textoW, 8);
        if (estreita) stTituloPoder.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(textoX, textoY + (estreita ? 0f : 5f), textoW, 16f),
            titulo, stTituloPoder);

        GUIStyle stNomePoder = EstiloTextoBatalha(13,
            pronto ? Color.green : new Color(0.75f, 0.80f, 0.85f));
        stNomePoder.clipping = TextClipping.Clip;
        EncolherFonteParaCaber(stNomePoder, nomePoder, textoW, 8);
        if (estreita) stNomePoder.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(textoX, textoY + (estreita ? 14f : 24f), textoW, 18f),
            nomePoder, stNomePoder);

        GUIStyle stCdPoder = EstiloTextoBatalha(12,
            pronto ? Color.green : new Color(0.85f, 0.70f, 0.35f));
        EncolherFonteParaCaber(stCdPoder, "(" + cooldown + ")", textoW, 8);
        if (estreita) stCdPoder.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(textoX, textoY + (estreita ? 30f : 45f), textoW, 16f),
            "(" + cooldown + ")", stCdPoder);

        GUI.color = corAnt;
    }

    // Borda + barrinha de recarga dentro da caixa do poder (mesmo layout).
    private void DesenharAcabamentoPoder(Rect caixa, float fracaoCooldown, bool pronto)
    {
        Color corBorda = pronto
            ? new Color(1f, 0.85f, 0.25f, 0.90f)
            : new Color(0.45f, 0.55f, 0.65f, 0.55f);
        DesenharBordaRetangulo(caixa, corBorda, 2f);

        float progresso = 1f - Mathf.Clamp01(fracaoCooldown);
        Rect trilho = new Rect(caixa.x + 10f, caixa.y + caixa.height - 13f,
            caixa.width - 20f, 6f);
        Color corAnt = GUI.color;
        GUI.color = new Color(0.08f, 0.10f, 0.14f, 0.85f);
        GUI.DrawTexture(trilho, texBranca);
        GUI.color = pronto
            ? new Color(0.35f, 1f, 0.45f, 0.95f)
            : new Color(0.30f, 0.75f, 1f, 0.90f);
        GUI.DrawTexture(new Rect(trilho.x, trilho.y,
            trilho.width * progresso, trilho.height), texBranca);
        GUI.color = corAnt;
    }

    // Vinheta vermelha nas bordas: flash ao tomar dano e pulso suave
    // quando a vida do líder está abaixo de 30%.
    private void DesenharFlashDanoBatalha(float w, float h, LiderController lider)
    {
        if (lider == null || lider.estaMorto || texBranca == null) return;

        float alfaFlash = EfeitosOrbit.FlashTelaAlpha * 0.55f;
        float pctVida = lider.vidaMaxima > 0f
            ? Mathf.Clamp01(lider.vidaAtual / lider.vidaMaxima) : 1f;
        float alfaVidaBaixa = 0f;
        if (pctVida < 0.30f)
        {
            float pulso = OpcoesOrbit.reduzirClaroes
                ? 0.55f
                : 0.45f + 0.35f * Mathf.Sin(Time.unscaledTime * 4.5f);
            alfaVidaBaixa = (1f - pctVida / 0.30f) * 0.38f * pulso *
                            (0.40f + 0.60f * OpcoesOrbit.FatorClaroes);
        }

        // Teto baixo de proposito: na foto do Edlu (19/12) a vinheta
        // antiga (46px, alfa ate ~0,47) parecia uma moldura vermelha
        // solida em volta da batalha. Agora e so um aviso fino nas
        // bordas, em degrade, que some sozinho (flash de 0,38s) ou
        // pulsa suave com a vida abaixo de 30%.
        float alfa = Mathf.Min(0.30f, Mathf.Max(alfaFlash, alfaVidaBaixa));
        if (alfa <= 0.01f) return;

        Color corAnt = GUI.color;
        float espessuraTotal = 20f;
        int faixas = 4;
        for (int i = 0; i < faixas; i++)
        {
            float fracao = (float)i / faixas;
            float margem = fracao * espessuraTotal;
            float esp = espessuraTotal / faixas + 1f;
            float a = alfa * (1f - fracao) * 0.85f;
            GUI.color = new Color(0.85f, 0.10f, 0.08f, a);
            GUI.DrawTexture(new Rect(0f, margem, w, esp), texBranca);
            GUI.DrawTexture(new Rect(0f, h - margem - esp, w, esp), texBranca);
            GUI.DrawTexture(new Rect(margem, 0f, esp, h), texBranca);
            GUI.DrawTexture(new Rect(w - margem - esp, 0f, esp, h), texBranca);
        }
        GUI.color = corAnt;
    }

    // ---- Cache do alerta de base / minimapa (item 5: polimento) ----
    // Estilos reusados entre frames: nada de "new GUIStyle" por OnGUI.
    private GUIStyle estiloAlertaCache;
    private GUIStyle estiloSetaAlertaCache;
    private GUIStyle estiloDistanciaAlertaCache;
    private GUIStyle estiloRadarMiniCache;
    // Tropas/inimigo do radar buscados no máximo 4x por segundo.
    // Entrada suave do banner quando um alerta novo aparece.
    private BaseController ultimaBaseAlerta;
    private float alertaBaseDesde = -10f;
    private float ultimoAlertaVistoEm = -10f;

    private GUIStyle ObterEstiloCache(ref GUIStyle cache)
    {
        if (cache == null)
            cache = new GUIStyle(estiloHeaderTexto);
        cache.alignment = TextAnchor.MiddleCenter;
        cache.wordWrap = false;
        return cache;
    }

    // ---- Dicas contextuais (ver campos junto das dicas de
    // carregamento). Tudo aqui e leitura de estado real do jogo:
    // nenhuma regra muda, nenhuma tela/opcao nova.
    private void GarantirDicasContextuaisCarregadas()
    {
        if (dicasContextuaisCarregadas) return;
        dicasContextuaisCarregadas = true;
        ProgressoOrbit.GarantirCarregado();
        // Máscara só com os bits das dicas que existem: valor
        // negativo/com bit estranho de save corrompido fazia a
        // comparação de "tudo aprendido" nunca fechar.
        dicasAprendidasMascara =
            PlayerPrefs.GetInt("Orbit_Dica_Aprendidas", 0) &
            ((1 << QtdDicasContextuais) - 1);
        dicasPartidasBase =
            PlayerPrefs.GetInt("Orbit_Dica_PartidasBase", -1);
        if (dicasPartidasBase > ProgressoOrbit.partidas)
        {
            // Base à frente das partidas (save corrompido): o
            // teto de 3 nunca fecharia. Reancora em agora.
            dicasPartidasBase = ProgressoOrbit.partidas;
            PlayerPrefs.SetInt("Orbit_Dica_PartidasBase",
                dicasPartidasBase);
            PlayerPrefs.Save();
        }
        if (dicasPartidasBase < 0)
        {
            // Primeira vez do sistema neste save: o teto de 3
            // partidas conta daqui (vale p/ jogador novo e p/ quem
            // ja tinha progresso antes das dicas existirem).
            dicasPartidasBase = ProgressoOrbit.partidas;
            PlayerPrefs.SetInt("Orbit_Dica_PartidasBase",
                dicasPartidasBase);
            PlayerPrefs.Save();
        }
    }

    private bool DicasContextuaisAtivas()
    {
        GarantirDicasContextuaisCarregadas();
        if (dicasAprendidasMascara
            >= (1 << QtdDicasContextuais) - 1)
            return false;
        return ProgressoOrbit.partidas - dicasPartidasBase < 3;
    }

    private void MarcarDicaAprendida(int indice)
    {
        if (indice < 0 || indice >= QtdDicasContextuais) return;
        if ((dicasAprendidasMascara & (1 << indice)) != 0) return;
        dicasAprendidasMascara |= 1 << indice;
        PlayerPrefs.SetInt("Orbit_Dica_Aprendidas",
            dicasAprendidasMascara);
        PlayerPrefs.Save();
    }

    private static float DistanciaXZ(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // Fecha a dica atual (aprendeu, contexto sumiu ou estourou o
    // tempo dela nesta partida) e agenda a pausa ate a proxima.
    private void EncerrarDicaAtual(float agora)
    {
        if (dicaAtual < 0) return;
        dicaTempoMostradoNaPartida[dicaAtual] +=
            Mathf.Max(0f, agora - dicaAtualDesde);
        dicaAtual = -1;
        proximaDicaEm = agora + PausaEntreDicas;
    }

    private void DesenharDicasContextuais(float w, float h,
        PerfilManager perfil, LiderController lider,
        BaseController baseCentralJog)
    {
        if (lider == null || GameManager.Instance == null) return;
        GarantirDicasContextuaisCarregadas();

        float agora = Time.time;
        // Partida nova (o GameManager troca o sorteio a cada
        // entrada/saida): zera o tempo mostrado e o relogio local.
        if (sorteioDicasPartida
            != GameManager.Instance.SorteioCarregamento)
        {
            sorteioDicasPartida =
                GameManager.Instance.SorteioCarregamento;
            inicioDicasPartida = agora;
            dicaAtual = -1;
            proximaDicaEm = agora + 2f;
            for (int i = 0; i < QtdDicasContextuais; i++)
                dicaTempoMostradoNaPartida[i] = 0f;
        }

        // Otimizacao Xbox: sai antes das varreduras de bases e
        // tropas abaixo quando nenhuma dica pode aparecer.
        // Dicas inativas e permanente (tudo aprendido ou teto de
        // 3 partidas; partidas so cresce), entao marcar
        // aprendizado depois disso nao mudava nada visivel -- a
        // dica do carregamento tambem e gated por
        // DicasContextuaisAtivas. Na pausa/morte a plaquinha ja
        // nao desenhava (checagem repetida mais abaixo); aqui so
        // evita varrer a cena a cada OnGUI com o jogo parado ou
        // no renascimento. O aprendizado barato (sem varredura)
        // continua sendo marcado nesses casos, como antes; os
        // bits que pedem varredura (posto dominado, base
        // evoluida, tropa viva) sao estados persistentes e sao
        // marcados na primeira passagem ativa seguinte.
        if (!DicasContextuaisAtivas()) return;
        if (jogoPausado || lider.estaMorto)
        {
            int embarcadasPausa = lider.tropasCarregadas != null
                ? lider.tropasCarregadas.Count : 0;
            if (!lider.estaVoando) MarcarDicaAprendida(0);
            if (embarcadasPausa > 0
                || (baseCentralJog != null
                    && (baseCentralJog.construindoTropa
                        || baseCentralJog.filaEsperaConstrucao.Count > 0
                        || baseCentralJog.tropasProntasNaBase.Count > 0)))
                MarcarDicaAprendida(1);
            if (embarcadasPausa > 0) MarcarDicaAprendida(2);
            if (lider.FracaoCooldownPoder1 > 0f
                || lider.FracaoCooldownPoder2 > 0f)
                MarcarDicaAprendida(4);
            if (lider.ObterOrdemAtualTexto() != "AVANÇAR")
                MarcarDicaAprendida(6);
            if (lider.ReciclouAlgumaTropa) MarcarDicaAprendida(7);
            return;
        }

        float decorrido = Mathf.Max(0f, agora - inicioDicasPartida);
        bool sobrevivencia = GameManager.modoSelecionado
            == GameManager.ModoJogo.Sobrevivencia;

        // ---- Estado real p/ contexto e aprendizado ----
        bool temPostoDoJogador = false;
        bool postoAlvoPerto = false;
        bool inimigoPerto = false;
        BaseController baseEvoluivelPerto = null;
        if (GameManager.Instance.todasAsBases != null)
        {
            foreach (BaseController b
                in GameManager.Instance.todasAsBases)
            {
                if (b == null) continue;
                float dist = DistanciaXZ(
                    lider.transform.position, b.transform.position);
                if (b.dono == BaseController.Dono.Jogador)
                {
                    if (!b.ehBaseCentral) temPostoDoJogador = true;
                    if (b.nivelBase < 3 && dist <= 9f
                        && GameManager.Instance.recursosJogador
                            >= BaseController.CustoEvolucao(b.nivelBase)
                        && (baseEvoluivelPerto == null
                            || dist < DistanciaXZ(
                                lider.transform.position,
                                baseEvoluivelPerto.transform.position)))
                        baseEvoluivelPerto = b;
                }
                else
                {
                    if (!b.ehBaseCentral && dist <= 24f)
                        postoAlvoPerto = true;
                    if (b.dono == BaseController.Dono.Inimigo
                        && dist <= 30f)
                        inimigoPerto = true;
                }
            }
        }
        InimigoIA inimigo = RegistroOrbit.Inimigo;
        if (inimigo != null && DistanciaXZ(lider.transform.position,
                inimigo.transform.position) <= 30f)
            inimigoPerto = true;

        int tropasVivasJogador = 0;
        bool tropaPertoParaEmbarcar = false;
        foreach (TropaController tc in RegistroOrbit.Tropas)
        {
            if (tc == null || tc.dono != BaseController.Dono.Jogador
                || tc.ehCreepAutomatico || tc.sendoCarregada)
                continue;
            tropasVivasJogador++;
            if (DistanciaXZ(lider.transform.position,
                    tc.transform.position) <= 14f)
                tropaPertoParaEmbarcar = true;
        }

        bool construindoOuFila = baseCentralJog != null
            && (baseCentralJog.construindoTropa
                || baseCentralJog.filaEsperaConstrucao.Count > 0);
        int prontasNaBase = baseCentralJog != null
            ? baseCentralJog.tropasProntasNaBase.Count : 0;
        int embarcadas = lider.tropasCarregadas != null
            ? lider.tropasCarregadas.Count : 0;
        bool algumaBaseEvoluida = false;
        if (GameManager.Instance.todasAsBases != null)
        {
            foreach (BaseController b
                in GameManager.Instance.todasAsBases)
            {
                if (b != null
                    && b.dono == BaseController.Dono.Jogador
                    && b.nivelBase > 1)
                {
                    algumaBaseEvoluida = true;
                    break;
                }
            }
        }

        // Aprendeu = fez a acao (observado na partida). Vale mesmo
        // se a dica nem chegou a aparecer: quem ja sabe nao e
        // incomodado depois.
        dicaAprendeuBuffer[0] = !lider.estaVoando; // pousou
        dicaAprendeuBuffer[1] = construindoOuFila // criou tropa
            || prontasNaBase > 0 || tropasVivasJogador > 0
            || embarcadas > 0;
        dicaAprendeuBuffer[2] = embarcadas > 0;    // embarcou
        dicaAprendeuBuffer[3] = temPostoDoJogador; // dominou posto
        dicaAprendeuBuffer[4] =                    // usou poder
            lider.FracaoCooldownPoder1 > 0f
            || lider.FracaoCooldownPoder2 > 0f;
        dicaAprendeuBuffer[5] = algumaBaseEvoluida; // evoluiu base
        dicaAprendeuBuffer[6] =                    // mudou ordem
            lider.ObterOrdemAtualTexto() != "AVANÇAR";
        dicaAprendeuBuffer[7] = lider.ReciclouAlgumaTropa;
        for (int i = 0; i < QtdDicasContextuais; i++)
            if (dicaAprendeuBuffer[i]) MarcarDicaAprendida(i);

        if (!DicasContextuaisAtivas() || jogoPausado || lider.estaMorto)
        {
            // Sem desenhar: pausa/morte so escondem; o relogio da
            // dica e Time.time (para na pausa) e a morte e curta.
            return;
        }
        // Toast de conquista ocupa a mesma faixa: ele manda.
        if (!string.IsNullOrEmpty(ProgressoOrbit.toastConquista)
            && Time.unscaledTime < ProgressoOrbit.toastAteQuando)
            return;

        // ---- Contexto de cada dica (prioridade maior vence) ----
        int custoMinimoSlot = int.MaxValue;
        if (perfil != null)
        {
            for (int i = 0; i < 5; i++)
            {
                DadosTropaCatalogo slot = perfil.ObterTropaNoSlot(i);
                if (slot != null)
                    custoMinimoSlot = Mathf.Min(custoMinimoSlot,
                        slot.custoEnergiaPartida);
            }
        }
        int[] prioridade = dicaPrioridadeBuffer;
        System.Array.Clear(prioridade, 0, prioridade.Length);
        // 0 transformar: comeco da partida, ainda voando.
        if (decorrido >= 2f && lider.estaVoando)
            prioridade[0] = 45;
        // 1 criar tropa: tem energia p/ o card mais barato e nada
        // na fila/pronto (senao a dica util e a de embarcar).
        if (decorrido >= 10f && !construindoOuFila
            && prontasNaBase == 0
            && GameManager.Instance.recursosJogador
                >= custoMinimoSlot)
            prioridade[1] = 40;
        // 2 embarcar: soldado pronto na base ou tropa viva perto,
        // com vaga na nave.
        if (embarcadas < LiderController.MAX_TROPAS_CARREGADAS
            && (prontasNaBase > 0
                || (lider.estaVoando && tropaPertoParaEmbarcar)))
            prioridade[2] = 55;
        // 3 dominar: posto alvo perto (urgente) ou lembrete do
        // objetivo depois de um tempo. Sobrevivencia e defender a
        // base das ondas: sem essa dica la.
        if (!sobrevivencia && postoAlvoPerto)
            prioridade[3] = 50;
        else if (!sobrevivencia && decorrido >= 50f)
            prioridade[3] = 20;
        // 4 poderes: inimigo perto (urgente) ou lembrete tardio,
        // com pelo menos um poder pronto.
        bool poderPronto = lider.ObterCooldownPoder1() == "PRONTO"
            || lider.ObterCooldownPoder2() == "PRONTO";
        if (poderPronto && inimigoPerto)
            prioridade[4] = 35;
        else if (poderPronto && decorrido >= 75f)
            prioridade[4] = 15;
        // 5 evoluir: do lado de base propria evoluvivel e com
        // energia p/ pagar (o botao so funciona a ate 6,5 m).
        if (baseEvoluivelPerto != null && decorrido >= 20f)
            prioridade[5] = 60;
        // 6 ordens: ja tem tropas em campo p/ comandar.
        if (decorrido >= 40f && tropasVivasJogador >= 2)
            prioridade[6] = 25;
        // 7 reciclar: ja tem soldado perto ou embarcado p/
        // desmontar (lembrete tardio, prioridade baixa).
        if (decorrido >= 60f
            && (tropaPertoParaEmbarcar || embarcadas > 0))
            prioridade[7] = 18;

        // Dica atual continua enquanto o contexto valer, nao tiver
        // sido aprendida e nao estourar o tempo dela na partida.
        if (dicaAtual >= 0)
        {
            float mostrado = dicaTempoMostradoNaPartida[dicaAtual]
                + (agora - dicaAtualDesde);
            if (prioridade[dicaAtual] <= 0
                || (dicasAprendidasMascara & (1 << dicaAtual)) != 0
                || mostrado >= TempoMaximoDicaPorPartida)
                EncerrarDicaAtual(agora);
        }
        if (dicaAtual < 0)
        {
            if (agora < proximaDicaEm) return;
            int melhor = -1;
            for (int i = 0; i < QtdDicasContextuais; i++)
            {
                if (prioridade[i] <= 0) continue;
                if ((dicasAprendidasMascara & (1 << i)) != 0)
                    continue;
                if (dicaTempoMostradoNaPartida[i]
                    >= TempoMaximoDicaPorPartida)
                    continue;
                if (melhor < 0 || prioridade[i] > prioridade[melhor])
                    melhor = i;
            }
            if (melhor < 0) return;
            dicaAtual = melhor;
            dicaAtualDesde = agora;
        }

        string texto = TextoDicaContextual(dicaAtual,
            baseEvoluivelPerto);
        if (string.IsNullOrEmpty(texto)) return;

        // ---- Plaquinha discreta acima dos cards (padrao unico:
        // vidro escuro, moldura ciano, sem dourado, sem sombra) ----
        float restante = TempoMaximoDicaPorPartida
            - dicaTempoMostradoNaPartida[dicaAtual]
            - (agora - dicaAtualDesde);
        float alpha = OpcoesOrbit.reduzirClaroes
            ? 1f
            : Mathf.Min(
                Mathf.Clamp01((agora - dicaAtualDesde) / 0.3f),
                Mathf.Clamp01(restante / 0.6f));
        float largDica = Mathf.Clamp(w - 470f, 460f, 680f);
        Rect placa = new Rect((w - largDica) / 2f, h - 178f,
            largDica, 42f);
        Color corAnt = GUI.color;
        GUI.color = OpcoesOrbit.altoContraste
            ? new Color(0.02f, 0.05f, 0.09f, 0.98f * alpha)
            : new Color(0.04f, 0.10f, 0.18f, 0.92f * alpha);
        GUI.DrawTexture(placa, texBranca);
        GUI.color = new Color(0.30f, 0.90f, 1f, 0.55f * alpha);
        GUI.DrawTexture(new Rect(placa.x, placa.y, placa.width, 3f),
            texBranca);
        GUI.color = corAnt;
        DesenharBordaRetangulo(placa,
            new Color(0.30f, 0.85f, 1f, 0.65f * alpha), 1.5f);

        GUIStyle estiloDica = EstiloTextoBatalha(14,
            new Color(0.90f, 0.97f, 1f, alpha), false);
        estiloDica.alignment = TextAnchor.MiddleCenter;
        string textoCompleto = IdiomaOrbit.Traduzir("DICA · " + texto);
        EncolherFonteParaCaber(estiloDica, textoCompleto,
            placa.width - 28f, 10);
        GUI.Label(new Rect(placa.x + 14f, placa.y,
                placa.width - 28f, placa.height),
            textoCompleto, estiloDica);
    }

    // Texto curto de cada dica, prompt pelo ultimo dispositivo
    // (mesmo mapeamento da pausa/Como Jogar/carregamento).
    private string TextoDicaContextual(int indice,
        BaseController baseEvoluivelPerto)
    {
        switch (indice)
        {
            case 0:
                return Btn(
                    "[A] pousa: no chão você atira no chão e nos Postos Avançados. [A] de novo voa.",
                    "[ESPAÇO] pousa: no chão você atira no chão e nos Postos Avançados. [ESPAÇO] de novo voa.");
            case 1:
                return Btn(
                    "[D-pad ↑] cria o soldado do card aceso. Ele fica pronto na sua base central.",
                    "[Z] cria o soldado do card aceso (ou clique no card). Ele fica pronto na base central.");
            case 2:
                return Btn(
                    "[RB] embarca um soldado pronto por toque (até 5): voe até a base central. No campo, solta todos.",
                    "[F] embarca um soldado pronto por toque (até 5): voe até a base central. No campo, solta todos.");
            case 3:
                return Btn(
                    "Domine o Posto Avançado: pouse com [A], derrube os guardas, atire até a vida zerar e deixe 2+ infantaria no anel por 4s.",
                    "Domine o Posto Avançado: pouse com [ESPAÇO], derrube os guardas, atire até a vida zerar e deixe 2+ infantaria no anel por 4s.");
            case 4:
                return Btn(
                    "[B] tiro triplo · [Y] poder especial. Guarde o especial para grupos e bases.",
                    "[R] tiro triplo · [T] poder especial. Guarde o especial para grupos e bases.");
            case 5:
                if (baseEvoluivelPerto == null) return "";
                string nomeBase = baseEvoluivelPerto.ehBaseCentral
                    ? "a base central" : "o Posto Avançado";
                int custo = BaseController.CustoEvolucao(
                    baseEvoluivelPerto.nivelBase);
                return Btn(
                    "[L3] evolui " + nomeBase + " por " + custo
                        + " de energia: rende mais e fica mais forte.",
                    "[E] evolui " + nomeBase + " por " + custo
                        + " de energia: rende mais e fica mais forte.");
            case 6:
                return Btn(
                    "[D-pad ↓] muda a ordem das tropas: Avançar, Seguir, Defender ou Patrulhar.",
                    "[1] [2] [3] dão a ordem das tropas e [G] manda patrulhar.");
            case 7:
                return Btn(
                    "Segure [LB] perto de um soldado seu para reciclar: segurar de novo confirma e devolve energia conforme a vida dele.",
                    "Segure [Q] perto de um soldado seu para reciclar: segurar de novo confirma e devolve energia conforme a vida dele.");
            default:
                return "";
        }
    }

    // Plaquinha de confirmacao do reciclar unidade: nome da
    // tropa marcada, energia que volta e o gesto p/ confirmar,
    // com barrinha do tempo que resta (4 s). Mesmo padrao das
    // dicas contextuais (vidro escuro, sem sombra), faixa/borda
    // laranja p/ nao confundir com dica. Prompt pelo ultimo
    // dispositivo; texto por chave no IdiomaOrbit (PT/EN/ES).
    private void DesenharConfirmacaoReciclagem(float w, float h,
        LiderController lider)
    {
        if (lider == null || jogoPausado || lider.estaMorto
            || !lider.ReciclagemAguardandoConfirmacao)
            return;

        float largPlaca = Mathf.Clamp(w - 470f, 460f, 680f);
        Rect placa = new Rect((w - largPlaca) / 2f, h - 178f,
            largPlaca, 42f);
        Color corAnt = GUI.color;
        GUI.color = OpcoesOrbit.altoContraste
            ? new Color(0.02f, 0.05f, 0.09f, 0.98f)
            : new Color(0.04f, 0.10f, 0.18f, 0.95f);
        GUI.DrawTexture(placa, texBranca);
        GUI.color = new Color(1f, 0.62f, 0.25f, 0.85f);
        GUI.DrawTexture(new Rect(placa.x, placa.y, placa.width, 3f),
            texBranca);
        // Tempo p/ confirmar acabando (barra no pe da plaquinha).
        GUI.color = new Color(1f, 0.62f, 0.25f, 0.55f);
        GUI.DrawTexture(new Rect(placa.x, placa.yMax - 3f,
            placa.width
                * lider.FracaoTempoConfirmacaoReciclagem, 3f),
            texBranca);
        GUI.color = corAnt;
        DesenharBordaRetangulo(placa,
            new Color(1f, 0.62f, 0.25f, 0.75f), 1.5f);

        GUIStyle estiloPlaca = EstiloTextoBatalha(14,
            new Color(0.95f, 0.98f, 1f, 1f), true);
        estiloPlaca.alignment = TextAnchor.MiddleCenter;
        string texto = IdiomaOrbit.Formatar(
            ultimoFoiControle
                ? "reciclar.confirmarControle"
                : "reciclar.confirmarPc",
            IdiomaOrbit.Traduzir(
                lider.NomeTropaMarcadaReciclar),
            lider.ValorReciclagemMarcada);
        EncolherFonteParaCaber(estiloPlaca, texto,
            placa.width - 28f, 10);
        GUI.Label(new Rect(placa.x + 14f, placa.y,
                placa.width - 28f, placa.height),
            texto, estiloPlaca);
    }

    // Plaquinha do limite de manutencao (upkeep): aparece por
    // ~2,8 s quando uma encomenda MANUAL e recusada pelo teto
    // (card, [D-pad cima]/[Z] ou [R3]/[V] repetir; a fila
    // automatica espera calada e nao registra aviso). Mesmo
    // padrao das dicas/reciclar (vidro escuro, sem sombra),
    // faixa ambar/vermelha p/ ler como limite, nao como dica.
    // Na Sobrevivencia o texto nao promete posto (la o teto
    // so sobe com Gerador solto).
    private void DesenharAvisoLimiteManutencao(float w, float h)
    {
        if (GameManager.Instance == null || jogoPausado ||
            Time.unscaledTime >=
                GameManager.Instance.avisoManutencaoAteQuando)
            return;

        float largPlaca = Mathf.Clamp(w - 470f, 460f, 680f);
        Rect placa = new Rect((w - largPlaca) / 2f, h - 178f,
            largPlaca, 42f);
        Color corAnt = GUI.color;
        GUI.color = OpcoesOrbit.altoContraste
            ? new Color(0.02f, 0.05f, 0.09f, 0.98f)
            : new Color(0.04f, 0.10f, 0.18f, 0.95f);
        GUI.DrawTexture(placa, texBranca);
        GUI.color = new Color(1f, 0.45f, 0.30f, 0.90f);
        GUI.DrawTexture(new Rect(placa.x, placa.y, placa.width, 3f),
            texBranca);
        GUI.color = corAnt;
        DesenharBordaRetangulo(placa,
            new Color(1f, 0.55f, 0.30f, 0.80f), 1.5f);

        GUIStyle estiloPlaca = EstiloTextoBatalha(14,
            new Color(0.95f, 0.98f, 1f, 1f), true);
        estiloPlaca.alignment = TextAnchor.MiddleCenter;
        string texto = IdiomaOrbit.Formatar(
            GameManager.modoSelecionado ==
                GameManager.ModoJogo.Sobrevivencia
                ? "manutencao.limiteSobrevivencia"
                : "manutencao.limite",
            GameManager.Instance.avisoManutencaoUsadas,
            GameManager.Instance.avisoManutencaoTeto);
        EncolherFonteParaCaber(estiloPlaca, texto,
            placa.width - 28f, 10);
        GUI.Label(new Rect(placa.x + 14f, placa.y,
                placa.width - 28f, placa.height),
            texto, estiloPlaca);
    }

    // Plaquinha da captura por infantaria: neutralizou /
    // dominou / perdeu / recuperou (BaseController registra
    // no GameManager). Mesmo padrao das dicas/manutencao
    // (vidro escuro, sem sombra), faixa ciano no ganho e
    // vermelha na perda; texto por chave PT/EN/ES.
    private void DesenharAvisoCaptura(float w, float h)
    {
        if (GameManager.Instance == null || jogoPausado ||
            Time.unscaledTime >=
                GameManager.Instance.avisoCapturaAteQuando ||
            string.IsNullOrEmpty(
                GameManager.Instance.avisoCapturaChave))
            return;

        float largPlaca = Mathf.Clamp(w - 470f, 460f, 680f);
        Rect placa = new Rect((w - largPlaca) / 2f, h - 178f,
            largPlaca, 42f);
        bool positivo = GameManager.Instance.avisoCapturaPositivo;
        Color corAnt = GUI.color;
        GUI.color = OpcoesOrbit.altoContraste
            ? new Color(0.02f, 0.05f, 0.09f, 0.98f)
            : new Color(0.04f, 0.10f, 0.18f, 0.95f);
        GUI.DrawTexture(placa, texBranca);
        GUI.color = positivo
            ? new Color(0.30f, 0.90f, 1f, 0.90f)
            : new Color(1f, 0.35f, 0.28f, 0.90f);
        GUI.DrawTexture(new Rect(placa.x, placa.y, placa.width, 3f),
            texBranca);
        GUI.color = corAnt;
        DesenharBordaRetangulo(placa,
            positivo
                ? new Color(0.30f, 0.85f, 1f, 0.80f)
                : new Color(1f, 0.40f, 0.32f, 0.80f), 1.5f);

        GUIStyle estiloPlaca = EstiloTextoBatalha(14,
            new Color(0.95f, 0.98f, 1f, 1f), true);
        estiloPlaca.alignment = TextAnchor.MiddleCenter;
        string texto = IdiomaOrbit.T(
            GameManager.Instance.avisoCapturaChave);
        EncolherFonteParaCaber(estiloPlaca, texto,
            placa.width - 28f, 10);
        GUI.Label(new Rect(placa.x + 14f, placa.y,
                placa.width - 28f, placa.height),
            texto, estiloPlaca);
    }

    // Barra de captura sobre cada posto neutralizado na
    // tela: infantaria no anel (x/2), progresso %, contestado
    // ou se recuperando. Cor do lado capturando (ou do lado
    // com mais infantaria); sem ninguem, ambar neutro. O
    // dono (e a cor no minimapa) so muda ao completar.
    private void DesenharProgressoCapturaPostos(float w, float h)
    {
        if (GameManager.Instance == null || jogoPausado ||
            GameManager.Instance.todasAsBases == null)
            return;
        Camera cam = Camera.main;
        if (cam == null) return;

        foreach (BaseController b in
            GameManager.Instance.todasAsBases)
        {
            if (b == null || !b.postoNeutralizado ||
                !b.gameObject.activeInHierarchy)
                continue;
            Vector3 tela = cam.WorldToViewportPoint(
                b.transform.position + Vector3.up * 5.4f);
            if (tela.z < 0f || tela.x < 0.03f || tela.x > 0.97f ||
                tela.y < 0.05f || tela.y > 0.95f)
                continue;

            float larg = 140f;
            float cx = Mathf.Clamp(tela.x * w,
                larg / 2f + 6f, w - larg / 2f - 6f);
            float cy = Mathf.Clamp((1f - tela.y) * h,
                46f, h - 46f);
            Rect placa = new Rect(cx - larg / 2f, cy - 16f,
                larg, 32f);

            BaseController.Dono corLado = b.ladoCapturando;
            if (corLado == BaseController.Dono.Neutro)
            {
                if (b.infantariaJogadorNoRaioCaptura >
                        b.infantariaInimigoNoRaioCaptura)
                    corLado = BaseController.Dono.Jogador;
                else if (b.infantariaInimigoNoRaioCaptura >
                        b.infantariaJogadorNoRaioCaptura)
                    corLado = BaseController.Dono.Inimigo;
            }
            Color cor = BaseController.CorFaccao(corLado);

            Color corAnt = GUI.color;
            GUI.color = OpcoesOrbit.altoContraste
                ? new Color(0.02f, 0.05f, 0.09f, 0.98f)
                : new Color(0.04f, 0.10f, 0.18f, 0.92f);
            GUI.DrawTexture(placa, texBranca);
            GUI.color = corAnt;
            DesenharBordaRetangulo(placa,
                new Color(cor.r, cor.g, cor.b, 0.90f), 1.5f);

            string texto;
            if (b.capturaContestada)
                texto = IdiomaOrbit.T("captura.contestado");
            else if (b.postoRecuperando)
                texto = IdiomaOrbit.T("captura.recuperando");
            else
            {
                int maior = Mathf.Max(
                    b.infantariaJogadorNoRaioCaptura,
                    b.infantariaInimigoNoRaioCaptura);
                texto = IdiomaOrbit.Formatar("captura.barra",
                    Mathf.Min(maior,
                        BaseController.InfantariaMinimaCaptura),
                    Mathf.RoundToInt(
                        Mathf.Clamp01(b.progressoCaptura) * 100f));
            }
            GUIStyle estilo = EstiloTextoBatalha(12,
                new Color(0.95f, 0.98f, 1f, 1f), true);
            estilo.alignment = TextAnchor.MiddleCenter;
            EncolherFonteParaCaber(estilo, texto,
                placa.width - 16f, 9);
            GUI.Label(new Rect(placa.x + 8f, placa.y,
                    placa.width - 16f, 20f),
                texto, estilo);

            // Trilho + progresso na cor do lado.
            Rect trilho = new Rect(placa.x + 8f, placa.yMax - 9f,
                placa.width - 16f, 5f);
            GUI.color = new Color(0.03f, 0.05f, 0.08f, 0.90f);
            GUI.DrawTexture(trilho, texBranca);
            GUI.color = cor;
            GUI.DrawTexture(new Rect(trilho.x, trilho.y,
                trilho.width *
                    Mathf.Clamp01(b.progressoCaptura),
                trilho.height), texBranca);
            GUI.color = corAnt;
        }
    }

    private void DesenharAlertasBatalha(float w, float h, LiderController lider)
    {
        // Contagem de renascimento (5 segundos, bem visível no centro)
        if (lider.estaMorto)
        {
            Color corAnt = GUI.color;
            GUI.color = new Color(0.25f, 0.02f, 0.02f, OpcoesOrbit.reduzirClaroes ? 0.35f : 0.55f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), texBranca);
            GUI.color = corAnt;

            GUIStyle estiloMorte = new GUIStyle(estiloPainelTransparente);
            estiloMorte.fontSize = Mathf.RoundToInt(34f * OpcoesOrbit.FatorTexto);
            estiloMorte.normal.textColor = new Color(1f, 0.45f, 0.40f);
            DesenharLabelCaber(new Rect(0f, h * 0.34f, w, 48f), IdiomaOrbit.Traduzir("VOCÊ CAIU!"), estiloMorte);

            GUIStyle estiloContagem = new GUIStyle(estiloPainelTransparente);
            estiloContagem.fontSize = Mathf.RoundToInt(96f * OpcoesOrbit.FatorTexto);
            estiloContagem.normal.textColor = Color.white;
            DesenharLabelCaber(new Rect(0f, h * 0.34f + 46f, w, 120f),
                lider.SegundosParaRenascer.ToString(), estiloContagem);

            GUIStyle estiloRenascendo = new GUIStyle(estiloHeaderTexto);
            estiloRenascendo.fontSize = Mathf.RoundToInt(18f * OpcoesOrbit.FatorTexto);
            DesenharLabelCaber(new Rect(0f, h * 0.34f + 168f, w, 32f),
                IdiomaOrbit.Traduzir("Renascendo na sua base central..."), estiloRenascendo);

            // Renascimento pago (24/12): preco ao vivo logo abaixo
            // da contagem, prompt pelo ultimo dispositivo (mesmo
            // [A]/[Espaco] de pousar, livre enquanto morto). Ciano
            // = da p/ pagar; vermelho + aviso = falta energia (o
            // toque so toca o negado, a contagem segue gratis).
            bool podePagar = lider.PodePagarAcelerarRenascimento;
            GUIStyle estiloAcelerar = new GUIStyle(estiloHeaderTexto);
            estiloAcelerar.fontSize =
                Mathf.RoundToInt(20f * OpcoesOrbit.FatorTexto);
            estiloAcelerar.normal.textColor = podePagar
                ? new Color(0.45f, 0.95f, 1f)
                : new Color(1f, 0.55f, 0.45f);
            string textoAcelerar = IdiomaOrbit.Formatar(
                ultimoFoiControle
                    ? "hud.acelerarRenascimentoControle"
                    : "hud.acelerarRenascimentoPc",
                lider.CustoAcelerarRenascimento);
            if (!podePagar)
                textoAcelerar += IdiomaOrbit.T("hud.acelerarSemEnergia");
            DesenharLabelCaber(new Rect(0f, h * 0.34f + 202f, w, 34f),
                textoAcelerar, estiloAcelerar);
        }

        // Alerta de base sob ataque: banner com distância e vida da base,
        // seta na borda (com distância) se ela estiver fora da vista ou
        // marcador em anel sobre ela se já estiver na tela.
        BaseController baseEmPerigo = GameManager.Instance.BaseSobAtaqueAtual;
        if (baseEmPerigo != null && !lider.estaMorto)
        {
            bool reduzir = OpcoesOrbit.reduzirClaroes;
            float agora = Time.unscaledTime;
            if (baseEmPerigo != ultimaBaseAlerta || agora - ultimoAlertaVistoEm > 0.6f)
            {
                ultimaBaseAlerta = baseEmPerigo;
                alertaBaseDesde = agora;
            }
            ultimoAlertaVistoEm = agora;

            // Entrada suave (desliza e aparece); sem animação se reduzir clarões.
            float entrada = reduzir
                ? 1f
                : Mathf.Clamp01((agora - alertaBaseDesde) / 0.25f);
            float entradaSuave = 1f - (1f - entrada) * (1f - entrada);
            float pulso = reduzir
                ? 0.92f
                : 0.65f + 0.35f * Mathf.Sin(agora * 9f);

            float distancia = Vector2.Distance(
                new Vector2(lider.transform.position.x, lider.transform.position.z),
                new Vector2(baseEmPerigo.transform.position.x, baseEmPerigo.transform.position.z));
            string textoDistancia = Mathf.RoundToInt(distancia) + "m";
            float pctVidaBase = baseEmPerigo.vidaMaxima > 0f
                ? Mathf.Clamp01(baseEmPerigo.vidaAtual / baseEmPerigo.vidaMaxima)
                : 1f;

            string nomeBase = baseEmPerigo.ehBaseCentral ? "BASE CENTRAL" : "POSTO AVANÇADO";
            // Compacto no canto direito (abaixo do cartão inimigo e da
            // pausa), semitransparente: não tapa o centro do combate.
            Rect banner = new Rect(w - 352f,
                114f - (1f - entradaSuave) * 10f, 340f, 32f);
            Color corAnt = GUI.color;

            // Fundo em degradê + faixas laterais pulsantes.
            GUI.color = new Color(0.30f, 0.04f, 0.04f, 0.62f * entradaSuave);
            GUI.DrawTexture(banner, texBranca);
            GUI.color = new Color(0.55f, 0.10f, 0.08f, 0.35f * entradaSuave);
            GUI.DrawTexture(new Rect(banner.x, banner.y, banner.width, banner.height * 0.5f), texBranca);
            GUI.color = new Color(1f, 0.25f, 0.20f, pulso * entradaSuave);
            GUI.DrawTexture(new Rect(banner.x, banner.y, 6f, banner.height), texBranca);
            GUI.DrawTexture(new Rect(banner.xMax - 6f, banner.y, 6f, banner.height), texBranca);
            GUI.color = corAnt;
            DesenharBordaRetangulo(banner,
                new Color(1f, 0.30f, 0.25f, pulso * entradaSuave), 2f);
            DesenharBordaRetangulo(
                new Rect(banner.x + 3f, banner.y + 3f, banner.width - 6f, banner.height - 6f),
                new Color(1f, 0.55f, 0.45f, 0.35f * entradaSuave), 1f);

            // Cantoneiras claras nos 4 cantos do banner.
            GUI.color = new Color(1f, 0.80f, 0.65f, pulso * entradaSuave);
            GUI.DrawTexture(new Rect(banner.x, banner.y, 16f, 3f), texBranca);
            GUI.DrawTexture(new Rect(banner.x, banner.y, 3f, 12f), texBranca);
            GUI.DrawTexture(new Rect(banner.xMax - 16f, banner.y, 16f, 3f), texBranca);
            GUI.DrawTexture(new Rect(banner.xMax - 3f, banner.y, 3f, 12f), texBranca);
            GUI.DrawTexture(new Rect(banner.x, banner.yMax - 3f, 16f, 3f), texBranca);
            GUI.DrawTexture(new Rect(banner.x, banner.yMax - 12f, 3f, 12f), texBranca);
            GUI.DrawTexture(new Rect(banner.xMax - 16f, banner.yMax - 3f, 16f, 3f), texBranca);
            GUI.DrawTexture(new Rect(banner.xMax - 3f, banner.yMax - 12f, 3f, 12f), texBranca);
            GUI.color = corAnt;

            // Texto principal, uma escrita so (area menor: direita e da distancia).
            GUIStyle estiloAlerta = ObterEstiloCache(ref estiloAlertaCache);
            estiloAlerta.fontSize = Mathf.RoundToInt(14f * OpcoesOrbit.FatorTexto);
            Rect areaTexto = new Rect(banner.x + 8f, banner.y + 1f,
                banner.width - 16f, banner.height - 8f);
            estiloAlerta.normal.textColor = new Color(1f, 0.42f, 0.36f, pulso * entradaSuave);
            DesenharLabelCaber(areaTexto, IdiomaOrbit.Traduzir("⚠ " + nomeBase + " SOB ATAQUE · " + textoDistancia), estiloAlerta);


            // Barrinha de vida da base no rodapé do próprio banner.
            Rect trilhoVida = new Rect(banner.x + 10f, banner.yMax - 6f,
                banner.width - 20f, 3.5f);
            GUI.color = new Color(0.05f, 0.02f, 0.02f, 0.85f * entradaSuave);
            GUI.DrawTexture(trilhoVida, texBranca);
            Color corVidaBase = Color.Lerp(
                new Color(1f, 0.20f, 0.15f), new Color(0.35f, 1f, 0.45f), pctVidaBase);
            corVidaBase.a = entradaSuave;
            GUI.color = corVidaBase;
            GUI.DrawTexture(new Rect(trilhoVida.x, trilhoVida.y,
                trilhoVida.width * pctVidaBase, trilhoVida.height), texBranca);
            GUI.color = corAnt;

            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 tela = cam.WorldToViewportPoint(baseEmPerigo.transform.position);
                bool foraDaVista = tela.z < 0f || tela.x < 0.04f || tela.x > 0.96f || tela.y < 0.06f || tela.y > 0.94f;
                if (foraDaVista)
                {
                    Vector2 centro = new Vector2(w / 2f, h / 2f);
                    Vector2 direcao = new Vector2(tela.x - 0.5f, -(tela.y - 0.5f));
                    if (tela.z < 0f) direcao = -direcao;
                    if (direcao.sqrMagnitude < 0.0001f) direcao = Vector2.right;
                    direcao.Normalize();

                    Vector2 posSeta = centro + new Vector2(
                        direcao.x * (w / 2f - 56f),
                        direcao.y * (h / 2f - 56f));
                    // Não cobre o banner nem o minimapa (canto superior direito).
                    posSeta.x = Mathf.Clamp(posSeta.x, 52f, w - 52f);
                    posSeta.y = Mathf.Clamp(posSeta.y, 140f, h - 64f);
                    if (posSeta.x > w - 310f && posSeta.y < 224f)
                        posSeta.x = w - 310f;
                    string seta = Mathf.Abs(direcao.x) > Mathf.Abs(direcao.y)
                        ? (direcao.x > 0f ? "►" : "◄")
                        : (direcao.y > 0f ? "▼" : "▲");

                    // Brilho + pílula atrás da seta e da distância.
                    if (texBrilhoCircular != null)
                    {
                        GUI.color = new Color(1f, 0.25f, 0.20f,
                            (reduzir ? 0.18f : 0.35f * pulso) * entradaSuave);
                        GUI.DrawTexture(new Rect(posSeta.x - 55f, posSeta.y - 55f, 110f, 110f),
                            texBrilhoCircular);
                        GUI.color = corAnt;
                    }
                    Rect pilulaSeta = new Rect(posSeta.x - 42f, posSeta.y - 42f, 84f, 80f);
                    GUI.color = new Color(0.28f, 0.04f, 0.04f, 0.82f * entradaSuave);
                    GUI.DrawTexture(pilulaSeta, texBranca);
                    GUI.color = corAnt;
                    DesenharBordaRetangulo(pilulaSeta,
                        new Color(1f, 0.30f, 0.25f, pulso * entradaSuave), 2f);

                    GUIStyle estiloSeta = ObterEstiloCache(ref estiloSetaAlertaCache);
                    estiloSeta.fontSize = FonteTexto(reduzir
                        ? 44f
                        : 42f + 4f * Mathf.Sin(agora * 9f));
                    estiloSeta.normal.textColor = new Color(1f, 0.32f, 0.27f, pulso * entradaSuave);
                    DesenharLabelCaber(new Rect(posSeta.x - 32f, posSeta.y - 42f, 64f, 52f), seta, estiloSeta);

                    GUIStyle estiloDistancia = ObterEstiloCache(ref estiloDistanciaAlertaCache);
                    estiloDistancia.fontSize = Mathf.RoundToInt(16f * OpcoesOrbit.FatorTexto);
                    estiloDistancia.normal.textColor = new Color(1f, 0.95f, 0.90f, entradaSuave);
                    DesenharLabelCaber(new Rect(posSeta.x - 42f, posSeta.y + 8f, 84f, 26f),
                        textoDistancia, estiloDistancia);
                }
                else
                {
                    // Base já na tela: anel pulsante sobre ela + aviso e distância.
                    Vector2 posBase = new Vector2(tela.x * w, (1f - tela.y) * h);
                    float tamAnel = reduzir
                        ? 60f
                        : 56f + 8f * Mathf.Sin(agora * 9f);
                    DesenharBordaRetangulo(
                        new Rect(posBase.x - tamAnel / 2f, posBase.y - tamAnel / 2f,
                                 tamAnel, tamAnel),
                        new Color(1f, 0.28f, 0.22f, pulso * entradaSuave), 2.5f);
                    float tamAnelInterno = tamAnel - 12f;
                    DesenharBordaRetangulo(
                        new Rect(posBase.x - tamAnelInterno / 2f, posBase.y - tamAnelInterno / 2f,
                                 tamAnelInterno, tamAnelInterno),
                        new Color(1f, 0.60f, 0.50f, 0.40f * entradaSuave), 1.5f);

                    GUIStyle estiloSeta = ObterEstiloCache(ref estiloSetaAlertaCache);
                    estiloSeta.fontSize = FonteTexto(22f);
                    estiloSeta.normal.textColor = new Color(1f, 0.38f, 0.32f, pulso * entradaSuave);
                    DesenharLabelCaber(new Rect(posBase.x - 20f,
                        Mathf.Max(100f, posBase.y - tamAnel / 2f - 28f), 40f, 26f),
                        "⚠", estiloSeta);

                    Rect pilulaDistanciaBase = new Rect(
                        posBase.x - 34f,
                        Mathf.Min(posBase.y + tamAnel / 2f + 4f, h - 28f), 68f, 22f);
                    GUI.color = new Color(0.28f, 0.04f, 0.04f, 0.82f * entradaSuave);
                    GUI.DrawTexture(pilulaDistanciaBase, texBranca);
                    GUI.color = corAnt;
                    DesenharBordaRetangulo(pilulaDistanciaBase,
                        new Color(1f, 0.30f, 0.25f, 0.80f * entradaSuave), 1.5f);
                    GUIStyle estiloDistancia = ObterEstiloCache(ref estiloDistanciaAlertaCache);
                    estiloDistancia.fontSize = Mathf.RoundToInt(14f * OpcoesOrbit.FatorTexto);
                    estiloDistancia.normal.textColor = new Color(1f, 0.95f, 0.90f, entradaSuave);
                    DesenharLabelCaber(pilulaDistanciaBase, textoDistancia, estiloDistancia);
                }
            }
        }

        DesenharToastConquista(w, h, h - 158f);
    }

    // Aviso discreto de conquista desbloqueada / nova patente:
    // pílula de vidro escuro com moldura ciano (padrão visual,
    // sem dourado permanente e sem sombra de texto), uma por
    // vez pela fila do ProgressoOrbit. Vale no menu, no fim de
    // partida e na batalha — nenhuma tela nova.
    private void DesenharToastConquista(float w, float h, float y)
    {
        ProgressoOrbit.AvancarToastSeExpirou();
        if (string.IsNullOrEmpty(ProgressoOrbit.toastConquista) ||
            Time.unscaledTime >= ProgressoOrbit.toastAteQuando)
            return;

        float largToast = Mathf.Min(620f, w - 32f);
        Rect toast = new Rect((w - largToast) / 2f,
            Mathf.Min(y, h - 48f), largToast, 40f);
        Color corAnt = GUI.color;
        GUI.color = new Color(0.03f, 0.10f, 0.16f, 0.92f);
        GUI.DrawTexture(toast, texBranca);
        GUI.color = corAnt;
        DesenharBordaRetangulo(toast,
            new Color(0.30f, 0.90f, 1f, 0.95f), 2f);

        GUIStyle estiloToast = CriarEstiloLobby(estiloHeaderTexto);
        estiloToast.fontSize =
            Mathf.RoundToInt(16f * OpcoesOrbit.FatorTexto);
        estiloToast.alignment = TextAnchor.MiddleCenter;
        estiloToast.normal.textColor = new Color(0.85f, 0.97f, 1f);
        string textoToast = "★ " + ProgressoOrbit.toastConquista + " ★";
        AjustarFonteParaCaber(estiloToast, textoToast,
            largToast - 24f, 11);
        DesenharLabelCaber(toast, IdiomaOrbit.Traduzir(textoToast), estiloToast);
    }

    private void DesenharMinimapa(float mapX, float mapY, float mapW, float mapH, LiderController lider)
    {
        Rect areaMapa = new Rect(mapX, mapY, mapW, mapH);
        bool contraste = OpcoesOrbit.altoContraste;
        bool reduzir = OpcoesOrbit.reduzirClaroes;
        Color corAntMapa = GUI.color;

        // Fundo em degradê escuro + grade sutil de radar.
        GUI.color = contraste
            ? new Color(0.02f, 0.03f, 0.05f, 0.96f)
            : new Color(0.05f, 0.10f, 0.14f, 0.90f);
        GUI.DrawTexture(areaMapa, texBranca);
        GUI.color = new Color(0.10f, 0.20f, 0.26f, contraste ? 0.35f : 0.55f);
        GUI.DrawTexture(new Rect(mapX, mapY, mapW, mapH * 0.45f), texBranca);

        // Grade suave, com a cruz central um pouco mais forte.
        float alturaUtil = mapH - 20f;
        for (int i = 1; i < 4; i++)
        {
            float alfaGrade = (i == 2)
                ? (contraste ? 0.42f : 0.30f)
                : (contraste ? 0.24f : 0.13f);
            GUI.color = new Color(0.35f, 0.75f, 0.85f, alfaGrade);
            GUI.DrawTexture(new Rect(mapX + mapW * i / 4f, mapY + 4f, 1f, alturaUtil - 4f), texBranca);
            GUI.DrawTexture(new Rect(mapX + 4f, mapY + alturaUtil * i / 4f, mapW - 8f, 1f), texBranca);
        }

        // Anéis de alcance pontilhados a partir do centro do radar.
        Vector2 centroRadar = new Vector2(mapX + mapW * 0.5f, mapY + alturaUtil * 0.5f);
        float raioRadar = alturaUtil * 0.5f - 5f;
        Color corAnel = new Color(0.35f, 0.85f, 0.95f, contraste ? 0.34f : 0.20f);
        DesenharAnelRadar(centroRadar, raioRadar * 0.52f, corAnel, 2f, 32);
        DesenharAnelRadar(centroRadar, raioRadar, corAnel, 2f, 48);

        // Varredura girando discreta, pontilhada como os anéis (sem
        // mexer na matriz do GUI, que já vem escalada). Parada com
        // "reduzir clarões".
        if (!reduzir)
        {
            float anguloVarredura = Time.unscaledTime * 42f;
            // Na Baixa, metade dos pontos por rastro (mesma linha
            // e mesmo ponto final, so mais espacados), igual aos
            // aneis do radar em DesenharAnelRadar.
            int passosVarredura =
                OpcoesOrbit.qualidadeGrafica <= 0 ? 5 : 10;
            for (int rastro = 3; rastro >= 0; rastro--)
            {
                float angRad = (anguloVarredura - rastro * 14f) * Mathf.Deg2Rad;
                float alfaVarredura = rastro == 0 ? 0.42f : 0.22f / rastro;
                GUI.color = new Color(0.40f, 0.95f, 1f, alfaVarredura);
                for (int passo = 1; passo <= passosVarredura; passo++)
                {
                    float fracao = passo / (float)passosVarredura;
                    float px = centroRadar.x + Mathf.Cos(angRad) * raioRadar * fracao;
                    float py = centroRadar.y + Mathf.Sin(angRad) * raioRadar * fracao;
                    float tamPonto = 1.8f + 1.6f * fracao;
                    GUI.DrawTexture(new Rect(px - tamPonto / 2f, py - tamPonto / 2f,
                        tamPonto, tamPonto), texBranca);
                }
            }
            GUI.color = corAntMapa;
        }

        // Borda dupla: dourada por fora, ciano por dentro.
        DesenharBordaRetangulo(areaMapa,
            contraste ? new Color(1f, 0.95f, 0.40f, 0.95f)
                      : new Color(1f, 0.85f, 0.25f, 0.65f), 2f);
        DesenharBordaRetangulo(
            new Rect(mapX + 3f, mapY + 3f, mapW - 6f, mapH - 6f),
            new Color(0.30f, 0.85f, 1f, contraste ? 0.75f : 0.40f), 1f);

        // Norte do mapa no topo do radar.
        GUIStyle estiloMini = ObterEstiloCache(ref estiloRadarMiniCache);
        estiloMini.fontSize = FonteTexto(10f);
        estiloMini.normal.textColor = new Color(0.75f, 0.95f, 1f, 0.75f);
        DesenharLabelCaber(new Rect(centroRadar.x - 8f, mapY + 3f, 16f, 14f), "N", estiloMini);

        Vector2 mundo = GameManager.Instance.tamanhoMundoMapa;

        if (GameManager.Instance.todasAsBases != null)
        {
            foreach (BaseController b in GameManager.Instance.todasAsBases)
            {
                if (b == null || !b.gameObject.activeInHierarchy) continue;
                Vector2 p = MundoParaMinimapa(b.transform.position, mapX, mapY, mapW, mapH, mundo);

                float tamBase = b.ehBaseCentral ? 11f : 8f;
                Color corBase;
                if (b.dono == BaseController.Dono.Jogador)
                    corBase = new Color(0.2f, 0.65f, 1f, 1f);
                else if (b.dono == BaseController.Dono.Inimigo)
                {
                    float pulso = (GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia && !reduzir)
                        ? (0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 7f))
                        : 1f;
                    corBase = new Color(1f, 0.15f, 0.15f, pulso);
                    tamBase = (GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia) ? 12f : tamBase;
                }
                else
                    corBase = Color.yellow;

                // Anel circular na cor do dono + ponto com borda escura.
                // Base central ganha um segundo anel por fora.
                DesenharAnelRadar(p, tamBase * 0.95f,
                    new Color(corBase.r, corBase.g, corBase.b, 0.65f), 2.2f, 14);
                if (b.ehBaseCentral)
                {
                    DesenharAnelRadar(p, tamBase * 0.95f + 3.5f,
                        new Color(corBase.r, corBase.g, corBase.b, 0.40f), 2f, 18);
                }
                DesenharPontoMinimapa(p, tamBase, corBase);

                // Posto neutralizado/em disputa: continua
                // amarelo (dono so muda ao completar a
                // captura), com anel ambar pulsante e barrinha
                // de progresso na cor do lado capturando.
                if (b.postoNeutralizado)
                {
                    float pulsoCap = reduzir
                        ? 0.85f
                        : 0.55f + 0.45f * Mathf.Sin(
                            Time.unscaledTime * 6f);
                    DesenharAnelRadar(p, tamBase + 5f,
                        new Color(1f, 0.78f, 0.18f, pulsoCap),
                        2.4f, 16);
                    Color corCap = BaseController.CorFaccao(
                        b.ladoCapturando);
                    float largCap = tamBase + 10f;
                    float capX = Mathf.Clamp(p.x - largCap / 2f,
                        mapX + 4f, mapX + mapW - largCap - 4f);
                    float capY = Mathf.Min(p.y + tamBase + 9f,
                        mapY + alturaUtil - 5f);
                    GUI.color = new Color(0.03f, 0.05f, 0.08f, 0.90f);
                    GUI.DrawTexture(new Rect(capX, capY,
                        largCap, 3f), texBranca);
                    GUI.color = corCap;
                    GUI.DrawTexture(new Rect(capX, capY,
                        largCap *
                            Mathf.Clamp01(b.progressoCaptura),
                        3f), texBranca);
                    GUI.color = corAntMapa;
                }

                // Barrinha de vida sob a base quando ela já sofreu dano.
                float pctVidaBase = b.vidaMaxima > 0f
                    ? Mathf.Clamp01(b.vidaAtual / b.vidaMaxima) : 1f;
                if (pctVidaBase < 0.999f)
                {
                    float largVida = tamBase + 6f;
                    float vidaX = Mathf.Clamp(p.x - largVida / 2f,
                        mapX + 4f, mapX + mapW - largVida - 4f);
                    float vidaY = Mathf.Min(p.y + tamBase + 3f, mapY + alturaUtil - 5f);
                    GUI.color = new Color(0.03f, 0.05f, 0.08f, 0.90f);
                    GUI.DrawTexture(new Rect(vidaX, vidaY, largVida, 2.5f), texBranca);
                    Color corVida = Color.Lerp(
                        new Color(1f, 0.20f, 0.15f), new Color(0.35f, 1f, 0.45f), pctVidaBase);
                    GUI.color = corVida;
                    GUI.DrawTexture(new Rect(vidaX, vidaY, largVida * pctVidaBase, 2.5f), texBranca);
                }

                if (GameManager.Instance.BaseSobAtaqueAtual == b)
                {
                    float pulsoAnel = reduzir
                        ? 0.95f
                        : 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 9f);
                    if (texBrilhoCircular != null)
                    {
                        GUI.color = new Color(1f, 0.25f, 0.20f,
                            reduzir ? 0.22f : 0.40f * pulsoAnel);
                        GUI.DrawTexture(new Rect(p.x - 22f, p.y - 22f, 44f, 44f),
                            texBrilhoCircular);
                    }
                    float raioAlerta = reduzir
                        ? 15f
                        : 13.5f + 2.5f * Mathf.Sin(Time.unscaledTime * 9f);
                    DesenharAnelRadar(p, raioAlerta,
                        new Color(1f, 0.25f, 0.20f, pulsoAnel), 3f, 20);
                }
            }
        }

        // Tropas e líder inimigo direto do RegistroOrbit: lista pronta,
        // sem busca na cena nem array novo a cada atualização do radar.
        {
            foreach (TropaController t in RegistroOrbit.Tropas)
            {
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                Vector2 p = MundoParaMinimapa(t.transform.position, mapX, mapY, mapW, mapH, mundo);
                Color corTropa;
                if (t.dono == BaseController.Dono.Jogador)
                    corTropa = Color.green;
                else if (t.dono == BaseController.Dono.Inimigo)
                    corTropa = new Color(1f, 0.35f, 0.35f, 1f);
                else
                    corTropa = Color.yellow;
                DesenharPontoMinimapa(p, 5f, corTropa);
            }
        }

        InimigoIA inimigo = RegistroOrbit.Inimigo;
        if (inimigo != null && inimigo.gameObject.activeInHierarchy && !inimigo.estaMorto)
        {
            Vector2 pIni = MundoParaMinimapa(inimigo.transform.position, mapX, mapY, mapW, mapH, mundo);
            DesenharAnelRadar(pIni, 8f, new Color(1f, 0.5f, 0f, 0.75f), 2.2f, 14);
            DesenharPontoMinimapa(pIni, 9f, new Color(1f, 0.5f, 0f, 1f));
            estiloMini.fontSize = FonteTexto(11f);
            estiloMini.normal.textColor = Color.white;
            DesenharLabelCaber(new Rect(pIni.x - 8f, pIni.y - 9f, 16f, 16f), "X", estiloMini);
        }

        // Jogador: brilho, anel circular pulsante, ponto ciano e setinha
        // da direção da nave (com sombra para ler sobre qualquer fundo).
        Vector2 pJog = MundoParaMinimapa(lider.transform.position, mapX, mapY, mapW, mapH, mundo);
        if (texBrilhoCircular != null)
        {
            GUI.color = new Color(0.25f, 0.85f, 1f, reduzir ? 0.25f : 0.35f);
            GUI.DrawTexture(new Rect(pJog.x - 18f, pJog.y - 18f, 36f, 36f),
                texBrilhoCircular);
        }
        float raioJog = reduzir
            ? 9f
            : 8f + 1.5f * Mathf.Sin(Time.unscaledTime * 5f);
        DesenharAnelRadar(pJog, raioJog, new Color(0.30f, 0.95f, 1f, 0.85f), 2.4f, 18);
        DesenharPontoMinimapa(pJog, 9f, Color.cyan);

        Vector3 frente = lider.transform.forward;
        Vector2 dirSeta = new Vector2(frente.x, -frente.z);
        if (dirSeta.sqrMagnitude < 0.01f) dirSeta = Vector2.up;
        dirSeta.Normalize();
        Vector2 posSeta = pJog + dirSeta * 14f;
        posSeta.x = Mathf.Clamp(posSeta.x, mapX + 8f, mapX + mapW - 8f);
        posSeta.y = Mathf.Clamp(posSeta.y, mapY + 8f, mapY + alturaUtil - 4f);
        string glifoSeta = Mathf.Abs(dirSeta.x) > Mathf.Abs(dirSeta.y)
            ? (dirSeta.x > 0f ? "►" : "◄")
            : (dirSeta.y > 0f ? "▼" : "▲");
        estiloMini.fontSize = FonteTexto(13f);
        estiloMini.normal.textColor = Color.white;
        DesenharLabelCaber(new Rect(posSeta.x - 8f, posSeta.y - 9f, 16f, 16f), glifoSeta, estiloMini);

        // Legenda com estilo próprio: sem estilo ela usava a fonte
        // padrão da skin e ignorava "texto maior" (e a cor vinha
        // só do GUI.color). Alinhada à esquerda como antes.
        estiloMini.fontSize = Mathf.RoundToInt(12f * OpcoesOrbit.FatorTexto);
        estiloMini.alignment = TextAnchor.MiddleLeft;
        estiloMini.normal.textColor = contraste
            ? new Color(1f, 0.97f, 0.70f) : Color.white;
        GUI.color = Color.white;
        DesenharLabelCaber(new Rect(mapX + 6f, mapY + mapH - 20f, mapW - 12f, 18f),
            IdiomaOrbit.Traduzir("RADAR: Você(Ciano) | Bases | Tropas"), estiloMini);
        estiloMini.alignment = TextAnchor.MiddleCenter;
        GUI.color = corAntMapa;
    }

    // Anel pontilhado de radar (pontinhos da textura branca em cache).
    private void DesenharAnelRadar(Vector2 centro, float raio, Color cor,
        float tamPonto, int segmentos)
    {
        if (raio <= 0f || segmentos < 4) return;
        if (OpcoesOrbit.qualidadeGrafica <= 0)
            segmentos = Mathf.Max(8, segmentos / 2);
        Color corAnt = GUI.color;
        GUI.color = cor;
        for (int i = 0; i < segmentos; i++)
        {
            float ang = i * Mathf.PI * 2f / segmentos;
            float px = centro.x + Mathf.Cos(ang) * raio;
            float py = centro.y + Mathf.Sin(ang) * raio;
            GUI.DrawTexture(new Rect(px - tamPonto / 2f, py - tamPonto / 2f,
                tamPonto, tamPonto), texBranca);
        }
        GUI.color = corAnt;
    }

    // Ponto do minimapa com borda escura para destacar do fundo.
    private void DesenharPontoMinimapa(Vector2 centro, float tamanho, Color cor)
    {
        // Na Baixa, sem a borda escura: metade dos DrawTexture do
        // minimapa (um por tropa, a cada OnGUI) no Xbox.
        if (OpcoesOrbit.qualidadeGrafica > 0)
        {
            GUI.color = new Color(0.03f, 0.05f, 0.08f, 0.95f);
            float tamBorda = tamanho + 2.5f;
            GUI.DrawTexture(new Rect(centro.x - tamBorda / 2f, centro.y - tamBorda / 2f,
                tamBorda, tamBorda), texBranca);
        }
        GUI.color = cor;
        GUI.DrawTexture(new Rect(centro.x - tamanho / 2f, centro.y - tamanho / 2f,
            tamanho, tamanho), texBranca);
    }

    private Vector2 MundoParaMinimapa(Vector3 posMundo, float mapX, float mapY, float mapW, float mapH, Vector2 tamanhoMundo)
    {
        float normX = Mathf.Clamp01((posMundo.x / tamanhoMundo.x) + 0.5f);
        float normZ = Mathf.Clamp01((posMundo.z / tamanhoMundo.y) + 0.5f);

        float telaX = mapX + 8f + normX * (mapW - 16f);
        float telaY = mapY + (mapH - 18f) - normZ * (mapH - 26f);
        return new Vector2(telaX, telaY);
    }
}
