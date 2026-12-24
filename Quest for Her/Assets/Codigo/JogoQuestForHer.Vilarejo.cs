using UnityEngine;

namespace QuestForHer
{
    // Vilarejo Inicial: no Lote 2 ele tem area interna jogavel
    // (area interna do MapaQuest); aqui ficam os paineis de
    // servico (mercado, ferreiro, hospedaria, taverna, banco,
    // bolsa/status), abertos de dentro do vilarejo, da bolsa no mapa
    // ou da loja ambulante das casas neutras.
    public partial class JogoQuestForHer
    {
        // 0 menu, 1 loja, 2 ferreiro, 3 hospedaria, 4 taverna, 5 banco,
        // 6 bolsa, 7 viajante da casa neutra (Lote 4)
        int subTelaVilarejo;
        bool lojaAmbulante;
        bool apenasBolsa;
        // Bolsa (Lote 3): 0 itens, 1 equipamentos, 2 status/chaves
        int abaBolsa = 1;
        int slotBolsa;
        int equipSelecionado = -1;
        string mensagemVilarejo = "";
        int dicaIndice;

        // Entrar no vilarejo = andar la dentro (area interna 3D).
        void AbrirVilarejo()
        {
            EntrarVilarejoInterno();
        }

        void AbrirServicoVilarejo(int subTela)
        {
            tela = Tela.Vilarejo;
            subTelaVilarejo = subTela;
            lojaAmbulante = false;
            apenasBolsa = false;
            origemVilarejo = 1;
            mensagemVilarejo = "";
        }

        // Casa neutra: quem esta la e um viajante nomeado (Lote 4),
        // com fala e ofertas proprias.
        void AbrirLojaAmbulante()
        {
            CasaDados casa = mapa.Casa(save.casaAtual);
            viajanteAtual = IndiceViajanteDaCasa(casa);
            regiaoViajante = casa.regiao;
            if (viajanteObj == null) MostrarViajanteVisual(casa);
            tela = Tela.Vilarejo;
            subTelaVilarejo = 7;
            lojaAmbulante = true;
            apenasBolsa = false;
            origemVilarejo = 3;
            mensagemVilarejo = Catalogo.Viajantes[viajanteAtual].fala;
            sons.Tocar("viajante");
        }

        // origem: 2 = mapa, 4 = vilarejo interno. aba: 0 itens,
        // 1 equipamentos, 2 status.
        void AbrirBolsa(int origem = 2, int aba = 1)
        {
            tela = Tela.Vilarejo;
            subTelaVilarejo = 6;
            lojaAmbulante = false;
            apenasBolsa = true;
            origemVilarejo = origem;
            abaBolsa = aba;
            mensagemVilarejo = "";
        }

        void FecharVilarejo()
        {
            Salvar();
            sons.Tocar("clique");
            if (origemVilarejo == 5)
            {
                // Bolsa aberta a partir do viajante: volta para ele.
                tela = Tela.Vilarejo;
                subTelaVilarejo = 7;
                lojaAmbulante = true;
                apenasBolsa = false;
                origemVilarejo = 3;
            }
            else if (origemVilarejo == 1 || origemVilarejo == 4)
            {
                // Volta a andar dentro do vilarejo
                tela = Tela.VilarejoInterno;
            }
            else
            {
                tela = Tela.Mapa;
                estadoMapa = EstadoMapa.AguardandoRoleta;
            }
        }

        // Telas do vilarejo/Bolsa no padrao do kit do HUD
        // (Lote 8): PainelMadeira por fora, rebaixo escuro com
        // filete dourado nas linhas, botoes BotaoAcao medidos e
        // faixa de mensagem/prompt sempre no mesmo lugar (sem a
        // tela pular quando a mensagem aparece). Bolsa aberta do
        // mapa/viajante/vilarejo usa a largura toda, como o
        // servico de dentro: o menu lateral de servicos
        // desabilitados so roubava largura da Bolsa.
        // Navegacao: foco dourado anda com direcao, A confirma,
        // B volta (FecharVilarejo); nada exige clique.
        void DesenharVilarejo()
        {
            DesenharHud();
            float topo = 192f * escalaUI;
            float altura = Screen.height - topo - 14f * escalaUI;
            bool deDentro = origemVilarejo == 1;
            bool doViajante = origemVilarejo == 3;
            Rect conteudo = new Rect(16f * escalaUI, topo,
                                     Screen.width - 32f * escalaUI, altura);
            if (deDentro || apenasBolsa)
            {
                PainelMadeira(conteudo);
                string rotuloVoltar = origemVilarejo == 5
                    ? "VOLTAR AO VIAJANTE  [B]"
                    : origemVilarejo == 2
                        ? "VOLTAR AO MAPA  [B]"
                        : "VOLTAR AO VILAREJO  [B]";
                DesenharConteudoComVoltar(conteudo, rotuloVoltar);
                return;
            }
            if (doViajante)
            {
                PainelMadeira(conteudo);
                Rect areaViajante = new Rect(
                    conteudo.x + 26f * escalaUI,
                    conteudo.y + 18f * escalaUI,
                    conteudo.width - 52f * escalaUI,
                    conteudo.height - 102f * escalaUI);
                DesenharViajante(areaViajante);
                FaixaMensagemVilarejo(new Rect(
                    conteudo.x + 26f * escalaUI,
                    conteudo.yMax - 76f * escalaUI,
                    conteudo.width - 52f * escalaUI, 62f * escalaUI));
                return;
            }

            // Menu de servicos + conteudo lado a lado
            float menuW = Mathf.Min(286f * escalaUI, Screen.width * 0.24f);
            Rect menu = new Rect(16f * escalaUI, topo, menuW, altura);
            conteudo = new Rect(menu.xMax + 14f * escalaUI, topo,
                                Screen.width - menu.xMax - 30f * escalaUI,
                                altura);
            PainelMadeira(menu);
            PainelMadeira(conteudo);
            RotuloUmaLinha(new Rect(menu.x + 18f * escalaUI,
                                    menu.y + 12f * escalaUI,
                                    menu.width - 36f * escalaUI,
                                    40f * escalaUI),
                           lojaAmbulante ? "LOJA AMBULANTE"
                                         : "VILAREJO INICIAL",
                           estiloSubtitulo);
            string[] rotulosMenu = { "Mercado", "Ferreiro", "Hospedaria",
                                     "Taverna", "Banco", "Bolsa / Status" };
            float bh = Mathf.Clamp((menu.height - 152f * escalaUI) / 6f -
                                   9f * escalaUI,
                                   42f * escalaUI, 54f * escalaUI);
            float by = menu.y + 62f * escalaUI;
            for (int i = 0; i < rotulosMenu.Length; i++)
            {
                int destino = i + 1;
                bool permitido = !lojaAmbulante ||
                                 destino == 1 || destino == 6;
                bool selecionado = subTelaVilarejo == destino;
                GUI.enabled = permitido;
                if (Botao(new Rect(menu.x + 16f * escalaUI,
                                   by + i * (bh + 9f * escalaUI),
                                   menu.width - 32f * escalaUI, bh),
                          (selecionado ? "▶ " : "") + rotulosMenu[i],
                          selecionado))
                {
                    subTelaVilarejo = destino;
                    mensagemVilarejo = "";
                }
                GUI.enabled = true;
            }
            if (Botao(new Rect(menu.x + 16f * escalaUI,
                               menu.yMax - bh - 16f * escalaUI,
                               menu.width - 32f * escalaUI, bh),
                      "SAIR DO VILAREJO  [B]", true))
            {
                FecharVilarejo();
                return;
            }

            Rect area = new Rect(conteudo.x + 26f * escalaUI,
                                 conteudo.y + 18f * escalaUI,
                                 conteudo.width - 52f * escalaUI,
                                 conteudo.height - 102f * escalaUI);
            DesenharSubTelaVilarejo(area);
            FaixaMensagemVilarejo(new Rect(
                conteudo.x + 26f * escalaUI,
                conteudo.yMax - 76f * escalaUI,
                conteudo.width - 52f * escalaUI, 62f * escalaUI));
        }

        void DesenharSubTelaVilarejo(Rect area)
        {
            switch (subTelaVilarejo)
            {
                case 1: DesenharLoja(area); break;
                case 2: DesenharFerreiro(area); break;
                case 3: DesenharHospedaria(area); break;
                case 4: DesenharTaverna(area); break;
                case 5: DesenharBanco(area); break;
                case 6: DesenharBolsa(area); break;
                default: DesenharMenuVilarejo(area); break;
            }
        }

