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

        void DesenharVilarejo()
        {
            DesenharHud();
            float topo = 196f * escalaUI;
            float altura = Screen.height - topo - 16f * escalaUI;
            bool deDentro = origemVilarejo == 1;
            bool doViajante = origemVilarejo == 3;
            Rect menu = new Rect(16f * escalaUI, topo, 270f * escalaUI, altura);
            Rect conteudo = deDentro || doViajante
                ? new Rect(16f * escalaUI, topo, Screen.width - 32f * escalaUI, altura)
                : new Rect(menu.xMax + 14f * escalaUI, topo,
                           Screen.width - menu.xMax - 30f * escalaUI, altura);
            if (!deDentro && !doViajante) Painel(menu);
            Painel(conteudo);
            if (deDentro)
            {
                DesenharServicoDeDentro(conteudo);
                return;
            }
            if (doViajante)
            {
                Rect areaViajante = new Rect(conteudo.x + 26f * escalaUI,
                    conteudo.y + 18f * escalaUI,
                    conteudo.width - 52f * escalaUI,
                    conteudo.height - 118f * escalaUI);
                DesenharViajante(areaViajante);
                if (!string.IsNullOrEmpty(mensagemVilarejo))
                {
                    Rect msg = new Rect(conteudo.x + 26f * escalaUI,
                                        conteudo.yMax - 92f * escalaUI,
                                        conteudo.width - 52f * escalaUI,
                                        76f * escalaUI);
                    Painel(msg, true);
                    GUI.Label(msg, mensagemVilarejo, estiloTextoCentro);
                }
                return;
            }

            GUI.Label(new Rect(menu.x + 14f * escalaUI, menu.y + 10f * escalaUI,
                               menu.width - 28f * escalaUI, 40f * escalaUI),
                      lojaAmbulante ? "LOJA AMBULANTE"
                          : apenasBolsa ? "BOLSA"
                          : "VILAREJO INICIAL", estiloSubtitulo);

            string[] rotulosMenu = { "Mercado", "Ferreiro", "Hospedaria", "Taverna", "Banco", "Bolsa / Status" };
            float by = menu.y + 64f * escalaUI;
            float bh = 52f * escalaUI;
            for (int i = 0; i < rotulosMenu.Length; i++)
            {
                int destino = i + 1;
                bool permitido = !apenasBolsa && (!lojaAmbulante || destino == 1 || destino == 6);
                GUI.enabled = permitido;
                GUI.backgroundColor = subTelaVilarejo == destino
                    ? new Color(1.30f, 1.12f, 0.55f)
                    : Color.white;
                if (Botao(new Rect(menu.x + 14f * escalaUI, by + i * (bh + 9f * escalaUI),
                                   menu.width - 28f * escalaUI, bh), rotulosMenu[i]))
                {
                    subTelaVilarejo = destino;
                    mensagemVilarejo = "";
                }
                GUI.backgroundColor = Color.white;
                GUI.enabled = true;
            }
            if (Botao(new Rect(menu.x + 14f * escalaUI, menu.yMax - bh - 14f * escalaUI,
                               menu.width - 28f * escalaUI, bh),
                      origemVilarejo == 5 ? "VOLTAR AO VIAJANTE"
                          : apenasBolsa || lojaAmbulante ? "VOLTAR AO MAPA"
                          : "SAIR DO VILAREJO", true))
            {
                FecharVilarejo();
                return;
            }

            Rect area = new Rect(conteudo.x + 22f * escalaUI, conteudo.y + 16f * escalaUI,
                                 conteudo.width - 44f * escalaUI,
                                 conteudo.height - 96f * escalaUI);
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

            if (!string.IsNullOrEmpty(mensagemVilarejo))
            {
                Rect msg = new Rect(conteudo.x + 22f * escalaUI, conteudo.yMax - 72f * escalaUI,
                                    conteudo.width - 44f * escalaUI, 60f * escalaUI);
                Painel(msg, true);
                GUI.Label(msg, mensagemVilarejo, estiloTextoCentro);
            }
        }

        void DesenharServicoDeDentro(Rect conteudo)
        {
            Rect area = new Rect(conteudo.x + 26f * escalaUI, conteudo.y + 18f * escalaUI,
                                 conteudo.width - 52f * escalaUI,
                                 conteudo.height - 190f * escalaUI);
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
            if (!string.IsNullOrEmpty(mensagemVilarejo))
            {
                Rect msg = new Rect(conteudo.x + 26f * escalaUI,
                                    conteudo.yMax - 150f * escalaUI,
                                    conteudo.width - 52f * escalaUI, 62f * escalaUI);
                Painel(msg, true);
                GUI.Label(msg, mensagemVilarejo, estiloTextoCentro);
            }
            if (Botao(new Rect(conteudo.x + 26f * escalaUI,
                               conteudo.yMax - 76f * escalaUI,
                               380f * escalaUI, 60f * escalaUI),
                      "VOLTAR AO VILAREJO  (B)", true))
            {
                FecharVilarejo();
            }
        }

        void TituloConteudo(Rect area, string titulo)
        {
            GUI.Label(new Rect(area.x, area.y, area.width, 44f * escalaUI),
                      titulo, estiloSubtitulo);
        }

        void DesenharMenuVilarejo(Rect area)
        {
            TituloConteudo(area, "O coração da jornada");
            GUI.Label(new Rect(area.x, area.y + 58f * escalaUI, area.width, area.height - 58f * escalaUI),
                "HP " + save.hp + "/" + Regras.HpMax(save) +
                "    MP " + save.mp + "/" + Regras.MpMax(save) +
                "    Ouro carregado: " + save.ouro + "    No banco: " + save.banco + "\n\n" +
                TextoObjetivo() + "\n" +
                "Evento da semana: " + TextoEventoSemana() + " - " +
                (EventoAtualDef() != null ? EventoAtualDef().descricao : "") +
                "\n\n" +
                "Mercado: poções, antídoto, elixir e pergaminho de viagem.\n" +
                "Ferreiro: compre armas, escudos, roupas e cajados para a Bolsa.\n" +
                "Hospedaria: recupere todo o HP e MP por " + Regras.PrecoHospedaria + " de ouro.\n" +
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
            float y = area.y + 58f * escalaUI;
            float linhaH = 76f * escalaUI;
            for (int i = 0; i < Catalogo.Itens.Length; i++)
            {
                if (lojaAmbulante && i > 2) continue; // ambulante: so o basico
                ItemDef item = Catalogo.Itens[i];
                int preco = PrecoItem(i);
                Rect linha = new Rect(area.x, y, area.width, linhaH - 8f * escalaUI);
                Painel(linha, true);
                GUI.Label(new Rect(linha.x + 16f * escalaUI, linha.y + 6f * escalaUI,
                                   linha.width - 240f * escalaUI, 32f * escalaUI),
                          item.nome + "   (você tem " + save.QtdItem(i) + ")", estiloTexto);
                GUI.Label(new Rect(linha.x + 16f * escalaUI, linha.y + 38f * escalaUI,
                                   linha.width - 240f * escalaUI, 28f * escalaUI),
                          item.descricao, estiloPequeno);
                GUI.enabled = save.ouro >= preco;
                if (Botao(new Rect(linha.xMax - 210f * escalaUI, linha.y + 12f * escalaUI,
                                   194f * escalaUI, 46f * escalaUI),
                          "COMPRAR - " + preco + " ouro"))
                {
                    save.ouro -= preco;
                    save.Normalizar();
                    save.itens[i]++;
                    sons.Tocar("moeda");
                    mensagemVilarejo = "Comprou " + item.nome + ". Agora você tem " +
                                       save.QtdItem(i) + ".";
                    Salvar();
                }
                GUI.enabled = true;
                y += linhaH;
            }
            if (lojaAmbulante)
                GUI.Label(new Rect(area.x, y + 4f * escalaUI, area.width, 30f * escalaUI),
                          "Elixir e Pergaminho de Viagem só no mercado do vilarejo.",
                          estiloPequeno);
        }

        // Ferreiro (Lote 3): vende as proximas pecas colecionaveis de
        // cada slot; a peca comprada vai para a Bolsa e equipa la.
        void DesenharFerreiro(Rect area)
        {
            TituloConteudo(area, EventoAtivo(0)
                ? "Ferreiro (Armaria) - peças para a Bolsa (Feira: -20%!)"
                : "Ferreiro (Armaria) - peças para a Bolsa");
            GUI.Label(new Rect(area.x, area.y + 44f * escalaUI, area.width, 28f * escalaUI),
                      "Ouro carregado: " + save.ouro +
                      "   •   Comprou, vai para a Bolsa: equipe com Y/LB ou no canto BOLSA.",
                      estiloPequeno);
            float y = area.y + 80f * escalaUI;
            // 8 linhas cabendo na altura disponivel (TV e janela menor)
            float linhaH = Mathf.Min(62f * escalaUI,
                                     (area.height - 84f * escalaUI) / 8f);
            for (int slot = 0; slot < 4; slot++)
            {
                // Proximas duas pecas ainda nao possuídas do slot
                int mostradas = 0;
                for (int tier = 0; tier < 10 && mostradas < 2; tier++)
                {
                    int id = slot * 10 + tier;
                    if (save.equipamentos.Contains(id)) continue;
                    mostradas++;
                    EquipDef peca = Catalogo.EquipPorId(id);
                    Rect linha = new Rect(area.x, y, area.width, linhaH - 8f * escalaUI);
                    Painel(linha, true);
                    Circulo(new Rect(linha.x + 12f * escalaUI, linha.y + 12f * escalaUI,
                                     30f * escalaUI, 30f * escalaUI), peca.cor);
                    GUI.Label(new Rect(linha.x + 54f * escalaUI, linha.y + 5f * escalaUI,
                                       linha.width - 330f * escalaUI, 28f * escalaUI),
                              Catalogo.NomesPeca[slot] + ": " + peca.nome + "  (" +
                              Catalogo.NomesRaridade[Catalogo.RaridadeDoTier(tier)] + ")",
                              estiloTexto);
                    GUI.Label(new Rect(linha.x + 54f * escalaUI, linha.y + 32f * escalaUI,
                                       linha.width - 330f * escalaUI, 24f * escalaUI),
                              TextoStatsEquip(peca) + "   •   Equipado: " +
                              Catalogo.EquipPorId(Catalogo.EquipadoDoSlot(save, slot)).nome,
                              estiloPequeno);
                    int precoPeca = PrecoEquipamento(peca);
                    GUI.enabled = save.ouro >= precoPeca;
                    if (Botao(new Rect(linha.xMax - 256f * escalaUI,
                                       linha.y + 8f * escalaUI,
                                       240f * escalaUI, 40f * escalaUI),
                              "COMPRAR - " + precoPeca + " ouro"))
                    {
                        save.ouro -= precoPeca;
                        save.equipamentos.Add(id);
                        sons.Tocar("moeda");
                        mensagemVilarejo = peca.nome +
                            " foi para a Bolsa. Abra a Bolsa e confirme EQUIPAR!";
                        Salvar();
                    }
                    GUI.enabled = true;
                    y += linhaH;
                }
                if (mostradas == 0)
                {
                    GUI.Label(new Rect(area.x + 16f * escalaUI, y, area.width, 28f * escalaUI),
                              Catalogo.NomesSlotEquip[slot] +
                              ": coleção completa! O ferreiro está orgulhoso.",
                              estiloPequeno);
                    y += 34f * escalaUI;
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
            TituloConteudo(area, EventoAtivo(0) ? "Hospedaria (Feira: -20%!)" : "Hospedaria");
            GUI.Label(new Rect(area.x, area.y + 62f * escalaUI, area.width, 120f * escalaUI),
                "\"Uma cama macia e sopa quente, " + NomeHeroi() + "?\"\n\n" +
                "Dormir recupera 100% do HP e do MP e cura envenenamento.\n" +
                "Preço: " + PrecoHospedariaAtual() + " de ouro.\n" +
                "Agora: HP " + save.hp + "/" + Regras.HpMax(save) +
                "   MP " + save.mp + "/" + Regras.MpMax(save) +
                (save.envenenado ? "   (envenenado)" : ""),
                estiloTexto);
            bool precisa = save.hp < Regras.HpMax(save) || save.mp < Regras.MpMax(save) ||
                           save.envenenado;
            GUI.enabled = precisa && save.ouro >= PrecoHospedariaAtual();
            if (Botao(new Rect(area.x, area.y + 210f * escalaUI,
                               380f * escalaUI, 60f * escalaUI),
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
            if (!precisa)
                GUI.Label(new Rect(area.x, area.y + 286f * escalaUI, area.width, 30f * escalaUI),
                          "Você já está totalmente descansado.", estiloPequeno);
            else if (save.ouro < PrecoHospedariaAtual())
                GUI.Label(new Rect(area.x, area.y + 286f * escalaUI, area.width, 30f * escalaUI),
                          "Ouro carregado insuficiente. Saque no banco ou vença batalhas.",
                          estiloPequeno);
        }

        // Taverna (Lote 4): quadro com 3 missoes oferecidas, ate 2
        // ativas com progresso, entrega aqui mesmo e oferta nova ao
        // entregar. Dicas de fraqueza continuam embaixo.
        void DesenharTaverna(Rect area)
        {
            GarantirQuadroMissoes();
            TituloConteudo(area, "Taverna - quadro de missões");
            float y = area.y + 44f * escalaUI;
            float dicaH = 72f * escalaUI;
            float meioH = area.height - 44f * escalaUI - dicaH - 8f * escalaUI;
            int linhas = save.missoesAtivas.Count + save.missoesOfertadas.Count;
            float linhaH = linhas > 0
                ? Mathf.Clamp((meioH - 30f * escalaUI) / linhas,
                              42f * escalaUI, 68f * escalaUI)
                : 60f * escalaUI;

            if (save.missoesAtivas.Count == 0)
            {
                GUI.Label(new Rect(area.x, y, area.width, 28f * escalaUI),
                          "Nenhuma missão ativa. Aceite até 2 do quadro:",
                          estiloTexto);
                y += 30f * escalaUI;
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
                Rect linha = new Rect(area.x, y, area.width, linhaH - 6f * escalaUI);
                Painel(linha, true);
                if (pronta)
                    GUI.DrawTexture(new Rect(linha.x, linha.y,
                        8f * escalaUI, linha.height),
                        TexCor(new Color(0.45f, 0.90f, 0.45f)));
                GUI.Label(new Rect(linha.x + 16f * escalaUI, linha.y + 4f * escalaUI,
                                   linha.width - 440f * escalaUI,
                                   linha.height - 8f * escalaUI),
                          (pronta ? "★ PRONTA - " : "Em andamento - ") +
                          missao.nome + " (" + ProgressoMissao(i) + "/" +
                          missao.quantidade + ")\n" + missao.descricao +
                          "  Recompensa: " + TextoRecompensaMissao(missao),
                          estiloPequeno);
                GUI.enabled = pronta;
                if (Botao(new Rect(linha.xMax - 416f * escalaUI,
                                   linha.y + 8f * escalaUI,
                                   240f * escalaUI, linha.height - 16f * escalaUI),
                          pronta ? "ENTREGAR" : "ENTREGAR (falta)", true))
                {
                    mensagemVilarejo = EntregarMissao(indice);
                    return; // listas mudaram: redesenha no proximo frame
                }
                GUI.enabled = true;
                if (Botao(new Rect(linha.xMax - 164f * escalaUI,
                                   linha.y + 8f * escalaUI,
                                   148f * escalaUI, linha.height - 16f * escalaUI),
                          "DESISTIR"))
                {
                    mensagemVilarejo = "Você desistiu de \"" + missao.nome +
                        "\". Ela voltou ao quadro (progresso zerado).";
                    AbandonarMissao(indice);
                    return;
                }
                y += linhaH;
            }

            GUI.Label(new Rect(area.x, y, area.width, 28f * escalaUI),
                      "Quadro da taverna (" + save.missoesAtivas.Count +
                      "/2 ativas - entregue aqui para pegar a recompensa):",
                      estiloTexto);
            y += 30f * escalaUI;
            for (int i = 0; i < save.missoesOfertadas.Count; i++)
            {
                int id = save.missoesOfertadas[i];
                if (id < 0 || id >= Catalogo.Missoes.Length)
                {
                    Debug.LogWarning("[Quest] oferta de missao invalida pulada: " + id);
                    continue;
                }
                MissaoDef missao = Catalogo.Missoes[id];
                Rect linha = new Rect(area.x, y, area.width, linhaH - 6f * escalaUI);
                Painel(linha, true);
                GUI.Label(new Rect(linha.x + 16f * escalaUI, linha.y + 4f * escalaUI,
                                   linha.width - 230f * escalaUI,
                                   linha.height - 8f * escalaUI),
                          missao.nome +
                          ((id >= 0 && id < save.missoesFeitas.Count && save.missoesFeitas[id]) ? "  (já feita - pode repetir)" : "") +
                          "\n" + missao.descricao +
                          "  Recompensa: " + TextoRecompensaMissao(missao),
                          estiloPequeno);
                GUI.enabled = save.missoesAtivas.Count < 2;
                if (Botao(new Rect(linha.xMax - 200f * escalaUI,
                                   linha.y + 8f * escalaUI,
                                   184f * escalaUI, linha.height - 16f * escalaUI),
                          save.missoesAtivas.Count < 2 ? "ACEITAR" : "2 ATIVAS"))
                {
                    if (AceitarMissao(id))
                        mensagemVilarejo = "Missão aceita: " + missao.nome +
                            ". Complete e volte aqui para entregar!";
                    return;
                }
                GUI.enabled = true;
                y += linhaH;
            }

            // Dicas de fraqueza
            float dicaY = area.yMax - dicaH;
            Rect dica = new Rect(area.x, dicaY, area.width - 220f * escalaUI,
                                 dicaH - 8f * escalaUI);
            Painel(dica, true);
            dicaIndice = Mathf.Clamp(dicaIndice, 0,
                                     Catalogo.DicasTaverna.Length - 1);
            GUI.Label(new Rect(dica.x + 16f * escalaUI, dica.y + 8f * escalaUI,
                               dica.width - 32f * escalaUI, dica.height - 16f * escalaUI),
                      "Dica do taverneiro (" + Catalogo.NomesRegiao[dicaIndice] + "):\n" +
                      Catalogo.DicasTaverna[dicaIndice], estiloPequeno);
            if (Botao(new Rect(area.xMax - 204f * escalaUI, dicaY + 16f * escalaUI,
                               204f * escalaUI, 52f * escalaUI), "OUTRA DICA"))
            {
                dicaIndice = (dicaIndice + 1) % Catalogo.DicasTaverna.Length;
            }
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
            GUI.Label(new Rect(area.x + retrato + 20f * escalaUI, area.y,
                               area.width - retrato - 20f * escalaUI,
                               40f * escalaUI),
                      viajante.nome, estiloSubtitulo);
            GUI.Label(new Rect(area.x + retrato + 20f * escalaUI,
                               area.y + 42f * escalaUI,
                               area.width - retrato - 20f * escalaUI,
                               30f * escalaUI),
                      viajante.oficio + "  ·  " +
                      Catalogo.NomesRegiao[regiaoViajante] +
                      "  ·  Ouro: " + save.ouro + "  ·  HP " + save.hp + "/" +
                      Regras.HpMax(save) + "  MP " + save.mp + "/" +
                      Regras.MpMax(save), estiloPequenoCentro);

            float y = area.y + 112f * escalaUI;
            float linhaH = 74f * escalaUI;
            switch (viajanteAtual)
            {
                case 0: // Mercador: basico, preco de estrada
                    y = LinhaItemViajante(area, y, linhaH, 0);
                    y = LinhaItemViajante(area, y, linhaH, 1);
                    y = LinhaItemViajante(area, y, linhaH, 2);
                    GUI.Label(new Rect(area.x, y + 2f * escalaUI, area.width,
                                       28f * escalaUI),
                              "Elixir e Pergaminho só no mercado do vilarejo (ou com o bardo).",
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
                        GUI.Label(new Rect(linha.x + 60f * escalaUI,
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
                        GUI.Label(new Rect(linha.x + 16f * escalaUI,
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
                    GUI.Label(new Rect(linha.x + 16f * escalaUI,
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
                    GUI.Label(new Rect(linha.x + 16f * escalaUI,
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
                    GUI.Label(new Rect(linha2.x + 16f * escalaUI,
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

            float botoesY = area.yMax - 66f * escalaUI;
            if (Botao(new Rect(area.x, botoesY, 380f * escalaUI, 58f * escalaUI),
                      "VOLTAR AO MAPA  (B)", true))
                FecharVilarejo();
            if (Botao(new Rect(area.xMax - 380f * escalaUI, botoesY,
                               380f * escalaUI, 58f * escalaUI), "BOLSA"))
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
            GUI.Label(new Rect(linha.x + 16f * escalaUI, linha.y + 6f * escalaUI,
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
            GUI.Label(new Rect(area.x, area.y + 62f * escalaUI, area.width, 110f * escalaUI),
                "\"Ouro guardado aqui ninguém rouba, nem a derrota.\"\n\n" +
                "Ouro carregado: " + save.ouro + "\n" +
                "Guardado no banco: " + save.banco,
                estiloTexto);
            float y = area.y + 200f * escalaUI;
            int[] valores = { 50, 100, 500 };
            for (int i = 0; i < valores.Length; i++)
            {
                int valor = valores[i];
                GUI.enabled = save.ouro >= valor;
                if (Botao(new Rect(area.x + i * 240f * escalaUI, y,
                                   224f * escalaUI, 56f * escalaUI),
                          "DEPOSITAR " + valor))
                {
                    save.ouro -= valor;
                    save.banco += valor;
                    sons.Tocar("moeda");
                    mensagemVilarejo = "Depositou " + valor + ". Banco: " + save.banco + ".";
                    Salvar();
                }
                GUI.enabled = save.banco >= valor;
                if (Botao(new Rect(area.x + i * 240f * escalaUI, y + 72f * escalaUI,
                                   224f * escalaUI, 56f * escalaUI),
                          "SACAR " + valor))
                {
                    save.banco -= valor;
                    save.ouro += valor;
                    sons.Tocar("moeda");
                    mensagemVilarejo = "Sacou " + valor + ". Carregando: " + save.ouro + ".";
                    Salvar();
                }
                GUI.enabled = true;
            }
            GUI.enabled = save.ouro > 0;
            if (Botao(new Rect(area.x, y + 156f * escalaUI, 344f * escalaUI, 56f * escalaUI),
                      "DEPOSITAR TUDO (" + save.ouro + ")", true))
            {
                save.banco += save.ouro;
                save.ouro = 0;
                sons.Tocar("moeda");
                mensagemVilarejo = "Tudo guardado. Banco: " + save.banco + ".";
                Salvar();
            }
            GUI.enabled = save.banco > 0;
            if (Botao(new Rect(area.x + 364f * escalaUI, y + 156f * escalaUI,
                               344f * escalaUI, 56f * escalaUI),
                      "SACAR TUDO (" + save.banco + ")"))
            {
                save.ouro += save.banco;
                save.banco = 0;
                sons.Tocar("moeda");
                mensagemVilarejo = "Sacou tudo. Carregando: " + save.ouro + ".";
                Salvar();
            }
            GUI.enabled = true;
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
                Color fundoAnterior = GUI.backgroundColor;
                if (abaBolsa == i) GUI.backgroundColor = new Color(1.30f, 1.12f, 0.55f);
                if (Botao(new Rect(area.x + i * (abaW + 12f * escalaUI),
                                   area.y + 50f * escalaUI, abaW, 50f * escalaUI),
                          abas[i], abaBolsa == i))
                {
                    abaBolsa = i;
                    mensagemVilarejo = "";
                }
                GUI.backgroundColor = fundoAnterior;
            }
            Rect conteudo = new Rect(area.x, area.y + 114f * escalaUI,
                                     area.width, area.height - 114f * escalaUI);
            if (abaBolsa == 0) DesenharBolsaItens(conteudo);
            else if (abaBolsa == 1) DesenharBolsaEquipamentos(conteudo);
            else DesenharBolsaStatus(conteudo);
        }

        void DesenharBolsaItens(Rect area)
        {
            GUI.Label(new Rect(area.x, area.y, area.width, 32f * escalaUI),
                      "Itens (selecione e confirme para usar):", estiloTexto);
            float y = area.y + 42f * escalaUI;
            float passoItem = Mathf.Min(74f * escalaUI,
                                        (area.height - 46f * escalaUI) /
                                        Catalogo.Itens.Length);
            for (int i = 0; i < Catalogo.Itens.Length; i++)
            {
                Rect linha = new Rect(area.x, y, area.width, passoItem - 8f * escalaUI);
                Painel(linha, true);
                GUI.Label(new Rect(linha.x + 16f * escalaUI, linha.y + 6f * escalaUI,
                                   linha.width - 190f * escalaUI, 28f * escalaUI),
                          Catalogo.Itens[i].nome + "  x" + save.QtdItem(i), estiloTexto);
                GUI.Label(new Rect(linha.x + 16f * escalaUI, linha.y + 35f * escalaUI,
                                   linha.width - 190f * escalaUI, 26f * escalaUI),
                          Catalogo.Itens[i].descricao, estiloPequeno);
                GUI.enabled = save.QtdItem(i) > 0;
                if (Botao(new Rect(linha.xMax - 158f * escalaUI,
                                   linha.y + 11f * escalaUI,
                                   142f * escalaUI, 44f * escalaUI), "USAR"))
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
            // Filtro por slot
            float slotW = (area.width - 36f * escalaUI) / 4f;
            for (int slot = 0; slot < 4; slot++)
            {
                int quantidade = 0;
                foreach (int id in save.equipamentos)
                    if (id / 10 == slot) quantidade++;
                Color fundoAnterior = GUI.backgroundColor;
                if (slotBolsa == slot)
                    GUI.backgroundColor = new Color(1.30f, 1.12f, 0.55f);
                if (Botao(new Rect(area.x + slot * (slotW + 12f * escalaUI), area.y,
                                   slotW, 46f * escalaUI),
                          Catalogo.NomesSlotEquip[slot] + " (" + quantidade + "/10)",
                          slotBolsa == slot))
                {
                    slotBolsa = slot;
                    equipSelecionado = Catalogo.EquipadoDoSlot(save, slot);
                }
                GUI.backgroundColor = fundoAnterior;
            }

            float listaW = area.width * 0.56f;
            float listaY = area.y + 58f * escalaUI;
            // 10 pecas do slot cabendo sem cortar (TV e janela menor)
            float linhaH = Mathf.Min(47f * escalaUI,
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
                    // Silhueta do que falta colecionar
                    GUI.DrawTexture(rect, TexCor(new Color(0.16f, 0.14f, 0.12f, 0.85f)));
                    GUI.Label(new Rect(rect.x + 48f * escalaUI, rect.y + 8f * escalaUI,
                                       rect.width - 60f * escalaUI, 28f * escalaUI),
                              "???  (" +
                              Catalogo.NomesRaridade[Catalogo.RaridadeDoTier(tier)] +
                              " - ainda não achou)", estiloPequeno);
                    continue;
                }
                bool selecionada = id == equipSelecionado;
                Color fundoAnterior = GUI.backgroundColor;
                if (selecionada)
                    GUI.backgroundColor = new Color(1.28f, 1.10f, 0.60f);
                string rotulo = peca.nome +
                    (id == equipadoId ? "   ★ EQUIPADO" : "");
                if (Botao(rect, rotulo, selecionada))
                    equipSelecionado = id;
                GUI.backgroundColor = fundoAnterior;
                // Bolinha da cor da peca + raridade
                Circulo(new Rect(rect.x + 10f * escalaUI, rect.y + 9f * escalaUI,
                                 24f * escalaUI, 24f * escalaUI), peca.cor);
                GUI.Label(new Rect(rect.xMax - 150f * escalaUI,
                                   rect.y + 9f * escalaUI,
                                   140f * escalaUI, 24f * escalaUI),
                          Catalogo.NomesRaridade[Catalogo.RaridadeDoTier(tier)],
                          estiloPequeno);
            }

            // Detalhe da peca selecionada + comparacao + EQUIPAR
            float detalheX = area.x + listaW + 18f * escalaUI;
            Rect detalhe = new Rect(detalheX, listaY,
                                    area.xMax - detalheX,
                                    linhaH * 10f - 6f * escalaUI);
            PainelMadeira(detalhe);
            EquipDef sel = Catalogo.EquipPorId(equipSelecionado);
            EquipDef atual = Catalogo.EquipPorId(equipadoId);
            Circulo(new Rect(detalhe.x + 20f * escalaUI, detalhe.y + 18f * escalaUI,
                             64f * escalaUI, 64f * escalaUI), sel.cor);
            GUI.Label(new Rect(detalhe.x + 98f * escalaUI, detalhe.y + 16f * escalaUI,
                               detalhe.width - 116f * escalaUI, 58f * escalaUI),
                      sel.nome, estiloTexto);
            GUI.Label(new Rect(detalhe.x + 98f * escalaUI, detalhe.y + 72f * escalaUI,
                               detalhe.width - 116f * escalaUI, 26f * escalaUI),
                      Catalogo.NomesPeca[sel.slot] + " · " +
                      Catalogo.NomesRaridade[Catalogo.RaridadeDoTier(sel.tier)],
                      estiloPequeno);
            float dy = detalhe.y + 112f * escalaUI;
            GUI.Label(new Rect(detalhe.x + 20f * escalaUI, dy,
                               detalhe.width - 40f * escalaUI, 30f * escalaUI),
                      TextoStatsEquip(sel), estiloTexto);
            dy += 36f * escalaUI;
            GUI.Label(new Rect(detalhe.x + 20f * escalaUI, dy,
                               detalhe.width - 40f * escalaUI, 74f * escalaUI),
                      sel.descricao, estiloPequeno);
            dy += 82f * escalaUI;
            GUI.Label(new Rect(detalhe.x + 20f * escalaUI, dy,
                               detalhe.width - 40f * escalaUI, 96f * escalaUI),
                      "Comparando com o equipado (" + atual.nome + "):\n" +
                      ComparacaoEquip(sel, atual), estiloPequeno);
            dy += 104f * escalaUI;
            GUI.Label(new Rect(detalhe.x + 20f * escalaUI, dy,
                               detalhe.width - 40f * escalaUI, 30f * escalaUI),
                      "Stats do herói: Ataque " + Regras.Ataque(save) +
                      " · Defesa " + Regras.Defesa(save) +
                      " · Magia " + Regras.Magia(save), estiloPequeno);
            bool jaEquipado = equipSelecionado == equipadoId;
            GUI.enabled = !jaEquipado;
            if (Botao(new Rect(detalhe.x + 20f * escalaUI, detalhe.yMax - 76f * escalaUI,
                               detalhe.width - 40f * escalaUI, 60f * escalaUI),
                      jaEquipado ? "★ JÁ EQUIPADO" : "EQUIPAR", true))
            {
                EquiparPeca(equipSelecionado);
            }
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

        void DesenharBolsaStatus(Rect area)
        {
            string chaves = "";
            for (int i = 0; i < 5; i++)
                chaves += (save.TemChave(i) ? "[X] " : "[ ] ") + Catalogo.NomesChave[i] + "\n";
            string habilidades = "";
            bool alguma = false;
            for (int i = 0; i < 5; i++)
            {
                if (!save.TemHabilidade(i)) continue;
                alguma = true;
                habilidades += "- " + Catalogo.NomesRecompensaArena[i] + "\n";
            }
            if (!alguma) habilidades = "Nenhuma ainda. Vença as arenas das regiões!\n";
            string missao = TextoMissoesDetalhe();
            GUI.Label(new Rect(area.x, area.y, area.width, area.height),
                NomeHeroi() + " - Nível " + save.nivel +
                "   XP " + save.xp + "/" + Regras.XpParaProximoNivel(save) + "\n" +
                "HP " + save.hp + "/" + Regras.HpMax(save) +
                "   MP " + save.mp + "/" + Regras.MpMax(save) +
                (save.envenenado ? "   ENVENENADO" : "") + "\n" +
                "Ataque " + Regras.Ataque(save) +
                "   Defesa " + Regras.Defesa(save) +
                "   Magia " + Regras.Magia(save) + "\n" +
                "Ouro " + save.ouro + "   Banco " + save.banco + "\n\n" +
                "Equipado:\n" +
                "- " + Catalogo.EquipPorId(save.equipArma).nome + "\n" +
                "- " + Catalogo.EquipPorId(save.equipEscudo).nome + "\n" +
                "- " + Catalogo.EquipPorId(save.equipRoupa).nome + "\n" +
                "- " + Catalogo.EquipPorId(save.equipCajado).nome + "\n" +
                "Coleção: " + save.equipamentos.Count + "/40 peças\n\n" +
                "Chaves (" + save.TotalChaves + "/5):\n" + chaves + "\n" +
                "Recompensas de arena:\n" + habilidades + "\n" +
                missao + "\n" +
                "Evento da semana: " + TextoEventoSemana() +
                "   ·   Entregues: " + save.missoesConcluidasTotal,
                estiloTexto);
        }
    }
}
