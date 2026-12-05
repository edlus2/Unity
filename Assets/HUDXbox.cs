using System.Collections.Generic;
using UnityEngine;

public class HUDXbox : MonoBehaviour
{
    public enum TelaMenu { Titulo, Lobby, EscolherModo, PrepBatalhaLivre, PrepCampanha, PrepSobrevivencia, Bolsa, Loja }
    public TelaMenu telaAtual = TelaMenu.Titulo;

    [Header("Imagens de Fundo Opcionais (Arraste PNG/JPG aqui)")]
    public Texture2D imagemFundoTitulo;
    public Texture2D imagemFundoMenus;

    [Header("Botões Personalizados do Lobby")]
    public Texture2D texBotaoPlay;
    public Texture2D texBotaoBag;
    public Texture2D texBotaoShop;

    [Header("Ícones dos Itens da Loja e Bolsa (Arraste PNGs aqui quando quiser)")]
    public Texture2D[] iconesPersonagens = new Texture2D[10];
    public Texture2D[] iconesSoldados = new Texture2D[10];
    public Texture2D[] iconesSkins = new Texture2D[10];

    private int abaBolsa = 0; // 0 = Personagem, 1 = Soldados, 2 = Skins
    private int abaLoja = 0;  // 0 = Personagem, 1 = Soldados, 2 = Skins
    private int slotBolsaSelecionado = 0;
    private int slotAbertoParaTroca = -1;

    // Estado da janela de confirmação de compra na Loja
    private bool confirmandoCompra = false;
    private int compraTipoAba = 0; // 0 = Personagem, 1 = Soldado, 2 = Skin
    private int compraItemId = -1;
    private string compraItemNome = "";
    private int compraItemPreco = 0;

    private int difSelecionada = 0;
    private int mapaLivreSelecionado = 0;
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
    private bool estilosCriados = false;

    private Vector3[] estrelas;
    private Vector2[] posicoesBrilho;
    private float[] velocidadesBrilho;
    private const int QtdBrilhosLobby = 24;
    private int indiceBotaoLobby = 0; // 0 = PLAY, 1 = BAG, 2 = SHOP
    private float tempoProximoNavLobby = 0f;
    private Vector3 ultimaPosMouseLobby;

    void Start()
    {
        InicializarBrilhosLobby();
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
        telaAtual = TelaMenu.Lobby;
        if (GameManager.Instance != null) GameManager.Instance.AtualizarVisualVitrineLider();
    }

    void Update()
    {
        if (TelaInicialAnimada.telaInicialAberta) return;

        if (GameManager.Instance == null) return;

        if (!GameManager.Instance.JogoEstaAtivo() && !jogoPausado)
        {
            if (GameManager.Instance.PartidaJaTerminou())
            {
                if (Input.GetKeyDown(KeyCode.JoystickButton0) || Input.GetKeyDown(KeyCode.Return))
                    GameManager.Instance.VoltarAoLobby();
                return;
            }

            if (telaAtual == TelaMenu.Lobby)
            {
                float eixoY = Input.GetAxisRaw("Vertical");
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) eixoY = 1f;
                if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) eixoY = -1f;

                if (Mathf.Abs(eixoY) > 0.35f && Time.unscaledTime >= tempoProximoNavLobby)
                {
                    if (eixoY > 0f)
                        indiceBotaoLobby = (indiceBotaoLobby + 2) % 3;
                    else
                        indiceBotaoLobby = (indiceBotaoLobby + 1) % 3;

                    tempoProximoNavLobby = Time.unscaledTime + 0.22f;
                }

                if (Input.GetKeyDown(KeyCode.JoystickButton0) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    if (indiceBotaoLobby == 0)
                        telaAtual = TelaMenu.EscolherModo;
                    else if (indiceBotaoLobby == 1)
                    {
                        abaBolsa = 0;
                        scrollPos = Vector2.zero;
                        telaAtual = TelaMenu.Bolsa;
                    }
                    else if (indiceBotaoLobby == 2)
                    {
                        abaLoja = 0;
                        confirmandoCompra = false;
                        scrollPos = Vector2.zero;
                        telaAtual = TelaMenu.Loja;
                    }
                    return;
                }
            }

