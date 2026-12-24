using System.Collections.Generic;
using UnityEngine;

// Progresso, recordes, patente e conquistas do Orbit Dominion.
// Usa chaves NOVAS ("Orbit_Prog_*"): o save antigo do PerfilManager fica intacto.
public static class ProgressoOrbit
{
    public static int partidas = 0;
    public static int vitorias = 0;
    public static int derrotas = 0;
    public static int vitoriasLivre = 0;
    public static int fasesLabirintoVencidas = 0;   // total de vitórias de fase (com repetições)
    public static int melhorOnda = 0;               // recorde do modo Sobrevivência
    public static int basesDominadas = 0;           // casinhas capturadas pelo jogador
    public static int moedasGanhasTotal = 0;
    public static int sequenciaVitorias = 0;
    public static int maiorSequencia = 0;
    public static int xp = 0;

    // Contadores novos (22/12, conquistas/progresso): chaves
    // "Orbit_Prog_*" novas com padrão 0 — save antigo abre igual,
    // só começa a contar daqui para frente (nada é estimado para
    // trás). Quem alimenta cada um está no Registrar* dele.
    public static int tropasCriadas = 0;        // construção concluída na base central do jogador
    public static int poderesUsados = 0;        // Poder 1 + Poder 2 do líder do jogador
    public static int curaMedicoTotal = 0;      // pontos de vida curados pelo Médico do jogador
    public static int basesEvoluidas = 0;       // evoluções de base do jogador pagas com sucesso
    public static int inimigosDerrotados = 0;   // tropas inimigas destruídas (qualquer fonte do lado do jogador)
    public static int vitoriasSobrevivencia = 0; // Sobrevivência vencida (todas as ondas)

    // Contadores das famílias de conquista (23/12): chaves
    // novas, padrão 0, sem estimar o passado. Posto capturado
    // de neutro/inimigo vem do BaseController (dono anterior),
    // central inimiga derrubada idem (antes do fim da partida),
    // guarda neutro só conta se o tiro era do lado do jogador
    // (Projetil passa o dono) e nave inimiga derrubada é a
    // morte do líder inimigo (só o lado do jogador o atinge).
    public static int basesNeutrasDerrotadas = 0;   // postos que eram neutros
    public static int basesInimigasDerrotadas = 0;  // postos que eram do inimigo
    public static int basesCentraisDerrotadas = 0;  // centrais inimigas derrubadas
    public static int guardasNeutrosDerrotados = 0; // guardas de posto neutro
    public static int navesInimigasDerrubadas = 0;  // mortes do líder inimigo

    // "Derrotar bases" (exemplo do Edlu): posto neutro + posto
    // inimigo + central inimiga. Os postos reusam o contador
    // antigo basesDominadas (já contava neutra+inimiga), então
    // quem já jogou não recomeça do zero nesta família; os
    // contadores separados acima só contam daqui para frente.
    public static int BasesDerrotadasTotal =>
        (int)System.Math.Min(int.MaxValue,
            (long)Mathf.Max(0, basesDominadas) +
            Mathf.Max(0, basesCentraisDerrotadas));
    private static float curaMedicoAcumulada = 0f; // fração da cura, p/ não perder os decimais
    private static float ultimoSaveContadores = -999f;

    // Aviso temporário (conquista desbloqueada / nova patente): o
    // HUD desenha a pílula discreta no menu, no fim de partida e
    // na batalha, e some sozinho. Vários desbloqueios no mesmo
    // momento entram na FILA e aparecem um por vez (antes o
    // último sobrescrevia os outros e o aviso de vitória caía
    // fora da batalha, onde ninguém via).
    public static string toastConquista = "";
    public static float toastAteQuando = 0f;
    private static readonly Queue<string> filaToasts = new Queue<string>();

    private static void EnfileirarToast(string mensagem)
    {
        if (string.IsNullOrEmpty(toastConquista) ||
            Time.unscaledTime >= toastAteQuando)
        {
            toastConquista = mensagem;
            toastAteQuando = Time.unscaledTime + 4.5f;
        }
        else
        {
            filaToasts.Enqueue(mensagem);
        }
    }

    // Chamado pelo HUD ao desenhar: se o aviso atual expirou,
    // mostra o próximo da fila (ou limpa). Idempotente por tempo,
    // pode chamar em todo OnGUI.
    public static void AvancarToastSeExpirou()
    {
        if (string.IsNullOrEmpty(toastConquista) ||
            Time.unscaledTime < toastAteQuando)
            return;
        if (filaToasts.Count > 0)
        {
            toastConquista = filaToasts.Dequeue();
            toastAteQuando = Time.unscaledTime + 4.5f;
        }
        else
        {
            toastConquista = "";
        }
    }

    private static bool carregado = false;

    // ---- Conquistas por família (23/12, pedido do Edlu) ----
    // 20 famílias, cada uma evolui do nível 1 ao 5 (metas
    // crescentes sobre o MESMO contador real). São 100 níveis
    // de conquista no total; para chegar às 100 famílias que
    // ele quer no futuro, basta acrescentar linhas em
    // MontarConquistas (candidatas: partidas jogadas, tropas
    // embarcadas, coleção de soldados/skins, XP total...),
    // sem mexer em save, grade ou toast: tudo lê a lista.
    //
    // Recompensa de cada nível: XP + moedas, maior conforme a
    // dificuldade da família e o nível. O tipo de recompensa
    // já prevê o futuro que ele pediu (conquista liberar
    // nave/personagem/soldado/skin): basta pôr o tipo e o id
    // no nível; hoje TODOS os níveis são XP+moedas e nada é
    // liberado por conquista além do que já existe (o teste
    // com tudo grátis continua igual).
    public enum TipoRecompensaConquista
    {
        XpEMoedas,
        DesbloqueioNave,       // id = líder/nave do catálogo
        DesbloqueioPersonagem, // id = líder/personagem (mesmo catálogo hoje)
        DesbloqueioSoldado,    // id = tropa do catálogo
        DesbloqueioSkin        // id = skin do catálogo
    }

    public class NivelConquista
    {
        public int meta;
        public int recompensaXp;
        public int recompensaMoedas;
        public TipoRecompensaConquista tipoRecompensa =
            TipoRecompensaConquista.XpEMoedas;
        public int idDesbloqueio = -1;      // só p/ tipos de desbloqueio
        public string nomeDesbloqueio = ""; // texto do aviso futuro
    }

    public class FamiliaConquista
    {
        public string id;
        public string idEmblema; // PNG Conquista_<idEmblema> do kit
        public string nome;
        // Modelo com {0} = meta do próximo nível (ou a final).
        public string descricaoModelo;
        public NivelConquista[] niveis; // sempre 5, metas crescentes
        public System.Func<int> progressoAtual;

        // Contador real, sem teto (pode passar da meta final).
        public int ProgressoBruto =>
            progressoAtual != null ? progressoAtual() : 0;

        // Nível mais alto já desbloqueado/recompensado (0..5).
        public int NivelConcluido =>
            niveisDesbloqueados.TryGetValue(id, out int n) ? n : 0;

        public bool Concluida => NivelConcluido >= niveis.Length;

        // Nível em andamento (o da próxima meta); na família
        // fechada, continua 5.
        public int NivelAtual =>
            Concluida ? niveis.Length : NivelConcluido + 1;

        public NivelConquista ProximoNivel =>
            Concluida ? null : niveis[NivelConcluido];

