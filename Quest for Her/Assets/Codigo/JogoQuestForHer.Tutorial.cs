using UnityEngine;

namespace QuestForHer
{
    // ------------------------------------------------------------------
    // Tutorial de dicas contextuais (Lote 10).
    //
    // Uma dica por vez, no contexto em que ela serve, e cada dica so
    // e marcada como aprendida quando o jogador FAZ a acao (girar a
    // roleta, andar na direcao, desfazer um passo, abrir a Bolsa...).
    // O cartao nao trava nada: nao pede confirmacao, nao rouba foco
    // de menu, nao consome entrada e some sozinho depois de alguns
    // segundos; se a acao nao foi feita, ele pode voltar numa proxima
    // vez do mesmo contexto, ate o teto de partidas.
    //
    // Teto: as dicas so aparecem nas 3 primeiras partidas (entrar no
    // jogo pelo titulo: Novo Jogo ou Continuar) e param de vez se a
    // partida atual ja passou de 60 turnos. Quem ja sabe nao e
    // incomodado: save antigo (versao < 7) com progresso vira
    // "tudo aprendido" na migracao do CarregarSave, sem tocar em
    // nenhum outro campo do save.
    //
    // Estado salvo: dois campos aditivos no SaveJogo (DadosQuest.cs)
    // -- tutorialDicasAprendidas (bits, um por dica) e
    // tutorialPartidas. Save sem os campos carrega com zero e a
    // migracao decide; o Normalizar so prende os valores na faixa.
    //
    // Integracao (hooks minimos, listados no relatorio do lote):
    // AtualizarTutorial() no Update, DesenharDicaTutorial() no
    // OnGUI, TutorialRegistrarPartida(...) em Novo Jogo/Continuar e
    // a migracao versao < 7 no CarregarSave. Todo o resto e leitura
    // de estado que ja existe (tela, estadoMapa, passos, pilha do
    // caminho, casa atual), sem hook em Interface/Batalha/Mapa.
    // ------------------------------------------------------------------
    public partial class JogoQuestForHer
    {
        // Indices das dicas (a ordem e a dos bits no save: dica nova
        // entra no FIM, nunca no meio, senao o bit muda de sentido).
        const int DicaRoleta = 0;
        const int DicaDirecao = 1;
        const int DicaVoltar = 2;
        const int DicaFimContagem = 3;
        const int DicaBolsa = 4;
        const int DicaMapa = 5;
        const int DicaPortao = 6;
        const int DicaBatalha = 7;
        const int DicaVilarejo = 8;
        const int TutorialTotalDicas = 9;
        const int TutorialTodasAprendidas = (1 << TutorialTotalDicas) - 1;
        const int TutorialTetoPartidas = 3;
        const int TutorialTetoTurnos = 60;
        const float TutorialTempoCartao = 9f;    // some sozinho
        const float TutorialEsperaRepetir = 25f; // nao volta grudado

        static readonly string[] TitulosDicasTutorial =
        {
            "Gire a roleta",
            "Escolha a direção",
            "Voltar devolve o passo",
            "Só para no fim da contagem",
            "Sua Bolsa",
            "Veja o mapa do alto",
            "Regiões em ordem",
            "Batalha por turnos",
            "Dentro do vilarejo"
        };

        static readonly string[] TextosDicasTutorial =
        {
            "Confirme a placa GIRAR ROLETA com [A]/Enter " +
            "(ou clique). O número que sair é quantas casas você " +
            "vai andar neste turno.",
            "Toque setas/WASD ou analógico/D-pad na direção da " +
            "casa destacada que você quer. Cada toque anda uma casa.",
            "Andou para o lado errado? Volte pelo caminho de onde " +
            "veio: o passo é devolvido e você tenta outra direção.",
            "Passar por cima de uma casa especial não dispara " +
            "nada. O efeito só acontece na casa onde você pousar " +
            "no último passo da roleta.",
            "Abra a Bolsa com [Y]/LB ou tecla I: só " +
            "equipamentos ficam lá. Item e status ficam nas Ações de Turno. Equipe peças " +
            "melhores quando ganhar.",
            "Aperte Start/RB ou Tab/M para ver o mundo inteiro " +
            "do alto: as regiões, os portões e onde fica cada chefe.",
            "Cada região tem um portão: a chave do chefe de uma " +
            "abre a próxima. Antes do chefe, liberte os 5 " +
            "vilarejos da região derrotando o chefe local de " +
            "cada um. A ordem é Vulcão, Deserto, Ilhas da " +
            "Tempestade, Floresta Anciã e Reino de Gelo.",
            "Escolha com direção e confirme com [A]/Enter: " +
            "ATACAR, MAGIA, DEFENDER, ITEM ou FUGIR. " +
            "Magia gasta MP, então guarde para quando precisar.",
            "Ande com WASD/setas ou analógico/D-pad. Perto de " +
            "uma casa ou de uma pessoa, confirme com [A]/Enter " +
            "para entrar ou conversar."
        };

