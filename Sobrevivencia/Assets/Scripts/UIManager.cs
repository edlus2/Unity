using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Toda a interface é construída por código: menu inicial, HUD, menu de
/// construção, avisos de evento e tela de game over.
/// PONTO DE TROCA (modelos 3D): nada aqui — a UI é só texto e painéis.
/// Para trocar o visual, edite as cores/tamanhos neste arquivo.
/// </summary>
public class UIManager : MonoBehaviour
{
    private Font font;

    private GameObject menuPanel;
    private GameObject howToPanel;
    private GameObject hudPanel;
    private GameObject gameOverPanel;
    private GameObject buildPanel;

    private Image healthFill;
    private Image hungerFill;
    private Image thirstFill;
    private Text resourcesText;
    private Text clockText;
    private Text eventBannerText;
    private Text interactHintText;
    private Text gameOverReasonText;

    private float bannerTimer = 0f;
    private float hintTimer = 0f;

    public void Setup()
    {
        font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject canvasObj = new GameObject("Canvas");
        canvasObj.transform.SetParent(transform);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject eventObj = new GameObject("EventSystem");
        eventObj.transform.SetParent(transform);
        eventObj.AddComponent<EventSystem>();
        eventObj.AddComponent<StandaloneInputModule>();

        Transform canvasT = canvasObj.transform;
        menuPanel = CreatePanel(canvasT, "MenuPanel", new Color(0f, 0f, 0f, 0.85f), true);
        howToPanel = CreatePanel(canvasT, "HowToPanel", new Color(0f, 0f, 0f, 0.9f), false);
        hudPanel = CreatePanel(canvasT, "HUDPanel", new Color(0f, 0f, 0f, 0f), false);
        gameOverPanel = CreatePanel(canvasT, "GameOverPanel", new Color(0.1f, 0f, 0f, 0.85f), false);

        BuildMenu(menuPanel.transform);
        BuildHowTo(howToPanel.transform);
        BuildHUD(hudPanel.transform);
        BuildGameOver(gameOverPanel.transform);
    }

    void Update()
    {
        if (GameManager.Instance == null) return;

        if (bannerTimer > 0f)
        {
            bannerTimer -= Time.unscaledDeltaTime;
            if (bannerTimer <= 0f) eventBannerText.gameObject.SetActive(false);
        }
        if (hintTimer > 0f)
        {
            hintTimer -= Time.unscaledDeltaTime;
            if (hintTimer <= 0f) interactHintText.gameObject.SetActive(false);
        }

        if (GameManager.Instance.State != GameManager.GameState.Playing) return;

        SurvivalStats stats = GameManager.Instance.Stats;
        if (stats != null)
        {
            healthFill.fillAmount = stats.Health / stats.MaxHealth;
            hungerFill.fillAmount = stats.Hunger / 100f;
            thirstFill.fillAmount = stats.Thirst / 100f;
        }

        Inventory inv = GameManager.Instance.Inventory;
        if (inv != null)
        {
            resourcesText.text = string.Format("Madeira: {0}   Pedra: {1}   Comida: {2}   Água: {3}",
                inv.Wood, inv.Stone, inv.Food, inv.Water);
        }

        DayNightCycle dayNight = GameManager.Instance.DayNight;
        if (dayNight != null)
        {
            clockText.text = dayNight.GetClockText() + (dayNight.IsNight ? "  -  NOITE" : "  -  DIA");
        }

        BuildSystem build = GameManager.Instance.BuildSystem;
        if (build != null && buildPanel != null)
        {
            buildPanel.SetActive(build.IsBuilding);
        }
    }

    // ---------- Estados da tela ----------

    public void ShowMenu()
    {
        menuPanel.SetActive(true);
        howToPanel.SetActive(false);
        hudPanel.SetActive(false);
        gameOverPanel.SetActive(false);
    }

    public void ShowHUD()
    {
        menuPanel.SetActive(false);
        howToPanel.SetActive(false);
        hudPanel.SetActive(true);
        gameOverPanel.SetActive(false);
    }

    public void ShowGameOver(string reason)
    {
        hudPanel.SetActive(false);
        menuPanel.SetActive(false);
        gameOverReasonText.text = reason;
        gameOverPanel.SetActive(true);
    }

    public void ShowEventBanner(string text)
    {
        eventBannerText.text = text;
        eventBannerText.gameObject.SetActive(true);
        bannerTimer = 4f;
    }