        // Meta que a grade mostra: a do próximo nível, ou a
        // final quando a família já fechou.
        public int MetaAtual => Concluida
            ? niveis[niveis.Length - 1].meta
            : ProximoNivel.meta;

        // Atual com teto na meta mostrada (12/20, não 37/20).
        public int Progresso =>
            Mathf.Min(ProgressoBruto, MetaAtual);

        public float FracaoAtual => MetaAtual > 0
            ? Mathf.Clamp01(ProgressoBruto / (float)MetaAtual)
            : 0f;

        // Porcentagem da próxima meta; piso, para 19/20 ser
        // 95% e nunca 100% antes de desbloquear de verdade.
        public int PercentualAtual => Concluida
            ? 100
            : Mathf.Min(100,
                Mathf.FloorToInt(FracaoAtual * 100f));

        public string DescricaoAtual =>
            string.Format(descricaoModelo, MetaAtual);
    }

    // Nível recompensado por família (save novo, ver abaixo).
    private static readonly Dictionary<string, int>
        niveisDesbloqueados = new Dictionary<string, int>();

    private static List<FamiliaConquista> listaConquistas;

    public static List<FamiliaConquista> Conquistas
    {
        get
        {
            GarantirCarregado();
            if (listaConquistas == null) MontarConquistas();
            return listaConquistas;
        }
    }

    // Total de níveis de conquista (20 famílias x 5 = 100).
    public static int TotalNiveisConquistas
    {
        get
        {
            int total = 0;
            foreach (FamiliaConquista f in Conquistas)
                total += f.niveis.Length;
            return total;
        }
    }

    // Tabela das 20 famílias: metas 1..5 / XP 1..5 / moedas
    // 1..5. Ajustar dificuldade/recompensa é mexer só aqui.
    private static void MontarConquistas()
    {
        listaConquistas = new List<FamiliaConquista>
        {
            Familia("derrotar_bases", "senhor_das_bases", "Derrotar Bases",
                "Derrote {0} bases (postos neutros/inimigos + central)",
                new[] { 20, 50, 100, 200, 400 },
                new[] { 25, 50, 100, 200, 400 },
                new[] { 100, 200, 350, 600, 1000 },
                () => BasesDerrotadasTotal),
            Familia("vitorias", "primeira_vitoria", "Vitórias",
                "Vença {0} partidas",
                new[] { 1, 10, 25, 50, 100 },
                new[] { 15, 40, 80, 160, 320 },
                new[] { 50, 150, 300, 500, 900 },
                () => vitorias),
            Familia("sequencia_vitorias", "imparavel",
                "Sequência de Vitórias",
                "Vença {0} partidas seguidas",
                new[] { 3, 5, 8, 12, 20 },
                new[] { 20, 45, 90, 180, 360 },
                new[] { 80, 180, 350, 600, 1000 },
                () => maiorSequencia),
            Familia("vitorias_livre", "batalha_livre_5",
                "Dono do Campo (Livre)",
                "Vença {0} partidas no modo Livre",
                new[] { 3, 10, 20, 40, 75 },
                new[] { 15, 40, 80, 160, 320 },
                new[] { 60, 150, 300, 550, 900 },
                () => vitoriasLivre),
            Familia("campanha_fases", "explorador_labirinto",
                "Campanha: Fases Vencidas",
                "Vença {0} fases da Campanha (vale repetir)",
                new[] { 5, 15, 30, 60, 120 },
                new[] { 20, 50, 100, 200, 400 },
                new[] { 80, 200, 400, 700, 1100 },
                () => fasesLabirintoVencidas),
            Familia("campanha_distintas", "lenda_campanha",
                "Campanha: Exploração",
                "Complete {0} fases distintas da Campanha (de 30)",
                new[] { 5, 10, 15, 22, 30 },
                new[] { 25, 60, 120, 240, 480 },
                new[] { 100, 250, 500, 800, 1500 },
                () => PerfilManager.Instance != null
                    ? PerfilManager.Instance
                        .FasesCampanhaConcluidasDistintas() : 0),
            Familia("sobrevivencia_onda", "sobrevivente",
                "Sobrevivência: Recorde de Onda",
                "Chegue à onda {0} no modo Sobrevivência",
                new[] { 2, 4, 6, 8, 10 },
                new[] { 10, 25, 50, 100, 200 },
                new[] { 50, 100, 200, 350, 600 },
                () => melhorOnda),
            Familia("sobrevivencia_vitorias", "ultima_onda",
                "Sobrevivência: Vitórias",
                "Vença a Sobrevivência {0} vez(es) (todas as ondas)",
                new[] { 1, 3, 5, 10, 20 },
                new[] { 50, 100, 200, 350, 600 },
                new[] { 200, 350, 600, 1000, 1800 },
                () => vitoriasSobrevivencia),
            Familia("bases_neutras", "dominador",
                "Postos Neutros Derrotados",
                "Derrote {0} postos avançados neutros",
                new[] { 10, 25, 50, 100, 200 },
                new[] { 20, 45, 90, 180, 360 },
                new[] { 80, 180, 350, 600, 1000 },
                () => basesNeutrasDerrotadas),
            Familia("bases_inimigas", "dominador",
                "Postos Inimigos Retomados",
                "Retome {0} postos avançados do inimigo",
                new[] { 5, 15, 30, 60, 120 },
                new[] { 25, 60, 120, 240, 480 },
                new[] { 100, 220, 450, 750, 1300 },
                () => basesInimigasDerrotadas),
            Familia("bases_centrais", "senhor_das_bases",
                "Bases Centrais Derrotadas",
                "Derrube {0} base(s) central(is) inimiga(s)",
                new[] { 1, 5, 15, 30, 60 },
                new[] { 30, 75, 150, 300, 550 },
                new[] { 120, 300, 550, 900, 1600 },
                () => basesCentraisDerrotadas),
            Familia("tropas_criadas", "exercito",
                "Exército em Marcha",
                "Crie {0} tropas na base central",
                new[] { 10, 50, 150, 400, 1000 },
                new[] { 10, 30, 70, 140, 280 },
                new[] { 40, 120, 250, 450, 800 },
                () => tropasCriadas),
            Familia("inimigos_derrotados", "cacador", "Caçador",
                "Derrote {0} tropas inimigas",
                new[] { 25, 100, 300, 800, 2000 },
                new[] { 15, 40, 85, 170, 340 },
                new[] { 50, 150, 300, 550, 950 },
                () => inimigosDerrotados),
            Familia("guardas_neutros", "cacador",
                "Guardas Neutros Derrotados",
                "Derrote {0} guardas de postos neutros",
                new[] { 10, 30, 75, 150, 300 },
                new[] { 10, 30, 70, 140, 280 },
                new[] { 50, 130, 280, 500, 900 },
                () => guardasNeutrosDerrotados),
            Familia("nave_inimiga", "poder_total",
                "Derrubar a Nave Inimiga",
                "Derrube a nave inimiga {0} vez(es)",
                new[] { 1, 5, 15, 40, 100 },
                new[] { 20, 50, 110, 220, 420 },
                new[] { 80, 200, 400, 700, 1200 },
                () => navesInimigasDerrubadas),
            Familia("poderes_usados", "poder_total", "Poder Total",
                "Use os poderes da nave {0} vezes",
                new[] { 5, 25, 75, 200, 500 },
                new[] { 10, 30, 70, 140, 280 },
                new[] { 40, 120, 250, 450, 800 },
                () => poderesUsados),
            Familia("cura_medico", "anjo_da_guarda",
                "Anjo da Guarda",
                "Cure {0} de vida com o Caminhão Médico",
                new[] { 250, 1000, 3000, 8000, 20000 },
                new[] { 15, 40, 85, 170, 340 },
                new[] { 50, 150, 320, 600, 1000 },
                () => curaMedicoTotal),
            Familia("bases_evoluidas", "fortaleza", "Fortaleza",
                "Evolua bases {0} vezes",
                new[] { 3, 10, 25, 60, 150 },
                new[] { 15, 40, 85, 170, 340 },
                new[] { 50, 150, 300, 550, 950 },
                () => basesEvoluidas),
            Familia("moedas_ganhas", "magnata", "Magnata",
                "Ganhe {0} moedas no total (prêmios de partida)",
                new[] { 1000, 5000, 15000, 40000, 100000 },
                new[] { 15, 40, 85, 170, 340 },
                new[] { 50, 150, 300, 550, 950 },
                () => moedasGanhasTotal),
            // Colecionador conta a compra REAL (save), não o
            // "tudo liberado" do teste: no teste o progresso
            // fica parado — é o honesto, e a descrição diz.
            Familia("colecionador", "colecionador", "Colecionador",
                "Tenha {0} naves/personagens (compra real)",
                new[] { 2, 4, 6, 8, 10 },
                new[] { 20, 50, 110, 220, 420 },
                new[] { 80, 200, 400, 700, 1200 },
                () => PerfilManager.Instance != null
                    ? PerfilManager.Instance
                        .QuantidadeLideresCompradosReais() : 0),
        };
    }

