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
        GUIStyle estiloBotaoTexto;
        GUIStyle estiloBotaoTextoGrande;
        GUIStyle estiloPlacaMapa;
        GUIStyle estiloPlacaDetalhe;
        GUIStyle estiloPlacaMapaPequena;
        GUIStyle estiloAcaoTitulo;
        GUIStyle estiloAcaoSub;
        GUIStyle estiloEventoTitulo;
        GUIStyle estiloEventoTexto;
        GUIStyle estiloSubtituloEsquerda;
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

        float FatorFonte()
        {
            if (save == null) return 1f;
            if (save.tamanhoTexto == 2) return 1.30f;
            if (save.tamanhoTexto == 1) return 1.15f;
            return 1f;
        }

        string NomeTamanhoTexto()
        {
            if (save != null && save.tamanhoTexto == 2) return "MUITO GRANDE";
            if (save != null && save.tamanhoTexto == 1) return "GRANDE";
            return "NORMAL";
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
                    estiloBotao.border = new RectOffset(92, 92, 40, 40); // Lote 13: casa c/ 9 fatias
                    estiloBotaoGrande.normal.background = texBotao;
                    estiloBotaoGrande.hover.background = texBotao;
                    estiloBotaoGrande.active.background = texBotao;
                    estiloBotaoGrande.border = new RectOffset(18, 18, 18, 18);
                }

                // Lote 8: texto do Botao sem fundo proprio. O fundo
                // (BotaoAcao do kit ou madeira por codigo) e desenhado
                // uma vez so pelo Botao(); antes o botao grande
                // desenhava a imagem e o estilo desenhava de novo.
                estiloBotaoTexto = new GUIStyle(GUI.skin.label);
                estiloBotaoTexto.alignment = TextAnchor.MiddleCenter;
                estiloBotaoTexto.fontStyle = FontStyle.Bold;
                estiloBotaoTexto.normal.textColor = Color.white;
                estiloBotaoTextoGrande = new GUIStyle(estiloBotaoTexto);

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
                estiloSubtituloEsquerda = new GUIStyle(estiloSubtitulo);
                estiloSubtituloEsquerda.alignment = TextAnchor.MiddleLeft;
            }
            float fator = FatorFonte();
            float fatorTitulo = 1f + (fator - 1f) * 0.5f;
            estiloTitulo.fontSize = Mathf.RoundToInt(58f * escalaUI * fatorTitulo);
            estiloSubtitulo.fontSize = Mathf.RoundToInt(30f * escalaUI * fatorTitulo);
            estiloTexto.fontSize = Mathf.RoundToInt(22f * escalaUI * fator);
            estiloTextoCentro.fontSize = estiloTexto.fontSize;
            estiloPequeno.fontSize = Mathf.RoundToInt(17f * escalaUI * fator);
            estiloPequenoCentro.fontSize = estiloPequeno.fontSize;
            estiloBotao.fontSize = Mathf.RoundToInt(21f * escalaUI * fator);
            estiloBotaoGrande.fontSize = Mathf.RoundToInt(27f * escalaUI * fator);
            if (estiloBotaoTexto != null)
            {
                estiloBotaoTexto.fontSize = estiloBotao.fontSize;
                estiloBotaoTextoGrande.fontSize = estiloBotaoGrande.fontSize;
            }
            if (estiloSubtituloEsquerda != null)
                estiloSubtituloEsquerda.fontSize = estiloSubtitulo.fontSize;
            if (estiloPlacaMapa != null)
            {
                estiloPlacaMapa.fontSize = Mathf.RoundToInt(15f * escalaUI * fator);
                estiloPlacaDetalhe.fontSize = Mathf.RoundToInt(12.5f * escalaUI * fator);
                estiloPlacaMapaPequena.fontSize = Mathf.RoundToInt(12f * escalaUI * fator);
                estiloAcaoTitulo.fontSize = Mathf.RoundToInt(21f * escalaUI * fator);
                estiloAcaoSub.fontSize = Mathf.RoundToInt(13.5f * escalaUI * fator);
                estiloEventoTitulo.fontSize = Mathf.RoundToInt(17f * escalaUI * fator);
                estiloEventoTexto.fontSize = Mathf.RoundToInt(14f * escalaUI * fator);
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
            int minimo = Mathf.Max(9, Mathf.RoundToInt(fonte * 0.42f));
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
            int minimo = Mathf.Max(9, Mathf.RoundToInt(fonte * 0.45f));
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
            // Lote 13: foco/hover so moldura e brilho de borda, fora
            // do retangulo (nunca cobre texto nem a base do kit):
            // halo dourado suave + filete aceso no foco, filete
            // claro fino no hover.
            if (focado)
            {
                float halo = 7f * escalaUI;
                MolduraRetangulo(
                    new Rect(rect.x - halo, rect.y - halo,
                             rect.width + halo * 2f,
                             rect.height + halo * 2f),
                    new Color(1f, 0.78f, 0.25f, 0.35f), 5f * escalaUI);
                MolduraRetangulo(rect, new Color(1f, 0.85f, 0.35f, 0.98f),
                                 3.5f * escalaUI);
            }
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

        // Lote 13: base do kit em 9 fatias (9-slice). As pecas novas
        // (1024x224 botoes, 1024x560 painel) tem ornamento so nos
        // cantos e miolo liso: os cantos desenham no tamanho fixo
        // da escala e so o miolo estica, entao o mesmo PNG serve
        // do botao de menu (260x54) a linha larga da Bolsa sem
        // achatar rebites nem moldura. fracaoX/fracaoY = fatia do
        // PNG que e canto (botoes 92/1024 e 40/224; painel 92/1024
        // e 78/560). Sem o PNG retorna false (fallback por codigo).
        bool DesenharBase9Fatias(string nome, Rect rect,
                                 float fracaoX, float fracaoY,
                                 float bordaX, float bordaY)
        {
            Texture2D tex = ModelosQuest.TexturaInterface(nome);
            if (tex == null) return false;
            float bx = Mathf.Min(bordaX, rect.width * 0.32f);
            float by = Mathf.Min(bordaY, rect.height * 0.32f);
            float[] dx = { rect.x, rect.x + bx, rect.xMax - bx };
            float[] dw = { bx, rect.width - bx * 2f, bx };
            float[] dy = { rect.y, rect.y + by, rect.yMax - by };
            float[] dh = { by, rect.height - by * 2f, by };
            float[] ux = { 0f, fracaoX, 1f - fracaoX };
            float[] uw = { fracaoX, 1f - fracaoX * 2f, fracaoX };
            // v do GUI e de baixo para cima: topo do PNG = v alto.
            float[] vy = { 1f - fracaoY, fracaoY, 0f };
            float[] vh = { fracaoY, 1f - fracaoY * 2f, fracaoY };
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                    GUI.DrawTextureWithTexCoords(
                        new Rect(dx[i], dy[j], dw[i], dh[j]), tex,
                        new Rect(ux[i], vy[j], uw[i], vh[j]));
            return true;
        }

        bool DesenharBaseBotao(string nome, Rect rect)
        {
            return DesenharBase9Fatias(nome, rect, 92f / 1024f,
                                       40f / 224f,
                                       30f * escalaUI, 15f * escalaUI);
        }

        // Madeira/dourado desenhado por codigo (Lote 13), na mesma
        // direcao da foto-alvo e das pecas do kit: sombra suave,
        // miolo em degrade de nogueira com veio e emenda de tabua,
        // moldura dourada em bisel (topo claro, base escura),
        // filete interno e rebites nos cantos. E o fallback de
        // botao e painel quando o zip nao foi extraido: bonito sem
        // imagem, texto do codigo por cima uma vez so.
        void DesenharMadeiraCodigo(Rect rect, Color topo, Color baseCor,
                                   bool destaque)
        {
            float e = escalaUI;
            // Sombra projetada (so embaixo, nao vaza para os lados)
            GUI.DrawTexture(new Rect(rect.x + 2f * e, rect.y + 4f * e,
                                     rect.width, rect.height),
                            TexCor(new Color(0f, 0f, 0f, 0.32f)));
            // Miolo: faixas horizontais em degrade topo claro ->
            // base escura, como a luz batendo na madeira.
            int faixas = 14;
            for (int i = 0; i < faixas; i++)
            {
                float t = (float)i / (faixas - 1);
                Color cor = Color.Lerp(topo, baseCor, t);
                GUI.DrawTexture(new Rect(rect.x,
                                         rect.y + rect.height * i / faixas,
                                         rect.width,
                                         rect.height / faixas + 1f),
                                TexCor(cor));
            }
            // Veio: linhas finas deterministas (sem piscar entre
            // frames), claras e escuras alternadas.
            for (int i = 0; i < 9; i++)
            {
                float fy = 0.10f + 0.10f * i +
                           0.018f * Mathf.Sin(i * 2.7f);
                float inicio = 0.05f + 0.06f * ((i * 37) % 5);
                float fim = 0.95f - 0.05f * ((i * 53) % 4);
                Color veio = i % 2 == 0
                    ? new Color(0f, 0f, 0f, 0.10f)
                    : new Color(1f, 0.85f, 0.60f, 0.07f);
                GUI.DrawTexture(new Rect(rect.x + rect.width * inicio,
                                         rect.y + rect.height * fy,
                                         rect.width * (fim - inicio),
                                         Mathf.Max(1f, 1.4f * e)),
                                TexCor(veio));
            }
            // Emenda de tabua no meio (so em peca alta o bastante)
            if (rect.height > 84f * e)
                GUI.DrawTexture(new Rect(rect.x + 8f * e,
                                         rect.center.y,
                                         rect.width - 16f * e,
                                         Mathf.Max(1f, 1.6f * e)),
                                TexCor(new Color(0f, 0f, 0f, 0.20f)));
            // Moldura dourada em bisel: contorno escuro, topo
            // aceso, base em sombra, laterais no meio-tom.
            float b = Mathf.Max(2.5f, 4f * e);
            Color ouroClaro = new Color(1f, 0.84f, 0.42f);
            Color ouro = new Color(0.88f, 0.66f, 0.28f);
            Color ouroEscuro = new Color(0.62f, 0.43f, 0.16f);
            MolduraRetangulo(rect, new Color(0.30f, 0.19f, 0.08f), b);
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, b),
                            TexCor(ouroClaro));
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - b,
                                     rect.width, b), TexCor(ouroEscuro));
            GUI.DrawTexture(new Rect(rect.x, rect.y, b, rect.height),
                            TexCor(ouro));
            GUI.DrawTexture(new Rect(rect.xMax - b, rect.y, b,
                                     rect.height), TexCor(ouro));
            // Filete interno dourado (o pinstripe das pecas do kit)
            float recuo = 7f * e;
            if (rect.width > recuo * 4f && rect.height > recuo * 3f)
                MolduraRetangulo(
                    new Rect(rect.x + recuo, rect.y + recuo,
                             rect.width - recuo * 2f,
                             rect.height - recuo * 2f),
                    destaque ? new Color(1f, 0.86f, 0.45f, 0.95f)
                             : new Color(0.92f, 0.72f, 0.34f, 0.70f),
                    destaque ? 2.2f * e : 1.6f * e);
            // Rebites dourados nos quatro cantos
            float rebite = Mathf.Min(11f * e, rect.height * 0.22f);
            if (rebite >= 5f)
            {
                float m = 9f * e;
                float[] rx = { rect.x + m, rect.xMax - m - rebite };
                float[] ry = { rect.y + m, rect.yMax - m - rebite };
                for (int j = 0; j < 2; j++)
                    for (int i = 0; i < 2; i++)
                    {
                        Rect r = new Rect(rx[i], ry[j], rebite, rebite);
                        Circulo(r, ouroEscuro);
                        float miolo = rebite * 0.62f;
                        Circulo(new Rect(r.center.x - miolo / 2f,
                                         r.center.y - miolo / 2f - 1f,
                                         miolo, miolo), ouroClaro);
                    }
            }
        }

        // Fundo unico do kit (BotaoAcao ou madeira por codigo),
        // apagado quando desabilitado. Usado pelo Botao e pelas
        // linhas selecionaveis da Bolsa, sem desenhar imagem 2x.
        // imagem = peca especifica do kit (BotaoEquipar verde,
        // BotaoAbaAtiva ambar); sem ela, focado usa BotaoAcaoFoco
        // (mesma geometria, so moldura/brilho mais acesos) e o
        // resto BotaoAcao, sempre em 9 fatias. Sem nenhum PNG,
        // madeira por codigo no mesmo tom da variante.
        void FundoBotaoKit(Rect rect, bool grande, bool habilitado,
                           bool focado, string imagem = null)
        {
            Color corAnterior = GUI.color;
            if (!habilitado)
                GUI.color = new Color(0.55f, 0.55f, 0.58f, 0.80f);
            else if (focado && imagem == null)
                GUI.color = new Color(1f, 0.97f, 0.88f, 1f);
            bool desenhou = imagem != null &&
                DesenharBaseBotao(imagem, rect);
            if (!desenhou && focado && habilitado)
                desenhou = DesenharBaseBotao("BotaoAcaoFoco", rect);
            if (!desenhou && !DesenharBaseBotao("BotaoAcao", rect))
            {
                // Fallback por codigo, tom por variante: equipar
                // verde, aba ativa ambar, destaque/grande mais
                // claro, comum nogueira escura da foto-alvo.
                Color topo, baseCor;
                if (imagem == "BotaoEquipar")
                {
                    topo = new Color(0.16f, 0.42f, 0.26f, 0.98f);
                    baseCor = new Color(0.08f, 0.28f, 0.17f, 0.98f);
                }
                else if (imagem == "BotaoAbaAtiva" || grande)
                {
                    topo = new Color(0.66f, 0.42f, 0.20f, 0.98f);
                    baseCor = new Color(0.46f, 0.27f, 0.13f, 0.98f);
                }
                else
                {
                    topo = new Color(0.52f, 0.33f, 0.18f, 0.98f);
                    baseCor = new Color(0.35f, 0.21f, 0.11f, 0.98f);
                }
                if (focado && habilitado)
                {
                    topo = Color.Lerp(topo, Color.white, 0.14f);
                    baseCor = Color.Lerp(baseCor, Color.white, 0.10f);
                }
                DesenharMadeiraCodigo(rect, topo, baseCor,
                                      grande || focado);
            }
            GUI.color = corAnterior;
        }

        // Botao do kit madeira/dourado (Lote 8): fundo BotaoAcao
        // desenhado UMA vez (sem o PNG, madeira por codigo com
        // moldura dourada), texto medido numa linha so dentro da
        // moldura da imagem. "grande" = destaque/primario/selecionado:
        // moldura dourada interna + fonte maior. Foco do controle =
        // moldura externa dourada grossa; hover = externa clara fina
        // (RegistrarBotao). Desabilitado apaga fundo e texto e sai
        // do foco. A confirma, B volta (entrada no JogoQuestForHer).
        bool Botao(Rect rect, string texto, bool grande = false,
                   string imagem = null)
        {
            bool focado;
            RegistrarBotao(rect, out focado);
            bool habilitado = GUI.enabled;
            FundoBotaoKit(rect, grande, habilitado, focado, imagem);
            GUIStyle estilo = grande ? estiloBotaoTextoGrande
                                     : estiloBotaoTexto;
            Color textoAnterior = estilo.normal.textColor;
            if (!habilitado)
                estilo.normal.textColor = new Color(0.78f, 0.78f, 0.80f);
            int fonte = estilo.fontSize;
            estilo.wordWrap = false;
            GUIContent conteudo = new GUIContent(texto);
            int minimo = Mathf.Max(9, Mathf.RoundToInt(fonte * 0.42f));
            while (estilo.fontSize > minimo &&
                   (estilo.CalcSize(conteudo).x >
                        rect.width - 30f * escalaUI ||
                    estilo.CalcSize(conteudo).y >
                        rect.height - 10f * escalaUI))
                estilo.fontSize--;
            bool clicou = GUI.Button(rect, conteudo, estilo);
            estilo.fontSize = fonte;
            estilo.normal.textColor = textoAnterior;
            if (ConfirmacaoDoFoco(focado)) clicou = true;
            if (clicou) sons.Tocar("confirmar");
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
            if (clicou) sons.Tocar("confirmar");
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
        // foto-alvo do Lote 13: imagem PainelMadeira do kit em
        // 9 fatias se existir (cantos sem achatar, do painel do
        // HUD a placa GIRAR ROLETA), senao a mesma madeira
        // desenhada por codigo. So faixa muito fina (pilula de
        // stats) fica no codigo, onde ornamento nao le.
        void PainelMadeira(Rect rect)
        {
            // 32: a placa GIRAR ROLETA (36 na escala) e a faixa do
            // titulo da roleta (39) tambem ganham a imagem.
            bool faixaFina = rect.height < 32f * escalaUI ||
                             rect.width < 110f * escalaUI;
            if (!faixaFina &&
                DesenharBase9Fatias("PainelMadeira", rect,
                                    92f / 1024f, 78f / 560f,
                                    30f * escalaUI, 24f * escalaUI))
                return;
            DesenharMadeiraCodigo(rect,
                new Color(0.50f, 0.32f, 0.18f, 0.97f),
                new Color(0.33f, 0.20f, 0.11f, 0.97f), false);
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
            // Lote 13: retrato do kit (Pai/Mae conforme o heroi);
            // sem o PNG, o desenho por codigo abaixo continua.
            if (DesenharImagemInterface(
                    pai ? "RetratoPai" : "RetratoMae", dentro))
            {
                float seloKit = rect.width * 0.34f;
                Rect seloKitRect = new Rect(rect.x - seloKit * 0.18f,
                    rect.yMax - seloKit * 0.82f, seloKit, seloKit);
                Circulo(seloKitRect, new Color(0.30f, 0.20f, 0.12f));
                Circulo(new Rect(seloKitRect.x + 3f, seloKitRect.y + 3f,
                                 seloKit - 6f, seloKit - 6f),
                        new Color(0.92f, 0.72f, 0.30f));
                RotuloUmaLinha(seloKitRect, save.nivel.ToString(),
                               estiloTextoCentro);
                return;
            }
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

        // Painel padrao de TODAS as telas (Lote 8): normal =
        // PainelMadeira do kit; escuro = rebaixo de madeira escura
        // com filete dourado (linhas de loja/taverna/bolsa, toast,
        // mensagem), para nenhuma tela cair no cinza/marrom chapado
        // antigo fora do kit do HUD.
        void Painel(Rect rect, bool escuro = false)
        {
            if (!escuro)
            {
                PainelMadeira(rect);
                return;
            }
            GUI.DrawTexture(rect,
                TexCor(new Color(0.20f, 0.13f, 0.08f, 0.96f)));
            float recuo = 2f * escalaUI;
            MolduraRetangulo(
                new Rect(rect.x + recuo, rect.y + recuo,
                         rect.width - recuo * 2f,
                         rect.height - recuo * 2f),
                new Color(0.85f, 0.65f, 0.28f, 0.90f), 2f * escalaUI);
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
            DesenharAvisoConquista(); // lote 9: cartao sobre o HUD
            DesenharDicaTutorial(); // lote 10: dica contextual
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
            if (painelConquistas)
            {
                if (tela == Tela.Mapa || tela == Tela.Vilarejo ||
                    tela == Tela.VilarejoInterno)
                    DesenharHud();
                DesenharConquistas();
                if (mensagemAberta || promptAberto) DesenharOverlays();
                DesenharTransicao();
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
            {
                int vilarejos = save.VilarejosLiberadosNaRegiao(proxima);
                if (vilarejos < 5)
                    return "Objetivo: Vilarejos liberados " + vilarejos +
                           "/5 em " + Catalogo.NomesRegiao[proxima] +
                           " · " + Catalogo.NomesChave[proxima - 1] +
                           " (" + save.TotalChaves + "/5)";
                return "Objetivo: desafie " +
                       Catalogo.Subchefes[proxima - 1].nome + " (" +
                       Catalogo.NomesRegiao[proxima] + ") · " +
                       Catalogo.NomesChave[proxima - 1] + " (" +
                       save.TotalChaves + "/5)";
            }
            if (!save.portaoAberto)
                return "Objetivo: vá ao Portão das 5 Chaves, ao norte";
            return "Objetivo: derrote o Soberano e resgate sua filha!";
        }

        // ---------------- Bolsa nova (Lote 10) ----------------
        // Bolsa redesenhada no padrao madeira/dourado: abas com
        // imagem do kit (BotaoAbaAtiva), filtro de slot com icone
        // (IconeArma/Escudo/Roupa/Cajado), lista das 10 pecas,
        // PREVIA 3D do heroi equipando a peca selecionada (mesmo
        // CriarHeroiEquipado do mapa/batalha, renderizado numa
        // RenderTexture longe do mapa) e detalhe com comparacao e
        // EQUIPAR (BotaoEquipar). Sem os PNGs do kit, tudo cai no
        // desenho por codigo de sempre. A aba Itens/Status reusa
        // as telas existentes do Vilarejo.cs.
        // HOOK (1 linha, Vilarejo.cs): case 6 chama
        // DesenharBolsaNova(area) no lugar de DesenharBolsa(area).

        GameObject previaHeroiObj;
        GameObject previaCenarioObj;
        Camera cameraPrevia;
        RenderTexture texturaPrevia;
        string chavePrevia = "";
        static readonly Vector3 PosPreviaHeroi = new Vector3(0f, -600f, 0f);

        void DesenharBolsaNova(Rect area)
        {
            TituloConteudo(area, "BOLSA");
            string[] abas = { "ITENS", "EQUIPAMENTOS", "STATUS / CHAVES" };
            float abaW = (area.width - 24f * escalaUI) / 3f;
            for (int i = 0; i < abas.Length; i++)
            {
                bool ativa = abaBolsa == i;
                if (Botao(new Rect(area.x + i * (abaW + 12f * escalaUI),
                                   area.y + 56f * escalaUI, abaW,
                                   50f * escalaUI),
                          (ativa ? "▶ " : "") + abas[i], ativa,
                          ativa ? "BotaoAbaAtiva" : null))
                {
                    abaBolsa = i;
                    mensagemVilarejo = "";
                }
            }
            Rect conteudo = new Rect(area.x, area.y + 120f * escalaUI,
                                     area.width,
                                     area.height - 120f * escalaUI);
            if (abaBolsa == 0) DesenharBolsaItens(conteudo);
            else if (abaBolsa == 1) DesenharBolsaEquipamentosNova(conteudo);
            else DesenharBolsaStatus(conteudo);
        }

        void DesenharBolsaEquipamentosNova(Rect area)
        {
            float e = escalaUI;
            // Filtro por slot com icone do kit (4 x 10 = 40 pecas)
            float slotH = 48f * e;
            float slotW = (area.width - 36f * e) / 4f;
            for (int slot = 0; slot < 4; slot++)
            {
                int quantidade = 0;
                foreach (int id in save.equipamentos)
                    if (id / 10 == slot) quantidade++;
                Rect rectSlot = new Rect(area.x + slot * (slotW + 12f * e),
                                         area.y, slotW, slotH);
                bool ativo = slotBolsa == slot;
                bool focadoSlot;
                RegistrarBotao(rectSlot, out focadoSlot);
                FundoBotaoKit(rectSlot, ativo, true, focadoSlot,
                              ativo ? "BotaoAbaAtiva" : null);
                float icone = slotH - 10f * e;
                DesenharIconeSlot(slot, new Rect(
                    rectSlot.x + 10f * e, rectSlot.y + 5f * e, icone, icone));
                RotuloUmaLinha(new Rect(rectSlot.x + icone + 18f * e,
                                        rectSlot.y,
                                        rectSlot.width - icone - 26f * e,
                                        rectSlot.height),
                               Catalogo.NomesSlotEquip[slot] + " (" +
                               quantidade + "/10)",
                               ativo ? estiloBotaoTextoGrande
                                     : estiloBotaoTexto);
                bool clicouSlot = GUI.Button(rectSlot, GUIContent.none,
                                             GUIStyle.none);
                if (ConfirmacaoDoFoco(focadoSlot)) clicouSlot = true;
                if (clicouSlot)
                {
                    sons.Tocar("clique");
                    slotBolsa = slot;
                    equipSelecionado = Catalogo.EquipadoDoSlot(save, slot);
                }
            }

            float topoColunas = area.y + slotH + 12f * e;
            float alturaColunas = area.yMax - topoColunas;
            float gap = 14f * e;
            // Previa em retrato (moldura/RenderTexture 0,65 de
            // largura por altura): largura sai da altura da coluna,
            // senao o heroi estica. O resto vai p/ lista/detalhe.
            float previaW = Mathf.Clamp(
                (alturaColunas - 16f * e) * 0.65f + 16f * e,
                210f * e, area.width * 0.30f);
            float listaW = area.width * 0.37f;
            float detalheW = area.width - listaW - previaW - gap * 2f;
            Rect lista = new Rect(area.x, topoColunas, listaW, alturaColunas);
            Rect previa = new Rect(lista.xMax + gap, topoColunas,
                                   previaW, alturaColunas);
            Rect detalhe = new Rect(previa.xMax + gap, topoColunas,
                                    detalheW, alturaColunas);

            int equipadoId = Catalogo.EquipadoDoSlot(save, slotBolsa);
            if (equipSelecionado < slotBolsa * 10 ||
                equipSelecionado >= slotBolsa * 10 + 10 ||
                !save.equipamentos.Contains(equipSelecionado))
                equipSelecionado = equipadoId;

            // Lista das 10 pecas do slot (forte em cima)
            float linhaH = alturaColunas / 10f;
            int linha = 0;
            for (int tier = 9; tier >= 0; tier--)
            {
                int id = slotBolsa * 10 + tier;
                bool possui = save.equipamentos.Contains(id);
                EquipDef peca = Catalogo.EquipPorId(id);
                Rect rect = new Rect(lista.x, lista.y + linha * linhaH,
                                     lista.width, linhaH - 5f * e);
                linha++;
                if (!possui)
                {
                    Painel(rect, true);
                    float tamCadeado = Mathf.Min(26f * e,
                                                 rect.height - 8f * e);
                    DesenharCadeado(new Rect(
                        rect.x + 9f * e,
                        rect.y + (rect.height - tamCadeado) / 2f,
                        tamCadeado, tamCadeado),
                        Catalogo.CoresRaridade[
                            Catalogo.RaridadeDoTier(tier)]);
                    RotuloUmaLinha(new Rect(rect.x + 44f * e, rect.y,
                                            rect.width - 54f * e,
                                            rect.height),
                                   "???  (" +
                                   Catalogo.NomesRaridade[
                                       Catalogo.RaridadeDoTier(tier)] +
                                   " - ainda não achou)", estiloPequeno);
                    continue;
                }
                bool selecionada = id == equipSelecionado;
                bool focadoLinha;
                RegistrarBotao(rect, out focadoLinha);
                // A previa acompanha o foco do controle/mouse: so
                // passar por cima ja mostra a peca no heroi.
                if (focadoLinha && equipSelecionado != id)
                    equipSelecionado = id;
                selecionada = id == equipSelecionado;
                FundoBotaoKit(rect, selecionada, true, focadoLinha,
                              selecionada ? "BotaoAbaAtiva" : null);
                float selo = Mathf.Min(26f * e, rect.height - 10f * e);
                float iconeLista = Mathf.Min(38f * e, rect.height - 6f * e);
                bool temIcone = DesenharIconeEquipamento(peca, new Rect(
                    rect.x + 6f * e,
                    rect.y + (rect.height - iconeLista) / 2f,
                    iconeLista, iconeLista));
                if (!temIcone) Circulo(new Rect(rect.x + 11f * e,
                                 rect.y + (rect.height - selo) / 2f,
                                 selo, selo),
                        Catalogo.CoresRaridade[
                            Catalogo.RaridadeDoTier(tier)]);
                if (!temIcone) Circulo(new Rect(rect.x + 11f * e + selo * 0.18f,
                                 rect.y + (rect.height - selo) / 2f +
                                     selo * 0.18f,
                                 selo * 0.64f, selo * 0.64f), peca.cor);
                float raridadeW = 104f * e;
                RotuloUmaLinha(new Rect(rect.x + 56f * e, rect.y,
                                        rect.width - 56f * e -
                                            raridadeW - 10f * e,
                                        rect.height),
                               peca.nome +
                               (id == equipadoId ? "   ★ EQUIPADO" : ""),
                               estiloTexto);
                RotuloUmaLinha(new Rect(rect.xMax - raridadeW - 8f * e,
                                        rect.y, raridadeW, rect.height),
                               Catalogo.NomesRaridade[
                                   Catalogo.RaridadeDoTier(tier)],
                               estiloPequenoCentro);
                bool clicou = GUI.Button(rect, GUIContent.none,
                                         GUIStyle.none);
                if (ConfirmacaoDoFoco(focadoLinha)) clicou = true;
                if (clicou)
                {
                    sons.Tocar("clique");
                    equipSelecionado = id;
                }
            }

            EquipDef sel = Catalogo.EquipPorId(equipSelecionado);
            EquipDef atual = Catalogo.EquipPorId(equipadoId);

            // Previa 3D: heroi com a peca SELECIONADA vestida (o
            // resto continua o equipado), para ver antes de equipar.
            DesenharPreviaHeroi(previa, sel);

            // Detalhe + comparacao + EQUIPAR
            PainelMadeira(detalhe);
            float margemD = 18f * e;
            // Esquerda: stats/comparacao. Direita: conjunto
            // equipado agora (4 slots) + colecao.
            float larguraTotalD = detalhe.width - margemD * 2f;
            float larguraD = (larguraTotalD - 14f * e) * 0.56f;
            float cabH = Mathf.Clamp(detalhe.height * 0.17f,
                                     56f * e, 80f * e);
            float iconeD = cabH - 12f * e;
            if (!DesenharIconeEquipamento(sel, new Rect(
                    detalhe.x + margemD, detalhe.y + 8f * e, iconeD, iconeD)))
                DesenharIconeSlot(sel.slot, new Rect(
                    detalhe.x + margemD, detalhe.y + 8f * e, iconeD, iconeD));
            Circulo(new Rect(detalhe.x + margemD + iconeD - 16f * e,
                             detalhe.y + 8f * e + iconeD - 16f * e,
                             22f * e, 22f * e),
                    Catalogo.CoresRaridade[
                        Catalogo.RaridadeDoTier(sel.tier)]);
            RotuloQuebra(new Rect(detalhe.x + margemD + iconeD + 12f * e,
                                  detalhe.y + 8f * e,
                                  larguraTotalD - iconeD - 12f * e,
                                  cabH * 0.60f),
                         sel.nome, estiloTexto);
            RotuloUmaLinha(new Rect(detalhe.x + margemD + iconeD + 12f * e,
                                    detalhe.y + 8f * e + cabH * 0.62f,
                                    larguraTotalD - iconeD - 12f * e,
                                    cabH * 0.34f),
                           Catalogo.NomesPeca[sel.slot] + " · " +
                           Catalogo.NomesRaridade[
                               Catalogo.RaridadeDoTier(sel.tier)] +
                           " · " + TextoOndeEncaixa(sel),
                           estiloPequeno);
            float botaoH = 56f * e;
            float disponivel = detalhe.height - cabH - botaoH - 40f * e;
            float dy = detalhe.y + cabH + 10f * e;
            RotuloUmaLinha(new Rect(detalhe.x + margemD, dy, larguraD,
                                    disponivel * 0.12f),
                           TextoStatsEquip(sel), estiloTexto);
            dy += disponivel * 0.12f + 3f * e;
            RotuloQuebra(new Rect(detalhe.x + margemD, dy, larguraD,
                                  disponivel * 0.15f),
                         sel.descricao, estiloPequeno);
            dy += disponivel * 0.15f + 3f * e;
            RotuloUmaLinha(new Rect(detalhe.x + margemD, dy, larguraD,
                                    disponivel * 0.11f),
                           "Vs. " + atual.nome + " (equipado):",
                           estiloPequeno);
            dy += disponivel * 0.11f + 2f * e;
            // Comparacao linha a linha, verde sobe / vermelho desce
            dy = DesenharLinhaComparacao(detalhe.x + margemD, dy,
                                         larguraD, disponivel * 0.095f,
                                         "Ataque", sel.ataque - atual.ataque);
            dy = DesenharLinhaComparacao(detalhe.x + margemD, dy,
                                         larguraD, disponivel * 0.095f,
                                         "Defesa", sel.defesa - atual.defesa);
            dy = DesenharLinhaComparacao(detalhe.x + margemD, dy,
                                         larguraD, disponivel * 0.095f,
                                         "Magia", sel.magia - atual.magia);
            dy = DesenharLinhaComparacao(detalhe.x + margemD, dy,
                                         larguraD, disponivel * 0.095f,
                                         "HP", sel.hpBonus - atual.hpBonus);
            dy += 3f * e;
            RotuloQuebra(new Rect(detalhe.x + margemD, dy, larguraD,
                                  disponivel * 0.13f),
                         "Stats do herói: Ataque " + Regras.Ataque(save) +
                         " · Defesa " + Regras.Defesa(save) +
                         " · Magia " + Regras.Magia(save),
                         estiloPequeno);
            // Coluna direita: o que esta equipado agora
            float direitaX = detalhe.x + margemD + larguraD + 14f * e;
            Rect conjunto = new Rect(direitaX, detalhe.y + cabH + 10f * e,
                                     detalhe.xMax - margemD - direitaX,
                                     disponivel + 6f * e);
            Painel(conjunto, true);
            float margemC = 14f * e;
            float larguraC = conjunto.width - margemC * 2f;
            RotuloUmaLinha(new Rect(conjunto.x + margemC,
                                    conjunto.y + 6f * e, larguraC,
                                    24f * e),
                           "EQUIPADO AGORA", estiloPequenoCentro);
            float linhaC = (conjunto.height - 72f * e) / 4f;
            int[] equipadosAgora = { save.equipArma, save.equipEscudo,
                                     save.equipRoupa, save.equipCajado };
            for (int slotC = 0; slotC < 4; slotC++)
            {
                EquipDef pecaC = Catalogo.EquipPorId(equipadosAgora[slotC]);
                float yC = conjunto.y + 34f * e + slotC * linhaC;
                float iconeC = Mathf.Min(40f * e, linhaC - 8f * e);
                if (!DesenharIconeEquipamento(pecaC, new Rect(
                        conjunto.x + margemC,
                        yC + (linhaC - iconeC) / 2f, iconeC, iconeC)))
                    DesenharIconeSlot(slotC, new Rect(
                        conjunto.x + margemC,
                        yC + (linhaC - iconeC) / 2f, iconeC, iconeC));
                Color corAnteriorC = estiloPequeno.normal.textColor;
                if (slotC == sel.slot)
                    estiloPequeno.normal.textColor =
                        new Color(1f, 0.85f, 0.42f);
                RotuloQuebra(new Rect(conjunto.x + margemC + iconeC + 10f * e,
                                      yC + 2f * e,
                                      larguraC - iconeC - 10f * e,
                                      linhaC - 4f * e),
                             pecaC.nome, estiloPequeno);
                estiloPequeno.normal.textColor = corAnteriorC;
            }
            Barra(new Rect(conjunto.x + margemC,
                           conjunto.yMax - 32f * e, larguraC, 22f * e),
                  save.equipamentos.Count / 40f,
                  new Color(0.92f, 0.72f, 0.30f),
                  "Coleção " + save.equipamentos.Count + "/40");
            bool jaEquipado = equipSelecionado == equipadoId;
            GUI.enabled = !jaEquipado;
            if (Botao(new Rect(detalhe.x + margemD,
                               detalhe.yMax - botaoH - 14f * e,
                               larguraTotalD, botaoH),
                      jaEquipado ? "★ JÁ EQUIPADO" : "EQUIPAR  [A]",
                      true, jaEquipado ? null : "BotaoEquipar"))
                EquiparPeca(equipSelecionado);
            GUI.enabled = true;
        }

        float DesenharLinhaComparacao(float x, float y, float largura,
                                      float altura, string nome, int dif)
        {
            string texto = dif == 0
                ? nome + " igual"
                : nome + " " + (dif > 0 ? "+" : "") + dif +
                  (dif > 0 ? "  ▲" : "  ▼");
            Color anterior = estiloPequeno.normal.textColor;
            estiloPequeno.normal.textColor = dif > 0
                ? new Color(0.55f, 0.95f, 0.55f)
                : dif < 0 ? new Color(0.98f, 0.55f, 0.50f) : anterior;
            RotuloUmaLinha(new Rect(x, y, largura, altura), texto,
                           estiloPequeno);
            estiloPequeno.normal.textColor = anterior;
            return y + altura;
        }

        // Onde a peca aparece no corpo (legenda da previa/detalhe).
        string TextoOndeEncaixa(EquipDef peca)
        {
            switch (peca.slot)
            {
                case 0: return save.heroi == 0 ? "na mão direita"
                                               : "nas costas";
                case 1: return "na mão esquerda";
                case 2: return "no corpo";
                default: return save.heroi == 0 ? "nas costas"
                                                : "na mão direita";
            }
        }

        // Icone do slot do kit; sem o PNG, selo desenhado por codigo.
        // Lote 11: icone da peca (Resources/Interface/Equipamentos/
        // <modelo>.png, kit QuestForHer_IconesEquipamentos.zip).
        // Sem o PNG retorna false e quem chama usa o desenho atual.
        bool DesenharIconeEquipamento(EquipDef peca, Rect rect)
        {
            if (peca == null) return false;
            return DesenharImagemInterface(
                "Equipamentos/" + peca.modelo, rect);
        }

        void DesenharIconeSlot(int slot, Rect rect)
        {
            if (DesenharImagemInterface(Catalogo.IconeDoSlot(slot), rect))
                return;
            EquipDef equipado =
                Catalogo.EquipPorId(Catalogo.EquipadoDoSlot(save, slot));
            Circulo(rect, new Color(0.92f, 0.72f, 0.30f));
            float m = rect.width * 0.10f;
            Circulo(new Rect(rect.x + m, rect.y + m,
                             rect.width - m * 2f, rect.height - m * 2f),
                    new Color(0.30f, 0.20f, 0.12f));
            float m2 = rect.width * 0.30f;
            Circulo(new Rect(rect.x + m2, rect.y + m2,
                             rect.width - m2 * 2f, rect.height - m2 * 2f),
                    equipado.cor);
        }

        // Previa 3D do heroi equipado dentro da moldura do kit.
        void DesenharPreviaHeroi(Rect area, EquipDef selecionada)
        {
            float e = escalaUI;
            Painel(area, true);
            float legendaH = 54f * e;
            // Moldura ocupa a coluna toda; a legenda vai numa faixa
            // escura sobre o rodape dela (sem roubar altura do heroi)
            Rect moldura = new Rect(area.x + 8f * e, area.y + 8f * e,
                                    area.width - 16f * e,
                                    area.height - 16f * e);
            // Heroi da previa com a peca selecionada vestida
            int[] ids = { save.equipArma, save.equipEscudo,
                          save.equipRoupa, save.equipCajado };
            ids[selecionada.slot] = selecionada.id;
            GarantirPreviaHeroi(ids);
            Rect dentro = new Rect(moldura.x + moldura.width * 0.055f,
                                   moldura.y + moldura.height * 0.045f,
                                   moldura.width * 0.89f,
                                   moldura.height * 0.89f);
            if (texturaPrevia != null && cameraPrevia != null)
            {
                if (Event.current.type == EventType.Repaint)
                {
                    // Giro suave de vitrine (sem girar de costas)
                    if (previaHeroiObj != null)
                        previaHeroiObj.transform.rotation =
                            Quaternion.Euler(0f,
                                -22f + Mathf.Sin(Time.time * 0.55f) * 17f,
                                0f);
                    cameraPrevia.Render();
                }
                // RenderTexture no IMGUI vem virada no D3D (Xbox/PC)
                GUI.DrawTextureWithTexCoords(dentro, texturaPrevia,
                                             new Rect(0f, 1f, 1f, -1f));
            }
            else
            {
                // Sem RenderTexture: retrato + selo da peca
                float retrato = Mathf.Min(dentro.width, dentro.height) *
                                0.62f;
                DesenharRetrato(new Rect(
                    dentro.center.x - retrato / 2f,
                    dentro.y + dentro.height * 0.10f, retrato, retrato));
                Circulo(new Rect(dentro.center.x - 26f * e,
                                 dentro.yMax - 84f * e, 52f * e, 52f * e),
                        selecionada.cor);
            }
            // Moldura ornamental por cima (centro vazado no PNG)
            DesenharImagemInterface("MolduraPrevia", moldura);
            Painel(new Rect(area.x + 10f * e, area.yMax - legendaH - 8f * e,
                            area.width - 20f * e, legendaH), true);
            RotuloUmaLinha(new Rect(area.x + 12f * e,
                                    area.yMax - legendaH - 4f * e,
                                    area.width - 24f * e, 28f * e),
                           selecionada.nome,
                           estiloPequenoCentro);
            RotuloUmaLinha(new Rect(area.x + 12f * e,
                                    area.yMax - legendaH + 24f * e,
                                    area.width - 24f * e, 24f * e),
                           "prévia · " + TextoOndeEncaixa(selecionada) +
                           (selecionada.id ==
                                Catalogo.EquipadoDoSlot(save,
                                                        selecionada.slot)
                               ? " · equipado"
                               : ""),
                           estiloPequenoCentro);
        }

        // Cria/atualiza o heroi da previa longe do mapa (y=-600,
        // fora da vista da camera principal) com camera propria
        // desligada: so renderiza quando a Bolsa desenha a previa.
        void GarantirPreviaHeroi(int[] ids)
        {
            string chave = save.heroi + "|" + ids[0] + "|" + ids[1] +
                           "|" + ids[2] + "|" + ids[3];
            if (previaHeroiObj == null)
            {
                previaHeroiObj = ModelosQuest.CriarHeroi(save.heroi,
                    ids[0], ids[1], ids[2], ids[3]);
                previaHeroiObj.name = "PreviaHeroiBolsa";
                previaHeroiObj.transform.position = PosPreviaHeroi;
                previaHeroiObj.transform.localScale = Vector3.one * 1.28f;
                chavePrevia = chave;
                // Pedestal + fundo redondo de vitrine
                previaCenarioObj = new GameObject("PreviaCenarioBolsa");
                previaCenarioObj.transform.position = PosPreviaHeroi;
                ModelosQuest.Primitivo(PrimitiveType.Cylinder,
                    previaCenarioObj.transform, "PedestalPrevia",
                    new Vector3(0f, 0.10f, 0f),
                    new Vector3(2.6f, 0.20f, 2.6f),
                    new Color(0.80f, 0.60f, 0.26f), 0.45f);
                ModelosQuest.Primitivo(PrimitiveType.Cylinder,
                    previaCenarioObj.transform, "FundoPrevia",
                    new Vector3(0f, 2.1f, -1.6f),
                    new Vector3(5.6f, 0.10f, 5.6f),
                    new Color(0.22f, 0.16f, 0.30f), 0.25f,
                    new Vector3(90f, 0f, 0f));
                var luzObj = new GameObject("LuzPreviaBolsa");
                luzObj.transform.position =
                    PosPreviaHeroi + new Vector3(2.5f, 4.5f, 4.5f);
                Light luz = luzObj.AddComponent<Light>();
                luz.type = LightType.Point;
                luz.range = 30f;
                luz.intensity = 1.1f;
                luz.color = new Color(1f, 0.92f, 0.78f);
                luzObj.transform.SetParent(previaCenarioObj.transform,
                                           true);
                var camObj = new GameObject("CameraPreviaBolsa");
                camObj.transform.position =
                    PosPreviaHeroi + new Vector3(1.0f, 2.0f, 8.2f);
                camObj.transform.LookAt(
                    PosPreviaHeroi + new Vector3(0f, 1.50f, 0f));
                cameraPrevia = camObj.AddComponent<Camera>();
                cameraPrevia.enabled = false;
                cameraPrevia.clearFlags = CameraClearFlags.SolidColor;
                cameraPrevia.backgroundColor =
                    new Color(0.14f, 0.09f, 0.07f, 1f);
                cameraPrevia.fieldOfView = 34f;
                cameraPrevia.nearClipPlane = 0.1f;
                cameraPrevia.farClipPlane = 60f;
                texturaPrevia = new RenderTexture(512, 704, 16);
                texturaPrevia.name = "PreviaBolsa";
                texturaPrevia.Create();
                if (texturaPrevia.IsCreated())
                    cameraPrevia.targetTexture = texturaPrevia;
                else
                {
                    Object.Destroy(texturaPrevia);
                    texturaPrevia = null;
                }
            }
            else if (chave != chavePrevia)
            {
                // Troca so as pecas nos sockets (corpo nao recria)
                ModelosQuest.AtualizarEquipamento(previaHeroiObj,
                    save.heroi, ids[0], ids[1], ids[2], ids[3]);
                chavePrevia = chave;
            }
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
            // Lote 13: proporcao da foto-alvo e das pecas novas
            // (1024x224 = 4,57:1): 288x63 na escala, sem deformar
            // icone nem moldura. Rotulo medido numa linha so na
            // area livre a direita do icone (x 27%-96%). O icone ja
            // vem pintado na imagem do kit; sem imagem, medalhao
            // dourado + icone por codigo no mesmo lugar.
            float largura = Mathf.Min(288f * escalaUI, Screen.width * 0.27f);
            float altura = largura * 224f / 1024f;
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
                DesenharMedalhaoCanto(bolsa);
                DesenharIconeMochila(new Rect(bolsa.x + largura * 0.075f,
                                              bolsa.y + altura * 0.16f,
                                              largura * 0.15f, altura * 0.68f));
            }
            GUIStyle estiloCanto = new GUIStyle(estiloSubtitulo);
            estiloCanto.fontSize = Mathf.RoundToInt(22f * escalaUI);
            RotuloUmaLinha(new Rect(bolsa.x + largura * 0.27f, bolsa.y,
                                    largura * 0.69f, altura),
                           "BOLSA  [Y]", estiloCanto);
            if (BotaoInvisivel(bolsa))
                AbrirBolsa(tela == Tela.VilarejoInterno ? 4 : 2, 1);

            if (!DesenharImagemInterface("BotaoMapa", mapaRect))
            {
                PainelMadeira(mapaRect);
                DesenharMedalhaoCanto(mapaRect);
                DesenharIconePergaminho(new Rect(mapaRect.x + largura * 0.06f,
                                                 mapaRect.y + altura * 0.18f,
                                                 largura * 0.17f, altura * 0.64f));
            }
            RotuloUmaLinha(new Rect(mapaRect.x + largura * 0.27f, mapaRect.y,
                                    largura * 0.69f, altura),
                           "VER MAPA  [X]", estiloCanto);
            if (BotaoInvisivel(mapaRect))
            {
                mapaZoom = 1f;
                mapaPan = Vector2.zero;
                mapaMundiAberto = true;
            }
            GUI.enabled = true;
        }

        // Medalhao dourado atras do icone dos cantos (fallback sem
        // PNG): aro claro, miolo de madeira escura, icone por cima.
        void DesenharMedalhaoCanto(Rect botao)
        {
            float d = botao.height * 0.80f;
            Rect medalhao = new Rect(botao.x + botao.width * 0.035f,
                                     botao.center.y - d / 2f, d, d);
            Circulo(medalhao, new Color(0.88f, 0.66f, 0.28f));
            float m = d * 0.09f;
            Circulo(new Rect(medalhao.x + m, medalhao.y + m,
                             d - m * 2f, d - m * 2f),
                    new Color(0.30f, 0.19f, 0.10f, 0.95f));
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

        // Lote 11: arte de fundo da tela inicial
        // (Resources/Interface/FundoTelaInicial.png, kit
        // QuestForHer_TelaInicial.zip). Sem o PNG retorna false.
        bool DesenharFundoTelaInicial()
        {
            Texture2D tex =
                ModelosQuest.TexturaInterface("FundoTelaInicial");
            if (tex == null) return false;
            Color anterior = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(
                new Rect(0f, 0f, Screen.width, Screen.height),
                tex, ScaleMode.ScaleAndCrop, true);
            GUI.color = anterior;
            return true;
        }

        void DesenharTitulo()
        {
            bool temFundo = DesenharFundoTelaInicial();
            float largura = Mathf.Min(680f * escalaUI, Screen.width * 0.94f);
            float altura = Mathf.Min(560f * escalaUI, Screen.height * 0.94f);
            Rect painel = new Rect((Screen.width - largura) / 2f,
                                   (Screen.height - altura) / 2f, largura, altura);
            if (temFundo)
            {
                GUI.DrawTexture(painel,
                    TexCor(new Color(0.22f, 0.14f, 0.08f, 0.62f)));
                MolduraRetangulo(painel,
                    new Color(0.85f, 0.65f, 0.28f, 1f),
                    4f * escalaUI);
            }
            else Painel(painel);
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
                "portão da próxima. Antes do chefe, cada região tem 5 " +
                "vilarejos com chefe local: só com os 5 liberados o chefe " +
                "da chave aceita o desafio (tentar ir antes avisa sem " +
                "gastar passo). Com as 5 chaves, abra o Portão das 5 Chaves ao " +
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
                "CASAS: os pontos da estrada são todos iguais, sem ícone " +
                "mostrando o tipo: a maioria é batalha; há baú com " +
                "roletinha, evento/sorte, viajante, vilarejo local, arena " +
                "opcional, chefe e portão. Use EXAMINAR para saber onde " +
                "você está.\n\n" +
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
            // Lote 13: mesma base dos menus (9 fatias; focado usa
            // BotaoAcaoFoco, destaque = MOVER mais claro; sem PNG,
            // madeira por codigo). Antes era BotaoAcao esticado
            // inteiro e fallback chapado proprio.
            FundoBotaoKit(rect, destaque, true, focado);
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
            if (clicou) sons.Tocar("confirmar");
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
                    else if (tipo == TipoCasa.VilarejoLocal &&
                             !save.VilarejoLiberado(casa.regiao, casa.vilarejo))
                        rotuloContextual = "LIBERTAR VILAREJO";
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
                case TipoCasa.VilarejoLocal:
                {
                    VilarejoDef vila = Catalogo.VilarejoDaCasa(casa);
                    bool livre = save.VilarejoLiberado(
                        casa.regiao, casa.vilarejo);
                    descricao = vila == null
                        ? "Um vilarejo local."
                        : "Vilarejo de " + vila.nome + ", dominado por " +
                          vila.chefe.nome + ". " +
                          (livre
                              ? "Já liberado: os moradores agradecem."
                              : "Pouse aqui no fim da contagem (ou confirme " +
                                "LIBERTAR VILAREJO) para desafiar o chefe " +
                                "local, sem fugir.") +
                          " Vilarejos liberados " +
                          save.VilarejosLiberadosNaRegiao(casa.regiao) +
                          "/5 nesta região.";
                    break;
                }
                case TipoCasa.Subchefe:
                {
                    int liberados =
                        save.VilarejosLiberadosNaRegiao(casa.regiao);
                    descricao = liberados >= 5 || save.TemChave(casa.regiao - 1)
                        ? "Aqui guarda uma das Chaves Elementais. " +
                          "Derrote o chefe para ficá-la."
                        : "O chefe está protegido pelos vilarejos da " +
                          "região: liberte os 5 vilarejos primeiro " +
                          "(Vilarejos liberados " + liberados +
                          "/5, faltam " + (5 - liberados) + ").";
                    break;
                }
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
            RotuloUmaLinha(new Rect(painel.x + 28f * escalaUI,
                               painel.y + 14f * escalaUI,
                               largura - 56f * escalaUI, 42f * escalaUI),
                      "HABILIDADES DE " + NomeHeroi().ToUpper(), estiloSubtitulo);
            RotuloUmaLinha(new Rect(painel.x + 36f * escalaUI,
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
            RotuloUmaLinha(new Rect(painel.x + 28f * escalaUI,
                               painel.y + 14f * escalaUI,
                               largura - 56f * escalaUI, 42f * escalaUI),
                      "MISSÕES DA TAVERNA", estiloSubtitulo);
            RotuloUmaLinha(new Rect(painel.x + 36f * escalaUI,
                               painel.y + 58f * escalaUI,
                               largura - 72f * escalaUI, 28f * escalaUI),
                      "Entregues até hoje: " + save.missoesConcluidasTotal +
                      "  ·  recompensa só ao entregar na taverna do vilarejo",
                      estiloPequenoCentro);

            float y = painel.y + 94f * escalaUI;
            RotuloUmaLinha(new Rect(painel.x + 36f * escalaUI, y,
                               largura - 72f * escalaUI, 28f * escalaUI),
                      "ATIVAS (" + save.missoesAtivas.Count + "/2)",
                      estiloTexto);
            y += 32f * escalaUI;
            if (save.missoesAtivas.Count == 0)
            {
                RotuloUmaLinha(new Rect(painel.x + 36f * escalaUI, y,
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
                RotuloUmaLinha(new Rect(painel.x + 36f * escalaUI, y,
                                   largura - 260f * escalaUI, 30f * escalaUI),
                          (pronta ? "★ PRONTA  " : "") + missao.nome +
                          "  (" + ProgressoMissao(i) + "/" +
                          missao.quantidade + ")",
                          estiloTexto);
                RotuloQuebra(new Rect(painel.x + 36f * escalaUI,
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
            RotuloUmaLinha(new Rect(painel.x + 36f * escalaUI, y,
                               largura - 72f * escalaUI, 28f * escalaUI),
                      "OFERTAS DO QUADRO", estiloTexto);
            y += 32f * escalaUI;
            if (save.missoesOfertadas.Count == 0)
            {
                RotuloUmaLinha(new Rect(painel.x + 36f * escalaUI, y,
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
                RotuloUmaLinha(new Rect(painel.x + 36f * escalaUI, y,
                                   largura - 260f * escalaUI, 30f * escalaUI),
                          missao.nome, estiloTexto);
                RotuloQuebra(new Rect(painel.x + 36f * escalaUI,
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

        // Pausa no mesmo kit do HUD (Lote 8): veu escuro sobre o
        // jogo, PainelMadeira, botoes BotaoAcao medidos, objetivo
        // curto com quebra medida (antes o texto longo do objetivo
        // cortava numa faixa de 32) e prompt [B] no continuar.
        // A confirma a opcao focada; B/Esc fecha direto.
        void DesenharMenuPausa()
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
                            TexCor(new Color(0f, 0f, 0f, 0.45f)));
            float largura = Mathf.Min(560f * escalaUI, Screen.width * 0.94f);
            float altura = Mathf.Min(780f * escalaUI, Screen.height * 0.96f);
            Rect painel = new Rect((Screen.width - largura) / 2f,
                                   (Screen.height - altura) / 2f, largura, altura);
            PainelMadeira(painel);
            RotuloUmaLinha(new Rect(painel.x + 36f * escalaUI,
                                    painel.y + 18f * escalaUI,
                                    largura - 72f * escalaUI, 48f * escalaUI),
                           "PAUSA", estiloSubtitulo);
            RotuloUmaLinha(new Rect(painel.x + 36f * escalaUI,
                                    painel.y + 68f * escalaUI,
                                    largura - 72f * escalaUI, 28f * escalaUI),
                           TextoSemanaDia() + "  ·  " +
                           NomeHeroi() + " Nv. " + save.nivel +
                           "  ·  " + save.ouro + " G",
                           estiloPequenoCentro);
            float bw = largura - 72f * escalaUI;
            // Lote 11: 9 botoes (+ texto e qualidade) + objetivo
            float bh = Mathf.Clamp(
                (altura - 236f * escalaUI) / 9f,
                34f * escalaUI, 54f * escalaUI);
            float by = painel.y + 106f * escalaUI;
            float passo = bh + 12f * escalaUI;
            if (Botao(new Rect(painel.x + 36f * escalaUI, by, bw, bh),
                      "CONTINUAR JOGANDO  [B]", true))
                menuPausa = false;
            if (Botao(new Rect(painel.x + 36f * escalaUI, by + passo, bw, bh),
                      "COMO JOGAR"))
            {
                menuPausa = false;
                voltarDeComoJogar = tela;
                tela = Tela.ComoJogar;
            }
            if (Botao(new Rect(painel.x + 36f * escalaUI, by + passo * 2f, bw, bh),
                      "CONQUISTAS E PROGRESSO  (" +
                      TotalNiveisConquista() + "/" +
                      (TotalFamiliasConquista * 5) + ")"))
            {
                menuPausa = false;
                AbrirConquistas();
            }
            if (Botao(new Rect(painel.x + 36f * escalaUI, by + passo * 3f, bw, bh),
                      save.musicaLigada ? "MÚSICA: LIGADA (desligar)"
                                        : "MÚSICA: DESLIGADA (ligar)"))
            {
                save.musicaLigada = !save.musicaLigada;
                sons.DefinirMusicaLigada(save.musicaLigada);
                Salvar();
            }
            // Volumes: esquerda/direita no controle (interceptado em
            // AtualizarEntrada); A/clique soma 10% e volta a 0.
            if (Botao(new Rect(painel.x + 36f * escalaUI, by + passo * 4f, bw, bh),
                      "VOLUME DA MÚSICA: " +
                      Mathf.RoundToInt(sons.VolumeMusica * 100f) +
                      "%   < >"))
            {
                float v = sons.VolumeMusica;
                sons.DefinirVolumeMusica(v >= 0.99f ? 0f : v + 0.1f);
            }
            if (Botao(new Rect(painel.x + 36f * escalaUI, by + passo * 5f, bw, bh),
                      "VOLUME DOS EFEITOS: " +
                      Mathf.RoundToInt(sons.VolumeEfeitos * 100f) +
                      "%   < >"))
            {
                float v = sons.VolumeEfeitos;
                sons.DefinirVolumeEfeitos(v >= 0.99f ? 0f : v + 0.1f);
                sons.Tocar("confirmar");
            }
            if (Botao(new Rect(painel.x + 36f * escalaUI, by + passo * 6f, bw, bh),
                      "TEXTO: " + NomeTamanhoTexto() + "   < >"))
            {
                save.tamanhoTexto = (save.tamanhoTexto + 1) % 3;
                Salvar();
            }
            if (Botao(new Rect(painel.x + 36f * escalaUI, by + passo * 7f, bw, bh),
                      "QUALIDADE: " + NomeQualidade() + "   < >"))
            {
                int atual = QualidadeEfetiva();
                save.qualidadeGrafica = atual >= 3 ? 1 : atual + 1;
                AplicarQualidade();
                Salvar();
            }
            if (Botao(new Rect(painel.x + 36f * escalaUI, by + passo * 8f, bw, bh),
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
            float objetivoY = by + passo * 9f + 2f * escalaUI;
            RotuloQuebra(new Rect(painel.x + 36f * escalaUI, objetivoY,
                                  bw, painel.yMax - objetivoY - 14f * escalaUI),
                         TextoObjetivoCurto(), estiloPequenoCentro);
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
                RotuloQuebra(new Rect(toastRect.x + 16f * escalaUI,
                                      toastRect.y + 6f * escalaUI,
                                      tw - 32f * escalaUI,
                                      48f * escalaUI),
                             toast, estiloTextoCentro);
            }
            DesenharCantosBolsaMapa(!menuPausa);
            if (pontoProximo != null)
            {
                float largura = 560f * escalaUI;
                Rect r = new Rect(Screen.width / 2f - largura / 2f,
                                  Screen.height - 196f * escalaUI,
                                  largura, 76f * escalaUI);
                Painel(r, true);
                RotuloUmaLinha(new Rect(r.x + 18f * escalaUI, r.y,
                                        largura - 36f * escalaUI,
                                        r.height),
                               "[A / Enter]  " + pontoProximo.rotulo,
                               estiloSubtitulo);
            }
            else
            {
                float dicaW = Mathf.Min(760f * escalaUI,
                                        Screen.width * 0.62f);
                RotuloUmaLinha(new Rect(Screen.width / 2f - dicaW / 2f,
                                        Screen.height - 44f * escalaUI,
                                        dicaW, 32f * escalaUI),
                               "Ande com WASD/setas ou analógico/D-pad" +
                               "   •   Start: mapa-múndi   •   B/Esc: pausa",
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
        // Lote 8 no padrao do kit: PainelMadeira, vista RECORTADA
        // (BeginGroup: bioma/estrada/casa nao vazam mais sobre
        // titulo e rodape), placas de regiao sem sobreposicao entre
        // si (resolvidas por empurrao deterministico dentro da
        // vista, tambem com zoom/pan), cadeado na placa e no portao
        // fisico, marcador do heroi preso na vista e legenda das
        // casas. 423 casas projetadas das posicoes reais do mapa.
        // Zoom rodinha/A, deslocar com direcao, Start/B/Esc fecha
        // (entrada no JogoQuestForHer; nada aqui exige clique).
        Rect vistaMapaAlto;
        Vector2 centroMundoMapa;
        float mundoLarguraMapa;
        float mundoAlturaMapa;
        float escalaMapaAlto;

        // Projeta (x,z) do mundo para dentro da vista (coordenada
        // local do BeginGroup: 0..vista.width, 0..vista.height).
        private Vector2 ProjetarMapaAlto(float x, float z)
        {
            float px = vistaMapaAlto.width / 2f +
                ((x - centroMundoMapa.x) - mapaPan.x * mundoLarguraMapa) *
                escalaMapaAlto;
            float py = vistaMapaAlto.height / 2f -
                ((z - centroMundoMapa.y) - mapaPan.y * mundoAlturaMapa) *
                escalaMapaAlto;
            return new Vector2(px, py);
        }

        void DesenharMapaMundi()
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
                            TexCor(new Color(0.16f, 0.34f, 0.52f, 0.98f)));
            float margem = 22f * escalaUI;
            Rect area = new Rect(margem, margem, Screen.width - margem * 2f,
                                 Screen.height - margem * 2f);
            PainelMadeira(area);
            RotuloUmaLinha(new Rect(area.x + 36f * escalaUI,
                                    area.y + 8f * escalaUI,
                                    area.width - 72f * escalaUI,
                                    40f * escalaUI),
                           "MAPA DO ALTO", estiloSubtitulo);

            // Vista + rodape (legenda e 2 linhas medidas) sem invadir
            Rect vista = new Rect(area.x + 18f * escalaUI,
                                  area.y + 56f * escalaUI,
                                  area.width - 36f * escalaUI,
                                  area.height - 148f * escalaUI);
            vistaMapaAlto = vista;

            // Lote 11: enquadramento fixo do mundo organizado (cada
            // regiao no seu canto, centros a 190 do vilarejo no
            // desenho do mapa.json, x1,7 aqui), incluindo as manchas
            // de bioma inteiras -- antes o enquadramento era so o
            // retangulo das casas e a mancha vazava da vista.
            float minX = -435f, maxX = 435f;
            float minZ = -465f, maxZ = 415f;
            mundoLarguraMapa = Mathf.Max(1f, maxX - minX);
            mundoAlturaMapa = Mathf.Max(1f, maxZ - minZ);
            float escalaBase = Mathf.Min(vista.width / mundoLarguraMapa,
                                         vista.height / mundoAlturaMapa);
            escalaMapaAlto = escalaBase * mapaZoom;
            centroMundoMapa = new Vector2((minX + maxX) / 2f,
                                          (minZ + maxZ) / 2f);

            GUI.BeginGroup(vista);
            GUI.DrawTexture(new Rect(0f, 0f, vista.width, vista.height),
                            TexCor(new Color(0.55f, 0.76f, 0.44f, 1f)));

            // Manchas de bioma (regiao trancada nasce apagada).
            // Lote 11: centros FIXOS do layout calculado (os mesmos
            // de MapaQuest.CentroVulcao etc., ja x1,7), nao mais o
            // centroide das casas -- que puxava a mancha e a placa
            // para perto do vilarejo e embolava tudo no meio.
            // Raios = disco de bioma do mundo (json x1,7): vila 68,
            // regioes 80, mar das Ilhas 76, Sombras 66. Centros
            // vizinhos a 323 m e raios somando no maximo 272 m:
            // mancha nenhuma encosta na outra (folga >= 51 m).
            Vector2[] centrosBioma =
            {
                new Vector2(0f, 0f),            // vilarejo
                new Vector2(-279.7f, -161.5f),  // Vulcao (sudoeste)
                new Vector2(-279.7f, 161.5f),   // Deserto (noroeste)
                new Vector2(0f, -323f),         // Ilhas (sul)
                new Vector2(279.7f, -161.5f),   // Floresta (sudeste)
                new Vector2(279.7f, 161.5f),    // Gelo (nordeste)
                new Vector2(0f, 282.2f)         // Sombras (norte)
            };
            float[] raioBioma =
                { 115.6f, 136f, 136f, 129.2f, 136f, 136f, 112.2f };
            for (int regiao = 0; regiao <= 6; regiao++)
            {
                Vector2 c = ProjetarMapaAlto(centrosBioma[regiao].x,
                                             centrosBioma[regiao].y);
                float r = raioBioma[regiao] * escalaMapaAlto;
                Color cor = Catalogo.CoresRegiao[regiao];
                if (!save.RegiaoLiberada(regiao))
                    cor = Color.Lerp(cor, new Color(0.35f, 0.38f, 0.42f), 0.55f);
                cor.a = regiao == 3 ? 0.95f : 0.72f;
                Circulo(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), cor);
            }

            // Estrada larga e continua com borda, ligando as casas
            foreach (CasaDados casa in mapa.Casas)
            {
                Vector2 a = ProjetarMapaAlto(casa.x, casa.z);
                foreach (int vizinho in casa.vizinhos)
                {
                    if (vizinho <= casa.id) continue;
                    CasaDados outra = mapa.Casa(vizinho);
                    Vector2 b = ProjetarMapaAlto(outra.x, outra.z);
                    float folga = 90f * escalaUI;
                    bool perto = a.x > -folga && a.x < vista.width + folga &&
                                 a.y > -folga && a.y < vista.height + folga ||
                                 b.x > -folga && b.x < vista.width + folga &&
                                 b.y > -folga && b.y < vista.height + folga;
                    if (!perto) continue;
                    // Lote 11: estrada mais fina no mapa do alto
                    // (8/5 em vez de 10/7): com as casas a ~14 m uma
                    // da outra, a faixa grossa virava um tabuado.
                    LinhaMapaAlto(a, b, 8f * escalaUI * Mathf.Sqrt(mapaZoom),
                                  new Color(0.40f, 0.33f, 0.26f, 0.95f));
                    LinhaMapaAlto(a, b, 5f * escalaUI * Mathf.Sqrt(mapaZoom),
                                  new Color(0.96f, 0.88f, 0.66f, 0.98f));
                }
            }

            // Lote 12: casas redondas lisas, cor e tamanho unicos
            // (sem icone/cor/tamanho por tipo, igual a estrada)
            foreach (CasaDados casa in mapa.Casas)
            {
                Vector2 p = ProjetarMapaAlto(casa.x, casa.z);
                float folga = 24f * escalaUI;
                if (p.x < -folga || p.x > vista.width + folga ||
                    p.y < -folga || p.y > vista.height + folga) continue;
                float tam = 11f * escalaUI * Mathf.Sqrt(mapaZoom);
                Circulo(new Rect(p.x - tam / 2f, p.y - tam / 2f, tam, tam),
                        new Color(0.92f, 0.70f, 0.28f));
                float dentro = tam * 0.76f;
                Color corCasa = new Color(0.97f, 0.93f, 0.82f);
                if (!save.RegiaoLiberada(casa.regiao))
                    corCasa = Color.Lerp(corCasa,
                                         new Color(0.35f, 0.37f, 0.42f), 0.55f);
                Circulo(new Rect(p.x - dentro / 2f, p.y - dentro / 2f,
                                 dentro, dentro), corCasa);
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
                    Vector2 meio = ProjetarMapaAlto(
                        (casa.x + destino.x) / 2f,
                        (casa.z + destino.z) / 2f);
                    if (meio.x < 0f || meio.x > vista.width ||
                        meio.y < 0f || meio.y > vista.height) continue;
                    float tamCadeado = 30f * escalaUI;
                    DesenharCadeado(
                        new Rect(meio.x - tamCadeado / 2f,
                                 meio.y - tamCadeado / 2f,
                                 tamCadeado, tamCadeado),
                        Catalogo.CoresChave[
                            Mathf.Clamp(destino.regiao - 2, 0, 4)]);
                }
            }

            // Placas das regioes (Lote 11): cada placa nasce FORA da
            // mancha da sua regiao, afastada do centro na direcao do
            // canto dela (a do vilarejo, embaixo, para nao cobrir o
            // heroi nem as casas da vila), presa na vista e ligada
            // ao centro por uma linha fina da cor da regiao. Antes a
            // placa ficava sobre o centroide das casas, no meio do
            // embolamento. O empurrao abaixo separa pares que se
            // encostam (zoom, pan ou janela estreita) pelo eixo de
            // menor invasao, sempre dentro da vista; 32 passadas
            // bastam para 7 placas (simulado fora do Unity em
            // 1920x1080, 1366x768 e 1024x600: sem sobreposicao).
            string[] chefes =
            {
                "Sua casa", "Senhor das Brasas", "Faraó das Dunas",
                "Kraken Capitão", "Guardião Silvestre", "Cavaleiro Glacial",
                "Soberano das Sombras"
            };
            float placaW = Mathf.Min(216f * escalaUI, vista.width * 0.23f);
            float placaH = 70f * escalaUI;
            Rect[] placas = new Rect[7];
            bool[] placaVisivel = new bool[7];
            Vector2[] centrosTela = new Vector2[7];
            for (int regiao = 0; regiao <= 6; regiao++)
            {
                Vector2 c = ProjetarMapaAlto(centrosBioma[regiao].x,
                                             centrosBioma[regiao].y);
                if (c.x < 0f || c.x > vista.width ||
                    c.y < 0f || c.y > vista.height) continue;
                placaVisivel[regiao] = true;
                centrosTela[regiao] = c;
                // Direcao do canto na tela (z do mundo vira -y).
                Vector2 dirFora = regiao == 0
                    ? new Vector2(0f, 1f)
                    : new Vector2(centrosBioma[regiao].x,
                                  -centrosBioma[regiao].y).normalized;
                float afastamento = raioBioma[regiao] * escalaMapaAlto +
                                    placaH * 0.72f + 8f * escalaUI +
                                    Mathf.Abs(dirFora.x) * placaW * 0.30f;
                Vector2 alvo = c + dirFora * afastamento;
                placas[regiao] = new Rect(
                    Mathf.Clamp(alvo.x - placaW / 2f,
                                6f * escalaUI,
                                vista.width - placaW - 6f * escalaUI),
                    Mathf.Clamp(alvo.y - placaH / 2f,
                                6f * escalaUI,
                                vista.height - placaH - 6f * escalaUI),
                    placaW, placaH);
            }
            for (int passada = 0; passada < 32; passada++)
            {
                bool mexeu = false;
                for (int i = 0; i <= 6; i++)
                {
                    if (!placaVisivel[i]) continue;
                    for (int j = i + 1; j <= 6; j++)
                    {
                        if (!placaVisivel[j]) continue;
                        Rect a = placas[i];
                        Rect b = placas[j];
                        float invasaoX = Mathf.Min(a.xMax, b.xMax) -
                                         Mathf.Max(a.x, b.x);
                        float invasaoY = Mathf.Min(a.yMax, b.yMax) -
                                         Mathf.Max(a.y, b.y);
                        if (invasaoX <= 0f || invasaoY <= 0f) continue;
                        mexeu = true;
                        if (invasaoX < invasaoY)
                        {
                            float empurra = (invasaoX + 4f * escalaUI) / 2f;
                            float sinal = a.center.x <= b.center.x ? 1f : -1f;
                            a.x -= empurra * sinal;
                            b.x += empurra * sinal;
                        }
                        else
                        {
                            float empurra = (invasaoY + 4f * escalaUI) / 2f;
                            float sinal = a.center.y <= b.center.y ? 1f : -1f;
                            a.y -= empurra * sinal;
                            b.y += empurra * sinal;
                        }
                        a.x = Mathf.Clamp(a.x, 6f * escalaUI,
                                          vista.width - placaW - 6f * escalaUI);
                        a.y = Mathf.Clamp(a.y, 6f * escalaUI,
                                          vista.height - placaH - 6f * escalaUI);
                        b.x = Mathf.Clamp(b.x, 6f * escalaUI,
                                          vista.width - placaW - 6f * escalaUI);
                        b.y = Mathf.Clamp(b.y, 6f * escalaUI,
                                          vista.height - placaH - 6f * escalaUI);
                        placas[i] = a;
                        placas[j] = b;
                    }
                }
                if (!mexeu) break;
            }

            // Linha fina da placa ate o centro da regiao (a placa
            // fica fora da mancha; a linha diz de quem ela e).
            for (int regiao = 0; regiao <= 6; regiao++)
            {
                if (!placaVisivel[regiao]) continue;
                Color corLinha = Catalogo.CoresRegiao[regiao];
                corLinha.a = 0.55f;
                LinhaMapaAlto(placas[regiao].center, centrosTela[regiao],
                              3f * escalaUI, corLinha);
            }

            for (int regiao = 0; regiao <= 6; regiao++)
            {
                if (!placaVisivel[regiao]) continue;
                Rect placa = placas[regiao];
                bool liberada = save.RegiaoLiberada(regiao);
                PainelMadeira(placa);
                if (!liberada)
                {
                    GUI.DrawTexture(placa,
                        TexCor(new Color(0.16f, 0.17f, 0.22f, 0.55f)));
                    MolduraRetangulo(
                        new Rect(placa.x + 2f * escalaUI,
                                 placa.y + 2f * escalaUI,
                                 placa.width - 4f * escalaUI,
                                 placa.height - 4f * escalaUI),
                        new Color(0.55f, 0.58f, 0.64f), 2f * escalaUI);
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
                    statusPlaca = "Vilarejos " +
                        save.VilarejosLiberadosNaRegiao(regiao) + "/5";
                // Sem o numero no nome (vai na linha do chefe):
                // "3 - ILHAS DA TEMPESTADE" nao cabia na placa
                // em janela menor nem encolhendo a fonte.
                string nomePlaca = regiao == 0
                    ? "VILAREJO INICIAL"
                    : Catalogo.NomesRegiao[regiao].ToUpper();
                // Nome sem passar por baixo do cadeado/chave do canto
                float textoW = placaW - 42f * escalaUI;
                RotuloUmaLinha(new Rect(placa.x + 8f * escalaUI,
                                        placa.y + 4f * escalaUI,
                                        textoW, 24f * escalaUI),
                               nomePlaca, estiloPlacaMapaPequena);
                if (regiao > 0)
                    RotuloUmaLinha(new Rect(placa.x + 8f * escalaUI,
                                            placa.y + 28f * escalaUI,
                                            placaW - 16f * escalaUI,
                                            20f * escalaUI),
                                   regiao + " · " + chefes[regiao],
                                   estiloPlacaDetalhe);
                RotuloUmaLinha(new Rect(placa.x + 8f * escalaUI,
                                        placa.y + 47f * escalaUI,
                                        placaW - 16f * escalaUI,
                                        20f * escalaUI),
                               statusPlaca, estiloPlacaDetalhe);
                if (regiao >= 2 && regiao <= 5 && !liberada)
                {
                    float tamCadeado = 26f * escalaUI;
                    DesenharCadeado(
                        new Rect(placa.xMax - tamCadeado - 5f * escalaUI,
                                 placa.y + 4f * escalaUI,
                                 tamCadeado, tamCadeado),
                        Catalogo.CoresChave[regiao - 2]);
                }
                else if (regiao >= 1 && regiao <= 5)
                {
                    Circulo(new Rect(placa.xMax - 27f * escalaUI,
                                     placa.y + 5f * escalaUI,
                                     20f * escalaUI, 20f * escalaUI),
                            save.TemChave(regiao - 1)
                                ? Catalogo.CoresChave[regiao - 1]
                                : new Color(0.25f, 0.27f, 0.33f));
                }
            }

            // Marcador do heroi por cima das placas: anel pulsante,
            // retrato sobre a casa e rotulo, tudo preso na vista.
            // Com pan para longe, o marcador encosta na borda e o
            // rotulo avisa que o heroi esta fora da vista.
            CasaDados casaHeroi = mapa.Casa(save.casaAtual);
            Vector2 ph = ProjetarMapaAlto(casaHeroi.x, casaHeroi.z);
            bool heroiNaVista = ph.x >= 0f && ph.x <= vista.width &&
                                ph.y >= 0f && ph.y <= vista.height;
            float margemMarcador = 26f * escalaUI;
            ph.x = Mathf.Clamp(ph.x, margemMarcador,
                               vista.width - margemMarcador);
            ph.y = Mathf.Clamp(ph.y, margemMarcador,
                               vista.height - margemMarcador);
            float pulso = (40f + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 12f) *
                          escalaUI;
            Circulo(new Rect(ph.x - pulso / 2f, ph.y - pulso / 2f, pulso, pulso),
                    new Color(1f, 0.85f, 0.30f, 0.55f));
            float retratoTam = 42f * escalaUI;
            DesenharRetrato(new Rect(ph.x - retratoTam / 2f,
                                     ph.y - retratoTam / 2f,
                                     retratoTam, retratoTam));
            float rotuloW = 230f * escalaUI;
            float rotuloX = Mathf.Clamp(ph.x - rotuloW / 2f,
                                        4f * escalaUI,
                                        vista.width - rotuloW - 4f * escalaUI);
            bool rotuloEmbaixo = ph.y < vista.height - 52f * escalaUI;
            float rotuloY = rotuloEmbaixo
                ? ph.y + 24f * escalaUI
                : ph.y - 50f * escalaUI;
            Rect rotuloRect = new Rect(rotuloX, rotuloY, rotuloW,
                                       24f * escalaUI);
            Painel(rotuloRect, true);
            RotuloUmaLinha(rotuloRect,
                           heroiNaVista ? "★ VOCÊ ESTÁ AQUI ★"
                                        : "★ VOCÊ (fora da vista) ★",
                           estiloPlacaDetalhe);
            GUI.EndGroup();
            MolduraRetangulo(vista, new Color(0.92f, 0.72f, 0.30f, 0.95f),
                             3f * escalaUI);

            // Lote 12: sem legenda de tipos (nada revela a casa)
            float legendaY = vista.yMax + 10f * escalaUI;
            RotuloUmaLinha(new Rect(area.x + 36f * escalaUI,
                                    legendaY + 0f * escalaUI,
                                    area.width - 72f * escalaUI,
                                    26f * escalaUI),
                           "Chaves: " + save.TotalChaves + "/5   ·   " +
                           TextoObjetivoCurto(), estiloPequenoCentro);
            RotuloUmaLinha(new Rect(area.x + 36f * escalaUI,
                                    legendaY + 26f * escalaUI,
                                    area.width - 72f * escalaUI,
                                    26f * escalaUI),
                           "Rodinha/A: zoom (" + mapaZoom.ToString("0.0") +
                           "x)  ·  Direção: deslocar  ·  Start/B/Esc: fechar",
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

    }
}