        // Servico de dentro / Bolsa: conteudo + faixa de mensagem
        // + voltar, sempre nas mesmas posicoes.
        void DesenharConteudoComVoltar(Rect conteudo, string rotuloVoltar)
        {
            Rect area = new Rect(conteudo.x + 26f * escalaUI,
                                 conteudo.y + 18f * escalaUI,
                                 conteudo.width - 52f * escalaUI,
                                 conteudo.height - 170f * escalaUI);
            DesenharSubTelaVilarejo(area);
            FaixaMensagemVilarejo(new Rect(
                conteudo.x + 26f * escalaUI,
                conteudo.yMax - 144f * escalaUI,
                conteudo.width - 52f * escalaUI, 62f * escalaUI));
            float voltarW = Mathf.Min(430f * escalaUI,
                                      conteudo.width - 52f * escalaUI);
            if (Botao(new Rect(conteudo.x + 26f * escalaUI,
                               conteudo.yMax - 72f * escalaUI,
                               voltarW, 56f * escalaUI),
                      rotuloVoltar, true))
                FecharVilarejo();
        }

        // Faixa fixa: mensagem da acao ou, sem mensagem, o prompt
        // de controle (uma escrita so, medida com quebra).
        void FaixaMensagemVilarejo(Rect faixa)
        {
            Painel(faixa, true);
            bool temMensagem = !string.IsNullOrEmpty(mensagemVilarejo);
            RotuloQuebra(new Rect(faixa.x + 18f * escalaUI,
                                  faixa.y + 6f * escalaUI,
                                  faixa.width - 36f * escalaUI,
                                  faixa.height - 12f * escalaUI),
                         temMensagem
                             ? mensagemVilarejo
                             : "Direção move o foco dourado  ·  " +
                               "A confirma  ·  B volta",
                         temMensagem ? estiloTextoCentro
                                     : estiloPequenoCentro);
        }

        // Titulo da tela de servico: medido a esquerda, filete
        // dourado embaixo e ouro carregado a direita (loja,
        // ferreiro, hospedaria e banco decidem pelo ouro).
        void TituloConteudo(Rect area, string titulo)
        {
            float ouroW = 190f * escalaUI;
            RotuloUmaLinha(new Rect(area.x, area.y,
                                    area.width - ouroW, 40f * escalaUI),
                           titulo, estiloSubtituloEsquerda);
            Circulo(new Rect(area.xMax - ouroW, area.y + 9f * escalaUI,
                             22f * escalaUI, 22f * escalaUI),
                    new Color(0.98f, 0.80f, 0.28f));
            RotuloUmaLinha(new Rect(area.xMax - ouroW + 27f * escalaUI,
                                    area.y + 4f * escalaUI,
                                    ouroW - 27f * escalaUI, 32f * escalaUI),
                           save.ouro + " G", estiloTexto);
            GUI.DrawTexture(new Rect(area.x, area.y + 44f * escalaUI,
                                     area.width, 3f * escalaUI),
                            TexCor(new Color(0.85f, 0.65f, 0.28f, 0.90f)));
        }

        void DesenharMenuVilarejo(Rect area)
        {
            TituloConteudo(area, "O coração da jornada");
            Rect caixa = new Rect(area.x, area.y + 58f * escalaUI,
                                  area.width,
                                  area.height - 58f * escalaUI);
            Painel(caixa, true);
            RotuloQuebra(new Rect(caixa.x + 22f * escalaUI,
                                  caixa.y + 16f * escalaUI,
                                  caixa.width - 44f * escalaUI,
                                  caixa.height - 32f * escalaUI),
                "HP " + save.hp + "/" + Regras.HpMax(save) +
                "    MP " + save.mp + "/" + Regras.MpMax(save) +
                "    Ouro carregado: " + save.ouro +
                "    No banco: " + save.banco + "

" +
                TextoObjetivo() + "
" +
                "Evento da semana: " + TextoEventoSemana() + " - " +
                (EventoAtualDef() != null ? EventoAtualDef().descricao : "") +
                "

" +
                "Mercado: poções, antídoto, elixir e pergaminho de viagem.
" +
                "Ferreiro: compre armas, escudos, roupas e cajados para a Bolsa.
" +
                "Hospedaria: recupere todo o HP e MP por " +
                Regras.PrecoHospedaria + " de ouro.
" +
                "Taverna: missões secundárias e dicas sobre as fraquezas dos monstros.
" +
                "Banco: guarde o ouro para não perdê-lo se for derrotado.
" +
                "Bolsa: itens e equipamentos colecionáveis para equipar.",
                estiloTexto);
        }

        int PrecoItem(int indice)
        {
            indice = Mathf.Clamp(indice, 0, Catalogo.Itens.Length - 1);
            int preco = Catalogo.Itens[indice].preco;
            if (lojaAmbulante)
            {
                // Cada viajante tem seu preco: mercador cobra a
                // estrada, curandeira cobra o justo, bardo um pouco.
                float fator = viajanteAtual == 0 ? 1.25f
                    : viajanteAtual == 3 ? 1.10f : 1.0f;
                preco = Mathf.RoundToInt(preco * fator);
            }
            else if (EventoAtivo(0)) // Feira no Vilarejo: -20%
                preco = Mathf.RoundToInt(preco * 0.80f);
            return Mathf.Max(1, preco);
        }

        int PrecoEquipamento(EquipDef peca)
        {
            int preco = peca.preco;
            if (!lojaAmbulante && EventoAtivo(0))
                preco = Mathf.RoundToInt(preco * 0.80f);
            return Mathf.Max(1, preco);
        }

        int PrecoHospedariaAtual()
        {
            return EventoAtivo(0)
                ? Mathf.RoundToInt(Regras.PrecoHospedaria * 0.80f)
                : Regras.PrecoHospedaria;
        }

        void DesenharLoja(Rect area)
        {
            TituloConteudo(area, lojaAmbulante ? "Mercador ambulante"
                : EventoAtivo(0) ? "Mercado & Loja de Itens (Feira: -20%!)"
                : "Mercado & Loja de Itens");
            int total = lojaAmbulante ? 3 : Catalogo.Itens.Length;
            float y = area.y + 58f * escalaUI;
            // Linhas dividem a altura real: 5 itens sempre cabem
            float linhaH = Mathf.Min(80f * escalaUI,
                (area.height - 62f * escalaUI -
                 (lojaAmbulante ? 32f * escalaUI : 0f)) / total);
            float botaoW = Mathf.Min(238f * escalaUI, area.width * 0.27f);
            for (int i = 0; i < Catalogo.Itens.Length; i++)
            {
                if (lojaAmbulante && i > 2) continue; // ambulante: so o basico
                ItemDef item = Catalogo.Itens[i];
                int preco = PrecoItem(i);
                Rect linha = new Rect(area.x, y, area.width,
                                      linhaH - 8f * escalaUI);
                Painel(linha, true);
                float textoW = linha.width - botaoW - 44f * escalaUI;
                RotuloUmaLinha(new Rect(linha.x + 16f * escalaUI,
                                        linha.y + 5f * escalaUI,
                                        textoW, linha.height * 0.48f),
                               item.nome + "   (você tem " +
                               save.QtdItem(i) + ")", estiloTexto);
                RotuloQuebra(new Rect(linha.x + 16f * escalaUI,
                                      linha.y + linha.height * 0.52f,
                                      textoW, linha.height * 0.44f),
                             item.descricao +
                             (save.ouro < preco
                                 ? "  ·  faltam " + (preco - save.ouro) + " G"
                                 : ""),
                             estiloPequeno);
                GUI.enabled = save.ouro >= preco;
                if (Botao(new Rect(linha.xMax - botaoW - 12f * escalaUI,
                                   linha.y + (linha.height -
                                              48f * escalaUI) / 2f,
                                   botaoW, 48f * escalaUI),
                          "COMPRAR - " + preco + " ouro"))
                {
                    save.ouro -= preco;
                    save.Normalizar();
                    save.itens[i]++;
                    sons.Tocar("moeda");
                    mensagemVilarejo = "Comprou " + item.nome +
                        ". Agora você tem " + save.QtdItem(i) + ".";
                    Salvar();
                }
                GUI.enabled = true;
                y += linhaH;
            }
            if (lojaAmbulante)
                RotuloUmaLinha(new Rect(area.x, y + 2f * escalaUI,
                                        area.width, 28f * escalaUI),
                               "Elixir e Pergaminho de Viagem só no " +
                               "mercado do vilarejo.", estiloPequeno);
        }