    public void ShowInteractHint(string text)
    {
        interactHintText.text = text;
        interactHintText.gameObject.SetActive(true);
        hintTimer = 2f;
    }

    // ---------- Menu inicial ----------

    private void BuildMenu(Transform parent)
    {
        MakeText(parent, "Titulo", "SOBREVIVÊNCIA NA FLORESTA", 46, Color.white,
            new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f), Vector2.zero, new Vector2(1000f, 70f));
        MakeText(parent, "Subtitulo", "Seu avião caiu na floresta. Junte recursos, construa sua casa\n e sobreviva às noites — zumbis, ETs e lobos estão à espreita.", 20, new Color(0.85f, 0.85f, 0.85f),
            new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(900f, 60f));

        MakeButton(parent, "BtnIniciar", "INICIAR JOGO", new Vector2(0.5f, 0.55f), new Vector2(320f, 60f),
            () => GameManager.Instance.StartGame());
        MakeButton(parent, "BtnComoJogar", "COMO JOGAR", new Vector2(0.5f, 0.43f), new Vector2(320f, 60f),
            () => { menuPanel.SetActive(false); howToPanel.SetActive(true); });
        MakeButton(parent, "BtnSair", "SAIR", new Vector2(0.5f, 0.31f), new Vector2(320f, 60f),
            () => GameManager.Instance.QuitGame());
    }

    private void BuildHowTo(Transform parent)
    {
        MakeText(parent, "Titulo", "COMO JOGAR", 36, Color.white,
            new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f), Vector2.zero, new Vector2(600f, 50f));
        Text t = MakeText(parent, "Texto", "OBJETIVO: sobreviva o máximo de noites possível.\n\n" +
            "WASD / Setas - mover    |    Mouse - olhar    |    Shift - correr\n" +
            "E - coletar (madeira, pedra, frutas, água)\n" +
            "Clique - atacar com o machado (também derruba árvores e pedras)\n" +
            "Q - comer    |    R - beber\n" +
            "B - modo construir    |    1 a 4 - escolher peça    |    R - girar peça\n" +
            "Clique (construindo) - colocar a peça    |    Botão direito - sair do modo\n" +
            "Esc - voltar ao menu\n\n" +
            "CONSTRUÇÃO: parede de madeira (5 madeira) | parede de pedra (8 pedra)\n" +
            "chão (4 madeira) | telhado (6 madeira). Muros têm HP e os inimigos\n" +
            "os atacam — construa proteção antes da noite!\n\n" +
            "EVENTOS DA NOITE: Ataque Zumbi, Invasão ET e Matilha de Lobos.\n" +
            "Sobreviver à noite dá +2 comida e +2 água.", 18, Color.white,
            new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.55f), Vector2.zero, new Vector2(900f, 420f));
        t.alignment = TextAnchor.UpperLeft;
        MakeButton(parent, "BtnVoltar", "VOLTAR", new Vector2(0.5f, 0.12f), new Vector2(300f, 55f),
            () => { howToPanel.SetActive(false); menuPanel.SetActive(true); });
    }

    // ---------- HUD ----------

    private void BuildHUD(Transform parent)
    {
        healthFill = MakeBar(parent, "BarraVida", new Color(0.8f, 0.15f, 0.15f), new Vector2(195f, -28f), "VIDA");
        hungerFill = MakeBar(parent, "BarraFome", new Color(0.9f, 0.6f, 0.1f), new Vector2(195f, -56f), "FOME");
        thirstFill = MakeBar(parent, "BarraSede", new Color(0.15f, 0.5f, 0.9f), new Vector2(195f, -84f), "SEDE");

        clockText = MakeText(parent, "Relogio", "Dia 1 - 08:00", 20, Color.white,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, -30f), new Vector2(280f, 30f));
        clockText.alignment = TextAnchor.MiddleRight;

        resourcesText = MakeText(parent, "Recursos", "Madeira: 0   Pedra: 0   Comida: 0   Água: 0", 18, Color.white,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(320f, 30f), new Vector2(620f, 30f));
        resourcesText.alignment = TextAnchor.MiddleLeft;

        eventBannerText = MakeText(parent, "Evento", "", 36, Color.yellow,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(1000f, 50f));
        eventBannerText.gameObject.SetActive(false);

        MakeText(parent, "Mira", "+", 28, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));

        interactHintText = MakeText(parent, "Dica", "", 18, Color.white,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(600f, 30f));
        interactHintText.gameObject.SetActive(false);

        // Painel de construção (só aparece no modo construir).
        buildPanel = CreatePanel(parent, "PainelConstrucao", new Color(0f, 0f, 0f, 0.7f), false);
        RectTransform bp = buildPanel.GetComponent<RectTransform>();
        bp.anchorMin = new Vector2(0.5f, 0f);
        bp.anchorMax = new Vector2(0.5f, 0f);
        bp.anchoredPosition = new Vector2(0f, 80f);
        bp.sizeDelta = new Vector2(760f, 110f);
        MakeText(buildPanel.transform, "TituloConstruir", "MODO CONSTRUIR", 20, Color.yellow,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(400f, 26f));
        MakeText(buildPanel.transform, "Pecas", "1 - Parede de Madeira (5 madeira)    2 - Parede de Pedra (8 pedra)\n3 - Chão (4 madeira)    4 - Telhado (6 madeira)", 16, Color.white,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(720f, 44f));
        MakeText(buildPanel.transform, "DicaConstruir", "Clique: colocar  |  R: girar  |  B ou botão direito: sair", 15, new Color(0.8f, 0.8f, 0.8f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(720f, 22f));
    }

    // ---------- Game over ----------

    private void BuildGameOver(Transform parent)
    {
        MakeText(parent, "Titulo", "VOCÊ NÃO SOBREVIVEU", 44, new Color(0.9f, 0.2f, 0.2f),
            new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(900f, 60f));
        gameOverReasonText = MakeText(parent, "Motivo", "", 20, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 40f));
        MakeButton(parent, "BtnDeNovo", "JOGAR DE NOVO", new Vector2(0.5f, 0.38f), new Vector2(320f, 60f),
            () => GameManager.Instance.RestartGame());
        MakeButton(parent, "BtnMenu", "MENU INICIAL", new Vector2(0.5f, 0.26f), new Vector2(320f, 60f),
            () => GameManager.Instance.ReturnToMenu());
    }

    // ---------- Utilidades de UI ----------

    private GameObject CreatePanel(Transform parent, string name, Color color, bool active)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
        Image img = go.AddComponent<Image>();
        img.color = color;
        go.SetActive(active);
        return go;
    }

    private Text MakeText(Transform parent, string name, string content, int fontSize, Color color,
        Vector2 anchor, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        Text text = go.AddComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.color = color;
        text.text = content;
        text.alignment = TextAnchor.MiddleCenter;
        return text;
    }

    private Button MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
        Image img = go.AddComponent<Image>();
        img.color = new Color(0.15f, 0.2f, 0.25f, 1f);
        Button btn = go.AddComponent<Button>();
        btn.onClick.AddListener(onClick);

        GameObject labelObj = new GameObject("Label");
        labelObj.transform.SetParent(go.transform);
        RectTransform lrt = labelObj.AddComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.anchoredPosition = Vector2.zero;
        lrt.sizeDelta = Vector2.zero;
        Text text = labelObj.AddComponent<Text>();
        text.font = font;
        text.fontSize = 24;
        text.color = Color.white;
        text.text = label;
        text.alignment = TextAnchor.MiddleCenter;
        return btn;
    }

    private Image MakeBar(Transform parent, string name, Color fillColor, Vector2 anchoredPos, string label)
    {
        MakeText(parent, name + "Label", label, 16, Color.white,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(45f, anchoredPos.y), new Vector2(80f, 22f));

        GameObject bg = new GameObject(name + "Bg");
        bg.transform.SetParent(parent);
        RectTransform brt = bg.AddComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 1f);
        brt.anchorMax = new Vector2(0f, 1f);
        brt.anchoredPosition = anchoredPos;
        brt.sizeDelta = new Vector2(200f, 20f);
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.6f);

        GameObject fillObj = new GameObject(name + "Fill");
        fillObj.transform.SetParent(bg.transform);
        RectTransform frt = fillObj.AddComponent<RectTransform>();
        frt.anchorMin = Vector2.zero;
        frt.anchorMax = Vector2.one;
        frt.anchoredPosition = Vector2.zero;
        frt.sizeDelta = Vector2.zero;
        Image fill = fillObj.AddComponent<Image>();
        fill.color = fillColor;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 1f;
        return fill;
    }
}
