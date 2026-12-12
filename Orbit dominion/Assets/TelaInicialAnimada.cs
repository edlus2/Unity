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
            escalaBaseBotao = botaoIniciarRect.localScale;
            ConfigurarBordaETextoBotao();
        }

        Canvas c = GetComponentInParent<Canvas>();
        if (c == null) c = FindFirstObjectByType<Canvas>();
        if (c != null && c.renderMode != RenderMode.ScreenSpaceOverlay)
            camCanvas = c.worldCamera;

        audioSource = gameObject.GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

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
        textoDicaUI.fontSize = 18;
        textoDicaUI.fontStyle = FontStyle.Bold;
        textoDicaUI.alignment = TextAnchor.MiddleCenter;
        textoDicaUI.color = new Color(0.75f, 0.96f, 1f, 1f);
        textoDicaUI.raycastTarget = false;

        Shadow sombra = objTexto.GetComponent<Shadow>();
        sombra.effectColor = new Color(0f, 0f, 0f, 0.9f);
        sombra.effectDistance = new Vector2(2f, -2f);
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

        if (imagemFundo != null)
            container.transform.SetSiblingIndex(imagemFundo.GetSiblingIndex() + 1);

        Sprite spriteBrilho = CriarSpriteBrilhoSuave();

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
                float fator = 1f + extraHover + Mathf.Sin(Time.unscaledTime * velocidadePulso) * ampAtual;
                botaoIniciarRect.localScale = escalaBaseBotao * fator;
            }

            if (imagemBotao != null)
            {
                imagemBotao.color = focado ? new Color(1f, 1f, 1f, 1f) : new Color(0.92f, 0.96f, 1f, 0.96f);
            }

            if (Input.GetMouseButtonDown(0) && mouseEmCima)
            {
                BotaoIniciarJogo();
                return;
            }
        }

        // 3. Texto abaixo do botão piscando suavemente
        if (textoDicaUI != null)
        {
            float alphaTexto = 0.45f + 0.55f * ((Mathf.Sin(Time.unscaledTime * 3.5f) + 1f) * 0.5f);
            textoDicaUI.color = new Color(0.75f, 0.96f, 1f, alphaTexto);
        }

        // 4. Anima os brilhos suaves da tela
        if (brilhosImg != null)
        {
            for (int i = 0; i < brilhosImg.Length; i++)
            {
                if (brilhosImg[i] == null) continue;
                float onda = (Mathf.Sin(Time.unscaledTime * brilhosVelocidade[i] + brilhosFase[i]) + 1f) * 0.5f;
                float alphaSuave = Mathf.Pow(onda, 2f) * corBrilho.a;
                brilhosImg[i].color = new Color(corBrilho.r, corBrilho.g, corBrilho.b, alphaSuave);
            }
        }
    }

    public void BotaoIniciarJogo()
    {
        if (!telaInicialAberta) return;

        TocarSomConfirmacao();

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