        // Ferreiro (Lote 3): vende as proximas pecas colecionaveis de
        // cada slot; a peca comprada vai para a Bolsa e equipa la.
        void DesenharFerreiro(Rect area)
        {
            TituloConteudo(area, EventoAtivo(0)
                ? "Ferreiro (Armaria) - peças para a Bolsa (Feira: -20%!)"
                : "Ferreiro (Armaria) - peças para a Bolsa");
            RotuloUmaLinha(new Rect(area.x, area.y + 52f * escalaUI,
                                    area.width, 26f * escalaUI),
                           "Comprou, vai para a Bolsa: abra com Y/LB " +
                           "ou no canto BOLSA e confirme EQUIPAR.",
                           estiloPequeno);
            float y = area.y + 84f * escalaUI;
            // 8 linhas (2 por slot) dividindo a altura real
            float linhaH = Mathf.Min(64f * escalaUI,
                                     (area.height - 88f * escalaUI) / 8f);
            float botaoW = Mathf.Min(252f * escalaUI, area.width * 0.27f);
            for (int slot = 0; slot < 4; slot++)
            {
                // Proximas duas pecas ainda nao possuidas do slot
                int mostradas = 0;
                for (int tier = 0; tier < 10 && mostradas < 2; tier++)
                {
                    int id = slot * 10 + tier;
                    if (save.equipamentos.Contains(id)) continue;
                    mostradas++;
                    EquipDef peca = Catalogo.EquipPorId(id);
                    Rect linha = new Rect(area.x, y, area.width,
                                          linhaH - 8f * escalaUI);
                    Painel(linha, true);
                    // Aro na cor da raridade, miolo na cor da peca
                    float selo = Mathf.Min(34f * escalaUI,
                                           linha.height - 14f * escalaUI);
                    Circulo(new Rect(linha.x + 12f * escalaUI,
                                     linha.y + (linha.height - selo) / 2f,
                                     selo, selo),
                            Catalogo.CoresRaridade[
                                Catalogo.RaridadeDoTier(tier)]);
                    Circulo(new Rect(linha.x + 12f * escalaUI + selo * 0.18f,
                                     linha.y + (linha.height - selo) / 2f +
                                         selo * 0.18f,
                                     selo * 0.64f, selo * 0.64f), peca.cor);
                    float textoX = linha.x + 58f * escalaUI;
                    float textoW = linha.xMax - botaoW - 28f * escalaUI -
                                   textoX;
                    RotuloUmaLinha(new Rect(textoX,
                                            linha.y + 4f * escalaUI,
                                            textoW, linha.height * 0.50f),
                                   Catalogo.NomesPeca[slot] + ": " +
                                   peca.nome + "  (" +
                                   Catalogo.NomesRaridade[
                                       Catalogo.RaridadeDoTier(tier)] + ")",
                                   estiloTexto);
                    int precoPeca = PrecoEquipamento(peca);
                    RotuloUmaLinha(new Rect(textoX,
                                            linha.y + linha.height * 0.54f,
                                            textoW, linha.height * 0.42f),
                                   TextoStatsEquip(peca) +
                                   "   ·   Equipado: " +
                                   Catalogo.EquipPorId(
                                       Catalogo.EquipadoDoSlot(save, slot)).nome +
                                   (save.ouro < precoPeca
                                       ? "   ·   faltam " +
                                         (precoPeca - save.ouro) + " G"
                                       : ""),
                                   estiloPequeno);
                    GUI.enabled = save.ouro >= precoPeca;
                    if (Botao(new Rect(linha.xMax - botaoW - 12f * escalaUI,
                                       linha.y + (linha.height -
                                                  44f * escalaUI) / 2f,
                                       botaoW, 44f * escalaUI),
                              "COMPRAR - " + precoPeca + " ouro"))
                    {
                        save.ouro -= precoPeca;
                        save.equipamentos.Add(id);
                        sons.Tocar("moeda");
                        mensagemVilarejo = peca.nome +
                            " foi para a Bolsa. Abra a Bolsa e " +
                            "confirme EQUIPAR!";
                        Salvar();
                    }
                    GUI.enabled = true;
                    y += linhaH;
                }
                if (mostradas == 0)
                {
                    Rect linha = new Rect(area.x, y, area.width,
                                          linhaH - 8f * escalaUI);
                    Painel(linha, true);
                    RotuloUmaLinha(new Rect(linha.x + 16f * escalaUI,
                                            linha.y,
                                            linha.width - 32f * escalaUI,
                                            linha.height),
                                   "★ " + Catalogo.NomesSlotEquip[slot] +
                                   ": coleção completa! O ferreiro " +
                                   "está orgulhoso.", estiloPequeno);
                    y += linhaH;
                }
            }
        }

        string TextoStatsEquip(EquipDef peca)
        {
            string texto = "";
            if (peca.ataque != 0) texto += "Ataque +" + peca.ataque + "  ";
            if (peca.defesa != 0) texto += "Defesa +" + peca.defesa + "  ";
            if (peca.magia != 0) texto += "Magia +" + peca.magia + "  ";
            if (peca.hpBonus != 0) texto += "HP +" + peca.hpBonus + "  ";
            return texto.Trim();
        }

        void DesenharHospedaria(Rect area)
        {
            TituloConteudo(area, EventoAtivo(0)
                ? "Hospedaria (Feira: -20%!)" : "Hospedaria");
            float caixaH = Mathf.Min(196f * escalaUI,
                                     area.height * 0.44f);
            Rect caixa = new Rect(area.x, area.y + 62f * escalaUI,
                                  area.width, caixaH);
            Painel(caixa, true);
            RotuloQuebra(new Rect(caixa.x + 22f * escalaUI,
                                  caixa.y + 16f * escalaUI,
                                  caixa.width - 44f * escalaUI,
                                  caixa.height - 32f * escalaUI),
                "\"Uma cama macia e sopa quente, " + NomeHeroi() + "?\"\n\n" +
                "Dormir recupera 100% do HP e do MP e cura envenenamento.\n" +
                "Preço: " + PrecoHospedariaAtual() + " de ouro.\n" +
                "Agora: HP " + save.hp + "/" + Regras.HpMax(save) +
                "   MP " + save.mp + "/" + Regras.MpMax(save) +
                (save.envenenado ? "   (envenenado)" : ""),
                estiloTexto);
            bool precisa = save.hp < Regras.HpMax(save) ||
                           save.mp < Regras.MpMax(save) || save.envenenado;
            float botaoY = caixa.yMax + 18f * escalaUI;
            GUI.enabled = precisa && save.ouro >= PrecoHospedariaAtual();
            if (Botao(new Rect(area.x, botaoY,
                               Mathf.Min(430f * escalaUI, area.width),
                               58f * escalaUI),
                      "DORMIR - " + PrecoHospedariaAtual() + " ouro", true))
            {
                save.ouro -= PrecoHospedariaAtual();
                save.hp = Regras.HpMax(save);
                save.mp = Regras.MpMax(save);
                save.envenenado = false;
                sons.Tocar("cura");
                mensagemVilarejo = "Você acordou renovado. HP e MP cheios!";
                Salvar();
            }
            GUI.enabled = true;
            RotuloUmaLinha(new Rect(area.x, botaoY + 70f * escalaUI,
                                    area.width, 30f * escalaUI),
                           !precisa
                               ? "Você já está totalmente descansado."
                               : save.ouro < PrecoHospedariaAtual()
                                   ? "Ouro carregado insuficiente. Saque " +
                                     "no banco ou vença batalhas."
                                   : "A confirma o descanso; B volta " +
                                     "ao vilarejo.",
                           estiloPequeno);
        }