        int dicaAtualTutorial = -1;
        float dicaInicioTutorial;
        float dicaFimTutorial;
        readonly float[] dicaProximaVezTutorial =
            new float[TutorialTotalDicas];
        bool dicaFimVistaTutorial;
        bool dicaPortaoVistaTutorial;
        bool dicaPortaoDisparadaTutorial; // tentou portao trancado
        int dicaPortaoCasaTutorial = -1;

        // Estado do frame anterior, para aprender pela acao sem
        // precisar de hook em cada ponto do jogo.
        bool tutorialPrevPronto;
        Tela tutorialTelaAnterior;
        EstadoMapa tutorialEstadoAnterior;
        int tutorialCasaAnterior = -1;
        int tutorialPassosAnterior = -1;
        int tutorialPilhaAnterior;
        int tutorialChavesAnterior;
        float tutorialAvisoPortaoAnterior = -10f;
        bool tutorialBatalhaOcupadaAnterior;

        bool DicaAprendidaTutorial(int dica)
        {
            return save != null &&
                   (save.tutorialDicasAprendidas & (1 << dica)) != 0;
        }

        int DicasAprendidasTutorial()
        {
            if (save == null) return 0;
            int n = 0;
            for (int i = 0; i < TutorialTotalDicas; i++)
                if (DicaAprendidaTutorial(i)) n++;
            return n;
        }

        bool TutorialAtivo()
        {
            if (save == null) return false;
            if (save.tutorialPartidas > TutorialTetoPartidas) return false;
            if (save.turnos >= TutorialTetoTurnos) return false;
            return DicasAprendidasTutorial() < TutorialTotalDicas;
        }

        // Chamado ao entrar no jogo pelo titulo. Novo Jogo comeca o
        // tutorial do zero (o save ja e novo); Continuar conta mais
        // uma partida rumo ao teto.
        void TutorialRegistrarPartida(bool novoJogo)
        {
            if (save == null) return;
            if (novoJogo)
            {
                save.tutorialPartidas = 1;
                save.tutorialDicasAprendidas = 0;
            }
            else
            {
                save.tutorialPartidas++;
            }
            dicaAtualTutorial = -1;
            dicaFimVistaTutorial = false;
            dicaPortaoVistaTutorial = false;
            dicaPortaoDisparadaTutorial = false;
            dicaPortaoCasaTutorial = -1;
            for (int i = 0; i < TutorialTotalDicas; i++)
                dicaProximaVezTutorial[i] = 0f;
            tutorialPrevPronto = false;
            Salvar();
        }

        void AprenderDicaTutorial(int dica)
        {
            if (save == null || DicaAprendidaTutorial(dica)) return;
            save.tutorialDicasAprendidas |= 1 << dica;
            if (dicaAtualTutorial == dica) dicaAtualTutorial = -1;
            Salvar();
        }

        // Overlay aberto manda na tela: a dica espera (sem gastar o
        // tempo do cartao) em vez de desenhar por cima de mensagem,
        // dialogo, pausa ou painel.
        bool TutorialBloqueadoPorOverlay()
        {
            return mensagemAberta || promptAberto || dialogoAberto ||
                   bauAberto || menuPausa || mapaMundiAberto ||
                   painelConquistas || painelHabilidades ||
                   painelMissoes || confirmarNovoJogo;
        }

