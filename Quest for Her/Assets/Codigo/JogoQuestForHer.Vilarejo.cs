using System.Collections.Generic;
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
            // Lote 9: a camada de beleza/vida do vilarejo nasce na
            // primeira entrada (a area 3D base e do MapaQuest; aqui
            // entram placa legivel, porta na face da praca, fonte
            // animada, moradores andando e os obstaculos novos).
            GarantirVilarejoBonito();
            // Equipar na Bolsa recria o heroi: a vida do vilarejo
            // precisa da referencia nova p/ mostrar/esconder.
            if (vidaVilarejo != null) vidaVilarejo.heroi = heroiT;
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
            if (vidaVilarejo != null) vidaVilarejo.heroi = heroiT;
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
                case 6: DesenharBolsaNova(area); break;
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
                "    No banco: " + save.banco + "\n\n" +
                TextoObjetivo() + "\n" +
                "Evento da semana: " + TextoEventoSemana() + " - " +
                (EventoAtualDef() != null ? EventoAtualDef().descricao : "") +
                "\n\n" +
                "Mercado: poções, antídoto, elixir e pergaminho de viagem.\n" +
                "Ferreiro: compre armas, escudos, roupas e cajados para a Bolsa.\n" +
                "Hospedaria: recupere todo o HP e MP por " +
                Regras.PrecoHospedaria + " de ouro.\n" +
                "Taverna: missões secundárias e dicas sobre as fraquezas dos monstros.\n" +
                "Banco: guarde o ouro para não perdê-lo se for derrotado.\n" +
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
                        ". Agora você tem " + save.QtdItem(i) + "." +
                        RegistrarCompraFeita();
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
                            "confirme EQUIPAR!" + RegistrarCompraFeita();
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
                    VerificarConquistas();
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
                                peca.nome + " foi para a Bolsa!" +
                                RegistrarCompraFeita();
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
                    item.nome + " (agora tem " + save.QtdItem(indice) + ")." +
                    RegistrarCompraFeita();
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
                    VerificarConquistas();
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
                VerificarConquistas();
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

        // =====================================================
        // Lote 9: vilarejo por dentro bonito.
        //
        // A area interna base (chao, praca, caminhos, casinhas,
        // fonte, barracas, arvores, lampioes e pontos de
        // interacao) continua sendo montada pelo MapaQuest
        // (CriarVilarejoInterno/PredioInterno) e o andar livre
        // pelo AtualizarVilarejoInterno. Esta camada, montada
        // uma unica vez na primeira entrada, so ACRESCENTA:
        // porta + placa legivel na face voltada a praca (a
        // porta original da Casa generica olhava p/ fora em 4
        // dos 6 predios), moldura de madeira, janelas com
        // floreira, toldo, chamine, props de cada servico,
        // fonte com agua visivel e jatos animados, bancos,
        // bandeirinhas, jardim da familia com cerca/portao e
        // 6 moradores andando (rotas simuladas fora do Unity
        // em ferramentas/simular_lote9_vilarejo.py).
        //
        // Altura Y conferida peca a peca: cilindro do Unity
        // tem altura 2 (h = 2*scaleY), cubo/esfera h = scaleY
        // e o Cone do ModelosQuest nasce na base. Era isso que
        // escondia a agua velha da fonte (topo 1,19) dentro da
        // base solida (topo 1,50) e fazia o poste do lampiao
        // espetar ate 5,10 atraves da esfera de luz.
        //
        // Colisao: so circulos novos em mapa.ObstaculosInterno
        // (barracas, bancos da praca, lampioes, postes da
        // saida, quadro, carroca, cerca do jardim, caixa de
        // correio e o canto da saia da casa). Morador NAO tem
        // obstaculo: ele para/desvia do heroi, nunca bloqueia.
        // =====================================================

        bool vilarejoBonitoCriado;
        VilarejoVidaQuest vidaVilarejo;
        int pecasVilarejoBonito;
        int obstaculosVilarejoBonito;

        // Face de um predio (centro/normal/lateral no plano XZ,
        // coordenadas locais do vilarejo, origem na praca).
        struct FachadaVilarejo
        {
            public Vector3 centro;
            public Vector3 normal;
            public Vector3 lateral;
            public float distancia;   // centro do predio -> face
            public float rotY;        // graus, p/ caixa alinhada a face
            public float larguraFace;
        }

        void GarantirVilarejoBonito()
        {
            if (vilarejoBonitoCriado) return;
            vilarejoBonitoCriado = true;
            // Ja existe (ex.: reentrada sem recarregar a cena):
            // nao duplica decoracao nem obstaculo.
            if (GameObject.Find("VilarejoBelezaLote9") != null) return;

            pecasVilarejoBonito = 0;
            obstaculosVilarejoBonito = 0;

            // Objeto de vida sempre ativo (anima e mostra/esconde
            // a decoracao pela distancia do heroi); a decoracao
            // em si e filha dele, nas coordenadas locais da area
            // interna (origem no centro da praca, z=820 no mundo).
            var vidaGo = new GameObject("VilarejoVidaLote9");
            vidaGo.transform.position = MapaQuest.CentroVilarejoInterno;
            var raizGo = new GameObject("VilarejoBelezaLote9");
            raizGo.transform.SetParent(vidaGo.transform, false);
            Transform raiz = raizGo.transform;
            VilarejoVidaQuest vida = vidaGo.AddComponent<VilarejoVidaQuest>();
            vidaVilarejo = vida;
            vida.raizDecoracao = raizGo;
            vida.heroi = heroiT;
            vida.centro = MapaQuest.CentroVilarejoInterno;

            EsconderRotulosFlutuantesVilarejo();

            // Predios: MESMAS posicoes/rotacoes/escalas do
            // CriarVilarejoInterno do MapaQuest. Se um dia mudarem
            // la, mudar aqui junto (a simulacao replica a tabela).
            VestirPredioVilarejo(raiz, vida, "mercado", "MERCADO",
                new Vector3(-17f, 0f, 12f), 18f, 2.6f,
                new Color(0.88f, 0.55f, 0.22f), new Color(0.55f, 0.32f, 0.16f));
            VestirPredioVilarejo(raiz, vida, "ferreiro", "FERREIRO",
                new Vector3(17f, 0f, 12f), -18f, 2.6f,
                new Color(0.45f, 0.52f, 0.66f), new Color(0.30f, 0.30f, 0.36f));
            VestirPredioVilarejo(raiz, vida, "hospedaria", "HOSPEDARIA",
                new Vector3(-17f, 0f, -13f), 162f, 2.6f,
                new Color(0.35f, 0.55f, 0.88f), new Color(0.24f, 0.36f, 0.62f));
            VestirPredioVilarejo(raiz, vida, "taverna", "TAVERNA",
                new Vector3(17f, 0f, -13f), -162f, 2.6f,
                new Color(0.42f, 0.68f, 0.35f), new Color(0.30f, 0.48f, 0.24f));
            VestirPredioVilarejo(raiz, vida, "banco", "BANCO",
                new Vector3(-27f, 0f, -1f), 90f, 2.6f,
                new Color(0.92f, 0.75f, 0.28f), new Color(0.45f, 0.34f, 0.14f));
            VestirPredioVilarejo(raiz, vida, "casa", "SUA CASA",
                new Vector3(0f, 0f, 22f), 180f, 3.0f,
                new Color(0.85f, 0.28f, 0.20f), new Color(0.62f, 0.20f, 0.16f));
            // Canto da saia da casa (escala 3) passa do circulo
            // velho de 4,9 m: circulo um pouco maior no mesmo
            // centro. O ponto de conversa fica a 6,2 m, entao o
            // prompt continua disparando colado na porta.
            RegistrarObstaculoVilarejo(0f, 22f, 5.15f);

            CriarPracaVilarejo(raiz, vida);
            CriarLuzEPracaLote10(raiz, vida);
            CriarBarracasVilarejo(raiz);
            CriarJardimFamiliaVilarejo(raiz, vida);
            CriarDetalhesRuaVilarejo(raiz, vida);
            CriarMoradoresVilarejo(raiz, vida);

            Debug.Log("[Quest] Vilarejo Lote 9+10: " + pecasVilarejoBonito +
                      " pecas novas (teto 730), " +
                      obstaculosVilarejoBonito +
                      " obstaculos novos, 6 moradores andando, " +
                      "3 luzes pontuais sem sombra.");
            if (pecasVilarejoBonito > 730)
                Debug.LogWarning("[Quest] Vilarejo acima do " +
                                 "teto de pecas p/ Xbox.");
        }

        // A placa de madeira na fachada substitui o nome
        // flutuante acima do telhado (Rotulo_<nome> do
        // MapaQuest). Se o nome nao existir, nao faz nada.
        void EsconderRotulosFlutuantesVilarejo()
        {
            GameObject interno = GameObject.Find("VilarejoInterno");
            if (interno == null) return;
            string[] nomes = { "Rotulo_Mercado", "Rotulo_Ferreiro",
                "Rotulo_Hospedaria", "Rotulo_Taverna", "Rotulo_Banco",
                "Rotulo_Sua Casa", "Rotulo_Sair do Vilarejo" };
            foreach (Transform filho in interno.transform)
            {
                for (int i = 0; i < nomes.Length; i++)
                    if (filho.name == nomes[i])
                        filho.gameObject.SetActive(false);
            }
        }

        void RegistrarObstaculoVilarejo(float x, float z, float raio)
        {
            if (mapa == null) return;
            // Mesmo formato dos existentes: x/z do centro, y=raio.
            mapa.ObstaculosInterno.Add(new Vector3(x, raio, z));
            obstaculosVilarejoBonito++;
        }

        // Primitivo contando p/ o teto de objetos (Xbox) e com
        // sombra desligavel nas pecas pequenas/planas.
        GameObject PecaVilarejo(PrimitiveType tipo, Transform pai,
                                string nome, Vector3 pos, Vector3 escala,
                                Color cor, float emissivo = 0f,
                                Vector3 rotEuler = default(Vector3),
                                bool sombra = true)
        {
            pecasVilarejoBonito++;
            return ModelosQuest.Primitivo(tipo, pai, nome, pos, escala,
                                          cor, emissivo, rotEuler, sombra);
        }

        GameObject PecaRotVilarejo(PrimitiveType tipo, Transform pai,
                                   string nome, Vector3 pos, Vector3 escala,
                                   Color cor, float emissivo, Quaternion rot,
                                   bool sombra = true)
        {
            pecasVilarejoBonito++;
            GameObject go = ModelosQuest.Primitivo(tipo, pai, nome, pos,
                                                   escala, cor, emissivo,
                                                   Vector3.zero, sombra);
            go.transform.localRotation = rot;
            return go;
        }

        // Face voltada ao centro da praca: entre as 4 faces da
        // parede (2,6 x 2,2 vezes a escala), a de normal mais
        // alinhada ao rumo do centro. E a face que a camera
        // (sul do heroi, olhando p/ o norte) enxerga quando o
        // heroi esta no ponto de interacao.
        private FachadaVilarejo CalcularFachadaVilarejo(Vector3 centro,
                                                float rotY, float escala)
        {
            float rad = rotY * Mathf.Deg2Rad;
            Vector3 u = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
            Vector3 v = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
            Vector3 rumo = -centro;
            rumo.y = 0f;
            rumo.Normalize();
            float hx = 1.3f * escala;
            float hz = 1.1f * escala;
            Vector3[] normais = { u, -u, v, -v };
            float[] distancias = { hx, hx, hz, hz };
            float[] larguras = { 2.2f * escala, 2.2f * escala,
                                 2.6f * escala, 2.6f * escala };
            int melhor = 0;
            float melhorNota = -2f;
            for (int i = 0; i < 4; i++)
            {
                float nota = Vector3.Dot(normais[i], rumo);
                if (nota > melhorNota) { melhorNota = nota; melhor = i; }
            }
            FachadaVilarejo f;
            f.centro = centro;
            f.normal = normais[melhor];
            f.lateral = new Vector3(f.normal.z, 0f, -f.normal.x);
            f.distancia = distancias[melhor];
            f.larguraFace = larguras[melhor];
            f.rotY = Mathf.Atan2(f.normal.x, f.normal.z) * Mathf.Rad2Deg;
            return f;
        }

        // Ponto na fachada: deslocamento lateral, saida p/ fora
        // da parede e altura Y absoluta.
        Vector3 PontoFachadaVilarejo(FachadaVilarejo f, float lateral,
                                     float saida, float y)
        {
            Vector3 p = f.centro + f.lateral * lateral +
                        f.normal * (f.distancia + saida);
            p.y = y;
            return p;
        }

        // Caixa alinhada a fachada (largura = lateral, fundo =
        // normal). inclinacao gira em torno do eixo lateral
        // (toldo: positivo abaixa a borda de fora).
        GameObject CaixaFachadaVilarejo(Transform pai, FachadaVilarejo f,
                                        string nome, float lateral,
                                        float saida, float y,
                                        Vector3 escala, Color cor,
                                        float emissivo = 0f,
                                        float inclinacao = 0f,
                                        bool sombra = true)
        {
            Quaternion rot = Quaternion.AngleAxis(f.rotY, Vector3.up) *
                             Quaternion.AngleAxis(inclinacao, Vector3.right);
            return PecaRotVilarejo(PrimitiveType.Cube, pai, nome,
                PontoFachadaVilarejo(f, lateral, saida, y), escala, cor,
                emissivo, rot, sombra);
        }

        // Placa de madeira legivel: tabua escura, miolo claro,
        // faixa na cor do servico e texto fixo na frente (sem
        // billboard: quem le esta de frente p/ a fachada).
        void PlacaVilarejo(Transform pai, Vector3 pos, float rotY,
                           string texto, float largura, Color faixa)
        {
            Quaternion rot = Quaternion.AngleAxis(rotY, Vector3.up);
            Vector3 normal = rot * Vector3.forward;
            Color madeira = new Color(0.42f, 0.28f, 0.15f);
            Color miolo = new Color(0.96f, 0.88f, 0.70f);
            PecaRotVilarejo(PrimitiveType.Cube, pai, "PlacaTabua", pos,
                new Vector3(largura, 1.05f, 0.18f), madeira, 0f, rot);
            PecaRotVilarejo(PrimitiveType.Cube, pai, "PlacaMiolo",
                pos + normal * 0.10f,
                new Vector3(largura - 0.24f, 0.82f, 0.06f), miolo, 0f,
                rot, false);
            PecaRotVilarejo(PrimitiveType.Cube, pai, "PlacaFaixa",
                pos + normal * 0.12f + new Vector3(0f, 0.44f, 0f),
                new Vector3(largura - 0.24f, 0.14f, 0.05f), faixa, 0.15f,
                rot, false);
            pecasVilarejoBonito++;
            var go = new GameObject("PlacaTexto_" + texto);
            go.transform.SetParent(pai, false);
            go.transform.localPosition = pos + normal * 0.17f;
            go.transform.localRotation = rot;
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = texto;
            tm.fontSize = 64;
            // Altura da letra ~ characterSize*6,4 (fonte 64):
            // 0,09..0,105 da letra de 0,58..0,67 m na placa.
            tm.characterSize = Mathf.Min(0.105f,
                                         largura / (texto.Length * 5.4f));
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.30f, 0.18f, 0.08f);
        }

        // Veste um predio existente: saia de pedra, moldura de
        // madeira, porta/placa/janelas/toldo na face da praca,
        // chamine, lanterna e os props do servico. Tudo dentro
        // do circulo de colisao que ja existia (4,9 m), entao
        // nada novo prende o heroi na porta.
        void VestirPredioVilarejo(Transform raiz, VilarejoVidaQuest vida,
                                  string id, string placa, Vector3 centro,
                                  float rotY, float escala,
                                  Color corServico, Color corPorta)
        {
            FachadaVilarejo f = CalcularFachadaVilarejo(centro, rotY, escala);
            float alturaParede = 2.2f * escala;
            Color madeira = new Color(0.45f, 0.30f, 0.17f);
            Color pedra = new Color(0.62f, 0.62f, 0.66f);
            Color creme = new Color(0.97f, 0.91f, 0.77f);

            // Saia de pedra rente ao chao (0..0,50; o chao tem
            // topo 0,12, entao ela nasce como fundacao).
            PecaVilarejo(PrimitiveType.Cube, raiz, "Saia_" + id,
                centro + new Vector3(0f, 0.25f, 0f),
                new Vector3(2.72f * escala, 0.50f, 2.32f * escala), pedra,
                0f, new Vector3(0f, rotY, 0f));

            // Postes de canto da face + viga sob o telhado.
            float meiaFace = f.larguraFace * 0.5f - 0.18f;
            for (int lado = -1; lado <= 1; lado += 2)
                CaixaFachadaVilarejo(raiz, f, "PosteCanto_" + id,
                    lado * meiaFace, 0.05f, alturaParede * 0.5f,
                    new Vector3(0.34f, alturaParede, 0.34f), madeira);
            CaixaFachadaVilarejo(raiz, f, "Viga_" + id, 0f, 0.06f,
                alturaParede - 0.22f,
                new Vector3(f.larguraFace, 0.36f, 0.30f), madeira);

            // Porta nova na face da praca (0,12..3,22) com
            // moldura, janelinha acesa, macaneta e degrau.
            CaixaFachadaVilarejo(raiz, f, "Porta_" + id, 0f, 0.08f, 1.67f,
                new Vector3(1.70f, 3.10f, 0.14f), corPorta);
            for (int lado = -1; lado <= 1; lado += 2)
                CaixaFachadaVilarejo(raiz, f, "PortaMoldura_" + id,
                    lado * 0.96f, 0.10f, 1.72f,
                    new Vector3(0.22f, 3.30f, 0.22f), madeira);
            CaixaFachadaVilarejo(raiz, f, "PortaVerga_" + id, 0f, 0.10f,
                3.42f, new Vector3(2.14f, 0.24f, 0.22f), madeira);
            CaixaFachadaVilarejo(raiz, f, "PortaJanela_" + id, 0f, 0.17f,
                2.62f, new Vector3(0.62f, 0.72f, 0.05f),
                new Color(1f, 0.88f, 0.52f), 0.8f, 0f, false);
            PecaVilarejo(PrimitiveType.Sphere, raiz, "Macaneta_" + id,
                PontoFachadaVilarejo(f, 0.62f, 0.22f, 1.62f),
                new Vector3(0.17f, 0.17f, 0.17f),
                new Color(0.95f, 0.76f, 0.28f), 0.35f,
                Vector3.zero, false);
            CaixaFachadaVilarejo(raiz, f, "Degrau_" + id, 0f, 0.55f, 0.17f,
                new Vector3(2.30f, 0.22f, 0.95f), pedra);

            // Toldo sobre a porta (sem poste: nao entra no
            // caminho) na cor do servico; mercado ganha listras.
            CaixaFachadaVilarejo(raiz, f, "Toldo_" + id, 0f, 0.85f, 3.68f,
                new Vector3(3.60f, 0.13f, 1.85f), corServico, 0f, 20f);
            if (id == "mercado")
                for (int i = -1; i <= 1; i++)
                    CaixaFachadaVilarejo(raiz, f, "ToldoListra", i * 1.20f,
                        0.87f, 3.72f, new Vector3(0.58f, 0.15f, 1.85f),
                        creme, 0f, 20f, false);
            for (int lado = -1; lado <= 1; lado += 2)
                CaixaFachadaVilarejo(raiz, f, "ToldoApoio_" + id,
                    lado * 1.55f, 0.42f, 3.28f,
                    new Vector3(0.14f, 0.14f, 1.05f), madeira, 0f, -32f,
                    false);

            // Placa legivel acima do toldo (3,90..4,95).
            float larguraPlaca = Mathf.Min(5.0f, 1.1f + placa.Length * 0.42f);
            PlacaVilarejo(raiz, PontoFachadaVilarejo(f, 0f, 0.16f, 4.42f),
                          f.rotY, placa, larguraPlaca, corServico);

            // Janelas com veneziana e floreira dos dois lados.
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float lat = lado * (meiaFace - 0.80f);
                CaixaFachadaVilarejo(raiz, f, "JanelaMoldura_" + id, lat,
                    0.07f, 2.75f, new Vector3(1.18f, 1.38f, 0.12f), creme);
                CaixaFachadaVilarejo(raiz, f, "JanelaVidro_" + id, lat,
                    0.14f, 2.75f, new Vector3(0.96f, 1.16f, 0.06f),
                    new Color(1f, 0.89f, 0.55f), 0.75f, 0f, false);
                CaixaFachadaVilarejo(raiz, f, "JanelaCruzV_" + id, lat,
                    0.18f, 2.75f, new Vector3(0.09f, 1.16f, 0.04f),
                    madeira, 0f, 0f, false);
                CaixaFachadaVilarejo(raiz, f, "JanelaCruzH_" + id, lat,
                    0.18f, 2.75f, new Vector3(0.96f, 0.09f, 0.04f),
                    madeira, 0f, 0f, false);
                for (int v = -1; v <= 1; v += 2)
                    CaixaFachadaVilarejo(raiz, f, "Veneziana_" + id,
                        lat + v * 0.78f, 0.09f, 2.75f,
                        new Vector3(0.36f, 1.32f, 0.08f), corServico,
                        0f, 0f, false);
                CaixaFachadaVilarejo(raiz, f, "Floreira_" + id, lat, 0.30f,
                    1.94f, new Vector3(1.24f, 0.28f, 0.36f), madeira);
                for (int flor = 0; flor < 2; flor++)
                    PecaVilarejo(PrimitiveType.Sphere, raiz, "FlorJanela",
                        PontoFachadaVilarejo(f, lat - 0.20f + flor * 0.40f, 0.32f,
                                             2.16f),
                        new Vector3(0.30f, 0.26f, 0.30f),
                        flor == 0 ? new Color(0.95f, 0.45f, 0.55f)
                                  : new Color(0.98f, 0.72f, 0.30f),
                        0.25f, Vector3.zero, false);
            }

            // Lanterna acesa ao lado da porta.
            PecaVilarejo(PrimitiveType.Sphere, raiz, "Lanterna_" + id,
                PontoFachadaVilarejo(f, 1.18f, 0.42f, 3.05f),
                new Vector3(0.34f, 0.40f, 0.34f),
                new Color(1f, 0.86f, 0.50f), 1.1f, Vector3.zero, false);
            CaixaFachadaVilarejo(raiz, f, "LanternaBraco_" + id, 1.18f,
                0.18f, 3.34f, new Vector3(0.10f, 0.10f, 0.48f), madeira,
                0f, 0f, false);

            // Chamine atravessando o telhado + remate dourado no
            // topo (casa da familia ja tem o coracao grande la).
            Vector3 chamine = centro + f.lateral * (1.55f * escala * 0.62f) -
                              f.normal * (0.55f * escala);
            float topoParede = alturaParede;
            float alturaTelhado = 1.5f * escala;
            PecaVilarejo(PrimitiveType.Cube, raiz, "Chamine_" + id,
                chamine + new Vector3(0f, topoParede + alturaTelhado * 0.62f, 0f),
                new Vector3(0.78f, 2.30f, 0.78f),
                new Color(0.72f, 0.42f, 0.34f), 0f,
                new Vector3(0f, rotY, 0f));
            PecaVilarejo(PrimitiveType.Cube, raiz, "ChamineTampa_" + id,
                chamine + new Vector3(0f, topoParede + alturaTelhado * 0.62f + 1.22f, 0f),
                new Vector3(1.02f, 0.20f, 1.02f), pedra, 0f,
                new Vector3(0f, rotY, 0f));
            if (id != "casa")
                PecaVilarejo(PrimitiveType.Sphere, raiz, "Remate_" + id,
                    centro + new Vector3(0f, topoParede + alturaTelhado + 0.18f, 0f),
                    new Vector3(0.42f, 0.42f, 0.42f),
                    new Color(0.95f, 0.76f, 0.28f), 0.45f,
                    Vector3.zero, false);

            // FBX futuro do prop do servico (mesmo mecanismo dos
            // marcos/herois): se existir em Resources/Modelos3D/
            // Vilarejo/Prop_<Id>.fbx ele entra ao lado da porta e
            // os props provisorios daquele servico nao nascem.
            string nomeProp = "Prop_" + char.ToUpper(id[0]) + id.Substring(1);
            GameObject modelo = ModelosQuest.TentarModelo(
                "Modelos3D/Vilarejo/" + nomeProp, 2.4f, nomeProp);
            if (modelo != null)
            {
                pecasVilarejoBonito++;
                modelo.transform.SetParent(raiz, false);
                modelo.transform.localPosition =
                    PontoFachadaVilarejo(f, -2.05f, 1.05f, 0.12f);
                modelo.transform.localRotation =
                    Quaternion.AngleAxis(f.rotY, Vector3.up);
                return;
            }
            CriarPropsServicoVilarejo(raiz, vida, id, f, corServico);
        }

        GameObject ConeVilarejo(Transform pai, string nome, Vector3 pos,
                                float raio, float altura, Color cor,
                                int segmentos = 12, float emissivo = 0f)
        {
            pecasVilarejoBonito++;
            return ModelosQuest.Cone(pai, nome, pos, raio, altura, cor,
                                     segmentos, emissivo);
        }

        void BarrilVilarejo(Transform pai, FachadaVilarejo f, float lateral,
                            float saida, Color cor)
        {
            // Cilindro: scaleY 0,55 = altura 1,10 (base 0,12).
            PecaVilarejo(PrimitiveType.Cylinder, pai, "Barril",
                PontoFachadaVilarejo(f, lateral, saida, 0.67f),
                new Vector3(0.74f, 0.55f, 0.74f), cor);
            for (int i = 0; i < 1; i++)
                PecaVilarejo(PrimitiveType.Cylinder, pai, "BarrilAro",
                    PontoFachadaVilarejo(f, lateral, saida, 0.67f),
                    new Vector3(0.78f, 0.05f, 0.78f),
                    new Color(0.32f, 0.26f, 0.20f), 0f, Vector3.zero, false);
        }

        void CaixaMadeiraVilarejo(Transform pai, FachadaVilarejo f,
                                  float lateral, float saida, float yBase,
                                  float tamanho, float giroExtra)
        {
            Quaternion rot = Quaternion.AngleAxis(f.rotY + giroExtra,
                                                 Vector3.up);
            PecaRotVilarejo(PrimitiveType.Cube, pai, "CaixaMadeira",
                PontoFachadaVilarejo(f, lateral, saida, yBase + tamanho * 0.5f),
                new Vector3(tamanho, tamanho, tamanho),
                new Color(0.66f, 0.48f, 0.29f), 0f, rot);
            PecaRotVilarejo(PrimitiveType.Cube, pai, "CaixaTampa",
                PontoFachadaVilarejo(f, lateral, saida, yBase + tamanho + 0.04f),
                new Vector3(tamanho * 1.06f, 0.09f, tamanho * 1.06f),
                new Color(0.52f, 0.36f, 0.20f), 0f, rot, false);
        }

        // Props provisorios de cada servico, todos dentro do
        // circulo de colisao do predio (sem prender o heroi).
        void CriarPropsServicoVilarejo(Transform raiz, VilarejoVidaQuest vida,
                                       string id, FachadaVilarejo f,
                                       Color corServico)
        {
            Color madeira = new Color(0.52f, 0.36f, 0.20f);
            Color pedra = new Color(0.62f, 0.62f, 0.66f);
            if (id == "mercado")
            {
                CaixaMadeiraVilarejo(raiz, f, -2.00f, 0.80f, 0.12f, 0.95f, 8f);
                CaixaMadeiraVilarejo(raiz, f, -1.95f, 0.82f, 1.16f, 0.72f, -14f);
                BarrilVilarejo(raiz, f, 2.08f, 0.72f,
                               new Color(0.60f, 0.42f, 0.24f));
                for (int i = 0; i < 2; i++)
                    PecaVilarejo(PrimitiveType.Sphere, raiz, "FrutaCaixa",
                        PontoFachadaVilarejo(f, -2.12f + i * 0.36f, 0.82f,
                                             2.02f),
                        new Vector3(0.30f, 0.30f, 0.30f),
                        i == 1 ? new Color(0.95f, 0.55f, 0.20f)
                               : new Color(0.85f, 0.25f, 0.22f),
                        0.15f, Vector3.zero, false);
                for (int lado = -1; lado <= 1; lado += 2)
                    PecaVilarejo(PrimitiveType.Sphere, raiz, "SacoGraos",
                        PontoFachadaVilarejo(f, lado * 1.38f, 1.08f, 0.42f),
                        new Vector3(0.72f, 0.62f, 0.72f),
                        new Color(0.80f, 0.68f, 0.45f));
            }
            else if (id == "ferreiro")
            {
                // Bigorna + espada no tronco + forja com brasa viva.
                CaixaFachadaVilarejo(raiz, f, "BigornaBase", -1.95f, 0.95f,
                    0.50f, new Vector3(0.58f, 0.76f, 0.58f), madeira);
                CaixaFachadaVilarejo(raiz, f, "BigornaTopo", -1.95f, 0.95f,
                    1.04f, new Vector3(1.18f, 0.34f, 0.46f),
                    new Color(0.42f, 0.45f, 0.52f), 0.10f);
                GameObject chifre = ConeVilarejo(raiz, "BigornaChifre",
                    PontoFachadaVilarejo(f, -2.52f, 0.95f, 1.04f),
                    0.20f, 0.62f, new Color(0.42f, 0.45f, 0.52f), 8);
                chifre.transform.localRotation =
                    Quaternion.AngleAxis(f.rotY, Vector3.up) *
                    Quaternion.AngleAxis(90f, Vector3.forward);
                PecaVilarejo(PrimitiveType.Cylinder, raiz, "TroncoEspada",
                    PontoFachadaVilarejo(f, -1.22f, 1.18f, 0.42f),
                    new Vector3(0.62f, 0.30f, 0.62f), madeira);
                CaixaFachadaVilarejo(raiz, f, "EspadaLamina", -1.22f, 1.18f,
                    1.28f, new Vector3(0.10f, 1.05f, 0.20f),
                    new Color(0.85f, 0.90f, 0.98f), 0.35f, 14f, false);
                CaixaFachadaVilarejo(raiz, f, "Forja", 2.02f, 0.82f, 0.62f,
                    new Vector3(1.28f, 1.00f, 0.98f), pedra);
                GameObject brasa = PecaVilarejo(PrimitiveType.Sphere, raiz,
                    "ForjaBrasa", PontoFachadaVilarejo(f, 2.02f, 0.86f, 1.18f),
                    new Vector3(0.88f, 0.40f, 0.66f),
                    new Color(1f, 0.45f, 0.12f), 1.2f, Vector3.zero, false);
                vida.brasa = brasa.transform;
                vida.brasaEscalaBase = brasa.transform.localScale;
                GameObject coifa = ConeVilarejo(raiz, "ForjaCoifa",
                    PontoFachadaVilarejo(f, 2.02f, 0.82f, 1.72f),
                    0.98f, 0.78f, new Color(0.35f, 0.33f, 0.38f), 4);
                coifa.transform.localRotation =
                    Quaternion.AngleAxis(f.rotY + 45f, Vector3.up);
                PecaVilarejo(PrimitiveType.Cylinder, raiz, "ForjaCano",
                    PontoFachadaVilarejo(f, 2.02f, 0.82f, 2.78f),
                    new Vector3(0.34f, 0.34f, 0.34f),
                    new Color(0.35f, 0.33f, 0.38f));
                BarrilVilarejo(raiz, f, 1.18f, 1.22f,
                               new Color(0.45f, 0.34f, 0.22f));
            }
            else if (id == "hospedaria")
            {
                // Banco de espera + vasos com arbusto florido.
                CaixaFachadaVilarejo(raiz, f, "BancoEspera", -1.92f, 0.88f,
                    0.66f, new Vector3(1.70f, 0.16f, 0.58f), madeira);
                for (int lado = -1; lado <= 1; lado += 2)
                    CaixaFachadaVilarejo(raiz, f, "BancoEsperaPe",
                        -1.92f + lado * 0.68f, 0.88f, 0.36f,
                        new Vector3(0.16f, 0.48f, 0.50f), madeira);
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    PecaVilarejo(PrimitiveType.Cylinder, raiz, "Vaso",
                        PontoFachadaVilarejo(f, lado * 2.18f, 0.62f, 0.42f),
                        new Vector3(0.66f, 0.30f, 0.66f),
                        new Color(0.78f, 0.42f, 0.28f));
                    PecaVilarejo(PrimitiveType.Sphere, raiz, "ArbustoVaso",
                        PontoFachadaVilarejo(f, lado * 2.18f, 0.62f, 0.92f),
                        new Vector3(0.78f, 0.66f, 0.78f),
                        new Color(0.30f, 0.62f, 0.32f));
                    PecaVilarejo(PrimitiveType.Sphere, raiz, "FlorVaso",
                        PontoFachadaVilarejo(f, lado * 2.02f, 0.88f, 1.14f),
                        new Vector3(0.26f, 0.26f, 0.26f),
                        new Color(0.55f, 0.70f, 1f), 0.3f,
                        Vector3.zero, false);
                }
            }
            else if (id == "taverna")
            {
                BarrilVilarejo(raiz, f, -2.08f, 0.72f,
                               new Color(0.58f, 0.40f, 0.23f));
                BarrilVilarejo(raiz, f, -1.38f, 1.12f,
                               new Color(0.64f, 0.45f, 0.26f));
                CaixaMadeiraVilarejo(raiz, f, -2.02f, 1.28f, 0.12f, 0.78f, 18f);
                // Mesinha redonda com canecas.
                PecaVilarejo(PrimitiveType.Cylinder, raiz, "MesaTaverna",
                    PontoFachadaVilarejo(f, 1.95f, 1.05f, 1.04f),
                    new Vector3(1.18f, 0.07f, 1.18f), madeira);
                PecaVilarejo(PrimitiveType.Cylinder, raiz, "MesaPe",
                    PontoFachadaVilarejo(f, 1.95f, 1.05f, 0.56f),
                    new Vector3(0.20f, 0.44f, 0.20f), madeira);
                for (int i = 0; i < 2; i++)
                    PecaVilarejo(PrimitiveType.Cylinder, raiz, "Caneca",
                        PontoFachadaVilarejo(f, 1.72f + i * 0.48f, 1.02f,
                                             1.24f),
                        new Vector3(0.24f, 0.13f, 0.24f),
                        new Color(0.85f, 0.70f, 0.35f), 0.15f,
                        Vector3.zero, false);
            }
            else if (id == "banco")
            {
                // Colunas douradas, pilha de moedas e moeda grande.
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    PecaVilarejo(PrimitiveType.Cylinder, raiz, "ColunaBanco",
                        PontoFachadaVilarejo(f, lado * 2.38f, 0.78f, 2.02f),
                        new Vector3(0.54f, 1.90f, 0.54f),
                        new Color(0.94f, 0.90f, 0.80f));
                    CaixaFachadaVilarejo(raiz, f, "ColunaCapitel",
                        lado * 2.38f, 0.78f, 4.02f,
                        new Vector3(0.82f, 0.24f, 0.82f), corServico, 0.2f);
                    CaixaFachadaVilarejo(raiz, f, "ColunaBase",
                        lado * 2.38f, 0.78f, 0.28f,
                        new Vector3(0.82f, 0.32f, 0.82f), corServico, 0.2f);
                }
                for (int i = 0; i < 3; i++)
                    PecaVilarejo(PrimitiveType.Cylinder, raiz, "PilhaMoedas",
                        PontoFachadaVilarejo(f, -1.62f, 0.95f,
                                             0.21f + i * 0.18f),
                        new Vector3(0.58f - i * 0.07f, 0.09f,
                                    0.58f - i * 0.07f),
                        new Color(0.98f, 0.80f, 0.28f), 0.45f,
                        Vector3.zero, false);
                Quaternion rotMoeda =
                    Quaternion.AngleAxis(f.rotY, Vector3.up) *
                    Quaternion.AngleAxis(90f, Vector3.right);
                PecaRotVilarejo(PrimitiveType.Cylinder, raiz, "MoedaGrande",
                    PontoFachadaVilarejo(f, 1.66f, 0.42f, 1.30f),
                    new Vector3(1.00f, 0.10f, 1.00f),
                    new Color(0.98f, 0.80f, 0.28f), 0.5f, rotMoeda, false);
                PecaRotVilarejo(PrimitiveType.Cylinder, raiz, "MoedaMiolo",
                    PontoFachadaVilarejo(f, 1.66f, 0.54f, 1.30f),
                    new Vector3(0.68f, 0.06f, 0.68f),
                    new Color(1f, 0.90f, 0.50f), 0.6f, rotMoeda, false);
                // Frontao triangular acima da placa.
                GameObject frontao = ConeVilarejo(raiz, "FrontaoBanco",
                    PontoFachadaVilarejo(f, 0f, 0.20f, 4.98f),
                    1f, 0.85f, corServico, 4, 0.15f);
                frontao.transform.localScale = new Vector3(4.6f, 0.85f, 0.55f);
                frontao.transform.localRotation =
                    Quaternion.AngleAxis(f.rotY, Vector3.up);
            }
            else if (id == "casa")
            {
                // Arbustos floridos, tapete de boas-vindas e
                // casinha de passarinho (casa da familia).
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    PecaVilarejo(PrimitiveType.Sphere, raiz, "ArbustoCasa",
                        PontoFachadaVilarejo(f, lado * 2.35f, 0.70f, 0.62f),
                        new Vector3(1.05f, 0.90f, 0.95f),
                        new Color(0.30f, 0.64f, 0.33f));
                    for (int i = 0; i < 2; i++)
                        PecaVilarejo(PrimitiveType.Sphere, raiz, "FlorArbusto",
                            PontoFachadaVilarejo(f,
                                lado * (2.12f + i * 0.42f), 1.08f,
                                0.82f + i * 0.22f),
                            new Vector3(0.26f, 0.26f, 0.26f),
                            new Color(0.95f, 0.45f, 0.55f), 0.3f,
                            Vector3.zero, false);
                }
                CaixaFachadaVilarejo(raiz, f, "TapeteCasa", 0f, 1.28f, 0.16f,
                    new Vector3(1.90f, 0.07f, 0.95f),
                    new Color(0.78f, 0.24f, 0.22f), 0f, 0f, false);
                PecaVilarejo(PrimitiveType.Cylinder, raiz, "PostePassarinho",
                    PontoFachadaVilarejo(f, 3.05f, 1.35f, 1.22f),
                    new Vector3(0.16f, 1.10f, 0.16f), madeira);
                CaixaFachadaVilarejo(raiz, f, "CasinhaPassarinho", 3.05f,
                    1.35f, 2.62f, new Vector3(0.72f, 0.66f, 0.72f),
                    new Color(0.92f, 0.72f, 0.35f));
                GameObject telhadinho = ConeVilarejo(raiz, "TelhadoPassarinho",
                    PontoFachadaVilarejo(f, 3.05f, 1.35f, 2.95f),
                    0.62f, 0.48f, new Color(0.85f, 0.28f, 0.20f), 4);
                telhadinho.transform.localRotation =
                    Quaternion.AngleAxis(f.rotY + 45f, Vector3.up);
                PecaVilarejo(PrimitiveType.Sphere, raiz, "BuracoPassarinho",
                    PontoFachadaVilarejo(f, 3.05f, 1.74f, 2.68f),
                    new Vector3(0.24f, 0.24f, 0.12f),
                    new Color(0.16f, 0.12f, 0.10f), 0f, Vector3.zero, false);
            }
        }

        // Praca: aneis no calcamento, fonte com agua de verdade
        // e jatos, bancos nas diagonais, chapeu nos lampioes e
        // bandeirinhas entre eles.
        void CriarPracaVilarejo(Transform raiz, VilarejoVidaQuest vida)
        {
            pecasVilarejoBonito++;
            ModelosQuest.AnelTextura(raiz, "AnelPracaFonte", Vector3.zero,
                3.55f, 4.05f, 0.215f, "calcamento", 2.5f,
                new Color(0.98f, 0.84f, 0.52f));
            pecasVilarejoBonito++;
            ModelosQuest.AnelTextura(raiz, "AnelPracaBorda", Vector3.zero,
                7.85f, 8.35f, 0.212f, "calcamento", 2.5f,
                new Color(0.85f, 0.62f, 0.42f));

            // Fonte: pedras da borda, agua ACIMA da base velha
            // (topo 1,59 > 1,50), cuba alta sobre o pilar velho
            // (topo 3,90) e gotas em arco animadas no componente.
            for (int i = 0; i < 8; i++)
            {
                float rad = i * Mathf.PI * 2f / 8f;
                PecaVilarejo(PrimitiveType.Sphere, raiz, "FontePedraBorda",
                    new Vector3(Mathf.Cos(rad) * 2.62f, 1.52f,
                                Mathf.Sin(rad) * 2.62f),
                    new Vector3(0.66f, 0.52f, 0.66f),
                    i % 2 == 0 ? new Color(0.74f, 0.76f, 0.80f)
                               : new Color(0.64f, 0.66f, 0.72f));
            }
            pecasVilarejoBonito++;
            GameObject agua = ModelosQuest.PrimitivoTextura(
                PrimitiveType.Cylinder, raiz, "FonteAguaNova",
                new Vector3(0f, 1.52f, 0f), new Vector3(4.85f, 0.07f, 4.85f),
                "agua", 3f, new Color(0.80f, 0.95f, 1f), 0.25f, null, 0.8f);
            vida.aguaFonte = agua.transform;
            for (int i = 0; i < 2; i++)
            {
                GameObject anel = PecaVilarejo(PrimitiveType.Cylinder, raiz,
                    "FonteRespingo", new Vector3(0f, 1.60f, 0f),
                    new Vector3(1.50f, 0.03f, 1.50f),
                    new Color(0.85f, 0.97f, 1f), 0.5f, Vector3.zero, false);
                vida.aneisFonte.Add(anel.transform);
            }
            PecaVilarejo(PrimitiveType.Cylinder, raiz, "FonteCuba",
                new Vector3(0f, 3.98f, 0f), new Vector3(2.25f, 0.16f, 2.25f),
                new Color(0.74f, 0.76f, 0.80f));
            PecaVilarejo(PrimitiveType.Cylinder, raiz, "FonteCubaBorda",
                new Vector3(0f, 4.10f, 0f), new Vector3(2.48f, 0.07f, 2.48f),
                new Color(0.64f, 0.66f, 0.72f));
            pecasVilarejoBonito++;
            ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder, raiz,
                "FonteCubaAgua", new Vector3(0f, 4.16f, 0f),
                new Vector3(2.00f, 0.05f, 2.00f), "agua", 2f,
                new Color(0.80f, 0.95f, 1f), 0.25f, null, 0.8f);
            PecaVilarejo(PrimitiveType.Sphere, raiz, "FonteEsferaDourada",
                new Vector3(0f, 4.52f, 0f), new Vector3(0.44f, 0.44f, 0.44f),
                new Color(0.95f, 0.76f, 0.28f), 0.55f, Vector3.zero, false);
            for (int i = 0; i < 10; i++)
            {
                GameObject gota = PecaVilarejo(PrimitiveType.Sphere, raiz,
                    "FonteGota", new Vector3(0f, 4.30f, 0f),
                    new Vector3(0.17f, 0.24f, 0.17f),
                    new Color(0.65f, 0.90f, 1f), 0.45f, Vector3.zero, false);
                vida.gotasFonte.Add(gota.transform);
            }

            // Bancos nas diagonais (caminhos cardeais livres),
            // olhando p/ a fonte; obstaculo pequeno registrado.
            for (int i = 0; i < 4; i++)
            {
                float rad = (45f + i * 90f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 4.45f, 0f,
                                          Mathf.Sin(rad) * 4.45f);
                float rotY = Mathf.Atan2(-pos.x, -pos.z) * Mathf.Rad2Deg;
                Quaternion rot = Quaternion.AngleAxis(rotY, Vector3.up);
                Vector3 frente = rot * Vector3.forward;
                Vector3 lateral = rot * Vector3.right;
                Color madeira = new Color(0.55f, 0.38f, 0.22f);
                PecaRotVilarejo(PrimitiveType.Cube, raiz, "BancoPracaAssento",
                    pos + new Vector3(0f, 0.70f, 0f),
                    new Vector3(1.90f, 0.16f, 0.62f), madeira, 0f, rot);
                PecaRotVilarejo(PrimitiveType.Cube, raiz, "BancoPracaEncosto",
                    pos - frente * 0.30f + new Vector3(0f, 1.14f, 0f),
                    new Vector3(1.90f, 0.55f, 0.12f), madeira, 0f, rot);
                for (int lado = -1; lado <= 1; lado += 2)
                    PecaRotVilarejo(PrimitiveType.Cube, raiz, "BancoPracaPe",
                        pos + lateral * (lado * 0.78f) +
                            new Vector3(0f, 0.41f, 0f),
                        new Vector3(0.16f, 0.42f, 0.54f),
                        new Color(0.38f, 0.36f, 0.40f), 0f, rot);
                RegistrarObstaculoVilarejo(pos.x, pos.z, 0.85f);
            }

            // Lampioes: chapeu cobrindo a ponta do poste velho
            // (5,10), remate dourado e obstaculo fino do poste.
            Vector3[] toposLampiao = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float rad = (22f + i * 45f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 10.5f, 0f,
                                          Mathf.Sin(rad) * 10.5f);
                ConeVilarejo(raiz, "LampiaoChapeu",
                    pos + new Vector3(0f, 4.62f, 0f), 0.58f, 0.75f,
                    new Color(0.30f, 0.28f, 0.34f), 10);
                PecaVilarejo(PrimitiveType.Sphere, raiz, "LampiaoRemate",
                    pos + new Vector3(0f, 5.48f, 0f),
                    new Vector3(0.26f, 0.26f, 0.26f),
                    new Color(0.95f, 0.76f, 0.28f), 0.5f,
                    Vector3.zero, false);
                RegistrarObstaculoVilarejo(pos.x, pos.z, 0.38f);
                toposLampiao[i] = pos + new Vector3(0f, 4.35f, 0f);
            }

            // Bandeirinhas entre lampioes vizinhos (fundo da
            // barriga a ~3,93 e ponta a ~3,35: acima da cabeca).
            Color[] coresFesta = { new Color(0.90f, 0.35f, 0.30f),
                new Color(0.98f, 0.78f, 0.28f), new Color(0.35f, 0.65f, 0.95f),
                new Color(0.45f, 0.80f, 0.42f) };
            for (int i = 0; i < 8; i++)
            {
                Vector3 a = toposLampiao[i];
                Vector3 b = toposLampiao[(i + 1) % 8];
                Vector3 direcao = b - a;
                direcao.y = 0f;
                direcao.Normalize();
                float rotY = Mathf.Atan2(-direcao.z, direcao.x) *
                             Mathf.Rad2Deg;
                for (int j = 0; j < 3; j++)
                {
                    float t = (j + 1) / 4f;
                    Vector3 pos = Vector3.Lerp(a, b, t);
                    pos.y -= Mathf.Sin(t * Mathf.PI) * 0.42f;
                    GameObject flag = ConeVilarejo(raiz, "Bandeirinha",
                        pos, 0.30f, 0.58f, coresFesta[(i + j) % 4], 6, 0.12f);
                    flag.transform.localScale = new Vector3(0.60f, 0.58f, 0.16f);
                    flag.transform.localRotation =
                        Quaternion.AngleAxis(rotY, Vector3.up) *
                        Quaternion.AngleAxis(180f, Vector3.right);
                    vida.bandeirinhas.Add(flag.transform);
                    vida.eixosBandeirinha.Add(direcao);
                    vida.rotacoesBandeirinha.Add(flag.transform.localRotation);
                    vida.fasesBandeirinha.Add((i * 3 + j) * 0.7f);
                }
            }
        }

        // Lote 10: praca mais estilosa sem gastar nas casinhas
        // (viram 3D do Edlu): luz quente de verdade (3 pontuais
        // SEM sombra -- custo contido no Xbox, somem junto com a
        // decoracao fora do vilarejo), mosaico dourado no
        // calcamento, floreiras nas diagonais, luzinhas de festa
        // entre os lampioes e placa de direcoes na rua sul.
        // Nada novo bloqueia caminho cardeal nem anel de morador
        // (r 5,45/5,95): mosaico e plano (r 6,9), floreira fica na
        // diagonal (r 7,7, fora dos caminhos de 4,4 m).
        void CriarLuzEPracaLote10(Transform raiz, VilarejoVidaQuest vida)
        {
            // Mosaico: 16 pedras planas alternadas em volta da fonte
            for (int i = 0; i < 16; i++)
            {
                float rad = i * Mathf.PI * 2f / 16f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 6.9f, 0.225f,
                                          Mathf.Sin(rad) * 6.9f);
                PecaVilarejo(PrimitiveType.Cylinder, raiz, "PracaMosaico",
                    pos, new Vector3(0.90f, 0.035f, 0.58f),
                    i % 2 == 0 ? new Color(0.88f, 0.66f, 0.28f)
                               : new Color(0.42f, 0.32f, 0.22f),
                    i % 2 == 0 ? 0.18f : 0f,
                    new Vector3(0f, -rad * Mathf.Rad2Deg, 0f), false);
            }
            // Floreiras nas 4 diagonais da praca
            Color[] flores = { new Color(0.92f, 0.36f, 0.34f),
                new Color(0.98f, 0.78f, 0.30f),
                new Color(0.95f, 0.58f, 0.78f) };
            for (int i = 0; i < 4; i++)
            {
                float rad = (45f + i * 90f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 7.7f, 0f,
                                          Mathf.Sin(rad) * 7.7f);
                float rotY = -rad * Mathf.Rad2Deg;
                PecaVilarejo(PrimitiveType.Cube, raiz, "FloreiraPraca",
                    pos + new Vector3(0f, 0.42f, 0f),
                    new Vector3(1.55f, 0.62f, 0.82f),
                    new Color(0.50f, 0.34f, 0.20f), 0f,
                    new Vector3(0f, rotY, 0f));
                PecaVilarejo(PrimitiveType.Cube, raiz, "FloreiraTerra",
                    pos + new Vector3(0f, 0.76f, 0f),
                    new Vector3(1.40f, 0.10f, 0.68f),
                    new Color(0.30f, 0.42f, 0.24f), 0f,
                    new Vector3(0f, rotY, 0f), false);
                Vector3 lateral = new Vector3(Mathf.Sin(rad), 0f,
                                              -Mathf.Cos(rad));
                for (int j = -1; j <= 1; j++)
                    PecaVilarejo(PrimitiveType.Sphere, raiz,
                        "FloreiraFlor",
                        pos + lateral * (j * 0.48f) +
                            new Vector3(0f, 0.98f, 0f),
                        new Vector3(0.36f, 0.32f, 0.36f),
                        flores[(i + j + 1) % 3], 0.22f,
                        Vector3.zero, false);
                RegistrarObstaculoVilarejo(pos.x, pos.z, 0.80f);
            }
            // Luzinhas de festa entre lampioes vizinhos (mesma
            // catenaria das bandeirinhas, um pouco abaixo delas)
            for (int i = 0; i < 8; i++)
            {
                float radA = (22f + i * 45f) * Mathf.Deg2Rad;
                float radB = (22f + (i + 1) * 45f) * Mathf.Deg2Rad;
                Vector3 a = new Vector3(Mathf.Cos(radA) * 10.5f, 4.35f,
                                        Mathf.Sin(radA) * 10.5f);
                Vector3 b = new Vector3(Mathf.Cos(radB) * 10.5f, 4.35f,
                                        Mathf.Sin(radB) * 10.5f);
                for (int j = 1; j <= 2; j++)
                {
                    float t = j / 3f;
                    Vector3 pos = Vector3.Lerp(a, b, t);
                    pos.y -= Mathf.Sin(t * Mathf.PI) * 0.42f + 0.34f;
                    PecaVilarejo(PrimitiveType.Sphere, raiz,
                        "LuzinhaFesta", pos,
                        new Vector3(0.20f, 0.24f, 0.20f),
                        new Color(1f, 0.82f, 0.45f), 1.15f,
                        Vector3.zero, false);
                }
            }
            // Placa de direcoes na rua sul (fora do caminho de
            // 4,4 m, antes do arco de saida): texto uma vez so,
            // virado p/ quem entra (camera ao sul).
            Vector3 placaPos = new Vector3(3.25f, 0f, -17.5f);
            PecaVilarejo(PrimitiveType.Cylinder, raiz, "PlacaDirecaoPoste",
                placaPos + new Vector3(0f, 1.60f, 0f),
                new Vector3(0.22f, 1.60f, 0.22f),
                new Color(0.44f, 0.30f, 0.18f));
            PecaVilarejo(PrimitiveType.Sphere, raiz, "PlacaDirecaoRemate",
                placaPos + new Vector3(0f, 3.32f, 0f),
                new Vector3(0.30f, 0.30f, 0.30f),
                new Color(0.92f, 0.70f, 0.28f), 0.45f,
                Vector3.zero, false);
            string[] destinos = { "PRACA", "MERCADO", "SAIDA" };
            Color[] faixasDestino = { new Color(0.88f, 0.66f, 0.28f),
                new Color(0.88f, 0.45f, 0.25f),
                new Color(0.42f, 0.68f, 0.35f) };
            float[] girosDestino = { -18f, 14f, 0f };
            for (int i = 0; i < 3; i++)
            {
                float y = 2.92f - i * 0.56f;
                Quaternion rot = Quaternion.AngleAxis(
                    180f + girosDestino[i], Vector3.up);
                Vector3 normal = rot * Vector3.forward;
                Vector3 centro = placaPos + new Vector3(0f, y, 0f);
                PecaRotVilarejo(PrimitiveType.Cube, raiz,
                    "PlacaDirecaoTabua", centro,
                    new Vector3(2.15f, 0.46f, 0.10f),
                    new Color(0.52f, 0.36f, 0.20f), 0f, rot);
                PecaRotVilarejo(PrimitiveType.Cube, raiz,
                    "PlacaDirecaoFaixa",
                    centro + normal * 0.06f + new Vector3(0f, 0.16f, 0f),
                    new Vector3(2.15f, 0.10f, 0.04f),
                    faixasDestino[i], 0.18f, rot, false);
                pecasVilarejoBonito++;
                var go = new GameObject("PlacaDirecaoTexto_" + destinos[i]);
                go.transform.SetParent(raiz, false);
                go.transform.localPosition = centro + normal * 0.09f -
                    new Vector3(0f, 0.03f, 0f);
                go.transform.localRotation = rot;
                TextMesh tm = go.AddComponent<TextMesh>();
                tm.text = destinos[i];
                tm.fontSize = 64;
                tm.characterSize = 0.062f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = new Color(0.98f, 0.92f, 0.76f);
            }
            RegistrarObstaculoVilarejo(placaPos.x, placaPos.z, 0.38f);

            // Luz quente de verdade: fonte, mercado e saida.
            // Sem sombra (custo), tremulacao leve no componente.
            CriarLuzVilarejo(raiz, vida, new Vector3(0f, 5.3f, 0f),
                             new Color(1f, 0.84f, 0.58f), 0.65f, 18f);
            CriarLuzVilarejo(raiz, vida, new Vector3(-11f, 4.4f, 7.5f),
                             new Color(1f, 0.78f, 0.50f), 0.55f, 15f);
            CriarLuzVilarejo(raiz, vida, new Vector3(0f, 5.1f, -24f),
                             new Color(1f, 0.84f, 0.58f), 0.50f, 14f);
        }

        void CriarLuzVilarejo(Transform raiz, VilarejoVidaQuest vida,
                              Vector3 pos, Color cor, float intensidade,
                              float alcance)
        {
            pecasVilarejoBonito++;
            var go = new GameObject("LuzVilarejoLote10");
            go.transform.SetParent(raiz, false);
            go.transform.localPosition = pos;
            Light luz = go.AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = cor;
            luz.intensity = intensidade;
            luz.range = alcance;
            luz.shadows = LightShadows.None;
            vida.luzesVilarejo.Add(luz);
            vida.intensidadesLuzVilarejo.Add(intensidade);
        }

        // Barracas do mercado: faixa colorida, mercadoria na
        // banca e o obstaculo que faltava (antes o heroi
        // atravessava a barraca p/ falar com o mercado).
        void CriarBarracasVilarejo(Transform raiz)
        {
            Color[] faixas = { new Color(0.88f, 0.45f, 0.25f),
                               new Color(0.35f, 0.62f, 0.90f),
                               new Color(0.45f, 0.78f, 0.40f) };
            Color[] mercadorias = { new Color(0.88f, 0.28f, 0.24f),
                new Color(0.98f, 0.62f, 0.22f), new Color(0.55f, 0.82f, 0.35f),
                new Color(0.95f, 0.82f, 0.35f) };
            for (int i = 0; i < 3; i++)
            {
                float x = -11f + i * 5.5f;
                PecaVilarejo(PrimitiveType.Cube, raiz, "BarracaFaixa",
                    new Vector3(x, 1.32f, 6.42f),
                    new Vector3(3.05f, 0.58f, 0.10f), faixas[i], 0.08f,
                    Vector3.zero, false);
                for (int j = 0; j < 4; j++)
                    PecaVilarejo(PrimitiveType.Sphere, raiz, "BarracaMercadoria",
                        new Vector3(x - 1.05f + j * 0.70f, 1.88f, 6.78f),
                        new Vector3(0.38f, 0.36f, 0.38f),
                        mercadorias[(i + j) % 4], 0.12f, Vector3.zero, false);
                PecaVilarejo(PrimitiveType.Cube, raiz, "BarracaCaixa",
                    new Vector3(x + 1.95f, 0.52f, 6.85f),
                    new Vector3(0.85f, 0.80f, 0.85f),
                    new Color(0.66f, 0.48f, 0.29f), 0f,
                    new Vector3(0f, 12f + i * 9f, 0f));
                RegistrarObstaculoVilarejo(x, 7.5f, 1.85f);
            }
        }

        // Jardim da familia: cerca com portao em arco e coracao,
        // caminho de pedras ate a porta, canteiros, banco e
        // caixa de correio. O conjuge (2,6; 15,5) e o ponto de
        // conversa (0; 15,8) ficam dentro, com o portao livre.
        void CriarJardimFamiliaVilarejo(Transform raiz, VilarejoVidaQuest vida)
        {
            Color cerca = new Color(0.94f, 0.88f, 0.76f);
            Color madeira = new Color(0.52f, 0.36f, 0.20f);
            // Frente (z=14,5) com vao do portao x -1,3..1,3.
            for (int lado = -1; lado <= 1; lado += 2)
            {
                for (int i = 0; i < 4; i++)
                    PecaVilarejo(PrimitiveType.Cube, raiz, "CercaPoste",
                        new Vector3(lado * (1.30f + i * 1.567f), 0.75f, 14.5f),
                        new Vector3(0.18f, 1.50f, 0.18f), cerca);
                for (int r = 0; r < 2; r++)
                    PecaVilarejo(PrimitiveType.Cube, raiz, "CercaTravessa",
                        new Vector3(lado * 3.65f, r == 0 ? 0.55f : 1.15f, 14.5f),
                        new Vector3(4.70f, 0.14f, 0.08f), cerca, 0f,
                        Vector3.zero, false);
                // Laterais x=+-6 ate z=20 (atras fica aberto p/
                // dar a volta na casa, sem bolso fechado).
                for (int i = 0; i < 3; i++)
                    PecaVilarejo(PrimitiveType.Cube, raiz, "CercaPosteLateral",
                        new Vector3(lado * 6f, 0.75f, 15.83f + i * 2.0f),
                        new Vector3(0.18f, 1.50f, 0.18f), cerca);
                for (int r = 0; r < 2; r++)
                    PecaVilarejo(PrimitiveType.Cube, raiz, "CercaTravessaLateral",
                        new Vector3(lado * 6f, r == 0 ? 0.55f : 1.15f, 17.25f),
                        new Vector3(0.08f, 0.14f, 5.50f), cerca, 0f,
                        Vector3.zero, false);
            }
            for (float x = -6f; x <= 6.01f; x += 0.8f)
                if (Mathf.Abs(x) > 1.3f)
                    RegistrarObstaculoVilarejo(x, 14.5f, 0.62f);
            for (float z = 15.3f; z <= 20.11f; z += 0.8f)
            {
                RegistrarObstaculoVilarejo(-6f, z, 0.62f);
                RegistrarObstaculoVilarejo(6f, z, 0.62f);
            }

            // Arco do portao com coracao balancando.
            for (int lado = -1; lado <= 1; lado += 2)
            {
                PecaVilarejo(PrimitiveType.Cylinder, raiz, "PortaoPoste",
                    new Vector3(lado * 1.45f, 1.65f, 14.5f),
                    new Vector3(0.34f, 1.65f, 0.34f), madeira);
                PecaVilarejo(PrimitiveType.Sphere, raiz, "PortaoRemate",
                    new Vector3(lado * 1.45f, 3.42f, 14.5f),
                    new Vector3(0.34f, 0.34f, 0.34f),
                    new Color(0.95f, 0.76f, 0.28f), 0.45f,
                    Vector3.zero, false);
            }
            PecaVilarejo(PrimitiveType.Cube, raiz, "PortaoViga",
                new Vector3(0f, 3.18f, 14.5f),
                new Vector3(3.60f, 0.32f, 0.34f), madeira);
            var coracaoGo = new GameObject("CoracaoPortao");
            coracaoGo.transform.SetParent(raiz, false);
            coracaoGo.transform.localPosition = new Vector3(0f, 3.78f, 14.5f);
            PecaVilarejo(PrimitiveType.Sphere, coracaoGo.transform,
                "CoracaoTopo", new Vector3(0f, 0.08f, 0f),
                new Vector3(0.74f, 0.66f, 0.42f),
                new Color(0.92f, 0.25f, 0.35f), 0.55f, Vector3.zero, false);
            GameObject ponta = ConeVilarejo(coracaoGo.transform,
                "CoracaoPonta", new Vector3(0f, -0.02f, 0f), 0.35f, 0.64f,
                new Color(0.92f, 0.25f, 0.35f), 10, 0.55f);
            ponta.transform.localRotation =
                Quaternion.AngleAxis(180f, Vector3.right);
            vida.coracaoPortao = coracaoGo.transform;

            // Pedras do portao ate o degrau da porta (z 18,15).
            for (int i = 0; i < 5; i++)
                PecaVilarejo(PrimitiveType.Cylinder, raiz, "PedraJardim",
                    new Vector3(i % 2 == 0 ? -0.28f : 0.28f, 0.16f,
                                15.30f + i * 0.72f),
                    new Vector3(0.88f, 0.06f, 0.64f),
                    new Color(0.80f, 0.78f, 0.74f), 0f, Vector3.zero, false);

            // Canteiros encostados na cerca da frente.
            Color[] coresFlor = { new Color(0.95f, 0.45f, 0.55f),
                new Color(0.98f, 0.72f, 0.30f), new Color(0.70f, 0.55f, 0.95f) };
            for (int lado = -1; lado <= 1; lado += 2)
            {
                // Longe do conjuge (2,6; 15,5) e do portao.
                PecaVilarejo(PrimitiveType.Cube, raiz, "CanteiroTerra",
                    new Vector3(lado * 4.10f, 0.27f, 15.05f),
                    new Vector3(2.60f, 0.30f, 0.82f),
                    new Color(0.40f, 0.28f, 0.18f));
                for (int i = 0; i < 4; i++)
                {
                    float fx = lado * (3.20f + i * 0.65f);
                    PecaVilarejo(PrimitiveType.Sphere, raiz, "CanteiroFolha",
                        new Vector3(fx, 0.52f, 15.05f),
                        new Vector3(0.44f, 0.34f, 0.44f),
                        new Color(0.32f, 0.66f, 0.34f), 0f,
                        Vector3.zero, false);
                    PecaVilarejo(PrimitiveType.Sphere, raiz, "CanteiroFlor",
                        new Vector3(fx, 0.74f, 15.05f),
                        new Vector3(0.26f, 0.26f, 0.26f),
                        coresFlor[i % 3], 0.3f, Vector3.zero, false);
                }
                RegistrarObstaculoVilarejo(lado * 3.60f, 15.05f, 0.70f);
                RegistrarObstaculoVilarejo(lado * 4.90f, 15.05f, 0.70f);
            }

            // Banco do jardim + caixa de correio na rua.
            PecaVilarejo(PrimitiveType.Cube, raiz, "BancoJardimAssento",
                new Vector3(4.35f, 0.66f, 17.60f),
                new Vector3(1.80f, 0.16f, 0.60f), madeira, 0f,
                new Vector3(0f, -18f, 0f));
            for (int lado = -1; lado <= 1; lado += 2)
                PecaVilarejo(PrimitiveType.Cube, raiz, "BancoJardimPe",
                    new Vector3(4.35f + lado * 0.72f, 0.38f,
                                17.60f - lado * 0.24f),
                    new Vector3(0.16f, 0.50f, 0.52f), madeira, 0f,
                    new Vector3(0f, -18f, 0f));
            RegistrarObstaculoVilarejo(4.35f, 17.60f, 0.85f);

            PecaVilarejo(PrimitiveType.Cube, raiz, "CorreioPoste",
                new Vector3(2.05f, 0.65f, 14.05f),
                new Vector3(0.16f, 1.30f, 0.16f), madeira);
            PecaVilarejo(PrimitiveType.Cube, raiz, "CorreioCaixa",
                new Vector3(2.05f, 1.58f, 14.05f),
                new Vector3(0.88f, 0.56f, 0.62f),
                new Color(0.82f, 0.26f, 0.22f), 0.08f);
            PecaVilarejo(PrimitiveType.Cube, raiz, "CorreioBandeirinha",
                new Vector3(2.56f, 1.86f, 14.05f),
                new Vector3(0.08f, 0.42f, 0.30f),
                new Color(0.98f, 0.80f, 0.28f), 0.3f, Vector3.zero, false);
            RegistrarObstaculoVilarejo(2.05f, 14.05f, 0.42f);
        }

        // Rua: placa da saida, quadro de avisos, carroca do
        // mercado, pedrinhas beirando os caminhos e tufos.
        void CriarDetalhesRuaVilarejo(Transform raiz, VilarejoVidaQuest vida)
        {
            PlacaVilarejo(raiz, new Vector3(0f, 5.60f, -26.28f), 180f,
                          "SAIR DO VILAREJO", 7.6f,
                          new Color(0.42f, 0.68f, 0.35f));
            RegistrarObstaculoVilarejo(-3.4f, -26f, 0.55f);
            RegistrarObstaculoVilarejo(3.4f, -26f, 0.55f);
            Color[] coresFesta = { new Color(0.90f, 0.35f, 0.30f),
                new Color(0.98f, 0.78f, 0.28f), new Color(0.35f, 0.65f, 0.95f),
                new Color(0.45f, 0.80f, 0.42f), new Color(0.95f, 0.55f, 0.75f) };
            for (int j = 0; j < 5; j++)
            {
                float t = (j + 1) / 6f;
                Vector3 pos = new Vector3(Mathf.Lerp(-3.4f, 3.4f, t),
                    4.78f - Mathf.Sin(t * Mathf.PI) * 0.30f, -26f);
                GameObject flag = ConeVilarejo(raiz, "BandeirinhaSaida",
                    pos, 0.30f, 0.58f, coresFesta[j], 6, 0.12f);
                flag.transform.localScale = new Vector3(0.60f, 0.58f, 0.16f);
                flag.transform.localRotation =
                    Quaternion.AngleAxis(180f, Vector3.right);
                vida.bandeirinhas.Add(flag.transform);
                vida.eixosBandeirinha.Add(Vector3.right);
                vida.rotacoesBandeirinha.Add(flag.transform.localRotation);
                vida.fasesBandeirinha.Add(3f + j * 0.7f);
            }

            // Quadro de avisos virado p/ a praca/camera.
            var quadroGo = new GameObject("QuadroAvisos");
            quadroGo.transform.SetParent(raiz, false);
            quadroGo.transform.localPosition = new Vector3(6.2f, 0f, -4.6f);
            quadroGo.transform.localRotation = Quaternion.AngleAxis(
                Mathf.Atan2(-0.8f, -0.6f) * Mathf.Rad2Deg, Vector3.up);
            Transform quadro = quadroGo.transform;
            Color madeira = new Color(0.48f, 0.33f, 0.19f);
            for (int lado = -1; lado <= 1; lado += 2)
                PecaVilarejo(PrimitiveType.Cube, quadro, "QuadroPoste",
                    new Vector3(lado * 0.95f, 1.10f, 0f),
                    new Vector3(0.18f, 2.20f, 0.18f), madeira);
            PecaVilarejo(PrimitiveType.Cube, quadro, "QuadroTabua",
                new Vector3(0f, 2.30f, 0f), new Vector3(2.30f, 1.60f, 0.14f),
                new Color(0.58f, 0.40f, 0.22f));
            for (int i = 0; i < 4; i++)
                PecaVilarejo(PrimitiveType.Cube, quadro, "QuadroPapel",
                    new Vector3(-0.72f + (i % 2) * 1.30f,
                                2.62f - (i / 2) * 0.68f, 0.10f),
                    new Vector3(0.78f, 0.54f, 0.04f),
                    i == 0 ? new Color(0.98f, 0.88f, 0.60f)
                           : new Color(0.96f, 0.93f, 0.86f),
                    0f, new Vector3(0f, 0f, i % 2 == 0 ? -4f : 5f), false);
            GameObject telhadoQuadro = ConeVilarejo(quadro, "QuadroTelhado",
                new Vector3(0f, 3.18f, 0f), 1f, 0.70f,
                new Color(0.85f, 0.45f, 0.25f), 4);
            telhadoQuadro.transform.localScale = new Vector3(2.90f, 0.70f, 0.95f);
            telhadoQuadro.transform.localRotation =
                Quaternion.AngleAxis(45f, Vector3.up);
            RegistrarObstaculoVilarejo(6.2f, -4.6f, 0.65f);

            // Carroca carregada perto do mercado.
            var carrocaGo = new GameObject("CarrocaMercado");
            carrocaGo.transform.SetParent(raiz, false);
            carrocaGo.transform.localPosition = new Vector3(-9.5f, 0f, 13.5f);
            carrocaGo.transform.localRotation =
                Quaternion.AngleAxis(24f, Vector3.up);
            Transform carroca = carrocaGo.transform;
            PecaVilarejo(PrimitiveType.Cube, carroca, "CarrocaLeito",
                new Vector3(0f, 1.12f, 0f), new Vector3(3.20f, 0.32f, 1.90f),
                madeira);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                PecaVilarejo(PrimitiveType.Cube, carroca, "CarrocaLateral",
                    new Vector3(0f, 1.48f, lado * 0.92f),
                    new Vector3(3.20f, 0.42f, 0.12f),
                    new Color(0.60f, 0.42f, 0.24f));
                PecaVilarejo(PrimitiveType.Cylinder, carroca, "CarrocaRoda",
                    new Vector3(-0.15f, 0.58f, lado * 1.04f),
                    new Vector3(1.16f, 0.13f, 1.16f),
                    new Color(0.40f, 0.28f, 0.17f), 0f,
                    new Vector3(90f, 0f, 0f));
                PecaVilarejo(PrimitiveType.Cube, carroca, "CarrocaVaral",
                    new Vector3(2.15f, 0.82f, lado * 0.62f),
                    new Vector3(1.70f, 0.13f, 0.13f), madeira, 0f,
                    new Vector3(0f, 0f, -16f));
            }
            PecaVilarejo(PrimitiveType.Cube, carroca, "CarrocaCaixa",
                new Vector3(-0.85f, 1.72f, -0.35f),
                new Vector3(1.05f, 0.90f, 1.05f),
                new Color(0.66f, 0.48f, 0.29f), 0f, new Vector3(0f, 10f, 0f));
            PecaVilarejo(PrimitiveType.Sphere, carroca, "CarrocaSaco",
                new Vector3(0.65f, 1.66f, 0.30f),
                new Vector3(0.95f, 0.80f, 0.95f),
                new Color(0.80f, 0.68f, 0.45f));
            PecaVilarejo(PrimitiveType.Sphere, carroca, "CarrocaSaco2",
                new Vector3(0.10f, 1.60f, -0.55f),
                new Vector3(0.80f, 0.68f, 0.80f),
                new Color(0.72f, 0.60f, 0.40f));
            RegistrarObstaculoVilarejo(-9.5f, 13.5f, 1.50f);

            // Pedrinhas beirando os caminhos em cruz (fora da
            // praca e das barracas), sem colisao: so enfeite.
            int pedraIndice = 0;
            for (float z = -23f; z <= 20f; z += 5.4f)
            {
                if (Mathf.Abs(z) < 9.5f) continue;
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    PecaVilarejo(PrimitiveType.Sphere, raiz, "PedrinhaCaminho",
                        new Vector3(lado * 2.50f, 0.15f,
                                    z + (pedraIndice % 2) * 0.9f),
                        new Vector3(0.44f, 0.18f, 0.44f),
                        pedraIndice % 3 == 0
                            ? new Color(0.78f, 0.76f, 0.72f)
                            : new Color(0.66f, 0.66f, 0.70f),
                        0f, Vector3.zero, false);
                    pedraIndice++;
                }
            }
            for (float x = -23f; x <= 23f; x += 5.4f)
            {
                if (Mathf.Abs(x) < 9.5f) continue;
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    PecaVilarejo(PrimitiveType.Sphere, raiz, "PedrinhaCaminho",
                        new Vector3(x + (pedraIndice % 2) * 0.9f, 0.15f,
                                    lado * 2.50f),
                        new Vector3(0.44f, 0.18f, 0.44f),
                        pedraIndice % 3 == 0
                            ? new Color(0.78f, 0.76f, 0.72f)
                            : new Color(0.66f, 0.66f, 0.70f),
                        0f, Vector3.zero, false);
                    pedraIndice++;
                }
            }

            // Tufos de grama deterministicos longe dos caminhos.
            for (int i = 0; i < 10; i++)
            {
                float rad = i * 2.39996f + 0.6f; // angulo de ouro
                float raio = 13.5f + (i % 5) * 3.1f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * raio, 0.10f,
                                          Mathf.Sin(rad) * raio);
                if (Mathf.Abs(pos.x) < 3.4f || Mathf.Abs(pos.z) < 3.4f)
                    continue;
                if (pos.z > 13.5f && Mathf.Abs(pos.x) < 7.5f) continue;
                ConeVilarejo(raiz, "TufoGrama", pos, 0.34f, 0.58f,
                    i % 3 == 0 ? new Color(0.38f, 0.74f, 0.34f)
                               : new Color(0.30f, 0.64f, 0.30f), 7);
            }
        }

        // Morador provisorio caprichado (~2,65 m, um pouco mais
        // baixo que o heroi): pernas ou vestido, tronco com
        // cinto, bracos com ombro p/ balancar, cabeca com olhos,
        // cabelo e chapeu/coque conforme o tipo. Sem colisao:
        // quem desvia e ele, nunca o heroi.
        GameObject CriarMoradorVilarejo(Transform raiz, string nome,
                                        Color roupa, Color pele,
                                        Color cabelo, int chapeu,
                                        bool vestido,
                                        VilarejoVidaQuest.Morador dados)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(raiz, false);
            Transform t = go.transform;
            Color sapato = new Color(0.32f, 0.22f, 0.15f);
            if (vestido)
            {
                ConeVilarejo(t, "Vestido", new Vector3(0f, 0.14f, 0f),
                             0.62f, 1.12f, roupa, 12);
                PecaVilarejo(PrimitiveType.Cylinder, t, "BarraVestido",
                    new Vector3(0f, 0.22f, 0f), new Vector3(1.10f, 0.07f, 1.10f),
                    Color.white, 0f, Vector3.zero, false);
            }
            else
            {
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    var pernaGo = new GameObject(lado < 0 ? "PernaE" : "PernaD");
                    pernaGo.transform.SetParent(t, false);
                    pernaGo.transform.localPosition =
                        new Vector3(lado * 0.20f, 0.78f, 0f);
                    PecaVilarejo(PrimitiveType.Cylinder, pernaGo.transform,
                        "Perna", new Vector3(0f, -0.34f, 0f),
                        new Vector3(0.30f, 0.34f, 0.30f),
                        new Color(0.36f, 0.32f, 0.44f));
                    PecaVilarejo(PrimitiveType.Cube, pernaGo.transform,
                        "Sapato", new Vector3(0f, -0.72f, 0.10f),
                        new Vector3(0.30f, 0.16f, 0.46f), sapato, 0f,
                        Vector3.zero, false);
                    if (lado < 0) dados.pernaE = pernaGo.transform;
                    else dados.pernaD = pernaGo.transform;
                }
            }
            // Tronco (cilindro: scaleY 0,52 = altura 1,04).
            PecaVilarejo(PrimitiveType.Cylinder, t, "Tronco",
                new Vector3(0f, 1.42f, 0f), new Vector3(0.72f, 0.52f, 0.62f),
                roupa);
            PecaVilarejo(PrimitiveType.Cylinder, t, "Cinto",
                new Vector3(0f, 0.98f, 0f), new Vector3(0.76f, 0.07f, 0.66f),
                new Color(0.42f, 0.28f, 0.16f), 0f, Vector3.zero, false);
            PecaVilarejo(PrimitiveType.Sphere, t, "Broche",
                new Vector3(0f, 1.72f, 0.34f), new Vector3(0.20f, 0.20f, 0.10f),
                new Color(0.95f, 0.76f, 0.28f), 0.4f, Vector3.zero, false);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                var bracoGo = new GameObject(lado < 0 ? "BracoE" : "BracoD");
                bracoGo.transform.SetParent(t, false);
                bracoGo.transform.localPosition =
                    new Vector3(lado * 0.44f, 1.86f, 0f);
                PecaVilarejo(PrimitiveType.Cylinder, bracoGo.transform,
                    "Braco", new Vector3(lado * 0.06f, -0.34f, 0f),
                    new Vector3(0.24f, 0.34f, 0.24f), roupa);
                PecaVilarejo(PrimitiveType.Sphere, bracoGo.transform, "Mao",
                    new Vector3(lado * 0.08f, -0.72f, 0f),
                    new Vector3(0.24f, 0.24f, 0.24f), pele, 0f,
                    Vector3.zero, false);
                if (lado < 0) dados.bracoE = bracoGo.transform;
                else dados.bracoD = bracoGo.transform;
            }
            PecaVilarejo(PrimitiveType.Sphere, t, "Cabeca",
                new Vector3(0f, 2.30f, 0f), new Vector3(0.74f, 0.78f, 0.72f),
                pele);
            for (int lado = -1; lado <= 1; lado += 2)
                PecaVilarejo(PrimitiveType.Sphere, t, "Olho",
                    new Vector3(lado * 0.14f, 2.34f, 0.35f),
                    new Vector3(0.09f, 0.12f, 0.06f),
                    new Color(0.14f, 0.12f, 0.12f), 0f, Vector3.zero, false);
            // Cabelo: calota atras/acima + chapeu ou coque.
            PecaVilarejo(PrimitiveType.Sphere, t, "Cabelo",
                new Vector3(0f, 2.50f, -0.08f),
                new Vector3(0.80f, 0.54f, 0.78f), cabelo);
            if (chapeu == 0)
            {
                PecaVilarejo(PrimitiveType.Cylinder, t, "ChapeuAba",
                    new Vector3(0f, 2.62f, 0f),
                    new Vector3(1.06f, 0.04f, 1.06f),
                    new Color(0.92f, 0.78f, 0.45f), 0f, Vector3.zero, false);
                ConeVilarejo(t, "ChapeuTopo", new Vector3(0f, 2.64f, 0f),
                             0.42f, 0.42f, new Color(0.92f, 0.78f, 0.45f), 12);
            }
            else if (chapeu == 1)
            {
                PecaVilarejo(PrimitiveType.Cylinder, t, "BoneAba",
                    new Vector3(0f, 2.60f, 0.34f),
                    new Vector3(0.62f, 0.04f, 0.44f), roupa, 0f,
                    Vector3.zero, false);
                PecaVilarejo(PrimitiveType.Sphere, t, "BoneTopo",
                    new Vector3(0f, 2.62f, -0.02f),
                    new Vector3(0.76f, 0.42f, 0.74f), roupa, 0f,
                    Vector3.zero, false);
            }
            else
            {
                PecaVilarejo(PrimitiveType.Sphere, t, "Coque",
                    new Vector3(0f, 2.78f, -0.22f),
                    new Vector3(0.40f, 0.40f, 0.40f), cabelo, 0f,
                    Vector3.zero, false);
                PecaVilarejo(PrimitiveType.Sphere, t, "FlorCabelo",
                    new Vector3(0.30f, 2.66f, 0.18f),
                    new Vector3(0.22f, 0.22f, 0.22f),
                    new Color(0.95f, 0.45f, 0.55f), 0.35f,
                    Vector3.zero, false);
            }
            dados.corpo = t;
            return go;
        }

        // 6 moradores: 4 circulando a fonte em dois aneis
        // (r 5,45 e 5,95, sentidos opostos, longe de banco/
        // barraca/fonte) e 2 nas ruas do portao ao mercado e
        // ao ferreiro. Rotas conferidas na simulacao do lote.
        void CriarMoradoresVilarejo(Transform raiz, VilarejoVidaQuest vida)
        {
            Color pele1 = new Color(1f, 0.85f, 0.70f);
            Color pele2 = new Color(0.82f, 0.60f, 0.44f);
            Color pele3 = new Color(0.58f, 0.40f, 0.28f);

            AdicionarMoradorAnelVilarejo(raiz, vida, "MoradoraAna",
                new Color(0.92f, 0.45f, 0.58f), pele1,
                new Color(0.45f, 0.28f, 0.16f), 2, true,
                5.95f, 0.4f, 1f, 0.95f);
            AdicionarMoradorAnelVilarejo(raiz, vida, "MoradorBento",
                new Color(0.32f, 0.55f, 0.85f), pele2,
                new Color(0.16f, 0.13f, 0.11f), 1, false,
                5.95f, 0.4f + Mathf.PI, 1f, 0.88f);
            AdicionarMoradorAnelVilarejo(raiz, vida, "MoradoraClara",
                new Color(0.45f, 0.78f, 0.45f), pele3,
                new Color(0.10f, 0.09f, 0.09f), 0, true,
                5.45f, 2.2f, -1f, 1.02f);
            AdicionarMoradorAnelVilarejo(raiz, vida, "MoradorDavi",
                new Color(0.95f, 0.62f, 0.25f), pele1,
                new Color(0.72f, 0.50f, 0.26f), 0, false,
                5.45f, 2.2f + Mathf.PI, -1f, 0.92f);

            Vector3[] ruaOeste = { new Vector3(0f, 0f, -19.5f),
                new Vector3(0f, 0f, -11f), new Vector3(-4.5f, 0f, -7f),
                new Vector3(-9f, 0f, -3f), new Vector3(-13.5f, 0f, 1.5f),
                new Vector3(-15.5f, 0f, 5.5f) };
            AdicionarMoradorRuaVilarejo(raiz, vida, "MoradoraElisa",
                new Color(0.62f, 0.48f, 0.90f), pele2,
                new Color(0.55f, 0.30f, 0.18f), 2, true, ruaOeste, 1.12f);
            Vector3[] ruaLeste = { new Vector3(3f, 0f, -19f),
                new Vector3(1.8f, 0f, -11.5f), new Vector3(4.2f, 0f, -7.5f),
                new Vector3(10.5f, 0f, -6.5f), new Vector3(13.5f, 0f, -1f),
                new Vector3(15f, 0f, 3.5f) };
            AdicionarMoradorRuaVilarejo(raiz, vida, "MoradorFabio",
                new Color(0.38f, 0.72f, 0.70f), pele3,
                new Color(0.20f, 0.16f, 0.13f), 1, false, ruaLeste, 1.04f);
        }

        void AdicionarMoradorAnelVilarejo(Transform raiz,
            VilarejoVidaQuest vida, string nome, Color roupa, Color pele,
            Color cabelo, int chapeu, bool vestido, float raio,
            float angulo, float sentido, float velocidade)
        {
            var dados = new VilarejoVidaQuest.Morador();
            dados.anel = true;
            dados.raioAnel = raio;
            dados.angulo = angulo;
            dados.sentido = sentido;
            dados.velocidade = velocidade;
            dados.fase = angulo * 3.1f;
            GameObject go = CriarMoradorVilarejo(raiz, nome, roupa, pele,
                                                 cabelo, chapeu, vestido,
                                                 dados);
            dados.posicaoRota = new Vector3(Mathf.Cos(angulo) * raio, 0.16f,
                                            Mathf.Sin(angulo) * raio);
            go.transform.localPosition = dados.posicaoRota;
            vida.moradores.Add(dados);
        }

        void AdicionarMoradorRuaVilarejo(Transform raiz,
            VilarejoVidaQuest vida, string nome, Color roupa, Color pele,
            Color cabelo, int chapeu, bool vestido, Vector3[] rota,
            float velocidade)
        {
            var dados = new VilarejoVidaQuest.Morador();
            dados.anel = false;
            dados.rota = rota;
            dados.alvo = 1;
            dados.direcaoRota = 1;
            dados.velocidade = velocidade;
            dados.fase = velocidade * 7.3f;
            GameObject go = CriarMoradorVilarejo(raiz, nome, roupa, pele,
                                                 cabelo, chapeu, vestido,
                                                 dados);
            dados.posicaoRota = rota[0] + new Vector3(0f, 0.14f, 0f);
            go.transform.localPosition = dados.posicaoRota;
            vida.moradores.Add(dados);
        }
    }

    // Vida do vilarejo (Lote 9): anima fonte, bandeirinhas,
    // brasa da forja, coracao do portao e os moradores, e
    // mostra/esconde a decoracao conforme o heroi esta na area
    // interna (z=820) ou no mapa/arena. Fica num objeto sempre
    // ativo; a decoracao e filha dele. Morador nao tem
    // colisao: perto do heroi ele freia, desvia e olha p/ ele.
    public class VilarejoVidaQuest : MonoBehaviour
    {
        public class Morador
        {
            public Transform corpo;
            public Transform bracoE;
            public Transform bracoD;
            public Transform pernaE;
            public Transform pernaD;
            public bool anel;
            public float raioAnel;
            public float angulo;
            public float sentido;
            public Vector3[] rota;
            public int alvo;
            public int direcaoRota = 1;
            public float velocidade = 1f;
            public float fase;
            public float pausa;
            public Vector3 posicaoRota;
            public Vector3 desvio;
        }

        public GameObject raizDecoracao;
        public Transform heroi;
        public Vector3 centro;
        public readonly List<Morador> moradores = new List<Morador>();
        public readonly List<Transform> gotasFonte = new List<Transform>();
        public readonly List<Transform> aneisFonte = new List<Transform>();
        public readonly List<Transform> bandeirinhas = new List<Transform>();
        public readonly List<Vector3> eixosBandeirinha = new List<Vector3>();
        public readonly List<Quaternion> rotacoesBandeirinha =
            new List<Quaternion>();
        public readonly List<float> fasesBandeirinha = new List<float>();
        public Transform aguaFonte;
        public Transform brasa;
        public Vector3 brasaEscalaBase = Vector3.one;
        public Transform coracaoPortao;
        public readonly List<Light> luzesVilarejo = new List<Light>();
        public readonly List<float> intensidadesLuzVilarejo =
            new List<float>();

        void Update()
        {
            bool perto = heroi == null ||
                (heroi.position - centro).sqrMagnitude < 60f * 60f;
            if (raizDecoracao != null &&
                raizDecoracao.activeSelf != perto)
                raizDecoracao.SetActive(perto);
            if (!perto) return;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float tempo = Time.time;
            Vector3 heroiLocal = heroi != null
                ? heroi.position - centro
                : new Vector3(0f, 0f, -999f);

            AtualizarFonte(tempo, dt);
            AtualizarBandeirinhas(tempo);
            if (brasa != null)
            {
                float pulso = 1f + Mathf.Sin(tempo * 6.3f) * 0.13f +
                              Mathf.Sin(tempo * 11.7f) * 0.05f;
                brasa.localScale = brasaEscalaBase * pulso;
            }
            if (coracaoPortao != null)
            {
                coracaoPortao.localPosition = new Vector3(0f,
                    3.78f + Mathf.Sin(tempo * 2.4f) * 0.09f, 14.5f);
                float pulso = 1f + Mathf.Sin(tempo * 4.8f) * 0.06f;
                coracaoPortao.localScale = Vector3.one * pulso;
            }
            for (int i = 0; i < luzesVilarejo.Count; i++)
            {
                if (luzesVilarejo[i] == null) continue;
                float baseLuz = i < intensidadesLuzVilarejo.Count
                    ? intensidadesLuzVilarejo[i] : 0.5f;
                luzesVilarejo[i].intensity = baseLuz *
                    (1f + Mathf.Sin(tempo * 7.3f + i * 2.1f) * 0.05f +
                          Mathf.Sin(tempo * 13.7f + i) * 0.03f);
            }
            for (int i = 0; i < moradores.Count; i++)
                AtualizarMorador(moradores[i], heroiLocal, tempo, dt);
        }

        void AtualizarFonte(float tempo, float dt)
        {
            if (aguaFonte != null)
                aguaFonte.Rotate(0f, 7f * dt, 0f);
            for (int i = 0; i < gotasFonte.Count; i++)
            {
                if (gotasFonte[i] == null) continue;
                float ciclo = Mathf.Repeat(
                    tempo * 0.5f + i / (float)gotasFonte.Count, 1f);
                float ang = i * Mathf.PI * 2f / gotasFonte.Count + 0.3f;
                float raio = 0.20f + 1.75f * ciclo;
                // Arco da cuba alta (4,28) ate a agua de baixo
                // (1,60), pousando dentro da bacia (r 1,95 < 2,6).
                float y = 4.28f + 2.85f * ciclo - 5.50f * ciclo * ciclo;
                gotasFonte[i].localPosition = new Vector3(
                    Mathf.Cos(ang) * raio, y, Mathf.Sin(ang) * raio);
                float largura = 0.15f + 0.07f * ciclo;
                gotasFonte[i].localScale = new Vector3(
                    largura, 0.27f - 0.09f * ciclo, largura);
            }
            for (int i = 0; i < aneisFonte.Count; i++)
            {
                if (aneisFonte[i] == null) continue;
                float ciclo = Mathf.Repeat(tempo * 0.45f + i * 0.5f, 1f);
                float diametro = 1.30f + 2.60f * ciclo;
                aneisFonte[i].localScale =
                    new Vector3(diametro, 0.03f, diametro);
            }
        }

        void AtualizarBandeirinhas(float tempo)
        {
            int total = Mathf.Min(bandeirinhas.Count,
                                  rotacoesBandeirinha.Count);
            for (int i = 0; i < total; i++)
            {
                if (bandeirinhas[i] == null) continue;
                float balanco = Mathf.Sin(
                    tempo * 2.6f + fasesBandeirinha[i]) * 9f;
                bandeirinhas[i].localRotation =
                    Quaternion.AngleAxis(balanco, eixosBandeirinha[i]) *
                    rotacoesBandeirinha[i];
            }
        }

        void AtualizarMorador(Morador m, Vector3 heroiLocal,
                              float tempo, float dt)
        {
            if (m.corpo == null) return;

            // Freio suave perto do heroi (nunca empurra/bloqueia).
            Vector3 paraHeroi = heroiLocal - m.posicaoRota;
            paraHeroi.y = 0f;
            float distHeroi = paraHeroi.magnitude;
            float fator = Mathf.Clamp((distHeroi - 1.25f) / 1.45f, 0f, 1f);
            if (m.pausa > 0f)
            {
                m.pausa -= dt;
                fator = 0f;
            }

            Vector3 direcao = Vector3.zero;
            if (fator > 0.001f)
            {
                if (m.anel)
                {
                    m.angulo += m.sentido * (m.velocidade / m.raioAnel) *
                                fator * dt;
                    m.posicaoRota = new Vector3(
                        Mathf.Cos(m.angulo) * m.raioAnel, 0.16f,
                        Mathf.Sin(m.angulo) * m.raioAnel);
                    direcao = new Vector3(
                        -Mathf.Sin(m.angulo) * m.sentido, 0f,
                        Mathf.Cos(m.angulo) * m.sentido);
                }
                else if (m.rota != null && m.rota.Length > 1)
                {
                    Vector3 destino = m.rota[m.alvo] +
                                      new Vector3(0f, 0.14f, 0f);
                    Vector3 delta = destino - m.posicaoRota;
                    delta.y = 0f;
                    float distancia = delta.magnitude;
                    float passo = m.velocidade * fator * dt;
                    if (distancia <= Mathf.Max(passo, 0.05f))
                    {
                        m.posicaoRota = destino;
                        bool ponta = m.alvo == 0 ||
                                     m.alvo == m.rota.Length - 1;
                        if (ponta)
                        {
                            m.direcaoRota = -m.direcaoRota;
                            m.pausa = 1.8f + Mathf.Repeat(m.fase, 1.7f);
                        }
                        m.alvo = Mathf.Clamp(m.alvo + m.direcaoRota, 0,
                                             m.rota.Length - 1);
                    }
                    else
                    {
                        direcao = delta / distancia;
                        m.posicaoRota += direcao * passo;
                    }
                }
            }

            // Desvio lateral: sai da frente do heroi sem sair da
            // rota (volta sozinho quando o heroi afasta).
            Vector3 desvioAlvo = Vector3.zero;
            if (distHeroi < 2.7f && distHeroi > 0.01f)
                desvioAlvo = -paraHeroi / distHeroi *
                             Mathf.Min(1.35f, (2.7f - distHeroi) * 0.62f);
            m.desvio = Vector3.Lerp(m.desvio, desvioAlvo,
                                    1f - Mathf.Exp(-5f * dt));

            bool andando = fator > 0.08f;
            float bob = andando
                ? Mathf.Abs(Mathf.Sin(tempo * 7f + m.fase)) * 0.07f
                : Mathf.Sin(tempo * 2f + m.fase) * 0.02f;
            m.corpo.localPosition = m.posicaoRota + m.desvio +
                                    new Vector3(0f, bob, 0f);

            // Olha p/ onde anda; parado perto do heroi, olha p/ ele.
            Vector3 olhar = direcao;
            if (!andando && distHeroi < 4.5f && distHeroi > 0.05f)
                olhar = paraHeroi / distHeroi;
            if (olhar.sqrMagnitude > 0.01f)
            {
                Quaternion alvoRot = Quaternion.LookRotation(olhar);
                m.corpo.localRotation = Quaternion.Slerp(
                    m.corpo.localRotation, alvoRot,
                    1f - Mathf.Exp(-6f * dt));
            }

            float balanco = andando
                ? Mathf.Sin(tempo * 7f + m.fase) * 26f * fator
                : Mathf.Sin(tempo * 2f + m.fase) * 4f;
            if (m.bracoE != null)
                m.bracoE.localRotation =
                    Quaternion.Euler(balanco, 0f, -7f);
            if (m.bracoD != null)
                m.bracoD.localRotation =
                    Quaternion.Euler(-balanco, 0f, 7f);
            if (m.pernaE != null)
                m.pernaE.localRotation =
                    Quaternion.Euler(-balanco * 0.8f, 0f, 0f);
            if (m.pernaD != null)
                m.pernaD.localRotation =
                    Quaternion.Euler(balanco * 0.8f, 0f, 0f);
        }
    }
}