        // Taverna (Lote 4): quadro com 3 missoes oferecidas, ate 2
        // ativas com progresso, entrega aqui mesmo e oferta nova ao
        // entregar. Dicas de fraqueza continuam embaixo.
        void DesenharTaverna(Rect area)
        {
            GarantirQuadroMissoes();
            TituloConteudo(area, "Taverna - quadro de missões");
            float dicaH = Mathf.Min(78f * escalaUI, area.height * 0.17f);
            int linhas = save.missoesAtivas.Count +
                         save.missoesOfertadas.Count;
            float cabecalhos = 52f * escalaUI + 32f * escalaUI +
                (save.missoesAtivas.Count == 0 ? 32f * escalaUI : 0f);
            // Altura da linha sai do espaco real (sem minimo fixo
            // que empurrava as ofertas para cima da dica)
            float linhaH = linhas > 0
                ? Mathf.Clamp((area.height - cabecalhos - dicaH -
                               12f * escalaUI) / linhas,
                              36f * escalaUI, 72f * escalaUI)
                : 60f * escalaUI;
            float entregarW = Mathf.Min(224f * escalaUI, area.width * 0.20f);
            float desistirW = Mathf.Min(152f * escalaUI, area.width * 0.14f);
            float aceitarW = Mathf.Min(196f * escalaUI, area.width * 0.17f);
            float y = area.y + 52f * escalaUI;

            if (save.missoesAtivas.Count == 0)
            {
                RotuloUmaLinha(new Rect(area.x, y, area.width,
                                        28f * escalaUI),
                               "Nenhuma missão ativa. Aceite até 2 " +
                               "do quadro:", estiloTexto);
                y += 32f * escalaUI;
            }
            for (int i = 0; i < save.missoesAtivas.Count; i++)
            {
                int indice = i;
                int idAtiva = save.missoesAtivas[i];
                if (idAtiva < 0 || idAtiva >= Catalogo.Missoes.Length)
                {
                    Debug.LogWarning("[Quest] missao ativa invalida pulada: " + idAtiva);
                    continue;
                }
                MissaoDef missao = Catalogo.Missoes[idAtiva];
                bool pronta = MissaoPronta(i);
                Rect linha = new Rect(area.x, y, area.width,
                                      linhaH - 6f * escalaUI);
                Painel(linha, true);
                if (pronta)
                    GUI.DrawTexture(new Rect(linha.x + 3f * escalaUI,
                        linha.y + 3f * escalaUI, 8f * escalaUI,
                        linha.height - 6f * escalaUI),
                        TexCor(new Color(0.45f, 0.90f, 0.45f)));
                float textoW = linha.width - entregarW - desistirW -
                               52f * escalaUI;
                RotuloQuebra(new Rect(linha.x + 18f * escalaUI,
                                      linha.y + 4f * escalaUI,
                                      textoW, linha.height - 8f * escalaUI),
                             (pronta ? "★ PRONTA - " : "Em andamento - ") +
                             missao.nome + " (" + ProgressoMissao(i) +
                             "/" + missao.quantidade + ")\n" +
                             missao.descricao + "  Recompensa: " +
                             TextoRecompensaMissao(missao),
                             estiloPequeno);
                float botaoH = Mathf.Min(50f * escalaUI,
                                         linha.height - 14f * escalaUI);
                float botaoY = linha.y + (linha.height - botaoH) / 2f;
                GUI.enabled = pronta;
                if (Botao(new Rect(linha.xMax - entregarW - desistirW -
                                       24f * escalaUI,
                                   botaoY, entregarW, botaoH),
                          pronta ? "ENTREGAR" : "ENTREGAR (falta)", true))
                {
                    mensagemVilarejo = EntregarMissao(indice);
                    return; // listas mudaram: redesenha no proximo frame
                }
                GUI.enabled = true;
                if (Botao(new Rect(linha.xMax - desistirW - 12f * escalaUI,
                                   botaoY, desistirW, botaoH),
                          "DESISTIR"))
                {
                    mensagemVilarejo = "Você desistiu de \"" + missao.nome +
                        "\". Ela voltou ao quadro (progresso zerado).";
                    AbandonarMissao(indice);
                    return;
                }
                y += linhaH;
            }

            RotuloUmaLinha(new Rect(area.x, y, area.width, 28f * escalaUI),
                           "Quadro da taverna (" +
                           save.missoesAtivas.Count +
                           "/2 ativas - entregue aqui para pegar a " +
                           "recompensa):", estiloTexto);
            y += 32f * escalaUI;
            for (int i = 0; i < save.missoesOfertadas.Count; i++)
            {
                int id = save.missoesOfertadas[i];
                if (id < 0 || id >= Catalogo.Missoes.Length)
                {
                    Debug.LogWarning("[Quest] oferta de missao invalida pulada: " + id);
                    continue;
                }
                MissaoDef missao = Catalogo.Missoes[id];
                Rect linha = new Rect(area.x, y, area.width,
                                      linhaH - 6f * escalaUI);
                Painel(linha, true);
                RotuloQuebra(new Rect(linha.x + 18f * escalaUI,
                                      linha.y + 4f * escalaUI,
                                      linha.width - aceitarW -
                                          44f * escalaUI,
                                      linha.height - 8f * escalaUI),
                             missao.nome +
                             ((id >= 0 && id < save.missoesFeitas.Count &&
                               save.missoesFeitas[id])
                                 ? "  (já feita - pode repetir)" : "") +
                             "\n" + missao.descricao +
                             "  Recompensa: " +
                             TextoRecompensaMissao(missao),
                             estiloPequeno);
                float botaoH = Mathf.Min(50f * escalaUI,
                                         linha.height - 14f * escalaUI);
                GUI.enabled = save.missoesAtivas.Count < 2;
                if (Botao(new Rect(linha.xMax - aceitarW - 12f * escalaUI,
                                   linha.y + (linha.height - botaoH) / 2f,
                                   aceitarW, botaoH),
                          save.missoesAtivas.Count < 2
                              ? "ACEITAR" : "2 ATIVAS (máx.)",
                          save.missoesAtivas.Count < 2))
                {
                    if (AceitarMissao(id))
                        mensagemVilarejo = "Missão aceita: " + missao.nome +
                            ". Complete e volte aqui para entregar!";
                    return;
                }
                GUI.enabled = true;
                y += linhaH;
            }

            // Dicas de fraqueza, sempre no rodape da area
            float dicaY = area.yMax - dicaH;
            float dicaBotaoW = Mathf.Min(204f * escalaUI,
                                         area.width * 0.18f);
            Rect dica = new Rect(area.x, dicaY,
                                 area.width - dicaBotaoW - 14f * escalaUI,
                                 dicaH - 6f * escalaUI);
            Painel(dica, true);
            dicaIndice = Mathf.Clamp(dicaIndice, 0,
                                     Catalogo.DicasTaverna.Length - 1);
            RotuloQuebra(new Rect(dica.x + 16f * escalaUI,
                                  dica.y + 7f * escalaUI,
                                  dica.width - 32f * escalaUI,
                                  dica.height - 14f * escalaUI),
                         "Dica do taverneiro (" +
                         Catalogo.NomesRegiao[dicaIndice] + "):\n" +
                         Catalogo.DicasTaverna[dicaIndice], estiloPequeno);
            if (Botao(new Rect(area.xMax - dicaBotaoW,
                               dicaY + (dicaH - 52f * escalaUI) / 2f,
                               dicaBotaoW, 52f * escalaUI), "OUTRA DICA"))
                dicaIndice = (dicaIndice + 1) % Catalogo.DicasTaverna.Length;
        }

