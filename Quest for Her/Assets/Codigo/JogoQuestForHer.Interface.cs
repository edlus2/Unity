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
            escalaUI = Mathf.Clamp(Screen.height / 780f, 0.85f, 1.60f);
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
            }
            estiloTitulo.fontSize = Mathf.RoundToInt(58f * escalaUI);
            estiloSubtitulo.fontSize = Mathf.RoundToInt(30f * escalaUI);
            estiloTexto.fontSize = Mathf.RoundToInt(22f * escalaUI);
            estiloTextoCentro.fontSize = estiloTexto.fontSize;
            estiloPequeno.fontSize = Mathf.RoundToInt(17f * escalaUI);
            estiloPequenoCentro.fontSize = estiloPequeno.fontSize;
            estiloBotao.fontSize = Mathf.RoundToInt(21f * escalaUI);
            estiloBotaoGrande.fontSize = Mathf.RoundToInt(27f * escalaUI);
        }

        // Botao navegavel: mouse continua valendo, mas o foco dourado
        // anda com setas/WASD/analogico/D-pad e confirma com A/Enter.
        // Registra um botao no foco navegavel e desenha o brilho
        // dourado se ele estiver focado. Retorna o indice.
        int RegistrarBotao(Rect rect, out bool focado)
        {
            int indice = totalBotoesFrame++;
            botoesHabilitadosFrame.Add(GUI.enabled);
            focado = GUI.enabled && indice == focoIndice;
            if (focado)
            {
                Rect brilho = new Rect(rect.x - 4f * escalaUI, rect.y - 4f * escalaUI,
                                       rect.width + 8f * escalaUI, rect.height + 8f * escalaUI);
                GUI.DrawTexture(brilho, TexCor(new Color(1f, 0.82f, 0.30f, 0.95f)));
            }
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
            Color fundoAnterior = GUI.backgroundColor;
            if (focado) GUI.backgroundColor = new Color(1.25f, 1.12f, 0.75f);
            bool clicou = GUI.Button(rect, texto, grande ? estiloBotaoGrande : estiloBotao);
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

        // Painel de madeira com moldura dourada, no espirito da
        // referencia (desenhado por codigo, sem copiar arte).
        void PainelMadeira(Rect rect)
        {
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
            GUI.Label(seloRect, save.nivel.ToString(), estiloTextoCentro);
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
            GUI.Label(rect, texto, estiloPequenoCentro);
        }

        void OnGUI()
        {
            PrepararEstilos();
            totalBotoesFrame = 0;
            botoesHabilitadosFrame.Clear();
            DesenharInterface();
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

        void DesenharHud()
        {
            // Lote 3, layout da referencia do Edlu: retrato + status no
            // topo-esquerda, Semana/Dia + bussola no topo-direita.
            // Nada da barra antiga sobrou (substituida, nao empilhada).
            float margem = 14f * escalaUI;

            // ----- Topo-esquerda: retrato, nome, nivel, HP/MP, ouro
            Rect painelStatus = new Rect(margem, margem,
                                         400f * escalaUI, 132f * escalaUI);
            PainelMadeira(painelStatus);
            float retratoTam = 112f * escalaUI;
            DesenharRetrato(new Rect(painelStatus.x + 12f * escalaUI,
                                     painelStatus.y + 10f * escalaUI,
                                     retratoTam, retratoTam));
            float tx = painelStatus.x + 138f * escalaUI;
            float tw = painelStatus.width - 152f * escalaUI;
            GUI.Label(new Rect(tx, painelStatus.y + 8f * escalaUI, tw, 30f * escalaUI),
                      (save.heroi == 0 ? "PAI · O GUARDIÃO" : "MÃE · A ESTRATEGISTA") +
                      "  Nv. " + save.nivel, estiloTexto);
            Barra(new Rect(tx, painelStatus.y + 42f * escalaUI, tw, 22f * escalaUI),
                  (float)save.hp / Regras.HpMax(save), new Color(0.88f, 0.30f, 0.25f),
                  "HP " + save.hp + "/" + Regras.HpMax(save));
            Barra(new Rect(tx, painelStatus.y + 68f * escalaUI, tw, 22f * escalaUI),
                  (float)save.mp / Regras.MpMax(save), new Color(0.30f, 0.55f, 0.95f),
                  "Magia " + save.mp + "/" + Regras.MpMax(save));
            // Moeda + ouro/banco + XP
            Circulo(new Rect(tx, painelStatus.y + 96f * escalaUI,
                             22f * escalaUI, 22f * escalaUI),
                    new Color(0.98f, 0.80f, 0.28f));
            GUI.Label(new Rect(tx + 27f * escalaUI, painelStatus.y + 95f * escalaUI,
                               tw - 27f * escalaUI, 26f * escalaUI),
                      save.ouro + " G   (banco " + save.banco + ")" +
                      (save.envenenado ? "  ENVENENADO" : ""), estiloPequeno);
            // Linha de stats + chaves sob o painel
            Rect stats = new Rect(margem, painelStatus.yMax + 6f * escalaUI,
                                  400f * escalaUI, 34f * escalaUI);
            Painel(stats, true);
            GUI.Label(new Rect(stats.x + 12f * escalaUI, stats.y + 4f * escalaUI,
                               250f * escalaUI, 26f * escalaUI),
                      "Ataque " + Regras.Ataque(save) +
                      "  Defesa " + Regras.Defesa(save) +
                      "  Magia " + Regras.Magia(save), estiloPequeno);
            string[] letras = { "F", "A", "T", "L", "G" };
            for (int i = 0; i < 5; i++)
            {
                Rect r = new Rect(stats.xMax - 150f * escalaUI + i * 30f * escalaUI,
                                  stats.y + 4f * escalaUI,
                                  26f * escalaUI, 26f * escalaUI);
                Circulo(r, save.TemChave(i)
                    ? Catalogo.CoresChave[i]
                    : new Color(0.25f, 0.27f, 0.33f, 0.95f));
                GUI.Label(r, letras[i], estiloPequenoCentro);
            }

            // ----- Topo-direita: Semana/Dia + bussola
            float larguraSemana = 300f * escalaUI;
            Rect painelSemana = new Rect(Screen.width - margem - larguraSemana,
                                         margem, larguraSemana, 74f * escalaUI);
            PainelMadeira(painelSemana);
            GUI.Label(new Rect(painelSemana.x + 14f * escalaUI,
                               painelSemana.y + 10f * escalaUI,
                               larguraSemana - 96f * escalaUI, 30f * escalaUI),
                      TextoSemanaDia(), estiloTexto);
            GUI.Label(new Rect(painelSemana.x + 14f * escalaUI,
                               painelSemana.y + 42f * escalaUI,
                               larguraSemana - 96f * escalaUI, 24f * escalaUI),
                      "Chaves " + save.TotalChaves + "/5", estiloPequeno);
            DesenharBussola(new Rect(painelSemana.xMax - 72f * escalaUI,
                                     painelSemana.y + 6f * escalaUI,
                                     62f * escalaUI, 62f * escalaUI));

            // Lote 4: evento da semana + missoes ativas, logo abaixo
            // (cabe antes do painel do inimigo e do conteudo das lojas)
            EventoSemanaDef evento = EventoAtualDef();
            float alturaVida = (save.missoesAtivas.Count > 1 ? 78f : 56f) * escalaUI;
            float larguraVida = 340f * escalaUI;
            Rect painelVida = new Rect(Screen.width - margem - larguraVida,
                                       painelSemana.yMax + 6f * escalaUI,
                                       larguraVida, alturaVida);
            Painel(painelVida, true);
            if (evento != null)
                Circulo(new Rect(painelVida.x + 10f * escalaUI,
                                 painelVida.y + 8f * escalaUI,
                                 24f * escalaUI, 24f * escalaUI), evento.cor);
            GUI.Label(new Rect(painelVida.x + 42f * escalaUI,
                               painelVida.y + 6f * escalaUI,
                               larguraVida - 52f * escalaUI, 26f * escalaUI),
                      TextoEventoSemana(), estiloPequeno);
            GUI.Label(new Rect(painelVida.x + 12f * escalaUI,
                               painelVida.y + 32f * escalaUI,
                               larguraVida - 24f * escalaUI,
                               alturaVida - 36f * escalaUI),
                      TextoMissoesResumo(), estiloPequeno);
        }

        // Botoes de canto da referencia: BOLSA (esquerda) e MAPA
        // (direita), paineis de madeira com desenho proprio. Clicam
        // com mouse e entram no foco do controle; atalhos Y/LB e
        // Start/RB fazem o mesmo.
        void DesenharCantosBolsaMapa(bool interativo)
        {
            float tam = 148f * escalaUI;
            float margem = 16f * escalaUI;
            Rect bolsa = new Rect(margem, Screen.height - margem - tam, tam, tam);
            Rect mapaRect = new Rect(Screen.width - margem - tam,
                                     Screen.height - margem - tam, tam, tam);
            GUI.enabled = interativo;
            PainelMadeira(bolsa);
            DesenharIconeMochila(new Rect(bolsa.x + tam * 0.20f,
                                          bolsa.y + tam * 0.10f,
                                          tam * 0.60f, tam * 0.58f));
            GUI.Label(new Rect(bolsa.x, bolsa.yMax - tam * 0.30f, tam, tam * 0.26f),
                      "BOLSA", estiloSubtitulo);
            if (BotaoInvisivel(bolsa))
                AbrirBolsa(tela == Tela.VilarejoInterno ? 4 : 2, 1);

            PainelMadeira(mapaRect);
            DesenharIconePergaminho(new Rect(mapaRect.x + tam * 0.16f,
                                             mapaRect.y + tam * 0.12f,
                                             tam * 0.68f, tam * 0.54f));
            GUI.Label(new Rect(mapaRect.x, mapaRect.yMax - tam * 0.30f,
                               tam, tam * 0.26f), "MAPA", estiloSubtitulo);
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
                "OBJETIVO: colete as 5 chaves derrotando os chefes do Vulcão, Deserto, " +
                "Ilhas da Tempestade, Floresta Anciã e Reino de Gelo. Com as 5, abra o " +
                "Portão das 5 Chaves ao norte e derrote o Soberano das Sombras para " +
                "resgatar sua filha.\n\n" +
                "MENU DE TURNO (à esquerda): MOVER gira a roleta; EXAMINAR, " +
                "USAR ITEM, DADOS e MAPA são consulta e não gastam o turno. " +
                "Cada turno completo avança um dia da semana.\n\n" +
                "ROLETA E ANDAR (sem clicar!): escolha MOVER e ande casa a casa " +
                "se movendo: setas ou WASD no teclado, analógico esquerdo ou " +
                "D-pad no Xbox. Você só para no fim da contagem da roleta: " +
                "passar por cima de vilarejo, baú, arena ou chefe com passos " +
                "restantes não dispara nada; o efeito é só da casa onde pousar.\n\n" +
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

        void DesenharMapa()
        {
            DesenharHud();
            CasaDados casa = mapa.Casa(save.casaAtual);
            string ondeEstou = Catalogo.NomesRegiao[casa.regiao];
            if (!string.IsNullOrEmpty(casa.rotulo) &&
                casa.rotulo != ondeEstou)
                ondeEstou += " - " + casa.rotulo;
            float infoW = Mathf.Min(640f * escalaUI, Screen.width * 0.46f);
            Rect infoRect = new Rect((Screen.width - infoW) / 2f, 14f * escalaUI,
                                     infoW, 58f * escalaUI);
            Painel(infoRect, true);
            GUI.Label(new Rect(infoRect.x + 14f * escalaUI, infoRect.y + 4f * escalaUI,
                               infoRect.width - 28f * escalaUI, 26f * escalaUI),
                      ondeEstou + "   ·   " + TextoSemanaDia(), estiloTexto);
            GUI.Label(new Rect(infoRect.x + 14f * escalaUI, infoRect.y + 30f * escalaUI,
                               infoRect.width - 28f * escalaUI, 24f * escalaUI),
                      TextoObjetivo(), estiloPequeno);

            if (menuPausa)
            {
                DesenharMenuPausa();
                return;
            }

            float baseY = Screen.height - 104f * escalaUI;
            if (toastTimer > 0f && !string.IsNullOrEmpty(toast))
            {
                float tw = Mathf.Min(760f * escalaUI, Screen.width * 0.62f);
                Rect toastRect = new Rect((Screen.width - tw) / 2f - 120f * escalaUI,
                                          84f * escalaUI, tw, 60f * escalaUI);
                Painel(toastRect, true);
                GUI.Label(toastRect, toast, estiloTextoCentro);
            }

            switch (estadoMapa)
            {
                case EstadoMapa.AguardandoRoleta:
                {
                    // Menu de turno a esquerda, no espirito da foto:
                    // Mover / Examinar / Usar Item / Dados / Mapa.
                    // So Mover gira a roleta e consome o turno; os
                    // outros sao consulta e não gastam o dia.
                    float menuX = 18f * escalaUI;
                    float menuY = 196f * escalaUI;
                    float menuW = 252f * escalaUI;
                    float itemH = 56f * escalaUI;
                    float passo = itemH + 8f * escalaUI;
                    Painel(new Rect(menuX - 8f * escalaUI, menuY - 8f * escalaUI,
                                    menuW + 16f * escalaUI,
                                    passo * 5f + 16f * escalaUI), true);
                    if (Botao(new Rect(menuX, menuY, menuW, itemH),
                              "MOVER", true))
                        GirarRoleta();
                    if (Botao(new Rect(menuX, menuY + passo, menuW, itemH),
                              "EXAMINAR"))
                        ExaminarCasaAtual();
                    if (Botao(new Rect(menuX, menuY + passo * 2f, menuW, itemH),
                              "USAR ITEM"))
                        AbrirBolsa(2, 0);
                    if (Botao(new Rect(menuX, menuY + passo * 3f, menuW, itemH),
                              "DADOS"))
                        MostrarDadosHeroi();
                    if (Botao(new Rect(menuX, menuY + passo * 4f, menuW, itemH),
                              "MAPA"))
                    {
                        mapaMundiAberto = true;
                        sons.Tocar("clique");
                    }
                    // Acao da casa onde pousou (entrar no vilarejo, loja,
                    // arena, chefe): continua disponivel sem girar.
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
                        Botao(new Rect(menuX, menuY + passo * 5f + 10f * escalaUI,
                                       menuW, itemH), rotuloContextual, true))
                    {
                        if (tipo == TipoCasa.EntradaVilarejo ||
                            tipo == TipoCasa.Vilarejo)
                            AbrirVilarejo();
                        else if (tipo == TipoCasa.Neutra)
                            AbrirLojaAmbulante();
                        else
                            ResolverCasaAtual();
                    }
                    GUI.Label(new Rect((Screen.width - infoW) / 2f,
                                       76f * escalaUI, infoW, 26f * escalaUI),
                              "Mover gira a roleta  •  Bolsa: Y/LB  •  Mapa: Start/RB  •  Pausa: B/Esc",
                              estiloPequenoCentro);
                    break;
                }
                case EstadoMapa.Girando:
                {
                    Rect r = new Rect(Screen.width / 2f - 210f * escalaUI,
                                      Screen.height - 368f * escalaUI,
                                      420f * escalaUI, 62f * escalaUI);
                    Painel(r, true);
                    GUI.Label(r, "Girando a roleta...", estiloSubtitulo);
                    break;
                }
                case EstadoMapa.Movendo:
                case EstadoMapa.EscolhendoCaminho:
                {
                    Rect r = new Rect(Screen.width / 2f - 330f * escalaUI,
                                      Screen.height - 380f * escalaUI,
                                      660f * escalaUI, 74f * escalaUI);
                    Painel(r, true);
                    GUI.Label(r, "Roleta: " + roletaMostrado +
                              "   •   Faltam " + passosRestantes +
                              (passosRestantes == 1 ? " casa" : " casas") +
                              "\nAnde com setas/WASD ou analógico/D-pad",
                              estiloTextoCentro);
                    break;
                }
            }
            DesenharCantosBolsaMapa(
                estadoMapa == EstadoMapa.AguardandoRoleta && !menuPausa);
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

        void MostrarDadosHeroi()
        {
            string chaves = "";
            for (int i = 0; i < 5; i++)
                chaves += (save.TemChave(i) ? "[X] " : "[ ] ") +
                          Catalogo.NomesChave[i] + "\n";
            MostrarMensagem("Dados de " + NomeHeroi(),
                "Nível " + save.nivel + "   XP " + save.xp + "/" +
                Regras.XpParaProximoNivel(save) + "\n" +
                "HP " + save.hp + "/" + Regras.HpMax(save) +
                "   MP " + save.mp + "/" + Regras.MpMax(save) + "\n" +
                "Ataque " + Regras.Ataque(save) +
                "   Defesa " + Regras.Defesa(save) +
                "   Magia " + Regras.Magia(save) + "\n" +
                "Ouro " + save.ouro + "   Banco " + save.banco + "\n\n" +
                "Equipado: " + Catalogo.EquipPorId(save.equipArma).nome +
                ", " + Catalogo.EquipPorId(save.equipEscudo).nome +
                ", " + Catalogo.EquipPorId(save.equipRoupa).nome +
                ", " + Catalogo.EquipPorId(save.equipCajado).nome + "\n\n" +
                "Chaves (" + save.TotalChaves + "/5):\n" + chaves +
                "\n" + TextoSemanaDia() + "   ·   " + TextoObjetivo() +
                "\nEvento: " + TextoEventoSemana() +
                "   ·   Missões entregues: " + save.missoesConcluidasTotal +
                "\n" + TextoMissoesDetalhe());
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
            GUI.Label(new Rect(area.x, area.y + 8f * escalaUI, area.width, 52f * escalaUI),
                      "MAPA DO ALTO", estiloTitulo);

            Rect vista = new Rect(area.x + 18f * escalaUI, area.y + 66f * escalaUI,
                                  area.width - 36f * escalaUI,
                                  area.height - 132f * escalaUI);
            // Pergaminho/grama de fundo da vista
            GUI.DrawTexture(vista, TexCor(new Color(0.55f, 0.76f, 0.44f, 1f)));

            // Limites reais do mundo a partir das casas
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

            // Manchas de bioma (discos grandes atras dos caminhos)
            float[] raioBioma = { 62f, 78f, 78f, 86f, 78f, 78f, 62f };
            Vector2[] centrosBioma = new Vector2[7];
            int[] contagemBioma = new int[7];
            foreach (CasaDados casa in mapa.Casas)
            {
                centrosBioma[casa.regiao] += new Vector2(casa.x, casa.z);
                contagemBioma[casa.regiao]++;
            }
            for (int regiao = 0; regiao <= 6; regiao++)
            {
                if (contagemBioma[regiao] == 0) continue;
                centrosBioma[regiao] /= contagemBioma[regiao];
                Vector2 c = projetar(centrosBioma[regiao].x, centrosBioma[regiao].y);
                float r = raioBioma[regiao] * escala;
                Color cor = Catalogo.CoresRegiao[regiao];
                cor.a = regiao == 3 ? 0.95f : 0.72f;
                Circulo(new Rect(c.x - r, c.y - r * 0.82f, r * 2f, r * 1.64f), cor);
            }

            // Caminhos: ligacao continua e larga ponto a ponto
            // (Lote 5, pedido dele), com borda escura embaixo.
            foreach (CasaDados casa in mapa.Casas)
            {
                Vector2 a = projetar(casa.x, casa.z);
                foreach (int vizinho in casa.vizinhos)
                {
                    if (vizinho <= casa.id) continue;
                    CasaDados outra = mapa.Casa(vizinho);
                    Vector2 b = projetar(outra.x, outra.z);
                    if (!vista.Contains(a) && !vista.Contains(b)) continue;
                    LinhaMapaAlto(a, b, 9f * escalaUI * Mathf.Sqrt(mapaZoom),
                                  new Color(0.42f, 0.31f, 0.20f, 0.95f));
                    LinhaMapaAlto(a, b, 6f * escalaUI * Mathf.Sqrt(mapaZoom),
                                  new Color(0.96f, 0.88f, 0.66f, 0.98f));
                }
            }

            // Casas: circulo com aro bronze e cor do tipo
            foreach (CasaDados casa in mapa.Casas)
            {
                Vector2 p = projetar(casa.x, casa.z);
                if (!vista.Contains(p)) continue;
                bool especial = casa.TipoEnum == TipoCasa.Arena ||
                                casa.TipoEnum == TipoCasa.Subchefe ||
                                casa.TipoEnum == TipoCasa.Portao ||
                                casa.TipoEnum == TipoCasa.ChefeFinal ||
                                casa.TipoEnum == TipoCasa.Vilarejo;
                float tam = (especial ? 17f : 11f) * escalaUI *
                            Mathf.Sqrt(mapaZoom);
                Circulo(new Rect(p.x - tam / 2f, p.y - tam * 0.42f,
                                 tam, tam * 0.84f),
                        new Color(0.62f, 0.44f, 0.20f));
                float dentro = tam * 0.74f;
                Circulo(new Rect(p.x - dentro / 2f, p.y - dentro * 0.42f,
                                 dentro, dentro * 0.84f),
                        CorCasaMapaAlto(casa.TipoEnum));
            }

            // Rotulos das regioes com chefe/chave
            string[] chefes =
            {
                "Sua casa", "Senhor das Brasas", "Faraó das Dunas",
                "Kraken Capitão", "Guardião Silvestre", "Cavaleiro Glacial",
                "Soberano das Sombras"
            };
            for (int regiao = 0; regiao <= 6; regiao++)
            {
                if (contagemBioma[regiao] == 0) continue;
                Vector2 c = projetar(centrosBioma[regiao].x, centrosBioma[regiao].y);
                float w = 300f * escalaUI;
                Rect rotulo = new Rect(c.x - w / 2f, c.y - 58f * escalaUI,
                                       w, 54f * escalaUI);
                if (!vista.Contains(rotulo.center)) continue;
                Painel(rotulo, true);
                string detalhe = regiao == 0 ? chefes[0]
                    : regiao == 6
                        ? chefes[6] + (save.portaoAberto
                            ? " · Portão aberto"
                            : " · Portão " + save.TotalChaves + "/5")
                        : chefes[regiao] + (save.TemChave(regiao - 1)
                            ? " · chave OK"
                            : " · falta a chave");
                GUI.Label(new Rect(rotulo.x, rotulo.y + 2f * escalaUI,
                                   w, 26f * escalaUI),
                          regiao == 0 ? "VILAREJO INICIAL"
                              : Catalogo.NomesRegiao[regiao].ToUpper(),
                          estiloTextoCentro);
                GUI.Label(new Rect(rotulo.x, rotulo.y + 28f * escalaUI,
                                   w, 22f * escalaUI),
                          detalhe, estiloPequenoCentro);
                if (regiao >= 1 && regiao <= 5)
                    Circulo(new Rect(rotulo.xMax - 34f * escalaUI,
                                     rotulo.y + 8f * escalaUI,
                                     24f * escalaUI, 24f * escalaUI),
                            save.TemChave(regiao - 1)
                                ? Catalogo.CoresChave[regiao - 1]
                                : new Color(0.25f, 0.27f, 0.33f));
            }

            // Marcador do heroi (estrela pulsante + retrato pequeno)
            CasaDados casaHeroi = mapa.Casa(save.casaAtual);
            Vector2 ph = projetar(casaHeroi.x, casaHeroi.z);
            float pulso = (30f + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 10f) * escalaUI;
            Circulo(new Rect(ph.x - pulso / 2f, ph.y - pulso / 2f, pulso, pulso),
                    new Color(1f, 0.85f, 0.30f, 0.55f));
            DesenharRetrato(new Rect(ph.x - 26f * escalaUI, ph.y - 52f * escalaUI,
                                     52f * escalaUI, 52f * escalaUI));
            GUI.Label(new Rect(ph.x - 110f * escalaUI, ph.y + 8f * escalaUI,
                               220f * escalaUI, 26f * escalaUI),
                      "★ VOCÊ ESTÁ AQUI ★", estiloPequenoCentro);

            GUI.Label(new Rect(area.x, area.yMax - 54f * escalaUI, area.width, 40f * escalaUI),
                      "Chaves: " + save.TotalChaves + "/5   •   " + TextoObjetivo() +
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