    private static FamiliaConquista Familia(
        string id, string idEmblema, string nome,
        string descricaoModelo, int[] metas, int[] xpPorNivel,
        int[] moedasPorNivel, System.Func<int> progresso)
    {
        NivelConquista[] niveis = new NivelConquista[metas.Length];
        for (int i = 0; i < metas.Length; i++)
        {
            niveis[i] = new NivelConquista
            {
                meta = metas[i],
                recompensaXp = xpPorNivel[i],
                recompensaMoedas = moedasPorNivel[i]
                // tipoRecompensa/idDesbloqueio: futuro (ver
                // TipoRecompensaConquista). Hoje, XP+moedas.
            };
        }
        return new FamiliaConquista
        {
            id = id,
            idEmblema = idEmblema,
            nome = nome,
            descricaoModelo = descricaoModelo,
            niveis = niveis,
            progressoAtual = progresso
        };
    }

    // Migração das 20 conquistas antigas (save
    // "Orbit_Conquista_<id>"): quem já tinha desbloqueado (e
    // recebido as moedas) entra na família nova com os níveis
    // cuja meta a conquista antiga já cobria, SEM pagar de
    // novo. Nível novo cuja meta já passou mas a antiga não
    // cobria (ex.: Derrotar Bases Nv.1 = 20, antiga era 10)
    // paga normalmente na primeira verificação. As chaves
    // antigas ficam no save, intocadas.
    private static readonly (string familia, string antiga, int nivel)[]
        MigracaoConquistasAntigas =
    {
        ("derrotar_bases", "senhor_das_bases", 2),
        ("vitorias", "primeira_vitoria", 1),
        ("vitorias", "veterano", 2),
        ("sequencia_vitorias", "imparavel", 2),
        ("vitorias_livre", "batalha_livre_5", 1),
        ("campanha_fases", "explorador_labirinto", 1),
        ("campanha_fases", "mestre_labirinto", 2),
        ("campanha_distintas", "lenda_campanha", 5),
        ("sobrevivencia_onda", "sobrevivente", 2),
        ("sobrevivencia_onda", "muralha_viva", 5),
        ("sobrevivencia_vitorias", "ultima_onda", 1),
        ("tropas_criadas", "exercito", 2),
        ("inimigos_derrotados", "cacador", 2),
        ("poderes_usados", "poder_total", 2),
        ("cura_medico", "anjo_da_guarda", 2),
        ("bases_evoluidas", "fortaleza", 2),
        ("moedas_ganhas", "magnata", 2),
        ("colecionador", "colecionador", 2),
    };

    public static void GarantirCarregado()
    {
        if (carregado) return;
        carregado = true;
        partidas = PlayerPrefs.GetInt("Orbit_Prog_Partidas", 0);
        vitorias = PlayerPrefs.GetInt("Orbit_Prog_Vitorias", 0);
        derrotas = PlayerPrefs.GetInt("Orbit_Prog_Derrotas", 0);
        vitoriasLivre = PlayerPrefs.GetInt("Orbit_Prog_VitoriasLivre", 0);
        fasesLabirintoVencidas = PlayerPrefs.GetInt("Orbit_Prog_FasesLabirinto", 0);
        melhorOnda = PlayerPrefs.GetInt("Orbit_Prog_MelhorOnda", 0);
        basesDominadas = PlayerPrefs.GetInt("Orbit_Prog_BasesDominadas", 0);
        moedasGanhasTotal = PlayerPrefs.GetInt("Orbit_Prog_MoedasGanhas", 0);
        sequenciaVitorias = PlayerPrefs.GetInt("Orbit_Prog_Sequencia", 0);
        maiorSequencia = PlayerPrefs.GetInt("Orbit_Prog_MaiorSequencia", 0);
        xp = PlayerPrefs.GetInt("Orbit_Prog_XP", 0);
        tropasCriadas = PlayerPrefs.GetInt("Orbit_Prog_TropasCriadas", 0);
        poderesUsados = PlayerPrefs.GetInt("Orbit_Prog_PoderesUsados", 0);
        curaMedicoAcumulada = PlayerPrefs.GetFloat("Orbit_Prog_CuraMedico", 0f);
        curaMedicoTotal = Mathf.FloorToInt(curaMedicoAcumulada);
        basesEvoluidas = PlayerPrefs.GetInt("Orbit_Prog_BasesEvoluidas", 0);
        inimigosDerrotados = PlayerPrefs.GetInt("Orbit_Prog_InimigosDerrotados", 0);
        vitoriasSobrevivencia = PlayerPrefs.GetInt("Orbit_Prog_VitoriasSobrevivencia", 0);
        basesNeutrasDerrotadas = PlayerPrefs.GetInt("Orbit_Prog_BasesNeutrasDerrotadas", 0);
        basesInimigasDerrotadas = PlayerPrefs.GetInt("Orbit_Prog_BasesInimigasDerrotadas", 0);
        basesCentraisDerrotadas = PlayerPrefs.GetInt("Orbit_Prog_BasesCentraisDerrotadas", 0);
        guardasNeutrosDerrotados = PlayerPrefs.GetInt("Orbit_Prog_GuardasNeutrosDerrotados", 0);
        navesInimigasDerrubadas = PlayerPrefs.GetInt("Orbit_Prog_NavesInimigasDerrubadas", 0);

        // Nível recompensado por família: chave nova
        // "Orbit_ConquistaFam_<id>_Nivel" (0..5). Sem a chave
        // (save antigo), semeia pela migração das conquistas
        // antigas e grava já, para não semear de novo depois.
        niveisDesbloqueados.Clear();
        if (listaConquistas == null) MontarConquistas();
        bool semeouMigracao = false;
        foreach (FamiliaConquista f in listaConquistas)
        {
            string chave = "Orbit_ConquistaFam_" + f.id + "_Nivel";
            if (PlayerPrefs.HasKey(chave))
            {
                niveisDesbloqueados[f.id] = Mathf.Clamp(
                    PlayerPrefs.GetInt(chave, 0), 0, f.niveis.Length);
            }
            else
            {
                int nivel = 0;
                foreach (var m in MigracaoConquistasAntigas)
                {
                    if (m.familia == f.id &&
                        PlayerPrefs.GetInt(
                            "Orbit_Conquista_" + m.antiga, 0) == 1)
                        nivel = Mathf.Max(nivel, m.nivel);
                }
                niveisDesbloqueados[f.id] =
                    Mathf.Clamp(nivel, 0, f.niveis.Length);
                PlayerPrefs.SetInt(chave, niveisDesbloqueados[f.id]);
                semeouMigracao = true;
            }
        }
        if (semeouMigracao) PlayerPrefs.Save();
        SanearContadores();
    }