        // Painel do viajante da casa neutra (Lote 4): retrato simples
        // na cor do oficio, fala propria e ofertas diferentes por
        // personagem, tudo navegavel no controle.
        void DesenharViajante(Rect area)
        {
            viajanteAtual = Mathf.Clamp(viajanteAtual, 0,
                                         Catalogo.Viajantes.Length - 1);
            ViajanteDef viajante = Catalogo.Viajantes[viajanteAtual];
            // Retrato: circulo da roupa, rosto e chapeu do acessorio
            float retrato = 92f * escalaUI;
            Rect rRetrato = new Rect(area.x, area.y, retrato, retrato);
            Circulo(rRetrato, viajante.corRoupa);
            Circulo(new Rect(rRetrato.x + retrato * 0.24f,
                             rRetrato.y + retrato * 0.26f,
                             retrato * 0.52f, retrato * 0.52f),
                    new Color(1f, 0.85f, 0.70f));
            Circulo(new Rect(rRetrato.x + retrato * 0.16f,
                             rRetrato.y + retrato * 0.08f,
                             retrato * 0.68f, retrato * 0.30f),
                    viajante.corAcessorio);
            RotuloUmaLinha(new Rect(area.x + retrato + 20f * escalaUI,
                                    area.y,
                                    area.width - retrato - 20f * escalaUI,
                                    40f * escalaUI),
                           viajante.nome, estiloSubtituloEsquerda);
            RotuloUmaLinha(new Rect(area.x + retrato + 20f * escalaUI,
                                    area.y + 44f * escalaUI,
                                    area.width - retrato - 20f * escalaUI,
                                    30f * escalaUI),
                           viajante.oficio + "  ·  " +
                           Catalogo.NomesRegiao[regiaoViajante] +
                           "  ·  Ouro: " + save.ouro + "  ·  HP " +
                           save.hp + "/" + Regras.HpMax(save) +
                           "  MP " + save.mp + "/" + Regras.MpMax(save),
                           estiloPequeno);
            GUI.DrawTexture(new Rect(area.x, area.y + 102f * escalaUI,
                                     area.width, 3f * escalaUI),
                            TexCor(new Color(0.85f, 0.65f, 0.28f, 0.90f)));

            float y = area.y + 116f * escalaUI;
            // 3 linhas de oferta + botoes de baixo sempre cabendo
            float linhaH = Mathf.Min(78f * escalaUI,
                (area.height - 116f * escalaUI - 78f * escalaUI) / 3f);
            switch (viajanteAtual)
            {
                case 0: // Mercador: basico, preco de estrada
                    y = LinhaItemViajante(area, y, linhaH, 0);
                    y = LinhaItemViajante(area, y, linhaH, 1);
                    y = LinhaItemViajante(area, y, linhaH, 2);
                    RotuloUmaLinha(new Rect(area.x, y + 2f * escalaUI,
                                            area.width, 28f * escalaUI),
                                   "Elixir e Pergaminho só no mercado " +
                                   "do vilarejo (ou com o bardo).",
                                   estiloPequeno);
                    break;
                case 1: // Ferreira: uma peca da regiao, abaixo da cidade
                {
                    int pecaId = PecaOfertaFerreira();
                    Rect linha = new Rect(area.x, y, area.width, linhaH - 8f * escalaUI);
                    Painel(linha, true);
                    if (pecaId >= 0)
                    {
                        EquipDef peca = Catalogo.EquipPorId(pecaId);
                        int preco = Mathf.Max(60,
                            Mathf.RoundToInt(peca.preco * 0.90f));
                        Circulo(new Rect(linha.x + 14f * escalaUI,
                                         linha.y + 14f * escalaUI,
                                         34f * escalaUI, 34f * escalaUI), peca.cor);
                        RotuloQuebra(new Rect(linha.x + 60f * escalaUI,
                                           linha.y + 6f * escalaUI,
                                           linha.width - 320f * escalaUI,
                                           linha.height - 12f * escalaUI),
                                  Catalogo.NomesPeca[peca.slot] + ": " + peca.nome +
                                  " (" + Catalogo.NomesRaridade[
                                      Catalogo.RaridadeDoTier(peca.tier)] + ")\n" +
                                  TextoStatsEquip(peca) +
                                  "  ·  vai para a Bolsa, equipe lá",
                                  estiloPequeno);
                        GUI.enabled = save.ouro >= preco;
                        if (Botao(new Rect(linha.xMax - 246f * escalaUI,
                                           linha.y + 10f * escalaUI,
                                           230f * escalaUI, 46f * escalaUI),
                                  "COMPRAR - " + preco + " ouro", true))
                        {
                            save.ouro -= preco;
                            save.equipamentos.Add(pecaId);
                            sons.Tocar("moeda");
                            mensagemVilarejo = viajante.falaCompra + " " +
                                peca.nome + " foi para a Bolsa!";
                            Salvar();
                        }
                        GUI.enabled = true;
                    }
                    else
                    {
                        RotuloQuebra(new Rect(linha.x + 16f * escalaUI,
                                           linha.y + 10f * escalaUI,
                                           linha.width - 32f * escalaUI,
                                           linha.height - 20f * escalaUI),
                                  "\"Você já tem tudo que eu sei forjar. " +
                                  "Orgulho da estrada, você!\"", estiloTexto);
                    }
                    y += linhaH;
                    y = LinhaItemViajante(area, y, linhaH, 0);
                    y = LinhaItemViajante(area, y, linhaH, 2);
                    break;
                }
                case 2: // Curandeira: cura + itens a preco justo
                {
                    int precoCura = 40 + regiaoViajante * 10;
                    bool precisa = save.hp < Regras.HpMax(save) ||
                                   save.mp < Regras.MpMax(save) || save.envenenado;
                    Rect linha = new Rect(area.x, y, area.width, linhaH - 8f * escalaUI);
                    Painel(linha, true);
                    RotuloQuebra(new Rect(linha.x + 16f * escalaUI,
                                       linha.y + 6f * escalaUI,
                                       linha.width - 320f * escalaUI,
                                       linha.height - 12f * escalaUI),
                              "Chá de ervas e curativo\nRecupera 50% do HP e do MP" +
                              (save.envenenado ? " e tira o veneno" : "") + ".",
                              estiloPequeno);
                    GUI.enabled = precisa && save.ouro >= precoCura;
                    if (Botao(new Rect(linha.xMax - 246f * escalaUI,
                                       linha.y + 10f * escalaUI,
                                       230f * escalaUI, 46f * escalaUI),
                              "CURAR - " + precoCura + " ouro", true))
                    {
                        save.ouro -= precoCura;
                        save.hp = Mathf.Min(Regras.HpMax(save), save.hp +
                            Mathf.RoundToInt(Regras.HpMax(save) * 0.5f));
                        save.mp = Mathf.Min(Regras.MpMax(save), save.mp +
                            Mathf.RoundToInt(Regras.MpMax(save) * 0.5f));
                        save.envenenado = false;
                        sons.Tocar("cura");
                        mensagemVilarejo = viajante.falaCompra +
                            " HP " + save.hp + "/" + Regras.HpMax(save) +
                            ", MP " + save.mp + "/" + Regras.MpMax(save) + ".";
                        Salvar();
                    }
                    GUI.enabled = true;
                    y += linhaH;
                    y = LinhaItemViajante(area, y, linhaH, 0);
                    y = LinhaItemViajante(area, y, linhaH, 2);
                    break;
                }
                default: // Bardo: dica da regiao, cancao de MP, pergaminho
                {
                    Rect linha = new Rect(area.x, y, area.width, linhaH - 8f * escalaUI);
                    Painel(linha, true);
                    RotuloQuebra(new Rect(linha.x + 16f * escalaUI,
                                       linha.y + 6f * escalaUI,
                                       linha.width - 320f * escalaUI,
                                       linha.height - 12f * escalaUI),
                              "Canção do caminho\nO Tomé conta o segredo dos " +
                              "monstros de " + Catalogo.NomesRegiao[regiaoViajante] +
                              " (grátis).", estiloPequeno);
                    if (Botao(new Rect(linha.xMax - 246f * escalaUI,
                                       linha.y + 10f * escalaUI,
                                       230f * escalaUI, 46f * escalaUI),
                              "OUVIR A DICA", true))
                    {
                        sons.Tocar("bardo");
                        mensagemVilarejo = "Tomé canta: \"" +
                            Catalogo.DicasTaverna[regiaoViajante] + "\"";
                    }
                    y += linhaH;
                    Rect linha2 = new Rect(area.x, y, area.width, linhaH - 8f * escalaUI);
                    Painel(linha2, true);
                    RotuloQuebra(new Rect(linha2.x + 16f * escalaUI,
                                       linha2.y + 6f * escalaUI,
                                       linha2.width - 320f * escalaUI,
                                       linha2.height - 12f * escalaUI),
                              "Canção de descanso\nRecupera 40% do MP ouvindo o alaúde.",
                              estiloPequeno);
                    GUI.enabled = save.mp < Regras.MpMax(save) && save.ouro >= 30;
                    if (Botao(new Rect(linha2.xMax - 246f * escalaUI,
                                       linha2.y + 10f * escalaUI,
                                       230f * escalaUI, 46f * escalaUI),
                              "OUVIR - 30 ouro"))
                    {
                        save.ouro -= 30;
                        save.mp = Mathf.Min(Regras.MpMax(save), save.mp +
                            Mathf.RoundToInt(Regras.MpMax(save) * 0.4f));
                        sons.Tocar("bardo");
                        mensagemVilarejo = viajante.falaCompra +
                            " MP " + save.mp + "/" + Regras.MpMax(save) + ".";
                        Salvar();
                    }
                    GUI.enabled = true;
                    y += linhaH;
                    y = LinhaItemViajante(area, y, linhaH, 4);
                    break;
                }
            }

            float botoesY = area.yMax - 62f * escalaUI;
            float botaoW = Mathf.Min(430f * escalaUI,
                                     (area.width - 16f * escalaUI) / 2f);
            if (Botao(new Rect(area.x, botoesY, botaoW, 56f * escalaUI),
                      "VOLTAR AO MAPA  [B]", true))
                FecharVilarejo();
            if (Botao(new Rect(area.xMax - botaoW, botoesY,
                               botaoW, 56f * escalaUI), "BOLSA  [Y]"))
                AbrirBolsa(5, 1);
        }

