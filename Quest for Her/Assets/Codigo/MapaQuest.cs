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
    // Lote 12 (pedido dele 24/12, foto dos icones na estrada):
    // casa virou ponto liso igual p/ todo tipo -- sem icone do
    // kit, sem fallback 3D, sem cor/tamanho por tipo, sem
    // plaquinha. So o bau 3D futuro dele (Decoracoes/Bau.fbx)
    // entra, ao lado do ponto e fora do leito; sem FBX, nada.
    // Lote 13 (foto-alvo dele, "melhore um pouco"): o ponto liso
    // virou moeda dourada em degraus (base de bronze, aro grosso,
    // campo e centro em cupula lisa), MESMA cor/tamanho nas 423
    // casas, sem icone/simbolo; estrada de terra bege com
    // meio-fio de pedra na textura e grama mais amarelada de sol
    // (kit + fallback em TexturasQuest). Estrada segue 3,8 m,
    // topo Y=0,28, sem seta/brilho/destaque.
    // Lote 15 (pedido dele, foto de referencia de ilhas
    // flutuantes): cada regiao virou uma ilha flutuante propria
    // (7, incl. Vilarejo e Sombras). O topo de cada bioma
    // (disco/elipse, estrada, casas, rio, mar das Ilhas) nao
    // mudou; o chao continuo que ligava tudo (ChaoBase) saiu e
    // embaixo de cada topo nasceu o corpo da ilha: laterais de
    // rocha/terra em camadas (textura camadas_ilha tingida por
    // bioma) afunilando ate uma ponta, flutuando sobre ceu e
    // nuvens. Entre as ilhas e vazio de verdade (menor vao
    // 27,6 m, simulado no mapa.json de 596 casas) e toda
    // ligacao que sai de uma ilha -- inter-regiao, corredor de
    // entrada e travessia do rio -- virou ponte de tabuas com
    // corrimao sobre o vazio, alinhada ao trecho real do grafo.
    // As 12 casas do corredor que ja nasciam fora do disco do
    // bioma ganharam plataforma de ponte com ponta de rocha
    // embaixo. Grafo/casas/save/ordem/portoes/vilarejos/marcos
    // intactos: so a geometria do terreno/fundo mudou.
    // Lote 16/17 (modelos escolhidos dos pacotes do Edlu,
    // extraidos do QuestForHer_ModelosPacotes.zip em
    // Resources/Modelos3D/Pacotes/; o pacote inteiro nao fica
    // no repositorio): prefabs/modelos dos pacotes
    // entram via ModelosQuest.TentarPacote/PacoteTem (frente A)
    // SUBSTITUINDO o provisorio equivalente no mesmo ponto ja
    // conferido (arvore, pedra, detalhe de chao, moldura dos
    // portoes, portal, montanha de fundo, ilhota decorativa);
    // sem prefab, o provisorio de sempre fica e nada muda.
    // Teto rigido proprio (TetoObjetosPacote) + teto por tipo,
    // contagem impressa no Console ([Quest] pacote ...).
    // Bridge06 NAO entra: sem ver o prefab nao da p/ garantir
    // leito de 3,8 m/topo Y=0,28, entao a ponte de tabuas do
    // codigo (provada jogando) continua sozinha na travessia.
    // Road/Ramp/Stair/Scene/BigIsland/shaders/Skybox do pacote
    // tambem nao entram. Grafo/casas/save/regras intactos.
    // ------------------------------------------------------------------
    public class MapaQuest : MonoBehaviour
    {
        public List<CasaDados> Casas = new List<CasaDados>();
        // Validacao do mapa.json na subida (sugestao da Toqi na
        // issue #6, 28/12/2026): se o arquivo faltar, nao parsear
        // ou o grafo vier quebrado, MapaValido fica false, ErroMapa
        // guarda o motivo em linguagem simples e o jogo NAO comeca
        // (JogoQuestForHer bloqueia Novo Jogo/Continuar sem tocar
        // no save). A casa de emergencia abaixo e so fundo visual
        // da tela de titulo, nunca tabuleiro jogavel.
        public bool MapaValido;
        public string ErroMapa = "";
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
        // Lote 13: cor/emissivo de cada peca da moeda, p/ a regiao
        // trancada escurecer os 4 degraus juntos e reabrir exato.
        readonly List<Color> coresPecaCasa = new List<Color>();
        readonly List<float> emissivosPecaCasa = new List<float>();
        Transform raizMapa;
        Transform raizInterno;
        Transform raizBatalha;
        Material materialFundoBatalha;
        public static readonly Vector3 CentroArenaBatalha = new Vector3(0f, 0f, -820f);

        // Lote 4: materiais de agua p/ animar o offset da textura
        // (mar, rio, oasis, lagos, fontes). Compartilhados pelo
        // cache, entao sao poucos; velocidade varia por material.
        readonly List<Material> materiaisAgua = new List<Material>();
        readonly List<float> velocidadesAgua = new List<float>();
        // Auditoria 30/12: HasProperty era consultado a cada
        // frame p/ cada material de agua; a resposta nao muda
        // depois do registro, entao guarda junto.
        readonly List<bool> aguaTemBaseMap = new List<bool>();
        // Auditoria 30/12: Camera.main faz busca por tag a cada
        // chamada; o LateUpdate chamava todo frame. Guarda a
        // camera e so procura de novo se ela sumir/desligar
        // (a camera de previa da Bolsa nao tem a tag MainCamera,
        // entao nunca entra aqui). Rotulos so giram quando a
        // camera gira ou entra rotulo novo.
        Camera cameraPrincipal;
        Quaternion ultimaRotacaoRotulos;
        int ultimoTotalRotulos = -1;

        // PARA MUSE: modelo sugerido para a Floresta, ainda nao incluido:
        // BroadleafTree_A, pacote Stylized Worlds Free Sampler - Meadow Village
        // (Hady Studios), na pasta Muse/modelo 3d do Google Drive:
        // https://drive.google.com/drive/folders/1eNPzjI6TgyTq472GfH0x8HaMbFrNggy4
        // FBX: https://drive.google.com/file/d/1PS2AsYH1WdiLHE0B0oiK4kaKhApKULg3/view
        // Casca: https://drive.google.com/file/d/14KhveIoK29WEpKgwqGATQUdNtGAZylnN/view
        // Folhas: https://drive.google.com/file/d/1ztMTvC_yAazCJkefn7Inll8hUXA_UzPG/view
        // Para testar, colocar BroadleafTree_A.fbx, Bark_Broadleaf_Albedo.png
        // e Leaves_Broadleaf.png em Assets/Resources/Modelos3D/Arvores/.
        // O codigo tenta remapear os materiais para Built-in Standard;
        // o pacote original e URP. Conferir importacao, materiais e licenca
        // antes de uso. Sem os arquivos, mantem-se o modelo anterior.
        GameObject prefabBroadleafUsuario;
        Texture2D texturaTroncoBroadleaf;
        Texture2D texturaFolhasBroadleaf;
        Material materialTroncoBroadleaf;
        Material materialFolhasBroadleaf;
        bool broadleafUsuarioVerificado;
        bool broadleafUsuarioDisponivel;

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
            // Correcao 2026-12-24: AddComponent num objeto ativo
            // ja nasce tocando (playOnAwake padrao) e setar
            // duration tocando da o erro vermelho do Console.
            // Nasce inativo, configura tudo, ativa no fim.
            go.SetActive(false);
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
            go.SetActive(true);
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
            // Malhas das ilhas/pontes/nuvens nascem por codigo:
            // destroi p/ nao vazar entre Plays.
            for (int i = 0; i < malhasIlhas.Count; i++)
                if (malhasIlhas[i] != null) Destroy(malhasIlhas[i]);
            malhasIlhas.Clear();
            malhaNuvem = null;
            malhaPontaUnitaria = null;
            if (materialTroncoBroadleaf != null) Destroy(materialTroncoBroadleaf);
            if (materialFolhasBroadleaf != null) Destroy(materialFolhasBroadleaf);
            materialTroncoBroadleaf = null;
            materialFolhasBroadleaf = null;
            // Auditoria 30/12: o material do fundo de batalha so
            // era destruido no DestruirArenaBatalha; sair do Play
            // com a arena montada vazava ele entre sessoes.
            if (materialFundoBatalha != null) Destroy(materialFundoBatalha);
            materialFundoBatalha = null;
            cameraPrincipal = null;
        }

        // Lote 8: teto de primitivos de decoracao+detalhes+barcos
        // p/ Xbox. Contado de verdade ao criar (contador abaixo) e
        // impresso no Console; detalhe miudo e o primeiro corte se
        // o teto apertar. Materiais vem de paleta fixa (cache do
        // ModelosQuest com instancing), nunca cor sorteada por
        // objeto -- cor aleatoria criava um material por arvore.
        const int TetoPrimitivosDecoracao = 1500;
        // Lote 16/17: teto rigido de objetos dos pacotes (Xbox)
        // e contagem por tipo p/ o log do Console. Cada chamada
        // declara tambem o teto do seu tipo; estourou qualquer
        // teto (ou modelo ausente), volta o provisorio. O teto
        // subiu de 280 (lote 16) p/ 680 porque o lote 17 troca
        // grupos de primitivos ja existentes (arvore, casa,
        // cacto...) por 1 modelo low-poly no mesmo ponto: nao e
        // objeto novo no mapa, e o mesmo lugar com menos pecas.
        const int TetoObjetosPacote = 680;
        int objetosPacote;
        int rodizioPedraPacote;
        int rodizioModeloPacote;
        int rodizioPaddingPacote;
        readonly Dictionary<string, int> contagemPacote =
            new Dictionary<string, int>();
        readonly Dictionary<string, bool> existePacote =
            new Dictionary<string, bool>();
        int primitivosDecoracao;
        int gruposDecoracao;
        int detalhesDecoracao;
        // Pontos ja ocupados (x, pegada, z): decoracao, detalhes,
        // pocos de lava/oasis/lagos/dunas. Nada nasce um em cima
        // do outro nem sobre casa/estrada/marco.
        readonly List<Vector3> pontosDecoracao = new List<Vector3>();
        // Lote 18: centros dos oasis ja sorteados em
        // CriarTerrenos, p/ agua/palmeira/ruina do pacote
        // nascerem no mesmo oasis (nao em ponto novo).
        readonly List<Vector3> pontosOasis = new List<Vector3>();
        // Lote 19: pegadas ja ocupadas no vilarejo (x, raio, z):
        // casa do heroi, fonte, casinhas do inicio, anel, placas
        // de entrada. Sorteio novo da vila confere aqui p/ nada
        // nascer dentro de casa nem tampando a entrada.
        readonly List<Vector3> pontosVilaOcupados =
            new List<Vector3>();
        int entradasVerdesLote19;
        readonly List<Vector3> evitarDecoracao = new List<Vector3>();
        bool evitarDecoracaoPreparado;

        // Ilhas (centro/raio do disco de areia): terreno, decoracao e
        // deteccao de ponte sobre a agua usam a mesma lista.
        static readonly Vector3[] IlhasCentros =
        {
            NoMapa(0f, -152f), NoMapa(-19f, -177f), NoMapa(19f, -177f),
            NoMapa(-19f, -202f), NoMapa(19f, -202f), NoMapa(0f, -228f),
            NoMapa(0f, -190f),
            // Lote 13: sub-ilhas laterais p/ areia sob as casas
            // espalhadas das Ilhas (57/91 -> 76/91, vilarejos na areia)
            NoMapa(-39f, -164f), NoMapa(39f, -164f),
            NoMapa(-39f, -216f), NoMapa(39f, -216f)
        };
        static readonly float[] IlhasRaios =
        {
            30f * EscalaMapa, 28f * EscalaMapa, 28f * EscalaMapa,
            28f * EscalaMapa, 28f * EscalaMapa, 30f * EscalaMapa,
            28f * EscalaMapa,
            26f * EscalaMapa, 26f * EscalaMapa,
            26f * EscalaMapa, 26f * EscalaMapa
        };

        // ---------------- Ilhas flutuantes (Lote 15) ----------------
        // Pegada de cada ilha = o topo que ja existia (disco do
        // vilarejo com o rio dentro, elipse externa do DiscoBioma,
        // disco do mar das Ilhas, elipse das Sombras). O corpo de
        // rocha nasce embaixo dessa pegada e afunila p/ a ponta,
        // entao ele nunca invade a ilha vizinha nem cobre casa ou
        // estrada (tudo abaixo de Y=0). SobreIlha() com a mesma
        // pegada decide o que e estrada (sobre a ilha) e o que e
        // ponte (saiu da ilha). Teto de objetos novos contado de
        // verdade e impresso no Console; nuvem/ilhota e o
        // primeiro corte se o teto apertar.
        const int TetoObjetosIlhas = 240;
        int objetosIlhas;
        int nuvensIlhas;
        int ilhotasIlhas;
        int pontesVazio;
        int pontesRio;
        int pontesIlhas;
        Mesh malhaNuvem;
        Mesh malhaPontaUnitaria;
        readonly List<Mesh> malhasIlhas = new List<Mesh>();

        class IlhaDef
        {
            public int regiao;
            public Vector3 centro;
            public float raioCurto;
            public float raioLongo;
            public Vector3 eixoCurto;
            public Vector3 eixoLongo;
            public float profundidade;
            public Color tint;
            public string emissivo;
            public float forcaEmissivo;
        }

        readonly List<IlhaDef> ilhas = new List<IlhaDef>();

        void AdicionarIlha(int regiao, Vector3 centro, float raioCurto,
                           float raioLongo, float profundidade, Color tint,
                           string emissivo, float forcaEmissivo)
        {
            Vector3 longo = centro;
            longo.y = 0f;
            longo = longo.sqrMagnitude > 1f ? longo.normalized
                                            : Vector3.forward;
            ilhas.Add(new IlhaDef
            {
                regiao = regiao,
                centro = centro,
                raioCurto = raioCurto,
                raioLongo = raioLongo,
                eixoLongo = longo,
                eixoCurto = new Vector3(longo.z, 0f, -longo.x),
                profundidade = profundidade,
                tint = tint,
                emissivo = emissivo,
                forcaEmissivo = forcaEmissivo
            });
        }

        void PrepararIlhas()
        {
            ilhas.Clear();
            objetosIlhas = 0;
            nuvensIlhas = 0;
            ilhotasIlhas = 0;
            pontesVazio = 0;
            pontesRio = 0;
            pontesIlhas = 0;
            // Vilarejo: disco que abraca o rio (margem externa em
            // 72,4 do desenho; aro de grama ate 73,2 em CriarTerrenos)
            AdicionarIlha(0, Vector3.zero, 73.2f * EscalaMapa,
                          73.2f * EscalaMapa, 72f,
                          new Color(1.02f, 0.84f, 0.64f), null, 0f);
            // Biomas: elipse externa do DiscoBioma (fator 1,16)
            AdicionarIlha(1, CentroVulcao, 72f * 1.16f * EscalaMapa,
                          80f * 1.16f * EscalaMapa, 84f,
                          new Color(0.42f, 0.34f, 0.33f),
                          "lava_emissivo", 0.45f);
            AdicionarIlha(2, CentroDeserto, 72f * 1.16f * EscalaMapa,
                          80f * 1.16f * EscalaMapa, 84f,
                          new Color(1.08f, 0.86f, 0.56f), null, 0f);
            // Ilhas: o mar vira o topo da ilha (lago no alto, como
            // na referencia), areia/grama e pontes internas iguais
            AdicionarIlha(3, CentroIlhas, 76f * EscalaMapa,
                          76f * EscalaMapa, 78f,
                          new Color(0.98f, 0.80f, 0.62f), null, 0f);
            AdicionarIlha(4, CentroFloresta, 72f * 1.16f * EscalaMapa,
                          80f * 1.16f * EscalaMapa, 84f,
                          new Color(0.70f, 0.64f, 0.46f), null, 0f);
            AdicionarIlha(5, CentroGelo, 72f * 1.16f * EscalaMapa,
                          80f * 1.16f * EscalaMapa, 84f,
                          new Color(0.72f, 0.88f, 1.08f), null, 0f);
            AdicionarIlha(6, CentroSombras, 52f * 1.16f * EscalaMapa,
                          66f * 1.16f * EscalaMapa, 68f,
                          new Color(0.52f, 0.44f, 0.82f),
                          "sombras_emissivo", 0.40f);
        }

        // q <= 1: ponto dentro da pegada da ilha (elipse alinhada
        // ao eixo vilarejo->centro, como o DiscoBioma desenha).
        float QIlha(IlhaDef ilha, Vector3 p)
        {
            float dx = p.x - ilha.centro.x;
            float dz = p.z - ilha.centro.z;
            float curto = (dx * ilha.eixoCurto.x +
                           dz * ilha.eixoCurto.z) / ilha.raioCurto;
            float longo = (dx * ilha.eixoLongo.x +
                           dz * ilha.eixoLongo.z) / ilha.raioLongo;
            return Mathf.Sqrt(curto * curto + longo * longo);
        }

        bool SobreIlha(Vector3 p)
        {
            for (int i = 0; i < ilhas.Count; i++)
                if (QIlha(ilhas[i], p) <= 1f) return true;
            return false;
        }

        private IlhaDef IlhaDaRegiao(int regiao)
        {
            for (int i = 0; i < ilhas.Count; i++)
                if (ilhas[i].regiao == regiao) return ilhas[i];
            return ilhas.Count > 0 ? ilhas[0] : null;
        }

        void RegistrarAgua(GameObject go, float velocidade)
        {
            if (go == null) return;
            Renderer r = go.GetComponent<Renderer>();
            if (r == null || r.sharedMaterial == null) return;
            if (materiaisAgua.Contains(r.sharedMaterial)) return;
            materiaisAgua.Add(r.sharedMaterial);
            velocidadesAgua.Add(velocidade);
            aguaTemBaseMap.Add(r.sharedMaterial.HasProperty("_BaseMap"));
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
        // Y=0,28) e as casas lisas (Lote 12, sem icone) mostram
        // onde ir.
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
                // Lote 13: moeda dourada igual p/ todo tipo e
                // bioma; regiao trancada so escurece os degraus
                // (cada peca guarda a propria cor/emissivo).
                Color cor = coresPecaCasa[i];
                if (!aberta)
                    cor = Color.Lerp(cor, new Color(0.30f, 0.30f, 0.34f),
                                     0.62f);
                Material mat = ModelosQuest.Mat(cor,
                    aberta ? emissivosPecaCasa[i] : 0f);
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
        public bool CriarArenaBatalha(int regiao)
        {
            DestruirArenaBatalha();
            raizBatalha = new GameObject("ArenaBatalha").transform;
            raizBatalha.SetParent(transform, false);
            raizBatalha.localPosition = CentroArenaBatalha;
            // Sombra de contato sob os pes (29/12): elipse escura
            // achatada no chao da arena, com ou sem fundo em
            // imagem, p/ o personagem ler pousado e nao voando.
            for (int lado = -1; lado <= 1; lado += 2)
                ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizBatalha,
                    "SombraContatoBatalha",
                    new Vector3(6.4f * lado, 0.03f, 0f),
                    new Vector3(3.6f, 0.03f, 1.7f),
                    new Color(0.16f, 0.20f, 0.14f), 0f,
                    Vector3.zero, false);
            bool fundoImagem = TentarFundoImagemBatalha(regiao);
            // Pedido dele (27/12, foto): com fundo em imagem, nada
            // de modelo 3D na frente -- sem chao, faixa nem
            // pilares duplicando o horizonte da imagem. Fica so
            // a imagem + heroi + inimigo. O cenario 3D abaixo e
            // so reserva p/ quando a imagem nao existir.
            if (fundoImagem) return true;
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
            if (!fundoImagem)
            {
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
            return fundoImagem;
        }

        bool TentarFundoImagemBatalha(int regiao)
        {
            string[] nomes = { "Vila", "Vulcao", "Deserto", "Ilhas",
                "Floresta", "Gelo", "Sombras" };
            Texture2D textura = Resources.Load<Texture2D>(
                "FundosBatalha/" + nomes[Mathf.Clamp(regiao, 0, 6)]);
            if (textura == null) return false;

            string[] shaders = { "Universal Render Pipeline/Unlit",
                "Unlit/Texture", "Sprites/Default" };
            Shader shader = null;
            for (int i = 0; i < shaders.Length; i++)
            {
                shader = Shader.Find(shaders[i]);
                if (shader != null && shader.isSupported) break;
                shader = null;
            }
            if (shader == null) return false;

            materialFundoBatalha = new Material(shader);
            materialFundoBatalha.mainTexture = textura;
            if (materialFundoBatalha.HasProperty("_BaseMap"))
                materialFundoBatalha.SetTexture("_BaseMap", textura);

            GameObject painel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            painel.name = "ImagemFundoBatalha";
            painel.transform.SetParent(raizBatalha, false);
            // Alinhado ao centro da vista da camera de batalha a z=60;
            // 160x90 cobre 16:9 com margem, atras do cenario/foreground.
            // Pedido dele (02/01): imagem puxada p/ cima, a
            // parte de baixo some atras da barra da batalha e
            // o chao da imagem fica na altura dos pes.
            painel.transform.localPosition = new Vector3(0f, -4.0f, 60f);
            painel.transform.localRotation = Quaternion.identity;
            painel.transform.localScale = new Vector3(160f, 90f, 1f);
            Collider colisor = painel.GetComponent<Collider>();
            if (colisor != null) colisor.enabled = false;
            Renderer renderizador = painel.GetComponent<Renderer>();
            renderizador.sharedMaterial = materialFundoBatalha;
            renderizador.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderizador.receiveShadows = false;
            return true;
        }

        public void DestruirArenaBatalha()
        {
            if (raizBatalha != null) Destroy(raizBatalha.gameObject);
            raizBatalha = null;
            if (materialFundoBatalha != null) Destroy(materialFundoBatalha);
            materialFundoBatalha = null;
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

        // ---------------- pacotes de modelos (Lote 16/17) --------
        // API da frente A (ModelosQuest): TentarPacote devolve
        // null se nao achou (base apoiada em posicao.y, centrado
        // em X/Z, alturaAlvo<=0 mantem a escala do prefab) e
        // PacoteTem diz se o prefab existe. Aqui so colocacao:
        // pai sempre raizMapa (identidade, entao posicao local =
        // mundo, sem depender de grupo girado), teto total + teto
        // por tipo contados de verdade e existencia em cache p/
        // nao procurar o mesmo prefab ausente centenas de vezes.
        bool PacoteExiste(string nome)
        {
            bool existe;
            if (!existePacote.TryGetValue(nome, out existe))
            {
                existe = ModelosQuest.PacoteTem(nome);
                existePacote[nome] = existe;
            }
            return existe;
        }

        GameObject TentarPacoteContado(string nome, Vector3 posicao,
                                       float alturaAlvo, float rotacaoY,
                                       Color? tint, int tetoTipo)
        {
            if (objetosPacote >= TetoObjetosPacote) return null;
            int atual;
            contagemPacote.TryGetValue(nome, out atual);
            if (atual >= tetoTipo) return null;
            if (!PacoteExiste(nome)) return null;
            GameObject go = ModelosQuest.TentarPacote(nome, raizMapa,
                posicao, alturaAlvo, rotacaoY, tint);
            if (go == null)
            {
                existePacote[nome] = false;
                return null;
            }
            objetosPacote++;
            contagemPacote[nome] = atual + 1;
            return go;
        }

        // Lote 17: modelo em rodizio deterministico entre
        // variantes do mesmo tipo (arvore, casa, cacto...): se a
        // variante da vez nao existir, tenta a proxima antes de
        // cair no provisorio. Mesmo ponto/pegada ja conferidos.
        bool TentarPacoteRodizio(string[] nomes, Vector3 p,
                                 float altura, float giro,
                                 Color? tint, int tetoTipo)
        {
            for (int tentativa = 0; tentativa < nomes.Length;
                 tentativa++)
            {
                string nome = nomes[
                    rodizioModeloPacote % nomes.Length];
                rodizioModeloPacote++;
                if (TentarPacoteContado(nome, p, altura, giro,
                                        tint, tetoTipo) != null)
                    return true;
            }
            return false;
        }

        static readonly string[] FolhosasPacote =
            { "Oak_Green_1", "Oak_Green_2", "Tree02",
              "Oak_DarkGreen_1", "Sakura_1" };
        static readonly string[] PinheirosPacote =
            { "Spruce_Green_1", "Spruce_Green_2",
              "Spruce_DarkGreen_1" };
        static readonly string[] PinheirosNevePacote =
            { "Spruce_Cold_Green_1", "Spruce_Cold_Green_2",
              "pine_tree_1_snowy", "pine_tree_2_snowy" };
        static readonly string[] PalmeirasPacote =
            { "Palm_Green_1", "Palm_Green_2",
              "Oasis_Palm1", "Oasis_Palm3", "Oasis_Palm5" };
        static readonly string[] CactosPacote =
            { "Cactus_Green_1", "Cactus_Green_2",
              "Cactus_Lime_1" };
        static readonly string[] ArbustosPacote =
            { "Bush_Green_1", "Bush_Green_2" };
        static readonly string[] CogumelosPacote =
            { "Mushroom_FlyAgaric_Red_1", "Mushroom_Brown_1" };
        static readonly string[] CristaisPacote =
            { "Jem_01", "Jem_02" };
        static readonly string[] CasasVilaPacote =
            { "House_1", "House_2", "House_3" };
        static readonly string[] CasasDesertoPacote =
            { "House1", "House2", "House3", "House4", "House6" };
        static readonly string[] FloresPacote =
            { "Flower_Red_1", "Flower_Pink_1", "Flower01",
              "Flower_Blue_1", "Tulip_Red_1" };
        static readonly string[] GramasPacote =
            { "Grass_Green_1", "Grass01" };
        // Lote 18: modelos novos nos mesmos pontos/pegadas ja
        // conferidos (troca de slot) + props pequenos em ponto
        // conferido ao lado. So entra se PacoteExiste, sem o
        // modelo, o provisorio que ja nascia continua. Teto
        // total mantido em 680: a conta do lote 17 ficava bem
        // abaixo dele e o lote 18 soma ~80 props pequenos
        // low-poly, varios no lugar de grupo de primitivos
        // (cerca, barraca, boneco de neve), o log imprime a
        // contagem por nome p/ conferir no Play.
        static readonly string[] BarracasMercadoPacote =
            { "Mercado_Stall1", "Mercado_Stall3",
              "Mercado_Stall5" };
        static readonly string[] CasasGeloPacote =
            { "Gelo_hut", "Gelo_igloo",
              "House_1", "House_2", "House_3" };
        static readonly string[] RuinasOasisPacote =
            { "Oasis_Ruins1", "Oasis_Ruins3", "Oasis_Ruins5" };
        static readonly string[] PalmeirasOasisPacote =
            { "Oasis_Palm1", "Oasis_Palm3", "Oasis_Palm5",
              "Palm_Green_1", "Palm_Green_2" };
        static readonly string[] PedrasNevePacote =
            { "Gelo_Rock_A_Snow", "Gelo_Flat_Rock_A_Snow" };
        static readonly string[] MontinhosNevePacote =
            { "Gelo_Snow_mound_A", "Gelo_snow_mound_B" };

        // Pedras do pacote em rodizio deterministico (mesma
        // sequencia a cada Play): se a variante da vez nao
        // existir, tenta a proxima antes de cair no provisorio.
        // Tint bem leve so p/ casar com o bioma (quase branco,
        // p/ nao quebrar atlas/textura do prefab); Floresta,
        // Vilarejo e Ilhas vao sem tint (null).
        static readonly string[] PedrasPacote =
        {
            "Rock01", "Rock03_1", "Rock04", "Rock06_1",
            "Cobble01", "Cobble02", "Cobble03", "Cobble04",
            "Cobble05", "Cobble06", "RockCliff05", "RockCliff06"
        };

        bool TentarPacotePedra(string nome, Vector3 p, float altura,
                               float giro, int regiao, int tetoTipo)
        {
            Color? tint = null;
            if (regiao == 1) tint = new Color(1f, 0.92f, 0.87f);
            else if (regiao == 2) tint = new Color(1f, 0.95f, 0.85f);
            else if (regiao == 5) tint = new Color(0.93f, 0.97f, 1f);
            else if (regiao == 6) tint = new Color(0.90f, 0.86f, 1f);
            return TentarPacoteContado(nome, p, altura, giro, tint,
                                       tetoTipo) != null;
        }

        bool TentarPedraPacote(Vector3 p, float variacao, float giro,
                               int regiao)
        {
            for (int tentativa = 0;
                 tentativa < PedrasPacote.Length; tentativa++)
            {
                string nome = PedrasPacote[
                    rodizioPedraPacote % PedrasPacote.Length];
                rodizioPedraPacote++;
                float altura = nome.StartsWith("RockCliff")
                    ? 3.2f + variacao * 0.6f
                    : nome.StartsWith("Cobble")
                        ? 1.4f + variacao * 0.7f
                        : 2.1f + variacao * 0.9f;
                if (TentarPacotePedra(nome, p, altura, giro, regiao,
                                      14))
                    return true;
            }
            return false;
        }

        // Pedrinha de detalhe de chao: so Cobble01..06, baixinho
        // (0,65 m) no ponto de pegada 0,45 ja conferido.
        bool TentarCobblePacote(Vector3 p, int regiao)
        {
            float giro = (detalhesDecoracao * 53f) % 360f;
            for (int tentativa = 0; tentativa < 6; tentativa++)
            {
                string nome = PedrasPacote[
                    4 + rodizioPedraPacote % 6];
                rodizioPedraPacote++;
                if (TentarPacotePedra(nome, p, 0.65f, giro, regiao,
                                      18))
                    return true;
            }
            return false;
        }

        // GroundPadding06_1..4: so como base/pedestal discreto
        // sob montanha de fundo (longe de casa/estrada), na
        // escala nativa (peca chata: altura-alvo distorceria a
        // largura). Sem montanha do pacote, nao entra.
        void TentarPaddingPacote(Vector3 p, float giro)
        {
            string nome = "GroundPadding06_" +
                (1 + rodizioPaddingPacote % 4);
            rodizioPaddingPacote++;
            Vector3 basePad = p;
            basePad.y = -0.15f;
            TentarPacoteContado(nome, basePad, 0f, giro, null, 3);
        }

        void LogPacote()
        {
            List<string> nomes = new List<string>(contagemPacote.Keys);
            nomes.Sort();
            string detalhe = "";
            foreach (string nome in nomes)
                detalhe += (detalhe.Length > 0 ? ", " : "") + nome +
                           " x" + contagemPacote[nome];
            List<string> ausentes = new List<string>();
            foreach (KeyValuePair<string, bool> par in existePacote)
                if (!par.Value) ausentes.Add(par.Key);
            ausentes.Sort();
            Debug.Log("[Quest] pacotes de modelos (Lote 17): " +
                      objetosPacote + " objetos (teto " +
                      TetoObjetosPacote + ")" +
                      (detalhe.Length > 0
                          ? ": " + detalhe
                          : "; nenhum entrou, provisorio mantido") +
                      (ausentes.Count > 0
                          ? ". Sem prefab (provisorio): " +
                            string.Join(", ", ausentes.ToArray())
                          : ""));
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
            if (cameraPrincipal == null ||
                !cameraPrincipal.isActiveAndEnabled)
                cameraPrincipal = Camera.main;
            Camera cam = cameraPrincipal;
            if (cam == null) return;
            AtualizarAmbiente(cam);
            Quaternion rot = cam.transform.rotation;
            if (rotulos.Count != ultimoTotalRotulos ||
                Quaternion.Angle(rot, ultimaRotacaoRotulos) > 0.01f)
            {
                ultimaRotacaoRotulos = rot;
                ultimoTotalRotulos = rotulos.Count;
                for (int i = 0; i < rotulos.Count; i++)
                    if (rotulos[i] != null)
                        rotulos[i].transform.rotation = rot;
            }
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
                if (i < aguaTemBaseMap.Count && aguaTemBaseMap[i])
                    mat.SetTextureOffset("_BaseMap", offset);
            }
        }

        // Confere o grafo inteiro antes de construir qualquer
        // geometria: um mapa.json truncado/trocado nao pode virar
        // tabuleiro quebrado nem estourar indice de regiao no meio
        // da construcao. So estrutura (nada de regra de jogo): ids
        // na ordem do indice (o codigo le Casas[id]), regiao 0..6,
        // tipo conhecido, posicao finita, vizinhos existentes, sem
        // auto-ligacao/duplicado, simetricos, nenhuma casa isolada,
        // as 7 regioes presentes, casas essenciais (1 Vilarejo
        // Inicial, 5 subchefes um por regiao 1..5, 1 Portao, 1
        // ChefeFinal, 5 vilarejos locais por regiao 1..5) e tudo
        // alcancavel a partir da casa 0 seguindo os vizinhos (os
        // portoes travam a passagem no jogo, nao a ligacao).
        // Ancoras que o resto do codigo assume sem conferir: a
        // casa 0 E o Vilarejo Inicial na regiao 0 (spawn/retorno
        // de derrota pousam nela), Portao e ChefeFinal ficam na
        // regiao 6 (AcharCasa procura la), o ChefeFinal esta
        // alemPortao e o Portao nao (senao da p/ chegar ao chefe
        // sem as 5 chaves, ou nao da p/ chegar ao portao p/
        // abrir), alemPortao so existe na regiao 6, a unica
        // ligacao cruzando p/ alem do portao sai da casa do
        // Portao (sem atalho contornando as chaves), tudo antes
        // do portao e alcancavel sem cruzar p/ alem, e cada
        // vilarejo local tem indice 0..4 unico na regiao (indice
        // repetido = um vilarejo nunca libera e o subchefe nunca
        // destrava no 5/5).
        void ValidarMapa(List<string> erros)
        {
            if (Casas == null || Casas.Count == 0)
            {
                erros.Add("mapa.json sem nenhuma casa");
                return;
            }
            int[] casasPorRegiao = new int[7];
            int[] subchefePorRegiao = new int[7];
            int[] arenaPorRegiao = new int[7];
            int[] travessiaPorRegiao = new int[7];
            int[] vilarejoLocalPorRegiao = new int[7];
            bool[,] vilarejoLocalVisto = new bool[7, 5];
            int vilarejos = 0, portoes = 0, chefesFinais = 0;
            for (int i = 0; i < Casas.Count; i++)
            {
                CasaDados casa = Casas[i];
                if (casa == null)
                {
                    erros.Add("casa " + i + " vazia no mapa.json");
                    continue;
                }
                if (casa.id != i)
                    erros.Add("casa na posicao " + i + " tem id " +
                              casa.id + " (id tem que ser a posicao)");
                if (casa.regiao < 0 || casa.regiao > 6)
                    erros.Add("casa " + i + " com regiao invalida " +
                              casa.regiao);
                else
                    casasPorRegiao[casa.regiao]++;
                // Inicializado: com tipo null/vazio o && curto-
                // circuita antes do TryParse e tipo ficava sem
                // valor (CS0165, Safe Mode em 02/01). tipoOk
                // falso barra qualquer uso deste valor.
                TipoCasa tipo = TipoCasa.Neutra;
                // Auditoria 30/12: Enum.TryParse(null) lanca
                // excecao em vez de voltar false; casa sem o
                // campo tipo no JSON (tipo null) derrubava a
                // validacao inteira em vez de entrar na lista
                // de erros do mapa invalido.
                bool tipoOk = !string.IsNullOrEmpty(casa.tipo) &&
                              System.Enum.TryParse(casa.tipo, out tipo) &&
                              tipo.ToString() == casa.tipo;
                if (!tipoOk)
                    erros.Add("casa " + i + " com tipo desconhecido '" +
                              casa.tipo + "'");
                else if (tipo == TipoCasa.Vilarejo) vilarejos++;
                else if (tipo == TipoCasa.Portao) portoes++;
                else if (tipo == TipoCasa.ChefeFinal) chefesFinais++;
                else if (tipo == TipoCasa.Subchefe &&
                         casa.regiao >= 0 && casa.regiao <= 6)
                    subchefePorRegiao[casa.regiao]++;
                else if (tipo == TipoCasa.Arena &&
                         casa.regiao >= 0 && casa.regiao <= 6)
                    arenaPorRegiao[casa.regiao]++;
                else if (tipo == TipoCasa.VilarejoLocal &&
                         casa.regiao >= 0 && casa.regiao <= 6)
                    vilarejoLocalPorRegiao[casa.regiao]++;
                if (tipoOk && tipo == TipoCasa.Vilarejo &&
                    (i != 0 || casa.regiao != 0))
                    erros.Add("Vilarejo Inicial fora da casa 0/regiao " +
                              "0 (casa " + i + ", regiao " +
                              casa.regiao + ")");
                if (tipoOk && tipo == TipoCasa.Portao &&
                    (casa.regiao != 6 || casa.alemPortao))
                    erros.Add("Portao das 5 Chaves tem que ficar na " +
                              "regiao 6 e antes do portao (casa " + i +
                              ", regiao " + casa.regiao + ")");
                if (tipoOk && tipo == TipoCasa.ChefeFinal &&
                    (casa.regiao != 6 || !casa.alemPortao))
                    erros.Add("ChefeFinal tem que ficar na regiao 6 " +
                              "e alem do portao (casa " + i +
                              ", regiao " + casa.regiao + ")");
                if (tipoOk && tipo == TipoCasa.Subchefe &&
                    (casa.regiao < 1 || casa.regiao > 5))
                    erros.Add("subchefe fora das regioes 1..5 (casa " +
                              i + ", regiao " + casa.regiao + ")");
                if (tipoOk && tipo == TipoCasa.Arena &&
                    (casa.regiao < 1 || casa.regiao > 5))
                    erros.Add("arena fora das regioes 1..5 (casa " +
                              i + ", regiao " + casa.regiao + ")");
                if (tipoOk && tipo == TipoCasa.VilarejoLocal)
                {
                    if (casa.regiao < 1 || casa.regiao > 5 ||
                        casa.vilarejo < 0 || casa.vilarejo > 4)
                        erros.Add("vilarejo local com regiao/indice " +
                                  "invalidos (casa " + i + ", regiao " +
                                  casa.regiao + ", vilarejo " +
                                  casa.vilarejo + ")");
                    else if (vilarejoLocalVisto[casa.regiao,
                                                 casa.vilarejo])
                        erros.Add("vilarejo local repetido na regiao " +
                                  casa.regiao + " indice " +
                                  casa.vilarejo + " (casa " + i + ")");
                    else
                        vilarejoLocalVisto[casa.regiao,
                                           casa.vilarejo] = true;
                }
                else if (casa.vilarejo != -1)
                    erros.Add("casa " + i + " nao e vilarejo local " +
                              "mas tem vilarejo " + casa.vilarejo +
                              " (esperado -1)");
                if (casa.alemPortao && casa.regiao != 6)
                    erros.Add("casa " + i + " alem do portao fora " +
                              "da regiao 6 (regiao " + casa.regiao +
                              ")");
                if (casa.nivel < 1)
                    erros.Add("casa " + i + " com nivel invalido " +
                              casa.nivel);
                if (float.IsNaN(casa.x) || float.IsInfinity(casa.x) ||
                    float.IsNaN(casa.z) || float.IsInfinity(casa.z))
                    erros.Add("casa " + i + " com posicao invalida");
                if (casa.vizinhos == null || casa.vizinhos.Count == 0)
                {
                    erros.Add("casa " + i + " sem vizinhos (isolada)");
                    continue;
                }
                for (int v = 0; v < casa.vizinhos.Count; v++)
                {
                    int vizinho = casa.vizinhos[v];
                    if (vizinho == i)
                        erros.Add("casa " + i + " ligada nela mesma");
                    else if (vizinho < 0 || vizinho >= Casas.Count)
                        erros.Add("casa " + i + " aponta para vizinho " +
                                  "inexistente " + vizinho);
                    else if (casa.vizinhos.IndexOf(vizinho) != v)
                        erros.Add("casa " + i + " repete o vizinho " +
                                  vizinho);
                    else if (Casas[vizinho] == null ||
                             Casas[vizinho].vizinhos == null ||
                             !Casas[vizinho].vizinhos.Contains(i))
                        erros.Add("ligacao de mao unica entre as casas " +
                                  i + " e " + vizinho);
                    // A unica travessia p/ alem do portao sai da
                    // casa do Portao: outra ligacao cruzando seria
                    // atalho p/ o ChefeFinal sem as 5 chaves.
                    if (vizinho > i && vizinho < Casas.Count &&
                        Casas[vizinho] != null &&
                        casa.alemPortao != Casas[vizinho].alemPortao &&
                        casa.tipo != "Portao" &&
                        Casas[vizinho].tipo != "Portao")
                        erros.Add("ligacao entre as casas " + i +
                                  " e " + vizinho + " contorna o " +
                                  "Portao das 5 Chaves");
                    // Travessia vilarejo->regiao: CriarPortoesRegiao
                    // assume UMA por regiao (a grade e guardada por
                    // regiao; uma segunda travessia deixaria a
                    // primeira grade orfa, fechada p/ sempre).
                    if (casa.regiao == 0 && vizinho >= 0 &&
                        vizinho < Casas.Count &&
                        Casas[vizinho] != null &&
                        Casas[vizinho].regiao >= 1 &&
                        Casas[vizinho].regiao <= 5)
                        travessiaPorRegiao[Casas[vizinho].regiao]++;
                }
            }
            CasaDados inicial = Casas[0];
            if (inicial == null || inicial.tipo != "Vilarejo" ||
                inicial.regiao != 0)
                erros.Add("casa 0 tem que ser o Vilarejo Inicial na " +
                          "regiao 0 (spawn e retorno de derrota " +
                          "pousam nela)");
            for (int regiao = 0; regiao <= 6; regiao++)
                if (casasPorRegiao[regiao] == 0)
                    erros.Add("regiao " + regiao + " sem nenhuma casa");
            if (vilarejos != 1)
                erros.Add("esperado 1 Vilarejo Inicial, achados " +
                          vilarejos);
            if (portoes != 1)
                erros.Add("esperado 1 Portao das 5 Chaves, achados " +
                          portoes);
            if (chefesFinais != 1)
                erros.Add("esperado 1 ChefeFinal, achados " +
                          chefesFinais);
            for (int regiao = 1; regiao <= 5; regiao++)
            {
                if (subchefePorRegiao[regiao] != 1)
                    erros.Add("regiao " + regiao + " com " +
                              subchefePorRegiao[regiao] +
                              " subchefe(s), esperado 1");
                if (vilarejoLocalPorRegiao[regiao] != 5)
                    erros.Add("regiao " + regiao + " com " +
                              vilarejoLocalPorRegiao[regiao] +
                              " vilarejo(s) local(is), esperado 5");
                if (arenaPorRegiao[regiao] != 1)
                    erros.Add("regiao " + regiao + " com " +
                              arenaPorRegiao[regiao] +
                              " arena(s), esperado 1");
                if (travessiaPorRegiao[regiao] != 1)
                    erros.Add("regiao " + regiao + " com " +
                              travessiaPorRegiao[regiao] +
                              " travessia(s) do vilarejo, esperado 1");
            }
            // Conectividade a partir do Vilarejo Inicial (casa 0).
            if (Casas[0] != null && Casas[0].vizinhos != null)
            {
                bool[] alcancada = new bool[Casas.Count];
                List<int> pilha = new List<int> { 0 };
                alcancada[0] = true;
                int total = 0;
                while (pilha.Count > 0)
                {
                    int atual = pilha[pilha.Count - 1];
                    pilha.RemoveAt(pilha.Count - 1);
                    total++;
                    CasaDados casa = Casas[atual];
                    if (casa == null || casa.vizinhos == null) continue;
                    foreach (int vizinho in casa.vizinhos)
                    {
                        if (vizinho < 0 || vizinho >= Casas.Count ||
                            alcancada[vizinho]) continue;
                        alcancada[vizinho] = true;
                        pilha.Add(vizinho);
                    }
                }
                if (total < Casas.Count)
                    erros.Add((Casas.Count - total) + " casa(s) sem " +
                              "caminho ate o Vilarejo Inicial");
                // Antes do portao fechado: tudo que nao esta alem
                // dele (o Portao incluido) tem que ser alcancavel
                // sem cruzar p/ alem, senao o jogador nunca chega
                // a porta p/ abrir com as 5 chaves.
                int antesDoPortao = 0;
                foreach (CasaDados casa in Casas)
                    if (casa != null && !casa.alemPortao)
                        antesDoPortao++;
                bool[] alcancadaAntes = new bool[Casas.Count];
                List<int> pilhaAntes = new List<int>();
                if (!Casas[0].alemPortao)
                {
                    alcancadaAntes[0] = true;
                    pilhaAntes.Add(0);
                }
                int totalAntes = 0;
                while (pilhaAntes.Count > 0)
                {
                    int atual = pilhaAntes[pilhaAntes.Count - 1];
                    pilhaAntes.RemoveAt(pilhaAntes.Count - 1);
                    totalAntes++;
                    CasaDados casa = Casas[atual];
                    if (casa == null || casa.vizinhos == null) continue;
                    foreach (int vizinho in casa.vizinhos)
                    {
                        if (vizinho < 0 || vizinho >= Casas.Count ||
                            alcancadaAntes[vizinho] ||
                            Casas[vizinho] == null ||
                            Casas[vizinho].alemPortao) continue;
                        alcancadaAntes[vizinho] = true;
                        pilhaAntes.Add(vizinho);
                    }
                }
                if (totalAntes < antesDoPortao)
                    erros.Add((antesDoPortao - totalAntes) +
                              " casa(s) antes do Portao sem caminho " +
                              "sem cruzar p/ alem dele");
            }
        }

        public void Construir()
        {
            pontosDecoracao.Clear();
            pontosOasis.Clear();
            pontosVilaOcupados.Clear();
            entradasVerdesLote19 = 0;
            evitarDecoracao.Clear();
            evitarDecoracaoPreparado = false;
            primitivosDecoracao = 0;
            gruposDecoracao = 0;
            detalhesDecoracao = 0;
            objetosPacote = 0;
            rodizioPedraPacote = 0;
            rodizioPaddingPacote = 0;
            contagemPacote.Clear();
            raizMapa = new GameObject("Mapa").transform;
            raizMapa.SetParent(transform, false);

            TextAsset texto = Resources.Load<TextAsset>("Mapa/mapa");
            List<string> errosMapa = new List<string>();
            if (texto == null)
            {
                errosMapa.Add("mapa.json nao encontrado em " +
                              "Resources/Mapa (confira se a pasta " +
                              "Assets/Resources/Mapa veio junto)");
            }
            else
            {
                try
                {
                    MapaDados dados =
                        JsonUtility.FromJson<MapaDados>(texto.text);
                    if (dados != null && dados.casas != null)
                        Casas = dados.casas;
                }
                catch (System.Exception e)
                {
                    errosMapa.Add("mapa.json ilegivel: " + e.Message);
                }
            }
            if (errosMapa.Count == 0)
                ValidarMapa(errosMapa);
            MapaValido = errosMapa.Count == 0;
            if (!MapaValido)
            {
                ErroMapa = errosMapa[0];
                for (int i = 0; i < errosMapa.Count && i < 8; i++)
                    Debug.LogError("[Quest for Her] mapa invalido: " +
                                   errosMapa[i]);
                if (errosMapa.Count > 8)
                    Debug.LogError("[Quest for Her] mapa invalido: e " +
                                   "mais " + (errosMapa.Count - 8) +
                                   " problema(s).");
                // Fundo visual da tela de titulo; o jogo nao comeca
                // com este tabuleiro (ver MapaValido acima).
                Casas = new List<CasaDados>
                {
                    new CasaDados
                    {
                        id = 0, regiao = 0, tipo = "Vilarejo", x = 0,
                        z = 0, nivel = 1, rotulo = "Vilarejo Inicial"
                    }
                };
            }
            else
            {
                int trechos = 0;
                foreach (CasaDados casa in Casas)
                    trechos += casa.vizinhos.Count;
                Debug.Log("[Quest for Her] mapa.json validado: " +
                          Casas.Count + " casas, " + (trechos / 2) +
                          " trechos, 7 regioes, tudo conectado a " +
                          "partir do Vilarejo Inicial.");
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
            PrepararIlhas();
            CriarLuzECeu();
            CriarClima();
            CriarTerrenos();
            CriarCaminhosECasas();
            CriarPortoesRegiao();
            CriarVilarejo();
            CriarPontosDeInteresse();
            CriarDecoracoes();
            CriarDetalhesChao();
            LogPacote();
            // Prova no Console das ilhas flutuantes (Lote 15): se
            // algo sumir, a foto do Console diz quantas nasceram.
            Debug.Log("[Quest for Her] Ilhas flutuantes: " + ilhas.Count +
                      " ilhas, " + nuvensIlhas + " nuvens, " +
                      ilhotasIlhas + " ilhotas, pontes " + pontesVazio +
                      " vazio/" + pontesRio + " rio/" + pontesIlhas +
                      " ilhas, objetos novos " + objetosIlhas +
                      " (teto " + TetoObjetosIlhas +
                      "), sem chao continuo");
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
                           cam.transform.forward * 44.5f; // Lote 14: camera recuada, foco do clima acompanha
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
                                float brilho = 0.07f)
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
                        float brilho = 0.07f,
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
            // Pedido dele (29/12): em vez de ilhas flutuando no
            // vazio, MAR em tudo ao redor -- um disco unico de
            // agua animada (mesmo mecanismo do mar das Ilhas,
            // 1 objeto/material, custo Xbox ~zero) bem abaixo do
            // topo (Y=-14), cobrindo entre e alem das regioes.
            // O corpo de rocha de cada ilha entra na agua como
            // encosta; topo/casas/estradas/pontes nao mudam.
            GameObject marGeral = DiscoTextura(
                new Vector3(0f, -14.1f, 0f), 1050f, 0.16f, "agua",
                new Color(0.62f, 0.86f, 1f), 26f, 0.08f, null, 0.8f);
            marGeral.name = "MarGeral";
            RegistrarAgua(marGeral, 0.006f);
            // Cada topo abaixo e a tampa da sua ilha; o corpo de
            // rocha em camadas nasce em CriarCorposIlhas.
            GameObject mar = DiscoTextura(CentroIlhas, 76f * EscalaMapa,
                                          0.06f, "agua", Color.white, 14f,
                                          0f, null, 0.8f);
            RegistrarAgua(mar, 0.010f);
            DiscoBioma(CentroVulcao, "rocha_vulcao", Color.white,
                       144f * EscalaMapa, 160f * EscalaMapa, 0.85f,
                       "lava_emissivo", 0.07f,
                       new Color(0.34f, 0.24f, 0.20f));
            DiscoBioma(CentroDeserto, "areia_deserto", Color.white,
                       144f * EscalaMapa, 160f * EscalaMapa, 0f, null,
                       0.07f, new Color(0.78f, 0.62f, 0.38f));
            DiscoBioma(CentroFloresta, "grama_floresta", Color.white,
                       144f * EscalaMapa, 160f * EscalaMapa, 0f, null,
                       0.07f, new Color(0.18f, 0.42f, 0.22f));
            DiscoBioma(CentroGelo, "neve_gelo", Color.white,
                       144f * EscalaMapa, 160f * EscalaMapa, 0f, null, 0.25f,
                       new Color(0.62f, 0.78f, 0.95f));
            // Praca do Portao em calcamento (28/12): pedra_caminho
            // e textura de estrada (meio-fio nas laterais) e no
            // disco virava faixas a cada 8 m; calcamento e placa
            // de praca, sem faixa. Tint roxo das Sombras mantido.
            // Estrada de pedra (Vulcao/Gelo/Sombras) nao muda.
            DiscoTextura(NoMapa(0f, 116f), 17f * EscalaMapa, 0.16f,
                         "calcamento", new Color(0.85f, 0.80f, 0.95f), 8f);
            DiscoBioma(CentroSombras, "sombras", Color.white,
                       104f * EscalaMapa, 132f * EscalaMapa, 0.7f,
                       "sombras_emissivo", 0.07f,
                       new Color(0.26f, 0.20f, 0.48f));
            // Vila central: aro da ilha abracando o rio (topo em
            // Y=-0,02, sob a margem do rio) + campo verde proprio
            DiscoTextura(Vector3.zero, 73.2f * EscalaMapa, 0.04f,
                         "grama_vila", new Color(0.74f, 0.82f, 0.62f));
            objetosIlhas++;
            DiscoTextura(Vector3.zero, 68f * EscalaMapa, 0.10f, "grama_vila",
                         new Color(0.82f, 0.89f, 0.72f));
            DiscoTextura(Vector3.zero, 61f * EscalaMapa, 0.16f, "grama_vila",
                         new Color(0.99f, 1.00f, 0.90f), 9f);
            CriarRio();
            // Ilhas (areia clara + grama) sobre o mar
            for (int i = 0; i < IlhasCentros.Length; i++)
            {
                DiscoTextura(IlhasCentros[i], IlhasRaios[i], 0.22f,
                             "areia_clara", Color.white);
                DiscoTextura(IlhasCentros[i], IlhasRaios[i] * 0.80f, 0.30f,
                             "grama_vila", new Color(0.98f, 1.00f, 0.88f), 9f);
            }
            // Redemoinho ao sul das Ilhas (Lote 15: recolhido p/
            // dentro do disco do mar; em (40,-258) ele vazava da
            // borda da ilha e flutuaria sobre o vazio)
            for (int i = 0; i < 3; i++)
            {
                GameObject redemoinho = DiscoTextura(
                    NoMapa(30f, -246f) + new Vector3(0f, 0.02f + i * 0.02f, 0f),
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
                pontosOasis.Add(p);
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
            // Corpos das ilhas flutuantes + nuvens + ilhotas
            CriarCorposIlhas();
            CriarAguaPacote();
        }

        // Lote 16: agua do pacote onde nao cobre estrada/casa.
        // Waterfall01 na borda da ilha (Floresta e Ilhas), caindo
        // p/ o vazio: busca deterministica de angulo com centro
        // a mais de 22 m de qualquer casa/trecho (simulado no
        // mapa.json: Floresta 34,1 m, Ilhas 24,6 m de estrada).
        // Shore01 dentro do mar das Ilhas, centro a mais de 20 m
        // de casa/estrada (simulado 20,7 m), escala nativa.
        // Ocean so como fundo ao sul das Ilhas, 20 m abaixo do
        // nivel do mapa e 34,6 m da casa mais perto em X/Z.
        // RiverE02 vai nas ilhotas decorativas (CriarIlhotas).
        // Ponto que entrou fica registrado em pontosDecoracao
        // p/ a decoracao nao nascer em cima depois.
        void CriarAguaPacote()
        {
            IlhaDef floresta = IlhaDaRegiao(4);
            if (floresta != null)
            {
                for (int k = 0; k < 72; k++)
                {
                    float ang = -0.6f + k * Mathf.PI / 36f;
                    Vector3 pos = floresta.centro +
                        (floresta.eixoCurto *
                             (Mathf.Cos(ang) * floresta.raioCurto) +
                         floresta.eixoLongo *
                             (Mathf.Sin(ang) * floresta.raioLongo)) *
                        0.98f;
                    pos.y = 0f;
                    if (DistanciaDosCaminhos(pos) <= 22f ||
                        !LongeDasCasas(pos, 22f))
                        continue;
                    Vector3 dir = pos - floresta.centro;
                    dir.y = 0f;
                    float rotY = Mathf.Atan2(dir.x, dir.z) *
                                 Mathf.Rad2Deg;
                    pos.y = -8.5f;
                    if (TentarPacoteContado("Waterfall01", pos, 10.5f,
                            rotY, null, 2) != null)
                        pontosDecoracao.Add(
                            new Vector3(pos.x, 7f, pos.z));
                    break;
                }
            }
            for (int k = 0; k < 72; k++)
            {
                float ang = -Mathf.PI * 0.5f + k * Mathf.PI / 36f;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f,
                                          Mathf.Sin(ang));
                Vector3 pos = CentroIlhas +
                              dir * (76f * EscalaMapa * 0.98f);
                if (DistanciaDosCaminhos(pos) <= 22f ||
                    !LongeDasCasas(pos, 22f))
                    continue;
                float rotY = Mathf.Atan2(dir.x, dir.z) *
                             Mathf.Rad2Deg;
                pos.y = -8f;
                if (TentarPacoteContado("Waterfall01", pos, 9.5f,
                        rotY, null, 2) != null)
                    pontosDecoracao.Add(
                        new Vector3(pos.x, 7f, pos.z));
                break;
            }
            for (int k = 0; k < 72; k++)
            {
                float ang = Mathf.PI * 0.75f + k * Mathf.PI / 36f;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f,
                                          Mathf.Sin(ang));
                Vector3 pos = CentroIlhas + dir * 112f;
                if (DistanciaDosCaminhos(pos) <= 20f ||
                    !LongeDasCasas(pos, 20f))
                    continue;
                float rotY = Mathf.Atan2(dir.x, dir.z) *
                             Mathf.Rad2Deg;
                pos.y = 0.12f;
                if (TentarPacoteContado("Shore01", pos, 0f, rotY,
                        null, 2) != null)
                    pontosDecoracao.Add(
                        new Vector3(pos.x, 8f, pos.z));
                break;
            }
            TentarPacoteContado("Ocean", new Vector3(0f, -20f, -480f),
                                0f, 0f, null, 1);
        }

        // ---------------- corpo da ilha (Lote 15) ----------------
        // Malha por codigo economica: aneis em camadas sob a
        // pegada do topo, escala afunilando ate a ponta, ruido
        // angular deterministico crescendo com a profundidade
        // (o anel do topo e exato, p/ casar com o disco/elipse).
        // Facetas planas (vertice duplicado por face) no estilo
        // low-poly da referencia; 56 lados x 8 camadas = 896
        // triangulos por ilha grande. UV: u em volta (repete a
        // textura de camadas), v do topo (0) a ponta (1).
        Mesh MalhaCorpoIlha(Vector3 centro, Vector3 eixoCurto,
                            Vector3 eixoLongo, float raioCurto,
                            float raioLongo, float profundidade,
                            int segmentos, float repeticoesU, float fase)
        {
            float[] fracao = { 0f, 0.045f, 0.14f, 0.30f, 0.50f,
                               0.72f, 0.88f, 1f };
            float[] escala = { 0.995f, 0.985f, 0.93f, 0.80f, 0.62f,
                               0.42f, 0.22f, 0.03f };
            float[] ruidoAmp = { 0f, 0.008f, 0.02f, 0.035f, 0.05f,
                                 0.065f, 0.08f, 0.10f };
            int camadas = fracao.Length;
            // Deslocamento suave do centro com a profundidade:
            // a ponta nao fica no eixo perfeito (max ~5% do raio,
            // bem dentro da pegada: nao invade a ilha vizinha).
            Vector3 desloc = new Vector3(
                Mathf.Sin(fase) * 0.05f * raioCurto, 0f,
                Mathf.Cos(fase * 1.3f) * 0.05f * raioCurto);
            var aneis = new Vector3[camadas][];
            for (int c = 0; c < camadas; c++)
            {
                aneis[c] = new Vector3[segmentos];
                Vector3 centroCamada = centro +
                    desloc * Mathf.Pow(fracao[c], 1.5f);
                float y = centro.y - 0.04f - fracao[c] * profundidade;
                for (int i = 0; i < segmentos; i++)
                {
                    float t = i * Mathf.PI * 2f / segmentos;
                    float ruido = 1f + ruidoAmp[c] * (
                        0.55f * Mathf.Sin(3f * t + fase) +
                        0.30f * Mathf.Sin(7f * t + fase * 1.7f) +
                        0.15f * Mathf.Sin(13f * t - fase));
                    Vector3 p = centroCamada +
                        eixoCurto * (Mathf.Cos(t) * raioCurto *
                                     escala[c] * ruido) +
                        eixoLongo * (Mathf.Sin(t) * raioLongo *
                                     escala[c] * ruido);
                    p.y = y;
                    aneis[c][i] = p;
                }
            }
            Vector3 ponta = centro + desloc;
            ponta.y = centro.y - 0.04f - profundidade * 1.05f;
            var vertices = new List<Vector3>();
            var normais = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangulos = new List<int>();
            for (int c = 0; c < camadas - 1; c++)
            {
                for (int i = 0; i < segmentos; i++)
                {
                    int j = (i + 1) % segmentos;
                    float u0 = i / (float)segmentos * repeticoesU;
                    float u1 = (i + 1) / (float)segmentos * repeticoesU;
                    AdicionarQuadIlha(vertices, normais, uvs, triangulos,
                        aneis[c][i], aneis[c][j],
                        aneis[c + 1][j], aneis[c + 1][i],
                        new Vector2(u0, fracao[c]),
                        new Vector2(u1, fracao[c]),
                        new Vector2(u1, fracao[c + 1]),
                        new Vector2(u0, fracao[c + 1]),
                        centro);
                }
            }
            int ultima = camadas - 1;
            for (int i = 0; i < segmentos; i++)
            {
                int j = (i + 1) % segmentos;
                float u0 = i / (float)segmentos * repeticoesU;
                float u1 = (i + 1) / (float)segmentos * repeticoesU;
                AdicionarTrianguloIlha(vertices, normais, uvs, triangulos,
                    aneis[ultima][i], aneis[ultima][j], ponta,
                    new Vector2(u0, 1f), new Vector2(u1, 1f),
                    new Vector2((u0 + u1) * 0.5f, 1.05f), centro);
            }
            var mesh = new Mesh();
            mesh.name = "CorpoIlha";
            mesh.SetVertices(vertices);
            mesh.SetNormals(normais);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangulos, 0);
            mesh.RecalculateBounds();
            malhasIlhas.Add(mesh);
            return mesh;
        }

        // Quad com faceta plana; a ordem dos triangulos e virada
        // se a normal apontar p/ dentro (robusto p/ qualquer
        // orientacao de eixo, sem depender de conta de mao).
        void AdicionarQuadIlha(List<Vector3> vertices,
                               List<Vector3> normais, List<Vector2> uvs,
                               List<int> triangulos,
                               Vector3 a, Vector3 b, Vector3 c, Vector3 d,
                               Vector2 uvA, Vector2 uvB, Vector2 uvC,
                               Vector2 uvD, Vector3 centro)
        {
            Vector3 normal = Vector3.Cross(b - a, d - a);
            Vector3 meio = (a + b + c + d) * 0.25f;
            Vector3 fora = meio - centro;
            fora.y = 0f;
            bool virar = Vector3.Dot(normal, fora) < 0f;
            if (normal.sqrMagnitude < 0.000001f) normal = Vector3.down;
            normal = normal.normalized * (virar ? -1f : 1f);
            int baseVertice = vertices.Count;
            vertices.Add(a); vertices.Add(b);
            vertices.Add(c); vertices.Add(d);
            for (int i = 0; i < 4; i++) normais.Add(normal);
            uvs.Add(uvA); uvs.Add(uvB); uvs.Add(uvC); uvs.Add(uvD);
            if (!virar)
            {
                triangulos.Add(baseVertice);
                triangulos.Add(baseVertice + 1);
                triangulos.Add(baseVertice + 2);
                triangulos.Add(baseVertice);
                triangulos.Add(baseVertice + 2);
                triangulos.Add(baseVertice + 3);
            }
            else
            {
                triangulos.Add(baseVertice);
                triangulos.Add(baseVertice + 2);
                triangulos.Add(baseVertice + 1);
                triangulos.Add(baseVertice);
                triangulos.Add(baseVertice + 3);
                triangulos.Add(baseVertice + 2);
            }
        }

        void AdicionarTrianguloIlha(List<Vector3> vertices,
                                    List<Vector3> normais,
                                    List<Vector2> uvs,
                                    List<int> triangulos,
                                    Vector3 a, Vector3 b, Vector3 c,
                                    Vector2 uvA, Vector2 uvB, Vector2 uvC,
                                    Vector3 centro)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            Vector3 meio = (a + b + c) / 3f;
            Vector3 fora = meio - centro;
            fora.y = 0f;
            bool virar = Vector3.Dot(normal, fora) < 0f;
            if (normal.sqrMagnitude < 0.000001f) normal = Vector3.down;
            normal = normal.normalized * (virar ? -1f : 1f);
            int baseVertice = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            for (int i = 0; i < 3; i++) normais.Add(normal);
            uvs.Add(uvA); uvs.Add(uvB); uvs.Add(uvC);
            if (!virar)
            {
                triangulos.Add(baseVertice);
                triangulos.Add(baseVertice + 1);
                triangulos.Add(baseVertice + 2);
            }
            else
            {
                triangulos.Add(baseVertice);
                triangulos.Add(baseVertice + 2);
                triangulos.Add(baseVertice + 1);
            }
        }

        // Ponta de rocha unitaria compartilhada (raio 1,
        // profundidade 1, topo em Y=0): ilhota, montanha de
        // fundo, plataforma de casa de ponte e terraco de marco
        // reusam a mesma malha so mudando escala/tint.
        Mesh MalhaPontaUnitaria()
        {
            if (malhaPontaUnitaria != null) return malhaPontaUnitaria;
            malhaPontaUnitaria = MalhaCorpoIlha(Vector3.zero,
                Vector3.right, Vector3.forward, 1f, 1f, 1f, 16, 3f, 0.7f);
            return malhaPontaUnitaria;
        }

        GameObject CriarPontaRocha(Vector3 pos, float raio,
                                   float profundidade, Color tint,
                                   string emissivo, float forcaEmissivo,
                                   string nome)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(raizMapa, false);
            // O anel do topo da malha unitaria fica em Y=-0,04 e a
            // escala multiplica isso: compensa p/ o anel pousar
            // um pouco acima de pos, dentro do disco/base que a
            // ponta apoia (sem fresta visivel de lado).
            go.transform.localPosition = pos +
                new Vector3(0f, 0.04f * profundidade + 0.15f, 0f);
            go.transform.localScale =
                new Vector3(raio, profundidade, raio);
            MeshFilter filtro = go.AddComponent<MeshFilter>();
            filtro.sharedMesh = MalhaPontaUnitaria();
            MeshRenderer render = go.AddComponent<MeshRenderer>();
            Material mat = ModelosQuest.MatTextura("camadas_ilha",
                Vector2.one, tint, forcaEmissivo, emissivo, 0.05f);
            if (mat != null) render.sharedMaterial = mat;
            render.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            objetosIlhas++;
            return go;
        }

        // Nuvem low-poly compartilhada: 4 lobos achatados numa
        // malha so (~360 triangulos), material claro com um
        // pouco de emissivo p/ ler branca mesmo na sombra.
        Mesh MalhaNuvem()
        {
            if (malhaNuvem != null) return malhaNuvem;
            Vector3[] lobos =
            {
                new Vector3(0f, 0f, 0f), new Vector3(-0.55f, -0.08f, 0.10f),
                new Vector3(0.55f, -0.05f, -0.08f),
                new Vector3(0.05f, 0.16f, 0.28f)
            };
            float[] raios = { 1f, 0.62f, 0.68f, 0.55f };
            var vertices = new List<Vector3>();
            var normais = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangulos = new List<int>();
            const int lados = 10;
            const int aneis = 5;
            for (int l = 0; l < lobos.Length; l++)
            {
                int baseVertice = vertices.Count;
                for (int a = 0; a <= aneis; a++)
                {
                    float phi = a * Mathf.PI / aneis;
                    for (int i = 0; i <= lados; i++)
                    {
                        float t = i * Mathf.PI * 2f / lados;
                        Vector3 dir = new Vector3(
                            Mathf.Sin(phi) * Mathf.Cos(t),
                            Mathf.Cos(phi),
                            Mathf.Sin(phi) * Mathf.Sin(t));
                        Vector3 p = lobos[l] + new Vector3(
                            dir.x * raios[l], dir.y * raios[l] * 0.42f,
                            dir.z * raios[l]);
                        vertices.Add(p);
                        Vector3 n = new Vector3(dir.x, dir.y * 2.2f, dir.z);
                        normais.Add(n.sqrMagnitude > 0.0001f
                            ? n.normalized : Vector3.up);
                        uvs.Add(new Vector2(i / (float)lados,
                                            a / (float)aneis));
                    }
                }
                for (int a = 0; a < aneis; a++)
                {
                    for (int i = 0; i < lados; i++)
                    {
                        int v0 = baseVertice + a * (lados + 1) + i;
                        int v1 = v0 + 1;
                        int v2 = v0 + lados + 1;
                        int v3 = v2 + 1;
                        triangulos.Add(v0); triangulos.Add(v2);
                        triangulos.Add(v1);
                        triangulos.Add(v1); triangulos.Add(v2);
                        triangulos.Add(v3);
                    }
                }
            }
            var mesh = new Mesh();
            mesh.name = "NuvemIlha";
            mesh.SetVertices(vertices);
            mesh.SetNormals(normais);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangulos, 0);
            mesh.RecalculateBounds();
            malhasIlhas.Add(mesh);
            malhaNuvem = mesh;
            return mesh;
        }

        void CriarNuvem(Vector3 pos, Vector3 escala, float giroY,
                        Color cor)
        {
            if (objetosIlhas >= TetoObjetosIlhas) return;
            var go = new GameObject("Nuvem");
            go.transform.SetParent(raizMapa, false);
            go.transform.localPosition = pos;
            go.transform.localScale = escala;
            go.transform.localRotation = Quaternion.Euler(0f, giroY, 0f);
            MeshFilter filtro = go.AddComponent<MeshFilter>();
            filtro.sharedMesh = MalhaNuvem();
            MeshRenderer render = go.AddComponent<MeshRenderer>();
            Material mat = ModelosQuest.Mat(cor, 0.18f);
            if (mat != null) render.sharedMaterial = mat;
            render.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            objetosIlhas++;
            nuvensIlhas++;
        }

        Color CorNuvem(int regiao)
        {
            if (regiao == 1) return new Color(0.74f, 0.63f, 0.60f);
            if (regiao == 6) return new Color(0.64f, 0.60f, 0.80f);
            if (regiao == 5) return new Color(0.94f, 0.97f, 1f);
            return new Color(0.97f, 0.98f, 1f);
        }

        void CriarCorposIlhas()
        {
            for (int i = 0; i < ilhas.Count; i++)
            {
                IlhaDef ilha = ilhas[i];
                Mesh mesh = MalhaCorpoIlha(ilha.centro, ilha.eixoCurto,
                    ilha.eixoLongo, ilha.raioCurto, ilha.raioLongo,
                    ilha.profundidade, 56, 10f, ilha.regiao * 1.37f + 0.4f);
                var go = new GameObject("IlhaFlutuante" + ilha.regiao);
                go.transform.SetParent(raizMapa, false);
                MeshFilter filtro = go.AddComponent<MeshFilter>();
                filtro.sharedMesh = mesh;
                MeshRenderer render = go.AddComponent<MeshRenderer>();
                Material mat = ModelosQuest.MatTextura("camadas_ilha",
                    Vector2.one, ilha.tint, ilha.forcaEmissivo,
                    ilha.emissivo, 0.05f);
                if (mat != null) render.sharedMaterial = mat;
                // Corpo abaixo do topo: nao projeta sombra (a do
                // topo ja basta e o mapa de sombra e curto no Xbox)
                render.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                objetosIlhas++;
            }
            // 29/12: nuvens embaixo sairam -- com mar em tudo elas
            // ficariam sob a agua. Ilhotas decorativas ficam: o
            // topo delas nasce perto do nivel do mar (Y=-14) e
            // le como ilhazinha de verdade.
            CriarIlhotas();
        }

        // Ilhotas decorativas nos vaos entre biomas (posicoes
        // conferidas na simulacao: fora de toda pegada, longe de
        // trecho e de casa, abaixo do nivel do mapa p/ nao
        // parecerem lugar jogavel). Topo com a cara do bioma
        // vizinho e uma arvore/pinheiro reaproveitando a
        // decoracao existente.
        void CriarIlhotas()
        {
            // x, z do desenho, raio do desenho, altura do topo
            float[,] dados =
            {
                { -90f, -165f, 8f, -10f }, { 90f, -165f, 8f, -13f },
                { -90f, 165f, 8f, -12f }, { 90f, 165f, 8f, -9f },
                { 0f, -294f, 11f, -14f }, { 0f, 272f, 11f, -11f }
            };
            string[] texturas = { "areia_clara", "grama_floresta",
                                  "areia_deserto", "neve_gelo",
                                  "areia_clara", "sombras" };
            Color[] tints = { new Color(0.95f, 0.80f, 0.62f),
                              new Color(0.70f, 0.64f, 0.46f),
                              new Color(1.08f, 0.86f, 0.56f),
                              new Color(0.72f, 0.88f, 1.08f),
                              new Color(0.98f, 0.80f, 0.62f),
                              new Color(0.52f, 0.44f, 0.82f) };
            // Lote 16: ilhota do pacote (LM20/LM40RND/LM100RND em
            // rodizio) substitui disco+ponta+arvore provisorios
            // no mesmo ponto conferido do Lote 15 (casa/estrada a
            // 54 m ou mais, topo abaixo do nivel do mapa: nao e
            // lugar jogavel nem bloqueia travessia). A ilha
            // jogavel de cada regiao NAO muda. Altura-alvo 17 m
            // nas diagonais e 21 m nas pontas norte/sul, com a
            // base rebaixada p/ o topo ficar onde o disco ficava.
            string[] ilhotasPacote = { "LM20", "LM40RND", "LM100RND" };
            for (int i = 0; i < 6; i++)
            {
                if (objetosIlhas + 2 > TetoObjetosIlhas) return;
                Vector3 pos = NoMapa(dados[i, 0], dados[i, 1]);
                pos.y = dados[i, 3];
                float raio = dados[i, 2] * EscalaMapa;
                float alturaLm = i < 4 ? 17f : 21f;
                Vector3 baseLm = pos;
                baseLm.y = pos.y + 0.5f - alturaLm;
                if (TentarPacoteContado(ilhotasPacote[i % 3], baseLm,
                        alturaLm, i * 53f, null, 3) != null)
                {
                    ilhotasIlhas++;
                    objetosIlhas++;
                    continue;
                }
                DiscoTextura(pos, raio, 0.5f, texturas[i],
                             Color.white, 8f);
                objetosIlhas++;
                CriarPontaRocha(pos + new Vector3(0f, -0.1f, 0f),
                                raio * 0.98f, raio * 1.5f, tints[i],
                                i == 5 ? "sombras_emissivo" : null,
                                i == 5 ? 0.35f : 0f, "IlhotaPonta" + i);
                ilhotasIlhas++;
                Vector3 topo = pos + new Vector3(raio * 0.25f, 0.45f, 0f);
                if (i == 3)
                    PinheiroDecor(topo, 1.15f, PinheiroGelo[0], true);
                else if (i == 2 || i == 4)
                    PalmeiraDecor(topo, 1f, i * 61f);
                else if (i == 5)
                    ArvoreMortaDecor(topo, 1.1f,
                                     new Color(0.20f, 0.16f, 0.30f), 40f);
                else
                    ArvoreFolhosaDecor(topo, 1.15f, FolhasVila[1],
                                       FolhasFloresta[1], i * 47f);
                // Lote 16: rio/margem do pacote so na ilhota
                // provisoria (topo conhecido, longe de estrada),
                // escala nativa, do lado oposto da arvore.
                Vector3 aguaIlhota = pos + new Vector3(
                    -raio * 0.38f, 0.55f, raio * 0.22f);
                if ((i == 0 || i == 1) &&
                    TentarPacoteContado("RiverE02", aguaIlhota, 0f,
                        i * 70f + 20f, null, 2) != null)
                    objetosIlhas++;
                else if (i == 4 &&
                    TentarPacoteContado("Shore01", aguaIlhota, 0f,
                        35f, null, 2) != null)
                    objetosIlhas++;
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

        // Lote 13 (foto-alvo do Edlu): casa da estrada NAO revela
        // o tipo -- sem icone, sem simbolo, sem cor por tipo nem
        // por bioma. O ponto e uma moeda dourada lisa em degraus,
        // igual nas 423 casas: base de bronze escuro, aro dourado
        // grosso, campo dourado fundo e centro em cupula clara.
        // Quem diz o tipo e o Examinar, nao a estrada.
        static readonly Color CorBaseCasa = new Color(0.38f, 0.24f, 0.11f);
        static readonly Color CorAroCasa = new Color(0.95f, 0.68f, 0.22f);
        static readonly Color CorCampoCasa = new Color(0.87f, 0.58f, 0.18f);
        static readonly Color CorCentroCasa = new Color(0.98f, 0.78f, 0.36f);
        // Lote 19 (pedido do Edlu): o ponto de andar onde DA
        // PARA ENTRAR no Vilarejo Inicial (casa central e as 6
        // saidas EntradaVilarejo) e verde-esmeralda com aro
        // dourado, inconfundivel contra a moeda dourada comum,
        // a estrada bege e a grama. E a unica cor por tipo: sem
        // icone e batalha/bau/evento seguem iguais (Lote 12).
        // Vilarejo local (chefe local, NAO entra) pega so a base
        // verde-escura, topo dourado igual ao resto.
        static readonly Color CorBaseEntrada =
            new Color(0.03f, 0.32f, 0.20f);
        static readonly Color CorCampoEntrada =
            new Color(0.04f, 0.62f, 0.36f);
        static readonly Color CorCentroEntrada =
            new Color(0.38f, 0.95f, 0.55f);

        void RegistrarPecaCasa(GameObject peca, int regiao, Color cor,
                               float emissivo)
        {
            if (peca == null) return;
            Renderer r = peca.GetComponent<Renderer>();
            if (r == null) return;
            discosCasa.Add(r);
            regioesDiscoCasa.Add(regiao);
            coresPecaCasa.Add(cor);
            emissivosPecaCasa.Add(emissivo);
        }

        // Bau da casa de bau (pedido do Edlu 24/12 a noite):
        // EM CIMA do ponto onde ele anda, um pouco maior, p/
        // saber que ali tem bau. Fica sobre o disco da casa,
        // 1,1 m atras do centro (+Z, lado oposto da camera,
        // que fica ao sul): o heroi pousa no centro com 2,6 m
        // e o bau de 1,9 m atras nao esconde ele, mas aparece
        // inteiro atras/ao lado da cabeca. Vale p/ o bau
        // dourado do pacote e p/ o Bau.fbx dele quando existir
        // (o dele manda). Sem collider, nunca bloqueia.
        bool CriarBauCasaSeExistir(CasaDados casa)
        {
            Vector3 pos = casa.Posicao + new Vector3(0f, 0f, 1.1f);
            float rotY = 180f; // frente p/ a camera (sul)
            GameObject modelo = ModelosQuest.TentarModelo(
                "Modelos3D/Decoracoes/Bau", 1.9f, "BauCasa" + casa.id);
            if (modelo == null)
            {
                return TentarPacoteContado(
                    "SM_Rewards_ChestGold", pos, 1.9f, rotY,
                    null, 80) != null;
            }
            modelo.transform.SetParent(raizMapa, false);
            modelo.transform.localPosition = pos;
            modelo.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            Collider[] colisores =
                modelo.GetComponentsInChildren<Collider>();
            for (int i = 0; i < colisores.Length; i++)
                Destroy(colisores[i]);
            return true;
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

        // ---------------- pontes (Lote 15) ----------------
        // Tipo do trecho: -1 estrada sobre a ilha, 0 ponte sobre
        // o vazio (inter-regiao ou corredor de entrada), 1 ponte
        // do rio, 2 ponte baixa das Ilhas sobre a agua. A regra
        // usa a pegada real das ilhas: se qualquer amostra do
        // trecho sai de toda ilha, ele e ponte -- entao nenhuma
        // estrada fica pendurada sobre o vazio e toda ligacao
        // inter-regiao vira ponte alinhada ao grafo.
        int TipoPonteTrecho(CasaDados casa, CasaDados destino)
        {
            bool ilhas = casa.regiao == 3 || destino.regiao == 3;
            bool foraDeIlha = false;
            for (int i = 0; i <= 4; i++)
            {
                Vector3 p = Vector3.Lerp(casa.Posicao, destino.Posicao,
                                         i * 0.25f);
                if (!SobreIlha(p)) foraDeIlha = true;
            }
            if (ilhas) return foraDeIlha ? 0 : 2;
            if (casa.regiao != destino.regiao) return 0;
            if (foraDeIlha) return 0;
            if (CruzaRio(casa.Posicao, destino.Posicao)) return 1;
            return -1;
        }

        // Tint das tabuas e cor da madeira por bioma de destino:
        // basalto escuro no Vulcao, madeira clara no Deserto,
        // esverdeada na Floresta, azulada no Gelo, roxa nas
        // Sombras. Materiais em cache do ModelosQuest.
        static readonly Color[] TintTabuaPonte =
        {
            Color.white, new Color(0.62f, 0.52f, 0.48f),
            new Color(1.05f, 0.92f, 0.72f), new Color(0.95f, 0.98f, 1f),
            new Color(0.82f, 0.88f, 0.70f), new Color(0.85f, 0.92f, 1.05f),
            new Color(0.72f, 0.64f, 0.92f)
        };
        static readonly Color[] CorMadeiraPonte =
        {
            new Color(0.48f, 0.35f, 0.21f), new Color(0.30f, 0.24f, 0.22f),
            new Color(0.62f, 0.47f, 0.30f), new Color(0.44f, 0.34f, 0.24f),
            new Color(0.38f, 0.34f, 0.22f), new Color(0.55f, 0.58f, 0.62f),
            new Color(0.34f, 0.28f, 0.48f)
        };

        // Ponte fundida numa malha so (1 objeto, 2 materiais:
        // tabuas com textura + madeira dos postes/vigas), em vez
        // de um primitivo por peca. Leito com a mesma largura e
        // topo da estrada (3,8 m, Y=0,28); corrimao dos dois
        // lados nas pontes de vazio/rio, so estacas nas das
        // Ilhas. Sem collider, como todo o mapa: o corrimao e
        // visual e nunca bloqueia o heroi (ele anda no centro).
        void CriarPonte(Vector3 a, Vector3 b, int tipo, int regiao)
        {
            Vector3 rumo = b - a;
            rumo.y = 0f;
            float comprimento = rumo.magnitude;
            if (comprimento < 0.01f) return;
            rumo /= comprimento;
            Vector3 lado = new Vector3(rumo.z, 0f, -rumo.x);
            var vertices = new List<Vector3>();
            var normais = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triTabuas = new List<int>();
            var triMadeira = new List<int>();
            // Leito de tabuas (pontas entram 0,6 m sob a juncao
            // das casas) + vigas laterais embaixo das bordas
            CaixaPonte(vertices, normais, uvs, triTabuas, a, rumo, lado,
                       comprimento * 0.5f, 0.105f, 0f,
                       comprimento + 1.2f, 0.35f, 3.8f, 0f, true);
            for (int s = -1; s <= 1; s += 2)
                CaixaPonte(vertices, normais, uvs, triMadeira, a, rumo,
                           lado, comprimento * 0.5f, -0.18f, 1.55f * s,
                           comprimento + 0.6f, 0.42f, 0.34f, 0f, false);
            if (tipo == 2)
            {
                // Ilhas: estacas so onde embaixo e agua (como antes)
                for (int i = 1; i <= 3; i++)
                {
                    float aoLongo = comprimento * i * 0.25f;
                    Vector3 ponto = a + rumo * aoLongo;
                    if (!SobreAguaIlhas(ponto)) continue;
                    for (int s = -1; s <= 1; s += 2)
                        CaixaPonte(vertices, normais, uvs, triMadeira, a,
                                   rumo, lado, aoLongo, -1.2f, 1.32f * s,
                                   0.30f, 3.2f, 0.30f, 0f, false);
                }
            }
            else
            {
                // Postes + corrimao alto e corda do meio
                int pares = Mathf.Clamp(
                    Mathf.RoundToInt(comprimento / 9f) + 1, 2, 7);
                for (int i = 0; i < pares; i++)
                {
                    float aoLongo = pares == 1 ? comprimento * 0.5f
                        : 1.2f + (comprimento - 2.4f) * i / (pares - 1);
                    for (int s = -1; s <= 1; s += 2)
                        CaixaPonte(vertices, normais, uvs, triMadeira, a,
                                   rumo, lado, aoLongo, 0.905f, 1.70f * s,
                                   0.22f, 1.25f, 0.22f, 0f, false);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    CaixaPonte(vertices, normais, uvs, triMadeira, a,
                               rumo, lado, comprimento * 0.5f, 1.52f,
                               1.70f * s, comprimento - 1.6f, 0.16f,
                               0.20f, 0f, false);
                    CaixaPonte(vertices, normais, uvs, triMadeira, a,
                               rumo, lado, comprimento * 0.5f, 0.92f,
                               1.70f * s, comprimento - 1.6f, 0.10f,
                               0.12f, 0f, false);
                }
                if (tipo == 1)
                {
                    // Rio: estacas descendo p/ a agua
                    for (int i = 1; i <= 2; i++)
                    {
                        float aoLongo = comprimento * i / 3f;
                        for (int s = -1; s <= 1; s += 2)
                            CaixaPonte(vertices, normais, uvs, triMadeira,
                                       a, rumo, lado, aoLongo, -0.9f,
                                       1.32f * s, 0.30f, 2.4f, 0.30f,
                                       0f, false);
                    }
                }
                else
                {
                    // Vazio: escoras em V invertido sob o leito e,
                    // em ponte longa, um pedaco de rocha flutuando
                    // sob o meio segurando as escoras
                    float x0 = comprimento * 0.28f;
                    float x1 = comprimento * 0.72f;
                    float xm = comprimento * 0.5f;
                    EscoraPonte(vertices, normais, uvs, triMadeira, a,
                                rumo, lado, x0, -0.35f, xm, -3.2f);
                    EscoraPonte(vertices, normais, uvs, triMadeira, a,
                                rumo, lado, x1, -0.35f, xm, -3.2f);
                    if (comprimento > 34f)
                    {
                        IlhaDef ilha = IlhaDaRegiao(regiao);
                        CriarPontaRocha(a + rumo * xm +
                                        new Vector3(0f, -3.3f, 0f),
                                        3.2f, 7f,
                                        ilha != null ? ilha.tint
                                                     : Color.white,
                                        ilha != null ? ilha.emissivo : null,
                                        ilha != null
                                            ? ilha.forcaEmissivo : 0f,
                                        "PonteRocha");
                    }
                }
            }
            var mesh = new Mesh();
            mesh.name = "Ponte";
            mesh.SetVertices(vertices);
            mesh.SetNormals(normais);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(triTabuas, 0);
            mesh.SetTriangles(triMadeira, 1);
            mesh.RecalculateBounds();
            malhasIlhas.Add(mesh);
            var go = new GameObject(tipo == 0 ? "PonteVazio"
                                    : tipo == 1 ? "PonteRio" : "PonteIlhas");
            go.transform.SetParent(raizMapa, false);
            MeshFilter filtro = go.AddComponent<MeshFilter>();
            filtro.sharedMesh = mesh;
            MeshRenderer render = go.AddComponent<MeshRenderer>();
            int r = Mathf.Clamp(regiao, 0, 6);
            Material matTabuas = ModelosQuest.MatTextura("madeira_ponte",
                Vector2.one, TintTabuaPonte[r], 0f, null, 0.2f);
            Material matMadeira = ModelosQuest.Mat(CorMadeiraPonte[r]);
            render.sharedMaterials = new[] { matTabuas, matMadeira };
            if (tipo == 0) pontesVazio++;
            else if (tipo == 1) pontesRio++;
            else pontesIlhas++;
        }

        // Escora diagonal sob o leito entre dois pontos (aoLongo,y)
        void EscoraPonte(List<Vector3> vertices, List<Vector3> normais,
                         List<Vector2> uvs, List<int> triangulos,
                         Vector3 a, Vector3 rumo, Vector3 lado,
                         float x0, float y0, float x1, float y1)
        {
            float dx = x1 - x0;
            float dy = y1 - y0;
            float comp = Mathf.Sqrt(dx * dx + dy * dy);
            float inclinacao = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            CaixaPonte(vertices, normais, uvs, triangulos, a, rumo, lado,
                       (x0 + x1) * 0.5f, (y0 + y1) * 0.5f, 0f,
                       comp, 0.28f, 0.28f, inclinacao, false);
        }

        // Caixa orientada pelo rumo da ponte (com inclinacao
        // opcional p/ escora), facetas planas. UV das tabuas:
        // u atravessa a largura uma vez, v repete a cada 6 m ao
        // longo -- mesma leitura da ponte antiga.
        void CaixaPonte(List<Vector3> vertices, List<Vector3> normais,
                        List<Vector2> uvs, List<int> triangulos,
                        Vector3 a, Vector3 rumo, Vector3 lado,
                        float aoLongo, float y, float atraves,
                        float comp, float altura, float larg,
                        float inclinacaoGraus, bool tabua)
        {
            float rad = inclinacaoGraus * Mathf.Deg2Rad;
            Vector3 dirComp = rumo * Mathf.Cos(rad) +
                              Vector3.up * Mathf.Sin(rad);
            Vector3 dirAltura = -rumo * Mathf.Sin(rad) +
                                Vector3.up * Mathf.Cos(rad);
            Vector3 centro = a + rumo * aoLongo + lado * atraves +
                             new Vector3(0f, y, 0f);
            // Cantos: bit0 = comp, bit1 = altura, bit2 = largura
            var cantos = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float sc = (i & 1) != 0 ? 0.5f : -0.5f;
                float sh = (i & 2) != 0 ? 0.5f : -0.5f;
                float sl = (i & 4) != 0 ? 0.5f : -0.5f;
                cantos[i] = centro + dirComp * (sc * comp) +
                            dirAltura * (sh * altura) +
                            lado * (sl * larg);
            }
            // Faces: 4 cantos em volta + normal p/ fora esperada
            int[,] faces =
            {
                { 2, 3, 7, 6 }, { 0, 4, 5, 1 }, { 4, 6, 7, 5 },
                { 0, 1, 3, 2 }, { 1, 5, 7, 3 }, { 0, 2, 6, 4 }
            };
            Vector3[] normaisFace =
            {
                dirAltura, -dirAltura, lado, -lado, dirComp, -dirComp
            };
            for (int f = 0; f < 6; f++)
            {
                Vector3 c0 = cantos[faces[f, 0]];
                Vector3 c1 = cantos[faces[f, 1]];
                Vector3 c2 = cantos[faces[f, 2]];
                Vector3 c3 = cantos[faces[f, 3]];
                Vector3 normal = Vector3.Cross(c1 - c0, c3 - c0);
                bool virar = Vector3.Dot(normal, normaisFace[f]) < 0f;
                normal = normaisFace[f];
                int baseVertice = vertices.Count;
                vertices.Add(c0); vertices.Add(c1);
                vertices.Add(c2); vertices.Add(c3);
                for (int i = 0; i < 4; i++) normais.Add(normal);
                for (int i = 0; i < 4; i++)
                {
                    if (!tabua)
                    {
                        uvs.Add(Vector2.zero);
                        continue;
                    }
                    Vector3 p = cantos[faces[f, i]];
                    float u = Vector3.Dot(p - a, lado) / 3.8f + 0.5f;
                    float v = Vector3.Dot(p - a, rumo) / 6f;
                    uvs.Add(new Vector2(u, v));
                }
                if (!virar)
                {
                    triangulos.Add(baseVertice);
                    triangulos.Add(baseVertice + 1);
                    triangulos.Add(baseVertice + 2);
                    triangulos.Add(baseVertice);
                    triangulos.Add(baseVertice + 2);
                    triangulos.Add(baseVertice + 3);
                }
                else
                {
                    triangulos.Add(baseVertice);
                    triangulos.Add(baseVertice + 2);
                    triangulos.Add(baseVertice + 1);
                    triangulos.Add(baseVertice);
                    triangulos.Add(baseVertice + 3);
                    triangulos.Add(baseVertice + 2);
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
                    // Lote 15: saiu da ilha, e ponte (vazio, rio
                    // ou agua das Ilhas); sobre a ilha, estrada
                    // igual a antes. Tint pelo bioma de destino.
                    int tipoPonte = TipoPonteTrecho(casa, Casa(vizinho));
                    if (tipoPonte >= 0)
                    {
                        int regiaoPonte = casa.regiao != 0
                            ? casa.regiao : Casa(vizinho).regiao;
                        CriarPonte(a, b, tipoPonte, regiaoPonte);
                        trechosPonte++;
                        continue;
                    }
                    int regiao = casa.regiao;
                    // Lote 7: estrada de terra/pedra ESTREITA (3,1 m,
                    // era 4,8 m sobre caixa de borda de 5,7 m -- as
                    // duas caixas retas se cruzando nas bifurcacoes
                    // eram o "tabuado" da foto). Sem caixa de borda
                    // nem acostamento: a borda definida vem da
                    // textura (meio-fio de pedra, Lote 13)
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
            int casasBau = 0;
            int baus3D = 0;
            int povoadosBaseVerde = 0;
            foreach (CasaDados casa in Casas)
            {
                TipoCasa tipo = casa.TipoEnum;
                // Lote 12: mesmo tamanho p/ toda casa (antes arena/
                // chefe/portao/vilarejo nasciam maiores e entregavam
                // o tipo). Marco grande atras e portao continuam.
                float raio = 1.95f;
                // Lote 13: moeda dourada em degraus, como a
                // foto-alvo, reaproveitando as mesmas 5 pecas de
                // antes (juncao + 4 degraus, nenhum objeto novo
                // p/ o Xbox; malha/material compartilhados, sem
                // projetar sombra). Conta do cilindro primitivo
                // (altura 2: topo = centro + escala y): juncao de
                // calcamento topo 0,26 (sob a estrada 0,28, cobre
                // as pontas na bifurcacao sem mostrar a faixa do
                // meio-fio atravessada), base de bronze topo 0,42,
                // aro dourado grosso topo 0,58, campo topo 0,70 e
                // centro em cupula lisa (esfera achatada) topo
                // 0,84 -- o heroi segue pousando em Y=0,82.
                // Aneis visiveis de cima: bronze 0,18 m, aro
                // 0,31 m, campo 0,41 m; sem icone/simbolo (Lote 12).
                // Lote 15: casa do corredor fora de toda ilha (12
                // no mapa atual) ganha plataforma de tabuas com
                // ponta de rocha embaixo -- a moeda pousa nela e
                // a ponte passa por cima, sem mudar a casa.
                if (!SobreIlha(casa.Posicao))
                {
                    int rPonte = Mathf.Clamp(casa.regiao, 0, 6);
                    ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder,
                        raizMapa, "PlataformaPonte" + casa.id,
                        casa.Posicao + new Vector3(0f, 0.02f, 0f),
                        new Vector3(7.2f, 0.14f, 7.2f), "madeira_ponte",
                        3.6f, TintTabuaPonte[rPonte], 0f, null, 0.2f,
                        Vector3.zero, false);
                    objetosIlhas++;
                    IlhaDef ilhaCasa = IlhaDaRegiao(casa.regiao);
                    CriarPontaRocha(casa.Posicao +
                                    new Vector3(0f, -0.1f, 0f),
                                    3.4f, 8f,
                                    ilhaCasa != null ? ilhaCasa.tint
                                                     : Color.white,
                                    ilhaCasa != null
                                        ? ilhaCasa.emissivo : null,
                                    ilhaCasa != null
                                        ? ilhaCasa.forcaEmissivo : 0f,
                                    "PlataformaPonta" + casa.id);
                }
                string texJuncao = TexturaCaminho(casa.regiao);
                Color tintJuncao = texJuncao == "pedra_caminho"
                    ? new Color(0.88f, 0.88f, 0.90f)
                    : new Color(0.96f, 0.88f, 0.76f);
                // Lote 19: entrada do vilarejo verde-esmeralda
                // (juncao vira halo verde-escuro em volta).
                // povoado local so a base verde, sem prometer
                // entrada que nao existe.
                bool entradaVila = tipo == TipoCasa.Vilarejo ||
                    tipo == TipoCasa.EntradaVilarejo;
                bool povoado = tipo == TipoCasa.VilarejoLocal;
                if (entradaVila)
                {
                    entradasVerdesLote19++;
                    tintJuncao = new Color(0.10f, 0.42f, 0.26f);
                }
                else if (povoado) povoadosBaseVerde++;
                Color corBase = entradaVila || povoado
                    ? CorBaseEntrada : CorBaseCasa;
                Color corCampo = entradaVila
                    ? CorCampoEntrada : CorCampoCasa;
                Color corCentro = entradaVila
                    ? CorCentroEntrada : CorCentroCasa;
                float emissivoCentro = entradaVila ? 0.38f : 0.08f;
                ModelosQuest.PrimitivoTextura(PrimitiveType.Cylinder, raizMapa,
                    "CasaJuncao" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.14f, 0f),
                    new Vector3((raio + 0.42f) * 2f, 0.12f,
                                (raio + 0.42f) * 2f),
                    "calcamento", 3.4f, tintJuncao, 0f, null, 0.04f,
                    Vector3.zero, false);
                RegistrarPecaCasa(ModelosQuest.Primitivo(
                    PrimitiveType.Cylinder, raizMapa,
                    "CasaBase" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.26f, 0f),
                    new Vector3(raio * 2.10f, 0.16f, raio * 2.10f),
                    corBase, 0.03f, Vector3.zero, false),
                    casa.regiao, corBase, 0.03f);
                RegistrarPecaCasa(ModelosQuest.Primitivo(
                    PrimitiveType.Cylinder, raizMapa,
                    "CasaAro" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.47f, 0f),
                    new Vector3(raio * 1.92f, 0.11f, raio * 1.92f),
                    CorAroCasa, 0.10f, Vector3.zero, false),
                    casa.regiao, CorAroCasa, 0.10f);
                RegistrarPecaCasa(ModelosQuest.Primitivo(
                    PrimitiveType.Cylinder, raizMapa, "Casa" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.61f, 0f),
                    new Vector3(raio * 1.60f, 0.09f, raio * 1.60f),
                    corCampo, entradaVila ? 0.22f : 0.06f,
                    Vector3.zero, false),
                    casa.regiao, corCampo,
                    entradaVila ? 0.22f : 0.06f);
                RegistrarPecaCasa(ModelosQuest.Primitivo(
                    PrimitiveType.Sphere, raizMapa,
                    "CasaCentro" + casa.id,
                    casa.Posicao + new Vector3(0f, 0.66f, 0f),
                    new Vector3(raio * 1.18f, 0.36f, raio * 1.18f),
                    corCentro, emissivoCentro, Vector3.zero, false),
                    casa.regiao, corCentro, emissivoCentro);
                // Lote 12: sem icone/simbolo/plaquinha sobre a casa
                // (nem imagem do kit, nem fallback 3D por codigo:
                // espadas, bau provisorio, estrela, bandeira e
                // coroa sairam). So o bau 3D futuro do Edlu entra,
                // e so se o FBX dele existir.
                if (tipo == TipoCasa.Bau)
                {
                    casasBau++;
                    if (CriarBauCasaSeExistir(casa)) baus3D++;
                }
            }
            // Prova no Console: moedas lisas e quantos baus 3D
            // entraram (0 ate o Edlu colocar Decoracoes/Bau.fbx).
            Debug.Log("[Quest for Her] Casas sem icone: " + Casas.Count +
                      " moedas douradas lisas, baus 3D " + baus3D +
                      "/" + casasBau);
            // Prova 1x do Lote 19: so os pontos verdes entram no
            // vilarejo, povoado local e so a base verde.
            Debug.Log("[Quest] lote 19 entrada do vilarejo: " +
                      entradasVerdesLote19 +
                      " pontos verde-esmeralda (central + saidas), " +
                      povoadosBaseVerde +
                      " povoados so com a base verde");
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
            // Lote 16: moldura do pacote (Gate01 nas regioes
            // impares, Gate03 nas pares, 9 m) so se o FBX do Edlu
            // nao existir; grade/cadeado/placa por codigo ficam
            // nos dois casos (e a grade que abre/fecha). Pai e a
            // raiz do mapa com a posicao/rumo do grupo, entao a
            // moldura nasce no mesmo lugar das torres provisorias.
            else if (TentarPacoteContado(
                         regiao % 2 == 1 ? "Gate01" : "Gate03",
                         meio, 9f, rotY, null, 3) != null)
            {
                // Moldura do pacote no lugar; nada a somar aqui.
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
            // Correcao 25/12 (foto do Edlu): telhado de
            // provisiorio no tom das casinhas de modelo
            // (marrom/terracota), nunca vermelho/azul liso
            // destoando do vilarejo.
            Color[] telhados =
            {
                new Color(0.45f, 0.26f, 0.16f), new Color(0.55f, 0.32f, 0.20f),
                new Color(0.38f, 0.24f, 0.18f), new Color(0.62f, 0.40f, 0.24f)
            };
            // Casa grande do heroi atras do ponto inicial.
            // Correcao 25/12: ela caia no provisiorio por
            // codigo (caixa bege, telhado vermelho liso) no
            // meio das casinhas bonitas de modelo. Ordem:
            // FBX futuro Marco_CasaHeroi (encaixe p/ pacote
            // da lista nova, quando o Edlu baixar) -> casa
            // medieval FREE maior que as vizinhas, frente p/
            // a praca (180 = p/ o centro, mesma convencao dos
            // marcos) -> casinha do pacote lote 17 ->
            // provisiorio refeito no estilo das vizinhas.
            Vector3 posCasaCentral = new Vector3(0f, 0f, 20f);
            if (!TentarMarco("Marco_CasaHeroi", 10f, posCasaCentral, 180f) &&
                TentarPacoteContado("Free_VilaCasa2", posCasaCentral,
                    9.5f, 180f, null, 6) == null &&
                !TentarPacoteRodizio(CasasVilaPacote, posCasaCentral,
                    8.5f, 180f, null, 48))
                ModelosQuest.Casa(raizMapa, posCasaCentral, 180f,
                    new Color(0.96f, 0.90f, 0.76f),
                    new Color(0.45f, 0.26f, 0.16f), 2.5f);
            // Sem plaquinha "Vilarejo Inicial" no mundo: na foto ela
            // aparecia minuscula sob o painel do HUD, duplicando o
            // nome que ja esta no topo da tela.

            // Lote 19: varias casinhas logo onde o jogo comeca
            // (aglomerado ao redor da praca central, na primeira
            // tela), mercado/poco/cerca/lampiao junto. O anel
            // longe encolhe p/ compensar no teto de objetos.
            pontosVilaOcupados.Add(new Vector3(0f, 5.5f, 20f));
            pontosVilaOcupados.Add(new Vector3(22f, 4f, 22f));
            CriarCasinhasInicio(telhados);
            CriarArcoEntradaCentral();
            // Pedido do Edlu (25/12): andando no mapa, o
            // vilarejo tem que parecer vilarejo o caminho
            // todo, nao so na praca. Bairros de casinhas no
            // miolo entre a praca e as saidas verdes.
            CriarRuasVilarejo(telhados);
            // Marcos dos pacotes FREE (kit medieval + animais):
            // predio com funcao no miolo, vida na praca. Ponto
            // conferido igual as casinhas; sem o zip, nada nasce
            // e o vilarejo dos lotes 17/19 continua igual.
            CriarMarcosFreeVilarejo();

            // Casinhas de telhado colorido em volta, fora das
            // estradas e das casas (anel entre a vila e o rio,
            // posicao testada contra caminho/casa, deterministico).
            var rngVila = new System.Random(13579);
            int casinhas = 0;
            // Anel longe encolhe (7 -> 3): as casinhas novas
            // ficam no miolo do vilarejo, onde ele anda, e
            // compensam o teto de objetos do pacote.
            for (int tentativa = 0; tentativa < 90 && casinhas < 3; tentativa++)
            {
                float rad = (float)rngVila.NextDouble() * Mathf.PI * 2f;
                float raioAnel = 96f + (float)rngVila.NextDouble() * 10f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * raioAnel, 0f,
                                          Mathf.Sin(rad) * raioAnel);
                if (!LongeDosCaminhos(pos, 8f) || !LongeDasCasas(pos, 9f) ||
                    !LongeDosOcupadosVila(pos, 5f))
                    continue;
                float rotY = Mathf.Atan2(-pos.x, -pos.z) * Mathf.Rad2Deg;
                // Lote 17: casa da VilaFantasia no mesmo ponto
                // do anel; sem modelo, a casinha por codigo.
                if (!TentarPacoteRodizio(CasasVilaPacote, pos,
                        6.0f + (float)rngVila.NextDouble() * 1.2f,
                        rotY, null, 40))
                    ModelosQuest.Casa(raizMapa, pos, rotY,
                        new Color(0.96f, 0.90f, 0.76f),
                        telhados[casinhas % telhados.Length],
                        1.55f + (float)rngVila.NextDouble() * 0.45f);
                pontosVilaOcupados.Add(new Vector3(pos.x, 4.2f, pos.z));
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
            // Barracas de mercado no anel, longe da estrada.
            // Lote 18: barraca do Mercado no mesmo ponto, de
            // frente p/ a praca, com 1 prop ao lado (barril,
            // caixa, cesta, jarro, saco em rodizio), sem o
            // modelo, a barraca por codigo de sempre.
            string[] propsBarraca =
            {
                "Mercado_Barrel", "Mercado_Crate1",
                "Mercado_Basket1", "Mercado_Jar1",
                "Mercado_BagOpened1"
            };
            float[] alturasPropBarraca =
                { 1.05f, 0.95f, 0.75f, 0.85f, 0.85f };
            int barracas = 0;
            for (int tentativa = 0; tentativa < 60 && barracas < 1; tentativa++)
            {
                float rad = (float)rngVila.NextDouble() * Mathf.PI * 2f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 100f, 0f,
                                          Mathf.Sin(rad) * 100f);
                if (!LongeDosCaminhos(pos, 7f) || !LongeDasCasas(pos, 8f) ||
                    !LongeDosOcupadosVila(pos, 4.5f))
                    continue;
                float giroBarraca = Mathf.Atan2(-pos.x, -pos.z) *
                                    Mathf.Rad2Deg;
                if (!TentarPacoteRodizio(BarracasMercadoPacote, pos,
                        3.4f, giroBarraca, null, 12))
                {
                    ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "Barraca",
                        pos + new Vector3(0f, 0.95f, 0f), new Vector3(3.6f, 1.9f, 2.4f),
                        new Color(0.72f, 0.54f, 0.35f));
                    ModelosQuest.Cone(raizMapa, "Toldo", pos + new Vector3(0f, 1.9f, 0f),
                        2.8f, 1.5f, telhados[barracas % telhados.Length], 4);
                }
                Vector3 ladoBarraca = new Vector3(
                    -Mathf.Sin(rad), 0f, Mathf.Cos(rad));
                Vector3 posProp = pos + ladoBarraca * 3.1f;
                if (LongeDosCaminhos(posProp, 3.5f) &&
                    LongeDasCasas(posProp, 4f))
                    TentarPacoteContado(
                        propsBarraca[barracas % propsBarraca.Length],
                        posProp,
                        alturasPropBarraca[
                            barracas % alturasPropBarraca.Length],
                        giroBarraca + 30f, null, 8);
                pontosVilaOcupados.Add(new Vector3(pos.x, 3.4f, pos.z));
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
                if (!LongeDosCaminhos(pos, 4.5f) || !LongeDasCasas(pos, 5f) ||
                    !LongeDosOcupadosVila(pos, 1.2f))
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
            for (int tentativa = 0; tentativa < 80 && cercas < 4; tentativa++)
            {
                float rad = (float)rngVila.NextDouble() * Mathf.PI * 2f;
                float raioCerca = 78f + (float)rngVila.NextDouble() * 26f;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * raioCerca, 0f,
                                          Mathf.Sin(rad) * raioCerca);
                if (!LongeDosCaminhos(pos, 6f) || !LongeDasCasas(pos, 7f) ||
                    !LongeDosOcupadosVila(pos, 2.6f))
                    continue;
                float giroCerca = (float)rngVila.NextDouble() * 360f;
                // Lote 18: cerca da VilaMedieval no mesmo
                // ponto, sem modelo, a cerca por codigo.
                if (TentarPacoteContado("Vila_SM_Fence_Wood_2m",
                        pos, 1.25f, giroCerca, null, 16) == null)
                    CriarCerca(pos, giroCerca);
                cercas++;
            }
            // Lote 18: props da praca/anel (poco, placa, banco,
            // mesa, balde, feno e carrocas do mercado) em
            // ponto conferido longe de estrada/casa, depois
            // dos sorteios que ja existiam p/ nao deslocar
            // casinha/barraca/lampiao/cerca de lugar. Sem o
            // modelo, nada nasce no lugar (praca continua).
            // Lote 19: poco e placa sairam daqui (poco fixo na
            // praca inicial, placa fixa em cada entrada verde).
            string[] propsVila =
            {
                "Vila_SM_Bench_Wood", "Vila_SM_Table_Wood",
                "Vila_SM_Bucket", "Vila_SM_Hay_Bale",
                "Mercado_Cart", "Mercado_Cart"
            };
            float[] alturasPropVila =
                { 1.05f, 1.1f, 0.65f, 1.25f, 1.9f, 1.9f };
            for (int i = 0; i < propsVila.Length; i++)
            {
                if (!PacoteExiste(propsVila[i])) continue;
                bool anel = propsVila[i].Contains("Hay") ||
                            propsVila[i].Contains("Cart");
                for (int tentativa = 0; tentativa < 60; tentativa++)
                {
                    float rad = (float)rngVila.NextDouble() *
                                Mathf.PI * 2f;
                    float raioProp = anel
                        ? 84f + (float)rngVila.NextDouble() * 18f
                        : 30f + (float)rngVila.NextDouble() * 16f;
                    Vector3 pos = new Vector3(
                        Mathf.Cos(rad) * raioProp, 0f,
                        Mathf.Sin(rad) * raioProp);
                    if (!LongeDosCaminhos(pos, 4.5f) ||
                        !LongeDasCasas(pos, 5f) ||
                        !LongeDosOcupadosVila(pos, 1.6f))
                        continue;
                    float giroProp = Mathf.Atan2(-pos.x, -pos.z) *
                                     Mathf.Rad2Deg;
                    TentarPacoteContado(propsVila[i], pos,
                        alturasPropVila[i], giroProp, null, 8);
                    break;
                }
            }
            // Lote 19: placa + lampiao verde ao lado de cada
            // saida verde, p/ ler de longe onde entra.
            CriarMarcosEntradaVilarejo();

            // Modelo trocavel opcional do vilarejo (centro decorativo)
            GameObject modelo = ModelosQuest.TentarModelo(
                "Modelos3D/Vilarejo/Vilarejo_Centro", 8f, "Vilarejo_Centro");
            if (modelo != null)
            {
                modelo.transform.SetParent(raizMapa, false);
                modelo.transform.localPosition = new Vector3(-88f, 0f, 38f);
            }
        }

        // Lote 19: folga contra as pegadas ja ocupadas da vila.
        bool LongeDosOcupadosVila(Vector3 p, float folga)
        {
            for (int i = 0; i < pontosVilaOcupados.Count; i++)
            {
                float dx = p.x - pontosVilaOcupados[i].x;
                float dz = p.z - pontosVilaOcupados[i].z;
                float limite = pontosVilaOcupados[i].y + folga;
                if (dx * dx + dz * dz < limite * limite)
                    return false;
            }
            return true;
        }

        // Lote 19: ponto desejado conferido contra casa de
        // andar, estrada e pegada ocupada. Se o desejo nao
        // servir, procura em volta em aneis curtos e so aceita
        // ponto com a mesma folga. Sem ponto, nada nasce.
        bool AcharPontoVila(Vector3 desejo, float distCasa,
                            float distEstrada, float folgaOcupado,
                            out Vector3 pos)
        {
            float[] aneis = { 0f, 2f, 3.5f, 5f, 6.5f };
            for (int a = 0; a < aneis.Length; a++)
            {
                int passos = aneis[a] < 0.1f ? 1 : 8;
                for (int i = 0; i < passos; i++)
                {
                    float rad = i * Mathf.PI * 0.25f;
                    Vector3 candidata = desejo + new Vector3(
                        Mathf.Cos(rad) * aneis[a], 0f,
                        Mathf.Sin(rad) * aneis[a]);
                    if (!LongeDasCasas(candidata, distCasa))
                        continue;
                    if (DistanciaDosCaminhos(candidata) <
                        distEstrada)
                        continue;
                    if (!LongeDosOcupadosVila(candidata,
                                              folgaOcupado))
                        continue;
                    pos = candidata;
                    return true;
                }
            }
            pos = desejo;
            return false;
        }

        // Lote 19 (pedido do Edlu): varias casinhas ali onde o
        // jogo comeca. O heroi nasce na casa central e a camera
        // do mapa mostra cerca de x -40..40 e z -26..27, entao o
        // aglomerado fica nesse quadro, em arco norte e nas
        // laterais, sem tampar o heroi pelo sul. Posicoes
        // simuladas fora do Unity contra o mapa.json real e
        // conferidas de novo aqui. Casa do pacote House_1/2/3,
        // sem modelo a casinha por codigo no mesmo ponto.
        void CriarCasinhasInicio(Color[] telhados)
        {
            Vector2[] desejos =
            {
                new Vector2(-23.8f, -7.5f),
                new Vector2(22.7f, -10.6f),
                new Vector2(21.7f, 12.5f),
                new Vector2(31.2f, 18f),
                new Vector2(9.1f, 11.9f),
                new Vector2(11.5f, 22.2f),
                new Vector2(13.8f, 33.3f),
                new Vector2(2.9f, 32.9f),
                new Vector2(-7.8f, 29f),
                new Vector2(-21f, 32.9f),
                new Vector2(-10f, 14.3f),
                new Vector2(-32.5f, 5.7f)
            };
            // Dois pontos do aglomerado sao barraca de mercado,
            // mais baixa no primeiro plano e a leste da praca.
            bool[] barraca =
            {
                true, false, true, false, false, false,
                false, false, false, false, false, false
            };
            int casasInicio = 0;
            int barracasInicio = 0;
            List<Vector3> quintais = new List<Vector3>();
            for (int i = 0; i < desejos.Length; i++)
            {
                Vector3 desejo = new Vector3(desejos[i].x, 0f,
                                             desejos[i].y);
                Vector3 pos;
                if (!AcharPontoVila(desejo, 9.5f, 6.5f, 5.2f,
                                    out pos))
                    continue;
                float rotY = Mathf.Atan2(-pos.x, -pos.z) *
                             Mathf.Rad2Deg;
                if (barraca[i])
                {
                    if (!TentarPacoteRodizio(BarracasMercadoPacote,
                            pos, 3.6f, rotY, null, 12))
                    {
                        ModelosQuest.Primitivo(PrimitiveType.Cube,
                            raizMapa, "BarracaInicio",
                            pos + new Vector3(0f, 0.95f, 0f),
                            new Vector3(3.6f, 1.9f, 2.4f),
                            new Color(0.72f, 0.54f, 0.35f), 0f,
                            new Vector3(0f, rotY, 0f));
                        ModelosQuest.Cone(raizMapa, "ToldoInicio",
                            pos + new Vector3(0f, 1.9f, 0f), 2.8f,
                            1.5f, telhados[i % telhados.Length], 4);
                    }
                    barracasInicio++;
                }
                else
                {
                    float altura = 5.4f + (i % 3) * 0.5f;
                    if (!TentarPacoteRodizio(CasasVilaPacote, pos,
                            altura, rotY, null, 48))
                        ModelosQuest.Casa(raizMapa, pos, rotY,
                            new Color(0.96f, 0.90f, 0.76f),
                            telhados[i % telhados.Length], 1.75f);
                    casasInicio++;
                    if (i == 3 || i == 7 || i == 11)
                        quintais.Add(pos);
                }
                pontosVilaOcupados.Add(
                    new Vector3(pos.x, 4.2f, pos.z));
                pontosDecoracao.Add(new Vector3(pos.x, 4.2f, pos.z));
            }

            // Poco da praca inicial, a sudeste do centro.
            Vector3 posPoco;
            int pocos = 0;
            if (AcharPontoVila(new Vector3(15f, 0f, -15f), 7f,
                               5f, 2f, out posPoco))
            {
                float giroPoco = Mathf.Atan2(-posPoco.x, -posPoco.z) *
                                 Mathf.Rad2Deg;
                if (TentarPacoteContado("Vila_SM_Well", posPoco,
                        2.6f, giroPoco, null, 8) == null)
                {
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder,
                        raizMapa, "PocoInicio",
                        posPoco + new Vector3(0f, 0.55f, 0f),
                        new Vector3(2.2f, 1.1f, 2.2f),
                        new Color(0.62f, 0.60f, 0.58f));
                    ModelosQuest.Cone(raizMapa, "PocoTelhado",
                        posPoco + new Vector3(0f, 2.1f, 0f), 1.7f,
                        1f, new Color(0.85f, 0.28f, 0.20f), 4);
                }
                pontosVilaOcupados.Add(
                    new Vector3(posPoco.x, 2f, posPoco.z));
                pontosDecoracao.Add(
                    new Vector3(posPoco.x, 2f, posPoco.z));
                pocos++;
            }

            // Cercas de quintal atras de tres casinhas.
            int cercasInicio = 0;
            for (int i = 0; i < quintais.Count; i++)
            {
                Vector3 fora = quintais[i];
                fora.y = 0f;
                if (fora.sqrMagnitude < 1f) continue;
                fora.Normalize();
                Vector3 pos;
                if (!AcharPontoVila(quintais[i] + fora * 6.5f,
                        6f, 4.5f, 2.2f, out pos))
                    continue;
                float giro = Mathf.Atan2(fora.x, fora.z) *
                             Mathf.Rad2Deg + 90f;
                if (TentarPacoteContado("Vila_SM_Fence_Wood_2m",
                        pos, 1.25f, giro, null, 16) == null)
                    CriarCerca(pos, giro);
                pontosVilaOcupados.Add(
                    new Vector3(pos.x, 2.2f, pos.z));
                cercasInicio++;
            }

            // Lampioes quentes ao redor da praca central.
            Vector2[] desejosLampiao =
            {
                new Vector2(10f, -8f), new Vector2(-9f, -9f),
                new Vector2(14f, 6f), new Vector2(-14f, 7f)
            };
            int lampioesInicio = 0;
            for (int i = 0; i < desejosLampiao.Length; i++)
            {
                Vector3 pos;
                if (!AcharPontoVila(
                        new Vector3(desejosLampiao[i].x, 0f,
                                    desejosLampiao[i].y),
                        5f, 3.5f, 1.2f, out pos))
                    continue;
                ModelosQuest.Primitivo(PrimitiveType.Cylinder,
                    raizMapa, "LampiaoInicioPoste",
                    pos + new Vector3(0f, 1.6f, 0f),
                    new Vector3(0.18f, 3.2f, 0.18f),
                    new Color(0.30f, 0.28f, 0.32f));
                ModelosQuest.Primitivo(PrimitiveType.Sphere,
                    raizMapa, "LampiaoInicio",
                    pos + new Vector3(0f, 3.4f, 0f),
                    new Vector3(0.62f, 0.62f, 0.62f),
                    new Color(1f, 0.88f, 0.55f), 1f);
                pontosVilaOcupados.Add(
                    new Vector3(pos.x, 1f, pos.z));
                lampioesInicio++;
            }

            // Props pequenos do mercado e do poco, so com modelo.
            string[] propsInicio =
            {
                "Mercado_Barrel", "Mercado_Crate1",
                "Vila_SM_Bucket", "Mercado_Jar1"
            };
            float[] alturasPropInicio = { 1.05f, 0.95f, 0.65f, 0.85f };
            Vector2[] desejosProp =
            {
                new Vector2(25.5f, 8.5f),
                new Vector2(-20.5f, -11.5f),
                new Vector2(12f, -17.5f),
                new Vector2(18.5f, -17f)
            };
            int propsColocados = 0;
            for (int i = 0; i < propsInicio.Length; i++)
            {
                if (!PacoteExiste(propsInicio[i])) continue;
                Vector3 pos;
                if (!AcharPontoVila(
                        new Vector3(desejosProp[i].x, 0f,
                                    desejosProp[i].y),
                        5f, 3.5f, 1.4f, out pos))
                    continue;
                if (TentarPacoteContado(propsInicio[i], pos,
                        alturasPropInicio[i], i * 40f, null,
                        12) != null)
                {
                    pontosVilaOcupados.Add(
                        new Vector3(pos.x, 1f, pos.z));
                    propsColocados++;
                }
            }

            Debug.Log("[Quest] lote 19 inicio do vilarejo: " +
                      casasInicio + " casinhas, " +
                      barracasInicio + " barracas de mercado, " +
                      pocos + " poco, " + cercasInicio +
                      " cercas de quintal, " + lampioesInicio +
                      " lampioes e " + propsColocados +
                      " props ao redor da praca central");
        }

        // Pedido do Edlu (25/12): "no vilarejo quando eu estou
        // no mapa andando gostaria que estivesse umas casa
        // mostrando como se ali fosse o vilarejo mesmo". O
        // aglomerado do lote 19 cobre a praca (r ate ~35) e o
        // anel longe fica em r 96-106, alem das saidas: o
        // miolo (r 42-84), onde ele anda entre a praca e as
        // saidas verdes, era grama e estrada vazias. Agora
        // sao bairros de casinhas nesse miolo, em grupos a
        // caminho de cada saida e entre elas, frente para a
        // praca, com cerca de quintal, lampiao e prop de
        // mercado junto. So modelos dos lotes 17/18
        // (House_1/2/3, barracas, cerca, props), sem modelo a
        // casinha por codigo no mesmo ponto. Posicoes
        // desejadas simuladas contra o mapa.json real e
        // conferidas de novo aqui (AcharPontoVila): longe de
        // casa de andar, de estrada e de pegada ocupada, sem
        // cobrir ponto verde de entrada nem bloquear caminho.
        // Compensacao no teto de objetos: anel longe de
        // casinhas 7 -> 3, barracas do anel 3 -> 1, cercas do
        // anel 8 -> 4 e arvores do vilarejo 18 -> 12.
        void CriarRuasVilarejo(Color[] telhados)
        {
            Vector2[] desejos =
            {
                new Vector2(-32.2f, -40.4f),
                new Vector2(-58f, -26f),
                new Vector2(-52f, -54f),
                new Vector2(-47.8f, 19.6f),
                new Vector2(-41.2f, 48.4f),
                new Vector2(-66.4f, 34.8f),
                new Vector2(13f, -50f),
                new Vector2(-14f, -62f),
                new Vector2(12f, -74f),
                new Vector2(47.8f, -19.6f),
                new Vector2(41.2f, -48.4f),
                new Vector2(66.4f, -34.8f),
                new Vector2(32.2f, 40.4f),
                new Vector2(58f, 26f),
                new Vector2(52f, 54f),
                new Vector2(-13f, 50f),
                new Vector2(14f, 62f),
                new Vector2(-12f, 74f),
                new Vector2(-46f, 0f),
                new Vector2(-41.1f, -20.6f),
                new Vector2(20.6f, -41.1f),
                new Vector2(46f, 0f),
                new Vector2(20.6f, 41.1f),
                new Vector2(-41.1f, 20.6f)
            };
            // Tres pontos dos bairros sao barraca de mercado,
            // p/ o vilarejo ter vida tambem longe da praca.
            bool[] barraca = new bool[desejos.Length];
            barraca[6] = true;
            barraca[12] = true;
            barraca[18] = true;
            string[] propsRua =
            {
                "Mercado_Barrel", "Mercado_Crate1",
                "Vila_SM_Bucket", "Mercado_Jar1",
                "Mercado_Basket1", "Mercado_BagOpened1"
            };
            float[] alturasPropRua =
                { 1.05f, 0.95f, 0.65f, 0.85f, 0.75f, 0.85f };
            int casasRua = 0;
            int barracasRua = 0;
            int cercasRua = 0;
            int lampioesRua = 0;
            int propsRuaColocados = 0;
            for (int i = 0; i < desejos.Length; i++)
            {
                Vector3 desejo = new Vector3(desejos[i].x, 0f,
                                             desejos[i].y);
                Vector3 pos;
                if (!AcharPontoVila(desejo, 9.5f, 6.5f, 5.2f,
                                    out pos))
                    continue;
                float rotY = Mathf.Atan2(-pos.x, -pos.z) *
                             Mathf.Rad2Deg;
                if (barraca[i])
                {
                    if (!TentarPacoteRodizio(BarracasMercadoPacote,
                            pos, 3.6f, rotY, null, 12))
                    {
                        ModelosQuest.Primitivo(PrimitiveType.Cube,
                            raizMapa, "BarracaRua",
                            pos + new Vector3(0f, 0.95f, 0f),
                            new Vector3(3.6f, 1.9f, 2.4f),
                            new Color(0.72f, 0.54f, 0.35f), 0f,
                            new Vector3(0f, rotY, 0f));
                        ModelosQuest.Cone(raizMapa, "ToldoRua",
                            pos + new Vector3(0f, 1.9f, 0f), 2.8f,
                            1.5f, telhados[i % telhados.Length], 4);
                    }
                    barracasRua++;
                }
                else
                {
                    float altura = 5.0f + (i % 4) * 0.5f;
                    if (!TentarPacoteRodizio(CasasVilaPacote, pos,
                            altura, rotY, null, 48))
                        ModelosQuest.Casa(raizMapa, pos, rotY,
                            new Color(0.96f, 0.90f, 0.76f),
                            telhados[i % telhados.Length], 1.65f);
                    casasRua++;
                }
                pontosVilaOcupados.Add(
                    new Vector3(pos.x, 4.2f, pos.z));
                pontosDecoracao.Add(new Vector3(pos.x, 4.2f, pos.z));

                // Vida do bairro em rodizio: cerca de quintal
                // atras, lampiao na frente ou prop ao lado.
                // Ponto conferido igual ao da casinha; sem
                // folga ou sem modelo, nada nasce no lugar.
                Vector3 fora = pos;
                fora.y = 0f;
                if (fora.sqrMagnitude < 1f) continue;
                fora.Normalize();
                Vector3 lado = new Vector3(-fora.z, 0f, fora.x);
                Vector3 posExtra;
                if (i % 3 == 0)
                {
                    if (!AcharPontoVila(pos + fora * 6.5f, 6f,
                                        4.5f, 2.2f, out posExtra))
                        continue;
                    float giro = Mathf.Atan2(fora.x, fora.z) *
                                 Mathf.Rad2Deg + 90f;
                    if (TentarPacoteContado("Vila_SM_Fence_Wood_2m",
                            posExtra, 1.25f, giro, null, 16) == null)
                        CriarCerca(posExtra, giro);
                    pontosVilaOcupados.Add(new Vector3(
                        posExtra.x, 2.2f, posExtra.z));
                    pontosDecoracao.Add(new Vector3(
                        posExtra.x, 2.2f, posExtra.z));
                    cercasRua++;
                }
                else if (i % 3 == 1)
                {
                    if (!AcharPontoVila(pos - fora * 5.5f + lado * 3f,
                                        5f, 3.5f, 1.2f, out posExtra))
                        continue;
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder,
                        raizMapa, "LampiaoRuaPoste",
                        posExtra + new Vector3(0f, 1.6f, 0f),
                        new Vector3(0.18f, 3.2f, 0.18f),
                        new Color(0.30f, 0.28f, 0.32f));
                    ModelosQuest.Primitivo(PrimitiveType.Sphere,
                        raizMapa, "LampiaoRua",
                        posExtra + new Vector3(0f, 3.4f, 0f),
                        new Vector3(0.62f, 0.62f, 0.62f),
                        new Color(1f, 0.88f, 0.55f), 1f);
                    pontosVilaOcupados.Add(new Vector3(
                        posExtra.x, 1f, posExtra.z));
                    lampioesRua++;
                }
                else
                {
                    int prop = i % propsRua.Length;
                    if (!PacoteExiste(propsRua[prop])) continue;
                    if (!AcharPontoVila(pos + lado * 5.5f, 5f,
                                        3.5f, 1.4f, out posExtra))
                        continue;
                    if (TentarPacoteContado(propsRua[prop],
                            posExtra, alturasPropRua[prop],
                            i * 40f, null, 12) != null)
                    {
                        pontosVilaOcupados.Add(new Vector3(
                            posExtra.x, 1f, posExtra.z));
                        propsRuaColocados++;
                    }
                }
            }
            Debug.Log("[Quest] vilarejo no mapa: " + casasRua +
                      " casinhas e " + barracasRua +
                      " barracas nos bairros entre a praca e " +
                      "as saidas, " + cercasRua + " cercas, " +
                      lampioesRua + " lampioes e " +
                      propsRuaColocados + " props");
        }

        // Lote 19: arco verde atras do ponto inicial mais placa
        // do pacote ao lado. O ponto verde central e a entrada
        // principal, o arco nao fica sobre estrada nenhuma.
        void CriarArcoEntradaCentral()
        {
            Color madeira = new Color(0.42f, 0.28f, 0.16f);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                ModelosQuest.Primitivo(PrimitiveType.Cylinder,
                    raizMapa, "ArcoEntradaPoste",
                    new Vector3(3.4f * lado, 2.3f, 7.5f),
                    new Vector3(0.56f, 4.6f, 0.56f), madeira);
                ModelosQuest.Primitivo(PrimitiveType.Sphere,
                    raizMapa, "ArcoEntradaLuz",
                    new Vector3(3.4f * lado, 4.95f, 7.5f),
                    new Vector3(0.62f, 0.62f, 0.62f),
                    CorCentroEntrada, 0.9f);
            }
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa,
                "ArcoEntradaViga", new Vector3(0f, 4.55f, 7.5f),
                new Vector3(8.2f, 0.7f, 0.7f), CorCampoEntrada,
                0.25f);
            ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa,
                "ArcoEntradaTabua", new Vector3(0f, 3.85f, 7.5f),
                new Vector3(3.6f, 0.55f, 0.24f), CorAroCasa, 0.2f);
            pontosVilaOcupados.Add(new Vector3(0f, 3.8f, 7.5f));
            pontosDecoracao.Add(new Vector3(0f, 3.8f, 7.5f));
            Vector3 posPlaca;
            if (AcharPontoVila(new Vector3(5.6f, 0f, 5f), 4.6f,
                               3.2f, 1.4f, out posPlaca))
                CriarPlacaEntrada(posPlaca, 180f);
        }

        // Placa de entrada: modelo do pacote se existir, senao
        // poste com tabua verde-esmeralda por codigo.
        void CriarPlacaEntrada(Vector3 pos, float rotY)
        {
            if (TentarPacoteContado("Vila_SM_Signpost", pos, 2.7f,
                    rotY, null, 10) == null)
            {
                ModelosQuest.Primitivo(PrimitiveType.Cylinder,
                    raizMapa, "PlacaEntradaPoste",
                    pos + new Vector3(0f, 1.2f, 0f),
                    new Vector3(0.22f, 2.4f, 0.22f),
                    new Color(0.42f, 0.28f, 0.16f));
                ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa,
                    "PlacaEntradaTabua",
                    pos + new Vector3(0f, 2.25f, 0f),
                    new Vector3(1.9f, 0.62f, 0.16f),
                    CorCampoEntrada, 0.3f,
                    new Vector3(0f, rotY, 0f));
            }
            pontosVilaOcupados.Add(new Vector3(pos.x, 1.2f, pos.z));
            pontosDecoracao.Add(new Vector3(pos.x, 1.2f, pos.z));
        }

        // Lote 19: cada saida verde ganha placa e lampiao verde
        // ao lado, no ponto com mais folga de estrada e casa.
        // Nada nasce sobre o leito nem tampando o ponto.
        // Marcos FREE do vilarejo (25/12): House00-03 como
        // predio com funcao (loja/ferreiro/hospedaria/banco do
        // mapa), igreja, celeiro, mercados, fonte, animais de
        // vida em numero pequeno e props de praca. Casinha em
        // massa continua a dos lotes 17/19. Cada ponto passa
        // pelo AcharPontoVila (folga de casa/estrada/pegada) e
        // pelo teto de objetos do pacote (680, contado); sem
        // ponto ou sem modelo, nada nasce naquele lugar.
        void CriarMarcosFreeVilarejo()
        {
            string[] nomes =
            {
                "Free_VilaCasa0", "Free_VilaCasa1",
                "Free_VilaCasa2", "Free_VilaCasa3",
                "Free_VilaIgreja", "Free_VilaCeleiro",
                "Free_VilaMercado0", "Free_VilaMercado1",
                "Free_VilaMercado2", "Free_VilaMercado3",
                "Free_VilaMercado4", "Free_VilaFonte",
                "Free_Cachorro", "Free_Gato", "Free_Galinha",
                "Free_Cavalo", "Free_Cervo",
                "Free_VilaLampiao", "Free_VilaBanco",
                "Free_VilaBandeira", "Free_VilaPlaca",
                "Free_VilaBarril", "Free_VilaCaixa",
                "Free_VilaCarroca"
            };
            Vector2[] desejos =
            {
                // Pontos de predio simulados contra o mapa
                // real (ferramentas/simular_modelos_free.py):
                // desejo generico nao achava folga no miolo.
                new Vector2(-62f, -38f), new Vector2(34f, -20f),
                new Vector2(-34f, 30f), new Vector2(40f, 60f),
                new Vector2(-30f, 68f), new Vector2(-72f, 18f),
                new Vector2(-18f, -52f), new Vector2(26f, -72f),
                new Vector2(60f, -58f), new Vector2(66f, 40f),
                new Vector2(-50f, -68f), new Vector2(-14f, -8f),
                new Vector2(14f, -15f), new Vector2(-15f, -19f),
                new Vector2(27f, -7f), new Vector2(-52f, 52f),
                new Vector2(55f, 51f),
                new Vector2(18f, 8f), new Vector2(28f, 26f),
                new Vector2(8f, -30f), new Vector2(-9f, -31f),
                new Vector2(33f, 16f), new Vector2(-34f, 15f),
                new Vector2(-36f, -46f)
            };
            float[] alturas =
            {
                8.5f, 8f, 9f, 7.5f, 10f, 7f,
                3.8f, 3.8f, 3.8f, 3.8f, 3.8f, 2.6f,
                1.1f, 0.8f, 0.8f, 2.2f, 2.3f,
                3.6f, 1.1f, 4.2f, 2.7f, 1.1f, 1.0f, 2.2f
            };
            float[] pegadas =
            {
                7f, 7f, 7f, 6f, 6f, 6f,
                4f, 4f, 4f, 4f, 4f, 3f,
                1.2f, 1f, 1f, 2.2f, 2.2f,
                1.2f, 1.4f, 1.2f, 1.2f, 1f, 1f, 2.4f
            };
            int nascidos = 0;
            for (int i = 0; i < nomes.Length; i++)
            {
                if (!PacoteExiste(nomes[i])) continue;
                Vector3 desejo = new Vector3(desejos[i].x, 0f,
                                             desejos[i].y);
                // Folga pela pegada: predio grande longe de
                // casa/estrada, animal/prop pequeno pode ficar
                // na praca sem tampar ponto nem caminho.
                float distCasa = pegadas[i] >= 6f ? 11f
                    : pegadas[i] >= 3f ? 9.5f : 6f;
                float distEstrada = pegadas[i] >= 6f ? 8f
                    : pegadas[i] >= 3f ? 6.5f : 4.5f;
                Vector3 pos;
                if (!AcharPontoVila(desejo, distCasa, distEstrada,
                                    pegadas[i] + 1.5f, out pos))
                    continue;
                float rotY = Mathf.Atan2(-pos.x, -pos.z) *
                             Mathf.Rad2Deg;
                if (TentarPacoteContado(nomes[i], pos, alturas[i],
                        rotY, null, 6) == null)
                    continue;
                pontosVilaOcupados.Add(new Vector3(pos.x,
                    pegadas[i], pos.z));
                nascidos++;
            }
            if (nascidos > 0)
                Debug.Log("[Quest] modelos FREE no vilarejo: " +
                          nascidos + " marcos/animais/props " +
                          "(predios com funcao, mercados, fonte, " +
                          "vida na praca).");
        }

        void CriarMarcosEntradaVilarejo()
        {
            int placas = 0;
            int lampioesVerdes = 0;
            foreach (CasaDados casa in Casas)
            {
                if (casa.TipoEnum != TipoCasa.EntradaVilarejo)
                    continue;
                Vector3 centro = casa.Posicao;
                Vector3 radial = centro;
                radial.y = 0f;
                if (radial.sqrMagnitude < 1f) continue;
                radial.Normalize();
                Vector3 lado = new Vector3(-radial.z, 0f, radial.x);
                Vector3 melhor = centro;
                float melhorFolga = -1f;
                for (int sinal = -1; sinal <= 1; sinal += 2)
                {
                    for (float afastado = 5f; afastado <= 8.6f;
                         afastado += 1.2f)
                    {
                        for (float recuo = 0f; recuo <= 4.1f;
                             recuo += 2f)
                        {
                            Vector3 candidata = centro +
                                lado * (afastado * sinal) -
                                radial * recuo;
                            float distEstrada =
                                DistanciaDosCaminhos(candidata);
                            if (distEstrada < 2.4f) continue;
                            if (!LongeDasCasas(candidata, 4.6f))
                                continue;
                            if (!LongeDosOcupadosVila(candidata,
                                                      1.2f))
                                continue;
                            float folga = Mathf.Min(distEstrada, 6f);
                            if (folga > melhorFolga)
                            {
                                melhorFolga = folga;
                                melhor = candidata;
                            }
                        }
                    }
                }
                if (melhorFolga < 0f) continue;
                Vector3 paraCasa = centro - melhor;
                float rotY = Mathf.Atan2(paraCasa.x, paraCasa.z) *
                             Mathf.Rad2Deg;
                CriarPlacaEntrada(melhor, rotY);
                placas++;
                Vector3 posLampiao = melhor + lado * 1.9f;
                if (DistanciaDosCaminhos(posLampiao) < 2f ||
                    !LongeDasCasas(posLampiao, 4f) ||
                    !LongeDosOcupadosVila(posLampiao, 0.6f))
                    posLampiao = melhor - lado * 1.9f;
                if (DistanciaDosCaminhos(posLampiao) >= 2f &&
                    LongeDasCasas(posLampiao, 4f) &&
                    LongeDosOcupadosVila(posLampiao, 0.6f))
                {
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder,
                        raizMapa, "LampiaoVerdePoste",
                        posLampiao + new Vector3(0f, 1.5f, 0f),
                        new Vector3(0.18f, 3f, 0.18f),
                        new Color(0.24f, 0.30f, 0.26f));
                    ModelosQuest.Primitivo(PrimitiveType.Sphere,
                        raizMapa, "LampiaoVerde",
                        posLampiao + new Vector3(0f, 3.2f, 0f),
                        new Vector3(0.66f, 0.66f, 0.66f),
                        CorCentroEntrada, 1f);
                    pontosVilaOcupados.Add(new Vector3(
                        posLampiao.x, 1f, posLampiao.z));
                    lampioesVerdes++;
                }
            }
            Debug.Log("[Quest] lote 19 marcos de entrada: " +
                      placas + " placas e " + lampioesVerdes +
                      " lampioes verdes nas saidas do vilarejo");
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

        // Lote 15: terraco de pedra com ponta de rocha sob marco
        // que nasce fora da pegada da ilha ou encostado na borda
        // (castelo do chefe das Ilhas e fortaleza final): o marco
        // nao muda de lugar, so ganha apoio sobre o vazio.
        void TerracoSobMarco(Vector3 pos, float raio, Color tintPedra,
                             int regiao)
        {
            DiscoTextura(pos + new Vector3(0f, 0.02f, 0f), raio, 0.24f,
                         "calcamento", tintPedra, 7f);
            objetosIlhas++;
            IlhaDef ilha = IlhaDaRegiao(regiao);
            CriarPontaRocha(pos + new Vector3(0f, -0.1f, 0f),
                            raio * 0.92f, raio * 1.1f,
                            ilha != null ? ilha.tint : Color.white,
                            ilha != null ? ilha.emissivo : null,
                            ilha != null ? ilha.forcaEmissivo : 0f,
                            "TerracoMarcoPonta");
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
                // Marco alem da borda do mar: terraco sobre o vazio
                if (!SobreIlha(pos))
                    TerracoSobMarco(pos, 15f,
                                    new Color(0.85f, 0.88f, 0.92f), 3);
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

            // Lote 13: 5 vilarejos locais por regiao (lugar no
            // mapa, casinhas ao redor do ponto; moeda lisa, sem
            // icone de tipo na estrada -- Lote 12).
            foreach (CasaDados casa in Casas)
                if (casa.TipoEnum == TipoCasa.VilarejoLocal)
                    CriarVilarejoLocal(casa);

            CriarPortao();
            // Fortaleza final atras do trono
            CasaDados final = AcharCasa(TipoCasa.ChefeFinal, 6);
            if (final != null)
            {
                // Fortaleza encostada na borda norte das Sombras:
                // terraco de pedra apoiando a parte que passa da ilha
                TerracoSobMarco(final.Posicao + new Vector3(0f, 0f, 27f),
                                19f, new Color(0.55f, 0.50f, 0.72f), 6);
                ModelosQuest.Castelo(raizMapa, final.Posicao + new Vector3(0f, 0f, 27f), 180f,
                    new Color(0.17f, 0.13f, 0.30f), new Color(0.48f, 0.20f, 0.78f), 2.6f);
                ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa, "OlhoFortaleza",
                    final.Posicao + new Vector3(0f, 20f, 18f), new Vector3(2.4f, 2.4f, 2.4f),
                    new Color(0.75f, 0.35f, 1f), 1.1f);
            }
            CriarMontanhas();
        }


        // Lote 13: vilarejo local -- lugar no mapa (3 casinhas
        // provisorias ao redor do ponto, telhado na cor da regiao),
        // nunca simbolo sobre a moeda. FBX futuro
        // Modelos3D/Decoracoes/Vilarejo_Local entra no lugar.
        void CriarVilarejoLocal(CasaDados casa)
        {
            // Centro deslocado ~8,5 m no rumo com mais folga das
            // estradas e das outras casas (nunca sobre o leito).
            Vector3 centro = casa.Posicao + new Vector3(8.5f, 0f, 0f);
            float melhor = -1f;
            for (int i = 0; i < 8; i++)
            {
                float rad = i * Mathf.PI * 0.25f;
                Vector3 candidata = casa.Posicao + new Vector3(
                    Mathf.Cos(rad) * 8.5f, 0f, Mathf.Sin(rad) * 8.5f);
                // distancia real a casa vizinha mais perto
                float perto = 999f;
                foreach (CasaDados outra in Casas)
                {
                    if (outra.id == casa.id) continue;
                    float d = Vector3.Distance(candidata, outra.Posicao);
                    if (d < perto) perto = d;
                }
                float folga = Mathf.Min(
                    DistanciaDosCaminhos(candidata), perto);
                if (folga > melhor) { melhor = folga; centro = candidata; }
            }
            Vector3 rumoCasa = casa.Posicao - centro;
            float rotY = Mathf.Atan2(rumoCasa.x, rumoCasa.z) * Mathf.Rad2Deg;
            if (TentarMarco("Vilarejo_Local", 6f, centro, rotY)) return;
            // Plataforma do povoado (madeira nas Ilhas, pedra no resto)
            DiscoTextura(centro + new Vector3(0f, 0.05f, 0f), 6f, 0.12f,
                casa.regiao == 3 ? "madeira_ponte" : "calcamento",
                Color.white, 6f);
            // Lote 17: fogueira do povoado no centro da
            // plataforma (sem modelo, nada no lugar).
            TentarPacoteContado("Campfire", centro, 1.3f, rotY,
                                null, 30);
            Color telhado = Catalogo.CoresRegiao[
                Mathf.Clamp(casa.regiao, 0, 6)];
            Color parede = Color.Lerp(Color.white, telhado, 0.18f);
            for (int i = 0; i < 3; i++)
            {
                float rad = rotY * Mathf.Deg2Rad + i * Mathf.PI * 2f / 3f;
                Vector3 pos = centro + new Vector3(
                    Mathf.Sin(rad) * 3.2f, 0f, Mathf.Cos(rad) * 3.2f);
                Vector3 paraCentro = centro - pos;
                float giro = Mathf.Atan2(paraCentro.x, paraCentro.z)
                    * Mathf.Rad2Deg;
                // Lote 17: casinha do pacote no mesmo ponto --
                // casa de areia da VilaDeserto nos vilarejos do
                // Deserto, casa da VilaFantasia nos demais; sem
                // modelo, a casinha por codigo na cor da regiao.
                // Lote 18: no Gelo, hut/igloo do GeeZyy entram
                // na frente do rodizio (casa da Vila de reserva
                // se nao existirem), um pouco mais baixos p/
                // caber na plataforma.
                string[] casas = casa.regiao == 2
                    ? CasasDesertoPacote
                    : casa.regiao == 5
                        ? CasasGeloPacote
                        : CasasVilaPacote;
                float alturaCasa = casa.regiao == 5
                    ? 3.8f + i * 0.4f : 4.4f + i * 0.5f;
                if (!TentarPacoteRodizio(casas, pos,
                        alturaCasa, giro, null, 40))
                    ModelosQuest.Casa(raizMapa, pos, giro, parede,
                        telhado, 1.1f + i * 0.15f);
            }
            // Lote 18: 1 prop na borda da plataforma, na cor
            // do bioma (boneco de neve e lampiao no Gelo,
            // barril nas Ilhas/Vulcao, jarro no Deserto, tronco
            // na Floresta, placa/banco nos demais). Ponto
            // conferido contra estrada e casa, sem modelo ou
            // sem folga, nada nasce (povoado continua igual).
            string propLocal;
            float alturaPropLocal;
            if (casa.regiao == 5)
            {
                propLocal = "Gelo_snowman";
                alturaPropLocal = 2.2f;
            }
            else if (casa.regiao == 2)
            {
                propLocal = "Mercado_Jar1";
                alturaPropLocal = 0.95f;
            }
            else if (casa.regiao == 4)
            {
                propLocal = "Floresta_log";
                alturaPropLocal = 0.85f;
            }
            else if (casa.regiao == 3 || casa.regiao == 1)
            {
                propLocal = "Mercado_Barrel";
                alturaPropLocal = 1.1f;
            }
            else
            {
                propLocal = "Vila_SM_Signpost";
                alturaPropLocal = 2.4f;
            }
            for (int tentativa = 0; tentativa < 4; tentativa++)
            {
                float rad = rotY * Mathf.Deg2Rad + 2.4f +
                            tentativa * Mathf.PI * 0.5f;
                Vector3 posProp = centro + new Vector3(
                    Mathf.Sin(rad) * 4.7f, 0f,
                    Mathf.Cos(rad) * 4.7f);
                if (DistanciaDosCaminhos(posProp) < 2.8f ||
                    !LongeDasCasas(posProp, 3.8f))
                    continue;
                if (TentarPacoteContado(propLocal, posProp,
                        alturaPropLocal, rotY, null, 30) != null &&
                    casa.regiao == 5)
                {
                    // Lampiao do outro lado da plataforma.
                    Vector3 posLamp = centro - new Vector3(
                        Mathf.Sin(rad) * 4.7f, 0f,
                        Mathf.Cos(rad) * 4.7f);
                    if (DistanciaDosCaminhos(posLamp) >= 2.8f &&
                        LongeDasCasas(posLamp, 3.8f) &&
                        TentarPacoteContado("Gelo_lamp", posLamp,
                            2.6f, rotY, null, 12) == null)
                        TentarPacoteContado(
                            "Gelo_lamp_post_snow", posLamp,
                            3.1f, rotY, null, 12);
                }
                break;
            }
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
            // Lote 16: Portal01 (12 m) substitui torres+arco
            // provisorios; muralha, porta que desce e as 5
            // fechaduras ficam. Se o FBX Portao_CincoChaves do
            // Edlu existir (conferido abaixo), o portal do pacote
            // nem tenta, p/ nao duplicar moldura.
            GameObject modeloPortao = ModelosQuest.TentarModelo(
                "Modelos3D/Vilarejo/Portao_CincoChaves", 13f,
                "Portao_CincoChaves");
            bool portalPacote = modeloPortao == null &&
                TentarPacoteContado("Portal01", centro, 12f, 0f,
                    new Color(0.90f, 0.86f, 1f), 1) != null;
            if (!portalPacote)
            {
                ModelosQuest.Torre(raizMapa, centro + new Vector3(-7.2f, 0f, 0f),
                    pedra, new Color(0.50f, 0.22f, 0.80f), 12.5f, 2.5f);
                ModelosQuest.Torre(raizMapa, centro + new Vector3(7.2f, 0f, 0f),
                    pedra, new Color(0.50f, 0.22f, 0.80f), 12.5f, 2.5f);
                ModelosQuest.Primitivo(PrimitiveType.Cube, raizMapa, "ArcoPortao",
                    centro + new Vector3(0f, 9.8f, 0f), new Vector3(17.5f, 2.0f, 2.6f), pedra);
            }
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
            // Fortaleza FREE flanqueando a muralha (kit
            // medieval): castelo a esquerda, torre de entrada a
            // direita, muros ligando. So nasce com o zip; porta,
            // fechaduras e portal nao mudam.
            TentarPacoteContado("Free_VilaCastelo",
                centro + new Vector3(-60f, 0f, -5f), 15f, 12f,
                null, 1);
            TentarPacoteContado("Free_VilaEntrada",
                centro + new Vector3(60f, 0f, -5f), 13f, -12f,
                null, 1);
            TentarPacoteContado("Free_VilaMuro0",
                centro + new Vector3(-50f, 0f, 0f), 7.6f, 90f,
                null, 2);
            TentarPacoteContado("Free_VilaMuro1",
                centro + new Vector3(50f, 0f, 0f), 7.6f, 90f,
                null, 2);
            TentarPacoteContado("Free_VilaTorre",
                centro + new Vector3(-72f, 0f, -8f), 12f, 0f,
                null, 2);
            TentarPacoteContado("Free_VilaTorreCircular",
                centro + new Vector3(72f, 0f, -8f), 12f, 0f,
                null, 2);
            // Ponte FREE 1x sobre o rio do vilarejo, ao lado da
            // saida sul (marco, nao caminho novo: grafo intacto).
            TentarPacoteContado("Free_VilaPonte",
                new Vector3(16f, 0f, -118f), 6.5f, 0f, null, 1);

            // Modelo trocavel do portao no lugar certo, atras da porta
            // que desce (a animacao e as fechaduras continuam valendo).
            if (modeloPortao != null)
            {
                modeloPortao.transform.SetParent(raizMapa, false);
                modeloPortao.transform.localPosition =
                    centro + new Vector3(0f, 0f, 5f);
            }
        }

        void CriarMontanhas()
        {
            // Vulcao grande a oeste da regiao de lava. Lote 8:
            // afastado -- em NoMapa(-212,-132) o cone de raio 30
            // cobria casa a 9,6 m do centro (simulado no mapa.json);
            // aqui a casa mais perto fica a ~57 m.
            // Lote 15: montanha de fundo fora da pegada da ilha
            // ganha ponta de rocha embaixo e vira pico flutuante
            // satelite, no mesmo lugar de sempre.
            ModelosQuest.ConeTextura(raizMapa, "VulcaoGrande", NoMapa(-252f, -126f),
                28f, 36f, "rocha_vulcao", new Vector2(8f, 3f), Color.white, 14,
                0.85f, "lava_emissivo");
            CriarPontaRocha(NoMapa(-252f, -126f) + new Vector3(0f, -0.2f, 0f),
                            27f, 30f, new Color(0.42f, 0.34f, 0.33f),
                            "lava_emissivo", 0.45f, "VulcaoGrandePonta");
            DiscoTextura(NoMapa(-252f, -126f) + new Vector3(0f, 35f, 0f), 7f, 0.7f,
                         "lava_emissivo", Color.white, 5f, 1.2f, "lava_emissivo", 0.4f);
            ModelosQuest.ConeTextura(raizMapa, "VulcaoMenor", NoMapa(-122f, -168f),
                18f, 23f, "rocha_vulcao", new Vector2(6f, 2.5f), Color.white, 12,
                0.85f, "lava_emissivo");
            CriarPontaRocha(NoMapa(-122f, -168f) + new Vector3(0f, -0.2f, 0f),
                            17f, 20f, new Color(0.42f, 0.34f, 0.33f),
                            "lava_emissivo", 0.45f, "VulcaoMenorPonta");
            DiscoTextura(NoMapa(-122f, -168f) + new Vector3(0f, 22.2f, 0f), 4.6f, 0.6f,
                         "lava_emissivo", Color.white, 4f, 1.2f, "lava_emissivo", 0.4f);
            // Montanhas das Sombras (norte) e do Gelo (nordeste)
            var rng = new System.Random(4242);
            for (int i = 0; i < 10; i++)
            {
                float x = (-72f + i * 16f + (float)rng.NextDouble() * 5f) * EscalaMapa;
                float altura = 28f + (float)rng.NextDouble() * 19f;
                float raioMontanha = 17f + (float)rng.NextDouble() * 8f;
                // Lote 16: 3 dos cones das Sombras viram
                // RockMountain do pacote no mesmo centro de fundo
                // (casa/estrada a 52 m ou mais, simulado), altura
                // contida em 20..30 m; ponta de rocha fica.
                bool montanhaPacote = i % 3 == 1 &&
                    TentarPacoteContado(
                        i % 2 == 0 ? "RockMountain01" : "RockMountain03",
                        new Vector3(x, 0f, 252f * EscalaMapa),
                        Mathf.Clamp(altura * 0.8f, 20f, 30f), i * 47f,
                        new Color(0.90f, 0.86f, 1f), 6) != null;
                if (!montanhaPacote)
                    ModelosQuest.ConeTextura(raizMapa, "MontanhaSombra",
                        new Vector3(x, 0f, 252f * EscalaMapa),
                        raioMontanha, altura, "sombras",
                        new Vector2(6f, 3f), Color.white, 9, 0.6f, "sombras_emissivo");
                else
                    TentarPaddingPacote(
                        new Vector3(x, 0f, 252f * EscalaMapa), i * 31f);
                CriarPontaRocha(new Vector3(x, -0.2f, 252f * EscalaMapa),
                                raioMontanha * 0.95f, 20f,
                                new Color(0.52f, 0.44f, 0.82f),
                                "sombras_emissivo", 0.40f,
                                "MontanhaSombraPonta");
            }
            for (int i = 0; i < 6; i++)
            {
                float x = (120f + i * 18f) * EscalaMapa;
                float altura = 22f + (float)rng.NextDouble() * 15f;
                float raioMontanha = 15f + (float)rng.NextDouble() * 7f;
                // Lote 16: 2 cones do Gelo viram RockMountain
                // (19..28 m, mesmo centro de fundo, casa a 43 m
                // ou mais); sem prefab, cone de sempre.
                bool montanhaPacote = (i == 1 || i == 4) &&
                    TentarPacoteContado(
                        i == 1 ? "RockMountain03" : "RockMountain01",
                        new Vector3(x, 0f, 185f * EscalaMapa),
                        Mathf.Clamp(altura * 0.85f, 19f, 28f),
                        i * 59f, new Color(0.93f, 0.97f, 1f), 6) != null;
                if (!montanhaPacote)
                    ModelosQuest.ConeTextura(raizMapa, "MontanhaGelo",
                        new Vector3(x, 0f, 185f * EscalaMapa),
                        raioMontanha, altura, "neve_gelo",
                        new Vector2(6f, 3f), Color.white, 9);
                else
                    TentarPaddingPacote(
                        new Vector3(x, 0f, 185f * EscalaMapa), i * 31f);
                CriarPontaRocha(new Vector3(x, -0.2f, 185f * EscalaMapa),
                                raioMontanha * 0.95f, 18f,
                                new Color(0.72f, 0.88f, 1.08f),
                                null, 0f, "MontanhaGeloPonta");
            }
            // Lote 16: pico satelite do pacote p/ Deserto,
            // Floresta e Ilhas, espelhando o vulcao grande (casa/
            // estrada a 43,6 m no Deserto/Floresta e 119,5 m nas
            // Ilhas, simulado). So nasce se o prefab entrar: sem
            // pacote, nenhum cone novo nem ponta solta. Vulcao
            // mantem os cones de lava (identidade do bioma) e o
            // Vilarejo nao ganha montanha (anel do rio).
            MontanhaSatelitePacote("RockMountain03",
                NoMapa(-252f, 126f), 24f, 35f,
                new Color(1f, 0.95f, 0.85f),
                new Color(1.08f, 0.86f, 0.56f), null, 0f);
            MontanhaSatelitePacote("RockMountain01",
                NoMapa(252f, -126f), 26f, 120f,
                new Color(0.92f, 1f, 0.92f),
                new Color(0.70f, 0.64f, 0.46f), null, 0f);
            MontanhaSatelitePacote("RockMountain01",
                NoMapa(120f, -252f), 22f, 210f, null,
                new Color(0.98f, 0.80f, 0.62f), null, 0f);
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

        void MontanhaSatelitePacote(string nome, Vector3 pos,
                                    float altura, float giro,
                                    Color? tint, Color tintPonta,
                                    string emissivo, float forca)
        {
            if (TentarPacoteContado(nome, pos, altura, giro, tint, 6)
                    == null)
                return;
            CriarPontaRocha(pos + new Vector3(0f, -0.2f, 0f),
                            altura * 0.72f, altura * 0.85f, tintPonta,
                            emissivo, forca, "MontanhaPacotePonta");
            TentarPaddingPacote(pos, giro);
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
                else if (tipo == TipoCasa.VilarejoLocal)
                {
                    // Lote 13: decoracao nao nasce dentro do povoado
                    evitarDecoracao.Add(new Vector3(
                        casa.x, 11f, casa.z));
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

        // Substitui somente a arvore folhosa sorteada na Floresta.
        // Asset ausente/incompleto/incompativel => false, preservando
        // exatamente a cadeia de modelos e o fallback que ja existia.
        bool TentarArvoreBroadleafUsuario(Vector3 pos, float altura,
                                          float giro)
        {
            if (!broadleafUsuarioVerificado)
            {
                broadleafUsuarioVerificado = true;
                prefabBroadleafUsuario = Resources.Load<GameObject>(
                    "Modelos3D/Arvores/BroadleafTree_A");
                texturaTroncoBroadleaf = Resources.Load<Texture2D>(
                    "Modelos3D/Arvores/Bark_Broadleaf_Albedo");
                texturaFolhasBroadleaf = Resources.Load<Texture2D>(
                    "Modelos3D/Arvores/Leaves_Broadleaf");
                Shader shaderStandard = Shader.Find("Standard");
                if (prefabBroadleafUsuario == null ||
                    texturaTroncoBroadleaf == null ||
                    texturaFolhasBroadleaf == null || shaderStandard == null)
                {
                    // Auditoria 30/12: caia no provisorio em
                    // silencio; agora o Console diz 1x o que
                    // faltou (mesmo padrao dos pacotes).
                    Debug.LogWarning("[Quest] BroadleafTree_A nao " +
                        "entrou (prefab " +
                        (prefabBroadleafUsuario != null ? "ok" : "FALTANDO") +
                        ", casca " +
                        (texturaTroncoBroadleaf != null ? "ok" : "FALTANDO") +
                        ", folhas " +
                        (texturaFolhasBroadleaf != null ? "ok" : "FALTANDO") +
                        ", shader Standard " +
                        (shaderStandard != null ? "ok" : "FALTANDO") +
                        ") em Resources/Modelos3D/Arvores; fica a " +
                        "arvore provisoria.");
                    return false;
                }

                Renderer[] renderersPrefab =
                    prefabBroadleafUsuario.GetComponentsInChildren<Renderer>(true);
                bool temTronco = false;
                bool temFolhas = false;
                bool slotsReconhecidos = renderersPrefab.Length > 0;
                for (int r = 0; r < renderersPrefab.Length; r++)
                {
                    Material[] slots = renderersPrefab[r].sharedMaterials;
                    for (int s = 0; s < slots.Length; s++)
                    {
                        Material slot = slots[s];
                        if (slot == null)
                        {
                            slotsReconhecidos = false;
                            continue;
                        }
                        string nome = slot.name;
                        if (nome.IndexOf("Bark_Broadleaf", System.StringComparison.OrdinalIgnoreCase) >= 0)
                            temTronco = true;
                        else if (nome.IndexOf("Leaves_Broadleaf", System.StringComparison.OrdinalIgnoreCase) >= 0)
                            temFolhas = true;
                        else
                            slotsReconhecidos = false;
                    }
                }
                if (!slotsReconhecidos || !temTronco || !temFolhas)
                {
                    Debug.LogWarning("[Quest] BroadleafTree_A com " +
                        "material nao reconhecido (tronco " +
                        temTronco + ", folhas " + temFolhas +
                        ", slots " + slotsReconhecidos +
                        "); fica a arvore provisoria.");
                    return false;
                }

                materialTroncoBroadleaf = new Material(shaderStandard);
                materialTroncoBroadleaf.name = "Quest_Bark_Broadleaf_BuiltIn";
                materialTroncoBroadleaf.mainTexture = texturaTroncoBroadleaf;
                materialTroncoBroadleaf.color = Color.white;
                // Revisao 27/12: ~21 instancias do mesmo modelo;
                // instancing nos 2 materiais (Xbox) e casca fosca.
                materialTroncoBroadleaf.enableInstancing = true;
                materialTroncoBroadleaf.SetFloat("_Glossiness", 0.1f);

                materialFolhasBroadleaf = new Material(shaderStandard);
                materialFolhasBroadleaf.name = "Quest_Leaves_Broadleaf_BuiltIn_Cutout";
                materialFolhasBroadleaf.mainTexture = texturaFolhasBroadleaf;
                materialFolhasBroadleaf.color = Color.white;
                // A textura das folhas usa alpha recortado; Cutout no
                // Standard evita transparencias URP/Shader Graph.
                materialFolhasBroadleaf.SetFloat("_Mode", 1f);
                materialFolhasBroadleaf.SetFloat("_Cutoff", 0.45f);
                materialFolhasBroadleaf.EnableKeyword("_ALPHATEST_ON");
                materialFolhasBroadleaf.DisableKeyword("_ALPHABLEND_ON");
                materialFolhasBroadleaf.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                materialFolhasBroadleaf.renderQueue = 2450;
                materialFolhasBroadleaf.enableInstancing = true;
                materialFolhasBroadleaf.SetFloat("_Glossiness", 0.1f);
                // Folhas sao cards (quads) e o material original do
                // pacote usa Cull Off; sem isto o verso some.
                materialFolhasBroadleaf.SetFloat("_Cull", 0f);
                broadleafUsuarioDisponivel = true;
                Debug.Log("[Quest] BroadleafTree_A pronta: entra " +
                          "na Floresta no lugar da folhosa provisoria.");
            }

            if (!broadleafUsuarioDisponivel || altura <= 0f) return false;
            // Revisao 27/12: entra no mesmo teto rigido dos outros
            // modelos de pacote (antes fugia da contagem/log).
            if (objetosPacote >= TetoObjetosPacote) return false;
            GameObject arvore = Instantiate(prefabBroadleafUsuario);
            arvore.name = "BroadleafTree_A_Usuario";
            arvore.transform.SetParent(raizMapa, false);
            arvore.transform.localPosition = pos;
            arvore.transform.localRotation = Quaternion.Euler(0f, giro, 0f);
            arvore.transform.localScale = Vector3.one;
            float baseWorldY = arvore.transform.position.y;

            // Modelos decorativos nunca devem bloquear o movimento do jogador.
            Collider[] colisores = arvore.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colisores.Length; i++)
            {
                colisores[i].enabled = false;
                Destroy(colisores[i]);
            }

            Renderer[] renderers = arvore.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                arvore.SetActive(false);
                Destroy(arvore);
                return false;
            }
            bool temTroncoInstancia = false;
            bool temFolhasInstancia = false;
            for (int r = 0; r < renderers.Length; r++)
            {
                Material[] slots = renderers[r].sharedMaterials;
                for (int s = 0; s < slots.Length; s++)
                {
                    string nome = slots[s] == null ? "" : slots[s].name;
                    if (nome.IndexOf("Bark_Broadleaf", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        slots[s] = materialTroncoBroadleaf;
                        temTroncoInstancia = true;
                    }
                    else if (nome.IndexOf("Leaves_Broadleaf", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        slots[s] = materialFolhasBroadleaf;
                        temFolhasInstancia = true;
                    }
                }
                renderers[r].sharedMaterials = slots;
            }
            if (!temTroncoInstancia || !temFolhasInstancia)
            {
                arvore.SetActive(false);
                Destroy(arvore);
                return false;
            }

            // Revisao 27/12 (FBX conferido): 3 LODs irmaos e o LOD2
            // e mais alto que o LOD0, entao a escala sai do LOD0.
            // O pivo do FBX ja e o chao e as raizes descem -0,6 m
            // de proposito (enterradas); apoiar pelo min.y dos
            // bounds levantava a arvore ~0,5 m no ar.
            Renderer referencia = renderers[0];
            for (int r = 0; r < renderers.Length; r++)
                if (renderers[r].name.IndexOf("_LOD0",
                        System.StringComparison.OrdinalIgnoreCase) >= 0)
                    referencia = renderers[r];
            float alturaModelo = referencia.bounds.max.y - baseWorldY;
            if (alturaModelo <= 0.01f)
            {
                arvore.SetActive(false);
                Destroy(arvore);
                return false;
            }
            arvore.transform.localScale =
                Vector3.one * (altura / alturaModelo);
            objetosPacote++;
            int atualBroadleaf;
            contagemPacote.TryGetValue("BroadleafTree_A",
                                       out atualBroadleaf);
            contagemPacote["BroadleafTree_A"] = atualBroadleaf + 1;
            return true;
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
        // Lote 16: no mesmo ponto/pegada ja conferidos, arvore
        // folhosa da Floresta/Vilarejo vira Tree02, grupo de
        // pedras de qualquer bioma vira Rock/Cobble/RockCliff em
        // rodizio e parte dos arbustos vira TreeStump01 -- so se
        // o prefab entrar; senao o provisorio nasce igual, sem
        // duplicar os dois no mesmo ponto.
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
                {
                    if (!TentarPacoteRodizio(
                            new string[] { "Spruce_Dry_Brown" }, p,
                            5.5f + v * 1.5f, giro,
                            new Color(0.85f, 0.72f, 0.66f), 24))
                        ArvoreMortaDecor(p, 0.95f + v * 0.4f,
                                         new Color(0.25f, 0.20f, 0.18f), giro);
                }
                else if (sorte <= 7)
                {
                    if (!TentarPacoteRodizio(CristaisPacote, p,
                            2.0f + v * 0.8f, giro,
                            new Color(1f, 0.62f, 0.38f), 24))
                        CristalDecor(p, 0.9f + v * 0.6f,
                                     new Color(1f, 0.50f, 0.12f), 0.85f, giro);
                }
                else if (sorte == 8)
                {
                    if (!TentarPedraPacote(p, v, giro, 1))
                        PedraGrupoDecor(p, 0.9f + v * 0.5f,
                                        new Color(0.32f, 0.28f, 0.28f),
                                        new Color(0.42f, 0.36f, 0.34f), giro);
                }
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
                if (sorte <= 2)
                {
                    if (!TentarPacoteRodizio(CactosPacote, p,
                            2.4f + v * 1.0f, giro, null, 24))
                        CactoDecor(p, 0.95f + v * 0.55f, giro);
                }
                else if (sorte <= 4)
                {
                    if (!TentarPacoteRodizio(PalmeirasPacote, p,
                            6.2f + v * 1.4f, giro, null, 30))
                        PalmeiraDecor(p, 0.9f + v * 0.35f, giro);
                }
                else if (sorte <= 6)
                {
                    if (!TentarPedraPacote(p, v, giro, 2))
                        PedraGrupoDecor(p, 0.9f + v * 0.5f,
                                        new Color(0.82f, 0.68f, 0.45f),
                                        new Color(0.76f, 0.60f, 0.40f), giro);
                }
                else if (sorte == 7)
                {
                    // Lote 18: templo do GeeZyy como marco no
                    // ponto da piramide (poucos, teto 3), sem
                    // modelo, a piramide por codigo.
                    if (TentarPacoteContado("Deserto_temple", p,
                            6.5f, giro, null, 3) == null)
                        PiramideDecor(p, 0.9f + v * 0.3f, giro);
                }
                else if (sorte == 8)
                {
                    // Lote 18: portaozinho ou ruina do oasis no
                    // ponto da ruina, sem modelo, ruina codigo.
                    if (TentarPacoteContado("Deserto_gate", p,
                            4.2f, giro, null, 6) == null &&
                        !TentarPacoteRodizio(RuinasOasisPacote, p,
                            3.4f + v, giro, null, 10))
                        RuinaDecor(p, 0.9f + v * 0.35f,
                                   new Color(0.88f, 0.74f, 0.50f), giro);
                }
                else
                {
                    if (!TentarPacoteRodizio(
                            new string[] { "Bush_Yellow_1",
                                           "Acacia_Dry_Brown_1" },
                            p, 1.4f + v * 2.2f, giro, null, 16))
                        ArbustoSecoDecor(p, 0.9f + v * 0.4f, giro);
                }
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
                if (sorte <= 4)
                {
                    if (!TentarPacoteRodizio(PalmeirasPacote, p,
                            6.2f + v * 1.4f, giro, null, 30))
                        PalmeiraDecor(p, 0.9f + v * 0.35f, giro);
                }
                else if (sorte <= 7)
                {
                    if (!TentarPedraPacote(p, v, giro, 3))
                        PedraGrupoDecor(p, 0.8f + v * 0.45f,
                                        new Color(0.60f, 0.62f, 0.65f),
                                        new Color(0.70f, 0.72f, 0.74f), giro);
                }
                else
                {
                    if (!TentarPacoteRodizio(ArbustosPacote, p,
                            1.3f + v * 0.5f, giro, null, 24))
                        ArbustoDecor(p, 0.9f + v * 0.4f,
                                     CorPaleta(FolhasVila, v),
                                     CorPaleta(FloresDecoracao, v));
                }
            }
            // Barcos em pontos conferidos na agua (o 4o nascia em
            // cima de uma ilha): folga minima de 5 m da areia e
            // dentro do disco do mar.
            Vector3[] posicoesBarco =
            {
                NoMapa(-62f, -150f), NoMapa(-58f, -190f),
                NoMapa(-62f, -230f), NoMapa(62f, -150f),
                NoMapa(58f, -190f), NoMapa(62f, -230f)
            };
            // Lote 18: nos mesmos pontos de agua conferidos,
            // 1 navio pirata e 1 naufragado como marco (altura
            // normalizada bem menor que a ilha), 2 barcos
            // pequenos do Oceano e 2 barcos da VilaFantasia.
            // Sem o modelo novo, cai p/ o Boat e depois p/ o
            // barco por codigo de sempre.
            string[] barcosLote18 =
            {
                "Oceano_PirateShip", "Oceano_SmallBoat",
                "Boat", "Oceano_CrashedShip",
                "Oceano_SmallBoat", "Boat"
            };
            float[] alturasBarcoLote18 =
                { 10f, 3.2f, 4.4f, 8.5f, 3.2f, 4.4f };
            for (int i = 0; i < posicoesBarco.Length; i++)
            {
                if (TentarPacoteContado(barcosLote18[i],
                        posicoesBarco[i], alturasBarcoLote18[i],
                        20f + i * 67f, null, 4) == null &&
                    TentarPacoteContado("Boat", posicoesBarco[i],
                        4.4f, 20f + i * 67f, null, 8) == null)
                    BarcoDecor(posicoesBarco[i], 20f + i * 67f);
            }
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
                {
                    if (!TentarArvoreBroadleafUsuario(p,
                            6.8f + v * 1.6f, giro) &&
                        !TentarPacoteRodizio(FolhosasPacote, p,
                            6.8f + v * 1.6f, giro, null, 30))
                        ArvoreFolhosaDecor(p, 0.95f + v * 0.4f,
                                           CorPaleta(FolhasFloresta, v),
                                           CorPaleta(FolhasVila, v), giro);
                }
                else if (sorte <= 5)
                {
                    if (!TentarPacoteRodizio(PinheirosPacote, p,
                            6.5f + v * 1.5f, giro, null, 30))
                        PinheiroDecor(p, 0.95f + v * 0.35f,
                                      CorPaleta(PinheiroFloresta, v), false);
                }
                else if (sorte <= 7)
                {
                    if (!TentarPacoteRodizio(CogumelosPacote, p,
                            1.6f + v * 0.8f, giro, null, 24))
                        CogumeloDecor(p, 0.9f + v * 0.5f, giro);
                }
                else if (sorte == 8)
                {
                    if (!TentarPacoteRodizio(
                            new string[] { "Bush_Green_1",
                                           "Bush_Green_2",
                                           "TreeStump01",
                                           "Log_Brown",
                                           "Floresta_tree_cut",
                                           "Floresta_log" },
                            p, 1.2f + v * 0.5f, giro, null, 24))
                        ArbustoDecor(p, 0.9f + v * 0.4f,
                                     CorPaleta(FolhasFloresta, v),
                                     CorPaleta(FloresDecoracao, v));
                }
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
                {
                    if (!TentarPacoteRodizio(PinheirosNevePacote, p,
                            6.5f + v * 1.5f, giro, null, 30))
                        PinheiroDecor(p, 0.95f + v * 0.35f,
                                      CorPaleta(PinheiroGelo, v), true);
                }
                else if (sorte <= 6)
                {
                    if (!TentarPacoteRodizio(CristaisPacote, p,
                            2.0f + v * 0.8f, giro,
                            new Color(0.78f, 0.93f, 1f), 24))
                        CristalDecor(p, 0.9f + v * 0.6f,
                                     new Color(0.70f, 0.92f, 1f), 0.45f, giro);
                }
                else if (sorte <= 8)
                {
                    // Lote 18: pedra nevada da cabana no ponto
                    // da pedra, sem modelo, pedra do pacote e
                    // depois o grupo por codigo.
                    if (!TentarPacoteRodizio(PedrasNevePacote, p,
                            1.7f + v * 0.7f, giro, null, 14) &&
                        !TentarPedraPacote(p, v, giro, 5))
                        PedraGrupoDecor(p, 0.9f + v * 0.5f,
                                        new Color(0.92f, 0.96f, 1f),
                                        new Color(0.80f, 0.88f, 0.98f), giro);
                }
                else
                {
                    // Lote 18: boneco de neve do pacote no
                    // mesmo ponto, sem modelo, o por codigo.
                    if (TentarPacoteContado("Gelo_snowman", p,
                            2.3f + v * 0.5f, giro, null, 12) == null)
                        BonecoNeveDecor(p, 0.9f + v * 0.3f, giro);
                }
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
                {
                    if (!TentarPacoteRodizio(
                            new string[] { "Spruce_Dry_Brown",
                                           "Bones_01",
                                           "Gelo_Tree_birch_bare" }, p,
                            5.5f + v * 1.5f, giro,
                            new Color(0.72f, 0.66f, 0.92f), 24))
                        ArvoreMortaDecor(p, 0.95f + v * 0.4f,
                                         new Color(0.20f, 0.16f, 0.30f), giro);
                }
                else if (sorte <= 5)
                {
                    if (!TentarPacoteRodizio(CristaisPacote, p,
                            2.0f + v * 0.8f, giro,
                            new Color(0.82f, 0.66f, 1f), 24))
                        CristalDecor(p, 0.9f + v * 0.6f,
                                     new Color(0.65f, 0.35f, 1f), 0.85f, giro);
                }
                else if (sorte <= 7)
                {
                    if (!TentarPedraPacote(p, v, giro, 6))
                        PedraGrupoDecor(p, 0.9f + v * 0.5f,
                                        new Color(0.30f, 0.28f, 0.40f),
                                        new Color(0.40f, 0.36f, 0.52f), giro);
                }
                else
                {
                    // Lote 18: cripta (BigTomb) no ponto da
                    // ruina, poucos, sem modelo, ruina codigo.
                    // Tint null: a cor e vertex color.
                    if (TentarPacoteContado("Sombras_BigTomb", p,
                            5.8f, giro, null, 3) == null)
                        RuinaDecor(p, 0.9f + v * 0.35f,
                                   new Color(0.40f, 0.36f, 0.52f), giro);
                }
            }
            // Vilarejo dentro do rio: folhosas e arbustos nos quintais
            // (anel 18..88 m: fora da praca central e do anel das
            // casinhas/barracas/cercas em r ~78..106). Lote 19:
            // 24 -> 18 no lote 19 e 18 -> 12 com os bairros
            // de casinhas no miolo: a casa ocupa o vazio e
            // compensa o teto de objetos do pacote.
            for (int i = 0; i < 12; i++)
            {
                int sorte = InteiroSorteio(ref rng, 10);
                float pegada = sorte <= 5 ? 2.4f : 1.6f;
                if (!SortearPontoDecoracao(ref rng, Vector3.zero, 18f, 88f,
                                           88f, pegada, out p, out v,
                                           out giro))
                    continue;
                gruposDecoracao++;
                if (sorte <= 5)
                {
                    if (!TentarPacoteRodizio(FolhosasPacote, p,
                            6.5f + v * 1.5f, giro, null, 30))
                        ArvoreFolhosaDecor(p, 0.95f + v * 0.4f,
                                           CorPaleta(FolhasVila, v),
                                           CorPaleta(FolhasFloresta, v), giro);
                }
                else if (gruposDecoracao % 2 == 0 &&
                         TentarPacoteContado("TreeStump01", p,
                             1.0f + v * 0.4f, giro, null, 10) != null)
                {
                    // Toco do pacote no lugar do arbusto.
                }
                else
                    ArbustoDecor(p, 0.9f + v * 0.4f,
                                 CorPaleta(FolhasVila, v),
                                 CorPaleta(FloresDecoracao, v));
            }
            // Lote 15: as arvores dos arredores do vilarejo (anel
            // fora do rio) sairam: elas nasciam sobre o chao
            // continuo, no vao que agora e vazio entre a ilha do
            // vilarejo e as ilhas dos biomas -- ficariam flutuando
            // sem apoio. Parte da vegetacao voltou nas ilhotas
            // decorativas (CriarIlhotas).
            // Cabanas de lenhador na Floresta e tendas no Deserto
            for (int i = 0; i < 4; i++)
            {
                if (!SortearPontoDecoracao(ref rng, CentroFloresta, 0f, 104f,
                                           78f, 4.2f, out p, out v,
                                           out giro))
                    continue;
                gruposDecoracao++;
                // Lote 17: cabana = casa da VilaFantasia no
                // mesmo ponto; sem modelo, a casinha por codigo.
                if (!TentarPacoteRodizio(CasasVilaPacote, p, 5.0f,
                                         giro, null, 40))
                {
                    ModelosQuest.Casa(raizMapa, p, giro,
                        new Color(0.80f, 0.66f, 0.48f),
                        new Color(0.42f, 0.55f, 0.30f), 1.35f);
                    ContarPrimitivos(4);
                }
            }
            for (int i = 0; i < 4; i++)
            {
                if (!SortearPontoDecoracao(ref rng, CentroDeserto, 0f, 104f,
                                           78f, 3.4f, out p, out v,
                                           out giro))
                    continue;
                gruposDecoracao++;
                // Lote 17: tenda do pacote de sobrevivencia no
                // mesmo ponto; sem modelo, a tenda por codigo.
                if (!TentarPacoteRodizio(
                        new string[] { "Tent_01", "Tent_02" }, p,
                        2.9f, giro, null, 8))
                {
                    ModelosQuest.Cone(raizMapa, "TendaDeserto", p, 2.6f, 2.8f,
                        new Color(0.92f, 0.80f, 0.58f), 8);
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder, raizMapa,
                        "TendaPoste", p + new Vector3(0f, 1.6f, 0f),
                        new Vector3(0.12f, 1.6f, 0.12f),
                        new Color(0.48f, 0.34f, 0.20f));
                    ContarPrimitivos(2);
                }
            }
            CriarExtrasLote18();
        }

        // Lote 18: props novos em ponto conferido, depois da
        // decoracao que ja existia (prioridade dela no teto).
        // Sorteio proprio p/ nao deslocar nenhum ponto antigo.
        // Item sem modelo nao sorteia ponto, entao o mapa sem
        // o ZIP novo fica igual ao do lote 17.
        void CriarExtrasLote18()
        {
            uint rng = SementeSorteio(20261226);
            Vector3 p;
            float v;
            float giro;

            // Sombras: cemiterio espalhado (lapides, tumulos,
            // ossos, caixao, cerca, cruz e arbusto seco).
            // Tint null porque a cor e vertex color.
            string[] cemiterio =
            {
                "Sombras_tombstone1", "Sombras_tombstone2",
                "Sombras_brokentombstone1",
                "Sombras_brokentombstone3",
                "Sombras_grave1", "Sombras_grave3",
                "Sombras_buried_grave1",
                "Sombras_bone1", "Sombras_bone2",
                "Sombras_sjull", "Sombras_coffin",
                "Sombras_fence", "Sombras_brokencross1",
                "Gelo_Dead_Bush_A"
            };
            float[] alturasCemiterio =
            {
                1.6f, 1.6f, 1.3f, 1.3f, 1.25f, 1.25f, 0.7f,
                0.8f, 0.8f, 0.7f, 1.1f, 1.35f, 1.9f, 1.4f
            };
            for (int i = 0; i < cemiterio.Length; i++)
            {
                if (!PacoteExiste(cemiterio[i])) continue;
                if (!SortearPontoDecoracao(ref rng, CentroSombras,
                        0f, 104f, 70f, 1.5f, out p, out v,
                        out giro))
                    continue;
                gruposDecoracao++;
                TentarPacoteContado(cemiterio[i], p,
                    alturasCemiterio[i], giro, null, 6);
            }

            // Gelo: cerca, banco, lampiao e arbusto seco
            // nevados espalhados pelo bioma.
            string[] propsGelo =
            {
                "Gelo_Fence_Post_Rails_Snow",
                "Gelo_Fence_Post_Rails_Snow",
                "Gelo_Wood_Bench_A_Snow",
                "Gelo_Wood_Bench_A_Snow",
                "Gelo_lamp_post_snow", "Gelo_lamp_post_snow",
                "Gelo_Dead_Bush_A", "Gelo_Dead_Bush_A"
            };
            float[] alturasPropGelo =
            {
                1.2f, 1.2f, 1.1f, 1.1f, 3.2f, 3.2f, 1.4f, 1.4f
            };
            for (int i = 0; i < propsGelo.Length; i++)
            {
                if (!PacoteExiste(propsGelo[i])) continue;
                if (!SortearPontoDecoracao(ref rng, CentroGelo,
                        0f, 118f, 88f, 1.6f, out p, out v,
                        out giro))
                    continue;
                gruposDecoracao++;
                TentarPacoteContado(propsGelo[i], p,
                    alturasPropGelo[i], giro, null, 10);
            }

            // Ilhas: boias, corais, anemona e alga na margem,
            // na agua ao redor das ilhas (fora da areia, longe
            // de ponte e de casa, dentro do disco do mar).
            string[] margem =
            {
                "Oceano_Buoy", "Oceano_Buoy", "Oceano_Buoy",
                "Oceano_Buoy",
                "Oceano_Coral", "Oceano_Coral", "Oceano_Coral",
                "Oceano_SmallCoral", "Oceano_SmallCoral",
                "Oceano_SmallCoral",
                "Oceano_Anemone", "Oceano_Anemone",
                "Oceano_LongPlant", "Oceano_LongPlant",
                "Oceano_LongPlant"
            };
            float[] alturasMargem =
            {
                1.6f, 1.6f, 1.6f, 1.6f,
                1.8f, 1.8f, 1.8f,
                1.2f, 1.2f, 1.2f,
                1.1f, 1.1f,
                2.3f, 2.3f, 2.3f
            };
            for (int i = 0; i < margem.Length; i++)
            {
                if (!PacoteExiste(margem[i])) continue;
                for (int tentativa = 0; tentativa < 40;
                     tentativa++)
                {
                    int ilha = InteiroSorteio(ref rng,
                        IlhasCentros.Length);
                    float ang = (float)ProximoSorteio(ref rng) *
                                Mathf.PI * 2f;
                    float raio = IlhasRaios[ilha] *
                        (1.05f +
                         (float)ProximoSorteio(ref rng) * 0.20f);
                    Vector3 pos = IlhasCentros[ilha] +
                        new Vector3(Mathf.Cos(ang) * raio, 0f,
                                    Mathf.Sin(ang) * raio);
                    float dxMar = pos.x - CentroIlhas.x;
                    float dzMar = pos.z - CentroIlhas.z;
                    if (dxMar * dxMar + dzMar * dzMar >
                        124f * 124f)
                        continue;
                    bool naAreia = false;
                    for (int j = 0; j < IlhasCentros.Length; j++)
                    {
                        float dx = pos.x - IlhasCentros[j].x;
                        float dz = pos.z - IlhasCentros[j].z;
                        float limite = IlhasRaios[j] * 0.99f;
                        if (dx * dx + dz * dz <
                            limite * limite)
                            naAreia = true;
                    }
                    if (naAreia) continue;
                    if (DistanciaDosCaminhos(pos) < 7f) continue;
                    if (!LongeDasCasas(pos, 9f)) continue;
                    bool encostado = false;
                    for (int j = 0; j < pontosDecoracao.Count;
                         j++)
                    {
                        float dx = pos.x - pontosDecoracao[j].x;
                        float dz = pos.z - pontosDecoracao[j].z;
                        if (dx * dx + dz * dz < 16f)
                            encostado = true;
                    }
                    if (encostado) continue;
                    pos.y = margem[i].Contains("Buoy")
                        ? -0.25f : -0.4f;
                    float giroMargem =
                        (float)ProximoSorteio(ref rng) * 360f;
                    if (TentarPacoteContado(margem[i], pos,
                            alturasMargem[i], giroMargem, null,
                            8) != null)
                    {
                        gruposDecoracao++;
                        pontosDecoracao.Add(
                            new Vector3(pos.x, 2f, pos.z));
                    }
                    break;
                }
            }

            // Deserto: agua, palmeiras e ruina no anel dos
            // oasis que ja existem. A agua entra na escala
            // nativa do prefab sobre o disco atual (peca
            // plana, altura-alvo esticaria a largura) e o
            // disco por codigo continua embaixo de reserva.
            for (int i = 0; i < pontosOasis.Count; i++)
            {
                Vector3 centro = pontosOasis[i];
                Vector3 posAgua = centro;
                posAgua.y = 0.32f;
                TentarPacoteContado("Oasis_Water", posAgua, 0f,
                    i * 40f, null, 4);
                for (int k = 0; k < 2; k++)
                {
                    float ang = i * 2.1f + k * 2.4f;
                    Vector3 pos = centro + new Vector3(
                        Mathf.Cos(ang) * 7.6f, 0f,
                        Mathf.Sin(ang) * 7.6f);
                    if (DistanciaDosCaminhos(pos) < 4f ||
                        !LongeDasCasas(pos, 6f))
                        continue;
                    if (TentarPacoteRodizio(
                            PalmeirasOasisPacote, pos, 6.2f,
                            ang * Mathf.Rad2Deg, null, 16))
                    {
                        gruposDecoracao++;
                        pontosDecoracao.Add(
                            new Vector3(pos.x, 2f, pos.z));
                    }
                }
                float angRuina = i * 2.1f + 4.2f;
                Vector3 posRuina = centro + new Vector3(
                    Mathf.Cos(angRuina) * 9.4f, 0f,
                    Mathf.Sin(angRuina) * 9.4f);
                if (DistanciaDosCaminhos(posRuina) >= 4f &&
                    LongeDasCasas(posRuina, 6f) &&
                    TentarPacoteRodizio(RuinasOasisPacote,
                        posRuina, 3.4f,
                        angRuina * Mathf.Rad2Deg, null, 10))
                {
                    gruposDecoracao++;
                    pontosDecoracao.Add(
                        new Vector3(posRuina.x, 2.4f, posRuina.z));
                }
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

        // Lote 16: detalhe do pacote no mesmo ponto de pegada
        // 0,45 -- Flower01/Grass01 so Floresta e Vilarejo, com
        // teto rigido por tipo (26/30) p/ nao virar tapete de
        // prefab; pedrinha dos outros biomas vira Cobble baixo.
        // ContarPrimitivos(1) fica mesmo com prefab: contagem
        // conservadora contra o teto de decoracao.
        bool TentarDetalhePacote(Vector3 p, string nome, float altura,
                                 int tetoTipo)
        {
            float giro = (detalhesDecoracao * 53f) % 360f;
            return TentarPacoteContado(nome, p, altura, giro, null,
                                       tetoTipo) != null;
        }

        // Lote 17: detalhe em rodizio (flor/grama dos pacotes).
        bool TentarDetalheRodizio(Vector3 p, string[] nomes,
                                  float altura, int tetoTipo)
        {
            float giro = (detalhesDecoracao * 53f) % 360f;
            return TentarPacoteRodizio(nomes, p, altura, giro,
                                       null, tetoTipo);
        }

        void CriarDetalhe(Vector3 p, int regiao, int sorte)
        {
            detalhesDecoracao++;
            ContarPrimitivos(1);
            Color flor = FloresDecoracao[sorte % FloresDecoracao.Length];
            if (regiao == 0)
            {
                if (sorte <= 1)
                {
                    if (!TentarDetalheRodizio(p, FloresPacote, 0.75f, 20))
                        ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                            "FlorChao", p + new Vector3(0f, 0.32f, 0f),
                            new Vector3(0.42f, 0.42f, 0.42f), flor,
                            0.35f, Vector3.zero, false);
                }
                else if (sorte == 2)
                {
                    if (!TentarDetalheRodizio(p, GramasPacote, 0.85f, 24))
                        SemSombra(ModelosQuest.Cone(raizMapa, "TufoGrama", p,
                            0.38f, 0.65f, new Color(0.35f, 0.72f, 0.28f), 7));
                }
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
                {
                    if (!TentarDetalheRodizio(p, FloresPacote, 0.75f, 20))
                        ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                            "FlorChao", p + new Vector3(0f, 0.30f, 0f),
                            new Vector3(0.40f, 0.40f, 0.40f), flor,
                            0.35f, Vector3.zero, false);
                }
                else if (sorte == 1)
                {
                    if (!TentarDetalheRodizio(p, GramasPacote, 0.85f, 24))
                        SemSombra(ModelosQuest.Cone(raizMapa, "TufoGrama", p,
                            0.42f, 0.75f, new Color(0.16f, 0.46f, 0.20f), 7));
                }
                else if (sorte == 2)
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "CogumeloMiudo", p + new Vector3(0f, 0.28f, 0f),
                        new Vector3(0.55f, 0.45f, 0.55f),
                        new Color(0.85f, 0.35f, 0.28f),
                        0.2f, Vector3.zero, false);
                else if (!TentarDetalhePacote(p, "Floresta_log",
                             0.7f, 12))
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "FolhaCaida", p + new Vector3(0f, 0.16f, 0f),
                        new Vector3(0.65f, 0.22f, 0.65f),
                        new Color(0.65f, 0.42f, 0.18f),
                        0f, Vector3.zero, false);
            }
            else if (regiao == 2)
            {
                if (sorte <= 1)
                {
                    if (!TentarCobblePacote(p, 2))
                        ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                            "PedrinhaDeserto", p + new Vector3(0f, 0.20f, 0f),
                            new Vector3(0.60f, 0.40f, 0.50f),
                            sorte == 0 ? new Color(0.80f, 0.66f, 0.45f)
                                       : new Color(0.94f, 0.90f, 0.80f),
                            0f, Vector3.zero, false);
                }
                else if (sorte == 2)
                {
                    // Lote 18: plantinha verde do GeeZyy no
                    // ponto do osso, pedra de areia no tufo.
                    if (!TentarDetalhePacote(p,
                            "Deserto_green_plant", 0.95f, 12))
                        ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                            "OssoDeserto", p + new Vector3(0f, 0.20f, 0f),
                            new Vector3(0.80f, 0.28f, 0.35f),
                            new Color(0.94f, 0.90f, 0.80f),
                            0f, Vector3.zero, false);
                }
                else if (!TentarDetalhePacote(p,
                             "Deserto_small_rock", 0.85f, 12))
                    SemSombra(ModelosQuest.Cone(raizMapa, "TufoSeco", p,
                        0.36f, 0.60f, new Color(0.72f, 0.62f, 0.36f), 7));
            }
            else if (regiao == 1)
            {
                if (sorte % 2 == 0)
                {
                    if (!TentarCobblePacote(p, 1))
                        ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                            "PedraVulcaoMiuda", p + new Vector3(0f, 0.22f, 0f),
                            new Vector3(0.65f, 0.45f, 0.55f),
                            new Color(0.25f, 0.21f, 0.21f),
                            0f, Vector3.zero, false);
                }
                else
                    SemSombra(ModelosQuest.Cone(raizMapa,
                        "CristalLavaMiudo", p, 0.30f, 0.90f,
                        new Color(1f, 0.52f, 0.14f), 6, 0.9f));
            }
            else if (regiao == 5)
            {
                if (sorte == 0)
                {
                    if (!TentarCobblePacote(p, 5))
                        ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                            "PedraNeveMiuda", p + new Vector3(0f, 0.22f, 0f),
                            new Vector3(0.65f, 0.45f, 0.55f),
                            new Color(0.93f, 0.96f, 1f),
                            0f, Vector3.zero, false);
                }
                else if (sorte == 2)
                {
                    // Lote 18: montinho de neve no ponto da
                    // bola de neve por codigo.
                    if (!TentarDetalheRodizio(p,
                            MontinhosNevePacote, 0.85f, 16))
                        ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                            "BolaNeve", p + new Vector3(0f, 0.30f, 0f),
                            new Vector3(0.60f, 0.60f, 0.60f),
                            new Color(0.95f, 0.97f, 1f),
                            0f, Vector3.zero, false);
                }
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
                {
                    if (!TentarCobblePacote(p, 6))
                        ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                            "PedraSombraMiuda", p + new Vector3(0f, 0.22f, 0f),
                            new Vector3(0.65f, 0.45f, 0.55f),
                            new Color(0.30f, 0.27f, 0.42f),
                            0f, Vector3.zero, false);
                }
                else if (!TentarDetalheRodizio(p,
                             new string[] { "Sombras_bone1",
                                            "Sombras_bone2",
                                            "Sombras_sjull" },
                             0.7f, 12))
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                        "CogumeloSombra", p + new Vector3(0f, 0.30f, 0f),
                        new Vector3(0.55f, 0.50f, 0.55f),
                        new Color(0.55f, 0.35f, 0.85f),
                        0.45f, Vector3.zero, false);
            }
            else // ilhas
            {
                if (sorte <= 1)
                {
                    // Lote 18: coralzinho na areia em metade
                    // dos pontos de concha.
                    if (sorte == 0 ||
                        !TentarDetalhePacote(p,
                            "Oceano_SmallCoral", 0.8f, 10))
                        ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                            "Concha", p + new Vector3(0f, 0.30f, 0f),
                            new Vector3(0.45f, 0.28f, 0.45f),
                            sorte == 0 ? new Color(1f, 0.82f, 0.82f)
                                       : Color.white,
                            0.15f, Vector3.zero, false);
                }
                else if (sorte == 2)
                {
                    if (!TentarCobblePacote(p, 3))
                        ModelosQuest.Primitivo(PrimitiveType.Sphere, raizMapa,
                            "PedrinhaIlha", p + new Vector3(0f, 0.20f, 0f),
                            new Vector3(0.55f, 0.38f, 0.48f),
                            new Color(0.65f, 0.67f, 0.70f),
                            0f, Vector3.zero, false);
                }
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
                          new Color(0.55f, 0.32f, 0.20f), 3.0f);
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