    // Contador negativo/NaN de save corrompido (ou campo público
    // mexido por fora) é corrigido na leitura e antes de gravar:
    // patente/conquista leem contador >= 0 e a cura acumulada
    // finita — NaN na cura envenenava o total p/ sempre. Só
    // levanta piso/teto, nunca reduz progresso válido.
    private static void SanearContadores()
    {
        partidas = Mathf.Max(0, partidas);
        vitorias = Mathf.Max(0, vitorias);
        derrotas = Mathf.Max(0, derrotas);
        vitoriasLivre = Mathf.Max(0, vitoriasLivre);
        fasesLabirintoVencidas = Mathf.Max(0, fasesLabirintoVencidas);
        melhorOnda = Mathf.Max(0, melhorOnda);
        basesDominadas = Mathf.Max(0, basesDominadas);
        moedasGanhasTotal = Mathf.Max(0, moedasGanhasTotal);
        sequenciaVitorias = Mathf.Max(0, sequenciaVitorias);
        maiorSequencia = Mathf.Max(
            Mathf.Max(0, maiorSequencia), sequenciaVitorias);
        xp = Mathf.Clamp(xp, 0, 999999999);
        tropasCriadas = Mathf.Max(0, tropasCriadas);
        poderesUsados = Mathf.Max(0, poderesUsados);
        if (float.IsNaN(curaMedicoAcumulada) ||
            float.IsInfinity(curaMedicoAcumulada) ||
            curaMedicoAcumulada < 0f)
            curaMedicoAcumulada = 0f;
        curaMedicoTotal = Mathf.FloorToInt(curaMedicoAcumulada);
        basesEvoluidas = Mathf.Max(0, basesEvoluidas);
        inimigosDerrotados = Mathf.Max(0, inimigosDerrotados);
        vitoriasSobrevivencia = Mathf.Max(0, vitoriasSobrevivencia);
        basesNeutrasDerrotadas = Mathf.Max(0, basesNeutrasDerrotadas);
        basesInimigasDerrotadas = Mathf.Max(0, basesInimigasDerrotadas);
        basesCentraisDerrotadas = Mathf.Max(0, basesCentraisDerrotadas);
        guardasNeutrosDerrotados = Mathf.Max(0, guardasNeutrosDerrotados);
        navesInimigasDerrubadas = Mathf.Max(0, navesInimigasDerrubadas);
        // Partidas nunca menor que vitórias+derrotas já gravadas.
        long fechadas = (long)vitorias + derrotas;
        if (fechadas > partidas)
            partidas = (int)System.Math.Min(int.MaxValue, fechadas);
    }

    private static void Salvar()
    {
        SanearContadores();
        PlayerPrefs.SetInt("Orbit_Prog_Partidas", partidas);
        PlayerPrefs.SetInt("Orbit_Prog_Vitorias", vitorias);
        PlayerPrefs.SetInt("Orbit_Prog_Derrotas", derrotas);
        PlayerPrefs.SetInt("Orbit_Prog_VitoriasLivre", vitoriasLivre);
        PlayerPrefs.SetInt("Orbit_Prog_FasesLabirinto", fasesLabirintoVencidas);
        PlayerPrefs.SetInt("Orbit_Prog_MelhorOnda", melhorOnda);
        PlayerPrefs.SetInt("Orbit_Prog_BasesDominadas", basesDominadas);
        PlayerPrefs.SetInt("Orbit_Prog_MoedasGanhas", moedasGanhasTotal);
        PlayerPrefs.SetInt("Orbit_Prog_Sequencia", sequenciaVitorias);
        PlayerPrefs.SetInt("Orbit_Prog_MaiorSequencia", maiorSequencia);
        PlayerPrefs.SetInt("Orbit_Prog_XP", xp);
        PlayerPrefs.SetInt("Orbit_Prog_TropasCriadas", tropasCriadas);
        PlayerPrefs.SetInt("Orbit_Prog_PoderesUsados", poderesUsados);
        PlayerPrefs.SetFloat("Orbit_Prog_CuraMedico", curaMedicoAcumulada);
        PlayerPrefs.SetInt("Orbit_Prog_BasesEvoluidas", basesEvoluidas);
        PlayerPrefs.SetInt("Orbit_Prog_InimigosDerrotados", inimigosDerrotados);
        PlayerPrefs.SetInt("Orbit_Prog_VitoriasSobrevivencia", vitoriasSobrevivencia);
        PlayerPrefs.SetInt("Orbit_Prog_BasesNeutrasDerrotadas", basesNeutrasDerrotadas);
        PlayerPrefs.SetInt("Orbit_Prog_BasesInimigasDerrotadas", basesInimigasDerrotadas);
        PlayerPrefs.SetInt("Orbit_Prog_BasesCentraisDerrotadas", basesCentraisDerrotadas);
        PlayerPrefs.SetInt("Orbit_Prog_GuardasNeutrosDerrotados", guardasNeutrosDerrotados);
        PlayerPrefs.SetInt("Orbit_Prog_NavesInimigasDerrubadas", navesInimigasDerrubadas);
        PlayerPrefs.Save();
        ultimoSaveContadores = Time.unscaledTime;
    }

    // Grava já (sair da partida para o lobby, fim de partida):
    // os contadores frequentes salvam com trava de tempo para
    // não gravar no disco a cada morte/cura no Xbox.
    public static void SalvarAgora()
    {
        GarantirCarregado();
        Salvar();
    }

    private static void SalvarContadoresComTrava()
    {
        if (Time.unscaledTime - ultimoSaveContadores >= 3f)
            Salvar();
    }

    // ---- Patentes (a partir do XP acumulado) ----
    // Sistema pedido pelo Edlu (imagem de referência): 5 categorias
    // (Recruta, Elite, Tenente, Capitão, General), cada uma com
    // níveis 1 a 5 = 25 patentes. O XP é o MESMO de sempre
    // (PlayerPrefs "Orbit_Prog_XP": +10 por posto dominado, +100 por
    // vitória, +30 por derrota) — save intacto, ninguém perde XP;
    // só a leitura muda: cada patente pede o XP acumulado da tabela
    // abaixo (XP total desde o começo, não por patente).
    //
    //   Recruta :     0,    50,   120,   220,   350
    //   Elite   :   520,   730,   990,  1300,  1670
    //   Tenente :  2100,  2600,  3180,  3850,  4620
    //   Capitão :  5500,  6500,  7650,  8950, 10400
    //   General : 12000, 13800, 15800, 18000, 20500
    //
    // As primeiras sobem rápido (primeiras partidas) e as últimas
    // são de longo prazo. Para ajustar o ritmo, mexa só nesta tabela.
    public const int TotalPatentes = 25;