        float LinhaItemViajante(Rect area, float y, float linhaH, int indice)
        {
            viajanteAtual = Mathf.Clamp(viajanteAtual, 0,
                                         Catalogo.Viajantes.Length - 1);
            indice = Mathf.Clamp(indice, 0, Catalogo.Itens.Length - 1);
            ViajanteDef viajante = Catalogo.Viajantes[viajanteAtual];
            ItemDef item = Catalogo.Itens[indice];
            int preco = PrecoItem(indice);
            Rect linha = new Rect(area.x, y, area.width, linhaH - 8f * escalaUI);
            Painel(linha, true);
            RotuloQuebra(new Rect(linha.x + 16f * escalaUI, linha.y + 6f * escalaUI,
                               linha.width - 320f * escalaUI,
                               linha.height - 12f * escalaUI),
                      item.nome + "   (você tem " + save.QtdItem(indice) + ")\n" +
                      item.descricao, estiloPequeno);
            GUI.enabled = save.ouro >= preco;
            if (Botao(new Rect(linha.xMax - 246f * escalaUI,
                               linha.y + 10f * escalaUI,
                               230f * escalaUI, 46f * escalaUI),
                      "COMPRAR - " + preco + " ouro"))
            {
                save.ouro -= preco;
                save.Normalizar();
                save.itens[indice]++;
                sons.Tocar("moeda");
                mensagemVilarejo = viajante.falaCompra + " Comprou " +
                    item.nome + " (agora tem " + save.QtdItem(indice) + ").";
                Salvar();
            }
            GUI.enabled = true;
            return y + linhaH;
        }

        // Peca que a Lina forjou: slot gira por casa/semana, tier
        // conforme a regiao; primeira que o jogador ainda nao tem.
        int PecaOfertaFerreira()
        {
            int slotInicial = ((save.casaAtual + SemanaAtual()) % 4 + 4) % 4;
            int tierInicial = Mathf.Clamp(regiaoViajante, 1, 8);
            for (int ds = 0; ds < 4; ds++)
            {
                int slot = (slotInicial + ds) % 4;
                for (int tier = tierInicial; tier < 10; tier++)
                {
                    int id = slot * 10 + tier;
                    if (!save.equipamentos.Contains(id)) return id;
                }
                for (int tier = 0; tier < tierInicial; tier++)
                {
                    int id = slot * 10 + tier;
                    if (!save.equipamentos.Contains(id)) return id;
                }
            }
            return -1;
        }

        void DesenharBanco(Rect area)
        {
            TituloConteudo(area, "Banco do Vilarejo");
            Rect caixa = new Rect(area.x, area.y + 62f * escalaUI,
                                  area.width,
                                  Mathf.Min(150f * escalaUI,
                                            area.height * 0.34f));
            Painel(caixa, true);
            RotuloQuebra(new Rect(caixa.x + 22f * escalaUI,
                                  caixa.y + 14f * escalaUI,
                                  caixa.width - 44f * escalaUI,
                                  caixa.height - 28f * escalaUI),
                "\"Ouro guardado aqui ninguém rouba, nem a derrota.\"\n\n" +
                "Ouro carregado: " + save.ouro + " G\n" +
                "Guardado no banco: " + save.banco + " G",
                estiloTexto);
            float y = caixa.yMax + 18f * escalaUI;
            float gap = 14f * escalaUI;
            float colW = (area.width - gap * 2f) / 3f;
            float bh = 56f * escalaUI;
            int[] valores = { 50, 100, 500 };
            for (int i = 0; i < valores.Length; i++)
            {
                int valor = valores[i];
                GUI.enabled = save.ouro >= valor;
                if (Botao(new Rect(area.x + i * (colW + gap), y, colW, bh),
                          "DEPOSITAR " + valor))
                {
                    save.ouro -= valor;
                    save.banco += valor;
                    sons.Tocar("moeda");
                    mensagemVilarejo = "Depositou " + valor +
                        ". Banco: " + save.banco + ".";
                    Salvar();
                }
                GUI.enabled = save.banco >= valor;
                if (Botao(new Rect(area.x + i * (colW + gap),
                                   y + bh + gap, colW, bh),
                          "SACAR " + valor))
                {
                    save.banco -= valor;
                    save.ouro += valor;
                    sons.Tocar("moeda");
                    mensagemVilarejo = "Sacou " + valor +
                        ". Carregando: " + save.ouro + ".";
                    Salvar();
                }
                GUI.enabled = true;
            }
            float tudoW = (area.width - gap) / 2f;
            float tudoY = y + (bh + gap) * 2f;
            GUI.enabled = save.ouro > 0;
            if (Botao(new Rect(area.x, tudoY, tudoW, bh),
                      "DEPOSITAR TUDO (" + save.ouro + ")", true))
            {
                save.banco += save.ouro;
                save.ouro = 0;
                sons.Tocar("moeda");
                mensagemVilarejo = "Tudo guardado. Banco: " +
                                   save.banco + ".";
                Salvar();
            }
            GUI.enabled = save.banco > 0;
            if (Botao(new Rect(area.x + tudoW + gap, tudoY, tudoW, bh),
                      "SACAR TUDO (" + save.banco + ")"))
            {
                save.ouro += save.banco;
                save.banco = 0;
                sons.Tocar("moeda");
                mensagemVilarejo = "Sacou tudo. Carregando: " +
                                   save.ouro + ".";
                Salvar();
            }
            GUI.enabled = true;
            RotuloUmaLinha(new Rect(area.x, tudoY + bh + 14f * escalaUI,
                                    area.width, 28f * escalaUI),
                           "Ao ser derrotado, você perde parte do " +
                           "ouro carregado; o do banco fica.",
                           estiloPequeno);
        }


        // Bolsa (Lote 3): abas Itens / Equipamentos / Status.
        // Equipamentos colecionaveis com raridade, stats, comparacao
        // com o equipado e EQUIPAR navegavel no controle.
        void DesenharBolsa(Rect area)
        {
            TituloConteudo(area, "BOLSA");
            string[] abas = { "ITENS", "EQUIPAMENTOS", "STATUS / CHAVES" };
            float abaW = (area.width - 24f * escalaUI) / 3f;
            for (int i = 0; i < abas.Length; i++)
            {
                // Aba ativa = destaque do kit (moldura interna
                // dourada), nao um tint por cima da imagem
                if (Botao(new Rect(area.x + i * (abaW + 12f * escalaUI),
                                   area.y + 56f * escalaUI, abaW,
                                   50f * escalaUI),
                          (abaBolsa == i ? "▶ " : "") + abas[i],
                          abaBolsa == i))
                {
                    abaBolsa = i;
                    mensagemVilarejo = "";
                }
            }
            Rect conteudo = new Rect(area.x, area.y + 120f * escalaUI,
                                     area.width,
                                     area.height - 120f * escalaUI);
            if (abaBolsa == 0) DesenharBolsaItens(conteudo);
            else if (abaBolsa == 1) DesenharBolsaEquipamentos(conteudo);
            else DesenharBolsaStatus(conteudo);
        }

        void DesenharBolsaItens(Rect area)
        {
            RotuloUmaLinha(new Rect(area.x, area.y, area.width,
                                    30f * escalaUI),
                           "Itens (foque e confirme com A para usar):",
                           estiloTexto);
            float y = area.y + 40f * escalaUI;
            // 5 itens dividindo a altura real, texto proporcional
            float passoItem = Mathf.Min(82f * escalaUI,
                (area.height - 44f * escalaUI) / Catalogo.Itens.Length);
            float botaoW = Mathf.Min(160f * escalaUI, area.width * 0.18f);
            for (int i = 0; i < Catalogo.Itens.Length; i++)
            {
                Rect linha = new Rect(area.x, y, area.width,
                                      passoItem - 8f * escalaUI);
                Painel(linha, true);
                float textoW = linha.width - botaoW - 44f * escalaUI;
                RotuloUmaLinha(new Rect(linha.x + 16f * escalaUI,
                                        linha.y + 4f * escalaUI,
                                        textoW, linha.height * 0.50f),
                               Catalogo.Itens[i].nome + "  x" +
                               save.QtdItem(i), estiloTexto);
                RotuloQuebra(new Rect(linha.x + 16f * escalaUI,
                                      linha.y + linha.height * 0.54f,
                                      textoW, linha.height * 0.42f),
                             Catalogo.Itens[i].descricao, estiloPequeno);
                GUI.enabled = save.QtdItem(i) > 0;
                if (Botao(new Rect(linha.xMax - botaoW - 12f * escalaUI,
                                   linha.y + (linha.height -
                                              46f * escalaUI) / 2f,
                                   botaoW, 46f * escalaUI), "USAR"))
                {
                    string resultado = UsarItem(i);
                    if (!string.IsNullOrEmpty(resultado))
                        mensagemVilarejo = resultado;
                }
                GUI.enabled = true;
                y += passoItem;
            }
        }

