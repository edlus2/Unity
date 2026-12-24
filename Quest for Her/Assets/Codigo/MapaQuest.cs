using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // ------------------------------------------------------------------
    // Mapa-mundi unico gerado por codigo, seguindo a imagem de
    // referencia do Edlu: Vilarejo Inicial no centro, Vulcao sudoeste,
    // Deserto noroeste, Ilhas da Tempestade sul, Floresta Ancia
    // sudeste, Reino de Gelo nordeste e Reino das Sombras norte,
    // atras do Portao das 5 Chaves.
    // O grafo de casas vem de Assets/Resources/Mapa/mapa.json
    // (gerado e verificado fora do Unity: 423 casas, vila com 60 e 64-69 por regiao,
    // tudo conectado, rota final so pelo portao).
    // Lote 2: mapa gigante, casas grandes, biomas bem distintos
    // e a area interna do vilarejo (afastada do mapa-mundi,
    // mostrada/escondida conforme a tela).
    // Lote 11 (pedido dele, 24/12: "nao quero esse negocio
    // brilhando para onde pode ir, deixa sem nada"): NENHUM
    // destaque de caminho/casa destino/rastro acende no mapa;
    // so a estrada normal mostra onde da para ir. Os metodos
    // DestacarCasas/LimparDestaques/MarcarRastro/LimparRastro/
    // RemoverUltimoRastro ficam como no-op p/ nao quebrar quem
    // chama (a pilha de passos vive em JogoQuestForHer).
    // Lote 7 (pedido dele: "mapa maior e com mais espaco entre os
    // pontos de andar, o mapa nao esta bonito"): as posicoes do
    // mapa.json sao multiplicadas por EscalaMapa na leitura (save
    // guarda id de casa, continua valido), a estrada estreitou e
    // perdeu a caixa de borda, as casas ganharam relevo e os nomes
    // gigantes flutuantes de regiao sairam do mundo.
    // Lote 8 (visual dos biomas): decoracao provisoria por codigo
    // bem feita por regiao (arvores/pinheiros, cactos, palmeiras,
    // cristais, rochas de lava, cogumelos, ruinas, boneco de neve),
    // com pegada declarada por tipo e distancia minima de casa e
    // estrada garantida na colocacao (simulado no mapa.json real);
    // ceu/sol/nevoa/ambiente mudam por bioma com transicao suave
    // conforme o foco da camera; casas com relevo legivel (aro
    // dourado visivel, centro creme maior, icone acima do topo).
    // Estrada intocada: 3,8 m de largura, topo em Y=0,28.
    // Lote 11 (clima e hora do dia, pedido dele 24/12): um
    // ParticleSystem so seguindo o foco da camera (chuva nas
    // Ilhas, neve no Gelo, brasas no Vulcao, poeira no Deserto,
    // folhas/polen na Floresta, petalas douradas no Vilarejo,
    // cinzas roxas nas Sombras; teto rigido de 320 vivas) e ceu/
    // sol/nevoa modulados pelo dia da semana sobre o bioma
    // (DefinirDiaSemana/DefinirQualidadeClima, ver bloco abaixo).
    // Centros/estradas/casas/decoracao nao mudaram.
    // ------------------------------------------------------------------
    public class MapaQuest : MonoBehaviour
    {
        public List<CasaDados> Casas = new List<CasaDados>();
        public GameObject PortaPortao;
        public const float PortaFechadaY = 4.5f;
        public const float PortaAbertaY = -4.2f;

        // Lote 7: fator do mapa-mundi. Vizinho mediano sai de
        // 11,6 m para 19,7 m (minimo 8,6 -> 14,6 m) sem tocar no
        // grafo nem no save (que guarda o id da casa).
        public const float EscalaMapa = 1.7f;

        // Posicao do desenho original (mapa.json/gerador) na escala
        // atual do mundo. Tudo que e ancorado no mapa-mundi passa
        // por aqui; vilarejo interno e arena sao areas separadas e
        // NAO escalam (so foram afastados p/ nao encostar no mapa).
        static Vector3 NoMapa(float x, float z)
        {
            return new Vector3(x * EscalaMapa, 0f, z * EscalaMapa);
        }

        // Centros dos biomas (casam com o gerador do mapa).
        public static readonly Vector3 CentroVulcao = NoMapa(-164.5f, -95f);
        public static readonly Vector3 CentroDeserto = NoMapa(-164.5f, 95f);
        public static readonly Vector3 CentroIlhas = NoMapa(0f, -190f);
        public static readonly Vector3 CentroFloresta = NoMapa(164.5f, -95f);
        public static readonly Vector3 CentroGelo = NoMapa(164.5f, 95f);
        public static readonly Vector3 CentroSombras = NoMapa(0f, 166f);
        public static readonly Vector3 CentroVilarejoInterno = new Vector3(0f, 0f, 820f);

        public class PontoInteracao
        {
            public string id;
            public string rotulo;
            public Vector3 posicao;
        }

        public readonly List<PontoInteracao> PontosVilarejo = new List<PontoInteracao>();
        // Obstaculos do vilarejo interno: x/z do centro, y = raio.
        public readonly List<Vector3> ObstaculosInterno = new List<Vector3>();

        readonly List<TextMesh> rotulos = new List<TextMesh>();
        // Lote 6: portoes fisicos de regiao (grade que desce ao abrir),
        // posicao de cada um (cena curta da abertura) e discos das
        // casas por regiao para escurecer regiao ainda trancada.
        readonly Dictionary<int, Transform> gradesPortaoRegiao =
            new Dictionary<int, Transform>();
        readonly Dictionary<int, Vector3> posicoesPortaoRegiao =
            new Dictionary<int, Vector3>();
        readonly Dictionary<int, float> alvoGradePortao =
            new Dictionary<int, float>();
        readonly List<Renderer> discosCasa = new List<Renderer>();
        readonly List<int> regioesDiscoCasa = new List<int>();
        readonly List<TipoCasa> tiposDiscoCasa = new List<TipoCasa>();
        Transform raizMapa;
        Transform raizInterno;
        Transform raizBatalha;
        public static readonly Vector3 CentroArenaBatalha = new Vector3(0f, 0f, -820f);

        // Lote 4: materiais de agua p/ animar o offset da textura
        // (mar, rio, oasis, lagos, fontes). Compartilhados pelo
        // cache, entao sao poucos; velocidade varia por material.
        readonly List<Material> materiaisAgua = new List<Material>();
        readonly List<float> velocidadesAgua = new List<float>();

        // Lote 8: sorteio deterministico proprio (LCG de 32 bits).
        // Mesmo mapa a cada Play e replicavel fora do Unity p/
        // simular a colocacao da decoracao no mapa.json real antes
        // de entregar (distancia de casa/estrada e contagem).
        private static uint SementeSorteio(int semente)
        {
            uint estado = unchecked((uint)semente * 2654435761u + 1u);
            return estado == 0u ? 1u : estado;
        }
        private static double ProximoSorteio(ref uint estado)
        {
            estado = unchecked(estado * 1664525u + 1013904223u);
            return (estado >> 8) / 16777216.0;
        }
        private static int InteiroSorteio(ref uint estado, int limite)
        {
            if (limite <= 1) return 0;
            return (int)(ProximoSorteio(ref estado) * limite);
        }

        // Lote 8: ambiente (ceu/sol/nevoa) por bioma, indice =
        // regiao 0..6. A transicao e suave: o alvo e a mistura dos
        // biomas pelo foco da camera e o valor atual persegue o
        // alvo no LateUpdate (entrar no Vulcao escurece aos poucos,
        // sem corte seco na fronteira).
        Light luzSol;
        bool ambienteIniciado;
        Color ceuAtual;
        Color nevoaAtual;
        Color ambienteAtual;
        Color corSolAtual;
        Quaternion rotacaoSolAtual;
        float intensidadeSolAtual;
        float nevoaInicioAtual;
        float nevoaFimAtual;
        static readonly Color[] CeuPorBioma =
        {
            new Color(0.58f, 0.80f, 0.98f), // 0 vilarejo
            new Color(0.45f, 0.30f, 0.28f), // 1 vulcao
            new Color(0.72f, 0.84f, 0.96f), // 2 deserto
            new Color(0.45f, 0.78f, 0.96f), // 3 ilhas
            new Color(0.52f, 0.76f, 0.82f), // 4 floresta
            new Color(0.72f, 0.86f, 1.00f), // 5 gelo
            new Color(0.20f, 0.16f, 0.34f)  // 6 sombras
        };
        static readonly Color[] NevoaPorBioma =
        {
            new Color(0.78f, 0.88f, 0.98f),
            new Color(0.55f, 0.38f, 0.32f),
            new Color(0.94f, 0.85f, 0.66f),
            new Color(0.70f, 0.90f, 0.98f),
            new Color(0.62f, 0.80f, 0.70f),
            new Color(0.86f, 0.93f, 1.00f),
            new Color(0.32f, 0.26f, 0.48f)
        };
        static readonly Color[] AmbientePorBioma =
        {
            new Color(0.30f, 0.34f, 0.40f),
            new Color(0.34f, 0.26f, 0.24f),
            new Color(0.42f, 0.38f, 0.30f),
            new Color(0.30f, 0.38f, 0.42f),
            new Color(0.26f, 0.36f, 0.28f),
            new Color(0.38f, 0.42f, 0.48f),
            new Color(0.24f, 0.20f, 0.34f)
        };
        static readonly Color[] SolPorBioma =
        {
            new Color(1.00f, 0.94f, 0.82f),
            new Color(1.00f, 0.72f, 0.52f),
            new Color(1.00f, 0.92f, 0.72f),
            new Color(1.00f, 0.96f, 0.88f),
            new Color(0.92f, 1.00f, 0.82f),
            new Color(0.92f, 0.96f, 1.00f),
            new Color(0.78f, 0.68f, 1.00f)
        };
        static readonly float[] IntensidadeSolPorBioma =
            { 0.86f, 0.78f, 0.95f, 0.90f, 0.80f, 0.88f, 0.62f };
        static readonly float[] NevoaInicioPorBioma =
            { 360f, 260f, 320f, 340f, 240f, 300f, 200f };
        static readonly float[] NevoaFimPorBioma =
            { 1050f, 820f, 980f, 1020f, 760f, 920f, 680f };
        // Angulo do sol (x = altura, y = rumo) por bioma.
        static readonly Vector2[] AnguloSolPorBioma =
        {
            new Vector2(52f, -32f), new Vector2(46f, -55f),
            new Vector2(58f, -18f), new Vector2(54f, -28f),
            new Vector2(50f, -40f), new Vector2(50f, -24f),
            new Vector2(42f, -65f)
        };

        Vector3 CentroBioma(int regiao)
        {
            switch (regiao)
            {
                case 1: return CentroVulcao;
                case 2: return CentroDeserto;
                case 3: return CentroIlhas;
                case 4: return CentroFloresta;
                case 5: return CentroGelo;
                case 6: return CentroSombras;
                default: return Vector3.zero;
            }
        }

        // ---------------- Clima e ceu por dia (Lote 11) ----------------
        // Pedido do Edlu (24/12, "faca todos"): chuva nas Ilhas,
        // neve caindo no Gelo, brasas no Vulcao, equivalentes leves
        // nos outros biomas e ceu mudando conforme o dia da semana.
        // UM ParticleSystem so, emissao manual (EmitParams por
        // particula) seguindo o foco da camera: trocar de bioma
        // mistura os parametros das particulas NOVAS pelos mesmos
        // pesos do ambiente e as antigas morrem no tempo delas --
        // transicao suave sem corte nem explosao. Teto rigido de
        // 320 particulas vivas (maxParticles) e teto por qualidade
        // abaixo; sem colisao, sem sombra, 1 draw call, material
        // transparente unico em cache de instancia (nunca por
        // frame). Particula pequena e alpha baixo: nao esconde
        // estrada nem casa, e nao ha nevoa densa nova.
        // Vilarejo interno e arena (z = +/-820): emissao desligada
        // e particulas limpas na entrada -- clima do mapa nao vaza
        // (o ceu por dia continua valendo la, como o ambiente do
        // vilarejo ja valia).
        const int TetoParticulasClima = 320;
        static readonly int[] TetoClimaPorQualidade = { 110, 200, 320 };
        static readonly float[] TaxaClimaPorQualidade = { 0.4f, 1f, 1.6f };
        static readonly float[] RaioClimaPorQualidade = { 28f, 36f, 40f };
        int qualidadeClima = 1; // 0 Baixa, 1 Media (padrao), 2 Alta
        ParticleSystem sistemaClima;
        Material materialClima;
        bool climaIndisponivel;
        bool climaLigado;
        float acumuloEmissaoClima;
        Vector3 ultimoFocoClima;
        bool focoClimaValido;
        readonly float[] pesosAmbiente = new float[7];

        // Parametros por bioma (indice = regiao 0..6, como o
        // ambiente). Taxa = particulas/segundo na qualidade Media;
        // vivas em regime ~= taxa x vida (vila ~54, vulcao ~118,
        // deserto ~105, ilhas ~187, floresta ~100, gelo ~187,
        // sombras ~110), sempre abaixo do teto da Media (200) --
        // na fronteira a mistura pode pedir mais e o teto segura.
        static readonly float[] TaxaClimaPorBioma =
            { 9f, 42f, 30f, 220f, 20f, 34f, 22f };
        static readonly float[] VidaClimaPorBioma =
            { 6f, 2.8f, 3.5f, 0.85f, 5f, 5.5f, 5f };
        static readonly float[] TamanhoClimaPorBioma =
            { 0.15f, 0.13f, 0.24f, 0.075f, 0.16f, 0.18f, 0.17f };
        static readonly Color[] CorClimaPorBioma =
        {
            new Color(1.00f, 0.86f, 0.58f, 0.34f), // 0 petalas douradas
            new Color(1.00f, 0.46f, 0.14f, 0.72f), // 1 brasas
            new Color(0.96f, 0.83f, 0.56f, 0.26f), // 2 poeira de areia
            new Color(0.76f, 0.88f, 1.00f, 0.48f), // 3 chuva
            new Color(0.62f, 0.94f, 0.54f, 0.42f), // 4 folhas/polen
            new Color(1.00f, 1.00f, 1.00f, 0.78f), // 5 neve
            new Color(0.74f, 0.56f, 1.00f, 0.48f)  // 6 cinzas roxas
        };
        static readonly Vector3[] VelocidadeClimaPorBioma =
        {
            new Vector3(0.7f, -0.75f, 0.2f),
            new Vector3(0.9f, 2.7f, 0.3f),    // brasas sobem
            new Vector3(5.0f, -0.25f, 1.2f),  // vento lateral
            new Vector3(2.6f, -21f, 0.6f),    // chuva inclinada
            new Vector3(0.9f, -1.05f, 0.3f),
            new Vector3(0.8f, -2.3f, 0.25f),  // neve cai devagar
            new Vector3(1.1f, -0.95f, 0.4f)
        };
        // Altura de nascimento (min, max) acima do chao: chuva e
        // neve nascem alto e morrem perto do chao; brasa nasce
        // rente e sobe; petala/folha/cinza flutuam no meio.
        static readonly Vector2[] AlturaClimaPorBioma =
        {
            new Vector2(2.5f, 9f), new Vector2(0.3f, 3.2f),
            new Vector2(0.4f, 6f), new Vector2(14f, 20f),
            new Vector2(3f, 10f), new Vector2(10f, 16f),
            new Vector2(3.5f, 11f)
        };
        // Giro maximo (graus/s, sorteado +/-) e dispersao da
        // velocidade: chuva nao gira e cai quase igual; folha e
        // petala giram e variam bem mais.
        static readonly float[] GiroClimaPorBioma =
            { 55f, 20f, 15f, 0f, 70f, 35f, 25f };
        static readonly float[] DispersaoClimaPorBioma =
            { 0.45f, 0.40f, 0.35f, 0.07f, 0.45f, 0.40f, 0.40f };

        // Ceu por dia da semana (0 Segunda .. 6 Domingo, mesma
        // conta do TextoSemanaDia: save.turnos % 7). Ciclo:
        // manha clara -> tarde dourada -> entardecer -> noite
        // leve azul-violeta, e Domingo->Segunda clareia de volta.
        // E modulacao SOBRE o bioma (multiplica/mistura), nunca
        // troca o bioma: Vulcao a noite continua vulcao, so mais
        // fechado. Pisos pensados p/ nao escurecer a ponto de
        // esconder estrada/casa (simulado fora do Unity nos 7x7
        // dia x bioma, ver relatorio do lote). Sem estrelas
        // pontuais: o fundo e cor solida e estrela perto da
        // camera viraria vagalume; a noite e o ceu azul-violeta
        // com sol (lua) roxo-azulado mais fraco e mais baixo.
        static readonly Color[] TintCeuPorDia =
        {
            new Color(1.00f, 1.00f, 1.00f), new Color(1.01f, 0.98f, 0.90f),
            new Color(1.02f, 0.94f, 0.80f), new Color(1.03f, 0.89f, 0.70f),
            new Color(1.00f, 0.80f, 0.62f), new Color(0.84f, 0.76f, 0.88f),
            new Color(0.66f, 0.72f, 0.95f)
        };
        static readonly Color[] CorCeuPorDia =
        {
            new Color(0.58f, 0.80f, 0.98f), new Color(0.60f, 0.80f, 0.95f),
            new Color(0.62f, 0.78f, 0.90f), new Color(0.70f, 0.72f, 0.82f),
            new Color(0.88f, 0.58f, 0.48f), new Color(0.42f, 0.38f, 0.62f),
            new Color(0.14f, 0.18f, 0.38f)
        };
        static readonly float[] ForcaCeuPorDia =
            { 0f, 0.06f, 0.10f, 0.16f, 0.28f, 0.34f, 0.42f };
        static readonly Color[] TintAmbientePorDia =
        {
            new Color(1.00f, 1.00f, 1.00f), new Color(1.00f, 0.98f, 0.92f),
            new Color(1.00f, 0.95f, 0.86f), new Color(1.01f, 0.91f, 0.78f),
            new Color(0.98f, 0.84f, 0.72f), new Color(0.86f, 0.80f, 0.92f),
            new Color(0.72f, 0.78f, 1.02f)
        };
        static readonly Color[] CorSolPorDia =
        {
            new Color(1.00f, 0.94f, 0.82f), new Color(1.00f, 0.93f, 0.78f),
            new Color(1.00f, 0.90f, 0.70f), new Color(1.00f, 0.84f, 0.60f),
            new Color(1.00f, 0.72f, 0.50f), new Color(0.92f, 0.78f, 0.82f),
            new Color(0.72f, 0.80f, 1.00f)
        };
        static readonly float[] ForcaSolPorDia =
            { 0f, 0.15f, 0.25f, 0.40f, 0.55f, 0.50f, 0.65f };
        static readonly float[] IntensidadeSolPorDia =
            { 1f, 1f, 0.98f, 0.95f, 0.90f, 0.82f, 0.74f };
        // Sol desce conforme a semana anda (graus somados ao
        // angulo do bioma, com piso em AtualizarAmbiente p/
        // sombra nao virar noite fechada).
        static readonly float[] AnguloSolPorDia =
            { 0f, -3f, -7f, -12f, -19f, -25f, -29f };
        static readonly float[] NevoaPorDia =
            { 1f, 1f, 0.99f, 0.98f, 0.96f, 0.94f, 0.92f };

        int diaSemanaAlvo;          // 0 Segunda .. 6 Domingo
        float faseDiaAtual;         // dia continuo (interpola)
        float faseDiaAlvo;
        bool diaSemanaDefinido;

        // Qualidade do clima (o coordenador liga na opcao de
        // qualidade da pausa): 0 Baixa (40% da taxa, teto 110
        // vivas, raio de emissao menor), 1 Media (padrao),
        // 2 Alta (160% da taxa, teto 320).
        public void DefinirQualidadeClima(int nivel)
        {
            qualidadeClima = Mathf.Clamp(nivel, 0, 2);
        }

        // Dia da semana do ceu: 0 Segunda .. 6 Domingo (aceita
        // qualquer inteiro, ex. save.turnos direto: normaliza
        // % 7). Primeira chamada encaixa direto (save carregado
        // ja nasce no dia certo); as seguintes andam p/ frente
        // no ciclo com transicao suave de alguns segundos,
        // Domingo->Segunda inclusive. Sem chamada nenhuma, fica
        // Segunda de manha (visual atual).
        public void DefinirDiaSemana(int dia)
        {
            int normalizado = ((dia % 7) + 7) % 7;
            if (!diaSemanaDefinido)
            {
                diaSemanaDefinido = true;
                diaSemanaAlvo = normalizado;
                faseDiaAtual = normalizado;
                faseDiaAlvo = normalizado;
                return;
            }
            int avanco = ((normalizado - diaSemanaAlvo) % 7 + 7) % 7;
            diaSemanaAlvo = normalizado;
            faseDiaAlvo += avanco;
        }

        struct AmostraDia
        {
            public Color tintCeu;
            public Color corCeu;
            public float forcaCeu;
            public Color tintAmbiente;
            public Color corSol;
            public float forcaSol;
            public float intensidadeSol;
            public float anguloSol;
            public float nevoa;
        }

        // Interpola os presets do dia atual p/ o seguinte com
        // smoothstep: fase fracionaria = meio da virada de dia.
        private AmostraDia AmostrarDia()
        {
            float fase = faseDiaAtual;
            int dia = ((Mathf.FloorToInt(fase) % 7) + 7) % 7;
            int proximo = (dia + 1) % 7;
            float t = fase - Mathf.Floor(fase);
            t = t * t * (3f - 2f * t);
            AmostraDia a;
            a.tintCeu = Color.Lerp(TintCeuPorDia[dia],
                                   TintCeuPorDia[proximo], t);
            a.corCeu = Color.Lerp(CorCeuPorDia[dia],
                                  CorCeuPorDia[proximo], t);
            a.forcaCeu = Mathf.Lerp(ForcaCeuPorDia[dia],
                                    ForcaCeuPorDia[proximo], t);
            a.tintAmbiente = Color.Lerp(TintAmbientePorDia[dia],
                                        TintAmbientePorDia[proximo], t);
            a.corSol = Color.Lerp(CorSolPorDia[dia],
                                  CorSolPorDia[proximo], t);
            a.forcaSol = Mathf.Lerp(ForcaSolPorDia[dia],
                                    ForcaSolPorDia[proximo], t);
            a.intensidadeSol = Mathf.Lerp(IntensidadeSolPorDia[dia],
                                          IntensidadeSolPorDia[proximo], t);
            a.anguloSol = Mathf.Lerp(AnguloSolPorDia[dia],
                                     AnguloSolPorDia[proximo], t);
            a.nevoa = Mathf.Lerp(NevoaPorDia[dia],
                                 NevoaPorDia[proximo], t);
            return a;
        }

        void CriarClima()
        {
            if (sistemaClima != null)
            {
                Destroy(sistemaClima.gameObject);
                sistemaClima = null;
            }
            climaIndisponivel = false;
            climaLigado = false;
            focoClimaValido = false;
            acumuloEmissaoClima = 0f;
            var go = new GameObject("ClimaBiomas");
            go.transform.SetParent(transform, false);
            sistemaClima = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule principal = sistemaClima.main;
            principal.loop = true;
            principal.playOnAwake = false;
            principal.duration = 1f;
            principal.maxParticles = TetoParticulasClima;
            principal.simulationSpace =
                ParticleSystemSimulationSpace.World;
            principal.gravityModifier = 0f;
            principal.startSpeed = 0f;
            // Emissao 100% manual (AtualizarClima): modulo de
            // emissao e forma desligados, nada nasce sozinho.
            ParticleSystem.EmissionModule emissao =
                sistemaClima.emission;
            emissao.enabled = false;
            ParticleSystem.ShapeModule forma = sistemaClima.shape;
            forma.enabled = false;
            ParticleSystem.CollisionModule colisao =
                sistemaClima.collision;
            colisao.enabled = false;
            // Flutter leve p/ petala/folha/neve; na chuva
            // (21 m/s) 0,35 de ruido nao entorta o risco.
            ParticleSystem.NoiseModule ruido = sistemaClima.noise;
            ruido.enabled = true;
            ruido.strength = 0.35f;
            ruido.frequency = 0.6f;
            ruido.scrollSpeed = 0.4f;
            ruido.damping = true;
            // Nasce e morre transparente: sem pop no nascimento
            // nem sumico seco no fim da vida.
            ParticleSystem.ColorOverLifetimeModule corVida =
                sistemaClima.colorOverLifetime;
            corVida.enabled = true;
            var gradiente = new UnityEngine.Gradient();
            gradiente.SetKeys(
                new[]
                {
                    new UnityEngine.GradientColorKey(Color.white, 0f),
                    new UnityEngine.GradientColorKey(Color.white, 1f)
                },
                new[]
                {
                    new UnityEngine.GradientAlphaKey(0f, 0f),
                    new UnityEngine.GradientAlphaKey(1f, 0.15f),
                    new UnityEngine.GradientAlphaKey(1f, 0.8f),
                    new UnityEngine.GradientAlphaKey(0f, 1f)
                });
            corVida.color = gradiente;

            ParticleSystemRenderer desenhista =
                go.GetComponent<ParticleSystemRenderer>();
            if (desenhista == null)
            {
                climaIndisponivel = true;
                return;
            }
            desenhista.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            desenhista.receiveShadows = false;
            // Estica ao longo da velocidade: chuva rapida vira
            // risco fino; neve/petala lenta fica quase redonda.
            // Um sistema so atende os 7 biomas.
            desenhista.renderMode = ParticleSystemRenderMode.Stretch;
            desenhista.velocityScale = 0.045f;
            desenhista.lengthScale = 1f;
            desenhista.cameraVelocityScale = 0f;
            desenhista.maxParticleSize = 0.35f;
            // Material unico em cache de instancia. Clone do
            // material padrao do ParticleSystem: shader e textura
            // (disco suave) garantidos no build, transparente e
            // com cor por particula -- sem depender de Shader.Find
            // de shader legado que o build pode podar. Se o padrao
            // sumir, tenta a cadeia conhecida; sem nenhum, clima
            // desliga com aviso (nunca magenta).
            if (materialClima == null)
            {
                Material padrao = desenhista.sharedMaterial;
                if (padrao != null)
                {
                    materialClima = new Material(padrao);
                }
                else
                {
                    string[] candidatos =
                    {
                        "Universal Render Pipeline/Particles/Unlit",
                        "Legacy Shaders/Particles/Alpha Blended",
                        "Sprites/Default",
                        "Particles/Standard Unlit",
                        "Unlit/Transparent"
                    };
                    foreach (string nome in candidatos)
                    {
                        Shader shader = Shader.Find(nome);
                        if (shader == null) continue;
                        materialClima = new Material(shader);
                        break;
                    }
                }
                if (materialClima != null)
                {
                    materialClima.color = Color.white;
                    if (materialClima.HasProperty("_BaseColor"))
                        materialClima.SetColor("_BaseColor",
                                               Color.white);
                    if (materialClima.HasProperty("_Surface"))
                        materialClima.SetFloat("_Surface", 1f);
                    if (materialClima.HasProperty("_SrcBlend"))
                        materialClima.SetFloat("_SrcBlend",
                            (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    if (materialClima.HasProperty("_DstBlend"))
                        materialClima.SetFloat("_DstBlend",
                            (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    if (materialClima.HasProperty("_ZWrite"))
                        materialClima.SetFloat("_ZWrite", 0f);
                    materialClima.renderQueue =
                        (int)UnityEngine.Rendering.RenderQueue.Transparent;
                }
            }
            if (materialClima == null)
            {
                climaIndisponivel = true;
                Debug.LogWarning("[Quest] sem material p/ o clima " +
                                 "dos biomas; clima desligado.");
                return;
            }
            desenhista.sharedMaterial = materialClima;
            sistemaClima.Play();
            Debug.Log("[Quest] clima dos biomas pronto: teto " +
                      TetoParticulasClima + " particulas vivas " +
                      "(Baixa " + TetoClimaPorQualidade[0] +
                      ", Media " + TetoClimaPorQualidade[1] +
                      ", Alta " + TetoClimaPorQualidade[2] + ").");
        }

        // Emissao manual seguindo o foco da camera, parametros
        // misturados pelos pesos dos biomas (mesmos do ambiente).
        // Fora do mapa-mundi (vilarejo interno/arena) desliga e
        // limpa; teleporte do foco (snap de camera, entrar/sair
        // de area) limpa p/ nao arrastar particula velha -- a
        // reposicao e gradual pela taxa, sem explosao.
        void AtualizarClima(Vector3 foco, bool dentroMapa)
        {
            if (sistemaClima == null || climaIndisponivel) return;
            // Material destruido entre Plays (dominio sem
            // recarregar): recria o sistema inteiro em vez de
            // desenhar magenta, mesmo padrao dos caches.
            if (materialClima == null)
            {
                CriarClima();
                if (sistemaClima == null || climaIndisponivel) return;
            }
            if (!dentroMapa)
            {
                if (climaLigado)
                {
                    sistemaClima.Clear();
                    climaLigado = false;
                    focoClimaValido = false;
                    acumuloEmissaoClima = 0f;
                }
                return;
            }
            if (focoClimaValido &&
                Vector3.Distance(foco, ultimoFocoClima) > 90f)
            {
                sistemaClima.Clear();
                acumuloEmissaoClima = 0f;
            }
            ultimoFocoClima = foco;
            focoClimaValido = true;
            climaLigado = true;
            int teto = TetoClimaPorQualidade[qualidadeClima];
            if (sistemaClima.particleCount >= teto)
            {
                acumuloEmissaoClima = 0f;
                return;
            }
            float taxa = 0f;
            float vida = 0f;
            float tamanho = 0f;
            float giro = 0f;
            float dispersao = 0f;
            Color cor = Color.black;
            Vector3 velocidade = Vector3.zero;
            Vector2 altura = Vector2.zero;
            for (int regiao = 0; regiao <= 6; regiao++)
            {
                float peso = pesosAmbiente[regiao];
                if (peso <= 0.0001f) continue;
                taxa += TaxaClimaPorBioma[regiao] * peso;
                vida += VidaClimaPorBioma[regiao] * peso;
                tamanho += TamanhoClimaPorBioma[regiao] * peso;
                giro += GiroClimaPorBioma[regiao] * peso;
                dispersao += DispersaoClimaPorBioma[regiao] * peso;
                cor += CorClimaPorBioma[regiao] * peso;
                velocidade += VelocidadeClimaPorBioma[regiao] * peso;
                altura += AlturaClimaPorBioma[regiao] * peso;
            }
            taxa *= TaxaClimaPorQualidade[qualidadeClima];
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            acumuloEmissaoClima += taxa * dt;
            int emitir = Mathf.FloorToInt(acumuloEmissaoClima);
            if (emitir <= 0) return;
            acumuloEmissaoClima -= emitir;
            // Teto por frame: voltar de pausa/hitch nao cospe um
            // bolo de particulas de uma vez.
            if (emitir > 40) emitir = 40;
            if (sistemaClima.particleCount + emitir > teto)
                emitir = Mathf.Max(0,
                    teto - sistemaClima.particleCount);
            float raio = RaioClimaPorQualidade[qualidadeClima];
            for (int i = 0; i < emitir; i++)
            {
                float angulo = UnityEngine.Random.Range(0f,
                    Mathf.PI * 2f);
                float distancia = raio * Mathf.Sqrt(
                    UnityEngine.Random.Range(0f, 1f));
                Vector3 posicao = foco + new Vector3(
                    Mathf.Cos(angulo) * distancia,
                    UnityEngine.Random.Range(altura.x, altura.y),
                    Mathf.Sin(angulo) * distancia);
                float varX = 1f + UnityEngine.Random.Range(
                    -dispersao, dispersao);
                float varY = 1f + UnityEngine.Random.Range(
                    -dispersao, dispersao) * 0.6f;
                float varZ = 1f + UnityEngine.Random.Range(
                    -dispersao, dispersao);
                Vector3 vel = new Vector3(
                    velocidade.x * varX +
                        UnityEngine.Random.Range(-0.3f, 0.3f),
                    velocidade.y * varY,
                    velocidade.z * varZ +
                        UnityEngine.Random.Range(-0.3f, 0.3f));
                var parametros =
                    new UnityEngine.ParticleSystem.EmitParams();
                parametros.position = posicao;
                parametros.velocity = vel;
                parametros.startColor = cor;
                parametros.startSize = tamanho *
                    UnityEngine.Random.Range(0.65f, 1.4f);
                parametros.startLifetime = vida *
                    UnityEngine.Random.Range(0.75f, 1.25f);
                parametros.rotation =
                    UnityEngine.Random.Range(0f, 360f);
                parametros.angularVelocity =
                    UnityEngine.Random.Range(-giro, giro);
                sistemaClima.Emit(parametros, 1);
            }
        }

        void OnDestroy()
        {
            // Material criado por codigo nao morre com o objeto:
            // destroi p/ nao vazar entre Plays nem sobrar
            // referencia destruida (magenta) na sessao seguinte.
            if (materialClima != null) Destroy(materialClima);
            materialClima = null;
            sistemaClima = null;
        }

        // Lote 8: teto de primitivos de decoracao+detalhes+barcos
        // p/ Xbox. Contado de verdade ao criar (contador abaixo) e
        // impresso no Console; detalhe miudo e o primeiro corte se
        // o teto apertar. Materiais vem de paleta fixa (cache do
        // ModelosQuest com instancing), nunca cor sorteada por
        // objeto -- cor aleatoria criava um material por arvore.
        const int TetoPrimitivosDecoracao = 1500;
        int primitivosDecoracao;
        int gruposDecoracao;
        int detalhesDecoracao;
        // Pontos ja ocupados (x, pegada, z): decoracao, detalhes,
        // pocos de lava/oasis/lagos/dunas. Nada nasce um em cima
        // do outro nem sobre casa/estrada/marco.
        readonly List<Vector3> pontosDecoracao = new List<Vector3>();
        readonly List<Vector3> evitarDecoracao = new List<Vector3>();
        bool evitarDecoracaoPreparado;

        // Ilhas (centro/raio do disco de areia): terreno, decoracao e
        // deteccao de ponte sobre a agua usam a mesma lista.
        static readonly Vector3[] IlhasCentros =
        {
            NoMapa(0f, -152f), NoMapa(-19f, -177f), NoMapa(19f, -177f),
            NoMapa(-19f, -202f), NoMapa(19f, -202f), NoMapa(0f, -228f),
            NoMapa(0f, -190f)
        };
        static readonly float[] IlhasRaios =
        {
            30f * EscalaMapa, 28f * EscalaMapa, 28f * EscalaMapa,
            28f * EscalaMapa, 28f * EscalaMapa, 30f * EscalaMapa,
            28f * EscalaMapa
        };

        void RegistrarAgua(GameObject go, float velocidade)
        {
            if (go == null) return;
            Renderer r = go.GetComponent<Renderer>();
            if (r == null || r.sharedMaterial == null) return;
            if (materiaisAgua.Contains(r.sharedMaterial)) return;
            materiaisAgua.Add(r.sharedMaterial);
            velocidadesAgua.Add(velocidade);
        }

        public void DefinirMapaVisivel(bool visivel)
        {
            if (raizMapa != null) raizMapa.gameObject.SetActive(visivel);
        }

        public void DefinirVilarejoInternoVisivel(bool visivel)
        {
            if (raizInterno != null) raizInterno.gameObject.SetActive(visivel);
        }

        // Lote 11 (regra do Edlu, 24/12): sem brilho de caminho.
        // Nada acende/pulsa sobre estrada ou casa destino e nao
        // ha rastro do turno: so a estrada normal (3,8 m, topo
        // Y=0,28) e as casas com aro/icone mostram onde ir.
        // A API abaixo fica como no-op seguro p/ quem chama em
        // JogoQuestForHer nao quebrar; a regra "voltar devolve
        // passos" usa pilhaCaminhoTurno/passosRestantes de la,
        // nao o rastro visual que existia aqui.
        public void DestacarCasas(List<int> casas, int origem = -1)
        {
            // Sem destaque visual de proposito (ver acima).
        }

        public void LimparDestaques()
        {
            // Nada criado, nada a limpar.
        }

        public void MarcarRastro(int deId, int paraId)
        {
            // Sem rastro visual de proposito (ver acima).
        }

        public void LimparRastro()
        {
            // Nada criado, nada a limpar.
        }

        public void RemoverUltimoRastro()
        {
            // Nada criado, nada a remover.
        }

        // ---------------- Portoes de regiao (Lote 6) ----------------
        // liberadas[regiao] decide grade levantada (trancada) ou
        // afundada (aberta) e o escurecimento das casas da regiao.
        public void DefinirPortoesRegiao(bool[] liberadas)
        {
            if (liberadas == null) return;
            for (int regiao = 1; regiao <= 5; regiao++)
            {
                bool aberta = regiao < liberadas.Length && liberadas[regiao];
                Transform grade;
                if (gradesPortaoRegiao.TryGetValue(regiao, out grade) &&
                    grade != null)
                {
                    float y = aberta ? -5.4f : 0f;
                    alvoGradePortao[regiao] = y;
                    Vector3 p = grade.localPosition;
                    p.y = y;
                    grade.localPosition = p;
                }
            }
            for (int i = 0; i < discosCasa.Count; i++)
            {
                if (discosCasa[i] == null) continue;
                int regiao = regioesDiscoCasa[i];
                bool aberta = regiao <= 0 || regiao >= liberadas.Length ||
                              liberadas[regiao];
                Color cor = CorCasa(tiposDiscoCasa[i]);
                if (!aberta)
                    cor = Color.Lerp(cor, new Color(0.30f, 0.30f, 0.34f),
                                     0.62f);
                bool especial = tiposDiscoCasa[i] == TipoCasa.Arena ||
                                tiposDiscoCasa[i] == TipoCasa.Subchefe ||
                                tiposDiscoCasa[i] == TipoCasa.Portao ||
                                tiposDiscoCasa[i] == TipoCasa.ChefeFinal ||
                                tiposDiscoCasa[i] == TipoCasa.Vilarejo;
                Material mat = ModelosQuest.Mat(cor,
                    aberta ? (especial ? 0.22f : 0.10f) : 0f);
                if (mat != null) discosCasa[i].sharedMaterial = mat;
            }
        }

        // Abertura animada de um portao recem-liberado: a grade volta
        // a posicao fechada e desce devagar (LateUpdate), para a cena
        // curta mostrar o portao abrindo de verdade.
        public void AnimarAberturaPortaoRegiao(int regiao)
        {
            Transform grade;
            if (!gradesPortaoRegiao.TryGetValue(regiao, out grade) ||
                grade == null)
                return;
            Vector3 p = grade.localPosition;
            p.y = 0f;
            grade.localPosition = p;
            alvoGradePortao[regiao] = -5.4f;
        }

        public Vector3 PosicaoPortaoRegiao(int regiao)
        {
            Vector3 pos;
            if (posicoesPortaoRegiao.TryGetValue(regiao, out pos))
                return pos;
            return Vector3.zero;
        }

        // Arena de batalha em outro local (Lote 5): chao com a textura
        // do bioma, fundo de montanhas/arvores/marco da regiao e ceu
        // pela cor de fundo da camera. Recriada a cada batalha e
        // destruida ao voltar ao mapa.
        public void CriarArenaBatalha(int regiao)
        {
            DestruirArenaBatalha();
            raizBatalha = new GameObject("ArenaBatalha").transform;
            raizBatalha.SetParent(transform, false);
            raizBatalha.localPosition = CentroArenaBatalha;
            string[] chaves = { "grama_vila", "rocha_vulcao", "areia_deserto",
                "areia_clara", "grama_floresta", "neve_gelo", "sombras" };
            string chave = chaves[Mathf.Clamp(regiao, 0, 6)];
            ModelosQuest.PrimitivoTexturaUV(PrimitiveType.Cube, raizBatalha,
                "ChaoArena", new Vector3(0f, -0.25f, 6f),
                new Vector3(90f, 0.5f, 60f), chave,
                new Vector2(9f, 6f), Color.white, 0f,
                regiao == 1 ? "lava_emissivo" : regiao == 6 ? "sombras_emissivo" : null,
                0.15f, Vector3.zero);
            // Faixa clara onde os dois lutam (vista de lado)
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizBatalha, "FaixaLuta",
                new Vector3(0f, 0.06f, 0f), new Vector3(34f, 0.12f, 9f),
                new Color(0.94f, 0.86f, 0.68f), 0.12f);
            Color corFundo = Catalogo.CoresRegiao[Mathf.Clamp(regiao, 0, 6)];
            var rng = new System.Random(777 + regiao);
            for (int i = 0; i < 9; i++)
            {
                float x = -40f + i * 10f + (float)rng.NextDouble() * 3f;
                float altura = 9f + (float)rng.NextDouble() * 8f;
                if (regiao == 4 || regiao == 0)
                    ModelosQuest.Arvore(raizBatalha, new Vector3(x, 0f, 16f + (i % 3) * 4f),
                        1.6f + (float)rng.NextDouble(), corFundo, false);
                else
                    ModelosQuest.Cone(raizBatalha, "FundoArena",
                        new Vector3(x, 0f, 18f + (i % 3) * 5f),
                        6f + (float)rng.NextDouble() * 3f, altura,
                        new Color(corFundo.r * 0.75f, corFundo.g * 0.75f, corFundo.b * 0.85f),
                        9, regiao == 1 || regiao == 6 ? 0.35f : 0f);
            }
            // Pilares laterais da arena
            for (int lado = -1; lado <= 1; lado += 2)
            {
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizBatalha, "PilarArena",
                    new Vector3(17f * lado, 3.4f, 3f), new Vector3(1.5f, 6.8f, 1.5f),
                    new Color(0.78f, 0.70f, 0.58f));
                ModelosQuest.Primitivo(PrimitiveType.Sphere, raizBatalha, "ChamaArena",
                    new Vector3(17f * lado, 7.6f, 3f), new Vector3(1.3f, 1.3f, 1.3f),
                    corFundo, 1.1f);
            }
        }

        public void DestruirArenaBatalha()
        {
            if (raizBatalha != null) Destroy(raizBatalha.gameObject);
            raizBatalha = null;
        }

        // Marco trocavel (Lote 5): le o FBX de Decoracoes/ com o nome
        // exato prometido no LEIA-ME do pacote de referencias; sem
        // arquivo, retorna false e o provisiorio por codigo fica.
        bool TentarMarco(string nome, float altura, Vector3 pos, float rotY)
        {
            GameObject modelo = ModelosQuest.TentarModelo(
                "Modelos3D/Decoracoes/" + nome, altura, nome);
            if (modelo == null) return false;
            modelo.transform.SetParent(raizMapa, false);
            modelo.transform.localPosition = pos;
            modelo.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            return true;
        }

        bool avisouCasaInvalida;
        public CasaDados Casa(int id)
        {
            if (Casas == null || Casas.Count == 0)
            {
                if (!avisouCasaInvalida)
                {
                    avisouCasaInvalida = true;
                    Debug.LogWarning("[Quest] mapa sem casas; usando casa " +
                                     "provisoria no vilarejo.");
                }
                return new CasaDados { id = 0, regiao = 0, tipo = "Vilarejo" };
            }
            if (id < 0 || id >= Casas.Count)
            {
                if (!avisouCasaInvalida)
                {
                    avisouCasaInvalida = true;
                    Debug.LogWarning("[Quest] casa invalida " + id +
                                     " (total " + Casas.Count +
                                     "); voltando a casa 0.");
                }
                return Casas[0];
            }
            return Casas[id];
        }

        bool CasaValida(int id)
        {
            return Casas != null && id >= 0 && id < Casas.Count;
        }

        public Vector3 PosicaoCasa(int id)
        {
            return Casa(id).Posicao;
        }

        public void DefinirPortaoAberto(bool aberto)
        {
            if (PortaPortao == null) return;
            Vector3 p = PortaPortao.transform.localPosition;
            p.y = aberto ? PortaAbertaY : PortaFechadaY;
            PortaPortao.transform.localPosition = p;
        }

        void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            AtualizarAmbiente(cam);
            Quaternion rot = cam.transform.rotation;
            for (int i = 0; i < rotulos.Count; i++)
                if (rotulos[i] != null) rotulos[i].transform.rotation = rot;
            // Grades dos portoes de regiao deslizando p/ o alvo
            foreach (KeyValuePair<int, Transform> par in gradesPortaoRegiao)
            {
                if (par.Value == null) continue;
                float alvo;
                if (!alvoGradePortao.TryGetValue(par.Key, out alvo)) continue;
                Vector3 p = par.Value.localPosition;
                if (Mathf.Abs(p.y - alvo) < 0.01f) continue;
                p.y = Mathf.MoveTowards(p.y, alvo, Time.deltaTime * 3.4f);
                par.Value.localPosition = p;
            }
            // Agua correndo: so offset de textura, custo ~zero.
            for (int i = 0; i < materiaisAgua.Count; i++)
            {
                Material mat = materiaisAgua[i];
                if (mat == null) continue;
                float velocidade = i < velocidadesAgua.Count
                    ? velocidadesAgua[i] : 0.01f;
                float t = Mathf.Repeat(Time.time * velocidade, 1f);
                Vector2 offset = new Vector2(t, t * 0.6f);
                mat.mainTextureOffset = offset;
                if (mat.HasProperty("_BaseMap"))
                    mat.SetTextureOffset("_BaseMap", offset);
            }
        }

        public void Construir()
        {
            pontosDecoracao.Clear();
            evitarDecoracao.Clear();
            evitarDecoracaoPreparado = false;
            primitivosDecoracao = 0;
            gruposDecoracao = 0;
            detalhesDecoracao = 0;
            raizMapa = new GameObject("Mapa").transform;
            raizMapa.SetParent(transform, false);

            TextAsset texto = Resources.Load<TextAsset>("Mapa/mapa");
            if (texto != null)
            {
                MapaDados dados = JsonUtility.FromJson<MapaDados>(texto.text);
                if (dados != null && dados.casas != null && dados.casas.Count > 0)
                    Casas = dados.casas;
            }
            if (Casas.Count == 0)
            {
                Debug.LogError("[Quest for Her] mapa.json nao encontrado em Resources/Mapa. " +
                               "Confira se a pasta Assets/Resources/Mapa veio junto.");
                Casas.Add(new CasaDados
                {
                    id = 0, regiao = 0, tipo = "Vilarejo", x = 0, z = 0,
                    nivel = 1, rotulo = "Vilarejo Inicial"
                });
            }

            // Lote 7: mapa maior de verdade. Escala aplicada so na
            // posicao lida do json; id/vizinhos/tipo nao mudam, entao
            // save antigo pousa na mesma casa, so mais espacada.
            foreach (CasaDados casa in Casas)
            {
                casa.x *= EscalaMapa;
                casa.z *= EscalaMapa;
            }

            // Vizinhos vindos do json: nunca nulos nem apontando
            // para casa inexistente (caminho/setas/movimento leem).
            foreach (CasaDados casa in Casas)
            {
                if (casa.vizinhos == null)
                    casa.vizinhos = new System.Collections.Generic.List<int>();
                int removidos = casa.vizinhos.RemoveAll(
                    v => v < 0 || v >= Casas.Count);
                if (removidos > 0)
                    Debug.LogWarning("[Quest] casa " + casa.id + " tinha " +
                                     removidos + " vizinho(s) invalido(s) " +
                                     "removido(s).");
            }

            PrepararTrechos();
            CriarLuzECeu();
            CriarClima();
            CriarTerrenos();
            CriarCaminhosECasas();
            CriarPortoesRegiao();
            CriarVilarejo();
            CriarPontosDeInteresse();
            CriarDecoracoes();
            CriarDetalhesChao();
            // Lote 7: sem nome gigante flutuante de regiao no mundo
            // (a foto do Lote 6 tinha "VILAREJO INICIAL" cobrindo a
            // tela). O nome da regiao vive no HUD/mapa do alto e nas
            // plaquinhas de madeira dos portoes e das casas especiais.
            CriarVilarejoInterno();
            DefinirVilarejoInternoVisivel(false);
        }

        void CriarLuzECeu()
        {
            var luzGo = new GameObject("Sol");
            luzGo.transform.SetParent(transform, false);
            luzSol = luzGo.AddComponent<Light>();
            luzSol.type = LightType.Directional;
            luzSol.shadows = LightShadows.Soft;
            // Ambiente plano: sem isto o ambientLight pode ser
            // ignorado (modo skybox sem skybox) e o bioma nao muda
            // de luz de verdade.
            RenderSettings.ambientMode =
                UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            // Nasce no ambiente do vilarejo; a transicao persegue o
            // bioma do foco da camera a partir dai.
            ceuAtual = CeuPorBioma[0];
            nevoaAtual = NevoaPorBioma[0];
            ambienteAtual = AmbientePorBioma[0];
            corSolAtual = SolPorBioma[0];
            intensidadeSolAtual = IntensidadeSolPorBioma[0];
            nevoaInicioAtual = NevoaInicioPorBioma[0];
            nevoaFimAtual = NevoaFimPorBioma[0];
            rotacaoSolAtual = Quaternion.Euler(
                AnguloSolPorBioma[0].x, AnguloSolPorBioma[0].y, 0f);
            ambienteIniciado = true;
            AplicarAmbiente(null);
        }

        void AplicarAmbiente(Camera cam)
        {
            if (cam != null) cam.backgroundColor = ceuAtual;
            RenderSettings.fogColor = nevoaAtual;
            RenderSettings.ambientLight = ambienteAtual;
            RenderSettings.fogStartDistance = nevoaInicioAtual;
            RenderSettings.fogEndDistance = nevoaFimAtual;
            if (luzSol != null)
            {
                luzSol.color = corSolAtual;
                luzSol.intensity = intensidadeSolAtual;
                luzSol.transform.rotation = rotacaoSolAtual;
            }
        }

        // Ceu/sol/nevoa por bioma com transicao suave. O alvo e a
        // mistura dos 7 biomas pesada pela distancia do foco da
        // camera (ponto olhado, ~ onde o heroi esta) ao centro de
        // cada regiao: na fronteira mistura meio a meio, no centro
        // do bioma manda ele. Vilarejo interno e arena (z = +/-820)
        // voltam ao ambiente do vilarejo. Lote 11: sobre a mistura
        // do bioma entra a modulacao do dia da semana (DefinirDia-
        // Semana) e os mesmos pesos alimentam o clima de
        // particulas (AtualizarClima, so dentro do mapa-mundi).
        void AtualizarAmbiente(Camera cam)
        {
            if (!ambienteIniciado || cam == null) return;
            // Virada de dia suave: a fase persegue o alvo em
            // alguns segundos (o turno ja resolveu a casa; o ceu
            // muda atras do painel/mensagem, sem corte seco).
            float kDia = 1f - Mathf.Exp(-0.35f * Time.deltaTime);
            faseDiaAtual = Mathf.Lerp(faseDiaAtual, faseDiaAlvo, kDia);
            if (Mathf.Abs(faseDiaAlvo - faseDiaAtual) < 0.001f)
                faseDiaAtual = faseDiaAlvo;
            Vector3 foco = cam.transform.position +
                           cam.transform.forward * 34f;
            foco.y = 0f;
            bool dentroMapa = Mathf.Abs(foco.z) <= 600f;
            for (int regiao = 0; regiao <= 6; regiao++)
                pesosAmbiente[regiao] = 0f;
            pesosAmbiente[0] = 1f;
            Color ceuAlvo = CeuPorBioma[0];
            Color nevoaAlvo = NevoaPorBioma[0];
            Color ambienteAlvo = AmbientePorBioma[0];
            Color solAlvo = SolPorBioma[0];
            float intensidadeAlvo = IntensidadeSolPorBioma[0];
            float inicioAlvo = NevoaInicioPorBioma[0];
            float fimAlvo = NevoaFimPorBioma[0];
            float angXAlvo = AnguloSolPorBioma[0].x;
            float angYAlvo = AnguloSolPorBioma[0].y;
            if (dentroMapa)
            {
                float somaPesos = 0f;
                ceuAlvo = Color.black;
                nevoaAlvo = Color.black;
                ambienteAlvo = Color.black;
                solAlvo = Color.black;
                intensidadeAlvo = 0f;
                inicioAlvo = 0f;
                fimAlvo = 0f;
                float angX = 0f;
                float angY = 0f;
                for (int regiao = 0; regiao <= 6; regiao++)
                {
                    Vector3 centro = CentroBioma(regiao);
                    float dx = foco.x - centro.x;
                    float dz = foco.z - centro.z;
                    float dist = Mathf.Sqrt(dx * dx + dz * dz);
                    float razao = dist / 95f;
                    float peso = 1f / (1f + razao * razao * razao * razao);
                    pesosAmbiente[regiao] = peso;
                    somaPesos += peso;
                    ceuAlvo += CeuPorBioma[regiao] * peso;
                    nevoaAlvo += NevoaPorBioma[regiao] * peso;
                    ambienteAlvo += AmbientePorBioma[regiao] * peso;
                    solAlvo += SolPorBioma[regiao] * peso;
                    intensidadeAlvo +=
                        IntensidadeSolPorBioma[regiao] * peso;
                    inicioAlvo += NevoaInicioPorBioma[regiao] * peso;
                    fimAlvo += NevoaFimPorBioma[regiao] * peso;
                    angX += AnguloSolPorBioma[regiao].x * peso;
                    angY += AnguloSolPorBioma[regiao].y * peso;
                }
                if (somaPesos > 0.0001f)
                {
                    float inv = 1f / somaPesos;
                    for (int regiao = 0; regiao <= 6; regiao++)
                        pesosAmbiente[regiao] *= inv;
                    ceuAlvo *= inv;
                    nevoaAlvo *= inv;
                    ambienteAlvo *= inv;
                    solAlvo *= inv;
                    intensidadeAlvo *= inv;
                    inicioAlvo *= inv;
                    fimAlvo *= inv;
                    angXAlvo = angX * inv;
                    angYAlvo = angY * inv;
                }
            }
            // Dia da semana sobre o bioma: tint multiplica, cor do
            // ceu/sol mistura por forca, sol desce e enfraquece e
            // a nevoa fecha um pouco a noite -- sem apagar o
            // bioma nem escurecer a ponto de esconder a estrada
            // (pisos na simulacao do relatorio). Piso de 16 graus
            // no sol: sombra longa de entardecer, nao noite.
            AmostraDia dia = AmostrarDia();
            ceuAlvo = Color.Lerp(ceuAlvo * dia.tintCeu,
                                 dia.corCeu, dia.forcaCeu);
            nevoaAlvo = nevoaAlvo * dia.tintCeu;
            ambienteAlvo = ambienteAlvo * dia.tintAmbiente;
            solAlvo = Color.Lerp(solAlvo, dia.corSol, dia.forcaSol);
            intensidadeAlvo *= dia.intensidadeSol;
            inicioAlvo *= dia.nevoa;
            fimAlvo *= dia.nevoa;
            Quaternion rotacaoAlvo = Quaternion.Euler(
                Mathf.Max(16f, angXAlvo + dia.anguloSol),
                angYAlvo, 0f);
            ceuAlvo.a = 1f;
            nevoaAlvo.a = 1f;
            ambienteAlvo.a = 1f;
            solAlvo.a = 1f;
            // Perseguicao exponencial: ~1,5 s p/ fechar a transicao
            // andando, sem corte e sem depender do fps.
            float k = 1f - Mathf.Exp(-1.5f * Time.deltaTime);
            ceuAtual = Color.Lerp(ceuAtual, ceuAlvo, k);
            nevoaAtual = Color.Lerp(nevoaAtual, nevoaAlvo, k);
            ambienteAtual = Color.Lerp(ambienteAtual, ambienteAlvo, k);
            corSolAtual = Color.Lerp(corSolAtual, solAlvo, k);
            intensidadeSolAtual = Mathf.Lerp(
                intensidadeSolAtual, intensidadeAlvo, k);
            nevoaInicioAtual = Mathf.Lerp(
                nevoaInicioAtual, inicioAlvo, k);
            nevoaFimAtual = Mathf.Lerp(nevoaFimAtual, fimAlvo, k);
            rotacaoSolAtual = Quaternion.Slerp(
                rotacaoSolAtual, rotacaoAlvo, k);
            AplicarAmbiente(cam);
            AtualizarClima(foco, dentroMapa);
        }

        // Lote 4: disco de terreno com textura procedural repetindo a
        // cada tileMetros (UV planar do topo do cilindro).
        // CORRECAO ESTRADA SUMIU (foto dele): o cilindro primitivo do
        // Unity tem altura 2 (y de -1 a 1), nao 1 como o cubo. Com
        // escala y = altura, o topo real ficava em 1,5*altura-0,06:
        // o disco interno da vila (altura 0,16) subia a 0,18 e
        // ENTERRAVA a estrada (cubo com topo em 0,16) e a juncao
        // (0,17) -- os 87 trechos do vilarejo sumiam sob a grama.
        // Escala y = altura/2 poe o topo onde o desenho pedia:
        // altura-0,06 (vila interna 0,10, abaixo da estrada).
        GameObject DiscoTextura(Vector3 centro, float raio, float altura,
                                string chaveTextura, Color tint, float tileMetros = 11f,
                                float emissivo = 0f, string chaveEmissivo = null,
                                float brilho = 0.15f)
        {
            return ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder, raizMapa,
                "Terreno", centro + new Vector3(0f, altura * 0.5f - 0.06f, 0f),
                new Vector3(raio * 2f, altura * 0.5f, raio * 2f),
                chaveTextura,
                tileMetros, tint, emissivo, chaveEmissivo, brilho);
        }

        // Terreno eliptico alinhado ao eixo vilarejo->chefe da regiao.
        // Transicao em 3 degraus com a MESMA textura. Lote 10: o
        // degrau de fora NAO puxa mais p/ um verde claro generico
        // (aquilo multiplicava a textura do bioma por um tint palido
        // e criava um anel lavado em volta de vulcao/gelo/sombras --
        // o "acostamento lavado" da licao do Orbit). Agora cada
        // bioma declara a cor da sua borda (corTransicao, saturada e
        // um pouco escura, como a margem desenhada na referencia):
        // fora = borda escura que define o territorio, meio = mistura,
        // dentro = cor cheia. Estrada (topo 0,28) segue acima de
        // todos os degraus (topos 0,02/0,04/0,06).
        void DiscoBioma(Vector3 centro, string chaveTextura, Color tint,
                        float largura = 144f * EscalaMapa,
                        float comprimento = 160f * EscalaMapa,
                        float emissivo = 0f, string chaveEmissivo = null,
                        float brilho = 0.15f,
                        Color corTransicao = default(Color))
        {
            Vector3 dir = centro.normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            float rotY = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            if (corTransicao.a <= 0f)
                corTransicao = new Color(0.42f, 0.62f, 0.38f);
            float[] fatores = { 1.16f, 1.08f, 1f };
            float[] alturas = { 0.12f, 0.14f, 0.16f };
            for (int i = 0; i < 3; i++)
            {
                Color tintDegrau = i == 2 ? tint
                    : Color.Lerp(corTransicao, tint,
                                 i == 0 ? 0.18f : 0.62f);
                tintDegrau.a = 1f;
                // Cilindro primitivo tem altura 2: escala y e metade
                // da altura desenhada (ver DiscoTextura).
                Vector3 escala = new Vector3(largura * fatores[i],
                                             alturas[i] * 0.5f,
                                             comprimento * fatores[i]);
                ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder, raizMapa,
                    i == 2 ? "Terreno" : "TerrenoTransicao",
                    centro + new Vector3(0f, alturas[i] * 0.5f - 0.10f, 0f),
                    escala, chaveTextura, 11f, tintDegrau,
                    i == 2 ? emissivo : emissivo * 0.4f, chaveEmissivo, brilho,
                    new Vector3(0f, rotY, 0f));
            }
        }

        // Rio em anel em volta do vilarejo (referencia do Edlu): as 6
        // entradas dos biomas cruzam por ponte de madeira (ver
        // CriarCaminhosECasas). Raio escolhido p/ nao molhar casa
        // nenhuma: casas de entrada ficam em r~109 e r~128-133
        // (desenho original 64 e 75-78, vezes EscalaMapa).
        void CriarRio()
        {
            ModelosQuest.AnelTextura(raizMapa, "RioMargem", Vector3.zero,
                66.6f * EscalaMapa, 72.4f * EscalaMapa, 0.015f,
                "areia_clara", 9f, new Color(0.96f, 0.90f, 0.74f));
            // Faixa molhada escura colada na agua: define a margem
            // como na referencia (sem ela a areia clara lavava no rio).
            ModelosQuest.AnelTextura(raizMapa, "RioMargemMolhada",
                Vector3.zero, 67.2f * EscalaMapa, 68.0f * EscalaMapa,
                0.035f, "areia_clara", 9f, new Color(0.52f, 0.46f, 0.34f));
            ModelosQuest.AnelTextura(raizMapa, "RioMargemMolhadaFora",
                Vector3.zero, 71.0f * EscalaMapa, 71.8f * EscalaMapa,
                0.035f, "areia_clara", 9f, new Color(0.52f, 0.46f, 0.34f));
            GameObject rio = ModelosQuest.AnelTextura(raizMapa, "Rio",
                Vector3.zero, 67.6f * EscalaMapa, 71.4f * EscalaMapa,
                0.05f, "agua", 13f, new Color(0.92f, 0.99f, 1f), 0.75f);
            RegistrarAgua(rio, 0.016f);
        }

        void CriarTerrenos()
        {
            // Base geral (grama) cobrindo o mapa gigante
            ModelosQuest.PrimitivoTextura(PrimitiveType.Cube, raizMapa, "ChaoBase",
                NoMapa(0f, -20f) + new Vector3(0f, -0.35f, 0f),
                new Vector3(560f * EscalaMapa, 0.5f, 640f * EscalaMapa),
                "grama_vila", 16f, new Color(0.88f, 0.96f, 0.86f));
            // Mar turquesa ao sul (Ilhas) e biomas bem distintos/separados.
            GameObject mar = DiscoTextura(CentroIlhas, 76f * EscalaMapa,
                                          0.06f, "agua", Color.white, 14f,
                                          0f, null, 0.8f);
            RegistrarAgua(mar, 0.010f);
            DiscoBioma(CentroVulcao, "rocha_vulcao", Color.white,
                       144f * EscalaMapa, 160f * EscalaMapa, 0.85f,
                       "lava_emissivo", 0.15f,
                       new Color(0.34f, 0.24f, 0.20f));
            DiscoBioma(CentroDeserto, "areia_deserto", Color.white,
                       144f * EscalaMapa, 160f * EscalaMapa, 0f, null,
                       0.15f, new Color(0.72f, 0.60f, 0.36f));
            DiscoBioma(CentroFloresta, "grama_floresta", Color.white,
                       144f * EscalaMapa, 160f * EscalaMapa, 0f, null,
                       0.15f, new Color(0.24f, 0.48f, 0.26f));
            DiscoBioma(CentroGelo, "neve_gelo", Color.white,
                       144f * EscalaMapa, 160f * EscalaMapa, 0f, null, 0.5f,
                       new Color(0.55f, 0.72f, 0.92f));
            // Praca de pedra no caminho do Portao + Sombras roxo rachado
            DiscoTextura(NoMapa(0f, 116f), 17f * EscalaMapa, 0.16f,
                         "pedra_caminho", new Color(0.85f, 0.80f, 0.95f), 8f);
            DiscoBioma(CentroSombras, "sombras", Color.white,
                       104f * EscalaMapa, 132f * EscalaMapa, 0.7f,
                       "sombras_emissivo", 0.15f,
                       new Color(0.30f, 0.24f, 0.52f));
            // Vila central: campo verde proprio, anel de transicao
            DiscoTextura(Vector3.zero, 68f * EscalaMapa, 0.10f, "grama_vila",
                         new Color(0.80f, 0.90f, 0.76f));
            DiscoTextura(Vector3.zero, 61f * EscalaMapa, 0.16f, "grama_vila",
                         new Color(0.97f, 1.00f, 0.94f), 9f);
            CriarRio();
            // Ilhas (areia clara + grama) sobre o mar
            for (int i = 0; i < IlhasCentros.Length; i++)
            {
                DiscoTextura(IlhasCentros[i], IlhasRaios[i], 0.22f,
                             "areia_clara", Color.white);
                DiscoTextura(IlhasCentros[i], IlhasRaios[i] * 0.80f, 0.30f,
                             "grama_vila", new Color(0.96f, 1.00f, 0.92f), 9f);
            }
            // Redemoinho ao sul das Ilhas
            for (int i = 0; i < 3; i++)
            {
                GameObject redemoinho = DiscoTextura(
                    NoMapa(34f, -248f) + new Vector3(0f, 0.02f + i * 0.02f, 0f),
                    (8f - i * 2f) * EscalaMapa, 0.08f,
                    "agua", i % 2 == 0 ? new Color(0.85f, 0.96f, 1f)
                                       : new Color(0.55f, 0.80f, 1f),
                    7f, 0.15f, null, 0.8f);
                RegistrarAgua(redemoinho, 0.03f + i * 0.012f);
            }
            // Lote 8: pocos/oasis/lagos/clareiras com pegada
            // declarada -- a borda do disco fica fora do leito da
            // estrada (topo 0,28) e fora da juncao das casas, e o
            // ponto fica registrado p/ decoracao nao nascer dentro.
            // Sem lugar valido, pula (nunca ponto sem conferencia).
            uint rng = SementeSorteio(777001);
            Vector3 p;
            // Pocos de lava no Vulcao (textura emissiva como
            // superficie: brilha de verdade, nao so cor chapada)
            for (int i = 0; i < 16; i++)
            {
                float raioPoco = 3.8f + (float)ProximoSorteio(ref rng) * 3.0f;
                if (!TentarPontoDecoracao(ref rng, CentroVulcao, 0f, 112f,
                                          84f, raioPoco, out p))
                    continue;
                DiscoTextura(p, raioPoco, 0.10f,
                             "lava_emissivo", Color.white, 6f, 1.1f,
                             "lava_emissivo", 0.4f);
            }
            for (int i = 0; i < 3; i++)
            {
                if (!TentarPontoDecoracao(ref rng, CentroDeserto, 0f, 108f,
                                          82f, 8.6f, out p))
                    continue;
                DiscoTextura(p, 8.6f, 0.18f, "areia_clara",
                             new Color(0.95f, 0.90f, 0.78f));
                GameObject oasis = DiscoTextura(p, 6.4f, 0.24f, "agua",
                    new Color(0.80f, 0.96f, 1f), 8f, 0.1f, null, 0.8f);
                RegistrarAgua(oasis, 0.008f);
            }
            for (int i = 0; i < 3; i++)
            {
                if (!TentarPontoDecoracao(ref rng, CentroGelo, 0f, 108f,
                                          82f, 7.6f, out p))
                    continue;
                GameObject lago = DiscoTextura(p, 7.6f, 0.18f, "agua",
                    new Color(0.75f, 0.90f, 1f), 9f, 0.1f, null, 0.85f);
                RegistrarAgua(lago, 0.006f);
            }
            for (int i = 0; i < 5; i++)
            {
                if (!TentarPontoDecoracao(ref rng, CentroFloresta, 0f, 108f,
                                          82f, 5.6f, out p))
                    continue;
                DiscoTextura(p, 5.6f, 0.18f, "grama_vila",
                             new Color(0.98f, 1.00f, 0.90f), 8f);
            }
        }

        // Textura + tint do caminho por regiao (u = largura, v = rumo).
        string TexturaCaminho(int regiao)
        {
            switch (regiao)
            {
                case 1: return "pedra_caminho"; // lajes de basalto
                case 3: return "madeira_ponte";
                case 5: return "pedra_caminho";
                case 6: return "pedra_caminho";
                default: return "terra_caminho";
            }
        }

        // Lote 10: tint pensado CONTRA o chao do bioma (a textura
        // nova ja vem saturada; tint < 0,85 lavava a estrada).
        // Terra sobre grama = marrom cheio; sobre areia do deserto
        // = terra mais escura p/ nao sumir na areia clara; pedra
        // sobre basalto/sombras = clara; sobre neve = cinza-azul
        // escuro. Largura/topo nao mudam (3,8 m, Y 0,28).
        Color TintCaminho(int regiao)
        {
            switch (regiao)
            {
                case 1: return new Color(1.10f, 0.98f, 0.86f);
                case 2: return new Color(0.72f, 0.62f, 0.50f);
                case 4: return new Color(1.10f, 1.04f, 0.96f);
                case 5: return new Color(0.62f, 0.70f, 0.84f);
                case 6: return new Color(1.05f, 0.95f, 1.25f);
                default: return new Color(1.00f, 0.97f, 0.92f);
            }
        }

        Color CorCasa(TipoCasa tipo)
        {
            switch (tipo)
            {
                case TipoCasa.Batalha: return new Color(0.76f, 0.17f, 0.15f);
                case TipoCasa.Evento: return new Color(0.85f, 0.66f, 0.12f);
                case TipoCasa.Bau: return new Color(0.66f, 0.42f, 0.14f);
                case TipoCasa.Neutra: return new Color(0.16f, 0.44f, 0.84f);
                case TipoCasa.EntradaVilarejo: return new Color(0.22f, 0.70f, 0.34f);
                case TipoCasa.Vilarejo: return new Color(0.80f, 0.78f, 0.70f);
                case TipoCasa.Arena: return new Color(0.84f, 0.44f, 0.10f);
                case TipoCasa.Subchefe: return new Color(0.55f, 0.10f, 0.12f);
                case TipoCasa.Portao: return new Color(0.46f, 0.24f, 0.80f);
                case TipoCasa.ChefeFinal: return new Color(0.15f, 0.10f, 0.30f);
                default: return new Color(0.72f, 0.72f, 0.70f);
            }
        }

        // Nome EXATO da imagem de interface de cada tipo de casa
        // (Resources/Interface/<nome>.png, sem extensao no Load).
        // Casa neutra e a do viajante/loja ambulante; a entrada do
        // vilarejo usa o icone de loja (mercado/ferreiro la dentro).
        public static string NomeIconeInterface(TipoCasa tipo)
        {
            switch (tipo)
            {
                case TipoCasa.Batalha: return "IconeCasaBatalha";
                case TipoCasa.Bau: return "IconeCasaBau";
                case TipoCasa.Neutra: return "IconeCasaNeutra";
                case TipoCasa.Evento: return "IconeCasaEvento";
                case TipoCasa.EntradaVilarejo: return "IconeCasaLoja";
                case TipoCasa.Vilarejo: return "IconeCasaLoja";
                case TipoCasa.Arena: return "IconeCasaArena";
                case TipoCasa.Subchefe: return "IconeCasaChefe";
                case TipoCasa.ChefeFinal: return "IconeCasaChefe";
                case TipoCasa.Portao: return "IconePortaoTrancado";
                default: return "IconeCasaNeutra";
            }
        }

        // Icone plano do kit sobre o centro da casa. Retorna false
        // sem a imagem, para o icone 3D por codigo entrar no lugar.
        bool CriarIconeCasaImagem(CasaDados casa, TipoCasa tipo, float raio)
        {
            Material mat = ModelosQuest.MaterialInterface(
                NomeIconeInterface(tipo));
            if (mat == null) return false;
            GameObject plano = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plano.name = "IconeCasa" + casa.id;
            plano.transform.SetParent(raizMapa, false);
            // Acima do centro creme (topo Y=0,84 no Lote 8): rente
            // ao disco o icone brigava/escondia (foto do Lote 7).
            plano.transform.localPosition =
                casa.Posicao + new Vector3(0f, 0.93f, 0f);
            float tamanho = raio * 1.55f;
            plano.transform.localScale =
                new Vector3(tamanho / 10f, 1f, tamanho / 10f);
            Renderer r = plano.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            Collider col = plano.GetComponent<Collider>();
            if (col != null) Destroy(col);
            return true;
        }

        string SimboloCasa(TipoCasa tipo)
        {
            switch (tipo)
            {
                case TipoCasa.Batalha: return "X";
                case TipoCasa.Evento: return "?";
                case TipoCasa.Bau: return "$";
                case TipoCasa.Neutra: return "L";
                case TipoCasa.EntradaVilarejo: return "V";
                case TipoCasa.Vilarejo: return "V";
                case TipoCasa.Arena: return "A";
                case TipoCasa.Subchefe: return "C";
                case TipoCasa.Portao: return "P";
                case TipoCasa.ChefeFinal: return "C";
                default: return "";
            }
        }

        // Segmento cruza o anel do rio vindo de dentro? (raios do
        // desenho original vezes EscalaMapa, como em CriarRio)
        bool CruzaRio(Vector3 a, Vector3 b)
        {
            float ra = new Vector2(a.x, a.z).magnitude;
            float rb = new Vector2(b.x, b.z).magnitude;
            return Mathf.Min(ra, rb) < 67f * EscalaMapa &&
                   Mathf.Max(ra, rb) > 72f * EscalaMapa;
        }

        // Ponto sobre a agua do mar das Ilhas (fora dos discos de areia)?
        bool SobreAguaIlhas(Vector3 p)
        {
            if (Vector3.Distance(p, CentroIlhas) > 76f * EscalaMapa)
                return false;
            for (int i = 0; i < IlhasCentros.Length; i++)
                if (Vector3.Distance(p, IlhasCentros[i]) < IlhasRaios[i] * 0.92f)
                    return false;
            return true;
        }

        // Ponte de madeira: tabuas elevadas, estacas na agua e, nas
        // pontes do rio (so 6), corrimao dos dois lados. Teto de
        // objetos pensado p/ Xbox: ilhas ganham so estacas.
        void CriarPonte(Vector3 a, Vector3 b, float comprimento, float angulo,
                        bool comCorrimao)
        {
            Vector3 meio = (a + b) * 0.5f;
            ModelosQuest.PrimitivoTexturaUV(PrimitiveType.Cube, raizMapa, "Ponte",
                meio + new Vector3(0f, 0.18f, 0f),
                new Vector3(3.6f, 0.20f, comprimento), "madeira_ponte",
                new Vector2(1f, comprimento / 6f), Color.white, 0f, null, 0.2f,
                new Vector3(0f, angulo, 0f), false);
            Vector3 rumo = (b - a).normalized;
            Vector3 lado = new Vector3(rumo.z, 0f, -rumo.x);
            int pares = comCorrimao ? 4 : 2;
            for (int i = 0; i < pares; i++)
            {
                float t = (i + 0.5f) / pares;
                Vector3 baseEstaca = Vector3.Lerp(a, b, t);
                if (!comCorrimao && !SobreAguaIlhas(baseEstaca)) continue;
                for (int s = -1; s <= 1; s += 2)
                {
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                        "PonteEstaca",
                        baseEstaca + lado * (1.32f * s) + new Vector3(0f, 0.0f, 0f),
                        new Vector3(0.28f, 1.5f, 0.28f),
                        new Color(0.40f, 0.29f, 0.18f));
                }
            }
            if (!comCorrimao) return;
            for (int s = -1; s <= 1; s += 2)
            {
                ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "PonteCorrimao",
                    meio + lado * (1.32f * s) + new Vector3(0f, 0.82f, 0f),
                    new Vector3(0.16f, 0.16f, comprimento),
                    new Color(0.48f, 0.35f, 0.21f), 0f, new Vector3(0f, angulo, 0f));
                for (int i = 0; i <= 3; i++)
                {
                    Vector3 poste = Vector3.Lerp(a, b, i / 3f) +
                                    lado * (1.32f * s);
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                        "PontePoste", poste + new Vector3(0f, 0.55f, 0f),
                        new Vector3(0.20f, 0.85f, 0.20f),
                        new Color(0.44f, 0.32f, 0.20f));
                }
            }
        }

        void CriarCaminhosECasas()
        {
            int trechosEstrada = 0;
            int trechosPonte = 0;
            foreach (CasaDados casa in Casas)
            {
                foreach (int vizinho in casa.vizinhos)
                {
                    if (vizinho <= casa.id) continue;
                    Vector3 a = casa.Posicao;
                    Vector3 b = Casa(vizinho).Posicao;
                    Vector3 meio = (a + b) * 0.5f;
                    float comprimento = Vector3.Distance(a, b);
                    float angulo = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
                    bool ponteIlhas = casa.regiao == 3 || Casa(vizinho).regiao == 3;
                    bool ponteRio = CruzaRio(a, b);
                    if (ponteIlhas || ponteRio)
                    {
                        CriarPonte(a, b, comprimento, angulo, ponteRio);
                        trechosPonte++;
                        continue;
                    }
                    int regiao = casa.regiao;
                    // Lote 7: estrada de terra/pedra ESTREITA (3,1 m,
                    // era 4,8 m sobre caixa de borda de 5,7 m -- as
                    // duas caixas retas se cruzando nas bifurcacoes
                    // eram o "tabuado" da foto). Sem caixa de borda
                    // nem acostamento: a borda suave vem da propria
                    // textura (laterais escurecidas em TexturasQuest)
                    // e as pontas somem sob o disco de juncao de cada
                    // casa, entao bifurcacao vira praca redonda.
                    // Estrada a prova de sumir: 3,8 m de largura (le
                    // na TV sem voltar a tabua de 4,8+5,7 do lote 6) e
                    // topo em Y=0,28, acima de qualquer disco de terreno
                    // (vila interna 0,10 ja corrigida, bioma 0,06,
                    // praca 0,10, grama das ilhas 0,24) e sem z-fight.
                    float trecho = Mathf.Max(2f, comprimento - 2.4f);
                    ModelosQuest.PrimitivoTexturaUV(PrimitiveType.Cube, raizMapa,
                        "Caminho", meio + new Vector3(0f, 0.18f, 0f),
                        new Vector3(3.8f, 0.20f, trecho),
                        TexturaCaminho(regiao),
                        new Vector2(1f, trecho / 3.4f), TintCaminho(regiao),
                        0f, null, 0.04f, new Vector3(0f, angulo, 0f), false);
                    trechosEstrada++;
                }
            }
            // Prova no Console de que as estradas foram criadas (se
            // sumirem de novo, a foto do Console diz quantas nasceram).
            Debug.Log("[Quest for Her] Estradas: " + trechosEstrada +
                      " trechos, " + trechosPonte +
                      " pontes, largura 3.8, topo Y 0.28");
            foreach (CasaDados casa in Casas)
            {
                TipoCasa tipo = casa.TipoEnum;
                bool especial = tipo == TipoCasa.Arena || tipo == TipoCasa.Subchefe ||
                                tipo == TipoCasa.Portao || tipo == TipoCasa.ChefeFinal ||
                                tipo == TipoCasa.Vilarejo;
                float raio = especial ? 2.55f : 1.95f;
                // Lote 8: casa com relevo LEGIVEL de longe. O aro
                // dourado do Lote 7 nascia escondido dentro da base
                // (topo 0,64 contra 0,66 da base, diametro menor) e
                // o centro creme era minusculo. Agora cada degrau
                // aparece, com a conta certa do cilindro primitivo
                // (altura 2: escala y = altura/2, topo = centro +
                // escala y): juncao topo 0,26 (sob a estrada 0,28,
                // cobre as pontas na bifurcacao), base de bronze
                // topo 0,44, aro dourado topo 0,58, topo colorido
                // do tipo topo 0,76 e centro creme largo topo 0,84
                // de fundo p/ o icone (Y=0,93). Nenhuma peca plana
                // projeta sombra (Xbox).
                string texJuncao = TexturaCaminho(casa.regiao);
                if (texJuncao == "madeira_ponte") texJuncao = "terra_caminho";
                Color tintJuncao = TintCaminho(casa.regiao) * 0.94f;
                tintJuncao.a = 1f;
                ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder, raizMapa,
                    "CasaJuncao" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.14f, 0f),
                    new Vector3((raio + 0.85f) * 2f, 0.12f,
                                (raio + 0.85f) * 2f),
                    texJuncao, 5f, tintJuncao, 0f, null, 0.04f,
                    Vector3.zero, false);
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                    "CasaBase" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.27f, 0f),
                    new Vector3(raio * 2.10f, 0.17f, raio * 2.10f),
                    new Color(0.46f, 0.31f, 0.16f), 0.08f,
                    Vector3.zero, false);
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                    "CasaAro" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.50f, 0f),
                    new Vector3(raio * 1.96f, 0.08f, raio * 1.96f),
                    new Color(0.85f, 0.62f, 0.22f), 0.30f, Vector3.zero,
                    false);
                GameObject disco = ModelosQuest.Primitivo(PrimitiveType.Cylinder,
                    raizMapa, "Casa" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.66f, 0f),
                    new Vector3(raio * 1.78f, 0.10f, raio * 1.78f), CorCasa(tipo),
                    especial ? 0.22f : 0.10f, Vector3.zero, false);
                Renderer discoRenderer = disco.GetComponent<Renderer>();
                if (discoRenderer != null)
                {
                    discosCasa.Add(discoRenderer);
                    regioesDiscoCasa.Add(casa.regiao);
                    tiposDiscoCasa.Add(tipo);
                }
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "CasaCentro" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.79f, 0f),
                    new Vector3(raio * 0.92f, 0.05f, raio * 0.92f),
                    new Color(0.88f, 0.78f, 0.58f), 0f, Vector3.zero, false);
                // Icone do tipo: imagem do kit de interface se existir
                // (Resources/Interface/IconeCasa*.png), senao o icone
                // 3D por codigo abaixo.
                bool temIconeImagem = CriarIconeCasaImagem(casa, tipo, raio);
                if (temIconeImagem)
                {
                    // icone plano ja desenhado; sem duplicar com o 3D
                }
                else if (tipo == TipoCasa.Bau)
                {
                    ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "BauCasa",
                        casa.Posicao + new Vector3(0f, 1.24f, 0f),
                        new Vector3(1.25f, 0.80f, 0.90f), new Color(0.55f, 0.36f, 0.18f));
                    ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "BauTampa",
                        casa.Posicao + new Vector3(0f, 1.78f, 0f),
                        new Vector3(1.35f, 0.28f, 1.00f), new Color(0.92f, 0.72f, 0.25f), 0.35f);
                }
                else if (tipo == TipoCasa.Evento)
                {
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "EventoPoste",
                        casa.Posicao + new Vector3(0f, 1.19f, 0f),
                        new Vector3(0.14f, 0.35f, 0.14f), new Color(0.45f, 0.32f, 0.20f));
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "EventoEstrela",
                        casa.Posicao + new Vector3(0f, 1.85f, 0f),
                        new Vector3(0.85f, 0.85f, 0.85f), new Color(1f, 0.85f, 0.25f), 0.9f);
                }
                else if (tipo == TipoCasa.Neutra)
                {
                    // Cilindro tem altura 2: escala y 1,1 = poste de
                    // 2,2 m assentado no centro (0,84 ate 3,04).
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "LojaPoste",
                        casa.Posicao + new Vector3(0f, 1.94f, 0f),
                        new Vector3(0.14f, 1.10f, 0.14f), new Color(0.45f, 0.32f, 0.20f));
                    ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "LojaBandeira",
                        casa.Posicao + new Vector3(0.55f, 2.65f, 0f),
                        new Vector3(1.1f, 0.62f, 0.08f), new Color(0.25f, 0.55f, 0.95f), 0.3f);
                }
                else if (tipo == TipoCasa.Batalha)
                {
                    // Espadas cruzadas simples sobre a casa vermelha
                    ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "EspadaCasaA",
                        casa.Posicao + new Vector3(0f, 0.95f, 0f),
                        new Vector3(0.14f, 0.10f, 1.55f),
                        new Color(0.88f, 0.92f, 0.98f), 0.35f,
                        new Vector3(0f, 38f, 0f));
                    ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "EspadaCasaB",
                        casa.Posicao + new Vector3(0f, 0.95f, 0f),
                        new Vector3(0.14f, 0.10f, 1.55f),
                        new Color(0.88f, 0.92f, 0.98f), 0.35f,
                        new Vector3(0f, -38f, 0f));
                }
                else if (tipo == TipoCasa.Arena || tipo == TipoCasa.Subchefe ||
                         tipo == TipoCasa.ChefeFinal)
                {
                    // Coroa/marco dourado nas casas de desafio
                    ModelosQuest.Cone(raizMapa, "MarcoDesafio",
                        casa.Posicao + new Vector3(0f, 0.84f, 0f),
                        0.85f, 1.35f, new Color(0.98f, 0.78f, 0.28f), 10, 0.65f);
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "MarcoGema",
                        casa.Posicao + new Vector3(0f, 2.35f, 0f),
                        new Vector3(0.42f, 0.42f, 0.42f),
                        CorCasa(tipo), 0.8f);
                }
                if (!string.IsNullOrEmpty(casa.rotulo) &&
                    tipo != TipoCasa.Vilarejo &&
                    (especial || tipo == TipoCasa.EntradaVilarejo))
                    CriarPlaquinha(casa.rotulo, casa.Posicao, raio);
            }
        }

        // Portoes fisicos na entrada de cada regiao (Lote 6): o grafo
        // so tem UMA travessia vilarejo->regiao por regiao, entao o
        // portao no meio dessa estrada fecha a regiao de verdade
        // (junto com a regra de movimento, que nem oferece a casa).
        // O do Vulcao nasce aberto (sem grade): marca a regiao 1.
        void CriarPortoesRegiao()
        {
            foreach (CasaDados casa in Casas)
            {
                if (casa.regiao != 0) continue;
                foreach (int vizinho in casa.vizinhos)
                {
                    CasaDados destino = Casa(vizinho);
                    if (destino.regiao < 1 || destino.regiao > 5) continue;
                    CriarPortaoRegiao(destino.regiao, casa.Posicao,
                                      destino.Posicao);
                }
            }
        }

        void CriarPortaoRegiao(int regiao, Vector3 ladoVilarejo,
                               Vector3 ladoRegiao)
        {
            // Lote 11: logo apos a ponte (raio ~74), nao no rio.
            Vector3 meio = Vector3.Lerp(ladoVilarejo, ladoRegiao, 0.82f);
            Vector3 rumo = ladoRegiao - ladoVilarejo;
            rumo.y = 0f;
            if (rumo.sqrMagnitude < 0.01f) rumo = Vector3.forward;
            rumo.Normalize();
            float rotY = Mathf.Atan2(rumo.x, rumo.z) * Mathf.Rad2Deg;
            posicoesPortaoRegiao[regiao] = meio;

            var grupo = new GameObject("PortaoRegiao" + regiao);
            grupo.transform.SetParent(raizMapa, false);
            grupo.transform.localPosition = meio;
            grupo.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Transform t = grupo.transform;
            Color corRegiao = Catalogo.CoresRegiao[regiao];
            Color corChave = Catalogo.CoresChave[Mathf.Clamp(regiao - 2, 0, 4)];

            // FBX do Edlu se existir (Decoracoes/Portao_Regiao.fbx);
            // senao o portao bonito por codigo. A grade + cadeado por
            // codigo ficam nos dois casos: e ela que abre/fecha.
            GameObject modelo = ModelosQuest.TentarModelo(
                "Modelos3D/Decoracoes/Portao_Regiao", 9.5f, "Portao_Regiao");
            if (modelo != null)
            {
                modelo.transform.SetParent(t, false);
                modelo.transform.localPosition = new Vector3(0f, 0f, 0.8f);
            }
            else
            {
                Color pedra = Color.Lerp(new Color(0.62f, 0.58f, 0.55f),
                                         corRegiao, 0.25f);
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    ModelosQuest.Torre(t, new Vector3(4.4f * lado, 0f, 0f),
                        pedra, corRegiao, 8.6f, 1.55f);
                    // Tocha acesa na cor da regiao
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "TochaPortao",
                        new Vector3(3.4f * lado, 5.6f, -0.9f),
                        new Vector3(0.62f, 0.62f, 0.62f), corRegiao, 1.1f);
                    // Bandeira da regiao pendurada na torre
                    ModelosQuest.Primitivo(PrimitiveType.Cube, t, "BandeiraPortao",
                        new Vector3(4.4f * lado, 6.4f, -1.05f),
                        new Vector3(1.15f, 2.3f, 0.10f), corRegiao, 0.25f);
                }
                // Arco de pedra + viga de madeira + brasao da regiao
                ModelosQuest.Primitivo(PrimitiveType.Cube, t, "ArcoPortaoRegiao",
                    new Vector3(0f, 7.9f, 0f), new Vector3(10.6f, 1.5f, 1.7f),
                    pedra);
                ModelosQuest.Primitivo(PrimitiveType.Cube, t, "VigaPortaoRegiao",
                    new Vector3(0f, 6.95f, 0f), new Vector3(9.2f, 0.55f, 1.2f),
                    new Color(0.48f, 0.34f, 0.20f));
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "BrasaoPortao",
                    new Vector3(0f, 7.9f, -0.95f),
                    new Vector3(1.7f, 0.22f, 1.7f), corRegiao, 0.55f)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "GemaPortao",
                    new Vector3(0f, 7.9f, -1.15f),
                    new Vector3(0.55f, 0.55f, 0.55f), corChave, 1.0f);
            }

            if (regiao >= 2)
            {
                // Grade de ferro que afunda ao abrir, com cadeado na
                // cor da chave que falta (a da regiao anterior).
                var grade = new GameObject("GradePortao" + regiao);
                grade.transform.SetParent(t, false);
                grade.transform.localPosition = Vector3.zero;
                Transform g = grade.transform;
                Color ferro = new Color(0.26f, 0.26f, 0.32f);
                for (int i = -3; i <= 3; i++)
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder, g,
                        "BarraGrade", new Vector3(i * 1.05f, 3.1f, -0.35f),
                        new Vector3(0.20f, 6.2f, 0.20f), ferro, 0.15f);
                for (int i = 0; i < 3; i++)
                    ModelosQuest.Primitivo(PrimitiveType.Cube, g,
                        "TravessaGrade",
                        new Vector3(0f, 1.1f + i * 2.2f, -0.35f),
                        new Vector3(7.4f, 0.34f, 0.22f), ferro, 0.15f);
                // Cadeado: imagem do kit se existir, senao por codigo
                Material matCadeado = ModelosQuest.MaterialInterface(
                    "IconePortaoTrancado");
                if (matCadeado != null)
                {
                    GameObject plano = GameObject.CreatePrimitive(
                        PrimitiveType.Quad);
                    plano.name = "CadeadoPortao";
                    plano.transform.SetParent(g, false);
                    plano.transform.localPosition =
                        new Vector3(0f, 3.4f, -0.75f);
                    plano.transform.localScale =
                        new Vector3(2.6f, 2.6f, 1f);
                    Renderer r = plano.GetComponent<Renderer>();
                    if (r != null)
                    {
                        r.sharedMaterial = matCadeado;
                        r.shadowCastingMode =
                            UnityEngine.Rendering.ShadowCastingMode.Off;
                        r.receiveShadows = false;
                    }
                    Collider col = plano.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                }
                else
                {
                    ModelosQuest.Primitivo(PrimitiveType.Cube, g,
                        "CadeadoCorpo", new Vector3(0f, 3.15f, -0.72f),
                        new Vector3(1.45f, 1.25f, 0.45f),
                        new Color(0.92f, 0.70f, 0.26f), 0.45f);
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder, g,
                        "CadeadoArco", new Vector3(0f, 4.05f, -0.72f),
                        new Vector3(1.05f, 0.28f, 1.05f),
                        new Color(0.55f, 0.58f, 0.64f), 0.30f)
                        .transform.localRotation =
                            Quaternion.Euler(90f, 0f, 0f);
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, g,
                        "CadeadoGema", new Vector3(0f, 3.15f, -1.02f),
                        new Vector3(0.52f, 0.52f, 0.52f), corChave, 1.1f);
                }
                gradesPortaoRegiao[regiao] = g;
                alvoGradePortao[regiao] = 0f;
            }

            // Placa com a ordem e o nome da regiao, virada p/ o
            // vilarejo: tabua de madeira no arco, texto pequeno
            // (Lote 7: nada de nome gigante flutuando no mundo).
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "PlacaPortaoRegiao",
                new Vector3(0f, 9.35f, -1.05f), new Vector3(7.6f, 1.35f, 0.30f),
                new Color(0.58f, 0.40f, 0.22f));
            string placa = regiao + " · " +
                Catalogo.NomesRegiao[regiao].ToUpper();
            CriarRotulo(placa, new Vector3(0f, 9.38f, -1.30f), 0.075f,
                        new Color(1f, 0.93f, 0.75f), t);
        }

        // Plaquinha de madeira baixa ao lado da casa especial
        // (entrada de regiao, arena, chefe, portao): poste + tabua
        // + texto pequeno, sem cobrir a tela nem o caminho. Fica a
        // sudeste da casa, fora do leito da estrada.
        void CriarPlaquinha(string texto, Vector3 posCasa, float raioCasa)
        {
            // Lado com mais folga da estrada entre 8 rumos (antes
            // era sudeste fixo e a tabua podia cair no leito).
            Vector3 pos = posCasa + new Vector3(raioCasa + 1.9f, 0f, -1.6f);
            float melhorFolga = -1f;
            for (int i = 0; i < 8; i++)
            {
                float rad = i * Mathf.PI * 0.25f + 0.39f;
                Vector3 candidata = posCasa + new Vector3(
                    Mathf.Cos(rad) * (raioCasa + 2.6f), 0f,
                    Mathf.Sin(rad) * (raioCasa + 2.6f));
                float folga = DistanciaDosCaminhos(candidata);
                if (folga > melhorFolga)
                {
                    melhorFolga = folga;
                    pos = candidata;
                }
            }
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                "PlaquinhaPoste", pos + new Vector3(0f, 0.85f, 0f),
                new Vector3(0.22f, 1.7f, 0.22f),
                new Color(0.48f, 0.34f, 0.20f));
            float largura = Mathf.Clamp(1.6f + texto.Length * 0.34f,
                                        3.2f, 7.2f);
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa,
                "PlaquinhaTabua", pos + new Vector3(0f, 1.85f, 0f),
                new Vector3(largura, 0.95f, 0.22f),
                new Color(0.58f, 0.40f, 0.22f));
            CriarRotulo(texto, pos + new Vector3(0f, 1.88f, -0.20f),
                        0.052f, new Color(1f, 0.95f, 0.80f));
        }

        void CriarRotulo(string texto, Vector3 pos, float tamanho, Color cor,
                         Transform pai = null)
        {
            if (string.IsNullOrEmpty(texto)) return;
            var go = new GameObject("Rotulo_" + texto);
            go.transform.SetParent(pai != null ? pai : raizMapa, false);
            go.transform.localPosition = pos;
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = texto;
            tm.fontSize = 64;
            tm.characterSize = tamanho;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = cor;
            rotulos.Add(tm);
        }

        void CriarVilarejo()
        {
            Color[] telhados =
            {
                new Color(0.85f, 0.28f, 0.20f), new Color(0.35f, 0.50f, 0.85f),
                new Color(0.88f, 0.60f, 0.22f), new Color(0.42f, 0.68f, 0.35f)
            };
            // Casa grande do heroi atras do ponto inicial + placa do
            // vilarejo (plaquinha de madeira, nao nome flutuante).
            // Posicoes na escala nova: casas da vila vao ate r~88 e
            // o rio fica em r~115-121.
            if (!TentarMarco("Marco_CasaHeroi", 10f, new Vector3(0f, 0f, 20f), 180f))
                ModelosQuest.Casa(raizMapa, new Vector3(0f, 0f, 20f), 180f,
                    new Color(0.97f, 0.90f, 0.76f), new Color(0.85f, 0.28f, 0.20f), 2.5f);
            // Sem plaquinha "Vilarejo Inicial" no mundo: na foto ela
            // aparecia minuscula sob o painel do HUD, duplicando o
            // nome que ja esta no topo da tela.

            // Casinhas de telhado colorido em volta, fora das
            // estradas e das casas (anel entre a vila e o rio,
            // posicao testada contra caminho/casa, deterministico).
            var rngVila = new System.Random(13579);
            int casinhas = 0;
            for (int tentativa = 0; tentativa < 90 && casinhas < 12; tentativa++)
            {
                float rad = (float)rngVila.NextDouble() * Mathf.PI * 2f;
                float raioAnel = 96f + (float)rngVila.NextDouble() * 10f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * raioAnel, 0f,
                                          Mathf.Sin(rad) * raioAnel);
                if (!LongeDosCaminhos(pos, 8f) || !LongeDasCasas(pos, 9f))
                    continue;
                float rotY = Mathf.Atan2(-pos.x, -pos.z) * Mathf.Rad2Deg;
                ModelosQuest.Casa(raizMapa, pos, rotY,
                    new Color(0.96f, 0.90f, 0.76f),
                    telhados[casinhas % telhados.Length],
                    1.55f + (float)rngVila.NextDouble() * 0.45f);
                casinhas++;
            }
            // Fonte deslocada do centro (o heroi nasce no centro)
            Vector3 fonte = new Vector3(22f, 0f, 22f);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "FonteBase",
                fonte + new Vector3(0f, 0.45f, 0f), new Vector3(4.8f, 0.9f, 4.8f),
                new Color(0.78f, 0.80f, 0.84f));
            RegistrarAgua(ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder,
                raizMapa, "FonteAgua", fonte + new Vector3(0f, 0.95f, 0f),
                new Vector3(4.2f, 0.12f, 4.2f), "agua", 3.5f,
                new Color(0.85f, 0.96f, 1f), 0.2f, null, 0.8f), 0.02f);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "FontePilar",
                fonte + new Vector3(0f, 1.5f, 0f), new Vector3(0.45f, 1.9f, 0.45f),
                new Color(0.78f, 0.80f, 0.84f));
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "FonteTopo",
                fonte + new Vector3(0f, 2.7f, 0f), new Vector3(0.75f, 0.75f, 0.75f),
                new Color(0.55f, 0.87f, 1f), 0.6f);
            // Barracas de mercado no anel, longe da estrada
            int barracas = 0;
            for (int tentativa = 0; tentativa < 60 && barracas < 5; tentativa++)
            {
                float rad = (float)rngVila.NextDouble() * Mathf.PI * 2f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 100f, 0f,
                                          Mathf.Sin(rad) * 100f);
                if (!LongeDosCaminhos(pos, 7f) || !LongeDasCasas(pos, 8f))
                    continue;
                ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "Barraca",
                    pos + new Vector3(0f, 0.95f, 0f), new Vector3(3.6f, 1.9f, 2.4f),
                    new Color(0.72f, 0.54f, 0.35f));
                ModelosQuest.Cone(raizMapa, "Toldo", pos + new Vector3(0f, 1.9f, 0f),
                    2.8f, 1.5f, telhados[barracas % telhados.Length], 4);
                barracas++;
            }
            // Lampioes ao redor da praca central, fora das estradas
            int lampioes = 0;
            for (int tentativa = 0; tentativa < 60 && lampioes < 8; tentativa++)
            {
                float rad = (float)rngVila.NextDouble() * Mathf.PI * 2f;
                float raioLamp = 27f + (float)rngVila.NextDouble() * 14f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * raioLamp, 0f,
                                          Mathf.Sin(rad) * raioLamp);
                if (!LongeDosCaminhos(pos, 4.5f) || !LongeDasCasas(pos, 5f))
                    continue;
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "LampiaoPoste",
                    pos + new Vector3(0f, 1.6f, 0f), new Vector3(0.18f, 3.2f, 0.18f),
                    new Color(0.30f, 0.28f, 0.32f));
                ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "Lampiao",
                    pos + new Vector3(0f, 3.4f, 0f), new Vector3(0.62f, 0.62f, 0.62f),
                    new Color(1f, 0.88f, 0.55f), 1.0f);
                lampioes++;
            }
            // Cercas de madeira nos quintais do anel (preenche o
            // vazio novo sem bloquear caminho: longe da estrada)
            int cercas = 0;
            for (int tentativa = 0; tentativa < 80 && cercas < 12; tentativa++)
            {
                float rad = (float)rngVila.NextDouble() * Mathf.PI * 2f;
                float raioCerca = 78f + (float)rngVila.NextDouble() * 26f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * raioCerca, 0f,
                                          Mathf.Sin(rad) * raioCerca);
                if (!LongeDosCaminhos(pos, 6f) || !LongeDasCasas(pos, 7f))
                    continue;
                CriarCerca(pos, (float)rngVila.NextDouble() * 360f);
                cercas++;
            }
            // Modelo trocavel opcional do vilarejo (centro decorativo)
            GameObject modelo = ModelosQuest.TentarModelo(
                "Modelos3D/Vilarejo/Vilarejo_Centro", 8f, "Vilarejo_Centro");
            if (modelo != null)
            {
                modelo.transform.SetParent(raizMapa, false);
                modelo.transform.localPosition = new Vector3(-88f, 0f, 38f);
            }
        }

        // Cerca curta: 3 postes + 2 travessas (5 primitivos).
        void CriarCerca(Vector3 pos, float rotY)
        {
            var raiz = new GameObject("Cerca");
            raiz.transform.SetParent(raizMapa, false);
            raiz.transform.localPosition = pos;
            raiz.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Transform t = raiz.transform;
            Color madeira = new Color(0.52f, 0.38f, 0.22f);
            for (int i = -1; i <= 1; i++)
                ModelosQuest.Primitivo(PrimitiveType.Cube, t, "CercaPoste",
                    new Vector3(i * 1.9f, 0.62f, 0f),
                    new Vector3(0.20f, 1.25f, 0.20f), madeira);
            for (int i = 0; i < 2; i++)
                ModelosQuest.Primitivo(PrimitiveType.Cube, t, "CercaTravessa",
                    new Vector3(0f, 0.45f + i * 0.45f, 0f),
                    new Vector3(4.1f, 0.16f, 0.12f), madeira);
        }

        bool LongeDasCasas(Vector3 p, float distancia)
        {
            foreach (CasaDados casa in Casas)
            {
                float dx = casa.x - p.x;
                float dz = casa.z - p.z;
                if (dx * dx + dz * dz < distancia * distancia) return false;
            }
            return true;
        }

        CasaDados AcharCasa(TipoCasa tipo, int regiao)
        {
            foreach (CasaDados c in Casas)
                if (c.TipoEnum == tipo && c.regiao == regiao) return c;
            return null;
        }

        // Posicao do marco (castelo etc.) atras da casa, longe do vilarejo.
        Vector3 AtrasDaCasa(CasaDados casa, float distancia, out float rotY)
        {
            Vector3 dir = casa.Posicao.normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            rotY = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
            return casa.Posicao + dir * distancia;
        }

        void CriarPontosDeInteresse()
        {
            float rotY;
            CasaDados chefe;

            // Marcos dos chefes: FBX de Decoracoes/ se existir, senao
            // o provisiorio por codigo (Lote 5).
            chefe = AcharCasa(TipoCasa.Subchefe, 1);
            if (chefe != null)
            {
                Vector3 pos = AtrasDaCasa(chefe, 21f, out rotY);
                if (!TentarMarco("Marco_CasteloLava", 16f, pos, rotY))
                    ModelosQuest.Castelo(raizMapa, pos, rotY,
                        new Color(0.32f, 0.25f, 0.25f), new Color(0.88f, 0.30f, 0.12f), 1.65f);
            }
            chefe = AcharCasa(TipoCasa.Subchefe, 2);
            if (chefe != null)
            {
                Vector3 pos = AtrasDaCasa(chefe, 22f, out rotY);
                if (!TentarMarco("Marco_TemploEsfinge", 14f, pos, rotY))
                    CriarTemploEsfinge(pos, rotY);
            }
            chefe = AcharCasa(TipoCasa.Subchefe, 3);
            if (chefe != null)
            {
                Vector3 pos = AtrasDaCasa(chefe, 21f, out rotY);
                if (!TentarMarco("Marco_FarolFortaleza", 17f, pos, rotY))
                    ModelosQuest.Castelo(raizMapa, pos, rotY,
                        new Color(0.58f, 0.62f, 0.66f), new Color(0.18f, 0.42f, 0.75f), 1.6f);
            }
            chefe = AcharCasa(TipoCasa.Subchefe, 4);
            if (chefe != null)
            {
                Vector3 pos = AtrasDaCasa(chefe, 20f, out rotY);
                if (!TentarMarco("Marco_ArvoreSagrada", 18f, pos, rotY))
                {
                    ModelosQuest.Arvore(raizMapa, pos, 5.8f, new Color(0.22f, 0.68f, 0.30f), false);
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "OrbeArvore",
                        pos + new Vector3(0f, 11f, 0f), new Vector3(1.7f, 1.7f, 1.7f),
                        new Color(0.55f, 1f, 0.60f), 1.0f);
                }
            }
            chefe = AcharCasa(TipoCasa.Subchefe, 5);
            if (chefe != null)
            {
                Vector3 pos = AtrasDaCasa(chefe, 21f, out rotY);
                if (!TentarMarco("Marco_PalacioGelo", 17f, pos, rotY))
                {
                    ModelosQuest.Castelo(raizMapa, pos, rotY,
                        new Color(0.90f, 0.95f, 1f), new Color(0.42f, 0.70f, 0.98f), 1.7f);
                    ModelosQuest.Cone(raizMapa, "EspiraoGelo", pos + new Vector3(0f, 13f, 0f),
                        2.4f, 10f, new Color(0.75f, 0.92f, 1f), 8, 0.45f);
                }
            }

            // Arenas: marco proprio por bioma
            CriarArenaColiseu(AcharCasa(TipoCasa.Arena, 1));
            CriarRuinas(AcharCasa(TipoCasa.Arena, 2), new Color(0.85f, 0.72f, 0.48f));
            CriarFarol(AcharCasa(TipoCasa.Arena, 3));
            CriarRuinas(AcharCasa(TipoCasa.Arena, 4), new Color(0.62f, 0.66f, 0.60f));
            CriarAnfiteatroGelo(AcharCasa(TipoCasa.Arena, 5));

            CriarPortao();
            // Fortaleza final atras do trono
            CasaDados final = AcharCasa(TipoCasa.ChefeFinal, 6);
            if (final != null)
            {
                ModelosQuest.Castelo(raizMapa, final.Posicao + new Vector3(0f, 0f, 27f), 180f,
                    new Color(0.17f, 0.13f, 0.30f), new Color(0.48f, 0.20f, 0.78f), 2.6f);
                ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "OlhoFortaleza",
                    final.Posicao + new Vector3(0f, 20f, 18f), new Vector3(2.4f, 2.4f, 2.4f),
                    new Color(0.75f, 0.35f, 1f), 1.1f);
            }
            CriarMontanhas();
        }

        void CriarTemploEsfinge(Vector3 pos, float rotY)
        {
            var raiz = new GameObject("TemploEsfinge");
            raiz.transform.SetParent(raizMapa, false);
            raiz.transform.localPosition = pos;
            raiz.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Transform t = raiz.transform;
            Color pedra = new Color(0.88f, 0.74f, 0.50f);
            ModelosQuest.Cone(t, "PiramideTemplo", new Vector3(0f, 0f, -4f), 10.5f, 11f, pedra, 4)
                .transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            for (int i = -2; i <= 2; i++)
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "Coluna",
                    new Vector3(i * 2.2f, 2.2f, 3.5f), new Vector3(0.8f, 4.4f, 0.8f), pedra);
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "Frontao", new Vector3(0f, 4.8f, 3.5f),
                new Vector3(11.5f, 0.9f, 1.6f), pedra);
            // Esfinge simples na frente
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "EsfingeCorpo", new Vector3(0f, 1.1f, 7f),
                new Vector3(2.2f, 2.2f, 5.5f), pedra);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "EsfingeCabeca", new Vector3(0f, 3.1f, 9.2f),
                new Vector3(1.7f, 1.9f, 1.7f), pedra);
            ModelosQuest.Cone(t, "EsfingeCocar", new Vector3(0f, 3.9f, 9.0f), 1.25f, 1.6f,
                new Color(0.25f, 0.45f, 0.85f), 4);
        }

        void CriarArenaColiseu(CasaDados arena)
        {
            if (arena == null) return;
            float rotArena;
            Vector3 centro = AtrasDaCasa(arena, 17f, out rotArena);
            for (int i = 0; i < 14; i++)
            {
                float rad = i * Mathf.PI * 2f / 14f;
                Vector3 pos = centro + new Vector3(Mathf.Cos(rad) * 9.5f, 0f, Mathf.Sin(rad) * 9.5f);
                ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "ColiseuParede",
                    pos + new Vector3(0f, 2.2f, 0f), new Vector3(3.4f, 4.4f, 1.0f),
                    new Color(0.72f, 0.58f, 0.44f), 0f,
                    new Vector3(0f, -rad * Mathf.Rad2Deg + 90f, 0f));
            }
        }

        void CriarRuinas(CasaDados arena, Color pedra)
        {
            if (arena == null) return;
            float rotArena;
            Vector3 centro = AtrasDaCasa(arena, 17f, out rotArena);
            var rng = new System.Random(arena.id * 31 + 7);
            for (int i = 0; i < 7; i++)
            {
                float rad = i * Mathf.PI * 2f / 7f;
                Vector3 pos = centro + new Vector3(Mathf.Cos(rad) * 9.2f, 0f, Mathf.Sin(rad) * 9.2f);
                float altura = 2.4f + (float)rng.NextDouble() * 3.8f;
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "ColunaRuina",
                    pos + new Vector3(0f, altura * 0.5f, 0f), new Vector3(0.9f, altura, 0.9f), pedra);
            }
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "ArcoRuina",
                centro + new Vector3(0f, 6.6f, -7.5f), new Vector3(9.5f, 1.1f, 1.4f), pedra);
        }

        void CriarFarol(CasaDados arena)
        {
            if (arena == null) return;
            Vector3 pos = arena.Posicao + new Vector3(-10f, 0f, -6f);
            for (int i = 0; i < 4; i++)
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "FarolFaixa",
                    pos + new Vector3(0f, 1.6f + i * 3.2f, 0f),
                    new Vector3(3.5f - i * 0.35f, 3.2f, 3.5f - i * 0.35f),
                    i % 2 == 0 ? new Color(0.95f, 0.95f, 0.95f) : new Color(0.85f, 0.25f, 0.22f));
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "FarolLuz",
                pos + new Vector3(0f, 14f, 0f), new Vector3(1.6f, 1.6f, 1.6f),
                new Color(1f, 0.92f, 0.55f), 1.2f);
            ModelosQuest.Cone(raizMapa, "FarolTelhado", pos + new Vector3(0f, 14.8f, 0f),
                1.9f, 2.4f, new Color(0.30f, 0.32f, 0.40f), 10);
        }

        void CriarAnfiteatroGelo(CasaDados arena)
        {
            if (arena == null) return;
            float rotArena;
            Vector3 centro = AtrasDaCasa(arena, 17f, out rotArena);
            for (int i = 0; i < 12; i++)
            {
                float rad = i * Mathf.PI * 2f / 12f;
                Vector3 pos = centro + new Vector3(Mathf.Cos(rad) * 9.5f, 0f, Mathf.Sin(rad) * 9.5f);
                ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "BlocoGelo",
                    pos + new Vector3(0f, 1.7f, 0f), new Vector3(3.7f, 3.4f, 1.3f),
                    new Color(0.80f, 0.92f, 1f), 0.20f,
                    new Vector3(0f, -rad * Mathf.Rad2Deg + 90f, 0f));
            }
        }

        void CriarPortao()
        {
            CasaDados portao = AcharCasa(TipoCasa.Portao, 6);
            if (portao == null) return;
            Vector3 centro = portao.Posicao;
            Color pedra = new Color(0.34f, 0.31f, 0.44f);
            // Muralha para os dois lados
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "MuralhaE",
                centro + new Vector3(-27f, 3.8f, 0f), new Vector3(38f, 7.6f, 2.2f), pedra);
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "MuralhaD",
                centro + new Vector3(27f, 3.8f, 0f), new Vector3(38f, 7.6f, 2.2f), pedra);
            ModelosQuest.Torre(raizMapa, centro + new Vector3(-7.2f, 0f, 0f),
                pedra, new Color(0.50f, 0.22f, 0.80f), 12.5f, 2.5f);
            ModelosQuest.Torre(raizMapa, centro + new Vector3(7.2f, 0f, 0f),
                pedra, new Color(0.50f, 0.22f, 0.80f), 12.5f, 2.5f);
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "ArcoPortao",
                centro + new Vector3(0f, 9.8f, 0f), new Vector3(17.5f, 2.0f, 2.6f), pedra);
            // Porta que desce ao abrir (referencia guardada p/ animacao)
            PortaPortao = ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "PortaDas5Chaves",
                centro + new Vector3(0f, PortaFechadaY, 0f), new Vector3(9.4f, 9f, 1.0f),
                new Color(0.24f, 0.17f, 0.38f));
            for (int i = 0; i < 5; i++)
            {
                ModelosQuest.Primitivo(PrimitiveType.Sphere, PortaPortao.transform, "Fechadura" + i,
                    new Vector3(-0.36f + i * 0.18f, 0.05f, -0.62f),
                    new Vector3(0.10f, 0.10f, 0.10f), Catalogo.CoresChave[i], 1.0f);
            }
            // Modelo trocavel do portao no lugar certo, atras da porta
            // que desce (a animacao e as fechaduras continuam valendo).
            GameObject modelo = ModelosQuest.TentarModelo(
                "Modelos3D/Vilarejo/Portao_CincoChaves", 13f, "Portao_CincoChaves");
            if (modelo != null)
            {
                modelo.transform.SetParent(raizMapa, false);
                modelo.transform.localPosition = centro + new Vector3(0f, 0f, 5f);
            }
        }

        void CriarMontanhas()
        {
            // Vulcao grande a oeste da regiao de lava. Lote 8:
            // afastado -- em NoMapa(-212,-132) o cone de raio 30
            // cobria casa a 9,6 m do centro (simulado no mapa.json);
            // aqui a casa mais perto fica a ~57 m.
            ModelosQuest.ConeTextura(raizMapa, "VulcaoGrande", NoMapa(-252f, -126f),
                28f, 36f, "rocha_vulcao", new Vector2(8f, 3f), Color.white, 14,
                0.85f, "lava_emissivo");
            DiscoTextura(NoMapa(-252f, -126f) + new Vector3(0f, 35f, 0f), 7f, 0.7f,
                         "lava_emissivo", Color.white, 5f, 1.2f, "lava_emissivo", 0.4f);
            ModelosQuest.ConeTextura(raizMapa, "VulcaoMenor", NoMapa(-129f, -162f),
                18f, 23f, "rocha_vulcao", new Vector2(6f, 2.5f), Color.white, 12,
                0.85f, "lava_emissivo");
            DiscoTextura(NoMapa(-129f, -162f) + new Vector3(0f, 22.2f, 0f), 4.6f, 0.6f,
                         "lava_emissivo", Color.white, 4f, 1.2f, "lava_emissivo", 0.4f);
            // Montanhas das Sombras (norte) e do Gelo (nordeste)
            var rng = new System.Random(4242);
            for (int i = 0; i < 10; i++)
            {
                float x = (-72f + i * 16f + (float)rng.NextDouble() * 5f) * EscalaMapa;
                float altura = 28f + (float)rng.NextDouble() * 19f;
                ModelosQuest.ConeTextura(raizMapa, "MontanhaSombra",
                    new Vector3(x, 0f, 252f * EscalaMapa),
                    17f + (float)rng.NextDouble() * 8f, altura, "sombras",
                    new Vector2(6f, 3f), Color.white, 9, 0.6f, "sombras_emissivo");
            }
            for (int i = 0; i < 6; i++)
            {
                float x = (120f + i * 18f) * EscalaMapa;
                float altura = 22f + (float)rng.NextDouble() * 15f;
                ModelosQuest.ConeTextura(raizMapa, "MontanhaGelo",
                    new Vector3(x, 0f, 168f * EscalaMapa),
                    15f + (float)rng.NextDouble() * 7f, altura, "neve_gelo",
                    new Vector2(6f, 3f), Color.white, 9);
            }
            // Dunas do Deserto com pegada: antes a esfera de ate
            // 34 m de largura podia enterrar a estrada (topo da
            // duna acima do leito). Agora menor e longe do caminho.
            uint rngDuna = SementeSorteio(424201);
            Vector3 pDuna;
            for (int i = 0; i < 9; i++)
            {
                float variacao = (float)ProximoSorteio(ref rngDuna);
                if (!TentarPontoDecoracao(ref rngDuna, CentroDeserto, 0f,
                                          112f, 84f, 9f, out pDuna))
                    continue;
                ModelosQuest.PrimitivoTextura(PrimitiveType.Sphere, raizMapa, "Duna",
                    pDuna + new Vector3(0f, -1.4f, 0f),
                    new Vector3(15f + variacao * 6f, 5f, 11f + variacao * 3f),
                    "areia_deserto", 9f, new Color(1f, 0.97f, 0.90f));
            }
        }

        // ---------------- Lote 8: colocacao da decoracao ----------------
        // Cada tipo declara a PEGADA (raio que ocupa no chao). O
        // ponto so vale se a pegada inteira ficar fora da juncao
        // das casas (raio maximo 3,4 + 0,3 de folga), fora do leito
        // da estrada (meia-largura 1,9 + 0,7 de folga), fora do rio,
        // fora do mar das Ilhas, longe dos marcos/portoes e sem
        // encostar em outra decoracao/poco/duna ja colocado.
        // Sem lugar valido em 90 tentativas, o item e PULADO --
        // nunca nasce em ponto sem conferencia (o fallback antigo
        // devolvia um ponto fixo a leste do centro, sem testar).
        // Sorteio deterministico proprio: a colocacao foi simulada
        // fora do Unity no mapa.json real (423 casas, 467 trechos).
        readonly List<Vector3> trechosA = new List<Vector3>();
        readonly List<Vector3> trechosB = new List<Vector3>();

        void PrepararTrechos()
        {
            trechosA.Clear();
            trechosB.Clear();
            foreach (CasaDados casa in Casas)
                foreach (int vizinho in casa.vizinhos)
                    if (vizinho > casa.id)
                    {
                        trechosA.Add(casa.Posicao);
                        trechosB.Add(Casa(vizinho).Posicao);
                    }
        }

        float DistanciaDosCaminhos(Vector3 p)
        {
            float menor = 9999f;
            for (int i = 0; i < trechosA.Count; i++)
            {
                Vector3 a = trechosA[i];
                Vector3 ab = trechosB[i] - a;
                float t = ab.sqrMagnitude < 0.001f ? 0f
                    : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
                Vector3 perto = a + ab * t;
                float dx = p.x - perto.x;
                float dz = p.z - perto.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                if (dist < menor) menor = dist;
            }
            return menor;
        }

        bool LongeDosCaminhos(Vector3 p, float distancia)
        {
            return DistanciaDosCaminhos(p) >= distancia;
        }

        void PrepararEvitarDecoracao()
        {
            if (evitarDecoracaoPreparado) return;
            evitarDecoracaoPreparado = true;
            float rotY;
            foreach (CasaDados casa in Casas)
            {
                TipoCasa tipo = casa.TipoEnum;
                if (tipo == TipoCasa.Subchefe)
                {
                    Vector3 pos = AtrasDaCasa(casa, 21f, out rotY);
                    evitarDecoracao.Add(new Vector3(pos.x, 11f, pos.z));
                }
                else if (tipo == TipoCasa.Arena)
                {
                    Vector3 pos = AtrasDaCasa(casa, 17f, out rotY);
                    evitarDecoracao.Add(new Vector3(pos.x, 11f, pos.z));
                }
                else if (tipo == TipoCasa.Portao)
                {
                    evitarDecoracao.Add(new Vector3(
                        casa.x, 15f, casa.z));
                }
                else if (tipo == TipoCasa.ChefeFinal)
                {
                    evitarDecoracao.Add(new Vector3(
                        casa.x, 13f, casa.z + 27f));
                }
            }
            // Casa do heroi e fonte do vilarejo (CriarVilarejo).
            evitarDecoracao.Add(new Vector3(0f, 9f, 20f));
            evitarDecoracao.Add(new Vector3(22f, 5f, 22f));
        }

        bool PontoDecoracaoValido(Vector3 p, float pegada)
        {
            if (!LongeDasCasas(p, pegada + 3.7f)) return false;
            if (DistanciaDosCaminhos(p) < pegada + 2.6f) return false;
            float raioOrigem = Mathf.Sqrt(p.x * p.x + p.z * p.z);
            if (raioOrigem > 110.5f && raioOrigem < 125.5f)
                return false; // anel do rio
            float dxIlhas = p.x - CentroIlhas.x;
            float dzIlhas = p.z - CentroIlhas.z;
            if (dxIlhas * dxIlhas + dzIlhas * dzIlhas < 132f * 132f)
            {
                bool emIlha = false;
                for (int i = 0; i < IlhasCentros.Length; i++)
                {
                    float dx = p.x - IlhasCentros[i].x;
                    float dz = p.z - IlhasCentros[i].z;
                    float limite = IlhasRaios[i] * 0.94f;
                    if (dx * dx + dz * dz < limite * limite)
                        emIlha = true;
                }
                if (!emIlha) return false; // nao plantar no mar
            }
            for (int i = 0; i < evitarDecoracao.Count; i++)
            {
                float dx = p.x - evitarDecoracao[i].x;
                float dz = p.z - evitarDecoracao[i].z;
                float limite = evitarDecoracao[i].y + pegada;
                if (dx * dx + dz * dz < limite * limite) return false;
            }
            for (int i = 0; i < pontosDecoracao.Count; i++)
            {
                float dx = p.x - pontosDecoracao[i].x;
                float dz = p.z - pontosDecoracao[i].z;
                float limite = (pegada + pontosDecoracao[i].y) * 0.72f + 0.6f;
                if (dx * dx + dz * dz < limite * limite) return false;
            }
            return true;
        }

        // Sorteia em elipse alinhada ao eixo vilarejo->centro do
        // bioma (a regiao e comprida nesse rumo: casas ate ~180 m
        // do centro; circulo pequeno deixava a metade de fora
        // vazia e circulo grande vazava p/ o bioma vizinho).
        bool TentarPontoDecoracao(ref uint rng, Vector3 centro,
                                  float raioMinimo, float raioLongo,
                                  float raioCurto, float pegada,
                                  out Vector3 ponto)
        {
            PrepararEvitarDecoracao();
            float comp = Mathf.Sqrt(centro.x * centro.x +
                                    centro.z * centro.z);
            Vector3 eixoLongo = comp > 1f
                ? new Vector3(centro.x / comp, 0f, centro.z / comp)
                : Vector3.forward;
            Vector3 eixoCurto = new Vector3(-eixoLongo.z, 0f, eixoLongo.x);
            float fracaoMinima = raioLongo > 0.01f
                ? (raioMinimo * raioMinimo) / (raioLongo * raioLongo)
                : 0f;
            for (int tentativa = 0; tentativa < 90; tentativa++)
            {
                double ang = ProximoSorteio(ref rng) * Mathf.PI * 2.0;
                double f = Mathf.Sqrt((float)(
                    fracaoMinima + ProximoSorteio(ref rng) * (1.0 - fracaoMinima)));
                Vector3 p = centro +
                    eixoLongo * (float)(Mathf.Cos((float)ang) * f * raioLongo) +
                    eixoCurto * (float)(Mathf.Sin((float)ang) * f * raioCurto);
                p.y = 0f;
                if (!PontoDecoracaoValido(p, pegada)) continue;
                pontosDecoracao.Add(new Vector3(p.x, pegada, p.z));
                ponto = p;
                return true;
            }
            ponto = Vector3.zero;
            return false;
        }

        // Sorteia variacao/giro e o ponto (ordem fixa do sorteio:
        // a simulacao fora do Unity replica a mesma sequencia).
        bool SortearPontoDecoracao(ref uint rng, Vector3 centro,
                                   float raioMinimo, float raioLongo,
                                   float raioCurto, float pegada,
                                   out Vector3 ponto, out float variacao,
                                   out float giro)
        {
            variacao = (float)ProximoSorteio(ref rng);
            giro = (float)ProximoSorteio(ref rng) * 360f;
            return TentarPontoDecoracao(ref rng, centro, raioMinimo,
                                        raioLongo, raioCurto, pegada,
                                        out ponto);
        }

        void ContarPrimitivos(int quantidade)
        {
            primitivosDecoracao += quantidade;
        }

        Vector3 DirecaoGiro(float giroGraus)
        {
            float rad = giroGraus * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
        }

        void SemSombra(GameObject go)
        {
            if (go == null) return;
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
                r.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Paletas fixas: material em cache compartilhado, nunca cor
        // sorteada por objeto (isso criava um material por arvore).
        static readonly Color[] FolhasFloresta =
        {
            new Color(0.16f, 0.46f, 0.20f), new Color(0.22f, 0.56f, 0.26f),
            new Color(0.30f, 0.64f, 0.30f)
        };
        static readonly Color[] FolhasVila =
        {
            new Color(0.30f, 0.66f, 0.30f), new Color(0.38f, 0.72f, 0.34f),
            new Color(0.24f, 0.58f, 0.28f)
        };
        static readonly Color[] PinheiroFloresta =
        {
            new Color(0.12f, 0.38f, 0.22f), new Color(0.16f, 0.46f, 0.26f)
        };
        static readonly Color[] PinheiroGelo =
        {
            new Color(0.34f, 0.58f, 0.54f), new Color(0.42f, 0.66f, 0.60f)
        };
        static readonly Color[] FloresDecoracao =
        {
            new Color(0.98f, 0.55f, 0.70f), new Color(1f, 0.85f, 0.30f),
            Color.white, new Color(0.75f, 0.55f, 1f)
        };

        Color CorPaleta(Color[] paleta, float variacao)
        {
            int indice = (int)(variacao * paleta.Length);
            if (indice >= paleta.Length) indice = paleta.Length - 1;
            if (indice < 0) indice = 0;
            return paleta[indice];
        }

        // ---------------- pecas de decoracao (provisorias) ----------------
        // Cilindro primitivo tem altura 2: escala y = metade da
        // altura desenhada. Cada peca conta seus primitivos no
        // teto do Xbox.

        void ArvoreFolhosaDecor(Vector3 pos, float escala, Color folha,
                                Color folhaClara, float giro)
        {
            Vector3 dir = DirecaoGiro(giro);
            Vector3 lado = new Vector3(-dir.z, 0f, dir.x);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "Tronco",
                pos + new Vector3(0f, 1.05f, 0f) * escala,
                new Vector3(0.34f, 1.05f, 0.34f) * escala,
                new Color(0.42f, 0.30f, 0.20f));
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "Copa",
                pos + new Vector3(0f, 2.85f, 0f) * escala,
                new Vector3(2.5f, 2.1f, 2.5f) * escala, folha);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "Copa2",
                pos + (dir * 0.75f + lado * 0.25f +
                       new Vector3(0f, 3.35f, 0f)) * escala,
                new Vector3(1.7f, 1.45f, 1.7f) * escala, folhaClara);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "Copa3",
                pos + (dir * -0.70f + lado * -0.30f +
                       new Vector3(0f, 3.20f, 0f)) * escala,
                new Vector3(1.5f, 1.30f, 1.5f) * escala, folha);
            ContarPrimitivos(4);
        }

        void PinheiroDecor(Vector3 pos, float escala, Color folha, bool neve)
        {
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "Tronco",
                pos + new Vector3(0f, 0.70f, 0f) * escala,
                new Vector3(0.30f, 0.70f, 0.30f) * escala,
                new Color(0.40f, 0.28f, 0.18f));
            ModelosQuest.Cone(raizMapa, "Pinheiro1",
                pos + new Vector3(0f, 1.00f, 0f) * escala,
                1.25f * escala, 2.10f * escala, folha, 10);
            ModelosQuest.Cone(raizMapa, "Pinheiro2",
                pos + new Vector3(0f, 2.35f, 0f) * escala,
                0.95f * escala, 1.80f * escala, folha, 10);
            ModelosQuest.Cone(raizMapa, "Pinheiro3",
                pos + new Vector3(0f, 3.55f, 0f) * escala,
                0.62f * escala, 1.50f * escala, folha, 10);
            ContarPrimitivos(4);
            if (neve)
            {
                ModelosQuest.Cone(raizMapa, "PinheiroNeve",
                    pos + new Vector3(0f, 4.55f, 0f) * escala,
                    0.36f * escala, 0.70f * escala,
                    new Color(0.95f, 0.97f, 1f), 10);
                ContarPrimitivos(1);
            }
        }

        void ArvoreMortaDecor(Vector3 pos, float escala, Color tronco,
                              float giro)
        {
            Vector3 dir = DirecaoGiro(giro);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "TroncoMorto",
                pos + new Vector3(0f, 1.35f, 0f) * escala,
                new Vector3(0.30f, 1.35f, 0.30f) * escala, tronco,
                0f, new Vector3(0f, giro, 6f));
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "GalhoMorto",
                pos + (dir * 0.65f + new Vector3(0f, 2.35f, 0f)) * escala,
                new Vector3(0.16f, 0.95f, 0.16f) * escala, tronco,
                0f, new Vector3(0f, giro, 42f));
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "GalhoMorto2",
                pos + (dir * -0.55f + new Vector3(0f, 2.70f, 0f)) * escala,
                new Vector3(0.14f, 0.80f, 0.14f) * escala, tronco,
                0f, new Vector3(0f, giro + 140f, -38f));
            ContarPrimitivos(3);
        }

        void ArbustoDecor(Vector3 pos, float escala, Color folha, Color flor)
        {
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "Arbusto",
                pos + new Vector3(0f, 0.55f, 0f) * escala,
                new Vector3(1.6f, 1.1f, 1.6f) * escala, folha);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "Arbusto2",
                pos + new Vector3(0.55f, 0.75f, 0.30f) * escala,
                new Vector3(1.1f, 0.85f, 1.1f) * escala, folha);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "ArbustoFlor",
                pos + new Vector3(-0.30f, 1.05f, -0.20f) * escala,
                new Vector3(0.45f, 0.45f, 0.45f) * escala, flor,
                0.25f, Vector3.zero, false);
            ContarPrimitivos(3);
        }

        void ArbustoSecoDecor(Vector3 pos, float escala, float giro)
        {
            Color galho = new Color(0.55f, 0.44f, 0.30f);
            for (int i = 0; i < 3; i++)
            {
                Vector3 dir = DirecaoGiro(giro + i * 120f);
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                    "GalhoSeco",
                    pos + (dir * 0.35f + new Vector3(0f, 0.55f, 0f)) * escala,
                    new Vector3(0.10f, 0.60f, 0.10f) * escala, galho,
                    0f, new Vector3(0f, giro + i * 120f, 34f));
            }
            ContarPrimitivos(3);
        }

        void PedraGrupoDecor(Vector3 pos, float escala, Color cor,
                             Color cor2, float giro)
        {
            Vector3 dir = DirecaoGiro(giro);
            Vector3 lado = new Vector3(-dir.z, 0f, dir.x);
            ModelosQuest.Pedra(raizMapa, pos, escala, cor);
            ModelosQuest.Pedra(raizMapa,
                pos + (dir * 0.95f + lado * 0.35f) * escala,
                escala * 0.62f, cor2);
            ModelosQuest.Pedra(raizMapa,
                pos + (dir * -0.80f + lado * 0.55f) * escala,
                escala * 0.45f, cor);
            ContarPrimitivos(3);
        }

        void CristalDecor(Vector3 pos, float escala, Color cor,
                          float emissivo, float giro)
        {
            Vector3 dir = DirecaoGiro(giro);
            GameObject principal = ModelosQuest.Cone(raizMapa, "Cristal",
                pos, 0.55f * escala, 2.60f * escala, cor, 6, emissivo);
            principal.transform.localRotation =
                Quaternion.Euler(8f, giro, 0f);
            GameObject lateral = ModelosQuest.Cone(raizMapa, "CristalLateral",
                pos + dir * 0.55f * escala,
                0.36f * escala, 1.60f * escala, cor, 6, emissivo);
            lateral.transform.localRotation =
                Quaternion.Euler(-14f, giro + 40f, 0f);
            GameObject menor = ModelosQuest.Cone(raizMapa, "CristalMenor",
                pos + dir * -0.50f * escala,
                0.28f * escala, 1.15f * escala, cor, 6, emissivo);
            menor.transform.localRotation =
                Quaternion.Euler(16f, giro - 30f, 0f);
            ContarPrimitivos(3);
        }

        void RochaLavaDecor(Vector3 pos, float escala, float giro)
        {
            Vector3 dir = DirecaoGiro(giro);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "RochaLava",
                pos + new Vector3(0f, 0.55f, 0f) * escala,
                new Vector3(2.6f, 1.5f, 2.2f) * escala,
                new Color(0.28f, 0.24f, 0.24f), 0f,
                new Vector3(0f, giro, 0f));
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "RochaLavaFenda",
                pos + (dir * 0.35f + new Vector3(0f, 0.95f, 0f)) * escala,
                new Vector3(1.5f, 0.8f, 1.2f) * escala,
                new Color(1f, 0.45f, 0.10f), 0.95f,
                new Vector3(0f, giro, 0f), false);
            ModelosQuest.Cone(raizMapa, "CristalLavaRocha",
                pos + dir * -0.85f * escala,
                0.40f * escala, 1.70f * escala,
                new Color(1f, 0.50f, 0.12f), 6, 0.85f);
            ContarPrimitivos(3);
        }

        void CactoDecor(Vector3 pos, float escala, float giro)
        {
            Color verde = new Color(0.30f, 0.62f, 0.35f);
            Vector3 dir = DirecaoGiro(giro);
            ModelosQuest.Primitivo(PrimitiveType.Capsule, raizMapa, "Cacto",
                pos + new Vector3(0f, 1.15f, 0f) * escala,
                new Vector3(0.62f, 1.15f, 0.62f) * escala, verde);
            // Bracos em L: cotovelo horizontal + trecho vertical.
            ModelosQuest.Primitivo(PrimitiveType.Capsule, raizMapa, "CactoCotovelo",
                pos + (dir * 0.55f + new Vector3(0f, 1.45f, 0f)) * escala,
                new Vector3(0.34f, 0.55f, 0.34f) * escala, verde,
                0f, new Vector3(0f, giro, 90f));
            ModelosQuest.Primitivo(PrimitiveType.Capsule, raizMapa, "CactoBraco",
                pos + (dir * 0.95f + new Vector3(0f, 1.85f, 0f)) * escala,
                new Vector3(0.34f, 0.62f, 0.34f) * escala, verde);
            ModelosQuest.Primitivo(PrimitiveType.Capsule, raizMapa, "CactoCotovelo2",
                pos + (dir * -0.55f + new Vector3(0f, 1.15f, 0f)) * escala,
                new Vector3(0.34f, 0.55f, 0.34f) * escala, verde,
                0f, new Vector3(0f, giro, 90f));
            ModelosQuest.Primitivo(PrimitiveType.Capsule, raizMapa, "CactoBraco2",
                pos + (dir * -0.95f + new Vector3(0f, 1.50f, 0f)) * escala,
                new Vector3(0.34f, 0.50f, 0.34f) * escala, verde);
            ContarPrimitivos(5);
        }

        void PalmeiraDecor(Vector3 pos, float escala, float giro)
        {
            Vector3 dir = DirecaoGiro(giro);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                "PalmeiraTronco",
                pos + (dir * 0.35f + new Vector3(0f, 1.90f, 0f)) * escala,
                new Vector3(0.30f, 1.90f, 0.30f) * escala,
                new Color(0.55f, 0.42f, 0.28f), 0f,
                new Vector3(0f, giro, -11f));
            Vector3 topo = pos + (dir * 0.75f +
                                  new Vector3(0f, 3.85f, 0f)) * escala;
            for (int i = 0; i < 5; i++)
            {
                float rad = i * Mathf.PI * 2f / 5f + giro * Mathf.Deg2Rad;
                Vector3 folha = topo + new Vector3(
                    Mathf.Cos(rad) * 1.05f, 0.10f,
                    Mathf.Sin(rad) * 1.05f) * escala;
                ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                    "PalmeiraFolha", folha,
                    new Vector3(2.3f, 0.26f, 0.70f) * escala,
                    new Color(0.30f, 0.72f, 0.35f), 0f,
                    new Vector3(0f, -rad * Mathf.Rad2Deg, 0f));
            }
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "Cocos",
                topo + new Vector3(0f, -0.30f, 0f) * escala,
                new Vector3(0.55f, 0.55f, 0.55f) * escala,
                new Color(0.45f, 0.32f, 0.18f), 0f, Vector3.zero, false);
            ContarPrimitivos(7);
        }

        void CogumeloDecor(Vector3 pos, float escala, float giro)
        {
            Vector3 dir = DirecaoGiro(giro);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                "CogumeloCaule",
                pos + new Vector3(0f, 0.50f, 0f) * escala,
                new Vector3(0.55f, 0.50f, 0.55f) * escala,
                new Color(0.94f, 0.90f, 0.80f));
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                "CogumeloChapeu",
                pos + new Vector3(0f, 1.15f, 0f) * escala,
                new Vector3(1.8f, 0.95f, 1.8f) * escala,
                new Color(0.85f, 0.28f, 0.22f));
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "CogumeloPinta",
                pos + (dir * 0.40f + new Vector3(0f, 1.55f, 0f)) * escala,
                new Vector3(0.42f, 0.18f, 0.42f) * escala, Color.white,
                0f, Vector3.zero, false);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "CogumeloPinta2",
                pos + (dir * -0.45f + new Vector3(0f, 1.48f, 0f)) * escala,
                new Vector3(0.34f, 0.16f, 0.34f) * escala, Color.white,
                0f, Vector3.zero, false);
            ContarPrimitivos(4);
        }

        void RuinaDecor(Vector3 pos, float escala, Color pedra, float giro)
        {
            Vector3 dir = DirecaoGiro(giro);
            Vector3 lado = new Vector3(-dir.z, 0f, dir.x);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "RuinaColuna",
                pos + (dir * -1.30f + new Vector3(0f, 1.70f, 0f)) * escala,
                new Vector3(0.75f, 1.70f, 0.75f) * escala, pedra);
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "RuinaCapitel",
                pos + (dir * -1.30f + new Vector3(0f, 3.55f, 0f)) * escala,
                new Vector3(1.15f, 0.35f, 1.15f) * escala, pedra, 0f,
                new Vector3(0f, giro, 0f));
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                "RuinaColunaQuebrada",
                pos + (dir * 1.30f + new Vector3(0f, 0.85f, 0f)) * escala,
                new Vector3(0.75f, 0.85f, 0.75f) * escala, pedra);
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "RuinaBloco",
                pos + (lado * 1.10f + new Vector3(0f, 0.35f, 0f)) * escala,
                new Vector3(1.5f, 0.7f, 0.9f) * escala, pedra, 0f,
                new Vector3(0f, giro + 25f, 0f));
            ContarPrimitivos(4);
        }

        void PiramideDecor(Vector3 pos, float escala, float giro)
        {
            GameObject piramide = ModelosQuest.Cone(raizMapa,
                "PiramidePequena", pos, 3.0f * escala, 3.4f * escala,
                new Color(0.88f, 0.74f, 0.50f), 4);
            piramide.transform.localRotation =
                Quaternion.Euler(0f, 45f + giro, 0f);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                "PiramideTopo",
                pos + new Vector3(0f, 3.55f, 0f) * escala,
                new Vector3(0.50f, 0.50f, 0.50f) * escala,
                new Color(0.95f, 0.78f, 0.28f), 0.55f,
                Vector3.zero, false);
            ContarPrimitivos(2);
        }

        void BonecoNeveDecor(Vector3 pos, float escala, float giro)
        {
            Vector3 dir = DirecaoGiro(giro);
            Color neve = new Color(0.95f, 0.97f, 1f);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "BonecoBase",
                pos + new Vector3(0f, 0.60f, 0f) * escala,
                new Vector3(1.5f, 1.25f, 1.5f) * escala, neve);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "BonecoCabeca",
                pos + new Vector3(0f, 1.65f, 0f) * escala,
                new Vector3(0.95f, 0.95f, 0.95f) * escala, neve);
            GameObject nariz = ModelosQuest.Cone(raizMapa, "BonecoNariz",
                pos + (dir * 0.45f + new Vector3(0f, 1.65f, 0f)) * escala,
                0.16f * escala, 0.70f * escala,
                new Color(0.95f, 0.55f, 0.15f), 8);
            nariz.transform.localRotation =
                Quaternion.Euler(90f, giro, 0f);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa, "BonecoChapeu",
                pos + new Vector3(0f, 2.15f, 0f) * escala,
                new Vector3(0.85f, 0.18f, 0.85f) * escala,
                new Color(0.25f, 0.25f, 0.32f));
            ContarPrimitivos(4);
        }

        void BarcoDecor(Vector3 pos, float rotY)
        {
            var raiz = new GameObject("Barco");
            raiz.transform.SetParent(raizMapa, false);
            raiz.transform.localPosition = pos;
            raiz.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Transform t = raiz.transform;
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "Casco",
                new Vector3(0f, 0.45f, 0f),
                new Vector3(1.5f, 0.9f, 4.2f), new Color(0.48f, 0.34f, 0.22f));
            GameObject proa = ModelosQuest.Cone(t, "Proa",
                new Vector3(0f, 0.45f, 2.1f), 0.75f, 1.6f,
                new Color(0.48f, 0.34f, 0.22f), 4);
            proa.transform.localRotation = Quaternion.Euler(90f, 45f, 0f);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "Mastro",
                new Vector3(0f, 2.4f, 0f),
                new Vector3(0.14f, 2.0f, 0.14f), new Color(0.40f, 0.30f, 0.20f));
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "Vela",
                new Vector3(0f, 2.7f, 0.12f),
                new Vector3(2.2f, 2.6f, 0.08f), new Color(0.96f, 0.94f, 0.88f));
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "BandeiraBarco",
                new Vector3(0.35f, 4.35f, 0f),
                new Vector3(0.7f, 0.4f, 0.06f),
                new Color(0.85f, 0.30f, 0.25f), 0.2f, Vector3.zero, false);
            ContarPrimitivos(5);
            gruposDecoracao++;
        }

        // ---------------- decoracao por bioma (Lote 8) ----------------
        // Grupos alvo: Vulcao 46, Deserto 46, Ilhas 30 (+5 barcos),
        // Floresta 54, Gelo 42, Sombras 40, vilarejo 24 dentro do
        // rio + 16 fora, 4 cabanas, 4 tendas = 311 grupos. Com os
        // detalhes de chao, o teto e TetoPrimitivosDecoracao
        // (contado e impresso no Console ao fim dos detalhes).
        void CriarDecoracoes()
        {
            uint rng = SementeSorteio(20261224);
            Vector3 p;
            float v;
            float giro;

            // Vulcao: rochas de lava, arvores mortas, cristais, ruinas
            for (int i = 0; i < 46; i++)
            {
                int sorte = InteiroSorteio(ref rng, 10);
                float pegada = sorte <= 2 ? 2.0f : sorte <= 4 ? 1.6f
                    : sorte <= 7 ? 1.7f : sorte == 8 ? 1.8f : 2.6f;
                if (!SortearPontoDecoracao(ref rng, CentroVulcao, 0f, 118f,
                                           88f, pegada, out p, out v,
                                           out giro))
                    continue;
                gruposDecoracao++;
                if (sorte <= 2) RochaLavaDecor(p, 0.9f + v * 0.5f, giro);
                else if (sorte <= 4)
                    ArvoreMortaDecor(p, 0.95f + v * 0.4f,
                                     new Color(0.25f, 0.20f, 0.18f), giro);
                else if (sorte <= 7)
                    CristalDecor(p, 0.9f + v * 0.6f,
                                 new Color(1f, 0.50f, 0.12f), 0.85f, giro);
                else if (sorte == 8)
                    PedraGrupoDecor(p, 0.9f + v * 0.5f,
                                    new Color(0.32f, 0.28f, 0.28f),
                                    new Color(0.42f, 0.36f, 0.34f), giro);
                else
                    RuinaDecor(p, 0.9f + v * 0.35f,
                               new Color(0.42f, 0.36f, 0.34f), giro);
            }
            // Deserto: cactos, palmeiras, pedras, piramides, ruinas
            for (int i = 0; i < 46; i++)
            {
                int sorte = InteiroSorteio(ref rng, 10);
                float pegada = sorte <= 2 ? 1.5f : sorte <= 4 ? 2.3f
                    : sorte <= 6 ? 1.8f : sorte == 7 ? 3.2f
                    : sorte == 8 ? 2.6f : 1.4f;
                if (!SortearPontoDecoracao(ref rng, CentroDeserto, 0f, 118f,
                                           88f, pegada, out p, out v,
                                           out giro))
                    continue;
                gruposDecoracao++;
                if (sorte <= 2) CactoDecor(p, 0.95f + v * 0.55f, giro);
                else if (sorte <= 4) PalmeiraDecor(p, 0.9f + v * 0.35f, giro);
                else if (sorte <= 6)
                    PedraGrupoDecor(p, 0.9f + v * 0.5f,
                                    new Color(0.82f, 0.68f, 0.45f),
                                    new Color(0.76f, 0.60f, 0.40f), giro);
                else if (sorte == 7) PiramideDecor(p, 0.9f + v * 0.3f, giro);
                else if (sorte == 8)
                    RuinaDecor(p, 0.9f + v * 0.35f,
                               new Color(0.88f, 0.74f, 0.50f), giro);
                else ArbustoSecoDecor(p, 0.9f + v * 0.4f, giro);
            }
            // Ilhas: palmeiras, pedras e arbustos nas 7 ilhas
            // (a ultima ilha entra no sorteio; antes ficava de fora)
            for (int i = 0; i < 30; i++)
            {
                int ilha = InteiroSorteio(ref rng, IlhasCentros.Length);
                int sorte = InteiroSorteio(ref rng, 10);
                float pegada = sorte <= 4 ? 2.3f : sorte <= 7 ? 1.8f : 1.6f;
                float raioIlha = IlhasRaios[ilha] * 0.68f;
                if (!SortearPontoDecoracao(ref rng, IlhasCentros[ilha], 0f,
                                           raioIlha, raioIlha, pegada,
                                           out p, out v, out giro))
                    continue;
                gruposDecoracao++;
                if (sorte <= 4) PalmeiraDecor(p, 0.9f + v * 0.35f, giro);
                else if (sorte <= 7)
                    PedraGrupoDecor(p, 0.8f + v * 0.45f,
                                    new Color(0.60f, 0.62f, 0.65f),
                                    new Color(0.70f, 0.72f, 0.74f), giro);
                else
                    ArbustoDecor(p, 0.9f + v * 0.4f,
                                 CorPaleta(FolhasVila, v),
                                 CorPaleta(FloresDecoracao, v));
            }
            // Barcos em pontos conferidos na agua (o 4o nascia em
            // cima de uma ilha): folga minima de 5 m da areia e
            // dentro do disco do mar.
            Vector3[] posicoesBarco =
            {
                NoMapa(-52f, -160f), NoMapa(-58f, -190f),
                NoMapa(-52f, -220f), NoMapa(52f, -160f),
                NoMapa(58f, -190f)
            };
            for (int i = 0; i < posicoesBarco.Length; i++)
                BarcoDecor(posicoesBarco[i], 20f + i * 67f);
            // Floresta: folhosas, pinheiros, cogumelos, arbustos, ruinas
            for (int i = 0; i < 54; i++)
            {
                int sorte = InteiroSorteio(ref rng, 10);
                float pegada = sorte <= 3 ? 2.4f : sorte <= 5 ? 2.0f
                    : sorte <= 7 ? 1.3f : sorte == 8 ? 1.6f : 2.6f;
                if (!SortearPontoDecoracao(ref rng, CentroFloresta, 0f, 118f,
                                           88f, pegada, out p, out v,
                                           out giro))
                    continue;
                gruposDecoracao++;
                if (sorte <= 3)
                    ArvoreFolhosaDecor(p, 0.95f + v * 0.4f,
                                       CorPaleta(FolhasFloresta, v),
                                       CorPaleta(FolhasVila, v), giro);
                else if (sorte <= 5)
                    PinheiroDecor(p, 0.95f + v * 0.35f,
                                  CorPaleta(PinheiroFloresta, v), false);
                else if (sorte <= 7) CogumeloDecor(p, 0.9f + v * 0.5f, giro);
                else if (sorte == 8)
                    ArbustoDecor(p, 0.9f + v * 0.4f,
                                 CorPaleta(FolhasFloresta, v),
                                 CorPaleta(FloresDecoracao, v));
                else
                    RuinaDecor(p, 0.9f + v * 0.35f,
                               new Color(0.62f, 0.66f, 0.60f), giro);
            }
            // Gelo: pinheiros nevados, cristais, pedras de neve, bonecos
            for (int i = 0; i < 42; i++)
            {
                int sorte = InteiroSorteio(ref rng, 10);
                float pegada = sorte <= 3 ? 2.0f : sorte <= 6 ? 1.7f
                    : sorte <= 8 ? 1.8f : 1.2f;
                if (!SortearPontoDecoracao(ref rng, CentroGelo, 0f, 118f,
                                           88f, pegada, out p, out v,
                                           out giro))
                    continue;
                gruposDecoracao++;
                if (sorte <= 3)
                    PinheiroDecor(p, 0.95f + v * 0.35f,
                                  CorPaleta(PinheiroGelo, v), true);
                else if (sorte <= 6)
                    CristalDecor(p, 0.9f + v * 0.6f,
                                 new Color(0.70f, 0.92f, 1f), 0.45f, giro);
                else if (sorte <= 8)
                    PedraGrupoDecor(p, 0.9f + v * 0.5f,
                                    new Color(0.92f, 0.96f, 1f),
                                    new Color(0.80f, 0.88f, 0.98f), giro);
                else BonecoNeveDecor(p, 0.9f + v * 0.3f, giro);
            }
            // Sombras: arvores mortas, cristais roxos, pedras, ruinas
            for (int i = 0; i < 40; i++)
            {
                int sorte = InteiroSorteio(ref rng, 10);
                float pegada = sorte <= 2 ? 1.6f : sorte <= 5 ? 1.7f
                    : sorte <= 7 ? 1.8f : 2.6f;
                if (!SortearPontoDecoracao(ref rng, CentroSombras, 0f, 104f,
                                           70f, pegada, out p, out v,
                                           out giro))
                    continue;
                gruposDecoracao++;
                if (sorte <= 2)
                    ArvoreMortaDecor(p, 0.95f + v * 0.4f,
                                     new Color(0.20f, 0.16f, 0.30f), giro);
                else if (sorte <= 5)
                    CristalDecor(p, 0.9f + v * 0.6f,
                                 new Color(0.65f, 0.35f, 1f), 0.85f, giro);
                else if (sorte <= 7)
                    PedraGrupoDecor(p, 0.9f + v * 0.5f,
                                    new Color(0.30f, 0.28f, 0.40f),
                                    new Color(0.40f, 0.36f, 0.52f), giro);
                else
                    RuinaDecor(p, 0.9f + v * 0.35f,
                               new Color(0.40f, 0.36f, 0.52f), giro);
            }
            // Vilarejo dentro do rio: folhosas e arbustos nos quintais
            // (anel 18..88 m: fora da praca central e do anel das
            // casinhas/barracas/cercas em r ~78..106)
            for (int i = 0; i < 24; i++)
            {
                int sorte = InteiroSorteio(ref rng, 10);
                float pegada = sorte <= 5 ? 2.4f : 1.6f;
                if (!SortearPontoDecoracao(ref rng, Vector3.zero, 18f, 88f,
                                           88f, pegada, out p, out v,
                                           out giro))
                    continue;
                gruposDecoracao++;
                if (sorte <= 5)
                    ArvoreFolhosaDecor(p, 0.95f + v * 0.4f,
                                       CorPaleta(FolhasVila, v),
                                       CorPaleta(FolhasFloresta, v), giro);
                else
                    ArbustoDecor(p, 0.9f + v * 0.4f,
                                 CorPaleta(FolhasVila, v),
                                 CorPaleta(FloresDecoracao, v));
            }
            // Arredores do vilarejo, fora do rio (anel 127..148 m)
            for (int i = 0; i < 16; i++)
            {
                int sorte = InteiroSorteio(ref rng, 10);
                float pegada = sorte <= 6 ? 2.4f : 2.0f;
                if (!SortearPontoDecoracao(ref rng, Vector3.zero, 127f, 148f,
                                           148f, pegada, out p, out v,
                                           out giro))
                    continue;
                gruposDecoracao++;
                if (sorte <= 6)
                    ArvoreFolhosaDecor(p, 0.95f + v * 0.4f,
                                       CorPaleta(FolhasVila, v),
                                       CorPaleta(FolhasFloresta, v), giro);
                else
                    PinheiroDecor(p, 0.95f + v * 0.35f,
                                  CorPaleta(PinheiroFloresta, v), false);
            }
            // Cabanas de lenhador na Floresta e tendas no Deserto
            for (int i = 0; i < 4; i++)
            {
                if (!SortearPontoDecoracao(ref rng, CentroFloresta, 0f, 104f,
                                           78f, 4.2f, out p, out v,
                                           out giro))
                    continue;
                gruposDecoracao++;
                ModelosQuest.Casa(raizMapa, p, giro,
                    new Color(0.80f, 0.66f, 0.48f),
                    new Color(0.42f, 0.55f, 0.30f), 1.35f);
                ContarPrimitivos(4);
            }
            for (int i = 0; i < 4; i++)
            {
                if (!SortearPontoDecoracao(ref rng, CentroDeserto, 0f, 104f,
                                           78f, 3.4f, out p, out v,
                                           out giro))
                    continue;
                gruposDecoracao++;
                ModelosQuest.Cone(raizMapa, "TendaDeserto", p, 2.6f, 2.8f,
                    new Color(0.92f, 0.80f, 0.58f), 8);
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                    "TendaPoste", p + new Vector3(0f, 1.6f, 0f),
                    new Vector3(0.12f, 1.6f, 0.12f),
                    new Color(0.48f, 0.34f, 0.20f));
                ContarPrimitivos(2);
            }
        }

        // ---------------- detalhes de chao (Lote 8) ----------------
        // Miudeza de 1 primitivo por bioma, sem projetar sombra,
        // com a mesma pegada/distancia da decoracao grande e teto
        // total: se o teto apertar, o detalhe e o primeiro corte.
        void CriarDetalhesChao()
        {
            uint rng = SementeSorteio(20261225);
            DetalhesBioma(ref rng, Vector3.zero, 0f, 102f, 102f, 56, 0);
            DetalhesBioma(ref rng, CentroFloresta, 0f, 122f, 90f, 48, 4);
            DetalhesBioma(ref rng, CentroDeserto, 0f, 122f, 90f, 28, 2);
            DetalhesBioma(ref rng, CentroVulcao, 0f, 122f, 90f, 28, 1);
            DetalhesBioma(ref rng, CentroGelo, 0f, 122f, 90f, 36, 5);
            DetalhesBioma(ref rng, CentroSombras, 0f, 104f, 72f, 28, 6);
            for (int i = 0; i < 20; i++)
            {
                if (primitivosDecoracao >= TetoPrimitivosDecoracao) break;
                int ilha = InteiroSorteio(ref rng, IlhasCentros.Length);
                int sorte = InteiroSorteio(ref rng, 4);
                Vector3 p;
                float raioIlha = IlhasRaios[ilha] * 0.80f;
                if (!TentarPontoDecoracao(ref rng, IlhasCentros[ilha], 0f,
                                          raioIlha, raioIlha, 0.45f,
                                          out p))
                    continue;
                CriarDetalhe(p, 3, sorte);
            }
            Debug.Log("[Quest for Her] Decoracao: " + gruposDecoracao +
                      " grupos, " + detalhesDecoracao + " detalhes, " +
                      primitivosDecoracao + " primitivos (teto " +
                      TetoPrimitivosDecoracao + ")");
        }

        void DetalhesBioma(ref uint rng, Vector3 centro,
                           float raioMinimo, float raioLongo,
                           float raioCurto, int quantidade, int regiao)
        {
            for (int i = 0; i < quantidade; i++)
            {
                if (primitivosDecoracao >= TetoPrimitivosDecoracao) return;
                int sorte = InteiroSorteio(ref rng, 4);
                Vector3 p;
                if (!TentarPontoDecoracao(ref rng, centro, raioMinimo,
                                          raioLongo, raioCurto, 0.45f,
                                          out p))
                    continue;
                CriarDetalhe(p, regiao, sorte);
            }
        }

        void CriarDetalhe(Vector3 p, int regiao, int sorte)
        {
            detalhesDecoracao++;
            ContarPrimitivos(1);
            Color flor = FloresDecoracao[sorte % FloresDecoracao.Length];
            if (regiao == 0)
            {
                if (sorte <= 1)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "FlorChao", p + new Vector3(0f, 0.32f, 0f),
                        new Vector3(0.42f, 0.42f, 0.42f), flor,
                        0.35f, Vector3.zero, false);
                else if (sorte == 2)
                    SemSombra(ModelosQuest.Cone(raizMapa, "TufoGrama", p,
                        0.38f, 0.65f, new Color(0.35f, 0.72f, 0.28f), 7));
                else
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "ArbustoMiudo", p + new Vector3(0f, 0.30f, 0f),
                        new Vector3(0.70f, 0.55f, 0.70f),
                        new Color(0.30f, 0.62f, 0.30f),
                        0f, Vector3.zero, false);
            }
            else if (regiao == 4)
            {
                if (sorte == 0)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "FlorChao", p + new Vector3(0f, 0.30f, 0f),
                        new Vector3(0.40f, 0.40f, 0.40f), flor,
                        0.35f, Vector3.zero, false);
                else if (sorte == 1)
                    SemSombra(ModelosQuest.Cone(raizMapa, "TufoGrama", p,
                        0.42f, 0.75f, new Color(0.16f, 0.46f, 0.20f), 7));
                else if (sorte == 2)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "CogumeloMiudo", p + new Vector3(0f, 0.28f, 0f),
                        new Vector3(0.55f, 0.45f, 0.55f),
                        new Color(0.85f, 0.35f, 0.28f),
                        0.2f, Vector3.zero, false);
                else
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "FolhaCaida", p + new Vector3(0f, 0.16f, 0f),
                        new Vector3(0.65f, 0.22f, 0.65f),
                        new Color(0.65f, 0.42f, 0.18f),
                        0f, Vector3.zero, false);
            }
            else if (regiao == 2)
            {
                if (sorte <= 1)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "PedrinhaDeserto", p + new Vector3(0f, 0.20f, 0f),
                        new Vector3(0.60f, 0.40f, 0.50f),
                        sorte == 0 ? new Color(0.80f, 0.66f, 0.45f)
                                   : new Color(0.94f, 0.90f, 0.80f),
                        0f, Vector3.zero, false);
                else if (sorte == 2)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "OssoDeserto", p + new Vector3(0f, 0.20f, 0f),
                        new Vector3(0.80f, 0.28f, 0.35f),
                        new Color(0.94f, 0.90f, 0.80f),
                        0f, Vector3.zero, false);
                else
                    SemSombra(ModelosQuest.Cone(raizMapa, "TufoSeco", p,
                        0.36f, 0.60f, new Color(0.72f, 0.62f, 0.36f), 7));
            }
            else if (regiao == 1)
            {
                if (sorte % 2 == 0)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "PedraVulcaoMiuda", p + new Vector3(0f, 0.22f, 0f),
                        new Vector3(0.65f, 0.45f, 0.55f),
                        new Color(0.25f, 0.21f, 0.21f),
                        0f, Vector3.zero, false);
                else
                    SemSombra(ModelosQuest.Cone(raizMapa,
                        "CristalLavaMiudo", p, 0.30f, 0.90f,
                        new Color(1f, 0.52f, 0.14f), 6, 0.9f));
            }
            else if (regiao == 5)
            {
                if (sorte == 0)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "PedraNeveMiuda", p + new Vector3(0f, 0.22f, 0f),
                        new Vector3(0.65f, 0.45f, 0.55f),
                        new Color(0.93f, 0.96f, 1f),
                        0f, Vector3.zero, false);
                else if (sorte == 2)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "BolaNeve", p + new Vector3(0f, 0.30f, 0f),
                        new Vector3(0.60f, 0.60f, 0.60f),
                        new Color(0.95f, 0.97f, 1f),
                        0f, Vector3.zero, false);
                else
                    SemSombra(ModelosQuest.Cone(raizMapa,
                        "CristalGeloMiudo", p, 0.32f, 1.10f,
                        new Color(0.72f, 0.92f, 1f), 6, 0.5f));
            }
            else if (regiao == 6)
            {
                if (sorte % 2 == 0)
                    SemSombra(ModelosQuest.Cone(raizMapa,
                        "CristalSombraMiudo", p, 0.32f, 1.00f,
                        new Color(0.68f, 0.38f, 1f), 6, 0.9f));
                else if (sorte == 1)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "PedraSombraMiuda", p + new Vector3(0f, 0.22f, 0f),
                        new Vector3(0.65f, 0.45f, 0.55f),
                        new Color(0.30f, 0.27f, 0.42f),
                        0f, Vector3.zero, false);
                else
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "CogumeloSombra", p + new Vector3(0f, 0.30f, 0f),
                        new Vector3(0.55f, 0.50f, 0.55f),
                        new Color(0.55f, 0.35f, 0.85f),
                        0.45f, Vector3.zero, false);
            }
            else // ilhas
            {
                if (sorte <= 1)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "Concha", p + new Vector3(0f, 0.30f, 0f),
                        new Vector3(0.45f, 0.28f, 0.45f),
                        sorte == 0 ? new Color(1f, 0.82f, 0.82f)
                                   : Color.white,
                        0.15f, Vector3.zero, false);
                else if (sorte == 2)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "PedrinhaIlha", p + new Vector3(0f, 0.20f, 0f),
                        new Vector3(0.55f, 0.38f, 0.48f),
                        new Color(0.65f, 0.67f, 0.70f),
                        0f, Vector3.zero, false);
                else
                    SemSombra(ModelosQuest.Cone(raizMapa, "TufoIlha", p,
                        0.36f, 0.60f, new Color(0.35f, 0.70f, 0.34f), 7));
            }
        }

        // ---------------- Vilarejo por dentro (Lote 2) ----------------
        // Area 3D afastada do mapa-mundi: o heroi anda livre, entra nos
        // servicos e conversa em casa. Escondida fora dessa tela.
        void CriarVilarejoInterno()
        {
            raizInterno = new GameObject("VilarejoInterno").transform;
            raizInterno.SetParent(transform, false);
            raizInterno.localPosition = CentroVilarejoInterno;
            Transform t = raizInterno;

            // Chao, praca e caminhos em cruz
            ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder, t, "ChaoInterno",
                new Vector3(0f, 0.02f, 0f), new Vector3(72f, 0.10f, 72f),
                "grama_vila", 9f, new Color(0.97f, 1.00f, 0.94f));
            ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder, t, "Praca",
                new Vector3(0f, 0.10f, 0f), new Vector3(17f, 0.10f, 17f),
                "calcamento", 8f, new Color(1.00f, 0.97f, 0.90f));
            ModelosQuest.PrimitivoTexturaUV(PrimitiveType.Cube, t, "CaminhoNS",
                new Vector3(0f, 0.09f, 0f), new Vector3(4.4f, 0.08f, 58f),
                "terra_caminho", new Vector2(1f, 58f / 4.6f),
                new Color(1.00f, 0.97f, 0.92f), 0f, null, 0.04f);
            // Girado 90 graus p/ o u da textura atravessar a largura
            ModelosQuest.PrimitivoTexturaUV(PrimitiveType.Cube, t, "CaminhoLO",
                new Vector3(0f, 0.09f, 0f), new Vector3(4.4f, 0.08f, 58f),
                "terra_caminho", new Vector2(1f, 58f / 4.6f),
                new Color(1.00f, 0.97f, 0.92f), 0f, null, 0.04f,
                new Vector3(0f, 90f, 0f));

            // Predios dos servicos + casa do heroi
            PredioInterno(t, "mercado", "Mercado", new Vector3(-17f, 0f, 12f), 18f,
                          new Color(0.88f, 0.55f, 0.22f));
            PredioInterno(t, "ferreiro", "Ferreiro", new Vector3(17f, 0f, 12f), -18f,
                          new Color(0.45f, 0.48f, 0.58f));
            PredioInterno(t, "hospedaria", "Hospedaria", new Vector3(-17f, 0f, -13f), 162f,
                          new Color(0.35f, 0.55f, 0.88f));
            PredioInterno(t, "taverna", "Taverna", new Vector3(17f, 0f, -13f), -162f,
                          new Color(0.42f, 0.68f, 0.35f));
            PredioInterno(t, "banco", "Banco", new Vector3(-27f, 0f, -1f), 90f,
                          new Color(0.92f, 0.75f, 0.28f));
            PredioInterno(t, "casa", "Sua Casa", new Vector3(0f, 0f, 22f), 180f,
                          new Color(0.85f, 0.28f, 0.20f), 3.0f);
            // Coracao sobre a casa do heroi
            ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "CoracaoCasa",
                new Vector3(0f, 11.6f, 22f), new Vector3(1.5f, 1.5f, 0.8f),
                new Color(0.92f, 0.25f, 0.35f), 0.7f);
            ModelosQuest.Cone(t, "CoracaoCasaPonta", new Vector3(0f, 11.2f, 22f),
                0.65f, 1.5f, new Color(0.92f, 0.25f, 0.35f), 10, 0.7f)
                .transform.localRotation = Quaternion.Euler(180f, 0f, 0f);

            // Fonte da praca
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "FonteBase",
                new Vector3(0f, 0.5f, 0f), new Vector3(5.2f, 1.0f, 5.2f),
                new Color(0.78f, 0.80f, 0.84f));
            RegistrarAgua(ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder,
                t, "FonteAgua", new Vector3(0f, 1.05f, 0f),
                new Vector3(4.6f, 0.14f, 4.6f), "agua", 4f,
                new Color(0.85f, 0.96f, 1f), 0.2f, null, 0.8f), 0.02f);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "FontePilar",
                new Vector3(0f, 1.7f, 0f), new Vector3(0.5f, 2.2f, 0.5f),
                new Color(0.78f, 0.80f, 0.84f));
            ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "FonteTopo",
                new Vector3(0f, 3.1f, 0f), new Vector3(0.9f, 0.9f, 0.9f),
                new Color(0.55f, 0.87f, 1f), 0.7f);
            ObstaculosInterno.Add(new Vector3(0f, 3.2f, 0f));

            // Arco de saida ao sul
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "SaidaPosteE",
                new Vector3(-3.4f, 2.6f, -26f), new Vector3(0.7f, 5.2f, 0.7f),
                new Color(0.52f, 0.38f, 0.22f));
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "SaidaPosteD",
                new Vector3(3.4f, 2.6f, -26f), new Vector3(0.7f, 5.2f, 0.7f),
                new Color(0.52f, 0.38f, 0.22f));
            ModelosQuest.Primitivo(PrimitiveType.Cube, t, "SaidaPlaca",
                new Vector3(0f, 5.6f, -26f), new Vector3(8.6f, 1.5f, 0.4f),
                new Color(0.58f, 0.40f, 0.22f));
            CriarRotulo("Sair do Vilarejo", new Vector3(0f, 5.65f, -25.6f), 0.12f,
                        new Color(1f, 0.95f, 0.80f), t);
            PontosVilarejo.Add(new PontoInteracao
            {
                id = "sair", rotulo = "Sair do Vilarejo",
                posicao = CentroVilarejoInterno + new Vector3(0f, 0f, -24f)
            });

            // Arvores, lampioes, cercas e flores (acolhedor, com teto)
            var rng = new System.Random(98765);
            for (int i = 0; i < 16; i++)
            {
                float rad = i * Mathf.PI * 2f / 16f + 0.19f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 31f, 0f, Mathf.Sin(rad) * 31f);
                ModelosQuest.Arvore(t, pos, 1.25f + (float)rng.NextDouble() * 0.5f,
                    new Color(0.32f, 0.72f, 0.34f), i % 3 == 0);
                ObstaculosInterno.Add(new Vector3(pos.x, 1.1f, pos.z));
            }
            for (int i = 0; i < 8; i++)
            {
                float rad = (22f + i * 45f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 10.5f, 0f, Mathf.Sin(rad) * 10.5f);
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "LampiaoPoste",
                    pos + new Vector3(0f, 1.7f, 0f), new Vector3(0.20f, 3.4f, 0.20f),
                    new Color(0.30f, 0.28f, 0.32f));
                ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "Lampiao",
                    pos + new Vector3(0f, 3.6f, 0f), new Vector3(0.66f, 0.66f, 0.66f),
                    new Color(1f, 0.88f, 0.55f), 1.1f);
            }
            for (int i = 0; i < 22; i++)
            {
                Vector3 pos = new Vector3((float)(rng.NextDouble() * 56.0 - 28.0), 0f,
                                          (float)(rng.NextDouble() * 56.0 - 28.0));
                if (pos.magnitude < 10f) continue;
                ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "FlorInterno",
                    pos + new Vector3(0f, 0.42f, 0f), new Vector3(0.62f, 0.62f, 0.62f),
                    new Color(0.95f, 0.55f + (float)rng.NextDouble() * 0.35f, 0.78f), 0.35f);
            }
            // Barracas do mercado
            for (int i = 0; i < 3; i++)
            {
                Vector3 pos = new Vector3(-11f + i * 5.5f, 0f, 7.5f);
                ModelosQuest.Primitivo(PrimitiveType.Cube, t, "BarracaInterno",
                    pos + new Vector3(0f, 0.85f, 0f), new Vector3(3.0f, 1.7f, 2.0f),
                    new Color(0.72f, 0.54f, 0.35f));
                ModelosQuest.Cone(t, "ToldoInterno", pos + new Vector3(0f, 1.7f, 0f),
                    2.4f, 1.3f, new Color(0.88f, 0.45f, 0.25f), 4);
            }
        }

        void PredioInterno(Transform t, string id, string nome, Vector3 pos,
                           float rotY, Color telhado, float escala = 2.6f)
        {
            ModelosQuest.Casa(t, pos, rotY, new Color(0.97f, 0.91f, 0.77f),
                              telhado, escala);
            CriarRotulo(nome, pos + new Vector3(0f, 4.1f * escala, 0f), 0.14f,
                        Color.white, t);
            Vector3 frente = pos.normalized;
            if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
            Vector3 ponto = pos - frente * 6.2f;
            PontosVilarejo.Add(new PontoInteracao
            {
                id = id,
                rotulo = id == "casa" ? "Entrar em casa e conversar" : nome,
                posicao = CentroVilarejoInterno + ponto
            });
            ObstaculosInterno.Add(new Vector3(pos.x, 4.9f, pos.z));
        }

    }
}