    private static readonly string[] CategoriasPatentes =
    {
        "Recruta", "Elite", "Tenente", "Capitão", "General"
    };

    // Mesmas categorias sem acento, para o nome do arquivo do ícone:
    // Resources/Modelos3D/Patentes/Patente_<Categoria>_<nivel>.png
    // (ex.: Patente_Elite_3, Patente_Capitao_5). Sem o arquivo, o HUD
    // usa o símbolo/ícone atual (fallback), sem erro.
    private static readonly string[] CategoriasPatentesArquivo =
    {
        "Recruta", "Elite", "Tenente", "Capitao", "General"
    };

    private static readonly int[] XpNecessarioPatentes =
    {
        0, 50, 120, 220, 350,
        520, 730, 990, 1300, 1670,
        2100, 2600, 3180, 3850, 4620,
        5500, 6500, 7650, 8950, 10400,
        12000, 13800, 15800, 18000, 20500
    };

    // Índice da patente atual: 0 = Recruta Nv. 1 ... 24 = General Nv. 5.
    public static int IndicePatente
    {
        get
        {
            GarantirCarregado();
            int indice = 0;
            while (indice < TotalPatentes - 1 &&
                   xp >= XpNecessarioPatentes[indice + 1])
                indice++;
            return indice;
        }
    }

    // Compatibilidade: quem já lia NivelPatente continua lendo o
    // índice 0..24 (antes era 0..10 na escala antiga de 11 nomes).
    public static int NivelPatente => IndicePatente;

    public static string CategoriaPatenteIndice(int indice)
    {
        indice = Mathf.Clamp(indice, 0, TotalPatentes - 1);
        return CategoriasPatentes[indice / 5];
    }

    // Nível dentro da categoria: 1 a 5.
    public static int NivelPatenteIndice(int indice)
    {
        indice = Mathf.Clamp(indice, 0, TotalPatentes - 1);
        return indice % 5 + 1;
    }

    // Nome completo, ex.: "Elite Nv. 3".
    public static string NomePatenteIndice(int indice)
    {
        return CategoriaPatenteIndice(indice) + " Nv. " +
            NivelPatenteIndice(indice);
    }

    public static string NomePatente => NomePatenteIndice(IndicePatente);

    public static string CategoriaPatente =>
        CategoriaPatenteIndice(IndicePatente);

    // Nível 1..5 dentro da categoria atual.
    public static int NivelDentroDaCategoria =>
        NivelPatenteIndice(IndicePatente);

    // Nome do arquivo do ícone (sem pasta/extensão), ex.:
    // "Patente_Elite_3". O HUD carrega de Modelos3D/Patentes/.
    public static string ArquivoIconePatenteIndice(int indice)
    {
        indice = Mathf.Clamp(indice, 0, TotalPatentes - 1);
        return "Patente_" + CategoriasPatentesArquivo[indice / 5] +
            "_" + (indice % 5 + 1);
    }

    public static string ArquivoIconePatenteAtual =>
        ArquivoIconePatenteIndice(IndicePatente);

    // XP acumulado que a patente do índice pede.
    public static int XpNecessarioPatenteIndice(int indice)
    {
        indice = Mathf.Clamp(indice, 0, TotalPatentes - 1);
        return XpNecessarioPatentes[indice];
    }

    public static bool PatenteMaxima => IndicePatente >= TotalPatentes - 1;

    public static string NomeProximaPatente =>
        PatenteMaxima ? "" : NomePatenteIndice(IndicePatente + 1);

    // Fração 0..1 do caminho da patente atual até a próxima.
    public static float ProgressoPatente
    {
        get
        {
            GarantirCarregado();
            int indice = IndicePatente;
            if (indice >= TotalPatentes - 1) return 1f;
            int inicio = XpNecessarioPatentes[indice];
            int fim = XpNecessarioPatentes[indice + 1];
            if (fim <= inicio) return 1f;
            return Mathf.Clamp01((xp - inicio) / (float)(fim - inicio));
        }
    }

    // XP que falta para a próxima patente (0 na máxima).
    public static int XpParaProximaPatente
    {
        get
        {
            GarantirCarregado();
            int indice = IndicePatente;
            if (indice >= TotalPatentes - 1) return 0;
            return Mathf.Max(0, XpNecessarioPatentes[indice + 1] - xp);
        }
    }

    // ---- Registros de jogo ----
    // XP num lugar só: se cruzar o limiar da patente, avisa na
    // mesma fila discreta das conquistas (antes a patente subia
    // em silêncio). Fontes de XP do jogo: +10 posto dominado,
    // +100 vitória, +30 derrota; desde 23/12 cada nível de
    // conquista também recompensa XP (pedido do Edlu), pela
    // mesma porta, então a patente avisa do mesmo jeito.
    private static void AdicionarXp(int quantidade)
    {
        if (quantidade <= 0) return;
        int patenteAntes = IndicePatente;
        xp = (int)System.Math.Min(999999999L, (long)xp + quantidade);
        int patenteDepois = IndicePatente;
        if (patenteDepois > patenteAntes)
            EnfileirarToast("NOVA PATENTE: " +
                NomePatenteIndice(patenteDepois));
    }

    public static void RegistrarCapturaCasinha() =>
        RegistrarCapturaCasinha(false, false);

    // Posto tomado pelo jogador: eraNeutro/eraInimigo é o dono
    // ANTES da captura (BaseController). Sem essa informação
    // (chamada antiga), só o total de dominadas conta.
    public static void RegistrarCapturaCasinha(
        bool eraNeutro, bool eraInimigo)
    {
        GarantirCarregado();
        if (basesDominadas < int.MaxValue) basesDominadas++;
        if (eraNeutro && basesNeutrasDerrotadas < int.MaxValue)
            basesNeutrasDerrotadas++;
        if (eraInimigo && basesInimigasDerrotadas < int.MaxValue)
            basesInimigasDerrotadas++;
        AdicionarXp(10);
        Salvar();
        VerificarConquistas();
    }

    // Central inimiga derrubada pelo jogador (BaseController,
    // antes de o GameManager fechar a partida): entra no
    // "Derrotar Bases" e na família das centrais.
    public static void RegistrarBaseCentralDerrotada() =>
        RegistrarContador(ref basesCentraisDerrotadas);

    // Guarda de posto neutro morto por tiro do lado do
    // jogador (Projetil informa o dono; guarda morto pelo
    // inimigo não conta).
    public static void RegistrarGuardaNeutroDerrotado() =>
        RegistrarContador(ref guardasNeutrosDerrotados);

    // Líder inimigo morto (só o lado do jogador o atinge).
    public static void RegistrarNaveInimigaDerrubada() =>
        RegistrarContador(ref navesInimigasDerrubadas);

    // Contadores frequentes: incrementa, verifica conquista na
    // hora (desbloqueio grava já) e salva o contador com trava
    // de 3 s; o fim/saída da partida grava o resto.
    private static void RegistrarContador(ref int contador)
    {
        GarantirCarregado();
        if (contador < int.MaxValue) contador++;
        VerificarConquistas();
        SalvarContadoresComTrava();
    }

    // Construção concluída na base central do jogador
    // (BaseController): encomenda cancelada não conta, creep
    // automático não conta.
    public static void RegistrarTropaCriada() =>
        RegistrarContador(ref tropasCriadas);

