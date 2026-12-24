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
            escalaUI = Mathf.Clamp(Screen.height / 900f, 0.72f, 1.30f);
            if (estiloPainel == null)
            {
                estiloPainel = new GUIStyle(GUI.skin.box);
                estiloPainel.normal.background = TexCor(new Color(0.13f, 0.16f, 0.24f, 0.92f));
                estiloPainel.border = new RectOffset(2, 2, 2, 2);

                estiloPainelEscuro = new GUIStyle(GUI.skin.box);
                estiloPainelEscuro.normal.background = TexCor(new Color(0.05f, 0.06f, 0.10f, 0.88f));
                estiloPainelEscuro.border = new RectOffset(2, 2, 2, 2);

                estiloTitulo = new GUIStyle(GUI.skin.label);
                estiloTitulo.alignment = TextAnchor.MiddleCenter;
                estiloTitulo.fontStyle = FontStyle.Bold;
                estiloTitulo.normal.textColor = new Color(1f, 0.88f, 0.55f);
                estiloTitulo.wordWrap = true;

                estiloSubtitulo = new GUIStyle(GUI.skin.label);
                estiloSubtitulo.alignment = TextAnchor.MiddleCenter;
                estiloSubtitulo.fontStyle = FontStyle.Bold;
                estiloSubtitulo.normal.textColor = Color.white;
                estiloSubtitulo.wordWrap = true;

                estiloTexto = new GUIStyle(GUI.skin.label);
                estiloTexto.normal.textColor = Color.white;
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
                estiloBotao.normal.background = TexCor(new Color(0.20f, 0.34f, 0.55f, 0.96f));
                estiloBotao.hover.background = TexCor(new Color(0.28f, 0.46f, 0.72f, 0.98f));
                estiloBotao.active.background = TexCor(new Color(0.16f, 0.28f, 0.46f, 0.98f));
                estiloBotao.normal.textColor = Color.white;
                estiloBotao.hover.textColor = Color.white;
                estiloBotao.active.textColor = Color.white;

                estiloBotaoGrande = new GUIStyle(estiloBotao);
                estiloBotaoGrande.normal.background = TexCor(new Color(0.72f, 0.45f, 0.14f, 0.97f));
                estiloBotaoGrande.hover.background = TexCor(new Color(0.88f, 0.56f, 0.18f, 0.99f));
                estiloBotaoGrande.active.background = TexCor(new Color(0.60f, 0.37f, 0.12f, 0.99f));
            }
            estiloTitulo.fontSize = Mathf.RoundToInt(52f * escalaUI);
            estiloSubtitulo.fontSize = Mathf.RoundToInt(26f * escalaUI);
            estiloTexto.fontSize = Mathf.RoundToInt(19f * escalaUI);
            estiloTextoCentro.fontSize = estiloTexto.fontSize;
            estiloPequeno.fontSize = Mathf.RoundToInt(15f * escalaUI);
            estiloPequenoCentro.fontSize = estiloPequeno.fontSize;
            estiloBotao.fontSize = Mathf.RoundToInt(18f * escalaUI);
            estiloBotaoGrande.fontSize = Mathf.RoundToInt(24f * escalaUI);
        }

        bool Botao(Rect rect, string texto, bool grande = false)
        {
            bool clicou = GUI.Button(rect, texto, grande ? estiloBotaoGrande : estiloBotao);
            if (clicou) sons.Tocar("clique");
            return clicou;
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

            if (mensagemAberta || promptAberto)
            {
                if (tela == Tela.Mapa || tela == Tela.Vilarejo || tela == Tela.Batalha)
                    DesenharHud();
                DesenharOverlays();
                return;
            }

            switch (tela)
            {
                case Tela.Titulo: DesenharTitulo(); break;
                case Tela.EscolhaHeroi: DesenharEscolhaHeroi(); break;
                case Tela.ComoJogar: DesenharComoJogar(); break;
                case Tela.Mapa: DesenharMapa(); break;
                case Tela.Vilarejo: DesenharVilarejo(); break;
                case Tela.Batalha: DesenharBatalha(); break;
                case Tela.Vitoria: DesenharVitoria(); break;
            }
        }

        void DesenharHud()
        {
            float alt = 62f * escalaUI;
            Painel(new Rect(0f, 0f, Screen.width, alt), true);
            float x = 14f * escalaUI;
            GUI.Label(new Rect(x, 4f * escalaUI, 190f * escalaUI, 30f * escalaUI),
                      NomeHeroi() + "  Nível " + save.nivel, estiloTexto);
            GUI.Label(new Rect(x, 32f * escalaUI, 190f * escalaUI, 24f * escalaUI),
                      "XP " + save.xp + "/" + Regras.XpParaProximoNivel(save) +
                      (save.envenenado ? "   ENVENENADO" : ""), estiloPequeno);
            x += 200f * escalaUI;
            Barra(new Rect(x, 8f * escalaUI, 220f * escalaUI, 22f * escalaUI),
                  (float)save.hp / Regras.HpMax(save), new Color(0.30f, 0.80f, 0.35f),
                  "HP " + save.hp + "/" + Regras.HpMax(save));
            Barra(new Rect(x, 34f * escalaUI, 220f * escalaUI, 22f * escalaUI),
                  (float)save.mp / Regras.MpMax(save), new Color(0.30f, 0.55f, 0.95f),
                  "MP " + save.mp + "/" + Regras.MpMax(save));
            x += 235f * escalaUI;
            GUI.Label(new Rect(x, 6f * escalaUI, 210f * escalaUI, 26f * escalaUI),
                      "Ouro: " + save.ouro, estiloTexto);
            GUI.Label(new Rect(x, 32f * escalaUI, 210f * escalaUI, 24f * escalaUI),
                      "Banco: " + save.banco, estiloPequeno);
            x += 205f * escalaUI;
            string[] letras = { "F", "A", "T", "N", "G" };
            for (int i = 0; i < 5; i++)
            {
                Rect r = new Rect(x + i * 40f * escalaUI, 12f * escalaUI,
                                  34f * escalaUI, 38f * escalaUI);
                Color cor = save.chaves[i]
                    ? Catalogo.CoresChave[i]
                    : new Color(0.22f, 0.24f, 0.30f, 0.95f);
                GUI.DrawTexture(r, TexCor(cor));
                GUI.Label(r, letras[i], estiloTextoCentro);
            }
            float larguraObjetivo = Screen.width - (x + 215f * escalaUI);
            if (larguraObjetivo > 180f)
            {
                GUI.Label(new Rect(x + 215f * escalaUI, 8f * escalaUI,
                                   larguraObjetivo - 12f, alt - 12f * escalaUI),
                          TextoObjetivo(), estiloPequeno);
            }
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
                      "O Chefe das Sombras raptou sua filha. Colete as 5 chaves, " +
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
                      "Um dos pais fica protegendo o vilarejo. O outro enfrenta o mundo. " +
                      "(valores provisórios)", estiloPequenoCentro);

            float cardW = (largura - 90f * escalaUI) / 2f;
            float cardY = painel.y + 122f * escalaUI;
            float cardH = altura - 230f * escalaUI;
            DesenharCardHeroi(new Rect(painel.x + 30f * escalaUI, cardY, cardW, cardH), 0,
                "O PAI",
                "Cavaleiro de espada e escudo.\nMais HP e ataque físico.\n\n" +
                "HP 120    MP 30\nAtaque 14    Defesa 9\nMagia 10");
            DesenharCardHeroi(new Rect(painel.x + 60f * escalaUI + cardW, cardY, cardW, cardH), 1,
                "A MÃE",
                "Maga de cajado e coragem.\nMais MP e magia.\n\n" +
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
                "OBJETIVO: colete as 5 chaves derrotando os subchefes do Vulcão, Deserto, " +
                "Ilhas da Tempestade, Floresta Anciã e Reino de Gelo. Com as 5, abra o " +
                "Portão das 5 Chaves ao norte e derrote o Chefe das Sombras para resgatar sua filha.\n\n" +
                "ROLETA: gire a roleta (botão, Espaço/Enter ou botão A do controle) e ande " +
                "casa a casa. Nas bifurcações, escolha o caminho com o mouse, setas/WASD + Enter " +
                "ou teclas 1-9. Rodinha do mouse aproxima/afasta a câmera.\n\n" +
                "CASAS: X batalha, ? evento/sorte, $ baú, L loja ambulante, V entrada do " +
                "vilarejo, A arena opcional, C chefe, P portão.\n\n" +
                "VILAREJO: loja de itens, ferreiro (arma/escudo/cajado/armadura), hospedaria, " +
                "taverna (missões e dicas) e banco. Guarde ouro no banco: ao ser derrotado, " +
                "você perde parte do ouro carregado, mas o do banco fica.\n\n" +
                "BATALHA: atacar, magia (custa MP), defender, item ou fugir. De subchefe, " +
                "arena e chefe final não dá para fugir. Cada monstro tem uma fraqueza " +
                "(físico ou magia): a taverna conta os segredos.\n\n" +
                "ARENAS: desafio opcional em cada região, com recompensa única. Perder " +
                "manda você de volta ao vilarejo.";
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
            GUI.Label(new Rect(14f * escalaUI, 70f * escalaUI, 520f * escalaUI, 30f * escalaUI),
                      Catalogo.NomesRegiao[casa.regiao] +
                      (string.IsNullOrEmpty(casa.rotulo) ? "" : " - " + casa.rotulo) +
                      "   (turno " + save.turnos + ")", estiloPequeno);

            if (menuPausa)
            {
                DesenharMenuPausa();
                return;
            }

            float baseY = Screen.height - 118f * escalaUI;
            if (toastTimer > 0f && !string.IsNullOrEmpty(toast))
            {
                float tw = Mathf.Min(900f * escalaUI, Screen.width * 0.92f);
                Rect toastRect = new Rect((Screen.width - tw) / 2f, baseY - 66f * escalaUI,
                                          tw, 56f * escalaUI);
                Painel(toastRect, true);
                GUI.Label(toastRect, toast, estiloTextoCentro);
            }

            switch (estadoMapa)
            {
                case EstadoMapa.AguardandoRoleta:
                {
                    float bw = 340f * escalaUI;
                    float bh = 72f * escalaUI;
                    if (Botao(new Rect(Screen.width / 2f - bw / 2f, baseY, bw, bh),
                              "GIRAR A ROLETA\n(Espaço)", true))
                        GirarRoleta();
                    if (Botao(new Rect(18f * escalaUI, baseY, 190f * escalaUI, bh),
                              "BOLSA / STATUS"))
                        AbrirBolsa();
                    TipoCasa tipo = casa.TipoEnum;
                    if (tipo == TipoCasa.EntradaVilarejo || tipo == TipoCasa.Vilarejo)
                    {
                        if (Botao(new Rect(Screen.width - 310f * escalaUI, baseY,
                                           292f * escalaUI, bh), "ENTRAR NO VILAREJO", true))
                            AbrirVilarejo();
                    }
                    else if (tipo == TipoCasa.Neutra)
                    {
                        if (Botao(new Rect(Screen.width - 310f * escalaUI, baseY,
                                           292f * escalaUI, bh), "LOJA AMBULANTE"))
                            AbrirLojaAmbulante();
                    }
                    else if (tipo == TipoCasa.Arena ||
                             (tipo == TipoCasa.Subchefe && !save.chaves[casa.regiao - 1]) ||
                             (tipo == TipoCasa.ChefeFinal && !save.chefeFinalDerrotado))
                    {
                        string rotuloDesafio = tipo == TipoCasa.Arena
                            ? "DESAFIAR A ARENA"
                            : tipo == TipoCasa.Subchefe
                                ? "DESAFIAR O SUBCHEFE"
                                : "ENFRENTAR O CHEFE FINAL";
                        if (Botao(new Rect(Screen.width - 310f * escalaUI, baseY,
                                           292f * escalaUI, bh), rotuloDesafio, true))
                            ResolverCasaAtual();
                    }
                    break;
                }
                case EstadoMapa.Girando:
                case EstadoMapa.Movendo:
                {
                    float bw = 360f * escalaUI;
                    Rect r = new Rect(Screen.width / 2f - bw / 2f, baseY, bw, 72f * escalaUI);
                    Painel(r, true);
                    string texto = estadoMapa == EstadoMapa.Girando
                        ? "ROLETA: " + roletaMostrado
                        : "ROLETA: " + roletaMostrado + "   (faltam " + passosRestantes + ")";
                    GUI.Label(r, texto, estiloSubtitulo);
                    break;
                }
                case EstadoMapa.EscolhendoCaminho:
                {
                    float largura = Mathf.Min(1060f * escalaUI, Screen.width * 0.97f);
                    float altura = 132f * escalaUI;
                    Rect painel = new Rect((Screen.width - largura) / 2f,
                                           Screen.height - altura - 12f * escalaUI,
                                           largura, altura);
                    Painel(painel);
                    GUI.Label(new Rect(painel.x + 16f * escalaUI, painel.y + 6f * escalaUI,
                                       largura - 32f * escalaUI, 30f * escalaUI),
                              "Escolha o caminho (faltam " + passosRestantes +
                              " casas) - mouse, setas/WASD + Enter ou teclas 1-" +
                              opcoesCaminho.Count, estiloPequenoCentro);
                    int n = Mathf.Max(1, opcoesCaminho.Count);
                    float bw = (largura - 32f * escalaUI - (n - 1) * 10f * escalaUI) / n;
                    for (int i = 0; i < opcoesCaminho.Count; i++)
                    {
                        Rect r = new Rect(painel.x + 16f * escalaUI + i * (bw + 10f * escalaUI),
                                          painel.y + 42f * escalaUI, bw, 76f * escalaUI);
                        GUI.backgroundColor = i == opcaoSelecionada
                            ? new Color(1.35f, 1.15f, 0.55f)
                            : Color.white;
                        CasaDados destino = mapa.Casa(opcoesCaminho[i]);
                        string rotulo = (i + 1) + ". " + DirecaoTexto(destino) + "\n" +
                                        RotuloDestino(destino);
                        if (Botao(r, rotulo))
                            EscolherCaminho(i);
                        GUI.backgroundColor = Color.white;
                    }
                    break;
                }
                case EstadoMapa.PerguntandoVilarejo:
                {
                    float largura = Mathf.Min(760f * escalaUI, Screen.width * 0.95f);
                    float altura = 132f * escalaUI;
                    Rect painel = new Rect((Screen.width - largura) / 2f,
                                           Screen.height - altura - 12f * escalaUI,
                                           largura, altura);
                    Painel(painel);
                    GUI.Label(new Rect(painel.x + 16f * escalaUI, painel.y + 8f * escalaUI,
                                       largura - 32f * escalaUI, 34f * escalaUI),
                              "Você passou por uma entrada do Vilarejo Inicial " +
                              "(faltam " + passosRestantes + " casas).", estiloTextoCentro);
                    float bw = (largura - 48f * escalaUI) / 2f;
                    if (Botao(new Rect(painel.x + 16f * escalaUI, painel.y + 52f * escalaUI,
                                       bw, 62f * escalaUI), "ENTRAR NO VILAREJO", true))
                        decisaoVilarejo = 1;
                    if (Botao(new Rect(painel.x + 32f * escalaUI + bw, painel.y + 52f * escalaUI,
                                       bw, 62f * escalaUI), "CONTINUAR ANDANDO"))
                        decisaoVilarejo = 0;
                    break;
                }
            }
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
                case TipoCasa.Neutra: tipo = "Loja ambulante"; break;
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
            float altura = 430f * escalaUI;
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
                voltarDeComoJogar = Tela.Mapa;
                tela = Tela.ComoJogar;
            }
            if (Botao(new Rect(painel.x + 32f * escalaUI, by + (bh + 14f * escalaUI) * 2f, bw, bh),
                      "SALVAR E VOLTAR AO TÍTULO"))
            {
                Salvar();
                menuPausa = false;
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
                      "O Chefe das Sombras caiu. Você abraça sua filha no topo da " +
                      "fortaleza enquanto o sol nasce sobre o Reino das Sombras.\n\n" +
                      "A jornada por ela chegou ao fim. A família está reunida de novo.",
                      estiloTextoCentro);
            GUI.Label(new Rect(painel.x + 40f * escalaUI, painel.y + 262f * escalaUI,
                               largura - 80f * escalaUI, 90f * escalaUI),
                      "Nível " + save.nivel + "   -   Turnos: " + save.turnos +
                      "   -   Vitórias: " + save.vitorias + "   -   Derrotas: " + save.derrotas +
                      "\nOuro carregado: " + save.ouro + "   -   No banco: " + save.banco,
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
                {
                    promptAberto = false;
                    System.Action acao = aoPromptSim;
                    aoPromptSim = null;
                    aoPromptNao = null;
                    if (acao != null) acao();
                }
                if (Botao(new Rect(painel.x + 64f * escalaUI + bw, painel.y + altura - 92f * escalaUI,
                                   bw, 60f * escalaUI), "AGORA NÃO"))
                {
                    promptAberto = false;
                    System.Action acao = aoPromptNao;
                    aoPromptSim = null;
                    aoPromptNao = null;
                    if (acao != null) acao();
                }
            }
            else
            {
                if (Botao(new Rect(painel.x + largura / 2f - 140f * escalaUI,
                                   painel.y + altura - 92f * escalaUI,
                                   280f * escalaUI, 60f * escalaUI), "OK", true))
                {
                    mensagemAberta = false;
                    System.Action acao = aoFecharMensagem;
                    aoFecharMensagem = null;
                    if (acao != null) acao();
                }
            }
        }
    }
}
