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
        // 0 menu, 1 loja, 2 ferreiro, 3 hospedaria, 4 taverna, 5 banco, 6 bolsa
        int subTelaVilarejo;
        bool lojaAmbulante;
        bool apenasBolsa;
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

        void AbrirLojaAmbulante()
        {
            tela = Tela.Vilarejo;
            subTelaVilarejo = 1;
            lojaAmbulante = true;
            apenasBolsa = false;
            origemVilarejo = 3;
            mensagemVilarejo = "Mercador ambulante: \"Só o básico, viajante, e um " +
                               "pouquinho mais caro que na cidade.\"";
        }

        void AbrirBolsa()
        {
            tela = Tela.Vilarejo;
            subTelaVilarejo = 6;
            lojaAmbulante = false;
            apenasBolsa = true;
            origemVilarejo = 2;
            mensagemVilarejo = "";
        }

        void FecharVilarejo()
        {
            Salvar();
            sons.Tocar("clique");
            if (origemVilarejo == 1)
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
            float topo = 92f * escalaUI;
            float altura = Screen.height - topo - 16f * escalaUI;
            bool deDentro = origemVilarejo == 1;
            Rect menu = new Rect(16f * escalaUI, topo, 270f * escalaUI, altura);
            Rect conteudo = deDentro
                ? new Rect(16f * escalaUI, topo, Screen.width - 32f * escalaUI, altura)
                : new Rect(menu.xMax + 14f * escalaUI, topo,
                           Screen.width - menu.xMax - 30f * escalaUI, altura);
            if (!deDentro) Painel(menu);
            Painel(conteudo);
            if (deDentro)
            {
                DesenharServicoDeDentro(conteudo);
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
                      apenasBolsa || lojaAmbulante ? "VOLTAR AO MAPA" : "SAIR DO VILAREJO", true))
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
                TextoObjetivo() + "\n\n" +
                "Mercado: poções, antídoto, elixir e pergaminho de viagem.\n" +
                "Ferreiro: compre e aprimore arma, escudo, cajado e armadura.\n" +
                "Hospedaria: recupere todo o HP e MP por " + Regras.PrecoHospedaria + " de ouro.\n" +
                "Taverna: missões secundárias e dicas sobre as fraquezas dos monstros.\n" +
                "Banco: guarde o ouro para não perdê-lo se for derrotado.\n" +
                "Bolsa / Status: itens, equipamentos, chaves e habilidades.",
                estiloTexto);
        }

        int PrecoItem(int indice)
        {
            int preco = Catalogo.Itens[indice].preco;
            if (lojaAmbulante) preco = Mathf.RoundToInt(preco * 1.25f);
            return preco;
        }

        void DesenharLoja(Rect area)
        {
            TituloConteudo(area, lojaAmbulante ? "Mercador ambulante" : "Mercado & Loja de Itens");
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
                          item.nome + "   (você tem " + save.itens[i] + ")", estiloTexto);
                GUI.Label(new Rect(linha.x + 16f * escalaUI, linha.y + 38f * escalaUI,
                                   linha.width - 240f * escalaUI, 28f * escalaUI),
                          item.descricao, estiloPequeno);
                GUI.enabled = save.ouro >= preco;
                if (Botao(new Rect(linha.xMax - 210f * escalaUI, linha.y + 12f * escalaUI,
                                   194f * escalaUI, 46f * escalaUI),
                          "COMPRAR - " + preco + " ouro"))
                {
                    save.ouro -= preco;
                    save.itens[i]++;
                    sons.Tocar("moeda");
                    mensagemVilarejo = "Comprou " + item.nome + ". Agora você tem " +
                                       save.itens[i] + ".";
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

        int NivelEquipamento(int peca)
        {
            switch (peca)
            {
                case 0: return save.armaNivel;
                case 1: return save.escudoNivel;
                case 2: return save.cajadoNivel;
                default: return save.armaduraNivel;
            }
        }

        void SubirEquipamento(int peca)
        {
            switch (peca)
            {
                case 0: save.armaNivel++; break;
                case 1: save.escudoNivel++; break;
                case 2: save.cajadoNivel++; break;
                default: save.armaduraNivel++; break;
            }
        }

        string NomeBonusPeca(int peca)
        {
            switch (peca)
            {
                case 0: return "Ataque";
                case 2: return "Magia";
                default: return "Defesa";
            }
        }

        void DesenharFerreiro(Rect area)
        {
            TituloConteudo(area, "Ferreiro (Armaria)");
            float y = area.y + 58f * escalaUI;
            float linhaH = 82f * escalaUI;
            for (int peca = 0; peca < 4; peca++)
            {
                int nivel = NivelEquipamento(peca);
                Rect linha = new Rect(area.x, y, area.width, linhaH - 8f * escalaUI);
                Painel(linha, true);
                GUI.Label(new Rect(linha.x + 16f * escalaUI, linha.y + 6f * escalaUI,
                                   linha.width - 270f * escalaUI, 32f * escalaUI),
                          Catalogo.NomesPeca[peca] + ": " +
                          Catalogo.NomesEquipamento[peca, nivel] +
                          "  (+" + Catalogo.BonusEquipamento[peca, nivel] + " " +
                          NomeBonusPeca(peca) + ")", estiloTexto);
                if (nivel >= 5)
                {
                    GUI.Label(new Rect(linha.x + 16f * escalaUI, linha.y + 40f * escalaUI,
                                       linha.width - 270f * escalaUI, 28f * escalaUI),
                              "Nível máximo. O ferreiro está orgulhoso dessa peça.",
                              estiloPequeno);
                }
                else
                {
                    int preco = Catalogo.PrecoUpgrade[nivel];
                    GUI.Label(new Rect(linha.x + 16f * escalaUI, linha.y + 40f * escalaUI,
                                       linha.width - 270f * escalaUI, 28f * escalaUI),
                              "Próximo: " + Catalogo.NomesEquipamento[peca, nivel + 1] +
                              " (+" + Catalogo.BonusEquipamento[peca, nivel + 1] + " " +
                              NomeBonusPeca(peca) + ")", estiloPequeno);
                    GUI.enabled = save.ouro >= preco;
                    if (Botao(new Rect(linha.xMax - 240f * escalaUI, linha.y + 14f * escalaUI,
                                       224f * escalaUI, 48f * escalaUI),
                              "APRIMORAR - " + preco + " ouro"))
                    {
                        save.ouro -= preco;
                        SubirEquipamento(peca);
                        sons.Tocar("moeda");
                        mensagemVilarejo = "O ferreiro entregou: " +
                            Catalogo.NomesEquipamento[peca, NivelEquipamento(peca)] + "!";
                        Salvar();
                    }
                    GUI.enabled = true;
                }
                y += linhaH;
            }
        }

        void DesenharHospedaria(Rect area)
        {
            TituloConteudo(area, "Hospedaria");
            GUI.Label(new Rect(area.x, area.y + 62f * escalaUI, area.width, 120f * escalaUI),
                "\"Uma cama macia e sopa quente, " + NomeHeroi() + "?\"\n\n" +
                "Dormir recupera 100% do HP e do MP e cura envenenamento.\n" +
                "Preço: " + Regras.PrecoHospedaria + " de ouro.\n" +
                "Agora: HP " + save.hp + "/" + Regras.HpMax(save) +
                "   MP " + save.mp + "/" + Regras.MpMax(save) +
                (save.envenenado ? "   (envenenado)" : ""),
                estiloTexto);
            bool precisa = save.hp < Regras.HpMax(save) || save.mp < Regras.MpMax(save) ||
                           save.envenenado;
            GUI.enabled = precisa && save.ouro >= Regras.PrecoHospedaria;
            if (Botao(new Rect(area.x, area.y + 210f * escalaUI,
                               380f * escalaUI, 60f * escalaUI),
                      "DORMIR - " + Regras.PrecoHospedaria + " ouro", true))
            {
                save.ouro -= Regras.PrecoHospedaria;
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
            else if (save.ouro < Regras.PrecoHospedaria)
                GUI.Label(new Rect(area.x, area.y + 286f * escalaUI, area.width, 30f * escalaUI),
                          "Ouro carregado insuficiente. Saque no banco ou vença batalhas.",
                          estiloPequeno);
        }

        void DesenharTaverna(Rect area)
        {
            TituloConteudo(area, "Taverna");
            float y = area.y + 56f * escalaUI;
            if (save.missaoAtual >= 0)
            {
                MissaoDef atual = Catalogo.Missoes[save.missaoAtual];
                Rect caixa = new Rect(area.x, y, area.width, 86f * escalaUI);
                Painel(caixa, true);
                GUI.Label(new Rect(caixa.x + 16f * escalaUI, caixa.y + 8f * escalaUI,
                                   caixa.width - 32f * escalaUI, 32f * escalaUI),
                          "Missão atual: " + atual.nome + "  (" + save.missaoProgresso +
                          "/" + atual.quantidade + ")", estiloTexto);
                GUI.Label(new Rect(caixa.x + 16f * escalaUI, caixa.y + 42f * escalaUI,
                                   caixa.width - 32f * escalaUI, 34f * escalaUI),
                          atual.descricao + "  Recompensa: " + atual.recompensaOuro + " de ouro" +
                          (atual.recompensaItem >= 0
                              ? " + " + Catalogo.Itens[atual.recompensaItem].nome
                              : "") + ".", estiloPequeno);
                y += 100f * escalaUI;
            }
            else
            {
                GUI.Label(new Rect(area.x, y, area.width, 32f * escalaUI),
                          "Missões no quadro da taverna (uma por vez):", estiloTexto);
                y += 40f * escalaUI;
                for (int i = 0; i < Catalogo.Missoes.Length; i++)
                {
                    MissaoDef missao = Catalogo.Missoes[i];
                    Rect linha = new Rect(area.x, y, area.width, 58f * escalaUI);
                    Painel(linha, true);
                    GUI.Label(new Rect(linha.x + 16f * escalaUI, linha.y + 5f * escalaUI,
                                       linha.width - 230f * escalaUI, 28f * escalaUI),
                              missao.nome + (save.missoesFeitas[i] ? "  (concluída)" : ""),
                              estiloTexto);
                    GUI.Label(new Rect(linha.x + 16f * escalaUI, linha.y + 31f * escalaUI,
                                       linha.width - 230f * escalaUI, 24f * escalaUI),
                              missao.descricao + "  Recompensa: " + missao.recompensaOuro + " ouro" +
                              (missao.recompensaItem >= 0
                                  ? " + " + Catalogo.Itens[missao.recompensaItem].nome
                                  : ""), estiloPequeno);
                    GUI.enabled = !save.missoesFeitas[i];
                    if (Botao(new Rect(linha.xMax - 200f * escalaUI, linha.y + 8f * escalaUI,
                                       184f * escalaUI, 42f * escalaUI), "ACEITAR"))
                    {
                        save.missaoAtual = i;
                        save.missaoProgresso = 0;
                        mensagemVilarejo = "Missão aceita: " + missao.nome + ". Boa sorte!";
                        Salvar();
                    }
                    GUI.enabled = true;
                    y += 66f * escalaUI;
                }
            }
            // Dicas de fraqueza
            float dicaY = area.yMax - 118f * escalaUI;
            Rect dica = new Rect(area.x, dicaY, area.width - 220f * escalaUI, 104f * escalaUI);
            Painel(dica, true);
            GUI.Label(new Rect(dica.x + 16f * escalaUI, dica.y + 8f * escalaUI,
                               dica.width - 32f * escalaUI, dica.height - 16f * escalaUI),
                      "Dica do taverneiro (" + Catalogo.NomesRegiao[dicaIndice] + "):\n" +
                      Catalogo.DicasTaverna[dicaIndice], estiloPequeno);
            if (Botao(new Rect(area.xMax - 204f * escalaUI, dicaY + 24f * escalaUI,
                               204f * escalaUI, 56f * escalaUI), "OUTRA DICA"))
            {
                dicaIndice = (dicaIndice + 1) % Catalogo.DicasTaverna.Length;
            }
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

        void DesenharBolsa(Rect area)
        {
            TituloConteudo(area, "Bolsa / Status");
            float coluna = (area.width - 24f * escalaUI) / 2f;
            string chaves = "";
            for (int i = 0; i < 5; i++)
                chaves += (save.chaves[i] ? "[X] " : "[ ] ") + Catalogo.NomesChave[i] + "\n";
            string habilidades = "";
            bool alguma = false;
            for (int i = 0; i < 5; i++)
            {
                if (!save.habilidades[i]) continue;
                alguma = true;
                habilidades += "- " + Catalogo.NomesRecompensaArena[i] + "\n";
            }
            if (!alguma) habilidades = "Nenhuma ainda. Vença as arenas das regiões!\n";
            string missao = save.missaoAtual >= 0
                ? Catalogo.Missoes[save.missaoAtual].nome + " (" + save.missaoProgresso +
                  "/" + Catalogo.Missoes[save.missaoAtual].quantidade + ")"
                : "Nenhuma (pegue na taverna)";

            GUI.Label(new Rect(area.x, area.y + 56f * escalaUI, coluna, area.height - 56f * escalaUI),
                NomeHeroi() + " - Nível " + save.nivel +
                "   XP " + save.xp + "/" + Regras.XpParaProximoNivel(save) + "\n" +
                "HP " + save.hp + "/" + Regras.HpMax(save) +
                "   MP " + save.mp + "/" + Regras.MpMax(save) +
                (save.envenenado ? "   ENVENENADO" : "") + "\n" +
                "Ataque " + Regras.Ataque(save) +
                "   Defesa " + Regras.Defesa(save) +
                "   Magia " + Regras.Magia(save) + "\n" +
                "Ouro " + save.ouro + "   Banco " + save.banco + "\n\n" +
                "Equipamentos:\n" +
                "- " + Catalogo.NomesEquipamento[0, save.armaNivel] + "\n" +
                "- " + Catalogo.NomesEquipamento[1, save.escudoNivel] + "\n" +
                "- " + Catalogo.NomesEquipamento[2, save.cajadoNivel] + "\n" +
                "- " + Catalogo.NomesEquipamento[3, save.armaduraNivel] + "\n\n" +
                "Chaves (" + save.TotalChaves + "/5):\n" + chaves + "\n" +
                "Recompensas de arena:\n" + habilidades + "\n" +
                "Missão atual: " + missao,
                estiloTexto);

            float x = area.x + coluna + 24f * escalaUI;
            GUI.Label(new Rect(x, area.y + 56f * escalaUI, coluna, 34f * escalaUI),
                      "Itens (selecione e confirme para usar):", estiloTexto);
            float y = area.y + 98f * escalaUI;
            for (int i = 0; i < Catalogo.Itens.Length; i++)
            {
                Rect linha = new Rect(x, y, coluna, 66f * escalaUI);
                Painel(linha, true);
                GUI.Label(new Rect(linha.x + 14f * escalaUI, linha.y + 5f * escalaUI,
                                   linha.width - 160f * escalaUI, 28f * escalaUI),
                          Catalogo.Itens[i].nome + "  x" + save.itens[i], estiloTexto);
                GUI.Label(new Rect(linha.x + 14f * escalaUI, linha.y + 33f * escalaUI,
                                   linha.width - 160f * escalaUI, 26f * escalaUI),
                          Catalogo.Itens[i].descricao, estiloPequeno);
                GUI.enabled = save.itens[i] > 0;
                if (Botao(new Rect(linha.xMax - 132f * escalaUI, linha.y + 11f * escalaUI,
                                   118f * escalaUI, 44f * escalaUI), "USAR"))
                {
                    string resultado = UsarItem(i);
                    if (!string.IsNullOrEmpty(resultado))
                        mensagemVilarejo = resultado;
                }
                GUI.enabled = true;
                y += 74f * escalaUI;
            }
        }
    }
}