    // Poder 1 ou 2 acionado pelo líder do jogador.
    public static void RegistrarPoderUsado() =>
        RegistrarContador(ref poderesUsados);

    // Evolução de base do jogador paga com sucesso.
    public static void RegistrarBaseEvoluida() =>
        RegistrarContador(ref basesEvoluidas);

    // Tropa inimiga destruída (TropaController, uma vez por
    // tropa). Guarda neutro e líder inimigo não contam aqui.
    public static void RegistrarInimigoDerrotado() =>
        RegistrarContador(ref inimigosDerrotados);

    // Vida realmente curada pelo Caminhão Médico do jogador
    // (só o que faltava para encher, sem contar excesso).
    public static void RegistrarCuraMedico(float quantidade)
    {
        // NaN/Infinito passava pelo "<= 0" e envenenava o total.
        if (quantidade <= 0f || float.IsNaN(quantidade) ||
            float.IsInfinity(quantidade)) return;
        GarantirCarregado();
        curaMedicoAcumulada += quantidade;
        int novoTotal = Mathf.FloorToInt(curaMedicoAcumulada);
        if (novoTotal == curaMedicoTotal) return;
        curaMedicoTotal = novoTotal;
        VerificarConquistas();
        SalvarContadoresComTrava();
    }

    public static void RegistrarOndaAlcancada(int onda)
    {
        GarantirCarregado();
        onda = Mathf.Max(0, onda);
        if (onda > melhorOnda)
        {
            melhorOnda = onda;
            Salvar();
            VerificarConquistas();
        }
    }

    // modo: 0 = Livre, 1 = Campanha, 2 = Sobrevivência
    // (vitoria = resistiu a todas as ondas). Na Campanha o XP
    // acompanha fase/dificuldade (vitória: Fase 1 Fácil = 78,
    // Fase 10 Avançado = 200; derrota: 22..50) em vez dos 100/30
    // fixos de sempre — patente sobe pelo tamanho do feito. Na
    // Sobrevivência idem: vitória = 130 e derrota acompanha a
    // onda alcançada (20 + 4/onda: cair na 1 = 24, na 10 = 60;
    // antes era 100/30 fixos, cair na última onda valia o mesmo
    // XP que cair na primeira). No Livre o XP acompanha a
    // dificuldade (vitória 80/105/130, derrota 20/30/40):
    // farmar o Fácil não rende a patente do Avançado.
    public static void RegistrarFimDePartida(bool vitoria, int modo, int moedasGanhas, int ondaAlcancada,
        int faseCampanha = 0, int dificuldade = 0)
    {
        GarantirCarregado();
        modo = Mathf.Clamp(modo, 0, 2);
        ondaAlcancada = Mathf.Max(0, ondaAlcancada);
        if (partidas < int.MaxValue) partidas++;
        moedasGanhasTotal = (int)System.Math.Min(int.MaxValue,
            (long)moedasGanhasTotal + Mathf.Max(0, moedasGanhas));

        if (vitoria)
        {
            vitorias++;
            sequenciaVitorias++;
            maiorSequencia = Mathf.Max(maiorSequencia, sequenciaVitorias);
            AdicionarXp(modo == 1 && faseCampanha > 0
                ? 70 + Mathf.Clamp(faseCampanha, 1, 10) * 8
                    + Mathf.Clamp(dificuldade, 0, 2) * 15
                : modo == 2 ? 130
                : 80 + Mathf.Clamp(dificuldade, 0, 2) * 25);
            if (modo == 0) vitoriasLivre++;
            if (modo == 1) fasesLabirintoVencidas++;
            if (modo == 2) vitoriasSobrevivencia++;
        }
        else
        {
            derrotas++;
            sequenciaVitorias = 0;
            AdicionarXp(modo == 1 && faseCampanha > 0
                ? 20 + Mathf.Clamp(faseCampanha, 1, 10) * 2
                    + Mathf.Clamp(dificuldade, 0, 2) * 5
                : modo == 2
                    ? 20 + Mathf.Clamp(ondaAlcancada, 0, 10) * 4
                    : 20 + Mathf.Clamp(dificuldade, 0, 2) * 10);
        }

        if (modo == 2 && ondaAlcancada > melhorOnda)
            melhorOnda = ondaAlcancada;

        Salvar();
        VerificarConquistas();
    }

    // Níveis de conquista já desbloqueados (0..100): é o
    // número que lobby/Progresso/CONQUISTAS mostram.
    public static int TotalConquistasDesbloqueadas
    {
        get
        {
            int total = 0;
            foreach (FamiliaConquista f in Conquistas)
                total += f.NivelConcluido;
            return total;
        }
    }

    // Famílias fechadas no nível 5 (0..20).
    public static int TotalFamiliasConcluidas
    {
        get
        {
            int total = 0;
            foreach (FamiliaConquista f in Conquistas)
                if (f.Concluida) total++;
            return total;
        }
    }

    // Famílias ainda não fechadas, ordenadas pela mais perto
    // da próxima meta (porcentagem; empate, falta menos).
    public static List<FamiliaConquista> ConquistasQuaseProntas(
        int quantidade)
    {
        List<FamiliaConquista> pendentes =
            new List<FamiliaConquista>();
        foreach (FamiliaConquista f in Conquistas)
        {
            if (!f.Concluida) pendentes.Add(f);
        }
        pendentes.Sort((a, b) =>
        {
            int porFracao = b.FracaoAtual.CompareTo(a.FracaoAtual);
            if (porFracao != 0) return porFracao;
            return (a.MetaAtual - a.Progresso)
                .CompareTo(b.MetaAtual - b.Progresso);
        });
        if (pendentes.Count > quantidade)
            pendentes.RemoveRange(quantidade,
                pendentes.Count - quantidade);
        return pendentes;
    }

    // Verificação fora dos eventos (o HUD chama com o perfil
    // pronto): nível cuja meta o save já tinha desbloqueia ao
    // abrir o jogo, sem esperar o próximo evento. Sem perfil,
    // não marca nada — senão a recompensa se perderia.
    public static void VerificarConquistasAgora()
    {
        GarantirCarregado();
        if (PerfilManager.Instance == null) return;
        VerificarConquistas();
    }

    // Recompensa de desbloqueio (futuro): hoje nenhum nível
    // usa estes tipos; quando o Edlu mandar uma conquista
    // liberar nave/personagem/soldado/skin, é só configurar
    // tipo+id no nível e isto aplica no save real (mesmo no
    // teste com tudo grátis, fica registrado para quando o
    // grátis desligar). Id fora do catálogo é ignorado.
    private static void AplicarDesbloqueioConquista(
        NivelConquista nivel)
    {
        PerfilManager perfil = PerfilManager.Instance;
        if (perfil == null || nivel.idDesbloqueio < 0) return;
        switch (nivel.tipoRecompensa)
        {
            case TipoRecompensaConquista.DesbloqueioNave:
            case TipoRecompensaConquista.DesbloqueioPersonagem:
                if (perfil.catalogoLideres.Exists(
                        x => x.id == nivel.idDesbloqueio))
                    perfil.DesbloquearLiderGratis(nivel.idDesbloqueio);
                break;
            case TipoRecompensaConquista.DesbloqueioSoldado:
                if (perfil.catalogoTropas.Exists(
                        x => x.id == nivel.idDesbloqueio))
                    perfil.DesbloquearTropaGratis(nivel.idDesbloqueio);
                break;
            case TipoRecompensaConquista.DesbloqueioSkin:
                if (perfil.catalogoSkins.Exists(
                        x => x.id == nivel.idDesbloqueio))
                    perfil.DesbloquearSkinGratis(nivel.idDesbloqueio);
                break;
        }
    }

