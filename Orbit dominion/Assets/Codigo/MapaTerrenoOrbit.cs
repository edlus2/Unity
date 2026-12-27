using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ============================================================================
// MapaTerrenoOrbit — mapas 3D editáveis do Orbit Dominion.
//
// Gera, por código, um terreno com morros esculpidos, estradas ligando as
// casinhas (bases) e decorações por bioma. Tudo nasce organizado na Hierarchy:
//
//   MapaEditavel_<nome do mapa>
//     01_Relevo        (malha do terreno com morros)
//     02_Estradas      (estrada ligando as casinhas + faixas)
//     03_Casinhas      (marcadores no chão sob cada base)
//     04_Decoracoes    (árvores, pedras, cristais... um objeto por item)
//
// COMO EDITAR (Edlu):
// - Os parâmetros (altura dos morros, semente, quantidade de decorações,
//   largura da estrada) ficam no Inspector do GameManager, em
//   "Configuração Individual dos 5 Mapas" — cada mapa tem os seus.
// - Para montar cenário na mão: crie um objeto vazio na cena, arraste
//   rochas/prédios/casinhas para dentro dele e ligue esse objeto no campo
//   "grupoCenarioManualNaCena" do mapa. Com grupo manual ligado, as
//   decorações automáticas daquele mapa são desligadas (o relevo e as
//   estradas continuam), para não brigar com o que você colocou.
// - Para desligar o terreno gerado de um mapa e voltar ao chão plano antigo,
//   desmarque "usarTerrenoGerado" na configuração do mapa.
// - Durante o Play, o objeto MapaEditavel_* tem estes mesmos parâmetros no
//   Inspector e um botão de contexto "Regenerar mapa" (clique direito no
//   componente) para testar valores novos sem reiniciar a partida.
// - Decorações plugáveis: se existir um FBX em Assets/Resources/Modelos3D/
//   com o nome da decoração (Decoracao_Arvore.fbx, Decoracao_Pedra.fbx,
//   Decoracao_Cacto.fbx, Decoracao_Cristal.fbx, Decoracao_Ruina.fbx etc. —
//   lista completa no LEIA-ME.md), ele entra no lugar da primitiva, alinhado
//   e com os pés no chão automaticamente.
// - Cada bioma tem clima próprio em AplicarClimaBioma: céu com gradiente e
//   disco do sol (skybox procedural por código, sem asset novo), ângulo/cor/
//   intensidade do sol, sombra suave (resolução conforme a qualidade
//   gráfica das Opções), névoa e luz ambiente em três tons (céu/meio/chão).
//   Ao voltar ao lobby, RestaurarClimaPadrao devolve o skybox e o ângulo
//   originais da cena. Se você personalizar a luz/névoa de um mapa no
//   Inspector do GameManager, a sua configuração manda.
// - Nuvens andam com o vento do bioma (nunca na Lua; qualidade Baixa =
//   sem nuvens) e a água das lagoas/poças brilha e ondula (AguaOrbit).
// - Geração em etapas (tela de carregamento): GerarRotina faz o mesmo
//   mapa de sempre, mas fatiado em trechos com yield entre eles (relevo,
//   textura do chão em faixas de linhas, estradas, decorações em lotes),
//   reportando o progresso real (0..1 + nome da etapa) para a barra do
//   HUD. O resultado é idêntico ao da geração síncrona antiga — mesma
//   semente, mesma ordem de sorteios, mesmos pixels. Gerar() continua
//   existindo como versão síncrona (botão "Regenerar mapa" do Inspector),
//   executando a mesma rotina de uma vez.
// ============================================================================
public class MapaTerrenoOrbit : MonoBehaviour
{
    [Header("Parâmetros do mapa (editáveis)")]
    public int indiceMapa = 0;
    public string nomeMapa = "Mapa";
    public Vector2 tamanhoMapa = new Vector2(180f, 126f);
    [Tooltip("Altura máxima dos morros. 0 = chão plano.")]
    public float alturaMorros = 5f;
    [Tooltip("Troque a semente para mudar o desenho dos morros/decorações.")]
    public int semente = 1234;
    public int quantidadeDecoracoes = 90;
    public float larguraEstrada = 5f;
    public bool gerarDecoracoes = true;

    // Posições das casinhas usadas na geração (para regenerar igual).
    [HideInInspector] public List<Vector3> posicoesCasinhas = new List<Vector3>();

    // ---- Estado do terreno ativo (para as unidades seguirem o relevo) ----
    private static float[,] gradeAlturas;
    private static int gradeLargura;
    private static int gradeComprimento;
    private static Vector2 gradeOrigem;   // canto mínimo (x,z) da grade
    private static Vector2 gradePasso;    // distância entre pontos da grade
    private static GameObject raizAtual;
    private static int indiceMapaAtual = -1;
    private static int varianteChefeAtual = -1; // 0..5 mapas chefe/subchefe
    public static int VarianteChefeAtual => varianteChefeAtual;
    // Bioma base de cada mapa de chefe (5..10): cada um unico
    // em clima/cor/arena/semente, sobre um bioma conhecido.
    public static int BiomaBaseMapaChefe(int indiceMapa)
    {
        int[] bases = { 0, 4, 1, 2, 3, 4 };
        return indiceMapa >= 5 && indiceMapa <= 10 ? bases[indiceMapa - 5] : Mathf.Clamp(indiceMapa, 0, 4);
    }
    public static Color CorVarianteChefe(int variante)
    {
        Color[] cores = {
            new Color(0.55f,0.25f,0.95f), new Color(1f,0.30f,0.12f),
            new Color(1f,0.62f,0.10f), new Color(0.25f,0.75f,1f),
            new Color(0.35f,1f,0.35f), new Color(1f,0.15f,0.45f) };
        return cores[Mathf.Clamp(variante,0,5)];
    }
    // Ponte de rampa do pacote free plugada no Mapa 2 (25/12):
    // o piso segue a rampa das pontas. Sem o zip extraido volta
    // o tabuleiro cinza plano e o piso plano de antes.
    private static bool ponteRampaAtiva;
    public static bool MapaPonteAtivo => indiceMapaAtual == 1 && TerrenoAtivo;

    // Ponte do Mapa 2 (25/12, foto do Edlu): maior, 52 x 14, de um
    // lado ao outro do canion (paredes em x = +-21, fundo vazio em
    // -5,5, sem terra/aterro embaixo). Estrada de terra termina na
    // entrada (x = +-31) dos dois lados, em curva; sobre a ponte
    // quem manda e o deck. Pista lateral em z = +-4,2: fora das
    // torres neutras do posto do meio (cantos em z = +-2,6, era
    // nelas que a tropa agarrava) e longe da grade (z = +-5,8).
    private const float PonteMeioComprimento = 32f;
    private const float PonteMeiaLargura = 7f;
    private const float PontePistaZ = 4.2f;
    private const float PonteGradeZ = 5.8f;
    private const float PonteEntradaX = 35f;
    // Estrada de terra vai ATE a ponte (foto 25/12 item 2): a
    // fita termina sobre o inicio do deck (x = +-27), nao 5 m
    // antes dele. A rota da tropa continua alinhando em +-31.
    private const float PonteEstradaX = 31f;
    private const float CanionParedeX = 21f;
    private const float PonteDeckY = 1.9f;
    // Margens niveladas com a ponte (foto 25/12: "nivela o mapa
    // com a ponte"): o plato das margens fica na MESMA altura do
    // deck, entao a ponte entra no nivel do mapa, sem degrau nem
    // rampa de terra nas pontas.
    private const float PontePlatoY = PonteDeckY;

    // Cratera rasa numa base so (25/12, correcao do Edlu): UMA
    // base do lado inimigo, sorteada a cada partida pelo
    // GameManager, em todos os mapas -- NUNCA na central do
    // jogador nem na central inimiga, e nao em todas as bases.
    // Bem menor e quase plana (foto 25/12 18:32: "cratera
    // muito grande ainda" -- a parede vinha do plato rebaixado
    // da base contra o morro em volta, nao so do perfil):
    // fundo -0,12, borda +0,06, raio 5,2, influencia ate ~7,2.
    // DUAS entradas em rampa
    // -- na frente da base e a direita dela; os outros lados
    // fechados (borda + pedras com obstaculo) e a tropa entra/sai
    // pelas entradas (DestinoTerrestre).
    private struct BaseCratera
    {
        public Vector2 centro;
        public Vector2 frente;
        public Vector2 direita;
        public float raio;
    }
    private static readonly List<BaseCratera> craterasBases =
        new List<BaseCratera>();

    // Cratera mais larga para os lados e para a frente (foto
    // 25/12 19:29 e 19:47 item 1, setas vermelhas: "ficou bom,
    // so aumenta a cratera mais para os lados"): elipse alongada
    // no eixo lateral (+62%) e na frente da base (+30%); atras
    // fica como estava. Malha e rota da tropa usam o mesmo
    // alongamento, senao o ponto de saida da rota fica dentro
    // da parede nova.
    private static float AlongamentoCratera(BaseCratera cratera,
        Vector2 direcao)
    {
        float lado = Mathf.Abs(Vector2.Dot(direcao, cratera.direita));
        float frente = Mathf.Max(0f,
            Vector2.Dot(direcao, cratera.frente));
        return 1f + 0.62f * lado * lado + 0.30f * frente * frente;
    }

    // Raio da crista da malha naquela direcao (anel da crista =
    // 6,05 m antes do alongamento).
    private static float RaioCristaCratera(BaseCratera cratera,
        Vector2 direcao)
    {
        return 6.05f * AlongamentoCratera(cratera, direcao);
    }

    private static void RegistrarCraterasBases(
        List<Vector3> casinhas, int indiceMapa,
        Vector3? posicaoBaseCratera)
    {
        // Cratera de base REMOVIDA (foto 25/12 20:27: "tire a
        // cratera criada... nao esta ficando bom"): nenhuma
        // cratera e registrada, entao nao nasce malha, pintura
        // no chao, rebaixo nem rota pelas entradas -- a base
        // assenta no terreno normal, como as outras. (A
        // cratera grande do Mapa 5 e do bioma, nao desta.)
        craterasBases.Clear();
        return;
        if (casinhas == null || casinhas.Count == 0) return;
        List<Vector2> pontos = new List<Vector2>();
        foreach (Vector3 c in casinhas)
            pontos.Add(new Vector2(c.x, c.z));
        Vector2[] frentes = FrentesDasBases(pontos);

        int escolhida = -1;
        if (posicaoBaseCratera.HasValue)
        {
            // GameManager sorteou uma base do lado inimigo (posto
            // neutro do lado de la ou portal da Sobrevivencia),
            // nunca uma central: vale a casinha mais perto dela.
            Vector2 alvo = new Vector2(posicaoBaseCratera.Value.x,
                posicaoBaseCratera.Value.z);
            float menor = float.MaxValue;
            for (int i = 0; i < pontos.Count; i++)
            {
                float d = Vector2.Distance(pontos[i], alvo);
                if (d < menor) { menor = d; escolhida = i; }
            }
        }
        if (escolhida < 0)
        {
            // Sem sorteio (regenerar pelo Inspector): deduz uma
            // base do lado inimigo -- fora das centrais (par mais
            // distante), fora do centro e com x positivo. Na
            // Sobrevivencia a central do jogador fica no centro e
            // os portais inimigos sao os de x positivo.
            bool temCentro = false;
            foreach (Vector2 ponto in pontos)
                if (ponto.magnitude < 6f) temCentro = true;
            int centralA = 0, centralB = pontos.Count - 1;
            float maior = -1f;
            for (int i = 0; i < pontos.Count; i++)
            for (int j = i + 1; j < pontos.Count; j++)
            {
                float d = Vector2.Distance(pontos[i], pontos[j]);
                if (d > maior) { maior = d; centralA = i; centralB = j; }
            }
            List<int> candidatas = new List<int>();
            for (int i = 0; i < pontos.Count; i++)
            {
                if (pontos[i].magnitude < 6f) continue;
                if (pontos[i].x <= 1f) continue;
                if (!temCentro && (i == centralA || i == centralB))
                    continue;
                candidatas.Add(i);
            }
            if (candidatas.Count == 0) return;
            escolhida = candidatas[Random.Range(0, candidatas.Count)];
        }

        Vector2 frente = frentes[escolhida];
        craterasBases.Add(new BaseCratera
        {
            centro = pontos[escolhida],
            frente = frente,
            // Direita de quem olha pela frente (+Z -> +X).
            direita = new Vector2(frente.y, -frente.x),
            raio = 5.2f
        });
    }

    // Perfil da cratera somado ao relevo: fundo -0,12, borda +0,06
    // (so um rebaixo leve -- nao um buraco nem uma parede). A
    // transicao e concentrada perto do raio para a crista ler
    // como cratera sem aumentar raio nem altura (foto 25/12
    // 18:39: altura boa, mas nao parecia cratera).
    // Nas entradas (frente/direita) a borda some e o fundo vira
    // rampa suave ate o chao de fora.
    private static float AplicarCraterasBases(Vector2 ponto, float altura)
    {
        float resultado = altura;
        foreach (BaseCratera cratera in craterasBases)
        {
            Vector2 delta = ponto - cratera.centro;
            float rBruto = delta.magnitude;
            Vector2 direcao = rBruto > 0.01f ? delta / rBruto : cratera.frente;
            // Raio normalizado pelo alongamento: o rebaixo do
            // terreno acompanha a malha mais larga dos lados.
            float r = rBruto / AlongamentoCratera(cratera, direcao);
            if (r > cratera.raio + 2.0f) continue;
            float alinhamento = Mathf.Max(
                Vector2.Dot(direcao, cratera.frente),
                Vector2.Dot(direcao, cratera.direita));
            float abertura = Mathf.SmoothStep(0.70f, 0.92f, alinhamento);
            float fundo = -0.12f * (1f - Mathf.SmoothStep(
                cratera.raio - 1.15f, cratera.raio + 0.15f, r));
            fundo *= 1f - abertura * 0.88f * Mathf.SmoothStep(
                cratera.raio - 1.9f, cratera.raio + 0.6f, r);
            float borda = 0.06f * Mathf.Exp(
                -Mathf.Pow((r - cratera.raio) / 0.42f, 2f))
                * (1f - abertura);
            float saia = 0.02f * Mathf.Exp(
                -Mathf.Pow((r - (cratera.raio + 0.75f)) / 0.58f, 2f))
                * (1f - abertura * 0.7f);
            resultado += fundo + borda + saia;
        }
        return resultado;
    }
    // Bioma do mapa ativo (0 Planicie, 1 Deserto, 2 Lua, 3 Pantano,
    // 4 Cratera): o pad da base tinge a fundacao por ele.
    public static int IndiceMapaAtual => indiceMapaAtual;
    public static bool MapaCrateraAtivo => indiceMapaAtual == 4 && TerrenoAtivo;

    public static bool TerrenoAtivo => gradeAlturas != null && raizAtual != null;

    // Altura do chão (relevo) numa posição do mundo. Sem terreno gerado, 0.
    public static float AlturaSolo(Vector3 posicao)
    {
        if (gradeAlturas == null) return 0f;

        float gx = (posicao.x - gradeOrigem.x) / gradePasso.x;
        float gz = (posicao.z - gradeOrigem.y) / gradePasso.y;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(gx), 0, gradeLargura - 2);
        int z0 = Mathf.Clamp(Mathf.FloorToInt(gz), 0, gradeComprimento - 2);
        float fx = Mathf.Clamp01(gx - x0);
        float fz = Mathf.Clamp01(gz - z0);

        float h00 = gradeAlturas[x0, z0];
        float h10 = gradeAlturas[x0 + 1, z0];
        float h01 = gradeAlturas[x0, z0 + 1];
        float h11 = gradeAlturas[x0 + 1, z0 + 1];
        float altura = Mathf.Lerp(Mathf.Lerp(h00, h10, fx),
                                  Mathf.Lerp(h01, h11, fx), fz);
        // Mapa 2: sobre a ponte quem manda e o deck (1,12), nao a
        // grade do terreno -- embaixo e o fundo vazio do canion
        // (-5,5), sem terra encostando na ponte. As margens estao
        // niveladas na mesma altura do deck (PontePlatoY =
        // PonteDeckY), entao o piso e plano de ponta a ponta e a
        // tropa entra/sai da ponte sem degrau.
        if (MapaPonteAtivo && Mathf.Abs(posicao.z) <= PonteMeiaLargura &&
            Mathf.Abs(posicao.x) <= PonteMeioComprimento)
            altura = Mathf.Max(altura, PonteDeckY);
        return altura;
    }

    public static void Limpar()
    {
        if (raizAtual != null)
            Destroy(raizAtual);
        raizAtual = null;
        gradeAlturas = null;
        indiceMapaAtual = -1;
        varianteChefeAtual = -1;
        ponteRampaAtiva = false;
        craterasBases.Clear();
        // Os obstáculos sólidos são das decorações deste mapa: somem
        // junto com o terreno, para a próxima partida não colidir
        // com árvore invisível do mapa anterior.
        ObstaculosOrbit.LimparDecoracoes();
        // Caches estaticos de material zerados a cada mapa
        // (26/12 19:38 "ainda esta": material de agua/margem/
        // fluxo/manchas de um Play anterior nao pode sobreviver
        // e pintar o campo do mapa seguinte).
        materialAguaRiacho = null;
        materialMargemRiacho = null;
        materialFluxoRiacho = null;
        matSulcoEstrada = null;
        matFaixaBrancaAsfalto = null;
        matFaixaAmarelaAsfalto = null;
        matCentroEstrada = null;
        indiceSulcoEstrada = -1;
        materiaisManchaPlanicie.Clear();
        cacheMateriaisEstrutura.Clear();
        cacheMateriaisEmissivos.Clear();
        materiaisConcreto.Clear();
        texturaConcreto = null;
        materiaisNuvem.Clear();
        texturaNuvemRealista = null;
        texturaGraoEstrutura = null;
        materialSombraContato = null;
    }

    // Orçamento de tempo de cada trecho da geração fatiada: passou
    // disso, a rotina devolve o quadro (yield) para a tela de
    // carregamento desenhar e a interface não congelar. 12 ms deixa
    // folga para o desenho do quadro mesmo no Xbox One; num PC rápido
    // os trechos rendem mais linhas por quadro e o mapa nasce em
    // poucos quadros, sem espera artificial.
    // v34 carregamento: 12 ms/quadro fazia a barra andar mas
    // o relogio real demorar (yield espera o proximo quadro).
    // 30 ms por trecho: tela de carregamento ainda atualiza
    // (~20 fps) e o total cai bastante.
    private const float OrcamentoTrechoSegundos = 0.030f;

    private static bool TrechoEstourou(float inicioTrecho)
    {
        return Time.realtimeSinceStartup - inicioTrecho >
               OrcamentoTrechoSegundos;
    }

    // Reembala o progresso de uma sub-etapa (0..1 dela) na faixa
    // [inicio, fim] do progresso geral, mantendo o nome da etapa.
    private static System.Action<float, string> FaixaProgresso(
        System.Action<float, string> aoProgredir, float inicio, float fim)
    {
        if (aoProgredir == null) return null;
        return (fracao, etapa) => aoProgredir(
            Mathf.Lerp(inicio, fim, Mathf.Clamp01(fracao)), etapa);
    }

    // Gera o mapa inteiro de uma vez (síncrono) e devolve o objeto
    // raiz. É a mesma rotina fatiada executada sem parar nos yields —
    // usada pelo botão "Regenerar mapa" do Inspector. Na entrada da
    // partida o GameManager usa GerarRotina, com a tela de
    // carregamento por cima.
    public static GameObject Gerar(
        int indiceMapa, string nomeMapa, Vector2 tamanhoMapa,
        float alturaMorros, int semente, int quantidadeDecoracoes, float larguraEstrada,
        bool gerarDecoracoes, GameObject[] modelosExclusivos, Vector2 escalaMinMaxObjetos,
        Color corTonalidade, List<Vector3> posicoesCasinhas,
        Vector3? posicaoBaseCratera = null)
    {
        GameObject raiz = null;
        IEnumerator rotina = GerarRotina(
            indiceMapa, nomeMapa, tamanhoMapa, alturaMorros, semente,
            quantidadeDecoracoes, larguraEstrada, gerarDecoracoes,
            modelosExclusivos, escalaMinMaxObjetos, corTonalidade,
            posicoesCasinhas, null, gerado => raiz = gerado,
            posicaoBaseCratera);
        // As sub-rotinas são achatadas (yield do Current delas, sempre
        // null), então andar na rotina aqui executa tudo de uma vez.
        while (rotina.MoveNext()) { }
        return raiz;
    }

    // Gera o mapa em etapas com yield entre os trechos pesados, para a
    // tela de carregamento continuar viva (antes era tudo num quadro
    // só e a entrada na partida travava, principalmente no Xbox).
    // aoProgredir recebe a fração real concluída (0..1) e o nome da
    // etapa; aoConcluir recebe o objeto raiz no fim. Tudo roda na
    // main thread (corrotina), então Texture2D/SetPixels/Apply e a
    // criação de objetos continuam seguros — só o cálculo é fatiado.
    public static IEnumerator GerarRotina(
        int indiceMapa, string nomeMapa, Vector2 tamanhoMapa,
        float alturaMorros, int semente, int quantidadeDecoracoes, float larguraEstrada,
        bool gerarDecoracoes, GameObject[] modelosExclusivos, Vector2 escalaMinMaxObjetos,
        Color corTonalidade, List<Vector3> posicoesCasinhas,
        System.Action<float, string> aoProgredir,
        System.Action<GameObject> aoConcluir,
        Vector3? posicaoBaseCratera = null)
    {
        aoProgredir?.Invoke(0f, "Preparando o terreno...");
        Debug.Log("[Orbit] Carregamento v34: trecho 30 ms, distancia da estrada em meia resolucao, sem normal inutil no Mapa 1.");
        Limpar();
        varianteChefeAtual = indiceMapa >= 5 && indiceMapa <= 10 ? indiceMapa - 5 : -1;
        if (varianteChefeAtual >= 0)
        {
            indiceMapa = BiomaBaseMapaChefe(indiceMapa);
            Debug.Log("[Orbit] MapaChefe v36: variante " + varianteChefeAtual + " unica (bioma base " + indiceMapa + ", clima/cor/arena proprios).");
        }
        // v29 (foto 26/12 21:03 "estrada muito feia"): a fita
        // de 5 m lia como avenida larga demais p/ as bases.
        // Mapa 1 estreita p/ 3,6 m (tropa/nave pousada ainda
        // cabem com folga); outros mapas mantem o Inspector.
        if (indiceMapa == 0)
            larguraEstrada = Mathf.Min(larguraEstrada, 3.6f);

        GameObject raiz = new GameObject("MapaEditavel_" + nomeMapa);
        raizAtual = raiz;
        indiceMapaAtual = indiceMapa;
        RegistrarCraterasBases(posicoesCasinhas, indiceMapa,
            posicaoBaseCratera);

        MapaTerrenoOrbit parametros = raiz.AddComponent<MapaTerrenoOrbit>();
        parametros.indiceMapa = indiceMapa;
        parametros.nomeMapa = nomeMapa;
        parametros.tamanhoMapa = tamanhoMapa;
        parametros.alturaMorros = alturaMorros;
        parametros.semente = semente;
        // Referencia 25/12 (foto 1 x foto 2): o campo atual e
        // ralo (90 decoracoes num mapa de 180x126). Adensa por
        // qualidade -- Baixa (Xbox) sobe pouco, Alta dobra.
        OpcoesOrbit.GarantirCarregado();
        float fatorDecoracao = OpcoesOrbit.qualidadeGrafica <= 0 ? 1.5f
            : OpcoesOrbit.qualidadeGrafica >= 2 ? 3.1f : 2.35f;
        quantidadeDecoracoes = Mathf.Min(360,
            Mathf.RoundToInt(quantidadeDecoracoes * fatorDecoracao));
        parametros.quantidadeDecoracoes = quantidadeDecoracoes;
        parametros.larguraEstrada = larguraEstrada;
        parametros.gerarDecoracoes = gerarDecoracoes;
        parametros.posicoesCasinhas = new List<Vector3>(posicoesCasinhas);

        // Estrada = rede ligando as casinhas (cada uma à vizinha mais próxima,
        // garantindo que todas fiquem conectadas).
        List<Vector2[]> trechosEstrada = MontarTrechosEstrada(posicoesCasinhas, indiceMapa);
        aoProgredir?.Invoke(0.02f, "Esculpindo os morros...");
        yield return null;

        // 1) Relevo com morros + textura do chão (a parte mais pesada:
        //    fica com a maior fatia da barra, 0,02 até 0,62).
        GameObject grupoRelevo = CriarGrupo(raiz.transform, "01_Relevo");
        IEnumerator rotinaRelevo = GerarRelevoRotina(
            grupoRelevo.transform, indiceMapa, tamanhoMapa, alturaMorros, semente,
            larguraEstrada, corTonalidade, posicoesCasinhas, trechosEstrada,
            FaixaProgresso(aoProgredir, 0.02f, 0.62f));
        while (rotinaRelevo.MoveNext())
            yield return rotinaRelevo.Current;

        // 2) Estradas sobre o relevo (textura do asfalto + fitas/postes)
        GameObject grupoEstradas = CriarGrupo(raiz.transform, "02_Estradas");
        IEnumerator rotinaEstradas = GerarEstradasRotina(
            grupoEstradas.transform, indiceMapa, larguraEstrada, trechosEstrada,
            FaixaProgresso(aoProgredir, 0.62f, 0.74f));
        while (rotinaEstradas.MoveNext())
            yield return rotinaEstradas.Current;

        // 3) Marcadores das casinhas (leve, um trecho só)
        aoProgredir?.Invoke(0.74f, "Marcando os postos avançados...");
        GameObject grupoCasinhas = CriarGrupo(raiz.transform, "03_Casinhas");
        GerarMarcadoresCasinhas(grupoCasinhas.transform, posicoesCasinhas);
        aoProgredir?.Invoke(0.76f, "Espalhando as decorações...");
        yield return null;

        // 4) Decorações do bioma (ou modelos exclusivos, se o mapa tiver),
        //    em lotes: cada modelo plugado pode custar um quadro.
        if (gerarDecoracoes && quantidadeDecoracoes > 0)
        {
            GameObject grupoDecoracoes = CriarGrupo(raiz.transform, "04_Decoracoes");
            IEnumerator rotinaDecoracoes = GerarDecoracoesRotina(
                grupoDecoracoes.transform, indiceMapa, tamanhoMapa, semente,
                quantidadeDecoracoes, larguraEstrada, modelosExclusivos,
                escalaMinMaxObjetos, posicoesCasinhas, trechosEstrada,
                FaixaProgresso(aoProgredir, 0.76f, 0.97f));
            while (rotinaDecoracoes.MoveNext())
                yield return rotinaDecoracoes.Current;
        }
        else
        {
            aoProgredir?.Invoke(0.97f, "Soltando as nuvens...");
        }

        // 4c) Micro-detalhes do chao (pedrinhas/tufos/cristais
        // fundidos em poucas malhas, estilo Paint Details do
        // Terrain): relevo de verdade de perto, sem objeto por
        // item nem colisor. So com decoracoes ligadas (cenario
        // manual continua mandando sozinho).
        if (gerarDecoracoes)
        {
            GameObject grupoDetalhes = CriarGrupo(raiz.transform, "04c_DetalhesChao");
            GerarDetalhesMiudosChao(grupoDetalhes.transform, indiceMapa,
                tamanhoMapa, semente, larguraEstrada, posicoesCasinhas,
                trechosEstrada);
        }

        // 4b) Estruturas do relevo especial: ponte do Mapa 2 e
        // barranco de pedras da cratera do Mapa 5.
        GameObject grupoEstruturas = CriarGrupo(raiz.transform, "04b_Estruturas");
        GerarEstruturasMapa(grupoEstruturas.transform, indiceMapa, trechosEstrada, larguraEstrada, tamanhoMapa, posicoesCasinhas);

        if (varianteChefeAtual >= 0)
            CriarArenaChefe(raiz.transform, varianteChefeAtual, tamanhoMapa);

        // 5) Céu: nuvens 3D se movendo devagar (menos na Lua/Cratera)
        GameObject grupoCeu = CriarGrupo(raiz.transform, "05_Ceu");
        GerarNuvens(grupoCeu.transform, indiceMapa, tamanhoMapa, semente);

        aoProgredir?.Invoke(1f, "Mapa pronto!");
        aoConcluir?.Invoke(raiz);
    }


    // Arena propria de cada chefe/subchefe: anel de pilares
    // emissivos na cor unica da variante ao redor do centro,
    // altura/raio variando por variante. So visual (sem
    // obstaculo, nao bloqueia tropa nem captura).
    private static void CriarArenaChefe(Transform pai, int variante, Vector2 tamanhoMapa)
    {
        GameObject grupo = CriarGrupo(pai, "06_ArenaChefe");
        Color cor = CorVarianteChefe(variante);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.color = cor;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", cor);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", cor * 1.6f);
        }
        int pilares = 10 + variante * 2;
        float raio = 13f + variante * 1.5f;
        for (int i = 0; i < pilares; i++)
        {
            float ang = i * Mathf.PI * 2f / pilares;
            Vector3 pos = new Vector3(Mathf.Cos(ang) * raio, 0f, Mathf.Sin(ang) * raio * 0.75f);
            pos.y = AlturaSolo(pos);
            float altura = 3.2f + ((i + variante) % 3) * 0.9f;
            GameObject pilar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pilar.name = "PilarArenaChefe_" + i;
            pilar.transform.SetParent(grupo.transform, false);
            pilar.transform.position = pos + Vector3.up * (altura * 0.5f);
            pilar.transform.localScale = new Vector3(0.55f, altura, 0.55f);
            pilar.transform.rotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f);
            Object.Destroy(pilar.GetComponent<Collider>());
            pilar.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }
    }

    // ------------------------------------------------------------- clima do bioma
    // Céu (gradiente + sol), sol, sombra, névoa e luz ambiente de cada mapa.
    // O GameManager só chama isto quando a luz/névoa do mapa está no padrão
    // do Inspector — se o Edlu personalizar um mapa, a configuração dele manda.
    //
    // O céu usa o shader embutido "Skybox/Procedural" num material único,
    // criado uma vez e reutilizado em todas as partidas (só as cores mudam),
    // então não vaza material nem precisa de asset novo. O skybox e o ângulo
    // originais da cena são guardados na primeira chamada para o lobby voltar
    // exatamente como era (RestaurarClimaPadrao).
    private static Material materialCeuBioma;
    private static Material skyboxOriginalCena;
    private static bool skyboxOriginalGuardado;
    private static Quaternion rotacaoSolOriginal;
    private static bool rotacaoSolGuardada;

    public static void AplicarClimaBioma(int indiceMapa)
    {
        int varianteChefe = indiceMapa >= 5 && indiceMapa <= 10 ? indiceMapa - 5 : -1;
        if (varianteChefe >= 0) indiceMapa = BiomaBaseMapaChefe(indiceMapa);
        Color corSol;
        float intensidadeSol;
        float forcaSombra;
        Vector3 anguloSol;          // Euler da luz direcional (altura/direção do sol)
        Color corNeblina;
        float neblinaInicio;
        float neblinaFim;
        Color corCeuTopo;           // gradiente do céu: topo...
        Color corHorizonte;         // ...até o horizonte (casa com a névoa)
        float exposicaoCeu;
        float espessuraAtmosfera;   // maior = horizonte mais lavado/nebuloso
        float tamanhoSolCeu;        // disco do sol no céu
        Color ambienteCeu;          // luz ambiente em três tons (trilight):
        Color ambienteMeio;         //   de cima, do horizonte e rebatida do chão
        Color ambienteChao;

        switch (indiceMapa)
        {
            case 1: // Deserto: sol a pino, quente, horizonte de poeira
                corSol = new Color(1f, 0.88f, 0.70f);
                intensidadeSol = 1.50f;
                forcaSombra = 0.85f;
                anguloSol = new Vector3(42f, -40f, 0f); // luz lateral quente: duna/sulco com sombra
                corNeblina = new Color(0.92f, 0.78f, 0.55f);
                neblinaInicio = 150f;
                neblinaFim = 340f;
                corCeuTopo = new Color(0.46f, 0.66f, 0.95f);
                corHorizonte = new Color(0.96f, 0.82f, 0.60f);
                exposicaoCeu = 1.30f;
                espessuraAtmosfera = 1.35f;
                tamanhoSolCeu = 0.055f;
                ambienteCeu = new Color(0.62f, 0.58f, 0.48f);
                ambienteMeio = new Color(0.55f, 0.46f, 0.34f);
                ambienteChao = new Color(0.45f, 0.34f, 0.22f);
                break;
            case 2: // Lua: céu preto de espaço, sol baixo e duro, sombra marcada
                corSol = new Color(0.88f, 0.93f, 1f);
                intensidadeSol = 1.45f;
                forcaSombra = 1f;
                anguloSol = new Vector3(34f, -58f, 0f);
                corNeblina = new Color(0.10f, 0.12f, 0.18f);
                neblinaInicio = 160f;
                neblinaFim = 320f;
                corCeuTopo = new Color(0.015f, 0.025f, 0.06f);
                corHorizonte = new Color(0.10f, 0.12f, 0.18f);
                exposicaoCeu = 0.55f;
                espessuraAtmosfera = 0.12f;
                tamanhoSolCeu = 0.028f;
                ambienteCeu = new Color(0.16f, 0.20f, 0.30f);
                ambienteMeio = new Color(0.30f, 0.34f, 0.44f);
                ambienteChao = new Color(0.16f, 0.18f, 0.24f);
                break;
            case 3: // Pântano: luz esverdeada difusa, névoa baixa por perto
                corSol = new Color(0.82f, 0.95f, 0.78f);
                intensidadeSol = 1.15f;
                forcaSombra = 0.85f;
                anguloSol = new Vector3(38f, -48f, 0f); // lateral difusa: lama/poca com brilho
                corNeblina = new Color(0.42f, 0.55f, 0.42f);
                neblinaInicio = 70f;
                neblinaFim = 220f;
                corCeuTopo = new Color(0.40f, 0.58f, 0.52f);
                corHorizonte = new Color(0.60f, 0.70f, 0.58f);
                exposicaoCeu = 0.92f;
                espessuraAtmosfera = 1.80f;
                tamanhoSolCeu = 0.070f;
                ambienteCeu = new Color(0.34f, 0.46f, 0.38f);
                ambienteMeio = new Color(0.34f, 0.44f, 0.34f);
                ambienteChao = new Color(0.20f, 0.28f, 0.20f);
                break;
            case 4: // Cratera: sol baixo avermelhado, céu de cinza e brasa
                corSol = new Color(1f, 0.72f, 0.55f);
                intensidadeSol = 1.30f;
                forcaSombra = 0.80f;
                anguloSol = new Vector3(30f, -125f, 0f);
                corNeblina = new Color(0.45f, 0.30f, 0.26f);
                neblinaInicio = 95f;
                neblinaFim = 280f;
                corCeuTopo = new Color(0.34f, 0.20f, 0.19f);
                corHorizonte = new Color(0.72f, 0.42f, 0.30f);
                exposicaoCeu = 1.00f;
                espessuraAtmosfera = 1.55f;
                tamanhoSolCeu = 0.075f;
                ambienteCeu = new Color(0.42f, 0.30f, 0.26f);
                ambienteMeio = new Color(0.40f, 0.28f, 0.24f);
                ambienteChao = new Color(0.24f, 0.16f, 0.14f);
                break;
            default: // 0 Planície: dia claro e limpo
                corSol = new Color(1f, 0.97f, 0.90f);
                intensidadeSol = 1.50f;
                forcaSombra = 0.95f;
                anguloSol = new Vector3(38f, -42f, 0f); // sol lateral (foto referencia)
                corNeblina = new Color(0.72f, 0.84f, 0.95f);
                // Nevoa longe (26/12 19:38): no MAPA TODO a
                // camera passa de 185 m e o veu azul claro
                // lavava o campo inteiro p/ tom de agua.
                neblinaInicio = 300f;
                neblinaFim = 620f;
                corCeuTopo = new Color(0.36f, 0.58f, 0.92f);
                corHorizonte = new Color(0.78f, 0.86f, 0.92f);
                exposicaoCeu = 1.12f;
                espessuraAtmosfera = 0.90f;
                tamanhoSolCeu = 0.045f;
                // Ambiente mais baixo = verde rico e sombra
                // marcada da referencia (foto 1), sem lavar.
                ambienteCeu = new Color(0.32f, 0.42f, 0.34f); // verde-neutro: sombra de arvore/base na grama continua verde, nunca azul de "agua"
                ambienteMeio = new Color(0.30f, 0.38f, 0.28f);
                ambienteChao = new Color(0.16f, 0.24f, 0.13f);
                break;
        }

        if (varianteChefe >= 0)
        {
            Color cor = CorVarianteChefe(varianteChefe);
            corSol = Color.Lerp(corSol, cor, 0.35f);
            corNeblina = Color.Lerp(corNeblina, cor, 0.30f);
            corHorizonte = Color.Lerp(corHorizonte, cor, 0.35f);
            ambienteCeu = Color.Lerp(ambienteCeu, cor, 0.25f);
            neblinaInicio = Mathf.Min(neblinaInicio, 110f);
            neblinaFim = Mathf.Min(neblinaFim, 300f);
        }
        Light sol = Object.FindFirstObjectByType<Light>();
        if (sol != null && sol.type == LightType.Directional)
        {
            if (!rotacaoSolGuardada)
            {
                rotacaoSolOriginal = sol.transform.rotation;
                rotacaoSolGuardada = true;
            }
            sol.color = corSol;
            sol.intensity = intensidadeSol;
            sol.transform.rotation = Quaternion.Euler(anguloSol);
            ConfigurarSombras(sol, forcaSombra);
            // O disco do sol no céu acompanha esta luz.
            RenderSettings.sun = sol;
        }

        AplicarCeuBioma(corCeuTopo, corHorizonte, exposicaoCeu,
                        espessuraAtmosfera, tamanhoSolCeu);

        RenderSettings.fog = true;
        RenderSettings.fogColor = corNeblina;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = neblinaInicio;
        RenderSettings.fogEndDistance = neblinaFim;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = ambienteCeu;
        RenderSettings.ambientEquatorColor = ambienteMeio;
        RenderSettings.ambientGroundColor = ambienteChao;
        RenderSettings.ambientIntensity = 1f;
    }

    // Céu com gradiente (topo -> horizonte) e disco do sol, sem asset novo.
    // Reutiliza sempre o mesmo material; se o shader procedural não existir
    // no build, mantém o skybox atual da cena (o resto do clima entra igual).
    private static void AplicarCeuBioma(Color corTopo, Color corHorizonte,
                                        float exposicao, float atmosfera,
                                        float tamanhoSol)
    {
        if (!skyboxOriginalGuardado)
        {
            skyboxOriginalCena = RenderSettings.skybox;
            skyboxOriginalGuardado = true;
        }

        if (materialCeuBioma == null)
        {
            Shader shaderCeu = Shader.Find("Skybox/Procedural");
            if (shaderCeu == null) return;
            materialCeuBioma = new Material(shaderCeu) { name = "Ceu_Bioma_Orbit" };
        }

        if (materialCeuBioma.HasProperty("_SkyTint"))
            materialCeuBioma.SetColor("_SkyTint", corTopo);
        if (materialCeuBioma.HasProperty("_GroundColor"))
            materialCeuBioma.SetColor("_GroundColor", corHorizonte);
        if (materialCeuBioma.HasProperty("_Exposure"))
            materialCeuBioma.SetFloat("_Exposure", exposicao);
        if (materialCeuBioma.HasProperty("_AtmosphereThickness"))
            materialCeuBioma.SetFloat("_AtmosphereThickness", atmosfera);
        if (materialCeuBioma.HasProperty("_SunSize"))
            materialCeuBioma.SetFloat("_SunSize", tamanhoSol);
        if (materialCeuBioma.HasProperty("_SunSizeConvergence"))
            materialCeuBioma.SetFloat("_SunSizeConvergence", 10f); // v33: disco do sol mais definido, halo contido

        RenderSettings.skybox = materialCeuBioma;
        // Reflexos/ambiente acompanham o céu novo sem custo por frame.
        DynamicGI.UpdateEnvironment();
    }

    // Sombra suave sempre; o que muda com a qualidade gráfica das Opções
    // (OpcoesOrbit.qualidadeGrafica: 0 Baixa, 1 Média, 2 Alta) é a
    // resolução/alcance. No URP o asset do pipeline pode limitar estes
    // valores — aqui fica o pedido certo para cada qualidade.
    private static void ConfigurarSombras(Light sol, float forcaSombra)
    {
        OpcoesOrbit.GarantirCarregado();
        int qualidade = Mathf.Clamp(OpcoesOrbit.qualidadeGrafica, 0, 2);

        sol.shadows = LightShadows.Soft;
        sol.shadowStrength = forcaSombra;
        // Bias nos padroes do Unity (26/12 19:11): 0,03/
        // 0,25 com alcance de 175-230 m era acne em
        // faixas no campo inteiro ("agua no mapa todo").
        sol.shadowBias = 0.05f;
        sol.shadowNormalBias = 0.4f;
        sol.shadowNearPlane = 0.2f;

        switch (qualidade)
        {
            case 0: // Baixa: sombra leve, alcance curto (70 m, 1 cascata)
                sol.shadowCustomResolution = 1024;
                sol.shadowRadius = 2f;
                QualitySettings.shadowResolution = ShadowResolution.Low;
                QualitySettings.shadowDistance = 70f;
                QualitySettings.shadowCascades = 1;
                QualitySettings.shadowNearPlaneOffset = 2f;
                break;
            case 2: // Alta: sombra nítida até longe
                sol.shadowCustomResolution = 4096;
                sol.shadowRadius = 3f;
                QualitySettings.shadowResolution = ShadowResolution.High;
                QualitySettings.shadowDistance = 230f;
                QualitySettings.shadowCascades = 4;
                QualitySettings.shadowNearPlaneOffset = 3f;
                break;
            default: // Média
                sol.shadowCustomResolution = 2048;
                sol.shadowRadius = 2.5f;
                QualitySettings.shadowResolution = ShadowResolution.Medium;
                QualitySettings.shadowDistance = 175f;
                QualitySettings.shadowCascades = 3;
                QualitySettings.shadowNearPlaneOffset = 2.5f;
                break;
        }
    }

    // Volta ao clima neutro (lobby/vitrine, sem névoa da partida), devolvendo
    // o skybox e o ângulo do sol originais da cena.
    public static void RestaurarClimaPadrao()
    {
        RenderSettings.fog = false;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.50f, 0.52f, 0.55f);
        if (skyboxOriginalGuardado)
            RenderSettings.skybox = skyboxOriginalCena;
        DynamicGI.UpdateEnvironment();

        Light sol = Object.FindFirstObjectByType<Light>();
        if (sol != null && sol.type == LightType.Directional)
        {
            sol.color = Color.white;
            sol.intensity = 1.1f;
            sol.shadowStrength = 0.8f;
            sol.shadows = LightShadows.Soft;
            if (rotacaoSolGuardada)
                sol.transform.rotation = rotacaoSolOriginal;
        }
    }

    // Nuvens 3D macias andando com o vento do bioma sobre o mapa.
    // Lua nunca tem nuvem; qualidade Baixa também não (ganho de performance);
    // Alta ganha ~40% mais nuvens. Cada nuvem tem a "barriga" mais escura
    // que o topo para dar volume sem custo de luz/sombra.
    private static Mesh malhaQuadNuvem;
    private static Mesh MalhaQuadNuvem()
    {
        if (malhaQuadNuvem != null) return malhaQuadNuvem;
        malhaQuadNuvem = new Mesh { name = "Quad_Nuvem" };
        malhaQuadNuvem.vertices = new[]
        {
            new Vector3(-0.5f,-0.5f,0f), new Vector3(0.5f,-0.5f,0f),
            new Vector3(0.5f,0.5f,0f), new Vector3(-0.5f,0.5f,0f)
        };
        malhaQuadNuvem.uv = new[]
        {
            new Vector2(0f,0f), new Vector2(1f,0f),
            new Vector2(1f,1f), new Vector2(0f,1f)
        };
        malhaQuadNuvem.triangles = new[] { 0,2,1, 0,3,2 };
        malhaQuadNuvem.RecalculateNormals();
        malhaQuadNuvem.RecalculateBounds();
        return malhaQuadNuvem;
    }

    private static Texture2D texturaNuvemRealista;
    private static readonly Dictionary<Color, Material> materiaisNuvem =
        new Dictionary<Color, Material>();
    private static Material MaterialNuvemRealista(Color cor)
    {
        if (materiaisNuvem.TryGetValue(cor, out Material pronto) && pronto != null)
            return pronto;
        if (texturaNuvemRealista == null)
        {
            const int L = 256, A = 160;
            texturaNuvemRealista = new Texture2D(L, A, TextureFormat.RGBA32, true)
            { name = "Nuvem_Realista", wrapMode = TextureWrapMode.Clamp };
            Color[] px = new Color[L * A];
            for (int y = 0; y < A; y++)
            for (int x = 0; x < L; x++)
            {
                float u = x / (float)(L - 1), v = y / (float)(A - 1);
                float dx = (u - 0.5f) * 2f, dy = (v - 0.5f) * 2f;
                float mascara = Mathf.Clamp01(1f - (dx * dx * 0.92f + dy * dy * 1.55f));
                float ruido = 0f, amp = 0.55f, freq = 3f;
                for (int o = 0; o < 5; o++)
                {
                    ruido += Mathf.PerlinNoise(u * freq + 13.7f + o * 7.1f,
                        v * freq * 0.72f + 4.3f + o * 3.9f) * amp;
                    amp *= 0.55f; freq *= 2.05f;
                }
                float densidade = Mathf.Clamp01((ruido * 1.25f - 0.34f)
                    * Mathf.Pow(mascara, 0.65f) * 1.9f);
                float alfa = Mathf.SmoothStep(0.04f, 0.72f, densidade);
                // v33: volume de verdade -- barriga escura embaixo,
                // topo claro e borda prateada onde a nuvem afina.
                float borda = alfa * (1f - alfa) * 4f;
                float luz = 0.52f + densidade * 0.40f + v * 0.30f
                    + borda * 0.10f;
                px[y * L + x] = new Color(luz, luz * 0.99f, luz * 1.02f, alfa);
            }
            texturaNuvemRealista.SetPixels(px);
            texturaNuvemRealista.Apply(true);
        }
        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
        Material m = new Material(sh) { name = "Material_NuvemRealista", color = cor };
        m.mainTexture = texturaNuvemRealista;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", texturaNuvemRealista);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cor);
        m.renderQueue = 3050;
        materiaisNuvem[cor] = m;
        return m;
    }

    private static void GerarNuvens(Transform pai, int indiceMapa, Vector2 tamanhoMapa, int semente)
    {
        OpcoesOrbit.GarantirCarregado();
        if (OpcoesOrbit.qualidadeGrafica <= 0)
            return; // Baixa: sem nuvens

        int quantidade;
        Color corNuvem;
        float alturaBase;
        Vector2 vento;          // direção do vento (x,z), normalizada abaixo
        float velocidadeVento;  // multiplicador da velocidade de cada nuvem
        switch (indiceMapa)
        {
            case 2: // Lua: sem nuvens (céu limpo do espaço)
                return;
            case 4: // Cratera: poucas nuvens escuras de cinza, vento cruzado
                quantidade = 7;
                corNuvem = new Color(0.32f, 0.28f, 0.28f, 0.34f);
                alturaBase = 34f;
                vento = new Vector2(1f, 0.45f);
                velocidadeVento = 1.15f;
                break;
            case 3: // Pântano: véu alto e ralo, quase parado.
                // NUNCA na altura da câmera: ela voa a ~17-33 m
                // (líder a 5,5 m + deslocamento 18 m x zoom
                // 0,62-1,55) e as esferas antigas a 22-31 m, com
                // até ~26 m de largura e alfa 0,34 empilhado nas
                // 4-6 bolas, viravam o borrão cinza/branco cobrindo
                // a tela (foto 24/12). A atmosfera baixa do bioma
                // continua vindo da névoa do RenderSettings
                // (42-150 m em AplicarClimaBioma), que não tapa a
                // área de jogo; aqui só restam nuvens acima do
                // alcance máximo da câmera, bem transparentes.
                quantidade = 6;
                corNuvem = new Color(0.62f, 0.74f, 0.62f, 0.10f);
                alturaBase = 42f;
                vento = new Vector2(1f, 0.10f);
                velocidadeVento = 0.45f;
                break;
            case 1: // Deserto: nuvens altas e ralas, vento rápido
                quantidade = 8;
                corNuvem = new Color(1f, 0.96f, 0.90f, 0.26f);
                alturaBase = 38f;
                vento = new Vector2(1f, -0.30f);
                velocidadeVento = 1.45f;
                break;
            default: // Planície
                quantidade = 10;
                corNuvem = new Color(1f, 1f, 1f, 0.30f);
                alturaBase = 36f;
                vento = new Vector2(1f, 0.18f);
                velocidadeVento = 1f;
                break;
        }
        if (OpcoesOrbit.qualidadeGrafica >= 2)
            quantidade = Mathf.RoundToInt(quantidade * 1.4f);
        vento = vento.normalized;

        // Nuvem realista do Drive (25/12 21:32, ele: "esses modelo
        // ja esta la"): RainSnowCloudEffect/PF_CloudLayer subiu no
        // Drive as 21h29. E camada de particulas do mapa inteiro
        // (caixa 180x180, particulas 25-55 m, alfa baixo), entao
        // entra UMA por mapa no lugar das nuvens de textura abaixo.
        // Zip OrbitDominion_NuvemLavaDrive.zip extraido dentro de
        // Orbit dominion; sem ele, cai nas camadas procedurais.
        // Planicie SEM a camada do Drive (26/12 14:00, foto
        // dele: campo inteiro azul ondulado = "agua no mapa
        // todo" mesmo sem shader de profundidade): particula
        // de 25-55 m com alfa alto sobre o campo todo le como
        // agua/fog de cima. Planicie volta as nuvens de
        // textura procedurais (altas, alfa baixo).
        if (indiceMapa == 0) return; // Planicie sem nuvem: no MAPA TODO a camera fica acima delas e o veu le como agua sobre o campo
        GameObject prefabNuvem = indiceMapa == 0 ? null
            : Resources.Load<GameObject>(
            "Modelos3D/Decoracoes/AssetsNovosFree/NuvemLava/PF_CloudLayer");
        if (prefabNuvem != null)
        {
            GameObject camadaNuvem = Object.Instantiate(prefabNuvem, pai);
            camadaNuvem.name = "Nuvem_CloudLayer_Drive";
            camadaNuvem.transform.localPosition =
                new Vector3(0f, alturaBase, 0f);
            camadaNuvem.transform.localRotation = Quaternion.identity;
            camadaNuvem.transform.localScale = new Vector3(
                tamanhoMapa.x / 180f, 1f, tamanhoMapa.y / 180f);
            ParticleSystem psNuvem =
                camadaNuvem.GetComponentInChildren<ParticleSystem>(true);
            if (psNuvem != null)
            {
                ParticleSystem.MainModule principal = psNuvem.main;
                float alfaMin = Mathf.Clamp(corNuvem.a * 1.1f, 0.05f, 0.45f);
                float alfaMax = Mathf.Clamp(corNuvem.a * 1.7f, 0.08f, 0.55f);
                principal.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(corNuvem.r * 0.92f, corNuvem.g * 0.94f,
                        corNuvem.b * 0.98f, alfaMin),
                    new Color(corNuvem.r, corNuvem.g, corNuvem.b, alfaMax));
                // Sem prewarm no prefab e vida de 30-60 s: simular
                // 40 s p/ a camada ja nascer cheia no Play.
                psNuvem.Simulate(40f, true, true);
                psNuvem.Play();
            }
            return;
        }

        System.Random rng = new System.Random(semente * 17 + indiceMapa * 313);
        Material materialNuvem = MaterialNuvemRealista(corNuvem);
        // Barriga da nuvem: mesmo tom, mais escuro (volume sem sombra real).
        Color corBarriga = new Color(
            corNuvem.r * 0.78f, corNuvem.g * 0.80f, corNuvem.b * 0.86f,
            corNuvem.a * 0.85f);
        Material materialBarriga = MaterialNuvemRealista(corBarriga);

        for (int i = 0; i < quantidade; i++)
        {
            GameObject nuvem = new GameObject("Nuvem_" + (i + 1));
            nuvem.transform.SetParent(pai, false);
            float x = (float)(rng.NextDouble() * 2.0 - 1.0) * (tamanhoMapa.x * 0.62f);
            float z = (float)(rng.NextDouble() * 2.0 - 1.0) * (tamanhoMapa.y * 0.62f);
            float y = alturaBase + (float)rng.NextDouble() * 9f;
            nuvem.transform.position = new Vector3(x, y, z);
            // Nuvem alinhada com o vento (comprida na direção em que anda).
            nuvem.transform.rotation = Quaternion.Euler(0f,
                -Mathf.Atan2(vento.y, vento.x) * Mathf.Rad2Deg, 0f);

            // Nuvem realista (25/12 21:25): nada de esferas
            // geometricas. Se houver modelo 3D detalhado
            // (Decoracao_NuvemRealista, pacote free), ele entra;
            // senao, camadas de textura macia com ruido fractal
            // (alfa dissolvendo na borda, barriga sombreada),
            // deitadas para a camera de cima do jogo.
            float escalaNuvem = 1.0f + (float)rng.NextDouble() * 1.3f;
            GameObject modeloNuvem = ModeloOrbit.PlugarEmPosicao(
                nuvem.transform, "Modelos3D/Decoracao_NuvemRealista",
                Vector3.zero, (float)rng.NextDouble() * 360f,
                new ModeloOrbit.Opcoes
                {
                    nomeSuporte = "Nuvem_Realista",
                    tamanhoAlvo = 17f * escalaNuvem,
                    usarAltura = false,
                    ancoragem = ModeloOrbit.Ancoragem.Centro,
                    giroYGraus = ModeloOrbit.AjusteGiro.Decoracao
                });
            if (modeloNuvem == null)
            {
                int camadas = 3;
                for (int c = 0; c < camadas; c++)
                {
                    GameObject camada = new GameObject("Camada_Nuvem");
                    camada.transform.SetParent(nuvem.transform, false);
                    camada.transform.localPosition = new Vector3(
                        (float)(rng.NextDouble() - 0.5) * 3.2f * escalaNuvem,
                        c * 0.55f * escalaNuvem,
                        (float)(rng.NextDouble() - 0.5) * 1.8f * escalaNuvem);
                    camada.transform.localRotation = Quaternion.Euler(
                        90f, 0f, (float)rng.NextDouble() * 360f);
                    float larg = (15f + (float)rng.NextDouble() * 8f)
                        * escalaNuvem * (1f - c * 0.16f);
                    camada.transform.localScale = new Vector3(
                        larg, larg * (0.52f + (float)rng.NextDouble() * 0.18f), 1f);
                    MeshFilter mf = camada.AddComponent<MeshFilter>();
                    mf.sharedMesh = MalhaQuadNuvem();
                    MeshRenderer mr = camada.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = c == 0 ? materialBarriga : materialNuvem;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                }
            }

            NuvemOrbit movimento = nuvem.AddComponent<NuvemOrbit>();
            movimento.velocidade = (0.55f + (float)rng.NextDouble() * 0.75f) * velocidadeVento;
            movimento.direcaoVento = vento;
            movimento.limiteX = tamanhoMapa.x * 0.68f + 18f;
            movimento.limiteZ = tamanhoMapa.y * 0.68f + 18f;
            movimento.alturaBase = y;
            movimento.faseBalanco = (float)rng.NextDouble() * 6.28f;
        }
    }

    [ContextMenu("Regenerar mapa")]
    private void RegenerarPeloInspector()
    {
        // Só faz sentido durante o Play (o mapa nasce em tempo de jogo).
        if (!Application.isPlaying) return;
        Gerar(indiceMapa, nomeMapa, tamanhoMapa, alturaMorros, semente,
              quantidadeDecoracoes, larguraEstrada, gerarDecoracoes,
              null, new Vector2(0.9f, 1.4f), Color.white, posicoesCasinhas);
    }

    private static GameObject CriarGrupo(Transform pai, string nome)
    {
        GameObject grupo = new GameObject(nome);
        grupo.transform.SetParent(pai, false);
        return grupo;
    }

    // ------------------------------------------------------------------ rede de estradas
    private static List<Vector2[]> MontarTrechosEstrada(List<Vector3> casinhas, int indiceMapa)
    {
        List<Vector2[]> trechos = new List<Vector2[]>();
        if (casinhas == null || casinhas.Count < 2) return trechos;

        List<Vector2> pontos = new List<Vector2>();
        foreach (Vector3 c in casinhas)
            pontos.Add(new Vector2(c.x, c.z));

        Vector2[] frentes = FrentesDasBases(pontos);
        // Mapa 2 (ponte): rede propria, em curva, terminando na
        // ENTRADA da ponte dos dois lados (foto 25/12: a estrada
        // reta do Prim ia para o morro/parede do canion em vez de
        // virar e chegar na entrada). Nenhum trecho cruza o
        // canion: quem atravessa e a ponte.
        if (indiceMapa == 1)
        {
            List<Vector2[]> redePonte = MontarEstradasPonte(pontos, frentes);
            if (redePonte.Count > 0) return redePonte;
        }
        // Mapa 1 (referencia 25/12 22:01): rede desenhada e
        // simetrica em lacos (avenida central + aneis de cima/
        // baixo + diagonais aos postos), nao a arvore minima do
        // Prim, que ligava cada base so a vizinha e lia baguncado
        // de cima. Sobrevivencia (menos de 7 pontos) cai no Prim.
        if (indiceMapa == 0)
        {
            List<Vector2[]> redePlanicie =
                MontarEstradasPlanicie(pontos);
            if (redePlanicie.Count > 0) return redePlanicie;
        }
        // Prim: conecta tudo com o menor caminho total.
        List<int> ligados = new List<int> { 0 };
        while (ligados.Count < pontos.Count)
        {
            float melhorDist = float.MaxValue;
            int melhorDe = -1, melhorPara = -1;
            foreach (int de in ligados)
            {
                for (int para = 0; para < pontos.Count; para++)
                {
                    if (ligados.Contains(para)) continue;
                    float d = Vector2.Distance(pontos[de], pontos[para]);
                    if (d < melhorDist)
                    {
                        melhorDist = d;
                        melhorDe = de;
                        melhorPara = para;
                    }
                }
            }
            if (melhorPara < 0) break;
            trechos.Add(CurvarTrecho(pontos[melhorDe], pontos[melhorPara], indiceMapa,
                frentes[melhorDe], frentes[melhorPara]));
            ligados.Add(melhorPara);
        }
        return trechos;
    }

    private static Vector2[] CurvaBezier(Vector2 a, Vector2 controle1,
        Vector2 controle2, Vector2 b, int pontos = 20)
    {
        Vector2[] curva = new Vector2[pontos + 1];
        for (int i = 0; i <= pontos; i++)
        {
            float t = i / (float)pontos;
            float u = 1f - t;
            curva[i] = u * u * u * a
                     + 3f * u * u * t * controle1
                     + 3f * u * t * t * controle2
                     + t * t * t * b;
        }
        return curva;
    }


    // Lados do cercado de concreto do Mapa 1. A estrada SO
    // entra pelo portao aberto do lado certo (foto 25/12
    // 22:13: a rede ligava centro a centro e a rua cruzava o
    // muro fora da entrada). Fundos fechados: central fecha
    // atras (lado de fora do mapa) e abre frente + lados;
    // posto neutro fecha os dois lados de tras (voltados para
    // fora) e abre os da frente/lados; posto do centro abre
    // esquerda/direita, por onde a avenida e as diagonais
    // chegam. CriarCompostosPlanicie usa a MESMA regra de
    // lados abertos: todo portao aberto tem estrada e nenhuma
    // estrada cruza lado fechado.
    private const int LadoLeste = 0;
    private const int LadoOeste = 1;
    private const int LadoNorte = 2;
    private const int LadoSul = 3;

    private static Vector2 NormalLado(int lado)
    {
        return lado == LadoLeste ? Vector2.right
            : lado == LadoOeste ? Vector2.left
            : lado == LadoNorte ? Vector2.up
            : Vector2.down;
    }

    // Meias medidas do cercado (mesmas em CriarCompostosPlanicie).
    private static void MeiasMedidasComposto(bool central,
        out float hx, out float hz)
    {
        hx = central ? 12f : 10.5f;
        hz = central ? 10f : 9f;
    }

    private static Vector2 PontoPortaoPlanicie(Vector2 centro,
        bool central, int lado)
    {
        MeiasMedidasComposto(central, out float hx, out float hz);
        Vector2 n = NormalLado(lado);
        return centro + new Vector2(n.x * hx, n.y * hz);
    }

    // Rede de estradas do Mapa 1 igual a referencia, mas cada
    // trecho sai/entra pelo portao designado: avenida pela
    // frente das centrais e pelos lados do posto central,
    // central->posto pelos lados (norte/sul) das centrais
    // entrando pelo lado do posto voltado para ela, posto->
    // centro e anel de cima/baixo pelos lados leste/oeste.
    // Dentro do cercado a rua vai reta do centro ate o portao;
    // fora, a curva sai perpendicular ao muro (controle na
    // direcao da normal) para nao cortar o canto do cercado.
    private static List<Vector2[]> MontarEstradasPlanicie(
        List<Vector2> pontos)
    {
        List<Vector2[]> trechos = new List<Vector2[]>();
        if (pontos.Count < 7) return trechos;
        int centralL = -1, centralR = -1, centro = -1;
        int postoLT = -1, postoLB = -1, postoRT = -1, postoRB = -1;
        for (int i = 0; i < pontos.Count; i++)
        {
            if (centralL < 0 || pontos[i].x < pontos[centralL].x)
                centralL = i;
            if (centralR < 0 || pontos[i].x > pontos[centralR].x)
                centralR = i;
            if (pontos[i].magnitude < 6f) centro = i;
        }
        for (int i = 0; i < pontos.Count; i++)
        {
            if (i == centralL || i == centralR || i == centro)
                continue;
            if (pontos[i].x < 0f && pontos[i].y > 0f) postoLT = i;
            else if (pontos[i].x < 0f) postoLB = i;
            else if (pontos[i].y > 0f) postoRT = i;
            else postoRB = i;
        }
        if (centro < 0 || postoLT < 0 || postoLB < 0 ||
            postoRT < 0 || postoRB < 0)
            return trechos;
        int[] de = { centralL, centralR, centralL, centralL,
            centralR, centralR, postoLT, postoLB, postoRT,
            postoRB, postoLT, postoLB };
        int[] para = { centro, centro, postoLT, postoLB,
            postoRT, postoRB, centro, centro, centro, centro,
            postoRT, postoRB };
        int[] ladoDe = { LadoLeste, LadoOeste, LadoNorte,
            LadoSul, LadoNorte, LadoSul, LadoLeste, LadoLeste,
            LadoOeste, LadoOeste, LadoLeste, LadoLeste };
        int[] ladoPara = { LadoOeste, LadoLeste, LadoSul,
            LadoNorte, LadoSul, LadoNorte, LadoOeste, LadoOeste,
            LadoLeste, LadoLeste, LadoOeste, LadoOeste };
        float[] arco = { 0f, 0f, 3f, -3f, -3f, 3f,
            2f, -2f, -2f, 2f, 5f, -5f };
        for (int k = 0; k < de.Length; k++)
        {
            Vector2 a = pontos[de[k]], b = pontos[para[k]];
            bool centralA = de[k] == centralL || de[k] == centralR;
            bool centralB = para[k] == centralL || para[k] == centralR;
            Vector2 portaoA = PontoPortaoPlanicie(a, centralA,
                ladoDe[k]);
            Vector2 portaoB = PontoPortaoPlanicie(b, centralB,
                ladoPara[k]);
            Vector2 nA = NormalLado(ladoDe[k]);
            Vector2 nB = NormalLado(ladoPara[k]);
            float len = Vector2.Distance(portaoA, portaoB);
            float alcance = Mathf.Clamp(len * 0.30f, 7f, 20f);
            Vector2 dir = (portaoB - portaoA).normalized;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            Vector2[] curva = CurvaBezier(portaoA,
                portaoA + nA * alcance + perp * arco[k],
                portaoB + nB * alcance + perp * arco[k],
                portaoB, 16);
            List<Vector2> caminho = new List<Vector2> { a };
            caminho.AddRange(curva);
            caminho.Add(b);
            trechos.Add(caminho.ToArray());
        }
        return trechos;
    }

    // Rede de estradas do Mapa 2: central -> entrada da ponte em
    // curva (chegando alinhada com a ponte), posto lateral ->
    // entrada em curva pelo lado dele e central -> posto lateral.
    // Sobrevivencia (central no meio + portais): portal -> entrada
    // do lado dele. Devolve vazio se nao reconhecer o layout (ai o
    // Prim generico assume, ainda em curva).
    private static List<Vector2[]> MontarEstradasPonte(
        List<Vector2> pontos, Vector2[] frentes)
    {
        List<Vector2[]> trechos = new List<Vector2[]>();
        Vector2 entradaEsq = new Vector2(-PonteEstradaX, 0f);
        Vector2 entradaDir = new Vector2(PonteEstradaX, 0f);
        int idxCentralEsq = -1, idxCentralDir = -1, idxCentro = -1;
        for (int i = 0; i < pontos.Count; i++)
        {
            if (pontos[i].magnitude < 6f) idxCentro = i;
            if (idxCentralEsq < 0 || pontos[i].x < pontos[idxCentralEsq].x) idxCentralEsq = i;
            if (idxCentralDir < 0 || pontos[i].x > pontos[idxCentralDir].x) idxCentralDir = i;
        }
        if (idxCentralEsq < 0 || idxCentralDir < 0 || idxCentralEsq == idxCentralDir)
            return trechos;
        // Centrais -> entrada da ponte, chegando alinhadas.
        trechos.Add(CurvaBezier(pontos[idxCentralEsq],
            new Vector2(Mathf.Lerp(pontos[idxCentralEsq].x, entradaEsq.x, 0.45f), -10f),
            entradaEsq + new Vector2(-8f, 0f), entradaEsq));
        trechos.Add(CurvaBezier(pontos[idxCentralDir],
            new Vector2(Mathf.Lerp(pontos[idxCentralDir].x, entradaDir.x, 0.45f), 10f),
            entradaDir + new Vector2(8f, 0f), entradaDir));
        // TODAS as bases neutras novas (5: centro + 2 de cada
        // lado) ganham estrada: cada posto lateral liga na
        // entrada da ponte do lado dele E na central do lado
        // dele. Antes so o primeiro posto de cada lado entrava
        // na rede e os postos novos ficavam sem estrada
        // (foto 25/12 21:25).
        for (int i = 0; i < pontos.Count; i++)
        {
            if (i == idxCentralEsq || i == idxCentralDir || i == idxCentro) continue;
            bool esquerda = pontos[i].x < 0f;
            Vector2 entrada = esquerda ? entradaEsq : entradaDir;
            float sinal = esquerda ? -1f : 1f;
            int idxCentral = esquerda ? idxCentralEsq : idxCentralDir;
            trechos.Add(CurvaBezier(pontos[i],
                new Vector2(Mathf.Lerp(pontos[i].x, entrada.x, 0.42f), pontos[i].y),
                new Vector2(entrada.x + sinal * 9f, pontos[i].y * 0.34f),
                entrada));
            trechos.Add(CurvarTrecho(pontos[idxCentral], pontos[i], 0,
                frentes[idxCentral], frentes[i]));
        }
        return trechos;
    }

    // Estrada v13 (22/12): curva humana em S (Bezier cubica), saindo
    // pela FRENTE de cada base e chegando pela frente da outra, com
    // desvio lateral leve como quem contorna uma pedra no caminho.
    // Antes era quadratica de um controle so e trechos curtos saiam
    // retos de centro a centro. Mapa 2 tem rede propria em curva
    // (MontarEstradasPonte); aqui so trecho curto sai reto.
    private static Vector2[] CurvarTrecho(Vector2 a, Vector2 b, int indiceMapa,
        Vector2 frenteA, Vector2 frenteB)
    {
        float comprimento = Vector2.Distance(a, b);
        if (comprimento < 8f)
            return new[] { a, b };
        Vector2 direcao = (b - a) / comprimento;
        Vector2 perpendicular = new Vector2(-direcao.y, direcao.x);
        float sorteio = Hash(Mathf.RoundToInt(a.x * 3f + b.x),
                             Mathf.RoundToInt(a.y * 3f + b.y), 777001);
        float sinal = sorteio < 0.5f ? -1f : 1f;
        // Tangente de saida/chegada: frente da base manda, mas sem
        // virar de costas para o destino (evita loop quando o posto
        // olha para o centro e a estrada vai para o lado oposto).
        Vector2 tangenteA = frenteA * 1.5f + direcao;
        tangenteA = tangenteA.sqrMagnitude > 0.01f
            ? tangenteA.normalized : direcao;
        Vector2 tangenteB = frenteB * 1.5f - direcao;
        tangenteB = tangenteB.sqrMagnitude > 0.01f
            ? tangenteB.normalized : -direcao;
        float alcance = Mathf.Clamp(comprimento * 0.30f, 6f, 22f);
        float desvio = Mathf.Clamp(comprimento * 0.11f, 3.5f, 10f) * sinal;
        Vector2 controle1 = a + tangenteA * alcance
                          + perpendicular * desvio;
        Vector2 controle2 = b + tangenteB * alcance
                          - perpendicular * desvio * 0.8f;
        int pontos = 18;
        Vector2[] curva = new Vector2[pontos + 1];
        for (int i = 0; i <= pontos; i++)
        {
            float t = i / (float)pontos;
            float u = 1f - t;
            curva[i] = u * u * u * a
                     + 3f * u * u * t * controle1
                     + 3f * u * t * t * controle2
                     + t * t * t * b;
        }
        return curva;
    }

    // Frente inferida de cada base (mesma regra do GameManager):
    // centrais (par mais distante) olham uma para a outra; postos
    // olham para o centro do mapa; posto no centro olha p/ a
    // central mais perto.
    private static Vector2[] FrentesDasBases(List<Vector2> pontos)
    {
        Vector2[] frentes = new Vector2[pontos.Count];
        int centralA = 0, centralB = pontos.Count - 1;
        float maior = -1f;
        for (int i = 0; i < pontos.Count; i++)
        for (int j = i + 1; j < pontos.Count; j++)
        {
            float d = Vector2.Distance(pontos[i], pontos[j]);
            if (d > maior) { maior = d; centralA = i; centralB = j; }
        }
        for (int i = 0; i < pontos.Count; i++)
        {
            Vector2 alvo;
            if (i == centralA) alvo = pontos[centralB];
            else if (i == centralB) alvo = pontos[centralA];
            else if (pontos[i].magnitude < 6f)
                alvo = Vector2.Distance(pontos[i], pontos[centralA])
                     < Vector2.Distance(pontos[i], pontos[centralB])
                     ? pontos[centralA] : pontos[centralB];
            else alvo = Vector2.zero;
            Vector2 f = alvo - pontos[i];
            frentes[i] = f.sqrMagnitude > 0.01f ? f.normalized : Vector2.right;
        }
        return frentes;
    }

    // Chamada por pixel na textura do chão (milhões de vezes na entrada
    // da partida): compara distância ao quadrado e só tira a raiz uma
    // vez no fim. Resultado idêntico ao de antes.
    private static float DistanciaAteEstrada(Vector2 ponto, List<Vector2[]> trechos, out float alturaEstradaAlvo, float[,] alturasBrutas)
    {
        float menor2 = float.MaxValue;
        alturaEstradaAlvo = 0f;
        foreach (Vector2[] trecho in trechos)
        for (int seg = 0; seg + 1 < trecho.Length; seg++)
        {
            Vector2 a = trecho[seg], b = trecho[seg + 1];
            float abx = b.x - a.x;
            float aby = b.y - a.y;
            float comprimento2 = abx * abx + aby * aby;
            float t = comprimento2 > 0.001f
                ? Mathf.Clamp01(((ponto.x - a.x) * abx + (ponto.y - a.y) * aby) / comprimento2)
                : 0f;
            float projX = a.x + abx * t;
            float projY = a.y + aby * t;
            float dx = ponto.x - projX;
            float dy = ponto.y - projY;
            float d2 = dx * dx + dy * dy;
            if (d2 < menor2)
            {
                menor2 = d2;
                if (alturasBrutas != null)
                    alturaEstradaAlvo = AmostrarGrade(alturasBrutas,
                        new Vector2(projX, projY));
            }
        }
        return Mathf.Sqrt(menor2);
    }

    private static float AmostrarGrade(float[,] grade, Vector2 pontoMundo)
    {
        int largura = grade.GetLength(0);
        int comprimento = grade.GetLength(1);
        float gx = (pontoMundo.x - gradeOrigem.x) / gradePasso.x;
        float gz = (pontoMundo.y - gradeOrigem.y) / gradePasso.y;
        int x = Mathf.Clamp(Mathf.RoundToInt(gx), 0, largura - 1);
        int z = Mathf.Clamp(Mathf.RoundToInt(gz), 0, comprimento - 1);
        return grade[x, z];
    }

    // ------------------------------------------------------------------ relevo
    // Progresso desta etapa (0..1): alturas brutas 0–0,15, aplainar
    // 0,15–0,30, malha 0,30–0,35 e textura do chão 0,35–1 (a pintura
    // por pixel é de longe a parte mais pesada da entrada na partida).
    private static IEnumerator GerarRelevoRotina(
        Transform pai, int indiceMapa, Vector2 tamanhoMapa, float alturaMorros, int semente,
        float larguraEstrada, Color corTonalidade, List<Vector3> casinhas, List<Vector2[]> trechos,
        System.Action<float, string> aoProgredir)
    {
        float inicioTrecho = Time.realtimeSinceStartup;
        float margem = 26f;
        float larguraTotal = tamanhoMapa.x + margem * 2f;
        float comprimentoTotal = tamanhoMapa.y + margem * 2f;

        gradeLargura = 129;
        gradeComprimento = 97;
        gradeOrigem = new Vector2(-larguraTotal * 0.5f, -comprimentoTotal * 0.5f);
        gradePasso = new Vector2(larguraTotal / (gradeLargura - 1), comprimentoTotal / (gradeComprimento - 1));

        float[,] alturas = new float[gradeLargura, gradeComprimento];

        // Altura bruta: ruído em camadas (morros) + borda elevada ao redor do mapa.
        for (int z = 0; z < gradeComprimento; z++)
        {
            for (int x = 0; x < gradeLargura; x++)
            {
                float mundoX = gradeOrigem.x + x * gradePasso.x;
                float mundoZ = gradeOrigem.y + z * gradePasso.y;

                float ruido = RuidoFbm(mundoX * 0.016f, mundoZ * 0.016f, semente, 4);
                float altura = Mathf.Pow(ruido, 1.35f) * alturaMorros;

                // Penhasco de borda (referências AirMech 20/12): o mapa é
                // um platô; fora da área jogável o chão cai em barranco
                // de rocha (a pintura por inclinação pinta a parede) e
                // longe embaixo volta um relevo baixo na névoa.
                float foraX = Mathf.Max(0f, Mathf.Abs(mundoX) - tamanhoMapa.x * 0.5f) / margem;
                float foraZ = Mathf.Max(0f, Mathf.Abs(mundoZ) - tamanhoMapa.y * 0.5f) / margem;
                float fora = Mathf.Max(foraX, foraZ);
                if (fora > 0f)
                {
                    float queda = Mathf.SmoothStep(0.03f, 0.34f, fora);
                    float fundo = -7.5f + ruido * 2.5f +
                        Mathf.SmoothStep(0.62f, 1f, fora) * 4.5f;
                    altura = Mathf.Lerp(altura, fundo, queda);
                }

                alturas[x, z] = altura;
            }

            if ((z & 15) == 0 && TrechoEstourou(inicioTrecho))
            {
                aoProgredir?.Invoke(0.15f * z / gradeComprimento,
                    "Esculpindo os morros...");
                yield return null;
                inicioTrecho = Time.realtimeSinceStartup;
            }
        }
        aoProgredir?.Invoke(0.15f, "Aplainando perto dos postos avançados...");

        // Aplaina perto das casinhas e ao longo das estradas (para dar para lutar/dominar).
        float[,] alturasBrutas = (float[,])alturas.Clone();
        for (int z = 0; z < gradeComprimento; z++)
        {
            for (int x = 0; x < gradeLargura; x++)
            {
                float mundoX = gradeOrigem.x + x * gradePasso.x;
                float mundoZ = gradeOrigem.y + z * gradePasso.y;
                Vector2 ponto = new Vector2(mundoX, mundoZ);
                float altura = alturas[x, z];

                // Estrada: puxa o relevo para a altura do traçado.
                if (trechos.Count > 0)
                {
                    float distEstrada = DistanciaAteEstrada(ponto, trechos, out float alturaEstrada, alturasBrutas);
                    float faixa = larguraEstrada * 0.5f + 6f;
                    if (distEstrada < faixa)
                    {
                        float peso = 1f - Mathf.SmoothStep(larguraEstrada * 0.5f, faixa, distEstrada);
                        altura = Mathf.Lerp(altura, alturaEstrada * 0.55f, peso * 0.92f);
                    }
                }

                // Casinhas: platô plano ao redor de cada base.
                foreach (Vector3 casinha in casinhas)
                {
                    float dist = Vector2.Distance(ponto, new Vector2(casinha.x, casinha.z));
                    if (dist < 19f)
                    {
                        // Base da cratera: plato mais alto e curto.
                        // O plato comum (0,45 da altura bruta ate
                        // 19 m) rebaixava a base contra o morro em
                        // volta e a foto mostrava uma parede gigante
                        // ao redor -- era isso, nao o perfil raso.
                        bool ehCratera = false;
                        foreach (BaseCratera cratera in craterasBases)
                            if (Vector2.Distance(
                                    new Vector2(casinha.x, casinha.z),
                                    cratera.centro) < 0.5f)
                                ehCratera = true;
                        float alturaPlato = AmostrarGrade(alturasBrutas, new Vector2(casinha.x, casinha.z))
                            * (ehCratera ? 0.85f : 0.45f);
                        float peso = ehCratera
                            ? 1f - Mathf.SmoothStep(5.5f, 12f, dist)
                            : 1f - Mathf.SmoothStep(8.5f, 19f, dist);
                        altura = Mathf.Lerp(altura, alturaPlato, peso);
                    }
                }

                altura = AplicarRelevoEspecial(indiceMapa, ponto, altura, trechos, larguraEstrada, tamanhoMapa);
                alturas[x, z] = altura;
            }

            if ((z & 15) == 0 && TrechoEstourou(inicioTrecho))
            {
                aoProgredir?.Invoke(
                    0.15f + 0.15f * z / gradeComprimento,
                    "Aplainando perto dos postos avançados...");
                yield return null;
                inicioTrecho = Time.realtimeSinceStartup;
            }
        }

        // Reaplana ao redor de cada base DEPOIS do relevo especial
        // (foto 25/12: base na beira da cratera do Mapa 5 com uma
        // parte em cima e outra voando). O plato de cima e aplicado
        // antes da cratera/canion, entao o perfil especial desfazia
        // o aplainamento na parede: a base assenta pela altura do
        // centro e a pegada inteira precisa estar nessa altura.
        // Fundo plano ate 6,5 m, fundindo ate 11 m. Na base da
        // cratera o plano e menor (4,0 m, fundindo ate 4,7 m)
        // para nao apagar a borda em 5,2 m. Posto do
        // meio da ponte fora: embaixo dele e o canion vazio.
        {
            float[,] antesReplano = (float[,])alturas.Clone();
            foreach (Vector3 casinha in casinhas)
            {
                if (indiceMapa == 1 &&
                    Mathf.Abs(casinha.x) < 6f && Mathf.Abs(casinha.z) < 6f)
                    continue;
                Vector2 centroBase = new Vector2(casinha.x, casinha.z);
                float alturaCentro = AmostrarGrade(antesReplano, centroBase);
                bool ehBaseCratera = false;
                foreach (BaseCratera cratera in craterasBases)
                    if (Vector2.Distance(centroBase, cratera.centro) < 0.5f)
                        ehBaseCratera = true;
                // Plato maior (foto 25/12 item 6: base do Mapa 5
                // com metade voando na parede da cratera): plano
                // ate 8,5 m cobre a pegada inteira da base e os
                // guardas dos cantos, fundindo ate 13 m.
                float raioPlano = ehBaseCratera ? 4.0f : 8.5f;
                float raioFusao = ehBaseCratera ? 4.7f : 13f;
                int raioPx = Mathf.CeilToInt(13f / gradePasso.x) + 1;
                int cx = Mathf.RoundToInt(
                    (casinha.x - gradeOrigem.x) / gradePasso.x);
                int cz = Mathf.RoundToInt(
                    (casinha.z - gradeOrigem.y) / gradePasso.y);
                for (int z = Mathf.Max(0, cz - raioPx);
                     z <= Mathf.Min(gradeComprimento - 1, cz + raioPx); z++)
                for (int x = Mathf.Max(0, cx - raioPx);
                     x <= Mathf.Min(gradeLargura - 1, cx + raioPx); x++)
                {
                    Vector2 ponto = new Vector2(
                        gradeOrigem.x + x * gradePasso.x,
                        gradeOrigem.y + z * gradePasso.y);
                    float dist = Vector2.Distance(ponto, centroBase);
                    if (dist > raioFusao) continue;
                    float peso = 1f - Mathf.SmoothStep(
                        raioPlano, raioFusao, dist);
                    alturas[x, z] = Mathf.Lerp(
                        antesReplano[x, z], alturaCentro, peso);
                }
            }
        }

        gradeAlturas = alturas;
        aoProgredir?.Invoke(0.30f, "Montando o terreno...");

        // Malha do terreno
        Vector3[] vertices = new Vector3[gradeLargura * gradeComprimento];
        Vector2[] uvs = new Vector2[vertices.Length];
        for (int z = 0; z < gradeComprimento; z++)
        {
            for (int x = 0; x < gradeLargura; x++)
            {
                int i = z * gradeLargura + x;
                float mundoX = gradeOrigem.x + x * gradePasso.x;
                float mundoZ = gradeOrigem.y + z * gradePasso.y;
                vertices[i] = new Vector3(mundoX, alturas[x, z], mundoZ);
                uvs[i] = new Vector2(x / (float)(gradeLargura - 1), z / (float)(gradeComprimento - 1));
            }
        }

        int[] triangulos = new int[(gradeLargura - 1) * (gradeComprimento - 1) * 6];
        int t = 0;
        for (int z = 0; z < gradeComprimento - 1; z++)
        {
            for (int x = 0; x < gradeLargura - 1; x++)
            {
                int i = z * gradeLargura + x;
                triangulos[t++] = i;
                triangulos[t++] = i + gradeLargura;
                triangulos[t++] = i + 1;
                triangulos[t++] = i + 1;
                triangulos[t++] = i + gradeLargura;
                triangulos[t++] = i + gradeLargura + 1;
            }
        }

        Mesh malha = new Mesh { name = "Relevo_Morros" };
        malha.vertices = vertices;
        // Cor de vertice branca explicita: nenhum vertice
        // tinge o campo (rastreio 26/12 19:38).
        Color[] coresVertices = new Color[vertices.Length];
        for (int i = 0; i < coresVertices.Length; i++)
            coresVertices[i] = Color.white;
        malha.colors = coresVertices;
        malha.uv = uvs;
        malha.triangles = triangulos;
        malha.RecalculateNormals();
        // Tangentes: sem elas o normal map do chao usa TBN
        // degenerado e a luz vira estria azulada no campo
        // inteiro (foto 26/12 14:24 "agua ocupando mapa todo").
        malha.RecalculateTangents();
        malha.RecalculateBounds();

        GameObject objetoTerreno = new GameObject("Terreno_Morros");
        objetoTerreno.transform.SetParent(pai, false);
        MeshFilter filtro = objetoTerreno.AddComponent<MeshFilter>();
        filtro.sharedMesh = malha;
        MeshRenderer renderizador = objetoTerreno.AddComponent<MeshRenderer>();
        // Terreno NUNCA projeta sombra (26/12 19:11, foto
        // "mapa embaixo de agua ainda"): com alcance de
        // sombra de 175-230 m e bias baixo, o terreno
        // projetando nele mesmo gerava acne em faixas
        // onduladas no campo inteiro -- faixa em sombra so
        // recebe o ambiente azulado do ceu e o campo lia
        // como alagado, com as ruas lavadas em cinza. Os
        // lotes v18-v21 mexeram em shader/normal/reflexo e
        // nao tocaram na sombra, por isso nao mudava nada.
        // Morro nao precisa projetar (o relevo ja vem da
        // normal da malha + AO assado na pintura); arvore,
        // base e tropa continuam projetando NO terreno.
        renderizador.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        renderizador.receiveShadows = true;
        objetoTerreno.AddComponent<MeshCollider>().sharedMesh = malha;

        // Textura do chão em faixas de linhas (sub-rotina achatada);
        // o material só entra no renderizador quando fica pronto —
        // durante o carregamento ninguém vê o terreno sem textura.
        aoProgredir?.Invoke(0.35f, "Pintando o chão do bioma...");
        Material materialTerreno = null;
        IEnumerator rotinaMaterial = CriarMaterialTerrenoRotina(
            indiceMapa, tamanhoMapa, larguraEstrada,
            corTonalidade, trechos, semente, casinhas,
            FaixaProgresso(aoProgredir, 0.35f, 1f),
            material => materialTerreno = material);
        while (rotinaMaterial.MoveNext())
            yield return rotinaMaterial.Current;
        renderizador.sharedMaterial = materialTerreno;
    }

    // Textura pintada por código, segunda passada de realismo (referência do
    // Edlu: grama fotográfica, terra batida, crateras com sombra, pedras).
    // Resolução conforme a qualidade gráfica: Alta 2048x1536, Média
    // 1536x1152, Baixa 1024x768. Os ruídos grandes são pré-calculados em
    // campos de meia resolução (grades por oitava, amostragem bilinear) para
    // a geração não travar a entrada na partida; o detalhe fino (folhagem,
    // grão, pedrinhas) é hash por pixel/célula, barato. O asfalto com faixas
    // vai na fita da estrada (GerarEstradasRotina), para ficar nítido de perto.
    // Rotina fatiada (tela de carregamento): o cálculo de cores roda em
    // faixas de linhas com yield entre elas; SetPixels/Apply continuam
    // num passo só, na main thread, no fim. Progresso desta etapa:
    // preparo/textura externa 0–0,05, campos de ruído 0,05–0,30,
    // alturas por pixel 0,30–0,38, pintura 0,38–0,92, carimbos
    // 0,92–0,96 e envio da textura 0,96–1.
    private static IEnumerator CriarMaterialTerrenoRotina(
        int indiceMapa, Vector2 tamanhoMapa, float larguraEstrada,
        Color corTonalidade, List<Vector2[]> trechos, int semente, List<Vector3> casinhas,
        System.Action<float, string> aoProgredir,
        System.Action<Material> aoConcluir)
    {
        float inicioTrecho = Time.realtimeSinceStartup;
        int qualidade = Mathf.Clamp(OpcoesOrbit.qualidadeGrafica, 0, 2);
        int texLargura = qualidade >= 2 ? 2560
            : qualidade >= 1 ? 2048 : 1280;
        int texAltura = qualidade >= 2 ? 1920
            : qualidade >= 1 ? 1536 : 960;
        Texture2D textura = new Texture2D(texLargura, texAltura, TextureFormat.RGB24, true);
        textura.name = "Textura_Terreno_Mapa" + (indiceMapa + 1);
        textura.wrapMode = TextureWrapMode.Clamp;
        textura.anisoLevel = 16;

        PaletaBioma(indiceMapa, out Color corBaixa, out Color corMedia, out Color corAlta, out Color corEstrada, out Color corRocha);
        CoresDetalheBioma(indiceMapa, out Color corTerra, out Color corTerraEscura,
                          out Color corCratera, out Color corBordaCratera, out Color corTufo, out int qtdCrateras);
        // Tons extras da rampa fotográfica do bioma (sombra profunda, ponta
        // clara/amarelada e aglomerado escuro de folhagem).
        Color corSombraProfunda = corBaixa * 0.62f;
        Color corPontaClara = Color.Lerp(corAlta, new Color(0.72f, 0.74f, 0.42f), indiceMapa == 0 || indiceMapa == 3 ? 0.55f : 0.25f);
        Color corAglomerado = corBaixa * 0.72f;
        Color corSeco = Color.Lerp(corAlta, corTerra, 0.45f);

        float larguraTotal = tamanhoMapa.x + 52f;
        float comprimentoTotal = tamanhoMapa.y + 52f;
        float meiaLargura = larguraEstrada * 0.5f;

        // Textura de verdade (opcional): se existir
        // Resources/Modelos3D/Texturas/Chao_<Bioma>.jpg, ela entra repetida
        // a cada 12 m como detalhe fotográfico do chão, misturada com a
        // pintura por código (terra, crateras, acostamento e rocha continuam
        // por cima). Sem o arquivo, fica só a genérica por código.
        // Organizacao nova: Texturas/Chao/ primeiro, raiz antiga de
        // Texturas/ como reserva (nada quebra antes de mover).
        // v26 (26/12 20:22, foto com log v25 presente e o
        // campo AINDA teal ondulado + estrada bege): a foto
        // externa Chao_Planicie entrava DENTRO da pintura
        // assada com peso 0,94 onde a pintura por codigo
        // nao mandava -- ou seja, quem pintava o campo era
        // a foto, nao a grama procedural. Foto do chao
        // REMOVIDA no Mapa 1: nem carrega, campo e so a
        // grama procedural verde da paleta. Outros biomas
        // mantem a foto deles.
        Color[] pixelsExternos = null;
        int externaLargura = 0, externaAltura = 0;
        if (indiceMapa != 0)
        {
            pixelsExternos = CarregarPixelsTexturaExterna(
                "Modelos3D/Texturas/Chao/Chao_" + NomeBiomaTextura(indiceMapa),
                out externaLargura, out externaAltura);
            if (pixelsExternos == null)
                pixelsExternos = CarregarPixelsTexturaExterna(
                    "Modelos3D/Texturas/Chao_" + NomeBiomaTextura(indiceMapa),
                    out externaLargura, out externaAltura);
        }

        // Crateras/buracos sorteados longe de estrada e das casinhas.
        List<Vector3> crateras = new List<Vector3>(); // x, z, raio
        for (int i = 0; i < qtdCrateras * 6 && crateras.Count < qtdCrateras; i++)
        {
            float cx = (Hash(i, 17, semente + 555) - 0.5f) * (tamanhoMapa.x + 24f);
            float cz = (Hash(23, i, semente + 777) - 0.5f) * (tamanhoMapa.y + 24f);
            float sorteioRaio = Hash(i, 41, semente + 999);
            float raio = indiceMapa == 2 ? 1.2f + Mathf.Pow(sorteioRaio, 1.6f) * 6.5f   // Lua: muitas pequenas, poucas grandes
                       : indiceMapa == 3 ? 3.5f + sorteioRaio * 4.5f                    // Pântano: poças largas
                       : 2.4f + sorteioRaio * 3.2f;
            Vector2 centro = new Vector2(cx, cz);
            if (trechos.Count > 0 && DistanciaAteEstrada(centro, trechos, out _, null) < meiaLargura + raio + 3.5f) continue;
            bool pertoCasinha = false;
            foreach (Vector3 casinha in casinhas)
                if (Vector2.Distance(centro, new Vector2(casinha.x, casinha.z)) < 15f + raio) { pertoCasinha = true; break; }
            if (!pertoCasinha) crateras.Add(new Vector3(cx, cz, raio));
        }

        aoProgredir?.Invoke(0.05f, "Misturando as cores do bioma...");
        yield return null;
        inicioTrecho = Time.realtimeSinceStartup;

        // Campos de ruído pré-calculados em meia resolução, um por vez
        // e fatiados por linhas (mesmos parâmetros e sementes de
        // sempre, na mesma ordem: macro, meso, micro, seco, sombra,
        // warp e estrias — o último é ruído esticado num eixo, para
        // as marcas arrastadas/trilhas da terra).
        int campoLargura = texLargura / 2;
        int campoAltura = texAltura / 2;
        float[] escalasXCampo = { 0.018f, 0.07f, 0.35f, 0.025f, 0.05f, 0.03f, 0.10f };
        float[] escalasZCampo = { 0.018f, 0.07f, 0.35f, 0.025f, 0.05f, 0.03f, 0.85f };
        int[] sementesCampo = { 913, 77, 31, 1777, 1444, 1321, 1888 };
        int[] oitavasCampo = { 4, 4, 3, 3, 3, 3, 2 };
        float[][] campos = new float[7][];
        for (int c = 0; c < campos.Length; c++)
        {
            int indiceCampo = c;
            IEnumerator rotinaCampo = GerarCampoRuidoRotina(
                escalasXCampo[c], escalasZCampo[c], semente + sementesCampo[c],
                oitavasCampo[c], campoLargura, campoAltura,
                larguraTotal, comprimentoTotal,
                FaixaProgresso(aoProgredir,
                    0.05f + 0.25f * c / campos.Length,
                    0.05f + 0.25f * (c + 1) / campos.Length),
                campo => campos[indiceCampo] = campo);
            while (rotinaCampo.MoveNext())
                yield return rotinaCampo.Current;
        }
        float[] campoMacro = campos[0];
        float[] campoMeso = campos[1];
        float[] campoMicro = campos[2];
        float[] campoSeco = campos[3];
        float[] campoSombra = campos[4];
        float[] campoWarp = campos[5];
        float[] campoEstrias = campos[6];

        // Alturas primeiro (uma amostragem por pixel; inclinação sai dos vizinhos).
        aoProgredir?.Invoke(0.30f, "Medindo a altura do chão...");
        inicioTrecho = Time.realtimeSinceStartup;
        float[] alturasPx = new float[texLargura * texAltura];
        for (int py = 0; py < texAltura; py++)
        {
            float mundoZ = -comprimentoTotal * 0.5f + (py / (float)(texAltura - 1)) * comprimentoTotal;
            for (int px = 0; px < texLargura; px++)
            {
                float mundoX = -larguraTotal * 0.5f + (px / (float)(texLargura - 1)) * larguraTotal;
                alturasPx[py * texLargura + px] = AlturaSolo(new Vector3(mundoX, 0f, mundoZ));
            }

            if ((py & 31) == 0 && TrechoEstourou(inicioTrecho))
            {
                aoProgredir?.Invoke(0.30f + 0.08f * py / texAltura,
                    "Medindo a altura do chão...");
                yield return null;
                inicioTrecho = Time.realtimeSinceStartup;
            }
        }
        float passoPx = larguraTotal / texLargura;
        int celulaFolhagem = Mathf.Max(2, texLargura / 640);

        // Tonalidade do mapa como matiz suave (não esmaga a textura): usa a
        // direção da cor, misturada com branco, em vez de multiplicar direto.
        float maiorCanal = Mathf.Max(corTonalidade.r, Mathf.Max(corTonalidade.g, corTonalidade.b));
        Color matiz = maiorCanal > 0.01f
            ? Color.Lerp(Color.white, new Color(corTonalidade.r / maiorCanal, corTonalidade.g / maiorCanal, corTonalidade.b / maiorCanal), 0.38f)
            : Color.white;

        // Pintura pixel a pixel em faixas de linhas: a cada trecho de
        // ~12 ms devolve o quadro para a tela de carregamento. É o
        // mesmo cálculo de sempre, na mesma ordem — só fatiado.
        // v34 carregamento: distancia ate a estrada pre-calculada
        // em meia resolucao (mesma grade dos campos de ruido) e
        // amostrada bilinear na pintura. Antes era
        // DistanciaAteEstrada por pixel (3,1 milhoes x ~200
        // segmentos) -- o maior custo da pintura do chao.
        float[] campoDistEstrada = null;
        if (trechos.Count > 0)
        {
            campoDistEstrada = new float[campoLargura * campoAltura];
            for (int cy = 0; cy < campoAltura; cy++)
            {
                float cz = -comprimentoTotal * 0.5f
                    + (cy / (float)(campoAltura - 1)) * comprimentoTotal;
                for (int cx = 0; cx < campoLargura; cx++)
                {
                    float cxm = -larguraTotal * 0.5f
                        + (cx / (float)(campoLargura - 1)) * larguraTotal;
                    campoDistEstrada[cy * campoLargura + cx] =
                        DistanciaAteEstrada(new Vector2(cxm, cz),
                            trechos, out _, null);
                }
                if ((cy & 15) == 0 && TrechoEstourou(inicioTrecho))
                {
                    yield return null;
                    inicioTrecho = Time.realtimeSinceStartup;
                }
            }
        }
        aoProgredir?.Invoke(0.38f, "Pintando o chão do bioma...");
        inicioTrecho = Time.realtimeSinceStartup;
        Color[] pixels = new Color[texLargura * texAltura];
        // Altura fina p/ normal map PBR gerado (grama/terra/sulco de pneu):
        // a luz lateral passa a desenhar relevo no chao, sem textura externa.
        float[] relevoDetalhe = new float[texLargura * texAltura];
        // v6: onde a pintura por codigo manda (terra/cratera/rocha/
        // acostamento), guardado por pixel p/ codificar a pintura
        // macro no detail map (ver material abaixo).
        float[] pesosCodigo = new float[texLargura * texAltura];
        for (int py = 0; py < texAltura; py++)
        {
            float mundoZ = -comprimentoTotal * 0.5f + (py / (float)(texAltura - 1)) * comprimentoTotal;
            float vCampo = py / (float)(texAltura - 1) * (campoAltura - 1);
            for (int px = 0; px < texLargura; px++)
            {
                float mundoX = -larguraTotal * 0.5f + (px / (float)(texLargura - 1)) * larguraTotal;
                Vector2 ponto = new Vector2(mundoX, mundoZ);
                float altura = alturasPx[py * texLargura + px];
                float uCampo = px / (float)(texLargura - 1) * (campoLargura - 1);

                // Os 7 campos têm o mesmo tamanho e a mesma coordenada:
                // índices e pesos da interpolação são calculados uma vez
                // só por pixel (antes eram 7x, com Floor/Clamp repetidos).
                int campoX0 = Mathf.Clamp(Mathf.FloorToInt(uCampo), 0, campoLargura - 2);
                int campoY0 = Mathf.Clamp(Mathf.FloorToInt(vCampo), 0, campoAltura - 2);
                float campoFx = Mathf.Clamp01(uCampo - campoX0);
                float campoFy = Mathf.Clamp01(vCampo - campoY0);
                float campoSx = campoFx * campoFx * (3f - 2f * campoFx);
                float campoSy = campoFy * campoFy * (3f - 2f * campoFy);
                float macro = AmostrarCampoPre(campoMacro, campoLargura, campoX0, campoY0, campoSx, campoSy);
                float meso = AmostrarCampoPre(campoMeso, campoLargura, campoX0, campoY0, campoSx, campoSy);
                float micro = AmostrarCampoPre(campoMicro, campoLargura, campoX0, campoY0, campoSx, campoSy);
                float seco = AmostrarCampoPre(campoSeco, campoLargura, campoX0, campoY0, campoSx, campoSy);
                float sombraMancha = AmostrarCampoPre(campoSombra, campoLargura, campoX0, campoY0, campoSx, campoSy);
                float warp = AmostrarCampoPre(campoWarp, campoLargura, campoX0, campoY0, campoSx, campoSy);
                float estrias = AmostrarCampoPre(campoEstrias, campoLargura, campoX0, campoY0, campoSx, campoSy);
                float grao = Hash(px, py, semente + 4242);
                float pesoCodigo = 0f; // onde a pintura por código manda (terra/cratera/etc.)

                // Base do bioma: rampa fotográfica por ruído + altura.
                float tRampa = Mathf.Clamp01(macro * 0.62f + meso * 0.42f + Mathf.Clamp01(altura / 6f) * 0.18f - 0.10f);
                Color cor = Color.Lerp(corSombraProfunda, corBaixa, Mathf.SmoothStep(0.05f, 0.42f, tRampa));
                cor = Color.Lerp(cor, corMedia, Mathf.SmoothStep(0.38f, 0.72f, tRampa));
                cor = Color.Lerp(cor, corAlta, Mathf.SmoothStep(0.68f, 0.95f, tRampa));
                // Manchas secas/amareladas e sombras suaves de mato.
                cor = Color.Lerp(cor, corSeco, Mathf.SmoothStep(0.62f, 0.86f, seco) * 0.45f);
                cor *= 1f - 0.30f * Mathf.SmoothStep(0.52f, 0.86f, sombraMancha);
                // Variacao grande de valor (mancha de nuvem/vale):
                // sem ela o chao vira tapete de um tom so de longe
                // (foto 21/12, grama chapada ao lado da base boa).
                cor *= 0.84f + macro * 0.34f;
                cor *= 0.90f + meso * 0.20f;
                cor *= 0.86f + micro * 0.28f;

                // Micro-folhagem: aglomerados escuros e pontas claras por célula.
                float aglomerado = Hash(px / celulaFolhagem, py / celulaFolhagem, semente + 9099);
                if (aglomerado > 0.72f)
                    cor = Color.Lerp(cor, corAglomerado, Mathf.Clamp01((aglomerado - 0.72f) * 2.6f) * 0.55f);
                float ponta = Hash(px / celulaFolhagem + 517, py / celulaFolhagem + 263, semente + 9199);
                if (ponta > 0.74f)
                    cor = Color.Lerp(cor, corPontaClara, Mathf.Clamp01((ponta - 0.74f) * 2.8f) * 0.42f);
                cor *= 0.95f + grao * 0.10f;

                // Identidade própria de cada bioma.
                if (indiceMapa == 0)
                {
                    // Planicie: manchas grandes de pradaria — verde
                    // fundo nas baixadas umidas, amarelo seco nas
                    // manchas de sol, para a grama nao ser um tapete
                    // de uma cor so visto de longe (foto 21/12).
                    cor = Color.Lerp(cor, new Color(0.14f, 0.38f, 0.13f),
                        Mathf.SmoothStep(0.52f, 0.85f, sombraMancha) * 0.55f);
                    cor = Color.Lerp(cor, new Color(0.45f, 0.48f, 0.20f),
                        Mathf.SmoothStep(0.68f, 0.92f, seco) * 0.20f);
                    cor = Color.Lerp(cor, new Color(0.28f, 0.58f, 0.20f),
                        Mathf.SmoothStep(0.56f, 0.86f, macro) * 0.45f);
                    // v32: detalhe fino da grama (laminas):
                    // celulas de 2px escuras/claras e pontas
                    // secas, so dentro do verde -- de perto
                    // le como folha, de longe vira variacao.
                    float lamina = Hash(px / 2, py / 2,
                        semente + 7331);
                    if (lamina > 0.80f)
                        cor = Color.Lerp(cor,
                            new Color(0.10f, 0.30f, 0.10f),
                            (lamina - 0.80f) * 2.2f);
                    else if (lamina < 0.14f)
                        cor = Color.Lerp(cor,
                            new Color(0.52f, 0.62f, 0.26f),
                            (0.14f - lamina) * 2.4f);
                    cor *= 0.93f + micro * 0.14f;
                    // v26: trava anti-teal da grama procedural:
                    // verde sempre acima do azul, sem foto
                    // externa o campo nao pode ler como agua.
                    if (cor.b > cor.g * 0.72f) cor.b = cor.g * 0.72f;
                    // Clareiras de terra rala dentro da grama.
                    cor = Color.Lerp(cor, corTerra,
                        Mathf.SmoothStep(0.66f, 0.90f, meso) *
                        Mathf.SmoothStep(0.55f, 0.85f, seco) * 0.30f);
                }
                else if (indiceMapa == 1)
                {
                    // Deserto: ondulações de duna com crista clara, terra
                    // avermelhada nas manchas secas e brilho de areia.
                    float faseDuna = mundoX * 0.55f + mundoZ * 0.22f + (warp - 0.5f) * 7f;
                    float ondaDuna = Mathf.Sin(faseDuna * 1.35f + (meso - 0.5f) * 3.2f);
                    cor *= 0.94f + 0.10f * Mathf.SmoothStep(-1f, 1f, ondaDuna);
                    float crista = Mathf.Exp(-Mathf.Pow((ondaDuna - 0.92f) / 0.16f, 2f));
                    cor = Color.Lerp(cor, new Color(0.92f, 0.76f, 0.52f), crista * 0.20f);
                    cor = Color.Lerp(cor, new Color(0.62f, 0.38f, 0.24f),
                                     Mathf.SmoothStep(0.60f, 0.85f, seco) * 0.35f);
                    if (grao > 0.997f) cor *= 1.25f;
                }
                else if (indiceMapa == 2)
                {
                    // Lua: mares escuros (maria) e poeira clara depositada.
                    cor = Color.Lerp(cor, new Color(0.30f, 0.32f, 0.40f),
                                     Mathf.SmoothStep(0.58f, 0.82f, macro) * 0.55f);
                    cor = Color.Lerp(cor, new Color(0.74f, 0.76f, 0.82f),
                                     Mathf.SmoothStep(0.62f, 0.88f, sombraMancha) * 0.30f);
                }
                else if (indiceMapa == 3)
                {
                    // Pântano: lama úmida escura, algas verdes e terra encharcada.
                    cor *= 1f - 0.25f * Mathf.SmoothStep(0.50f, 0.85f, sombraMancha);
                    cor = Color.Lerp(cor, new Color(0.30f, 0.48f, 0.24f),
                                     Mathf.SmoothStep(0.58f, 0.85f, meso) * 0.40f);
                    cor = Color.Lerp(cor, new Color(0.24f, 0.18f, 0.11f),
                                     Mathf.SmoothStep(0.60f, 0.86f, seco) * 0.45f);
                }
                else if (indiceMapa == 4)
                {
                    // Cratera: cinza vulcânica escura e depósitos de cinza clara.
                    cor = Color.Lerp(cor, new Color(0.16f, 0.13f, 0.12f),
                                     Mathf.SmoothStep(0.55f, 0.85f, macro) * 0.50f);
                    cor = Color.Lerp(cor, new Color(0.55f, 0.48f, 0.42f),
                                     Mathf.SmoothStep(0.62f, 0.88f, sombraMancha) * 0.35f);
                }

                // v31 (26/12 21:30 "melhore todos os 5 mapas, novas
                // texturas, cara de realista"): segunda camada de
                // identidade SO nos mapas 2-5 -- o Mapa 1 aprovado
                // (verde UNLIT, asfalto estreito, sem agua) nao muda.
                if (indiceMapa == 1)
                {
                    // Deserto: ripple fino de vento + campo de
                    // pedrinhas (reg) + crosta seca rachada.
                    float ripple = 0.5f + 0.5f * Mathf.Sin(
                        mundoX * 2.6f + mundoZ * 0.9f + (warp - 0.5f) * 9f);
                    cor *= 0.96f + ripple * 0.08f;
                    float reg = Mathf.SmoothStep(0.58f, 0.86f, meso);
                    if (grao > 0.975f)
                        cor = Color.Lerp(cor, new Color(0.52f, 0.42f, 0.34f), reg * 0.8f);
                    float crosta = (1f - Mathf.SmoothStep(0.02f, 0.09f,
                        Mathf.Abs(estrias - 0.5f) * 2f))
                        * Mathf.SmoothStep(0.60f, 0.88f, seco);
                    cor *= 1f - crosta * 0.30f;
                }
                else if (indiceMapa == 2)
                {
                    // Lua: raios claros de ejecao + pedrinhas de
                    // regolito + maria basaltica mais fria.
                    float raio = Mathf.SmoothStep(0.72f, 0.95f,
                        0.5f + 0.5f * Mathf.Sin(mundoX * 0.16f - mundoZ * 0.42f
                        + (macro - 0.5f) * 6f));
                    cor = Color.Lerp(cor, new Color(0.78f, 0.80f, 0.86f), raio * 0.22f);
                    if (grao > 0.982f) cor *= 1.22f;
                    else if (grao < 0.014f) cor *= 0.62f;
                    cor = Color.Lerp(cor, new Color(0.24f, 0.27f, 0.36f),
                        Mathf.SmoothStep(0.66f, 0.90f, macro) * 0.45f);
                }
                else if (indiceMapa == 3)
                {
                    // Pantano: filme de alga, lama rachada escura e
                    // mancha encharcada quase preta (brilho vem do
                    // smoothness do material, abaixo).
                    float alga = Mathf.SmoothStep(0.55f, 0.85f, micro)
                               * Mathf.SmoothStep(0.45f, 0.80f, sombraMancha);
                    cor = Color.Lerp(cor, new Color(0.36f, 0.54f, 0.26f), alga * 0.45f);
                    float rachLama = (1f - Mathf.SmoothStep(0.02f, 0.08f,
                        Mathf.Abs(estrias - 0.5f) * 2f))
                        * Mathf.SmoothStep(0.55f, 0.85f, seco);
                    cor *= 1f - rachLama * 0.38f;
                    cor = Color.Lerp(cor, new Color(0.10f, 0.13f, 0.10f),
                        Mathf.SmoothStep(0.68f, 0.92f, sombraMancha) * 0.50f);
                }
                else if (indiceMapa == 4)
                {
                    // Cratera: estratos de cinza, placas de basalto
                    // e enxofre perto das fissuras (brasa ja existe).
                    cor *= 0.94f + 0.10f * Mathf.Sin(altura * 3.1f + meso * 4f);
                    if (grao > 0.978f) cor *= 1.18f;
                    else if (grao < 0.016f) cor *= 0.58f;
                    cor = Color.Lerp(cor, new Color(0.62f, 0.52f, 0.28f),
                        Mathf.SmoothStep(0.74f, 0.94f, seco) * 0.28f);
                }

                // Manchas orgânicas de terra batida, borda irregular (warp) e
                // transição suave, com franja de grama rala ao redor.
                float campoTerra = macro + (warp - 0.5f) * 0.22f + (micro - 0.5f) * 0.06f;
                float pesoTerra = Mathf.SmoothStep(indiceMapa == 0 ? 0.60f : 0.52f, indiceMapa == 0 ? 0.74f : 0.66f, campoTerra); // Planicie: menos terra lavando a grama (foto 21/12 noite)
                if (pesoTerra > 0f)
                {
                    float tTerra = Mathf.Clamp01(meso * 0.6f + micro * 0.5f);
                    Color terra = Color.Lerp(corTerraEscura, corTerra, tTerra);
                    terra = Color.Lerp(terra, corBordaCratera, Mathf.SmoothStep(0.6f, 0.92f, micro) * 0.45f);
                    terra *= 0.90f + estrias * 0.20f; // estrias/trilhas arrastadas
                    terra *= 0.94f + grao * 0.12f;
                    if (Hash(px + 31, py + 97, semente + 7331) > 0.9965f)
                        terra = Color.Lerp(terra, new Color(0.55f, 0.52f, 0.48f), 0.8f); // pedrinha
                    cor = Color.Lerp(cor, terra, pesoTerra * 0.96f);
                    pesoCodigo = Mathf.Max(pesoCodigo, pesoTerra);
                }
                float franja = Mathf.SmoothStep(0.455f, 0.52f, campoTerra) * (1f - pesoTerra);
                if (franja > 0f)
                    cor = Color.Lerp(cor, corSeco, franja * 0.45f);

                // Encosta íngreme vira rocha exposta do bioma, com estratos.
                float altDir = alturasPx[py * texLargura + Mathf.Min(px + 3, texLargura - 1)];
                float altCima = alturasPx[Mathf.Min(py + 3, texAltura - 1) * texLargura + px];
                float altEsq = alturasPx[py * texLargura + Mathf.Max(px - 3, 0)];
                float altBaixo = alturasPx[Mathf.Max(py - 3, 0) * texLargura + px];
                // Curvatura: vale/fundo de cratera escurece (AO assado),
                // crista clareia — profundidade sem custo em tempo real.
                float curvaturaSolo = altDir + altCima + altEsq + altBaixo - 4f * altura;
                float inclinacao = (Mathf.Abs(altDir - altura) + Mathf.Abs(altCima - altura)) / (passoPx * 3f);
                float pesoRocha = Mathf.Clamp01((inclinacao - 0.42f) * 1.5f);
                if (pesoRocha > 0f)
                {
                    Color rocha = Color.Lerp(corRocha * 0.72f, corRocha * 1.08f, meso);
                    rocha *= 0.90f + micro * 0.20f;
                    rocha *= 0.94f + 0.10f * Mathf.Sin(altura * 2.4f + meso * 3f); // estratos
                    cor = Color.Lerp(cor, rocha, pesoRocha * 0.90f);
                    pesoCodigo = Mathf.Max(pesoCodigo, pesoRocha);
                }

                // Crateras com relevo pintado: parede interna em sombra de um
                // lado, borda levantada iluminada do outro, detritos ao redor.
                foreach (Vector3 cratera in crateras)
                {
                    float dx = mundoX - cratera.x;
                    float alcance = cratera.z * 1.8f;
                    if (dx > alcance || dx < -alcance) continue;
                    float dz = mundoZ - cratera.y;
                    if (dz > alcance || dz < -alcance) continue;
                    float distC = Mathf.Sqrt(dx * dx + dz * dz);
                    float angulo = Mathf.Atan2(dz, dx);
                    float irregular = 1f + 0.07f * Mathf.Sin(angulo * 3f + cratera.x)
                                         + 0.05f * Mathf.Sin(angulo * 7f + cratera.y)
                                         + (micro - 0.5f) * 0.12f;
                    float dn = distC / (cratera.z * irregular);
                    if (dn < 1.75f)
                    {
                        float inclinacaoParede = Mathf.Exp(-Mathf.Pow((dn - 0.82f) / 0.30f, 2f));
                        float luz = Mathf.Clamp(0.82f + 0.55f * Mathf.Cos(angulo - 2.35f) * inclinacaoParede
                                                     + 0.18f * Mathf.Exp(-Mathf.Pow((dn - 1.12f) / 0.18f, 2f)), 0.35f, 1.3f);
                        Color miolo = Color.Lerp(corCratera, corBordaCratera, Mathf.Clamp01(dn)) * luz;
                        miolo *= 0.92f + micro * 0.16f;
                        if (indiceMapa == 3)
                        {
                            // Poça do pântano: água escura com brilho do céu.
                            Color agua = Color.Lerp(new Color(0.10f, 0.18f, 0.16f),
                                                    new Color(0.35f, 0.52f, 0.48f),
                                                    Mathf.SmoothStep(0.2f, 0.9f, micro));
                            float brilhoAgua = Mathf.Exp(-Mathf.Pow((dn - 0.45f) / 0.35f, 2f))
                                             * Mathf.Max(0f, Mathf.Cos(angulo - 2.35f));
                            miolo = Color.Lerp(agua, new Color(0.75f, 0.88f, 0.82f), brilhoAgua * 0.55f);
                        }
                        else if (indiceMapa == 4)
                        {
                            // Miolo de brasa nas crateras vulcânicas.
                            float brasa = Mathf.SmoothStep(0.55f, 0.85f, micro)
                                        * (1f - Mathf.SmoothStep(0.30f, 0.85f, dn));
                            miolo = Color.Lerp(miolo, new Color(1f, 0.42f, 0.10f), brasa * 0.80f);
                        }
                        float mascara = 1f - Mathf.SmoothStep(1.05f, 1.45f, dn);
                        float detritos = Mathf.SmoothStep(1.0f, 1.15f, dn) * (1f - Mathf.SmoothStep(1.25f, 1.7f, dn))
                                       * Mathf.SmoothStep(0.55f, 0.8f, micro);
                        cor = Color.Lerp(cor, corBordaCratera * 0.92f, detritos * 0.5f);
                        cor = Color.Lerp(cor, miolo, mascara * 0.96f);
                        pesoCodigo = Mathf.Max(pesoCodigo, mascara);
                    }
                }

                // Terra batida ao redor das casinhas (21/12: menor e
                // dissolvida, porque quem assenta a base agora e o pad
                // 3D do BaseController; antes era um disco marrom de
                // 11,5 m recortado na grama, o ponto feio da foto).
                foreach (Vector3 casinha in casinhas)
                {
                    float dxCasinha = ponto.x - casinha.x;
                    if (dxCasinha > 9.5f || dxCasinha < -9.5f) continue;
                    float dzCasinha = ponto.y - casinha.z;
                    if (dzCasinha > 9.5f || dzCasinha < -9.5f) continue;
                    float dist = Mathf.Sqrt(dxCasinha * dxCasinha +
                                            dzCasinha * dzCasinha);
                    float raioTerra = 6.4f + (meso - 0.5f) * 2.6f
                                          + (warp - 0.5f) * 1.4f;
                    if (dist < raioTerra + 2.2f)
                    {
                        float peso = 1f - Mathf.SmoothStep(
                            raioTerra - 1.2f, raioTerra + 2.2f, dist);
                        Color terra = Color.Lerp(corTerraEscura, corTerra, Mathf.Clamp01(meso * 0.6f + micro * 0.5f));
                        terra *= 0.92f + estrias * 0.16f;
                        float anelTrilha = Mathf.Exp(-Mathf.Pow((dist - 5.4f) / 0.5f, 2f));
                        terra *= 1f - anelTrilha * 0.14f;
                        // Mato voltando em manchas na borda da terra.
                        float matoVolta = Mathf.SmoothStep(4.6f, raioTerra + 1f, dist)
                            * Mathf.SmoothStep(0.45f, 0.75f, meso);
                        terra = Color.Lerp(terra,
                            corTufo * (0.55f + micro * 0.4f), matoVolta * 0.6f);
                        cor = Color.Lerp(cor, terra, peso * 0.62f);
                        pesoCodigo = Mathf.Max(pesoCodigo, peso * 0.8f);
                    }
                }

                // Cratera da base sorteada pintada no chao (foto
                // 25/12 18:39): o relevo raso aprovado nao lia como
                // cratera de cima. Sem aumentar raio/altura, o
                // desenho faz o trabalho -- fundo de terra escura,
                // parede interna com sombra de um lado e luz do
                // outro, crista clara estreita e detritos lancados
                // para fora em raios irregulares. Nas entradas da
                // frente/direita a crista some (a estrada, pintada
                // logo abaixo, continua por cima da abertura).
                foreach (BaseCratera crateraBase in craterasBases)
                {
                    float dxCratera = ponto.x - crateraBase.centro.x;
                    float alcanceCratera = crateraBase.raio * 1.38f;
                    if (dxCratera > alcanceCratera ||
                        dxCratera < -alcanceCratera) continue;
                    float dzCratera = ponto.y - crateraBase.centro.y;
                    if (dzCratera > alcanceCratera ||
                        dzCratera < -alcanceCratera) continue;
                    float distCratera = Mathf.Sqrt(dxCratera * dxCratera +
                                                   dzCratera * dzCratera);
                    float anguloCratera = Mathf.Atan2(dzCratera, dxCratera);
                    Vector2 direcaoCratera = distCratera > 0.01f
                        ? new Vector2(dxCratera, dzCratera) / distCratera
                        : crateraBase.frente;
                    float aberturaCratera = Mathf.SmoothStep(0.70f, 0.92f,
                        Mathf.Max(Vector2.Dot(direcaoCratera, crateraBase.frente),
                                  Vector2.Dot(direcaoCratera, crateraBase.direita)));
                    float irregularCratera = 1f
                        + 0.045f * Mathf.Sin(anguloCratera * 3f + crateraBase.centro.x)
                        + 0.035f * Mathf.Sin(anguloCratera * 7f + crateraBase.centro.y)
                        + (warp - 0.5f) * 0.07f;
                    float dnCratera = distCratera /
                        (crateraBase.raio * irregularCratera);
                    if (dnCratera > 1.36f) continue;

                    float interiorCratera = 1f -
                        Mathf.SmoothStep(0.86f, 1.00f, dnCratera);
                    float paredeCratera = Mathf.Exp(-Mathf.Pow(
                        (dnCratera - 0.91f) / 0.13f, 2f));
                    float cristaCratera = Mathf.Exp(-Mathf.Pow(
                        (dnCratera - 1.00f) / 0.075f, 2f));
                    float raiosDetritos = 0.55f + 0.45f * Mathf.Sin(
                        anguloCratera * 19f +
                        Mathf.Sin(anguloCratera * 5f +
                                  crateraBase.centro.x) * 2.2f);
                    float detritosCratera =
                        Mathf.SmoothStep(0.99f, 1.08f, dnCratera) *
                        (1f - Mathf.SmoothStep(1.12f, 1.36f, dnCratera)) *
                        Mathf.SmoothStep(0.38f, 0.78f,
                            raiosDetritos * 0.62f + micro * 0.48f);
                    float luzParede = Mathf.Clamp(0.78f + 0.52f *
                        Mathf.Cos(anguloCratera - 2.35f), 0.42f, 1.24f);

                    Color fundoCratera = Color.Lerp(corTerraEscura,
                        corCratera, 0.62f) * 0.98f;
                    fundoCratera *= 0.88f + micro * 0.24f;
                    cor = Color.Lerp(cor, fundoCratera,
                        interiorCratera * 0.72f);

                    Color paredeCor = Color.Lerp(corTerraEscura,
                        corBordaCratera, 0.38f) * luzParede;
                    paredeCor *= 0.90f + estrias * 0.20f;
                    cor = Color.Lerp(cor, paredeCor,
                        paredeCratera * 0.92f *
                        (1f - aberturaCratera * 0.78f));

                    Color cristaCor = Color.Lerp(corBordaCratera,
                        corTerra, 0.28f) * 1.14f;
                    cristaCor *= 0.92f + micro * 0.16f;
                    cor = Color.Lerp(cor, cristaCor,
                        cristaCratera * 0.88f *
                        (1f - aberturaCratera * 0.92f));

                    Color detritosCor = Color.Lerp(corTerra,
                        corBordaCratera, 0.55f) * 0.94f;
                    detritosCor *= 0.86f + micro * 0.28f;
                    cor = Color.Lerp(cor, detritosCor,
                        detritosCratera * 0.62f *
                        (1f - aberturaCratera * 0.45f));

                    // Pedrinhas claras/escuras no fundo e nos
                    // detritos: textura de impacto, nao disco liso.
                    float pedrinhaCratera = Hash(px + 811, py + 389,
                        semente + 25125);
                    float faixaPedrinha = Mathf.Max(interiorCratera,
                        detritosCratera);
                    if (pedrinhaCratera > 0.986f)
                        cor = Color.Lerp(cor,
                            new Color(0.58f, 0.54f, 0.48f),
                            faixaPedrinha * 0.85f);
                    else if (pedrinhaCratera < 0.012f)
                        cor *= 1f - faixaPedrinha * 0.38f;

                    pesoCodigo = Mathf.Max(pesoCodigo, Mathf.Max(
                        interiorCratera,
                        Mathf.Max(paredeCratera * (1f - aberturaCratera),
                                  Mathf.Max(cristaCratera,
                                            detritosCratera))));
                }

                // Acostamento de terra irregular + marcas de pneu + asfalto de
                // reserva sob a fita da estrada.
                float sulcoPneu = 0f;
                if (trechos.Count > 0)
                {
                    float distEstrada = AmostrarCampoPre(campoDistEstrada, campoLargura, campoX0, campoY0, campoSx, campoSy);
                    // v12: sem acostamento geometrico nem halo lateral.
                    // So uma reserva de terra sob a fita (ate ~0,4 m alem
                    // da borda, irregular) p/ nao abrir fresta; fora disso
                    // a foto da estrada encontra a grama direto, sem faixa.
                    float larguraAcostamento = meiaLargura + 0.16f + (meso - 0.5f) * 0.45f
                                             + (warp - 0.5f) * 0.28f;
                    if (distEstrada < larguraAcostamento + 0.45f)
                    {
                        float pesoAcostamento = 1f - Mathf.SmoothStep(larguraAcostamento - 0.20f, larguraAcostamento + 0.45f, distEstrada);
                        Color acostamento = Color.Lerp(corTerraEscura, corTerra, Mathf.Clamp01(meso + (micro - 0.5f) * 0.4f));
                        acostamento *= 0.88f + estrias * 0.22f;
                        // Mato voltando no acostamento longe da fita,
                        // em manchas (transicao terra -> grama).
                        float matoAcost = Mathf.SmoothStep(meiaLargura + 0.7f,
                                larguraAcostamento, distEstrada)
                            * Mathf.SmoothStep(0.42f, 0.74f, meso);
                        acostamento = Color.Lerp(acostamento,
                            corTufo * (0.55f + micro * 0.4f), matoAcost * 0.65f);
                        float marcaPneu = Mathf.Exp(-Mathf.Pow((distEstrada - (meiaLargura + 0.65f)) / 0.34f, 2f));
                        sulcoPneu = marcaPneu;
                        acostamento *= 1f - marcaPneu * 0.22f;
                        // v25: acostamento de terra so na borda
                        // fina e com peso menor -- ele era a
                        // faixa bege larga que tomava a rua na
                        // foto quando a fita nao lia.
                        cor = Color.Lerp(cor, acostamento, pesoAcostamento * 0.35f);
                        pesoCodigo = Mathf.Max(pesoCodigo, pesoAcostamento);
                        if (distEstrada < meiaLargura + 0.28f)
                        {
                            // Reserva ESCURA em toda a largura da
                            // rua (e 0,65 m alem): mesmo se a fita
                            // falhar, a estrada assada e asfalto
                            // escuro, nunca bege (v25).
                            float pesoEstrada = 1f - Mathf.SmoothStep(meiaLargura + 0.02f, meiaLargura + 0.28f, distEstrada);
                            bool asfaltoMapa = indiceMapa == 0 || indiceMapa == 2 || indiceMapa == 4;
                            Color baseEstrada = asfaltoMapa
                                ? new Color(0.24f, 0.25f, 0.27f) * (0.92f + micro * 0.16f) // v29 reserva no mesmo cinza claro da fita
                                : Color.Lerp(corTerraEscura, corTerra, 0.45f + meso * 0.3f);
                            if (!asfaltoMapa)
                            {
                                // Sulcos tambem pintados no chao: se a fita
                                // falhar, a estrada de barro continua la.
                                float sulco = Mathf.Exp(-Mathf.Pow((distEstrada - meiaLargura * 0.42f) / 0.38f, 2f));
                                baseEstrada = Color.Lerp(baseEstrada, corTerraEscura * 0.55f, sulco * 0.85f);
                                sulcoPneu = Mathf.Max(sulcoPneu, sulco);
                            }
                            cor = Color.Lerp(cor, baseEstrada, pesoEstrada);
                        }
                    }
                }

                // Rio seco no fundo do canion (melhoria 25/12
                // 21:57): leito claro sinuoso com lama seca
                // rachada no centro e berma clara nas margens,
                // para o corte ler como canion de verdade e nao
                // vala lisa. pesoCodigo alto: a foto do chao nao
                // lava o desenho.
                if (indiceMapa == 1 && Mathf.Abs(mundoX) < 20.45f)
                {
                    float distRio = Mathf.Abs(
                        mundoX - CentroRioSeco(mundoZ));
                    float pesoLeito = 1f - Mathf.SmoothStep(
                        3.2f, 5.2f, distRio + (warp - 0.5f) * 2f);
                    if (pesoLeito > 0f)
                    {
                        Color leito = new Color(0.88f, 0.72f, 0.50f)
                            * (0.90f + micro * 0.20f);
                        cor = Color.Lerp(cor, leito, pesoLeito * 0.85f);
                        float centroRio = 1f - Mathf.SmoothStep(
                            0.7f, 1.6f, distRio);
                        Color lamaSeca = new Color(0.62f, 0.47f, 0.32f)
                            * (0.88f + estrias * 0.24f);
                        cor = Color.Lerp(cor, lamaSeca,
                            centroRio * pesoLeito * 0.80f);
                        float pedrinhaRio = Hash(px + 613, py + 271,
                            semente + 31225);
                        if (pedrinhaRio > 0.982f)
                            cor = Color.Lerp(cor,
                                new Color(0.60f, 0.55f, 0.49f),
                                pesoLeito * 0.80f);
                        else if (pedrinhaRio < 0.016f)
                            cor *= 1f - pesoLeito * 0.34f;
                        pesoCodigo = Mathf.Max(pesoCodigo, pesoLeito);
                    }
                    float bermaRio = Mathf.Exp(-Mathf.Pow(
                        (distRio - 4.6f) / 0.8f, 2f));
                    cor = Color.Lerp(cor,
                        new Color(0.92f, 0.78f, 0.56f),
                        bermaRio * 0.45f);
                }

                float relevoBioma = 0f;
                if (indiceMapa == 1) // Deserto: ondulacao de duna no normal
                    relevoBioma = Mathf.Sin(mundoX * 0.55f + mundoZ * 0.22f + (warp - 0.5f) * 7f) * 0.16f;
                else if (indiceMapa == 2) // Lua: poeira fofa, relevo mais marcado
                    relevoBioma = (micro - 0.5f) * 0.35f + (grao - 0.5f) * 0.20f;
                else if (indiceMapa == 3) // Pantano: lama baixa/lisa, mato alto
                    relevoBioma = -pesoTerra * 0.22f + Mathf.SmoothStep(0.62f, 0.9f, meso) * 0.28f;
                else if (indiceMapa == 4) // Cratera: cinza aspera e pedra vulcanica
                    relevoBioma = (micro - 0.5f) * 0.42f + (estrias - 0.5f) * 0.22f;
                relevoDetalhe[py * texLargura + px] =
                    micro * 0.55f + meso * 0.30f + grao * 0.25f
                    - pesoTerra * 0.18f - sulcoPneu * 0.55f + pesoRocha * 0.35f
                    + relevoBioma;

                // Textura externa em DUAS escalas (12 m + 5,3 m girada
                // ~37 graus, misturadas pelo ruido macro): a repeticao
                // some, como o Terrain mistura layers (21/12 v2).
                // Modulada pela variacao grande do codigo.
                if (pixelsExternos != null)
                {
                    // Peso menor que os 0,88 de antes: a textura
                    // externa lavava a pintura macro e o chao ficava
                    // um tom so (foto 21/12). Agora ela da o grao e
                    // quem manda no desenho grande e a pintura.
                    // v4: textura fotografica nova (grama densa da
                    // referencia) manda de novo; o v3 baixou p/ 0,60
                    // e a pintura por codigo deixou o chao oliva liso.
                    float pesoBaseExterna = indiceMapa == 0 ? 0.94f : 0.82f;
                    float pesoExterna = pesoBaseExterna * (1f - Mathf.Clamp01(pesoCodigo))
                                      * (0.80f + meso * 0.36f);
                    if (pesoExterna > 0.01f)
                    {
                        Color externaA = AmostrarTexturaRepetida(pixelsExternos, externaLargura, externaAltura,
                                                                mundoX / 7f, mundoZ / 7f);
                        Color externaB = AmostrarTexturaRepetida(pixelsExternos, externaLargura, externaAltura,
                                                                (mundoX * 0.80f - mundoZ * 0.60f) / 3.7f,
                                                                (mundoX * 0.60f + mundoZ * 0.80f) / 3.7f);
                        Color externa = Color.Lerp(externaA, externaB, 0.28f + macro * 0.30f);
                        // Pixels lidos via Blit+ReadPixels vem em
                        // LINEAR (doc Unity: textura de cor e
                        // sRGB e a GPU converte ao amostrar);
                        // a pintura assada e sRGB, entao converte
                        // de volta (gamma) antes de misturar --
                        // sem isso a grama entrava escura e
                        // azul-esverdeada na pintura (v25).
                        externa = new Color(
                            Mathf.Pow(Mathf.Clamp01(externa.r), 0.4545f),
                            Mathf.Pow(Mathf.Clamp01(externa.g), 0.4545f),
                            Mathf.Pow(Mathf.Clamp01(externa.b), 0.4545f),
                            externa.a);
                        // v5: modulacao suave — a de antes (0,68+0,58*macro)
                        // clareava/esverdeava a foto ate virar oliva liso
                        // na textura assada de baixa resolucao (foto 21/12).
                        externa *= (0.86f + macro * 0.26f)
                                 * (1f - 0.18f * Mathf.SmoothStep(0.52f, 0.86f, sombraMancha))
                                 * (0.94f + micro * 0.12f);
                        cor = Color.Lerp(cor, externa, pesoExterna);
                        float lumExterna = externa.r * 0.299f + externa.g * 0.587f + externa.b * 0.114f;
                        relevoDetalhe[py * texLargura + px] += (lumExterna - 0.45f) * 0.45f * pesoExterna;
                    }
                }

                // AO assado pela curvatura do relevo (vale escuro,
                // crista clara), suave para nao sujar a pintura.
                cor *= 1f + Mathf.Clamp(curvaturaSolo * 0.85f, -0.28f, 0.16f);

                // Acabamento fotográfico: dessatura um pouco, contraste suave.
                float luminancia = cor.r * 0.299f + cor.g * 0.587f + cor.b * 0.114f;
                cor = Color.Lerp(cor, new Color(luminancia, luminancia, luminancia), 0.04f);
                cor.r = Mathf.Clamp01((cor.r - 0.5f) * 1.14f + 0.5f);
                cor.g = Mathf.Clamp01((cor.g - 0.5f) * 1.14f + 0.5f);
                cor.b = Mathf.Clamp01((cor.b - 0.5f) * 1.14f + 0.5f);

                Color corFinal = cor * matiz;
                if (indiceMapa == 0)
                {
                    // v28 trava final anti-teal: verde manda.
                    if (corFinal.b > corFinal.g * 0.60f)
                        corFinal.b = corFinal.g * 0.60f;
                    if (corFinal.g < corFinal.r * 1.25f)
                        corFinal.g = Mathf.Min(1f, corFinal.r * 1.25f);
                }
                pixels[py * texLargura + px] = corFinal;
                pesosCodigo[py * texLargura + px] = pesoCodigo;
            }

            if ((py & 7) == 0 && TrechoEstourou(inicioTrecho))
            {
                aoProgredir?.Invoke(0.38f + 0.54f * py / texAltura,
                    "Pintando o chão do bioma...");
                yield return null;
                inicioTrecho = Time.realtimeSinceStartup;
            }
        }

        // Carimbos finais: pedras com sombra projetada e tufos de mato
        // (também fatiados), e as fissuras de lava da Cratera.
        aoProgredir?.Invoke(0.92f, "Espalhando pedras e mato...");
        float fatorCarimbos = qualidade >= 2 ? 1f : qualidade == 1 ? 0.75f : 0.5f;
        IEnumerator rotinaCarimbos = CarimbarPedrasETufosRotina(
            pixels, texLargura, texAltura, larguraTotal, comprimentoTotal,
            semente, trechos, meiaLargura, casinhas, corTufo, corAglomerado,
            fatorCarimbos, indiceMapa);
        while (rotinaCarimbos.MoveNext())
            yield return rotinaCarimbos.Current;
        if (indiceMapa == 4)
            CarimbarFissurasLava(pixels, texLargura, texAltura, larguraTotal, comprimentoTotal,
                                 semente, trechos, meiaLargura, casinhas, fatorCarimbos);

        // Envio da textura num passo só (main thread, como sempre):
        // SetPixels + Apply com mipmaps. Não dá para fatiar sem mudar
        // a textura final, então a barra espera aqui um instante.
        aoProgredir?.Invoke(0.96f, "Assentando a textura do chão...");
        yield return null;
        textura.SetPixels(pixels);
        // makeNoLongerReadable: libera a cópia da CPU (a textura do chão
        // é grande e nunca é lida de volta) — mesma imagem na tela.
        textura.Apply(false, true);

        float forcaNormalTerreno = qualidade >= 1 ? 2.6f : 1.8f;
        if (indiceMapa == 2 || indiceMapa == 4) forcaNormalTerreno *= 1.25f; // Lua/Cratera asperas
        if (indiceMapa == 3) forcaNormalTerreno *= 0.85f; // Pantano umido, relevo suave
        // v34: Mapa 1 UNLIT nao usa normal -- nao gera (era
        // uma textura 2048x1536 calculada a toa no loading).
        Texture2D normalTerreno = indiceMapa == 0 ? null
            : CriarNormalMap(relevoDetalhe, texLargura, texAltura,
                             forcaNormalTerreno, false);
        if (normalTerreno != null)
            normalTerreno.name = "Normal_Terreno_Mapa" + (indiceMapa + 1);

        // v27 (26/12 20:32, foto ainda teal): chao do Mapa 1
        // UNLIT -- a pintura assada (grama procedural verde)
        // aparece EXATAMENTE como pintada, sem luz ambiente
        // azulada, sombra ou reflexo tingindo o campo p/ teal.
        // Garantia de cor: o que esta na textura e o que se ve.
        // Outros biomas seguem Lit (sombra/relevo como antes).
        Shader shader = indiceMapa == 0
            ? Shader.Find("Universal Render Pipeline/Unlit") : null;
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader) { name = "Material_Terreno_Mapa" + (indiceMapa + 1) };

        // v6 (foto 21/12 noite, "nada ainda"): inversao de papeis.
        // Ate o v5 a foto entrava ASSADA na textura do mapa inteiro
        // (1024 px em ~232 m = folha vira media oliva) e o detail
        // map so modulava brilho por cima — a foto nunca aparecia.
        // Agora a foto e o _BaseMap, tileada direto no material a
        // cada ~6 m (1024 px em 6 m = folha de verdade), e a
        // pintura macro (terra, cratera, rocha, acostamento,
        // manchas) vai codificada no _DetailAlbedoMap em escala
        // do mapa inteiro: o URP faz albedo = foto * 2 * detail,
        // entao detail = 0,5 neutro onde e grama (foto manda) e
        // detail = corMacro / (2 * mediaDaFoto) onde a pintura
        // manda (terra/cratera voltam na cor certa, com a textura
        // da foto modulando). Se a variante _DETAIL_MULX2 for
        // cortada no build do Xbox, sobra a foto tileada pura —
        // ainda muito melhor que o oliva assado. Sem foto externa,
        // fica o caminho antigo (assada + detail generico).
        // v7 (foto 21/12 21:40, chao ROSA): a codificacao v6
        // dividia a pintura (numeros ~sRGB) pela media da foto
        // lida via Blit+ReadPixels (valores LINEARES, ex. grama
        // media linear 0,037/0,085/0,005): R e B saturavam em 1
        // e o detail virava rosa/magenta. Correcao: detail so
        // CINZA (multiplicador igual nos 3 canais, impossivel
        // gerar rosa) e foto ORIGINAL de Resources direto no
        // _BaseMap (sem recriar dos pixels, sem dupla conversao).
        // v14 (22/12, pedido do Edlu): padrao da Planicie p/
        // todos os biomas — foto original tileada direta +
        // detail cinza. Sem foto do bioma, caminho assado.
        // v25 (26/12 19:51, foto "ainda esta" + pedido dele
        // de estudar a Unity oficial): Terrain Layers da
        // Unity funcionam com UMA camada base cobrindo o
        // terreno inteiro e as outras pintadas por cima com
        // peso (alphamap/splatmap). O nosso equivalente e a
        // PINTURA ASSADA: ela ja e o resultado da mistura
        // (grama + terra + rocha + reserva da estrada) e
        // passa a ser a camada base UNICA do material, 1:1
        // no mapa inteiro (UV 0..1, escala 1, Clamp). A foto
        // externa tileada direta (fotoDireta) saiu: era a
        // camada que, no projeto dele, renderizava o campo
        // azul-esverdeado ondulado com a estrada bege por
        // cima -- os lotes v18-v24 desligaram shader, nuvem,
        // normal, reflexo, sombra, detail e neblina e nada
        // mudava, porque quem pintava o campo era a base.
        // A foto continua entrando DENTRO da pintura assada
        // (grao fotografico misturado por pixel, abaixo),
        // nunca como camada separada sobre o mapa inteiro.
        bool fotoDireta = false;
        float repeticaoFoto = 5f;
        Texture2D texturaBase = textura;
        Texture2D macroCodificada = null;
        if (fotoDireta)
        {
            // Detail CINZA: so a variacao grande de valor da
            // pintura macro (mancha de vale/sombra/terra mais
            // escura), sem cor nenhuma. A textura detail e sRGB,
            // entao o neutro (2 * linear = 1) fica em ~0,73.
            Color[] pixelsMacro = new Color[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color assada = pixels[i];
                float lumAssada = assada.r * 0.299f
                    + assada.g * 0.587f + assada.b * 0.114f;
                float neutro = Mathf.Clamp(
                    0.58f + 0.35f * lumAssada, 0.60f, 0.86f);
                float peso = Mathf.SmoothStep(0.15f, 0.75f,
                    pesosCodigo[i]);
                neutro = Mathf.Lerp(neutro, neutro * 0.88f, peso);
                pixelsMacro[i] = new Color(neutro, neutro, neutro, 1f);
            }
            macroCodificada = new Texture2D(texLargura, texAltura,
                TextureFormat.RGB24, true);
            macroCodificada.name = "Macro_Terreno_Mapa" + (indiceMapa + 1);
            macroCodificada.wrapMode = TextureWrapMode.Clamp;
            macroCodificada.anisoLevel = 16;
            macroCodificada.SetPixels(pixelsMacro);
            macroCodificada.Apply(false, true);

            // Foto ORIGINAL direto no material: a textura do
            // Inspector (grama verde da foto dele) sem passar
            // por Blit/ReadPixels/SetPixels, que convertiam o
            // espaco de cor duas vezes e matavam o verde.
            texturaBase = Resources.Load<Texture2D>(
                "Modelos3D/Texturas/Chao/Chao_"
                + NomeBiomaTextura(indiceMapa));
            if (texturaBase == null)
                texturaBase = Resources.Load<Texture2D>(
                    "Modelos3D/Texturas/Chao_"
                    + NomeBiomaTextura(indiceMapa));
            if (texturaBase == null)
            {
                texturaBase = new Texture2D(externaLargura, externaAltura,
                    TextureFormat.RGB24, true);
                texturaBase.wrapMode = TextureWrapMode.Repeat;
                texturaBase.anisoLevel = 16;
                texturaBase.filterMode = FilterMode.Trilinear;
                texturaBase.SetPixels(pixelsExternos);
                texturaBase.Apply(false, true);
            }
            texturaBase.name = "Foto_Chao_Mapa" + (indiceMapa + 1);
            texturaBase.wrapMode = TextureWrapMode.Repeat;
            texturaBase.anisoLevel = 16;
            Debug.Log("[Orbit] Chao v14: foto original tileada direta a cada "
                + repeticaoFoto + " m (Mapa " + (indiceMapa + 1) + ")");
        }
        material.mainTexture = texturaBase;
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texturaBase);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texturaBase);
        if (fotoDireta)
        {
            // UV da malha e 0..1 no mapa inteiro: escala = quantas
            // vezes a foto repete. O _BumpMap usa o mesmo UV do
            // _BaseMap no URP, por isso o normal tileavel entra
            // nele (abaixo) e o normal macro vai no detail.
            Vector2 escalaFoto = new Vector2(
                larguraTotal / repeticaoFoto,
                comprimentoTotal / repeticaoFoto);
            material.mainTextureScale = escalaFoto;
            material.mainTextureOffset = Vector2.zero;
            if (material.HasProperty("_BaseMap_ST"))
                material.SetVector("_BaseMap_ST",
                    new Vector4(escalaFoto.x, escalaFoto.y, 0f, 0f));
        }
        else
        {
            // Pintura assada 1:1 (v25): UV 0..1 da malha casa
            // com a textura do mapa inteiro, sem repeticao.
            material.mainTextureScale = Vector2.one;
            material.mainTextureOffset = Vector2.zero;
            if (material.HasProperty("_BaseMap_ST"))
                material.SetVector("_BaseMap_ST",
                    new Vector4(1f, 1f, 0f, 0f));
            texturaBase.wrapMode = TextureWrapMode.Clamp;
        }
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        // SEM normal map no terreno (26/12 14:42 "esta a mesma
        // coisa"): normal/detail/specular sao os unicos caminhos
        // que pintam estria azul ondulada sobre a foto da grama;
        // desligados de vez, o campo e so a foto fosca.
        // v31: normal/specular RELIGADOS so nos mapas 2-5 (o
        // desligamento era p/ o Mapa 1, que segue UNLIT intacto).
        // Normal do mapa inteiro (relevo assado) com forca contida:
        // luz lateral desenha duna/cratera/lama sem estria azul.
        bool relevoRealista = indiceMapa != 0;
        if (relevoRealista && material.HasProperty("_BumpMap"))
        {
            material.SetTexture("_BumpMap", normalTerreno);
            material.EnableKeyword("_NORMALMAP");
        }
        else if (material.HasProperty("_BumpMap"))
            material.SetTexture("_BumpMap", null);
        if (material.HasProperty("_BumpScale"))
            material.SetFloat("_BumpScale", relevoRealista
                ? (indiceMapa == 3 ? 0.30f : 0.45f) : 0f);
        if (!relevoRealista) material.DisableKeyword("_NORMALMAP");
        if (material.HasProperty("_SpecularHighlights"))
            material.SetFloat("_SpecularHighlights", relevoRealista ? 1f : 0f);
        if (material.HasProperty("_EnvironmentReflections"))
            material.SetFloat("_EnvironmentReflections",
                indiceMapa == 3 ? 1f : 0f); // so o Pantano reflete o ceu
        float suavidadeTerreno = indiceMapa == 3 ? 0.38f   // Pantano encharcado reflete
                               : indiceMapa == 1 ? 0.04f   // areia fosca
                               : indiceMapa == 2 ? 0.02f   // Lua fosca
                               : indiceMapa == 4 ? 0.08f   // cinza vulcanica
                               : 0.0f; // Planicie fosca: brilho do ceu no chao lia como agua
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", suavidadeTerreno);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", suavidadeTerreno);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);

        // Detalhe repetido em escala real (licao dos Terrain Layers,
        // 21/12): a textura assada cobre o mapa inteiro (1024 px em
        // ~232 m na qualidade Baixa = ~22 cm/px, por isso o chao
        // parecia generico de perto). O detail map do URP Lit repete
        // a cada 5 m com 512 px (~1 cm/px) por cima da pintura macro
        // (terra/cratera/estrada/rocha continuam mandando no desenho
        // grande, como o splatmap do Terrain). Uma passada so, sem
        // geometria nova: custo de 2 amostras de textura no Xbox.
        // v31: detail so nos mapas 2-5 (Mapa 1 nao usa e nao
        // paga a geracao no carregamento).
        Texture2D detalheAlbedo = null, detalheNormal = null;
        if (indiceMapa != 0)
            CriarMapasDetalheChao(indiceMapa, semente, pixelsExternos,
                                  externaLargura, externaAltura,
                                  out detalheAlbedo, out detalheNormal);
        if (fotoDireta)
        {
            // Normal tileavel da foto no _BumpMap (mesmo UV tileado
            // do _BaseMap); normal macro no detail. O URP calcula
            // detailUv = uvDoBase * _DetailAlbedoMap_ST, entao a
            // escala do detail e o INVERSO da escala da foto para
            // a macro cobrir o mapa inteiro uma vez so.
            material.SetTexture("_DetailAlbedoMap", macroCodificada);
            material.SetTextureScale("_DetailAlbedoMap",
                new Vector2(repeticaoFoto / larguraTotal,
                            repeticaoFoto / comprimentoTotal));
            material.SetTextureOffset("_DetailAlbedoMap", Vector2.zero);
            if (material.HasProperty("_DetailNormalMap"))
                material.SetTexture("_DetailNormalMap", null);
        }
        else if (material.HasProperty("_DetailAlbedoMap"))
        {
            material.SetTexture("_DetailAlbedoMap", detalheAlbedo);
            float repeticaoDetalhe = 5.5f;
            material.SetTextureScale("_DetailAlbedoMap",
                new Vector2(larguraTotal / repeticaoDetalhe,
                            comprimentoTotal / repeticaoDetalhe));
            if (material.HasProperty("_DetailNormalMap"))
                material.SetTexture("_DetailNormalMap", detalheNormal);
        }
        if (material.HasProperty("_DetailNormalMapScale"))
            material.SetFloat("_DetailNormalMapScale",
                indiceMapa == 0 ? 0f
                : indiceMapa == 3 ? 0.45f : 0.65f); // v31 detail normal so mapas 2-5
        // DETAIL ALBEDO DESLIGADO DE VEZ (26/12 19:24, foto
        // "o rio esta sobre todo o mapa, nao consigo ver as
        // estradas nem ponte"): os lotes v18-v22 tiraram
        // shader de agua, nuvem, normal, reflexo e sombra do
        // terreno e o campo continuou azul ondulado com a
        // estrada bege -- o unico caminho que sobrou
        // pintando o campo inteiro por cima da foto e o
        // _DetailAlbedoMap (macro cinza codificada em
        // textura NPOT 2560x1920 com mipmaps + _DETAIL_MULX2):
        // amostragem/mip dela estica em faixas onduladas e
        // multiplica a grama p/ baixo, e a reserva bege da
        // estrada pintada na macro aparecia sem o asfalto
        // por cima. Sem detail, o campo e SO a foto da grama
        // fosca tileada e a estrada e SO a fita de asfalto
        // escuro com faixa -- nao sobra camada nenhuma sobre
        // o mapa inteiro. A pintura macro continua assada
        // no caminho sem foto (textura do mapa inteiro).
        // v31: detail albedo/normal RELIGADOS so nos mapas 2-5
        // (textura nova repetindo a cada 5,5 m: ripple de areia,
        // pedrinha lunar, rachadura de lama, placa de basalto).
        // No Mapa 1 continua desligado de vez, como aprovado.
        if (indiceMapa != 0 && detalheAlbedo != null
            && material.HasProperty("_DetailAlbedoMap"))
        {
            material.EnableKeyword("_DETAIL_MULX2");
            material.EnableKeyword("_DETAIL_NORMAL");
        }
        else
        {
            if (material.HasProperty("_DetailAlbedoMap"))
                material.SetTexture("_DetailAlbedoMap", null);
            if (material.HasProperty("_DetailAlbedoMapScale"))
                material.SetFloat("_DetailAlbedoMapScale", 0f);
            material.DisableKeyword("_DETAIL_MULX2");
            material.DisableKeyword("_DETAIL_NORMAL");
        }
        // Zerar TODA propriedade que pode tingir o campo
        // (26/12 19:38, foto "ainda esta" com o campo azul
        // ondulado e a estrada bege): cor base branca nos
        // dois nomes, emissao preta desligada, oclusao/
        // metalico/parallax nulos, superficie opaca. O que
        // sobra e SO a textura base (foto da grama tileada
        // ou pintura assada) com luz fosca.
        material.color = Color.white;
        if (material.HasProperty("_Color"))
            material.SetColor("_Color", Color.white);
        if (material.HasProperty("_EmissionColor"))
            material.SetColor("_EmissionColor", Color.black);
        material.DisableKeyword("_EMISSION");
        if (material.HasProperty("_OcclusionMap"))
            material.SetTexture("_OcclusionMap", null);
        if (material.HasProperty("_MetallicGlossMap"))
            material.SetTexture("_MetallicGlossMap", null);
        if (material.HasProperty("_SpecGlossMap"))
            material.SetTexture("_SpecGlossMap", null);
        if (material.HasProperty("_ParallaxMap"))
            material.SetTexture("_ParallaxMap", null);
        material.DisableKeyword("_METALLICSPECGLOSSMAP");
        material.DisableKeyword("_SPECGLOSSMAP");
        material.DisableKeyword("_PARALLAXMAP");
        material.DisableKeyword("_OCCLUSIONMAP");
        if (material.HasProperty("_AlphaClip"))
            material.SetFloat("_AlphaClip", 0f);
        if (material.HasProperty("_Surface"))
            material.SetFloat("_Surface", 0f);
        if (material.HasProperty("_ZWrite"))
            material.SetFloat("_ZWrite", 1f);
        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetOverrideTag("RenderType", "Opaque");
        material.renderQueue = -1;
        Debug.Log("[Orbit] Chao v31: Mapa1 UNLIT aprovado intacto; mapas 2-5 detail+normal realistas fotoDireta=" + fotoDireta
            + " base=" + texturaBase.name + " "
            + texturaBase.width + "x" + texturaBase.height
            + " escala=" + material.mainTextureScale
            + " detalhe=" + (material.HasProperty("_DetailAlbedoMap")
                && material.GetTexture("_DetailAlbedoMap") != null)
            + " (Mapa " + (indiceMapa + 1) + ")");
        aoProgredir?.Invoke(1f, "Chão pronto!");
        aoConcluir?.Invoke(material);
    }

    // Normal map (PBR) a partir de um campo de altura fina, gerado por
    // codigo (sem baixar textura externa). Codifica nos dois formatos:
    // RGB = xyz e alfa = x (DXT5nm do PC/Xbox le alfa+verde).
    private static Texture2D CriarNormalMap(float[] altura, int largura, int alturaPx,
                                            float forca, bool repetir)
    {
        Texture2D normal = new Texture2D(largura, alturaPx, TextureFormat.RGBA32, true, true);
        normal.wrapMode = repetir ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        normal.anisoLevel = OpcoesOrbit.qualidadeGrafica >= 1 ? 16 : 8;
        Color[] pixelsNormal = new Color[largura * alturaPx];
        for (int py = 0; py < alturaPx; py++)
        {
            int pyBaixo = repetir ? (py - 1 + alturaPx) % alturaPx : Mathf.Max(py - 1, 0);
            int pyCima = repetir ? (py + 1) % alturaPx : Mathf.Min(py + 1, alturaPx - 1);
            for (int px = 0; px < largura; px++)
            {
                int pxEsq = repetir ? (px - 1 + largura) % largura : Mathf.Max(px - 1, 0);
                int pxDir = repetir ? (px + 1) % largura : Mathf.Min(px + 1, largura - 1);
                float dx = (altura[py * largura + pxDir] - altura[py * largura + pxEsq]) * forca;
                float dy = (altura[pyCima * largura + px] - altura[pyBaixo * largura + px]) * forca;
                Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                pixelsNormal[py * largura + px] = new Color(
                    n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f,
                    n.x * 0.5f + 0.5f);
            }
        }
        normal.SetPixels(pixelsNormal);
        normal.Apply(false, true);
        return normal;
    }


    // Mapas de detalhe repetiveis (tileaveis) do chao v2 (21/12):
    // albedo neutro em torno de 0,5 (o URP multiplica por 2) + normal
    // do mesmo relevo fino, com MICRO-ESTRUTURA por bioma desenhada
    // por codigo (laminas de grama, ondulacao de areia, pedrinhas da
    // Lua, rachaduras de lama, placas/brasa vulcanica) somada a
    // luminancia da textura externa quando existe. Repete a cada
    // 4 m: 1024 px na Media/Alta (~4 mm/px), 512 na Baixa do Xbox.
    private static void CriarMapasDetalheChao(
        int indiceMapa, int semente, Color[] pixelsExternos,
        int externaLargura, int externaAltura,
        out Texture2D detalheAlbedo, out Texture2D detalheNormal)
    {
        int qualidade = Mathf.Clamp(OpcoesOrbit.qualidadeGrafica, 0, 2);
        int tamanho = qualidade >= 1 ? 1024 : 512;
        Color[] pixels = new Color[tamanho * tamanho];
        float[] relevo = new float[tamanho * tamanho];
        for (int py = 0; py < tamanho; py++)
        {
            for (int px = 0; px < tamanho; px++)
            {
                float u = px / (float)tamanho;
                float v = py / (float)tamanho;
                // Ruido periodico em 3 escalas (periodos inteiros =
                // emenda invisivel na repeticao).
                float fino = RuidoPeriodico(u * 48f, v * 48f, 48, semente + 6101);
                float medio = RuidoPeriodico(u * 16f, v * 16f, 16, semente + 6202);
                float micro = RuidoPeriodico(u * 96f, v * 96f, 96, semente + 6350);
                float graoCelula = Hash(px / 2, py / 2, semente + 6303);
                float altura = medio * 0.50f + fino * 0.32f + micro * 0.12f
                             + graoCelula * 0.06f;
                float valor;
                Color matiz = Color.white;
                if (pixelsExternos != null)
                {
                    Color externa = AmostrarTexturaRepetida(
                        pixelsExternos, externaLargura, externaAltura, u, v);
                    float lum = externa.r * 0.299f + externa.g * 0.587f
                              + externa.b * 0.114f;
                    // v5: o detail E a foto. O URP multiplica
                    // base * 2 * detail; normalizando a foto p/
                    // media ~0,5, o resultado de perto e a textura
                    // fotografica (folha, trevo, florzinha), nao so
                    // a luminancia dela com um toque de cor — era
                    // por isso que o chao enviado "nao aparecia":
                    // na textura assada (1024-2048 px no mapa
                    // inteiro) a foto vira media oliva, e o detail
                    // antigo so modulava brilho.
                    float ganho = indiceMapa == 0 ? 1.70f : 1.45f;
                    Color foto = new Color(
                        Mathf.Clamp01(externa.r * ganho),
                        Mathf.Clamp01(externa.g * ganho),
                        Mathf.Clamp01(externa.b * ganho));
                    // Contraste suave p/ a folha nao lavar no mip.
                    foto.r = Mathf.Clamp01((foto.r - 0.5f) * 1.15f + 0.5f);
                    foto.g = Mathf.Clamp01((foto.g - 0.5f) * 1.15f + 0.5f);
                    foto.b = Mathf.Clamp01((foto.b - 0.5f) * 1.15f + 0.5f);
                    // Mistura com a luminancia normalizada: foto pura
                    // no MULX2 satura verde neon (simulacao 21/12);
                    // 0,65 mantem a cor da folha sem estourar.
                    float cinza = Mathf.Clamp01(
                        (Mathf.Clamp01(lum * ganho) - 0.5f) * 1.15f + 0.5f);
                    foto = Color.Lerp(new Color(cinza, cinza, cinza),
                                      foto, indiceMapa == 0 ? 0.65f : 0.5f);
                    valor = 1f;
                    matiz = foto;
                    altura = altura * 0.35f + lum * 0.65f;
                }
                else
                {
                    valor = 0.5f + (altura - 0.5f) * 0.62f;
                }

                // Micro-estrutura do bioma (o que faltava p/ nao
                // parecer ruido generico de perto).
                if (indiceMapa == 0)
                {
                    // Planicie: laminas de grama esticadas num eixo.
                    float lamina = Mathf.SmoothStep(0.55f, 0.85f,
                        RuidoPeriodicoXY(u * 160f, v * 40f, 160, 40,
                                         semente + 6404));
                    altura += lamina * 0.34f;
                    if (pixelsExternos == null)
                    {
                        valor += (lamina - 0.5f) * 0.17f;
                        matiz = Color.Lerp(matiz, new Color(0.88f, 1f, 0.78f),
                                           lamina * 0.55f);
                    }
                    else
                    {
                        // Com foto, a lamina so da relevo/brilho leve.
                        matiz *= 0.92f + lamina * 0.16f;
                    }
                }
                else if (indiceMapa == 1)
                {
                    // Deserto: ondulacao de areia deformada pelo ruido.
                    float onda = 0.5f + 0.5f * Mathf.Sin(
                        (u * 26f + v * 7f + (medio - 0.5f) * 1.4f)
                        * Mathf.PI * 2f);
                    altura += (onda - 0.5f) * 0.30f;
                    valor += (onda - 0.5f) * 0.13f;
                    matiz = Color.Lerp(matiz, new Color(1f, 0.94f, 0.84f), 0.5f);
                }
                else if (indiceMapa == 2)
                {
                    // Lua: pedrinhas (celulas) com tom proprio.
                    CelulaPeriodica(u, v, 28, semente + 6505,
                                    out float f1, out _, out float idCelula);
                    float pedra = 1f - Mathf.SmoothStep(0.16f, 0.42f, f1);
                    altura += pedra * 0.46f;
                    valor += (idCelula - 0.5f) * 0.15f + pedra * 0.07f;
                    matiz = Color.Lerp(matiz, new Color(0.92f, 0.96f, 1f), 0.5f);
                }
                else if (indiceMapa == 3)
                {
                    // Pantano: rachaduras de lama + manchas de alga.
                    CelulaPeriodica(u, v, 22, semente + 6606,
                                    out _, out float borda, out _);
                    float rachadura = 1f - Mathf.SmoothStep(0.02f, 0.10f, borda);
                    altura -= rachadura * 0.45f;
                    valor -= rachadura * 0.28f;
                    float alga = Mathf.SmoothStep(0.60f, 0.85f, medio);
                    matiz = Color.Lerp(matiz, new Color(0.88f, 1f, 0.84f),
                                       alga * 0.55f);
                }
                else
                {
                    // Cratera: placas de basalto, rachadura com brasa
                    // esparsa so em alguns trechos.
                    CelulaPeriodica(u, v, 24, semente + 6707,
                                    out _, out float borda, out float idCelula);
                    float rachadura = 1f - Mathf.SmoothStep(0.02f, 0.11f, borda);
                    altura -= rachadura * 0.40f;
                    valor += (idCelula - 0.5f) * 0.13f - rachadura * 0.24f;
                    float brasa = rachadura * Mathf.SmoothStep(0.76f, 0.94f,
                        RuidoPeriodico(u * 12f, v * 12f, 12, semente + 6808));
                    matiz = Color.Lerp(matiz, new Color(1f, 0.42f, 0.16f),
                                       brasa * 0.9f);
                    valor = Mathf.Lerp(valor, 0.95f, brasa * 0.8f);
                }

                Color cor = pixelsExternos != null
                    ? matiz
                    : matiz * Mathf.Clamp(valor, 0.18f, 0.92f);
                // v31: MULX2 multiplica base*2*detail; detail perto
                // do neutro 0,5 p/ dar grao sem estourar/tintir o
                // bioma (foto entra como textura, nao como cor).
                if (indiceMapa != 0)
                    cor = Color.Lerp(new Color(0.5f, 0.5f, 0.5f), cor, 0.62f);
                cor.a = 1f;
                pixels[py * tamanho + px] = cor;
                relevo[py * tamanho + px] = altura;
            }
        }
        detalheAlbedo = new Texture2D(tamanho, tamanho, TextureFormat.RGB24, true);
        detalheAlbedo.name = "Detalhe_Chao_Mapa" + (indiceMapa + 1);
        detalheAlbedo.wrapMode = TextureWrapMode.Repeat;
        detalheAlbedo.anisoLevel = 8;
        detalheAlbedo.SetPixels(pixels);
        detalheAlbedo.Apply(false, true);
        detalheNormal = CriarNormalMap(relevo, tamanho, tamanho, 1.9f, true);
        detalheNormal.name = "DetalheNormal_Chao_Mapa" + (indiceMapa + 1);
    }

    // Celula de Voronoi periodica: distancia (em celulas) ao ponto
    // mais perto (f1), largura da borda entre celulas (f2-f1, p/
    // rachadura) e um tom estavel por celula (id 0..1).
    private static void CelulaPeriodica(float u, float v, int celulas,
        int semente, out float f1, out float borda, out float idCelula)
    {
        int cx = Mathf.FloorToInt(u * celulas);
        int cy = Mathf.FloorToInt(v * celulas);
        float melhor = 1e9f;
        float segunda = 1e9f;
        idCelula = 0f;
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                int ncx = cx + dx;
                int ncy = cy + dy;
                int hx = ((ncx % celulas) + celulas) % celulas;
                int hy = ((ncy % celulas) + celulas) % celulas;
                float px = (ncx + Hash(hx, hy, semente)) / celulas;
                float py = (ncy + Hash(hx, hy, semente + 71)) / celulas;
                float ddx = (u - px) * celulas;
                float ddy = (v - py) * celulas;
                float d = ddx * ddx + ddy * ddy;
                if (d < melhor)
                {
                    segunda = melhor;
                    melhor = d;
                    idCelula = Hash(hx, hy, semente + 137);
                }
                else if (d < segunda)
                {
                    segunda = d;
                }
            }
        }
        f1 = Mathf.Sqrt(melhor);
        borda = Mathf.Sqrt(segunda) - f1;
    }

    // Ruido periodico com periodo diferente por eixo (laminas
    // esticadas): a grade da a volta nos dois periodos.
    private static float RuidoPeriodicoXY(float x, float z,
        int periodoX, int periodoZ, int semente)
    {
        int ix = Mathf.FloorToInt(x);
        int iz = Mathf.FloorToInt(z);
        float fx = x - ix;
        float fz = z - iz;
        float sx = fx * fx * (3f - 2f * fx);
        float sz = fz * fz * (3f - 2f * fz);
        int x0 = ((ix % periodoX) + periodoX) % periodoX;
        int x1 = (x0 + 1) % periodoX;
        int z0 = ((iz % periodoZ) + periodoZ) % periodoZ;
        int z1 = (z0 + 1) % periodoZ;
        float a = Hash(x0, z0, semente);
        float b = Hash(x1, z0, semente);
        float c = Hash(x0, z1, semente);
        float d = Hash(x1, z1, semente);
        return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sz);
    }

    // Ruido de valor periodico: a grade de hashes da a volta no
    // periodo, entao a textura repete sem emenda.
    private static float RuidoPeriodico(float x, float z, int periodo, int semente)
    {
        int ix = Mathf.FloorToInt(x);
        int iz = Mathf.FloorToInt(z);
        float fx = x - ix;
        float fz = z - iz;
        float sx = fx * fx * (3f - 2f * fx);
        float sz = fz * fz * (3f - 2f * fz);
        int x0 = ((ix % periodo) + periodo) % periodo;
        int x1 = (x0 + 1) % periodo;
        int z0 = ((iz % periodo) + periodo) % periodo;
        int z1 = (z0 + 1) % periodo;
        float a = Hash(x0, z0, semente);
        float b = Hash(x1, z0, semente);
        float c = Hash(x0, z1, semente);
        float d = Hash(x1, z1, semente);
        return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sz);
    }

    // Nome do bioma nos arquivos de textura externa do chão.
    private static string NomeBiomaTextura(int indiceMapa)
    {
        switch (indiceMapa)
        {
            case 1: return "Deserto";
            case 2: return "Lua";
            case 3: return "Pantano";
            case 4: return "Cratera";
            default: return "Planicie";
        }
    }

    // Lê os pixels de uma textura externa de Resources (funciona mesmo se a
    // imagem foi importada como não-legível, via cópia por RenderTexture).
    // Sem o arquivo, devolve null e o chão fica só com a pintura por código.
    private static Color[] CarregarPixelsTexturaExterna(string caminho, out int largura, out int altura)
    {
        largura = 0;
        altura = 0;
        Texture2D original = Resources.Load<Texture2D>(caminho);
        if (original == null)
        {
            // Diagnostico (foto 21/12: "nao vi o chao enviado"):
            // se a textura nao estiver no projeto, o Console diz o
            // caminho exato que faltou, em vez de cair calado p/ o
            // generico por codigo.
            Debug.LogWarning("[Orbit] Textura externa nao encontrada: Resources/"
                + caminho + " (usando pintura por codigo)");
            return null;
        }
        Debug.Log("[Orbit] Textura externa carregada: Resources/" + caminho
            + " (" + original.width + "x" + original.height + ")");

        largura = original.width;
        altura = original.height;
        RenderTexture temporaria = RenderTexture.GetTemporary(
            largura, altura, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(original, temporaria);
        RenderTexture anterior = RenderTexture.active;
        RenderTexture.active = temporaria;
        Texture2D copia = new Texture2D(largura, altura, TextureFormat.RGB24, false);
        copia.ReadPixels(new Rect(0, 0, largura, altura), 0, 0);
        copia.Apply();
        RenderTexture.active = anterior;
        RenderTexture.ReleaseTemporary(temporaria);
        Color[] pixels = copia.GetPixels();
        Object.Destroy(copia);
        return pixels;
    }

    // Amostragem bilinear com repetição (wrap) da textura externa.
    private static Color AmostrarTexturaRepetida(Color[] pixels, int largura, int altura, float u, float v)
    {
        float x = (u - Mathf.Floor(u)) * (largura - 1);
        float y = (v - Mathf.Floor(v)) * (altura - 1);
        int x0 = Mathf.Clamp(Mathf.FloorToInt(x), 0, largura - 2);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(y), 0, altura - 2);
        float fx = Mathf.Clamp01(x - x0);
        float fy = Mathf.Clamp01(y - y0);
        Color a = pixels[y0 * largura + x0];
        Color b = pixels[y0 * largura + x0 + 1];
        Color c = pixels[(y0 + 1) * largura + x0];
        Color d = pixels[(y0 + 1) * largura + x0 + 1];
        return Color.Lerp(Color.Lerp(a, b, fx), Color.Lerp(c, d, fx), fy);
    }

    // Campo de ruído fbm pré-calculado: cada oitava nasce numa grade pequena
    // de hashes e é somada com amostragem bilinear (rápido e suave).
    // Fatiado por linhas de cada oitava para a tela de carregamento;
    // o campo final é idêntico ao da versão síncrona.
    private static IEnumerator GerarCampoRuidoRotina(
        float escalaX, float escalaZ, int semente, int oitavas,
        int largura, int altura, float larguraTotal, float comprimentoTotal,
        System.Action<float, string> aoProgredir,
        System.Action<float[]> aoConcluir)
    {
        float inicioTrecho = Time.realtimeSinceStartup;
        float[] campo = new float[largura * altura];
        float amplitude = 0.55f;
        float frequencia = 1f;
        float normalizar = 0f;
        for (int o = 0; o < oitavas; o++)
        {
            int gradeLargura = Mathf.Max(2, Mathf.CeilToInt(larguraTotal * escalaX * frequencia) + 2);
            int gradeAltura = Mathf.Max(2, Mathf.CeilToInt(comprimentoTotal * escalaZ * frequencia) + 2);
            float[] grade = new float[gradeLargura * gradeAltura];
            for (int gz = 0; gz < gradeAltura; gz++)
                for (int gx = 0; gx < gradeLargura; gx++)
                    grade[gz * gradeLargura + gx] = Hash(gx, gz, semente + o * 131);

            for (int py = 0; py < altura; py++)
            {
                float vGrade = py / (float)(altura - 1) * (gradeAltura - 1);
                for (int px = 0; px < largura; px++)
                {
                    float uGrade = px / (float)(largura - 1) * (gradeLargura - 1);
                    campo[py * largura + px] += AmostrarCampo(grade, gradeLargura, gradeAltura, uGrade, vGrade) * amplitude;
                }

                if ((py & 31) == 0 && TrechoEstourou(inicioTrecho))
                {
                    aoProgredir?.Invoke(
                        (o + (float)py / altura) / oitavas,
                        "Misturando as cores do bioma...");
                    yield return null;
                    inicioTrecho = Time.realtimeSinceStartup;
                }
            }
            normalizar += amplitude;
            amplitude *= 0.5f;
            frequencia *= 2.03f;
        }
        if (normalizar > 0f)
            for (int i = 0; i < campo.Length; i++) campo[i] /= normalizar;
        aoProgredir?.Invoke(1f, "Misturando as cores do bioma...");
        aoConcluir?.Invoke(campo);
    }

    // Mesma amostragem, com índices/pesos já calculados (ver textura do
    // chão, onde 7 campos compartilham a coordenada do pixel).
    private static float AmostrarCampoPre(float[] campo, int largura,
        int x0, int y0, float sx, float sy)
    {
        float a = campo[y0 * largura + x0];
        float b = campo[y0 * largura + x0 + 1];
        float c = campo[(y0 + 1) * largura + x0];
        float d = campo[(y0 + 1) * largura + x0 + 1];
        return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
    }

    // Amostragem bilinear de um campo (coordenadas em pixels do campo).
    private static float AmostrarCampo(float[] campo, int largura, int altura, float u, float v)
    {
        int x0 = Mathf.Clamp(Mathf.FloorToInt(u), 0, largura - 2);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(v), 0, altura - 2);
        float fx = Mathf.Clamp01(u - x0);
        float fy = Mathf.Clamp01(v - y0);
        float sx = fx * fx * (3f - 2f * fx);
        float sy = fy * fy * (3f - 2f * fy);
        float a = campo[y0 * largura + x0];
        float b = campo[y0 * largura + x0 + 1];
        float c = campo[(y0 + 1) * largura + x0];
        float d = campo[(y0 + 1) * largura + x0 + 1];
        return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
    }

    // Pedras (sombra projetada + brilho) e tufos de mato carimbados na
    // textura, longe das estradas e das casinhas. Posições determinísticas.
    private static IEnumerator CarimbarPedrasETufosRotina(
        Color[] pixels, int texLargura, int texAltura, float larguraTotal, float comprimentoTotal,
        int semente, List<Vector2[]> trechos, float meiaLargura, List<Vector3> casinhas,
        Color corTufo, Color corAglomerado, float fator, int indiceMapa)
    {
        float inicioTrecho = Time.realtimeSinceStartup;
        float pixelsPorMetro = texLargura / larguraTotal;
        int qtdPedras = Mathf.RoundToInt(170f * fator);
        // Lua/Cratera não têm mato: tufos viram poeira/brasa bem mais raros.
        int qtdTufos = Mathf.RoundToInt((indiceMapa == 2 || indiceMapa == 4 ? 160f : 750f) * fator);

        for (int i = 0; i < qtdPedras + qtdTufos; i++)
        {
            // Fatiado para a tela de carregamento (checagem no topo,
            // antes dos continue, para nunca pular o respiro).
            if ((i & 47) == 0 && i > 0 && TrechoEstourou(inicioTrecho))
            {
                yield return null;
                inicioTrecho = Time.realtimeSinceStartup;
            }

            bool pedra = i < qtdPedras;
            float mundoX = (Hash(i, 71, semente + 5151) - 0.5f) * (larguraTotal - 8f);
            float mundoZ = (Hash(73, i, semente + 6161) - 0.5f) * (comprimentoTotal - 8f);
            Vector2 ponto = new Vector2(mundoX, mundoZ);
            if (trechos.Count > 0 && DistanciaAteEstrada(ponto, trechos, out _, null) < meiaLargura + 1.6f) continue;
            bool pertoCasinha = false;
            foreach (Vector3 casinha in casinhas)
                if (Vector2.Distance(ponto, new Vector2(casinha.x, casinha.z)) < 10f) { pertoCasinha = true; break; }
            if (pertoCasinha) continue;

            float centroX = (mundoX / larguraTotal + 0.5f) * (texLargura - 1);
            float centroY = (mundoZ / comprimentoTotal + 0.5f) * (texAltura - 1);
            float raioMetros = pedra
                ? 0.16f + Hash(i, 79, semente + 7171) * 0.42f
                : 0.30f + Hash(i, 79, semente + 7171) * 0.62f;
            float raioX = Mathf.Max(1.2f, raioMetros * pixelsPorMetro);
            float raioY = raioX * 0.68f;

            if (pedra)
            {
                float tom = 0.40f + Hash(i, 83, semente + 8181) * 0.16f;
                Color corPedra = new Color(tom, tom * 0.97f, tom * 0.90f);
                CarimbarElipse(pixels, texLargura, texAltura, centroX + raioX * 0.35f, centroY - raioY * 0.45f,
                               raioX, raioY, new Color(0.10f, 0.12f, 0.06f), 0.38f);
                CarimbarElipse(pixels, texLargura, texAltura, centroX, centroY, raioX, raioY, corPedra, 0.95f);
                CarimbarElipse(pixels, texLargura, texAltura, centroX - raioX * 0.22f, centroY + raioY * 0.28f,
                               raioX * 0.45f, raioY * 0.38f, corPedra * 1.32f, 0.85f);
            }
            else
            {
                CarimbarElipse(pixels, texLargura, texAltura, centroX + raioX * 0.25f, centroY - raioY * 0.35f,
                               raioX, raioY, new Color(0.10f, 0.14f, 0.06f), 0.30f);
                CarimbarElipse(pixels, texLargura, texAltura, centroX, centroY, raioX, raioY, corAglomerado, 0.42f);
                for (int j = 0; j < 6; j++)
                {
                    float pontaX = centroX + (Hash(i * 7 + j, 89, semente + 9191) - 0.5f) * raioX * 1.5f;
                    float pontaY = centroY + (Hash(97, i * 7 + j, semente + 9292) - 0.5f) * raioY * 1.5f;
                    CarimbarElipse(pixels, texLargura, texAltura, pontaX, pontaY,
                                   Mathf.Max(1f, raioX * 0.16f), Mathf.Max(1f, raioY * 0.16f), corTufo, 0.65f);
                }
            }
        }
    }

    // Fissuras de lava da Cratera: passeios aleatórios com núcleo claro e
    // halo de brasa, longe das estradas e das casinhas.
    private static void CarimbarFissurasLava(
        Color[] pixels, int texLargura, int texAltura, float larguraTotal, float comprimentoTotal,
        int semente, List<Vector2[]> trechos, float meiaLargura, List<Vector3> casinhas, float fator)
    {
        float pixelsPorMetro = texLargura / larguraTotal;
        int qtd = Mathf.RoundToInt(26f * fator);
        for (int i = 0; i < qtd; i++)
        {
            float mundoX = (Hash(i, 101, semente + 3131) - 0.5f) * (larguraTotal - 16f);
            float mundoZ = (Hash(103, i, semente + 4141) - 0.5f) * (comprimentoTotal - 16f);
            Vector2 ponto = new Vector2(mundoX, mundoZ);
            if (trechos.Count > 0 && DistanciaAteEstrada(ponto, trechos, out _, null) < meiaLargura + 3f) continue;
            bool pertoCasinha = false;
            foreach (Vector3 casinha in casinhas)
                if (Vector2.Distance(ponto, new Vector2(casinha.x, casinha.z)) < 13f) { pertoCasinha = true; break; }
            if (pertoCasinha) continue;

            float px = (mundoX / larguraTotal + 0.5f) * (texLargura - 1);
            float py = (mundoZ / comprimentoTotal + 0.5f) * (texAltura - 1);
            float angulo = Hash(i, 107, semente + 5151) * 6.283f;
            for (int passo = 0; passo < 28; passo++)
            {
                angulo += (Hash(i * 31 + passo, 109, semente + 6161) - 0.5f) * 0.8f;
                px += Mathf.Cos(angulo) * pixelsPorMetro * 1.6f;
                py += Mathf.Sin(angulo) * pixelsPorMetro * 1.6f;
                Vector2 pontoPasso = new Vector2(
                    (px / (texLargura - 1) - 0.5f) * larguraTotal,
                    (py / (texAltura - 1) - 0.5f) * comprimentoTotal);
                if (trechos.Count > 0 && DistanciaAteEstrada(pontoPasso, trechos, out _, null) < meiaLargura + 1.2f) break;
                bool entrouCasinha = false;
                foreach (Vector3 casinha in casinhas)
                    if (Vector2.Distance(pontoPasso, new Vector2(casinha.x, casinha.z)) < 11f) { entrouCasinha = true; break; }
                if (entrouCasinha) break;
                CarimbarElipse(pixels, texLargura, texAltura, px, py,
                               Mathf.Max(1.6f, pixelsPorMetro * 0.30f), Mathf.Max(1.6f, pixelsPorMetro * 0.30f),
                               new Color(1f, 0.43f, 0.10f), 0.55f);
                CarimbarElipse(pixels, texLargura, texAltura, px, py,
                               Mathf.Max(0.9f, pixelsPorMetro * 0.13f), Mathf.Max(0.9f, pixelsPorMetro * 0.13f),
                               new Color(1f, 0.75f, 0.28f), 0.90f);
            }
        }
    }

    // Elipse com borda suave misturada nos pixels da textura.
    private static void CarimbarElipse(Color[] pixels, int texLargura, int texAltura,
                                       float centroX, float centroY, float raioX, float raioY,
                                       Color cor, float alfa)
    {
        int x0 = Mathf.Max(0, Mathf.FloorToInt(centroX - raioX - 1f));
        int x1 = Mathf.Min(texLargura - 1, Mathf.CeilToInt(centroX + raioX + 1f));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(centroY - raioY - 1f));
        int y1 = Mathf.Min(texAltura - 1, Mathf.CeilToInt(centroY + raioY + 1f));
        for (int py = y0; py <= y1; py++)
        {
            float dy = (py - centroY) / raioY;
            for (int px = x0; px <= x1; px++)
            {
                float dx = (px - centroX) / raioX;
                float d2 = dx * dx + dy * dy;
                if (d2 >= 1.2f) continue;
                float peso = alfa * Mathf.Clamp01((1.1f - Mathf.Sqrt(d2)) * 2.2f);
                int indice = py * texLargura + px;
                pixels[indice] = Color.Lerp(pixels[indice], cor, peso);
            }
        }
    }

    // Cores de detalhe por bioma: terra batida, cratera, tufo e quantas crateras.
    private static void CoresDetalheBioma(int indiceMapa, out Color terra, out Color terraEscura,
                                          out Color cratera, out Color bordaCratera, out Color tufo, out int qtdCrateras)
    {
        switch (indiceMapa)
        {
            case 1: // Deserto: terra avermelhada, crateras de areia
                terra = new Color(0.66f, 0.48f, 0.30f);
                terraEscura = new Color(0.52f, 0.36f, 0.22f);
                cratera = new Color(0.58f, 0.42f, 0.26f);
                bordaCratera = new Color(0.84f, 0.66f, 0.42f);
                tufo = new Color(0.55f, 0.52f, 0.30f);
                qtdCrateras = 5;
                break;
            case 2: // Lua: regolito escuro, muitas crateras
                terra = new Color(0.40f, 0.42f, 0.48f);
                terraEscura = new Color(0.30f, 0.32f, 0.38f);
                cratera = new Color(0.26f, 0.28f, 0.34f);
                bordaCratera = new Color(0.68f, 0.70f, 0.78f);
                tufo = new Color(0.78f, 0.80f, 0.86f);
                qtdCrateras = 16;
                break;
            case 3: // Pântano: lama marrom, poças escuras
                terra = new Color(0.42f, 0.34f, 0.22f);
                terraEscura = new Color(0.30f, 0.24f, 0.15f);
                cratera = new Color(0.16f, 0.22f, 0.18f);
                bordaCratera = new Color(0.36f, 0.40f, 0.26f);
                tufo = new Color(0.55f, 0.68f, 0.36f);
                qtdCrateras = 5;
                break;
            case 4: // Cratera: cinza vulcânica, miolo avermelhado
                terra = new Color(0.36f, 0.26f, 0.22f);
                terraEscura = new Color(0.24f, 0.17f, 0.15f);
                cratera = new Color(0.30f, 0.14f, 0.10f);
                bordaCratera = new Color(0.58f, 0.40f, 0.32f);
                tufo = new Color(0.85f, 0.45f, 0.22f);
                qtdCrateras = 10;
                break;
            default: // 0 Planície: terra batida marrom, grama viva
                terra = new Color(0.44f, 0.34f, 0.24f);
                terraEscura = new Color(0.30f, 0.21f, 0.13f);
                cratera = new Color(0.36f, 0.27f, 0.19f);
                bordaCratera = new Color(0.62f, 0.50f, 0.36f);
                tufo = new Color(0.52f, 0.65f, 0.32f);
                qtdCrateras = 7;
                break;
        }
    }

    private static void PaletaBioma(int indiceMapa, out Color baixa, out Color media,
                                    out Color alta, out Color estrada, out Color rocha)
    {
        switch (indiceMapa)
        {
            case 1: // Deserto
                baixa = new Color(0.72f, 0.56f, 0.36f);
                media = new Color(0.80f, 0.64f, 0.42f);
                alta = new Color(0.62f, 0.46f, 0.31f);
                estrada = new Color(0.50f, 0.40f, 0.28f);
                rocha = new Color(0.58f, 0.40f, 0.26f);
                break;
            case 2: // Base Lunar
                baixa = new Color(0.40f, 0.42f, 0.48f);
                media = new Color(0.52f, 0.54f, 0.60f);
                alta = new Color(0.68f, 0.70f, 0.76f);
                estrada = new Color(0.27f, 0.29f, 0.35f);
                rocha = new Color(0.34f, 0.37f, 0.44f);
                break;
            case 3: // Pântano
                baixa = new Color(0.19f, 0.29f, 0.20f);
                media = new Color(0.28f, 0.39f, 0.24f);
                alta = new Color(0.40f, 0.46f, 0.30f);
                estrada = new Color(0.34f, 0.27f, 0.18f);
                rocha = new Color(0.30f, 0.34f, 0.28f);
                break;
            case 4: // Cratera (vulcânico)
                baixa = new Color(0.27f, 0.20f, 0.18f);
                media = new Color(0.38f, 0.27f, 0.22f);
                alta = new Color(0.52f, 0.38f, 0.30f);
                estrada = new Color(0.19f, 0.16f, 0.15f);
                rocha = new Color(0.22f, 0.17f, 0.16f);
                break;
            default: // 0 Planície: grama rica da referência, asfalto escuro
                baixa = new Color(0.10f, 0.27f, 0.09f);
                media = new Color(0.17f, 0.40f, 0.13f);
                alta = new Color(0.30f, 0.50f, 0.18f);
                estrada = new Color(0.205f, 0.205f, 0.215f);
                rocha = new Color(0.47f, 0.45f, 0.41f);
                break;
        }
    }

    // Textura da fita da estrada (repete a cada 9 m), segunda passada de
    // realismo: asfalto com grão fino e agregados, rachaduras desenhadas em
    // passeio aleatório, manchas de óleo/remendos, faixas brancas gastas com
    // falhas, poeira e terra invadindo as bordas irregulares. Deserto/Pântano
    // viram estrada de terra com trilhos de pneu e faixa central de mato ralo.
    // 512x512 na qualidade Média/Alta, 256x256 na Baixa.
    // Fatiada por linhas para a tela de carregamento (progresso:
    // pintura 0–0,9, rachaduras/envio 0,9–1).
    private static IEnumerator CriarMaterialEstradaRotina(
        int indiceMapa,
        System.Action<float, string> aoProgredir,
        System.Action<Material, Material> aoConcluir)
    {
        float inicioTrecho = Time.realtimeSinceStartup;
        PaletaBioma(indiceMapa, out _, out _, out _, out Color corEstrada, out _);
        CoresDetalheBioma(indiceMapa, out Color corTerra, out Color corTerraEscura,
                          out _, out _, out Color corTufo, out _);
        // 26/12 (3 melhorias): Mapa 1 com ASFALTO e faixa
        // (referencia); outros biomas seguem terra fotografica.
        bool asfalto = indiceMapa == 0 || indiceMapa == 2 || indiceMapa == 4; // v31 Lua/Cratera: placas

        // Estrada de quadradinhos (placas/tiles, pedido 19/12): a
        // textura externa Chao_Estrada*.jpg saiu de cena — era o
        // chão branco da foto. Agora a fita é sempre gerada por
        // código em placas quadradas com junta escura, no tom do
        // bioma, repetindo a cada 9 m.
        int qualidade = Mathf.Clamp(OpcoesOrbit.qualidadeGrafica, 0, 2);
        // Estrada v3 (foto 21/12: fita lisa de borda dura): textura
        // maior, RGBA p/ a borda dissolver no acostamento/grama.
        int largura = qualidade >= 1 ? 1024 : 512;
        int altura = largura;
        Texture2D textura = new Texture2D(largura, altura, TextureFormat.RGBA32, true);
        textura.name = "Textura_Estrada_Mapa" + (indiceMapa + 1);
        textura.wrapMode = TextureWrapMode.Repeat;
        textura.anisoLevel = 16;

        // v4: estrada fotografica de terra (sulcos escuros + mato
        // no centro, referencia 21/12) se o arquivo existir; sem
        // ele, fica a gerada por codigo. Deserto/Pantano reaproveitam
        // a da Planicie tingida pelo bioma no material.
        Color[] pixelsEstradaExterna = null;
        int estradaExtLargura = 0, estradaExtAltura = 0;
        if (!asfalto)
        {
            pixelsEstradaExterna = CarregarPixelsTexturaExterna(
                "Modelos3D/Texturas/Estrada/Estrada_" + NomeBiomaTextura(indiceMapa),
                out estradaExtLargura, out estradaExtAltura);
            if (pixelsEstradaExterna == null && indiceMapa != 0)
                pixelsEstradaExterna = CarregarPixelsTexturaExterna(
                    "Modelos3D/Texturas/Estrada/Estrada_Planicie",
                    out estradaExtLargura, out estradaExtAltura);
        }
        Color faixa = new Color(0.94f, 0.93f, 0.88f); // v29 faixa branca legivel de longe
        Color[] pixels = new Color[largura * altura];
        float[] relevoEstrada = new float[largura * altura];
        float[] brilhoEstrada = new float[largura * altura]; // smoothness por pixel
        for (int py = 0; py < altura; py++)
        {
            float v = py / (float)altura; // ao longo da estrada
            for (int px = 0; px < largura; px++)
            {
                float u = px / (float)largura; // 0 e 1 = bordas, 0.5 = centro
                float grao = Hash(px, py, 20240 + indiceMapa);
                float meso = 0.65f * RuidoPeriodicoXY(u * 8f, v * 8f, 8, 8, 606 + indiceMapa)
                           + 0.35f * RuidoPeriodicoXY(u * 20f, v * 20f, 20, 20, 616 + indiceMapa);
                float micro = 0.6f * RuidoPeriodicoXY(u * 48f, v * 48f, 48, 48, 707 + indiceMapa)
                            + 0.4f * RuidoPeriodicoXY(u * 110f, v * 110f, 110, 110, 717 + indiceMapa);
                float manchaGrande = RuidoPeriodicoXY(u * 4f, v * 4f, 4, 4, 727 + indiceMapa);

                Color corBaseEstrada = asfalto
                    ? indiceMapa == 2 ? new Color(0.34f, 0.35f, 0.39f) // placa lunar clara c/ poeira
                    : indiceMapa == 4 ? new Color(0.22f, 0.19f, 0.18f) // basalto vulcanico
                    : new Color(0.26f, 0.27f, 0.29f) // v29 asfalto cinza claro (preto na foto v28)
                    : Color.Lerp(corTerraEscura, corTerra, 0.55f); // terra batida
                Color cor = corBaseEstrada * (asfalto ? 0.88f + meso * 0.24f : 0.74f + meso * 0.52f);
                cor *= asfalto ? 0.92f + manchaGrande * 0.16f : 0.80f + manchaGrande * 0.42f;
                cor *= asfalto ? 0.94f + micro * 0.12f : 0.88f + micro * 0.26f;
                cor *= 0.95f + grao * 0.10f;
                brilhoEstrada[py * largura + px] = asfalto ? 0.20f : 0.06f;

                // Quadradinhos (so asfalto Lua/Cratera): 2 placas na largura
                // de cada repetição (placa ~2,5 x 2,25 m), cada uma com
                // tom próprio, junta escura entre elas e borda clara
                // fina no topo da placa (leitura de tile de perto e de
                // longe, sem virar chão branco liso).
                if (asfalto && indiceMapa != 0)
                {
                    int placaX = u < 0.5f ? 0 : 1;
                    int placaY = Mathf.Min(3, (int)(v * 4f));
                    float tomPlaca = 0.86f + Hash(placaX * 37 + 11,
                        placaY * 53 + 7, 5150 + indiceMapa) * 0.30f;
                    cor *= tomPlaca;
                    float juntaU = Mathf.Min(Mathf.Abs(u - 0.5f),
                        Mathf.Min(u, 1f - u));
                    float fv = v * 4f - placaY;
                    float juntaV = Mathf.Min(fv, 1f - fv) * 0.25f;
                    float junta = Mathf.Min(juntaU, juntaV);
                    if (junta < 0.016f)
                    {
                        cor = Color.Lerp(cor, corEstrada * 0.38f,
                            1f - junta / 0.016f);
                        relevoEstrada[py * largura + px] -= 0.55f * (1f - junta / 0.016f);
                    }
                    else if (junta < 0.030f)
                        cor *= 1.10f;
                    // Poeira lunar / cinza vulcanica depositada nas placas.
                    float deposito = Mathf.SmoothStep(0.52f, 0.86f, meso);
                    cor = Color.Lerp(cor, indiceMapa == 2
                        ? new Color(0.62f, 0.64f, 0.70f)
                        : new Color(0.50f, 0.40f, 0.33f), deposito * 0.42f);
                }

                if (asfalto)
                {
                    // Agregados: pedrinhas claras e escuras do asfalto.
                    float agregado = Hash(px + 401, py + 809, 30330 + indiceMapa);
                    if (agregado > 0.985f) cor *= 1.65f;
                    else if (agregado < 0.010f) cor *= 0.55f;
                    // Manchas de óleo e remendos mais escuros.
                    float oleo = Mathf.SmoothStep(0.62f, 0.86f, RuidoFbm(u * 6f, v * 6f, 909 + indiceMapa, 3));
                    cor *= 1f - oleo * 0.34f;
                    brilhoEstrada[py * largura + px] += oleo * 0.30f;
                    float remendo = Mathf.SmoothStep(0.66f, 0.72f, RuidoFbm(u * 4f, v * 4f, 111 + indiceMapa, 2));
                    cor = Color.Lerp(cor, corEstrada * 0.78f, remendo * 0.35f);

                    // Faixas brancas gastas: erosão por ruído fino (o
                    // ruído só é calculado onde a faixa existe).
                    // Faixa branca continua nas bordas + tracejado
                    // amarelo no centro (referencia 26/12).
                    bool faixaBorda = (u > 0.050f && u < 0.115f)
                                   || (u > 0.885f && u < 0.950f);
                    bool tracejado = indiceMapa == 0 && u > 0.462f && u < 0.538f && v > 0.05f && v < 0.46f; // amarelo so Mapa 1
                    // Trilho polido escuro onde o pneu passa.
                    float trilhoAsfalto =
                        Mathf.Exp(-Mathf.Pow((u - 0.29f) / 0.075f, 2f)) +
                        Mathf.Exp(-Mathf.Pow((u - 0.71f) / 0.075f, 2f));
                    cor *= 1f - Mathf.Clamp01(trilhoAsfalto) * 0.16f;
                    brilhoEstrada[py * largura + px] +=
                        Mathf.Clamp01(trilhoAsfalto) * 0.14f;
                    if (faixaBorda || tracejado)
                    {
                        float desgaste = 0.60f + 0.40f * Mathf.Clamp01((RuidoFbm(u * 90f, v * 90f, 313 + indiceMapa, 2) - 0.16f) * 2.4f);
                        cor = Color.Lerp(cor, tracejado ? new Color(0.96f, 0.73f, 0.15f) : faixa, 0.96f * desgaste);
                    }
                }
                else
                {
                    // Estrada de terra igual foto 2 (20/12): barro marrom
                    // escuro, sulcos de pneu/esteira ondulando (nao retos),
                    // lama, centro com mato ralo. Nada de faixa branca.
                    float ondula = (RuidoFbm(v * 7f, 3.7f, 818 + indiceMapa, 2) - 0.5f) * 0.07f;
                    float c1 = 0.29f + ondula;
                    float c2 = 0.71f + ondula;
                    float trilho = Mathf.Exp(-Mathf.Pow((u - c1) / 0.055f, 2f)) +
                                   Mathf.Exp(-Mathf.Pow((u - c2) / 0.055f, 2f));
                    float trilhoFora = Mathf.Exp(-Mathf.Pow((u - (c1 - 0.13f)) / 0.045f, 2f)) +
                                        Mathf.Exp(-Mathf.Pow((u - (c2 + 0.13f)) / 0.045f, 2f));
                    // Garras do pneu: barras transversais a cada ~28 cm
                    // (repeticao de 14 m = 50 barras, sem emenda).
                    float garra = 0.5f + 0.5f * Mathf.Sin(v * 314.16f + Mathf.Abs(u - 0.5f) * 26f);
                    float lama = Mathf.SmoothStep(0.54f, 0.84f,
                        RuidoPeriodicoXY(u * 5f, v * 5f, 5, 5, 919 + indiceMapa));
                    if (indiceMapa == 1) lama *= 0.35f;      // Deserto: areia seca, pouca lama
                    if (indiceMapa == 3) lama = Mathf.Clamp01(lama * 1.35f); // Pantano: barro molhado
                    cor = Color.Lerp(cor, corTerraEscura * 0.62f, lama * 0.55f);
                    if (indiceMapa == 1) // areia compactada clara (melhoria 21:57)
                        cor = Color.Lerp(cor, new Color(0.86f, 0.68f, 0.44f),
                                         0.34f + Mathf.SmoothStep(0.55f, 0.88f, meso) * 0.34f);
                    if (indiceMapa == 3) // poca rasa brilhando no sulco
                        cor = Color.Lerp(cor, new Color(0.32f, 0.44f, 0.40f),
                                         lama * Mathf.Clamp01(trilho) * 0.35f);
                    cor = Color.Lerp(cor, corTerraEscura * (0.46f + garra * 0.34f), Mathf.Clamp01(trilho) * 0.92f);
                    cor = Color.Lerp(cor, corTerraEscura * 0.66f, Mathf.Clamp01(trilhoFora) * 0.55f);
                    // Bermas claras de terra solta ao lado de cada sulco.
                    float berma = Mathf.Exp(-Mathf.Pow((u - (c1 - 0.085f)) / 0.030f, 2f))
                                + Mathf.Exp(-Mathf.Pow((u - (c1 + 0.085f)) / 0.030f, 2f))
                                + Mathf.Exp(-Mathf.Pow((u - (c2 - 0.085f)) / 0.030f, 2f))
                                + Mathf.Exp(-Mathf.Pow((u - (c2 + 0.085f)) / 0.030f, 2f));
                    cor = Color.Lerp(cor, corTerra * 1.22f, Mathf.Clamp01(berma) * 0.38f * (1f - lama));
                    relevoEstrada[py * largura + px] -= Mathf.Clamp01(trilho) * (1.05f + garra * 0.55f) + lama * 0.30f;
                    relevoEstrada[py * largura + px] += Mathf.Clamp01(berma) * 0.35f;
                    // Sulco polido/lama brilha mais que a terra seca.
                    brilhoEstrada[py * largura + px] += Mathf.Clamp01(trilho) * (0.10f + lama * 0.38f)
                                                      + lama * 0.16f;
                    // Rachaduras de terra seca (linhas de ruido) fora do sulco.
                    float linhaRachadura = Mathf.Abs(
                        RuidoPeriodicoXY(u * 16f, v * 44f, 16, 44, 929 + indiceMapa) - 0.5f) * 2f;
                    float rachaduraTerra = (1f - Mathf.SmoothStep(0.03f, 0.10f, linhaRachadura))
                                         * (1f - lama) * (1f - Mathf.Clamp01(trilho));
                    cor *= 1f - rachaduraTerra * 0.38f;
                    relevoEstrada[py * largura + px] -= rachaduraTerra * 0.40f;
                    // Crista clara de terra solta entre/ao lado dos sulcos.
                    float crista = Mathf.Exp(-Mathf.Pow((u - 0.5f) / 0.10f, 2f));
                    cor = Color.Lerp(cor, corTerra * 1.08f, crista * 0.30f * (1f - lama));
                    float bordaTerra = Mathf.Exp(-Mathf.Pow((Mathf.Min(u, 1f - u) - 0.05f) / 0.035f, 2f));
                    cor = Color.Lerp(cor, corTerraEscura * 0.65f, bordaTerra * 0.65f);
                    float centroMato = Mathf.Exp(-Mathf.Pow((u - 0.5f) / 0.07f, 2f))
                                     * Mathf.SmoothStep(0.48f, 0.78f, meso);
                    cor = Color.Lerp(cor, corTufo * 0.60f, centroMato * 0.72f);
                    // Mato/grama invadindo as bordas de forma irregular.
                    float distBordaMato = Mathf.Min(u, 1f - u)
                        + (RuidoFbm(v * 18f, u * 4f, 626 + indiceMapa, 2) - 0.5f) * 0.10f;
                    float matoBorda = 1f - Mathf.SmoothStep(0.0f, 0.13f, distBordaMato);
                    cor = Color.Lerp(cor, corTufo * (0.55f + micro * 0.35f), matoBorda * 0.75f);
                    // Cascalho: pedrinhas claras/escuras com sombra curta.
                    float pedraCelula = Hash(px * 70 / largura, py * 196 / altura, 40440 + indiceMapa);
                    if (pedraCelula > 0.962f)
                    {
                        cor = Color.Lerp(cor, new Color(0.56f, 0.53f, 0.48f), 0.55f);
                        relevoEstrada[py * largura + px] += 0.30f;
                    }
                    else if (pedraCelula < 0.028f)
                        cor *= 0.74f;
                    float pedraGrande = Hash(px * 26 / largura, py * 72 / altura, 40550 + indiceMapa);
                    if (pedraGrande > 0.972f)
                    {
                        cor = Color.Lerp(cor, new Color(0.50f, 0.47f, 0.43f), 0.80f);
                        relevoEstrada[py * largura + px] += 0.55f;
                    }
                }

                // Terra invadindo as bordas (máscara irregular) + poeira.
                float distanciaBorda = Mathf.Min(u, 1f - u);
                // Longe da borda a invasão é sempre 0: nem calcula o ruído.
                float invasao = distanciaBorda >= 0.20f ? 0f
                    : 1f - Mathf.SmoothStep(0f, 0.13f,
                        distanciaBorda + (RuidoPeriodicoXY(u * 6f, v * 36f, 6, 36, 414 + indiceMapa) - 0.5f) * 0.10f);
                if (invasao > 0f)
                {
                    Color terra = Color.Lerp(corTerraEscura, corTerra, meso) * (0.88f + micro * 0.24f);
                    cor = Color.Lerp(cor, terra, invasao * (asfalto ? 0.30f : 0.90f));
                }
                float poeira = (1f - Mathf.SmoothStep(0.05f, 0.22f, distanciaBorda))
                             * Mathf.SmoothStep(0.45f, 0.75f, meso);
                if (poeira > 0f)
                    cor = Color.Lerp(cor, corTerra, poeira * (asfalto ? 0.12f : 0.32f));

                if (pixelsEstradaExterna != null)
                {
                    // u atravessa a estrada, v repete ao longo dela.
                    Color externaEstrada = AmostrarTexturaRepetida(
                        pixelsEstradaExterna, estradaExtLargura,
                        estradaExtAltura, u, v);
                    if (indiceMapa == 1) // Deserto: areia sobre o barro
                        externaEstrada = Color.Lerp(externaEstrada,
                            new Color(0.78f, 0.60f, 0.38f), 0.45f);
                    else if (indiceMapa == 3) // Pantano: barro molhado escuro
                        externaEstrada *= new Color(0.72f, 0.80f, 0.66f);
                    // v5: contraste p/ o sulco escuro sobreviver ao
                    // mip/distancia, e a foto manda quase sozinha.
                    externaEstrada.r = Mathf.Clamp01((externaEstrada.r - 0.5f) * 1.25f + 0.5f);
                    externaEstrada.g = Mathf.Clamp01((externaEstrada.g - 0.5f) * 1.25f + 0.5f);
                    externaEstrada.b = Mathf.Clamp01((externaEstrada.b - 0.5f) * 1.25f + 0.5f);
                    cor = Color.Lerp(cor, externaEstrada, 0.97f);
                    // Referencia 25/12: sulcos de pneu bem marcados
                    // sobre a foto (a foto sozinha lava no mip).
                    if (!asfalto)
                    {
                        float ondulaFoto = (RuidoFbm(v * 7f, 3.7f,
                            818 + indiceMapa, 2) - 0.5f) * 0.07f;
                        float sulcoFoto =
                            Mathf.Exp(-Mathf.Pow((u - (0.29f + ondulaFoto)) / 0.050f, 2f)) +
                            Mathf.Exp(-Mathf.Pow((u - (0.71f + ondulaFoto)) / 0.050f, 2f));
                        cor = Color.Lerp(cor, corTerraEscura * 0.55f,
                            Mathf.Clamp01(sulcoFoto) * 0.55f);
                        float bermaFoto =
                            Mathf.Exp(-Mathf.Pow((u - (0.205f + ondulaFoto)) / 0.028f, 2f)) +
                            Mathf.Exp(-Mathf.Pow((u - (0.795f + ondulaFoto)) / 0.028f, 2f));
                        cor = Color.Lerp(cor, corTerra * 1.18f,
                            Mathf.Clamp01(bermaFoto) * 0.30f);
                    }
                    float lumEstrada = externaEstrada.r * 0.299f
                        + externaEstrada.g * 0.587f + externaEstrada.b * 0.114f;
                    relevoEstrada[py * largura + px] += (lumEstrada - 0.42f) * 0.9f;
                }
                relevoEstrada[py * largura + px] += micro * 0.45f + meso * 0.25f + grao * 0.20f;
                // Borda dissolve (alfa irregular): nada de faixa
                // recortada sobre a grama (foto 21/12).
                float limiarBorda = asfalto ? 0.012f
                    : 0.05f + RuidoPeriodicoXY(0.5f, v * 28f, 1, 28, 424 + indiceMapa) * 0.07f;
                cor.a = asfalto ? 1f : Mathf.SmoothStep(0f, limiarBorda + 0.045f, distanciaBorda); // asfalto opaco de verdade
                pixels[py * largura + px] = cor;
            }

            if ((py & 15) == 0 && TrechoEstourou(inicioTrecho))
            {
                aoProgredir?.Invoke(0.9f * py / altura,
                    "Asfaltando as estradas...");
                yield return null;
                inicioTrecho = Time.realtimeSinceStartup;
            }
        }
        aoProgredir?.Invoke(0.9f, "Asfaltando as estradas...");

        // Rachaduras do asfalto: passeios aleatórios finos com ramificações,
        // carimbados por cima (com volta no eixo v para repetir sem emenda).
        if (asfalto)
        {
            uint estado = (uint)(1234567 + indiceMapa * 7654321);
            int qtdRachaduras = qualidade >= 1 ? 22 : 12;
            for (int i = 0; i < qtdRachaduras; i++)
            {
                float x = ProximoAleatorio(ref estado) * largura;
                float y = ProximoAleatorio(ref estado) * altura;
                float angulo = ProximoAleatorio(ref estado) * 6.283f;
                int passos = 10 + (int)(ProximoAleatorio(ref estado) * 24f);
                float meioX = x, meioY = y;
                for (int s = 0; s < passos; s++)
                {
                    angulo += (ProximoAleatorio(ref estado) - 0.5f) * 0.9f;
                    x += Mathf.Cos(angulo) * largura * 0.010f;
                    y += Mathf.Sin(angulo) * altura * 0.010f;
                    if (s == passos / 2) { meioX = x; meioY = y; }
                    CarimbarPontoEstrada(pixels, largura, altura, x, y, 0.42f);
                }
                if (ProximoAleatorio(ref estado) < 0.5f)
                {
                    float bx = meioX, by = meioY;
                    float bangulo = angulo + (ProximoAleatorio(ref estado) < 0.5f ? -1f : 1f)
                                  * (0.5f + ProximoAleatorio(ref estado) * 0.6f);
                    int passosRamo = 6 + (int)(ProximoAleatorio(ref estado) * 16f);
                    for (int s = 0; s < passosRamo; s++)
                    {
                        bangulo += (ProximoAleatorio(ref estado) - 0.5f) * 0.8f;
                        bx += Mathf.Cos(bangulo) * largura * 0.008f;
                        by += Mathf.Sin(bangulo) * altura * 0.008f;
                        CarimbarPontoEstrada(pixels, largura, altura, bx, by, 0.34f);
                    }
                }
            }
        }

        // Correcao definitiva da estrada branca (foto 20/12, Mapa 1):
        // a textura gerada ja e marrom escura (media ~86,65,39), mas na
        // foto a fita saiu creme lisa, sem sulco nenhum = textura nao
        // amostrada e o _BaseColor BRANCO virou a cor da estrada.
        // Agora a cor base do material e a propria terra do bioma e a
        // textura e normalizada por ela (pixel / tinta): com textura, o
        // produto e o mesmo barro marrom com sulcos; sem textura, a
        // estrada continua marrom, nunca branca/creme.
        // Com foto externa, tinta branca: dividir a foto pela
        // tinta de terra e multiplicar de volta so lavava o
        // contraste do sulco (foto 21/12, estrada lisa). Sem
        // foto, continua a protecao anti-estrada-branca.
        // v26: no asfalto a tinta NAO e branca. Na foto a
        // fita saia bege/creme larga = textura nao lida e
        // _BaseColor branco virando a cor da rua (mesmo bug
        // da estrada branca de 20/12). Tinta = asfalto
        // escuro e pixels normalizados por ela: com
        // textura o produto e o asfalto com faixa; sem
        // textura a rua continua escura, nunca bege.
        Color tintaEstrada = asfalto
            ? new Color(0.56f, 0.57f, 0.60f) // v29: tinta cinza clara anti-branco; faixa normalizada nao satura no cinza da rua
            : pixelsEstradaExterna != null
            ? Color.white
            : Color.Lerp(corTerra, Color.white, 0.18f);
        if (pixelsEstradaExterna == null)
        {
            // v28: normaliza tambem o asfalto pela tinta
            // cinza; unlit mostra o produto exato pintado.
            for (int i = 0; i < pixels.Length; i++)
            {
                Color p = pixels[i];
                pixels[i] = new Color(
                    Mathf.Clamp01(p.r / Mathf.Max(tintaEstrada.r, 0.05f)),
                    Mathf.Clamp01(p.g / Mathf.Max(tintaEstrada.g, 0.05f)),
                    Mathf.Clamp01(p.b / Mathf.Max(tintaEstrada.b, 0.05f)), p.a);
            }
        }
        textura.filterMode = FilterMode.Bilinear;
        textura.SetPixels(pixels);
        textura.Apply(false, true);

        // v8 (foto 21/12 21:45: grama boa, estrada lisa marrom):
        // mesmo bug do chao v6. A foto era recriada dos pixels
        // lidos via Blit+ReadPixels (valores LINEARES): o
        // contraste em volta de 0,5 esmagava tudo p/ baixo e o
        // SetPixels numa textura sRGB convertia de novo — sulco
        // escuro e mato do centro viravam marrom liso. Correcao
        // igual a do chao v7: foto ORIGINAL de Resources direto
        // no _BaseMap, sem tocar nos pixels. As bordas da foto ja
        // sao grama, entao a fita dissolve na grama do chao sem
        // precisar de alfa. Deserto/Pantano tingem pelo _BaseColor.
        // Os pixels lidos servem so p/ o normal (relevo relativo,
        // sem cor). Sem foto, fica a textura gerada por codigo.
        Texture2D texturaFotoEstrada = null;
        Texture2D normalFotoEstrada = null;
        Color tintaFotoEstrada = Color.white;
        if (pixelsEstradaExterna != null)
        {
            texturaFotoEstrada = Resources.Load<Texture2D>(
                "Modelos3D/Texturas/Estrada/Estrada_"
                + NomeBiomaTextura(indiceMapa));
            if (texturaFotoEstrada == null && indiceMapa != 0)
                texturaFotoEstrada = Resources.Load<Texture2D>(
                    "Modelos3D/Texturas/Estrada/Estrada_Planicie");
            if (texturaFotoEstrada != null)
            {
                texturaFotoEstrada.wrapMode = TextureWrapMode.Repeat;
                texturaFotoEstrada.anisoLevel = 8;
                if (indiceMapa == 1) // Deserto: areia compactada clara
                    tintaFotoEstrada = new Color(1.12f, 1.04f, 0.90f); // melhoria 21:57
                else if (indiceMapa == 3) // Pantano: barro molhado escuro
                    tintaFotoEstrada = new Color(0.92f, 1.0f, 0.92f); // v14 foto propria
                else if (indiceMapa == 2) // Lua: poeira cinza azulada
                    tintaFotoEstrada = new Color(0.88f, 0.92f, 1.02f);
                else if (indiceMapa == 4) // Cratera: basalto escuro
                    tintaFotoEstrada = new Color(0.92f, 0.86f, 0.86f);
                float[] relevoFoto = new float[pixelsEstradaExterna.Length];
                for (int i = 0; i < pixelsEstradaExterna.Length; i++)
                {
                    Color pxFoto = pixelsEstradaExterna[i];
                    float lumFoto = pxFoto.r * 0.299f
                        + pxFoto.g * 0.587f + pxFoto.b * 0.114f;
                    // Raiz expande o relevo dos valores lineares
                    // (sulco escuro = fundo, crista clara = alto).
                    relevoFoto[i] = Mathf.Sqrt(Mathf.Clamp01(lumFoto));
                }
                normalFotoEstrada = CriarNormalMap(relevoFoto,
                    estradaExtLargura, estradaExtAltura, 3.2f, true);
                normalFotoEstrada.name =
                    "NormalFoto_Estrada_Mapa" + (indiceMapa + 1);
                Debug.Log("[Orbit] Estrada v10: foto original direta "
                    + texturaFotoEstrada.width + "x"
                    + texturaFotoEstrada.height
                    + " (Mapa " + (indiceMapa + 1) + ")");
            }
        }
        Texture2D texturaEstradaFinal =
            texturaFotoEstrada != null ? texturaFotoEstrada : textura;
        if (!asfalto && texturaFotoEstrada == null)
            Debug.LogWarning("[Orbit] Estrada v10: SEM foto (pixels="
                + (pixelsEstradaExterna != null) + ") usando gerada por codigo com sulcos em geometria");

        // v27: fita de asfalto UNLIT com tinta branca e pixels
        // crus -- na foto v26 a rua saiu PRETA (tinta escura x
        // textura normalizada x luz baixa). Unlit mostra o
        // asfalto cinza com faixa branca/amarela como pintado.
        Shader shader = indiceMapa == 0
            ? Shader.Find("Universal Render Pipeline/Unlit") : null; // v31 placas Lua/Cratera Lit c/ relevo
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader) { name = "Material_Estrada_Mapa" + (indiceMapa + 1) };
        // URP Lit usa _BaseMap; liga todos os nomes + transform 1:1
        // explicito, e a cor base e a tinta de terra (nunca branca
        // na estrada de terra).
        material.mainTexture = texturaEstradaFinal;
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texturaEstradaFinal);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texturaEstradaFinal);
        material.mainTextureScale = Vector2.one;
        material.mainTextureOffset = Vector2.zero;
        if (material.HasProperty("_BaseMap_ST"))
            material.SetVector("_BaseMap_ST", new Vector4(1f, 1f, 0f, 0f));
        Color tintaFinalEstrada = texturaFotoEstrada != null
            ? tintaFotoEstrada : tintaEstrada;
        material.color = tintaFinalEstrada;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tintaFinalEstrada);
        if (material.HasProperty("_Color")) material.SetColor("_Color", tintaFinalEstrada);
        Texture2D normalEstrada = normalFotoEstrada != null
            ? normalFotoEstrada
            : CriarNormalMap(relevoEstrada, largura, altura, 3.1f, true);
        normalEstrada.name = "Normal_Estrada_Mapa" + (indiceMapa + 1);
        // Sem normal/gloss na estrada (26/12 14:42): reflexo
        // especular do ceu sobre normal forte lavava o asfalto
        // escuro em mancha cinza-azulada e a rua sumia.
        // v31: normal/specular da estrada so nos mapas 2-5
        // (sulco/placa com relevo de verdade); Mapa 1 intacto.
        if (indiceMapa != 0 && material.HasProperty("_BumpMap"))
        {
            material.SetTexture("_BumpMap", normalEstrada);
            material.EnableKeyword("_NORMALMAP");
        }
        else if (material.HasProperty("_BumpMap"))
            material.SetTexture("_BumpMap", null);
        if (material.HasProperty("_BumpScale"))
            material.SetFloat("_BumpScale", indiceMapa == 0 ? 0f : 0.55f);
        if (indiceMapa == 0) material.DisableKeyword("_NORMALMAP");
        if (material.HasProperty("_SpecularHighlights"))
            material.SetFloat("_SpecularHighlights", indiceMapa == 0 ? 0f : 1f);
        if (material.HasProperty("_EnvironmentReflections"))
            material.SetFloat("_EnvironmentReflections",
                indiceMapa == 3 ? 1f : 0f);
        // Smoothness por pixel (lama/oleo brilham, terra seca nao):
        // _MetallicGlossMap do URP Lit, R=metalico 0, A=smoothness.
        Texture2D mapaBrilho = new Texture2D(largura, altura, TextureFormat.RGBA32, true);
        mapaBrilho.name = "Brilho_Estrada_Mapa" + (indiceMapa + 1);
        mapaBrilho.wrapMode = TextureWrapMode.Repeat;
        Color[] pixelsBrilho = new Color[largura * altura];
        for (int i = 0; i < pixelsBrilho.Length; i++)
            pixelsBrilho[i] = new Color(0f, 0f, 0f, Mathf.Clamp01(brilhoEstrada[i]));
        mapaBrilho.SetPixels(pixelsBrilho);
        mapaBrilho.Apply(false, true);
        if (texturaFotoEstrada == null && indiceMapa != 0)
        {
            // v31: smoothness por pixel (lama/oleo brilham).
            if (material.HasProperty("_MetallicGlossMap"))
                material.SetTexture("_MetallicGlossMap", mapaBrilho);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 1f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 1f);
        }
        else if (texturaFotoEstrada == null)
        {
            if (material.HasProperty("_MetallicGlossMap"))
                material.SetTexture("_MetallicGlossMap", null);
            material.DisableKeyword("_METALLICSPECGLOSSMAP");
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0f);
        }
        else
        {
            // Foto manda: brilho uniforme de terra seca, sem mapa
            // de gloss na resolucao errada lavando o sulco.
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.08f);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.08f);
        }
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        // v10: dois lados por seguranca (fita fina no chao).
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0f);
        if (texturaFotoEstrada != null)
        {
            // v9: foto JPG e opaca; recorte alfa desligado p/ nao
            // depender de alfa/importacao. Bordas da foto ja sao grama.
            if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", 0f);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 0f);
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = -1;
            texturaFotoEstrada.filterMode = FilterMode.Trilinear;
        }
        else
        {
            // Estrada OPACA (26/12 14:24 "ruas nao da para
            // ver"): recorte alfa + mipmap erode a fita de
            // longe (alfa medio cai abaixo do cutoff no
            // MAPA TODO) e a rua some em manchas. Borda ja
            // vem pintada escura na textura; alfa nao precisa.
            if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", 0f);
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 0f);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 1f);
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Opaque");
            material.renderQueue = -1;
        }
        // Zerar tingimento da fita (26/12 19:38, estrada
        // bege na foto): emissao preta, oclusao/metalico
        // nulos; a cor e SO a textura de asfalto/terra.
        if (material.HasProperty("_EmissionColor"))
            material.SetColor("_EmissionColor", Color.black);
        material.DisableKeyword("_EMISSION");
        if (material.HasProperty("_OcclusionMap"))
            material.SetTexture("_OcclusionMap", null);
        if (material.HasProperty("_DetailAlbedoMap"))
            material.SetTexture("_DetailAlbedoMap", null);
        material.DisableKeyword("_DETAIL_MULX2");
        material.DisableKeyword("_OCCLUSIONMAP");
        // v12: acostamento geometrico removido (v11 saiu cinza/branco
        // liso dos dois lados). A borda da foto ja e grama/terra e
        // dissolve no chao sem faixa lateral.
        Material materialAcostamento = null;
        Debug.Log("[Orbit] Estrada v31: Mapa1 asfalto UNLIT aprovado intacto; Deserto/Pantano terra c/ sulco+brilho, Lua/Cratera placas c/ relevo (Mapa "
            + (indiceMapa + 1) + ")");
        aoProgredir?.Invoke(1f, "Estradas prontas!");
        aoConcluir?.Invoke(material, materialAcostamento);
    }

    // Material transparente do URP Lit (alfa da textura manda).
    private static void TornarTransparente(Material material, int fila)
    {
        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
        if (material.HasProperty("_SrcBlend"))
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (material.HasProperty("_DstBlend"))
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.DisableKeyword("_ALPHATEST_ON");
        material.renderQueue = fila;
    }

    // Recorte alfa (alpha test) do URP Lit: borda irregular sem
    // virar transparente — o transparente lavava os sulcos e
    // brigava na ordenacao com a sombra (foto 21/12 noite).
    private static void TornarRecorteAlfa(Material material)
    {
        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 0f);
        if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", 1f);
        if (material.HasProperty("_Cutoff")) material.SetFloat("_Cutoff", 0.38f);
        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 1f);
        material.EnableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetOverrideTag("RenderType", "TransparentCutout");
        material.renderQueue = 2450;
    }

    // Aleatório determinístico simples (LCG) para as rachaduras.
    private static float ProximoAleatorio(ref uint estado)
    {
        estado = estado * 1664525u + 1013904223u;
        return (estado >> 8) / 16777216f;
    }

    // Ponto escuro de rachadura na textura da estrada (volta nas bordas).
    private static void CarimbarPontoEstrada(Color[] pixels, int largura, int altura,
                                             float x, float y, float alfa)
    {
        int px = ((Mathf.RoundToInt(x) % largura) + largura) % largura;
        int py = ((Mathf.RoundToInt(y) % altura) + altura) % altura;
        int indice = py * largura + px;
        pixels[indice] = Color.Lerp(pixels[indice], new Color(0.07f, 0.07f, 0.08f), alfa);
    }

    // ------------------------------------------------------------------ estradas (faixas no chão)
    // Progresso desta etapa: textura da estrada 0–0,7, fitas e postes
    // de cada trecho 0,7–1 (um respiro por trecho).

    // Relevo especial aprovado: Mapa 5 = cratera afundada de verdade
    // (fundo plano, borda elevada, rua em rampa); Mapa 2 = corte no
    // meio (cânion fundo) atravessável só pela ponte central.
    // Centro do rio seco do canion do Mapa 2 (melhoria 25/12
    // 21:57): faixa clara sinuosa no fundo, mesma curva na
    // pintura do chao e nas rochas 3D do fundo.
    private static float CentroRioSeco(float z)
    {
        return Mathf.Sin(z * 0.055f) * 6f
             + Mathf.Sin(z * 0.021f + 1.7f) * 4f;
    }

    private static float AplicarRelevoEspecial(int indiceMapa, Vector2 ponto, float altura,
        List<Vector2[]> trechos, float larguraEstrada, Vector2 tamanhoMapa)
    {
        float resultado = altura;
        if (indiceMapa == 4)
        {
            float r = ponto.magnitude;
            float perfil;
            // Descida suave e longa (foto 19/12: estava parede/degrau):
            // fundo raso, parede esticada por ~34 m, borda baixa.
            if (r <= 14f) perfil = -2.2f;
            else if (r <= 48f) perfil = Mathf.Lerp(-2.2f, 1.2f, Mathf.SmoothStep(14f, 48f, r));
            else perfil = Mathf.Lerp(1.2f, altura, Mathf.SmoothStep(48f, 62f, r));
            resultado = r < 62f ? perfil : altura;
            // Rua escavada: perto do traçado, a altura segue a rampa
            // (fundo -> borda -> fora), sem degrau na borda.
            if (trechos.Count > 0)
            {
                float dist = DistanciaAteEstrada(ponto, trechos, out _, null);
                float faixa = larguraEstrada * 0.5f + 6f;
                if (dist < faixa && r < 66f)
                {
                    float rampa = r <= 14f ? -2.2f
                        : Mathf.Lerp(-2.2f, Mathf.Max(altura, 0.4f), Mathf.SmoothStep(14f, 58f, r));
                    float peso = 1f - Mathf.SmoothStep(larguraEstrada * 0.5f, faixa, dist);
                    resultado = Mathf.Lerp(resultado, rampa, peso);
                }
            }
        }
        if (indiceMapa == 1)
        {
            // Margens do canion em plato plano nivelado com a
            // ponte (foto 25/12: tirar a descida feia, a terra
            // debaixo da ponte e nivelar o mapa com ela). Perto do
            // corte o chao fica em 1,12, a altura do deck, sem
            // degrau nas pontas; os morros voltam longe do corte.
            float ax = Mathf.Abs(ponto.x);
            if (ax >= CanionParedeX)
            {
                // Plato ate a cerca (foto 25/12 21:55: descida nas
                // estradas ate a ponte): o deserto jogavel inteiro
                // fica no nivel do deck, sem descida nenhuma.
                // Melhoria 21:57: duna SO fora da area jogavel --
                // atras da cerca (limite jogavel = borda - 5,2) o
                // chao sobe em cristas de duna em vez de cair no
                // penhasco de borda, fechando o fundo do mapa
                // atras das pedras/cerca. Cerca, pedras e cactos
                // da borda assentam pela AlturaSolo, entao sobem
                // junto com a duna sem flutuar.
                float cercaX = tamanhoMapa.x * 0.5f - 5.2f;
                float cercaZ = tamanhoMapa.y * 0.5f - 5.2f;
                float foraCerca = Mathf.Max(ax - cercaX,
                    Mathf.Abs(ponto.y) - cercaZ);
                if (foraCerca <= 0f)
                {
                    resultado = PontePlatoY;
                }
                else
                {
                    float subida = Mathf.SmoothStep(0f, 16f, foraCerca);
                    float fase = ponto.x * 0.16f + ponto.y * 0.07f
                        + RuidoFbm(ponto.x * 0.02f, ponto.y * 0.02f,
                            20261226, 3) * 5f;
                    float crista = Mathf.Pow(
                        0.5f + 0.5f * Mathf.Sin(fase), 1.6f);
                    resultado = PontePlatoY
                        + subida * (1.2f + crista * 4.2f);
                }
                // Faixa da entrada cravada no nivel do deck
                // (foto 25/12 item 2: a ponta ainda nao estava no
                // mesmo nivel do mapa). A estrada rebaixava o
                // terreno perto do tracado (altura x 0,55) e a
                // areia da ponta ficava abaixo do deck: aqui,
                // depois de tudo, a margem da ponte fica plana
                // em PonteDeckY de ponta a ponta.
                if (ax <= 52f && Mathf.Abs(ponto.y) <= 14f)
                    resultado = PonteDeckY;
            }
        }
        // Cratera rasa da base sorteada (fundo/borda/entradas) por cima do
        // relevo do bioma.
        resultado = AplicarCraterasBases(ponto, resultado);
        if (indiceMapa == 1)
        {
            // Canion fundo e VAZIO embaixo da ponte: fundo em -5,5,
            // parede curta ate o plato. Nada de aterro encostando
            // no deck nem descida de terra dos lados da ponte.
            float ax = Mathf.Abs(ponto.x);
            if (ax < CanionParedeX)
            {
                float fundo = -2.4f;
                // Parede quase vertical: sem a descida/rampa de
                // terra dos dois lados da ponte (foto 25/12
                // 21:25). Plato plano ate a borda e corte seco
                // para o fundo vazio do canion.
                resultado = ax <= 20.45f ? fundo
                    : Mathf.Lerp(fundo, resultado,
                        Mathf.SmoothStep(20.45f, CanionParedeX, ax));
            }
        }
        return resultado;
    }

    // Rota terrestre com pontos de passagem: ponte do Mapa 2 e
    // cratera da base sorteada. Sem isto a tropa marchava reto, batia na
    // parede do canion / na borda fechada da cratera e ficava
    // agarrada deslizando (fotos 25/12).
    public static Vector3 DestinoTerrestre(Vector3 atual, Vector3 destino)
    {
        // Saindo de dentro da cratera de uma base: primeiro a
        // entrada (frente/direita), depois o resto do caminho --
        // inclusive quando o destino fica do outro lado da ponte.
        if (RotaCrateraBase(atual, destino, true, out Vector3 saidaCratera))
            return saidaCratera;
        if (MapaPonteAtivo &&
            RotaPonte(atual, destino, out Vector3 pontoPonte))
            return pontoPonte;
        if (RotaCrateraBase(atual, destino, false, out Vector3 pontoCratera))
            return pontoCratera;
        return destino;
    }

    // Ponte: entrada alinhada (x = +-31, na pista), pista lateral
    // z = +-4,2 atravessando inteira e saida alinhada do outro
    // lado. Posto do meio: entra pela pista e so no fim vira para
    // o posto, sem passar por cima das torres neutras dos cantos.
    private static bool RotaPonte(Vector3 atual, Vector3 destino,
        out Vector3 ponto)
    {
        ponto = destino;
        float pista = (Mathf.Abs(atual.z) > 1f
            ? Mathf.Sign(atual.z)
            : (destino.z >= 0f ? 1f : -1f)) * PontePistaZ;
        bool destinoCentro = new Vector2(destino.x, destino.z).magnitude < 7f;
        bool atualNaPonte = Mathf.Abs(atual.x) <= PonteMeioComprimento &&
                            Mathf.Abs(atual.z) <= PonteMeiaLargura;
        int ladoAtual = atual.x < -CanionParedeX ? -1
            : atual.x > CanionParedeX ? 1 : 0;
        int ladoDestino = destino.x < -CanionParedeX ? -1
            : destino.x > CanionParedeX ? 1 : 0;

        if (destinoCentro)
        {
            if (atualNaPonte && Mathf.Abs(atual.x) <= 9f)
                return false; // ja na ponte, perto do posto: direto
            float sinal = atual.x >= 0f ? 1f : -1f;
            if (!atualNaPonte)
            {
                Vector3 entrada = new Vector3(
                    sinal * PonteEntradaX, atual.y, pista);
                bool jaPassouEntrada = sinal < 0f
                    ? atual.x > -PonteEntradaX + 2f
                    : atual.x < PonteEntradaX - 2f;
                if (!jaPassouEntrada && DistXZ(atual, entrada) > 2f)
                {
                    ponto = entrada;
                    return true;
                }
            }
            ponto = new Vector3(sinal * 9f, atual.y, pista);
            return true;
        }

        bool cruza = ladoAtual != 0 && ladoDestino != 0 &&
                     ladoAtual != ladoDestino;
        bool destinoNoCanion = ladoDestino == 0 && !atualNaPonte &&
                               Mathf.Abs(destino.z) > PonteMeiaLargura;
        if (!cruza && !destinoNoCanion && !atualNaPonte)
            return false;
        if (atualNaPonte && ladoDestino == 0 && !destinoNoCanion)
            return false; // destino e na propria ponte

        // Presa no fundo do canion (solta/empurrada para la): sai
        // pela margem mais perto, na altura z em que esta, antes
        // de pensar em entrada da ponte.
        if (!atualNaPonte && ladoAtual == 0 &&
            Mathf.Abs(atual.z) > PonteGradeZ)
        {
            float sinalMargem = atual.x >= 0f ? 1f : -1f;
            ponto = new Vector3(sinalMargem * (CanionParedeX + 3f),
                atual.y, atual.z);
            return true;
        }

        float sinalOrigem = ladoAtual != 0 ? ladoAtual
            : (atual.x >= 0f ? 1f : -1f);
        // 1) Alinha na entrada do lado de onde veio.
        if (!atualNaPonte && ladoAtual != 0)
        {
            Vector3 entrada = new Vector3(
                sinalOrigem * PonteEntradaX, atual.y, pista);
            bool jaPassouEntrada = sinalOrigem < 0f
                ? atual.x > -PonteEntradaX + 2f
                : atual.x < PonteEntradaX - 2f;
            if (!jaPassouEntrada && DistXZ(atual, entrada) > 2f)
            {
                ponto = entrada;
                return true;
            }
        }
        // 2) Atravessa pela pista ate a saida alinhada do outro
        // lado (ou ate a margem do destino no canion).
        // Saida e o lado do DESTINO (nao o oposto da origem: no
        // meio da ponte a origem "vira" de lado e a tropa voltava
        // para tras, agarrada no posto do meio).
        float sinalSaida = ladoDestino != 0 ? ladoDestino
            : (destino.x >= 0f ? 1f : -1f);
        Vector3 saida = new Vector3(
            sinalSaida * PonteEntradaX, atual.y, pista);
        bool jaSaiu = sinalSaida < 0f
            ? atual.x < -PonteEntradaX + 2f
            : atual.x > PonteEntradaX - 2f;
        if (!jaSaiu)
        {
            ponto = saida;
            return true;
        }
        return false;
    }

    private static float DistXZ(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // Cratera da base: entrar/sair so pelas entradas da frente e
    // da direita; caminho que passaria por cima da cratera contorna
    // pela borda. soSaida = true trata apenas quem esta dentro
    // (prioridade sobre a rota da ponte).
    private static bool RotaCrateraBase(Vector3 atual, Vector3 destino,
        bool soSaida, out Vector3 ponto)
    {
        ponto = destino;
        Vector2 a = new Vector2(atual.x, atual.z);
        Vector2 d = new Vector2(destino.x, destino.z);
        foreach (BaseCratera cratera in craterasBases)
        {
            float distAtual = Vector2.Distance(a, cratera.centro);
            float distDestino = Vector2.Distance(d, cratera.centro);
            // Parede mais larga p/ lados/frente: dentro/fora pelo
            // raio da crista na direcao de cada um, nao pelo raio
            // fixo antigo (o ponto de saida ficava dentro da
            // parede nova).
            Vector2 dirAtual = distAtual > 0.01f
                ? (a - cratera.centro) / distAtual : cratera.frente;
            Vector2 dirDestino = distDestino > 0.01f
                ? (d - cratera.centro) / distDestino : cratera.frente;
            bool atualDentro = distAtual <
                RaioCristaCratera(cratera, dirAtual) - 2.0f;
            bool destinoDentro = distDestino <
                RaioCristaCratera(cratera, dirDestino) - 2.0f;
            bool atualFora = distAtual >
                RaioCristaCratera(cratera, dirAtual) + 0.6f;
            bool destinoFora = distDestino >
                RaioCristaCratera(cratera, dirDestino) + 0.6f;

            if (atualDentro && destinoFora)
            {
                Vector2 entrada = MelhorEntradaCratera(cratera, a, d);
                Vector2 dentro = cratera.centro +
                    entrada * (cratera.raio - 1.8f);
                Vector2 fora = cratera.centro + entrada *
                    (RaioCristaCratera(cratera, entrada) + 1.7f);
                ponto = Vector2.Distance(a, dentro) > 1.8f &&
                        distAtual < cratera.raio - 2.2f
                    ? new Vector3(dentro.x, atual.y, dentro.y)
                    : new Vector3(fora.x, atual.y, fora.y);
                return true;
            }
            if (soSaida) continue;
            if (atualFora && destinoDentro)
            {
                Vector2 entrada = MelhorEntradaCratera(cratera, a, d);
                Vector2 fora = cratera.centro + entrada *
                    (RaioCristaCratera(cratera, entrada) + 1.7f);
                Vector2 dentro = cratera.centro +
                    entrada * (cratera.raio - 1.8f);
                ponto = Vector2.Distance(a, fora) > 1.8f
                    ? new Vector3(fora.x, atual.y, fora.y)
                    : new Vector3(dentro.x, atual.y, dentro.y);
                return true;
            }
            if (atualFora && destinoFora &&
                SegmentoPassaPerto(a, d, cratera.centro,
                    RaioCristaCratera(cratera, dirAtual) + 0.8f))
            {
                // Contorna pela borda em passos angulares, sem
                // cortar por cima da cratera fechada.
                Vector2 relAtual = a - cratera.centro;
                Vector2 relDestino = d - cratera.centro;
                float anguloAtual = Mathf.Atan2(relAtual.y, relAtual.x);
                float cruzamento = relAtual.x * relDestino.y -
                                   relAtual.y * relDestino.x;
                float passoAngular = distAtual > cratera.raio + 6f
                    ? 0f
                    : (cruzamento >= 0f ? 0.72f : -0.72f);
                float angulo = anguloAtual + passoAngular;
                Vector2 dirContorno = new Vector2(
                    Mathf.Cos(angulo), Mathf.Sin(angulo));
                Vector2 contorno = cratera.centro + dirContorno *
                    (RaioCristaCratera(cratera, dirContorno) + 1.7f);
                ponto = new Vector3(contorno.x, atual.y, contorno.y);
                return true;
            }
        }
        return false;
    }

    private static Vector2 MelhorEntradaCratera(BaseCratera cratera,
        Vector2 atual, Vector2 destino)
    {
        Vector2[] entradas = { cratera.frente, cratera.direita };
        Vector2 melhor = entradas[0];
        float melhorCusto = float.MaxValue;
        foreach (Vector2 entrada in entradas)
        {
            Vector2 fora = cratera.centro + entrada *
                (RaioCristaCratera(cratera, entrada) + 1.7f);
            float custo = Vector2.Distance(atual, fora) +
                          Vector2.Distance(fora, destino);
            if (custo < melhorCusto)
            {
                melhorCusto = custo;
                melhor = entrada;
            }
        }
        return melhor;
    }

    private static bool SegmentoPassaPerto(Vector2 a, Vector2 b,
        Vector2 centro, float raio)
    {
        Vector2 ab = b - a;
        float comprimento2 = ab.sqrMagnitude;
        float t = comprimento2 > 0.001f
            ? Mathf.Clamp01(Vector2.Dot(centro - a, ab) / comprimento2)
            : 0f;
        return Vector2.Distance(a + ab * t, centro) < raio;
    }

    // Bloqueio do corte para quem anda no chao (tropa, creep, guarda,
    // nave pousada): o canion e fechado dos dois lados -- so a ponte
    // atravessa. Zona proibida: |x| < 21 fora do corredor da ponte
    // (|z| <= 5,8). Quem entra nela e empurrado de volta pela borda
    // mais perto (parede em x = +-21 ou grade lateral em z = +-5,8),
    // deslizando ao longo dela. Voando nao passa por aqui.
    public static Vector3 ResolverCorte(Vector3 posicao, float dt)
    {
        if (!MapaPonteAtivo || dt <= 0f) return posicao;
        float ax = Mathf.Abs(posicao.x);
        float az = Mathf.Abs(posicao.z);
        if (ax >= CanionParedeX || az <= PonteGradeZ) return posicao;
        float sairPelaMargem = CanionParedeX - ax;
        float sairPelaGrade = az - PonteGradeZ;
        float passo = 10f * dt;
        if (sairPelaGrade <= sairPelaMargem)
            posicao.z = Mathf.Sign(posicao.z) *
                Mathf.Max(PonteGradeZ, az - passo);
        else
            posicao.x = (posicao.x >= 0f ? 1f : -1f) *
                Mathf.Min(CanionParedeX, ax + passo);
        return posicao;
    }

    // Cache por cor quantizada: ponte/muretas/pedras de barranco
    // criavam um material novo por caixa (dezenas por mapa),
    // quebrando o reaproveitamento entre peças iguais.
    private static readonly Dictionary<Color, Material>
        cacheMateriaisEstrutura = new Dictionary<Color, Material>();

    private static Texture2D texturaGraoEstrutura;

    private static Texture2D TexturaGraoEstrutura()
    {
        if (texturaGraoEstrutura != null)
            return texturaGraoEstrutura;
        const int tamanho = 256;
        Texture2D textura = new Texture2D(tamanho, tamanho,
            TextureFormat.RGBA32, true)
        { name = "Grao_Estrutura",
          wrapMode = TextureWrapMode.Repeat,
          filterMode = FilterMode.Trilinear,
          anisoLevel = 4 };
        Color[] pixels = new Color[tamanho * tamanho];
        for (int y = 0; y < tamanho; y++)
        for (int x = 0; x < tamanho; x++)
        {
            float grao = Hash(x, y, 20261232);
            float mancha = Hash(x / 16, y / 16, 20261233);
            float veio = Hash(x / 3, y / 24, 20261234);
            float valor = 0.84f + grao * 0.14f
                + (mancha - 0.5f) * 0.10f
                + (veio - 0.5f) * 0.06f;
            valor = Mathf.Clamp(valor, 0.72f, 1f);
            pixels[y * tamanho + x] = new Color(
                valor, valor * 0.99f, valor * 0.97f, 1f);
        }
        textura.SetPixels(pixels);
        textura.Apply(true);
        texturaGraoEstrutura = textura;
        return textura;
    }

    private static Material MaterialEstrutura(Color cor)
    {
        Color chave = new Color(
            Mathf.Round(cor.r * 32f) / 32f,
            Mathf.Round(cor.g * 32f) / 32f,
            Mathf.Round(cor.b * 32f) / 32f, 1f);
        if (cacheMateriaisEstrutura.TryGetValue(chave, out Material pronto)
            && pronto != null)
            return pronto;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material m = new Material(shader);
        m.color = chave;
        // v32: grao procedural neutro nas pecas de
        // estrutura (meio muro, caixa, barril, torre,
        // cerca): cor chapada vira material com textura
        // sem mudar o tom -- textura perto do branco,
        // multiplicada pela cor da peca.
        Texture2D grao = TexturaGraoEstrutura();
        m.mainTexture = grao;
        if (m.HasProperty("_BaseMap"))
            m.SetTexture("_BaseMap", grao);
        if (m.HasProperty("_Smoothness"))
            m.SetFloat("_Smoothness", 0.22f);
        cacheMateriaisEstrutura[chave] = m;
        return m;
    }

    // Luz VISUAL (sem Light de verdade: dezenas de luzes
    // reais matam o Xbox): esfera emissiva + poco de luz
    // achatado no chao, material cacheado por cor.
    private static readonly Dictionary<Color, Material>
        cacheMateriaisEmissivos = new Dictionary<Color, Material>();

    private static Material MaterialEmissivo(Color cor, float forca)
    {
        Color chave = new Color(Mathf.Round(cor.r*16f)/16f,
            Mathf.Round(cor.g*16f)/16f, Mathf.Round(cor.b*16f)/16f,
            Mathf.Round(forca*4f)/4f);
        if (cacheMateriaisEmissivos.TryGetValue(chave, out Material pronto)
            && pronto != null) return pronto;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material m = new Material(shader);
        m.color = new Color(chave.r, chave.g, chave.b, 1f);
        if (m.HasProperty("_EmissionColor"))
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",
                new Color(chave.r, chave.g, chave.b, 1f) * chave.a);
        }
        cacheMateriaisEmissivos[chave] = m;
        return m;
    }

    private static void LuzVisual(Transform pai, Vector3 posicao,
        Color cor, float raio)
    {
        GameObject globo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        globo.name = "Luz_Visual";
        globo.transform.SetParent(pai, false);
        globo.transform.position = posicao;
        globo.transform.localScale = Vector3.one * raio * 2f;
        MeshRenderer mr = globo.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = MaterialEmissivo(cor, 2.2f);
            mr.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        Collider col = globo.GetComponent<Collider>();
        if (col != null) Destroy(col);
    }

    private static void PocoDeLuz(Transform pai, Vector3 posicao,
        Color cor, float raio)
    {
        GameObject poco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        poco.name = "Poco_De_Luz";
        poco.transform.SetParent(pai, false);
        poco.transform.position = posicao;
        poco.transform.localScale = new Vector3(raio*2f, 0.03f, raio*2f);
        MeshRenderer mr = poco.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = MaterialEmissivo(cor * 0.35f, 0.7f);
            mr.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
        Collider col = poco.GetComponent<Collider>();
        if (col != null) Destroy(col);
    }

    private static void CaixaEstrutura(Transform pai, string nome, Vector3 posicao,
        Vector3 escala, Color cor)
    {
        GameObject caixa = GameObject.CreatePrimitive(PrimitiveType.Cube);
        caixa.name = nome;
        caixa.transform.SetParent(pai, false);
        caixa.transform.position = posicao;
        caixa.transform.localScale = escala;
        MeshRenderer mr = caixa.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = MaterialEstrutura(cor);
        Collider col = caixa.GetComponent<Collider>();
        if (col != null) Destroy(col);
    }

    private static void CaixaGirada(Transform pai, string nome,
        Vector3 posicao, Vector3 escala, float giroYGraus, Color cor)
    {
        CaixaGiradaMaterial(pai, nome, posicao, escala, giroYGraus,
            MaterialEstrutura(cor));
    }

    private static void CaixaGiradaMaterial(Transform pai, string nome,
        Vector3 posicao, Vector3 escala, float giroYGraus,
        Material material)
    {
        GameObject caixa = GameObject.CreatePrimitive(PrimitiveType.Cube);
        caixa.name = nome;
        caixa.transform.SetParent(pai, false);
        caixa.transform.position = posicao;
        caixa.transform.rotation = Quaternion.Euler(0f, giroYGraus, 0f);
        caixa.transform.localScale = escala;
        MeshRenderer mr = caixa.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = material;
        Collider col = caixa.GetComponent<Collider>();
        if (col != null) Destroy(col);
    }

    // Concreto com textura procedural (foto 25/12 22:13: "os
    // muros eram de concreto"): ruido fino, manchas, riscos
    // verticais de escorrimento e junta horizontal de forma.
    // Uma textura so, tingida por tom (painel/pilar/capa).
    private static Texture2D texturaConcreto;
    private static readonly Dictionary<Color, Material>
        materiaisConcreto = new Dictionary<Color, Material>();

    private static Material MaterialConcreto(Color tom)
    {
        if (materiaisConcreto.TryGetValue(tom, out Material pronto)
            && pronto != null)
            return pronto;
        if (texturaConcreto == null)
        {
            const int L = 128;
            texturaConcreto = new Texture2D(L, L,
                TextureFormat.RGB24, true)
            { name = "Concreto_Muro",
              wrapMode = TextureWrapMode.Repeat };
            Color[] pixels = new Color[L * L];
            for (int y = 0; y < L; y++)
            for (int x = 0; x < L; x++)
            {
                float ruido = Mathf.PerlinNoise(x * 0.11f + 7f,
                    y * 0.11f + 3f);
                float fino = Mathf.PerlinNoise(x * 0.55f + 21f,
                    y * 0.55f + 13f);
                float mancha = Mathf.PerlinNoise(x * 0.03f + 31f,
                    y * 0.03f + 17f);
                float v = 0.82f + ruido * 0.16f + fino * 0.10f
                    - Mathf.SmoothStep(0.62f, 0.85f, mancha) * 0.14f;
                // Escorrimento vertical perto da base.
                float escorre = Mathf.PerlinNoise(x * 0.35f + 43f,
                    2f) * (1f - y / (float)L);
                v -= Mathf.SmoothStep(0.55f, 0.8f, escorre) * 0.12f;
                // Junta horizontal da forma no meio do painel.
                if (Mathf.Abs(y - L / 2) <= 1) v *= 0.78f;
                pixels[y * L + x] = new Color(v, v, v * 1.01f);
            }
            texturaConcreto.SetPixels(pixels);
            texturaConcreto.Apply(true);
        }
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material m = new Material(shader) { name = "Material_Concreto" };
        m.color = tom;
        m.mainTexture = texturaConcreto;
        if (m.HasProperty("_BaseMap"))
            m.SetTexture("_BaseMap", texturaConcreto);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tom);
        if (m.HasProperty("_Smoothness"))
            m.SetFloat("_Smoothness", 0.18f);
        materiaisConcreto[tom] = m;
        return m;
    }


    // Lance de MURO DE CONCRETO fechado entre dois pontos
    // (foto 25/12 22:13: "os muros eram de concreto", nao
    // palicada de madeira marrom): sapata escura, painel de
    // concreto texturizado, capa clara por cima e pilar de
    // concreto a cada duas pecas, seguindo o relevo em
    // segmentos de ~2,75 m para nao pesar no Xbox.
    // Modelos do Drive (25/12 22:25, ele: "adicionar os
    // que voce pediu"): Concrete Props Pack A_Wall/Barrier
    // e Water URP, recortados no zip
    // OrbitDominion_ConcretoAguaDrive.zip (extrair dentro
    // de Orbit dominion). Sem o zip, muro/agua procedurais.
    private static GameObject prefabMuroConcreto;
    private static GameObject prefabBarreiraConcreto;
    // Grade metalica do Cartoon Race Track - Oval (kit que
    // ele baixou 26/12: "queria usar umas grade igual esse
    // do canto"): prop_wall_A tem muro + wall_fence_001;
    // so a grade entra, sobre o muro de concreto. Zip
    // OrbitDominion_AguaClaraGrade.zip (extrair dentro de
    // Orbit dominion). Sem o zip, muro sem grade.
    private static GameObject prefabGradeMuro;
    private static Material materialGradeMuro;
    private static bool concretoDriveProcurado;

    private static void ProcurarConcretoDrive()
    {
        if (concretoDriveProcurado) return;
        concretoDriveProcurado = true;
        prefabMuroConcreto = Resources.Load<GameObject>(
            "Modelos3D/Decoracoes/AssetsNovosFree/ConcretoAgua/A_Wall");
        prefabBarreiraConcreto = Resources.Load<GameObject>(
            "Modelos3D/Decoracoes/AssetsNovosFree/ConcretoAgua/Barrier");
        prefabGradeMuro = Resources.Load<GameObject>(
            "Modelos3D/Decoracoes/AssetsNovosFree/AguaGrade/GradeMuro");
        Texture2D texGrade = Resources.Load<Texture2D>(
            "Modelos3D/Decoracoes/AssetsNovosFree/AguaGrade/metal_fence");
        if (prefabGradeMuro != null && texGrade != null)
        {
            // FENCE do kit e Standard (Built-in): no URP
            // nasceria rosa. Material URP proprio, recorte
            // alfa (alpha clip) e dois lados, p/ a grade
            // ler de cima e dos dois lados do muro.
            Shader shGrade = Shader.Find(
                "Universal Render Pipeline/Lit");
            if (shGrade == null) shGrade = Shader.Find("Standard");
            materialGradeMuro = new Material(shGrade)
                { name = "Material_Grade_Muro" };
            materialGradeMuro.mainTexture = texGrade;
            if (materialGradeMuro.HasProperty("_BaseMap"))
                materialGradeMuro.SetTexture("_BaseMap", texGrade);
            Color tomGrade = new Color(0.58f, 0.62f, 0.66f);
            materialGradeMuro.color = tomGrade;
            if (materialGradeMuro.HasProperty("_BaseColor"))
                materialGradeMuro.SetColor("_BaseColor", tomGrade);
            // Foto 26/12 09:35: grade virou CHAPA cinza.
            // A textura tem furo de verdade (52% alfa zero,
            // cobertura media 0,36), mas com cutoff 0,28 o
            // mip de longe (alfa medio 0,36 em todo pixel)
            // passava no recorte e fechava a grade inteira.
            // Cutoff 0,5 mantem ~36% de fio em todo mip:
            // furo continua furo de perto e de longe.
            if (materialGradeMuro.HasProperty("_Surface"))
                materialGradeMuro.SetFloat("_Surface", 0f);
            if (materialGradeMuro.HasProperty("_AlphaClip"))
                materialGradeMuro.SetFloat("_AlphaClip", 1f);
            if (materialGradeMuro.HasProperty("_Cutoff"))
                materialGradeMuro.SetFloat("_Cutoff", 0.5f);
            if (materialGradeMuro.HasProperty("_ZWrite"))
                materialGradeMuro.SetFloat("_ZWrite", 1f);
            texGrade.mipMapBias = -0.5f;
            texGrade.anisoLevel = 4;
            if (materialGradeMuro.HasProperty("_Cull"))
                materialGradeMuro.SetFloat("_Cull", 0f);
            if (materialGradeMuro.HasProperty("_Smoothness"))
                materialGradeMuro.SetFloat("_Smoothness", 0.48f);
            if (materialGradeMuro.HasProperty("_Metallic"))
                materialGradeMuro.SetFloat("_Metallic", 0.65f);
            materialGradeMuro.EnableKeyword("_ALPHATEST_ON");
            materialGradeMuro.DisableKeyword(
                "_SURFACE_TYPE_TRANSPARENT");
            materialGradeMuro.SetOverrideTag(
                "RenderType", "TransparentCutout");
            materialGradeMuro.renderQueue = 2450;
        }
        Debug.Log("[Orbit] Muro/pontinha/agua v2: A_Wall no "
            + "eixo certo (comprimento no Z), pontinha em "
            + "arco e agua calma sem shader de profundidade.");
    }

    // Grade metalica sobre o muro (26/12): o prop_wall_A
    // mede 1,575 m de comprimento (X local) e a grade
    // (wall_fence_001) comeca a 0,479 m do chao do modelo
    // e sobe ate 1,683 m. So o renderer da grade fica
    // ligado; o muro do modelo desliga (quem fecha e o
    // A_Wall de concreto). topo = altura do topo do muro
    // sobre o solo. Portao continua aberto: a grade so
    // corre nos lances, nunca sobre a abertura.
    private static void GradeSobreMuro(Transform pai,
        Vector2 a, Vector2 b, float topo,
        float escalaAltura = 0.85f, float recuoPonta = 0.55f)
    {
        ProcurarConcretoDrive();
        if (prefabGradeMuro == null || materialGradeMuro == null)
        {
            // Sem o zip da grade: trilhos + postes de metal
            // por codigo, p/ o quadrado nao sumir.
            float compTotalFb = Vector2.Distance(a, b);
            if (compTotalFb < 0.4f) return;
            // Mesmo recuo da grade do kit: ponta para antes
            // do poste do canto/abertura (L, sem cruzar X).
            Vector2 dirFb = (b - a) / compTotalFb;
            float recuoFb = Mathf.Min(recuoPonta,
                compTotalFb * 0.18f);
            a = a + dirFb * recuoFb;
            b = b - dirFb * recuoFb;
            float compFb = compTotalFb - recuoFb * 2f;
            if (compFb < 0.4f) return;
            Color metalFb = new Color(0.45f, 0.48f, 0.52f);
            float giroFb = Mathf.Atan2(b.x - a.x, b.y - a.y)
                * Mathf.Rad2Deg;
            int segFb = Mathf.Max(1,
                Mathf.RoundToInt(compFb / 2.2f));
            float alturaFb = 1.204f * escalaAltura;
            for (int i = 0; i < segFb; i++)
            {
                Vector2 meioFb = Vector2.Lerp(a, b,
                    (i + 0.5f) / segFb);
                float yFb = AlturaSolo(
                    new Vector3(meioFb.x, 0f, meioFb.y));
                float tamFb = compFb / segFb;
                foreach (float fracao in
                    new[] { 0.08f, 0.52f, 0.97f })
                    CaixaGirada(pai, "Composto_Grade_Trilho",
                        new Vector3(meioFb.x,
                            yFb + topo + alturaFb * fracao,
                            meioFb.y),
                        new Vector3(0.06f, 0.06f, tamFb),
                        giroFb, metalFb);
                Vector2 posteFb = Vector2.Lerp(a, b,
                    i / (float)segFb);
                float yPosteFb = AlturaSolo(
                    new Vector3(posteFb.x, 0f, posteFb.y));
                CaixaGirada(pai, "Composto_Grade_Poste",
                    new Vector3(posteFb.x,
                        yPosteFb + topo + alturaFb * 0.5f,
                        posteFb.y),
                    new Vector3(0.13f, alturaFb, 0.13f),
                    giroFb, metalFb);
            }
            return;
        }
        float comprimento = Vector2.Distance(a, b);
        if (comprimento < 0.4f) return;
        // Pontas quebrando/sobrepostas (foto 26/12 08:26):
        // a grade corria de ponta a ponta do lance e cruzava
        // a grade perpendicular no canto e invadia o portao.
        // Agora recua 0,55 m de cada ponta (canto e portao
        // livres, muro de concreto fecha embaixo) e cada peca
        // nasce 1,5% MENOR que o segmento (antes 2% maior,
        // uma dentro da outra na junta).
        Vector2 dirGrade = (b - a) / comprimento;
        float recuoGrade = Mathf.Min(recuoPonta,
            comprimento * 0.18f);
        Vector2 aGrade = a + dirGrade * recuoGrade;
        Vector2 bGrade = b - dirGrade * recuoGrade;
        float comprimentoUtil = comprimento - recuoGrade * 2f;
        if (comprimentoUtil < 0.4f) return;
        OpcoesOrbit.GarantirCarregado();
        bool baixaGrade = OpcoesOrbit.qualidadeGrafica <= 0;
        int pecas = Mathf.Max(1, Mathf.RoundToInt(
            comprimentoUtil / (baixaGrade ? 3.3f : 2.2f)));
        float seg = comprimentoUtil / pecas;
        float giroGrade = Mathf.Atan2(b.x - a.x, b.y - a.y)
            * Mathf.Rad2Deg - 90f; // comprimento no X local
        for (int i = 0; i < pecas; i++)
        {
            Vector2 meio = Vector2.Lerp(aGrade, bGrade,
                (i + 0.5f) / pecas);
            float y = AlturaSolo(new Vector3(meio.x, 0f, meio.y));
            GameObject grade = Object.Instantiate(
                prefabGradeMuro, pai);
            grade.name = "Composto_Grade_CartoonTrack";
            grade.transform.position = new Vector3(meio.x,
                y + topo - 0.479f * escalaAltura, meio.y);
            grade.transform.rotation =
                Quaternion.Euler(0f, giroGrade, 0f);
            // Comprimento real da GRADE medido no FBX:
            // 1,476 m (1,575 era o muro do modelo). Com o
            // divisor certo cada peca preenche o segmento
            // sem passar da ponta. Espessura pela metade:
            // a malha nasce deslocada do eixo (0 a 0,21 m)
            // e cheia ela vazava p/ fora no canto.
            grade.transform.localScale = new Vector3(
                seg / 1.476f, escalaAltura, 0.5f);
            foreach (MeshRenderer mrGrade in
                grade.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool ehGrade = mrGrade.gameObject.name
                    .IndexOf("fence",
                        System.StringComparison.OrdinalIgnoreCase)
                    >= 0;
                mrGrade.enabled = ehGrade;
                if (ehGrade)
                {
                    mrGrade.sharedMaterial = materialGradeMuro;
                    mrGrade.shadowCastingMode =
                        UnityEngine.Rendering.ShadowCastingMode.Off;
                    mrGrade.receiveShadows = true;
                }
            }
            foreach (Collider col in
                grade.GetComponentsInChildren<Collider>(true))
                Destroy(col);
            // Trilho de cima e de baixo por codigo: marca a
            // linha da grade de cima mesmo quando o fio da
            // textura fica fino no mip (sem virar chapa).
            float giroTrilho = Mathf.Atan2(b.x - a.x, b.y - a.y)
                * Mathf.Rad2Deg;
            float alturaGrade = 1.204f * escalaAltura;
            Color metalTrilho = new Color(0.42f, 0.45f, 0.49f);
            foreach (float fracao in new[] { 0.03f, 0.98f })
                CaixaGirada(pai, "Composto_Grade_Trilho",
                    new Vector3(meio.x,
                        y + topo + alturaGrade * fracao, meio.y),
                    new Vector3(0.07f, 0.07f, seg),
                    giroTrilho, metalTrilho);
        }
    }

    private static void LanceCercaPlanicie(Transform pai,
        Vector2 a, Vector2 b)
    {
        float comprimento = Vector2.Distance(a, b);
        if (comprimento < 0.4f) return;
        ProcurarConcretoDrive();
        if (prefabMuroConcreto != null)
        {
            // A_Wall do Concrete Props (FBX medido 26/12:
            // X 0,31 m espessura, Y 3,99 m altura, Z 3,98 m
            // comprimento, centro na origem). O comprimento
            // corre no Z local, entao o giro alinha +Z com o
            // lance SEM -90: com -90 o painel nascia de lado,
            // perpendicular ao muro (foto 26/12 07:04, todas
            // as bases com muro de lado). Escala uniforme por
            // segmento de ~2,2 m, 4% de sobra p/ nao abrir
            // fresta entre pecas no relevo.
            int pecas = Mathf.Max(1,
                Mathf.RoundToInt(comprimento / 2.2f));
            float giroMuro = Mathf.Atan2(b.x - a.x, b.y - a.y)
                * Mathf.Rad2Deg;
            for (int i = 0; i < pecas; i++)
            {
                Vector2 meio = Vector2.Lerp(a, b,
                    (i + 0.5f) / pecas);
                float seg = comprimento / pecas;
                float escala = seg * 1.04f / 3.98f;
                float y = AlturaSolo(
                    new Vector3(meio.x, 0f, meio.y));
                GameObject muro = Object.Instantiate(
                    prefabMuroConcreto, pai);
                muro.name = "Composto_Muro_ConcreteProps";
                muro.transform.position = new Vector3(
                    meio.x, y + seg * 0.5f - 0.06f, meio.y);
                muro.transform.rotation = Quaternion.Euler(
                    0f, giroMuro, 0f);
                muro.transform.localScale =
                    Vector3.one * escala;
                foreach (Collider col in
                    muro.GetComponentsInChildren<Collider>(true))
                    Destroy(col);
            }
            // Topo do A_Wall: centro seg*0,5-0,06 + metade
            // da altura (1,043*seg/2) = ~2,14 m (seg ~2,2).
            GradeSobreMuro(pai, a, b, 2.14f);
            return;
        }
        int segmentos = Mathf.Max(1,
            Mathf.RoundToInt(comprimento / 2.75f));
        Material painel = MaterialConcreto(
            new Color(0.66f, 0.67f, 0.68f));
        Material painelAlt = MaterialConcreto(
            new Color(0.60f, 0.61f, 0.62f));
        Material sapata = MaterialConcreto(
            new Color(0.44f, 0.45f, 0.46f));
        Material capa = MaterialConcreto(
            new Color(0.80f, 0.81f, 0.82f));
        Material pilar = MaterialConcreto(
            new Color(0.54f, 0.55f, 0.56f));
        float giro = Mathf.Atan2(b.x - a.x, b.y - a.y)
            * Mathf.Rad2Deg;
        for (int i = 0; i < segmentos; i++)
        {
            Vector2 p0 = Vector2.Lerp(a, b, i / (float)segmentos);
            Vector2 p1 = Vector2.Lerp(a, b,
                (i + 1) / (float)segmentos);
            Vector2 meio = (p0 + p1) * 0.5f;
            float y = AlturaSolo(new Vector3(meio.x, 0f, meio.y));
            float seg = Vector2.Distance(p0, p1) + 0.05f;
            CaixaGiradaMaterial(pai, "Composto_Muro_Sapata",
                new Vector3(meio.x, y + 0.20f, meio.y),
                new Vector3(0.52f, 0.42f, seg), giro, sapata);
            CaixaGiradaMaterial(pai, "Composto_Muro_Concreto",
                new Vector3(meio.x, y + 0.95f, meio.y),
                new Vector3(0.34f, 1.12f, seg), giro,
                i % 2 == 0 ? painel : painelAlt);
            CaixaGiradaMaterial(pai, "Composto_Muro_Capa",
                new Vector3(meio.x, y + 1.56f, meio.y),
                new Vector3(0.48f, 0.13f, seg), giro, capa);
            // Pilar na junta a cada duas pecas (e no fim).
            if (i % 2 == 0 || i == segmentos - 1)
            {
                Vector2 pp = i == segmentos - 1 ? p1 : p0;
                float yp = AlturaSolo(
                    new Vector3(pp.x, 0f, pp.y));
                CaixaGiradaMaterial(pai, "Composto_Muro_Pilar",
                    new Vector3(pp.x, yp + 0.88f, pp.y),
                    new Vector3(0.50f, 1.78f, 0.50f), giro, pilar);
                CaixaGiradaMaterial(pai, "Composto_Muro_PilarCapa",
                    new Vector3(pp.x, yp + 1.82f, pp.y),
                    new Vector3(0.62f, 0.13f, 0.62f), giro, capa);
            }
        }
        GradeSobreMuro(pai, a, b, 1.62f);
    }

    // Pilar de portao: marca a entrada aberta dos dois lados
    // da abertura, um pouco mais alto que o muro, com capa e
    // faixa de sinalizacao na cor do lado (ambar neutro).
    private static void PilarPortaoPlanicie(Transform pai,
        Vector2 pos, float giro)
    {
        float y = AlturaSolo(new Vector3(pos.x, 0f, pos.y));
        ProcurarConcretoDrive();
        if (prefabBarreiraConcreto != null)
        {
            // Barrier do Concrete Props (FBX medido: X 0,37,
            // Y 0,90, Z 1,76 m) na base do pilar do portao.
            // Comprimento no Z local e o giro recebido e a
            // normal do portao: +90 deita a barreira ao longo
            // do muro, nao apontando p/ fora da entrada.
            GameObject barreira = Object.Instantiate(
                prefabBarreiraConcreto, pai);
            barreira.name = "Composto_Portao_Barrier";
            barreira.transform.position =
                new Vector3(pos.x, y + 0.52f, pos.y);
            barreira.transform.rotation =
                Quaternion.Euler(0f, giro + 90f, 0f);
            barreira.transform.localScale =
                Vector3.one * 1.15f;
            foreach (Collider col in
                barreira.GetComponentsInChildren<Collider>(true))
                Destroy(col);
        }
        CaixaGiradaMaterial(pai, "Composto_Portao_Pilar",
            new Vector3(pos.x, y + 1.02f, pos.y),
            new Vector3(0.58f, 2.05f, 0.58f), giro,
            MaterialConcreto(new Color(0.56f, 0.57f, 0.58f)));
        CaixaGiradaMaterial(pai, "Composto_Portao_Capa",
            new Vector3(pos.x, y + 2.10f, pos.y),
            new Vector3(0.74f, 0.15f, 0.74f), giro,
            MaterialConcreto(new Color(0.82f, 0.83f, 0.84f)));
        CaixaGirada(pai, "Composto_Portao_Faixa",
            new Vector3(pos.x, y + 1.72f, pos.y),
            new Vector3(0.62f, 0.20f, 0.62f), giro,
            new Color(0.92f, 0.68f, 0.18f));
    }

    // Poste de metal da grade: fecha o canto do quadrado
    // e marca a borda da abertura da estrada, sem muro.
    private static void PosteGradePlanicie(Transform pai,
        Vector2 pos)
    {
        float y = AlturaSolo(new Vector3(pos.x, 0f, pos.y));
        Color metal = new Color(0.42f, 0.45f, 0.49f);
        // Poste largo (0,30) fecha o L do canto: as duas
        // grades param na face dele, sem uma passar por
        // dentro/por cima da outra formando X (26/12 09:47).
        CaixaGirada(pai, "Composto_Grade_PosteCanto",
            new Vector3(pos.x, y + 0.96f, pos.y),
            new Vector3(0.30f, 1.92f, 0.30f), 0f, metal);
        CaixaGirada(pai, "Composto_Grade_PosteCapa",
            new Vector3(pos.x, y + 1.95f, pos.y),
            new Vector3(0.38f, 0.08f, 0.38f), 0f,
            metal * 1.25f);
    }


    // Cerca de COLUNAS + TRILHOS (26/12 09:54, ele: "Tira
    // a grade vamos colocar outra coisa... uma coluna
    // melhor"): a grade do kit vazava nas pontas e ficava
    // uma por cima da outra mesmo com recuo. Aqui nao ha
    // folha nenhuma: cada lance e dividido em segmentos e
    // sapata/trilhos nascem com o comprimento EXATO entre
    // as faces das colunas, encostando sem passar, sem
    // cruzar X e sem sobrepor. A coluna do canto (maior)
    // fecha o L; a da abertura marca onde a estrada entra.
    private static void PosteCercaColuna(Transform pai,
        Vector2 pos, bool canto)
    {
        float y = AlturaSolo(new Vector3(pos.x, 0f, pos.y));
        float larg = canto ? 0.44f : 0.36f;
        float alt = canto ? 1.58f : 1.48f;
        Color aco = new Color(0.30f, 0.34f, 0.38f);
        CaixaGiradaMaterial(pai, "Composto_Cerca_Coluna",
            new Vector3(pos.x, y + alt * 0.5f, pos.y),
            new Vector3(larg, alt, larg), 0f,
            MaterialConcreto(aco));
        CaixaGiradaMaterial(pai, "Composto_Cerca_ColunaCapa",
            new Vector3(pos.x, y + alt + 0.05f, pos.y),
            new Vector3(larg + 0.14f, 0.10f, larg + 0.14f), 0f,
            MaterialConcreto(new Color(0.72f, 0.74f, 0.76f)));
        CaixaGirada(pai, "Composto_Cerca_ColunaFaixa",
            new Vector3(pos.x, y + alt - 0.22f, pos.y),
            new Vector3(larg + 0.03f, 0.14f, larg + 0.03f), 0f,
            new Color(0.92f, 0.68f, 0.18f));
    }

    private static void LanceCercaColunas(Transform pai,
        Vector2 a, Vector2 b)
    {
        float comprimento = Vector2.Distance(a, b);
        if (comprimento < 0.6f) return;
        OpcoesOrbit.GarantirCarregado();
        bool baixa = OpcoesOrbit.qualidadeGrafica <= 0;
        int segmentos = Mathf.Max(1, Mathf.RoundToInt(
            comprimento / (baixa ? 3.6f : 2.75f)));
        float giro = Mathf.Atan2(b.x - a.x, b.y - a.y)
            * Mathf.Rad2Deg;
        Color aco = new Color(0.38f, 0.42f, 0.46f);
        Color acoClaro = new Color(0.55f, 0.59f, 0.63f);
        // Meia coluna de cada ponta: sapata e trilhos param
        // na FACE da coluna do canto/abertura, nunca passam.
        const float meiaColuna = 0.22f;
        for (int i = 0; i < segmentos; i++)
        {
            Vector2 p0 = Vector2.Lerp(a, b,
                i / (float)segmentos);
            Vector2 p1 = Vector2.Lerp(a, b,
                (i + 1) / (float)segmentos);
            Vector2 dir = (p1 - p0).normalized;
            Vector2 q0 = p0 + dir * meiaColuna;
            Vector2 q1 = p1 - dir * meiaColuna;
            Vector2 meio = (q0 + q1) * 0.5f;
            float seg = Vector2.Distance(q0, q1);
            if (seg < 0.2f) continue;
            float y = AlturaSolo(
                new Vector3(meio.x, 0f, meio.y));
            // Sapata de concreto baixa + 2 trilhos de aco.
            CaixaGiradaMaterial(pai, "Composto_Cerca_Sapata",
                new Vector3(meio.x, y + 0.16f, meio.y),
                new Vector3(0.34f, 0.32f, seg), giro,
                MaterialConcreto(
                    new Color(0.58f, 0.59f, 0.60f)));
            CaixaGiradaMaterial(pai, "Composto_Cerca_Trilho",
                new Vector3(meio.x, y + 0.78f, meio.y),
                new Vector3(0.10f, 0.16f, seg), giro,
                MaterialConcreto(aco));
            CaixaGiradaMaterial(pai, "Composto_Cerca_TrilhoTopo",
                new Vector3(meio.x, y + 1.32f, meio.y),
                new Vector3(0.12f, 0.18f, seg), giro,
                MaterialConcreto(acoClaro));
            // Coluna interna na junta (pontas tem a propria).
            if (i > 0)
            {
                float yp = AlturaSolo(
                    new Vector3(p0.x, 0f, p0.y));
                CaixaGiradaMaterial(pai,
                    "Composto_Cerca_ColunaMeio",
                    new Vector3(p0.x, yp + 0.74f, p0.y),
                    new Vector3(0.30f, 1.48f, 0.30f), giro,
                    MaterialConcreto(aco));
                CaixaGiradaMaterial(pai,
                    "Composto_Cerca_ColunaMeioCapa",
                    new Vector3(p0.x, yp + 1.53f, p0.y),
                    new Vector3(0.42f, 0.10f, 0.42f), giro,
                    MaterialConcreto(
                        new Color(0.72f, 0.74f, 0.76f)));
            }
        }
    }

    // MEIO MURO de concreto em volta das bases (26/12
    // 10:14, ele: "temos que colocar algo em volta das
    // base no lugar das grade, uns meio muro, uma cerca,
    // algo assim para nao deixar sem nada"): painel baixo
    // (~1,1 m) com capa clara e pilar nas juntas/cantos/
    // aberturas. Sem folha de grade: cada segmento nasce
    // com o comprimento EXATO entre as faces dos pilares,
    // ponta encostando sem passar, sem cruzar X e sem uma
    // peca por cima da outra. Abertura so onde a estrada
    // entra (mesma regra de lados de MontarEstradasPlanicie).
    private static void PilarMeioMuro(Transform pai,
        Vector2 pos, bool portao)
    {
        float y = AlturaSolo(new Vector3(pos.x, 0f, pos.y));
        float larg = portao ? 0.58f : 0.54f;
        float alt = portao ? 1.34f : 1.26f;
        CaixaGiradaMaterial(pai, "Composto_MeioMuro_Pilar",
            new Vector3(pos.x, y + alt * 0.5f, pos.y),
            new Vector3(larg, alt, larg), 0f,
            MaterialConcreto(new Color(0.56f, 0.57f, 0.58f)));
        CaixaGiradaMaterial(pai, "Composto_MeioMuro_PilarCapa",
            new Vector3(pos.x, y + alt + 0.06f, pos.y),
            new Vector3(larg + 0.16f, 0.12f, larg + 0.16f), 0f,
            MaterialConcreto(new Color(0.82f, 0.83f, 0.84f)));
        // Pilar solido (26/12 21:13: passar por tudo nao).
        ObstaculosOrbit.RegistrarDecoracao(
            new Vector3(pos.x, y, pos.y), 0.42f);
        if (portao)
            CaixaGirada(pai, "Composto_MeioMuro_Faixa",
                new Vector3(pos.x, y + alt - 0.30f, pos.y),
                new Vector3(larg + 0.04f, 0.16f, larg + 0.04f),
                0f, new Color(0.92f, 0.68f, 0.18f));
    }

    private static void LanceMeioMuro(Transform pai,
        Vector2 a, Vector2 b)
    {
        float comprimento = Vector2.Distance(a, b);
        if (comprimento < 0.5f) return;
        OpcoesOrbit.GarantirCarregado();
        bool baixa = OpcoesOrbit.qualidadeGrafica <= 0;
        int segmentos = Mathf.Max(1, Mathf.RoundToInt(
            comprimento / (baixa ? 3.6f : 2.75f)));
        float giro = Mathf.Atan2(b.x - a.x, b.y - a.y)
            * Mathf.Rad2Deg;
        // Meio muro SOLIDO (26/12 21:13, ele pediu as coisas
        // como obstaculo, pois passava por tudo): circulos
        // encostados ao longo do lance,
        // abertura continua livre (so o lance registra).
        // Visual do mapa nao muda, so a colisao.
        int pontosObs = Mathf.Max(2,
            Mathf.CeilToInt(comprimento / 0.8f) + 1);
        for (int po = 0; po < pontosObs; po++)
        {
            Vector2 pp = Vector2.Lerp(a, b,
                po / (float)(pontosObs - 1));
            ObstaculosOrbit.RegistrarDecoracao(
                new Vector3(pp.x, 0f, pp.y), 0.34f);
        }
        Material painel = MaterialConcreto(
            new Color(0.66f, 0.67f, 0.68f));
        Material painelAlt = MaterialConcreto(
            new Color(0.60f, 0.61f, 0.62f));
        Material capa = MaterialConcreto(
            new Color(0.80f, 0.81f, 0.82f));
        for (int i = 0; i < segmentos; i++)
        {
            Vector2 p0 = Vector2.Lerp(a, b,
                i / (float)segmentos);
            Vector2 p1 = Vector2.Lerp(a, b,
                (i + 1) / (float)segmentos);
            Vector2 meio = (p0 + p1) * 0.5f;
            float seg = Vector2.Distance(p0, p1);
            float y = AlturaSolo(
                new Vector3(meio.x, 0f, meio.y));
            // Painel do chao ate ~1,0 m + capa clara: meio
            // muro, nao fecha a vista da base de cima.
            CaixaGiradaMaterial(pai, "Composto_MeioMuro_Sapata",
                new Vector3(meio.x, y + 0.09f, meio.y),
                new Vector3(0.50f, 0.18f, seg), giro,
                MaterialConcreto(new Color(0.42f, 0.43f, 0.44f)));
            CaixaGiradaMaterial(pai, "Composto_MeioMuro",
                new Vector3(meio.x, y + 0.50f, meio.y),
                new Vector3(0.36f, 1.0f, seg), giro,
                i % 2 == 0 ? painel : painelAlt);
            CaixaGiradaMaterial(pai, "Composto_MeioMuro_Capa",
                new Vector3(meio.x, y + 1.05f, meio.y),
                new Vector3(0.52f, 0.12f, seg), giro, capa);
            // Pilar interno a cada duas juntas (cantos e
            // aberturas tem pilar proprio, sem duplicar).
            if (i > 0 && i % 2 == 0)
            {
                float yp = AlturaSolo(
                    new Vector3(p0.x, 0f, p0.y));
                CaixaGiradaMaterial(pai,
                    "Composto_MeioMuro_PilarMeio",
                    new Vector3(p0.x, yp + 0.63f, p0.y),
                    new Vector3(0.50f, 1.26f, 0.50f), giro,
                    MaterialConcreto(
                        new Color(0.56f, 0.57f, 0.58f)));
                CaixaGiradaMaterial(pai,
                    "Composto_MeioMuro_PilarMeioCapa",
                    new Vector3(p0.x, yp + 1.32f, p0.y),
                    new Vector3(0.64f, 0.12f, 0.64f), giro, capa);
            }
        }
    }

    // Quadrado de meio muro de uma base: 4 lados, abertura
    // centrada (6,2 m, estrada de 5 m passa) so nos lados
    // por onde a estrada chega; fundo fechado de ponta a
    // ponta. Lance para na face do pilar do canto/abertura.
    private static void MeioMuroBasePlanicie(Transform pai,
        float cx, float cz, float hx, float hz, bool central)
    {
        bool centro = Mathf.Abs(cx) < 6f && Mathf.Abs(cz) < 6f;
        // Lados: 0 leste, 1 oeste, 2 norte, 3 sul.
        bool[] aberto = new bool[4];
        if (central)
        {
            // Frente (p/ o centro) + lados abertos; tras fechado.
            aberto[cx <= 0f ? 0 : 1] = true;
            aberto[2] = aberto[3] = true;
        }
        else if (centro)
        {
            aberto[0] = aberto[1] = true;
        }
        else
        {
            // Posto: lados voltados p/ fora fechados.
            aberto[cx <= 0f ? 0 : 1] = true;
            aberto[cz <= 0f ? 2 : 3] = true;
        }
        Vector2[] cantos =
        {
            new Vector2(cx + hx, cz + hz),
            new Vector2(cx - hx, cz + hz),
            new Vector2(cx - hx, cz - hz),
            new Vector2(cx + hx, cz - hz)
        };
        foreach (Vector2 canto in cantos)
            PilarMeioMuro(pai, canto, false);
        // Cada lado entre dois cantos vizinhos.
        int[][] lados =
        {
            new[] { 3, 0 }, // leste:  sul -> norte
            new[] { 1, 2 }, // oeste:  norte -> sul
            new[] { 1, 0 }, // norte:  oeste -> leste
            new[] { 2, 3 }  // sul:    oeste -> leste
        };
        const float meiaAbertura = 3.1f;
        const float recuoPilar = 0.28f;
        for (int lado = 0; lado < 4; lado++)
        {
            Vector2 a = cantos[lados[lado][0]];
            Vector2 b = cantos[lados[lado][1]];
            Vector2 dir = (b - a).normalized;
            Vector2 meioLado = (a + b) * 0.5f;
            if (!aberto[lado])
            {
                LanceMeioMuro(pai,
                    a + dir * recuoPilar, b - dir * recuoPilar);
            }
            else
            {
                Vector2 g0 = meioLado - dir * meiaAbertura;
                Vector2 g1 = meioLado + dir * meiaAbertura;
                PilarMeioMuro(pai, g0, true);
                PilarMeioMuro(pai, g1, true);
                LanceMeioMuro(pai,
                    a + dir * recuoPilar, g0 - dir * recuoPilar);
                LanceMeioMuro(pai,
                    g1 + dir * recuoPilar, b - dir * recuoPilar);
            }
        }
    }

    // Cercado de MURO DE CONCRETO em volta de cada base do
    // Mapa 1, como na referencia (foto 25/12 22:13): fundo
    // FECHADO e entradas so onde a estrada chega. Central:
    // tras fechado (lado de fora), frente e lados abertos.
    // Posto neutro: os dois lados de tras (para fora)
    // fechados, frente/lados voltados ao centro abertos.
    // Posto do centro: esquerda/direita abertos (avenida e
    // diagonais), cima/baixo fechados. Mesma regra dos
    // portoes de MontarEstradasPlanicie. Muro e visual (quem
    // bloqueia continua base/obstaculo); caixa/barril
    // registram obstaculo pequeno no canto.
    private static void CriarCompostosPlanicie(Transform pai,
        List<Vector3> casinhas)
    {
        OpcoesOrbit.GarantirCarregado();
        bool baixa = OpcoesOrbit.qualidadeGrafica <= 0;
        Color madeira = new Color(0.42f, 0.30f, 0.18f);
        Color caixaCor = new Color(0.55f, 0.42f, 0.26f);
        Color barrilCor = new Color(0.35f, 0.42f, 0.30f);
        System.Random rng = new System.Random(20261229);
        float extremoX = 0f;
        foreach (Vector3 c in casinhas)
            extremoX = Mathf.Max(extremoX, Mathf.Abs(c.x));
        Debug.Log("[Orbit] Mapa1 v29: SEM agua no mapa, chao verde UNLIT, estrada estreita 3,6 m asfalto cinza claro com faixa branca nas bordas e tracejado amarelo no centro (textura + geometria), "
            + "campo = grama procedural verde -- ver log Estrada v29.");
        Debug.Log("[Orbit] Mapas v31: 5 mapas realistas (detail/normal/brilho mapas 2-5, placas Lua/Cratera); Mapa 1 aprovado sem mudanca visual.");
        Debug.Log("[Orbit] Melhorias v33: ceu com sol definido e nuvem com barriga escura/borda prateada, arvore/pedra com tom e silhueta unicos, efeitos de tiro/explosao com poeira de impacto e fumaca mais longa.");
        Debug.Log("[Orbit] Melhorias v32: grama com detalhe fino (laminas) no Mapa 1, sombra de contato mais forte e nos props do composto, grao procedural nas pecas de estrutura (meio muro/caixa/barril/torre); mapa aprovado sem mudanca de layout/cor.");
        Debug.Log("[Orbit] Obstaculos v30: meio muro/pilares, sacos, postes de estrada e decoracoes SOLIDOS (mapa visual igual, so colisao); abertura das estradas livre, voando passa por cima.");
        foreach (Vector3 casinha in casinhas)
        {
            bool central = Mathf.Abs(casinha.x) >= extremoX - 1f;
            MeiasMedidasComposto(central, out float hx, out float hz);
            float cx = casinha.x, cz = casinha.z;
            // MEIO MURO no lugar da grade (26/12 10:14):
            // quadrado baixo de concreto em volta da base,
            // abertura so onde a estrada entra, fundo
            // fechado. Props do composto continuam dentro.
            MeioMuroBasePlanicie(pai, cx, cz, hx, hz, central);
            // Caixas empilhadas num canto, barris no outro.
            float cantoX = cx + (cx <= 0f ? hx - 1.7f : -hx + 1.7f);
            float cantoZ = cz + hz - 1.6f;
            for (int i = 0; i < (baixa ? 2 : 3); i++)
            {
                Vector2 pos = new Vector2(
                    cantoX + (i % 2) * 1.15f - 0.55f,
                    cantoZ - (i / 2) * 1.15f);
                float y = AlturaSolo(new Vector3(pos.x, 0f, pos.y));
                float giroCaixa = (float)rng.NextDouble() * 24f - 12f;
                CaixaGirada(pai, "Composto_Caixa",
                    new Vector3(pos.x, y + 0.5f, pos.y),
                    new Vector3(1.05f, 1.0f, 1.05f),
                    giroCaixa, caixaCor);
                CaixaGirada(pai, "Composto_Caixa_Tampa",
                    new Vector3(pos.x, y + 1.03f, pos.y),
                    new Vector3(1.12f, 0.09f, 1.12f),
                    giroCaixa, caixaCor * 0.82f);
                CaixaGirada(pai, "Composto_Caixa_Faixa",
                    new Vector3(pos.x, y + 0.5f, pos.y),
                    new Vector3(1.09f, 0.16f, 1.09f),
                    giroCaixa, madeira * 0.85f);
                CriarSombraContato(pai,
                    new Vector3(pos.x, y, pos.y), 0.85f);
                ObstaculosOrbit.RegistrarDecoracao(
                    new Vector3(pos.x, y, pos.y), 0.8f);
            }
            float barrilX = cx + (cx <= 0f ? -hx + 1.6f : hx - 1.6f);
            for (int i = 0; i < 2; i++)
            {
                Vector2 pos = new Vector2(barrilX,
                    cz - hz + 1.5f + i * 1.05f);
                float y = AlturaSolo(new Vector3(pos.x, 0f, pos.y));
                GameObject barril = GameObject.CreatePrimitive(
                    PrimitiveType.Cylinder);
                barril.name = "Composto_Barril";
                barril.transform.SetParent(pai, false);
                barril.transform.position =
                    new Vector3(pos.x, y + 0.5f, pos.y);
                barril.transform.localScale =
                    new Vector3(0.85f, 0.5f, 0.85f);
                MeshRenderer mrB =
                    barril.GetComponent<MeshRenderer>();
                if (mrB != null)
                    mrB.sharedMaterial =
                        MaterialEstrutura(barrilCor);
                Collider colB = barril.GetComponent<Collider>();
                if (colB != null) Destroy(colB);
                foreach (float aroY in new[] { 0.24f, 0.76f })
                {
                    GameObject aro = GameObject.CreatePrimitive(
                        PrimitiveType.Cylinder);
                    aro.name = "Composto_Barril_Aro";
                    aro.transform.SetParent(pai, false);
                    aro.transform.position =
                        new Vector3(pos.x, y + aroY, pos.y);
                    aro.transform.localScale =
                        new Vector3(0.90f, 0.035f, 0.90f);
                    MeshRenderer mrA =
                        aro.GetComponent<MeshRenderer>();
                    if (mrA != null)
                        mrA.sharedMaterial = MaterialEstrutura(
                            new Color(0.22f, 0.24f, 0.26f));
                    Collider colA = aro.GetComponent<Collider>();
                    if (colA != null) Destroy(colA);
                }
                CriarSombraContato(pai,
                    new Vector3(pos.x, y, pos.y), 0.62f);
                ObstaculosOrbit.RegistrarDecoracao(
                    new Vector3(pos.x, y, pos.y), 0.6f);
            }
            // Cercado menos vazio (26/12, melhoria 2): caixa
            // empilhada, poste de luz 3D no canto livre e, fora
            // da Baixa, barril extra + sacos de areia no fundo.
            {
                float yPilha = AlturaSolo(
                    new Vector3(cantoX - 0.55f, 0f, cantoZ));
                CaixaGirada(pai, "Composto_Caixa_Pilha",
                    new Vector3(cantoX - 0.55f, yPilha + 1.42f,
                        cantoZ),
                    new Vector3(0.85f, 0.82f, 0.85f),
                    (float)rng.NextDouble() * 30f - 15f,
                    caixaCor * 1.08f);
                Vector2 postePos = new Vector2(cantoX,
                    cz - hz + 1.7f);
                float yPoste = AlturaSolo(
                    new Vector3(postePos.x, 0f, postePos.y));
                ModeloOrbit.PlugarEmPosicao(pai,
                    "Modelos3D/Decoracao_PosteLuz",
                    new Vector3(postePos.x, yPoste, postePos.y),
                    cx <= 0f ? 90f : -90f,
                    new ModeloOrbit.Opcoes
                    {
                        nomeSuporte = "Composto_PosteLuz",
                        tamanhoAlvo = 3.4f,
                        usarAltura = true,
                        ancoragem = ModeloOrbit.Ancoragem.Base,
                        giroYGraus = ModeloOrbit.AjusteGiro.Decoracao
                    });
                CriarSombraContato(pai,
                    new Vector3(postePos.x, yPoste, postePos.y),
                    0.55f);
                ObstaculosOrbit.RegistrarDecoracao(
                    new Vector3(postePos.x, yPoste, postePos.y),
                    0.45f);
                LuzVisual(pai, new Vector3(postePos.x,
                    yPoste + 3.25f, postePos.y),
                    new Color(1f, 0.88f, 0.55f), 0.17f);
                PocoDeLuz(pai, new Vector3(postePos.x,
                    yPoste + 0.06f, postePos.y),
                    new Color(1f, 0.88f, 0.55f), 2.4f);
                if (!baixa)
                {
                    Vector2 barrilExtra = new Vector2(
                        barrilX + (cx <= 0f ? 1.0f : -1.0f),
                        cz - hz + 1.5f);
                    float yBE = AlturaSolo(new Vector3(
                        barrilExtra.x, 0f, barrilExtra.y));
                    GameObject barril2 = GameObject.CreatePrimitive(
                        PrimitiveType.Cylinder);
                    barril2.name = "Composto_Barril_Extra";
                    barril2.transform.SetParent(pai, false);
                    barril2.transform.position = new Vector3(
                        barrilExtra.x, yBE + 0.5f, barrilExtra.y);
                    barril2.transform.localScale =
                        new Vector3(0.85f, 0.5f, 0.85f);
                    MeshRenderer mrBE =
                        barril2.GetComponent<MeshRenderer>();
                    if (mrBE != null)
                        mrBE.sharedMaterial = MaterialEstrutura(
                            barrilCor * 1.15f);
                    Collider colBE =
                        barril2.GetComponent<Collider>();
                    if (colBE != null) Destroy(colBE);
                    ObstaculosOrbit.RegistrarDecoracao(
                        new Vector3(barrilExtra.x, yBE,
                            barrilExtra.y), 0.6f);
                    // Sacos de areia encostados no muro do fundo
                    // (lado fechado, de fora): fileira baixa.
                    float sacoX = cx + (cx <= 0f ? -hx + 1.0f
                        : hx - 1.0f);
                    for (int i = 0; i < 5; i++)
                    {
                        float sacoZ = cz - 2.1f + i * 1.05f;
                        float ySaco = AlturaSolo(
                            new Vector3(sacoX, 0f, sacoZ));
                        CriarSombraContato(pai,
                            new Vector3(sacoX, ySaco, sacoZ),
                            0.68f);
                        ObstaculosOrbit.RegistrarDecoracao(
                            new Vector3(sacoX, ySaco, sacoZ),
                            0.55f);
                        CaixaGirada(pai, "Composto_SacoAreia",
                            new Vector3(sacoX, ySaco + 0.28f,
                                sacoZ),
                            new Vector3(0.75f, 0.55f, 1.0f),
                            (float)rng.NextDouble() * 16f - 8f,
                            new Color(0.58f, 0.52f, 0.38f));
                        if (i % 2 == 0)
                            CaixaGirada(pai,
                                "Composto_SacoAreia_Top",
                                new Vector3(sacoX,
                                    ySaco + 0.80f, sacoZ + 0.18f),
                                new Vector3(0.70f, 0.48f, 0.92f),
                                (float)rng.NextDouble() * 16f - 8f,
                                new Color(0.64f, 0.57f, 0.42f));
                    }
                }
            }
            if (baixa) continue;
            // Torre de vigia de madeira no canto de tras:
            // 4 pernas, plataforma e telhado em cone.
            Vector2 torre = new Vector2(
                cx + (cx <= 0f ? -hx + 1.8f : hx - 1.8f),
                cz + hz - 1.8f);
            float yT = AlturaSolo(new Vector3(torre.x, 0f, torre.y));
            foreach (float ox in new[] { -0.75f, 0.75f })
            foreach (float oz in new[] { -0.75f, 0.75f })
                CaixaGirada(pai, "Composto_Torre_Perna",
                    new Vector3(torre.x + ox, yT + 1.6f,
                        torre.y + oz),
                    new Vector3(0.18f, 3.2f, 0.18f), 0f, madeira);
            CaixaGirada(pai, "Composto_Torre_Plataforma",
                new Vector3(torre.x, yT + 3.3f, torre.y),
                new Vector3(2.3f, 0.18f, 2.3f), 0f, madeira * 1.1f);
            CaixaGirada(pai, "Composto_Torre_Cabine",
                new Vector3(torre.x, yT + 4.0f, torre.y),
                new Vector3(1.7f, 1.2f, 1.7f), 0f, caixaCor);
            ModeloOrbit.ParteCone(pai, "Composto_Torre_Telhado",
                new Vector3(torre.x, yT + 5.05f, torre.y),
                new Vector3(2.9f, 1.0f, 2.9f), Vector3.zero,
                new Color(0.45f, 0.28f, 0.16f));
            // Guarda-corpo, escada e antena com luz (detalhe).
            foreach (float ox in new[] { -1.05f, 1.05f })
                CaixaGirada(pai, "Composto_Torre_Guarda",
                    new Vector3(torre.x + ox, yT + 3.85f, torre.y),
                    new Vector3(0.08f, 0.08f, 2.2f), 0f, madeira);
            for (int deg = 0; deg < 6; deg++)
                CaixaGirada(pai, "Composto_Torre_Degrau",
                    new Vector3(torre.x + 1.0f,
                        yT + 0.45f + deg * 0.52f, torre.y),
                    new Vector3(0.55f, 0.07f, 0.22f), 0f,
                    madeira * 1.15f);
            CaixaGirada(pai, "Composto_Torre_Antena",
                new Vector3(torre.x + 0.65f, yT + 6.0f,
                    torre.y + 0.65f),
                new Vector3(0.05f, 1.9f, 0.05f), 0f,
                new Color(0.20f, 0.22f, 0.25f));
            CaixaGirada(pai, "Composto_Torre_Luz",
                new Vector3(torre.x + 0.65f, yT + 6.98f,
                    torre.y + 0.65f),
                new Vector3(0.16f, 0.16f, 0.16f), 0f,
                new Color(1f, 0.25f, 0.18f));
            CriarSombraContato(pai,
                new Vector3(torre.x, yT, torre.y), 1.55f);
            ObstaculosOrbit.RegistrarDecoracao(
                new Vector3(torre.x, yT, torre.y), 1.2f);
        }
    }

    // Centro do riacho da Planicie num z dado (mesma curva na
    // fita de agua e nas pontinhas).
    private static float CentroRiachoPlanicie(float baseX, float z)
    {
        // Curvas bem visiveis de cima (26/12 10:30: estava
        // reto demais): duas ondas somadas fazem o S do
        // riacho descendo de cima para baixo do mapa.
        float fase = baseX < 0f ? 0.7f : 2.4f;
        return baseX
            + Mathf.Sin(z * 0.075f + fase) * 5.8f
            + Mathf.Sin(z * 0.031f + fase * 1.7f) * 2.6f;
    }

    // Inclinacao da curva (dx/dz) p/ a margem acompanhar
    // perpendicular ao fluxo, sem esticar nas curvas.
    private static float InclinacaoRiachoPlanicie(float baseX,
        float z)
    {
        float fase = baseX < 0f ? 0.7f : 2.4f;
        return Mathf.Cos(z * 0.075f + fase) * 5.8f * 0.075f
            + Mathf.Cos(z * 0.031f + fase * 1.7f)
                * 2.6f * 0.031f;
    }

    // Fita seguindo o relevo (margem/leito) ou em nivel
    // plano (agua: as duas bordas na mesma altura, como
    // superficie de verdade, nao fita inclinada colada no
    // morro). Largura varia ao longo do curso (estreita e
    // alarga como riacho natural) com o mesmo fator nas tres
    // camadas; UV v corre ao longo do fluxo p/ a textura da
    // agua deslizar (AguaOrbit.fluxoRiacho).
    private static GameObject FitaRiachoPlanicie(Transform pai,
        string nome, float baseX, float meiaLargura,
        float alturaExtra, Material material, float zMax,
        bool nivelPlano = false)
    {
        int passos = 340;
        Vector3[] vertices = new Vector3[(passos + 1) * 2];
        Vector3[] normais = new Vector3[vertices.Length];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangulos = new int[passos * 6];
        float fase = baseX < 0f ? 0.7f : 2.4f;
        for (int i = 0; i <= passos; i++)
        {
            float z = Mathf.Lerp(-zMax, zMax, i / (float)passos);
            float cx = CentroRiachoPlanicie(baseX, z);
            float fatorLargura = 0.78f + 0.42f
                * (0.5f + 0.5f * Mathf.Sin(z * 0.10f + fase * 2f));
            // Ponta a ponta (26/12 13:40: "a agua ainda nao
            // indo ate a pedra, faca comecar na ponta do
            // mapa onde nao da para ir ate a outra ponta"):
            // a altura SEGUE o terreno (suavizada) ate alem
            // da ultima fileira de pedras -- congelar em
            // |z| 56 fazia o relevo cobrir a fita antes da
            // cerca e a agua cortava na grama. Fora do mapa
            // o terreno cai no barranco e o riacho desce
            // junto, passando por baixo das pedras.
            float yCentro = (AlturaSolo(new Vector3(
                    CentroRiachoPlanicie(baseX, z - 3f), 0f, z - 3f))
                + AlturaSolo(new Vector3(cx, 0f, z)) * 2f
                + AlturaSolo(new Vector3(
                    CentroRiachoPlanicie(baseX, z + 3f), 0f, z + 3f)))
                * 0.25f;
            // Descida de cima (+z) para baixo (-z): a agua
            // nasce um pouco mais alta no topo e desce suave.
            float descida = nivelPlano ? z * 0.004f : 0f;
            // Fora da area jogavel o riacho alarga um pouco,
            // como rio saindo do mapa entre as pedras.
            fatorLargura *= 1f + 0.35f
                * Mathf.SmoothStep(58f, 78f, Mathf.Abs(z));
            float inclinacao = InclinacaoRiachoPlanicie(baseX, z);
            Vector2 normal = new Vector2(1f, -inclinacao).normalized;
            for (int lado = 0; lado < 2; lado++)
            {
                float afast = (lado == 0
                    ? -meiaLargura : meiaLargura) * fatorLargura;
                float x = cx + normal.x * afast;
                float zz = z + normal.y * afast;
                float y = (nivelPlano
                    ? yCentro + descida
                    : AlturaSolo(new Vector3(x, 0f,
                        zz)))
                    + alturaExtra;
                int v = i * 2 + lado;
                vertices[v] = new Vector3(x, y, zz);
                normais[v] = Vector3.up;
                uvs[v] = new Vector2(lado, z * 0.20f);
            }
            if (i < passos)
            {
                int t = i * 6, v = i * 2;
                triangulos[t] = v;
                triangulos[t + 1] = v + 2;
                triangulos[t + 2] = v + 1;
                triangulos[t + 3] = v + 1;
                triangulos[t + 4] = v + 2;
                triangulos[t + 5] = v + 3;
            }
        }
        Mesh malha = new Mesh { name = nome };
        malha.vertices = vertices;
        malha.normals = normais;
        malha.uv = uvs;
        malha.triangles = triangulos;
        malha.RecalculateBounds();
        GameObject obj = new GameObject(nome);
        obj.transform.SetParent(pai, false);
        obj.AddComponent<MeshFilter>().sharedMesh = malha;
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        // Rio nao recebe sombra (26/12 19:24): o movimento
        // de descida e so aqui, na fita estreita do rio
        // (espuma correndo), nunca no campo inteiro.
        mr.receiveShadows = false;
        return obj;
    }

    // Agua do riacho com textura procedural (foto 25/12
    // 22:13: fita azul chapada): fundo verde-azulado escuro
    // no meio, raso claro nas bordas, fios de espuma e
    // brilho correndo ao longo do fluxo, alfa dissolvendo na
    // margem. Normal map de ondulacao p/ o sol cintilar.
    // Textura repete no v; o fluxo anima o offset.
    private static Material materialAguaRiacho;
    private static Material MaterialAguaRiacho()
    {
        if (materialAguaRiacho != null) return materialAguaRiacho;
        // Agua CLARA do Simple Water Shader URP que ele
        // baixou (26/12: "a agua tem que ser pouco clara, a
        // que esta la esta escura"): Water_mat_03, a mais
        // clara do pacote, no zip
        // OrbitDominion_AguaClaraGrade.zip. Ele tambem
        // colore por profundidade, entao o fundo e o raso
        // ficam claros e PERTO um do outro (oscilacao de
        // profundidade nao muda a cor = nao pisca) e a
        // fita subiu p/ 0,30 m sobre o leito claro.
        // CORRECAO 26/12 13:56 (foto dele: "agua no mapa
        // todo"): o shadergraph Simple Water (M_AguaClara)
        // colore/refrata por Scene Depth + Scene Color e,
        // com a textura de profundidade ligada na qualidade
        // Media/Alta, a agua vazou para o campo inteiro.
        // Fora ele do riacho: fica so a agua procedural
        // azul abaixo (fita estreita, alfa dissolvendo na
        // margem, espuma correndo por cima). O material
        // M_AguaClara continua no projeto, sem uso aqui.
        Material aguaClara = null;
        if (aguaClara != null)
        {
            Material mc = new Material(aguaClara)
                { name = "Material_Agua_Riacho_Clara" };
            // Propriedades conferidas no shadergraph do
            // pacote (nomes gerados, sem _MainTex).
            if (mc.HasProperty(
                "Color_36218622185947c6a5ae36366d8e21d8"))
                mc.SetColor(
                    "Color_36218622185947c6a5ae36366d8e21d8",
                    new Color(0.015f, 0.32f, 0.82f, 0.94f));
            if (mc.HasProperty(
                "Color_93e06cd551a5449091bcde90b46765a0"))
                mc.SetColor(
                    "Color_93e06cd551a5449091bcde90b46765a0",
                    new Color(0.22f, 0.62f, 1.00f, 0.62f));
            if (mc.HasProperty(
                "Vector1_687f54e8c371429f86b9eaab0e7dfe3e"))
                mc.SetFloat(
                    "Vector1_687f54e8c371429f86b9eaab0e7dfe3e",
                    0.72f); // Normal Strenght
            if (mc.HasProperty(
                "Vector1_7273530c27a34c9f8ee5723b84f96baa"))
                mc.SetFloat(
                    "Vector1_7273530c27a34c9f8ee5723b84f96baa",
                    0.06f); // Displacement
            if (mc.HasProperty(
                "Vector1_55003dfa023448c3bffa42f3ca4a99a4"))
                mc.SetFloat(
                    "Vector1_55003dfa023448c3bffa42f3ca4a99a4",
                    0.20f); // Distortion Power
            if (mc.HasProperty(
                "Vector2_4351ac2be1d74054986ec5378db9d578"))
                mc.SetVector(
                    "Vector2_4351ac2be1d74054986ec5378db9d578",
                    new Vector4(6f, 6f, 0f, 0f)); // Normal Tiling
            materialAguaRiacho = mc;
            Debug.Log("[Orbit] Mapa1 v5: agua AZUL clara "
                + "(fundo/raso azuis, sem verde) + grade com "
                + "recuo nas pontas, sem cruzar canto/portao.");
            return materialAguaRiacho;
        }
        // Sem o zip: agua procedural, tambem clareada.
        // NAO usar o Shader Water antigo do Drive aqui
        // (foto 26/12 07:04: "agua piscando, nao ta legal").
        // Ele colore por profundidade (Scene Depth) e a
        // fita do riacho fica so ~0,12 m acima do leito:
        // diferenca de profundidade minima, somada ao ruido
        // rapido do pacote (_Speed_Noise 300), faz a cor
        // oscilar quadro a quadro. A agua procedural abaixo
        // e calma, sem profundidade, e o fluxo lento do
        // AguaOrbit da o movimento. O M_AguaRealista do zip
        // fica sem uso no riacho (nao apagar do projeto).
        const int L = 512;
        Texture2D tex = new Texture2D(L, L, TextureFormat.RGBA32,
            true)
        { name = "Riacho_Agua_Tex",
          wrapMode = TextureWrapMode.Repeat,
          anisoLevel = 8, filterMode = FilterMode.Trilinear };
        Texture2D normal = new Texture2D(L, L,
            TextureFormat.RGBA32, true, true)
        { name = "Riacho_Agua_Normal",
          wrapMode = TextureWrapMode.Repeat };
        Color[] pixels = new Color[L * L];
        Color[] pixelsNormal = new Color[L * L];
        Color fundo = new Color(0.02f, 0.30f, 0.78f);
        Color meio = new Color(0.05f, 0.48f, 0.94f);
        Color raso = new Color(0.30f, 0.70f, 1.00f);
        for (int y = 0; y < L; y++)
        for (int x = 0; x < L; x++)
        {
            float u = x / (float)L;          // atravessando
            float v = y / (float)L;          // ao longo do fluxo
            float centro = 1f - Mathf.Abs(u - 0.5f) * 2f;
            // Ondulacao alongada no sentido do fluxo (tileavel
            // no v por usar frequencias inteiras).
            float onda = Mathf.Sin((v * 6f + u * 2.2f)
                    * 6.2831f) * 0.5f
                + Mathf.Sin((v * 13f - u * 4.5f) * 6.2831f) * 0.3f
                + Mathf.Sin((v * 27f + u * 9f) * 6.2831f) * 0.2f;
            // Ruido por senos de frequencia inteira: a
            // textura emenda sem corte ao repetir no fluxo.
            float ruido = 0.5f + 0.5f
                * Mathf.Sin((v * 9f + u * 3f) * 6.2831f)
                * Mathf.Sin((v * 5f - u * 7f) * 6.2831f);
            Color cor = Color.Lerp(raso, meio,
                Mathf.SmoothStep(0.05f, 0.55f, centro));
            cor = Color.Lerp(cor, fundo,
                Mathf.SmoothStep(0.55f, 1f, centro) * 0.85f);
            cor *= 0.96f + onda * 0.05f + ruido * 0.06f;
            // Caustica fina (26/12: textura mais realista):
            // rede de luzinhas do sol no fundo raso.
            float caustica = Mathf.Pow(0.5f + 0.5f
                * Mathf.Sin((v * 31f + u * 13f) * 6.2831f)
                * Mathf.Sin((v * 23f - u * 19f) * 6.2831f), 4f);
            cor = Color.Lerp(cor, new Color(0.75f, 0.92f, 1.00f),
                caustica * 0.14f * centro);
            // Fios de espuma correndo, mais perto das bordas.
            float fio = Mathf.SmoothStep(0.55f, 0.95f,
                    0.5f + 0.28f
                        * Mathf.Sin((v * 4f + u * 11f) * 6.2831f)
                        + 0.22f
                        * Mathf.Sin((v * 7f - u * 5f) * 6.2831f))
                * (0.35f + 0.65f * (1f - centro));
            cor = Color.Lerp(cor, new Color(0.88f, 0.96f, 1.00f),
                fio * 0.22f);
            // Brilho especular desenhado em faixas do fluxo.
            float brilho = Mathf.Pow(Mathf.Max(0f, onda), 3f)
                * centro;
            cor = Color.Lerp(cor, new Color(0.65f, 0.88f, 1.00f),
                brilho * 0.16f);
            cor.a = Mathf.SmoothStep(0f, 0.13f, centro) * 0.97f;
            pixels[y * L + x] = cor;
            // Normal a partir da mesma ondulacao.
            float dx = Mathf.Cos((v * 13f - u * 4.5f) * 6.2831f)
                * 0.35f;
            float dy = Mathf.Cos((v * 6f + u * 2.2f) * 6.2831f)
                * 0.45f
                + Mathf.Cos((v * 27f + u * 9f) * 6.2831f) * 0.2f;
            Vector3 nrm = new Vector3(dx, dy, 1f).normalized;
            pixelsNormal[y * L + x] = new Color(
                nrm.x * 0.5f + 0.5f, nrm.y * 0.5f + 0.5f,
                nrm.z * 0.5f + 0.5f, 1f);
        }
        tex.SetPixels(pixels);
        tex.Apply(true);
        normal.SetPixels(pixelsNormal);
        normal.Apply(true);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        bool urp = shader != null;
        if (!urp) shader = Shader.Find("Standard");
        Material m = new Material(shader)
            { name = "Material_Agua_Riacho" };
        m.mainTexture = tex;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_BumpMap"))
        {
            m.SetTexture("_BumpMap", normal);
            m.EnableKeyword("_NORMALMAP");
            if (m.HasProperty("_BumpScale"))
                m.SetFloat("_BumpScale", 0.35f);
        }
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend",
            (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend",
            (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.renderQueue = 2960;
        if (urp && m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
        }
        if (m.HasProperty("_Smoothness"))
            m.SetFloat("_Smoothness", 0.82f);
        if (m.HasProperty("_Metallic"))
            m.SetFloat("_Metallic", 0f);
        materialAguaRiacho = m;
        return m;
    }

    // Margem/leito do riacho: alfa dissolvendo nas bordas
    // (sem fita de areia com recorte duro na grama), lama
    // molhada escura encostando na agua.
    private static Material materialMargemRiacho;
    private static Material MaterialMargemRiacho()
    {
        if (materialMargemRiacho != null)
            return materialMargemRiacho;
        const int L = 256;
        Texture2D tex = new Texture2D(L, L, TextureFormat.RGBA32,
            true)
        { name = "Riacho_Margem_Tex",
          wrapMode = TextureWrapMode.Repeat,
          anisoLevel = 8, filterMode = FilterMode.Trilinear };
        Color[] pixels = new Color[L * L];
        Color molhada = new Color(0.34f, 0.36f, 0.30f);
        Color areia = new Color(0.72f, 0.66f, 0.50f);
        for (int y = 0; y < L; y++)
        for (int x = 0; x < L; x++)
        {
            float u = x / (float)L;
            float centro = 1f - Mathf.Abs(u - 0.5f) * 2f;
            float vMargem = y / (float)L;
            float ruido = 0.5f + 0.5f
                * Mathf.Sin((vMargem * 8f + u * 5f) * 6.2831f)
                * Mathf.Sin((vMargem * 3f - u * 9f) * 6.2831f);
            Color cor = Color.Lerp(areia, molhada,
                Mathf.SmoothStep(0.35f, 0.95f, centro));
            cor *= 0.86f + ruido * 0.28f;
            cor.a = Mathf.SmoothStep(0.02f, 0.42f, centro)
                * 0.96f;
            pixels[y * L + x] = cor;
        }
        tex.SetPixels(pixels);
        tex.Apply(true);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        bool urp = shader != null;
        if (!urp) shader = Shader.Find("Standard");
        Material m = new Material(shader)
            { name = "Material_Margem_Riacho" };
        m.mainTexture = tex;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend",
            (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend",
            (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.renderQueue = 2940;
        if (urp && m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
        }
        if (m.HasProperty("_Smoothness"))
            m.SetFloat("_Smoothness", 0.35f);
        materialMargemRiacho = m;
        return m;
    }

    // Camada de fluxo do riacho (26/12 10:38: "a agua esta
    // parada, quero sensacao de estar descendo"): o shader
    // Simple Water da agua azul nao tem _MainTex, entao o
    // offset do AguaOrbit nao mexia em nada e a ondulacao
    // dele nao se ve de cima. Esta fita fina por cima da
    // agua, com fios de espuma alongados no sentido do
    // curso, desliza de verdade (AguaOrbit.fluxoRiacho):
    // a espuma correndo para baixo e o que o olho le como
    // agua descendo. Alfa baixo p/ nao lavar o azul.
    private static Material materialFluxoRiacho;
    private static Material MaterialFluxoRiacho()
    {
        if (materialFluxoRiacho != null)
            return materialFluxoRiacho;
        const int L = 512;
        Texture2D tex = new Texture2D(L, L,
            TextureFormat.RGBA32, true)
        { name = "Riacho_Fluxo_Tex",
          wrapMode = TextureWrapMode.Repeat,
          anisoLevel = 8, filterMode = FilterMode.Trilinear };
        Color[] pixels = new Color[L * L];
        for (int y = 0; y < L; y++)
        for (int x = 0; x < L; x++)
        {
            float u = x / (float)L;   // atravessando
            float v = y / (float)L;   // ao longo do fluxo
            float centro = 1f - Mathf.Abs(u - 0.5f) * 2f;
            // Fios alongados: faixas estreitas em u que
            // serpenteiam em v (frequencias inteiras em v
            // p/ emendar sem corte ao repetir).
            float fio = Mathf.Pow(0.5f + 0.5f
                * Mathf.Sin((u * 14f
                    + 0.55f * Mathf.Sin(v * 6.2831f * 3f)
                    + 0.30f * Mathf.Sin(v * 6.2831f * 7f))
                    * 6.2831f), 6f);
            // Riscos curtos correndo: dashes alongados em v
            // comecando e terminando, como espuma levada.
            float risco = Mathf.Pow(0.5f + 0.5f
                * Mathf.Sin((v * 5f + u * 9f) * 6.2831f), 3f)
                * Mathf.Pow(0.5f + 0.5f
                    * Mathf.Sin((v * 11f - u * 17f)
                        * 6.2831f), 2f);
            float alfa = (fio * 0.55f + risco * 0.45f)
                * Mathf.SmoothStep(0f, 0.35f, centro);
            pixels[y * L + x] = new Color(0.90f, 0.97f, 1.00f,
                Mathf.Clamp01(alfa) * 0.80f);
        }
        tex.SetPixels(pixels);
        tex.Apply(true);
        Shader shader = Shader.Find(
            "Universal Render Pipeline/Lit");
        bool urp = shader != null;
        if (!urp) shader = Shader.Find("Standard");
        Material m = new Material(shader)
            { name = "Material_Fluxo_Riacho" };
        m.mainTexture = tex;
        if (m.HasProperty("_BaseMap"))
            m.SetTexture("_BaseMap", tex);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend",
            (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering
            .BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.renderQueue = 2970; // acima da agua (2960)
        if (urp && m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
        }
        if (m.HasProperty("_Smoothness"))
            m.SetFloat("_Smoothness", 0.9f);
        if (m.HasProperty("_Metallic"))
            m.SetFloat("_Metallic", 0f);
        materialFluxoRiacho = m;
        return m;
    }

    // Dois riachos sinuosos cortando a Planicie de cima a
    // baixo (referencia: agua serpenteando entre os postos),
    // com margem de areia e pontinha de madeira onde cada
    // estrada da rede cruza (avenida, diagonais e aneis).
    // Agua atravessavel, como a lagoa: e leitura visual.
    private static void CriarRiachosPlanicie(Transform pai,
        Vector2 tamanhoMapa, List<Vector2[]> trechos)
    {
        // Riacho de PONTA A PONTA (26/12 13:40): comeca
        // alem da ultima fileira de pedras (63+18=81),
        // onde ninguem alcanca, cruza o mapa inteiro
        // descendo e some alem das pedras do outro lado.
        float zMax = tamanhoMapa.y * 0.5f + 25f;
        Color madeira = new Color(0.56f, 0.42f, 0.25f);
        foreach (float baseX in new[] { -14f, 14f })
        {
            // Tres camadas: margem de areia dissolvendo na
            // grama, leito de lama molhada e agua em nivel
            // plano com textura/fluxo (nao mais fita azul).
            // Riacho mais legivel de cima (26/12, melhoria 3):
            // um pouco mais largo e margem molhada escura,
            // mantendo a agua procedural calma (sem o shader
            // de profundidade que piscava).
            FitaRiachoPlanicie(pai, "Riacho_Margem", baseX,
                3.15f, 0.04f, MaterialMargemRiacho(), zMax);
            FitaRiachoPlanicie(pai, "Riacho_Leito", baseX,
                2.35f, 0.07f,
                MaterialEstrutura(new Color(0.24f, 0.36f, 0.44f)),
                zMax);
            GameObject agua = FitaRiachoPlanicie(pai,
                "Riacho_Agua", baseX, 1.95f, 0.30f,
                MaterialAguaRiacho(), zMax, true);
            AguaOrbit fluxo = agua.AddComponent<AguaOrbit>();
            fluxo.fluxoRiacho = true;
            fluxo.corBase = new Color(0.22f, 0.62f, 1.00f, 0.94f);
            // Fios de espuma correndo por cima da agua azul:
            // e esta camada que da a sensacao de descida.
            GameObject fios = FitaRiachoPlanicie(pai,
                "Riacho_Fluxo", baseX, 1.60f, 0.37f,
                MaterialFluxoRiacho(), zMax, true);
            AguaOrbit fluxoFios =
                fios.AddComponent<AguaOrbit>();
            fluxoFios.fluxoRiacho = true;
            // Pedras 3D do bioma encostadas nas margens,
            // longe dos cruzamentos com estrada/pontinha.
            OpcoesOrbit.GarantirCarregado();
            bool baixaRiacho = OpcoesOrbit.qualidadeGrafica <= 0;
            System.Random rngRiacho = new System.Random(
                baseX < 0f ? 20261231 : 20261232);
            float passoPedra = baixaRiacho ? 10f : 6.5f;
            // Pedrinhas so no trecho jogavel (a fita segue
            // escondida sob as pedras da borda alem dele).
            for (float z = -52f; z < 53f; z += passoPedra)
            {
                float cxPedra = CentroRiachoPlanicie(baseX, z);
              foreach (float ladoPedra in new[] { -1f, 1f })
              {
                if (rngRiacho.NextDouble() < (baixaRiacho ? 0.45 : 0.2))
                    continue;
                Vector2 posPedra = new Vector2(
                    cxPedra + ladoPedra * (2.6f
                        + (float)rngRiacho.NextDouble() * 0.9f),
                    z + (float)rngRiacho.NextDouble() * 3f);
                bool pertoEstrada = false;
                foreach (Vector2[] trechoPedra in trechos)
                for (int i = 0; i + 1 < trechoPedra.Length; i++)
                {
                    Vector2 ab = trechoPedra[i + 1]
                        - trechoPedra[i];
                    float tPedra = Mathf.Clamp01(Vector2.Dot(
                        posPedra - trechoPedra[i], ab)
                        / Mathf.Max(0.001f, ab.sqrMagnitude));
                    if (Vector2.Distance(posPedra,
                        trechoPedra[i] + ab * tPedra) < 4.5f)
                        pertoEstrada = true;
                }
                if (pertoEstrada) continue;
                float yPedra = AlturaSolo(
                    new Vector3(posPedra.x, 0f, posPedra.y));
                PedraBarranco(pai,
                    new Vector3(posPedra.x, yPedra, posPedra.y),
                    0.34f + (float)rngRiacho.NextDouble() * 0.30f,
                    rngRiacho);
              }
            }
            // Pontinhas no cruzamento REAL da estrada com o
            // riacho (foto 25/12 22:07: placa marrom gigante
            // fora do centro da estrada). Acha onde cada trecho
            // cruza a curva do riacho, alinha pelo sentido do
            // trecho e monta deck de tabuas na largura da
            // estrada, baixo, com vigas e guarda de postes.
            List<Vector2> feitas = new List<Vector2>();
            foreach (Vector2[] trecho in trechos)
            {
                for (int i = 0; i + 1 < trecho.Length; i++)
                {
                    Vector2 a = trecho[i], b = trecho[i + 1];
                    float da = a.x - CentroRiachoPlanicie(baseX, a.y);
                    float db = b.x - CentroRiachoPlanicie(baseX, b.y);
                    if (da == 0f || da * db > 0f) continue;
                    float t = da / (da - db);
                    Vector2 cruz = Vector2.Lerp(a, b, t);
                    if (Mathf.Abs(cruz.y) > zMax - 2f) continue;
                    bool perto = false;
                    foreach (Vector2 f in feitas)
                        if (Vector2.Distance(f, cruz) < 13f)
                            perto = true;
                    if (perto) continue;
                    feitas.Add(cruz);
                    Vector2 dir = (b - a).normalized;
                    float giro = Mathf.Atan2(dir.x, dir.y)
                        * Mathf.Rad2Deg;
                    Vector2 perp = new Vector2(-dir.y, dir.x);
                    float y = AlturaSolo(
                        new Vector3(cruz.x, 0f, cruz.y));
                    // Deck em ARCO suave seguindo a estrada
                    // (foto 26/12 07:04: placa marrom chapada,
                    // pontas flutuando/deslocadas da rua).
                    // Comprimento cobre margem a margem (agua
                    // 3,4 m + margens ~5,5 m), largura da
                    // estrada, tabuas com fresta e tom alternado
                    // forte p/ ler madeira de cima, vigas por
                    // baixo acompanhando o arco, guarda dos dois
                    // lados e cabeceira de pedra nas pontas
                    // assentando na margem. Altura interpola
                    // entre as duas margens: sem degrau na rua.
                    const float comprimento = 9.4f;
                    const float largura = 5.2f;
                    Vector2 pontaA = cruz - dir * (comprimento * 0.5f);
                    Vector2 pontaB = cruz + dir * (comprimento * 0.5f);
                    float yA = AlturaSolo(
                        new Vector3(pontaA.x, 0f, pontaA.y));
                    float yB = AlturaSolo(
                        new Vector3(pontaB.x, 0f, pontaB.y));
                    System.Func<float, float> alturaDeck = ao =>
                    {
                        float tt = ao / comprimento + 0.5f;
                        float arco = Mathf.Sin(tt * Mathf.PI) * 0.42f;
                        return Mathf.Lerp(yA, yB, tt) + 0.22f + arco;
                    };
                    int tabuas = 13;
                    for (int k = 0; k < tabuas; k++)
                    {
                        float ao = -comprimento * 0.5f
                            + comprimento * (k + 0.5f) / tabuas;
                        Vector2 pos = cruz + dir * ao;
                        // Deck de METAL/asfalto (26/12):
                        // chapa escura alternando tom, faixa
                        // branca nas bordas e tracejado
                        // amarelo no centro, casando com a
                        // estrada de asfalto do Mapa 1.
                        CaixaGirada(pai, "Riacho_Pontinha_Chapa",
                            new Vector3(pos.x, alturaDeck(ao), pos.y),
                            new Vector3(largura, 0.16f,
                                comprimento / tabuas - 0.05f),
                            giro, new Color(0.20f, 0.22f, 0.26f)
                                * (k % 2 == 0 ? 1.12f : 0.92f));
                        foreach (float ladoFaixa in new[] { -1f, 1f })
                        {
                            Vector2 posF = pos + perp * ladoFaixa
                                * (largura * 0.5f - 0.42f);
                            CaixaGirada(pai, "Riacho_Pontinha_Faixa",
                                new Vector3(posF.x,
                                    alturaDeck(ao) + 0.09f, posF.y),
                                new Vector3(0.20f, 0.03f,
                                    comprimento / tabuas - 0.05f),
                                giro, new Color(0.88f, 0.90f, 0.92f));
                        }
                        if (k % 2 == 0)
                            CaixaGirada(pai, "Riacho_Pontinha_Tracejado",
                                new Vector3(pos.x,
                                    alturaDeck(ao) + 0.09f, pos.y),
                                new Vector3(0.24f, 0.03f,
                                    comprimento / tabuas * 0.62f),
                                giro, new Color(0.95f, 0.75f, 0.20f));
                    }
                    // Vigas longitudinais em trechos sob o arco
                    // + guarda (trilho alto, trilho medio, postes
                    // assentados no deck) dos dois lados.
                    foreach (float lado in new[] { -1f, 1f })
                    {
                        Vector2 eixo = cruz
                            + perp * lado * (largura * 0.5f - 0.18f);
                        int trechosViga = 6;
                        for (int k = 0; k < trechosViga; k++)
                        {
                            float ao = -comprimento * 0.5f
                                + comprimento * (k + 0.5f) / trechosViga;
                            Vector2 posV = eixo + dir * ao;
                            CaixaGirada(pai, "Riacho_Pontinha_Viga",
                                new Vector3(posV.x,
                                    alturaDeck(ao) - 0.22f, posV.y),
                                new Vector3(0.30f, 0.34f,
                                    comprimento / trechosViga + 0.06f),
                                giro, new Color(0.28f, 0.32f, 0.38f));
                            CaixaGirada(pai, "Riacho_Pontinha_Grade",
                                new Vector3(posV.x,
                                    alturaDeck(ao) + 0.92f, posV.y),
                                new Vector3(0.12f, 0.12f,
                                    comprimento / trechosViga + 0.06f),
                                giro, new Color(0.62f, 0.68f, 0.74f));
                            CaixaGirada(pai, "Riacho_Pontinha_GradeMeio",
                                new Vector3(posV.x,
                                    alturaDeck(ao) + 0.52f, posV.y),
                                new Vector3(0.09f, 0.09f,
                                    comprimento / trechosViga + 0.06f),
                                giro, new Color(0.50f, 0.56f, 0.62f));
                        }
                        for (int k = 0; k < 5; k++)
                        {
                            float ao = -comprimento * 0.5f + 0.35f
                                + k * (comprimento - 0.7f) / 4f;
                            Vector2 posP = eixo + dir * ao;
                            CaixaGirada(pai,
                                "Riacho_Pontinha_Poste",
                                new Vector3(posP.x,
                                    alturaDeck(ao) + 0.48f, posP.y),
                                new Vector3(0.16f, 1.02f, 0.16f),
                                giro, new Color(0.36f, 0.40f, 0.46f));
                            if (k == 0 || k == 4)
                                LuzVisual(pai, new Vector3(posP.x,
                                    alturaDeck(ao) + 1.08f, posP.y),
                                    new Color(1f, 0.72f, 0.30f), 0.13f);
                        }
                    }
                    // Cabeceiras de pedra nas duas pontas,
                    // enterradas na margem sob o deck.
                    foreach (float sinal in new[] { -1f, 1f })
                    {
                        Vector2 posC = cruz
                            + dir * sinal * (comprimento * 0.5f - 0.45f);
                        float yC = AlturaSolo(
                            new Vector3(posC.x, 0f, posC.y));
                        CaixaGirada(pai, "Riacho_Pontinha_Cabeceira",
                            new Vector3(posC.x, yC + 0.18f, posC.y),
                            new Vector3(largura + 0.5f, 0.55f, 1.1f),
                            giro, new Color(0.52f, 0.50f, 0.46f));
                    }
                }
            }
        }
    }


    // Campo da Planicie menos vazio (26/12, melhoria 2):
    // cachos de arvore/pinheiro/arbusto/pedra longe de estrada,
    // base e riacho, e manchas de terra/grama variando o chao
    // verde chapado entre as estradas. Densidade por qualidade
    // (Baixa protege o Xbox). Obstaculo pelo caminho normal da
    // decoracao; mancha e so pintura, atravessavel.
    private static readonly Dictionary<Color, Material>
        materiaisManchaPlanicie = new Dictionary<Color, Material>();

    private static Material MaterialManchaPlanicie(Color cor)
    {
        if (materiaisManchaPlanicie.TryGetValue(cor,
                out Material pronto) && pronto != null)
            return pronto;
        const int L = 128;
        Texture2D tex = new Texture2D(L, L,
            TextureFormat.RGBA32, true)
        { name = "Mancha_Planicie", wrapMode = TextureWrapMode.Clamp };
        Color[] pixels = new Color[L * L];
        for (int y = 0; y < L; y++)
        for (int x = 0; x < L; x++)
        {
            float dx = x / (float)L - 0.5f;
            float dy = y / (float)L - 0.5f;
            float r = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
            float ruido = Mathf.PerlinNoise(x * 0.09f + 5f,
                y * 0.09f + 9f);
            float alfa = (1f - Mathf.SmoothStep(0.35f, 1f,
                r + (ruido - 0.5f) * 0.35f)) * 0.42f;
            pixels[y * L + x] = new Color(1f, 1f, 1f, alfa);
        }
        tex.SetPixels(pixels);
        tex.Apply(true);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material m = new Material(shader)
            { name = "Material_Mancha_Planicie" };
        m.mainTexture = tex;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        m.color = cor;
        if (m.HasProperty("_BaseColor"))
            m.SetColor("_BaseColor", cor);
        TornarTransparente(m, 2920);
        materiaisManchaPlanicie[cor] = m;
        return m;
    }

    private static bool LongeDeTudoPlanicie(Vector2 ponto,
        List<Vector2[]> trechos, List<Vector3> casinhas,
        float larguraEstrada, float folgaEstrada, float folgaBase)
    {
        if (trechos.Count > 0 &&
            DistanciaAteEstrada(ponto, trechos, out _, null)
                < larguraEstrada * 0.5f + folgaEstrada)
            return false;
        foreach (Vector3 casinha in casinhas)
            if (Vector2.Distance(ponto,
                    new Vector2(casinha.x, casinha.z)) < folgaBase)
                return false;
        foreach (float baseX in new[] { -14f, 14f })
            if (Mathf.Abs(ponto.x
                    - CentroRiachoPlanicie(baseX, ponto.y)) < 5.5f)
                return false;
        return true;
    }

    private static void CriarCachosPlanicie(Transform pai,
        Vector2 tamanhoMapa, List<Vector2[]> trechos,
        List<Vector3> casinhas, float larguraEstrada)
    {
        OpcoesOrbit.GarantirCarregado();
        int qualidade = OpcoesOrbit.qualidadeGrafica;
        int qtdCachos = qualidade <= 0 ? 7
            : qualidade >= 2 ? 15 : 11;
        int qtdManchas = qualidade <= 0 ? 24
            : qualidade >= 2 ? 52 : 38;
        System.Random rng = new System.Random(20261233);
        float cercaX = tamanhoMapa.x * 0.5f - 9f;
        float cercaZ = tamanhoMapa.y * 0.5f - 9f;
        int numero = 1600;
        for (int cacho = 0; cacho < qtdCachos; cacho++)
        {
            Vector2 centro = Vector2.zero;
            bool valido = false;
            for (int tentativa = 0; tentativa < 28; tentativa++)
            {
                Vector2 candidato = new Vector2(
                    (float)(rng.NextDouble() * 2.0 - 1.0) * cercaX,
                    (float)(rng.NextDouble() * 2.0 - 1.0) * cercaZ);
                if (!LongeDeTudoPlanicie(candidato, trechos,
                        casinhas, larguraEstrada, 5f, 17f))
                    continue;
                centro = candidato;
                valido = true;
                break;
            }
            if (!valido) continue;
            int itens = 3 + rng.Next(2);
            for (int k = 0; k < itens; k++)
            {
                Vector2 ponto = centro + new Vector2(
                    (float)(rng.NextDouble() - 0.5) * 7f,
                    (float)(rng.NextDouble() - 0.5) * 7f);
                if (Mathf.Abs(ponto.x) > cercaX + 3f
                    || Mathf.Abs(ponto.y) > cercaZ + 3f)
                    continue;
                if (!LongeDeTudoPlanicie(ponto, trechos,
                        casinhas, larguraEstrada, 3f, 14f))
                    continue;
                Vector3 pos = new Vector3(ponto.x,
                    AlturaSolo(new Vector3(ponto.x, 0f, ponto.y)),
                    ponto.y);
                CriarDecoracaoBioma(pai, 0, numero++, pos,
                    (float)rng.NextDouble() * 360f, rng);
            }
        }
        Color[] tonsMancha =
        {
            new Color(0.42f, 0.36f, 0.20f), // terra batida
            new Color(0.24f, 0.42f, 0.16f), // grama escura
            new Color(0.55f, 0.52f, 0.24f), // capim seco
        };
        for (int i = 0; i < qtdManchas; i++)
        {
            Vector2 ponto = Vector2.zero;
            bool valido = false;
            for (int tentativa = 0; tentativa < 20; tentativa++)
            {
                Vector2 candidato = new Vector2(
                    (float)(rng.NextDouble() * 2.0 - 1.0)
                        * (cercaX + 3f),
                    (float)(rng.NextDouble() * 2.0 - 1.0)
                        * (cercaZ + 3f));
                if (!LongeDeTudoPlanicie(candidato, trechos,
                        casinhas, larguraEstrada, 2.5f, 13f))
                    continue;
                ponto = candidato;
                valido = true;
                break;
            }
            if (!valido) continue;
            float y = AlturaSolo(new Vector3(ponto.x, 0f, ponto.y));
            GameObject mancha = GameObject.CreatePrimitive(
                PrimitiveType.Plane);
            mancha.name = "Planicie_ManchaChao";
            mancha.transform.SetParent(pai, false);
            mancha.transform.position =
                new Vector3(ponto.x, y + 0.035f, ponto.y);
            mancha.transform.rotation = Quaternion.Euler(0f,
                (float)rng.NextDouble() * 360f, 0f);
            float diamX = 6f + (float)rng.NextDouble() * 9f;
            float diamZ = diamX
                * (0.55f + (float)rng.NextDouble() * 0.5f);
            mancha.transform.localScale =
                new Vector3(diamX / 10f, 1f, diamZ / 10f);
            MeshRenderer mr = mancha.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = MaterialManchaPlanicie(
                    tonsMancha[rng.Next(tonsMancha.Length)]);
                mr.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }
            Collider col = mancha.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }
        Debug.Log("[Orbit] Mapa1 v3: borda natural, cachos/"
            + "manchas/cercados e riacho legivel.");
    }

    // Cantos tematicos (foto 25/12 item 3: o canto de deserto
    // que o Edlu criou -- cerca de arame, barreiras, placas de
    // perigo, sacos de areia -- "queria fazer em todos os mapa
    // cada um com o tema do mapa"). Nos 4 cantos de cada mapa:
    // cerca em L com postes e duas travessas, placa de aviso
    // virada para o centro, barreiras e o prop do bioma
    // (cacto/osso no deserto, cristal na Lua, cogumelo/tronco
    // no pantano, cristal de lava na cratera, pedra/arbusto na
    // planicie). Tudo por codigo, sem baixar nada; longe das
    // bases e das estradas, nao muda a partida.
    private static void CriarCantosTematicos(Transform pai,
        int indiceMapa, Vector2 tamanhoMapa)
    {
        Color corPoste = indiceMapa == 1 ? new Color(0.38f, 0.26f, 0.16f)
            : indiceMapa == 2 ? new Color(0.30f, 0.34f, 0.42f)
            : indiceMapa == 3 ? new Color(0.26f, 0.20f, 0.13f)
            : indiceMapa == 4 ? new Color(0.20f, 0.17f, 0.16f)
            : new Color(0.42f, 0.30f, 0.18f);
        Color corPlaca = indiceMapa == 1 ? new Color(0.85f, 0.22f, 0.16f)
            : indiceMapa == 2 ? new Color(0.25f, 0.75f, 0.95f)
            : indiceMapa == 3 ? new Color(0.30f, 0.75f, 0.40f)
            : indiceMapa == 4 ? new Color(0.95f, 0.45f, 0.12f)
            : new Color(0.95f, 0.78f, 0.20f);
        Color corBarreira = indiceMapa == 2
            ? new Color(0.55f, 0.58f, 0.66f)
            : indiceMapa == 4 ? new Color(0.36f, 0.30f, 0.28f)
            : new Color(0.62f, 0.60f, 0.56f);
        Color corSaco = indiceMapa == 3
            ? new Color(0.34f, 0.42f, 0.26f)
            : new Color(0.72f, 0.60f, 0.40f);
        System.Random rng = new System.Random(
            20261225 + indiceMapa * 977);
        // Cerca colada no limite do mapa (foto 25/12 20:03:
        // estava recuada demais, no meio do campo).
        float limX = tamanhoMapa.x * 0.5f - 1.6f;
        float limZ = tamanhoMapa.y * 0.5f - 1.6f;
        int numero = 700;
        foreach (float sx in new[] { -1f, 1f })
        foreach (float sz in new[] { -1f, 1f })
        {
            // Canto da cerca em L, recuado da borda do mapa.
            float cx = sx * (limX - 1.2f);
            float cz = sz * (limZ - 1.2f);
            const float comprimento = 15f;
            // Dois lances: um ao longo de X, outro ao longo de Z,
            // abrindo para o centro do mapa.
            for (int lance = 0; lance < 2; lance++)
            {
                bool aoLongoX = lance == 0;
                Vector2 inicio = aoLongoX
                    ? new Vector2(cx - sx * comprimento, cz)
                    : new Vector2(cx, cz - sz * comprimento);
                Vector2 fim = new Vector2(cx, cz);
                Vector2 meio = (inicio + fim) * 0.5f;
                float yMeio = AlturaSolo(
                    new Vector3(meio.x, 0f, meio.y));
                float giro = aoLongoX ? 0f : 90f;
                // Cerca do canto solida (26/12 21:13).
                for (int po = 0; po <= 18; po++)
                {
                    Vector2 pp = Vector2.Lerp(
                        inicio, fim, po / 18f);
                    ObstaculosOrbit.RegistrarDecoracao(
                        new Vector3(pp.x, 0f, pp.y), 0.30f);
                }
                foreach (float alturaTravessa in new[] { 0.55f, 1.05f })
                    CaixaGirada(pai, "Canto_Cerca_Travessa",
                        new Vector3(meio.x, yMeio + alturaTravessa, meio.y),
                        new Vector3(comprimento, 0.07f, 0.07f),
                        giro, corPoste * 1.15f);
                for (int i = 0; i <= 4; i++)
                {
                    Vector2 poste = Vector2.Lerp(
                        inicio, fim, i / 4f);
                    float yPoste = AlturaSolo(
                        new Vector3(poste.x, 0f, poste.y));
                    CaixaGirada(pai, "Canto_Cerca_Poste",
                        new Vector3(poste.x, yPoste + 0.65f, poste.y),
                        new Vector3(0.16f, 1.3f, 0.16f),
                        (float)rng.NextDouble() * 30f - 15f, corPoste);
                }
            }
            // Placa de aviso no canto interno, virada p/ o centro.
            Vector2 posPlaca = new Vector2(
                cx - sx * 3.2f, cz - sz * 3.2f);
            float yPlaca = AlturaSolo(
                new Vector3(posPlaca.x, 0f, posPlaca.y));
            float giroPlaca = Mathf.Atan2(-sx, -sz) * Mathf.Rad2Deg;
            CaixaGirada(pai, "Canto_Placa_Poste",
                new Vector3(posPlaca.x, yPlaca + 0.8f, posPlaca.y),
                new Vector3(0.12f, 1.6f, 0.12f), giroPlaca, corPoste);
            CaixaGirada(pai, "Canto_Placa_Aviso",
                new Vector3(posPlaca.x, yPlaca + 1.75f, posPlaca.y),
                new Vector3(1.5f, 0.95f, 0.08f), giroPlaca, corPlaca);
            ObstaculosOrbit.RegistrarDecoracao(
                new Vector3(posPlaca.x, yPlaca, posPlaca.y), 0.5f);
            // Barreiras de concreto viradas, como na foto.
            for (int i = 0; i < 2; i++)
            {
                Vector2 posBarreira = new Vector2(
                    cx - sx * (6f + i * 5f),
                    cz - sz * (9f - i * 4f));
                float yB = AlturaSolo(
                    new Vector3(posBarreira.x, 0f, posBarreira.y));
                CaixaGirada(pai, "Canto_Barreira",
                    new Vector3(posBarreira.x, yB + 0.45f, posBarreira.y),
                    new Vector3(2.4f, 0.9f, 0.55f),
                    (float)rng.NextDouble() * 50f - 25f
                        + (sx * sz > 0f ? 25f : -25f),
                    corBarreira);
                ObstaculosOrbit.RegistrarDecoracao(
                    new Vector3(posBarreira.x, yB, posBarreira.y), 1.1f);
            }
            // Sacos empilhados (areia/musgo) junto a cerca.
            for (int i = 0; i < 3; i++)
            {
                Vector2 posSaco = new Vector2(
                    cx - sx * (2f + i * 1.15f), cz - sz * 1.6f);
                float yS = AlturaSolo(
                    new Vector3(posSaco.x, 0f, posSaco.y));
                GameObject saco = GameObject.CreatePrimitive(
                    PrimitiveType.Sphere);
                saco.name = "Canto_Sacos";
                saco.transform.SetParent(pai, false);
                saco.transform.position = new Vector3(
                    posSaco.x, yS + 0.28f, posSaco.y);
                saco.transform.localScale =
                    new Vector3(1.25f, 0.55f, 0.8f);
                MeshRenderer mrSaco =
                    saco.GetComponent<MeshRenderer>();
                if (mrSaco != null)
                    mrSaco.sharedMaterial =
                        MaterialEstrutura(corSaco);
                Collider colSaco = saco.GetComponent<Collider>();
                if (colSaco != null) Destroy(colSaco);
            }
            // Prop do bioma fechando o canto.
            Vector2 posProp = new Vector2(
                cx - sx * 10f, cz - sz * 10f);
            Vector3 prop = new Vector3(posProp.x,
                AlturaSolo(new Vector3(posProp.x, 0f, posProp.y)),
                posProp.y);
            float giroProp = (float)rng.NextDouble() * 360f;
            switch (indiceMapa)
            {
                case 1:
                    CriarCacto(pai, numero, prop, giroProp, 1.1f, rng);
                    break;
                case 2:
                    CriarCristal(pai, numero, prop, giroProp, 1.1f,
                        new Color(0.55f, 0.85f, 1f));
                    break;
                case 3:
                    CriarCogumelo(pai, numero, prop, giroProp, 1.2f, rng);
                    break;
                case 4:
                    CriarCristal(pai, numero, prop, giroProp, 1.1f,
                        new Color(1f, 0.45f, 0.12f));
                    break;
                default:
                    PedraBarranco(pai, prop + Vector3.up * 0.3f,
                        1.5f, rng);
                    break;
            }
            numero++;
        }
    }

    // Bordas do mapa (foto 25/12 20:03, linhas vermelhas): onde
    // a nave nao passa tem que PARECER que nao passa. Anel de
    // pedra grande/montanha do bioma colado no limite, com a
    // cerca logo dentro dele, nos 4 lados de todos os mapas.
    // O bloqueio continua sendo a parede invisivel do
    // GameManager; isto e a leitura visual do limite.
    // Fora do mapa sem ver o fim (26/12 10:14, foto dele:
    // vazio claro alem das pedras da borda): chao externo
    // gigante na cor do bioma, abaixo do barranco da
    // margem, p/ a vista alem do terreno ler como campo/
    // deserto/lua continuando ate a nevoa -- nunca o
    // vazio do ceu colado no chao. Um plano so, sem
    // colisor nem sombra: custo zero no Xbox. O anel
    // distante de pedras grandes em CriarBordasMapa fecha
    // a leitura entre a cerca e esse fundo.
    private static void CriarChaoExterno(Transform pai,
        int indiceMapa)
    {
        Color corFora = indiceMapa == 1
                ? new Color(0.62f, 0.48f, 0.30f)
            : indiceMapa == 2 ? new Color(0.32f, 0.34f, 0.38f)
            : indiceMapa == 3 ? new Color(0.20f, 0.28f, 0.18f)
            : indiceMapa == 4 ? new Color(0.30f, 0.22f, 0.18f)
            : new Color(0.23f, 0.36f, 0.16f);
        GameObject chao = GameObject.CreatePrimitive(
            PrimitiveType.Plane);
        chao.name = "ForaDoMapa_ChaoExterno";
        chao.transform.SetParent(pai, false);
        // Abaixo do fundo do barranco da margem (-7,5 a
        // -0,5 na borda do terreno): dentro do mapa quem
        // manda e o terreno; fora, este plano preenche.
        chao.transform.position = new Vector3(0f, -5.5f, 0f);
        chao.transform.localScale =
            new Vector3(95f, 1f, 95f); // 950 x 950 m
        MeshRenderer mr = chao.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = MaterialEstrutura(corFora);
            mr.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
        Collider col = chao.GetComponent<Collider>();
        if (col != null) Destroy(col);
    }

    private static void CriarBordasMapa(Transform pai,
        int indiceMapa, Vector2 tamanhoMapa, List<Vector3> casinhas)
    {
        System.Random rng = new System.Random(20261226 + indiceMapa * 613);
        float metadeX = tamanhoMapa.x * 0.5f;
        float metadeZ = tamanhoMapa.y * 0.5f;
        Color corPoste = indiceMapa == 1 ? new Color(0.38f, 0.26f, 0.16f)
            : indiceMapa == 2 ? new Color(0.30f, 0.34f, 0.42f)
            : indiceMapa == 3 ? new Color(0.26f, 0.20f, 0.13f)
            : indiceMapa == 4 ? new Color(0.20f, 0.17f, 0.16f)
            : new Color(0.42f, 0.30f, 0.18f);

        // Um lado por vez: (direcao ao longo, normal p/ dentro,
        // metade do comprimento, distancia do centro ao limite).
        Vector2[] aoLongo = { Vector2.right, Vector2.right,
                              Vector2.up, Vector2.up };
        Vector2[] normais = { new Vector2(0f, -1f), new Vector2(0f, 1f),
                              new Vector2(-1f, 0f), new Vector2(1f, 0f) };
        float[] comprimentos = { metadeX, metadeX, metadeZ, metadeZ };
        float[] distancias = { metadeZ, metadeZ, metadeX, metadeX };

        for (int lado = 0; lado < 4; lado++)
        {
            Vector2 dir = aoLongo[lado];
            Vector2 normal = normais[lado];
            float comp = comprimentos[lado];
            float dist = distancias[lado];

            // Montanhas/pedras grandes FORA do limite jogavel
            // (foto 25/12 20:27: limite diminui ate a cerca e
            // as pedras ficam do lado de fora): centro alem da
            // borda do mapa, atras da cerca (dist - 5,2), que e
            // onde a nave/tropa para agora.
            // Referencia 25/12: anel continuo de montanha (pedras
            // sobrepostas, nao bolas espacadas) + fileira de
            // arvores atras, fechando o limite. Baixa adensa
            // menos (Xbox); Media/Alta fecham o anel.
            OpcoesOrbit.GarantirCarregado();
            bool planicie = indiceMapa == 0;
            float passoPedra = OpcoesOrbit.qualidadeGrafica <= 0
                ? (planicie ? 5.4f : 6.2f) : (planicie ? 4.0f : 4.6f);
            for (float t = -comp + 2f; t <= comp - 2f; t += passoPedra)
            {
                // Borda natural do Mapa 1 (26/12, melhoria 1):
                // tamanho, distancia e altura enterrada variando
                // bem mais -- montanha irregular, nao fileira de
                // bolas cinzas iguais (foto 26/12 07:14).
                float tj = t + (float)(rng.NextDouble() - 0.5)
                    * (planicie ? 2.6f : 1.6f);
                float fora = planicie
                    ? 0.7f + (float)rng.NextDouble() * 2.0f : 1.6f;
                Vector2 ponto = dir * tj - normal * (dist + fora);
                float y = AlturaSolo(new Vector3(ponto.x, 0f, ponto.y));
                float enterrada = planicie
                    ? -0.25f + (float)rng.NextDouble() * 0.95f : 0.4f;
                PedraBarranco(pai,
                    new Vector3(ponto.x, y + enterrada, ponto.y),
                    planicie
                        ? 2.2f + (float)rng.NextDouble() * 3.1f
                        : 3.1f + (float)rng.NextDouble() * 1.8f, rng);
                // Pedra de borda tambem e obstaculo (foto 25/12:
                // passava por dentro da pedra).
            }
            // Segunda fileira, maior e mais atras (profundidade
            // de serra nos cantos/fundo, como na referencia).
            for (float t = -comp + 5f; t <= comp - 5f;
                 t += planicie ? 8.5f : 11f)
            {
                float tj = t + (float)(rng.NextDouble() - 0.5) * 3f;
                float fora2 = planicie
                    ? 6.2f + (float)rng.NextDouble() * 2.6f : 7.5f;
                Vector2 ponto = dir * tj - normal * (dist + fora2);
                float y = AlturaSolo(new Vector3(ponto.x, 0f, ponto.y));
                PedraBarranco(pai,
                    new Vector3(ponto.x,
                        y + (planicie
                            ? -0.3f + (float)rng.NextDouble() * 0.8f
                            : 0.2f), ponto.y),
                    planicie
                        ? 3.6f + (float)rng.NextDouble() * 3.4f
                        : 4.6f + (float)rng.NextDouble() * 2.2f, rng);
            }
            // Anel DISTANTE (26/12 10:14: nao ver o fim do
            // mapa): terceira fileira de pedras bem grandes
            // e espacadas, 13-18 m alem da borda, sobre o
            // fundo do barranco -- serra longe fechando o
            // horizonte entre a cerca e o chao externo.
            float passoLonge = OpcoesOrbit.qualidadeGrafica <= 0
                ? 17f : 13f;
            for (float t = -comp + 6f; t <= comp - 6f;
                 t += passoLonge)
            {
                float tj = t + (float)(rng.NextDouble() - 0.5)
                    * 5f;
                float fora3 = 13f
                    + (float)rng.NextDouble() * 5f;
                Vector2 ponto = dir * tj
                    - normal * (dist + fora3);
                float y = AlturaSolo(
                    new Vector3(ponto.x, 0f, ponto.y));
                PedraBarranco(pai,
                    new Vector3(ponto.x,
                        y - 0.4f
                            + (float)rng.NextDouble() * 0.8f,
                        ponto.y),
                    5.5f + (float)rng.NextDouble() * 3.2f, rng);
            }
            // Fileira de arvores/props do bioma atras da cerca,
            // entre as pedras: e ela que vende "nao passa".
            float passoArvore = OpcoesOrbit.qualidadeGrafica <= 0
                ? (planicie ? 7f : 9f) : (planicie ? 4.8f : 6f);
            int numeroArvoreBorda = 700 + lado * 200;
            for (float t = -comp + 3f; t <= comp - 3f; t += passoArvore)
            {
                if (rng.NextDouble() < (planicie ? 0.07 : 0.18)) continue; // respiro
                float tj = t + (float)(rng.NextDouble() - 0.5) * 2.4f;
                Vector2 ponto = dir * tj - normal * (dist
                    + (planicie
                        ? 3.7f + (float)rng.NextDouble() * 2.6f
                        : 4.4f + (float)rng.NextDouble() * 1.6f));
                TipoDecoracao tipoBorda =
                    indiceMapa == 1 ? TipoDecoracao.Cacto
                    : indiceMapa == 2 ? TipoDecoracao.Cristal
                    : indiceMapa == 4 ? TipoDecoracao.Tronco
                    : (numeroArvoreBorda % 2 == 0
                        ? TipoDecoracao.Pinheiro
                        : TipoDecoracao.Arvore);
                string arquivoBorda = ArquivoDecoracao(
                    tipoBorda, indiceMapa, numeroArvoreBorda);
                numeroArvoreBorda++;
                if (arquivoBorda == null) continue;
                float y = AlturaSolo(new Vector3(ponto.x, 0f, ponto.y));
                ModeloOrbit.PlugarEmPosicao(pai, arquivoBorda,
                    new Vector3(ponto.x, y - 0.15f, ponto.y),
                    (float)rng.NextDouble() * 360f,
                    new ModeloOrbit.Opcoes
                    {
                        nomeSuporte = "Borda_Arvore",
                        tamanhoAlvo = AlturaAlvoDecoracao(tipoBorda)
                            * (planicie
                                ? 1.30f + (float)rng.NextDouble() * 0.65f
                                : 1.25f + (float)rng.NextDouble() * 0.45f),
                        usarAltura = true,
                        ancoragem = ModeloOrbit.Ancoragem.Base,
                        giroYGraus = ModeloOrbit.AjusteGiro.Decoracao
                    });
            }

            // Cerca na linha do limite jogavel (dist - 5,2),
            // seguindo o relevo em trechos curtos (poste + 2
            // travessas por trecho). E ate aqui que a nave vai.
            const float trecho = 9f;
            for (float t = -comp + 4f; t < comp - 4f; t += trecho)
            {
                float t2 = Mathf.Min(t + trecho, comp - 4f);
                Vector2 a = dir * t - normal * (dist - 5.2f);
                Vector2 b = dir * t2 - normal * (dist - 5.2f);
                // Nao atravessa base: trecho perto de casinha sai.
                bool pertoBase = false;
                foreach (Vector3 casinha in casinhas)
                    if (Vector2.Distance((a + b) * 0.5f,
                        new Vector2(casinha.x, casinha.z)) < 13f)
                        pertoBase = true;
                if (pertoBase) continue;
                float yA = AlturaSolo(new Vector3(a.x, 0f, a.y));
                float yB = AlturaSolo(new Vector3(b.x, 0f, b.y));
                Vector2 meio = (a + b) * 0.5f;
                float yMeio = (yA + yB) * 0.5f;
                float giro = Mathf.Atan2(b.x - a.x, b.y - a.y)
                    * Mathf.Rad2Deg;
                float comprimento = Vector2.Distance(a, b);
                // Cerca da borda solida p/ tropa tambem.
                for (int po = 0; po <= 11; po++)
                {
                    Vector2 pp = Vector2.Lerp(a, b, po / 11f);
                    ObstaculosOrbit.RegistrarDecoracao(
                        new Vector3(pp.x, 0f, pp.y), 0.30f);
                }
                foreach (float alturaTravessa in new[] { 0.55f, 1.05f })
                    CaixaGirada(pai, "Borda_Cerca_Travessa",
                        new Vector3(meio.x, yMeio + alturaTravessa, meio.y),
                        new Vector3(0.07f, 0.07f, comprimento),
                        giro, corPoste * 1.15f);
                CaixaGirada(pai, "Borda_Cerca_Poste",
                    new Vector3(a.x, yA + 0.65f, a.y),
                    new Vector3(0.16f, 1.3f, 0.16f), giro, corPoste);
            }
        }
    }

    private static void GerarEstruturasMapa(Transform pai, int indiceMapa,
        List<Vector2[]> trechos, float larguraEstrada, Vector2 tamanhoMapa,
        List<Vector3> casinhas)
    {
        // Vegetação agrupada na borda do platô (referências AirMech):
        // tufos/árvores em cachos junto ao penhasco, longe de estrada
        // e das bases, em vez de só sorteio espalhado pelo mapa.
        {
            System.Random rngBorda = new System.Random(20261220 + indiceMapa * 131);
            float limX = tamanhoMapa.x * 0.5f - 3.5f;
            float limZ = tamanhoMapa.y * 0.5f - 3.5f;
            int numeroBorda = 900;
            for (int cacho = 0; cacho < 26; cacho++)
            {
                // Ponto num dos 4 lados, com folga dos cantos.
                int lado = rngBorda.Next(4);
                float t = (float)rngBorda.NextDouble() * 2f - 1f;
                Vector2 centro = lado == 0 ? new Vector2(t * limX, limZ)
                    : lado == 1 ? new Vector2(t * limX, -limZ)
                    : lado == 2 ? new Vector2(limX, t * limZ)
                    : new Vector2(-limX, t * limZ);
                if (trechos.Count > 0 &&
                    DistanciaAteEstrada(centro, trechos, out _, null) <
                        larguraEstrada * 0.5f + 4f) continue;
                bool pertoBase = false;
                foreach (Vector3 casinha in casinhas)
                    if (Vector2.Distance(centro,
                        new Vector2(casinha.x, casinha.z)) < 15f)
                        pertoBase = true;
                if (pertoBase) continue;
                if (indiceMapa == 1 && Mathf.Abs(centro.x) < 22.5f) continue;
                int qtd = 2 + rngBorda.Next(3);
                for (int k = 0; k < qtd; k++)
                {
                    Vector2 ponto = centro + new Vector2(
                        (float)(rngBorda.NextDouble() - 0.5) * 5f,
                        (float)(rngBorda.NextDouble() - 0.5) * 5f);
                    ponto.x = Mathf.Clamp(ponto.x, -limX - 1f, limX + 1f);
                    ponto.y = Mathf.Clamp(ponto.y, -limZ - 1f, limZ + 1f);
                    Vector3 posicao = new Vector3(ponto.x,
                        AlturaSolo(new Vector3(ponto.x, 0f, ponto.y)), ponto.y);
                    CriarDecoracaoBioma(pai, indiceMapa, numeroBorda++,
                        posicao, (float)rngBorda.NextDouble() * 360f, rngBorda);
                }
            }
        }

        // Cachos do deserto (melhoria 25/12 21:57): com o campo
        // jogavel plano no nivel da ponte, cacto/pedra/osso/
        // arbusto seco agrupados em cachos longe de estrada,
        // base e canion dao identidade sem virar sorteio ralo
        // espalhado. Quantidade por qualidade (Baixa protege o
        // Xbox); obstaculo registrado pelo CriarDecoracaoBioma.
        if (indiceMapa == 1)
        {
            OpcoesOrbit.GarantirCarregado();
            int qtdCachos = OpcoesOrbit.qualidadeGrafica <= 0 ? 8
                : OpcoesOrbit.qualidadeGrafica >= 2 ? 16 : 12;
            System.Random rngCacho = new System.Random(20261228);
            float cercaX = tamanhoMapa.x * 0.5f - 5.2f;
            float cercaZ = tamanhoMapa.y * 0.5f - 5.2f;
            int numeroCacho = 1200;
            for (int cacho = 0; cacho < qtdCachos; cacho++)
            {
                Vector2 centroCacho = Vector2.zero;
                bool centroValido = false;
                for (int tentativa = 0; tentativa < 24; tentativa++)
                {
                    float cx = (float)(rngCacho.NextDouble() * 2.0 - 1.0)
                        * (cercaX - 8f);
                    float cz = (float)(rngCacho.NextDouble() * 2.0 - 1.0)
                        * (cercaZ - 8f);
                    if (Mathf.Abs(cx) < 27f) continue; // canion/ponte
                    Vector2 candidato = new Vector2(cx, cz);
                    if (trechos.Count > 0 &&
                        DistanciaAteEstrada(candidato, trechos, out _, null) <
                            larguraEstrada * 0.5f + 6f) continue;
                    bool pertoBaseCacho = false;
                    foreach (Vector3 casinha in casinhas)
                        if (Vector2.Distance(candidato,
                            new Vector2(casinha.x, casinha.z)) < 16f)
                            pertoBaseCacho = true;
                    if (pertoBaseCacho) continue;
                    centroCacho = candidato;
                    centroValido = true;
                    break;
                }
                if (!centroValido) continue;
                int itensCacho = 3 + rngCacho.Next(2);
                for (int k = 0; k < itensCacho; k++)
                {
                    Vector2 pontoCacho = centroCacho + new Vector2(
                        (float)(rngCacho.NextDouble() - 0.5) * 7f,
                        (float)(rngCacho.NextDouble() - 0.5) * 7f);
                    if (Mathf.Abs(pontoCacho.x) < 25f) continue;
                    if (Mathf.Abs(pontoCacho.x) > cercaX - 4f ||
                        Mathf.Abs(pontoCacho.y) > cercaZ - 4f) continue;
                    if (trechos.Count > 0 &&
                        DistanciaAteEstrada(pontoCacho, trechos, out _, null) <
                            larguraEstrada * 0.5f + 3.5f) continue;
                    Vector3 posCacho = new Vector3(pontoCacho.x,
                        AlturaSolo(new Vector3(
                            pontoCacho.x, 0f, pontoCacho.y)),
                        pontoCacho.y);
                    CriarDecoracaoBioma(pai, indiceMapa, numeroCacho++,
                        posCacho,
                        (float)rngCacho.NextDouble() * 360f, rngCacho);
                }
            }
        }

        // Mapa 1 igual a referencia (25/12 22:01): cada base
        // num cercado organizado com portoes, caixas/barris e
        // torre de vigia, e dois riachos sinuosos com pontinhas
        // de madeira onde as estradas cruzam. So no modo com
        // 7 bases (Sobrevivencia nao ganha cercado no portal).
        if (indiceMapa == 0 && casinhas.Count >= 7)
        {
            // v28 (26/12 20:43, Edlu: "remove a agua do
            // mapa"): SEM riachos/pontinhas/espuma no
            // Mapa 1. CriarRiachosPlanicie fica dormente
            // (nao apagar: volta so se ele pedir).
            CriarCompostosPlanicie(pai, casinhas);
            CriarCachosPlanicie(pai, tamanhoMapa, trechos,
                casinhas, larguraEstrada);
        }
        CriarCantosTematicos(pai, indiceMapa, tamanhoMapa);
        CriarChaoExterno(pai, indiceMapa);
        CriarBordasMapa(pai, indiceMapa, tamanhoMapa, casinhas);

        if (indiceMapa == 1)
        {
            Color metal = new Color(0.32f, 0.38f, 0.46f);
            // Bordas ciano da ponte/mureta/plataforma removidas
            // (foto 25/12: "tira as bordas dessa cor meio azul,
            // deixa transparente"). O bloqueio invisível do
            // ResolverCorte continua: ninguém cai da ponte, só
            // não tem mais a faixa azul desenhada.
            // Ponte grande de rampa (25/12, pedido do Edlu: rampa,
            // nao escada, de um lado ao outro -- e maior): Bridge2_
            // Secured_Ramp do Bridges 3D Basic Pack (free, Drive),
            // esticada para 56 de comprimento x 14 de largura (pontas
            // enterradas no plato nivelado),
            // deck plano no meio (topo em 1,12) e margens do mapa
            // niveladas na mesma altura do deck (as pontas da
            // rampa do prefab ficam enterradas no plato), com o
            // canion fundo e vazio embaixo (sem terra encostando).
            // Grade lateral nas bordas (z = +-7), pista em +-4,2 e
            // bloqueio invisivel em +-5,8.
            // Sem o zip OrbitDominion_PonteRampa extraido, volta
            // o tabuleiro cinza plano, no mesmo tamanho.
            ponteRampaAtiva = false;
            GameObject ponteRampa = ModeloOrbit.PlugarEmPosicao(
                pai, "Decoracao_PonteRampa",
                new Vector3(0f, PonteDeckY - 0.02f, 0f), 90f,
                new ModeloOrbit.Opcoes
                {
                    nomeSuporte = "Ponte_Rampa",
                    dimensoesAlvo = new Vector3(14f, 3.0f, 64f),
                    ancoragem = ModeloOrbit.Ancoragem.Centro,
                    giroYGraus = ModeloOrbit.AjusteGiro.Decoracao
                });
            if (ponteRampa != null)
            {
                ponteRampaAtiva = true;
            }
            else
            {
                // Topo do tabuleiro em 1,12 (AlturaSolo devolve
                // isto no corredor); embaixo, o fundo vazio do
                // canion.
                CaixaEstrutura(pai, "Ponte_Tabuleiro",
                    new Vector3(0f, PonteDeckY - 0.55f, 0f),
                    new Vector3(64f, 1.1f, 14f), metal);
            }
            // Pista de asfalto sobre o deck (26/12): faixa
            // escura com tracejado amarelo e bordas claras
            // + luzes ambar nas laterais, casando com a
            // estrada. So visual, deck/rota intactos.
            CaixaEstrutura(pai, "Ponte_Pista_Asfalto",
                new Vector3(0f, PonteDeckY + 0.04f, 0f),
                new Vector3(64f, 0.08f, 9.6f),
                new Color(0.20f, 0.22f, 0.26f));
            foreach (float ladoFaixaP in new[] { -4.35f, 4.35f })
                CaixaEstrutura(pai, "Ponte_Faixa_Borda",
                    new Vector3(0f, PonteDeckY + 0.10f, ladoFaixaP),
                    new Vector3(64f, 0.03f, 0.24f),
                    new Color(0.88f, 0.90f, 0.92f));
            for (float xT = -30f; xT <= 30f; xT += 4f)
                CaixaEstrutura(pai, "Ponte_Tracejado",
                    new Vector3(xT, PonteDeckY + 0.10f, 0f),
                    new Vector3(2.2f, 0.03f, 0.28f),
                    new Color(0.95f, 0.75f, 0.20f));
            for (float xL = -28f; xL <= 28f; xL += 8f)
                foreach (float ladoLuz in new[] { -6.4f, 6.4f })
                {
                    CaixaEstrutura(pai, "Ponte_Poste_Luz",
                        new Vector3(xL, PonteDeckY + 0.85f, ladoLuz),
                        new Vector3(0.16f, 1.7f, 0.16f),
                        new Color(0.36f, 0.40f, 0.46f));
                    LuzVisual(pai,
                        new Vector3(xL, PonteDeckY + 1.78f, ladoLuz),
                        new Color(1f, 0.72f, 0.30f), 0.16f);
                }
            // Mureta/pilares/plataforma removidos (foto 25/12:
            // colunas dos cantos transparentes). Bloqueio invisivel
            // do ResolverCorte continua segurando.
            // Pedras na borda do plato do canion (menos na entrada
            // da ponte): marcam o corte sem invadir a pista.
            System.Random rng = new System.Random(777);
            for (float z = -56f; z <= 56f; z += 4.5f)
            {
                if (Mathf.Abs(z) < 11f) continue;
                foreach (float lado in new[] { -21.7f, 21.7f })
                {
                    Vector3 pos = new Vector3(lado, AlturaSolo(new Vector3(lado, 0f, z)) + 0.3f, z);
                    PedraBarranco(pai, pos, 1.7f + (float)rng.NextDouble() * 0.9f, rng);
                }
            }
            // Rochas 3D no fundo do canion (melhoria 21:57, rio
            // seco): pedras do bioma espalhadas fora do leito
            // claro pintado no chao, longe do corredor da ponte
            // (|z| < 10 livre). Baixa espaça mais (Xbox).
            OpcoesOrbit.GarantirCarregado();
            float passoRochaFundo = OpcoesOrbit.qualidadeGrafica <= 0
                ? 11f : 7.5f;
            for (float z = -52f; z <= 52f; z += passoRochaFundo)
            {
                float zj = z + (float)(rng.NextDouble() - 0.5) * 3f;
                if (Mathf.Abs(zj) < 10f) continue;
                float ladoRio = rng.NextDouble() < 0.5 ? -1f : 1f;
                float xRocha = CentroRioSeco(zj) + ladoRio
                    * (6.5f + (float)rng.NextDouble() * 8f);
                xRocha = Mathf.Clamp(xRocha, -17.5f, 17.5f);
                Vector3 posRocha = new Vector3(xRocha,
                    AlturaSolo(new Vector3(xRocha, 0f, zj)) + 0.25f, zj);
                PedraBarranco(pai, posRocha,
                    0.9f + (float)rng.NextDouble() * 1.0f, rng);
            }
        }
        else if (indiceMapa == 4)
        {
            // Anel de pedras na borda da cratera, aberto onde a rua passa.
            System.Random rng = new System.Random(555);
            for (int i = 0; i < 44; i++)
            {
                float ang = i / 44f * Mathf.PI * 2f;
                Vector2 ponto = new Vector2(Mathf.Cos(ang) * 37f, Mathf.Sin(ang) * 37f);
                if (trechos.Count > 0 &&
                    DistanciaAteEstrada(ponto, trechos, out _, null) < larguraEstrada * 0.5f + 3f)
                    continue;
                Vector3 pos = new Vector3(ponto.x,
                    AlturaSolo(new Vector3(ponto.x, 0f, ponto.y)) + 0.3f, ponto.y);
                PedraBarranco(pai, pos, 1.6f + (float)rng.NextDouble() * 1.4f, rng);
            }
        }

        // Cratera da base SEM pedras na borda (foto 25/12 item
        // 7: "deixa a cratera igual a do ultimo mapa, nao
        // precisa de pedras"): so a malha escavada lisa, como a
        // cratera grande do Mapa 5. Quem fecha os lados e a
        // rota pelas entradas (DestinoTerrestre).
        foreach (BaseCratera cratera in craterasBases)
            CriarMalhaCrateraBase(pai, cratera);
    }


    // Cratera da base em malha 3D (foto 25/12 18:56: referencia
    // com parede de terra/rocha, fundo escuro e pedras na borda;
    // a pintura no chao sozinha nao lia). Anel irregular por
    // codigo sobre o terreno: fundo de terra, parede interna
    // ingreme estratificada, crista alta e saia de detritos,
    // aberto nas entradas da frente/direita (rampa de terra).
    // Sem colisor (quem bloqueia e a rota/pedras). Textura:
    // PolishedSurfaces free (25/12 19:13, zip
    // OrbitDominion_CrateraPolished.zip) assada das texturas
    // Ground+Small do pacote e tingida p/ terra escavada, com
    // normal map; sem o zip extraido, volta a procedural abaixo.
    private static Material materialCrateraBase;
    private static Material MaterialCrateraBase()
    {
        if (materialCrateraBase != null) return materialCrateraBase;
        Texture2D texPolished = Resources.Load<Texture2D>(
            "Modelos3D/Texturas/Decoracoes/Cratera_Polished_Albedo");
        Texture2D normalPolished = Resources.Load<Texture2D>(
            "Modelos3D/Texturas/Decoracoes/Cratera_Polished_Normal");
        if (texPolished != null)
        {
            Shader shP = Shader.Find("Universal Render Pipeline/Lit");
            if (shP == null) shP = Shader.Find("Standard");
            materialCrateraBase = new Material(shP)
                { name = "Material_CrateraBase" };
            materialCrateraBase.mainTexture = texPolished;
            if (materialCrateraBase.HasProperty("_BaseMap"))
                materialCrateraBase.SetTexture("_BaseMap", texPolished);
            // Tinta escura avermelhada, como o chao da cratera
            // do Mapa 5 (item 7) -- a textura assada sozinha
            // ficava marrom claro de terra seca.
            // Terra escavada marrom-avermelhada da referencia
            // (foto 25/12 20:03, imagem 5): nem o marrom escuro
            // quase preto da foto 4, nem cinza de pedra.
            if (materialCrateraBase.HasProperty("_BaseColor"))
                materialCrateraBase.SetColor("_BaseColor",
                    new Color(0.78f, 0.62f, 0.50f));
            if (normalPolished != null &&
                materialCrateraBase.HasProperty("_BumpMap"))
            {
                materialCrateraBase.SetTexture("_BumpMap", normalPolished);
                if (materialCrateraBase.HasProperty("_BumpScale"))
                    materialCrateraBase.SetFloat("_BumpScale", 0.85f);
                materialCrateraBase.EnableKeyword("_NORMALMAP");
            }
            if (materialCrateraBase.HasProperty("_Smoothness"))
                materialCrateraBase.SetFloat("_Smoothness", 0.03f);
            if (materialCrateraBase.HasProperty("_Metallic"))
                materialCrateraBase.SetFloat("_Metallic", 0f);
            return materialCrateraBase;
        }
        const int L = 256, A = 256;
        Texture2D tex = new Texture2D(L, A, TextureFormat.RGB24, true);
        tex.name = "Textura_CrateraBase";
        tex.wrapMode = TextureWrapMode.Repeat;
        Color[] px = new Color[L * A];
        for (int y = 0; y < A; y++)
        {
            float v = y / (float)(A - 1);
            // Zonas suaves (sem banda dura nem seno: era isso que
            // desenhava os aneis concentricos da foto 25/12 19:06).
            Color zona;
            if (v < 0.34f) zona = Color.Lerp(
                new Color(0.26f,0.19f,0.12f), new Color(0.34f,0.25f,0.16f), v/0.34f);
            else if (v < 0.72f) zona = Color.Lerp(
                new Color(0.34f,0.25f,0.16f), new Color(0.50f,0.38f,0.26f), (v-0.34f)/0.38f);
            else zona = Color.Lerp(new Color(0.50f,0.38f,0.26f),
                new Color(0.38f,0.29f,0.19f), (v-0.72f)/0.28f);
            for (int x = 0; x < L; x++)
            {
                // Ruido em varias escalas + estrias verticais
                // (coluna quase constante em v) = parede de terra
                // escavada, nao anel pintado.
                float bloco = Hash(x/14, y/10, 20261225);
                float medio = Hash(x/5, y/4, 777001);
                float fino = Hash(x, y, 424243);
                float estria = Hash(x/3, 0, 99173);
                float f = 0.62f + bloco*0.34f + medio*0.22f
                        + fino*0.12f + (estria-0.5f)*0.20f;
                Color c = zona * f;
                // Rachaduras/fendas escuras irregulares.
                if (medio > 0.93f && fino > 0.45f) c *= 0.55f;
                else if (fino > 0.986f)
                    c = Color.Lerp(c, new Color(0.60f,0.57f,0.52f), 0.75f);
                else if (fino < 0.014f) c *= 0.6f;
                // Saia externa: manchas de capim/terra misturadas
                // para a borda nao desenhar um circulo marrom no
                // chao (referencia: detritos somem na grama).
                if (v > 0.84f)
                {
                    float capim = Mathf.SmoothStep(0.45f, 0.85f, bloco)
                        * (v - 0.84f) / 0.16f;
                    c = Color.Lerp(c, new Color(0.30f,0.36f,0.16f),
                        capim * 0.65f);
                }
                px[y*L+x] = c;
            }
        }
        tex.SetPixels(px); tex.Apply(true, true);
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        materialCrateraBase = new Material(sh) { name = "Material_CrateraBase" };
        materialCrateraBase.mainTexture = tex;
        if (materialCrateraBase.HasProperty("_BaseMap"))
            materialCrateraBase.SetTexture("_BaseMap", tex);
        if (materialCrateraBase.HasProperty("_BaseColor"))
            materialCrateraBase.SetColor("_BaseColor", Color.white);
        if (materialCrateraBase.HasProperty("_Smoothness"))
            materialCrateraBase.SetFloat("_Smoothness", 0.05f);
        if (materialCrateraBase.HasProperty("_Metallic"))
            materialCrateraBase.SetFloat("_Metallic", 0f);
        return materialCrateraBase;
    }

    private static void CriarMalhaCrateraBase(Transform pai, BaseCratera cratera)
    {
        // Perfil (raio, altura sobre o fundo, v da textura):
        // fundo plano, parede ingreme, crista, saia de detritos.
        // Mais aneis + jitter por vertice + sombreamento facetado:
        // a versao lisa desenhava circulos perfeitos (foto 25/12
        // 19:06), a referencia e parede escavada irregular.
        float[] raios  = { 0.01f, 2.4f, 3.9f, 4.55f, 5.05f, 5.55f, 6.05f, 6.55f, 7.15f, 7.85f, 8.60f };
        // Crista um pouco mais baixa (pedido 25/12 19:29).
        float[] alturas= { 0.03f, 0.03f, 0.04f, 0.13f, 0.36f, 0.68f, 0.98f, 0.74f, 0.36f, 0.12f, 0.02f };
        float[] vs     = { 0.02f, 0.08f, 0.20f, 0.30f, 0.42f, 0.54f, 0.66f, 0.76f, 0.86f, 0.94f, 1.00f };
        const int segmentos = 128;
        int aneis = raios.Length;
        Vector3[] grade = new Vector3[segmentos * aneis];
        Vector2[] gradeUv = new Vector2[grade.Length];
        float yBase = AlturaSolo(new Vector3(cratera.centro.x, 0f, cratera.centro.y));
        for (int i = 0; i < segmentos; i++)
        {
            float ang = i / (float)segmentos * Mathf.PI * 2f;
            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            float alinhamento = Mathf.Max(Vector2.Dot(dir, cratera.frente),
                                          Vector2.Dot(dir, cratera.direita));
            float abertura = Mathf.SmoothStep(0.68f, 0.94f, alinhamento);
            // Contorno quase liso, como a cratera do Mapa 5
            // (item 7): irregularidade so de leve, sem o
            // facetado de rocha quebrada da versao anterior.
            float irregular = 1f + 0.030f*Mathf.Sin(ang*3f + cratera.centro.x)
                                 + 0.018f*Mathf.Sin(ang*7f + cratera.centro.y);
            float alturaIrregular = 0.94f + 0.07f*Mathf.Sin(ang*4f + 1.7f)
                                          + 0.03f*Mathf.Sin(ang*9f + 0.4f);
            // Mais larga para os lados e para a frente (foto
            // 25/12 19:29), mesmo alongamento das pedras/rota.
            float alongamento = AlongamentoCratera(cratera, dir);
            for (int j = 0; j < aneis; j++)
            {
                float jitterR = j < 2 ? 0f :
                    (Hash(i, j*7, 13579) - 0.5f) * 0.10f;
                float r = raios[j] * (j < 2 ? 1f : irregular)
                        * alongamento + jitterR;
                float h = alturas[j] * alturaIrregular;
                if (j >= 3 && j <= 8)
                    h += (Hash(i*3, j, 24680) - 0.5f) * 0.05f;
                h = Mathf.Max(0.01f, h);
                // Entrada: parede vira rampa baixa de terra.
                h = Mathf.Lerp(h, Mathf.Min(h, 0.10f), abertura);
                Vector2 ponto = cratera.centro + dir * r;
                float yTerreno = AlturaSolo(new Vector3(ponto.x, 0f, ponto.y));
                // Fundo/crista ancorados na base; saia cola no terreno.
                // Saia cola no terreno aos poucos (antes so os
                // 2 ultimos aneis: a saia desenhava fitas marrons
                // soltas sobre a grama, foto 25/12 19:29).
                float ancora = j >= aneis - 3
                    ? Mathf.Lerp(yBase,
                        Mathf.Max(yBase, yTerreno - 0.04f),
                        (j - (aneis - 3)) / 2f)
                    : yBase;
                grade[i*aneis+j] = new Vector3(ponto.x, ancora + h, ponto.y);
                gradeUv[i*aneis+j] = new Vector2(
                    i/(float)segmentos*16f, vs[j]);
            }
        }
        // Vertices compartilhados = normal suave: tigela lisa
        // igual a cratera do Mapa 5 (item 7), sem facetado.
        int qtdTris = segmentos * (aneis - 1) * 2;
        int[] tris = new int[qtdTris * 3];
        int t = 0;
        for (int i = 0; i < segmentos; i++)
        {
            int prox = (i+1) % segmentos;
            for (int j = 0; j < aneis-1; j++)
            {
                int a=i*aneis+j, b=prox*aneis+j, c=i*aneis+j+1, d=prox*aneis+j+1;
                tris[t++] = a; tris[t++] = b; tris[t++] = c;
                tris[t++] = b; tris[t++] = d; tris[t++] = c;
            }
        }
        Vector3[] vertices = grade;
        Vector2[] uvs = gradeUv;
        Mesh malha = new Mesh { name = "Malha_CrateraBase" };
        malha.vertices = vertices; malha.uv = uvs; malha.triangles = tris;
        malha.RecalculateNormals(); malha.RecalculateBounds();
        GameObject obj = new GameObject("Cratera_Base");
        obj.transform.SetParent(pai, false);
        obj.AddComponent<MeshFilter>().sharedMesh = malha;
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = MaterialCrateraBase();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        mr.receiveShadows = true;
    }

    private static void PedraBarranco(Transform pai, Vector3 posicao, float escala,
        System.Random rng)
    {
        // Foto 24/12: pedra quadrada feia em todos os mapas. Era este
        // cubo primitivo (curva da estrada em todo mapa, margem do
        // cânion e anel da cratera) — a decoração já usava o kit do
        // Drive, o barranco não. Agora usa a mesma pedra do bioma
        // (Decoracao_Pedra<Bioma> do zip AssetsNovos5Mapas), em
        // aglomerado: uma grande + uma menor encostada, dimensionadas
        // pela MAIOR dimensão (pela altura a pedra vira torre
        // quadrada) e com a base enterrada.
        string arquivoPedra = ArquivoDecoracao(
            TipoDecoracao.Pedra, indiceMapaAtual, rng.Next(3));
        if (arquivoPedra != null &&
            ModeloOrbit.ExisteModelo(arquivoPedra))
        {
            float giro = (float)rng.NextDouble() * 360f;
            // Tom variando pedra a pedra (cinza quente/frio),
            // p/ a borda nao ler como bolas iguais.
            float tomPedra = 0.82f + (float)rng.NextDouble() * 0.30f;
            Color corPedra = new Color(tomPedra,
                tomPedra * (0.96f + (float)rng.NextDouble() * 0.07f),
                tomPedra * (0.92f + (float)rng.NextDouble() * 0.10f));
            Vector3 basePedra = posicao - Vector3.up * escala * 0.45f;
            GameObject grande = ModeloOrbit.PlugarEmPosicao(
                pai, arquivoPedra, basePedra, giro,
                new ModeloOrbit.Opcoes
                {
                    nomeSuporte = "Pedra_Barranco",
                    aplicarTint = true, corTint = corPedra,
                    forcaTint = 0.22f,
                    tamanhoAlvo = escala * 1.9f,
                    usarAltura = false,
                    ancoragem = ModeloOrbit.Ancoragem.Base,
                    giroYGraus = ModeloOrbit.AjusteGiro.Decoracao
                });
            if (grande != null)
            {
                float ang = (float)rng.NextDouble() * 6.28f;
                Vector3 posMenor = basePedra + new Vector3(
                    Mathf.Cos(ang) * escala * 0.85f, -escala * 0.06f,
                    Mathf.Sin(ang) * escala * 0.85f);
                ModeloOrbit.PlugarEmPosicao(
                    pai, arquivoPedra, posMenor, giro + 137f,
                    new ModeloOrbit.Opcoes
                    {
                        nomeSuporte = "Pedra_Barranco_Menor",
                        aplicarTint = true, corTint = corPedra * 0.92f,
                        forcaTint = 0.22f,
                        tamanhoAlvo = escala * (0.75f
                            + (float)rng.NextDouble() * 0.45f),
                        usarAltura = false,
                        ancoragem = ModeloOrbit.Ancoragem.Base,
                        giroYGraus = ModeloOrbit.AjusteGiro.Decoracao
                    });
                ObstaculosOrbit.RegistrarDecoracao(
                    posicao, escala * 1.15f);
                return;
            }
        }
        // Sem o zip extraído: aglomerado de esferas achatadas e
        // meio enterradas — nunca mais o cubo quadrado da foto.
        int blocos = 2 + rng.Next(2);
        for (int i = 0; i < blocos; i++)
        {
            GameObject pedra = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pedra.name = "Pedra_Barranco";
            pedra.transform.SetParent(pai, false);
            float f = 1f - i * 0.28f;
            pedra.transform.position = posicao + new Vector3(
                (float)(rng.NextDouble() - 0.5) * escala * 0.7f,
                i * escala * 0.32f,
                (float)(rng.NextDouble() - 0.5) * escala * 0.7f);
            pedra.transform.rotation = Quaternion.Euler(
                (float)rng.NextDouble() * 50f - 25f,
                (float)rng.NextDouble() * 360f,
                (float)rng.NextDouble() * 50f - 25f);
            pedra.transform.localScale = new Vector3(
                escala * 1.5f * f, escala * 0.80f * f, escala * 1.15f * f);
            MeshRenderer mr = pedra.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                float tom = 0.85f + (float)rng.NextDouble() * 0.35f;
                // Material compartilhado em cache: não ajustar
                // _Smoothness aqui (mexeria em todas as peças).
                mr.sharedMaterial = MaterialEstrutura(
                    new Color(0.36f * tom, 0.30f * tom, 0.28f * tom));
            }
            Collider col = pedra.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }
        ObstaculosOrbit.RegistrarDecoracao(posicao, escala * 1.15f);
    }

    // Micro-detalhes do chao fundidos (Paint Details do Terrain,
    // 21/12 v2): pedrinhas, tufos de grama e cristais/brasa
    // pequenos espalhados em manchas, longe de estrada e bases,
    // todos fundidos em ate 4 malhas (1 por cor) — sem objeto por
    // item, sem colisor, sem sombra projetada: relevo de verdade
    // de perto custando poucos milhares de triangulos no Xbox.
    private static void GerarDetalhesMiudosChao(Transform pai, int indiceMapa,
        Vector2 tamanhoMapa, int semente, float larguraEstrada,
        List<Vector3> casinhas, List<Vector2[]> trechos)
    {
        int qualidade = Mathf.Clamp(OpcoesOrbit.qualidadeGrafica, 0, 2);
        int alvo = qualidade >= 2 ? 7200 : qualidade == 1 ? 5200 : 3200; // denso como a referencia, fundido

        // Grupos por cor: 0 pedra clara, 1 pedra escura,
        // 2 vegetacao, 3 especial (cristal Lua / brasa Cratera).
        Color[] cores;
        float pTufo, pEspecial, pClara;
        switch (indiceMapa)
        {
            case 1: // Deserto
                cores = new[] { new Color(0.72f, 0.56f, 0.38f),
                                new Color(0.58f, 0.42f, 0.28f),
                                new Color(0.55f, 0.50f, 0.28f),
                                new Color(0.72f, 0.56f, 0.38f) };
                pTufo = 0.28f; pEspecial = 0f; pClara = 0.74f;
                break;
            case 2: // Lua
                cores = new[] { new Color(0.58f, 0.60f, 0.68f),
                                new Color(0.40f, 0.42f, 0.50f),
                                new Color(0.58f, 0.60f, 0.68f),
                                new Color(0.45f, 0.75f, 0.95f) };
                pTufo = 0f; pEspecial = 0.18f; pClara = 0.58f;
                break;
            case 3: // Pantano
                cores = new[] { new Color(0.42f, 0.40f, 0.32f),
                                new Color(0.30f, 0.28f, 0.22f),
                                new Color(0.28f, 0.46f, 0.24f),
                                new Color(0.42f, 0.40f, 0.32f) };
                pTufo = 0.58f; pEspecial = 0f; pClara = 0.82f;
                break;
            case 4: // Cratera
                cores = new[] { new Color(0.46f, 0.38f, 0.34f),
                                new Color(0.28f, 0.23f, 0.21f),
                                new Color(0.28f, 0.23f, 0.21f),
                                new Color(1f, 0.38f, 0.12f) };
                pTufo = 0f; pEspecial = 0.15f; pClara = 0.42f;
                break;
            default: // 0 Planicie
                cores = new[] { new Color(0.52f, 0.50f, 0.44f),
                                new Color(0.40f, 0.36f, 0.30f),
                                new Color(0.16f, 0.36f, 0.12f),
                                new Color(0.92f, 0.88f, 0.62f) }; // florzinha
                pTufo = 0.66f; pEspecial = 0.05f; pClara = 0.86f;
                break;
        }

        List<Vector3>[] vertices = new List<Vector3>[4];
        List<int>[] indices = new List<int>[4];
        List<Vector2>[] uvs = new List<Vector2>[4];
        for (int g = 0; g < 4; g++)
        {
            vertices[g] = new List<Vector3>();
            indices[g] = new List<int>();
            uvs[g] = new List<Vector2>();
        }
        // Tufo texturizado do pacote Fantasy Forest (24/12), so no
        // Mapa 1: cruz de 2 quads com a arte da grama, fundido na
        // mesma malha (4 triangulos por tufo contra 9 do tufo
        // primitivo). Sem a textura, tufo primitivo de sempre.
        Texture2D texturaGrama = indiceMapa == 0
            ? Resources.Load<Texture2D>(
                "Modelos3D/Texturas/Decoracoes/" +
                "Decoracao_GramaFantasia_Color")
            : null;

        System.Random rng = new System.Random(
            semente * 31 + indiceMapa * 977 + 20261221);
        int colocados = 0;
        for (int tentativa = 0;
             tentativa < alvo * 6 && colocados < alvo; tentativa++)
        {
            float x = ((float)rng.NextDouble() - 0.5f) * (tamanhoMapa.x - 6f);
            float z = ((float)rng.NextDouble() - 0.5f) * (tamanhoMapa.y - 6f);
            // Densidade em manchas (nao e sorteio uniforme).
            float mancha = Hash(Mathf.FloorToInt(x / 14f),
                                Mathf.FloorToInt(z / 14f), semente + 7171);
            if (rng.NextDouble() > 0.22f + mancha * 0.78f) continue;
            Vector2 ponto = new Vector2(x, z);
            if (trechos.Count > 0 &&
                DistanciaAteEstrada(ponto, trechos, out _, null) <
                    larguraEstrada * 0.5f + 0.30f) continue;
            bool pertoCasinha = false;
            foreach (Vector3 casinha in casinhas)
                if (Vector2.Distance(ponto,
                        new Vector2(casinha.x, casinha.z)) < 10.5f)
                    pertoCasinha = true;
            if (pertoCasinha) continue;
            // Mapa 2 (ponte): nada flutuando no canion.
            if (indiceMapa == 1 && Mathf.Abs(x) < 22.5f) continue;
            float solo = AlturaSolo(new Vector3(x, 0f, z));
            float inclinacao = Mathf.Max(
                Mathf.Abs(AlturaSolo(new Vector3(x + 0.7f, 0f, z)) - solo),
                Mathf.Abs(AlturaSolo(new Vector3(x, 0f, z + 0.7f)) - solo));
            if (inclinacao > 0.6f) continue;

            float sorteio = (float)rng.NextDouble();
            float giro = (float)rng.NextDouble() * Mathf.PI * 2f;
            Vector3 posicao = new Vector3(x, solo, z);
            if (sorteio < pTufo)
            {
                float escala = 0.46f + (float)rng.NextDouble() * 0.46f;
                AdicionarTufoDetalhe(vertices[2], indices[2],
                                     uvs[2], texturaGrama != null,
                                     posicao, escala, giro, rng);
            }
            else if (sorteio < pTufo + pEspecial)
            {
                float escala = 0.22f + (float)rng.NextDouble() * 0.30f;
                AdicionarCristalDetalhe(vertices[3], indices[3],
                                        posicao, escala, giro, rng);
            }
            else
            {
                int grupo = sorteio < pClara ? 0 : 1;
                float escala = 0.14f + Mathf.Pow(
                    (float)rng.NextDouble(), 1.6f) * 0.42f;
                AdicionarPedrinhaDetalhe(vertices[grupo], indices[grupo],
                                         posicao, escala, giro, rng);
            }
            colocados++;
        }

        // Passe extra junto a estrada (foto 21/12: acostamento
        // pelado): tufos e pedrinhas encostados na fita, dos dois
        // lados, seguindo a curva. Sem colisor, so visual.
        int alvoEstrada = qualidade >= 2 ? 950 : qualidade == 1 ? 720 : 520;
        int colocadosEstrada = 0;
        for (int tentativa = 0;
             tentativa < alvoEstrada * 4 && colocadosEstrada < alvoEstrada
             && trechos.Count > 0; tentativa++)
        {
            Vector2[] trecho = trechos[rng.Next(trechos.Count)];
            if (trecho.Length < 2) continue;
            int seg = rng.Next(trecho.Length - 1);
            float tSeg = (float)rng.NextDouble();
            Vector2 centro = Vector2.Lerp(trecho[seg], trecho[seg + 1], tSeg);
            Vector2 direcao = trecho[seg + 1] - trecho[seg];
            if (direcao.sqrMagnitude < 0.01f) continue;
            direcao = direcao.normalized;
            Vector2 perpendicular = new Vector2(-direcao.y, direcao.x);
            float lado = rng.NextDouble() < 0.5 ? 1f : -1f;
            float afastamento = larguraEstrada * 0.5f + 0.35f
                + Mathf.Pow((float)rng.NextDouble(), 1.5f) * 1.9f;
            Vector2 ponto = centro + perpendicular * (lado * afastamento);
            bool pertoCasinha = false;
            foreach (Vector3 casinha in casinhas)
                if (Vector2.Distance(ponto,
                        new Vector2(casinha.x, casinha.z)) < 8.5f)
                    pertoCasinha = true;
            if (pertoCasinha) continue;
            if (indiceMapa == 1 && Mathf.Abs(ponto.x) < 22.5f)
                continue; // canion/ponte livres
            float solo = AlturaSolo(new Vector3(ponto.x, 0f, ponto.y));
            Vector3 posicao = new Vector3(ponto.x, solo, ponto.y);
            float giro = (float)rng.NextDouble() * Mathf.PI * 2f;
            if (rng.NextDouble() < pTufo + 0.25f && pTufo > 0f)
            {
                float escala = 0.52f + (float)rng.NextDouble() * 0.52f;
                AdicionarTufoDetalhe(vertices[2], indices[2],
                                     uvs[2], texturaGrama != null,
                                     posicao, escala, giro, rng);
            }
            else
            {
                int grupo = rng.NextDouble() < pClara ? 0 : 1;
                float escala = 0.13f + Mathf.Pow(
                    (float)rng.NextDouble(), 1.4f) * 0.40f;
                AdicionarPedrinhaDetalhe(vertices[grupo], indices[grupo],
                                         posicao, escala, giro, rng);
            }
            colocadosEstrada++;
        }

        string[] nomes = { "Detalhe_PedraClara", "Detalhe_PedraEscura",
                           "Detalhe_Vegetacao", "Detalhe_Especial" };
        for (int g = 0; g < 4; g++)
        {
            if (indices[g].Count == 0) continue;
            Mesh malha = new Mesh { name = nomes[g] };
            malha.SetVertices(vertices[g]);
            if (uvs[g].Count == vertices[g].Count)
                malha.SetUVs(0, uvs[g]);
            malha.SetTriangles(indices[g], 0);
            if (g == 2 && texturaGrama != null)
            {
                // Normal para cima: o tufo em cruz recebe a luz do
                // sol como o chao, sem um lado escuro e outro claro.
                Vector3[] normais = new Vector3[vertices[g].Count];
                for (int n = 0; n < normais.Length; n++)
                    normais[n] = Vector3.up;
                malha.normals = normais;
            }
            else malha.RecalculateNormals();
            malha.RecalculateBounds();
            GameObject objeto = new GameObject(nomes[g]);
            objeto.transform.SetParent(pai, false);
            objeto.AddComponent<MeshFilter>().sharedMesh = malha;
            MeshRenderer render = objeto.AddComponent<MeshRenderer>();
            Material material = MaterialEstrutura(cores[g]);
            if (g == 2 && texturaGrama != null)
            {
                // Arte da grama com recorte alfa (sem o shader
                // antigo do pacote, que e do Built-in e nao do URP).
                material = new Material(material);
                if (material.HasProperty("_BaseMap"))
                    material.SetTexture("_BaseMap", texturaGrama);
                if (material.HasProperty("_MainTex"))
                    material.SetTexture("_MainTex", texturaGrama);
                if (material.HasProperty("_BaseColor"))
                    material.SetColor("_BaseColor", Color.white);
                if (material.HasProperty("_Color"))
                    material.SetColor("_Color", Color.white);
                if (material.HasProperty("_AlphaClip"))
                    material.SetFloat("_AlphaClip", 1f);
                if (material.HasProperty("_Cutoff"))
                    material.SetFloat("_Cutoff", 0.45f);
                material.EnableKeyword("_ALPHATEST_ON");
            }
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", 0f);
            if (material.HasProperty("_Cull"))
                material.SetFloat("_Cull", 0f); // tufo dos dois lados
            if (g == 3 && (indiceMapa == 2 || indiceMapa == 4)
                && material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", cores[g] * 0.55f);
                material.EnableKeyword("_EMISSION");
            }
            render.sharedMaterial = material;
            render.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            render.receiveShadows = true;
        }
    }

    // Pedrinha angular (octaedro achatado e torto) fundida na malha.
    private static void AdicionarPedrinhaDetalhe(List<Vector3> vertices,
        List<int> indices, Vector3 posicao, float escala, float giro,
        System.Random rng)
    {
        int inicio = vertices.Count;
        float rx = escala * (0.7f + (float)rng.NextDouble() * 0.5f);
        float rz = escala * (0.7f + (float)rng.NextDouble() * 0.5f);
        float ry = escala * 0.42f;
        Vector3 centro = posicao + Vector3.up * (ry * 0.35f);
        vertices.Add(centro + Vector3.up * ry);          // topo
        vertices.Add(centro - Vector3.up * ry);          // baixo
        for (int i = 0; i < 4; i++)
        {
            float angulo = giro + i * Mathf.PI * 0.5f
                         + ((float)rng.NextDouble() - 0.5f) * 0.5f;
            float raio = 0.8f + (float)rng.NextDouble() * 0.4f;
            vertices.Add(centro + new Vector3(
                Mathf.Cos(angulo) * rx * raio,
                ((float)rng.NextDouble() - 0.5f) * ry * 0.5f,
                Mathf.Sin(angulo) * rz * raio));
        }
        for (int i = 0; i < 4; i++)
        {
            int a = inicio + 2 + i;
            int b = inicio + 2 + (i + 1) % 4;
            indices.Add(inicio); indices.Add(b); indices.Add(a);
            indices.Add(inicio + 1); indices.Add(a); indices.Add(b);
        }
    }

    // Tufo de grama: 9 laminas triangulares largas e curvadas
    // (material dos dois lados), fundido na malha da vegetacao.
    // Antes eram 7 espinhos finos e altos, verde neon na foto.
    private static void AdicionarTufoDetalhe(List<Vector3> vertices,
        List<int> indices, List<Vector2> uvs, bool texturizado,
        Vector3 posicao, float escala, float giro,
        System.Random rng)
    {
        if (texturizado)
        {
            // Cruz de 2 quads com a arte do tufo (grassmesh).
            float meiaLargura = escala * 0.55f;
            float alturaTufo = escala *
                (0.85f + (float)rng.NextDouble() * 0.35f);
            for (int q = 0; q < 2; q++)
            {
                float angulo = giro + q * Mathf.PI * 0.5f;
                Vector3 lado = new Vector3(Mathf.Cos(angulo), 0f,
                                           Mathf.Sin(angulo));
                Vector3 baseTufo = posicao - Vector3.up * 0.03f;
                int inicioQuad = vertices.Count;
                vertices.Add(baseTufo - lado * meiaLargura);
                vertices.Add(baseTufo + lado * meiaLargura);
                vertices.Add(baseTufo + lado * meiaLargura +
                             Vector3.up * alturaTufo);
                vertices.Add(baseTufo - lado * meiaLargura +
                             Vector3.up * alturaTufo);
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(1f, 1f));
                uvs.Add(new Vector2(0f, 1f));
                indices.Add(inicioQuad); indices.Add(inicioQuad + 1);
                indices.Add(inicioQuad + 2);
                indices.Add(inicioQuad); indices.Add(inicioQuad + 2);
                indices.Add(inicioQuad + 3);
            }
            return;
        }
        for (int i = 0; i < 9; i++)
        {
            float angulo = giro + i * (Mathf.PI * 2f / 9f)
                         + ((float)rng.NextDouble() - 0.5f) * 0.6f;
            Vector3 direcao = new Vector3(Mathf.Cos(angulo), 0f,
                                          Mathf.Sin(angulo));
            Vector3 lado = new Vector3(-direcao.z, 0f, direcao.x);
            float largura = 0.055f + escala * 0.075f;
            float altura = escala * (0.48f + (float)rng.NextDouble() * 0.42f);
            Vector3 baseCentro = posicao + direcao * escala * 0.12f
                               - Vector3.up * 0.03f;
            int inicio = vertices.Count;
            vertices.Add(baseCentro - lado * largura);
            vertices.Add(baseCentro + lado * largura);
            vertices.Add(baseCentro + direcao * escala * 0.52f
                         + Vector3.up * altura);
            uvs.Add(Vector2.zero); uvs.Add(Vector2.zero);
            uvs.Add(Vector2.zero);
            indices.Add(inicio); indices.Add(inicio + 1);
            indices.Add(inicio + 2);
        }
    }

    // Cristal/brasa pequeno: cone de 5 lados inclinado, fundido.
    private static void AdicionarCristalDetalhe(List<Vector3> vertices,
        List<int> indices, Vector3 posicao, float escala, float giro,
        System.Random rng)
    {
        int inicio = vertices.Count;
        Vector3 ponta = posicao + new Vector3(
            ((float)rng.NextDouble() - 0.5f) * escala * 0.5f,
            escala * 1.15f,
            ((float)rng.NextDouble() - 0.5f) * escala * 0.5f);
        vertices.Add(ponta);
        for (int i = 0; i < 5; i++)
        {
            float angulo = giro + i * (Mathf.PI * 2f / 5f);
            vertices.Add(posicao + new Vector3(
                Mathf.Cos(angulo) * escala * 0.34f, -0.04f,
                Mathf.Sin(angulo) * escala * 0.34f));
        }
        for (int i = 0; i < 5; i++)
        {
            indices.Add(inicio);
            indices.Add(inicio + 1 + (i + 1) % 5);
            indices.Add(inicio + 1 + i);
        }
    }

    // v9: sulcos em geometria (foto 21/12 21:59 estrada lisa):
    // duas faixas escuras translucidas + centro de mato seguindo a
    // curva, visiveis mesmo se a textura da foto nao carregar.
    private static Material matSulcoEstrada;
    private static Material matCentroEstrada;
    private static int indiceSulcoEstrada = -1;
    private static Material MaterialFaixaEstrada(Color cor, string nome)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh) { name = nome };
        // Gradiente alfa: borda suave, centro forte.
        Texture2D grad = new Texture2D(64, 4, TextureFormat.RGBA32, false);
        Color[] px = new Color[64 * 4];
        for (int y = 0; y < 4; y++) for (int x = 0; x < 64; x++)
        {
            float u = x / 63f;
            float a = Mathf.Sin(u * Mathf.PI);
            px[y * 64 + x] = new Color(1f, 1f, 1f, a * a);
        }
        grad.SetPixels(px); grad.Apply();
        grad.wrapMode = TextureWrapMode.Clamp;
        m.mainTexture = grad;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", grad);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", grad);
        m.color = cor;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cor);
        if (m.HasProperty("_Color")) m.SetColor("_Color", cor);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.05f);
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); // v10
        TornarTransparente(m, 2460);
        return m;
    }

    // v29 (foto 26/12 21:03 "estrada muito feia", larga e
    // sem faixa visivel): faixa de borda e tracejado central
    // em GEOMETRIA por cima da fita, unlit opaco. A faixa so
    // na textura sumia no mip de longe; geometria nao some.
    private static Material matFaixaBrancaAsfalto;
    private static Material matFaixaAmarelaAsfalto;
    private static Material MaterialFaixaAsfalto(Color cor, string nome)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        Material m = new Material(sh) { name = nome };
        m.color = cor;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cor);
        if (m.HasProperty("_Color")) m.SetColor("_Color", cor);
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
        if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", 0f);
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 0f);
        return m;
    }
    private static void CriarFaixasAsfalto(Transform pai,
        List<Vector2> centros, float larguraEstrada, int numero)
    {
        if (matFaixaBrancaAsfalto == null)
        {
            matFaixaBrancaAsfalto = MaterialFaixaAsfalto(
                new Color(0.94f, 0.93f, 0.88f), "Material_FaixaBrancaAsfalto");
            matFaixaAmarelaAsfalto = MaterialFaixaAsfalto(
                new Color(0.96f, 0.73f, 0.15f), "Material_FaixaAmarelaAsfalto");
        }
        float meia = larguraEstrada * 0.5f;
        // (deslocamento, meia-largura, material, tracejado?)
        var faixas = new (float, float, Material, bool)[]
        {
            (-(meia - 0.24f), 0.075f, matFaixaBrancaAsfalto, false),
            ( (meia - 0.24f), 0.075f, matFaixaBrancaAsfalto, false),
            (0f, 0.085f, matFaixaAmarelaAsfalto, true),
        };
        foreach (var (desloc, meiaFaixa, mat, tracejado) in faixas)
        {
            List<Vector3> verts = new List<Vector3>();
            List<int> tris = new List<int>();
            float percorrido = 0f;
            for (int i = 0; i < centros.Count; i++)
            {
                Vector2 centro = centros[i];
                Vector2 dir = i + 1 < centros.Count ? centros[i + 1] - centro
                    : centro - centros[i - 1];
                if (i > 0 && i + 1 < centros.Count) dir = centros[i + 1] - centros[i - 1];
                dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
                Vector2 perp = new Vector2(-dir.y, dir.x);
                if (i > 0) percorrido += Vector2.Distance(centros[i - 1], centro);
                int baseVert = verts.Count;
                for (int c = 0; c < 2; c++)
                {
                    float t = c == 0 ? -1f : 1f;
                    Vector2 pos = centro + perp * (desloc + t * meiaFaixa);
                    // Fita em 0,14 + coroa; faixa 3 cm acima dela.
                    float y = AlturaSolo(new Vector3(pos.x, 0f, pos.y)) + 0.20f;
                    verts.Add(new Vector3(pos.x, y, pos.y));
                }
                if (i + 1 < centros.Count)
                {
                    // Tracejado: 1,7 m pintado, 1,5 m de vao.
                    bool pinta = !tracejado
                        || (percorrido % 3.2f) < 1.7f;
                    if (pinta)
                    {
                        tris.Add(baseVert); tris.Add(baseVert + 1); tris.Add(baseVert + 2);
                        tris.Add(baseVert + 1); tris.Add(baseVert + 3); tris.Add(baseVert + 2);
                    }
                }
            }
            if (tris.Count == 0) continue;
            Mesh malha = new Mesh { name = "FaixaAsfalto_" + numero };
            malha.SetVertices(verts);
            malha.SetTriangles(tris, 0);
            Vector3[] normais = new Vector3[verts.Count];
            for (int n = 0; n < normais.Length; n++) normais[n] = Vector3.up;
            malha.normals = normais;
            malha.RecalculateBounds();
            GameObject obj = new GameObject("FaixaAsfalto_" + numero);
            obj.transform.SetParent(pai, false);
            obj.AddComponent<MeshFilter>().sharedMesh = malha;
            MeshRenderer r = obj.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }
    private static void CriarSulcosEstrada(Transform pai,
        List<Vector2> centros, float larguraEstrada, int numero,
        int indiceMapa)
    {
        // Material por bioma (melhoria 21:57): no deserto o
        // centro da estrada e areia clara, nao mato verde, e o
        // sulco e marrom quente sobre a areia compactada. O
        // cache guarda o bioma: trocar de mapa refaz o material
        // em vez de herdar a cor do mapa anterior.
        if (matSulcoEstrada == null || indiceSulcoEstrada != indiceMapa)
        {
            indiceSulcoEstrada = indiceMapa;
            matSulcoEstrada = MaterialFaixaEstrada(
                indiceMapa == 1
                    ? new Color(0.20f, 0.12f, 0.06f, 0.85f)
                    : new Color(0.13f, 0.08f, 0.04f, 0.88f),
                "Material_SulcoEstrada");
            matCentroEstrada = MaterialFaixaEstrada(
                indiceMapa == 1
                    ? new Color(0.78f, 0.60f, 0.38f, 0.35f)
                    : new Color(0.13f, 0.30f, 0.08f, 0.45f),
                "Material_CentroEstrada");
        }
        float meia = larguraEstrada * 0.5f;
        // (deslocamento, meia-largura da faixa, material)
        var faixas = new (float, float, Material)[]
        {
            (-meia * 0.36f, 0.46f, matSulcoEstrada),
            ( meia * 0.36f, 0.46f, matSulcoEstrada),
            (0f, 0.34f, matCentroEstrada),
        };
        foreach (var (desloc, meiaFaixa, mat) in faixas)
        {
            List<Vector3> verts = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();
            float percorrido = 0f;
            for (int i = 0; i < centros.Count; i++)
            {
                Vector2 centro = centros[i];
                Vector2 dir = i + 1 < centros.Count ? centros[i + 1] - centro
                    : centro - centros[i - 1];
                if (i > 0 && i + 1 < centros.Count) dir = centros[i + 1] - centros[i - 1];
                dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
                Vector2 perp = new Vector2(-dir.y, dir.x);
                if (i > 0) percorrido += Vector2.Distance(centros[i - 1], centro);
                // Ondulacao leve p/ nao parecer faixa pintada reta.
                float ond = Mathf.Sin(percorrido * 0.55f + numero * 2.3f + desloc) * 0.07f;
                for (int c = 0; c < 2; c++)
                {
                    float t = c == 0 ? -1f : 1f;
                    Vector2 pos = centro + perp * (desloc + ond + t * meiaFaixa);
                    float y = AlturaSolo(new Vector3(pos.x, 0f, pos.y)) + 0.17f;
                    verts.Add(new Vector3(pos.x, y, pos.y));
                    uvs.Add(new Vector2(c, percorrido / 7f));
                }
                if (i + 1 < centros.Count)
                {
                    int b = i * 2;
                    // v10: ordem invertida — a antiga deixava a face
                    // virada p/ BAIXO (perp = (-dir.y, dir.x) gira ao
                    // contrario do terreno) e o Unity descartava a
                    // faixa inteira no culling. Era o "nada ainda".
                    tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                    tris.Add(b + 1); tris.Add(b + 3); tris.Add(b + 2);
                }
            }
            Mesh malha = new Mesh { name = "SulcoEstrada_" + numero };
            malha.SetVertices(verts); malha.SetUVs(0, uvs);
            malha.SetTriangles(tris, 0);
            Vector3[] normaisSulco = new Vector3[verts.Count];
            for (int n = 0; n < normaisSulco.Length; n++)
                normaisSulco[n] = Vector3.up; // v13: mesmo brilho
            malha.normals = normaisSulco;
            malha.RecalculateBounds();
            GameObject obj = new GameObject("SulcoEstrada_" + numero);
            obj.transform.SetParent(pai, false);
            obj.AddComponent<MeshFilter>().sharedMesh = malha;
            MeshRenderer r = obj.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = true;
        }
    }

    private static IEnumerator GerarEstradasRotina(
        Transform pai, int indiceMapa, float larguraEstrada, List<Vector2[]> trechos,
        System.Action<float, string> aoProgredir)
    {
        aoProgredir?.Invoke(0f, "Asfaltando as estradas...");
        Material matEstrada = null;
        Material matAcostamento = null;
        IEnumerator rotinaMaterial = CriarMaterialEstradaRotina(
            indiceMapa, FaixaProgresso(aoProgredir, 0f, 0.7f),
            (material, materialAcostamento) => { matEstrada = material; matAcostamento = materialAcostamento; });
        while (rotinaMaterial.MoveNext())
            yield return rotinaMaterial.Current;

        int numero = 1;
        foreach (Vector2[] trecho in trechos)
        {
            // Fita seguindo a curva (polilinha do CurvarTrecho),
            // subdividida para acompanhar o relevo sem quina.
            List<Vector2> centros = new List<Vector2>();
            for (int seg = 0; seg + 1 < trecho.Length; seg++)
            {
                float compSeg = Vector2.Distance(trecho[seg], trecho[seg + 1]);
                int sub = Mathf.Max(1, Mathf.CeilToInt(compSeg / 2f));
                for (int k = (seg == 0 ? 0 : 1); k <= sub; k++)
                    centros.Add(Vector2.Lerp(trecho[seg], trecho[seg + 1],
                        k / (float)sub));
            }
            // Secao transversal v3: colunas com coroa no centro e
            // sulcos rebaixados onde o pneu passa (relevo de verdade,
            // a luz lateral desenha), bordas ondulando por lado.
            float[] colunas = { -1f, -0.80f, -0.60f, -0.42f, -0.20f, 0f,
                                 0.20f, 0.42f, 0.60f, 0.80f, 1f };
            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uvsEstrada = new List<Vector2>();
            List<int> triangulos = new List<int>();
            float percorrido = 0f;
            for (int sIdx = 0; sIdx < centros.Count; sIdx++)
            {
                Vector2 centro = centros[sIdx];
                Vector2 direcao = sIdx + 1 < centros.Count
                    ? centros[sIdx + 1] - centro
                    : centro - centros[sIdx - 1];
                if (sIdx > 0 && sIdx + 1 < centros.Count)
                    direcao = centros[sIdx + 1] - centros[sIdx - 1];
                direcao = direcao.sqrMagnitude > 0.001f
                    ? direcao.normalized : Vector2.right;
                Vector2 perpendicular = new Vector2(-direcao.y, direcao.x);
                if (sIdx > 0)
                    percorrido += Vector2.Distance(centros[sIdx - 1], centro);
                float ondAmp = indiceMapa == 0 ? 0.015f : 0.10f; // v28 asfalto borda reta
                float ondEsq = 1f + ondAmp * Mathf.Sin(percorrido * 0.33f + numero * 1.7f)
                                  + ondAmp * 0.5f * Mathf.Sin(percorrido * 0.91f + 2.1f);
                float ondDir = 1f + ondAmp * Mathf.Sin(percorrido * 0.29f + 4.2f + numero)
                                  + ondAmp * 0.5f * Mathf.Sin(percorrido * 0.83f + 0.7f);
                float meia = larguraEstrada * 0.5f;
                float vEstrada = percorrido / 7f; // v5: repete a cada 7 m (14 esticava o sulco)
                for (int c = 0; c < colunas.Length; c++)
                {
                    float t = colunas[c]; // -1 esquerda .. 1 direita
                    float ond = t < 0f ? ondEsq : ondDir;
                    Vector2 pos = centro + perpendicular * (t * meia * ond);
                    float coroa = 0.028f * (1f - t * t);
                    float sulco = 0.026f * Mathf.Exp(
                        -Mathf.Pow((Mathf.Abs(t) - 0.42f) / 0.17f, 2f));
                    // Fita mais alta (26/12 19:24 "nao consigo
                    // ver as estradas"): 0,075 m colava no
                    // relevo e a reserva bege pintada no chao
                    // engolia o asfalto de longe; 0,16 m poe a
                    // fita escura por cima de verdade, sem
                    // degrau visivel de perto.
                    float y = AlturaSolo(new Vector3(pos.x, 0f, pos.y))
                            + (indiceMapa == 0 ? 0.14f : 0.32f) + coroa - sulco; // v28 fita assentada
                    vertices.Add(new Vector3(pos.x, y, pos.y));
                    uvsEstrada.Add(new Vector2((t + 1f) * 0.5f, vEstrada));
                }
                if (sIdx + 1 < centros.Count)
                {
                    int baseIdx = sIdx * colunas.Length;
                    for (int c = 0; c + 1 < colunas.Length; c++)
                    {
                        int i = baseIdx + c;
                        // v10: mesma inversao dos sulcos. A fita nascia
                        // de costas (normal p/ baixo) e era descartada;
                        // o que aparecia era so a pintura do chao +
                        // acostamento, por isso a foto nunca aparecia.
                        triangulos.Add(i); triangulos.Add(i + 1); triangulos.Add(i + colunas.Length);
                        triangulos.Add(i + 1); triangulos.Add(i + colunas.Length + 1);
                        triangulos.Add(i + colunas.Length);
                    }
                }
            }

            Mesh malha = new Mesh { name = "Estrada_" + numero };
            malha.SetVertices(vertices);
            Color[] coresEstrada = new Color[vertices.Count];
            for (int i = 0; i < coresEstrada.Length; i++)
                coresEstrada[i] = Color.white;
            malha.colors = coresEstrada;
            malha.SetUVs(0, uvsEstrada);
            malha.SetTriangles(triangulos, 0);
            // v13: normal sempre p/ cima. Com a normal do relevo, o
            // trecho alinhado com o sol saia claro e o perpendicular
            // escuro (foto 22/12) — a foto da estrada ja traz o sulco.
            Vector3[] normaisEstrada = new Vector3[vertices.Count];
            for (int n = 0; n < normaisEstrada.Length; n++)
                normaisEstrada[n] = Vector3.up;
            malha.normals = normaisEstrada;
            malha.RecalculateTangents();
            malha.RecalculateBounds();

            GameObject estrada = new GameObject("Estrada_" + numero);
            estrada.transform.SetParent(pai, false);
            estrada.AddComponent<MeshFilter>().sharedMesh = malha;
            MeshRenderer renderEstrada = estrada.AddComponent<MeshRenderer>();
            renderEstrada.sharedMaterial = matEstrada;
            renderEstrada.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            // Estrada nao recebe sombra (26/12 19:24): acne
            // de sombra sobre a fita lavava o asfalto escuro
            // em mancha clara e a rua sumia no mapa todo.
            // Sombra de arvore/base continua no terreno.
            renderEstrada.receiveShadows = false;
            if (indiceMapa == 0)
                CriarFaixasAsfalto(pai, centros, larguraEstrada, numero);
            else if (indiceMapa != 2 && indiceMapa != 4)
                CriarSulcosEstrada(pai, centros, larguraEstrada, numero, indiceMapa);

            // v13: pedra grande encostada na curva (o motivo do
            // desvio, pedido 22/12): 1-2 por trecho longo, do lado
            // de fora da dobra, sem invadir a fita nem a base.
            if (centros.Count > 14)
            {
                System.Random rngPedra = new System.Random(20261222 + numero * 977 + indiceMapa * 131);
                foreach (float fracao in new[] { 0.36f, 0.68f })
                {
                    if (rngPedra.NextDouble() < 0.35) continue;
                    int idxPedra = Mathf.Clamp(Mathf.RoundToInt(
                        fracao * (centros.Count - 1)), 1, centros.Count - 2);
                    Vector2 dirPedra = (centros[idxPedra + 1] - centros[idxPedra - 1]).normalized;
                    Vector2 perpPedra = new Vector2(-dirPedra.y, dirPedra.x);
                    float ladoPedra = rngPedra.NextDouble() < 0.5 ? 1f : -1f;
                    Vector2 posPedra2 = centros[idxPedra] + perpPedra * ladoPedra
                        * (larguraEstrada * 0.5f + 2.6f);
                    // Nada de pedra bloqueando a entrada da ponte
                    // nem a borda/entrada da cratera de uma base.
                    if (indiceMapa == 1 && Mathf.Abs(posPedra2.x) < 40f &&
                        Mathf.Abs(posPedra2.y) < 11f) continue;
                    bool naCratera = false;
                    foreach (BaseCratera cratera in craterasBases)
                        if (Vector2.Distance(posPedra2, cratera.centro) <
                            cratera.raio + 3f)
                            naCratera = true;
                    if (naCratera) continue;
                    Vector3 posPedra = new Vector3(posPedra2.x,
                        AlturaSolo(new Vector3(posPedra2.x, 0f, posPedra2.y)) + 0.3f,
                        posPedra2.y);
                    PedraBarranco(pai, posPedra,
                        1.8f + (float)rngPedra.NextDouble() * 1.2f, rngPedra);
                }
            }

            // Pedrinhas assentadas nas margens da estrada
            // (referencia 25/12: borda viva, nao fita lisa sobre
            // a grama). Sem obstaculo: e so leitura visual.
            {
                System.Random rngMargem = new System.Random(
                    20261227 + numero * 613 + indiceMapa * 71);
                // Deserto (melhoria 21:57): margem de pedrinhas
                // mais densa e dos DOIS lados da estrada de areia
                // compactada, para a rota ler de longe. Baixa
                // mantem o alternado de sempre (Xbox).
                OpcoesOrbit.GarantirCarregado();
                bool margemDupla = indiceMapa == 1
                    && OpcoesOrbit.qualidadeGrafica >= 1;
                float desdePedra = 3f;
                int ladoPedraMargem = 1;
                for (int sIdx = 1; sIdx + 1 < centros.Count; sIdx++)
                {
                    desdePedra -= Vector2.Distance(
                        centros[sIdx - 1], centros[sIdx]);
                    if (desdePedra > 0f) continue;
                    desdePedra = margemDupla
                        ? 4.0f + (float)rngMargem.NextDouble() * 2.5f
                        : 5.5f + (float)rngMargem.NextDouble() * 3.5f;
                    Vector2 dirM = (centros[sIdx + 1]
                        - centros[sIdx - 1]).normalized;
                    Vector2 perpM = new Vector2(-dirM.y, dirM.x);
                    int ladosMargem = margemDupla ? 2 : 1;
                    for (int lm = 0; lm < ladosMargem; lm++)
                    {
                    int ladoM = margemDupla
                        ? (lm == 0 ? -1 : 1) : ladoPedraMargem;
                    Vector2 posM = centros[sIdx] + perpM
                        * ladoM * (larguraEstrada * 0.5f
                            + 0.45f + (float)rngMargem.NextDouble() * 0.7f);
                    if (indiceMapa == 1 && Mathf.Abs(posM.x) < 34f
                        && Mathf.Abs(posM.y) < 10f) continue;
                    float escM = (indiceMapa == 1 ? 0.45f : 0.35f)
                        + (float)rngMargem.NextDouble() * 0.55f;
                    string arquivoPedrinha = ArquivoDecoracao(
                        TipoDecoracao.Pedra, indiceMapa, sIdx);
                    if (arquivoPedrinha != null &&
                        ModeloOrbit.ExisteModelo(arquivoPedrinha))
                        ModeloOrbit.PlugarEmPosicao(pai, arquivoPedrinha,
                            new Vector3(posM.x,
                                AlturaSolo(new Vector3(posM.x, 0f, posM.y))
                                    - escM * 0.25f, posM.y),
                            (float)rngMargem.NextDouble() * 360f,
                            new ModeloOrbit.Opcoes
                            {
                                nomeSuporte = "Pedra_Margem_Estrada",
                                tamanhoAlvo = escM * 1.6f,
                                usarAltura = false,
                                ancoragem = ModeloOrbit.Ancoragem.Base,
                                giroYGraus = ModeloOrbit.AjusteGiro.Decoracao
                            });
                    }
                    ladoPedraMargem = -ladoPedraMargem;
                }
            }

            // Postes de luz alternando os lados, seguindo a curva.
            GameObject grupoPostes = CriarGrupo(pai, "Postes_Estrada_" + numero);
            Color corLuzPoste = indiceMapa == 2 ? new Color(0.65f, 0.90f, 1f)
                              : indiceMapa == 4 ? new Color(1f, 0.55f, 0.25f)
                              : indiceMapa == 3 ? new Color(0.70f, 1f, 0.65f)
                              : new Color(1f, 0.88f, 0.55f);
            int ladoPoste = 1;
            float desdePoste = 9f;
            for (int sIdx = 1; sIdx + 1 < centros.Count; sIdx++)
            {
                desdePoste -= Vector2.Distance(centros[sIdx - 1], centros[sIdx]);
                if (desdePoste > 0f) continue;
                desdePoste = 17f;
                Vector2 centro = centros[sIdx];
                Vector2 direcao = (centros[sIdx + 1] - centros[sIdx - 1]).normalized;
                Vector2 perpendicular = new Vector2(-direcao.y, direcao.x);
                Vector2 posPoste = centro + perpendicular * ladoPoste * (larguraEstrada * 0.5f + 1.3f);
                ladoPoste = -ladoPoste;
                float soloPoste = AlturaSolo(new Vector3(posPoste.x, 0f, posPoste.y));

                // Poste de luz 3D (LanternPost_A free do Drive,
                // foto 25/12: achar modelo no lugar das luzes
                // primitivas). Braco virado para a estrada; luz e
                // script do pacote sao removidos pelo Plugar
                // (luz repetida mata o Xbox, fica o vidro aceso).
                // Sem o zip, o poste primitivo de sempre.
                Vector2 rumoEstrada = perpendicular * -ladoPoste;
                GameObject poste3d = ModeloOrbit.PlugarEmPosicao(
                    grupoPostes.transform, "Modelos3D/Decoracao_PosteLuz",
                    new Vector3(posPoste.x, soloPoste, posPoste.y),
                    Mathf.Atan2(rumoEstrada.x, rumoEstrada.y) *
                        Mathf.Rad2Deg,
                    new ModeloOrbit.Opcoes
                    {
                        nomeSuporte = "Poste_Luz",
                        tamanhoAlvo = 3.4f,
                        usarAltura = true,
                        ancoragem = ModeloOrbit.Ancoragem.Base,
                        giroYGraus = ModeloOrbit.AjusteGiro.Decoracao
                    });
                // Sem poste geometrico primitivo: so o modelo
                // 3D detalhado (LanternPost_A). Sem o zip, nao
                // nasce poste em vez de nascer cilindro/esfera.
                if (poste3d != null)
                {
                    ObstaculosOrbit.RegistrarDecoracao(
                        new Vector3(posPoste.x, soloPoste,
                            posPoste.y), 0.45f);
                    // Luz acesa visivel (26/12): globo
                    // emissivo na altura do braco + poco de
                    // luz no chao, cor do bioma. Sem Light
                    // real (Xbox).
                    Vector2 posGlobo = posPoste + rumoEstrada * 0.55f;
                    LuzVisual(grupoPostes.transform,
                        new Vector3(posGlobo.x, soloPoste + 3.25f,
                            posGlobo.y), corLuzPoste, 0.17f);
                    PocoDeLuz(grupoPostes.transform,
                        new Vector3(posGlobo.x, soloPoste + 0.06f,
                            posGlobo.y), corLuzPoste, 2.1f);
                }
            }

            numero++;
            aoProgredir?.Invoke(
                0.7f + 0.3f * (numero - 1) / Mathf.Max(1, trechos.Count),
                "Ligando os postos avançados...");
            yield return null;
        }
        aoProgredir?.Invoke(1f, "Estradas prontas!");
    }

    // Assentamento da base/posto: desde 21/12 e o pad 3D gerado
    // pelo BaseController (fundacao octogonal com textura do bioma,
    // faixa da faccao e avental de terra dissolvendo no chao). O
    // disco marrom achatado que ficava aqui saiu — era o ponto feio
    // apontado na foto. Funcao mantida como etapa da geracao.
    private static void GerarMarcadoresCasinhas(Transform pai, List<Vector3> casinhas)
    {
    }

    private static void CaboPlataforma(Transform pai, Vector3 a, Vector3 b)
    {
        Vector3 meio = (a + b) * 0.5f;
        float comprimento = Vector3.Distance(a, b);
        GameObject cabo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cabo.name = "Cabo_Base";
        Destroy(cabo.GetComponent<Collider>());
        cabo.transform.SetParent(pai, false);
        cabo.transform.localPosition = meio;
        cabo.transform.localRotation = Quaternion.FromToRotation(
            Vector3.up, (b - a).normalized);
        cabo.transform.localScale = new Vector3(0.34f, comprimento * 0.5f, 0.34f);
        MeshRenderer mr = cabo.GetComponent<MeshRenderer>();
        if (mr != null)
            mr.sharedMaterial = MaterialEstrutura(new Color(0.08f, 0.08f, 0.10f));
    }

    // ------------------------------------------------------------------ decorações
    // Tipos de decoração plugáveis: se existir o FBX em
    // Assets/Resources/Modelos3D/Decoracao_<Nome>.fbx, ele entra no lugar
    // da primitiva composta, com alinhamento automático (pés no chão).
    private enum TipoDecoracao
    {
        Arvore, Pinheiro, Arbusto, Pedra, Cacto, Osso, Cristal,
        Ruina, Cogumelo, Tronco, Lagoa, Craterinha, PocoLava, Flor,
        Container
    }

    // Assets novos da Asset Store (Drive, 24/12), escolhidos no
    // estilo pintado/texturizado das arvores novas: cada bioma tem
    // a sua pedra e os seus elementos. Sem o zip extraido, cai no
    // modelo antigo de sempre (nada quebra).
    private static string NovoOuAntigo(string novo, string antigo)
    {
        return ModeloOrbit.ExisteModelo("Modelos3D/" + novo)
            ? "Modelos3D/" + novo
            : "Modelos3D/" + antigo;
    }

    private static string ArquivoDecoracao(
        TipoDecoracao tipo, int indiceMapa, int numero)
    {
        switch (tipo)
        {
            // Modelos novos do Drive (24/12) tem prioridade; o nome
            // antigo so entra se o novo nao existir no projeto.
            // ExisteModelo usa cache, entao checar por decoracao e barato.
            case TipoDecoracao.Arvore:
                // Mapa 1 (Planicie): fantasia nova primeiro, depois a
                // arvore nova, depois os antigos (fantasia e Tripo).
                if (indiceMapa == 0 && ModeloOrbit.ExisteModelo(
                        "Modelos3D/Decoracao_ArvoreFantasiaNova"))
                    return "Modelos3D/Decoracao_ArvoreFantasiaNova";
                if (ModeloOrbit.ExisteModelo(
                        "Modelos3D/Decoracao_ArvoreNova"))
                    return "Modelos3D/Decoracao_ArvoreNova";
                if (indiceMapa == 0 && ModeloOrbit.ExisteModelo(
                        "Modelos3D/Decoracao_ArvoreFantasia"))
                    return "Modelos3D/Decoracao_ArvoreFantasia";
                return "Modelos3D/Decoracao_Arvore";
            case TipoDecoracao.Pinheiro:
                return NovoOuAntigo(
                    "Decoracao_PinheiroNovo", "Decoracao_Pinheiro");
            case TipoDecoracao.Arbusto:
                // Deserto: arbusto seco do pacote do deserto, nao a
                // arvorezinha verde. Com o novo no projeto, o
                // arbusto antigo nunca nasce nos outros mapas.
                if (indiceMapa == 1)
                    return NovoOuAntigo(
                        "Decoracao_ArbustoSecoNovo",
                        "Decoracao_Arbusto");
                return NovoOuAntigo(
                    "Decoracao_ArbustoNovo", "Decoracao_Arbusto");
            case TipoDecoracao.Pedra:
                // Uma pedra por bioma, no estilo de cada pacote.
                switch (indiceMapa)
                {
                    case 1: return NovoOuAntigo(
                        "Decoracao_PedraDeserto", "Decoracao_Pedra");
                    case 2:
                        // Natural Rock free (foto 25/12: pedra da Lua
                        // quadrada demais): 3 variantes organicas
                        // alternando; sem o zip, a antiga.
                        string pedraLuaNova =
                            "Decoracao_PedraLuaNova" +
                            (Mathf.Abs(numero) % 3 + 1);
                        // Sem a pedra nova no projeto, NADA de
                        // voltar para a antiga quadrada (foto
                        // 25/12 item 4: continua quadrada no
                        // Mapa 3): devolve null e nasce a rocha
                        // primitiva organica (esferas achatadas).
                        return ModeloOrbit.ExisteModelo(
                                "Modelos3D/" + pedraLuaNova)
                            ? "Modelos3D/" + pedraLuaNova
                            : null;
                    case 3: return NovoOuAntigo(
                        "Decoracao_PedraPantano", "Decoracao_Pedra");
                    case 4: return NovoOuAntigo(
                        "Decoracao_PedraCratera", "Decoracao_Pedra");
                    default: return NovoOuAntigo(
                        "Decoracao_PedraPlanicie", "Decoracao_Pedra");
                }
            case TipoDecoracao.Cacto:
                // Verde e seco alternando pelo numero da decoracao.
                return NovoOuAntigo(
                    numero % 2 == 0
                        ? "Decoracao_CactoNovo"
                        : "Decoracao_CactoSecoNovo",
                    "Decoracao_Cacto");
            case TipoDecoracao.Osso:
                return NovoOuAntigo(
                    numero % 2 == 0
                        ? "Decoracao_OssoNovo"
                        : "Decoracao_CranioNovo",
                    "Decoracao_Osso");
            case TipoDecoracao.Cristal:
                // Azul na Lua, vermelho/laranja na Cratera.
                return NovoOuAntigo(
                    indiceMapa == 4
                        ? "Decoracao_CristalCratera"
                        : "Decoracao_CristalLua",
                    "Decoracao_Cristal");
            case TipoDecoracao.Container:
                // Industrial raro (Shipping free, 25/12); sem zip,
                // cai na pedra do bioma e nada quebra.
                return NovoOuAntigo(
                    numero % 3 == 0
                        ? "Decoracao_PalletNovo"
                        : "Decoracao_ContainerNovo",
                    "Decoracao_Pedra");
            case TipoDecoracao.Ruina:
                // Mossgate (URP, leve) na Planicie/Pantano.
                if (indiceMapa == 0 || indiceMapa == 3)
                    return NovoOuAntigo(
                        numero % 3 == 0
                            ? "Decoracao_RuinaMossgate"
                            : numero % 3 == 1
                                ? "Decoracao_ColunaMossgate"
                                : "Decoracao_EntulhoMossgate",
                        "Decoracao_Ruina");
                if (indiceMapa == 4)
                    return NovoOuAntigo(
                        "Decoracao_RuinaCratera", "Decoracao_Ruina");
                // Arco quebrado e parede de canto alternando.
                return NovoOuAntigo(
                    numero % 3 == 0
                        ? "Decoracao_RuinaParedeNova"
                        : "Decoracao_RuinaNova",
                    "Decoracao_Ruina");
            case TipoDecoracao.Cogumelo:
                return NovoOuAntigo(
                    numero % 2 == 0
                        ? "Decoracao_CogumeloAzulNovo"
                        : "Decoracao_CogumeloVermelhoNovo",
                    "Decoracao_Cogumelo");
            case TipoDecoracao.Tronco:
                return NovoOuAntigo(
                    "Decoracao_TroncoNovo", "Decoracao_Tronco");
            case TipoDecoracao.PocoLava:
                // Inferno World Free: poco de lava / braseiro 3D
                // detalhado no lugar do disco amarelo (Mapa 5).
                if (ModeloOrbit.ExisteModelo("Modelos3D/Decoracao_PocoLavaInferno"))
                    return "Modelos3D/Decoracao_PocoLavaInferno";
                if (ModeloOrbit.ExisteModelo("Modelos3D/Decoracao_BraseiroLava"))
                    return "Modelos3D/Decoracao_BraseiroLava";
                return null;
            case TipoDecoracao.Craterinha:
                return ModeloOrbit.ExisteModelo("Modelos3D/Decoracao_CrateraLua")
                    ? "Modelos3D/Decoracao_CrateraLua" : null;
            default: return null; // lagoa/flor: malha texturizada
        }
    }

    private static float AlturaAlvoDecoracao(TipoDecoracao tipo)
    {
        switch (tipo)
        {
            case TipoDecoracao.Arvore: return 5.2f;
            case TipoDecoracao.Pinheiro: return 6.2f;
            case TipoDecoracao.Arbusto: return 1.45f;
            case TipoDecoracao.Pedra: return 1.8f;
            case TipoDecoracao.Cacto: return 2.9f;
            case TipoDecoracao.Osso: return 2.4f;
            case TipoDecoracao.Cristal: return 2.6f;
            case TipoDecoracao.Ruina: return 2.4f;
            case TipoDecoracao.Cogumelo: return 1.7f;
            case TipoDecoracao.Tronco: return 3.2f; // arvore morta em pe (Tripo)
            case TipoDecoracao.Container: return 2.6f;
            case TipoDecoracao.PocoLava: return 1.25f;
            case TipoDecoracao.Craterinha: return 0.9f;
            default: return 2f;
        }
    }

    // Raio sólido de cada decoração para unidade terrestre (antes
    // atravessavam o modelo). Árvore/pinheiro bloqueiam pelo tronco
    // (a copa é alta, a unidade passa embaixo da borda dela); pedra,
    // osso, cristal, ruína e tronco caído bloqueiam pelo corpo.
    // Arbusto, cogumelo, flor, lagoa, craterinha e poço de lava são
    // baixos/rasos: continuam atravessáveis de propósito (raio 0).
    private static float RaioObstaculoDecoracao(TipoDecoracao tipo)
    {
        switch (tipo)
        {
            // Raios pelo visual (26/12 21:13: passar por
            // tudo nao -- arbusto/cogumelo/flor tambem
            // solidos agora; lagoa/craterinha/poco sao
            // rasos no chao e continuam atravessaveis).
            case TipoDecoracao.Arvore: return 0.75f;
            case TipoDecoracao.Pinheiro: return 0.70f;
            case TipoDecoracao.Arbusto: return 0.55f;
            case TipoDecoracao.Cogumelo: return 0.50f;
            case TipoDecoracao.Flor: return 0.30f;
            case TipoDecoracao.Pedra: return 1.55f;
            case TipoDecoracao.Cacto: return 0.60f;
            case TipoDecoracao.Osso: return 1.60f;
            case TipoDecoracao.Cristal: return 1.25f;
            case TipoDecoracao.Ruina: return 2.40f;
            case TipoDecoracao.Tronco: return 1.40f;
            case TipoDecoracao.Container: return 1.90f;
            default: return 0f;
        }
    }

    // Decorações em lotes para a tela de carregamento: a sequência de
    // sorteios do rng é exatamente a de sempre (o yield não sorteia
    // nada), então o mapa final é o mesmo — só nasce ao longo de
    // vários quadros. Progresso = colocadas / quantidade.
    private static IEnumerator GerarDecoracoesRotina(
        Transform pai, int indiceMapa, Vector2 tamanhoMapa, int semente,
        int quantidade, float larguraEstrada, GameObject[] modelosExclusivos,
        Vector2 escalaMinMax, List<Vector3> casinhas, List<Vector2[]> trechos,
        System.Action<float, string> aoProgredir)
    {
        float inicioTrecho = Time.realtimeSinceStartup;
        System.Random rng = new System.Random(semente * 31 + indiceMapa * 101);
        float limX = tamanhoMapa.x * 0.5f - 4f;
        float limZ = tamanhoMapa.y * 0.5f - 4f;
        bool temModelos = modelosExclusivos != null && modelosExclusivos.Length > 0;

        int colocados = 0;
        int tentativas = 0;
        while (colocados < quantidade && tentativas < quantidade * 30)
        {
            // Respiro por orçamento de tempo, no topo do laço para os
            // continue de posição inválida não pularem a checagem.
            if ((tentativas & 7) == 0 && tentativas > 0 &&
                TrechoEstourou(inicioTrecho))
            {
                aoProgredir?.Invoke(
                    quantidade > 0 ? (float)colocados / quantidade : 1f,
                    "Espalhando as decorações...");
                yield return null;
                inicioTrecho = Time.realtimeSinceStartup;
            }

            tentativas++;
            float x = (float)(rng.NextDouble() * 2.0 - 1.0) * limX;
            float z = (float)(rng.NextDouble() * 2.0 - 1.0) * limZ;
            Vector2 ponto = new Vector2(x, z);

            bool pertoCasinha = false;
            foreach (Vector3 casinha in casinhas)
            {
                if (Vector2.Distance(ponto, new Vector2(casinha.x, casinha.z)) < 13f)
                {
                    pertoCasinha = true;
                    break;
                }
            }
            if (pertoCasinha) continue;

            if (trechos.Count > 0 &&
                DistanciaAteEstrada(ponto, trechos, out _, null) < larguraEstrada * 0.5f + 2.6f)
                continue;
            if (indiceMapa == 1 && Mathf.Abs(x) < 22.5f) continue; // cânion+ponte livres
            if (indiceMapa == 4 && Mathf.Abs(Vector2.Distance(ponto, Vector2.zero) - 37f) < 5f) continue; // barranco

            float y = AlturaSolo(new Vector3(x, 0f, z));
            Vector3 posicao = new Vector3(x, y, z);
            float rotacaoY = (float)rng.NextDouble() * 360f;

            if (temModelos)
            {
                // Modelos exclusivos do Inspector: mantém o tamanho em que
                // foram exportados (× escalaMinMaxObjetos), mas com os pés
                // alinhados no chão pelo sistema único de modelos.
                GameObject modelo = modelosExclusivos[rng.Next(modelosExclusivos.Length)];
                if (modelo == null) continue;
                float escala = Mathf.Lerp(escalaMinMax.x, escalaMinMax.y, (float)rng.NextDouble());
                GameObject grupo = GrupoDecoracao(pai, "ModeloMapa_" + (colocados + 1),
                    posicao, rotacaoY, escala);
                ModeloOrbit.PlugarPrefab(grupo.transform, modelo,
                    new ModeloOrbit.Opcoes
                    {
                        nomeSuporte = "ModeloMapa_Plugado",
                        manterTamanhoOriginal = true,
                        ancoragem = ModeloOrbit.Ancoragem.Base
                    });
                // Modelo exclusivo também é sólido para unidade
                // terrestre (raio genérico, tamanho dele é do Edlu).
                ObstaculosOrbit.RegistrarDecoracao(posicao, 1.2f * escala);
            }
            else
            {
                CriarDecoracaoBioma(pai, indiceMapa, colocados + 1, posicao, rotacaoY, rng);
            }
            colocados++;
        }
        aoProgredir?.Invoke(1f, "Decorações prontas!");
    }

    private static void CriarDecoracaoBioma(Transform pai, int indiceMapa, int numero, Vector3 posicao, float rotacaoY, System.Random rng)
    {
        float sorteio = (float)rng.NextDouble();
        float escala = 0.8f + (float)rng.NextDouble() * 0.9f;
        TipoDecoracao tipo;

        switch (indiceMapa)
        {
            case 1: // Deserto: cactos, ossos, pedras e arbustos secos
                if (sorteio < 0.36f) tipo = TipoDecoracao.Cacto;
                else if (sorteio < 0.50f) tipo = TipoDecoracao.Osso;
                else if (sorteio < 0.66f) tipo = TipoDecoracao.Arbusto;
                else if (sorteio < 0.94f) tipo = TipoDecoracao.Pedra;
                else tipo = TipoDecoracao.Pedra;
                break;
            case 2: // Lua: cristais, pedras, craterinhas e ruína
                if (sorteio < 0.30f) tipo = TipoDecoracao.Cristal;
                else if (sorteio < 0.48f) tipo = TipoDecoracao.Craterinha;
                else if (sorteio < 0.54f) tipo = TipoDecoracao.Ruina;
                else if (sorteio < 0.92f) tipo = TipoDecoracao.Pedra;
                else tipo = TipoDecoracao.Pedra;
                break;
            case 3: // Pântano: árvores tortas, cogumelos, troncos e lagoas
                if (sorteio < 0.34f) tipo = TipoDecoracao.Arvore;
                else if (sorteio < 0.52f) tipo = TipoDecoracao.Cogumelo;
                else if (sorteio < 0.66f) tipo = TipoDecoracao.Tronco;
                else if (sorteio < 0.82f) tipo = TipoDecoracao.Lagoa;
                else if (sorteio < 0.94f) tipo = TipoDecoracao.Pedra;
                else tipo = TipoDecoracao.Ruina;
                break;
            case 4: // Cratera: cristais de lava, ruínas, poços de lava e rochas
                if (sorteio < 0.29f) tipo = TipoDecoracao.Cristal;
                else if (sorteio < 0.40f) tipo = TipoDecoracao.Ruina;
                else if (sorteio < 0.62f) tipo = TipoDecoracao.PocoLava;
                else if (sorteio < 0.68f) tipo = TipoDecoracao.Tronco;
                else if (sorteio < 0.93f) tipo = TipoDecoracao.Pedra;
                else tipo = TipoDecoracao.Pedra;
                break;
            default: // Planície: árvores, pinheiros, arbustos e lagoas
                if (sorteio < 0.35f) tipo = TipoDecoracao.Arvore;
                else if (sorteio < 0.51f) tipo = TipoDecoracao.Pinheiro;
                else if (sorteio < 0.67f) tipo = TipoDecoracao.Arbusto;
                else if (sorteio < 0.79f) tipo = TipoDecoracao.Arbusto;
                else if (sorteio < 0.87f) tipo = TipoDecoracao.Arbusto; // v28: sem lagoa/agua no Mapa 1
                else if (sorteio < 0.93f) tipo = TipoDecoracao.Pedra;
                else if (sorteio < 0.95f) tipo = TipoDecoracao.Ruina;
                else tipo = TipoDecoracao.Pedra;
                break;
        }

        // Sombra de contato: disco escuro dissolvendo sob a
        // decoracao, assenta o modelo no chao mesmo onde a sombra
        // do sol nao alcanca/qualidade Baixa (foto 21/12: arvore e
        // pedra pareciam coladas sobre a grama chapada).
        if (tipo != TipoDecoracao.Lagoa &&
            tipo != TipoDecoracao.Craterinha &&
            tipo != TipoDecoracao.PocoLava &&
            tipo != TipoDecoracao.Flor)
            CriarSombraContato(pai, posicao,
                AlturaAlvoDecoracao(tipo) * escala * 0.52f);

        // Sólida para unidade terrestre (vale para FBX e primitiva:
        // o raio é do tipo, na mesma escala sorteada do modelo).
        ObstaculosOrbit.RegistrarDecoracao(
            posicao, RaioObstaculoDecoracao(tipo) * escala);

        // FBX plugável do Edlu tem prioridade sobre a primitiva composta.
        // A preferencia pelos modelos novos (e, no Mapa 1, pela
        // ArvoreFantasiaNova) fica dentro de ArquivoDecoracao.
        string arquivo = ArquivoDecoracao(tipo, indiceMapa, numero);
        if (arquivo != null)
        {
            // Cranio do deserto na altura do osso (2,4 m) vira
            // cabeca gigante; 1,3 m ja le como cranio de bicho grande.
            float altura = AlturaAlvoDecoracao(tipo);
            if (arquivo.Contains("Cranio")) altura = 1.3f;
            // Pedra (foto 24/12, quadrada em todo mapa): dimensionar
            // pela altura (1,8 m x escala) fazia bloco alto e
            // quadrado, porque as pedras do kit sao largas/baixas
            // (Supercyan ~1:1, Deserto/Lua/Cratera 1,4-2x mais
            // largas que altas). Pela MAIOR dimensao (2,3 m x
            // escala) ela le como rocha assentada, com a base
            // levemente enterrada.
            bool pedra = tipo == TipoDecoracao.Pedra;
            // Lua: pedra menor e mais enterrada, ruina mais
            // baixa -- os blocos gigantes da foto 25/12 eram
            // pedra/ruina na escala cheia dos outros biomas.
            if (indiceMapa == 2 && pedra) escala *= 0.72f;
            if (indiceMapa == 2 && tipo == TipoDecoracao.Ruina)
                altura = 2.3f;
            // Variacao de tom/tamanho por numero (26/12):
            // nenhuma arvore/pedra igual a vizinha.
            float variacao = 0.88f
                + (Mathf.Abs(numero * 37) % 10) / 10f * 0.34f;
            bool tingir = tipo == TipoDecoracao.Arvore
                || tipo == TipoDecoracao.Pinheiro
                || tipo == TipoDecoracao.Pedra;
            Color tomVar = pedra
                ? Color.Lerp(new Color(0.62f, 0.60f, 0.56f),
                    new Color(1.00f, 0.94f, 0.84f),
                    (Mathf.Abs(numero * 53) % 10) / 10f)
                : Color.Lerp(new Color(0.66f, 0.92f, 0.60f),
                    new Color(1.10f, 1.04f, 0.76f),
                    (Mathf.Abs(numero * 53) % 10) / 10f);
            GameObject modelo = ModeloOrbit.PlugarEmPosicao(pai, arquivo, posicao, rotacaoY,
                new ModeloOrbit.Opcoes
                {
                    nomeSuporte = tipo.ToString() + "_" + numero,
                    tamanhoAlvo = (pedra ? 2.6f : altura) * escala * variacao,
                    usarAltura = !pedra,
                    ancoragem = ModeloOrbit.Ancoragem.Base,
                    deslocamentoY = pedra ? (indiceMapa == 2 ? -0.50f : -0.30f) * escala
                        : tipo == TipoDecoracao.Cristal ? -0.42f * escala : 0f,
                    giroYGraus = ModeloOrbit.AjusteGiro.Decoracao,
                    aplicarTint = tingir,
                    corTint = tomVar,
                    forcaTint = 0.26f // v33: variacao de tom mais visivel
                });
            if (modelo != null)
            {
                // v33: silhueta unica -- escala nao uniforme leve
                // (pedra mais larga/achatada, arvore mais esguia/
                // copuda) e inclinacao pequena na pedra. Sem
                // deformar a ponto de ler como erro.
                if (tingir)
                {
                    float f = (Mathf.Abs(numero * 71) % 10) / 10f;
                    Vector3 esc = modelo.transform.localScale;
                    modelo.transform.localScale = pedra
                        ? new Vector3(esc.x * (0.92f + f * 0.28f),
                            esc.y * (1.06f - f * 0.22f),
                            esc.z * (0.94f + (1f - f) * 0.20f))
                        : new Vector3(esc.x * (0.90f + f * 0.24f),
                            esc.y * (0.94f + (1f - f) * 0.16f),
                            esc.z * (0.90f + (1f - f) * 0.24f));
                    if (pedra)
                        modelo.transform.rotation *=
                            Quaternion.Euler((f - 0.5f) * 7f, 0f,
                                (0.5f - f) * 6f);
                }
                // Companheiro na base (Media/Alta, 1 em 3):
                // arbusto/pedrinha encostado assenta a arvore/
                // pedra no chao, sem obstaculo novo.
                OpcoesOrbit.GarantirCarregado();
                if (tingir && numero % 3 == 0
                    && OpcoesOrbit.qualidadeGrafica >= 1)
                {
                    float ang = numero * 2.39f;
                    Vector3 posComp = posicao + new Vector3(
                        Mathf.Cos(ang) * 1.45f, 0f,
                        Mathf.Sin(ang) * 1.45f);
                    posComp.y = AlturaSolo(posComp);
                    TipoDecoracao tipoComp = pedra
                        ? TipoDecoracao.Pedra
                        : TipoDecoracao.Arbusto;
                    string arqComp = ArquivoDecoracao(
                        tipoComp, indiceMapa, numero + 7);
                    if (arqComp != null)
                        ModeloOrbit.PlugarEmPosicao(pai, arqComp,
                            posComp, numero * 47f,
                            new ModeloOrbit.Opcoes
                            {
                                nomeSuporte = "Companheiro_" + numero,
                                tamanhoAlvo = pedra ? 0.95f : 0.85f,
                                usarAltura = !pedra,
                                ancoragem = ModeloOrbit.Ancoragem.Base,
                                deslocamentoY = pedra ? -0.12f : 0f,
                                giroYGraus = ModeloOrbit.AjusteGiro.Decoracao
                            });
                }
                return;
            }
        }

        // Sem modelo geometrico primitivo (25/12 21:25: trocar
        // tudo por 3D detalhado). Lagoa/lava/craterinha sao
        // malha irregular texturizada; o resto, sem FBX proprio,
        // usa a pedra/arvore detalhada do bioma ou nao nasce.
        if (tipo == TipoDecoracao.Lagoa || tipo == TipoDecoracao.PocoLava ||
            tipo == TipoDecoracao.Craterinha)
        {
            CriarDecoracaoPrimitiva(pai, indiceMapa, tipo, numero, posicao, rotacaoY, escala, rng);
            return;
        }
        TipoDecoracao substituto = (tipo == TipoDecoracao.Arvore ||
            tipo == TipoDecoracao.Pinheiro || tipo == TipoDecoracao.Arbusto ||
            tipo == TipoDecoracao.Cogumelo || tipo == TipoDecoracao.Flor)
            ? TipoDecoracao.Arvore : TipoDecoracao.Pedra;
        string arquivoSub = ArquivoDecoracao(substituto, indiceMapa, numero);
        if (arquivoSub != null)
            ModeloOrbit.PlugarEmPosicao(pai, arquivoSub, posicao, rotacaoY,
                new ModeloOrbit.Opcoes
                {
                    nomeSuporte = tipo.ToString() + "_" + numero,
                    tamanhoAlvo = AlturaAlvoDecoracao(substituto) * escala,
                    usarAltura = substituto != TipoDecoracao.Pedra,
                    ancoragem = ModeloOrbit.Ancoragem.Base,
                    deslocamentoY = substituto == TipoDecoracao.Pedra ? -0.38f * escala : 0f,
                    giroYGraus = ModeloOrbit.AjusteGiro.Decoracao
                });
    }

    private static Material materialSombraContato;

    private static void CriarSombraContato(Transform pai,
        Vector3 posicao, float raio)
    {
        if (materialSombraContato == null)
        {
            const int tamanho = 128;
            Texture2D textura = new Texture2D(tamanho, tamanho,
                TextureFormat.RGBA32, true)
            { name = "Sombra_Contato", wrapMode = TextureWrapMode.Clamp };
            Color[] pixels = new Color[tamanho * tamanho];
            for (int y = 0; y < tamanho; y++)
            for (int x = 0; x < tamanho; x++)
            {
                float dx = x / (float)tamanho - 0.5f;
                float dy = y / (float)tamanho - 0.5f;
                float raioPx = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                float alfa = (1f - Mathf.SmoothStep(0.25f, 1f, raioPx))
                           * 0.40f;
                pixels[y * tamanho + x] =
                    new Color(0.05f, 0.07f, 0.04f, alfa);
            }
            textura.SetPixels(pixels);
            textura.Apply(true);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            bool urp = shader != null;
            if (!urp) shader = Shader.Find("Standard");
            materialSombraContato = new Material(shader)
                { name = "Material_SombraContato" };
            materialSombraContato.mainTexture = textura;
            if (materialSombraContato.HasProperty("_BaseMap"))
                materialSombraContato.SetTexture("_BaseMap", textura);
            // Sem a keyword _SURFACE_TYPE_TRANSPARENT o URP desenha
            // o disco OPACO: era o retangulo preto da foto 21/12.
            TornarTransparente(materialSombraContato, 2930);
            if (materialSombraContato.HasProperty("_BaseColor"))
                materialSombraContato.SetColor("_BaseColor", Color.white);
        }
        GameObject disco = GameObject.CreatePrimitive(PrimitiveType.Plane);
        disco.name = "Sombra_Contato";
        Destroy(disco.GetComponent<Collider>());
        disco.transform.SetParent(pai, false);
        disco.transform.position = posicao + Vector3.up * 0.04f;
        float diametro = Mathf.Max(raio * 2f, 0.6f);
        disco.transform.localScale =
            new Vector3(diametro / 10f, 1f, diametro / 10f);
        MeshRenderer mr = disco.GetComponent<MeshRenderer>();
        mr.sharedMaterial = materialSombraContato;
        mr.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    private static void CriarDecoracaoPrimitiva(
        Transform pai, int indiceMapa, TipoDecoracao tipo, int numero,
        Vector3 posicao, float rotacaoY, float escala, System.Random rng)
    {
        switch (tipo)
        {
            case TipoDecoracao.Arvore:
                if (indiceMapa == 3)
                    CriarArvore(pai, numero, posicao, rotacaoY, escala,
                        new Color(0.16f, 0.30f, 0.18f), true, rng);
                else
                    CriarArvore(pai, numero, posicao, rotacaoY, escala,
                        new Color(0.20f, 0.48f, 0.22f), false, rng);
                break;
            case TipoDecoracao.Pinheiro:
                CriarPinheiro(pai, numero, posicao, rotacaoY, escala);
                break;
            case TipoDecoracao.Arbusto:
                CriarArbusto(pai, numero, posicao, escala, indiceMapa == 1, rng);
                break;
            case TipoDecoracao.Cacto:
                CriarCacto(pai, numero, posicao, rotacaoY, escala, rng);
                break;
            case TipoDecoracao.Osso:
                CriarOsso(pai, numero, posicao, rotacaoY, escala);
                break;
            case TipoDecoracao.Cristal:
                CriarCristal(pai, numero, posicao, rotacaoY, escala,
                    indiceMapa == 4 ? new Color(1f, 0.45f, 0.12f) : new Color(0.55f, 0.85f, 1f));
                break;
            case TipoDecoracao.Ruina:
                CriarRuina(pai, numero, posicao, rotacaoY, escala, indiceMapa, rng);
                break;
            case TipoDecoracao.Cogumelo:
                CriarCogumelo(pai, numero, posicao, rotacaoY, escala, rng);
                break;
            case TipoDecoracao.Tronco:
                CriarTroncoCaido(pai, numero, posicao, rotacaoY, escala, indiceMapa == 4);
                break;
            case TipoDecoracao.Lagoa:
                CriarLagoa(pai, numero, posicao, escala, indiceMapa == 3);
                break;
            case TipoDecoracao.Craterinha:
                CriarCraterinha(pai, numero, posicao, escala, rng);
                break;
            case TipoDecoracao.PocoLava:
                CriarPocoLava(pai, numero, posicao, escala);
                break;
            case TipoDecoracao.Flor:
                CriarFlores(pai, numero, posicao, escala, rng);
                break;
            default: // Pedra, cor conforme o bioma
                Color corPedra = indiceMapa == 1 ? new Color(0.62f, 0.48f, 0.34f)
                               : indiceMapa == 2 ? new Color(0.52f, 0.55f, 0.62f)
                               : indiceMapa == 3 ? new Color(0.35f, 0.42f, 0.32f)
                               : indiceMapa == 4 ? new Color(0.30f, 0.22f, 0.20f)
                               : new Color(0.55f, 0.55f, 0.52f);
                CriarPedra(pai, numero, posicao, rotacaoY,
                    escala * (indiceMapa == 4 ? 1.25f : 1f), corPedra, rng);
                break;
        }
    }

    private static GameObject GrupoDecoracao(Transform pai, string nome, Vector3 posicao, float rotacaoY, float escala)
    {
        GameObject grupo = CriarGrupo(pai, nome);
        grupo.transform.position = posicao;
        grupo.transform.rotation = Quaternion.Euler(0f, rotacaoY, 0f);
        grupo.transform.localScale = Vector3.one * escala;
        return grupo;
    }

    private static void CriarArvore(Transform pai, int numero, Vector3 pos, float rotY, float escala, Color corCopa, bool pantano, System.Random rng)
    {
        GameObject arvore = GrupoDecoracao(pai, "Arvore_" + numero, pos, rotY, escala);
        if (pantano)
            arvore.transform.rotation = Quaternion.Euler(6f, rotY, -5f);
        Transform t = arvore.transform;
        Color tronco = new Color(0.36f, 0.24f, 0.14f);

        ModeloOrbit.Parte(t, "Raizes", PrimitiveType.Cylinder,
            new Vector3(0f, 0.14f, 0f), new Vector3(0.85f, 0.16f, 0.85f), tronco * 0.85f);
        ModeloOrbit.Parte(t, "Tronco", PrimitiveType.Cylinder,
            new Vector3(0f, 1.05f, 0f), new Vector3(0.46f, 1.05f, 0.46f), tronco);
        ModeloOrbit.Parte(t, "Galho_Esq", PrimitiveType.Cylinder,
            new Vector3(-0.55f, 1.95f, 0.10f), new Vector3(0.20f, 0.62f, 0.20f),
            new Vector3(10f, 0f, 42f), tronco);
        ModeloOrbit.Parte(t, "Galho_Dir", PrimitiveType.Cylinder,
            new Vector3(0.55f, 2.10f, -0.08f), new Vector3(0.18f, 0.58f, 0.18f),
            new Vector3(-8f, 0f, -40f), tronco);

        // Copa em camadas com tons variados.
        ModeloOrbit.Parte(t, "Copa_Base", PrimitiveType.Sphere,
            new Vector3(0f, 2.75f, 0f), new Vector3(2.55f, 1.95f, 2.55f), corCopa);
        ModeloOrbit.Parte(t, "Copa_Esquerda", PrimitiveType.Sphere,
            new Vector3(-0.85f, 3.25f, 0.35f), new Vector3(1.65f, 1.40f, 1.65f), corCopa * 1.12f);
        ModeloOrbit.Parte(t, "Copa_Direita", PrimitiveType.Sphere,
            new Vector3(0.80f, 3.40f, -0.30f), new Vector3(1.55f, 1.35f, 1.55f), corCopa * 0.92f);
        ModeloOrbit.Parte(t, "Copa_Topo", PrimitiveType.Sphere,
            new Vector3(0.10f, 4.05f, 0.05f), new Vector3(1.45f, 1.25f, 1.45f), corCopa * 1.20f);

        if (pantano)
        {
            // Musgo pendurado nos galhos.
            Color musgo = new Color(0.30f, 0.48f, 0.28f);
            for (int i = 0; i < 4; i++)
            {
                float angulo = i * 1.7f + (float)rng.NextDouble();
                ModeloOrbit.Parte(t, "Musgo_Pendurado", PrimitiveType.Cylinder,
                    new Vector3(Mathf.Cos(angulo) * 1.05f, 2.05f, Mathf.Sin(angulo) * 1.05f),
                    new Vector3(0.14f, 0.55f, 0.14f), musgo, false, false);
            }
        }
        else
        {
            // Frutinhas coloridas na copa.
            Color[] coresFruta =
            {
                new Color(0.92f, 0.25f, 0.20f),
                new Color(1f, 0.62f, 0.18f),
                new Color(0.95f, 0.85f, 0.25f)
            };
            for (int i = 0; i < 6; i++)
            {
                float angulo = (float)rng.NextDouble() * 6.28f;
                float alturaFruta = 2.45f + (float)rng.NextDouble() * 1.5f;
                ModeloOrbit.Parte(t, "Frutinha", PrimitiveType.Sphere,
                    new Vector3(Mathf.Cos(angulo) * 1.18f, alturaFruta, Mathf.Sin(angulo) * 1.18f),
                    new Vector3(0.17f, 0.17f, 0.17f),
                    coresFruta[rng.Next(coresFruta.Length)], false, false);
            }
        }
    }

    private static void CriarPinheiro(Transform pai, int numero, Vector3 pos, float rotY, float escala)
    {
        GameObject pinheiro = GrupoDecoracao(pai, "Pinheiro_" + numero, pos, rotY, escala);
        Transform t = pinheiro.transform;
        Color verde = new Color(0.14f, 0.38f, 0.24f);

        ModeloOrbit.Parte(t, "Tronco", PrimitiveType.Cylinder,
            new Vector3(0f, 0.65f, 0f), new Vector3(0.36f, 0.65f, 0.36f),
            new Color(0.34f, 0.22f, 0.13f));
        ModeloOrbit.ParteCone(t, "Copa_Baixa",
            new Vector3(0f, 1.85f, 0f), new Vector3(2.7f, 1.9f, 2.7f), Vector3.zero, verde);
        ModeloOrbit.ParteCone(t, "Copa_Media",
            new Vector3(0f, 3.05f, 0f), new Vector3(2.05f, 1.7f, 2.05f), Vector3.zero, verde * 1.10f);
        ModeloOrbit.ParteCone(t, "Copa_Alta",
            new Vector3(0f, 4.15f, 0f), new Vector3(1.35f, 1.55f, 1.35f), Vector3.zero, verde * 1.20f);
        ModeloOrbit.Parte(t, "Ponta", PrimitiveType.Sphere,
            new Vector3(0f, 5.0f, 0f), new Vector3(0.22f, 0.30f, 0.22f), verde * 1.3f, false, false);
    }

    private static void CriarArbusto(Transform pai, int numero, Vector3 pos, float escala, bool seco, System.Random rng)
    {
        GameObject arbusto = GrupoDecoracao(pai, "Arbusto_" + numero, pos, (float)rng.NextDouble() * 360f, escala);
        Transform t = arbusto.transform;

        if (seco)
        {
            // Arbusto seco do deserto: só galhos finos marrons.
            Color galho = new Color(0.45f, 0.34f, 0.20f);
            for (int i = 0; i < 7; i++)
            {
                float angulo = i / 7f * 360f;
                ModeloOrbit.Parte(t, "Galho_Seco", PrimitiveType.Cylinder,
                    new Vector3(Mathf.Cos(angulo * Mathf.Deg2Rad) * 0.28f, 0.42f,
                                Mathf.Sin(angulo * Mathf.Deg2Rad) * 0.28f),
                    new Vector3(0.05f, 0.48f, 0.05f),
                    new Vector3(Mathf.Sin(angulo * Mathf.Deg2Rad) * 38f, 0f,
                                -Mathf.Cos(angulo * Mathf.Deg2Rad) * 38f),
                    galho, false, false);
            }
            return;
        }

        Color verde = new Color(0.26f, 0.52f, 0.26f);
        ModeloOrbit.Parte(t, "Massa_Central", PrimitiveType.Sphere,
            new Vector3(0f, 0.52f, 0f), new Vector3(1.55f, 1.0f, 1.55f), verde);
        ModeloOrbit.Parte(t, "Massa_Lateral", PrimitiveType.Sphere,
            new Vector3(0.55f, 0.42f, 0.30f), new Vector3(1.05f, 0.80f, 1.05f), verde * 1.14f);
        ModeloOrbit.Parte(t, "Massa_Lateral2", PrimitiveType.Sphere,
            new Vector3(-0.52f, 0.40f, -0.28f), new Vector3(0.95f, 0.72f, 0.95f), verde * 0.90f);
        Color[] coresFlor =
        {
            new Color(0.95f, 0.45f, 0.65f),
            new Color(1f, 0.85f, 0.30f),
            new Color(0.95f, 0.95f, 0.95f)
        };
        for (int i = 0; i < 5; i++)
        {
            float angulo = (float)rng.NextDouble() * 6.28f;
            ModeloOrbit.Parte(t, "Florzinha", PrimitiveType.Sphere,
                new Vector3(Mathf.Cos(angulo) * 0.72f, 0.78f + (float)rng.NextDouble() * 0.25f,
                            Mathf.Sin(angulo) * 0.72f),
                new Vector3(0.15f, 0.15f, 0.15f),
                coresFlor[rng.Next(coresFlor.Length)], false, false);
        }
    }

    private static void CriarPedra(Transform pai, int numero, Vector3 pos, float rotY, float escala, Color cor, System.Random rng)
    {
        GameObject pedra = GrupoDecoracao(pai, "Pedra_" + numero, pos, rotY, escala);
        Transform t = pedra.transform;

        // Reserva sem o kit do Drive (foto 24/12: cubo = pedra
        // quadrada feia). Aglomerado de esferas achatadas,
        // encaixadas e meio enterradas, le como rocha assentada.
        ModeloOrbit.Parte(t, "Bloco_Principal", PrimitiveType.Sphere,
            new Vector3(0f, 0.42f, 0f), new Vector3(1.85f, 1.05f, 1.50f),
            new Vector3(9f, 18f, -7f), cor);
        ModeloOrbit.Parte(t, "Bloco_Superior", PrimitiveType.Sphere,
            new Vector3(0.38f, 0.82f, -0.15f), new Vector3(1.15f, 0.72f, 1.00f),
            new Vector3(-12f, -24f, 10f), cor * 1.12f);
        ModeloOrbit.Parte(t, "Bloco_Lateral", PrimitiveType.Sphere,
            new Vector3(-0.88f, 0.26f, 0.45f), new Vector3(0.90f, 0.55f, 0.80f),
            new Vector3(16f, 40f, 6f), cor * 0.88f);
        for (int i = 0; i < 3; i++)
        {
            float angulo = (float)rng.NextDouble() * 6.28f;
            ModeloOrbit.Parte(t, "Pedrinha", PrimitiveType.Sphere,
                new Vector3(Mathf.Cos(angulo) * 1.15f, 0.14f, Mathf.Sin(angulo) * 1.15f),
                new Vector3(0.42f, 0.28f, 0.36f), cor * 0.95f, false, false);
        }
    }

    private static void CriarCacto(Transform pai, int numero, Vector3 pos, float rotY, float escala, System.Random rng)
    {
        GameObject cacto = GrupoDecoracao(pai, "Cacto_" + numero, pos, rotY, escala);
        Transform t = cacto.transform;
        Color verde = new Color(0.24f, 0.52f, 0.30f);
        Color verdeClaro = verde * 1.18f;

        ModeloOrbit.Parte(t, "Corpo", PrimitiveType.Capsule,
            new Vector3(0f, 1.25f, 0f), new Vector3(0.62f, 1.15f, 0.62f), verde);
        // Braço esquerdo em L (horizontal + vertical com topo redondo).
        ModeloOrbit.Parte(t, "Braco_Esq_H", PrimitiveType.Cylinder,
            new Vector3(-0.52f, 1.45f, 0f), new Vector3(0.34f, 0.34f, 0.34f),
            new Vector3(0f, 0f, 90f), verdeClaro);
        ModeloOrbit.Parte(t, "Braco_Esq", PrimitiveType.Capsule,
            new Vector3(-0.82f, 1.85f, 0f), new Vector3(0.36f, 0.55f, 0.36f), verdeClaro);
        // Braço direito, mais baixo.
        ModeloOrbit.Parte(t, "Braco_Dir_H", PrimitiveType.Cylinder,
            new Vector3(0.52f, 1.05f, 0f), new Vector3(0.32f, 0.32f, 0.32f),
            new Vector3(0f, 0f, 90f), verde);
        ModeloOrbit.Parte(t, "Braco_Dir", PrimitiveType.Capsule,
            new Vector3(0.80f, 1.38f, 0f), new Vector3(0.34f, 0.45f, 0.34f), verde);
        // Florzinha no topo e cacto filhote ao lado.
        ModeloOrbit.Parte(t, "Flor_Cacto", PrimitiveType.Sphere,
            new Vector3(0f, 2.52f, 0f), new Vector3(0.26f, 0.20f, 0.26f),
            new Color(0.95f, 0.45f, 0.60f), false, false);
        if (rng.NextDouble() < 0.6)
        {
            ModeloOrbit.Parte(t, "Cacto_Filhote", PrimitiveType.Capsule,
                new Vector3(0.85f, 0.48f, 0.55f), new Vector3(0.36f, 0.45f, 0.36f), verdeClaro);
        }
    }

    private static void CriarOsso(Transform pai, int numero, Vector3 pos, float rotY, float escala)
    {
        GameObject osso = GrupoDecoracao(pai, "Osso_" + numero, pos, rotY, escala);
        Transform t = osso.transform;
        Color corOsso = new Color(0.90f, 0.86f, 0.74f);

        // Espinha de uma criatura gigante meio enterrada na areia.
        ModeloOrbit.Parte(t, "Espinha", PrimitiveType.Cylinder,
            new Vector3(0f, 0.55f, 0f), new Vector3(0.30f, 1.65f, 0.30f),
            new Vector3(0f, 0f, 90f), corOsso);
        for (int i = 0; i < 5; i++)
        {
            float x = -1.25f + i * 0.62f;
            float alturaCostela = 1.55f - Mathf.Abs(i - 2) * 0.28f;
            ModeloOrbit.Parte(t, "Costela_Esq", PrimitiveType.Cylinder,
                new Vector3(x, alturaCostela * 0.5f, -0.55f),
                new Vector3(0.13f, alturaCostela * 0.55f, 0.13f),
                new Vector3(38f, 0f, 0f), corOsso);
            ModeloOrbit.Parte(t, "Costela_Dir", PrimitiveType.Cylinder,
                new Vector3(x, alturaCostela * 0.5f, 0.55f),
                new Vector3(0.13f, alturaCostela * 0.55f, 0.13f),
                new Vector3(-38f, 0f, 0f), corOsso * 0.96f);
        }
        // Crânio na ponta.
        ModeloOrbit.Parte(t, "Cranio", PrimitiveType.Sphere,
            new Vector3(1.95f, 0.45f, 0f), new Vector3(0.85f, 0.70f, 0.70f), corOsso);
        ModeloOrbit.Parte(t, "Focinho", PrimitiveType.Cube,
            new Vector3(2.55f, 0.32f, 0f), new Vector3(0.65f, 0.38f, 0.48f), corOsso * 0.94f);
        ModeloOrbit.Parte(t, "Olho_Cranio", PrimitiveType.Sphere,
            new Vector3(2.05f, 0.55f, 0.34f), new Vector3(0.20f, 0.20f, 0.10f),
            new Color(0.18f, 0.15f, 0.12f), false, false);
    }

    private static void CriarCristal(Transform pai, int numero, Vector3 pos, float rotY, float escala, Color cor)
    {
        GameObject cristal = GrupoDecoracao(pai, "Cristal_" + numero, pos, rotY, escala);
        Transform t = cristal.transform;

        ModeloOrbit.Parte(t, "Base_Rocha", PrimitiveType.Cube,
            new Vector3(0f, 0.22f, 0f), new Vector3(1.35f, 0.50f, 1.15f),
            new Vector3(6f, 22f, -5f), new Color(0.30f, 0.30f, 0.34f));
        // Pontas emissivas em leque.
        ModeloOrbit.ParteCone(t, "Ponta_Principal",
            new Vector3(0f, 1.35f, 0f), new Vector3(0.72f, 2.3f, 0.72f),
            new Vector3(7f, 0f, -9f), cor, true);
        ModeloOrbit.ParteCone(t, "Ponta_Menor",
            new Vector3(0.58f, 0.92f, 0.28f), new Vector3(0.50f, 1.55f, 0.50f),
            new Vector3(-16f, 20f, -24f), cor * 0.88f, true);
        ModeloOrbit.ParteCone(t, "Ponta_Pequena",
            new Vector3(-0.55f, 0.72f, -0.22f), new Vector3(0.40f, 1.15f, 0.40f),
            new Vector3(20f, -15f, 26f), cor * 1.08f, true);
        // Brilho no chão ao redor (disco transparente da cor do cristal).
        GameObject brilhoChao = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        brilhoChao.name = "Brilho_Chao_Cristal";
        Destroy(brilhoChao.GetComponent<Collider>());
        brilhoChao.transform.SetParent(t, false);
        brilhoChao.transform.localPosition = new Vector3(0f, 0.06f, 0f);
        brilhoChao.transform.localScale = new Vector3(2.6f, 0.05f, 2.6f);
        MeshRenderer mrBrilho = brilhoChao.GetComponent<MeshRenderer>();
        mrBrilho.sharedMaterial = ModeloOrbit.MaterialTransparente(
            new Color(cor.r, cor.g, cor.b, 0.20f));
        mrBrilho.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mrBrilho.receiveShadows = false;
    }

    private static void CriarRuina(Transform pai, int numero, Vector3 pos, float rotY, float escala, int indiceMapa, System.Random rng)
    {
        GameObject ruina = GrupoDecoracao(pai, "Ruina_" + numero, pos, rotY, escala);
        Transform t = ruina.transform;
        Color parede = indiceMapa == 2
            ? new Color(0.55f, 0.58f, 0.64f)
            : new Color(0.58f, 0.46f, 0.36f);
        Color paredeEscura = parede * 0.82f;

        // Parede quebrada em dois pedaços de alturas diferentes.
        ModeloOrbit.Parte(t, "Parede_Alta", PrimitiveType.Cube,
            new Vector3(-0.85f, 1.45f, 0f), new Vector3(1.55f, 2.9f, 0.42f), parede);
        ModeloOrbit.Parte(t, "Parede_Baixa", PrimitiveType.Cube,
            new Vector3(0.75f, 0.80f, 0.10f), new Vector3(1.65f, 1.6f, 0.42f),
            new Vector3(0f, 0f, -4f), paredeEscura);
        ModeloOrbit.Parte(t, "Topo_Quebrado", PrimitiveType.Cube,
            new Vector3(-0.55f, 3.02f, 0f), new Vector3(0.95f, 0.42f, 0.44f),
            new Vector3(0f, 0f, 13f), paredeEscura);
        // Janela vazia na parede alta (buraco escuro).
        ModeloOrbit.Parte(t, "Janela_Vazia", PrimitiveType.Cube,
            new Vector3(-0.85f, 1.95f, 0.23f), new Vector3(0.62f, 0.85f, 0.06f),
            new Color(0.10f, 0.09f, 0.09f), false, false);
        // Coluna quebrada em pé e outra caída.
        ModeloOrbit.Parte(t, "Coluna_Quebrada", PrimitiveType.Cylinder,
            new Vector3(1.75f, 0.85f, 0.85f), new Vector3(0.52f, 0.85f, 0.52f), parede);
        ModeloOrbit.Parte(t, "Capitel", PrimitiveType.Cube,
            new Vector3(1.75f, 1.82f, 0.85f), new Vector3(0.78f, 0.24f, 0.78f), paredeEscura);
        ModeloOrbit.Parte(t, "Coluna_Caida", PrimitiveType.Cylinder,
            new Vector3(0.55f, 0.28f, 1.55f), new Vector3(0.50f, 1.05f, 0.50f),
            new Vector3(0f, 32f, 90f), parede);
        // Entulho ao redor.
        for (int i = 0; i < 5; i++)
        {
            float angulo = (float)rng.NextDouble() * 6.28f;
            float dist = 1.2f + (float)rng.NextDouble() * 1.1f;
            ModeloOrbit.Parte(t, "Entulho", PrimitiveType.Cube,
                new Vector3(Mathf.Cos(angulo) * dist, 0.20f, Mathf.Sin(angulo) * dist),
                new Vector3(0.55f, 0.40f, 0.48f),
                new Vector3((float)rng.NextDouble() * 40f, (float)rng.NextDouble() * 90f, 0f),
                paredeEscura, false, false);
        }
    }

    private static void CriarCogumelo(Transform pai, int numero, Vector3 pos, float rotY, float escala, System.Random rng)
    {
        GameObject cogumelo = GrupoDecoracao(pai, "Cogumelo_" + numero, pos, rotY, escala);
        Transform t = cogumelo.transform;
        Color caule = new Color(0.88f, 0.82f, 0.68f);
        Color[] coresChapeu =
        {
            new Color(0.72f, 0.25f, 0.55f),
            new Color(0.85f, 0.30f, 0.25f),
            new Color(0.35f, 0.55f, 0.85f)
        };
        Color chapeu = coresChapeu[rng.Next(coresChapeu.Length)];

        ModeloOrbit.Parte(t, "Caule", PrimitiveType.Cylinder,
            new Vector3(0f, 0.55f, 0f), new Vector3(0.42f, 0.55f, 0.42f), caule);
        ModeloOrbit.Parte(t, "Chapeu", PrimitiveType.Sphere,
            new Vector3(0f, 1.18f, 0f), new Vector3(1.55f, 0.72f, 1.55f), chapeu);
        // Pintinhas brancas no chapéu.
        for (int i = 0; i < 5; i++)
        {
            float angulo = (float)rng.NextDouble() * 6.28f;
            float raio = 0.25f + (float)rng.NextDouble() * 0.45f;
            ModeloOrbit.Parte(t, "Pintinha", PrimitiveType.Sphere,
                new Vector3(Mathf.Cos(angulo) * raio, 1.48f - raio * 0.28f,
                            Mathf.Sin(angulo) * raio),
                new Vector3(0.17f, 0.10f, 0.17f),
                new Color(0.96f, 0.94f, 0.88f), false, false);
        }
        // Brilho suave embaixo do chapéu (cogumelo mágico do pântano).
        ModeloOrbit.Parte(t, "Brilho_Cogumelo", PrimitiveType.Sphere,
            new Vector3(0f, 1.02f, 0f), new Vector3(0.55f, 0.30f, 0.55f),
            new Color(0.55f, 0.95f, 0.85f), true, false);
        // Cogumelinhos ao lado.
        ModeloOrbit.Parte(t, "Caule_Pequeno", PrimitiveType.Cylinder,
            new Vector3(0.75f, 0.28f, 0.45f), new Vector3(0.24f, 0.28f, 0.24f), caule);
        ModeloOrbit.Parte(t, "Chapeu_Pequeno", PrimitiveType.Sphere,
            new Vector3(0.75f, 0.62f, 0.45f), new Vector3(0.85f, 0.42f, 0.85f), chapeu * 1.1f);
        ModeloOrbit.Parte(t, "Caule_Pequeno2", PrimitiveType.Cylinder,
            new Vector3(-0.68f, 0.20f, -0.38f), new Vector3(0.20f, 0.20f, 0.20f), caule);
        ModeloOrbit.Parte(t, "Chapeu_Pequeno2", PrimitiveType.Sphere,
            new Vector3(-0.68f, 0.46f, -0.38f), new Vector3(0.66f, 0.34f, 0.66f), chapeu * 0.92f);
    }

    private static void CriarTroncoCaido(Transform pai, int numero, Vector3 pos, float rotY, float escala, bool queimado)
    {
        GameObject troncoObj = GrupoDecoracao(pai,
            (queimado ? "ArvoreQueimada_" : "Tronco_") + numero, pos, rotY, escala);
        Transform t = troncoObj.transform;
        Color madeira = queimado ? new Color(0.16f, 0.13f, 0.12f) : new Color(0.40f, 0.28f, 0.17f);

        if (queimado)
        {
            // Árvore queimada da Cratera: tronco preto e galhos sem copa.
            ModeloOrbit.Parte(t, "Tronco_Queimado", PrimitiveType.Cylinder,
                new Vector3(0f, 1.15f, 0f), new Vector3(0.42f, 1.15f, 0.42f),
                new Vector3(4f, 0f, -6f), madeira);
            ModeloOrbit.Parte(t, "Galho_Queimado_Esq", PrimitiveType.Cylinder,
                new Vector3(-0.62f, 2.05f, 0.08f), new Vector3(0.15f, 0.72f, 0.15f),
                new Vector3(8f, 0f, 48f), madeira);
            ModeloOrbit.Parte(t, "Galho_Queimado_Dir", PrimitiveType.Cylinder,
                new Vector3(0.58f, 2.30f, -0.06f), new Vector3(0.13f, 0.66f, 0.13f),
                new Vector3(-6f, 0f, -44f), madeira);
            ModeloOrbit.Parte(t, "Brasa_Tronco", PrimitiveType.Sphere,
                new Vector3(0.16f, 0.55f, 0.20f), new Vector3(0.22f, 0.30f, 0.12f),
                new Color(1f, 0.45f, 0.12f), true, false);
            return;
        }

        ModeloOrbit.Parte(t, "Tronco_Caido", PrimitiveType.Cylinder,
            new Vector3(0f, 0.38f, 0f), new Vector3(0.72f, 1.55f, 0.72f),
            new Vector3(0f, 0f, 90f), madeira);
        ModeloOrbit.Parte(t, "Corte_Tronco", PrimitiveType.Cylinder,
            new Vector3(1.58f, 0.38f, 0f), new Vector3(0.66f, 0.06f, 0.66f),
            new Vector3(0f, 0f, 90f), new Color(0.78f, 0.62f, 0.42f));
        ModeloOrbit.Parte(t, "Galho_Tronco", PrimitiveType.Cylinder,
            new Vector3(-0.55f, 0.82f, 0.28f), new Vector3(0.16f, 0.55f, 0.16f),
            new Vector3(28f, 0f, 24f), madeira);
        // Musgo e cogumelinhos crescendo no tronco.
        ModeloOrbit.Parte(t, "Musgo_Tronco", PrimitiveType.Sphere,
            new Vector3(0.35f, 0.72f, -0.12f), new Vector3(1.15f, 0.28f, 0.62f),
            new Color(0.32f, 0.50f, 0.30f), false, false);
        ModeloOrbit.Parte(t, "Cogumelo_Tronco", PrimitiveType.Sphere,
            new Vector3(-0.95f, 0.78f, 0.30f), new Vector3(0.42f, 0.24f, 0.42f),
            new Color(0.85f, 0.55f, 0.30f), false, false);
    }

    // Lagoa realista (21/12): margem e agua sao discos com textura
    // radial gerada por codigo — borda irregular dissolvendo no chao,
    // agua funda escura no centro e clara na beirada, espuma fina no
    // encontro com a margem. Antes eram cilindros chapados (disco
    // azul com aro bege recortado na grama, foto 21/12).
    private static void CriarLagoa(Transform pai, int numero, Vector3 pos, float escala, bool pantano)
    {
        GameObject lagoa = GrupoDecoracao(pai, "Lagoa_" + numero, pos,
            (numero * 47f) % 360f, escala);
        Transform t = lagoa.transform;

        // Margem de areia/lama molhada dissolvendo na grama.
        // Forma irregular na geometria (23/12, foto do Edlu): antes era
        // um Plane quadrado e a poca saia quadrada na grama.
        GameObject margem = CriarDiscoIrregularLagoa(
            "Margem_Lagoa", 3.55f, 2.85f, numero * 13 + 7, 0.20f);
        margem.transform.SetParent(t, false);
        margem.transform.localPosition = new Vector3(0f, 0.03f, 0f);
        MeshRenderer mrMargem = margem.GetComponent<MeshRenderer>();
        mrMargem.sharedMaterial = MaterialDiscoLagoa(pantano, false);
        mrMargem.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        mrMargem.receiveShadows = true;

        // Agua com profundidade pintada e brilho animado (AguaOrbit
        // anima a cor do material; a textura radial fica).
        GameObject agua = CriarDiscoIrregularLagoa(
            "Agua_Lagoa", 2.95f, 2.32f, numero * 13 + 7, 0.20f);
        agua.transform.SetParent(t, false);
        agua.transform.localPosition = new Vector3(0f, 0.07f, 0f);
        MeshRenderer mrAgua = agua.GetComponent<MeshRenderer>();
        // Branco: a cor/profundidade ja vem da textura radial; tingir
        // de azul claro por cima lavava a agua (foto 23/12).
        Color corAgua = new Color(1f, 1f, 1f, 0.96f);
        mrAgua.sharedMaterial = MaterialDiscoLagoa(pantano, true);
        mrAgua.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        mrAgua.receiveShadows = false;
        AguaOrbit animacao = agua.AddComponent<AguaOrbit>();
        animacao.corBase = corAgua;
        animacao.escalaBase = Vector3.one;

        // Reflexo claro deslizando sobre a agua.
        GameObject reflexo = CriarDiscoIrregularLagoa(
            "Reflexo_Agua", 1.30f, 0.60f, numero * 29 + 3, 0.30f);
        reflexo.transform.SetParent(t, false);
        reflexo.transform.localPosition = new Vector3(-0.9f, 0.11f, 0.5f);
        MeshRenderer mrReflexo = reflexo.GetComponent<MeshRenderer>();
        mrReflexo.sharedMaterial = ModeloOrbit.MaterialTransparente(
            new Color(1f, 1f, 1f, 0.22f));
        mrReflexo.shadowCastingMode =
            UnityEngine.Rendering.ShadowCastingMode.Off;
        mrReflexo.receiveShadows = false;
        AguaOrbit animReflexo = reflexo.AddComponent<AguaOrbit>();
        animReflexo.corBase = new Color(1f, 1f, 1f, 0.22f);
        animReflexo.escalaBase = Vector3.one;
        animReflexo.deslizar = true;

        // Pedras e junco na margem (todos os biomas com lagoa).
        System.Random rngLagoa = new System.Random(9000 + numero * 37);
        for (int i = 0; i < 6; i++)
        {
            float angulo = (float)rngLagoa.NextDouble() * Mathf.PI * 2f;
            float rx = Mathf.Cos(angulo) * 2.85f;
            float rz = Mathf.Sin(angulo) * 2.25f;
            float tam = 0.28f + (float)rngLagoa.NextDouble() * 0.4f;
            ModeloOrbit.Parte(t, "Pedra_Lagoa", PrimitiveType.Sphere,
                new Vector3(rx, tam * 0.28f, rz),
                new Vector3(tam * 1.5f, tam * 0.75f, tam * 1.2f),
                new Vector3(0f, (float)rngLagoa.NextDouble() * 360f, 0f),
                new Color(0.46f, 0.47f, 0.48f));
        }
        for (int i = 0; i < 7; i++)
        {
            float angulo = i * 0.9f + numero * 0.7f;
            float rx = Mathf.Cos(angulo) * 2.7f;
            float rz = Mathf.Sin(angulo) * 2.1f;
            for (int folha = 0; folha < 3; folha++)
            {
                float desvio = (folha - 1) * 0.09f;
                ModeloOrbit.Parte(t, "Junco", PrimitiveType.Cylinder,
                    new Vector3(rx + desvio, 0.42f, rz + desvio * 0.6f),
                    new Vector3(0.045f, 0.45f, 0.045f),
                    new Vector3(Mathf.Sin(angulo) * 12f + folha * 4f, 0f,
                                -Mathf.Cos(angulo) * 12f),
                    new Color(0.30f, 0.52f, 0.28f), false, false);
            }
        }

        if (pantano)
        {
            // Vitorias-regias sobre a agua escura.
            for (int i = 0; i < 3; i++)
            {
                float angulo = i * 2.2f + numero;
                ModeloOrbit.Parte(t, "Vitoria_Regia", PrimitiveType.Cylinder,
                    new Vector3(Mathf.Cos(angulo) * 1.5f, 0.10f, Mathf.Sin(angulo) * 1.1f),
                    new Vector3(0.85f, 0.03f, 0.85f),
                    new Color(0.24f, 0.52f, 0.30f), false, false);
            }
        }
    }

    // Disco de margem/agua com contorno natural: aneis com raio
    // variando por angulo (ruido suave + lobulos), UV radial para a
    // textura de profundidade casar com a forma. Sem collider.
    private static GameObject CriarDiscoIrregularLagoa(
        string nome, float raioX, float raioZ, int semente,
        float irregularidade)
    {
        const int segmentos = 40;
        const int aneis = 4;
        var vertices = new List<Vector3> { Vector3.zero };
        var uvs = new List<Vector2> { new Vector2(0.5f, 0.5f) };
        var triangulos = new List<int>();
        float fase1 = semente * 0.37f;
        float fase2 = semente * 0.91f + 2.1f;
        for (int anel = 1; anel <= aneis; anel++)
        {
            float fracao = anel / (float)aneis;
            for (int i = 0; i < segmentos; i++)
            {
                float angulo = i / (float)segmentos * Mathf.PI * 2f;
                float onda = Mathf.Sin(angulo * 3f + fase1) * 0.55f
                           + Mathf.Sin(angulo * 5f + fase2) * 0.30f
                           + Mathf.Sin(angulo * 8f + fase1 * 2f) * 0.15f;
                float raio = fracao * (1f + onda * irregularidade
                    * fracao);
                float x = Mathf.Cos(angulo) * raioX * raio;
                float z = Mathf.Sin(angulo) * raioZ * raio;
                vertices.Add(new Vector3(x, 0f, z));
                uvs.Add(new Vector2(0.5f + Mathf.Cos(angulo) * fracao * 0.5f,
                                    0.5f + Mathf.Sin(angulo) * fracao * 0.5f));
            }
        }
        for (int i = 0; i < segmentos; i++)
        {
            int j = (i + 1) % segmentos;
            triangulos.Add(0);
            triangulos.Add(1 + j);
            triangulos.Add(1 + i);
        }
        for (int anel = 0; anel < aneis - 1; anel++)
        {
            int iniA = 1 + anel * segmentos;
            int iniB = iniA + segmentos;
            for (int i = 0; i < segmentos; i++)
            {
                int j = (i + 1) % segmentos;
                triangulos.Add(iniA + i);
                triangulos.Add(iniB + j);
                triangulos.Add(iniB + i);
                triangulos.Add(iniA + i);
                triangulos.Add(iniA + j);
                triangulos.Add(iniB + j);
            }
        }
        Mesh malha = new Mesh { name = nome };
        malha.SetVertices(vertices);
        malha.SetUVs(0, uvs);
        malha.SetTriangles(triangulos, 0);
        malha.RecalculateNormals();
        malha.RecalculateBounds();
        GameObject obj = new GameObject(nome);
        obj.AddComponent<MeshFilter>().sharedMesh = malha;
        obj.AddComponent<MeshRenderer>();
        return obj;
    }

    private static readonly Dictionary<int, Material> materiaisLagoa =
        new Dictionary<int, Material>();

    // Material do disco da lagoa (margem ou agua) com textura radial
    // procedural em cache: alfa irregular na borda, sem recorte duro.
    private static Material MaterialDiscoLagoa(bool pantano, bool agua)
    {
        int chave = (pantano ? 2 : 0) + (agua ? 1 : 0);
        if (materiaisLagoa.TryGetValue(chave, out Material existente) &&
            existente != null)
            return existente;
        const int tamanho = 256;
        Texture2D textura = new Texture2D(tamanho, tamanho,
            TextureFormat.RGBA32, true)
        { name = agua ? "Lagoa_Agua" : "Lagoa_Margem",
          wrapMode = TextureWrapMode.Clamp };
        Color[] pixels = new Color[tamanho * tamanho];
        for (int y = 0; y < tamanho; y++)
        for (int x = 0; x < tamanho; x++)
        {
            float u = x / (float)tamanho - 0.5f;
            float v = y / (float)tamanho - 0.5f;
            float angulo = Mathf.Atan2(v, u);
            float irregular = 0.88f + 0.12f * Mathf.PerlinNoise(
                Mathf.Cos(angulo) * 1.8f + 3f, Mathf.Sin(angulo) * 1.8f + 8f);
            float raio = Mathf.Sqrt(u * u + v * v) * 2f / irregular;
            float ruido = Mathf.PerlinNoise(u * 30f + 11f, v * 30f + 5f);
            Color cor;
            if (agua)
            {
                // Profundidade: centro fundo e escuro, beirada clara
                // translucida, espuma fina encostando na margem.
                Color fundo = pantano ? new Color(0.05f, 0.20f, 0.18f)
                                      : new Color(0.05f, 0.28f, 0.55f);
                Color rasa = pantano ? new Color(0.22f, 0.48f, 0.42f)
                                     : new Color(0.35f, 0.68f, 0.92f);
                cor = Color.Lerp(fundo, rasa,
                    Mathf.SmoothStep(0.15f, 0.92f, raio));
                cor *= 0.92f + ruido * 0.16f;
                float espuma = Mathf.Exp(-Mathf.Pow((raio - 0.93f) / 0.035f, 2f))
                    * Mathf.SmoothStep(0.45f, 0.75f, ruido);
                cor = Color.Lerp(cor, new Color(0.92f, 0.97f, 1f), espuma * 0.55f);
                cor.a = (1f - Mathf.SmoothStep(0.90f, 1f, raio)) * 0.94f;
            }
            else
            {
                // Margem: areia/lama molhada escura junto da agua,
                // clareando e dissolvendo para fora.
                Color molhada = pantano ? new Color(0.24f, 0.22f, 0.14f)
                                        : new Color(0.55f, 0.46f, 0.30f);
                Color seca = pantano ? new Color(0.38f, 0.36f, 0.22f)
                                     : new Color(0.78f, 0.69f, 0.50f);
                cor = Color.Lerp(molhada, seca,
                    Mathf.SmoothStep(0.55f, 0.95f, raio));
                cor *= 0.88f + ruido * 0.24f;
                cor.a = (1f - Mathf.SmoothStep(0.62f, 1f, raio)) * 0.95f;
            }
            pixels[y * tamanho + x] = cor;
        }
        textura.SetPixels(pixels);
        textura.Apply(true);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        bool urp = shader != null;
        if (!urp) shader = Shader.Find("Standard");
        Material material = new Material(shader)
            { name = agua ? "Material_Agua_Lagoa" : "Material_Margem_Lagoa" };
        material.mainTexture = textura;
        if (material.HasProperty("_BaseMap"))
            material.SetTexture("_BaseMap", textura);
        material.SetOverrideTag("RenderType", "Transparent");
        material.SetInt("_SrcBlend",
            (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend",
            (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        if (urp && material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);
            // Sem a keyword o URP ignora o alfa da textura e a poca
            // vira um quadrado chapado (foto 23/12).
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
        }
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", agua ? 0.92f : 0.25f);
        material.renderQueue = agua ? 2960 : 2940;
        materiaisLagoa[chave] = material;
        return material;
    }

    private static Material materialLavaDetalhada;
    private static Material MaterialLavaDetalhada()
    {
        if (materialLavaDetalhada != null) return materialLavaDetalhada;
        // Lava do Drive (25/12 21:32): StylizedLavaTextures ja estava
        // la (Rock_Ground_Cliff_1 + Dry_Lava). Textura assada 512
        // (crosta marrom, fissura emissiva, borda dissolvendo) no
        // zip OrbitDominion_NuvemLavaDrive.zip; sem ele, procedural.
        // Inferno World Free NAO esta no Drive (busca = 0).
        Texture2D texLavaDrive = Resources.Load<Texture2D>(
            "Modelos3D/Texturas/Decoracoes/Lava_Poco_Albedo");
        if (texLavaDrive != null)
        {
            Texture2D emisLavaDrive = Resources.Load<Texture2D>(
                "Modelos3D/Texturas/Decoracoes/Lava_Poco_Emissivo");
            Shader shD = Shader.Find("Universal Render Pipeline/Lit");
            bool urpD = shD != null;
            if (!urpD) shD = Shader.Find("Standard");
            materialLavaDetalhada = new Material(shD)
                { name = "Material_LavaDetalhada" };
            materialLavaDetalhada.mainTexture = texLavaDrive;
            if (materialLavaDetalhada.HasProperty("_BaseMap"))
                materialLavaDetalhada.SetTexture("_BaseMap", texLavaDrive);
            if (emisLavaDrive != null &&
                materialLavaDetalhada.HasProperty("_EmissionMap"))
            {
                materialLavaDetalhada.SetTexture(
                    "_EmissionMap", emisLavaDrive);
                materialLavaDetalhada.EnableKeyword("_EMISSION");
                if (materialLavaDetalhada.HasProperty("_EmissionColor"))
                    materialLavaDetalhada.SetColor("_EmissionColor",
                        new Color(1f, 0.45f, 0.12f) * 1.6f);
            }
            materialLavaDetalhada.SetOverrideTag("RenderType", "Transparent");
            materialLavaDetalhada.SetInt("_SrcBlend",
                (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            materialLavaDetalhada.SetInt("_DstBlend",
                (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            materialLavaDetalhada.SetInt("_ZWrite", 0);
            if (urpD && materialLavaDetalhada.HasProperty("_Surface"))
            {
                materialLavaDetalhada.SetFloat("_Surface", 1f);
                materialLavaDetalhada.EnableKeyword(
                    "_SURFACE_TYPE_TRANSPARENT");
            }
            materialLavaDetalhada.renderQueue = 2950;
            return materialLavaDetalhada;
        }
        const int L = 256;
        Texture2D tex = new Texture2D(L, L, TextureFormat.RGBA32, true)
        { name = "Lava_Crosta", wrapMode = TextureWrapMode.Clamp };
        Color[] px = new Color[L * L];
        for (int y = 0; y < L; y++)
        for (int x = 0; x < L; x++)
        {
            float u = x / (float)L, v = y / (float)L;
            float dx = (u - 0.5f) * 2f, dy = (v - 0.5f) * 2f;
            float raio = Mathf.Sqrt(dx * dx + dy * dy);
            float n1 = Mathf.PerlinNoise(u * 9f + 31f, v * 9f + 7f);
            float n2 = Mathf.PerlinNoise(u * 26f + 3f, v * 26f + 19f);
            float fissura = Mathf.Pow(1f - Mathf.Abs(n1 * 2f - 1f), 6f);
            Color crosta = Color.Lerp(new Color(0.10f,0.06f,0.05f),
                new Color(0.34f,0.16f,0.10f), n2);
            Color lava = Color.Lerp(new Color(0.85f,0.22f,0.03f),
                new Color(1f,0.72f,0.16f), Mathf.Clamp01(fissura * 1.4f + n2 * 0.35f));
            Color cor = Color.Lerp(crosta, lava,
                Mathf.Clamp01(0.25f + fissura * 1.15f - raio * 0.22f));
            cor.a = 1f - Mathf.SmoothStep(0.88f, 1f, raio);
            px[y * L + x] = cor;
        }
        tex.SetPixels(px); tex.Apply(true);
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        bool urp = sh != null;
        if (!urp) sh = Shader.Find("Standard");
        materialLavaDetalhada = new Material(sh) { name = "Material_LavaDetalhada" };
        materialLavaDetalhada.mainTexture = tex;
        if (materialLavaDetalhada.HasProperty("_BaseMap"))
            materialLavaDetalhada.SetTexture("_BaseMap", tex);
        if (materialLavaDetalhada.HasProperty("_EmissionMap"))
            materialLavaDetalhada.SetTexture("_EmissionMap", tex);
        if (materialLavaDetalhada.HasProperty("_EmissionColor"))
        {
            materialLavaDetalhada.EnableKeyword("_EMISSION");
            materialLavaDetalhada.SetColor("_EmissionColor",
                new Color(1f, 0.42f, 0.10f) * 1.35f);
        }
        materialLavaDetalhada.SetOverrideTag("RenderType", "Transparent");
        materialLavaDetalhada.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        materialLavaDetalhada.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        materialLavaDetalhada.SetInt("_ZWrite", 0);
        if (urp && materialLavaDetalhada.HasProperty("_Surface"))
        {
            materialLavaDetalhada.SetFloat("_Surface", 1f);
            materialLavaDetalhada.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }
        materialLavaDetalhada.renderQueue = 2950;
        return materialLavaDetalhada;
    }

    // Poco/luz de lava do Mapa 5 (foto 25/12 21:25): sem disco
    // amarelo geometrico. Malha irregular com crosta rachada
    // emissiva + anel de pedras 3D detalhadas do bioma; com o
    // Inferno World Free no Drive, o modelo dele entra antes
    // (ArquivoDecoracao) e esta malha nem nasce.
    private static void CriarPocoLava(Transform pai, int numero, Vector3 pos, float escala)
    {
        GameObject poco = GrupoDecoracao(pai, "PocoLava_" + numero, pos,
            (numero * 53f) % 360f, escala);
        Transform t = poco.transform;
        GameObject lava = CriarDiscoIrregularLagoa(
            "Lava_Poco", 2.35f, 1.85f, numero * 17 + 5, 0.24f);
        lava.transform.SetParent(t, false);
        lava.transform.localPosition = new Vector3(0f, 0.07f, 0f);
        MeshRenderer mrLava = lava.GetComponent<MeshRenderer>();
        mrLava.sharedMaterial = MaterialLavaDetalhada();
        mrLava.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mrLava.receiveShadows = false;
        AguaOrbit animacao = lava.AddComponent<AguaOrbit>();
        animacao.corBase = new Color(1f, 0.55f, 0.20f, 1f);
        animacao.escalaBase = Vector3.one;
        animacao.ehLava = true;
        System.Random rng = new System.Random(4400 + numero * 61);
        string arquivoPedra = ArquivoDecoracao(TipoDecoracao.Pedra, 4, numero);
        for (int i = 0; i < 7; i++)
        {
            float angulo = i / 7f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.5f;
            Vector3 posPedra = pos + new Vector3(
                Mathf.Cos(angulo) * 2.45f * escala, -0.22f * escala,
                Mathf.Sin(angulo) * 1.95f * escala);
            if (arquivoPedra != null && ModeloOrbit.ExisteModelo(arquivoPedra))
                ModeloOrbit.PlugarEmPosicao(pai, arquivoPedra, posPedra,
                    (float)rng.NextDouble() * 360f,
                    new ModeloOrbit.Opcoes
                    {
                        nomeSuporte = "Pedra_PocoLava",
                        tamanhoAlvo = (0.85f + (float)rng.NextDouble() * 0.65f) * escala,
                        usarAltura = false,
                        ancoragem = ModeloOrbit.Ancoragem.Base,
                        giroYGraus = ModeloOrbit.AjusteGiro.Decoracao
                    });
        }
    }

    private static void CriarCraterinha(Transform pai, int numero, Vector3 pos, float escala, System.Random rng)
    {
        GameObject craterinha = GrupoDecoracao(pai, "Craterinha_" + numero, pos,
            (numero * 41f) % 360f, escala);
        Transform t = craterinha.transform;
        GameObject fundo = CriarDiscoIrregularLagoa(
            "Fundo_Cratera", 2.15f, 1.85f, numero * 19 + 3, 0.22f);
        fundo.transform.SetParent(t, false);
        fundo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        MeshRenderer mr = fundo.GetComponent<MeshRenderer>();
        mr.sharedMaterial = MaterialDiscoLagoa(false, false);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        string arquivoPedra = ArquivoDecoracao(TipoDecoracao.Pedra, 2, numero);
        for (int i = 0; i < 8; i++)
        {
            float angulo = i / 8f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.45f;
            Vector3 posPedra = pos + new Vector3(
                Mathf.Cos(angulo) * 2.25f * escala, -0.20f * escala,
                Mathf.Sin(angulo) * 1.95f * escala);
            if (arquivoPedra != null && ModeloOrbit.ExisteModelo(arquivoPedra))
                ModeloOrbit.PlugarEmPosicao(pai, arquivoPedra, posPedra,
                    (float)rng.NextDouble() * 360f,
                    new ModeloOrbit.Opcoes
                    {
                        nomeSuporte = "Pedra_Craterinha",
                        tamanhoAlvo = (0.65f + (float)rng.NextDouble() * 0.55f) * escala,
                        usarAltura = false,
                        ancoragem = ModeloOrbit.Ancoragem.Base,
                        giroYGraus = ModeloOrbit.AjusteGiro.Decoracao
                    });
        }
    }

    private static void CriarFlores(Transform pai, int numero, Vector3 pos, float escala, System.Random rng)
    {
        GameObject flores = GrupoDecoracao(pai, "Flores_" + numero, pos, 0f, escala);
        Transform t = flores.transform;
        Color[] coresFlor =
        {
            new Color(0.95f, 0.45f, 0.65f),
            new Color(1f, 0.85f, 0.30f),
            new Color(0.70f, 0.50f, 0.95f),
            new Color(0.98f, 0.98f, 0.98f)
        };

        // Tufo de grama com florzinhas.
        for (int i = 0; i < 7; i++)
        {
            float angulo = (float)rng.NextDouble() * 6.28f;
            float dist = (float)rng.NextDouble() * 0.85f;
            Vector3 posTufo = new Vector3(
                Mathf.Cos(angulo) * dist, 0f, Mathf.Sin(angulo) * dist);
            ModeloOrbit.ParteCone(t, "Tufo_Grama",
                posTufo + new Vector3(0f, 0.30f, 0f),
                new Vector3(0.42f, 0.62f, 0.42f),
                new Vector3((float)(rng.NextDouble() * 16.0 - 8.0), 0f,
                            (float)(rng.NextDouble() * 16.0 - 8.0)),
                new Color(0.30f, 0.58f, 0.30f), false, false);
            if (i % 2 == 0)
            {
                ModeloOrbit.Parte(t, "Flor", PrimitiveType.Sphere,
                    posTufo + new Vector3(0f, 0.66f, 0f),
                    new Vector3(0.20f, 0.16f, 0.20f),
                    coresFlor[rng.Next(coresFlor.Length)], false, false);
            }
        }
    }

    private static readonly Dictionary<Color, Material> materiaisPorCor = new Dictionary<Color, Material>();

    private static Material CriarMaterialCor(Color cor)
    {
        return ModeloOrbit.MaterialCor(cor);
    }

    // Água transparente que brilha: Lit bem liso (reflexo do sol/céu) com um
    // toque de emissão que o AguaOrbit faz cintilar. Cache por cor, como os
    // outros materiais — cada lagoa clona o seu ao animar, sem vazar.
    private static readonly Dictionary<Color, Material> materiaisAgua =
        new Dictionary<Color, Material>();

    private static Material MaterialAgua(Color cor)
    {
        if (materiaisAgua.TryGetValue(cor, out Material existente) && existente != null)
            return existente;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        bool urp = shader != null;
        if (!urp) shader = Shader.Find("Standard");
        if (shader == null) return ModeloOrbit.MaterialTransparente(cor);

        Material material = new Material(shader) { name = "Material_Agua_Lagoa" };
        material.color = cor;
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", cor);
        material.SetOverrideTag("RenderType", "Transparent");
        material.SetInt("_SrcBlend",
            (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend",
            (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        if (urp)
        {
            if (material.HasProperty("_Surface"))
                material.SetFloat("_Surface", 1f); // 1 = transparente no URP
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", 0.92f);
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", 0f);
        }
        else
        {
            if (material.HasProperty("_Mode"))
                material.SetFloat("_Mode", 3f); // 3 = transparente no Standard
            material.EnableKeyword("_ALPHABLEND_ON");
            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", 0.92f);
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", 0f);
        }
        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor",
                new Color(cor.r, cor.g, cor.b) * 0.18f);
        }
        materiaisAgua[cor] = material;
        return material;
    }

    // ------------------------------------------------------------------ ruído determinístico
    private static float RuidoFbm(float x, float z, int semente, int oitavas)
    {
        float soma = 0f;
        float amplitude = 0.55f;
        float frequencia = 1f;
        float normalizar = 0f;
        for (int o = 0; o < oitavas; o++)
        {
            soma += RuidoValor(x * frequencia, z * frequencia, semente + o * 131) * amplitude;
            normalizar += amplitude;
            amplitude *= 0.5f;
            frequencia *= 2.03f;
        }
        return normalizar > 0f ? soma / normalizar : 0f;
    }

    private static float RuidoValor(float x, float z, int semente)
    {
        int ix = Mathf.FloorToInt(x);
        int iz = Mathf.FloorToInt(z);
        float fx = x - ix;
        float fz = z - iz;
        float sx = fx * fx * (3f - 2f * fx);
        float sz = fz * fz * (3f - 2f * fz);

        float a = Hash(ix, iz, semente);
        float b = Hash(ix + 1, iz, semente);
        float c = Hash(ix, iz + 1, semente);
        float d = Hash(ix + 1, iz + 1, semente);
        return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sz);
    }

    private static float Hash(int x, int z, int semente)
    {
        unchecked
        {
            int h = x * 374761393 + z * 668265263 + semente * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            h = h ^ (h >> 16);
            return (h & 0xFFFFFF) / (float)0xFFFFFF;
        }
    }
}

// Nuvem 3D andando com o vento do bioma; ao sair do mapa, volta pelo outro
// lado. Balança de leve na altura para não parecer um bloco deslizando.
public class NuvemOrbit : MonoBehaviour
{
    public float velocidade = 0.8f;
    public Vector2 direcaoVento = Vector2.right; // (x,z) normalizada
    public float limiteX = 120f;
    public float limiteZ = 90f;
    public float alturaBase = 32f;
    public float faseBalanco = 0f;

    void Update()
    {
        Vector3 pos = transform.position;
        pos.x += direcaoVento.x * velocidade * Time.deltaTime;
        pos.z += direcaoVento.y * velocidade * Time.deltaTime;
        if (pos.x > limiteX) pos.x = -limiteX;
        else if (pos.x < -limiteX) pos.x = limiteX;
        if (pos.z > limiteZ) pos.z = -limiteZ;
        else if (pos.z < -limiteZ) pos.z = limiteZ;
        pos.y = alturaBase + Mathf.Sin(Time.time * 0.22f + faseBalanco) * 0.55f;
        transform.position = pos;
    }
}

// Água (ou lava) viva: ondula de leve (escala e altura), cintila na cor e
// na emissão e, no reflexo, desliza e estica sobre a lagoa. Respeita
// "reduzir clarões" e, na qualidade Baixa, fica quase parada (sem cintilar).
public class AguaOrbit : MonoBehaviour
{
    public Color corBase = new Color(0.18f, 0.52f, 0.85f, 0.78f);
    public Vector3 escalaBase = Vector3.one;
    public bool deslizar = false;
    public bool ehLava = false;
    // Riacho: desliza a textura descendo de cima (+z)
    // para baixo (-z) da tela, ao longo do fluxo (sem
    // escalar/mover a malha inteira, que e uma fita longa).
    public bool fluxoRiacho = false;

    private Material materialProprio;
    private Vector3 posicaoBase;
    private float fase;
    private bool qualidadeBaixa;

    void Start()
    {
        MeshRenderer renderizador = GetComponent<MeshRenderer>();
        posicaoBase = transform.localPosition;
        fase = Random.Range(0f, 6.28f);
        OpcoesOrbit.GarantirCarregado();
        qualidadeBaixa = OpcoesOrbit.qualidadeGrafica <= 0;
        if (renderizador != null)
        {
            // Cópia só desta lagoa: animar a cor sem pintar as outras.
            materialProprio = new Material(renderizador.sharedMaterial);
            renderizador.material = materialProprio;
        }
    }

    void Update()
    {
        fase += Time.deltaTime * (ehLava ? 1.6f : 1.1f);
        if (fluxoRiacho)
        {
            if (materialProprio != null)
            {
                // UV v = z*0,20: offset 0,16/s = espuma a
                // ~0,8 m/s descendo (0,058 era ~0,3 m/s e
                // lia como agua parada de cima).
                float velocidade = qualidadeBaixa ? 0.12f : 0.22f;
                Vector2 desloc = new Vector2(
                    Mathf.Sin(fase * 0.35f) * 0.015f,
                    Mathf.Repeat(Time.time * velocidade, 1f));
                // O URP Lit amostra o _BaseMap com o ST dele:
                // mexer so no mainTextureOffset (_MainTex_ST)
                // nao move nada na tela -- era por isso que a
                // espuma parecia parada (26/12 13:41). Mexe
                // nos dois, so onde a propriedade existe
                // (shader sem _MainTex gera warning, 25/12).
                if (materialProprio.HasProperty("_BaseMap"))
                    materialProprio.SetTextureOffset("_BaseMap",
                        desloc);
                if (materialProprio.HasProperty("_MainTex"))
                    materialProprio.mainTextureOffset = desloc;
                if (materialProprio.HasProperty("_BumpMap"))
                    materialProprio.SetTextureOffset("_BumpMap",
                        desloc * 1.3f);
            }
            return;
        }
        float pulso = 1f + Mathf.Sin(fase) * (ehLava ? 0.020f : 0.014f);

        if (deslizar)
        {
            // Reflexo: desliza, estica e some/aparece como luz na água.
            float estica = 1f + Mathf.Sin(fase * 0.9f) * 0.22f;
            transform.localScale = new Vector3(
                escalaBase.x * pulso * estica, escalaBase.y,
                escalaBase.z * pulso);
            transform.localPosition = posicaoBase + new Vector3(
                Mathf.Sin(fase * 0.55f) * 0.85f, 0f,
                Mathf.Cos(fase * 0.42f) * 0.45f);
        }
        else
        {
            transform.localScale = new Vector3(
                escalaBase.x * pulso, escalaBase.y, escalaBase.z * pulso);
            // Ondulação leve na altura (a margem esconde a borda).
            transform.localPosition = posicaoBase + new Vector3(0f,
                Mathf.Sin(fase * 0.8f) * (ehLava ? 0.020f : 0.012f), 0f);
        }

        if (materialProprio == null || qualidadeBaixa) return;
        float brilho = OpcoesOrbit.reduzirClaroes
            ? 0.35f
            : 0.5f + 0.5f * Mathf.Sin(fase * 1.7f);
        if (ehLava)
        {
            Color cor = Color.Lerp(
                new Color(0.85f, 0.30f, 0.06f),
                new Color(1f, 0.58f, 0.16f), brilho);
            materialProprio.color = cor;
            if (materialProprio.HasProperty("_EmissionColor"))
                materialProprio.SetColor("_EmissionColor",
                    cor * (1.1f + brilho * 0.9f));
        }
        else if (deslizar)
        {
            Color cor = corBase;
            cor.a = corBase.a * (0.45f + brilho * 0.75f);
            materialProprio.color = cor;
        }
        else
        {
            Color cor = corBase;
            cor.a = corBase.a * (0.82f + brilho * 0.30f);
            cor.r = Mathf.Clamp01(cor.r + brilho * 0.10f);
            cor.g = Mathf.Clamp01(cor.g + brilho * 0.12f);
            cor.b = Mathf.Clamp01(cor.b + brilho * 0.10f);
            materialProprio.color = cor;
            if (materialProprio.HasProperty("_BaseColor"))
                materialProprio.SetColor("_BaseColor", cor);
            // Cintilação: a emissão acompanha o brilho, como sol na água.
            if (materialProprio.HasProperty("_EmissionColor"))
                materialProprio.SetColor("_EmissionColor",
                    new Color(corBase.r, corBase.g, corBase.b) *
                    (0.10f + brilho * 0.22f));
        }
    }
}