        void DesenharBolsaEquipamentos(Rect area)
        {
            // Filtro por slot (4 slots x 10 pecas = 40 da colecao)
            float slotW = (area.width - 36f * escalaUI) / 4f;
            for (int slot = 0; slot < 4; slot++)
            {
                int quantidade = 0;
                foreach (int id in save.equipamentos)
                    if (id / 10 == slot) quantidade++;
                if (Botao(new Rect(area.x + slot * (slotW + 12f * escalaUI),
                                   area.y, slotW, 46f * escalaUI),
                          (slotBolsa == slot ? "▶ " : "") +
                          Catalogo.NomesSlotEquip[slot] + " (" +
                          quantidade + "/10)",
                          slotBolsa == slot))
                {
                    slotBolsa = slot;
                    equipSelecionado = Catalogo.EquipadoDoSlot(save, slot);
                }
            }

            float listaW = area.width * 0.54f;
            float listaY = area.y + 58f * escalaUI;
            // 10 pecas do slot dividindo a altura real
            float linhaH = Mathf.Min(50f * escalaUI,
                                     (area.height - 62f * escalaUI) / 10f);
            int equipadoId = Catalogo.EquipadoDoSlot(save, slotBolsa);
            if (equipSelecionado < slotBolsa * 10 ||
                equipSelecionado >= slotBolsa * 10 + 10 ||
                !save.equipamentos.Contains(equipSelecionado))
                equipSelecionado = equipadoId;

            int linha = 0;
            for (int tier = 9; tier >= 0; tier--)
            {
                int id = slotBolsa * 10 + tier;
                bool possui = save.equipamentos.Contains(id);
                EquipDef peca = Catalogo.EquipPorId(id);
                Rect rect = new Rect(area.x, listaY + linha * linhaH,
                                     listaW, linhaH - 6f * escalaUI);
                linha++;
                if (!possui)
                {
                    // Silhueta do que falta colecionar, com cadeado
                    Painel(rect, true);
                    float tamCadeado = Mathf.Min(28f * escalaUI,
                                                 rect.height - 10f * escalaUI);
                    DesenharCadeado(new Rect(
                        rect.x + 10f * escalaUI,
                        rect.y + (rect.height - tamCadeado) / 2f,
                        tamCadeado, tamCadeado),
                        Catalogo.CoresRaridade[
                            Catalogo.RaridadeDoTier(tier)]);
                    RotuloUmaLinha(new Rect(rect.x + 48f * escalaUI, rect.y,
                                            rect.width - 60f * escalaUI,
                                            rect.height),
                                   "???  (" +
                                   Catalogo.NomesRaridade[
                                       Catalogo.RaridadeDoTier(tier)] +
                                   " - ainda não achou)", estiloPequeno);
                    continue;
                }
                // Linha selecionavel do kit: fundo uma vez, bolinha
                // da peca a esquerda, nome medido no meio e raridade
                // a direita, sem um texto por cima do outro
                bool selecionada = id == equipSelecionado;
                bool focadoLinha;
                RegistrarBotao(rect, out focadoLinha);
                FundoBotaoKit(rect, selecionada, true, focadoLinha);
                float selo = Mathf.Min(26f * escalaUI,
                                       rect.height - 12f * escalaUI);
                Circulo(new Rect(rect.x + 12f * escalaUI,
                                 rect.y + (rect.height - selo) / 2f,
                                 selo, selo),
                        Catalogo.CoresRaridade[
                            Catalogo.RaridadeDoTier(tier)]);
                Circulo(new Rect(rect.x + 12f * escalaUI + selo * 0.18f,
                                 rect.y + (rect.height - selo) / 2f +
                                     selo * 0.18f,
                                 selo * 0.64f, selo * 0.64f), peca.cor);
                float raridadeW = 118f * escalaUI;
                RotuloUmaLinha(new Rect(rect.x + 50f * escalaUI, rect.y,
                                        rect.width - 50f * escalaUI -
                                            raridadeW - 12f * escalaUI,
                                        rect.height),
                               peca.nome +
                               (id == equipadoId ? "   ★ EQUIPADO" : ""),
                               estiloTexto);
                RotuloUmaLinha(new Rect(rect.xMax - raridadeW -
                                            10f * escalaUI, rect.y,
                                        raridadeW, rect.height),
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

            // Detalhe da peca selecionada + comparacao + EQUIPAR,
            // tudo proporcional a altura do painel (antes os blocos
            // fixos invadiam o EQUIPAR em janela menor/de dentro)
            float detalheX = area.x + listaW + 16f * escalaUI;
            Rect detalhe = new Rect(detalheX, listaY,
                                    area.xMax - detalheX,
                                    linhaH * 10f - 6f * escalaUI);
            PainelMadeira(detalhe);
            EquipDef sel = Catalogo.EquipPorId(equipSelecionado);
            EquipDef atual = Catalogo.EquipPorId(equipadoId);
            float margemD = 20f * escalaUI;
            float larguraD = detalhe.width - margemD * 2f;
            float cabH = Mathf.Clamp(detalhe.height * 0.20f,
                                     62f * escalaUI, 88f * escalaUI);
            float seloD = cabH - 14f * escalaUI;
            Circulo(new Rect(detalhe.x + margemD,
                             detalhe.y + 12f * escalaUI, seloD, seloD),
                    Catalogo.CoresRaridade[
                        Catalogo.RaridadeDoTier(sel.tier)]);
            Circulo(new Rect(detalhe.x + margemD + seloD * 0.16f,
                             detalhe.y + 12f * escalaUI + seloD * 0.16f,
                             seloD * 0.68f, seloD * 0.68f), sel.cor);
            RotuloQuebra(new Rect(detalhe.x + margemD + seloD +
                                      14f * escalaUI,
                                  detalhe.y + 10f * escalaUI,
                                  larguraD - seloD - 14f * escalaUI,
                                  cabH * 0.58f),
                         sel.nome, estiloTexto);
            RotuloUmaLinha(new Rect(detalhe.x + margemD + seloD +
                                        14f * escalaUI,
                                    detalhe.y + 10f * escalaUI +
                                        cabH * 0.60f,
                                    larguraD - seloD - 14f * escalaUI,
                                    cabH * 0.36f),
                           Catalogo.NomesPeca[sel.slot] + " · " +
                           Catalogo.NomesRaridade[
                               Catalogo.RaridadeDoTier(sel.tier)],
                           estiloPequeno);
            float botaoH = 56f * escalaUI;
            float disponivel = detalhe.height - cabH - botaoH -
                               44f * escalaUI;
            float dy = detalhe.y + cabH + 12f * escalaUI;
            RotuloUmaLinha(new Rect(detalhe.x + margemD, dy, larguraD,
                                    disponivel * 0.12f),
                           TextoStatsEquip(sel), estiloTexto);
            dy += disponivel * 0.12f + 4f * escalaUI;
            RotuloQuebra(new Rect(detalhe.x + margemD, dy, larguraD,
                                  disponivel * 0.16f),
                         sel.descricao, estiloPequeno);
            dy += disponivel * 0.16f + 4f * escalaUI;
            // Titulo da comparacao numa linha medida; o corpo sao
            // as 4 linhas de diferenca, com a maior fatia da altura
            RotuloUmaLinha(new Rect(detalhe.x + margemD, dy, larguraD,
                                    disponivel * 0.12f),
                           "Vs. " + atual.nome + " (equipado):",
                           estiloPequeno);
            dy += disponivel * 0.12f + 2f * escalaUI;
            RotuloQuebra(new Rect(detalhe.x + margemD, dy, larguraD,
                                  disponivel * 0.42f),
                         ComparacaoEquip(sel, atual), estiloPequeno);
            dy += disponivel * 0.42f + 4f * escalaUI;
            RotuloQuebra(new Rect(detalhe.x + margemD, dy, larguraD,
                                  disponivel * 0.16f),
                         "Stats do herói: Ataque " + Regras.Ataque(save) +
                         " · Defesa " + Regras.Defesa(save) +
                         " · Magia " + Regras.Magia(save),
                         estiloPequeno);
            bool jaEquipado = equipSelecionado == equipadoId;
            GUI.enabled = !jaEquipado;
            if (Botao(new Rect(detalhe.x + margemD,
                               detalhe.yMax - botaoH - 16f * escalaUI,
                               larguraD, botaoH),
                      jaEquipado ? "★ JÁ EQUIPADO" : "EQUIPAR  [A]", true))
                EquiparPeca(equipSelecionado);
            GUI.enabled = true;
        }

        string ComparacaoEquip(EquipDef sel, EquipDef atual)
        {
            string texto = "";
            texto += LinhaComparacao("Ataque", sel.ataque - atual.ataque);
            texto += LinhaComparacao("Defesa", sel.defesa - atual.defesa);
            texto += LinhaComparacao("Magia", sel.magia - atual.magia);
            texto += LinhaComparacao("HP", sel.hpBonus - atual.hpBonus);
            return texto.Trim();
        }

        string LinhaComparacao(string nome, int diferenca)
        {
            if (diferenca == 0) return nome + " igual\n";
            return nome + " " + (diferenca > 0 ? "+" : "") + diferenca + "\n";
        }

        void EquiparPeca(int id)
        {
            EquipDef peca = Catalogo.EquipPorId(id);
            switch (peca.slot)
            {
                case 0: save.equipArma = id; break;
                case 1: save.equipEscudo = id; break;
                case 2: save.equipRoupa = id; break;
                default: save.equipCajado = id; break;
            }
            save.hp = Mathf.Clamp(save.hp, 1, Regras.HpMax(save));
            RecriarHeroiVisual(); // cor da peca aparece no heroi
            sons.Tocar("chave");
            mensagemVilarejo = peca.nome + " equipado! Ataque " +
                Regras.Ataque(save) + ", Defesa " + Regras.Defesa(save) +
                ", Magia " + Regras.Magia(save) + ".";
            Salvar();
        }

        // Status em duas colunas do kit (antes um textao unico
        // que passava da area e cortava embaixo): heroi/equipado
        // a esquerda, chaves/recompensas/missoes a direita, cada
        // linha medida e a altura dividida pela area real.
        void DesenharBolsaStatus(Rect area)
        {
            float gap = 16f * escalaUI;
            float colW = (area.width - gap) / 2f;
            Rect esquerda = new Rect(area.x, area.y, colW, area.height);
            Rect direita = new Rect(area.x + colW + gap, area.y,
                                    colW, area.height);
            Painel(esquerda, true);
            Painel(direita, true);
            float margem = 20f * escalaUI;
            float larguraE = colW - margem * 2f;
            float unidade = area.height / 17f;
            float y = esquerda.y + unidade * 0.4f;

            RotuloUmaLinha(new Rect(esquerda.x + margem, y, larguraE,
                                    unidade),
                           "HERÓI", estiloSubtituloEsquerda);
            y += unidade * 1.1f;
            float retrato = unidade * 1.7f;
            DesenharRetrato(new Rect(esquerda.x + margem, y,
                                     retrato, retrato));
            RotuloUmaLinha(new Rect(esquerda.x + margem + retrato +
                                        14f * escalaUI, y,
                                    larguraE - retrato - 14f * escalaUI,
                                    unidade * 0.9f),
                           NomeHeroi() + " - Nível " + save.nivel,
                           estiloTexto);
            RotuloUmaLinha(new Rect(esquerda.x + margem + retrato +
                                        14f * escalaUI,
                                    y + unidade * 0.9f,
                                    larguraE - retrato - 14f * escalaUI,
                                    unidade * 0.8f),
                           "XP " + save.xp + "/" +
                           Regras.XpParaProximoNivel(save) +
                           (save.envenenado ? "   ENVENENADO" : ""),
                           estiloPequeno);
            y += unidade * 1.9f;
            Barra(new Rect(esquerda.x + margem, y, larguraE,
                           unidade * 0.78f),
                  (float)save.hp / Regras.HpMax(save),
                  new Color(0.88f, 0.30f, 0.25f),
                  "HP " + save.hp + "/" + Regras.HpMax(save));
            y += unidade * 0.95f;
            Barra(new Rect(esquerda.x + margem, y, larguraE,
                           unidade * 0.78f),
                  (float)save.mp / Regras.MpMax(save),
                  new Color(0.30f, 0.55f, 0.95f),
                  "Magia " + save.mp + "/" + Regras.MpMax(save));
            y += unidade * 1.05f;
            RotuloUmaLinha(new Rect(esquerda.x + margem, y, larguraE,
                                    unidade),
                           "Ataque " + Regras.Ataque(save) +
                           "   Defesa " + Regras.Defesa(save) +
                           "   Magia " + Regras.Magia(save) +
                           "   ·   Ouro " + save.ouro +
                           "   Banco " + save.banco, estiloTexto);
            y += unidade * 1.15f;
            RotuloUmaLinha(new Rect(esquerda.x + margem, y, larguraE,
                                    unidade),
                           "EQUIPADO", estiloSubtituloEsquerda);
            y += unidade * 1.05f;
            int[] equipados = { save.equipArma, save.equipEscudo,
                                save.equipRoupa, save.equipCajado };
            for (int i = 0; i < equipados.Length; i++)
            {
                EquipDef peca = Catalogo.EquipPorId(equipados[i]);
                float selo = unidade * 0.72f;
                Circulo(new Rect(esquerda.x + margem,
                                 y + (unidade - selo) / 2f, selo, selo),
                        peca.cor);
                RotuloUmaLinha(new Rect(esquerda.x + margem + selo +
                                            12f * escalaUI, y,
                                        larguraE - selo - 12f * escalaUI,
                                        unidade),
                               Catalogo.NomesPeca[i] + ": " + peca.nome,
                               estiloPequeno);
                y += unidade;
            }
            y += unidade * 0.25f;
            RotuloUmaLinha(new Rect(esquerda.x + margem, y, larguraE,
                                    unidade),
                           "Coleção: " + save.equipamentos.Count +
                           "/40 peças", estiloTexto);
            y += unidade;
            Barra(new Rect(esquerda.x + margem, y, larguraE,
                           unidade * 0.78f),
                  save.equipamentos.Count / 40f,
                  new Color(0.92f, 0.72f, 0.30f),
                  save.equipamentos.Count + "/40");

            // Coluna direita: chaves, recompensas, missoes, evento
            float larguraD = colW - margem * 2f;
            float yd = direita.y + unidade * 0.4f;
            RotuloUmaLinha(new Rect(direita.x + margem, yd, larguraD,
                                    unidade),
                           "CHAVES (" + save.TotalChaves + "/5)",
                           estiloSubtituloEsquerda);
            yd += unidade * 1.1f;
            for (int i = 0; i < 5; i++)
            {
                float selo = unidade * 0.72f;
                Circulo(new Rect(direita.x + margem,
                                 yd + (unidade - selo) / 2f, selo, selo),
                        save.TemChave(i)
                            ? Catalogo.CoresChave[i]
                            : new Color(0.25f, 0.27f, 0.33f));
                RotuloUmaLinha(new Rect(direita.x + margem + selo +
                                            12f * escalaUI, yd,
                                        larguraD - selo - 12f * escalaUI,
                                        unidade),
                               Catalogo.NomesChave[i] +
                               (save.TemChave(i)
                                   ? "   ★ OK"
                                   : "   (chefe de " +
                                     Catalogo.NomesRegiao[i + 1] + ")"),
                               estiloPequeno);
                yd += unidade;
            }
            yd += unidade * 0.25f;
            RotuloUmaLinha(new Rect(direita.x + margem, yd, larguraD,
                                    unidade),
                           "RECOMPENSAS DE ARENA",
                           estiloSubtituloEsquerda);
            yd += unidade * 1.1f;
            for (int i = 0; i < 5; i++)
            {
                bool tem = save.TemHabilidade(i);
                RotuloUmaLinha(new Rect(direita.x + margem, yd, larguraD,
                                        unidade),
                               (tem ? "★ " : "○ ") +
                               Catalogo.NomesRecompensaArena[i],
                               estiloPequeno);
                yd += unidade;
            }
            yd += unidade * 0.25f;
            RotuloQuebra(new Rect(direita.x + margem, yd, larguraD,
                                  unidade * 1.9f),
                         TextoMissoesDetalhe(), estiloPequeno);
            yd += unidade * 2f;
            RotuloQuebra(new Rect(direita.x + margem, yd, larguraD,
                                  unidade * 1.9f),
                         "Evento da semana: " + TextoEventoSemana() +
                         "   ·   Missões entregues: " +
                         save.missoesConcluidasTotal, estiloPequeno);
        }
    }
}
