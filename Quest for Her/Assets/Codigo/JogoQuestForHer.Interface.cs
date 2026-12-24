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
        bool Botao(Rect rect, string texto, bool grande = false)
        {
            int indice = totalBotoesFrame++;
            botoesHabilitadosFrame.Add(GUI.enabled);
            bool focado = GUI.enabled && indice == focoIndice;
            if (focado)
            {
                Rect brilho = new Rect(rect.x - 4f * escalaUI, rect.y - 4f * escalaUI,
                                       rect.width + 8f * escalaUI, rect.height + 8f * escalaUI);
                GUI.DrawTexture(brilho, TexCor(new Color(1f, 0.82f, 0.30f, 0.95f)));
            }
            Color fundoAnterior = GUI.backgroundColor;
            if (focado) GUI.backgroundColor = new Color(1.25f, 1.12f, 0.75f);
            bool clicou = GUI.Button(rect, texto, grande ? estiloBotaoGrande : estiloBotao);
            GUI.backgroundColor = fundoAnterior;
            if (focado && confirmarPendente &&
                Event.current.type == EventType.Repaint)
            {
                confirmarPendente = false;
                clicou = true;
            }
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
                DesenharHud();
                DesenharDialogo();
                return;
            }
            if (mensagemAberta || promptAberto)
            {
                if (tela == Tela.Mapa || tela == Tela.Vilarejo ||
                    tela == Tela.VilarejoInterno || tela == Tela.Batalha)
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
                case Tela.VilarejoInterno: DesenharVilarejoInterno(); break;
                case Tela.Batalha: DesenharBatalha(); break;
                case Tela.Vitoria: DesenharVitoria(); break;
            }
        }

        void DesenharHud()
        {
            // Barra de status no topo, no espirito da foto de inspiracao:
            // heroi/nivel, ataque/defesa, HP/MP, ouro/banco, chaves e
            // semana/dia. Larguras proporcionais p/ nao cortar na TV.
            float alt = 88f * escalaUI;
            Painel(new Rect(0f, 0f, Screen.width, alt), true);
            float x = 14f * escalaUI;
            GUI.Label(new Rect(x, 6f * escalaUI, 180f * escalaUI, 30f * escalaUI),
                      NomeHeroi() + "  Nível " + save.nivel, estiloTexto);
            GUI.Label(new Rect(x, 38f * escalaUI, 180f * escalaUI, 26f * escalaUI),
                      "XP " + save.xp + "/" + Regras.XpParaProximoNivel(save) +
                      (save.envenenado ? "  ENVENENADO" : ""), estiloPequeno);
            x += 188f * escalaUI;
            GUI.Label(new Rect(x, 6f * escalaUI, 170f * escalaUI, 30f * escalaUI),
                      "Ataque " + Regras.Ataque(save), estiloTexto);
            GUI.Label(new Rect(x, 38f * escalaUI, 170f * escalaUI, 26f * escalaUI),
                      "Defesa " + Regras.Defesa(save) +
                      "   Magia " + Regras.Magia(save), estiloPequeno);
            x += 178f * escalaUI;
            Barra(new Rect(x, 10f * escalaUI, 215f * escalaUI, 24f * escalaUI),
                  (float)save.hp / Regras.HpMax(save), new Color(0.30f, 0.80f, 0.35f),
                  "HP " + save.hp + "/" + Regras.HpMax(save));
            Barra(new Rect(x, 42f * escalaUI, 215f * escalaUI, 24f * escalaUI),
                  (float)save.mp / Regras.MpMax(save), new Color(0.30f, 0.55f, 0.95f),
                  "MP " + save.mp + "/" + Regras.MpMax(save));
            x += 230f * escalaUI;
            GUI.Label(new Rect(x, 6f * escalaUI, 180f * escalaUI, 30f * escalaUI),
                      "Ouro: " + save.ouro, estiloTexto);
            GUI.Label(new Rect(x, 38f * escalaUI, 180f * escalaUI, 26f * escalaUI),
                      "Banco: " + save.banco, estiloPequeno);
            x += 188f * escalaUI;
            // Uma letra por chave: Fogo, Areia, Tempestade, Floresta (L), Gelo.
            string[] letras = { "F", "A", "T", "L", "G" };
            for (int i = 0; i < 5; i++)
            {
                Rect r = new Rect(x + i * 40f * escalaUI, 14f * escalaUI,
                                  34f * escalaUI, 38f * escalaUI);
                Color cor = save.chaves[i]
                    ? Catalogo.CoresChave[i]
                    : new Color(0.22f, 0.24f, 0.30f, 0.95f);
                GUI.DrawTexture(r, TexCor(cor));
                GUI.Label(r, letras[i], estiloTextoCentro);
            }
            GUI.Label(new Rect(x, 56f * escalaUI, 200f * escalaUI, 24f * escalaUI),
                      "Chaves " + save.TotalChaves + "/5", estiloPequeno);
            float larguraSemana = 230f * escalaUI;
            Rect semana = new Rect(Screen.width - larguraSemana - 14f * escalaUI,
                                   12f * escalaUI, larguraSemana, 64f * escalaUI);
            if (semana.x > x + 210f * escalaUI)
            {
                Painel(semana, true);
                GUI.Label(semana, TextoSemanaDia(), estiloSubtitulo);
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
                "confirma, B/Esc volta. Start (Tab ou M) abre o mapa-múndi. " +
                "Rodinha do mouse aproxima/afasta a câmera.\n\n" +
                "CASAS: vermelha batalha (a maioria), baú com roletinha de prêmios, " +
                "estrela evento/sorte, bandeira azul loja ambulante, verde entrada " +
                "do vilarejo, laranja arena opcional, chefe, portão.\n\n" +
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
            Rect infoRect = new Rect(14f * escalaUI, 96f * escalaUI,
                                     Mathf.Min(760f * escalaUI, Screen.width * 0.72f),
                                     58f * escalaUI);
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
                float tw = Mathf.Min(980f * escalaUI, Screen.width * 0.92f);
                Rect toastRect = new Rect((Screen.width - tw) / 2f,
                                          162f * escalaUI, tw, 60f * escalaUI);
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
                    float menuY = 166f * escalaUI;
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
                        AbrirBolsa();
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
                        rotuloContextual = "LOJA AMBULANTE";
                    else if (tipo == TipoCasa.Arena)
                        rotuloContextual = "DESAFIAR A ARENA";
                    else if (tipo == TipoCasa.Subchefe && !save.chaves[casa.regiao - 1])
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
                    GUI.Label(new Rect(Screen.width / 2f - 360f * escalaUI,
                                       Screen.height - 34f * escalaUI,
                                       720f * escalaUI, 30f * escalaUI),
                              "Mover gira a roleta   •   Start: mapa-múndi   •   B/Esc: pausa",
                              estiloPequenoCentro);
                    break;
                }
                case EstadoMapa.Girando:
                {
                    Rect r = new Rect(Screen.width / 2f - 210f * escalaUI,
                                      Screen.height - 210f * escalaUI,
                                      420f * escalaUI, 62f * escalaUI);
                    Painel(r, true);
                    GUI.Label(r, "Girando a roleta...", estiloSubtitulo);
                    break;
                }
                case EstadoMapa.Movendo:
                case EstadoMapa.EscolhendoCaminho:
                {
                    Rect r = new Rect(Screen.width / 2f - 330f * escalaUI,
                                      Screen.height - 252f * escalaUI,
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
                    descricao = "Casa segura, com mercador ambulante por perto.";
                    break;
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
                "\n\nExaminar não gasta o turno: escolha MOVER quando " +
                "quiser girar a roleta.");
        }

        void MostrarDadosHeroi()
        {
            string chaves = "";
            for (int i = 0; i < 5; i++)
                chaves += (save.chaves[i] ? "[X] " : "[ ] ") +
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
                "Equipamentos: " + Catalogo.NomesEquipamento[0, save.armaNivel] +
                ", " + Catalogo.NomesEquipamento[1, save.escudoNivel] +
                ", " + Catalogo.NomesEquipamento[2, save.cajadoNivel] +
                ", " + Catalogo.NomesEquipamento[3, save.armaduraNivel] + "\n\n" +
                "Chaves (" + save.TotalChaves + "/5):\n" + chaves +
                "\n" + TextoSemanaDia() + "   ·   " + TextoObjetivo());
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
                voltarDeComoJogar = tela;
                tela = Tela.ComoJogar;
            }
            if (Botao(new Rect(painel.x + 32f * escalaUI, by + (bh + 14f * escalaUI) * 2f, bw, bh),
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
                float tw = Mathf.Min(980f * escalaUI, Screen.width * 0.92f);
                Rect toastRect = new Rect((Screen.width - tw) / 2f,
                                          92f * escalaUI, tw, 60f * escalaUI);
                Painel(toastRect, true);
                GUI.Label(toastRect, toast, estiloTextoCentro);
            }
            if (pontoProximo != null)
            {
                float largura = 560f * escalaUI;
                Rect r = new Rect(Screen.width / 2f - largura / 2f,
                                  Screen.height - 128f * escalaUI,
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
            string fala = dialogoIndice < dialogoFalas.Count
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
                          : "Caiu em: " + BauRotulos[bauResultado] + "!",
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

        // ---------------- Mapa-mundi (Start) ----------------
        void DesenharMapaMundi()
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
                            TexCor(new Color(0.10f, 0.16f, 0.28f, 0.97f)));
            float margem = 26f * escalaUI;
            Rect area = new Rect(margem, margem, Screen.width - margem * 2f,
                                 Screen.height - margem * 2f);
            Painel(area);
            GUI.Label(new Rect(area.x, area.y + 10f * escalaUI, area.width, 54f * escalaUI),
                      "MAPA-MÚNDI", estiloTitulo);

            string[] chefes =
            {
                "", "Senhor das Brasas", "Faraó das Dunas", "Kraken Capitão",
                "Guardião Silvestre", "Cavaleiro Glacial", "Soberano das Sombras"
            };
            // Posicoes normalizadas (x, y) de cada regiao na tela
            float[,] posicoes =
            {
                { 0.50f, 0.55f }, // vilarejo
                { 0.17f, 0.74f }, // vulcao
                { 0.17f, 0.34f }, // deserto
                { 0.50f, 0.86f }, // ilhas
                { 0.83f, 0.74f }, // floresta
                { 0.83f, 0.34f }, // gelo
                { 0.50f, 0.20f }  // sombras
            };
            int regiaoAtual = tela == Tela.VilarejoInterno
                ? 0
                : mapa.Casa(save.casaAtual).regiao;
            float blocoW = area.width * 0.27f;
            float blocoH = area.height * 0.165f;
            for (int regiao = 0; regiao <= 6; regiao++)
            {
                Rect bloco = new Rect(
                    area.x + posicoes[regiao, 0] * area.width - blocoW / 2f,
                    area.y + posicoes[regiao, 1] * area.height - blocoH / 2f,
                    blocoW, blocoH);
                bool aqui = regiao == regiaoAtual;
                if (aqui)
                {
                    float pulso = 5f + Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 5f;
                    Rect brilho = new Rect(bloco.x - pulso, bloco.y - pulso,
                                           bloco.width + pulso * 2f,
                                           bloco.height + pulso * 2f);
                    GUI.DrawTexture(brilho, TexCor(new Color(1f, 0.85f, 0.30f, 1f)));
                }
                Color cor = regiao == 0
                    ? new Color(0.52f, 0.84f, 0.40f)
                    : Catalogo.CoresRegiao[regiao];
                GUI.DrawTexture(bloco, TexCor(cor));
                string titulo = regiao == 0
                    ? "VILAREJO INICIAL"
                    : regiao + ". " + Catalogo.NomesRegiao[regiao].ToUpper();
                string detalhe;
                if (regiao == 0)
                    detalhe = "Sua casa e base da jornada";
                else if (regiao == 6)
                    detalhe = chefes[6] + "\n" + (save.portaoAberto
                        ? "Portão aberto!"
                        : "Portão das 5 Chaves: " + save.TotalChaves + "/5");
                else
                    detalhe = chefes[regiao] + "\n" + (save.chaves[regiao - 1]
                        ? Catalogo.NomesChave[regiao - 1] + ": conquistada!"
                        : Catalogo.NomesChave[regiao - 1] + ": falta");
                GUI.Label(new Rect(bloco.x + 8f, bloco.y + 6f, bloco.width - 16f, 34f * escalaUI),
                          titulo, estiloTextoCentro);
                GUI.Label(new Rect(bloco.x + 8f, bloco.y + 42f * escalaUI,
                                   bloco.width - 16f, bloco.height - 48f * escalaUI),
                          detalhe, estiloPequenoCentro);
                if (regiao >= 1 && regiao <= 5)
                {
                    Rect chave = new Rect(bloco.xMax - 40f * escalaUI,
                                          bloco.y + 8f * escalaUI,
                                          30f * escalaUI, 30f * escalaUI);
                    GUI.DrawTexture(chave, TexCor(save.chaves[regiao - 1]
                        ? Catalogo.CoresChave[regiao - 1]
                        : new Color(0.25f, 0.25f, 0.30f, 0.9f)));
                }
                if (aqui)
                    GUI.Label(new Rect(bloco.x, bloco.yMax + 2f, bloco.width, 30f * escalaUI),
                              "★ VOCÊ ESTÁ AQUI ★", estiloPequenoCentro);
            }

            GUI.Label(new Rect(area.x, area.yMax - 48f * escalaUI, area.width, 36f * escalaUI),
                      "Chaves: " + save.TotalChaves + "/5   •   " + TextoObjetivo() +
                      "   •   Start/B/Esc fecha", estiloPequenoCentro);
        }
    }
}