            if (telaAtual == TelaMenu.Titulo && (Input.GetKeyDown(KeyCode.JoystickButton0) || Input.GetKeyDown(KeyCode.Return)))
            {
                GarantirPerfil().CarregarPerfil();
                telaAtual = TelaMenu.Lobby;
                GameManager.Instance.AtualizarVisualVitrineLider();
            }
            else if (telaAtual != TelaMenu.Titulo && telaAtual != TelaMenu.Lobby && (Input.GetKeyDown(KeyCode.JoystickButton1) || Input.GetKeyDown(KeyCode.Escape)))
            {
                if (confirmandoCompra) confirmandoCompra = false;
                else if (slotAbertoParaTroca >= 0) slotAbertoParaTroca = -1;
                else if (telaAtual == TelaMenu.PrepBatalhaLivre || telaAtual == TelaMenu.PrepCampanha || telaAtual == TelaMenu.PrepSobrevivencia)
                    telaAtual = TelaMenu.EscolherModo;
                else
                    telaAtual = TelaMenu.Lobby;
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7))
        {
            AlternarPausa();
        }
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

        texBranca = new Texture2D(1, 1);
        texBranca.SetPixel(0, 0, Color.white);
        texBranca.Apply();

        // Textura radial suave para os brilhos do hangar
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

        estrelas = new Vector3[90];
        Random.State estadoAnterior = Random.state;
        Random.InitState(42);
        for (int i = 0; i < estrelas.Length; i++)
        {
            estrelas[i] = new Vector3(Random.value, Random.value, Random.Range(1.5f, 4.5f));
        }
        Random.state = estadoAnterior;

        estiloTitulo = new GUIStyle(GUI.skin.box);
        estiloTitulo.fontSize = 15;
        estiloTitulo.fontStyle = FontStyle.Bold;
        estiloTitulo.normal.textColor = Color.white;

        estiloHeaderTexto = new GUIStyle(GUI.skin.label);
        estiloHeaderTexto.fontSize = 15;
        estiloHeaderTexto.fontStyle = FontStyle.Bold;
        estiloHeaderTexto.alignment = TextAnchor.MiddleCenter;
        estiloHeaderTexto.normal.textColor = Color.white;

        estiloLogoPrincipal = new GUIStyle(GUI.skin.label);
        estiloLogoPrincipal.fontSize = 54;
        estiloLogoPrincipal.fontStyle = FontStyle.Bold;
        estiloLogoPrincipal.alignment = TextAnchor.MiddleCenter;
        estiloLogoPrincipal.normal.textColor = Color.white;

        estiloLogoSubtitulo = new GUIStyle(GUI.skin.label);
        estiloLogoSubtitulo.fontSize = 24;
        estiloLogoSubtitulo.fontStyle = FontStyle.Bold;
        estiloLogoSubtitulo.alignment = TextAnchor.MiddleCenter;
        estiloLogoSubtitulo.normal.textColor = new Color(0.25f, 0.90f, 1f);

        estiloPiscando = new GUIStyle(GUI.skin.label);
        estiloPiscando.fontSize = 18;
        estiloPiscando.fontStyle = FontStyle.Bold;
        estiloPiscando.alignment = TextAnchor.MiddleCenter;
        estiloPiscando.normal.textColor = new Color(1f, 0.92f, 0.35f);

        estiloCardNormal = new GUIStyle(GUI.skin.box);
        estiloCardNormal.fontSize = 13;
        estiloCardNormal.alignment = TextAnchor.MiddleCenter;
        estiloCardNormal.normal.textColor = Color.white;

        estiloCardSelecionado = new GUIStyle(GUI.skin.box);
        estiloCardSelecionado.fontSize = 13;
        estiloCardSelecionado.fontStyle = FontStyle.Bold;
        estiloCardSelecionado.alignment = TextAnchor.MiddleCenter;
        estiloCardSelecionado.normal.textColor = Color.yellow;

        estiloCardComprado = new GUIStyle(GUI.skin.box);
        estiloCardComprado.fontSize = 12;
        estiloCardComprado.fontStyle = FontStyle.Bold;
        estiloCardComprado.alignment = TextAnchor.MiddleCenter;
        estiloCardComprado.normal.textColor = new Color(0.65f, 0.65f, 0.65f);

        estiloCardEquipado = new GUIStyle(GUI.skin.box);
        estiloCardEquipado.fontSize = 12;
        estiloCardEquipado.fontStyle = FontStyle.Bold;
        estiloCardEquipado.alignment = TextAnchor.MiddleCenter;
        estiloCardEquipado.normal.textColor = new Color(0.25f, 1f, 0.45f);

        estiloPoderPronto = new GUIStyle(GUI.skin.box);
        estiloPoderPronto.fontSize = 14;
        estiloPoderPronto.fontStyle = FontStyle.Bold;
        estiloPoderPronto.alignment = TextAnchor.MiddleCenter;
        estiloPoderPronto.normal.textColor = Color.green;

        estiloPoderRecarga = new GUIStyle(GUI.skin.box);
        estiloPoderRecarga.fontSize = 14;
        estiloPoderRecarga.alignment = TextAnchor.MiddleCenter;
        estiloPoderRecarga.normal.textColor = Color.gray;

        estiloPainel = new GUIStyle(GUI.skin.box);
        estiloPainel.fontSize = 19;
        estiloPainel.fontStyle = FontStyle.Bold;
        estiloPainel.alignment = TextAnchor.UpperCenter;
        estiloPainel.normal.textColor = Color.white;

        estiloPainelTransparente = new GUIStyle(GUI.skin.label);
        estiloPainelTransparente.fontSize = 20;
        estiloPainelTransparente.fontStyle = FontStyle.Bold;
        estiloPainelTransparente.alignment = TextAnchor.UpperCenter;
        estiloPainelTransparente.normal.textColor = Color.white;

        estiloBotaoGrande = new GUIStyle(GUI.skin.button);
        estiloBotaoGrande.fontSize = 16;
        estiloBotaoGrande.fontStyle = FontStyle.Bold;
    }

    public void AlternarPausa()
    {
        jogoPausado = !jogoPausado;
        Time.timeScale = jogoPausado ? 0f : 1f;
    }

    void OnGUI()
    {
        if (TelaInicialAnimada.telaInicialAberta) return;

        if (GameManager.Instance == null) return;
        PerfilManager perfil = GarantirPerfil();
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

        // SE O JOGO NÃO ESTIVER ATIVO, ESTAMOS NOS MENUS (LOBBY, BOLSA, LOJA)
        if (!GameManager.Instance.JogoEstaAtivo() && !GameManager.Instance.PartidaJaTerminou() && !jogoPausado)
        {
            if (imagemFundoMenus != null && telaAtual != TelaMenu.Titulo)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(0f, 0f, w, h), imagemFundoMenus, ScaleMode.ScaleAndCrop);
                DesenharBrilhosHangar(w, h);
            }
            else if (telaAtual != TelaMenu.Titulo)
            {
                DesenharFundoEspacial(w, h, null, false);
            }

            DesenharMenusPrincipais(w, h, perfil);

            GUI.matrix = matrizAnterior;
            return;
        }

        if (GameManager.Instance.PartidaJaTerminou())
        {
            float largFim = 680f;
            float altFim = 300f;
            Rect boxFim = new Rect((w - largFim) / 2f, (h - altFim) / 2f, largFim, altFim);
            GUI.Box(boxFim, "\nRESULTADO DA BATALHA\n\n" + GameManager.Instance.ObterMensagemFinal(), estiloPainel);

            if (GUI.Button(new Rect(boxFim.x + 190f, boxFim.y + 210f, 300f, 55f), "VOLTAR AO LOBBY [A / Enter]", estiloBotaoGrande))
            {
                GameManager.Instance.VoltarAoLobby();
            }
            GUI.matrix = matrizAnterior;
            return;
        }

        DesenharHUDBatalha(w, h, perfil);
        LiderController lider = FindFirstObjectByType<LiderController>();
        if (lider == null) return;
        GUI.matrix = matrizAnterior;
    }

    private void DesenharBrilhosHangar(float w, float h)
    {
        if (posicoesBrilho == null || texBrilhoCircular == null) return;

        Color corAnterior = GUI.color;

        // 1. Pulso suave no projetor holográfico central (centro-direita do hangar)
        float pulsoHolograma = 0.14f + 0.12f * Mathf.Sin(Time.unscaledTime * 2.4f);
        GUI.color = new Color(0.25f, 0.92f, 1f, pulsoHolograma);
        GUI.DrawTexture(new Rect(w * 0.56f, h * 0.42f, w * 0.28f, h * 0.36f), texBrilhoCircular);

        // 2. Pontos de brilho e faíscas aparecendo e sumindo suavemente
        for (int i = 0; i < QtdBrilhosLobby; i++)
        {
            float onda = (Mathf.Sin(Time.unscaledTime * velocidadesBrilho[i] + i * 1.37f) + 1f) * 0.5f;
            float alpha = Mathf.Pow(onda, 2.0f) * 0.75f;
            float tamanho = (i % 3 == 0) ? 18f : 11f;

            if (i % 4 == 0)
                GUI.color = new Color(1f, 0.75f, 0.25f, alpha * 0.8f); // Faísca dourada sutil
            else
                GUI.color = new Color(0.35f, 0.95f, 1f, alpha); // Brilho ciano sci-fi

            float px = posicoesBrilho[i].x * w - (tamanho * 0.5f);
            float py = posicoesBrilho[i].y * h - (tamanho * 0.5f);
            GUI.DrawTexture(new Rect(px, py, tamanho, tamanho), texBrilhoCircular);
        }

        GUI.color = corAnterior;
    }

    private bool DesenharBotaoImagem(Rect area, Texture2D textura, string textoFallback, int indiceBotao)
    {
        bool mouseMexeu = (Input.mousePosition - ultimaPosMouseLobby).sqrMagnitude > 1f;
        bool hoverMouse = area.Contains(Event.current.mousePosition);

        if (hoverMouse && mouseMexeu)
            indiceBotaoLobby = indiceBotao;

        bool selecionado = (indiceBotaoLobby == indiceBotao);

        if (textura == null)
        {
            bool clicouFallback = GUI.Button(area, textoFallback, estiloBotaoGrande);
            if (selecionado)
                DesenharBordaRetangulo(new Rect(area.x - 3f, area.y - 3f, area.width + 6f, area.height + 6f), new Color(0.25f, 0.95f, 1f, 1f), 3f);
            return clicouFallback;
        }

        Color corAnterior = GUI.color;
        GUI.color = selecionado ? new Color(1.22f, 1.22f, 1.22f, 1f) : Color.white;
        GUI.DrawTexture(area, textura, ScaleMode.ScaleToFit);

        // Desenha borda brilhante pulsante indicando em qual botão o mouse ou controle está
        if (selecionado && texBranca != null)
        {
            float pulso = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f);
            Color corBorda = new Color(0.25f, 0.95f, 1f, pulso);
            Rect rBorda = new Rect(area.x - 4f, area.y - 4f, area.width + 8f, area.height + 8f);
            DesenharBordaRetangulo(rBorda, corBorda, 3f);

            // Cantoneiras de destaque sci-fi nos 4 cantos
            GUI.color = new Color(0.65f, 1f, 1f, 1f);
            float canto = 14f;
            float esp = 4f;
            GUI.DrawTexture(new Rect(rBorda.x, rBorda.y, canto, esp), texBranca);
            GUI.DrawTexture(new Rect(rBorda.x, rBorda.y, esp, canto), texBranca);
            GUI.DrawTexture(new Rect(rBorda.x + rBorda.width - canto, rBorda.y, canto, esp), texBranca);
            GUI.DrawTexture(new Rect(rBorda.x + rBorda.width - esp, rBorda.y, esp, canto), texBranca);
            GUI.DrawTexture(new Rect(rBorda.x, rBorda.y + rBorda.height - esp, canto, esp), texBranca);
            GUI.DrawTexture(new Rect(rBorda.x, rBorda.y + rBorda.height - canto, esp, canto), texBranca);
            GUI.DrawTexture(new Rect(rBorda.x + rBorda.width - canto, rBorda.y + rBorda.height - esp, canto, esp), texBranca);
            GUI.DrawTexture(new Rect(rBorda.x + rBorda.width - esp, rBorda.y + rBorda.height - canto, esp, canto), texBranca);
        }

        GUI.color = corAnterior;
        return GUI.Button(area, GUIContent.none, GUIStyle.none);
    }

    private void DesenharFundoEspacial(float w, float h, Texture2D imagemCustom, bool mostrarGradeTatica)
    {
        if (imagemCustom != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0f, 0f, w, h), imagemCustom, ScaleMode.ScaleAndCrop);
            GUI.color = new Color(0.02f, 0.04f, 0.08f, 0.42f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), texBranca);
            GUI.color = Color.white;
            return;
        }

        GUI.color = new Color(0.04f, 0.06f, 0.13f, 1f);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), texBranca);

        GUI.color = new Color(0.08f, 0.16f, 0.30f, 0.55f);
        GUI.DrawTexture(new Rect(0f, h * 0.25f, w, h * 0.50f), texBranca);

        GUI.color = new Color(0.18f, 0.08f, 0.28f, 0.35f);
        GUI.DrawTexture(new Rect(w * 0.15f, h * 0.10f, w * 0.70f, h * 0.40f), texBranca);

        if (estrelas != null)
        {
            for (int i = 0; i < estrelas.Length; i++)
            {
                float brilho = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * estrelas[i].z + i));
                float tam = (i % 4 == 0) ? 3f : 2f;
                GUI.color = new Color(0.85f, 0.95f, 1f, brilho);
                GUI.DrawTexture(new Rect(estrelas[i].x * w, estrelas[i].y * h, tam, tam), texBranca);
            }
        }

        if (mostrarGradeTatica)
        {
            float horizonteY = h * 0.66f;
            GUI.color = new Color(0.05f, 0.12f, 0.22f, 0.85f);
            GUI.DrawTexture(new Rect(0f, horizonteY, w, h - horizonteY), texBranca);

            GUI.color = new Color(0.15f, 0.75f, 1f, 0.28f);
            GUI.DrawTexture(new Rect(0f, horizonteY, w, 2f), texBranca);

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

    private void DesenharTextoComSombra(Rect pos, string texto, GUIStyle estilo)
    {
        Color corOriginal = estilo.normal.textColor;
        estilo.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
        GUI.Label(new Rect(pos.x + 3f, pos.y + 3f, pos.width, pos.height), texto, estilo);
        estilo.normal.textColor = corOriginal;
        GUI.Label(pos, texto, estilo);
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

    private void DesenharMenusPrincipais(float w, float h, PerfilManager perfil)
    {
        if (telaAtual == TelaMenu.Titulo)
        {
            DesenharFundoEspacial(w, h, imagemFundoTitulo, true);

            Rect moldura = new Rect((w - 760f) / 2f, (h - 420f) / 2f, 760f, 420f);
            GUI.color = new Color(0.04f, 0.08f, 0.16f, 0.78f);
            GUI.DrawTexture(moldura, texBranca);
            DesenharBordaRetangulo(moldura, new Color(0.20f, 0.85f, 1f, 0.85f), 3f);

            DesenharTextoComSombra(new Rect(moldura.x, moldura.y + 42f, moldura.width, 70f), "ORBIT DOMINION", estiloLogoPrincipal);
            DesenharTextoComSombra(new Rect(moldura.x, moldura.y + 112f, moldura.width, 40f), "ETs  &  MUTANTES", estiloLogoSubtitulo);

            GUI.Label(new Rect(moldura.x + 60f, moldura.y + 165f, moldura.width - 120f, 30f),
                "Ação • Estratégia em Tempo Real • Conquista de Bases", estiloCardNormal);

            if (GUI.Button(new Rect((w - 320f) / 2f, moldura.y + 225f, 320f, 68f), "►  INICIAR JOGO  ◄", estiloBotaoGrande))
            {
                perfil.CarregarPerfil();
                telaAtual = TelaMenu.Lobby;
                GameManager.Instance.AtualizarVisualVitrineLider();
            }

            float alphaPisca = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.5f));
            estiloPiscando.normal.textColor = new Color(1f, 0.92f, 0.35f, alphaPisca);
            GUI.Label(new Rect(moldura.x, moldura.y + 315f, moldura.width, 35f),
                "Pressione [A] no Controle Xbox ou [ENTER] no Teclado", estiloPiscando);

            GUI.Label(new Rect(moldura.x + 20f, moldura.y + moldura.height - 32f, moldura.width - 40f, 24f),
                "v1.0  •  Suporte Controle Xbox & Teclado/Mouse", estiloCardNormal);
            return;
        }

        // Barra Superior Translúcida (Header sci-fi)
        Color corAntesHeader = GUI.color;
        if (texBranca != null)
        {
            GUI.color = new Color(0.03f, 0.08f, 0.14f, 0.72f);
            GUI.DrawTexture(new Rect(40f, 14f, w - 80f, 42f), texBranca);

            GUI.color = new Color(0.20f, 0.85f, 1f, 0.85f);
            GUI.DrawTexture(new Rect(40f, 55f, w - 80f, 2f), texBranca);
        }
        GUI.color = corAntesHeader;

        DadosLider liderEq = perfil.ObterLiderEquipado();
        DadosSkin skinEq = perfil.ObterSkinEquipada();
        GUI.Label(new Rect(55f, 15f, w - 110f, 40f),
            "MOEDAS: " + perfil.moedas + "   |   PERSONAGEM: " + liderEq.nome + "   |   SKIN: " + skinEq.nome + "   |   RECORDE ONDAS: " + perfil.recordeOndasSobrevivencia,
            estiloHeaderTexto);

        if (telaAtual == TelaMenu.Lobby)
        {
            slotAbertoParaTroca = -1;

            // Coluna esquerda alinhada aos consoles do hangar
            float btnX = 65f;
            float btnW = 320f;
            float btnH = 82f;

            if (DesenharBotaoImagem(new Rect(btnX, 200f, btnW, btnH), texBotaoPlay, "PLAY", 0))
                telaAtual = TelaMenu.EscolherModo;

            if (DesenharBotaoImagem(new Rect(btnX, 300f, btnW, btnH), texBotaoBag, "BAG", 1))
            {
                abaBolsa = 0;
                scrollPos = Vector2.zero;
                telaAtual = TelaMenu.Bolsa;
            }

            if (DesenharBotaoImagem(new Rect(btnX, 400f, btnW, btnH), texBotaoShop, "SHOP", 2))
            {
                abaLoja = 0;
                confirmandoCompra = false;
                scrollPos = Vector2.zero;
                telaAtual = TelaMenu.Loja;
            }

            ultimaPosMouseLobby = Input.mousePosition;
        }
        else if (telaAtual == TelaMenu.EscolherModo)
        {
            slotAbertoParaTroca = -1;
            GUI.Label(new Rect(0f, 64f, w, 36f), "ESCOLHA O MODO DE JOGO (SEU PERSONAGEM ESTÁ NO CENTRO)", estiloPainelTransparente);

            if (GUI.Button(new Rect((w - 300f) / 2f, 104f, 300f, 34f), "Trocar Personagem / Skin na Bolsa"))
            {
                abaBolsa = 0;
                telaAtual = TelaMenu.Bolsa;
            }

            float largCard = Mathf.Min(330f, (w - 120f) / 3f);
            float altCard = 175f;
            float espaco = 25f;
            float totalLarg = largCard * 3f + espaco * 2f;
            float startX = (w - totalLarg) / 2f;
            float posY = h - altCard - 80f;

            if (GUI.Button(new Rect(startX, posY, largCard, altCard),
                "1. BATALHA LIVRE\n\n• 5 Mapas Diferentes\n• Escolha Dificuldade\n• Recompensa em Moedas", estiloBotaoGrande))
            {
                difSelecionada = 0;
                telaAtual = TelaMenu.PrepBatalhaLivre;
            }

            if (GUI.Button(new Rect(startX + largCard + espaco, posY, largCard, altCard),
                "2. TORRE DE FASES\n\n• Fácil → Normal → Avançado\n• 10 Fases por Nível\n• Mini-Chefe (5) e Chefe (10)", estiloBotaoGrande))
            {
                difSelecionada = 0;
                faseSelecionada = perfil.faseCampanhaDesbloqueada[0];
                telaAtual = TelaMenu.PrepCampanha;
            }

            if (GUI.Button(new Rect(startX + (largCard + espaco) * 2f, posY, largCard, altCard),
                "3. SOBREVIVÊNCIA\n\n• Preparo Antes de Cada Onda\n• 5 Mapas de Cerco\n• 10 Ondas Crescentes", estiloBotaoGrande))
            {
                telaAtual = TelaMenu.PrepSobrevivencia;
            }

            if (GUI.Button(new Rect((w - 220f) / 2f, h - 55f, 220f, 40f), "◄ VOLTAR AO LOBBY [B]", estiloBotaoGrande))
                telaAtual = TelaMenu.Lobby;
        }
        else if (telaAtual == TelaMenu.PrepBatalhaLivre)
        {
            GUI.Label(new Rect(0f, 62f, w, 34f), "BATALHA LIVRE — PREPARE SUA EQUIPE", estiloPainelTransparente);

            Rect boxEsq = new Rect(28f, 105f, 290f, 305f);
            GUI.Box(boxEsq, "\n1. MAPA E DIFICULDADE", estiloPainel);

            string[] nomesMapas = { "Mapa 1: Planície", "Mapa 2: Deserto", "Mapa 3: Base Lunar", "Mapa 4: Pântano", "Mapa 5: Cratera" };
            for (int m = 0; m < 5; m++)
            {
                if (GUI.Button(new Rect(boxEsq.x + 20f, boxEsq.y + 50f + m * 33f, 250f, 29f), (mapaLivreSelecionado == m ? "► " : "") + nomesMapas[m]))
                    mapaLivreSelecionado = m;
            }

            string[] nomesDif = { "Fácil", "Normal", "Difícil" };
            for (int d = 0; d < 3; d++)
            {
                if (GUI.Button(new Rect(boxEsq.x + 20f + d * 85f, boxEsq.y + 228f, 80f, 36f), (difSelecionada == d ? "► " : "") + nomesDif[d]))
                    difSelecionada = d;
            }

            Rect boxDir = new Rect(w - 318f, 105f, 290f, 305f);
            GUI.Box(boxDir, "\n2. PERSONAGEM E SKIN", estiloPainel);

            if (GUI.Button(new Rect(boxDir.x + 20f, boxDir.y + 58f, 250f, 46f), "◄ Trocar Personagem ►\n(" + liderEq.nome + ")"))
                TrocarProximoLiderDesbloqueado(perfil);

            if (GUI.Button(new Rect(boxDir.x + 20f, boxDir.y + 118f, 250f, 46f), "◄ Trocar Skin ►\n(" + skinEq.nome + ")"))
                TrocarProximaSkinDesbloqueada(perfil);

            if (GUI.Button(new Rect(boxDir.x + 20f, boxDir.y + 182f, 250f, 40f), "Abrir Bolsa Completa"))
            {
                abaBolsa = 0;
                telaAtual = TelaMenu.Bolsa;
            }

            float largSlot = 140f;
            float totalSlots = largSlot * 5f + 40f;
            float startSlotX = (w - totalSlots) / 2f;
            float slotY = h - 165f;

            if (slotAbertoParaTroca >= 0 && slotAbertoParaTroca < 5)
            {
                List<DadosTropaCatalogo> disponiveis = new List<DadosTropaCatalogo>();
                foreach (var tr in perfil.catalogoTropas)
                    if (perfil.PossuiTropa(tr.id)) disponiveis.Add(tr);

                int colunas = Mathf.Min(disponiveis.Count, 5);
                int linhas = Mathf.CeilToInt(disponiveis.Count / 5f);
                float largCardTropa = 148f;
                float altCardTropa = 58f;
                float largPainel = colunas * (largCardTropa + 8f) + 24f;
                float altPainel = 55f + linhas * (altCardTropa + 8f);
                float painelX = (w - largPainel) / 2f;
                float painelY = slotY - altPainel - 28f;

                Rect boxGaveta = new Rect(painelX, painelY, largPainel, altPainel);
                GUI.Box(boxGaveta, "ESCOLHA O SOLDADO PARA O SLOT " + (slotAbertoParaTroca + 1) + ":", estiloTitulo);

                if (GUI.Button(new Rect(boxGaveta.x + boxGaveta.width - 34f, boxGaveta.y + 4f, 28f, 26f), "X"))
                    slotAbertoParaTroca = -1;

                for (int i = 0; i < disponiveis.Count; i++)
                {
                    int c = i % 5;
                    int l = i / 5;
                    DadosTropaCatalogo tr = disponiveis[i];
                    int slotJaEquipado = ObterSlotOndeTropaEstaEquipada(perfil, tr.id);
                    bool jaEquipado = (slotJaEquipado != -1);

                    string txt = jaEquipado
                        ? ("✓ " + tr.nomeCurto + "\n[SLOT " + (slotJaEquipado + 1) + "]")
                        : (tr.nomeCurto + "\nEnerg: " + tr.custoEnergiaPartida + " | Tempo: " + tr.tempoConstrucao + "s");

                    GUI.enabled = !jaEquipado;
                    if (GUI.Button(new Rect(boxGaveta.x + 14f + c * (largCardTropa + 8f), boxGaveta.y + 38f + l * (altCardTropa + 8f), largCardTropa, altCardTropa),
                        txt, estiloCardNormal))
                    {
                        perfil.EquiparTropaNoSlot(slotAbertoParaTroca, tr.id);
                        slotAbertoParaTroca = -1;
                    }
                    GUI.enabled = true;
                }
            }
            else
            {
                GUI.Label(new Rect(0f, slotY - 26f, w, 25f), "CLIQUE EM QUALQUER SLOT ABAIXO PARA ESCOLHER SEUS SOLDADOS:", estiloPainelTransparente);
            }

            for (int s = 0; s < 5; s++)
            {
                DadosTropaCatalogo tSlot = perfil.ObterTropaNoSlot(s);
                bool aberto = (slotAbertoParaTroca == s);
                if (GUI.Button(new Rect(startSlotX + s * (largSlot + 10f), slotY, largSlot, 75f),
                    (aberto ? "▲ SLOT " : "SLOT ") + (s + 1) + "\n" + tSlot.nomeCurto + "\n(" + tSlot.custoEnergiaPartida + " Energ)",
                    aberto ? estiloCardSelecionado : estiloCardNormal))
                {
                    slotAbertoParaTroca = aberto ? -1 : s;
                }
            }

            if (GUI.Button(new Rect(28f, h - 62f, 200f, 44f), "◄ VOLTAR [B]", estiloBotaoGrande))
            {
                slotAbertoParaTroca = -1;
                telaAtual = TelaMenu.EscolherModo;
            }

            if (GUI.Button(new Rect((w - 320f) / 2f, h - 68f, 320f, 52f), "INICIAR BATALHA LIVRE!", estiloBotaoGrande))
            {
                slotAbertoParaTroca = -1;
                GameManager.Instance.IniciarModoBatalhaLivre(mapaLivreSelecionado, difSelecionada);
            }
        }
        else if (telaAtual == TelaMenu.PrepCampanha)
        {
            Rect box = new Rect((w - 820f) / 2f, 68f, 820f, h - 90f);
            GUI.Box(box, "\nTORRE DE FASES — 10 FASES POR DIFICULDADE", estiloPainel);

            string[] niveis = { "1. MODO FÁCIL", "2. MODO NORMAL", "3. MODO AVANÇADO" };
            for (int n = 0; n < 3; n++)
            {
                bool nivelLiberado = perfil.NivelTorreEstaLiberado(n);
                GUI.enabled = nivelLiberado;
                string textoNivel = nivelLiberado
                    ? ((difSelecionada == n ? "► " : "") + niveis[n])
                    : (niveis[n] + " (Bloqueado)");

                if (GUI.Button(new Rect(box.x + 35f + n * 255f, box.y + 52f, 245f, 42f), textoNivel, estiloBotaoGrande))
                {
                    difSelecionada = n;
                    faseSelecionada = perfil.faseCampanhaDesbloqueada[difSelecionada];
                }
                GUI.enabled = true;
            }

            string dicaDesbloqueio = !perfil.NivelTorreEstaLiberado(1)
                ? "Complete a Fase 10 do Modo Fácil para liberar o Modo Normal!"
                : (!perfil.NivelTorreEstaLiberado(2)
                    ? "Complete a Fase 10 do Modo Normal para liberar o Modo Avançado!"
                    : "Todos os modos da Torre estão desbloqueados! Fase 5 = Mini-Chefe | Fase 10 = Chefe Final.");

            GUI.Label(new Rect(box.x + 40f, box.y + 104f, 740f, 26f), dicaDesbloqueio);

            int maxDesbloqueada = perfil.faseCampanhaDesbloqueada[difSelecionada];

            for (int f = 1; f <= 10; f++)
            {
                int col = (f - 1) % 5;
                int lin = (f - 1) / 5;
                bool liberada = (f <= maxDesbloqueada);
                string tag = (f == 5) ? "\n[MINI-CHEFE]" : (f == 10 ? "\n[CHEFE FINAL]" : "\nMapa " + ((f - 1) % 5 + 1));

                GUI.enabled = liberada;
                string textoFase = (faseSelecionada == f ? "► " : "") + "FASE " + f + (liberada ? tag : "\n(Bloqueada)");
                if (GUI.Button(new Rect(box.x + 40f + col * 150f, box.y + 140f + lin * 95f, 140f, 82f), textoFase,
                    (faseSelecionada == f) ? estiloCardSelecionado : estiloCardNormal))
                {
                    faseSelecionada = f;
                }
                GUI.enabled = true;
            }

            if (GUI.Button(new Rect(box.x + 40f, box.y + box.height - 62f, 220f, 46f), "◄ VOLTAR [B]", estiloBotaoGrande))
                telaAtual = TelaMenu.EscolherModo;

            if (GUI.Button(new Rect(box.x + 300f, box.y + box.height - 65f, 480f, 50f),
                "JOGAR FASE " + faseSelecionada + " (" + niveis[difSelecionada] + ")", estiloBotaoGrande))
            {
                GameManager.Instance.IniciarModoCampanha(difSelecionada, faseSelecionada);
            }
        }
        else if (telaAtual == TelaMenu.PrepSobrevivencia)
        {
            Rect box = new Rect((w - 760f) / 2f, 72f, 760f, h - 98f);
            GUI.Box(box, "\nSOBREVIVÊNCIA — DEFENDA A BASE CENTRAL", estiloPainel);

            GUI.Label(new Rect(box.x + 40f, box.y + 52f, 680f, 52f),
                "Você terá tempo de preparo ANTES DE CADA ONDA para construir soldados e posicioná-los!\nOnde você soltar cada soldado no mapa, ele ficará parado guardando aquela posição!",
                estiloCardNormal);

            string[] mapasSobrev =
            {
                "Mapa 1: Fortaleza Planície (2 frentes de ataque)",
                "Mapa 2: Desfiladeiro Deserto (3 frentes de ataque)",
                "Mapa 3: Cruzamento Lunar (4 frentes de ataque)",
                "Mapa 4: Pântano Tóxico (4 frentes + cristais)",
                "Mapa 5: Cratera Vulcânica (4 frentes extremas)"
            };

            for (int m = 0; m < 5; m++)
            {
                if (GUI.Button(new Rect(box.x + 60f, box.y + 115f + m * 46f, 640f, 40f),
                    (mapaSobrevSelecionado == m ? "► SELECIONADO: " : "") + mapasSobrev[m], estiloBotaoGrande))
                {
                    mapaSobrevSelecionado = m;
                }
            }

            if (GUI.Button(new Rect(box.x + 60f, box.y + box.height - 62f, 220f, 46f), "◄ VOLTAR [B]", estiloBotaoGrande))
                telaAtual = TelaMenu.EscolherModo;

            if (GUI.Button(new Rect(box.x + 320f, box.y + box.height - 65f, 380f, 50f),
                "INICIAR SOBREVIVÊNCIA (MAPA " + (mapaSobrevSelecionado + 1) + ")", estiloBotaoGrande))
            {
                GameManager.Instance.IniciarModoSobrevivencia(mapaSobrevSelecionado);
            }
        }
        else if (telaAtual == TelaMenu.Bolsa)
        {
            DesenharTelaBolsaEstiloGrade(w, h, perfil);
        }
        else if (telaAtual == TelaMenu.Loja)
        {
            DesenharTelaLojaEstiloGrade(w, h, perfil);
        }
    }

    private void DesenharTelaBolsaEstiloGrade(float w, float h, PerfilManager perfil)
    {
        Rect janela = new Rect((w - 1040f) / 2f, 66f, 1040f, h - 84f);

        GUI.color = new Color(0.08f, 0.10f, 0.14f, 0.94f);
        GUI.DrawTexture(janela, texBranca);
        DesenharBordaRetangulo(janela, new Color(0.20f, 0.82f, 1f, 0.95f), 3f);
        GUI.color = Color.white;

        if (GUI.Button(new Rect(janela.x + janela.width - 42f, janela.y + 8f, 34f, 32f), "X", estiloBotaoGrande))
        {
            telaAtual = TelaMenu.Lobby;
            return;
        }

        Rect colEsq = new Rect(janela.x + 18f, janela.y + 18f, 240f, janela.height - 36f);
        GUI.color = new Color(0.11f, 0.13f, 0.18f, 0.95f);
        GUI.DrawTexture(colEsq, texBranca);
        DesenharBordaRetangulo(colEsq, new Color(0.16f, 0.55f, 0.78f, 0.85f), 2f);
        GUI.color = Color.white;

        GUI.Label(new Rect(colEsq.x, colEsq.y + 14f, colEsq.width, 32f), "BOLSA DE EQUIPE", estiloPainelTransparente);

        string[] categorias = { "1. PERSONAGEM", "2. SOLDADOS", "3. SKINS" };
        for (int c = 0; c < 3; c++)
        {
            bool selecionada = (abaBolsa == c);
            Rect btnCat = new Rect(colEsq.x + 16f, colEsq.y + 62f + c * 64f, colEsq.width - 32f, 52f);

            if (selecionada)
            {
                GUI.color = new Color(0.20f, 0.82f, 1f, 0.30f);
                GUI.DrawTexture(new Rect(btnCat.x - 3f, btnCat.y - 3f, btnCat.width + 6f, btnCat.height + 6f), texBranca);
                GUI.color = Color.white;
            }

            if (GUI.Button(btnCat, (selecionada ? "► " : "") + categorias[c], estiloBotaoGrande))
            {
                abaBolsa = c;
                scrollPos = Vector2.zero;
            }
        }

        DadosLider liderEq = perfil.ObterLiderEquipado();
        DadosSkin skinEq = perfil.ObterSkinEquipada();
        Rect boxPreview = new Rect(colEsq.x + 16f, colEsq.y + 266f, colEsq.width - 32f, colEsq.height - 344f);
        GUI.color = new Color(0.07f, 0.09f, 0.13f, 0.95f);
        GUI.DrawTexture(boxPreview, texBranca);
        DesenharBordaRetangulo(boxPreview, new Color(0.25f, 0.88f, 0.50f, 0.75f), 1.5f);
        GUI.color = Color.white;

        string resumoAtivo = "EQUIPADO AGORA:\n\n" +
                             "• Líder: " + liderEq.nome + "\n" +
                             "  Vida: " + liderEq.vidaMaxima + "\n" +
                             "• Skin: " + skinEq.nome + "\n" +
                             "• Slot Alvo: #" + (slotBolsaSelecionado + 1);
        GUI.Label(new Rect(boxPreview.x + 8f, boxPreview.y + 10f, boxPreview.width - 16f, boxPreview.height - 20f), resumoAtivo, estiloCardNormal);

        if (GUI.Button(new Rect(colEsq.x + 16f, colEsq.y + colEsq.height - 64f, colEsq.width - 32f, 48f), "◄ VOLTAR [B]", estiloBotaoGrande))
        {
            telaAtual = TelaMenu.Lobby;
            return;
        }

        float alturaBarraSlots = (abaBolsa == 1) ? 116f : 0f;
        Rect areaGrade = new Rect(
            colEsq.x + colEsq.width + 18f,
            janela.y + 46f,
            janela.width - colEsq.width - 54f,
            janela.height - 64f - alturaBarraSlots
        );

        GUI.color = new Color(0.12f, 0.14f, 0.19f, 0.92f);
        GUI.DrawTexture(areaGrade, texBranca);
        DesenharBordaRetangulo(areaGrade, new Color(0.20f, 0.82f, 1f, 0.85f), 2f);
        GUI.color = Color.white;

        List<int> ids = new List<int>();
        List<string> nomes = new List<string>();
        List<string> subInfo = new List<string>();
        List<bool> bloqueadosOuEquipados = new List<bool>();
        List<string> textoPlaquinha = new List<string>();
        List<Color> coresEmblema = new List<Color>();
        List<Texture2D> icones = new List<Texture2D>();

        Color[] paletaPersonagens =
        {
            new Color(0.15f, 0.85f, 0.25f),
            new Color(0.58f, 0.20f, 0.88f),
            new Color(0.15f, 0.55f, 0.98f),
            new Color(0.95f, 0.45f, 0.10f),
            new Color(0.10f, 0.85f, 0.85f),
            new Color(0.92f, 0.80f, 0.15f),
            new Color(0.90f, 0.22f, 0.65f),
            new Color(0.45f, 0.95f, 0.30f),
            new Color(0.75f, 0.82f, 0.90f),
            new Color(0.85f, 0.18f, 0.32f)
        };

        if (abaBolsa == 0)
        {
            foreach (var l in perfil.catalogoLideres)
            {
                if (!perfil.PossuiLider(l.id)) continue;
                bool eq = (perfil.liderEquipadoId == l.id);
                ids.Add(l.id);
                nomes.Add(l.nome);
                subInfo.Add("Vida: " + l.vidaMaxima);
                bloqueadosOuEquipados.Add(eq);
                textoPlaquinha.Add(eq ? "EQUIPADO" : "EQUIPAR");
                coresEmblema.Add(paletaPersonagens[Mathf.Clamp(l.id, 0, paletaPersonagens.Length - 1)]);
                icones.Add((iconesPersonagens != null && l.id >= 0 && l.id < iconesPersonagens.Length) ? iconesPersonagens[l.id] : null);
            }
        }
        else if (abaBolsa == 1)
        {
            foreach (var tr in perfil.catalogoTropas)
            {
                if (!perfil.PossuiTropa(tr.id)) continue;
                int slotJa = ObterSlotOndeTropaEstaEquipada(perfil, tr.id);
                bool jaEquipado = (slotJa != -1);

                ids.Add(tr.id);
                nomes.Add(tr.nomeCurto);
                subInfo.Add("Energ: " + tr.custoEnergiaPartida + " | " + tr.tempoConstrucao + "s");
                bloqueadosOuEquipados.Add(jaEquipado);
                textoPlaquinha.Add(jaEquipado ? ("SLOT " + (slotJa + 1)) : ("P/ SLOT " + (slotBolsaSelecionado + 1)));
                coresEmblema.Add(new Color(0.25f, 0.72f, 0.95f));
                icones.Add((iconesSoldados != null && tr.id >= 0 && tr.id < iconesSoldados.Length) ? iconesSoldados[tr.id] : null);
            }
        }
        else
        {
            foreach (var sk in perfil.catalogoSkins)
            {
                if (!perfil.PossuiSkin(sk.id)) continue;
                bool eq = (perfil.skinEquipadaId == sk.id);
                ids.Add(sk.id);
                nomes.Add(sk.nome);
                subInfo.Add("Visual");
                bloqueadosOuEquipados.Add(eq);
                textoPlaquinha.Add(eq ? "SKIN ATIVA" : "USAR SKIN");
                coresEmblema.Add(sk.corSkin);
                icones.Add((iconesSkins != null && sk.id >= 0 && sk.id < iconesSkins.Length) ? iconesSkins[sk.id] : null);
            }
        }

        int colunas = 5;
        float tamQuadrado = 124f;
        float altPlaquinha = 32f;
        float espacoX = 16f;
        float espacoY = 16f;
        float alturaCelula = tamQuadrado + 5f + altPlaquinha;

        int totalLinhas = Mathf.Max(1, Mathf.CeilToInt(ids.Count / (float)colunas));
        float alturaConteudo = 20f + totalLinhas * (alturaCelula + espacoY);

        scrollPos = GUI.BeginScrollView(
            new Rect(areaGrade.x + 12f, areaGrade.y + 12f, areaGrade.width - 24f, areaGrade.height - 24f),
            scrollPos,
            new Rect(0f, 0f, areaGrade.width - 44f, alturaConteudo)
        );

        for (int i = 0; i < ids.Count; i++)
        {
            int col = i % colunas;
            int lin = i / colunas;

            float x = 8f + col * (tamQuadrado + espacoX);
            float y = 6f + lin * (alturaCelula + espacoY);

            bool ativoOuOcupado = bloqueadosOuEquipados[i];
            Rect rectImagem = new Rect(x, y, tamQuadrado, tamQuadrado);
            Rect rectStatus = new Rect(x + 6f, y + tamQuadrado + 5f, tamQuadrado - 12f, altPlaquinha);

            bool desabilitarClique = ativoOuOcupado;
            GUI.enabled = !desabilitarClique;

            bool clicouItem = GUI.Button(rectImagem, "");

            if (icones[i] != null)
            {
                GUI.color = (abaBolsa == 1 && ativoOuOcupado) ? new Color(0.45f, 0.45f, 0.45f, 0.75f) : Color.white;
                GUI.DrawTexture(new Rect(rectImagem.x + 8f, rectImagem.y + 8f, rectImagem.width - 16f, rectImagem.height - 16f), icones[i], ScaleMode.ScaleToFit);
                GUI.color = Color.white;
            }
            else
            {
                Color corCard = (abaBolsa == 1 && ativoOuOcupado) ? new Color(0.32f, 0.32f, 0.35f, 0.85f) : coresEmblema[i];
                GUI.color = new Color(corCard.r, corCard.g, corCard.b, 0.28f);
                GUI.DrawTexture(new Rect(rectImagem.x + 10f, rectImagem.y + 10f, rectImagem.width - 20f, rectImagem.height - 46f), texBranca);

                GUI.color = corCard;
                GUI.DrawTexture(new Rect(rectImagem.x + 40f, rectImagem.y + 18f, 44f, 44f), texBranca);
                GUI.color = Color.white;

                GUI.Label(new Rect(rectImagem.x + 4f, rectImagem.y + 66f, rectImagem.width - 8f, 52f),
                    nomes[i] + "\n" + subInfo[i], (abaBolsa == 1 && ativoOuOcupado) ? estiloCardComprado : estiloCardNormal);
            }

            Color corBorda = ativoOuOcupado
                ? ((abaBolsa == 1) ? new Color(0.45f, 0.45f, 0.45f, 0.85f) : new Color(0.25f, 1f, 0.45f, 0.95f))
                : new Color(0.20f, 0.82f, 1f, 0.85f);
            DesenharBordaRetangulo(rectImagem, corBorda, 2f);

            GUIStyle estiloBadge = ativoOuOcupado
                ? ((abaBolsa == 1) ? estiloCardComprado : estiloCardEquipado)
                : estiloCardSelecionado;
            bool clicouBadge = GUI.Button(rectStatus, textoPlaquinha[i], estiloBadge);
            DesenharBordaRetangulo(rectStatus, corBorda, 1.5f);

            GUI.enabled = true;

            if (!desabilitarClique && (clicouItem || clicouBadge))
            {
                if (abaBolsa == 0)
                {
                    perfil.EquiparLider(ids[i]);
                    GameManager.Instance.AtualizarVisualVitrineLider();
                }
                else if (abaBolsa == 1)
                {
                    perfil.EquiparTropaNoSlot(slotBolsaSelecionado, ids[i]);
                }
                else if (abaBolsa == 2)
                {
                    perfil.EquiparSkin(ids[i]);
                    GameManager.Instance.AtualizarVisualVitrineLider();
                }
            }
        }

        GUI.EndScrollView();

        if (abaBolsa == 1)
        {
            Rect barraSlots = new Rect(areaGrade.x, areaGrade.y + areaGrade.height + 10f, areaGrade.width, 106f);
            GUI.color = new Color(0.10f, 0.12f, 0.17f, 0.95f);
            GUI.DrawTexture(barraSlots, texBranca);
            DesenharBordaRetangulo(barraSlots, new Color(0.92f, 0.68f, 0.18f, 0.85f), 2f);
            GUI.color = Color.white;

            GUI.Label(new Rect(barraSlots.x + 12f, barraSlots.y + 4f, barraSlots.width - 24f, 22f),
                "SELECIONE O SLOT ABAIXO PARA SUBSTITUIR O SOLDADO:", estiloCardSelecionado);

            float largSlot = (barraSlots.width - 64f) / 5f;
            for (int s = 0; s < 5; s++)
            {
                DadosTropaCatalogo tSlot = perfil.ObterTropaNoSlot(s);
                bool sel = (slotBolsaSelecionado == s);
                Rect rSlot = new Rect(barraSlots.x + 12f + s * (largSlot + 10f), barraSlots.y + 28f, largSlot, 68f);

                if (GUI.Button(rSlot,
                    (sel ? "► SLOT " : "SLOT ") + (s + 1) + "\n" + tSlot.nomeCurto + "\n(" + tSlot.custoEnergiaPartida + " Energ)",
                    sel ? estiloCardSelecionado : estiloCardNormal))
                {
                    slotBolsaSelecionado = s;
                }
                if (sel)
                    DesenharBordaRetangulo(rSlot, Color.yellow, 2f);
            }
        }
    }

    private void DesenharTelaLojaEstiloGrade(float w, float h, PerfilManager perfil)
    {
        Rect janela = new Rect((w - 1040f) / 2f, 66f, 1040f, h - 84f);

        GUI.color = new Color(0.08f, 0.09f, 0.12f, 0.94f);
        GUI.DrawTexture(janela, texBranca);
        DesenharBordaRetangulo(janela, new Color(0.88f, 0.62f, 0.16f, 0.95f), 3f);
        GUI.color = Color.white;

        if (!confirmandoCompra && GUI.Button(new Rect(janela.x + janela.width - 42f, janela.y + 8f, 34f, 32f), "X", estiloBotaoGrande))
        {
            telaAtual = TelaMenu.Lobby;
            return;
        }

        Rect colEsq = new Rect(janela.x + 18f, janela.y + 18f, 240f, janela.height - 36f);
        GUI.color = new Color(0.11f, 0.12f, 0.16f, 0.95f);
        GUI.DrawTexture(colEsq, texBranca);
        DesenharBordaRetangulo(colEsq, new Color(0.55f, 0.40f, 0.14f, 0.8f), 2f);
        GUI.color = Color.white;

        GUI.Label(new Rect(colEsq.x, colEsq.y + 14f, colEsq.width, 32f), "LOJA GALÁCTICA", estiloPainelTransparente);

        string[] categorias = { "1. PERSONAGEM", "2. SOLDADOS", "3. SKINS" };
        for (int c = 0; c < 3; c++)
        {
            bool selecionada = (abaLoja == c);
            Rect btnCat = new Rect(colEsq.x + 16f, colEsq.y + 66f + c * 68f, colEsq.width - 32f, 56f);

            if (selecionada)
            {
                GUI.color = new Color(0.95f, 0.68f, 0.18f, 0.35f);
                GUI.DrawTexture(new Rect(btnCat.x - 3f, btnCat.y - 3f, btnCat.width + 6f, btnCat.height + 6f), texBranca);
                GUI.color = Color.white;
            }

            GUI.enabled = !confirmandoCompra;
            if (GUI.Button(btnCat, (selecionada ? "► " : "") + categorias[c], estiloBotaoGrande))
            {
                abaLoja = c;
                scrollPos = Vector2.zero;
            }
            GUI.enabled = true;
        }

        Rect boxMoedas = new Rect(colEsq.x + 16f, colEsq.y + colEsq.height - 124f, colEsq.width - 32f, 48f);
        GUI.Box(boxMoedas, "MOEDAS: " + perfil.moedas, estiloCardSelecionado);

        GUI.enabled = !confirmandoCompra;
        if (GUI.Button(new Rect(colEsq.x + 16f, colEsq.y + colEsq.height - 64f, colEsq.width - 32f, 48f), "◄ VOLTAR [B]", estiloBotaoGrande))
        {
            telaAtual = TelaMenu.Lobby;
            return;
        }
        GUI.enabled = true;

        Rect areaGrade = new Rect(colEsq.x + colEsq.width + 18f, janela.y + 46f, janela.width - colEsq.width - 54f, janela.height - 64f);
        GUI.color = new Color(0.12f, 0.13f, 0.17f, 0.92f);
        GUI.DrawTexture(areaGrade, texBranca);
        DesenharBordaRetangulo(areaGrade, new Color(0.88f, 0.62f, 0.16f, 0.85f), 2f);
        GUI.color = Color.white;

        List<int> ids = new List<int>();
        List<string> nomes = new List<string>();
        List<int> precos = new List<int>();
        List<bool> comprados = new List<bool>();
        List<Color> coresEmblema = new List<Color>();
        List<Texture2D> icones = new List<Texture2D>();

        Color[] paletaPersonagens =
        {
            new Color(0.15f, 0.85f, 0.25f),
            new Color(0.58f, 0.20f, 0.88f),
            new Color(0.15f, 0.55f, 0.98f),
            new Color(0.95f, 0.45f, 0.10f),
            new Color(0.10f, 0.85f, 0.85f),
            new Color(0.92f, 0.80f, 0.15f),
            new Color(0.90f, 0.22f, 0.65f),
            new Color(0.45f, 0.95f, 0.30f),
            new Color(0.75f, 0.82f, 0.90f),
            new Color(0.85f, 0.18f, 0.32f)
        };

        if (abaLoja == 0)
        {
            foreach (var l in perfil.catalogoLideres)
            {
                ids.Add(l.id);
                nomes.Add(l.nome);
                precos.Add(l.preco);
                comprados.Add(perfil.PossuiLider(l.id));
                coresEmblema.Add(paletaPersonagens[Mathf.Clamp(l.id, 0, paletaPersonagens.Length - 1)]);
                icones.Add((iconesPersonagens != null && l.id >= 0 && l.id < iconesPersonagens.Length) ? iconesPersonagens[l.id] : null);
            }
        }
        else if (abaLoja == 1)
        {
            foreach (var tr in perfil.catalogoTropas)
            {
                if (tr.precoLoja >= 9999) continue;
                ids.Add(tr.id);
                nomes.Add(tr.nomeCurto);
                precos.Add(tr.precoLoja);
                comprados.Add(perfil.PossuiTropa(tr.id));
                coresEmblema.Add(new Color(0.25f, 0.72f, 0.95f));
                icones.Add((iconesSoldados != null && tr.id >= 0 && tr.id < iconesSoldados.Length) ? iconesSoldados[tr.id] : null);
            }
        }
        else
        {
            foreach (var sk in perfil.catalogoSkins)
            {
                ids.Add(sk.id);
                nomes.Add(sk.nome);
                precos.Add(sk.preco);
                comprados.Add(perfil.PossuiSkin(sk.id));
                coresEmblema.Add(sk.corSkin);
                icones.Add((iconesSkins != null && sk.id >= 0 && sk.id < iconesSkins.Length) ? iconesSkins[sk.id] : null);
            }
        }

        int colunas = 5;
        float tamQuadrado = 124f;
        float altPlaquinhaValor = 32f;
        float espacoX = 16f;
        float espacoY = 18f;
        float alturaCelula = tamQuadrado + 5f + altPlaquinhaValor;

        int totalLinhas = Mathf.Max(1, Mathf.CeilToInt(ids.Count / (float)colunas));
        float alturaConteudo = 24f + totalLinhas * (alturaCelula + espacoY);

        scrollPos = GUI.BeginScrollView(
            new Rect(areaGrade.x + 12f, areaGrade.y + 12f, areaGrade.width - 24f, areaGrade.height - 24f),
            scrollPos,
            new Rect(0f, 0f, areaGrade.width - 44f, alturaConteudo)
        );

        for (int i = 0; i < ids.Count; i++)
        {
            int col = i % colunas;
            int lin = i / colunas;

            float x = 8f + col * (tamQuadrado + espacoX);
            float y = 8f + lin * (alturaCelula + espacoY);

            bool jaComprado = comprados[i];
            Rect rectImagem = new Rect(x, y, tamQuadrado, tamQuadrado);
            Rect rectValor = new Rect(x + 6f, y + tamQuadrado + 5f, tamQuadrado - 12f, altPlaquinhaValor);

            GUI.enabled = !jaComprado && !confirmandoCompra;

            bool clicouItem = GUI.Button(rectImagem, "");

            if (icones[i] != null)
            {
                Color corImg = jaComprado ? new Color(0.45f, 0.45f, 0.45f, 0.75f) : Color.white;
                GUI.color = corImg;
                GUI.DrawTexture(new Rect(rectImagem.x + 8f, rectImagem.y + 8f, rectImagem.width - 16f, rectImagem.height - 16f), icones[i], ScaleMode.ScaleToFit);
                GUI.color = Color.white;
            }
            else
            {
                Color corCard = jaComprado ? new Color(0.32f, 0.32f, 0.35f, 0.85f) : coresEmblema[i];
                GUI.color = new Color(corCard.r, corCard.g, corCard.b, 0.28f);
                GUI.DrawTexture(new Rect(rectImagem.x + 10f, rectImagem.y + 10f, rectImagem.width - 20f, rectImagem.height - 44f), texBranca);

                GUI.color = corCard;
                GUI.DrawTexture(new Rect(rectImagem.x + 38f, rectImagem.y + 20f, 48f, 48f), texBranca);
                GUI.color = Color.white;

                GUI.Label(new Rect(rectImagem.x + 4f, rectImagem.y + 72f, rectImagem.width - 8f, 46f),
                    nomes[i], jaComprado ? estiloCardComprado : estiloCardNormal);
            }

            DesenharBordaRetangulo(rectImagem, jaComprado ? new Color(0.45f, 0.45f, 0.45f, 0.8f) : new Color(0.92f, 0.65f, 0.18f, 0.9f), 2f);

            string textoPlaquinha = jaComprado ? "COMPRADO" : (precos[i] + " MOEDAS");
            bool clicouValor = GUI.Button(rectValor, textoPlaquinha, jaComprado ? estiloCardComprado : estiloCardSelecionado);
            DesenharBordaRetangulo(rectValor, jaComprado ? new Color(0.40f, 0.40f, 0.40f, 0.8f) : new Color(0.85f, 0.60f, 0.16f, 0.85f), 1.5f);

            GUI.enabled = true;

            if (!jaComprado && !confirmandoCompra && (clicouItem || clicouValor))
            {
                confirmandoCompra = true;
                compraTipoAba = abaLoja;
                compraItemId = ids[i];
                compraItemNome = nomes[i];
                compraItemPreco = precos[i];
            }
        }

        GUI.EndScrollView();

        if (confirmandoCompra)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.68f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), texBranca);
            GUI.color = Color.white;

            Rect popup = new Rect((w - 540f) / 2f, (h - 260f) / 2f, 540f, 260f);
            GUI.color = new Color(0.08f, 0.10f, 0.15f, 0.98f);
            GUI.DrawTexture(popup, texBranca);
            DesenharBordaRetangulo(popup, new Color(0.95f, 0.68f, 0.18f, 1f), 3f);
            GUI.color = Color.white;

            bool temSaldo = perfil.moedas >= compraItemPreco;
            string pergunta = temSaldo
                ? ("\nCONFIRMAR COMPRA\n\nGostaria de gastar " + compraItemPreco + " moedas\npor \"" + compraItemNome + "\"?")
                : ("\nMOEDAS INSUFICIENTES\n\nEste item custa " + compraItemPreco + " moedas,\nmas você possui apenas " + perfil.moedas + " moedas.");

            GUI.Label(new Rect(popup.x + 20f, popup.y + 12f, popup.width - 40f, 145f), pergunta, estiloPainel);

            GUI.enabled = temSaldo;
            if (GUI.Button(new Rect(popup.x + 55f, popup.y + 175f, 190f, 54f), "SIM", estiloBotaoGrande))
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

            if (GUI.Button(new Rect(popup.x + 295f, popup.y + 175f, 190f, 54f), "NÃO", estiloBotaoGrande))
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
        for (int i = 1; i <= perfil.catalogoSkins.Count; i++)
        {
            int cand = (perfil.skinEquipadaId + i) % perfil.catalogoSkins.Count;
            if (perfil.PossuiSkin(cand))
            {
                perfil.EquiparSkin(cand);
                GameManager.Instance.AtualizarVisualVitrineLider();
                return;
            }
        }
    }

    private void DesenharHUDBatalha(float w, float h, PerfilManager perfil)
    {
        LiderController lider = FindFirstObjectByType<LiderController>();
        if (lider == null) return;

        DadosLider liderEq = perfil.ObterLiderEquipado();

        GUI.Box(new Rect(20f, 15f, Mathf.Min(760f, w - 290f), 40f),
            GameManager.Instance.ObterTituloModoAtual() + "  |  " + liderEq.nome + "  |  ENERGIA: " + GameManager.Instance.recursosJogador,
            estiloTitulo);

        float statusY = 65f;

        if (GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia && GameManager.Instance.emFaseDePreparo)
        {
            int proxOnda = GameManager.Instance.ondaAtual + 1;
            GUI.Box(new Rect((w - 700f) / 2f, statusY, 700f, 46f),
                "PREPARO PARA A ONDA " + proxOnda + " (" + Mathf.CeilToInt(GameManager.Instance.tempoPreparoRestante) + "s) — Aperte [Enter] para iniciar agora!\nCompre soldados, embarque na Base [F / RB] e solte onde quiser que eles fiquem parados defendendo!",
                estiloCardSelecionado);
            statusY += 54f;
        }

        if (lider.tropasCarregadas != null && lider.tropasCarregadas.Count > 0)
        {
            int qtdCarga = lider.tropasCarregadas.Count;
            int reducaoVel = qtdCarga * 8;
            GUI.Box(new Rect(20f, statusY, 560f, 34f),
                "NAVE CARREGANDO: " + qtdCarga + "/5 SOLDADOS (-" + reducaoVel + "% Velocidade) — Aperte [F / RB] no campo para posicionar!",
                estiloCardSelecionado);
            statusY += 38f;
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
            int emProducaoOuFila = (baseJog.construindoTropa ? 1 : 0) + baseJog.filaEsperaConstrucao.Count;
            if (emProducaoOuFila > 0)
            {
                string nomeAtual = (baseJog.construindoTropa && baseJog.tropaEmConstrucao != null)
                    ? (baseJog.tropaEmConstrucao.nomeCurto + " (" + baseJog.tempoConstrucaoRestante.ToString("F1") + "s)")
                    : "Aguardando vaga";

                string infoFila = (baseJog.filaEsperaConstrucao.Count > 0)
                    ? (" | Na Espera: " + baseJog.filaEsperaConstrucao.Count + "/4")
                    : "";

                GUI.Box(new Rect(20f, statusY, 560f, 34f),
                    "FÁBRICA [" + emProducaoOuFila + "/5 Vagas]: " + nomeAtual + infoFila,
                    estiloCardSelecionado);
                statusY += 38f;
            }

            if (baseJog.tropasProntasNaBase.Count > 0)
            {
                GUI.Box(new Rect(20f, statusY, 620f, 36f),
                    "★ PRONTOS NA BASE: " + baseJog.tropasProntasNaBase.Count + "/5 — Voe sobre a Base e aperte [F / RB] (1 toque por soldado)!",
                    estiloPoderPronto);
            }
        }

        if (GUI.Button(new Rect(w - 250f, 15f, 230f, 32f), "PAUSA [ESC / Start]"))
            AlternarPausa();

        DesenharMinimapa(w - 250f, 52f, 230f, 155f, lider);

        string tropaAtual = lider.ObterNomeTropaAtual();
        float inicioX = 20f;
        float posY = h - 102f;
        float largCard = 122f;
        float altCard = 82f;

        for (int i = 0; i < 5; i++)
        {
            DadosTropaCatalogo tSlot = perfil.ObterTropaNoSlot(i);
            bool selecionada = tropaAtual.StartsWith((i + 1).ToString());
            string textoCard = (selecionada ? "► " : "") + (i + 1) + "." + tSlot.nomeCurto +
                               "\nEnerg: " + tSlot.custoEnergiaPartida + " | " + tSlot.tempoConstrucao.ToString("F0") + "s" +
                               "\n[Tecla " + (i + 4) + "]";

            if (GUI.Button(new Rect(inicioX + i * (largCard + 8f), posY, largCard, altCard), textoCard, selecionada ? estiloCardSelecionado : estiloCardNormal))
            {
                if (baseJog != null)
                    baseJog.EncomendarConstrucaoTropa(tSlot);
            }
        }

        GUI.Label(new Rect(20f, posY - 24f, 760f, 22f), "Clique nos Cards (até 5 na fila) ou [Z] para construir | [F / RB] Embarcar na Base (até 5) e Soltar no Chão");

        string cd1 = lider.ObterCooldownPoder1();
        string cd2 = lider.ObterCooldownPoder2();

        GUI.Box(new Rect(w - 340f, posY, 150f, altCard), "PODER 1 [R / B]\nTIRO TRIPLO\n(" + cd1 + ")", (cd1 == "PRONTO") ? estiloPoderPronto : estiloPoderRecarga);
        GUI.Box(new Rect(w - 175f, posY, 155f, altCard), "PODER 2 [T / Y]\nESPECIAL\n(" + cd2 + ")", (cd2 == "PRONTO") ? estiloPoderPronto : estiloPoderRecarga);

        if (jogoPausado)
        {
            Rect caixaPausa = new Rect((w - 640f) / 2f, (h - 440f) / 2f, 640f, 440f);
            GUI.Box(caixaPausa, "\nJOGO PAUSADO — CONTROLES XBOX E TECLADO", estiloPainel);

            string guiaControles =
                "• Mover Líder:  Analógico Esquerdo  /  W A S D\n" +
                "• Mirar e Atirar:  2º Analógico (Controle)  /  Apontar Mouse + Botão Esquerdo\n" +
                "• Voar / Pousar:  Botão [A]  /  ESPAÇO (Atirar voando só acerta naves no ar)\n" +
                "• Poder 1 (Tiro Triplo):  Botão [B]  /  Tecla [R]\n" +
                "• Poder 2 (Especial do Líder):  Botão [Y]  /  Tecla [T]\n" +
                "• Selecionar Tropas no Voo:  Botão [LB]  /  Tecla [Q]   |   Ordens: [1] [2] [3]\n" +
                "• Embarcar/Soltar Soldados (até 5): [RB] / [F] (Na Sobrevivência ficam parados onde soltar)\n" +
                "• Fila de Construção (5 Vagas): Clique nos Cards ou [TAB] + [Z]   |   Evoluir Base: [E]";

            GUI.Label(new Rect(caixaPausa.x + 35f, caixaPausa.y + 62f, 570f, 280f), guiaControles);

            if (GUI.Button(new Rect(caixaPausa.x + 35f, caixaPausa.y + 360f, 180f, 45f), "CONTINUAR JOGO"))
                AlternarPausa();
            if (GUI.Button(new Rect(caixaPausa.x + 230f, caixaPausa.y + 360f, 180f, 45f), "SAIR PARA O LOBBY"))
            {
                Time.timeScale = 1f;
                GameManager.Instance.VoltarAoLobby();
            }
            if (GUI.Button(new Rect(caixaPausa.x + 425f, caixaPausa.y + 360f, 180f, 45f), "SAIR DO JOGO"))
            {
                // Fecha o jogo. No Editor o Application.Quit() não faz nada,
                // então lá ele só para o Play, para dar para testar o botão.
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
        }
    }

    private void DesenharMinimapa(float mapX, float mapY, float mapW, float mapH, LiderController lider)
    {
        GUI.color = new Color(0.06f, 0.09f, 0.12f, 0.88f);
        GUI.DrawTexture(new Rect(mapX, mapY, mapW, mapH), texBranca);

        GUI.color = new Color(1f, 1f, 1f, 0.45f);
        GUI.DrawTexture(new Rect(mapX, mapY, mapW, 2f), texBranca);
        GUI.DrawTexture(new Rect(mapX, mapY + mapH - 2f, mapW, 2f), texBranca);
        GUI.DrawTexture(new Rect(mapX, mapY, 2f, mapH), texBranca);
        GUI.DrawTexture(new Rect(mapX + mapW - 2f, mapY, 2f, mapH), texBranca);

        Vector2 mundo = GameManager.Instance.tamanhoMundoMapa;

        if (GameManager.Instance.todasAsBases != null)
        {
            foreach (BaseController b in GameManager.Instance.todasAsBases)
            {
                if (b == null || !b.gameObject.activeInHierarchy) continue;
                Vector2 p = MundoParaMinimapa(b.transform.position, mapX, mapY, mapW, mapH, mundo);

                float tamBase = b.ehBaseCentral ? 11f : 8f;
                if (b.dono == BaseController.Dono.Jogador)
                    GUI.color = new Color(0.2f, 0.65f, 1f, 1f);
                else if (b.dono == BaseController.Dono.Inimigo)
                {
                    float pulso = (GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia)
                        ? (0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 7f))
                        : 1f;
                    GUI.color = new Color(1f, 0.15f, 0.15f, pulso);
                    tamBase = (GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia) ? 12f : tamBase;
                }
                else
                    GUI.color = Color.yellow;

                GUI.DrawTexture(new Rect(p.x - tamBase / 2f, p.y - tamBase / 2f, tamBase, tamBase), texBranca);
            }
        }

        foreach (TropaController t in FindObjectsByType<TropaController>(FindObjectsSortMode.None))
        {
            if (t == null) continue;
            Vector2 p = MundoParaMinimapa(t.transform.position, mapX, mapY, mapW, mapH, mundo);
            GUI.color = (t.dono == BaseController.Dono.Jogador) ? Color.green : new Color(1f, 0.35f, 0.35f, 1f);
            GUI.DrawTexture(new Rect(p.x - 2.5f, p.y - 2.5f, 5f, 5f), texBranca);
        }

        InimigoIA inimigo = FindFirstObjectByType<InimigoIA>();
        if (inimigo != null && inimigo.gameObject.activeInHierarchy)
        {
            Vector2 pIni = MundoParaMinimapa(inimigo.transform.position, mapX, mapY, mapW, mapH, mundo);
            GUI.color = new Color(1f, 0.5f, 0f, 1f);
            GUI.DrawTexture(new Rect(pIni.x - 4.5f, pIni.y - 4.5f, 9f, 9f), texBranca);
        }

        Vector2 pJog = MundoParaMinimapa(lider.transform.position, mapX, mapY, mapW, mapH, mundo);
        GUI.color = Color.cyan;
        GUI.DrawTexture(new Rect(pJog.x - 4.5f, pJog.y - 4.5f, 9f, 9f), texBranca);

        GUI.color = Color.white;
        GUI.Label(new Rect(mapX + 6f, mapY + mapH - 20f, mapW - 12f, 18f), "RADAR: Você(Ciano) | Bases | Tropas");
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