        void AtualizarTutorial()
        {
            if (save == null) return;

            // Save que entrou no jogo sem passar pelo registro de
            // partida (ex.: migracao de save zerado): conta como a
            // primeira partida, sem zerar nada.
            if (save.tutorialPartidas == 0 &&
                (tela == Tela.Mapa || tela == Tela.VilarejoInterno ||
                 tela == Tela.Batalha))
            {
                save.tutorialPartidas = 1;
                Salvar();
            }

            DetectarAprendizadoTutorial();

            if (!TutorialAtivo())
            {
                // Tutorial acabou (teto de turnos/partidas ou tudo
                // aprendido): o cartao some de vez, senao ficava
                // desenhado para sempre (a expiracao fica abaixo).
                dicaAtualTutorial = -1;
                GuardarEstadoTutorial();
                return;
            }
            if (TutorialBloqueadoPorOverlay())
            {
                // Nao perde a dica da vez por causa de um overlay:
                // o relogio do cartao anda junto.
                if (dicaAtualTutorial >= 0)
                {
                    dicaInicioTutorial += Time.deltaTime;
                    dicaFimTutorial += Time.deltaTime;
                }
                GuardarEstadoTutorial();
                return;
            }

            if (dicaAtualTutorial >= 0 && Time.time >= dicaFimTutorial)
            {
                dicaProximaVezTutorial[dicaAtualTutorial] =
                    Time.time + TutorialEsperaRepetir;
                dicaAtualTutorial = -1;
            }

            int candidata = DicaDoContextoTutorial();
            if (candidata != dicaAtualTutorial)
            {
                if (candidata >= 0 &&
                    Time.time >= dicaProximaVezTutorial[candidata])
                {
                    dicaAtualTutorial = candidata;
                    dicaInicioTutorial = Time.time;
                    dicaFimTutorial = Time.time + TutorialTempoCartao;
                    if (candidata == DicaFimContagem)
                        dicaFimVistaTutorial = true;
                    if (candidata == DicaPortao)
                        dicaPortaoVistaTutorial = true;
                }
                else if (dicaAtualTutorial >= 0 &&
                         !DicaElegivelTutorial(dicaAtualTutorial))
                {
                    // Contexto acabou (ex.: comecou a andar com a
                    // dica da Bolsa na tela): esconde sem punir; ela
                    // pode voltar no proximo contexto igual.
                    dicaProximaVezTutorial[dicaAtualTutorial] =
                        Mathf.Max(dicaProximaVezTutorial[dicaAtualTutorial],
                                  Time.time + 3f);
                    dicaAtualTutorial = -1;
                }
            }

            GuardarEstadoTutorial();
        }

        void GuardarEstadoTutorial()
        {
            tutorialPrevPronto = true;
            tutorialTelaAnterior = tela;
            tutorialEstadoAnterior = estadoMapa;
            tutorialCasaAnterior = save.casaAtual;
            tutorialPassosAnterior = passosRestantes;
            tutorialPilhaAnterior = pilhaCaminhoTurno.Count;
            tutorialChavesAnterior = save.TotalChaves;
            tutorialAvisoPortaoAnterior = tempoUltimoAvisoPortao;
            tutorialBatalhaOcupadaAnterior = batalhaOcupada;
        }

        // Aprende pela acao feita, lendo transicoes do estado que o
        // jogo ja mantem. Nenhuma acao e exigida duas vezes: bit
        // ligado nunca desliga (exceto Novo Jogo, save novo).
        void DetectarAprendizadoTutorial()
        {
            if (!tutorialPrevPronto) return;
            bool noMapa = tela == Tela.Mapa;
            bool andando = noMapa &&
                (estadoMapa == EstadoMapa.Movendo ||
                 estadoMapa == EstadoMapa.EscolhendoCaminho);

            if (noMapa && estadoMapa == EstadoMapa.Girando)
                AprenderDicaTutorial(DicaRoleta);

            bool mudouCasa = save.casaAtual != tutorialCasaAnterior;
            if (andando && mudouCasa)
                AprenderDicaTutorial(DicaDirecao);
            // Desfazer encurta a pilha do caminho e devolve passo.
            if (andando &&
                (pilhaCaminhoTurno.Count < tutorialPilhaAnterior ||
                 passosRestantes > tutorialPassosAnterior))
                AprenderDicaTutorial(DicaVoltar);

            // Pousou no fim da contagem depois de ter visto a dica
            // passando por cima de casa especial: aprendeu a regra.
            if (noMapa && dicaFimVistaTutorial &&
                tutorialEstadoAnterior != EstadoMapa.AguardandoRoleta &&
                estadoMapa == EstadoMapa.AguardandoRoleta)
                AprenderDicaTutorial(DicaFimContagem);

            if (mapaMundiAberto)
                AprenderDicaTutorial(DicaMapa);
            if (tela == Tela.Vilarejo && subTelaVilarejo == 6)
                AprenderDicaTutorial(DicaBolsa);

            if (tela == Tela.Batalha &&
                (EntradaQuest.Confirmar ||
                 (batalhaOcupada && !tutorialBatalhaOcupadaAnterior)))
                AprenderDicaTutorial(DicaBatalha);

            if (tela == Tela.VilarejoInterno && EntradaQuest.Confirmar)
                AprenderDicaTutorial(DicaVilarejo);
            if (tela == Tela.Vilarejo && subTelaVilarejo >= 1 &&
                subTelaVilarejo <= 5)
                AprenderDicaTutorial(DicaVilarejo);

            // Portao trancado: o aviso do jogo dispara a dica.
            if (tempoUltimoAvisoPortao > tutorialAvisoPortaoAnterior &&
                !string.IsNullOrEmpty(ultimoAvisoPortao))
            {
                dicaPortaoDisparadaTutorial = true;
                dicaPortaoCasaTutorial = save.casaAtual;
            }
            if (dicaPortaoVistaTutorial &&
                (save.TotalChaves > tutorialChavesAnterior ||
                 (mudouCasa && dicaPortaoDisparadaTutorial &&
                  save.casaAtual != dicaPortaoCasaTutorial)))
                AprenderDicaTutorial(DicaPortao);
            // Dica geral da ordem (mostrada parado no mapa): aprende
            // ao pisar na proxima regiao do objetivo.
            if (dicaPortaoVistaTutorial && mapa != null)
            {
                CasaDados casa = mapa.Casa(save.casaAtual);
                if (casa != null && casa.regiao >= 1 &&
                    casa.regiao == save.ProximaRegiao())
                    AprenderDicaTutorial(DicaPortao);
            }
        }