    private static void VerificarConquistas()
    {
        if (PerfilManager.Instance == null) return;
        if (listaConquistas == null) MontarConquistas();
        bool tocouSom = false;

        // Passadas até estabilizar: o XP da recompensa pode
        // fechar outro nível na mesma verificação (família
        // futura de XP) e vários níveis da mesma família podem
        // cair juntos (meta antiga já passada na migração).
        for (int passada = 0; passada < 10; passada++)
        {
            var desbloqueios =
                new List<(FamiliaConquista familia, int nivel,
                    NivelConquista dados)>();
            foreach (FamiliaConquista f in listaConquistas)
            {
                int nivel = f.NivelConcluido;
                while (nivel < f.niveis.Length &&
                       f.ProgressoBruto >= f.niveis[nivel].meta)
                {
                    desbloqueios.Add((f, nivel + 1, f.niveis[nivel]));
                    nivel++;
                }
                if (nivel != f.NivelConcluido)
                {
                    niveisDesbloqueados[f.id] = nivel;
                    PlayerPrefs.SetInt(
                        "Orbit_ConquistaFam_" + f.id + "_Nivel", nivel);
                }
            }
            if (desbloqueios.Count == 0) break;

            int totalXp = 0;
            int totalMoedas = 0;
            foreach (var d in desbloqueios)
            {
                totalXp += d.dados.recompensaXp;
                totalMoedas += d.dados.recompensaMoedas;
                AplicarDesbloqueioConquista(d.dados);
            }
            PlayerPrefs.Save();
            // Recompensa em lote: moedas creditam no saldo REAL
            // mesmo no teste (TudoGratisParaTeste só libera as
            // compras) — quando o grátis desligar, estão lá.
            if (totalMoedas > 0)
                PerfilManager.Instance.AdicionarMoedas(totalMoedas);

            // Toast na fila de sempre: até 4 níveis, um aviso
            // por nível; enxurrada (migração/save antigo) vira
            // um resumo só, para a fila não durar minutos.
            if (desbloqueios.Count <= 4)
            {
                foreach (var d in desbloqueios)
                {
                    string aviso = "CONQUISTA: " + d.familia.nome +
                        " Nv. " + d.nivel + "/" +
                        d.familia.niveis.Length +
                        "  (+" + d.dados.recompensaXp + " XP, +" +
                        d.dados.recompensaMoedas +
                        " moedas no saldo)";
                    if (!string.IsNullOrEmpty(
                            d.dados.nomeDesbloqueio))
                        aviso += " — liberou " +
                            d.dados.nomeDesbloqueio;
                    EnfileirarToast(aviso);
                }
            }
            else
            {
                EnfileirarToast("CONQUISTAS: " +
                    desbloqueios.Count +
                    " níveis desbloqueados  (+" + totalXp +
                    " XP, +" + totalMoedas + " moedas no saldo)");
            }
            if (!tocouSom)
            {
                SonsOrbit.Tocar(SonsOrbit.Som.Captura, 0.9f);
                tocouSom = true;
            }
            // XP depois do aviso da conquista: se subir de
            // patente, o aviso dela entra logo atrás na fila.
            if (totalXp > 0) AdicionarXp(totalXp);
            Salvar();
        }
        // Desafios diários fecham nos mesmos eventos reais.
        VerificarDesafios();
    }

    // ---- Desafios diários (estudo AirMech, 24/12) ----
    // 3 desafios curtos por dia, SEM tela/modo/botão novo:
    // aparecem no topo da grade da aba CONQUISTAS que já
    // existe (filtro TODAS) e o aviso de cumprimento usa a
    // mesma fila de toast das conquistas/patente (menu,
    // batalha e fim de partida). Pagam XP + moedas no saldo
    // real, como os níveis de conquista; o tudo-grátis de
    // teste não muda.
    //
    // Rotação sem servidor, determinística pela data LOCAL:
    // base = (dias desde 01/01/2024) mod 12 e os 3 do dia
    // são base, base+5 e base+10 (mod 12) da lista abaixo —
    // trio novo todo dia, sem repetir o do dia anterior, e
    // cada desafio aparece 3 vezes a cada 12 dias. O progresso é o contador REAL de sempre menos
    // a foto dele no começo do dia (base salva): nada conta
    // para trás e desafio de ontem não pago expira na virada.
    // Relógio atrasado para antes do dia salvo NÃO sorteia de
    // novo (mantém o trio salvo até a data alcançar), então
    // voltar o relógio não farma recompensa; adiantar o
    // relógio troca o dia como em qualquer jogo local sem
    // servidor (ressalva conhecida, vetável).
    //
    // Save (chaves novas, save antigo abre igual, trio nasce
    // com progresso 0): "Orbit_Desafio_Dia" (yyyy-MM-dd),
    // "Orbit_Desafio_<0..2>_Id", "_Base" e "_Pago". O _Pago é
    // gravado ANTES de creditar (mesmo padrão das conquistas):
    // reabrir o jogo nunca paga dobrado. Sem PerfilManager
    // pronto nada é marcado, para a recompensa não se perder.
    //
    // Só entram contadores que o jogo já alimenta de verdade
    // (Registrar* acima). Fora de propósito: melhorOnda (é
    // recorde, não soma do dia), moedasGanhasTotal (a moeda
    // do próprio desafio confundiria) e sequenciaVitorias
    // (zera na derrota, meta do dia ficaria injusta).
    public class DefinicaoDesafio
    {
        public string id;
        public int meta;
        public int recompensaXp;
        public int recompensaMoedas;
        public System.Func<int> contadorAtual;

        // Textos PT/EN/ES pela tabela do IdiomaOrbit
        // (chaves "desafio.<id>.nome" / ".desc", {0} = meta).
        public string Nome => IdiomaOrbit.T("desafio." + id + ".nome");
        public string Descricao =>
            IdiomaOrbit.Formatar("desafio." + id + ".desc", meta);
    }

    public class DesafioAtivo
    {
        public DefinicaoDesafio definicao;
        public int progresso;   // de hoje, com teto na meta
        public bool concluido;  // já pago (save _Pago)

        public float Fracao => definicao.meta > 0
            ? Mathf.Clamp01(progresso / (float)definicao.meta)
            : 0f;
        public int Percentual => concluido ? 100
            : Mathf.Min(100, Mathf.FloorToInt(Fracao * 100f));
    }

    private static List<DefinicaoDesafio> listaDesafios;
    private const int DesafiosPorDia = 3;
    private static bool desafiosCarregados = false;
    private static bool verificandoDesafios = false;
    private static string desafioDiaSalvo = "";
    private static readonly string[] desafioIds =
        new string[DesafiosPorDia];
    private static readonly int[] desafioBases =
        new int[DesafiosPorDia];
    private static readonly bool[] desafioPagos =
        new bool[DesafiosPorDia];

