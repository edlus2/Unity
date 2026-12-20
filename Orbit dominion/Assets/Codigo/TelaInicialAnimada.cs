using UnityEngine;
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

    void Awake()
    {
        telaInicialAberta = true;
        OpcoesOrbit.GarantirCarregado();
        SonsOrbit.IniciarMusica();
    }

    void Start()
    {
        if (painelTelaInicial != null)
            painelTelaInicial.SetActive(true);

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
            botaoIniciarRect.anchorMin = new Vector2(0.5f, 0.5f);
            botaoIniciarRect.anchorMax = new Vector2(0.5f, 0.5f);
            botaoIniciarRect.pivot = new Vector2(0.5f, 0.5f);
            botaoIniciarRect.anchoredPosition = new Vector2(0f, -290f);
            escalaBaseBotao = botaoIniciarRect.localScale;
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
    }

    private Image imagemBotao;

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
            return;
        }

        GameObject objTexto = new GameObject("Texto_Aperte_Iniciar", typeof(RectTransform), typeof(Text), typeof(Shadow));
        objTexto.transform.SetParent(pai, false);

        RectTransform rt = objTexto.GetComponent<RectTransform>();
        rt.anchorMin = botaoIniciarRect.anchorMin;
        rt.anchorMax = botaoIniciarRect.anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(520f, 36f);
        rt.anchoredPosition = botaoIniciarRect.anchoredPosition + new Vector2(0f, -(botaoIniciarRect.sizeDelta.y * 0.5f + 26f));

        textoDicaUI = objTexto.GetComponent<Text>();
        textoDicaUI.text = textoAbaixoBotao;
        textoDicaUI.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textoDicaUI.fontSize = Mathf.RoundToInt(18f * OpcoesOrbit.FatorTexto);
        textoDicaUI.fontStyle = FontStyle.Bold;
        textoDicaUI.alignment = TextAnchor.MiddleCenter;
        textoDicaUI.color = new Color(0.75f, 0.96f, 1f, 1f);
        textoDicaUI.raycastTarget = false;

        Shadow sombra = objTexto.GetComponent<Shadow>();
        sombra.effectColor = new Color(0f, 0f, 0f, 0.9f);
        sombra.effectDistance = new Vector2(2f, -2f);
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
            if (imgBotao != null && imgBotao.sprite == null)
            {
                Sprite botao = CarregarSpriteLobby("Botoa_inicio");
                if (botao != null) imgBotao.sprite = botao;
            }
        }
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
        rt.anchorMin = botaoIniciarRect.anchorMin;
        rt.anchorMax = botaoIniciarRect.anchorMax;
        rt.pivot = botaoIniciarRect.pivot;
        rt.anchoredPosition = botaoIniciarRect.anchoredPosition;
        rt.sizeDelta = new Vector2(
            Mathf.Max(botaoIniciarRect.sizeDelta.x, 120f) * 1.45f,
            Mathf.Max(botaoIniciarRect.sizeDelta.y, 48f) * 2.1f);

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

    void Update()
    {
        if (painelTelaInicial != null && painelTelaInicial.activeSelf != telaInicialAberta)
            painelTelaInicial.SetActive(telaInicialAberta);

        if (!telaInicialAberta) return;

        // Detecta se o jogador mexeu no controle ou no mouse
        if (Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.2f || Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.2f || Input.GetKeyDown(KeyCode.JoystickButton0))
            usandoControle = true;
        else if (Mathf.Abs(Input.GetAxisRaw("Mouse X")) > 0.05f || Mathf.Abs(Input.GetAxisRaw("Mouse Y")) > 0.05f)
            usandoControle = false;

        // 1. Iniciar pelo Teclado (Enter) ou Controle Xbox (Botão A)
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.JoystickButton0))
        {
            BotaoIniciarJogo();
            return;
        }

        // 2. Pulso suave único no próprio botão (sem duplicar imagem)
        if (botaoIniciarRect != null)
        {
            bool mouseEmCima = RectTransformUtility.RectangleContainsScreenPoint(botaoIniciarRect, Input.mousePosition, camCanvas);
            bool focado = mouseEmCima || usandoControle;

            if (pulsarBotao)
            {
                float extraHover = focado ? 0.04f : 0f;
                float ampAtual = focado ? (amplitudePulso * 1.3f) : amplitudePulso;
                if (OpcoesOrbit.reduzirTremida) ampAtual *= 0.35f;
                float velocidadeAtual = OpcoesOrbit.reduzirTremida
                    ? velocidadePulso * 0.6f
                    : velocidadePulso;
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
                    : 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 3f);
                float alphaBrilho = (focado ? 0.55f : 0.22f) * pulsoBrilho
                    * (reduzir ? 0.45f : 1f)
                    * (OpcoesOrbit.qualidadeGrafica <= 0 ? 0.7f : 1f);
                imagemBrilhoBotao.color = focado
                    ? new Color(1f, 0.88f, 0.40f, alphaBrilho)
                    : new Color(0.35f, 0.90f, 1f, alphaBrilho);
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
            audioSource.PlayOneShot(somCliqueIniciar, 0.9f);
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
        audioSource.PlayOneShot(clip, 0.9f);
    }
}