        bool DicaElegivelTutorial(int dica)
        {
            if (DicaAprendidaTutorial(dica)) return false;
            switch (dica)
            {
                case DicaRoleta:
                    return tela == Tela.Mapa &&
                           estadoMapa == EstadoMapa.AguardandoRoleta &&
                           !historiaAtiva;
                case DicaDirecao:
                    return tela == Tela.Mapa &&
                           estadoMapa == EstadoMapa.EscolhendoCaminho;
                case DicaVoltar:
                    return tela == Tela.Mapa &&
                           (estadoMapa == EstadoMapa.EscolhendoCaminho ||
                            estadoMapa == EstadoMapa.Movendo) &&
                           pilhaCaminhoTurno.Count >= 2 &&
                           passosRestantes > 0;
                case DicaFimContagem:
                {
                    if (tela != Tela.Mapa || mapa == null ||
                        estadoMapa != EstadoMapa.EscolhendoCaminho ||
                        passosRestantes <= 0)
                        return false;
                    // Parado escolhendo o proximo passo em cima de
                    // casa especial, com passos sobrando: e aqui
                    // que a regra precisa ser dita.
                    CasaDados casa = mapa.Casa(save.casaAtual);
                    return casa != null &&
                           casa.TipoEnum != TipoCasa.Batalha &&
                           casa.TipoEnum != TipoCasa.Neutra;
                }
                case DicaBolsa:
                    // Depois da roleta, para nao empilhar tudo no
                    // primeiro turno.
                    return tela == Tela.Mapa &&
                           estadoMapa == EstadoMapa.AguardandoRoleta &&
                           DicaAprendidaTutorial(DicaRoleta) &&
                           !historiaAtiva;
                case DicaMapa:
                    return tela == Tela.Mapa &&
                           estadoMapa == EstadoMapa.AguardandoRoleta &&
                           DicaAprendidaTutorial(DicaRoleta) &&
                           !historiaAtiva;
                case DicaPortao:
                    if (tela != Tela.Mapa) return false;
                    if (dicaPortaoDisparadaTutorial) return true;
                    // Sem bater em portao nenhum, a ordem aparece
                    // parado no mapa a partir do terceiro turno,
                    // depois de Bolsa/Mapa na fila do contexto.
                    return estadoMapa == EstadoMapa.AguardandoRoleta &&
                           save.turnos >= 2 && !historiaAtiva;
                case DicaBatalha:
                    return tela == Tela.Batalha;
                case DicaVilarejo:
                    return tela == Tela.VilarejoInterno;
                default:
                    return false;
            }
        }

