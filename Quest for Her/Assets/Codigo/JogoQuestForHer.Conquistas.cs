using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // ------------------------------------------------------------------
    // Conquistas e progresso (Lote 9), no formato que o Edlu aprovou
    // no outro jogo: familias com niveis 1..5, card com nivel,
    // atual/meta, porcentagem e barra, recompensa de ouro/XP maior
    // nos niveis dificeis e paga UMA vez por nivel.
    //
    // Como nao duplica: save.conquistasPagas[i] guarda o maior nivel
    // ja pago da familia i. VerificarConquistas marca o nivel como
    // pago ANTES de entregar ouro/XP e salva; recarregar o save
    // nunca paga de novo. Save antigo (sem os campos do Lote 9)
    // carrega com contadores zerados e lista vazia/nula, que o
    // Normalizar + GarantirListaConquistas recriam/completam sem
    // indexar lista curta. O progresso que ja existe nos contadores
    // antigos (vitorias, nivel, chaves...) conta inteiro: na
    // primeira verificacao os niveis ja alcancados sao pagos de uma
    // vez, com um aviso-resumo se forem muitos.
    //
    // Integracao (coordenador): abrir pelo menu com AbrirConquistas,
    // desenhar com DesenharConquistas dentro do OnGUI (antes dos
    // overlays de mensagem), DesenharAvisoConquista por cima do HUD,
    // entrada com AtualizarEntradaConquistas e Registrar.../Verificar
    // nos pontos de acao. Detalhe no RELATORIO-LOTE9-CONQUISTAS.md.
    // ------------------------------------------------------------------
    public partial class JogoQuestForHer
    {
        // Tela de conquistas aberta (o coordenador tambem pode so
        // ligar esta flag e chamar DesenharConquistas; Abrir/
        // FecharConquistas fazem o resto: selecao, rolagem, aviso).
        public bool painelConquistas;

        enum FonteConquista
        {
            Vitorias, Nivel, Chaves, Arenas, Missoes, Turnos,
            ConversasCasa, Equipamentos, Banco, Derrotas,
            Baus, Eventos, Compras, Regiao, Vilarejos
        }

        class FamiliaConquista
        {
            public string nome;
            public string descricao;
            public FonteConquista fonte;
            public int regiao;          // so para FonteConquista.Regiao
            public int[] metas;         // 5 metas crescentes (niveis 1..5)
            public int ouroBase;        // recompensa do nivel 1
            public int xpBase;
            public Color cor;

            public FamiliaConquista(string nome, string descricao,
                FonteConquista fonte, int regiao, int[] metas,
                int ouroBase, int xpBase, Color cor)
            {
                this.nome = nome;
                this.descricao = descricao;
                this.fonte = fonte;
                this.regiao = regiao;
                this.metas = metas;
                this.ouroBase = ouroBase;
                this.xpBase = xpBase;
                this.cor = cor;
            }
        }

        // Recompensa do nivel = base x multiplicador: nivel dificil
        // paga bem mais (nivel 5 = 8x o nivel 1).
        static readonly int[] MultiplicadorConquista = { 1, 2, 3, 5, 8 };

        // 19 familias ligadas a contadores reais do save. As 13
        // primeiras reusam contadores existentes (baus/eventos/
        // compras sao os contadores novos do Lote 9); as 5 ultimas
        // sao os guardioes de cada regiao (derrotadosPorRegiao).
        // A ORDEM importa: conquistasPagas[i] aponta para ca. Familia
        // nova entra no FIM da lista, nunca no meio.
        static readonly FamiliaConquista[] FamiliasConquistas =
        {
            new FamiliaConquista("Caçador de Monstros",
                "Vença batalhas em qualquer região.",
                FonteConquista.Vitorias, 0,
                new[] { 1, 10, 25, 50, 100 }, 40, 15,
                new Color(0.85f, 0.35f, 0.25f)),
            new FamiliaConquista("Lenda Crescente",
                "Suba de nível na jornada por ela.",
                FonteConquista.Nivel, 0,
                new[] { 2, 5, 10, 15, 20 }, 50, 10,
                new Color(0.95f, 0.78f, 0.30f)),
            new FamiliaConquista("Chaves do Reino",
                "Conquiste as chaves dos subchefes das 5 regiões.",
                FonteConquista.Chaves, 0,
                new[] { 1, 2, 3, 4, 5 }, 100, 30,
                new Color(0.98f, 0.62f, 0.18f)),
            new FamiliaConquista("Campeão das Arenas",
                "Vença o desafio da arena de cada região.",
                FonteConquista.Arenas, 0,
                new[] { 1, 2, 3, 4, 5 }, 100, 30,
                new Color(0.90f, 0.50f, 0.16f)),
            new FamiliaConquista("Missões da Taverna",
                "Entregue missões do quadro da taverna.",
                FonteConquista.Missoes, 0,
                new[] { 1, 3, 6, 10, 20 }, 60, 20,
                new Color(0.72f, 0.55f, 0.32f)),
            new FamiliaConquista("Jornada Longa",
                "Complete turnos de viagem pelo tabuleiro.",
                FonteConquista.Turnos, 0,
                new[] { 7, 30, 70, 140, 280 }, 50, 18,
                new Color(0.45f, 0.65f, 0.85f)),
            new FamiliaConquista("Coração de Casa",
                "Converse com quem ficou protegendo o vilarejo.",
                FonteConquista.ConversasCasa, 0,
                new[] { 1, 5, 15, 30, 60 }, 40, 15,
                new Color(0.92f, 0.45f, 0.55f)),
            // Lote 14: catalogo de 30 pecas (arma/escudo/roupa,
            // 10 de cada). Metas proporcionais as antigas de 40
            // (x0,75): 6/10/16/24/40 -> 5/8/12/18/30, nivel 5 =
            // colecao completa (x/30). Nivel ja pago nao regride
            // nem paga de novo (conquistasPagas manda); quem ja
            // tinha peca bastante pode desbloquear o proximo
            // nivel na verificacao, sem duplicar recompensa.
            new FamiliaConquista("Colecionador",
                "Colete armas, escudos e roupas na Bolsa.",
                FonteConquista.Equipamentos, 0,
                new[] { 5, 8, 12, 18, 30 }, 60, 20,
                new Color(0.62f, 0.48f, 0.90f)),
            new FamiliaConquista("Fortuna Guardada",
                "Guarde ouro no banco do vilarejo (vale o saldo).",
                FonteConquista.Banco, 0,
                new[] { 100, 500, 1500, 3000, 6000 }, 50, 15,
                new Color(0.98f, 0.84f, 0.30f)),
            new FamiliaConquista("Nunca Desista",
                "Caia em batalha e levante para tentar de novo.",
                FonteConquista.Derrotas, 0,
                new[] { 1, 3, 5, 10, 20 }, 40, 20,
                new Color(0.55f, 0.60f, 0.70f)),
            new FamiliaConquista("Caçador de Baús",
                "Abra baús pelo caminho (vale até armadilha!).",
                FonteConquista.Baus, 0,
                new[] { 1, 5, 12, 25, 50 }, 50, 15,
                new Color(0.80f, 0.58f, 0.25f)),
            new FamiliaConquista("Estradas e Surpresas",
                "Pouse em casas de evento e viva o que vier.",
                FonteConquista.Eventos, 0,
                new[] { 1, 5, 12, 25, 50 }, 50, 15,
                new Color(0.40f, 0.78f, 0.60f)),
            new FamiliaConquista("Cliente do Vilarejo",
                "Compre na loja, no ferreiro e com viajantes.",
                FonteConquista.Compras, 0,
                new[] { 1, 5, 15, 30, 60 }, 40, 12,
                new Color(0.85f, 0.68f, 0.42f)),
            new FamiliaConquista("Guardião do Vulcão",
                "Derrote monstros no Vulcão.",
                FonteConquista.Regiao, 1,
                new[] { 3, 8, 15, 25, 40 }, 45, 15,
                new Color(0.95f, 0.40f, 0.16f)),
            new FamiliaConquista("Guardião do Deserto",
                "Derrote monstros no Deserto.",
                FonteConquista.Regiao, 2,
                new[] { 3, 8, 15, 25, 40 }, 45, 15,
                new Color(0.90f, 0.72f, 0.32f)),
            new FamiliaConquista("Guardião das Ilhas",
                "Derrote monstros nas Ilhas da Tempestade.",
                FonteConquista.Regiao, 3,
                new[] { 3, 8, 15, 25, 40 }, 45, 15,
                new Color(0.30f, 0.62f, 0.95f)),
            new FamiliaConquista("Guardião da Floresta",
                "Derrote monstros na Floresta Anciã.",
                FonteConquista.Regiao, 4,
                new[] { 3, 8, 15, 25, 40 }, 45, 15,
                new Color(0.35f, 0.75f, 0.40f)),
            new FamiliaConquista("Guardião do Gelo",
                "Derrote monstros no Reino de Gelo.",
                FonteConquista.Regiao, 5,
                new[] { 3, 8, 15, 25, 40 }, 45, 15,
                new Color(0.68f, 0.88f, 1.00f)),
            // Lote 13: familia nova entra no FIM (conquistasPagas
            // antigas continuam apontando para as mesmas familias).
            new FamiliaConquista("Libertador de Vilarejos",
                "Liberte os vilarejos locais das regiões (5 por região).",
                FonteConquista.Vilarejos, 0,
                new[] { 1, 5, 10, 15, 25 }, 60, 20,
                new Color(0.95f, 0.62f, 0.25f)),
        };

        int selecaoConquista;        // card focado (0..familias-1)
        int rolagemConquistas;       // primeira LINHA visivel da grade
        int linhasVisiveisConquistas = 3;
        bool verificandoConquistas;  // trava de reentrada (XP sobe nivel)
        float ultimaVerificacaoConquistas = -10f;

        // Fila de avisos de desbloqueio (cartao no canto da tela).
        readonly Queue<string> avisosConquista = new Queue<string>();
        string avisoConquistaAtual = "";
        float avisoConquistaAte;

        public int TotalFamiliasConquista
        {
            get { return FamiliasConquistas.Length; }
        }

        // Niveis ja pagos somando todas as familias (X de 90).
        public int TotalNiveisConquista()
        {
            if (save == null) return 0;
            GarantirListaConquistas();
            int total = 0;
            for (int i = 0; i < FamiliasConquistas.Length; i++)
                total += save.conquistasPagas[i];
            return total;
        }

        // Lista de niveis pagos sempre do tamanho do catalogo, sem
        // nunca indexar lista curta/nula de save antigo.
        void GarantirListaConquistas()
        {
            if (save == null) return;
            if (save.conquistasPagas == null)
                save.conquistasPagas = new List<int>();
            while (save.conquistasPagas.Count < FamiliasConquistas.Length)
                save.conquistasPagas.Add(0);
            for (int i = 0; i < save.conquistasPagas.Count; i++)
                save.conquistasPagas[i] =
                    Mathf.Clamp(save.conquistasPagas[i], 0, 5);
        }

        // Valor atual do contador real da familia (nunca negativo,
        // lista curta/nula vale 0 em vez de estourar indice).
        int ValorAtualConquista(FamiliaConquista familia)
        {
            if (save == null) return 0;
            switch (familia.fonte)
            {
                case FonteConquista.Vitorias:
                    return Mathf.Max(0, save.vitorias);
                case FonteConquista.Nivel:
                    return Mathf.Max(1, save.nivel);
                case FonteConquista.Chaves:
                    return save.TotalChaves;
                case FonteConquista.Arenas:
                {
                    int n = 0;
                    if (save.arenas != null)
                        foreach (bool vencida in save.arenas)
                            if (vencida) n++;
                    return n;
                }
                case FonteConquista.Missoes:
                    return Mathf.Max(0, save.missoesConcluidasTotal);
                case FonteConquista.Turnos:
                    return Mathf.Max(0, save.turnos);
                case FonteConquista.ConversasCasa:
                    return Mathf.Max(0, save.conversasCasa);
                case FonteConquista.Equipamentos:
                {
                    // Pecas DIFERENTES na Bolsa (repetida nao
                    // conta) e so do catalogo atual (0..29 no
                    // Lote 14): id velho fora dele nao infla o
                    // x/30 mesmo se ainda estiver na lista.
                    if (save.equipamentos == null) return 0;
                    var vistas = new List<int>();
                    foreach (int id in save.equipamentos)
                        if (id >= 0 &&
                            id < Catalogo.Equipamentos.Length &&
                            !vistas.Contains(id)) vistas.Add(id);
                    return vistas.Count;
                }
                case FonteConquista.Banco:
                    return Mathf.Max(0, save.banco);
                case FonteConquista.Derrotas:
                    return Mathf.Max(0, save.derrotas);
                case FonteConquista.Baus:
                    return Mathf.Max(0, save.bausAbertos);
                case FonteConquista.Eventos:
                    return Mathf.Max(0, save.eventosVividos);
                case FonteConquista.Compras:
                    return Mathf.Max(0, save.comprasFeitas);
                case FonteConquista.Vilarejos:
                    return save.TotalVilarejosLiberados();
                case FonteConquista.Regiao:
                    if (save.derrotadosPorRegiao != null &&
                        familia.regiao >= 0 &&
                        familia.regiao < save.derrotadosPorRegiao.Count)
                        return Mathf.Max(0,
                            save.derrotadosPorRegiao[familia.regiao]);
                    return 0;
                default:
                    return 0;
            }
        }

        // Quantas metas o valor ja alcanca (0..5).
        static int NivelPorValorConquista(FamiliaConquista familia,
                                          int valor)
        {
            int nivel = 0;
            for (int i = 0; i < familia.metas.Length; i++)
                if (valor >= familia.metas[i]) nivel = i + 1;
            return nivel;
        }

        static int OuroRecompensaConquista(FamiliaConquista familia,
                                           int nivel)
        {
            return familia.ouroBase *
                   MultiplicadorConquista[Mathf.Clamp(nivel - 1, 0, 4)];
        }

        static int XpRecompensaConquista(FamiliaConquista familia,
                                         int nivel)
        {
            return familia.xpBase *
                   MultiplicadorConquista[Mathf.Clamp(nivel - 1, 0, 4)];
        }

        // Verifica todas as familias e paga os niveis novos.
        // Retorna quantos niveis desbloquearam agora. Os avisos vao
        // para a fila do cartao (DesenharAvisoConquista); se forem
        // muitos de uma vez (save antigo na primeira verificacao),
        // vira um aviso-resumo so, para nao travar a tela por
        // minutos com cartao atras de cartao.
        public int VerificarConquistas()
        {
            string texto;
            return VerificarConquistasInterno(true, out texto);
        }

        // Mesma verificacao, mas devolve o texto dos desbloqueios
        // para colar numa mensagem que ja vai aparecer (vitoria,
        // entrega de missao...) em vez de enfileirar o cartao.
        // Use OU este OU VerificarConquistas, nao os dois, senao o
        // jogador le o mesmo desbloqueio duas vezes (a recompensa,
        // essa, nunca duplica: o nivel ja fica marcado como pago).
        public string VerificarConquistasTexto()
        {
            string texto;
            VerificarConquistasInterno(false, out texto);
            return texto;
        }

        int VerificarConquistasInterno(bool enfileirarAviso,
                                       out string textoDesbloqueios)
        {
            textoDesbloqueios = "";
            if (save == null || verificandoConquistas) return 0;
            var linhas = new List<string>();
            int ouroTotal = 0;
            int xpTotal = 0;
            verificandoConquistas = true;
            // try/finally: se algo escapar no meio (GanharXp,
            // lista), a trava nao fica ligada p/ o resto da sessao
            // desligando as conquistas sem aviso.
            try
            {
            GarantirListaConquistas();
            // XP de recompensa pode subir o nivel do heroi e
            // desbloquear "Lenda Crescente" na mesma passada: repete
            // ate nao nascer nivel novo (teto de voltas por seguranca;
            // cada nivel paga no maximo uma vez, entao termina).
            bool mudou = true;
            int voltas = 0;
            while (mudou && voltas < 10)
            {
                mudou = false;
                voltas++;
                for (int i = 0; i < FamiliasConquistas.Length; i++)
                {
                    FamiliaConquista familia = FamiliasConquistas[i];
                    int alcancado = NivelPorValorConquista(familia,
                        ValorAtualConquista(familia));
                    while (save.conquistasPagas[i] < alcancado)
                    {
                        // Marca como pago ANTES de entregar: mesmo
                        // que algo reentre aqui (subida de nivel),
                        // este nivel nunca paga segunda vez.
                        int nivel = ++save.conquistasPagas[i];
                        int ouro = OuroRecompensaConquista(familia, nivel);
                        int xp = XpRecompensaConquista(familia, nivel);
                        save.ouro += ouro;
                        ouroTotal += ouro;
                        xpTotal += xp;
                        string subida = xp > 0 ? GanharXp(xp) : "";
                        linhas.Add("★ CONQUISTA: " + familia.nome +
                                   " — Nível " + nivel + "/5  (+" + ouro +
                                   " de ouro, +" + xp + " de XP)" + subida);
                        mudou = true;
                    }
                }
            }
            }
            finally
            {
                verificandoConquistas = false;
            }
            ultimaVerificacaoConquistas = Time.time;
            if (linhas.Count == 0) return 0;
            if (sons != null) sons.Tocar("chave");
            Salvar();
            foreach (string linha in linhas)
                textoDesbloqueios += "\n" + linha;
            if (enfileirarAviso)
            {
                if (linhas.Count <= 3)
                {
                    foreach (string linha in linhas)
                        avisosConquista.Enqueue(linha);
                }
                else
                {
                    avisosConquista.Enqueue(
                        "★ " + linhas.Count + " níveis de conquista " +
                        "desbloqueados! +" + ouroTotal + " de ouro, +" +
                        xpTotal + " de XP.\nVeja tudo em CONQUISTAS.");
                }
            }
            return linhas.Count;
        }

        // ---- Contadores novos do Lote 9 ---------------------------
        // Cada Registrar soma 1, verifica conquistas e devolve o
        // texto de desbloqueio (ou "") para colar na mensagem que
        // ja vai aparecer, no mesmo padrao de RegistrarProgressoMissao.

        // Chamar quando o bau termina de abrir (qualquer resultado).
        public string RegistrarBauAberto()
        {
            if (save == null) return "";
            save.bausAbertos++;
            string texto = VerificarConquistasTexto();
            Salvar();
            return texto;
        }

        // Chamar ao resolver uma casa de evento.
        public string RegistrarEventoVivido()
        {
            if (save == null) return "";
            save.eventosVividos++;
            string texto = VerificarConquistasTexto();
            Salvar();
            return texto;
        }

        // Chamar a cada compra paga (loja, ferreiro, viajante).
        // Servico sem compra (dormir/curar/ouvir) nao conta aqui.
        public string RegistrarCompraFeita()
        {
            if (save == null) return "";
            save.comprasFeitas++;
            string texto = VerificarConquistasTexto();
            Salvar();
            return texto;
        }

        // ---- Tela de conquistas -----------------------------------

        public void AbrirConquistas()
        {
            painelConquistas = true;
            selecaoConquista = 0;
            rolagemConquistas = 0;
            // Paga na hora o que o save atual ja alcancou (inclui o
            // retroativo do save antigo, com aviso-resumo).
            VerificarConquistas();
        }

        public void FecharConquistas()
        {
            painelConquistas = false;
            if (sons != null) sons.Tocar("voltar");
        }

        // Entrada da tela (chamar do AtualizarEntrada quando
        // painelConquistas estiver aberto, no lugar do NavegarFoco:
        // a selecao aqui e a grade de cards, nao a lista de botoes).
        // Setas/WASD/D-pad/analogico movem o card focado, A/Enter
        // abre o detalhe, B/Esc fecha, rodinha do mouse rola.
        public void AtualizarEntradaConquistas()
        {
            if (!painelConquistas) return;
            int total = FamiliasConquistas.Length;
            Vector2 dir = EntradaQuest.Direcao;
            int passo = 0;
            if (dir.x > 0f) passo = 1;
            else if (dir.x < 0f) passo = -1;
            else if (dir.y < 0f) passo = 2;   // baixo: proxima linha
            else if (dir.y > 0f) passo = -2;  // cima: linha anterior
            if (passo != 0)
            {
                selecaoConquista = Mathf.Clamp(
                    selecaoConquista + passo, 0, total - 1);
                AjustarRolagemConquistas();
                if (sons != null) sons.Tocar("foco");
            }
            if (Mathf.Abs(EntradaQuest.ZoomDelta) > 0.01f)
            {
                int linhas = EntradaQuest.ZoomDelta > 0f ? -1 : 1;
                selecaoConquista = Mathf.Clamp(
                    selecaoConquista + linhas * 2, 0, total - 1);
                AjustarRolagemConquistas();
            }
            if (EntradaQuest.Confirmar)
                MostrarDetalheConquista(selecaoConquista);
            else if (EntradaQuest.Voltar)
                FecharConquistas();
        }

        void AjustarRolagemConquistas()
        {
            int linhaSelecao = selecaoConquista / 2;
            if (linhaSelecao < rolagemConquistas)
                rolagemConquistas = linhaSelecao;
            else if (linhaSelecao >=
                     rolagemConquistas + linhasVisiveisConquistas)
                rolagemConquistas = linhaSelecao -
                                    linhasVisiveisConquistas + 1;
            int totalLinhas = (FamiliasConquistas.Length + 1) / 2;
            rolagemConquistas = Mathf.Clamp(rolagemConquistas, 0,
                Mathf.Max(0, totalLinhas - linhasVisiveisConquistas));
        }

        void MostrarDetalheConquista(int indice)
        {
            if (save == null || indice < 0 ||
                indice >= FamiliasConquistas.Length) return;
            GarantirListaConquistas();
            FamiliaConquista familia = FamiliasConquistas[indice];
            int valor = ValorAtualConquista(familia);
            string texto = familia.descricao +
                           "\nSeu total até agora: " + valor;
            for (int nivel = 1; nivel <= 5; nivel++)
            {
                texto += "\nNível " + nivel + ": meta " +
                         familia.metas[nivel - 1] + "  —  +" +
                         OuroRecompensaConquista(familia, nivel) +
                         " de ouro, +" +
                         XpRecompensaConquista(familia, nivel) + " de XP" +
                         (save.conquistasPagas[indice] >= nivel
                             ? "  ★ conquistado" : "");
            }
            MostrarMensagem("★ " + familia.nome, texto);
        }

        // Painel de conquistas no kit madeira/dourado (mesmos
        // helpers das outras telas: PainelMadeira, Painel escuro,
        // Barra, RotuloUmaLinha). Chamar dentro do OnGUI, antes dos
        // overlays de mensagem (o detalhe do card abre por cima).
        public void DesenharConquistas()
        {
            if (!painelConquistas || save == null) return;
            // Contador pode ter mudado com a tela aberta (ou o
            // coordenador so ligou a flag): verifica no maximo 1x/s.
            if (Time.time - ultimaVerificacaoConquistas > 1f)
                VerificarConquistas();
            GarantirListaConquistas();

            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
                            TexCor(new Color(0f, 0f, 0f, 0.45f)));
            float largura = Mathf.Min(1020f * escalaUI,
                                      Screen.width * 0.96f);
            float altura = Mathf.Min(720f * escalaUI,
                                     Screen.height * 0.94f);
            Rect painel = new Rect((Screen.width - largura) / 2f,
                                   (Screen.height - altura) / 2f,
                                   largura, altura);
            PainelMadeira(painel);
            RotuloUmaLinha(new Rect(painel.x + 28f * escalaUI,
                               painel.y + 14f * escalaUI,
                               largura - 56f * escalaUI, 44f * escalaUI),
                      "★ CONQUISTAS ★", estiloSubtitulo);
            RotuloUmaLinha(new Rect(painel.x + 36f * escalaUI,
                               painel.y + 60f * escalaUI,
                               largura - 72f * escalaUI, 28f * escalaUI),
                      "Níveis desbloqueados: " + TotalNiveisConquista() +
                      " de " + (FamiliasConquistas.Length * 5) +
                      "  ·  recompensa uma vez por nível" +
                      "  ·  A/Enter: detalhes  ·  B/Esc: voltar",
                      estiloPequenoCentro);

            float areaY = painel.y + 98f * escalaUI;
            float areaH = painel.yMax - 92f * escalaUI - areaY;
            float cardH = 118f * escalaUI;
            float gap = 12f * escalaUI;
            linhasVisiveisConquistas = Mathf.Max(1,
                Mathf.FloorToInt((areaH + gap) / (cardH + gap)));
            AjustarRolagemConquistas();
            float cardW = (largura - 72f * escalaUI - gap) / 2f;
            int primeiro = rolagemConquistas * 2;
            int ultimo = Mathf.Min(FamiliasConquistas.Length,
                primeiro + linhasVisiveisConquistas * 2);
            for (int i = primeiro; i < ultimo; i++)
            {
                int posicao = i - primeiro;
                Rect card = new Rect(
                    painel.x + 36f * escalaUI +
                        (posicao % 2) * (cardW + gap),
                    areaY + (posicao / 2) * (cardH + gap),
                    cardW, cardH);
                DesenharCardConquista(card, i);
            }

            // Rodape: pagina anterior/proxima, pagina atual, voltar.
            int totalLinhas = (FamiliasConquistas.Length + 1) / 2;
            int totalPaginas = Mathf.Max(1, Mathf.CeilToInt(
                (float)totalLinhas / linhasVisiveisConquistas));
            int pagina = rolagemConquistas + linhasVisiveisConquistas >=
                         totalLinhas
                ? totalPaginas
                : Mathf.Clamp(
                    rolagemConquistas / linhasVisiveisConquistas + 1,
                    1, totalPaginas);
            float rodapeY = painel.yMax - 78f * escalaUI;
            float botaoW = 200f * escalaUI;
            GUI.enabled = rolagemConquistas > 0;
            if (BotaoConquista(new Rect(painel.x + 36f * escalaUI, rodapeY,
                                        botaoW, 56f * escalaUI),
                               "▲ ANTERIORES"))
            {
                selecaoConquista = Mathf.Clamp(selecaoConquista -
                    linhasVisiveisConquistas * 2, 0,
                    FamiliasConquistas.Length - 1);
                AjustarRolagemConquistas();
            }
            GUI.enabled = rolagemConquistas + linhasVisiveisConquistas <
                          totalLinhas;
            if (BotaoConquista(new Rect(
                    painel.x + 48f * escalaUI + botaoW, rodapeY,
                    botaoW, 56f * escalaUI), "▼ PRÓXIMAS"))
            {
                selecaoConquista = Mathf.Clamp(selecaoConquista +
                    linhasVisiveisConquistas * 2, 0,
                    FamiliasConquistas.Length - 1);
                AjustarRolagemConquistas();
            }
            GUI.enabled = true;
            RotuloUmaLinha(new Rect(
                    painel.x + 60f * escalaUI + botaoW * 2f, rodapeY,
                    largura - 96f * escalaUI - botaoW * 3f,
                    56f * escalaUI),
                "Página " + pagina + " de " + totalPaginas,
                estiloPequenoCentro);
            if (BotaoConquista(new Rect(painel.xMax - 36f * escalaUI -
                                        botaoW, rodapeY,
                                        botaoW, 56f * escalaUI),
                               "VOLTAR  [B]", true))
                FecharConquistas();
        }

        // Botao do rodape no mesmo kit, sem entrar na lista de foco
        // dos botoes (a navegacao desta tela e a grade de cards).
        bool BotaoConquista(Rect rect, string texto, bool grande = false)
        {
            bool habilitado = GUI.enabled;
            FundoBotaoKit(rect, grande, habilitado, false);
            GUIStyle estilo = grande ? estiloBotaoTextoGrande
                                     : estiloBotaoTexto;
            Color textoAnterior = estilo.normal.textColor;
            if (!habilitado)
                estilo.normal.textColor = new Color(0.78f, 0.78f, 0.80f);
            bool clicou = GUI.Button(rect, texto, estilo);
            estilo.normal.textColor = textoAnterior;
            if (clicou && sons != null) sons.Tocar("confirmar");
            return clicou;
        }

        void DesenharCardConquista(Rect card, int indice)
        {
            FamiliaConquista familia = FamiliasConquistas[indice];
            int valor = ValorAtualConquista(familia);
            int pago = save.conquistasPagas[indice];
            // Nivel exibido nunca regride: se o saldo do banco cair
            // depois de pago, o nivel continua conquistado.
            int nivel = Mathf.Max(pago,
                NivelPorValorConquista(familia, valor));
            bool completa = nivel >= 5;
            bool selecionado = indice == selecaoConquista;

            Painel(card, true);
            if (completa)
                MolduraRetangulo(new Rect(card.x + 3f * escalaUI,
                        card.y + 3f * escalaUI,
                        card.width - 6f * escalaUI,
                        card.height - 6f * escalaUI),
                    new Color(0.98f, 0.82f, 0.30f, 0.95f), 2f * escalaUI);
            if (selecionado)
                MolduraRetangulo(card,
                    new Color(1f, 0.82f, 0.30f, 0.98f), 3.5f * escalaUI);

            // Emblema: circulo na cor da familia com estrela.
            float emblema = 54f * escalaUI;
            Rect rectEmblema = new Rect(card.x + 14f * escalaUI,
                card.y + 12f * escalaUI, emblema, emblema);
            Circulo(rectEmblema, completa ? familia.cor
                : new Color(familia.cor.r, familia.cor.g, familia.cor.b,
                            0.45f));
            Color corAnterior = estiloSubtitulo.normal.textColor;
            estiloSubtitulo.normal.textColor = Color.white;
            RotuloUmaLinha(rectEmblema, "★", estiloSubtitulo);
            estiloSubtitulo.normal.textColor = corAnterior;

            float textoX = card.x + 80f * escalaUI;
            float textoW = card.width - 96f * escalaUI;
            RotuloUmaLinha(new Rect(textoX, card.y + 8f * escalaUI,
                               textoW - 92f * escalaUI, 30f * escalaUI),
                      familia.nome, estiloTexto);
            RotuloUmaLinha(new Rect(card.xMax - 104f * escalaUI,
                               card.y + 8f * escalaUI,
                               92f * escalaUI, 30f * escalaUI),
                      completa ? "COMPLETA" : "Nível " + nivel + "/5",
                      estiloPequeno);
            RotuloUmaLinha(new Rect(textoX, card.y + 38f * escalaUI,
                               textoW, 26f * escalaUI),
                      familia.descricao, estiloPequeno);

            // Pips dos 5 niveis + proxima recompensa.
            float pip = 13f * escalaUI;
            for (int i = 0; i < 5; i++)
                Circulo(new Rect(textoX + i * (pip + 6f * escalaUI),
                        card.y + 68f * escalaUI, pip, pip),
                    i < nivel
                        ? new Color(0.98f, 0.82f, 0.30f)
                        : new Color(0.30f, 0.24f, 0.18f, 0.95f));
            RotuloUmaLinha(new Rect(textoX + 5f * (pip + 6f * escalaUI) +
                               8f * escalaUI,
                               card.y + 62f * escalaUI,
                               textoW - 5f * (pip + 6f * escalaUI) -
                                   8f * escalaUI, 26f * escalaUI),
                      completa
                          ? "Todas as recompensas pegas ★"
                          : "Próxima: +" +
                            OuroRecompensaConquista(familia, nivel + 1) +
                            " ouro · +" +
                            XpRecompensaConquista(familia, nivel + 1) +
                            " XP",
                      estiloPequeno);

            // Barra atual/meta com porcentagem (formato aprovado).
            int meta = completa ? familia.metas[4]
                                : familia.metas[nivel];
            float fracao = meta > 0
                ? Mathf.Clamp01((float)valor / meta) : 1f;
            int porcentagem = completa ? 100
                : Mathf.Clamp(Mathf.FloorToInt(fracao * 100f), 0, 99);
            Barra(new Rect(card.x + 14f * escalaUI,
                      card.yMax - 34f * escalaUI,
                      card.width - 28f * escalaUI, 24f * escalaUI),
                  completa ? 1f : fracao,
                  completa ? new Color(0.45f, 0.85f, 0.40f)
                           : new Color(0.92f, 0.70f, 0.26f),
                  completa
                      ? valor + "/" + meta + " · 100%"
                      : valor + "/" + meta + " · " + porcentagem + "%");

            // Mouse: passar por cima foca, clicar abre o detalhe.
            if (card.Contains(Event.current.mousePosition) &&
                mouseConhecido &&
                Vector2.Distance(Event.current.mousePosition,
                                 mouseAnterior) > 3f)
                selecaoConquista = indice;
            if (GUI.Button(card, GUIContent.none, GUIStyle.none))
            {
                selecaoConquista = indice;
                MostrarDetalheConquista(indice);
            }
        }

        // Cartao de aviso de desbloqueio (canto superior direito,
        // por cima do HUD). Chamar todo frame dentro do OnGUI; a
        // fila anda sozinha, um cartao a cada ~4,5 s. Sem chamada,
        // os avisos ficam guardados na fila (nada se perde).
        public void DesenharAvisoConquista()
        {
            if (avisoConquistaAtual == "" && avisosConquista.Count > 0)
            {
                avisoConquistaAtual = avisosConquista.Dequeue();
                avisoConquistaAte = Time.time + 4.5f;
            }
            if (avisoConquistaAtual == "") return;
            if (Time.time > avisoConquistaAte)
            {
                avisoConquistaAtual = "";
                return;
            }
            float largura = Mathf.Min(440f * escalaUI,
                                      Screen.width * 0.92f);
            float altura = 96f * escalaUI;
            Rect cartao = new Rect(Screen.width - largura - 18f * escalaUI,
                                   18f * escalaUI, largura, altura);
            PainelMadeira(cartao);
            string texto = avisoConquistaAtual;
            if (avisosConquista.Count > 0)
                texto += "\n(+" + avisosConquista.Count + " aviso" +
                         (avisosConquista.Count > 1 ? "s" : "") + ")";
            RotuloQuebra(new Rect(cartao.x + 18f * escalaUI,
                             cartao.y + 10f * escalaUI,
                             largura - 36f * escalaUI,
                             altura - 20f * escalaUI),
                    texto, estiloPequenoCentro);
        }

        // Quantos avisos esperam na fila (para o coordenador, se
        // quiser segurar outra tela enquanto houver aviso).
        public int AvisosConquistaPendentes
        {
            get
            {
                return avisosConquista.Count +
                       (avisoConquistaAtual != "" ? 1 : 0);
            }
        }
    }
}
