using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class TelaInicialAnimada : MonoBehaviour
{
    [Header("Painel Completo da Tela Inicial (Fundo + Botão)")]
    public GameObject painelTelaInicial;

    [Header("Botão Iniciar Jogo (Arraste o Button aqui)")]
    public RectTransform botaoIniciarRect;

    [Header("Imagem de Fundo (Ficará parada na tela)")]
    public RectTransform imagemFundo;

    [Header("Pulso e Texto do Botão Iniciar")]
    public bool pulsarBotao = true;
    public float velocidadePulso = 3.2f;
    public float amplitudePulso = 0.045f;
    public string textoAbaixoBotao = "Pressione [A] ou [ENTER] para iniciar";

    [Header("Efeito de Brilhos Suaves")]
    public int quantidadeBrilhos = 22;
    public Color corBrilho = new Color(0.45f, 0.92f, 1f, 0.85f);

    [Header("Som ao Apertar Iniciar (Opcional)")]
    public AudioClip somCliqueIniciar;

    public static bool telaInicialAberta = true;

    private Camera camCanvas;
    private RectTransform[] brilhosRect;
    private Image[] brilhosImg;
    private float[] brilhosVelocidade;
    private float[] brilhosFase;
    private AudioSource audioSource;

    private Vector3 escalaBaseBotao = Vector3.one;
    private Outline bordaBotao;
    private Text textoDicaUI;
    private bool usandoControle = false;

    // Fundo animado: véu em gradiente sobre a arte + brilho atrás do
    // botão + brilhos flutuando devagar (sem apagar a arte dele).
    private Image imagemVeuGradiente;
    private Image imagemBrilhoBotao;
    private Vector2[] brilhosAncoraBase;

    // Vida extra da arte nova (10 naves + icone no centro): halo
    // pulsante atras do icone, faiscas em cruz piscando, estrelas
    // cadentes cruzando devagar e zoom/pan bem lento no fundo.
    // Tudo imagem de UI procedural, sem modelo nem particula 3D.
    private Image imagemHaloIcone;
    private RectTransform[] faiscasRect;
    private Image[] faiscasImg;
    private float[] faiscasFase;
    private RectTransform[] cadentesRect;
    private Image[] cadentesImg;
    private Vector2[] cadentesInicio;
    private float[] cadentesProgresso;
    private float[] cadentesDuracao;
    private float[] cadentesEspera;

    // Erro da foto 24/12 (Map/Control/Binding index out of range +
    // NullReference no InputActionState ao apertar D): o EventSystem
    // da cena usa InputSystemUIInputModule com o asset padrao
    // (InputSystem_Actions, Move=WASD). Esse trio e bug conhecido do
    // Input System quando o Domain Reload esta desligado ao entrar
    // no Play de novo: o monitor de estado fica com indice velho.
    // O jogo nao usa esse modulo para nada (menus sao IMGUI e o
    // teclado/controle sao lidos direto); so o clique no botao
    // INICIAR precisa de modulo de UI. Trocar pelo modulo legado
    // (StandaloneInputModule, activeInputHandler=Both) tira o
    // InputActionState do caminho sem mudar controle nenhum.
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void TrocarModuloEntradaUI()
    {
        EventSystem sistema = FindFirstObjectByType<EventSystem>();
        if (sistema == null) return;
        bool tinhaModuloNovo = false;
        foreach (InputSystemUIInputModule modulo in
                 sistema.GetComponents<InputSystemUIInputModule>())
        {
            tinhaModuloNovo = true;
            modulo.enabled = false;
            Destroy(modulo);
        }
        if (tinhaModuloNovo &&
            sistema.GetComponent<StandaloneInputModule>() == null)
            sistema.gameObject.AddComponent<StandaloneInputModule>();
    }

    void Awake()
    {
        TrocarModuloEntradaUI();
        telaInicialAberta = true;
        // No Xbox (controle ligado, sem mouse) o prompt ja nasce
        // [A]; antes nascia [Enter] ate mexer no analogico.
        usandoControle = Gamepad.current != null;
        OpcoesOrbit.GarantirCarregado();
        SonsOrbit.IniciarMusica();
    }

    void Start()
    {
        if (painelTelaInicial != null)
        {
            painelTelaInicial.SetActive(true);
            // Painel sempre tela cheia: as ancoras proporcionais do
            // botao valem para a tela inteira em qualquer resolucao.
            RectTransform rtPainel = painelTelaInicial.GetComponent<RectTransform>();
            if (rtPainel != null)
            {
                rtPainel.anchorMin = Vector2.zero;
                rtPainel.anchorMax = Vector2.one;
                rtPainel.offsetMin = Vector2.zero;
                rtPainel.offsetMax = Vector2.zero;
                rtPainel.localScale = Vector3.one;
            }
        }

        if (imagemFundo != null)
        {
            imagemFundo.anchoredPosition = Vector2.zero;
            imagemFundo.localScale = Vector3.one;

            Image img = imagemFundo.GetComponent<Image>();
            if (img != null) img.raycastTarget = false;
        }

        if (botaoIniciarRect == null && painelTelaInicial != null)
        {
            Button btn = painelTelaInicial.GetComponentInChildren<Button>(true);
            if (btn != null)
                botaoIniciarRect = btn.GetComponent<RectTransform>();
        }

        if (botaoIniciarRect != null)
        {
            // Botao INICIAR no meio, embaixo do icone + nome da arte
            // nova do fundo (Fundo_inicio 1920x1080: titulo termina
            // ~60% da altura; botao centrado logo abaixo dele).
            if (painelTelaInicial != null && botaoIniciarRect.parent != painelTelaInicial.transform)
                botaoIniciarRect.SetParent(painelTelaInicial.transform, false);
            PosicionarBotaoIniciar();
            botaoIniciarRect.gameObject.SetActive(true);
            escalaBaseBotao = Vector3.one;
            botaoIniciarRect.localScale = Vector3.one;
            ConfigurarBordaETextoBotao();
        }

        GarantirArteTelaInicial();

        Canvas c = GetComponentInParent<Canvas>();
        if (c == null) c = FindFirstObjectByType<Canvas>();
        if (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay)
            camCanvas = c.worldCamera;

        audioSource = gameObject.GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        CriarVeuGradiente();
        CriarBrilhoBotao();
        CriarBrilhosSuaves();
        CriarHaloIcone();
        CriarFaiscas();
        CriarEstrelasCadentes();
        EsconderQuadradosBrancos();
        if (botaoIniciarRect != null) botaoIniciarRect.SetAsLastSibling();
        if (textoDicaUI != null) textoDicaUI.transform.SetAsLastSibling();
    }

    // Botao INICIAR ancorado em PROPORCAO da tela (nao em pixels
    // a partir do centro): centro horizontal, faixa de 10,5% a
    // 19,5% da altura a partir de baixo, 19% da largura. Assim
    // fica visivel no meio embaixo em qualquer resolucao/aspecto
    // (o -300px antigo saia da tela em Game view menor).
    private void PosicionarBotaoIniciar()
    {
        if (botaoIniciarRect == null) return;
        botaoIniciarRect.anchorMin = new Vector2(0.405f, 0.105f);
        botaoIniciarRect.anchorMax = new Vector2(0.595f, 0.195f);
        botaoIniciarRect.pivot = new Vector2(0.5f, 0.5f);
        botaoIniciarRect.offsetMin = Vector2.zero;
        botaoIniciarRect.offsetMax = Vector2.zero;
        botaoIniciarRect.anchoredPosition = Vector2.zero;
    }

    private void PosicionarTextoDica(RectTransform rt)
    {
        if (rt == null) return;
        rt.anchorMin = new Vector2(0.30f, 0.040f);
        rt.anchorMax = new Vector2(0.70f, 0.090f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;
    }

    // Quadrado branco da foto: imagem grande sem arte (sprite
    // branco/vazio da cena) por cima do fundo. Esconde qualquer
    // Image grande, branca e opaca que nao seja fundo nem botao.
    private void EsconderQuadradosBrancos()
    {
        if (painelTelaInicial == null) return;
        Image[] imagens = painelTelaInicial.GetComponentsInChildren<Image>(true);
        foreach (Image img in imagens)
        {
            if (img == null) continue;
            if (imagemFundo != null && img.transform == imagemFundo) continue;
            if (botaoIniciarRect != null && img.transform == botaoIniciarRect) continue;
            if (img == imagemVeuGradiente || img == imagemHaloIcone
                || img == imagemBrilhoBotao) continue;
            RectTransform rt = img.rectTransform;
            bool grande = rt.rect.width > 300f && rt.rect.height > 200f;
            bool brancaOpaca = img.color.a > 0.9f && img.color.r > 0.9f
                && img.color.g > 0.9f && img.color.b > 0.9f;
            if (grande && brancaOpaca)
                img.enabled = false;
        }
    }

    private void GarantirTextoBotao()
    {
        // A arte Botoa_inicio ja traz "INICIAR" pintado na peca:
        // nao escrever texto por cima (duplicava, foto 20/12).
        // Esconde qualquer Text filho que a cena tenha no botao.
        if (botaoIniciarRect == null) return;
        Text[] textos = botaoIniciarRect.GetComponentsInChildren<Text>(true);
        foreach (Text txt in textos)
            if (txt != null) txt.enabled = false;
    }

    private Image imagemBotao;
    private string sufixoArteAplicado = null;

    private void ConfigurarBordaETextoBotao()
    {
        // Remove qualquer Outline antigo que duplica a imagem do botão
        Outline outlineAntigo = botaoIniciarRect.GetComponent<Outline>();
        if (outlineAntigo != null)
            Destroy(outlineAntigo);

        // Desativa a transição dupla do componente Button para não conflitar com a animação
        Button btnComp = botaoIniciarRect.GetComponent<Button>();
        if (btnComp != null)
            btnComp.transition = Selectable.Transition.None;

        imagemBotao = botaoIniciarRect.GetComponent<Image>();

        // Cria o texto piscando logo abaixo do botão INICIAR JOGO
        Transform pai = botaoIniciarRect.parent;
        if (pai == null) return;

        Transform existente = pai.Find("Texto_Aperte_Iniciar");
        if (existente != null)
        {
            textoDicaUI = existente.GetComponent<Text>();
            Shadow sombraAntiga = existente.GetComponent<Shadow>();
            if (sombraAntiga != null) sombraAntiga.enabled = false;
            PosicionarTextoDica(existente.GetComponent<RectTransform>());
            return;
        }

        GameObject objTexto = new GameObject("Texto_Aperte_Iniciar", typeof(RectTransform), typeof(Text));
        objTexto.transform.SetParent(pai, false);

        RectTransform rt = objTexto.GetComponent<RectTransform>();
        PosicionarTextoDica(rt);

        textoDicaUI = objTexto.GetComponent<Text>();
        textoDicaUI.text = IdiomaOrbit.Traduzir(textoAbaixoBotao); // idioma
        textoDicaUI.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textoDicaUI.fontSize = Mathf.RoundToInt(18f * OpcoesOrbit.FatorTexto);
        textoDicaUI.resizeTextForBestFit = true;
        textoDicaUI.resizeTextMinSize = 10;
        textoDicaUI.resizeTextMaxSize = Mathf.RoundToInt(18f * OpcoesOrbit.FatorTexto);
        textoDicaUI.fontStyle = FontStyle.Bold;
        textoDicaUI.alignment = TextAnchor.MiddleCenter;
        textoDicaUI.color = new Color(0.75f, 0.96f, 1f, 1f);
        textoDicaUI.raycastTarget = false;

    }

    // Arte da tela inicial na pasta organizada: fundo e botão moram
    // em Resources/Modelos3D/Lobby/ (Fundo_inicio.png e
    // Botoa_inicio.png, movidos de Assets/Scenes na organizacao de
    // 19/12). A cena continua mandando quando o sprite do Inspector
    // esta ligado; sem ele (ex.: clone novo, .meta fora do GitHub),
    // o codigo carrega da pasta Lobby para a tela nao ficar vazia.
    private void GarantirArteTelaInicial()
    {
        if (imagemFundo != null)
        {
            Image imgFundo = imagemFundo.GetComponent<Image>();
            if (imgFundo != null)
            {
                // Fundo_inicio da pasta Lobby manda: trocar o arquivo
                // troca a arte sem mexer na cena/Inspector.
                Sprite fundo = CarregarSpriteLobby("Fundo_inicio");
                if (fundo != null) imgFundo.sprite = fundo;
            }
        }

        if (botaoIniciarRect != null)
        {
            Image imgBotao = botaoIniciarRect.GetComponent<Image>();
            if (imgBotao != null)
            {
                // Escrita pintada por idioma: em English usa
                // Botoa_inicio_EN ("START"); sem o arquivo EN,
                // cai para o Botoa_inicio PT ("INICIAR"). O fundo
                // Fundo_inicio nao tem escrita PT (so ORBIT
                // DOMINION), entao e o mesmo nos dois idiomas.
                Sprite botao = CarregarSpriteLobbyIdioma(
                    "Botoa_inicio");
                if (botao != null) imgBotao.sprite = botao;
                imgBotao.color = Color.white;
                imgBotao.raycastTarget = true;
            }
            GarantirTextoBotao();
        }
    }

    // Sufixo da arte pintada do idioma atual ("" = pt-BR,
    // "_EN" = English; "_ES" ja previsto p/ o espanhol futuro).
    private static string SufixoArteIdioma()
    {
        switch (IdiomaOrbit.Atual)
        {
            case IdiomaOrbitTipo.English: return "_EN";
            case IdiomaOrbitTipo.Espanol: return "_ES";
            default: return "";
        }
    }

    // Arte com escrita pintada: tenta a do idioma atual e, sem
    // ela, cai para a arte pt-BR (nunca fica sem botao).
    private Sprite CarregarSpriteLobbyIdioma(string nomeBase)
    {
        sufixoArteAplicado = SufixoArteIdioma();
        if (sufixoArteAplicado.Length > 0)
        {
            Sprite traduzido = CarregarSpriteLobby(
                nomeBase + sufixoArteAplicado);
            if (traduzido != null) return traduzido;
        }
        return CarregarSpriteLobby(nomeBase);
    }

    private static Sprite CarregarSpriteLobby(string nome)
    {
        string caminho = "Modelos3D/Lobby/" + nome;
        Sprite sprite = Resources.Load<Sprite>(caminho);
        if (sprite != null) return sprite;
        Texture2D textura = Resources.Load<Texture2D>(caminho);
        if (textura == null) return null;
        return Sprite.Create(textura,
            new Rect(0f, 0f, textura.width, textura.height),
            new Vector2(0.5f, 0.5f), 100f);
    }

    // Véu em gradiente (azul-noite -> verde-petróleo, cores dos mapas)
    // sobre a imagem de fundo dele: dá vida e leitura ao botão sem
    // apagar a arte. Fica logo acima do fundo e abaixo do resto.
    private void CriarVeuGradiente()
    {
        if (painelTelaInicial == null) return;
        if (painelTelaInicial.transform.Find("Veu_Gradiente_Menu") != null) return;

        GameObject objVeu = new GameObject("Veu_Gradiente_Menu", typeof(RectTransform), typeof(Image));
        objVeu.transform.SetParent(painelTelaInicial.transform, false);

        RectTransform rt = objVeu.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        if (imagemFundo != null)
            objVeu.transform.SetSiblingIndex(imagemFundo.GetSiblingIndex() + 1);
        else
            objVeu.transform.SetSiblingIndex(0);

        imagemVeuGradiente = objVeu.GetComponent<Image>();
        imagemVeuGradiente.sprite = CriarSpriteGradienteVertical();
        imagemVeuGradiente.raycastTarget = false;
        imagemVeuGradiente.color = Color.white;
    }

    private Sprite CriarSpriteGradienteVertical()
    {
        int largura = 4;
        int altura = 128;
        Texture2D tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
        Color corBase = new Color(0.02f, 0.10f, 0.10f, 0.42f);   // embaixo
        Color corTopo = new Color(0.02f, 0.05f, 0.12f, 0.30f);   // em cima
        for (int y = 0; y < altura; y++)
        {
            float fracao = (float)y / (altura - 1);
            Color cor = Color.Lerp(corBase, corTopo, fracao);
            for (int x = 0; x < largura; x++)
                tex.SetPixel(x, y, cor);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, largura, altura), new Vector2(0.5f, 0.5f));
    }

    // Halo suave atrás do botão INICIAR (acende no mouse/foco).
    private void CriarBrilhoBotao()
    {
        if (botaoIniciarRect == null || botaoIniciarRect.parent == null) return;
        if (botaoIniciarRect.parent.Find("Brilho_Botao_Iniciar") != null) return;

        GameObject objBrilho = new GameObject("Brilho_Botao_Iniciar", typeof(RectTransform), typeof(Image));
        objBrilho.transform.SetParent(botaoIniciarRect.parent, false);
        objBrilho.transform.SetSiblingIndex(botaoIniciarRect.GetSiblingIndex());

        RectTransform rt = objBrilho.GetComponent<RectTransform>();
        // Halo um pouco maior que o botao, tambem proporcional.
        rt.anchorMin = new Vector2(0.375f, 0.070f);
        rt.anchorMax = new Vector2(0.625f, 0.230f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;

        imagemBrilhoBotao = objBrilho.GetComponent<Image>();
        imagemBrilhoBotao.sprite = CriarSpriteBrilhoSuave();
        imagemBrilhoBotao.raycastTarget = false;
        imagemBrilhoBotao.color = new Color(0.35f, 0.90f, 1f, 0.25f);
    }

    private void CriarBrilhosSuaves()
    {
        if (painelTelaInicial == null || quantidadeBrilhos <= 0) return;

        GameObject container = new GameObject("Brilhos_Suaves", typeof(RectTransform));
        container.transform.SetParent(painelTelaInicial.transform, false);

        RectTransform rtContainer = container.GetComponent<RectTransform>();
        rtContainer.anchorMin = Vector2.zero;
        rtContainer.anchorMax = Vector2.one;
        rtContainer.offsetMin = Vector2.zero;
        rtContainer.offsetMax = Vector2.zero;

        if (imagemVeuGradiente != null)
            container.transform.SetSiblingIndex(imagemVeuGradiente.transform.GetSiblingIndex() + 1);
        else if (imagemFundo != null)
            container.transform.SetSiblingIndex(imagemFundo.GetSiblingIndex() + 1);

        Sprite spriteBrilho = CriarSpriteBrilhoSuave();

        brilhosAncoraBase = new Vector2[quantidadeBrilhos];
        brilhosRect = new RectTransform[quantidadeBrilhos];
        brilhosImg = new Image[quantidadeBrilhos];
        brilhosVelocidade = new float[quantidadeBrilhos];
        brilhosFase = new float[quantidadeBrilhos];

        for (int i = 0; i < quantidadeBrilhos; i++)
        {
            GameObject ponto = new GameObject("Brilho_" + i, typeof(RectTransform), typeof(Image));
            ponto.transform.SetParent(container.transform, false);

            RectTransform rt = ponto.GetComponent<RectTransform>();
            float ax = Random.Range(0.05f, 0.95f);
            float ay = Random.Range(0.08f, 0.92f);
            rt.anchorMin = new Vector2(ax, ay);
            rt.anchorMax = new Vector2(ax, ay);
            brilhosAncoraBase[i] = new Vector2(ax, ay);
            rt.anchoredPosition = Vector2.zero;

            float tam = Random.Range(8f, 22f);
            rt.sizeDelta = new Vector2(tam, tam);

            Image img = ponto.GetComponent<Image>();
            img.sprite = spriteBrilho;
            img.raycastTarget = false;
            img.color = new Color(corBrilho.r, corBrilho.g, corBrilho.b, 0f);

            brilhosRect[i] = rt;
            brilhosImg[i] = img;
            brilhosVelocidade[i] = Random.Range(0.7f, 1.8f);
            brilhosFase[i] = Random.Range(0f, Mathf.PI * 2f);
        }
    }

    private Sprite CriarSpriteBrilhoSuave()
    {
        int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float centro = (size - 1) * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), new Vector2(centro, centro)) / centro;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - dist), 2.4f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    // Halo ciano grande atras do icone central da arte: pulsa
    // devagar como se o icone estivesse energizado.
    private void CriarHaloIcone()
    {
        if (painelTelaInicial == null) return;
        if (painelTelaInicial.transform.Find("Halo_Icone_Menu") != null) return;

        GameObject obj = new GameObject("Halo_Icone_Menu", typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(painelTelaInicial.transform, false);
        if (botaoIniciarRect != null && botaoIniciarRect.parent == painelTelaInicial.transform)
            obj.transform.SetSiblingIndex(botaoIniciarRect.GetSiblingIndex());

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.60f);
        rt.anchorMax = new Vector2(0.5f, 0.60f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(620f, 620f);

        imagemHaloIcone = obj.GetComponent<Image>();
        imagemHaloIcone.sprite = CriarSpriteBrilhoSuave();
        imagemHaloIcone.raycastTarget = false;
        imagemHaloIcone.color = new Color(0.30f, 0.85f, 1f, 0.16f);
    }

    // Faiscas em cruz (estrela de 4 pontas) piscando em pontos
    // fixos ao redor das naves e do icone, sem cobrir o titulo.
    private void CriarFaiscas()
    {
        if (painelTelaInicial == null) return;
        if (painelTelaInicial.transform.Find("Faiscas_Menu") != null) return;

        GameObject container = new GameObject("Faiscas_Menu", typeof(RectTransform));
        container.transform.SetParent(painelTelaInicial.transform, false);
        RectTransform rtc = container.GetComponent<RectTransform>();
        rtc.anchorMin = Vector2.zero;
        rtc.anchorMax = Vector2.one;
        rtc.offsetMin = Vector2.zero;
        rtc.offsetMax = Vector2.zero;
        if (botaoIniciarRect != null && botaoIniciarRect.parent == painelTelaInicial.transform)
            container.transform.SetSiblingIndex(botaoIniciarRect.GetSiblingIndex());

        Vector2[] pontos =
        {
            new Vector2(0.16f, 0.78f), new Vector2(0.30f, 0.62f),
            new Vector2(0.38f, 0.84f), new Vector2(0.62f, 0.86f),
            new Vector2(0.72f, 0.66f), new Vector2(0.86f, 0.80f),
            new Vector2(0.24f, 0.34f), new Vector2(0.78f, 0.32f),
        };
        Sprite sprite = CriarSpriteFaisca();
        faiscasRect = new RectTransform[pontos.Length];
        faiscasImg = new Image[pontos.Length];
        faiscasFase = new float[pontos.Length];
        for (int i = 0; i < pontos.Length; i++)
        {
            GameObject obj = new GameObject("Faisca_" + i, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(container.transform, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = pontos[i];
            rt.anchorMax = pontos[i];
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            float tam = Random.Range(34f, 58f);
            rt.sizeDelta = new Vector2(tam, tam);
            Image img = obj.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            img.color = new Color(0.75f, 0.97f, 1f, 0f);
            faiscasRect[i] = rt;
            faiscasImg[i] = img;
            faiscasFase[i] = Random.Range(0f, Mathf.PI * 2f);
        }
    }

    private Sprite CriarSpriteFaisca()
    {
        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float centro = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x - centro) / centro;
                float dy = Mathf.Abs(y - centro) / centro;
                float cruz = Mathf.Max(
                    Mathf.Pow(Mathf.Clamp01(1f - dx), 3f) * Mathf.Pow(Mathf.Clamp01(1f - dy * 6f), 1.5f),
                    Mathf.Pow(Mathf.Clamp01(1f - dy), 3f) * Mathf.Pow(Mathf.Clamp01(1f - dx * 6f), 1.5f));
                float nucleo = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy)), 3f);
                float alpha = Mathf.Clamp01(cruz + nucleo);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    // Tres riscos de luz cruzando o ceu de tempos em tempos,
    // como tiro/estrela cadente ao fundo das naves.
    private void CriarEstrelasCadentes()
    {
        if (painelTelaInicial == null) return;
        if (painelTelaInicial.transform.Find("Cadentes_Menu") != null) return;

        GameObject container = new GameObject("Cadentes_Menu", typeof(RectTransform));
        container.transform.SetParent(painelTelaInicial.transform, false);
        RectTransform rtc = container.GetComponent<RectTransform>();
        rtc.anchorMin = Vector2.zero;
        rtc.anchorMax = Vector2.one;
        rtc.offsetMin = Vector2.zero;
        rtc.offsetMax = Vector2.zero;
        if (imagemVeuGradiente != null)
            container.transform.SetSiblingIndex(imagemVeuGradiente.transform.GetSiblingIndex() + 1);

        Sprite sprite = CriarSpriteRiscoLuz();
        int qtd = 3;
        cadentesRect = new RectTransform[qtd];
        cadentesImg = new Image[qtd];
        cadentesInicio = new Vector2[qtd];
        cadentesProgresso = new float[qtd];
        cadentesDuracao = new float[qtd];
        cadentesEspera = new float[qtd];
        for (int i = 0; i < qtd; i++)
        {
            GameObject obj = new GameObject("Cadente_" + i, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(container.transform, false);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(340f, 14f);
            rt.localRotation = Quaternion.Euler(0f, 0f, -24f);
            Image img = obj.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            img.color = new Color(0.65f, 0.95f, 1f, 0f);
            cadentesRect[i] = rt;
            cadentesImg[i] = img;
            cadentesProgresso[i] = 1f;
            cadentesDuracao[i] = 1.6f;
            cadentesEspera[i] = 0.8f + i * 2.7f;
        }
    }

    private Sprite CriarSpriteRiscoLuz()
    {
        int largura = 128;
        int altura = 16;
        Texture2D tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
        for (int y = 0; y < altura; y++)
        {
            float dy = Mathf.Abs(y - (altura - 1) * 0.5f) / ((altura - 1) * 0.5f);
            float faixa = Mathf.Pow(Mathf.Clamp01(1f - dy), 2f);
            for (int x = 0; x < largura; x++)
            {
                float fx = (float)x / (largura - 1);
                // Cabeca brilhante na direita, cauda sumindo p/ esquerda.
                float alpha = faixa * Mathf.Pow(fx, 2.2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, largura, altura), new Vector2(0.5f, 0.5f));
    }

    void Update()
    {
        if (painelTelaInicial != null && painelTelaInicial.activeSelf != telaInicialAberta)
            painelTelaInicial.SetActive(telaInicialAberta);

        if (!telaInicialAberta) return;

        // Idioma trocado com a tela aberta: troca a arte pintada
        // do botao (START/INICIAR) sem reiniciar o jogo.
        if (sufixoArteAplicado != null
            && sufixoArteAplicado != SufixoArteIdioma())
            GarantirArteTelaInicial();

        // Detecta o ultimo dispositivo. O analogico vai pelo
        // InputSystem: os eixos legados Horizontal/Vertical
        // tambem sao WASD/setas, entao o teclado era lido como
        // controle e o prompt mostrava [A] para quem usa PC.
        Gamepad controleInicio = Gamepad.current;
        bool tocouControle = Input.GetKeyDown(KeyCode.JoystickButton0)
            || (controleInicio != null
                && (controleInicio.buttonSouth.wasPressedThisFrame
                    || controleInicio.dpad.up.wasPressedThisFrame
                    || controleInicio.dpad.down.wasPressedThisFrame
                    || controleInicio.dpad.left.wasPressedThisFrame
                    || controleInicio.dpad.right.wasPressedThisFrame
                    || controleInicio.leftStick.ReadValue().sqrMagnitude > 0.12f
                    || controleInicio.rightStick.ReadValue().sqrMagnitude > 0.12f));
        bool tocouPc = Mathf.Abs(Input.GetAxisRaw("Mouse X")) > 0.05f
            || Mathf.Abs(Input.GetAxisRaw("Mouse Y")) > 0.05f
            || Input.GetMouseButtonDown(0)
            || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow)
            || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow)
            || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.A)
            || Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.D);
        if (tocouControle) usandoControle = true;
        else if (tocouPc) usandoControle = false;

        // 1. Iniciar pelo Teclado (Enter) ou Controle Xbox (Botão A,
        // legado E InputSystem, como nos menus)
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.JoystickButton0)
            || (controleInicio != null && controleInicio.buttonSouth.wasPressedThisFrame))
        {
            BotaoIniciarJogo();
            return;
        }

        // 2. Pulso suave único no próprio botão (sem duplicar imagem)
        if (botaoIniciarRect != null)
        {
            PosicionarBotaoIniciar();
            if (textoDicaUI != null)
                PosicionarTextoDica(textoDicaUI.rectTransform);
            bool mouseEmCima = RectTransformUtility.RectangleContainsScreenPoint(botaoIniciarRect, Input.mousePosition, camCanvas);
            bool focado = mouseEmCima || usandoControle;

            if (pulsarBotao)
            {
                // Palpitacao discreta (pedido 20/12): amplitude e
                // velocidade limitadas no codigo, pois os valores
                // publicos ficam serializados na cena.
                float extraHover = focado ? 0.015f : 0f;
                float ampBase = Mathf.Min(amplitudePulso, 0.014f);
                float ampAtual = focado ? (ampBase * 1.15f) : ampBase;
                if (OpcoesOrbit.reduzirTremida) ampAtual *= 0.35f;
                float velBase = Mathf.Min(velocidadePulso, 1.6f);
                float velocidadeAtual = OpcoesOrbit.reduzirTremida
                    ? velBase * 0.6f
                    : velBase;
                float fator = 1f + extraHover + Mathf.Sin(Time.unscaledTime * velocidadeAtual) * ampAtual;
                botaoIniciarRect.localScale = escalaBaseBotao * fator;
            }

            if (imagemBotao != null)
            {
                imagemBotao.color = focado ? new Color(1f, 1f, 1f, 1f) : new Color(0.92f, 0.96f, 1f, 0.96f);
            }

            // Halo atrás do botão: acende no mouse/foco do controle.
            if (imagemBrilhoBotao != null)
            {
                bool reduzir = OpcoesOrbit.reduzirClaroes;
                float pulsoBrilho = reduzir
                    ? 0.8f
                    : 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 1.6f);
                float alphaBrilho = (focado ? 0.55f : 0.22f) * pulsoBrilho
                    * (reduzir ? 0.45f : 1f)
                    * (OpcoesOrbit.qualidadeGrafica <= 0 ? 0.7f : 1f);
                imagemBrilhoBotao.color =
                    new Color(0.35f, 0.90f, 1f, alphaBrilho);
                RectTransform rtBrilho = imagemBrilhoBotao.rectTransform;
                rtBrilho.anchoredPosition = botaoIniciarRect.anchoredPosition;
                float escalaBrilho = focado ? 1.08f : 1f;
                rtBrilho.localScale = new Vector3(escalaBrilho, escalaBrilho, 1f);
            }

            if (Input.GetMouseButtonDown(0) && mouseEmCima)
            {
                BotaoIniciarJogo();
                return;
            }
        }

        // 3. Texto abaixo do botão piscando suavemente (firme se
        // "reduzir clarões" estiver ligado; amarelo no alto contraste).
        if (textoDicaUI != null)
        {
            string textoDica = IdiomaOrbit.Traduzir(
                textoAbaixoBotao.Replace(
                "[A] ou [ENTER]", usandoControle ? "[A]" : "[Enter]")); // idioma
            if (textoDicaUI.text != textoDica)
                textoDicaUI.text = textoDica;
            float alphaTexto = OpcoesOrbit.reduzirClaroes
                ? 0.92f
                : 0.45f + 0.55f * ((Mathf.Sin(Time.unscaledTime * 3.5f) + 1f) * 0.5f);
            textoDicaUI.color = OpcoesOrbit.altoContraste
                ? new Color(1f, 0.95f, 0.45f, alphaTexto)
                : new Color(0.75f, 0.96f, 1f, alphaTexto);
        }

        // 4. Véu em gradiente respirando bem devagar sobre o fundo.
        if (imagemVeuGradiente != null)
        {
            float respiroVeu = OpcoesOrbit.reduzirClaroes
                ? 1f
                : 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * 0.45f);
            float forcaVeu = respiroVeu * (OpcoesOrbit.altoContraste ? 1.3f : 1f);
            imagemVeuGradiente.color = new Color(1f, 1f, 1f, Mathf.Clamp01(forcaVeu));
        }

        // 5. Brilhos suaves flutuando (quantidade conforme a qualidade).
        if (brilhosImg != null)
        {
            int qtdAtiva = OpcoesOrbit.qualidadeGrafica <= 0
                ? Mathf.Min(brilhosImg.Length, 10)
                : OpcoesOrbit.qualidadeGrafica == 1
                    ? Mathf.Min(brilhosImg.Length, 16)
                    : brilhosImg.Length;
            float fatorAlpha = (OpcoesOrbit.reduzirClaroes ? 0.35f : 1f)
                * (OpcoesOrbit.altoContraste ? 0.5f : 1f);

            for (int i = 0; i < brilhosImg.Length; i++)
            {
                if (brilhosImg[i] == null) continue;
                if (i >= qtdAtiva)
                {
                    brilhosImg[i].color = new Color(corBrilho.r, corBrilho.g, corBrilho.b, 0f);
                    continue;
                }

                float velocidade = brilhosVelocidade[i]
                    * (OpcoesOrbit.reduzirClaroes ? 0.5f : 1f);
                float onda = (Mathf.Sin(Time.unscaledTime * velocidade + brilhosFase[i]) + 1f) * 0.5f;
                float alphaSuave = Mathf.Pow(onda, 2f) * corBrilho.a * fatorAlpha;
                brilhosImg[i].color = new Color(corBrilho.r, corBrilho.g, corBrilho.b, alphaSuave);

                if (brilhosRect != null && brilhosRect[i] != null
                    && brilhosAncoraBase != null && i < brilhosAncoraBase.Length)
                {
                    float derivaX = Mathf.Sin(Time.unscaledTime * 0.13f + brilhosFase[i]) * 0.008f;
                    float derivaY = Mathf.Cos(Time.unscaledTime * 0.09f + brilhosFase[i] * 1.7f) * 0.006f;
                    Vector2 ancora = brilhosAncoraBase[i] + new Vector2(derivaX, derivaY);
                    brilhosRect[i].anchorMin = ancora;
                    brilhosRect[i].anchorMax = ancora;
                }
            }
        }
        // 6. Vida da arte nova: fundo respirando (zoom/pan lento),
        // halo do icone pulsando, faiscas e estrelas cadentes.
        if (imagemFundo != null)
        {
            if (OpcoesOrbit.reduzirTremida)
            {
                imagemFundo.localScale = Vector3.one * 1.02f;
                imagemFundo.anchoredPosition = Vector2.zero;
            }
            else
            {
                float zoom = 1.035f + 0.010f * Mathf.Sin(Time.unscaledTime * 0.16f);
                imagemFundo.localScale = Vector3.one * zoom;
                imagemFundo.anchoredPosition = new Vector2(
                    Mathf.Sin(Time.unscaledTime * 0.11f) * 10f,
                    Mathf.Cos(Time.unscaledTime * 0.09f) * 6f);
            }
        }

        if (imagemHaloIcone != null)
        {
            float pulsoHalo = OpcoesOrbit.reduzirClaroes
                ? 0.7f
                : 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 1.6f);
            float alphaHalo = 0.17f * pulsoHalo
                * (OpcoesOrbit.reduzirClaroes ? 0.45f : 1f)
                * (OpcoesOrbit.altoContraste ? 0.6f : 1f);
            imagemHaloIcone.color = new Color(0.30f, 0.85f, 1f, alphaHalo);
            float escalaHalo = OpcoesOrbit.reduzirTremida
                ? 1f
                : 1f + 0.045f * Mathf.Sin(Time.unscaledTime * 1.6f);
            imagemHaloIcone.rectTransform.localScale =
                new Vector3(escalaHalo, escalaHalo, 1f);
        }

        if (faiscasImg != null)
        {
            int qtdFaiscas = OpcoesOrbit.qualidadeGrafica <= 0
                ? Mathf.Min(faiscasImg.Length, 4)
                : faiscasImg.Length;
            for (int i = 0; i < faiscasImg.Length; i++)
            {
                if (faiscasImg[i] == null) continue;
                if (i >= qtdFaiscas)
                {
                    faiscasImg[i].color = new Color(0.75f, 0.97f, 1f, 0f);
                    continue;
                }
                float ondaF = (Mathf.Sin(Time.unscaledTime * 2.1f + faiscasFase[i]) + 1f) * 0.5f;
                float alphaF = Mathf.Pow(ondaF, 3f) * 0.85f
                    * (OpcoesOrbit.reduzirClaroes ? 0.35f : 1f);
                faiscasImg[i].color = new Color(0.75f, 0.97f, 1f, alphaF);
                if (faiscasRect != null && faiscasRect[i] != null)
                {
                    float escalaF = 0.75f + 0.45f * ondaF;
                    faiscasRect[i].localScale = new Vector3(escalaF, escalaF, 1f);
                    faiscasRect[i].localRotation = Quaternion.Euler(
                        0f, 0f, Time.unscaledTime * 14f + faiscasFase[i] * 20f);
                }
            }
        }

        if (cadentesImg != null)
        {
            int qtdCadentes = OpcoesOrbit.qualidadeGrafica <= 0
                ? 1
                : cadentesImg.Length;
            for (int i = 0; i < cadentesImg.Length; i++)
            {
                if (cadentesImg[i] == null || cadentesRect[i] == null) continue;
                if (i >= qtdCadentes)
                {
                    cadentesImg[i].color = new Color(0.65f, 0.95f, 1f, 0f);
                    continue;
                }
                if (cadentesProgresso[i] >= 1f)
                {
                    cadentesEspera[i] -= Time.unscaledDeltaTime;
                    cadentesImg[i].color = new Color(0.65f, 0.95f, 1f, 0f);
                    if (cadentesEspera[i] <= 0f)
                    {
                        cadentesProgresso[i] = 0f;
                        cadentesDuracao[i] = Random.Range(1.3f, 2.0f);
                        cadentesInicio[i] = new Vector2(
                            Random.Range(-820f, -260f),
                            Random.Range(180f, 460f));
                    }
                    continue;
                }
                cadentesProgresso[i] += Time.unscaledDeltaTime
                    / Mathf.Max(0.1f, cadentesDuracao[i]);
                float progC = Mathf.Clamp01(cadentesProgresso[i]);
                // Desce da esquerda p/ direita, na diagonal do risco.
                cadentesRect[i].anchoredPosition = cadentesInicio[i]
                    + new Vector2(1250f * progC, -555f * progC);
                float alphaC = Mathf.Sin(progC * Mathf.PI) * 0.75f
                    * (OpcoesOrbit.reduzirClaroes ? 0.35f : 1f);
                cadentesImg[i].color = new Color(0.65f, 0.95f, 1f, alphaC);
                if (cadentesProgresso[i] >= 1f)
                    cadentesEspera[i] = Random.Range(2.5f, 6.5f);
            }
        }
    }

    public void BotaoIniciarJogo()
    {
        if (!telaInicialAberta) return;

        TocarSomConfirmacao();

        // Devolve o botão ao tamanho/cor normais antes de fechar.
        if (botaoIniciarRect != null)
            botaoIniciarRect.localScale = escalaBaseBotao;
        if (imagemBotao != null)
            imagemBotao.color = Color.white;

        telaInicialAberta = false;
        if (painelTelaInicial != null)
            painelTelaInicial.SetActive(false);

        if (PerfilManager.Instance != null)
            PerfilManager.Instance.CarregarPerfil();

        HUDXbox hud = FindFirstObjectByType<HUDXbox>();
        if (hud != null)
            hud.ForcarLobby();
    }

    private void TocarSomConfirmacao()
    {
        // Sem clipe próprio ligado, usa o som sintetizado do jogo.
        if (somCliqueIniciar == null)
        {
            SonsOrbit.Tocar(SonsOrbit.Som.Confirmar, 0.9f);
            return;
        }
        if (audioSource == null) return;

        if (somCliqueIniciar != null)
        {
            // Clipe próprio também respeita o "Volume dos efeitos"
            // das Opções (antes tocava sempre em 0,9, inclusive com
            // efeitos no mudo; o som sintetizado já respeitava).
            OpcoesOrbit.GarantirCarregado();
            audioSource.PlayOneShot(somCliqueIniciar,
                0.9f * OpcoesOrbit.volumeEfeitos);
            return;
        }

        int sampleRate = 44100;
        float duracao = 0.28f;
        int amostras = Mathf.CeilToInt(sampleRate * duracao);
        AudioClip clip = AudioClip.Create("Som_Iniciar", amostras, 1, sampleRate, false);
        float[] dados = new float[amostras];

        for (int i = 0; i < amostras; i++)
        {
            float t = (float)i / sampleRate;
            float prog = (float)i / amostras;
            float freq = Mathf.Lerp(420f, 880f, prog);
            float envelope = Mathf.Sin(prog * Mathf.PI) * (1f - prog * 0.4f);
            dados[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.35f * envelope;
        }

        clip.SetData(dados, 0);
        OpcoesOrbit.GarantirCarregado();
        audioSource.PlayOneShot(clip,
            0.9f * OpcoesOrbit.volumeEfeitos);
    }
}