        // Uma dica por vez: a prioridade e do contexto atual, nao de
        // uma fila fixa. Andando, o que importa e direcao/voltar/
        // fim da contagem; parado, roleta e depois Bolsa/Mapa/
        // portao em sequencia (cooldown de quem nao foi aprendida
        // abre vez para a proxima no mesmo contexto).
        int DicaDoContextoTutorial()
        {
            int[] ordem;
            if (tela == Tela.Batalha)
                ordem = new[] { DicaBatalha };
            else if (tela == Tela.VilarejoInterno)
                ordem = new[] { DicaVilarejo };
            else if (tela == Tela.Mapa &&
                     estadoMapa != EstadoMapa.AguardandoRoleta)
                ordem = new[] { DicaFimContagem, DicaPortao,
                                DicaDirecao, DicaVoltar };
            else if (tela == Tela.Mapa)
                ordem = dicaPortaoDisparadaTutorial
                    ? new[] { DicaRoleta, DicaPortao, DicaBolsa,
                              DicaMapa }
                    : new[] { DicaRoleta, DicaBolsa, DicaMapa,
                              DicaPortao };
            else
                return -1;

            foreach (int dica in ordem)
                if (DicaElegivelTutorial(dica) &&
                    Time.time >= dicaProximaVezTutorial[dica])
                    return dica;
            // A dica atual continua valendo mesmo em cooldown de
            // repeticao (o cooldown e para a proxima exibicao).
            if (dicaAtualTutorial >= 0 &&
                DicaElegivelTutorial(dicaAtualTutorial))
                return dicaAtualTutorial;
            return -1;
        }

        // Cartao madeira/dourado do kit, no meio-direita da tela:
        // abaixo do HUD do topo (status/objetivo/evento) e do toast
        // central, acima dos botoes de canto e longe da roleta
        // (centro inferior) e das ACOES DE TURNO (esquerda). Na
        // batalha fica abaixo do painel do inimigo e acima dos
        // comandos; some durante o banner dramatico do chefe.
        void DesenharDicaTutorial()
        {
            if (dicaAtualTutorial < 0 || save == null) return;
            if (estiloTexto == null || estiloAcaoTitulo == null) return;
            if (TutorialBloqueadoPorOverlay()) return;
            if (tela == Tela.Titulo || tela == Tela.EscolhaHeroi ||
                tela == Tela.ComoJogar || tela == Tela.Vitoria)
                return;
            if (!string.IsNullOrEmpty(bannerChefe) &&
                Time.time < bannerTimer)
                return;
            if (transicaoAlpha > 0.35f) return;

            float largura = Mathf.Min(380f * escalaUI,
                                      Screen.width * 0.34f);
            float altura = 140f * escalaUI;
            float margem = 14f * escalaUI;
            // Entrada deslizando da direita, sem piscar.
            float entrada = Mathf.Clamp01(
                (Time.time - dicaInicioTutorial) / 0.30f);
            float deslize = (1f - entrada) * 26f * escalaUI;
            // Na batalha a UI mora no topo (29/12): o cartao desce
            // p/ logo abaixo do painel do inimigo, sem sobrepor.
            float cartaoY = tela == Tela.Batalha
                ? margem + Mathf.Min(196f * escalaUI,
                                     Screen.height * 0.30f) + 8f * escalaUI
                : 210f * escalaUI;
            Rect cartao = new Rect(
                Screen.width - margem - largura + deslize,
                cartaoY, largura, altura);

            PainelMadeira(cartao);

            float selo = 34f * escalaUI;
            Rect seloRect = new Rect(cartao.x + 16f * escalaUI,
                                     cartao.y + 14f * escalaUI,
                                     selo, selo);
            Circulo(seloRect, new Color(0.92f, 0.72f, 0.30f));
            RotuloUmaLinha(seloRect, "!", estiloSubtitulo);

            float tx = cartao.x + 62f * escalaUI;
            float tw = cartao.xMax - 18f * escalaUI - tx;
            RotuloUmaLinha(
                new Rect(tx, cartao.y + 12f * escalaUI, tw,
                         32f * escalaUI),
                TitulosDicasTutorial[dicaAtualTutorial],
                estiloAcaoTitulo);
            RotuloQuebra(
                new Rect(tx, cartao.y + 46f * escalaUI, tw,
                         64f * escalaUI),
                TextosDicasTutorial[dicaAtualTutorial],
                estiloAcaoSub);
            RotuloUmaLinha(
                new Rect(tx, cartao.yMax - 28f * escalaUI, tw,
                         22f * escalaUI),
                "Dica · some sozinha · aprendidas " +
                DicasAprendidasTutorial() + "/" + TutorialTotalDicas,
                estiloPequeno);
        }
    }
}
