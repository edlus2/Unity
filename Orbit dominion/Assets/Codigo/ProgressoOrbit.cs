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
    private static readonly HashSet<string> conquistasDesbloqueadas = new HashSet<string>();

    public class Conquista
    {
        public string id;
        public string nome;
        public string descricao;
        public int meta;
        public int recompensaMoedas;
        public System.Func<int> progressoAtual;

        public bool Desbloqueada => conquistasDesbloqueadas.Contains(id);
        public int Progresso => Mathf.Min(progressoAtual != null ? progressoAtual() : 0, meta);
    }

    private static List<Conquista> listaConquistas;

    public static List<Conquista> Conquistas
    {
        get
        {
            GarantirCarregado();
            if (listaConquistas == null) MontarConquistas();
            return listaConquistas;
        }
    }

    private static void MontarConquistas()
    {
        listaConquistas = new List<Conquista>
        {
            Nova("primeira_vitoria", "Primeira Vitória", "Vença a primeira partida", 1, 50, () => vitorias),
            Nova("veterano", "Veterano", "Vença 10 partidas", 10, 150, () => vitorias),
            Nova("imparavel", "Imparável", "Vença 5 partidas seguidas", 5, 200, () => maiorSequencia),
            Nova("dominador", "Dominador", "Domine 10 postos avançados", 10, 100, () => basesDominadas),
            Nova("senhor_das_bases", "Senhor das Bases", "Domine 50 postos avançados", 50, 300, () => basesDominadas),
            Nova("explorador_labirinto", "Explorador da Campanha", "Vença 5 fases da Campanha", 5, 150, () => fasesLabirintoVencidas),
            Nova("mestre_labirinto", "Mestre da Campanha", "Vença 20 fases da Campanha", 20, 400, () => fasesLabirintoVencidas),
            Nova("sobrevivente", "Sobrevivente", "Chegue à onda 5 no modo Sobrevivência", 5, 100, () => melhorOnda),
            Nova("muralha_viva", "Muralha Viva", "Chegue à onda 10 no modo Sobrevivência", 10, 300, () => melhorOnda),
            Nova("batalha_livre_5", "Dono do Campo", "Vença 5 partidas no modo Livre", 5, 120, () => vitoriasLivre),
            Nova("magnata", "Magnata", "Ganhe 5000 moedas no total", 5000, 250, () => moedasGanhasTotal),
            // Colecionador conta a compra REAL (save), não o
            // "tudo liberado" do modo de teste: antes ele
            // desbloqueava sozinho no primeiro evento. No teste
            // o progresso fica parado — é o honesto, e a
            // descrição diz isso. Quem já desbloqueou mantém.
            Nova("colecionador", "Colecionador", "Tenha 5 personagens (compra real)", 5, 200,
                () => PerfilManager.Instance != null ? PerfilManager.Instance.QuantidadeLideresCompradosReais() : 0),
            // Novas (22/12): só evento que o código registra de
            // verdade — construção concluída, poder acionado,
            // cura aplicada, evolução paga, tropa inimiga
            // destruída, Sobrevivência vencida e fases distintas
            // da Campanha (pelo save do PerfilManager).
            Nova("primeira_tropa", "Primeira Tropa", "Crie a primeira tropa na base", 1, 30, () => tropasCriadas),
            Nova("exercito", "Exército em Marcha", "Crie 50 tropas", 50, 200, () => tropasCriadas),
            Nova("poder_total", "Poder Total", "Use os poderes da nave 25 vezes", 25, 150, () => poderesUsados),
            Nova("anjo_da_guarda", "Anjo da Guarda", "Cure 1000 de vida com o Caminhão Médico", 1000, 200, () => curaMedicoTotal),
            Nova("fortaleza", "Fortaleza", "Evolua bases 10 vezes", 10, 150, () => basesEvoluidas),
            Nova("cacador", "Caçador", "Derrote 100 tropas inimigas", 100, 200, () => inimigosDerrotados),
            Nova("ultima_onda", "Última Onda", "Vença a Sobrevivência (todas as ondas)", 1, 400, () => vitoriasSobrevivencia),
            Nova("lenda_campanha", "Lenda da Campanha", "Complete as 30 fases da Campanha", 30, 500,
                () => PerfilManager.Instance != null ? PerfilManager.Instance.FasesCampanhaConcluidasDistintas() : 0),
        };
    }

    private static Conquista Nova(string id, string nome, string descricao, int meta, int recompensa, System.Func<int> progresso)
    {
        return new Conquista
        {
            id = id,
            nome = nome,
            descricao = descricao,
            meta = meta,
            recompensaMoedas = recompensa,
            progressoAtual = progresso
        };
    }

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

        conquistasDesbloqueadas.Clear();
        if (listaConquistas == null) MontarConquistas();
        foreach (Conquista c in listaConquistas)
        {
            if (PlayerPrefs.GetInt("Orbit_Conquista_" + c.id, 0) == 1)
                conquistasDesbloqueadas.Add(c.id);
        }
    }

    private static void Salvar()
    {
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
    // em silêncio). Fontes de XP continuam as de sempre:
    // +10 posto dominado, +100 vitória, +30 derrota. Conquista
    // NÃO dá XP (só moedas) — patente é só pelo jogo jogado.
    private static void AdicionarXp(int quantidade)
    {
        int patenteAntes = IndicePatente;
        xp += quantidade;
        int patenteDepois = IndicePatente;
        if (patenteDepois > patenteAntes)
            EnfileirarToast("NOVA PATENTE: " +
                NomePatenteIndice(patenteDepois));
    }

    public static void RegistrarCapturaCasinha()
    {
        GarantirCarregado();
        basesDominadas++;
        AdicionarXp(10);
        Salvar();
        VerificarConquistas();
    }

    // Contadores frequentes: incrementa, verifica conquista na
    // hora (desbloqueio grava já) e salva o contador com trava
    // de 3 s; o fim/saída da partida grava o resto.
    private static void RegistrarContador(ref int contador)
    {
        GarantirCarregado();
        contador++;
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
        if (quantidade <= 0f) return;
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
        if (onda > melhorOnda)
        {
            melhorOnda = onda;
            Salvar();
            VerificarConquistas();
        }
    }

    // modo: 0 = Livre, 1 = Campanha, 2 = Sobrevivência
    // (vitoria = resistiu a todas as ondas).
    public static void RegistrarFimDePartida(bool vitoria, int modo, int moedasGanhas, int ondaAlcancada)
    {
        GarantirCarregado();
        partidas++;
        moedasGanhasTotal += Mathf.Max(0, moedasGanhas);

        if (vitoria)
        {
            vitorias++;
            sequenciaVitorias++;
            maiorSequencia = Mathf.Max(maiorSequencia, sequenciaVitorias);
            AdicionarXp(100);
            if (modo == 0) vitoriasLivre++;
            if (modo == 1) fasesLabirintoVencidas++;
            if (modo == 2) vitoriasSobrevivencia++;
        }
        else
        {
            derrotas++;
            sequenciaVitorias = 0;
            AdicionarXp(30);
        }

        if (modo == 2 && ondaAlcancada > melhorOnda)
            melhorOnda = ondaAlcancada;

        Salvar();
        VerificarConquistas();
    }

    public static int TotalConquistasDesbloqueadas
    {
        get
        {
            GarantirCarregado();
            return conquistasDesbloqueadas.Count;
        }
    }

    // Conquistas ainda não desbloqueadas, ordenadas pelas mais perto de completar.
    public static List<Conquista> ConquistasQuaseProntas(int quantidade)
    {
        List<Conquista> pendentes = new List<Conquista>();
        foreach (Conquista c in Conquistas)
        {
            if (!c.Desbloqueada) pendentes.Add(c);
        }
        pendentes.Sort((a, b) =>
        {
            float pa = a.meta > 0 ? a.Progresso / (float)a.meta : 0f;
            float pb = b.meta > 0 ? b.Progresso / (float)b.meta : 0f;
            int porFracao = pb.CompareTo(pa);
            if (porFracao != 0) return porFracao;
            // Empate (ex.: várias em 0): a que falta menos
            // aparece primeiro, em vez de ordem arbitrária.
            return (a.meta - a.Progresso).CompareTo(b.meta - b.Progresso);
        });
        if (pendentes.Count > quantidade)
            pendentes.RemoveRange(quantidade, pendentes.Count - quantidade);
        return pendentes;
    }

    // Verificação fora dos eventos (o HUD chama com o perfil
    // pronto): conquista nova baseada em dado que o save antigo
    // já tinha (vitórias, fases distintas...) desbloqueia ao
    // abrir o jogo, sem esperar o próximo evento. Sem perfil,
    // não marca nada — senão a recompensa se perderia.
    public static void VerificarConquistasAgora()
    {
        GarantirCarregado();
        if (PerfilManager.Instance == null) return;
        VerificarConquistas();
    }

    private static void VerificarConquistas()
    {
        if (PerfilManager.Instance == null) return;
        if (listaConquistas == null) MontarConquistas();
        bool tocouSom = false;
        foreach (Conquista c in listaConquistas)
        {
            if (c.Desbloqueada) continue;
            if (c.Progresso >= c.meta)
            {
                conquistasDesbloqueadas.Add(c.id);
                PlayerPrefs.SetInt("Orbit_Conquista_" + c.id, 1);
                PlayerPrefs.Save();
                // Recompensa: credita no saldo REAL mesmo no
                // modo de teste (TudoGratisParaTeste só libera
                // as compras, não zera nem ignora o saldo) —
                // quando o Edlu desligar o grátis, as moedas
                // das conquistas estão lá. O aviso diz "no
                // saldo" para não prometer compra agora.
                if (c.recompensaMoedas > 0)
                    PerfilManager.Instance.AdicionarMoedas(c.recompensaMoedas);
                EnfileirarToast("CONQUISTA: " + c.nome +
                    "  (+" + c.recompensaMoedas + " moedas no saldo)");
                if (!tocouSom)
                {
                    SonsOrbit.Tocar(SonsOrbit.Som.Captura, 0.9f);
                    tocouSom = true;
                }
            }
        }
    }
}
