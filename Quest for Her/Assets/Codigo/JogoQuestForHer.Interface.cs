using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // Interface IMGUI (OnGUI): titulo, escolha do heroi, como jogar,
    // HUD e controles do mapa. Vilarejo e batalha tem arquivos proprios.
    public partial class JogoQuestForHer
    {
        Tela voltarDeComoJogar = Tela.Titulo;
        float escalaUI = 1f;

        GUIStyle estiloPainel;
        GUIStyle estiloPainelEscuro;
        GUIStyle estiloTitulo;
        GUIStyle estiloSubtitulo;
        GUIStyle estiloTexto;
        GUIStyle estiloTextoCentro;
        GUIStyle estiloPequeno;
        GUIStyle estiloPequenoCentro;
        GUIStyle estiloBotao;
        GUIStyle estiloBotaoGrande;
        GUIStyle estiloPlacaMapa;
        GUIStyle estiloPlacaDetalhe;
        GUIStyle estiloPlacaMapaPequena;
        GUIStyle estiloAcaoTitulo;
        GUIStyle estiloAcaoSub;
        GUIStyle estiloEventoTitulo;
        GUIStyle estiloEventoTexto;
        readonly Dictionary<string, Texture2D> texturasCor = new Dictionary<string, Texture2D>();

        Texture2D TexCor(Color cor)
        {
            string chave = cor.r.ToString("F2") + "," + cor.g.ToString("F2") + "," +
                           cor.b.ToString("F2") + "," + cor.a.ToString("F2");
            Texture2D tex;
            if (texturasCor.TryGetValue(chave, out tex)) return tex;
            tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, cor);
            tex.Apply();
            texturasCor[chave] = tex;
            return tex;
        }

        void PrepararEstilos()
        {
            // Lote 7: escala pela largura E altura. So pela altura, em
            // janela estreita (foto do Play) os paineis do topo se
            // sobrepunham e cortavam nome/objetivo/evento.
            escalaUI = Mathf.Clamp(Mathf.Min(Screen.height / 900f,
                                             Screen.width / 1500f),
                                   0.62f, 1.25f);
            if (estiloPainel == null)
            {
                estiloPainel = new GUIStyle(GUI.skin.box);
                estiloPainel.normal.background = TexCor(new Color(0.24f, 0.17f, 0.11f, 0.94f));
                estiloPainel.border = new RectOffset(2, 2, 2, 2);

                estiloPainelEscuro = new GUIStyle(GUI.skin.box);
                estiloPainelEscuro.normal.background = TexCor(new Color(0.14f, 0.10f, 0.07f, 0.92f));
                estiloPainelEscuro.border = new RectOffset(2, 2, 2, 2);

                estiloTitulo = new GUIStyle(GUI.skin.label);
                estiloTitulo.alignment = TextAnchor.MiddleCenter;
                estiloTitulo.fontStyle = FontStyle.Bold;
                estiloTitulo.normal.textColor = new Color(1f, 0.85f, 0.42f);
                estiloTitulo.wordWrap = true;

                estiloSubtitulo = new GUIStyle(GUI.skin.label);
                estiloSubtitulo.alignment = TextAnchor.MiddleCenter;
                estiloSubtitulo.fontStyle = FontStyle.Bold;
                estiloSubtitulo.normal.textColor = Color.white;
                estiloSubtitulo.wordWrap = true;

                estiloTexto = new GUIStyle(GUI.skin.label);
                estiloTexto.normal.textColor = new Color(1f, 0.96f, 0.88f);
                estiloTexto.wordWrap = true;

                estiloTextoCentro = new GUIStyle(estiloTexto);
                estiloTextoCentro.alignment = TextAnchor.MiddleCenter;

                estiloPequeno = new GUIStyle(GUI.skin.label);
                estiloPequeno.normal.textColor = new Color(0.88f, 0.90f, 0.95f);
                estiloPequeno.wordWrap = true;

                estiloPequenoCentro = new GUIStyle(estiloPequeno);
                estiloPequenoCentro.alignment = TextAnchor.MiddleCenter;

                estiloBotao = new GUIStyle(GUI.skin.button);
                estiloBotao.fontStyle = FontStyle.Bold;
                estiloBotao.wordWrap = true;
                estiloBotao.normal.background = TexCor(new Color(0.46f, 0.31f, 0.17f, 0.97f));
                estiloBotao.hover.background = TexCor(new Color(0.60f, 0.41f, 0.22f, 0.98f));
                estiloBotao.active.background = TexCor(new Color(0.38f, 0.25f, 0.13f, 0.98f));
                estiloBotao.normal.textColor = Color.white;
                estiloBotao.hover.textColor = Color.white;
                estiloBotao.active.textColor = Color.white;

                estiloBotaoGrande = new GUIStyle(estiloBotao);
                estiloBotaoGrande.normal.background = TexCor(new Color(0.78f, 0.52f, 0.16f, 0.98f));
                estiloBotaoGrande.hover.background = TexCor(new Color(0.92f, 0.64f, 0.20f, 0.99f));
                estiloBotaoGrande.active.background = TexCor(new Color(0.60f, 0.37f, 0.12f, 0.99f));

                // Lote 6: imagem BotaoAcao do kit, se o PNG existir,
                // vira o fundo dos botoes (foco clareia pelo tint).
                Texture2D texBotao = ModelosQuest.TexturaInterface("BotaoAcao");
                if (texBotao != null)
                {
                    estiloBotao.normal.background = texBotao;
                    estiloBotao.hover.background = texBotao;
                    estiloBotao.active.background = texBotao;
                    estiloBotao.border = new RectOffset(18, 18, 18, 18);
                    estiloBotaoGrande.normal.background = texBotao;
                    estiloBotaoGrande.hover.background = texBotao;
                    estiloBotaoGrande.active.background = texBotao;
                    estiloBotaoGrande.border = new RectOffset(18, 18, 18, 18);
                }

                estiloPlacaMapa = new GUIStyle(GUI.skin.label);
                estiloPlacaMapa.alignment = TextAnchor.MiddleCenter;
                estiloPlacaMapa.fontStyle = FontStyle.Bold;
                estiloPlacaMapa.normal.textColor = new Color(1f, 0.93f, 0.75f);
                estiloPlacaMapa.wordWrap = true;
                estiloPlacaDetalhe = new GUIStyle(GUI.skin.label);
                estiloPlacaDetalhe.alignment = TextAnchor.MiddleCenter;
                estiloPlacaDetalhe.normal.textColor =
                    new Color(0.92f, 0.94f, 0.98f);
                estiloPlacaDetalhe.wordWrap = true;
                estiloPlacaMapaPequena = new GUIStyle(estiloPlacaMapa);
                estiloAcaoTitulo = new GUIStyle(GUI.skin.label);
                estiloAcaoTitulo.fontStyle = FontStyle.Bold;
                estiloAcaoTitulo.normal.textColor = Color.white;
                estiloAcaoSub = new GUIStyle(GUI.skin.label);
                estiloAcaoSub.normal.textColor =
                    new Color(0.96f, 0.88f, 0.72f);
                estiloAcaoSub.wordWrap = true;
                // CartaoEvento do kit e pergaminho claro: texto escuro.
                estiloEventoTitulo = new GUIStyle(GUI.skin.label);
                estiloEventoTitulo.fontStyle = FontStyle.Bold;
                estiloEventoTitulo.normal.textColor =
                    new Color(0.30f, 0.20f, 0.10f);
                estiloEventoTexto = new GUIStyle(GUI.skin.label);
                estiloEventoTexto.normal.textColor =
                    new Color(0.36f, 0.26f, 0.16f);
                estiloEventoTexto.wordWrap = true;
            }
            estiloTitulo.fontSize = Mathf.RoundToInt(58f * escalaUI);
            estiloSubtitulo.fontSize = Mathf.RoundToInt(30f * escalaUI);
            estiloTexto.fontSize = Mathf.RoundToInt(22f * escalaUI);
            estiloTextoCentro.fontSize = estiloTexto.fontSize;
            estiloPequeno.fontSize = Mathf.RoundToInt(17f * escalaUI);
            estiloPequenoCentro.fontSize = estiloPequeno.fontSize;
            estiloBotao.fontSize = Mathf.RoundToInt(21f * escalaUI);
            estiloBotaoGrande.fontSize = Mathf.RoundToInt(27f * escalaUI);
            if (estiloPlacaMapa != null)
            {
                estiloPlacaMapa.fontSize = Mathf.RoundToInt(15f * escalaUI);
                estiloPlacaDetalhe.fontSize = Mathf.RoundToInt(12.5f * escalaUI);
                estiloPlacaMapaPequena.fontSize = Mathf.RoundToInt(12f * escalaUI);
                estiloAcaoTitulo.fontSize = Mathf.RoundToInt(21f * escalaUI);
                estiloAcaoSub.fontSize = Mathf.RoundToInt(13.5f * escalaUI);
                estiloEventoTitulo.fontSize = Mathf.RoundToInt(17f * escalaUI);
                estiloEventoTexto.fontSize = Mathf.RoundToInt(14f * escalaUI);
            }
        }

        // Lote 7: texto medido de verdade (CalcSize/CalcHeight).
        // Uma linha: encolhe a fonte ate caber, nunca quebra nem
        // corta. Quebra: encolhe ate caber na altura do retangulo.
        void RotuloUmaLinha(Rect rect, string texto, GUIStyle estilo)
        {
            int fonte = estilo.fontSize;
            bool quebra = estilo.wordWrap;
            estilo.wordWrap = false;
            GUIContent conteudo = new GUIContent(texto);
            int minimo = Mathf.Max(9, Mathf.RoundToInt(fonte * 0.50f));
            while (estilo.fontSize > minimo &&
                   estilo.CalcSize(conteudo).x > rect.width)
                estilo.fontSize--;
            GUI.Label(rect, conteudo, estilo);
            estilo.fontSize = fonte;
            estilo.wordWrap = quebra;
        }

        void RotuloQuebra(Rect rect, string texto, GUIStyle estilo)
        {
            int fonte = estilo.fontSize;
            bool quebra = estilo.wordWrap;
            estilo.wordWrap = true;
            GUIContent conteudo = new GUIContent(texto);
            int minimo = Mathf.Max(9, Mathf.RoundToInt(fonte * 0.55f));
            while (estilo.fontSize > minimo &&
                   estilo.CalcHeight(conteudo, rect.width) > rect.height)
                estilo.fontSize--;
            GUI.Label(rect, conteudo, estilo);
            estilo.fontSize = fonte;
            estilo.wordWrap = quebra;
        }

        // Moldura (so borda) em volta do retangulo: foco/hover sem
        // cobrir texto nem imagem, como o retangulo cheio fazia.
        void MolduraRetangulo(Rect rect, Color cor, float espessura)
        {
            GUI.DrawTexture(new Rect(rect.x - espessura, rect.y - espessura,
                                     rect.width + espessura * 2f, espessura),
                            TexCor(cor));
            GUI.DrawTexture(new Rect(rect.x - espessura, rect.yMax,
                                     rect.width + espessura * 2f, espessura),
                            TexCor(cor));
            GUI.DrawTexture(new Rect(rect.x - espessura, rect.y,
                                     espessura, rect.height), TexCor(cor));
            GUI.DrawTexture(new Rect(rect.xMax, rect.y,
                                     espessura, rect.height), TexCor(cor));
        }

        Vector2 mouseAnterior;
        bool mouseConhecido;

        // Botao navegavel: mouse continua valendo, mas o foco dourado
        // anda com setas/WASD/analogico/D-pad e confirma com A/Enter.
        // Registra um botao no foco navegavel e desenha o brilho
        // dourado se ele estiver focado. Retorna o indice.
        int RegistrarBotao(Rect rect, out bool focado)
        {
            int indice = totalBotoesFrame++;
            botoesHabilitadosFrame.Add(GUI.enabled);
            // Hover de verdade: mexer o mouse sobre o botao passa o
            // foco para ele (mouse parado nao rouba o controle).
            bool sobre = GUI.enabled &&
                         rect.Contains(Event.current.mousePosition);
            if (sobre && mouseConhecido &&
                Vector2.Distance(Event.current.mousePosition,
                                 mouseAnterior) > 3f)
                focoIndice = indice;
            focado = GUI.enabled && indice == focoIndice;
            if (focado)
                MolduraRetangulo(rect, new Color(1f, 0.82f, 0.30f, 0.98f),
                                 3.5f * escalaUI);
            else if (sobre)
                MolduraRetangulo(rect, new Color(1f, 0.95f, 0.80f, 0.85f),
                                 2f * escalaUI);
            return indice;
        }

        bool ConfirmacaoDoFoco(bool focado)
        {
            if (focado && confirmarPendente &&
                Event.current.type == EventType.Repaint)
            {
                confirmarPendente = false;
                return true;
            }
            return false;
        }

        bool Botao(Rect rect, string texto, bool grande = false)
        {
            bool focado;
            RegistrarBotao(rect, out focado);
            // Fundo desenhado na mao (imagem do kit ou madeira por
            // codigo), como no BotaoAcaoTurno: o fundo pelo GUIStyle
            // sumia no botao contextual (foto: "ENTRAR NO VILAREJO"
            // fantasma, texto branco sobre a grama).
            bool fundoDesenhado = grande &&
                DesenharImagemInterface("BotaoAcao", rect);
            if (grande && !fundoDesenhado)
            {
                GUI.DrawTexture(rect, TexCor(grande
                    ? new Color(0.62f, 0.42f, 0.18f, 0.98f)
                    : new Color(0.46f, 0.31f, 0.17f, 0.97f)));
                float borda = 3f * escalaUI;
                Color dourado = new Color(0.92f, 0.72f, 0.30f);
                GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, borda),
                                TexCor(dourado));
                GUI.DrawTexture(new Rect(rect.x, rect.yMax - borda,
                                         rect.width, borda), TexCor(dourado));
                GUI.DrawTexture(new Rect(rect.x, rect.y, borda, rect.height),
                                TexCor(dourado));
                GUI.DrawTexture(new Rect(rect.xMax - borda, rect.y,
                                         borda, rect.height), TexCor(dourado));
            }
            Color fundoAnterior = GUI.backgroundColor;
            if (focado) GUI.backgroundColor = new Color(1.25f, 1.12f, 0.75f);
            GUIStyle estilo = grande ? estiloBotaoGrande : estiloBotao;
            int fonte = estilo.fontSize;
            bool quebra = estilo.wordWrap;
            estilo.wordWrap = false;
            GUIContent conteudo = new GUIContent(texto);
            int minimo = Mathf.Max(9, Mathf.RoundToInt(fonte * 0.50f));
            while (estilo.fontSize > minimo &&
                   estilo.CalcSize(conteudo).x > rect.width - 16f * escalaUI)
                estilo.fontSize--;
            bool clicou = GUI.Button(rect, conteudo, estilo);
            estilo.fontSize = fonte;
            estilo.wordWrap = quebra;
            GUI.backgroundColor = fundoAnterior;
            if (ConfirmacaoDoFoco(focado)) clicou = true;
            if (clicou) sons.Tocar("clique");
            return clicou;
        }

        // Botao transparente sobre desenho proprio (Bolsa/Mapa nos
        // cantos): clica com mouse e entra no foco do controle.
        bool BotaoInvisivel(Rect rect)
        {
            bool focado;
            RegistrarBotao(rect, out focado);
            bool clicou = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (ConfirmacaoDoFoco(focado)) clicou = true;
            if (clicou) sons.Tocar("clique");
            return clicou;
        }

        Texture2D texturaCirculo;
        void Circulo(Rect rect, Color cor)
        {
            if (texturaCirculo == null)
            {
                int n = 64;
                texturaCirculo = new Texture2D(n, n);
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f;
                        float dy = (y + 0.5f) / n * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01((1f - d) * n * 0.5f);
                        texturaCirculo.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                texturaCirculo.Apply();
            }
            Color anterior = GUI.color;
            GUI.color = cor;
            GUI.DrawTexture(rect, texturaCirculo);
            GUI.color = anterior;
        }

        // Imagem do kit de interface (Resources/Interface/<nome>.png)
        // desenhada no retangulo; false sem o PNG (fallback por codigo).
        bool DesenharImagemInterface(string nome, Rect rect)
        {
            Texture2D tex = ModelosQuest.TexturaInterface(nome);
            if (tex == null) return false;
            GUI.DrawTexture(rect, tex);
            return true;
        }

        // Cadeado do mapa do alto/portao: imagem do kit ou desenho.
        void DesenharCadeado(Rect rect, Color corGema)
        {
            if (DesenharImagemInterface("IconePortaoTrancado", rect))
                return;
            float cx = rect.center.x;
            // Arco
            Circulo(new Rect(cx - rect.width * 0.30f, rect.y,
                             rect.width * 0.60f, rect.height * 0.55f),
                    new Color(0.62f, 0.66f, 0.72f));
            Circulo(new Rect(cx - rect.width * 0.17f, rect.y + rect.height * 0.13f,
                             rect.width * 0.34f, rect.height * 0.34f),
                    new Color(0.20f, 0.16f, 0.12f, 0.95f));
            // Corpo dourado + gema na cor da chave que falta
            GUI.DrawTexture(new Rect(rect.x + rect.width * 0.08f,
                                     rect.y + rect.height * 0.38f,
                                     rect.width * 0.84f, rect.height * 0.58f),
                            TexCor(new Color(0.92f, 0.70f, 0.26f)));
            Circulo(new Rect(cx - rect.width * 0.14f,
                             rect.y + rect.height * 0.52f,
                             rect.width * 0.28f, rect.width * 0.28f), corGema);
        }

        // Painel de madeira com moldura dourada, no espirito da
        // referencia v2: imagem PainelMadeira do kit se existir,
        // senao desenhado por codigo (sem copiar arte).
        void PainelMadeira(Rect rect)
        {
            if (DesenharImagemInterface("PainelMadeira", rect))
                return;
            GUI.DrawTexture(rect, TexCor(new Color(0.36f, 0.23f, 0.13f, 0.97f)));
            float b = 5f * escalaUI;
            Color dourado = new Color(0.85f, 0.65f, 0.28f, 1f);
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, b), TexCor(dourado));
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - b, rect.width, b), TexCor(dourado));
            GUI.DrawTexture(new Rect(rect.x, rect.y, b, rect.height), TexCor(dourado));
            GUI.DrawTexture(new Rect(rect.xMax - b, rect.y, b, rect.height), TexCor(dourado));
            // Veios da madeira
            for (int i = 1; i <= 3; i++)
            {
                float y = rect.y + rect.height * i / 4f;
                GUI.DrawTexture(new Rect(rect.x + b, y, rect.width - b * 2f, 2f),
                                TexCor(new Color(0.28f, 0.18f, 0.10f, 0.55f)));
            }
            // Pregos nos cantos
            float prego = 9f * escalaUI;
            Circulo(new Rect(rect.x + 6f * escalaUI, rect.y + 6f * escalaUI, prego, prego),
                    new Color(0.55f, 0.42f, 0.22f));
            Circulo(new Rect(rect.xMax - 6f * escalaUI - prego, rect.y + 6f * escalaUI, prego, prego),
                    new Color(0.55f, 0.42f, 0.22f));
            Circulo(new Rect(rect.x + 6f * escalaUI, rect.yMax - 6f * escalaUI - prego, prego, prego),
                    new Color(0.55f, 0.42f, 0.22f));
            Circulo(new Rect(rect.xMax - 6f * escalaUI - prego,
                             rect.yMax - 6f * escalaUI - prego, prego, prego),
                    new Color(0.55f, 0.42f, 0.22f));
        }

        // Retrato circular provisorio do heroi (pai/mãe das
        // referencias): rosto, cabelo e acessorio desenhados.
        void DesenharRetrato(Rect rect)
        {
            bool pai = save.heroi == 0;
            Circulo(rect, new Color(0.92f, 0.72f, 0.30f)); // aro dourado
            float m = rect.width * 0.07f;
            Rect dentro = new Rect(rect.x + m, rect.y + m,
                                   rect.width - m * 2f, rect.height - m * 2f);
            Circulo(dentro, pai ? new Color(0.35f, 0.55f, 0.90f)
                                : new Color(0.45f, 0.78f, 0.50f));
            Color pele = pai ? new Color(1f, 0.85f, 0.70f)
                             : new Color(0.72f, 0.50f, 0.36f);
            float cx = dentro.center.x;
            float cy = dentro.center.y;
            float r = dentro.width * 0.5f;
            // Cabelo
            Color cabelo = pai ? new Color(0.10f, 0.09f, 0.11f)
                               : new Color(0.38f, 0.24f, 0.14f);
            if (pai)
            {
                Circulo(new Rect(cx - r * 0.62f, cy - r * 0.95f, r * 1.24f, r * 1.05f), cabelo);
                // Pluma vermelha
                Circulo(new Rect(cx - r * 0.95f, cy - r * 1.05f, r * 0.55f, r * 0.38f),
                        new Color(0.88f, 0.22f, 0.24f));
            }
            else
            {
                for (int i = 0; i < 7; i++)
                {
                    float ang = Mathf.PI * (0.05f + i * 0.15f);
                    Circulo(new Rect(cx + Mathf.Cos(ang) * r * 0.62f - r * 0.30f,
                                     cy - Mathf.Sin(ang) * r * 0.72f - r * 0.30f,
                                     r * 0.60f, r * 0.60f), cabelo);
                }
                // Folhinha verde
                Circulo(new Rect(cx + r * 0.42f, cy - r * 0.98f, r * 0.42f, r * 0.24f),
                        new Color(0.35f, 0.82f, 0.38f));
            }
            // Rosto
            Circulo(new Rect(cx - r * 0.55f, cy - r * 0.62f, r * 1.10f, r * 1.10f), pele);
            // Olhos e sorriso
            Circulo(new Rect(cx - r * 0.34f, cy - r * 0.16f, r * 0.16f, r * 0.16f),
                    new Color(0.15f, 0.12f, 0.10f));
            Circulo(new Rect(cx + r * 0.18f, cy - r * 0.16f, r * 0.16f, r * 0.16f),
                    new Color(0.15f, 0.12f, 0.10f));
            Circulo(new Rect(cx - r * 0.18f, cy + r * 0.14f, r * 0.36f, r * 0.18f),
                    new Color(0.75f, 0.38f, 0.32f));
            // Roupa/capa embaixo, na cor da peca equipada
            Color corRoupa = Catalogo.EquipPorId(save.equipRoupa).cor;
            GUI.DrawTexture(new Rect(cx - r * 0.72f, cy + r * 0.52f,
                                     r * 1.44f, r * 0.48f), TexCor(corRoupa));
            if (pai)
            {
                // Coracao prateado do escudo
                Circulo(new Rect(cx - r * 0.20f, cy + r * 0.58f, r * 0.40f, r * 0.36f),
                        new Color(0.88f, 0.92f, 0.98f));
            }
            else
            {
                // Estrela do cajado
                Circulo(new Rect(cx + r * 0.52f, cy + r * 0.42f, r * 0.34f, r * 0.34f),
                        Catalogo.EquipPorId(save.equipCajado).cor);
            }
            // Selo de nivel no canto do retrato
            float selo = rect.width * 0.34f;
            Rect seloRect = new Rect(rect.x - selo * 0.18f,
                                     rect.yMax - selo * 0.82f, selo, selo);
            Circulo(seloRect, new Color(0.30f, 0.20f, 0.12f));
            Circulo(new Rect(seloRect.x + 3f, seloRect.y + 3f,
                             selo - 6f, selo - 6f),
                    new Color(0.92f, 0.72f, 0.30f));
            RotuloUmaLinha(seloRect, save.nivel.ToString(), estiloTextoCentro);
        }

        void DesenharBussola(Rect rect)
        {
            Circulo(rect, new Color(0.92f, 0.72f, 0.30f));
            float m = rect.width * 0.08f;
            Rect dentro = new Rect(rect.x + m, rect.y + m,
                                   rect.width - m * 2f, rect.height - m * 2f);
            Circulo(dentro, new Color(0.96f, 0.92f, 0.80f));
            float cx = dentro.center.x;
            float cy = dentro.center.y;
            float r = dentro.width * 0.5f;
            // Agulha: metade vermelha para o norte, metade escura
            GUIUtility.RotateAroundPivot(24f, dentro.center);
            GUI.DrawTexture(new Rect(cx - r * 0.10f, cy - r * 0.82f,
                                     r * 0.20f, r * 0.82f),
                            TexCor(new Color(0.88f, 0.25f, 0.22f)));
            GUI.DrawTexture(new Rect(cx - r * 0.10f, cy,
                                     r * 0.20f, r * 0.82f),
                            TexCor(new Color(0.25f, 0.28f, 0.38f)));
            GUIUtility.RotateAroundPivot(-24f, dentro.center);
            Circulo(new Rect(cx - r * 0.16f, cy - r * 0.16f, r * 0.32f, r * 0.32f),
                    new Color(0.85f, 0.65f, 0.28f));
            GUI.Label(new Rect(cx - r * 0.3f, dentro.y - 2f, r * 0.6f, r * 0.5f),
                      "N", estiloPequenoCentro);
        }

        void Painel(Rect rect, bool escuro = false)
        {
            GUI.Box(rect, GUIContent.none, escuro ? estiloPainelEscuro : estiloPainel);
        }

        void Barra(Rect rect, float fracao, Color cor, string texto)
        {
            fracao = Mathf.Clamp01(fracao);
            GUI.DrawTexture(rect, TexCor(new Color(0.08f, 0.09f, 0.13f, 0.95f)));
            Rect dentro = new Rect(rect.x + 2f, rect.y + 2f,
                                   Mathf.Max(0f, (rect.width - 4f) * fracao), rect.height - 4f);
            GUI.DrawTexture(dentro, TexCor(cor));
            RotuloUmaLinha(rect, texto, estiloPequenoCentro);
        }

        void OnGUI()
        {
            PrepararEstilos();
            totalBotoesFrame = 0;
            botoesHabilitadosFrame.Clear();
            DesenharInterface();
            mouseAnterior = Event.current.mousePosition;
            mouseConhecido = true;
            botoesHabilitadosUltimo = new List<bool>(botoesHabilitadosFrame);
        }

        void DesenharInterface()
        {
            if (mapaMundiAberto)
            {
                DesenharMapaMundi();
                return;
            }
            if (bauAberto)
            {
                DesenharHud();
                DesenharBau();
                return;
            }
            if (dialogoAberto)
            {
                if (tela == Tela.Batalha) DesenharBatalha();
                else DesenharHud();
                DesenharDialogo();
                DesenharTransicao();
                return;
            }
            if (mensagemAberta || promptAberto)
            {
                if (tela == Tela.Batalha) DesenharBatalha();
                else if (tela == Tela.Mapa || tela == Tela.Vilarejo ||
                         tela == Tela.VilarejoInterno)
                    DesenharHud();
                DesenharOverlays();
                DesenharTransicao();
                return;
            }

            switch (tela)
            {
                case Tela.Titulo: DesenharTitulo(); break;
                case Tela.EscolhaHeroi: DesenharEscolhaHeroi(); break;
                case Tela.ComoJogar: DesenharComoJogar(); break;
                case Tela.Mapa: DesenharMapa(); break;
                case Tela.Vilarejo: DesenharVilarejo(); break;
                case Tela.VilarejoInterno: DesenharVilarejoInterno(); break;
                case Tela.Batalha: DesenharBatalha(); break;
                case Tela.Vitoria: DesenharVitoria(); break;
            }
            DesenharTransicao();
        }

        // Fade de transicao (entrar/sair da batalha em outro local)
        void DesenharTransicao()
        {
            if (transicaoAlpha > 0.01f)
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
                                TexCor(new Color(0f, 0f, 0f, transicaoAlpha)));
        }

        // Objetivo curto so para o painel do topo (o texto longo
        // continua nas mensagens). Mesmos dados de TextoObjetivo.
        string TextoObjetivoCurto()
        {
            if (save.chefeFinalDerrotado)
                return "Sua filha foi resgatada. Obrigado por jogar!";
            int proxima = save.ProximaRegiao();
            if (proxima <= 5)
                return "Objetivo: derrote " +
                       Catalogo.Subchefes[proxima - 1].nome + " (" +
                       Catalogo.NomesRegiao[proxima] + ") · " +
                       Catalogo.NomesChave[proxima - 1] + " (" +
                       save.TotalChaves + "/5)";
            if (!save.portaoAberto)
                return "Objetivo: vá ao Portão das 5 Chaves, ao norte";
            return "Objetivo: derrote o Soberano e resgate sua filha!";
        }

        void DesenharHud()
        {
            // Lote 7: topo em tres colunas que nunca se sobrepoem
            // (status | objetivo | evento), larguras limitadas pela
            // tela e todo texto medido com margem interna real
            // (a moldura das imagens do kit ocupa ~6% das laterais).
            float margem = 12f * escalaUI;
            float vao = 10f * escalaUI;
            float statusW = Mathf.Min(430f * escalaUI, Screen.width * 0.34f);
            float eventoW = Mathf.Min(380f * escalaUI, Screen.width * 0.30f);
            float meioW = Screen.width - statusW - eventoW -
                          margem * 2f - vao * 2f;
            float objetivoW = Mathf.Min(660f * escalaUI, meioW);
            float objetivoX = margem + statusW + vao +
                              (meioW - objetivoW) / 2f;

            // ----- Topo-esquerda: retrato, nome, HP/Magia, ouro
            Rect painelStatus = new Rect(margem, margem,
                                         statusW, 132f * escalaUI);
            PainelMadeira(painelStatus);
            float retratoTam = 104f * escalaUI;
            DesenharRetrato(new Rect(painelStatus.x + 16f * escalaUI,
                                     painelStatus.y + 14f * escalaUI,
                                     retratoTam, retratoTam));
            float tx = painelStatus.x + 132f * escalaUI;
            float tw = painelStatus.xMax - 18f * escalaUI - tx;
            RotuloUmaLinha(new Rect(tx, painelStatus.y + 10f * escalaUI,
                                    tw, 30f * escalaUI),
                           (save.heroi == 0 ? "PAI · O GUARDIÃO"
                                            : "MÃE · A ESTRATEGISTA") +
                           "  Nv. " + save.nivel, estiloTexto);
            Barra(new Rect(tx, painelStatus.y + 44f * escalaUI, tw, 22f * escalaUI),
                  (float)save.hp / Regras.HpMax(save), new Color(0.88f, 0.30f, 0.25f),
                  "HP " + save.hp + "/" + Regras.HpMax(save));
            Barra(new Rect(tx, painelStatus.y + 70f * escalaUI, tw, 22f * escalaUI),
                  (float)save.mp / Regras.MpMax(save), new Color(0.30f, 0.55f, 0.95f),
                  "Magia " + save.mp + "/" + Regras.MpMax(save));
            Circulo(new Rect(tx, painelStatus.y + 98f * escalaUI,
                             22f * escalaUI, 22f * escalaUI),
                    new Color(0.98f, 0.80f, 0.28f));
            RotuloUmaLinha(new Rect(tx + 27f * escalaUI,
                                    painelStatus.y + 97f * escalaUI,
                                    tw - 27f * escalaUI, 26f * escalaUI),
                           save.ouro + " G   (banco " + save.banco + ")" +
                           (save.envenenado ? "  ENVENENADO" : ""),
                           estiloPequeno);
            // ATQ/DEF/MAG + chaves sob o painel, mesma largura dele
            Rect stats = new Rect(margem, painelStatus.yMax + 6f * escalaUI,
                                  statusW, 34f * escalaUI);
            Painel(stats, true);
            RotuloUmaLinha(new Rect(stats.x + 12f * escalaUI,
                                    stats.y + 4f * escalaUI,
                                    statusW - 168f * escalaUI, 26f * escalaUI),
                           "ATQ " + Regras.Ataque(save) +
                           "  DEF " + Regras.Defesa(save) +
                           "  MAG " + Regras.Magia(save), estiloPequeno);
            string[] letras = { "F", "A", "T", "L", "G" };
            for (int i = 0; i < 5; i++)
            {
                Rect r = new Rect(stats.xMax - 154f * escalaUI + i * 30f * escalaUI,
                                  stats.y + 4f * escalaUI,
                                  26f * escalaUI, 26f * escalaUI);
                Circulo(r, save.TemChave(i)
                    ? Catalogo.CoresChave[i]
                    : new Color(0.25f, 0.27f, 0.33f, 0.95f));
                RotuloUmaLinha(r, letras[i], estiloPequenoCentro);
            }

            // ----- Topo centro: onde esta, Semana/Dia e objetivo
            CasaDados casaHud = mapa.Casa(save.casaAtual);
            string ondeEstou = tela == Tela.VilarejoInterno
                ? "Vilarejo Inicial (por dentro)"
                : Catalogo.NomesRegiao[Mathf.Clamp(casaHud.regiao, 0, 6)];
            Rect painelObjetivo = new Rect(objetivoX, margem,
                                           objetivoW, 100f * escalaUI);
            PainelMadeira(painelObjetivo);
            RotuloUmaLinha(new Rect(painelObjetivo.x + 24f * escalaUI,
                                    painelObjetivo.y + 10f * escalaUI,
                                    objetivoW - 48f * escalaUI, 30f * escalaUI),
                           ondeEstou + "  ·  " + TextoSemanaDia(),
                           estiloTextoCentro);
            RotuloQuebra(new Rect(painelObjetivo.x + 24f * escalaUI,
                                  painelObjetivo.y + 42f * escalaUI,
                                  objetivoW - 48f * escalaUI, 50f * escalaUI),
                         TextoObjetivoCurto(), estiloPequenoCentro);

            // ----- Topo-direita: cartao do evento da semana
            Rect painelEvento = new Rect(Screen.width - margem - eventoW,
                                         margem, eventoW, 118f * escalaUI);
            bool cartaoImagem =
                DesenharImagemInterface("CartaoEvento", painelEvento);
            if (!cartaoImagem) PainelMadeira(painelEvento);
            EventoSemanaDef evento = EventoAtualDef();
            // Margem interna do pergaminho: moldura da imagem tem
            // ~6% de cada lado; texto comeca depois dela.
            float ex = painelEvento.x + 34f * escalaUI;
            if (evento != null)
                Circulo(new Rect(ex, painelEvento.y + 16f * escalaUI,
                                 20f * escalaUI, 20f * escalaUI), evento.cor);
            RotuloUmaLinha(new Rect(ex + 26f * escalaUI,
                                    painelEvento.y + 12f * escalaUI,
                                    painelEvento.xMax - 62f * escalaUI -
                                        (ex + 26f * escalaUI),
                                    28f * escalaUI),
                           evento != null ? "★ Evento: " + evento.nome
                                          : "Sem evento esta semana",
                           cartaoImagem ? estiloEventoTitulo : estiloTexto);
            RotuloQuebra(new Rect(ex, painelEvento.y + 46f * escalaUI,
                                  eventoW - 68f * escalaUI, 62f * escalaUI),
                         evento != null ? evento.descricao
                                        : "Visite a taverna do vilarejo.",
                         cartaoImagem ? estiloEventoTexto : estiloAcaoSub);
            // Bussola pequena no canto, sem cobrir titulo nem texto
            DesenharBussola(new Rect(painelEvento.xMax - 56f * escalaUI,
                                     painelEvento.y + 10f * escalaUI,
                                     42f * escalaUI, 42f * escalaUI));
        }

        // Botoes de canto da referencia: BOLSA (esquerda) e MAPA
        // (direita), paineis de madeira com desenho proprio. Clicam
        // com mouse e entram no foco do controle; atalhos Y/LB e
        // Start/RB fazem o mesmo.
        // BOLSA (esquerda embaixo) e VER MAPA (direita embaixo), como
        // na referencia v2: pilulas de madeira com icone e rotulo.
        // Imagens BotaoBolsa/BotaoMapa do kit se existirem. Clicam com
        // mouse e entram no foco do controle; atalhos Y/LB e Start/RB.
        void DesenharCantosBolsaMapa(bool interativo)
        {
            // Lote 7: botao mais largo e rotulo medido numa linha so
            // (antes "BOLSA [Y]"/"VER MAPA" quebravam em duas). O
            // icone ja vem pintado na imagem do kit; sem imagem,
            // desenha o icone por codigo no mesmo lugar.
            float largura = Mathf.Min(256f * escalaUI, Screen.width * 0.26f);
            float altura = 64f * escalaUI;
            float margem = 14f * escalaUI;
            Rect bolsa = new Rect(margem, Screen.height - margem - altura,
                                  largura, altura);
            Rect mapaRect = new Rect(Screen.width - margem - largura,
                                     Screen.height - margem - altura,
                                     largura, altura);
            GUI.enabled = interativo;
            if (!DesenharImagemInterface("BotaoBolsa", bolsa))
            {
                PainelMadeira(bolsa);
                DesenharIconeMochila(new Rect(bolsa.x + largura * 0.06f,
                                              bolsa.y + altura * 0.14f,
                                              largura * 0.20f, altura * 0.72f));
            }
            GUIStyle estiloCanto = new GUIStyle(estiloSubtitulo);
            estiloCanto.fontSize = Mathf.RoundToInt(22f * escalaUI);
            RotuloUmaLinha(new Rect(bolsa.x + largura * 0.28f, bolsa.y,
                                    largura * 0.68f, altura),
                           "BOLSA  [Y]", estiloCanto);
            if (BotaoInvisivel(bolsa))
                AbrirBolsa(tela == Tela.VilarejoInterno ? 4 : 2, 1);

            if (!DesenharImagemInterface("BotaoMapa", mapaRect))
            {
                PainelMadeira(mapaRect);
                DesenharIconePergaminho(new Rect(mapaRect.x + largura * 0.05f,
                                                 mapaRect.y + altura * 0.16f,
                                                 largura * 0.22f, altura * 0.68f));
            }
            RotuloUmaLinha(new Rect(mapaRect.x + largura * 0.28f, mapaRect.y,
                                    largura * 0.68f, altura),
                           "VER MAPA  [X]", estiloCanto);
            if (BotaoInvisivel(mapaRect))
            {
                mapaZoom = 1f;
                mapaPan = Vector2.zero;
                mapaMundiAberto = true;
            }
            GUI.enabled = true;
        }

        void DesenharIconeMochila(Rect r)
        {
            Color couro = new Color(0.62f, 0.42f, 0.24f);
            Color couroEscuro = new Color(0.45f, 0.30f, 0.17f);
            // Alca superior
            GUI.DrawTexture(new Rect(r.x + r.width * 0.32f, r.y,
                                     r.width * 0.36f, r.height * 0.14f),
                            TexCor(couroEscuro));
            // Corpo
            GUI.DrawTexture(new Rect(r.x + r.width * 0.08f, r.y + r.height * 0.12f,
                                     r.width * 0.84f, r.height * 0.82f),
                            TexCor(couro));
            // Tampa e bolso frontal
            GUI.DrawTexture(new Rect(r.x + r.width * 0.08f, r.y + r.height * 0.12f,
                                     r.width * 0.84f, r.height * 0.30f),
                            TexCor(couroEscuro));
            GUI.DrawTexture(new Rect(r.x + r.width * 0.26f, r.y + r.height * 0.52f,
                                     r.width * 0.48f, r.height * 0.34f),
                            TexCor(new Color(0.72f, 0.52f, 0.30f)));
            // Fivelas douradas
            Circulo(new Rect(r.x + r.width * 0.44f, r.y + r.height * 0.36f,
                             r.width * 0.12f, r.width * 0.12f),
                    new Color(0.98f, 0.80f, 0.28f));
            GUI.DrawTexture(new Rect(r.x + r.width * 0.18f, r.y + r.height * 0.42f,
                                     r.width * 0.10f, r.height * 0.40f),
                            TexCor(couroEscuro));
            GUI.DrawTexture(new Rect(r.x + r.width * 0.72f, r.y + r.height * 0.42f,
                                     r.width * 0.10f, r.height * 0.40f),
                            TexCor(couroEscuro));
        }

        void DesenharIconePergaminho(Rect r)
        {
            Color papel = new Color(0.94f, 0.86f, 0.66f);
            Color papelEscuro = new Color(0.82f, 0.70f, 0.48f);
            // Corpo enrolado na diagonal (aproximacao com retangulos)
            GUIUtility.RotateAroundPivot(-18f, r.center);
            GUI.DrawTexture(new Rect(r.x + r.width * 0.10f, r.y + r.height * 0.22f,
                                     r.width * 0.80f, r.height * 0.56f),
                            TexCor(papel));
            Circulo(new Rect(r.x, r.y + r.height * 0.18f,
                             r.height * 0.64f, r.height * 0.64f), papelEscuro);
            Circulo(new Rect(r.x + r.width * 0.06f, r.y + r.height * 0.26f,
                             r.height * 0.48f, r.height * 0.48f), papel);
            Circulo(new Rect(r.xMax - r.height * 0.64f, r.y + r.height * 0.18f,
                             r.height * 0.64f, r.height * 0.64f), papelEscuro);
            // Fita vermelha amarrando
            GUI.DrawTexture(new Rect(r.x + r.width * 0.44f, r.y + r.height * 0.16f,
                                     r.width * 0.12f, r.height * 0.68f),
                            TexCor(new Color(0.85f, 0.25f, 0.28f)));
            GUIUtility.RotateAroundPivot(18f, r.center);
        }

        void DesenharTitulo()
        {
            float largura = Mathf.Min(680f * escalaUI, Screen.width * 0.94f);
            float altura = Mathf.Min(560f * escalaUI, Screen.height * 0.94f);
            Rect painel = new Rect((Screen.width - largura) / 2f,
                                   (Screen.height - altura) / 2f, largura, altura);
            Painel(painel);
            float margem = 36f * escalaUI;
            GUI.Label(new Rect(painel.x + margem, painel.y + 22f * escalaUI,
                               largura - margem * 2f, 72f * escalaUI),
                      "QUEST FOR HER", estiloTitulo);
            GUI.Label(new Rect(painel.x + margem, painel.y + 96f * escalaUI,
                               largura - margem * 2f, 38f * escalaUI),
                      "Jornada por Ela", estiloSubtitulo);
            GUI.Label(new Rect(painel.x + margem, painel.y + 142f * escalaUI,
                               largura - margem * 2f, 74f * escalaUI),
                      "O Soberano das Sombras raptou sua filha. Colete as 5 chaves, " +
                      "abra o Portão das 5 Chaves e resgate-a no Reino das Sombras.",
                      estiloTextoCentro);

            float bw = largura - margem * 2f;
            float by = painel.y + 232f * escalaUI;
            float bh = 58f * escalaUI;
            if (confirmarNovoJogo)
            {
                GUI.Label(new Rect(painel.x + margem, by, bw, 64f * escalaUI),
                          "Já existe um jogo salvo (nível " + save.nivel + ", " +
                          save.TotalChaves + "/5 chaves). Começar um novo apaga esse progresso. Continuar?",
                          estiloTextoCentro);
                if (Botao(new Rect(painel.x + margem, by + 76f * escalaUI, bw, bh),
                          "Sim, começar do zero", true))
                {
                    confirmarNovoJogo = false;
                    tela = Tela.EscolhaHeroi;
                }
                if (Botao(new Rect(painel.x + margem, by + 76f * escalaUI + bh + 12f * escalaUI, bw, bh),
                          "Cancelar"))
                {
                    confirmarNovoJogo = false;
                }
                return;
            }

            if (Botao(new Rect(painel.x + margem, by, bw, bh), "NOVO JOGO", true))
            {
                if (TemSave()) confirmarNovoJogo = true;
                else tela = Tela.EscolhaHeroi;
            }
            GUI.enabled = TemSave();
            string textoContinuar = TemSave()
                ? "CONTINUAR  (Nível " + save.nivel + " - " + save.TotalChaves + "/5 chaves)"
                : "CONTINUAR  (sem jogo salvo)";
            if (Botao(new Rect(painel.x + margem, by + bh + 14f * escalaUI, bw, bh), textoContinuar))
                ContinuarJogo();
            GUI.enabled = true;
            if (Botao(new Rect(painel.x + margem, by + (bh + 14f * escalaUI) * 2f, bw, bh),
                      "COMO JOGAR"))
            {
                voltarDeComoJogar = Tela.Titulo;
                tela = Tela.ComoJogar;
            }
            GUI.Label(new Rect(painel.x + margem, painel.y + altura - 40f * escalaUI,
                               largura - margem * 2f, 30f * escalaUI),
                      "RPG de tabuleiro por turnos - 1 jogador", estiloPequenoCentro);
        }

        void DesenharEscolhaHeroi()
        {
            float largura = Mathf.Min(980f * escalaUI, Screen.width * 0.96f);
            float altura = Mathf.Min(560f * escalaUI, Screen.height * 0.94f);
            Rect painel = new Rect((Screen.width - largura) / 2f,
                                   (Screen.height - altura) / 2f, largura, altura);
            Painel(painel);
            GUI.Label(new Rect(painel.x + 30f * escalaUI, painel.y + 18f * escalaUI,
                               largura - 60f * escalaUI, 52f * escalaUI),
                      "Quem parte em busca dela?", estiloSubtitulo);
            GUI.Label(new Rect(painel.x + 30f * escalaUI, painel.y + 72f * escalaUI,
                               largura - 60f * escalaUI, 34f * escalaUI),
                      "A filha bebê, de vestido verde e ursinho, foi levada pelo " +
                      "Soberano das Sombras. Um dos pais fica protegendo o vilarejo; " +
                      "o outro enfrenta o mundo para resgatá-la.", estiloPequenoCentro);

            float cardW = (largura - 90f * escalaUI) / 2f;
            float cardY = painel.y + 122f * escalaUI;
            float cardH = altura - 230f * escalaUI;
            DesenharCardHeroi(new Rect(painel.x + 30f * escalaUI, cardY, cardW, cardH), 0,
                "O PAI - O GUARDIÃO",
                "Cabelo preto, armadura prata, capa e\nlenço vermelhos, espada grande e\nescudo de madeira com coração prateado.\nMais HP e ataque físico.\n\n" +
                "HP 120    MP 30\nAtaque 14    Defesa 9\nMagia 10");
            DesenharCardHeroi(new Rect(painel.x + 60f * escalaUI + cardW, cardY, cardW, cardH), 1,
                "A MÃE - A ESTRATEGISTA",
                "Pele morena, cabelo cacheado com\nfolhinha, roupa e capa verdes, arco\nnas costas e cajado de estrela dourada.\nMais MP e magia.\n\n" +
                "HP 100    MP 55\nAtaque 11    Defesa 8\nMagia 16");

            if (Botao(new Rect(painel.x + largura / 2f - 130f * escalaUI,
                               painel.y + altura - 82f * escalaUI,
                               260f * escalaUI, 54f * escalaUI), "VOLTAR"))
            {
                tela = Tela.Titulo;
            }
        }

        void DesenharCardHeroi(Rect rect, int heroi, string nome, string texto)
        {
            Painel(rect, true);
            GUI.Label(new Rect(rect.x + 18f * escalaUI, rect.y + 14f * escalaUI,
                               rect.width - 36f * escalaUI, 44f * escalaUI),
                      nome, estiloSubtitulo);
            GUI.Label(new Rect(rect.x + 24f * escalaUI, rect.y + 70f * escalaUI,
                               rect.width - 48f * escalaUI, rect.height - 160f * escalaUI),
                      texto, estiloTextoCentro);
            if (Botao(new Rect(rect.x + 24f * escalaUI, rect.y + rect.height - 78f * escalaUI,
                               rect.width - 48f * escalaUI, 56f * escalaUI),
                      "ESCOLHER " + nome, true))
            {
                ComecarNovoJogo(heroi);
            }
        }

        void DesenharComoJogar()
        {
            float largura = Mathf.Min(900f * escalaUI, Screen.width * 0.96f);
            float altura = Mathf.Min(640f * escalaUI, Screen.height * 0.96f);
            Rect painel = new Rect((Screen.width - largura) / 2f,
                                   (Screen.height - altura) / 2f, largura, altura);
            Painel(painel);
            GUI.Label(new Rect(painel.x + 30f * escalaUI, painel.y + 16f * escalaUI,
                               largura - 60f * escalaUI, 48f * escalaUI),
                      "COMO JOGAR", estiloSubtitulo);
            string texto =
                "OBJETIVO: as regiões têm ordem e portão na entrada: 1 Vulcão, " +
                "2 Deserto, 3 Ilhas da Tempestade, 4 Floresta Anciã, 5 Reino de " +
                "Gelo. Derrote o chefe da região para pegar a chave e abrir o " +
                "portão da próxima. Com as 5, abra o Portão das 5 Chaves ao " +
                "norte e derrote o Soberano das Sombras para resgatar sua " +
                "filha. O objetivo no topo sempre mostra a próxima região.\n\n" +
                "AÇÕES DE TURNO (à esquerda): MOVER gira a roleta; HABILIDADES, " +
                "EXAMINAR e MISSÕES são consulta e não gastam o turno (nas " +
                "MISSÕES dá para aceitar ofertas do quadro da taverna). BOLSA " +
                "fica no canto esquerdo de baixo e VER MAPA no direito. Cada " +
                "turno completo avança um dia da semana.\n\n" +
                "ROLETA E ANDAR (sem clicar!): escolha MOVER e ande casa a casa " +
                "se movendo: setas ou WASD no teclado, analógico esquerdo ou " +
                "D-pad no Xbox. Você só para no fim da contagem da roleta: " +
                "passar por cima de vilarejo, baú, arena ou chefe com passos " +
                "restantes não dispara nada; o efeito é só da casa onde pousar. " +
                "Voltar pelo mesmo passo que você acabou de andar DESFAZ o " +
                "passo e devolve o ponto da roleta (o contador sobe).\n\n" +
                "MENUS: setas/WASD/analógico/D-pad movem o foco dourado, A/Enter " +
                "confirma, B/Esc volta. Start/RB (Tab ou M) abre o mapa do alto; " +
                "Y/LB (I ou B) abre a Bolsa. Rodinha do mouse aproxima/afasta " +
                "a câmera e o zoom do mapa.\n\n" +
                "BOLSA (canto esquerdo): itens e equipamentos colecionáveis " +
                "(armas, escudos, roupas e cajados). Batalhas, baús, arenas e " +
                "chefes derrubam peças; o ferreiro vende as próximas. Selecione " +
                "a peça, compare os números e confirme EQUIPAR.\n\n" +
                "CASAS: vermelha batalha (a maioria), baú com roletinha de prêmios, " +
                "estrela evento/sorte, bandeira azul viajante, verde entrada " +
                "do vilarejo, laranja arena opcional, chefe, portão.\n\n" +
                "VIDA NO MAPA: cada semana tem um EVENTO (feira com desconto, " +
                "chuva que cura, vento na roleta, noite dos monstros, semana " +
                "da fortuna, estrelas cadentes), anunciado em painel e indicado " +
                "no HUD. Na TAVERNA, o quadro oferece 3 missões (aceite até 2); " +
                "complete o objetivo e ENTREGUE na taverna para pegar a " +
                "recompensa. Nas casas azuis há VIAJANTES nomeados - mercador, " +
                "ferreira, curandeira e bardo - com ofertas diferentes, e quem " +
                "está em cada casa muda por semana. A música muda com o bioma; " +
                "liga/desliga na pausa (B/Esc).\n\n" +
                "VILAREJO POR DENTRO: entre e ande livre até o mercado, ferreiro, " +
                "hospedaria, taverna e banco. Em casa, converse com quem ficou " +
                "protegendo o vilarejo. Guarde ouro no banco: ao ser derrotado, " +
                "você perde parte do ouro carregado, mas o do banco fica.\n\n" +
                "BATALHA: atacar, magia (custa MP), defender, item ou fugir. De chefe, " +
                "arena e chefe final não dá para fugir. Cada monstro tem uma fraqueza " +
                "(físico ou magia): a taverna conta os segredos. São 10 monstros " +
                "diferentes em cada região!";
            GUI.Label(new Rect(painel.x + 36f * escalaUI, painel.y + 76f * escalaUI,
                               largura - 72f * escalaUI, altura - 170f * escalaUI),
                      texto, estiloTexto);
            if (Botao(new Rect(painel.x + largura / 2f - 130f * escalaUI,
                               painel.y + altura - 80f * escalaUI,
                               260f * escalaUI, 54f * escalaUI), "VOLTAR", true))
            {
                tela = voltarDeComoJogar;
            }
        }

        // Botao de acao do turno: icone desenhado, titulo e subtitulo,
        // fundo BotaoAcao do kit ou madeira por codigo. Entra no foco
        // do controle/teclado e clica com mouse (sem andar clicando).
        bool BotaoAcaoTurno(Rect rect, string titulo, string subtitulo,
                            int icone, bool destaque = false)
        {
            bool focado;
            RegistrarBotao(rect, out focado);
            if (!DesenharImagemInterface("BotaoAcao", rect))
            {
                GUI.DrawTexture(rect, TexCor(destaque || focado
                    ? new Color(0.62f, 0.42f, 0.18f, 0.98f)
                    : new Color(0.46f, 0.31f, 0.17f, 0.97f)));
                float b = 3f * escalaUI;
                Color dourado = new Color(0.92f, 0.72f, 0.30f);
                GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, b), TexCor(dourado));
                GUI.DrawTexture(new Rect(rect.x, rect.yMax - b, rect.width, b), TexCor(dourado));
                GUI.DrawTexture(new Rect(rect.x, rect.y, b, rect.height), TexCor(dourado));
                GUI.DrawTexture(new Rect(rect.xMax - b, rect.y, b, rect.height), TexCor(dourado));
            }
            Rect iconeRect = new Rect(rect.x + 12f * escalaUI,
                                      rect.y + rect.height * 0.18f,
                                      rect.height * 0.64f, rect.height * 0.64f);
            DesenharIconeAcao(iconeRect, icone);
            RotuloUmaLinha(new Rect(rect.x + 66f * escalaUI,
                                    rect.y + 5f * escalaUI,
                                    rect.width - 80f * escalaUI, 28f * escalaUI),
                           titulo, estiloAcaoTitulo);
            RotuloUmaLinha(new Rect(rect.x + 66f * escalaUI,
                                    rect.y + 33f * escalaUI,
                                    rect.width - 80f * escalaUI, 24f * escalaUI),
                           subtitulo, estiloAcaoSub);
            bool clicou = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (ConfirmacaoDoFoco(focado)) clicou = true;
            if (clicou) sons.Tocar("clique");
            return clicou;
        }

        // Icones das acoes desenhados por codigo: 0 pegadas (mover),
        // 1 estrela (habilidades), 2 lupa (examinar), 3 pergaminho
        // (missoes).
        void DesenharIconeAcao(Rect r, int icone)
        {
            Color dourado = new Color(0.98f, 0.82f, 0.38f);
            if (icone == 0)
            {
                Circulo(new Rect(r.x + r.width * 0.08f, r.y + r.height * 0.30f,
                                 r.width * 0.34f, r.height * 0.58f),
                        new Color(0.45f, 0.75f, 1f));
                Circulo(new Rect(r.x + r.width * 0.52f, r.y + r.height * 0.08f,
                                 r.width * 0.34f, r.height * 0.58f),
                        new Color(0.45f, 0.75f, 1f));
            }
            else if (icone == 1)
            {
                Circulo(r, dourado);
                Circulo(new Rect(r.x + r.width * 0.30f, r.y + r.height * 0.30f,
                                 r.width * 0.40f, r.height * 0.40f),
                        new Color(1f, 0.95f, 0.70f));
                GUI.DrawTexture(new Rect(r.x + r.width * 0.44f, r.yMax - r.height * 0.22f,
                                         r.width * 0.12f, r.height * 0.22f),
                                TexCor(new Color(0.55f, 0.38f, 0.20f)));
            }
            else if (icone == 2)
            {
                Circulo(new Rect(r.x, r.y, r.width * 0.72f, r.height * 0.72f),
                        new Color(0.70f, 0.88f, 1f));
                Circulo(new Rect(r.x + r.width * 0.10f, r.y + r.height * 0.10f,
                                 r.width * 0.52f, r.height * 0.52f),
                        new Color(0.85f, 0.95f, 1f));
                GUIUtility.RotateAroundPivot(-45f, r.center);
                GUI.DrawTexture(new Rect(r.center.x - r.width * 0.07f,
                                         r.center.y + r.height * 0.18f,
                                         r.width * 0.14f, r.height * 0.42f),
                                TexCor(new Color(0.45f, 0.30f, 0.16f)));
                GUIUtility.RotateAroundPivot(45f, r.center);
            }
            else
            {
                GUI.DrawTexture(new Rect(r.x + r.width * 0.14f, r.y + r.height * 0.10f,
                                         r.width * 0.72f, r.height * 0.80f),
                                TexCor(new Color(0.94f, 0.86f, 0.66f)));
                for (int i = 0; i < 3; i++)
                    GUI.DrawTexture(new Rect(r.x + r.width * 0.26f,
                                             r.y + r.height * (0.28f + i * 0.20f),
                                             r.width * 0.48f, 3f * escalaUI),
                                    TexCor(new Color(0.55f, 0.42f, 0.28f)));
                Circulo(new Rect(r.x + r.width * 0.62f, r.y + r.height * 0.62f,
                                 r.width * 0.30f, r.width * 0.30f),
                        new Color(0.85f, 0.25f, 0.28f));
            }
        }

        void DesenharMapa()
        {
            DesenharHud();
            CasaDados casa = mapa.Casa(save.casaAtual);

            if (menuPausa)
            {
                DesenharMenuPausa();
                return;
            }
            if (painelHabilidades)
            {
                DesenharPainelHabilidades();
                return;
            }
            if (painelMissoes)
            {
                DesenharPainelMissoes();
                return;
            }

            // Toast que e so o objetivo nao desenha: ele ja esta no
            // painel do topo (foto: barra preta duplicada embaixo).
            if (toastTimer > 0f && !string.IsNullOrEmpty(toast) &&
                !toast.StartsWith("Objetivo:"))
            {
                float tw = Mathf.Min(640f * escalaUI, Screen.width * 0.42f);
                Rect toastRect = new Rect((Screen.width - tw) / 2f,
                                          144f * escalaUI, tw, 58f * escalaUI);
                Painel(toastRect, true);
                RotuloQuebra(new Rect(toastRect.x + 16f * escalaUI,
                                      toastRect.y + 6f * escalaUI,
                                      tw - 32f * escalaUI, 46f * escalaUI),
                             toast, estiloTextoCentro);
            }

            switch (estadoMapa)
            {
                case EstadoMapa.AguardandoRoleta:
                {
                    // ACOES DE TURNO a esquerda, SO as quatro da
                    // referencia v2: MOVER, HABILIDADES, EXAMINAR,
                    // MISSOES. Bolsa e Mapa vivem nos cantos de baixo.
                    float menuX = 22f * escalaUI;
                    float menuY = 240f * escalaUI;
                    float menuW = Mathf.Min(300f * escalaUI,
                                            Screen.width * 0.30f);
                    float itemH = 60f * escalaUI;
                    float passo = itemH + 8f * escalaUI;
                    Rect painelAcoes = new Rect(menuX - 10f * escalaUI,
                                                menuY - 46f * escalaUI,
                                                menuW + 20f * escalaUI,
                                                passo * 4f + 58f * escalaUI);
                    PainelMadeira(painelAcoes);
                    RotuloUmaLinha(new Rect(painelAcoes.x + 16f * escalaUI,
                                            painelAcoes.y + 6f * escalaUI,
                                            painelAcoes.width - 32f * escalaUI,
                                            34f * escalaUI),
                                   "AÇÕES DE TURNO", estiloSubtitulo);
                    if (BotaoAcaoTurno(new Rect(menuX, menuY, menuW, itemH),
                                       "MOVER", "Gira a roleta e anda casa a casa",
                                       0, true))
                        GirarRoleta();
                    if (BotaoAcaoTurno(new Rect(menuX, menuY + passo, menuW, itemH),
                                       "HABILIDADES", "Poderes e recompensas de arena",
                                       1))
                        painelHabilidades = true;
                    if (BotaoAcaoTurno(new Rect(menuX, menuY + passo * 2f, menuW, itemH),
                                       "EXAMINAR", "Olha a casa onde você está",
                                       2))
                        ExaminarCasaAtual();
                    int missoesProntas = 0;
                    for (int i = 0; i < save.missoesAtivas.Count; i++)
                        if (MissaoPronta(i)) missoesProntas++;
                    if (BotaoAcaoTurno(new Rect(menuX, menuY + passo * 3f, menuW, itemH),
                                       "MISSÕES",
                                       save.missoesAtivas.Count == 0
                                           ? "Quadro da taverna: ofertas novas"
                                           : save.missoesAtivas.Count +
                                             " ativa(s)" +
                                             (missoesProntas > 0
                                                 ? " · " + missoesProntas +
                                                   " PRONTA(S)!"
                                                 : " em andamento"),
                                       3))
                    {
                        GarantirQuadroMissoes();
                        painelMissoes = true;
                    }
                    // Acao da casa onde pousou (entrar no vilarejo, falar
                    // com viajante, arena, chefe): fora do painel das
                    // quatro acoes, so quando existe.
                    TipoCasa tipo = casa.TipoEnum;
                    string rotuloContextual = null;
                    if (tipo == TipoCasa.EntradaVilarejo || tipo == TipoCasa.Vilarejo)
                        rotuloContextual = "ENTRAR NO VILAREJO";
                    else if (tipo == TipoCasa.Neutra)
                        rotuloContextual = "FALAR COM " +
                            Catalogo.Viajantes[IndiceViajanteDaCasa(casa)].nomeCurto;
                    else if (tipo == TipoCasa.Arena)
                        rotuloContextual = "DESAFIAR A ARENA";
                    else if (tipo == TipoCasa.Subchefe && !save.TemChave(casa.regiao - 1))
                        rotuloContextual = "DESAFIAR O CHEFE";
                    else if (tipo == TipoCasa.ChefeFinal && !save.chefeFinalDerrotado)
                        rotuloContextual = "ENFRENTAR O SOBERANO";
                    if (rotuloContextual != null &&
                        Botao(new Rect(menuX, painelAcoes.yMax + 10f * escalaUI,
                                       menuW, 56f * escalaUI),
                              rotuloContextual, true))
                    {
                        if (tipo == TipoCasa.EntradaVilarejo ||
                            tipo == TipoCasa.Vilarejo)
                            AbrirVilarejo();
                        else if (tipo == TipoCasa.Neutra)
                            AbrirLojaAmbulante();
                        else
                            ResolverCasaAtual();
                    }
                    DesenharRoletaOrnamental(true);
                    break;
                }
                case EstadoMapa.Girando:
                {
                    DesenharRoletaOrnamental(false);
                    Rect r = RectPilulaRoleta(44f * escalaUI);
                    Painel(r, true);
                    RotuloUmaLinha(r, "Girando a roleta...", estiloSubtitulo);
                    break;
                }
                case EstadoMapa.Movendo:
                case EstadoMapa.EscolhendoCaminho:
                {
                    DesenharRoletaOrnamental(false);
                    Rect r = RectPilulaRoleta(58f * escalaUI);
                    Painel(r, true);
                    RotuloUmaLinha(new Rect(r.x + 14f * escalaUI, r.y + 4f * escalaUI,
                                            r.width - 28f * escalaUI, 28f * escalaUI),
                                   "Roleta: " + roletaMostrado +
                                   "   ·   Faltam " + passosRestantes +
                                   (passosRestantes == 1 ? " casa" : " casas"),
                                   estiloTextoCentro);
                    RotuloUmaLinha(new Rect(r.x + 14f * escalaUI,
                                            r.y + 32f * escalaUI,
                                            r.width - 28f * escalaUI, 22f * escalaUI),
                                   "Setas/WASD ou analógico/D-pad · voltar desfaz",
                                   estiloPequenoCentro);
                    break;
                }
            }
            DesenharCantosBolsaMapa(
                estadoMapa == EstadoMapa.AguardandoRoleta && !menuPausa);
        }

        // Moldura da roleta: bem menor que no lote 6 (370 de
        // largura na escala, contra 500), centro inferior, faixa e
        // placa da imagem acompanhando. O disco 3D (RoletaQuest)
        // foi encolhido e descido para casar com o vazado dela:
        // centro a ~89% da altura, metade de baixo atras da placa
        // e fora da tela, sem cobrir heroi nem centro da tela.
        private Rect RectMolduraRoleta()
        {
            float largura = Mathf.Min(370f * escalaUI, Screen.width * 0.36f);
            float altura = largura * 671f / 1024f; // proporcao do PNG
            return new Rect(Screen.width / 2f - largura / 2f,
                            Screen.height - 2f * escalaUI - altura,
                            largura, altura);
        }

        // Pilula compacta logo acima da faixa da roleta (fora do
        // centro da tela): girando / faltam N casas.
        private Rect RectPilulaRoleta(float altura)
        {
            Rect moldura = RectMolduraRoleta();
            float largura = Mathf.Min(520f * escalaUI, Screen.width * 0.46f);
            return new Rect(Screen.width / 2f - largura / 2f,
                            moldura.y - altura - 8f * escalaUI,
                            largura, altura);
        }

        void DesenharRoletaOrnamental(bool interativo)
        {
            Rect moldura = RectMolduraRoleta();
            bool temImagem = DesenharImagemInterface("MolduraRoleta", moldura);
            if (!temImagem)
            {
                // Sem o PNG: faixa e placa de madeira por codigo nos
                // mesmos lugares, para o texto nao mudar de posicao.
                PainelMadeira(new Rect(moldura.x + moldura.width * 0.14f,
                                       moldura.y + moldura.height * 0.02f,
                                       moldura.width * 0.72f,
                                       moldura.height * 0.16f));
                PainelMadeira(RectPlacaGirar(moldura));
            }
            // Escrita UMA vez so, sobre as pecas da imagem: titulo
            // na faixa creme de cima, GIRAR na placa de madeira de
            // baixo (sem botao com imagem por cima da placa e sem
            // o texto 3D ROLETA atras da faixa, que duplicava).
            GUIStyle estiloFaixa = new GUIStyle(estiloSubtitulo);
            estiloFaixa.normal.textColor = new Color(0.42f, 0.28f, 0.12f);
            estiloFaixa.fontSize = Mathf.RoundToInt(18f * escalaUI);
            RotuloUmaLinha(new Rect(moldura.x + moldura.width * 0.20f,
                                    moldura.y + moldura.height * 0.045f,
                                    moldura.width * 0.60f,
                                    moldura.height * 0.13f),
                           "ROLETA DE MOVIMENTO", estiloFaixa);
            Rect placa = RectPlacaGirar(moldura);
            GUI.enabled = interativo;
            GUIStyle estiloGirar = new GUIStyle(estiloSubtitulo);
            estiloGirar.fontSize = Mathf.RoundToInt(20f * escalaUI);
            RotuloUmaLinha(new Rect(placa.x + placa.width * 0.06f, placa.y,
                                    placa.width * 0.88f, placa.height),
                           interativo ? "▶  GIRAR ROLETA  [A]"
                                      : "GIRAR ROLETA",
                           estiloGirar);
            if (BotaoInvisivel(placa) && interativo)
                GirarRoleta();
            GUI.enabled = true;
        }

        // Placa de madeira de baixo da MolduraRoleta.png, medida na
        // imagem: x 21%-79%, y 81%-96% do retangulo da moldura.
        private Rect RectPlacaGirar(Rect moldura)
        {
            return new Rect(moldura.x + moldura.width * 0.21f,
                            moldura.y + moldura.height * 0.81f,
                            moldura.width * 0.58f,
                            moldura.height * 0.15f);
        }

        void ExaminarCasaAtual()
        {
            CasaDados casa = mapa.Casa(save.casaAtual);
            string descricao;
            switch (casa.TipoEnum)
            {
                case TipoCasa.Vilarejo:
                case TipoCasa.EntradaVilarejo:
                    descricao = "Entrada do Vilarejo Inicial. Pousando aqui no fim " +
                                "da contagem, você pode entrar, comprar, descansar " +
                                "e conversar em casa.";
                    break;
                case TipoCasa.Batalha:
                    descricao = "Território de monstros de " +
                                Catalogo.NomesRegiao[casa.regiao] +
                                ". Pousar aqui no fim da contagem chama batalha.";
                    break;
                case TipoCasa.Bau:
                    descricao = "Um baú espera aqui. Pousando nele, a roletinha " +
                                "decide premio ou armadilha.";
                    break;
                case TipoCasa.Evento:
                    descricao = "Um lugar de sorte e surpresas. Pousar aqui pode " +
                                "render ouro, cura... ou encrenca.";
                    break;
                case TipoCasa.Neutra:
                {
                    ViajanteDef viajante =
                        Catalogo.Viajantes[IndiceViajanteDaCasa(casa)];
                    descricao = "Casa segura. " + viajante.nome + " (" +
                        viajante.oficio.ToLower() + ") está aqui esta semana. " +
                        viajante.fala + " Confirme FALAR COM " +
                        viajante.nomeCurto + " para ver as ofertas.";
                    break;
                }
                case TipoCasa.Arena:
                    descricao = "Arena opcional desta região: horda + elite, " +
                                "recompensa única e sem fugir.";
                    break;
                case TipoCasa.Subchefe:
                    descricao = "Aqui guarda uma das Chaves Elementais. " +
                                "Derrote o chefe para ficá-la.";
                    break;
                case TipoCasa.Portao:
                    descricao = "O Portao das 5 Chaves. Só abre com as cinco " +
                                "chaves dos chefes das regioes.";
                    break;
                case TipoCasa.ChefeFinal:
                    descricao = "O trono do Soberano das Sombras. Sua filha " +
                                "está logo ali.";
                    break;
                default:
                    descricao = "Uma casa do caminho.";
                    break;
            }
            string titulo = string.IsNullOrEmpty(casa.rotulo)
                ? Catalogo.NomesRegiao[casa.regiao]
                : casa.rotulo;
            MostrarMensagem(titulo,
                descricao + "\n\nRegião: " + Catalogo.NomesRegiao[casa.regiao] +
                "   ·   " + TextoSemanaDia() + "\n" + TextoObjetivo() +
                "\nEvento da semana: " + TextoEventoSemana() + " - " +
                (EventoAtualDef() != null ? EventoAtualDef().descricao : "") +
                "\n" + TextoMissoesResumo() +
                "\n\nExaminar não gasta o turno: escolha MOVER quando " +
                "quiser girar a roleta.");
        }

        // HABILIDADES de verdade: os poderes permanentes que o heroi
        // ja tem (recompensas das arenas, que ja valem na batalha/
        // roleta) e onde destravar os que faltam. Cada linha e um
        // botao que explica; nada de botao morto.
        void DesenharPainelHabilidades()
        {
            float largura = Mathf.Min(860f * escalaUI, Screen.width * 0.94f);
            float altura = Mathf.Min(640f * escalaUI, Screen.height * 0.92f);
            Rect painel = new Rect((Screen.width - largura) / 2f,
                                   (Screen.height - altura) / 2f,
                                   largura, altura);
            PainelMadeira(painel);
            GUI.Label(new Rect(painel.x + 28f * escalaUI,
                               painel.y + 14f * escalaUI,
                               largura - 56f * escalaUI, 42f * escalaUI),
                      "HABILIDADES DE " + NomeHeroi().ToUpper(), estiloSubtitulo);
            GUI.Label(new Rect(painel.x + 36f * escalaUI,
                               painel.y + 58f * escalaUI,
                               largura - 72f * escalaUI, 30f * escalaUI),
                      "Nível " + save.nivel + "  ·  XP " + save.xp + "/" +
                      Regras.XpParaProximoNivel(save) +
                      "  ·  ATQ " + Regras.Ataque(save) +
                      "  DEF " + Regras.Defesa(save) +
                      "  MAG " + Regras.Magia(save) +
                      "  ·  Magia de batalha custa " + Regras.CustoMagia +
                      " de MP", estiloPequenoCentro);
            float linhaY = painel.y + 98f * escalaUI;
            float linhaH = (altura - 196f * escalaUI) / 5f;
            for (int i = 0; i < 5; i++)
            {
                bool tem = save.TemHabilidade(i);
                int regiao = i + 1;
                Rect linha = new Rect(painel.x + 36f * escalaUI, linhaY,
                                      largura - 72f * escalaUI,
                                      linhaH - 8f * escalaUI);
                string rotulo = (tem ? "★ ATIVA  " : "TRANCADA · Arena de " +
                                 Catalogo.NomesRegiao[regiao] + "  ") +
                                Catalogo.NomesRecompensaArena[i];
                if (Botao(linha, rotulo, tem))
                {
                    MostrarMensagem(Catalogo.NomesRecompensaArena[i],
                        Catalogo.DescricoesRecompensaArena[i] + "\n\n" +
                        (tem
                            ? "Já é sua: vale o tempo todo, sem gastar turno."
                            : save.RegiaoLiberada(regiao)
                                ? "Destrava vencendo a arena de " +
                                  Catalogo.NomesRegiao[regiao] +
                                  " (casa laranja da região, desafio opcional)."
                                : TextoAvisoPortaoTrancado(regiao) +
                                  " Depois, vença a arena de lá."));
                }
                linhaY += linhaH;
            }
            if (Botao(new Rect(painel.x + largura / 2f - 150f * escalaUI,
                               painel.yMax - 78f * escalaUI,
                               300f * escalaUI, 56f * escalaUI),
                      "VOLTAR  [B]", true))
                painelHabilidades = false;
        }

        // MISSOES de verdade: ativas com progresso, ofertas do quadro
        // da taverna para aceitar aqui mesmo (ate 2 ativas) e desistir
        // de ativa. Entregar e pegar recompensa continua na taverna.
        void DesenharPainelMissoes()
        {
            GarantirQuadroMissoes();
            float largura = Mathf.Min(900f * escalaUI, Screen.width * 0.94f);
            float altura = Mathf.Min(660f * escalaUI, Screen.height * 0.94f);
            Rect painel = new Rect((Screen.width - largura) / 2f,
                                   (Screen.height - altura) / 2f,
                                   largura, altura);
            PainelMadeira(painel);
            GUI.Label(new Rect(painel.x + 28f * escalaUI,
                               painel.y + 14f * escalaUI,
                               largura - 56f * escalaUI, 42f * escalaUI),
                      "MISSÕES DA TAVERNA", estiloSubtitulo);
            GUI.Label(new Rect(painel.x + 36f * escalaUI,
                               painel.y + 58f * escalaUI,
                               largura - 72f * escalaUI, 28f * escalaUI),
                      "Entregues até hoje: " + save.missoesConcluidasTotal +
                      "  ·  recompensa só ao entregar na taverna do vilarejo",
                      estiloPequenoCentro);

            float y = painel.y + 94f * escalaUI;
            GUI.Label(new Rect(painel.x + 36f * escalaUI, y,
                               largura - 72f * escalaUI, 28f * escalaUI),
                      "ATIVAS (" + save.missoesAtivas.Count + "/2)",
                      estiloTexto);
            y += 32f * escalaUI;
            if (save.missoesAtivas.Count == 0)
            {
                GUI.Label(new Rect(painel.x + 36f * escalaUI, y,
                                   largura - 72f * escalaUI, 28f * escalaUI),
                          "Nenhuma ativa. Aceite uma oferta abaixo.",
                          estiloPequeno);
                y += 34f * escalaUI;
            }
            for (int i = 0; i < save.missoesAtivas.Count; i++)
            {
                int id = save.missoesAtivas[i];
                if (id < 0 || id >= Catalogo.Missoes.Length) continue;
                MissaoDef missao = Catalogo.Missoes[id];
                bool pronta = MissaoPronta(i);
                GUI.Label(new Rect(painel.x + 36f * escalaUI, y,
                                   largura - 260f * escalaUI, 30f * escalaUI),
                          (pronta ? "★ PRONTA  " : "") + missao.nome +
                          "  (" + ProgressoMissao(i) + "/" +
                          missao.quantidade + ")",
                          estiloTexto);
                GUI.Label(new Rect(painel.x + 36f * escalaUI,
                                   y + 28f * escalaUI,
                                   largura - 260f * escalaUI, 38f * escalaUI),
                          missao.descricao + "  Recompensa: " +
                          TextoRecompensaMissao(missao) +
                          (pronta ? "  Entregue na taverna!" : ""),
                          estiloPequeno);
                int indice = i;
                if (Botao(new Rect(painel.xMax - 216f * escalaUI, y,
                                   180f * escalaUI, 50f * escalaUI),
                          "DESISTIR"))
                {
                    AbandonarMissao(indice);
                    Toast("Missão abandonada; ela voltou ao quadro.");
                }
                y += 68f * escalaUI;
            }

            y += 8f * escalaUI;
            GUI.Label(new Rect(painel.x + 36f * escalaUI, y,
                               largura - 72f * escalaUI, 28f * escalaUI),
                      "OFERTAS DO QUADRO", estiloTexto);
            y += 32f * escalaUI;
            if (save.missoesOfertadas.Count == 0)
            {
                GUI.Label(new Rect(painel.x + 36f * escalaUI, y,
                                   largura - 72f * escalaUI, 28f * escalaUI),
                          "Quadro vazio por agora; entregue uma missão " +
                          "para renovar.", estiloPequeno);
                y += 34f * escalaUI;
            }
            for (int i = 0; i < save.missoesOfertadas.Count; i++)
            {
                int id = save.missoesOfertadas[i];
                if (id < 0 || id >= Catalogo.Missoes.Length) continue;
                MissaoDef missao = Catalogo.Missoes[id];
                GUI.Label(new Rect(painel.x + 36f * escalaUI, y,
                                   largura - 260f * escalaUI, 30f * escalaUI),
                          missao.nome, estiloTexto);
                GUI.Label(new Rect(painel.x + 36f * escalaUI,
                                   y + 28f * escalaUI,
                                   largura - 260f * escalaUI, 38f * escalaUI),
                          missao.descricao + "  Recompensa: " +
                          TextoRecompensaMissao(missao), estiloPequeno);
                GUI.enabled = save.missoesAtivas.Count < 2;
                if (Botao(new Rect(painel.xMax - 216f * escalaUI, y,
                                   180f * escalaUI, 50f * escalaUI),
                          save.missoesAtivas.Count < 2
                              ? "ACEITAR" : "2 ATIVAS (máx.)", true))
                {
                    if (AceitarMissao(id))
                        Toast("Missão aceita: " + missao.nome);
                }
                GUI.enabled = true;
                y += 68f * escalaUI;
            }

            if (Botao(new Rect(painel.x + largura / 2f - 150f * escalaUI,
                               painel.yMax - 78f * escalaUI,
                               300f * escalaUI, 56f * escalaUI),
                      "VOLTAR  [B]", true))
                painelMissoes = false;
        }

        string DirecaoTexto(CasaDados destino)
        {
            Vector3 delta = destino.Posicao - mapa.PosicaoCasa(save.casaAtual);
            float ang = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
            if (ang < 0f) ang += 360f;
            string[] nomes = { "Norte", "Nordeste", "Leste", "Sudeste",
                               "Sul", "Sudoeste", "Oeste", "Noroeste" };
            int indice = Mathf.RoundToInt(ang / 45f) % 8;
            return nomes[indice];
        }

        string RotuloDestino(CasaDados destino)
        {
            if (!string.IsNullOrEmpty(destino.rotulo)) return destino.rotulo;
            string tipo;
            switch (destino.TipoEnum)
            {
                case TipoCasa.Batalha: tipo = "Batalha"; break;
                case TipoCasa.Evento: tipo = "Evento"; break;
                case TipoCasa.Bau: tipo = "Baú"; break;
                case TipoCasa.Neutra: tipo = "Viajante"; break;
                case TipoCasa.Arena: tipo = "Arena"; break;
                case TipoCasa.Subchefe: tipo = "Subchefe"; break;
                case TipoCasa.Portao: tipo = "Portão"; break;
                case TipoCasa.ChefeFinal: tipo = "Chefe final"; break;
                case TipoCasa.EntradaVilarejo: tipo = "Vilarejo"; break;
                case TipoCasa.Vilarejo: tipo = "Vilarejo"; break;
                default: tipo = "Casa"; break;
            }
            return tipo + " - " + Catalogo.NomesRegiao[destino.regiao];
        }

        void DesenharMenuPausa()
        {
            float largura = Mathf.Min(520f * escalaUI, Screen.width * 0.94f);
            float altura = 502f * escalaUI;
            Rect painel = new Rect((Screen.width - largura) / 2f,
                                   (Screen.height - altura) / 2f, largura, altura);
            Painel(painel);
            GUI.Label(new Rect(painel.x + 24f * escalaUI, painel.y + 16f * escalaUI,
                               largura - 48f * escalaUI, 48f * escalaUI),
                      "PAUSA", estiloSubtitulo);
            float bw = largura - 64f * escalaUI;
            float bh = 58f * escalaUI;
            float by = painel.y + 84f * escalaUI;
            if (Botao(new Rect(painel.x + 32f * escalaUI, by, bw, bh), "CONTINUAR JOGANDO", true))
                menuPausa = false;
            if (Botao(new Rect(painel.x + 32f * escalaUI, by + bh + 14f * escalaUI, bw, bh),
                      "COMO JOGAR"))
            {
                menuPausa = false;
                voltarDeComoJogar = tela;
                tela = Tela.ComoJogar;
            }
            if (Botao(new Rect(painel.x + 32f * escalaUI, by + (bh + 14f * escalaUI) * 2f, bw, bh),
                      save.musicaLigada ? "MÚSICA: LIGADA (desligar)"
                                        : "MÚSICA: DESLIGADA (ligar)"))
            {
                save.musicaLigada = !save.musicaLigada;
                sons.DefinirMusicaLigada(save.musicaLigada);
                Salvar();
            }
            if (Botao(new Rect(painel.x + 32f * escalaUI, by + (bh + 14f * escalaUI) * 3f, bw, bh),
                      "SALVAR E VOLTAR AO TÍTULO"))
            {
                Salvar();
                menuPausa = false;
                if (tela == Tela.VilarejoInterno)
                {
                    mapa.DefinirVilarejoInternoVisivel(false);
                    mapa.DefinirMapaVisivel(true);
                    if (conjugeObj != null) { Destroy(conjugeObj); conjugeObj = null; }
                    PosicionarHeroiNaCasa(save.casaAtual);
                }
                tela = Tela.Titulo;
            }
            GUI.Label(new Rect(painel.x + 32f * escalaUI, painel.y + altura - 44f * escalaUI,
                               bw, 32f * escalaUI),
                      TextoObjetivo(), estiloPequenoCentro);
        }

        void DesenharVitoria()
        {
            DesenharHud();
            float largura = Mathf.Min(760f * escalaUI, Screen.width * 0.95f);
            float altura = Mathf.Min(540f * escalaUI, Screen.height * 0.92f);
            Rect painel = new Rect((Screen.width - largura) / 2f,
                                   (Screen.height - altura) / 2f, largura, altura);
            Painel(painel);
            GUI.Label(new Rect(painel.x + 30f * escalaUI, painel.y + 24f * escalaUI,
                               largura - 60f * escalaUI, 64f * escalaUI),
                      "ELA ESTÁ A SALVO!", estiloTitulo);
            GUI.Label(new Rect(painel.x + 40f * escalaUI, painel.y + 104f * escalaUI,
                               largura - 80f * escalaUI, 150f * escalaUI),
                      "O Soberano das Sombras caiu. Você abraça sua filha no topo da " +
                      "fortaleza enquanto o sol nasce sobre o Reino das Sombras.\n\n" +
                      "A jornada por ela chegou ao fim. A família está reunida de novo.",
                      estiloTextoCentro);
            GUI.Label(new Rect(painel.x + 40f * escalaUI, painel.y + 262f * escalaUI,
                               largura - 80f * escalaUI, 90f * escalaUI),
                      "Nível " + save.nivel + "   -   Turnos: " + save.turnos +
                      "   -   Vitórias: " + save.vitorias + "   -   Derrotas: " + save.derrotas +
                      "\nOuro carregado: " + save.ouro + "   -   No banco: " + save.banco +
                      "\n\nQuest for Her - Jornada por Ela\n" +
                      "Um jogo de Edgar Peixoto, feito com carinho para a familia.",
                      estiloPequenoCentro);
            float bw = (largura - 96f * escalaUI) / 2f;
            if (Botao(new Rect(painel.x + 32f * escalaUI, painel.y + altura - 96f * escalaUI,
                               bw, 62f * escalaUI), "CONTINUAR EXPLORANDO"))
            {
                tela = Tela.Mapa;
                estadoMapa = EstadoMapa.AguardandoRoleta;
            }
            if (Botao(new Rect(painel.x + 64f * escalaUI + bw, painel.y + altura - 96f * escalaUI,
                               bw, 62f * escalaUI), "VOLTAR AO TÍTULO", true))
            {
                Salvar();
                tela = Tela.Titulo;
            }
        }

        void DesenharOverlays()
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
                            TexCor(new Color(0f, 0f, 0f, 0.45f)));
            float largura = Mathf.Min(720f * escalaUI, Screen.width * 0.95f);
            float altura = Mathf.Min(460f * escalaUI, Screen.height * 0.92f);
            Rect painel = new Rect((Screen.width - largura) / 2f,
                                   (Screen.height - altura) / 2f, largura, altura);
            Painel(painel);
            string titulo = promptAberto ? promptTitulo : mensagemTitulo;
            string texto = promptAberto ? promptTexto : mensagemTexto;
            GUI.Label(new Rect(painel.x + 28f * escalaUI, painel.y + 18f * escalaUI,
                               largura - 56f * escalaUI, 52f * escalaUI),
                      titulo, estiloSubtitulo);
            GUI.Label(new Rect(painel.x + 36f * escalaUI, painel.y + 82f * escalaUI,
                               largura - 72f * escalaUI, altura - 190f * escalaUI),
                      texto, estiloTextoCentro);
            if (promptAberto)
            {
                float bw = (largura - 96f * escalaUI) / 2f;
                if (Botao(new Rect(painel.x + 32f * escalaUI, painel.y + altura - 92f * escalaUI,
                                   bw, 60f * escalaUI), "SIM, VAMOS LÁ", true))
                    ResponderPrompt(true);
                if (Botao(new Rect(painel.x + 64f * escalaUI + bw, painel.y + altura - 92f * escalaUI,
                                   bw, 60f * escalaUI), "AGORA NÃO"))
                    ResponderPrompt(false);
            }
            else
            {
                if (Botao(new Rect(painel.x + largura / 2f - 140f * escalaUI,
                                   painel.y + altura - 92f * escalaUI,
                                   280f * escalaUI, 60f * escalaUI), "OK  [A]", true))
                    FecharMensagem();
            }
        }

        // ---------------- Vilarejo por dentro (HUD) ----------------
        void DesenharVilarejoInterno()
        {
            DesenharHud();
            if (menuPausa)
            {
                DesenharMenuPausa();
                return;
            }
            if (toastTimer > 0f && !string.IsNullOrEmpty(toast))
            {
                float tw = Mathf.Min(760f * escalaUI, Screen.width * 0.62f);
                Rect toastRect = new Rect((Screen.width - tw) / 2f - 120f * escalaUI,
                                          92f * escalaUI, tw, 60f * escalaUI);
                Painel(toastRect, true);
                GUI.Label(toastRect, toast, estiloTextoCentro);
            }
            DesenharCantosBolsaMapa(!menuPausa);
            if (pontoProximo != null)
            {
                float largura = 560f * escalaUI;
                Rect r = new Rect(Screen.width / 2f - largura / 2f,
                                  Screen.height - 196f * escalaUI,
                                  largura, 76f * escalaUI);
                Painel(r, true);
                GUI.Label(r, "[A / Enter]  " + pontoProximo.rotulo, estiloSubtitulo);
            }
            else
            {
                GUI.Label(new Rect(Screen.width / 2f - 330f * escalaUI,
                                   Screen.height - 44f * escalaUI,
                                   660f * escalaUI, 32f * escalaUI),
                          "Ande com WASD/setas ou analógico/D-pad   •   " +
                          "Start: mapa-múndi   •   B/Esc: pausa",
                          estiloPequenoCentro);
            }
        }

        // ---------------- Dialogo em casa ----------------
        void DesenharDialogo()
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
                            TexCor(new Color(0f, 0f, 0f, 0.30f)));
            float largura = Mathf.Min(1080f * escalaUI, Screen.width * 0.96f);
            float altura = 230f * escalaUI;
            Rect painel = new Rect((Screen.width - largura) / 2f,
                                   Screen.height - altura - 24f * escalaUI,
                                   largura, altura);
            Painel(painel);
            GUI.Label(new Rect(painel.x + 32f * escalaUI, painel.y + 16f * escalaUI,
                               largura - 64f * escalaUI, 42f * escalaUI),
                      dialogoNome, estiloSubtitulo);
            string fala = dialogoIndice >= 0 &&
                          dialogoIndice < dialogoFalas.Count
                ? dialogoFalas[dialogoIndice] : "";
            GUI.Label(new Rect(painel.x + 40f * escalaUI, painel.y + 70f * escalaUI,
                               largura - 80f * escalaUI, altura - 130f * escalaUI),
                      fala, estiloTextoCentro);
            GUI.Label(new Rect(painel.x + largura - 330f * escalaUI,
                               painel.y + altura - 48f * escalaUI,
                               300f * escalaUI, 34f * escalaUI),
                      "[A / Enter] continuar  (" + (dialogoIndice + 1) + "/" +
                      dialogoFalas.Count + ")", estiloPequeno);
        }

        // ---------------- Roletinha do bau ----------------
        void DesenharBau()
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
                            TexCor(new Color(0f, 0f, 0f, 0.50f)));
            float largura = Mathf.Min(980f * escalaUI, Screen.width * 0.96f);
            float altura = Mathf.Min(620f * escalaUI, Screen.height * 0.94f);
            Rect painel = new Rect((Screen.width - largura) / 2f,
                                   (Screen.height - altura) / 2f, largura, altura);
            Painel(painel);
            GUI.Label(new Rect(painel.x + 28f * escalaUI, painel.y + 18f * escalaUI,
                               largura - 56f * escalaUI, 54f * escalaUI),
                      "BAÚ DO TESOURO", estiloSubtitulo);
            GUI.Label(new Rect(painel.x + 28f * escalaUI, painel.y + 76f * escalaUI,
                               largura - 56f * escalaUI, 34f * escalaUI),
                      bauGirando
                          ? "A roletinha está girando... (A/Enter pula para o resultado)"
                          : "Caiu em: " + BauRotulos[Mathf.Clamp(bauResultado, 0, BauRotulos.Length - 1)] + "!",
                      estiloPequenoCentro);

            Color[] coresBau =
            {
                new Color(0.95f, 0.78f, 0.25f), new Color(0.40f, 0.82f, 0.42f),
                new Color(0.95f, 0.55f, 0.85f), new Color(0.55f, 0.65f, 0.95f),
                new Color(0.98f, 0.62f, 0.20f), new Color(0.88f, 0.30f, 0.25f),
                new Color(0.55f, 0.55f, 0.60f), new Color(0.35f, 0.85f, 0.85f)
            };
            float gradeY = painel.y + 126f * escalaUI;
            float celulaW = (largura - 72f * escalaUI) / 4f;
            float celulaH = 104f * escalaUI;
            for (int i = 0; i < BauRotulos.Length; i++)
            {
                Rect celula = new Rect(painel.x + 28f * escalaUI + (i % 4) * (celulaW + 5f * escalaUI),
                                       gradeY + (i / 4) * (celulaH + 10f * escalaUI),
                                       celulaW - 5f * escalaUI, celulaH);
                bool destaque = i == bauDestaque;
                if (destaque)
                {
                    Rect brilho = new Rect(celula.x - 5f * escalaUI, celula.y - 5f * escalaUI,
                                           celula.width + 10f * escalaUI,
                                           celula.height + 10f * escalaUI);
                    GUI.DrawTexture(brilho, TexCor(new Color(1f, 0.85f, 0.30f, 1f)));
                }
                GUI.DrawTexture(celula, TexCor(destaque
                    ? coresBau[i]
                    : new Color(coresBau[i].r * 0.45f, coresBau[i].g * 0.45f,
                                coresBau[i].b * 0.45f, 0.95f)));
                GUI.Label(celula, BauRotulos[i],
                          destaque ? estiloSubtitulo : estiloTextoCentro);
            }

            float textoY = gradeY + (celulaH + 10f * escalaUI) * 2f + 14f * escalaUI;
            if (!bauGirando)
            {
                GUI.Label(new Rect(painel.x + 36f * escalaUI, textoY,
                                   largura - 72f * escalaUI, 76f * escalaUI),
                          bauTexto, estiloTextoCentro);
                if (Botao(new Rect(painel.x + largura / 2f - 150f * escalaUI,
                                   painel.y + altura - 86f * escalaUI,
                                   300f * escalaUI, 64f * escalaUI), "OK  [A]", true))
                    FecharBau();
            }
        }

        // ---------------- Mapa do alto (Start/RB/canto MAPA) ----------------
        // Lote 3: visao de cima enxergando o mundo inteiro de verdade:
        // biomas coloridos, caminhos e casas projetados das posicoes
        // reais do mapa, chefes/chaves, vilarejo, portao e marcador do
        // heroi. Zoom com rodinha/A e deslocamento com direcao.
        void DesenharMapaMundi()
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
                            TexCor(new Color(0.16f, 0.34f, 0.52f, 0.98f)));
            float margem = 22f * escalaUI;
            Rect area = new Rect(margem, margem, Screen.width - margem * 2f,
                                 Screen.height - margem * 2f);
            PainelMadeira(area);
            // Titulo em fonte que cabe na faixa (antes 58 cortava em cima)
            GUI.Label(new Rect(area.x, area.y + 6f * escalaUI, area.width,
                               40f * escalaUI),
                      "MAPA DO ALTO", estiloSubtitulo);

            Rect vista = new Rect(area.x + 18f * escalaUI, area.y + 54f * escalaUI,
                                  area.width - 36f * escalaUI,
                                  area.height - 118f * escalaUI);
            GUI.DrawTexture(vista, TexCor(new Color(0.55f, 0.76f, 0.44f, 1f)));

            float minX = float.MaxValue, maxX = float.MinValue;
            float minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (CasaDados casa in mapa.Casas)
            {
                minX = Mathf.Min(minX, casa.x); maxX = Mathf.Max(maxX, casa.x);
                minZ = Mathf.Min(minZ, casa.z); maxZ = Mathf.Max(maxZ, casa.z);
            }
            float mundoW = Mathf.Max(1f, maxX - minX);
            float mundoH = Mathf.Max(1f, maxZ - minZ);
            float escalaBase = Mathf.Min(vista.width / mundoW, vista.height / mundoH);
            float escala = escalaBase * mapaZoom;
            Vector2 centroMundo = new Vector2((minX + maxX) / 2f, (minZ + maxZ) / 2f);
            System.Func<float, float, Vector2> projetar = delegate(float x, float z)
            {
                float px = vista.center.x +
                    ((x - centroMundo.x) / mundoW - mapaPan.x) * mundoW * escala;
                float py = vista.center.y -
                    ((z - centroMundo.y) / mundoH - mapaPan.y) * mundoH * escala;
                return new Vector2(px, py);
            };

            // Manchas de bioma (regiao trancada nasce apagada)
            float[] raioBioma = { 105f, 133f, 133f, 146f, 133f, 133f, 105f }; // Lote 7: mapa 1,7x
            Vector2[] centrosBioma = new Vector2[7];
            int[] contagemBioma = new int[7];
            foreach (CasaDados casa in mapa.Casas)
            {
                int regiaoCasa = Mathf.Clamp(casa.regiao, 0, 6);
                centrosBioma[regiaoCasa] += new Vector2(casa.x, casa.z);
                contagemBioma[regiaoCasa]++;
            }
            for (int regiao = 0; regiao <= 6; regiao++)
            {
                if (contagemBioma[regiao] == 0) continue;
                centrosBioma[regiao] /= contagemBioma[regiao];
                Vector2 c = projetar(centrosBioma[regiao].x, centrosBioma[regiao].y);
                float r = raioBioma[regiao] * escala;
                Color cor = Catalogo.CoresRegiao[regiao];
                if (!save.RegiaoLiberada(regiao))
                    cor = Color.Lerp(cor, new Color(0.35f, 0.38f, 0.42f), 0.55f);
                cor.a = regiao == 3 ? 0.95f : 0.72f;
                Circulo(new Rect(c.x - r, c.y - r * 0.82f, r * 2f, r * 1.64f), cor);
            }

            // Estrada larga e continua com borda, ligando as casas
            foreach (CasaDados casa in mapa.Casas)
            {
                Vector2 a = projetar(casa.x, casa.z);
                foreach (int vizinho in casa.vizinhos)
                {
                    if (vizinho <= casa.id) continue;
                    CasaDados outra = mapa.Casa(vizinho);
                    Vector2 b = projetar(outra.x, outra.z);
                    if (!vista.Contains(a) && !vista.Contains(b)) continue;
                    LinhaMapaAlto(a, b, 10f * escalaUI * Mathf.Sqrt(mapaZoom),
                                  new Color(0.40f, 0.33f, 0.26f, 0.95f));
                    LinhaMapaAlto(a, b, 7f * escalaUI * Mathf.Sqrt(mapaZoom),
                                  new Color(0.96f, 0.88f, 0.66f, 0.98f));
                }
            }

            // Casas redondas: aro dourado, cor do tipo e icone do kit
            foreach (CasaDados casa in mapa.Casas)
            {
                Vector2 p = projetar(casa.x, casa.z);
                if (!vista.Contains(p)) continue;
                bool especial = casa.TipoEnum == TipoCasa.Arena ||
                                casa.TipoEnum == TipoCasa.Subchefe ||
                                casa.TipoEnum == TipoCasa.Portao ||
                                casa.TipoEnum == TipoCasa.ChefeFinal ||
                                casa.TipoEnum == TipoCasa.Vilarejo;
                float tam = (especial ? 19f : 12.5f) * escalaUI *
                            Mathf.Sqrt(mapaZoom);
                Circulo(new Rect(p.x - tam / 2f, p.y - tam / 2f, tam, tam),
                        new Color(0.92f, 0.70f, 0.28f));
                float dentro = tam * 0.76f;
                Color corCasa = CorCasaMapaAlto(casa.TipoEnum);
                if (!save.RegiaoLiberada(casa.regiao))
                    corCasa = Color.Lerp(corCasa,
                                         new Color(0.35f, 0.37f, 0.42f), 0.55f);
                Circulo(new Rect(p.x - dentro / 2f, p.y - dentro / 2f,
                                 dentro, dentro), corCasa);
                if (especial || mapaZoom > 1.35f)
                {
                    float iconeTam = tam * 0.92f;
                    DesenharImagemInterface(
                        MapaQuest.NomeIconeInterface(casa.TipoEnum),
                        new Rect(p.x - iconeTam / 2f, p.y - iconeTam / 2f,
                                 iconeTam, iconeTam));
                }
            }

            // Cadeado sobre o portao fisico de cada regiao trancada
            foreach (CasaDados casa in mapa.Casas)
            {
                if (casa.regiao != 0) continue;
                foreach (int vizinho in casa.vizinhos)
                {
                    CasaDados destino = mapa.Casa(vizinho);
                    if (destino.regiao < 2 || destino.regiao > 5) continue;
                    if (save.RegiaoLiberada(destino.regiao)) continue;
                    Vector2 meio = projetar((casa.x + destino.x) / 2f,
                                            (casa.z + destino.z) / 2f);
                    if (!vista.Contains(meio)) continue;
                    float tamCadeado = 30f * escalaUI;
                    DesenharCadeado(
                        new Rect(meio.x - tamCadeado / 2f,
                                 meio.y - tamCadeado / 2f,
                                 tamCadeado, tamCadeado),
                        Catalogo.CoresChave[
                            Mathf.Clamp(destino.regiao - 2, 0, 4)]);
                }
            }

            // Placas das regioes MENORES e presas dentro da vista.
            // CAUSA do defeito da foto: placa fixa de 300x54 centrada
            // no bioma, sem limitar a tela nem considerar a distancia
            // entre centros vizinhos (~225 px na TV) -- DESERTO/ILHAS
            // cortavam nas bordas e as placas cobriam o mapa e umas
            // as outras. Agora a largura sai da vista, a placa e
            // clampada dentro dela, as alturas sao escalonadas e o
            // nome quebra em duas linhas se precisar.
            string[] chefes =
            {
                "Sua casa", "Senhor das Brasas", "Faraó das Dunas",
                "Kraken Capitão", "Guardião Silvestre", "Cavaleiro Glacial",
                "Soberano das Sombras"
            };
            // Deslocamento vertical da placa por regiao (escalonado
            // para vizinhas nao se cobrirem; Sombras abaixo do centro
            // para nao cortar no topo).
            float[] placaDy = { -84f, -78f, -96f, -92f, -78f, -96f, 26f };
            float[] placaDx = { 0f, -8f, -20f, 0f, 8f, 20f, 0f };
            float placaW = Mathf.Min(178f * escalaUI, vista.width * 0.205f);
            float placaH = 68f * escalaUI;
            for (int regiao = 0; regiao <= 6; regiao++)
            {
                if (contagemBioma[regiao] == 0) continue;
                Vector2 c = projetar(centrosBioma[regiao].x, centrosBioma[regiao].y);
                if (!vista.Contains(c)) continue;
                float px = Mathf.Clamp(c.x - placaW / 2f +
                                       placaDx[regiao] * escalaUI,
                                       vista.x + 6f * escalaUI,
                                       vista.xMax - placaW - 6f * escalaUI);
                float py = Mathf.Clamp(c.y + placaDy[regiao] * escalaUI,
                                       vista.y + 6f * escalaUI,
                                       vista.yMax - placaH - 6f * escalaUI);
                Rect placa = new Rect(px, py, placaW, placaH);
                bool liberada = save.RegiaoLiberada(regiao);
                if (!DesenharImagemInterface("PainelMadeira", placa))
                {
                    GUI.DrawTexture(placa, TexCor(liberada
                        ? new Color(0.30f, 0.20f, 0.12f, 0.94f)
                        : new Color(0.18f, 0.18f, 0.22f, 0.94f)));
                    float borda = 2.5f * escalaUI;
                    Color corBorda = liberada
                        ? new Color(0.92f, 0.72f, 0.30f)
                        : new Color(0.55f, 0.58f, 0.64f);
                    GUI.DrawTexture(new Rect(placa.x, placa.y, placa.width, borda), TexCor(corBorda));
                    GUI.DrawTexture(new Rect(placa.x, placa.yMax - borda, placa.width, borda), TexCor(corBorda));
                    GUI.DrawTexture(new Rect(placa.x, placa.y, borda, placa.height), TexCor(corBorda));
                    GUI.DrawTexture(new Rect(placa.xMax - borda, placa.y, borda, placa.height), TexCor(corBorda));
                }
                string statusPlaca;
                if (regiao == 0) statusPlaca = chefes[0];
                else if (regiao == 6)
                    statusPlaca = save.portaoAberto
                        ? "Portão aberto"
                        : "Portão " + save.TotalChaves + "/5 chaves";
                else if (save.TemChave(regiao - 1))
                    statusPlaca = "chave OK";
                else if (!liberada)
                {
                    int falta = save.ChaveQueFaltaPara(regiao);
                    statusPlaca = "falta " +
                        (falta >= 0 ? Catalogo.NomesChave[falta] : "a chave");
                }
                else
                    statusPlaca = "próxima região";
                string nomePlaca = regiao == 0
                    ? "VILAREJO INICIAL"
                    : regiao + " · " +
                      Catalogo.NomesRegiao[regiao].ToUpper();
                GUI.Label(new Rect(placa.x + 4f * escalaUI,
                                   placa.y + 3f * escalaUI,
                                   placaW - 8f * escalaUI, 24f * escalaUI),
                          nomePlaca,
                          nomePlaca.Length > 18
                              ? estiloPlacaMapaPequena : estiloPlacaMapa);
                if (regiao > 0)
                    GUI.Label(new Rect(placa.x + 4f * escalaUI,
                                       placa.y + 27f * escalaUI,
                                       placaW - 8f * escalaUI, 20f * escalaUI),
                              chefes[regiao], estiloPlacaDetalhe);
                GUI.Label(new Rect(placa.x + 4f * escalaUI,
                                   placa.y + 47f * escalaUI,
                                   placaW - 8f * escalaUI, 20f * escalaUI),
                          statusPlaca, estiloPlacaDetalhe);
                if (regiao >= 2 && regiao <= 5 && !liberada)
                {
                    float tamCadeado = 24f * escalaUI;
                    DesenharCadeado(
                        new Rect(placa.xMax - tamCadeado - 3f * escalaUI,
                                 placa.y + 3f * escalaUI,
                                 tamCadeado, tamCadeado),
                        Catalogo.CoresChave[regiao - 2]);
                }
                else if (regiao >= 1 && regiao <= 5)
                {
                    Circulo(new Rect(placa.xMax - 25f * escalaUI,
                                     placa.y + 5f * escalaUI,
                                     20f * escalaUI, 20f * escalaUI),
                            save.TemChave(regiao - 1)
                                ? Catalogo.CoresChave[regiao - 1]
                                : new Color(0.25f, 0.27f, 0.33f));
                }
            }

            // Marcador do heroi: anel dourado pulsante + retrato,
            // tambem preso dentro da vista.
            CasaDados casaHeroi = mapa.Casa(save.casaAtual);
            Vector2 ph = projetar(casaHeroi.x, casaHeroi.z);
            float pulso = (34f + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 10f) * escalaUI;
            Circulo(new Rect(ph.x - pulso / 2f, ph.y - pulso / 2f, pulso, pulso),
                    new Color(1f, 0.85f, 0.30f, 0.55f));
            float retratoTam = 46f * escalaUI;
            float rx = Mathf.Clamp(ph.x - retratoTam / 2f,
                                   vista.x + 4f * escalaUI,
                                   vista.xMax - retratoTam - 4f * escalaUI);
            float ry = Mathf.Clamp(ph.y - retratoTam - 8f * escalaUI,
                                   vista.y + 4f * escalaUI,
                                   vista.yMax - retratoTam - 4f * escalaUI);
            DesenharRetrato(new Rect(rx, ry, retratoTam, retratoTam));
            float rotuloW = 210f * escalaUI;
            float lx = Mathf.Clamp(ph.x - rotuloW / 2f,
                                   vista.x + 4f * escalaUI,
                                   vista.xMax - rotuloW - 4f * escalaUI);
            float ly = Mathf.Clamp(ph.y + 10f * escalaUI,
                                   vista.y + 4f * escalaUI,
                                   vista.yMax - 28f * escalaUI);
            GUI.Label(new Rect(lx, ly, rotuloW, 24f * escalaUI),
                      "★ VOCÊ ESTÁ AQUI ★", estiloPlacaDetalhe);

            GUI.Label(new Rect(area.x, area.yMax - 56f * escalaUI, area.width,
                               46f * escalaUI),
                      "Chaves: " + save.TotalChaves + "/5   •   " +
                      TextoObjetivo() +
                      "\nRodinha/A: zoom (" + mapaZoom.ToString("0.0") +
                      "x)  •  Direção: deslocar  •  Start/B/Esc: fechar",
                      estiloPequenoCentro);
        }

        void LinhaMapaAlto(Vector2 a, Vector2 b, float espessura, Color cor)
        {
            float comprimento = Vector2.Distance(a, b);
            if (comprimento < 1f) return;
            float angulo = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            Vector2 meio = (a + b) * 0.5f;
            GUIUtility.RotateAroundPivot(angulo, meio);
            GUI.DrawTexture(new Rect(meio.x - comprimento / 2f,
                                     meio.y - espessura / 2f,
                                     comprimento, espessura), TexCor(cor));
            GUIUtility.RotateAroundPivot(-angulo, meio);
        }

        Color CorCasaMapaAlto(TipoCasa tipo)
        {
            switch (tipo)
            {
                case TipoCasa.Batalha: return new Color(0.85f, 0.28f, 0.24f);
                case TipoCasa.Evento: return new Color(0.96f, 0.80f, 0.22f);
                case TipoCasa.Bau: return new Color(0.80f, 0.55f, 0.22f);
                case TipoCasa.Neutra: return new Color(0.28f, 0.58f, 0.96f);
                case TipoCasa.EntradaVilarejo: return new Color(0.38f, 0.86f, 0.46f);
                case TipoCasa.Vilarejo: return new Color(0.97f, 0.96f, 0.90f);
                case TipoCasa.Arena: return new Color(0.96f, 0.56f, 0.16f);
                case TipoCasa.Subchefe: return new Color(0.58f, 0.12f, 0.16f);
                case TipoCasa.Portao: return new Color(0.58f, 0.34f, 0.92f);
                case TipoCasa.ChefeFinal: return new Color(0.18f, 0.12f, 0.34f);
                default: return Color.white;
            }
        }
    }
}