    // Lista dos 12 desafios possíveis: meta / XP / moedas.
    // Metas de 1 a 3 partidas boas; ajustar é mexer só aqui
    // (e nos textos desafio.<id>.* do IdiomaOrbit).
    private static void MontarDesafios()
    {
        listaDesafios = new List<DefinicaoDesafio>
        {
            Desafio("vencer_partidas", 2, 30, 120, () => vitorias),
            Desafio("dominar_postos", 6, 30, 120,
                () => basesDominadas),
            Desafio("criar_tropas", 25, 25, 100,
                () => tropasCriadas),
            Desafio("derrotar_inimigos", 60, 30, 120,
                () => inimigosDerrotados),
            Desafio("usar_poderes", 12, 25, 100,
                () => poderesUsados),
            Desafio("curar_medico", 600, 30, 120,
                () => curaMedicoTotal),
            Desafio("evoluir_bases", 3, 30, 120,
                () => basesEvoluidas),
            Desafio("vencer_livre", 2, 35, 140,
                () => vitoriasLivre),
            Desafio("vencer_fases", 2, 35, 140,
                () => fasesLabirintoVencidas),
            Desafio("derrubar_nave", 3, 35, 140,
                () => navesInimigasDerrubadas),
            Desafio("guardas_neutros", 15, 25, 100,
                () => guardasNeutrosDerrotados),
            Desafio("jogar_partidas", 3, 20, 80, () => partidas),
        };
    }

    private static DefinicaoDesafio Desafio(string id, int meta,
        int xpRecompensa, int moedasRecompensa,
        System.Func<int> contador)
    {
        return new DefinicaoDesafio
        {
            id = id,
            meta = meta,
            recompensaXp = xpRecompensa,
            recompensaMoedas = moedasRecompensa,
            contadorAtual = contador
        };
    }

    private static DefinicaoDesafio DefinicaoPorId(string id)
    {
        if (listaDesafios == null) MontarDesafios();
        foreach (DefinicaoDesafio d in listaDesafios)
            if (d.id == id) return d;
        return null;
    }

    private static void SalvarDesafios()
    {
        PlayerPrefs.SetString("Orbit_Desafio_Dia", desafioDiaSalvo);
        for (int i = 0; i < DesafiosPorDia; i++)
        {
            PlayerPrefs.SetString(
                "Orbit_Desafio_" + i + "_Id", desafioIds[i] ?? "");
            PlayerPrefs.SetInt(
                "Orbit_Desafio_" + i + "_Base", desafioBases[i]);
            PlayerPrefs.SetInt(
                "Orbit_Desafio_" + i + "_Pago",
                desafioPagos[i] ? 1 : 0);
        }
        PlayerPrefs.Save();
    }

    // Garante o trio de hoje (sorteia na virada do dia local,
    // carrega o salvo ao reabrir, mantém o salvo se o relógio
    // atrasou). Chamado pela leitura do HUD e pela verificação
    // que roda junto das conquistas a cada evento real.
    public static void GarantirDesafiosDoDia()
    {
        GarantirCarregado();
        if (listaDesafios == null) MontarDesafios();
        string hoje = System.DateTime.Today.ToString(
            "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture);

        if (!desafiosCarregados)
        {
            desafiosCarregados = true;
            desafioDiaSalvo =
                PlayerPrefs.GetString("Orbit_Desafio_Dia", "");
            for (int i = 0; i < DesafiosPorDia; i++)
            {
                desafioIds[i] = PlayerPrefs.GetString(
                    "Orbit_Desafio_" + i + "_Id", "");
                desafioBases[i] = Mathf.Max(0, PlayerPrefs.GetInt(
                    "Orbit_Desafio_" + i + "_Base", 0));
                desafioPagos[i] = PlayerPrefs.GetInt(
                    "Orbit_Desafio_" + i + "_Pago", 0) == 1;
            }
        }

        // Mesmo dia (ou relógio atrasado) com trio válido no
        // save: mantém como está, sem sortear nem zerar.
        bool trioValido = desafioDiaSalvo.Length == 10;
        for (int i = 0; i < DesafiosPorDia && trioValido; i++)
            trioValido = DefinicaoPorId(desafioIds[i]) != null;
        if (trioValido &&
            string.CompareOrdinal(hoje, desafioDiaSalvo) <= 0)
            return;

        // Dia novo (ou save sem desafios/corrompido): sorteia
        // o trio determinístico de hoje e fotografa os
        // contadores como base — progresso nasce em 0.
        int dias = (System.DateTime.Today -
            new System.DateTime(2024, 1, 1)).Days;
        int total = listaDesafios.Count;
        int baseIndice = ((dias % total) + total) % total;
        for (int i = 0; i < DesafiosPorDia; i++)
        {
            DefinicaoDesafio d =
                listaDesafios[(baseIndice + i * 5) % total];
            desafioIds[i] = d.id;
            desafioBases[i] = Mathf.Max(0, d.contadorAtual());
            desafioPagos[i] = false;
        }
        desafioDiaSalvo = hoje;
        SalvarDesafios();
    }

    // Os 3 desafios ativos com o progresso de hoje (HUD da
    // aba CONQUISTAS lê daqui; só dados reais do save).
    public static List<DesafioAtivo> DesafiosAtivos
    {
        get
        {
            GarantirDesafiosDoDia();
            var ativos = new List<DesafioAtivo>();
            for (int i = 0; i < DesafiosPorDia; i++)
            {
                DefinicaoDesafio d = DefinicaoPorId(desafioIds[i]);
                if (d == null) continue;
                int feito = Mathf.Max(0,
                    d.contadorAtual() - desafioBases[i]);
                ativos.Add(new DesafioAtivo
                {
                    definicao = d,
                    progresso = Mathf.Min(feito, d.meta),
                    concluido = desafioPagos[i]
                });
            }
            return ativos;
        }
    }

    public static int DesafiosConcluidosHoje
    {
        get
        {
            GarantirDesafiosDoDia();
            int total = 0;
            for (int i = 0; i < DesafiosPorDia; i++)
                if (desafioPagos[i]) total++;
            return total;
        }
    }

    // Paga os desafios que fecharam a meta. Roda no fim de
    // VerificarConquistas (todo evento real passa por lá:
    // captura, tropa, poder, cura, evolução, morte, fim de
    // partida) e na abertura pelo VerificarConquistasAgora.
    private static void VerificarDesafios()
    {
        if (verificandoDesafios) return;
        if (PerfilManager.Instance == null) return;
        GarantirDesafiosDoDia();
        verificandoDesafios = true;
        try
        {
            bool tocouSom = false;
            for (int i = 0; i < DesafiosPorDia; i++)
            {
                if (desafioPagos[i]) continue;
                DefinicaoDesafio d = DefinicaoPorId(desafioIds[i]);
                if (d == null) continue;
                if (d.contadorAtual() - desafioBases[i] < d.meta)
                    continue;
                // Marca e grava ANTES de creditar: reabrir o
                // jogo (ou cair no meio) nunca paga dobrado.
                desafioPagos[i] = true;
                SalvarDesafios();
                if (d.recompensaMoedas > 0)
                    PerfilManager.Instance.AdicionarMoedas(
                        d.recompensaMoedas);
                EnfileirarToast(IdiomaOrbit.Formatar(
                    "desafio.toast", d.Nome, d.recompensaXp,
                    d.recompensaMoedas));
                if (!tocouSom)
                {
                    SonsOrbit.Tocar(SonsOrbit.Som.Captura, 0.9f);
                    tocouSom = true;
                }
                // XP depois do aviso: patente nova entra logo
                // atrás na mesma fila.
                AdicionarXp(d.recompensaXp);
                Salvar();
            }
        }
        finally
        {
            verificandoDesafios = false;
        }
    }
}
