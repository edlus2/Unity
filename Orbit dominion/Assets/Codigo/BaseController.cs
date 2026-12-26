using System.Collections.Generic;
using UnityEngine;

public class BaseController : MonoBehaviour
{
    public enum Dono { Neutro, Jogador, Inimigo }

    // Cor de FACCAO fixa (21/12, foto do Edlu): antes vinha do
    // matJogador, que o GameManager pinta com a cor do PERSONAGEM
    // equipado (Rainha Enxame = magenta, Mutante = roxo...) e a
    // fundacao/bandeira/luzes da base saiam rosa neon, brigando
    // com a base azul. Personagem mantem a cor dele na nave; a
    // faccao no mapa e sempre azul (jogador) x vermelho (inimigo),
    // neutro ambar -- leitura de time igual em qualquer personagem.
    public static Color CorFaccao(Dono quem)
    {
        if (quem == Dono.Jogador) return new Color(0.15f, 0.55f, 1f);
        if (quem == Dono.Inimigo) return new Color(0.92f, 0.18f, 0.14f);
        return new Color(1f, 0.78f, 0.18f);
    }

    [Header("Identificação da Base")]
    public Dono dono = Dono.Neutro;
    public bool ehBaseCentral = false;
    public int nivelBase = 1;

    // =======================================================
    // CAPTURA POR INFANTARIA (estudo AirMech)
    // So Posto Avancado (nunca base central, nunca portal da
    // Sobrevivencia): HP zerado NAO vira dono na hora. O
    // posto fica NEUTRALIZADO/em disputa (dono Neutro, HP
    // baixo de exibicao, invulneravel, nao atira, nao rende,
    // nao cura e nao da o +4 de manutencao -- tudo isso ja
    // cai sozinho com dono Neutro) e so muda de dono com
    // InfantariaMinimaCaptura+ infantaria do mesmo lado
    // dentro de RaioCapturaPosto por SegundosCapturaPosto
    // continuos. Infantaria que conta (TropaController.
    // EhInfantariaCaptura): ids 0 Soldado, 1 Atirador,
    // 5 Corredor, 6 Sniper ET e 11 ET -- creep automatico
    // (tipo 0) CONTA (decisao: sao soldadinhos, e e o que
    // destrava a IA sem infantaria comprada). Veiculo,
    // pesado de pernas (4/7/9), Medico, Torre/Gerador e o
    // comandante pousado NAO contam (decisao: forca tropa
    // de verdade; comandante sozinho nao captura).
    // Inimigo (infantaria do outro lado) dentro do raio
    // CONTESTA: o progresso pausa sem decair. Sem ninguem
    // capturando, o progresso decai devagar (metade da
    // velocidade de captura) e, apos
    // SegundosSemCapturaParaRecuperar sem progresso, o
    // posto se recupera: HP regenera em
    // ~SegundosRecuperacaoCompleta e ele volta a ser posto
    // neutro NORMAL (atacavel de novo, sem dono) -- posto
    // neutralizado nao fica morto para sempre. Captura
    // completa: dono novo com FracaoVidaAoCapturar do HP,
    // nivel 1, efeitos/som/conquista/renda de sempre.
    // Conquista so na captura completa, pelo dono de ANTES
    // da neutralizacao (neutralizar nao conta; recapturar
    // o proprio posto retomado pelos guardas tambem nao
    // conta de novo, sem farm).
    // Numeros vetaveis num lugar so, abaixo.
    // =======================================================
    public const float RaioCapturaPosto = 6f;
    public const int InfantariaMinimaCaptura = 2;
    public const float SegundosCapturaPosto = 4f;
    public const float SegundosSemCapturaParaRecuperar = 30f;
    public const float FracaoVidaNeutralizado = 0.15f;
    public const float FracaoVidaAoCapturar = 0.40f;
    // Decaimento em segundos de progresso por segundo real
    // (0,5 = progresso cheio some em 8 s sem infantaria).
    private const float DecaimentoProgressoPorSegundo = 0.5f;
    private const float SegundosRecuperacaoCompleta = 15f;

    public bool postoNeutralizado { get; private set; }
    public Dono donoAntesNeutralizacao { get; private set; } =
        Dono.Neutro;
    public Dono ladoCapturando { get; private set; } = Dono.Neutro;
    public float progressoCaptura { get; private set; }
    public bool capturaContestada { get; private set; }
    public bool postoRecuperando { get; private set; }
    public int infantariaJogadorNoRaioCaptura { get; private set; }
    public int infantariaInimigoNoRaioCaptura { get; private set; }
    private float tempoSemProgressoCaptura = 0f;
    private float cronometroContagemCaptura = 0f;
    private GameObject anelCapturaPosto;
    private MeshRenderer mrAnelCapturaPosto;
    private Color corAnelCapturaAplicada = Color.clear;

    [Header("Vida e Regeneração")]
    public float vidaMaxima = 500f;
    public float vidaAtual = 500f;
    public float tempoSemDanoParaCurar = 10f;
    public float taxaCuraPorSegundo = 35f;
    private float cronometroSemDano = 0f;
    private float cronometroEfeitoCura = 0f;

    [Header("Cura do Líder na Base Central")]
    public float raioCuraLider = 5.5f;
    public float curaLiderPorSegundo = 45f;
    private float cronometroFeixeLider = 0f;

    [Header("Cura no Posto (posto avançado seu, estilo AirMech)")]
    [Tooltip("Vida por segundo que o posto avançado dominado devolve a nave " +
             "pousada/pairando sobre ela. Menor que a da base central.")]
    public float curaPostoPorSegundo = 18f;
    [Tooltip("Vida por segundo para cada tropa carregada na nave " +
             "enquanto ela se cura sobre um posto/base sua.")]
    public float curaTropaCarregadaPorSegundo = 12f;
    [Tooltip("Segundos sem sofrer dano para a cura comecar: impede " +
             "ficar invencivel trocando tiro em cima do posto.")]
    public float segundosSemDanoParaCurarLider = 3f;

    [Header("Defesa Anti-Rush (Torre / Raio)")]
    public float alcanceTorre = 15f;
    public float cadenciaTorre = 1.1f;
    public float danoTorreBaseCentral = 45f;
    public float danoTorrePosto = 18f;
    private float cronometroTorre = 0f;

    [Header("Materiais")]
    public Material matJogador;
    public Material matInimigo;
    public Material matNeutro;

    private bool visualBaseInstanciado = false;
    private GameObject visualCasinha;       // FBX plugado ou casinha por código
    private bool visualCasinhaEhModelo = false;
    private Vector3 escalaVisualCasinhaBase = Vector3.one;
    // Rumo (graus Y no mundo) para onde a fachada da base aponta.
    // Calculado das posições reais a cada partida (OrientarFrentePara):
    // base central de frente para a central oposta, posto de frente
    // para o centro do mapa. Trocar de dono não muda a frente.
    private float giroFrenteGraus = 0f;
    // Modelo de base realmente plugado (caminho Resources) e o giro
    // dele na tabela do ModeloOrbit. A base central do jogador usa
    // a base do personagem equipado (Base_<id>_<Nome>) se existir;
    // trocar de personagem no lobby troca o visual na próxima
    // chamada de GarantirVisualBase3D, sem recarregar a cena.
    private string modeloBaseAtual = null;
    private bool modeloBaseAtualEhPersonagem = false;
    private float giroModeloBaseAtual = float.NaN;
    // Escala de mundo do visual ao ser montado (antes do fator de
    // nível). Guardada porque no clone do Onda a raiz muda de rotação
    // e medir a escala pela cópia daria tamanho errado ao reorientar.
    private float escalaMundoVisual = 0f;
    // Escala de mundo por eixo do modelo plugado (normalizacao
    // largura/altura/comprimento); reaplicada ao girar a frente.
    private Vector3 escalaMundoVisualEixos = Vector3.zero;

    [Header("Prefabs de Unidades e Defensores")]
    public GameObject prefabTropa;
    // Um por tropa do catálogo (0..14). Cena antiga serializada
    // com 13 continua valendo: o CriarObjetoTropa confere o
    // tamanho antes de indexar e 13/14 caem no visual por código.
    public GameObject[] prefabsSoldados3D = new GameObject[15];
    public GameObject prefabProjetil;
    public List<GuardaNeutro> defensoresVivos = new List<GuardaNeutro>();

    [Header("Fila de Construção na Base (1 Ativa + 4 em Espera = 5 Vagas)")]
    public const int MAX_FILA_ESPERA = 4;
    public const int MAX_TROPAS_PRONTAS = 5;
    public bool construindoTropa = false;
    public DadosTropaCatalogo tropaEmConstrucao;
    public float tempoConstrucaoRestante = 0f;
    public float tempoConstrucaoTotal = 1f;
    public List<DadosTropaCatalogo> filaEsperaConstrucao = new List<DadosTropaCatalogo>();
    public List<DadosTropaCatalogo> tropasProntasNaBase = new List<DadosTropaCatalogo>();

    // Legado do spawn automatico antigo (toda base, sem teto):
    // mantido so para a cena nao perder o valor serializado. Quem
    // manda agora e intervaloCreep/maxCreepsVivosPorLado abaixo.
    public float intervaloSpawn = 8f;

    // Ultima tropa encomendada nesta base (para o [R3]/[V] repetir).
    // Guardada aqui porque a encomenda tambem vem do clique no card.
    public DadosTropaCatalogo ultimaTropaEncomendada;

    // ---- Fila automatica (estudo AirMech, opcao p/ iniciante) ----
    // Cards ligados pelo jogador (segurar [D-pad cima] no card
    // selecionado, [C] no PC ou clique direito no card): a base
    // reencomenda sozinha quando houver energia E vaga, pelo
    // mesmo EncomendarConstrucaoTropa de sempre -- ou seja,
    // respeita o teto de 5 (prontas + construindo + fila) e o
    // limite de manutencao (upkeep) e para sozinha sem energia,
    // com a base cheia de prontas ou no teto de tropas, sem
    // gastar alem disso. Uma encomenda automatica por tick de
    // 0,35 s, alternando entre os cards ligados (rodizio), sem
    // som (o som e do comando manual) e sem trocar a "ultima
    // encomendada" do [R3]/[V]. Cancelar manual ([R3] segurado /
    // [Backspace]) desliga o automatico DAQUELA tropa, senao ela
    // voltava sozinha no tick seguinte e o cancelamento nao
    // valia. Comeca desligada em toda partida nova (reset em
    // ReiniciarCronometrosPartida). So base central do jogador;
    // a IA nao usa.
    public List<DadosTropaCatalogo> tropasFilaAutomatica =
        new List<DadosTropaCatalogo>();
    private float cronometroFilaAutomatica = 0f;
    private int indiceFilaAutomatica = 0;

    public bool TemFilaAutomatica => tropasFilaAutomatica.Count > 0;

    public bool FilaAutomaticaLigada(DadosTropaCatalogo dadosTropa)
    {
        if (dadosTropa == null) return false;
        foreach (DadosTropaCatalogo d in tropasFilaAutomatica)
            if (d != null && d.id == dadosTropa.id) return true;
        return false;
    }

    // Liga/desliga e devolve o estado novo (true = ligada).
    public bool AlternarFilaAutomatica(DadosTropaCatalogo dadosTropa)
    {
        if (dadosTropa == null) return false;
        for (int i = tropasFilaAutomatica.Count - 1; i >= 0; i--)
        {
            if (tropasFilaAutomatica[i] != null &&
                tropasFilaAutomatica[i].id == dadosTropa.id)
            {
                tropasFilaAutomatica.RemoveAt(i);
                return false;
            }
        }
        tropasFilaAutomatica.Add(dadosTropa);
        // Tick imediato: ligar ja encomenda se der, sem esperar.
        cronometroFilaAutomatica = 0f;
        return true;
    }

    [Header("Creeps Automaticos (so base central, Livre/Campanha)")]
    [Tooltip("Segundos entre um soldadinho automatico e outro.")]
    public float intervaloCreep = 12f;
    [Tooltip("Teto de creeps vivos por lado (desempenho no Xbox).")]
    public int maxCreepsVivosPorLado = 6;
    private float cronometroCreep = 0f;

    // Clone de posto (Posto_Extra_ dos 5 neutros / portal da
    // Sobrevivencia): o Instantiate copia o visual ja montado do
    // modelo -- modelo, adornos, anel, barra de vida e fumaca --
    // com referencias e materiais compartilhados com a base
    // original. Era o bug da foto 25/12 20:03: base neutra com
    // a cupula metade amarela (anel/material do original vazando
    // no clone) e nivel/fila herdados. Aqui o clone nasce limpo:
    // apaga o visual copiado e zera o estado; o Start dele
    // remonta tudo proprio (GarantirVisualBase3D + barra + fumaca).
    public void PrepararClonePosto()
    {
        // TODOS os filhos saem (25/12 21:43, "2 bases neutras
        // ainda ruins em todos os mapas"): a lista de prefixos
        // deixava passar qualquer filho fora dela (pad, luz ou
        // peca solta da cena) e o clone nascia diferente dos
        // postos originais. Clone limpo nao tem filho nenhum:
        // o Start remonta modelo, adornos, pad, anel, barra e
        // fumaca do zero, igual a um posto da cena.
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);
        giroFrenteGraus = 0f;
        anelCapturaPosto = null;
        mrAnelCapturaPosto = null;
        corAnelCapturaAplicada = Color.clear;
        FumacaDanoOrbit fumaca = GetComponentInChildren<FumacaDanoOrbit>(true);
        if (fumaca != null) DestroyImmediate(fumaca);
        visualBaseInstanciado = false;
        visualCasinha = null;
        visualCasinhaEhModelo = false;
        escalaVisualCasinhaBase = Vector3.one;
        modeloBaseAtual = null;
        modeloBaseAtualEhPersonagem = false;
        giroModeloBaseAtual = float.NaN;
        escalaMundoVisual = 0f;
        escalaMundoVisualEixos = Vector3.zero;
        nivelBase = 1;
        construindoTropa = false;
        filaEsperaConstrucao.Clear();
        tropasProntasNaBase.Clear();
        defensoresVivos.Clear();
        ReiniciarCronometrosPartida();
    }

    void Start()
    {
        GarantirVisualBase3D();
        AtualizarStatusPorNivel();
        BarraVida3D.GarantirBarraNoObjeto(gameObject);
        // Fumaça contínua quando a base está quase caindo (< 30% de vida).
        // Clone (portal do modo Sobrevivência): o componente e o emissor vêm junto
        // na cópia, mas a função de percentual de vida não; sem limpar, o
        // GarantirFumacaDano veria o componente e não religaria a fumaça
        // nesta base. Limpa a cópia e cria uma ligada a esta vida.
        FumacaDanoOrbit fumacaCopiada =
            GetComponentInChildren<FumacaDanoOrbit>(true);
        if (fumacaCopiada != null)
        {
            // Imediato: com Destroy comum o componente ainda existiria
            // neste quadro e o Garantir abaixo desistiria de criar.
            Transform emissorCopiado = fumacaCopiada.transform.Find(
                "Efeito_FumacaDano");
            if (emissorCopiado == null)
                emissorCopiado = transform.Find("Efeito_FumacaDano");
            if (emissorCopiado != null) DestroyImmediate(emissorCopiado.gameObject);
            DestroyImmediate(fumacaCopiada);
        }
        // Emissor pendurado nos adornos (alinhados ao mundo, escala 1):
        // filho direto da raiz, o offset herdaria o giro/escala 10x da
        // cena e a fumaça nasceria longe e gigante. Sem adornos (não
        // deveria acontecer), cai na raiz com offset compensado.
        Transform adornos = transform.Find("Adornos_Base");
        if (adornos != null)
        {
            EfeitosOrbit.GarantirFumacaDano(adornos.gameObject,
                () => vidaMaxima > 0f ? vidaAtual / vidaMaxima : 1f,
                new Vector3(0f, ehBaseCentral ? 3.9f : 3.0f, 0f),
                ehBaseCentral ? 1.7f : 1.25f);
        }
        else
        {
            EfeitosOrbit.GarantirFumacaDano(gameObject,
                () => vidaMaxima > 0f ? vidaAtual / vidaMaxima : 1f,
                transform.InverseTransformVector(
                    Vector3.up * (ehBaseCentral ? 3.4f : 2.6f)),
                ehBaseCentral ? 1.7f : 1.25f);
        }
    }

    // Zera os cronômetros e a última encomenda ao montar uma
    // partida nova (a base é reusada entre partidas): sem isto
    // o primeiro creep/torre podia sair no primeiro segundo
    // (cronômetro herdado do fim da partida anterior, de um
    // lado só) e o [R3] repetia a tropa da partida passada.
    public void ReiniciarCronometrosPartida()
    {
        cronometroSemDano = 0f;
        cronometroEfeitoCura = 0f;
        cronometroFeixeLider = 0f;
        cronometroTorre = 0f;
        cronometroCreep = 0f;
        ultimaTropaEncomendada = null;
        // Fila automatica nao atravessa partida: comeca desligada
        // para nao gastar a energia inicial sem o jogador pedir.
        tropasFilaAutomatica.Clear();
        cronometroFilaAutomatica = 0f;
        indiceFilaAutomatica = 0;
        tempoConstrucaoRestante = 0f;
        tempoConstrucaoTotal = 1f;
        // Captura por infantaria nao atravessa partida (nem
        // vaza para o clone-portal da Sobrevivencia, que
        // passa por este mesmo reset).
        postoNeutralizado = false;
        donoAntesNeutralizacao = Dono.Neutro;
        ladoCapturando = Dono.Neutro;
        progressoCaptura = 0f;
        capturaContestada = false;
        postoRecuperando = false;
        infantariaJogadorNoRaioCaptura = 0;
        infantariaInimigoNoRaioCaptura = 0;
        tempoSemProgressoCaptura = 0f;
        cronometroContagemCaptura = 0f;
        EsconderAnelCapturaPosto();
    }

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.JogoEstaAtivo()) return;

        // 1. Regeneração da própria Base Central após 10 segundos sem sofrer dano
        if (ehBaseCentral && dono != Dono.Neutro && vidaAtual < vidaMaxima && vidaAtual > 0f)
        {
            cronometroSemDano += Time.deltaTime;
            if (cronometroSemDano >= tempoSemDanoParaCurar)
            {
                vidaAtual = Mathf.Min(vidaMaxima, vidaAtual + taxaCuraPorSegundo * Time.deltaTime);
                cronometroEfeitoCura += Time.deltaTime;
                if (cronometroEfeitoCura >= 1.2f)
                {
                    cronometroEfeitoCura = 0f;
                    OndaVisual.CriarOnda(transform.position + Vector3.up * 0.5f, Color.green, 5.5f, 0.35f);
                }
            }
        }

        // 2. Estacao de cura: base central (forte) e casinha dominada
        // (mais fraca), com feixe verde. So comeca apos alguns
        // segundos sem dano, para nao virar invencibilidade.
        if (dono != Dono.Neutro)
        {
            CurarLiderEmCimaDaBase();
        }

        // 3. Processa construção atual e puxa automaticamente a próxima da fila de espera (até 5 espaços)
        if (dono == Dono.Jogador && ehBaseCentral)
        {
            if (construindoTropa && tropaEmConstrucao != null)
            {
                tempoConstrucaoRestante -= Time.deltaTime;
                if (tempoConstrucaoRestante <= 0f)
                {
                    if (tropasProntasNaBase.Count < MAX_TROPAS_PRONTAS)
                    {
                        tropasProntasNaBase.Add(tropaEmConstrucao);
                        // Conquista/progresso: construção do
                        // jogador concluída (cancelada e creep
                        // automático não passam por aqui).
                        ProgressoOrbit.RegistrarTropaCriada();
                        OndaVisual.CriarOnda(transform.position + Vector3.up, Color.green, 5f, 0.45f);
                        // Tropa pronta esperando na base: ding próprio,
                        // diferente do som de encomendar (Compra).
                        SonsOrbit.Tocar(SonsOrbit.Som.TropaPronta, 0.6f);
                        construindoTropa = false;
                        tropaEmConstrucao = null;
                    }
                    else
                    {
                        tempoConstrucaoRestante = 0f;
                    }
                }
            }

            if (!construindoTropa && filaEsperaConstrucao.Count > 0 && tropasProntasNaBase.Count < MAX_TROPAS_PRONTAS)
            {
                DadosTropaCatalogo proxima = filaEsperaConstrucao[0];
                filaEsperaConstrucao.RemoveAt(0);
                IniciarProducaoImediata(proxima);
            }

            // Fila automatica: 1 encomenda por tick, rodizio entre
            // os cards ligados. EncomendarConstrucaoTropa ja barra
            // sem energia / sem vaga (teto de 5) / no limite de
            // manutencao, entao ela so espera o proximo tick --
            // sem travar, sem som de negado, sem plaquinha de
            // aviso e sem gastar o que nao tem. Quando uma vaga
            // libera (morte/reciclar/posto/gerador), encomenda.
            if (tropasFilaAutomatica.Count > 0)
            {
                cronometroFilaAutomatica -= Time.deltaTime;
                if (cronometroFilaAutomatica <= 0f)
                {
                    cronometroFilaAutomatica = 0.35f;
                    int totalAuto = tropasFilaAutomatica.Count;
                    for (int tentativa = 0; tentativa < totalAuto;
                        tentativa++)
                    {
                        int idx = (indiceFilaAutomatica + tentativa)
                            % totalAuto;
                        DadosTropaCatalogo auto =
                            tropasFilaAutomatica[idx];
                        if (auto != null &&
                            EncomendarConstrucaoTropa(auto, false))
                        {
                            indiceFilaAutomatica =
                                (idx + 1) % totalAuto;
                            break;
                        }
                    }
                }
            }
        }

        // 4. Defesa automática da torre da base. Na
        // Sobrevivência o portal de invasão (posto inimigo
        // invulnerável) não atira: era uma torre que o jogador
        // não podia derrubar guardando o ponto de nascimento.
        cronometroTorre += Time.deltaTime;
        bool portalSobrevivencia =
            GameManager.modoSelecionado ==
                GameManager.ModoJogo.Sobrevivencia && !ehBaseCentral;
        if (dono != Dono.Neutro && !portalSobrevivencia &&
            cronometroTorre >= cadenciaTorre)
        {
            AtirarEmInimigoProximo();
        }

        // 4b. Posto neutralizado/em disputa: conta a
        // infantaria no raio, anda/pausa/decai o progresso,
        // completa a captura ou se recupera neutro. Roda
        // antes do retorno da Sobrevivencia so por seguranca
        // (la posto e portal e nunca neutraliza; o metodo
        // desliga o estado se ele aparecer la).
        if (postoNeutralizado)
            AtualizarCapturaPosto();

        // 5. Creeps automaticos (estilo AirMech): so a base central
        // de cada lado solta soldadinhos, sem custo, que marcham
        // sozinhos para a casinha mais proxima. Antes TODA base
        // dominada soltava uma tropa a cada 8 s sem teto nenhum
        // (risco de desempenho no Xbox e enxame sem controle).
        // No modo Sobrevivência nao entra: la o desafio sao as ondas e a
        // defesa montada pelo jogador.
        if (GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia)
            return;

        if (ehBaseCentral && dono != Dono.Neutro)
        {
            cronometroCreep += Time.deltaTime;
            if (cronometroCreep >= intervaloCreep)
            {
                cronometroCreep = 0f;
                if (ContarCreepsVivosDoLado() < maxCreepsVivosPorLado)
                    SpawnarCreepAutomatico();
            }
        }
    }

    private void IniciarProducaoImediata(DadosTropaCatalogo dadosTropa)
    {
        tropaEmConstrucao = dadosTropa;
        tempoConstrucaoTotal = Mathf.Max(1f, dadosTropa.tempoConstrucao);
        tempoConstrucaoRestante = tempoConstrucaoTotal;
        construindoTropa = true;
    }

    // registrarUltima=false e a fila automatica: ela nao pode
    // trocar a tropa que o [R3]/[V] repete (escolha do jogador)
    // e espera CALADA quando nao da (sem energia, sem vaga ou
    // no limite de manutencao). registrarUltima=true e comando
    // manual (card, [D-pad cima]/[Z], [R3]/[V] repetir): todos
    // passam por aqui, entao o limite de manutencao vale para
    // todos de uma vez, com som de negado + plaquinha do HUD.
    public bool EncomendarConstrucaoTropa(DadosTropaCatalogo dadosTropa,
        bool registrarUltima = true)
    {
        if (dadosTropa == null) return false;

        int emProducaoOuFila = (construindoTropa ? 1 : 0) + filaEsperaConstrucao.Count;
        int totalOcupado = emProducaoOuFila + tropasProntasNaBase.Count;

        if (emProducaoOuFila >= (1 + MAX_FILA_ESPERA)) return false;
        if (totalOcupado >= MAX_TROPAS_PRONTAS) return false;

        // Limite de manutencao (upkeep): unidade movel nova so
        // com vaga no teto (conta vivas + embarcadas + prontas
        // + construindo + fila; ver GameManager.TetoManutencao).
        // Estrutura fixa (Torre/Gerador) nao conta e sempre pode
        // encomendar -- e assim que se aumenta o teto no limite.
        // Recusa manual: som de negado aqui (o [D-pad cima]/[R3]
        // tambem toca o dele, mas a trava de repeticao do
        // SonsOrbit suprime o segundo no mesmo instante; o
        // clique no card, que so fazia som de clique, ganha o
        // negado) + aviso curto na plaquinha padrao do HUD.
        // Fila automatica: retorna false sem som nem aviso e
        // tenta de novo no proximo tick, igual a sem energia.
        if (!TropaController.EhEstruturaDoTipo(dadosTropa.id) &&
            GameManager.Instance != null &&
            !GameManager.Instance.CabeUnidadeMovel(dono))
        {
            if (registrarUltima)
            {
                SonsOrbit.Tocar(SonsOrbit.Som.Negado, 0.5f);
                GameManager.Instance.ContagemManutencao(dono,
                    out int usadas, out int teto);
                GameManager.Instance.RegistrarAvisoLimiteManutencao(
                    usadas, teto);
            }
            return false;
        }

        if (GameManager.Instance.recursosJogador < dadosTropa.custoEnergiaPartida)
            return false;

        GameManager.Instance.recursosJogador -= dadosTropa.custoEnergiaPartida;

        if (!construindoTropa)
            IniciarProducaoImediata(dadosTropa);
        else
            filaEsperaConstrucao.Add(dadosTropa);

        if (registrarUltima)
            ultimaTropaEncomendada = dadosTropa;
        return true;
    }

    // Cancela a ultima encomenda (segurar [R3] / [Backspace]):
    // primeiro a ultima da fila de espera; se a fila estiver vazia,
    // a que esta construindo. Devolve a energia inteira nos dois
    // casos. Tropas ja prontas na base nao sao cancelaveis.
    public bool CancelarUltimaConstrucao()
    {
        DadosTropaCatalogo cancelada = null;

        if (filaEsperaConstrucao.Count > 0)
        {
            int ultimo = filaEsperaConstrucao.Count - 1;
            cancelada = filaEsperaConstrucao[ultimo];
            filaEsperaConstrucao.RemoveAt(ultimo);
        }
        else if (construindoTropa && tropaEmConstrucao != null)
        {
            cancelada = tropaEmConstrucao;
            construindoTropa = false;
            tropaEmConstrucao = null;
            tempoConstrucaoRestante = 0f;
        }

        if (cancelada == null) return false;

        // Cancelamento manual vale: desliga a fila automatica
        // daquela tropa, senao o tick seguinte reencomendava a
        // mesma e o reembolso virava encenacao. Os outros cards
        // ligados continuam como estao.
        for (int i = tropasFilaAutomatica.Count - 1; i >= 0; i--)
            if (tropasFilaAutomatica[i] != null &&
                tropasFilaAutomatica[i].id == cancelada.id)
                tropasFilaAutomatica.RemoveAt(i);

        if (GameManager.Instance != null)
            GameManager.Instance.recursosJogador += cancelada.custoEnergiaPartida;
        return true;
    }

    public TropaController RetirarTropaProntaDaBase()
    {
        if (tropasProntasNaBase.Count == 0) return null;

        DadosTropaCatalogo pronta = tropasProntasNaBase[0];
        tropasProntasNaBase.RemoveAt(0);

        GameObject obj = CriarObjetoTropa(pronta, transform.position + Vector3.up * 0.5f);
        if (obj == null) return null;

        TropaController tc = obj.GetComponent<TropaController>();
        if (tc != null && GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia)
            tc.ordemAtual = TropaController.OrdemTropa.Defender;

        return tc;
    }

    private void CurarLiderEmCimaDaBase()
    {
        cronometroFeixeLider += Time.deltaTime;
        float taxa = ehBaseCentral ? curaLiderPorSegundo : curaPostoPorSegundo;

        if (dono == Dono.Jogador)
        {
            LiderController liderJog = RegistroOrbit.Lider;
            if (liderJog == null || liderJog.estaMorto) return;
            if (liderJog.SegundosSemDano < segundosSemDanoParaCurarLider) return;

            float dist = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(liderJog.transform.position.x, liderJog.transform.position.z));
            if (dist > raioCuraLider) return;

            bool curouAlgo = false;
            if (liderJog.vidaAtual < liderJog.vidaMaxima)
            {
                liderJog.vidaAtual = Mathf.Min(liderJog.vidaMaxima, liderJog.vidaAtual + taxa * Time.deltaTime);
                curouAlgo = true;
            }

            // Tropas embarcadas tambem se recuperam sobre o posto.
            foreach (TropaController t in liderJog.tropasCarregadas)
            {
                if (t != null && t.vidaAtual < t.vidaMaxima)
                {
                    t.vidaAtual = Mathf.Min(t.vidaMaxima,
                        t.vidaAtual + curaTropaCarregadaPorSegundo * Time.deltaTime);
                    curouAlgo = true;
                }
            }

            if (curouAlgo && cronometroFeixeLider >= 0.18f)
            {
                cronometroFeixeLider = 0f;
                FeixeCuraBase.Criar(transform.position + Vector3.up * 1.2f, liderJog.transform);
            }
        }
        else if (dono == Dono.Inimigo)
        {
            // A IA usa a mesma regra (ela ja recua para a central ao
            // ficar fraca; agora um posto dela no caminho tambem cura,
            // na taxa menor). Sem tropas carregadas: a IA nao embarca.
            InimigoIA liderIni = RegistroOrbit.Inimigo;
            if (liderIni == null || liderIni.estaMorto || !liderIni.gameObject.activeInHierarchy) return;
            if (liderIni.SegundosSemDano < segundosSemDanoParaCurarLider) return;
            if (liderIni.vidaAtual >= liderIni.vidaMaxima) return;

            float dist = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(liderIni.transform.position.x, liderIni.transform.position.z));
            if (dist > raioCuraLider) return;

            liderIni.vidaAtual = Mathf.Min(liderIni.vidaMaxima, liderIni.vidaAtual + taxa * Time.deltaTime);
            if (cronometroFeixeLider >= 0.18f)
            {
                cronometroFeixeLider = 0f;
                FeixeCuraBase.Criar(transform.position + Vector3.up * 1.2f, liderIni.transform);
            }
        }
    }

    private int ContarCreepsVivosDoLado()
    {
        int total = 0;
        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t != null && t.ehCreepAutomatico && t.dono == dono)
                total++;
        }
        return total;
    }

    // Soldadinho automatico da base central: tropa leve do catalogo
    // (tipo 0) um pouco mais fraca que a comprada, cor da faccao
    // clareada para distinguir, ordem Avancar fixa (marcha para a
    // casinha neutra/inimiga mais proxima pelo comportamento que a
    // tropa ja tem). Nao custa energia, nao entra na fila e nao
    // obedece as ordens nem o embarque do jogador.
    private void SpawnarCreepAutomatico()
    {
        DadosTropaCatalogo dados = null;
        if (PerfilManager.Instance != null && PerfilManager.Instance.catalogoTropas.Count > 0)
            dados = PerfilManager.Instance.catalogoTropas[0];

        Vector3 offset = new Vector3(Random.Range(-1.8f, 1.8f), 0.5f, Random.Range(-1.8f, 1.8f));
        GameObject obj = CriarObjetoTropa(dados, transform.position + offset);
        if (obj == null) return;

        TropaController tc = obj.GetComponent<TropaController>();
        if (tc == null) return;

        tc.ehCreepAutomatico = true;
        tc.ordemAtual = TropaController.OrdemTropa.Avancar;
        tc.vidaMaxima *= 0.8f;
        tc.vidaAtual = tc.vidaMaxima;
        tc.dano *= 0.8f;
        tc.corFaccao = Color.Lerp(tc.corFaccao, Color.white, 0.35f);
        obj.name = "CreepAutomatico_" + dono;
        OndaVisual.CriarOnda(transform.position + Vector3.up * 0.5f,
            tc.corFaccao, 3.5f, 0.3f);
    }

    public void CriarDefensoresNeutros(int quantidade = 4)
    {
        for (int i = defensoresVivos.Count - 1; i >= 0; i--)
        {
            if (defensoresVivos[i] != null)
                Destroy(defensoresVivos[i].gameObject);
        }
        defensoresVivos.Clear();

        if (dono != Dono.Neutro || ehBaseCentral) return;

        // Fora dos cantos do pad (foto 25/12 21:43: as torres
        // nasciam em cima do disco amarelo, grudadas na cupula
        // e nos pilares do pad). A 3,15 m elas assentam no chao
        // ao redor da fundacao, lendo como defesa do posto.
        Vector3[] pontas = new Vector3[]
        {
            new Vector3(-3.15f, 0.5f,  3.15f),
            new Vector3( 3.15f, 0.5f,  3.15f),
            new Vector3(-3.15f, 0.5f, -3.15f),
            new Vector3( 3.15f, 0.5f, -3.15f)
        };

        int total = Mathf.Clamp(quantidade, 1, 4);
        for (int i = 0; i < total; i++)
        {
            Vector3 posGuarda = transform.position + pontas[i];
            posGuarda.y = MapaTerrenoOrbit.AlturaSolo(posGuarda) + 0.85f;

            GameObject objGuarda = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            objGuarda.name = "GuardaNeutro_" + gameObject.name + "_" + (i + 1);
            objGuarda.transform.position = posGuarda;
            objGuarda.transform.localScale = new Vector3(0.85f, 0.85f, 0.85f);

            MeshRenderer mr = objGuarda.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                if (matNeutro != null) mr.sharedMaterial = matNeutro;
                mr.material.color = new Color(1f, 0.85f, 0.1f);
            }

            GuardaNeutro gn = objGuarda.AddComponent<GuardaNeutro>();
            gn.vidaMaxima = 95f;
            gn.dano = 14f;
            gn.alcance = 8.5f;
            gn.baseOrigem = this;
            // Visual de tropa (Soldado/Atirador alternados) na cor neutra.
            gn.tipoVisual = (i % 2 == 0) ? 0 : 1;
            gn.corFaccao = new Color(1f, 0.85f, 0.1f);

            BarraVida3D.GarantirBarraNoObjeto(objGuarda);
            defensoresVivos.Add(gn);
        }
    }

    // Devolve a tropa criada (quem nao precisa ignora): a IA
    // usa p/ posicionar a estrutura fixa que acabou de comprar.
    public TropaController SpawnarUnidadePorTipo(int tipoIndex)
    {
        DadosTropaCatalogo dados = null;
        if (PerfilManager.Instance != null && tipoIndex >= 0 && tipoIndex < PerfilManager.Instance.catalogoTropas.Count)
            dados = PerfilManager.Instance.catalogoTropas[tipoIndex];

        Vector3 offset = new Vector3(Random.Range(-1.8f, 1.8f), 0.5f, Random.Range(-1.8f, 1.8f));
        GameObject obj = CriarObjetoTropa(dados, transform.position + offset);
        // Onda da Sobrevivência: quem nasce no portal MARCHA para
        // atacar a central do jogador, sem depender da ordem que
        // veio serializada no prefab/clone (foto 23/12: inimigos
        // da onda não vinham atacar -- ordem Defender/embarcada
        // herdada deixava a horda parada no portal). Objetivo
        // explícito na central do jogador; o Médico segue a
        // horda pelo caminho de suporte dele.
        TropaController tc = obj != null
            ? obj.GetComponent<TropaController>() : null;
        if (tc != null && dono == Dono.Inimigo &&
            GameManager.modoSelecionado ==
                GameManager.ModoJogo.Sobrevivencia)
        {
            tc.ordemAtual = TropaController.OrdemTropa.Avancar;
            tc.sendoCarregada = false;
            if (GameManager.Instance != null &&
                GameManager.Instance.todasAsBases != null)
            {
                foreach (BaseController b in
                    GameManager.Instance.todasAsBases)
                {
                    if (b != null && b.ehBaseCentral &&
                        b.dono == Dono.Jogador &&
                        b.gameObject.activeInHierarchy)
                    {
                        tc.baseObjetivoIA = b;
                        break;
                    }
                }
            }
        }
        return tc;
    }

    private GameObject CriarObjetoTropa(DadosTropaCatalogo dados, Vector3 posicaoSpawn)
    {
        GameObject obj = null;

        if (dados != null && prefabsSoldados3D != null && dados.id >= 0 && dados.id < prefabsSoldados3D.Length && prefabsSoldados3D[dados.id] != null)
        {
            obj = Instantiate(prefabsSoldados3D[dados.id], posicaoSpawn, Quaternion.identity);
        }
        else if (prefabTropa != null)
        {
            obj = Instantiate(prefabTropa, posicaoSpawn, Quaternion.identity);
        }
        else
        {
            TropaController modelo = FindFirstObjectByType<TropaController>();
            if (modelo != null)
                obj = Instantiate(modelo.gameObject, posicaoSpawn, Quaternion.identity);
            else
            {
                obj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                obj.transform.position = posicaoSpawn;
                obj.AddComponent<TropaController>();
            }
        }

        if (obj == null) return null;

        TropaController tc = obj.GetComponent<TropaController>();
        if (tc == null) tc = obj.AddComponent<TropaController>();

        tc.dono = dono;
        // Estado limpo ao nascer: prefab do Inspector ou clone de
        // outra tropa pode trazer ordem Defender/Seguir, embarque
        // ou objetivo da IA serializados -- herdados, a tropa
        // nova ficava parada (Defender no ponto de nascimento) ou
        // nem atualizava (sendoCarregada). Quem tem ordem própria
        // define DEPOIS daqui: creep (Avancar), tropa pronta na
        // Sobrevivencia (Defender) e ordens do comandante.
        tc.ordemAtual = TropaController.OrdemTropa.Avancar;
        tc.sendoCarregada = false;
        tc.ehCreepAutomatico = false;
        tc.baseObjetivoIA = null;
        // Estrutura fixa nasce em Defender (o lugar dela e onde
        // for solta; ordem nenhuma a move de qualquer forma).
        if (dados != null &&
            TropaController.EhEstruturaDoTipo(dados.id))
            tc.ordemAtual = TropaController.OrdemTropa.Defender;
        if (dados != null)
        {
            tc.vidaMaxima = dados.vidaBase * (1f + (nivelBase - 1) * 0.15f);
            tc.vidaAtual = tc.vidaMaxima;
            tc.dano = dados.danoBase * (1f + (nivelBase - 1) * 0.15f);
            tc.velocidade = dados.velocidade;
            tc.alcanceAtaque = dados.alcance;
            tc.cadenciaAtaque = dados.cadencia;
            obj.transform.localScale = dados.escala;
            tc.tipoTropa = dados.id;
        }

        Color corAlvo = CorFaccao(dono);
        tc.corFaccao = corAlvo;

        bool nasceuDePrefabDoInspector = dados != null && prefabsSoldados3D != null &&
            dados.id >= 0 && dados.id < prefabsSoldados3D.Length &&
            prefabsSoldados3D[dados.id] != null;
        tc.visualExterno = nasceuDePrefabDoInspector;

        if (nasceuDePrefabDoInspector)
        {
            // Prefab do Inspector: respeita o modelo/textura dele, só com um
            // tingimento suave da facção (antes trocava o material inteiro).
            ModeloOrbit.Tingir(obj, corAlvo, 0.35f);
        }
        // Sem prefab do Inspector, o Start da tropa monta o visual próprio
        // do tipo (FBX de Resources ou forma composta) já na cor da facção.

        BarraVida3D.GarantirBarraNoObjeto(obj);
        return obj;
    }

    private void AtirarEmInimigoProximo()
    {
        float raioAtual = ehBaseCentral ? alcanceTorre : (alcanceTorre * 0.8f);
        float menorDist = raioAtual;
        Transform alvoAlvo = null;

        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null || t.dono == dono || t.sendoCarregada) continue;
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(t.transform.position.x, t.transform.position.z));
            if (d < menorDist)
            {
                menorDist = d;
                alvoAlvo = t.transform;
            }
        }

        if (alvoAlvo == null)
        {
            foreach (GuardaNeutro g in RegistroOrbit.Guardas)
            {
                if (g == null) continue;
                float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(g.transform.position.x, g.transform.position.z));
                if (d < menorDist)
                {
                    menorDist = d;
                    alvoAlvo = g.transform;
                }
            }
        }

        // Balanceamento 22/12: torre +50% por nível (antes dobrava
        // e triplicava: central nível 3 = 135 a cada 1,1 s, matava
        // quase toda tropa num tiro só). Central 45/67,5/90,
        // posto 18/27/36.
        float danoDisparo = (ehBaseCentral ? danoTorreBaseCentral : danoTorrePosto)
            * (1f + (Mathf.Clamp(nivelBase, 1, 3) - 1) * 0.5f);
        Vector3 origem = transform.position + Vector3.up * 0.9f;

        if (alvoAlvo != null)
        {
            cronometroTorre = 0f;
            DispararRaioOuProjetil(origem, alvoAlvo.position, danoDisparo);
            return;
        }

        if (ehBaseCentral)
        {
            if (dono == Dono.Inimigo)
            {
                LiderController liderJog = RegistroOrbit.Lider;
                if (liderJog != null && !liderJog.estaVoando && !liderJog.estaMorto)
                {
                    float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(liderJog.transform.position.x, liderJog.transform.position.z));
                    if (d <= raioAtual)
                    {
                        cronometroTorre = 0f;
                        DispararRaioOuProjetil(origem, liderJog.transform.position, danoDisparo);
                        return;
                    }
                }
            }
            else if (dono == Dono.Jogador)
            {
                InimigoIA liderIni = RegistroOrbit.Inimigo;
                // Pousado de verdade (antes era y <= 2,5: voando
                // baixo sobre a cratera do Mapa 5 ele tomava tiro
                // de torre no ar, diferente do líder do jogador).
                if (liderIni != null && liderIni.gameObject.activeInHierarchy && !liderIni.estaVoando && !liderIni.estaMorto)
                {
                    float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(liderIni.transform.position.x, liderIni.transform.position.z));
                    if (d <= raioAtual)
                    {
                        cronometroTorre = 0f;
                        DispararRaioOuProjetil(origem, liderIni.transform.position, danoDisparo);
                        return;
                    }
                }
            }
        }

        // Sem alvo: reavalia em 0,25 s em vez de varrer todas as
        // tropas/guardas a cada quadro (o cronômetro ficava
        // vencido e cada base repetia a varredura inteira por
        // quadro até alguém entrar no alcance — peso no Xbox).
        cronometroTorre = Mathf.Max(0f, cadenciaTorre - 0.25f);
    }

    private void DispararRaioOuProjetil(Vector3 origem, Vector3 destino, float danoProj)
    {
        Vector3 dir = (new Vector3(destino.x, origem.y, destino.z) - origem).normalized;
        Color corRaio = CorFaccao(dono);

        OndaVisual.CriarOnda(origem, corRaio, ehBaseCentral ? 4.5f : 2.8f, 0.25f);
        EfeitosOrbit.Faiscas(origem + dir * 0.8f, corRaio, ehBaseCentral ? 10 : 7);
        // Torre com zap de energia próprio: a da base central é mais
        // longa e grave que a do posto (antes era o tiro pesado genérico).
        SonsOrbit.TocarPosicional(ehBaseCentral
            ? SonsOrbit.Som.TiroTorreCentral : SonsOrbit.Som.TiroTorre,
            ehBaseCentral ? 0.42f : 0.30f, origem);

        // Projétil reusado do pool (antes Instantiate/CreatePrimitive +
        // Destroy a cada disparo da torre). Velocidade 32 aplicada a
        // cada tiro, como antes; ao reusar, o pool restaura o padrão da
        // origem antes de configurar, então não vaza para outro atirador.
        Projetil p = prefabProjetil != null
            ? Projetil.ObterPrefab(prefabProjetil, origem,
                                   Quaternion.LookRotation(dir))
            : Projetil.ObterEsfera(origem, Quaternion.LookRotation(dir),
                                   ehBaseCentral ? 0.55f : 0.35f);
        p.dono = dono;
        p.dano = danoProj;
        p.velocidade = 32f;
        p.direcao = dir;
        p.tiroAereo = false;
        p.Ativar();
    }

    public void ReceberDano(float quantia, Dono atacante)
    {
        if (atacante == dono) return;
        // Posto neutralizado/em disputa e invulneravel: quem
        // decide e a infantaria no anel, nao tiro a mais (o
        // Projetil tambem pula o posto neutralizado, entao o
        // tiro atravessa e pode acertar quem captura atras).
        if (postoNeutralizado) return;
        // Portal da Sobrevivencia intocado (defesa extra: o
        // Projetil ja pula posto nao-central nesse modo).
        if (!ehBaseCentral && GameManager.modoSelecionado ==
                GameManager.ModoJogo.Sobrevivencia)
            return;
        // Central já caída: tiros seguintes na câmera lenta do
        // golpe final não repetem explosão/som/tremer.
        if (ehBaseCentral && vidaAtual <= 0f) return;

        cronometroSemDano = 0f;

        // Alerta "base sob ataque" (banner + minimapa + seta na borda).
        if (dono == Dono.Jogador && GameManager.Instance != null)
            GameManager.Instance.RegistrarBaseSobAtaque(this);

        bool estavaViva = vidaAtual > 0f;
        vidaAtual -= quantia;
        if (vidaAtual <= 0f)
        {
            if (ehBaseCentral)
            {
                // Conquista: central inimiga derrubada pelo
                // jogador conta uma vez (antes de o GameManager
                // fechar a partida e verificar as conquistas).
                if (estavaViva && dono == Dono.Inimigo &&
                    atacante == Dono.Jogador)
                    ProgressoOrbit.RegistrarBaseCentralDerrotada();
                vidaAtual = 0f;
                EfeitosOrbit.ExplosaoGrande(transform.position + Vector3.up * 1.5f);
                SonsOrbit.TocarPosicional(SonsOrbit.Som.ExplosaoGrande, 1f,
                    transform.position);
                CameraIsometrica.Tremer(0.6f);
                GameManager.Instance.BaseCentralDestruida(dono);
            }
            else
            {
                // Captura por infantaria: HP zerado so
                // NEUTRALIZA o posto (dono Neutro, em
                // disputa). Virar dono e o CompletarCapturaPosto,
                // com 2+ infantaria no anel por 4 s.
                NeutralizarPosto(atacante);
            }
        }
    }

    // HP do posto zerou: neutraliza (nao captura). Guarda o
    // dono de antes p/ conquista/aviso da captura completa,
    // volta ao nivel 1 (a evolucao era investimento de quem
    // perdeu o posto) e fica com HP baixo de exibicao.
    private void NeutralizarPosto(Dono atacante)
    {
        bool eraDoJogador = dono == Dono.Jogador;
        donoAntesNeutralizacao = dono;
        dono = Dono.Neutro;
        if (nivelBase > 1)
        {
            vidaMaxima = Mathf.Max(1f,
                vidaMaxima - 300f * (nivelBase - 1));
            nivelBase = 1;
        }
        vidaAtual = vidaMaxima * FracaoVidaNeutralizado;
        postoNeutralizado = true;
        ladoCapturando = Dono.Neutro;
        progressoCaptura = 0f;
        capturaContestada = false;
        postoRecuperando = false;
        infantariaJogadorNoRaioCaptura = 0;
        infantariaInimigoNoRaioCaptura = 0;
        tempoSemProgressoCaptura = 0f;
        cronometroContagemCaptura = 0f;
        AtualizarStatusPorNivel();
        AtualizarAnelCapturaPosto();
        if (GameManager.Instance != null)
            GameManager.Instance.LimparAlertaBase(this);

        Color corNeutra = CorFaccao(Dono.Neutro);
        EfeitosOrbit.Explosao(transform.position + Vector3.up * 1.2f,
            1.7f, corNeutra);
        EfeitosOrbit.AnelCaptura(transform.position, corNeutra, 7.5f);
        OndaVisual.CriarOnda(transform.position, corNeutra, 8f, 0.5f);

        if (eraDoJogador)
        {
            // Perdeu o posto p/ a disputa (inimigo ou guardas
            // retomando): alerta de perda + aviso de recaptura.
            SonsOrbit.Tocar(SonsOrbit.Som.AlertaPerda, 0.9f);
            CameraIsometrica.Tremer(0.3f);
            if (GameManager.Instance != null)
                GameManager.Instance.RegistrarAvisoCaptura(
                    "captura.neutralizadoPerdido", false);
        }
        else if (atacante == Dono.Jogador)
        {
            SonsOrbit.Tocar(SonsOrbit.Som.Explosao, 0.7f);
            if (GameManager.Instance != null)
                GameManager.Instance.RegistrarAvisoCaptura(
                    "captura.neutralizadoJogador", true);
        }
        else if (atacante == Dono.Inimigo)
        {
            SonsOrbit.Tocar(SonsOrbit.Som.Explosao, 0.5f);
            if (GameManager.Instance != null)
                GameManager.Instance.RegistrarAvisoCaptura(
                    "captura.neutralizadoInimigo", false);
        }
        else
        {
            // Guardas retomando posto do inimigo: sem aviso
            // (nao e ganho nem perda direta do jogador).
            SonsOrbit.Tocar(SonsOrbit.Som.Explosao, 0.5f);
        }
    }

    // Disputa do posto neutralizado, a cada quadro (contagem
    // de infantaria em tick de 0,15 s; progresso com o dt
    // real). Regras no bloco CAPTURA POR INFANTARIA acima.
    private void AtualizarCapturaPosto()
    {
        if (ehBaseCentral || GameManager.modoSelecionado ==
                GameManager.ModoJogo.Sobrevivencia)
        {
            // Seguranca: central/portal nunca ficam em disputa.
            postoNeutralizado = false;
            postoRecuperando = false;
            progressoCaptura = 0f;
            ladoCapturando = Dono.Neutro;
            EsconderAnelCapturaPosto();
            return;
        }

        float dt = Time.deltaTime;
        cronometroContagemCaptura -= dt;
        if (cronometroContagemCaptura <= 0f)
        {
            cronometroContagemCaptura = 0.15f;
            ContarInfantariaCaptura();
        }

        int jog = infantariaJogadorNoRaioCaptura;
        int ini = infantariaInimigoNoRaioCaptura;
        bool jogadorCaptura = jog >= InfantariaMinimaCaptura &&
            ini == 0;
        bool inimigoCaptura = ini >= InfantariaMinimaCaptura &&
            jog == 0;
        capturaContestada =
            (jog >= InfantariaMinimaCaptura && ini > 0) ||
            (ini >= InfantariaMinimaCaptura && jog > 0);

        if (jogadorCaptura || inimigoCaptura)
        {
            Dono lado = jogadorCaptura ? Dono.Jogador : Dono.Inimigo;
            if (ladoCapturando != lado)
            {
                // Progresso e do lado que capturou: trocar de
                // lado recomeca do zero (nao herda o do outro).
                ladoCapturando = lado;
                progressoCaptura = 0f;
            }
            tempoSemProgressoCaptura = 0f;
            postoRecuperando = false;
            progressoCaptura += dt / SegundosCapturaPosto;
            AtualizarAnelCapturaPosto();
            if (progressoCaptura >= 1f)
                CompletarCapturaPosto(lado);
            return;
        }

        // Ninguem capturando: contestado pausa sem decair;
        // sem contestacao, o progresso decai devagar.
        if (!capturaContestada && progressoCaptura > 0f)
        {
            progressoCaptura -= DecaimentoProgressoPorSegundo *
                dt / SegundosCapturaPosto;
            if (progressoCaptura <= 0f)
            {
                progressoCaptura = 0f;
                ladoCapturando = Dono.Neutro;
            }
        }

        tempoSemProgressoCaptura += dt;
        if (tempoSemProgressoCaptura >=
                SegundosSemCapturaParaRecuperar)
            postoRecuperando = true;
        if (postoRecuperando)
        {
            vidaAtual = Mathf.Min(vidaMaxima, vidaAtual +
                vidaMaxima * dt / SegundosRecuperacaoCompleta);
            if (vidaAtual >= vidaMaxima)
            {
                RecuperarPostoNeutro();
                return;
            }
        }
        AtualizarAnelCapturaPosto();
    }

    // Infantaria (ids 0/1/5/6/11, creep incluso) viva e no
    // chao dentro do raio, por lado. Laco por indice: a
    // lista nao muda aqui, mas o padrao seguro do projeto
    // (copia/indice ao matar/remover) fica mantido.
    private void ContarInfantariaCaptura()
    {
        int jog = 0;
        int ini = 0;
        float raio2 = RaioCapturaPosto * RaioCapturaPosto;
        float meuX = transform.position.x;
        float meuZ = transform.position.z;
        for (int i = 0; i < RegistroOrbit.Tropas.Count; i++)
        {
            TropaController t = RegistroOrbit.Tropas[i];
            if (t == null || t.sendoCarregada ||
                t.vidaAtual <= 0f || !t.EhInfantariaCaptura)
                continue;
            float dx = t.posicaoCache.x - meuX;
            float dz = t.posicaoCache.z - meuZ;
            if (dx * dx + dz * dz > raio2) continue;
            if (t.dono == Dono.Jogador) jog++;
            else if (t.dono == Dono.Inimigo) ini++;
        }
        infantariaJogadorNoRaioCaptura = jog;
        infantariaInimigoNoRaioCaptura = ini;
    }

    // Captura completa: vira do lado com HP parcial, efeitos
    // e conquista/renda como a captura antiga (renda e +4 de
    // manutencao voltam sozinhos com o dono novo).
    private void CompletarCapturaPosto(Dono novoDono)
    {
        Dono donoAntes = donoAntesNeutralizacao;
        dono = novoDono;
        postoNeutralizado = false;
        postoRecuperando = false;
        capturaContestada = false;
        progressoCaptura = 0f;
        ladoCapturando = Dono.Neutro;
        infantariaJogadorNoRaioCaptura = 0;
        infantariaInimigoNoRaioCaptura = 0;
        tempoSemProgressoCaptura = 0f;
        donoAntesNeutralizacao = Dono.Neutro;
        vidaAtual = vidaMaxima * FracaoVidaAoCapturar;
        EsconderAnelCapturaPosto();
        AtualizarStatusPorNivel();
        if (GameManager.Instance != null)
            GameManager.Instance.LimparAlertaBase(this);

        Color corOnda = CorFaccao(novoDono);
        EfeitosOrbit.Explosao(transform.position + Vector3.up * 1.2f,
            1.7f, corOnda);
        EfeitosOrbit.AnelCaptura(transform.position, corOnda, 7.5f);
        OndaVisual.CriarOnda(transform.position, corOnda, 8f, 0.5f);

        if (novoDono == Dono.Jogador)
        {
            SonsOrbit.Tocar(SonsOrbit.Som.Captura, 0.9f);
            // Conquista so aqui, pelo dono de antes da
            // neutralizacao. Recapturar o proprio posto (os
            // guardas tinham retomado) nao conta de novo.
            if (donoAntes != Dono.Jogador)
                ProgressoOrbit.RegistrarCapturaCasinha(
                    donoAntes == Dono.Neutro,
                    donoAntes == Dono.Inimigo);
            if (GameManager.Instance != null)
                GameManager.Instance.RegistrarAvisoCaptura(
                    "captura.dominado", true);
        }
        else if (donoAntes == Dono.Jogador)
        {
            SonsOrbit.Tocar(SonsOrbit.Som.AlertaPerda, 0.9f);
            CameraIsometrica.Tremer(0.3f);
            if (GameManager.Instance != null)
                GameManager.Instance.RegistrarAvisoCaptura(
                    "captura.perdido", false);
        }
        else
        {
            SonsOrbit.Tocar(SonsOrbit.Som.Explosao, 0.5f);
            if (GameManager.Instance != null)
                GameManager.Instance.RegistrarAvisoCaptura(
                    "captura.inimigoDominou", false);
        }
    }

    // Ninguem capturou a tempo: HP cheio de novo e o posto
    // volta a ser neutro normal (atacavel, sem dono, guardas
    // vivos continuam defendendo como antes).
    private void RecuperarPostoNeutro()
    {
        Dono donoAntes = donoAntesNeutralizacao;
        dono = Dono.Neutro;
        vidaAtual = vidaMaxima;
        postoNeutralizado = false;
        postoRecuperando = false;
        capturaContestada = false;
        progressoCaptura = 0f;
        ladoCapturando = Dono.Neutro;
        infantariaJogadorNoRaioCaptura = 0;
        infantariaInimigoNoRaioCaptura = 0;
        tempoSemProgressoCaptura = 0f;
        donoAntesNeutralizacao = Dono.Neutro;
        EsconderAnelCapturaPosto();
        AtualizarStatusPorNivel();
        Color corNeutra = CorFaccao(Dono.Neutro);
        EfeitosOrbit.AnelCaptura(transform.position, corNeutra, 6f);
        OndaVisual.CriarOnda(transform.position, corNeutra, 7f, 0.45f);
        if (donoAntes == Dono.Jogador)
        {
            SonsOrbit.Tocar(SonsOrbit.Som.AlertaPerda, 0.6f);
            if (GameManager.Instance != null)
                GameManager.Instance.RegistrarAvisoCaptura(
                    "captura.recuperado", false);
        }
    }

    // Disco translucido no chao marcando o raio de captura
    // (mesma compensacao de escala/giro do anel de faccao):
    // ambar sem ninguem, na cor do lado com mais infantaria
    // (ou do lado capturando), pulsando de leve. Alfa
    // quantizado p/ nao encher o cache de materiais.
    private void AtualizarAnelCapturaPosto()
    {
        if (!postoNeutralizado)
        {
            EsconderAnelCapturaPosto();
            return;
        }
        if (anelCapturaPosto == null)
        {
            Transform existente = transform.Find("AnelCapturaPosto");
            if (existente != null)
            {
                // Veio no clone: reaproveita, sem duplicar.
                anelCapturaPosto = existente.gameObject;
                mrAnelCapturaPosto =
                    existente.GetComponent<MeshRenderer>();
            }
            else
            {
                anelCapturaPosto = GameObject.CreatePrimitive(
                    PrimitiveType.Cylinder);
                anelCapturaPosto.name = "AnelCapturaPosto";
                Destroy(anelCapturaPosto.GetComponent<Collider>());
                anelCapturaPosto.transform.SetParent(transform, false);
                Vector3 compensacao =
                    ModeloOrbit.EscalaLocalParaMundo(
                        transform, Quaternion.identity, 1f);
                anelCapturaPosto.transform.localScale = new Vector3(
                    RaioCapturaPosto * 2f * compensacao.x,
                    0.06f * compensacao.y,
                    RaioCapturaPosto * 2f * compensacao.z);
                mrAnelCapturaPosto =
                    anelCapturaPosto.GetComponent<MeshRenderer>();
                if (mrAnelCapturaPosto != null)
                {
                    mrAnelCapturaPosto.shadowCastingMode =
                        UnityEngine.Rendering.ShadowCastingMode.Off;
                    mrAnelCapturaPosto.receiveShadows = false;
                }
            }
            corAnelCapturaAplicada = Color.clear;
        }
        if (!anelCapturaPosto.activeSelf)
            anelCapturaPosto.SetActive(true);
        anelCapturaPosto.transform.rotation = Quaternion.identity;
        anelCapturaPosto.transform.position =
            transform.position + Vector3.down * 0.36f;

        Dono corLado = ladoCapturando;
        if (corLado == Dono.Neutro)
        {
            if (infantariaJogadorNoRaioCaptura >
                    infantariaInimigoNoRaioCaptura)
                corLado = Dono.Jogador;
            else if (infantariaInimigoNoRaioCaptura >
                    infantariaJogadorNoRaioCaptura)
                corLado = Dono.Inimigo;
        }
        Color cor = CorFaccao(corLado);
        float alfa = OpcoesOrbit.reduzirClaroes
            ? 0.16f
            : 0.12f + 0.07f * (0.5f + 0.5f *
                Mathf.Sin(Time.time * 4f));
        alfa = Mathf.Round(alfa * 20f) / 20f;
        Color alvo = new Color(cor.r, cor.g, cor.b, alfa);
        if (mrAnelCapturaPosto != null &&
            corAnelCapturaAplicada != alvo)
        {
            mrAnelCapturaPosto.sharedMaterial =
                ModeloOrbit.MaterialTransparente(alvo);
            corAnelCapturaAplicada = alvo;
        }
    }

    private void EsconderAnelCapturaPosto()
    {
        if (anelCapturaPosto == null)
        {
            Transform existente = transform.Find("AnelCapturaPosto");
            if (existente != null)
            {
                anelCapturaPosto = existente.gameObject;
                mrAnelCapturaPosto =
                    existente.GetComponent<MeshRenderer>();
            }
        }
        if (anelCapturaPosto != null && anelCapturaPosto.activeSelf)
            anelCapturaPosto.SetActive(false);
        corAnelCapturaAplicada = Color.clear;
    }

    // Custo de evoluir do nível atual para o próximo. Um lugar só
    // (o LiderController usa o mesmo para o som de negado).
    // Balanceamento 22/12: 150/300 -> 200/400. Antes evoluir a
    // central se pagava em ~8 s só de renda extra (e ainda curava
    // a base inteira); era sempre a primeira compra da partida.
    public static int CustoEvolucao(int nivelAtual) => 200 * nivelAtual;

    public void EvoluirBase() => EvoluirBaseInterno(true);

    // A IA evolui a central dela com a energia dela (antes só o
    // jogador evoluía: em partida longa do Livre/Campanha a
    // renda/torre/vida do jogador snowballava sem resposta).
    public bool EvoluirBaseInimiga() => EvoluirBaseInterno(false);

    private bool EvoluirBaseInterno(bool doJogador)
    {
        if (nivelBase >= 3 || GameManager.Instance == null)
            return false;
        int custoUpgrade = CustoEvolucao(nivelBase);
        int recursos = doJogador
            ? GameManager.Instance.recursosJogador
            : GameManager.Instance.recursosInimigo;
        if (recursos >= custoUpgrade)
        {
            if (doJogador)
                GameManager.Instance.recursosJogador -= custoUpgrade;
            else
                GameManager.Instance.recursosInimigo -= custoUpgrade;
            nivelBase++;
            // +300 de vida máxima e cura só esse bônus (antes
            // +400 e vida cheia: evoluir com a base quase caindo
            // apagava todo o dano do ataque).
            vidaMaxima += 300f;
            vidaAtual = Mathf.Min(vidaMaxima, vidaAtual + 300f);
            AtualizarStatusPorNivel();
            // Conquista/progresso: evolução paga com sucesso
            // (só a do jogador conta; guarda por dono).
            if (dono == Dono.Jogador)
                ProgressoOrbit.RegistrarBaseEvoluida();
            if (doJogador)
                SonsOrbit.Tocar(SonsOrbit.Som.Compra, 0.8f);
            else
                SonsOrbit.TocarPosicional(SonsOrbit.Som.Compra,
                    0.45f, transform.position);
            EfeitosOrbit.AnelCaptura(transform.position, Color.yellow, 6f);
            OndaVisual.CriarOnda(transform.position, Color.yellow, 7f, 0.4f);
            return true;
        }
        return false;
    }

    // Modelo de base que esta base deve mostrar agora: a central do
    // jogador usa a base do personagem equipado
    // (bases/Base_<id>_<Nome>.fbx) se o arquivo existir; sem ele,
    // continua a Base_Central atual. Inimigo e postos não mudam.
    private string CaminhoModeloBaseDesejado(
        out float giroGraus, out bool ehBasePersonagem)
    {
        ehBasePersonagem = false;
        if (ehBaseCentral && dono == Dono.Jogador &&
            PerfilManager.Instance != null)
        {
            int liderId = PerfilManager.Instance.liderEquipadoId;
            string caminhoPersonagem =
                ModeloOrbit.CaminhoModeloBaseLider(liderId);
            if (caminhoPersonagem != null)
            {
                ehBasePersonagem = true;
                giroGraus = ModeloOrbit.AjusteGiro.GiroBase(liderId);
                return caminhoPersonagem;
            }
        }
        giroGraus = ehBaseCentral
            ? ModeloOrbit.AjusteGiro.BaseCentral
            : ModeloOrbit.AjusteGiro.Casinha;
        return ehBaseCentral
            ? "Modelos3D/Base_Central" : "Modelos3D/Base_Casinha";
    }

    // Visual da base, nesta ordem de prioridade:
    // 1) FBX do Edlu em Assets/Resources/Modelos3D/ (base do
    //    personagem equipado na central do jogador, se existir;
    //    senão Base_Central.fbx para a base central e
    //    Base_Casinha.fbx para os postos), alinhado sozinho;
    // 2) casinha composta por código (fallback bonito, nunca invisível).
    // (Limpeza 19/12: caminho antigo do bunker removido.)
    public void GarantirVisualBase3D()
    {
        if (visualBaseInstanciado)
        {
            // Trocou de personagem no lobby (ou o PerfilManager só
            // nasceu depois do primeiro plugue): se a base desejada
            // mudou, desmonta o visual e repluga o modelo certo.
            // Anel e adornos ficam (são reaproveitados abaixo).
            if (ehBaseCentral && dono == Dono.Jogador &&
                (visualCasinha == null ||
                 visualCasinha.transform.IsChildOf(transform)))
            {
                string caminhoDesejado = CaminhoModeloBaseDesejado(
                    out _, out bool personagemDesejado);
                if ((personagemDesejado || modeloBaseAtualEhPersonagem) &&
                    modeloBaseAtual != caminhoDesejado)
                {
                    if (visualCasinha != null)
                        DestroyImmediate(visualCasinha);
                    visualCasinha = null;
                    visualCasinhaEhModelo = false;
                    escalaVisualCasinhaBase = Vector3.one;
                    escalaMundoVisual = 0f;
                    escalaMundoVisualEixos = Vector3.zero;
                    modeloBaseAtual = null;
                    modeloBaseAtualEhPersonagem = false;
                    giroModeloBaseAtual = float.NaN;
                    visualBaseInstanciado = false;
                }
            }
        }

        if (visualBaseInstanciado)
        {
            // Base clonada (portal do modo Sobrevivência): as referências copiadas
            // apontam para o visual da base original. Reaponta para o
            // visual que veio junto no clone.
            if (visualCasinha != null && !visualCasinha.transform.IsChildOf(transform))
            {
                visualCasinha = null;
                string[] nomesVisuais =
                {
                    "Visual_Casinha_Padrao", "Modelo_Base_Casinha",
                    "Modelo_Base_Central", "Modelo_Base_Personagem"
                };
                foreach (string nomeVisual in nomesVisuais)
                {
                    Transform encontrado = transform.Find(nomeVisual);
                    if (encontrado != null)
                    {
                        visualCasinha = encontrado.gameObject;
                        escalaVisualCasinhaBase = encontrado.localScale;
                        break;
                    }
                }
            }
            // Adornos que vieram no clone: só realinha ao mundo na nova
            // posição/rotação da raiz, sem duplicar bandeira/luzes.
            GarantirAdornosBase(visualCasinha == null ||
                visualCasinha.name != "Visual_Casinha_Padrao");
            return;
        }

        // Clone cuja flag não veio na cópia, mas o visual veio junto:
        // reaproveita o que já está montado em vez de plugar outro modelo
        // por cima (duplicaria modelo, anel e adornos no portal do Onda).
        string[] nomesVisuaisExistentes =
        {
            "Visual_Casinha_Padrao", "Modelo_Base_Casinha",
            "Modelo_Base_Central", "Modelo_Base_Personagem"
        };
        foreach (string nomeVisual in nomesVisuaisExistentes)
        {
            Transform visualExistente = transform.Find(nomeVisual);
            if (visualExistente == null) continue;
            visualCasinha = visualExistente.gameObject;
            visualCasinhaEhModelo = nomeVisual.StartsWith("Modelo_");
            escalaVisualCasinhaBase = visualExistente.localScale;
            if (escalaMundoVisual <= 0f)
                escalaMundoVisual = Mathf.Abs(visualExistente.lossyScale.y);
            if (visualCasinhaEhModelo &&
                escalaMundoVisualEixos == Vector3.zero)
                escalaMundoVisualEixos = ModeloOrbit.EscalaMundoDoSuporte(
                    transform, visualExistente.rotation,
                    visualExistente.localScale);
            visualBaseInstanciado = true;
            CriarAnelFaccaoChao();
            GarantirAdornosBase(nomeVisual != "Visual_Casinha_Padrao");
            return;
        }

        // O FBX do Edlu em Resources/Modelos3D/ é o visual da base;
        // sem o arquivo, cai na casinha por código.
        MeshRenderer mrRaizBase = GetComponent<MeshRenderer>();
        if (mrRaizBase != null) mrRaizBase.enabled = false;

        string caminhoModelo = CaminhoModeloBaseDesejado(
            out float giroModelo, out bool ehBasePersonagem);
        GameObject modelo = ModeloOrbit.Plugar(transform, caminhoModelo,
            new ModeloOrbit.Opcoes
            {
                nomeSuporte = ehBasePersonagem
                    ? "Modelo_Base_Personagem"
                    : (ehBaseCentral
                        ? "Modelo_Base_Central" : "Modelo_Base_Casinha"),
                // Todas as bases com o MESMO tamanho final
                // (largura x altura x comprimento), qualquer que
                // seja o modelo: as bases novas do Tripo vinham com
                // proporcoes muito diferentes e algumas ficavam
                // achatadas, quase no chao (foto do Edlu 20/12).
                // Central (jogador e inimigo): 7,0 x 4,3 x 6,0 m.
                // Posto avancado: 5,6 x 3,35 x 4,8 m. A altura-alvo
                // subiu (25/12 21:43): com preservarProporcoes, o
                // teto de altura era quem encolhia a base neutra
                // dentro do pad (cupula pequena no meio do disco);
                // teto maior = modelo maior sem deformar, e a
                // largura continua limitada pela pegada do pad.
                dimensoesAlvo = ehBaseCentral
                    ? new Vector3(7.0f, 4.3f, 6.0f)
                    : new Vector3(5.6f, 3.35f, 4.8f),
                ancoragem = ModeloOrbit.Ancoragem.Base,
                preservarProporcoes = true,
                giroYGraus = giroModelo,
                // A raiz da base fica 0,5 m acima do solo.
                deslocamentoY = -0.5f
            });

        if (modelo != null)
        {
            visualCasinha = modelo;
            visualCasinhaEhModelo = true;
            escalaVisualCasinhaBase = modelo.transform.localScale;
            escalaMundoVisualEixos = ModeloOrbit.EscalaMundoDoSuporte(
                transform, modelo.transform.rotation,
                modelo.transform.localScale);
            modeloBaseAtual = caminhoModelo;
            modeloBaseAtualEhPersonagem = ehBasePersonagem;
            giroModeloBaseAtual = giroModelo;
            CriarAnelFaccaoChao();
            GarantirAdornosBase(true);
        }
        else
        {
            // Casinha por código já tem bandeira, luz de topo e janelas
            // acesas próprias: dos adornos, só as luzes de pouso.
            CriarCasinhaPadrao();
            CriarAnelFaccaoChao();
            GarantirAdornosBase(false);
        }

        if (visualCasinha != null && escalaMundoVisual <= 0f)
            escalaMundoVisual = Mathf.Abs(
                visualCasinha.transform.lossyScale.y);

        visualBaseInstanciado = true;
    }

    // Anel colorido no chão ao redor do pad: mostra o dono de
    // longe. ANEL de verdade (25/12 21:43): antes era um disco
    // cheio de cilindro com alfa 0,38 no posto -- nas fotos ele
    // lia como uma pizza amarela solida sob a base neutra,
    // escondendo o pad. Agora e uma faixa fina fora da laje,
    // na cor do dono, e o pad/modelo aparecem.
    private static Mesh malhaAnelPosto;
    private static Mesh malhaAnelCentral;

    private static Mesh MalhaAnelFaccao(float raioInterno, float raioExterno)
    {
        const int segmentos = 56;
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangulos = new List<int>();
        for (int i = 0; i <= segmentos; i++)
        {
            float angulo = i / (float)segmentos * Mathf.PI * 2f;
            float c = Mathf.Cos(angulo), s = Mathf.Sin(angulo);
            vertices.Add(new Vector3(c * raioInterno, 0f, s * raioInterno));
            vertices.Add(new Vector3(c * raioExterno, 0f, s * raioExterno));
            uvs.Add(new Vector2(0f, i / (float)segmentos));
            uvs.Add(new Vector2(1f, i / (float)segmentos));
        }
        for (int i = 0; i < segmentos; i++)
        {
            int a = i * 2, b = a + 1, c2 = a + 2, d = a + 3;
            triangulos.Add(a); triangulos.Add(c2); triangulos.Add(b);
            triangulos.Add(b); triangulos.Add(c2); triangulos.Add(d);
        }
        Mesh malha = new Mesh { name = "AnelFaccaoChao" };
        malha.SetVertices(vertices);
        malha.SetUVs(0, uvs);
        malha.SetTriangles(triangulos, 0);
        malha.RecalculateNormals();
        malha.RecalculateBounds();
        return malha;
    }

    private void CriarAnelFaccaoChao()
    {
        if (transform.Find("Faccao_AnelChao") != null) return;
        // Fora da laje do pad (posto 6,1 x 5,3; central 7,5 x 6,5):
        // a faixa contorna a fundacao sem cobrir nada dela.
        Mesh malha;
        if (ehBaseCentral)
        {
            if (malhaAnelCentral == null)
                malhaAnelCentral = MalhaAnelFaccao(3.78f, 4.08f);
            malha = malhaAnelCentral;
        }
        else
        {
            if (malhaAnelPosto == null)
                malhaAnelPosto = MalhaAnelFaccao(3.08f, 3.34f);
            malha = malhaAnelPosto;
        }
        GameObject anel = new GameObject("Faccao_AnelChao");
        anel.transform.SetParent(transform, false);

        // Alinhado ao mundo: a raiz da base está girada 90 graus e com
        // escala 8x8x3/10x10x4 na cena. A malha ja nasce em metros;
        // a escala local compensa a da raiz para o anel ficar plano
        // no chão, rente ao solo (raiz a 0,5 m do solo).
        anel.transform.rotation = Quaternion.identity;
        anel.transform.position = transform.position + Vector3.down * 0.46f;
        anel.transform.localScale = ModeloOrbit.EscalaLocalParaMundo(
            transform, Quaternion.identity, 1f);
        anel.AddComponent<MeshFilter>().sharedMesh = malha;
        MeshRenderer mr = anel.AddComponent<MeshRenderer>();
        mr.sharedMaterial = ModeloOrbit.MaterialTransparente(
            new Color(1f, 0.85f, 0.1f, 0.55f));
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    // Adornos da base (item visual): bandeira tremulando e luz de topo na
    // cor do dono + luzes de pouso ao redor do anel. Ficam num grupo
    // IRMÃO do modelo (nunca filho dele): assim o tingimento de facção do
    // FBX não pinta os adornos e a textura do modelo fica intacta.
    // Janela na fachada do FBX não entra: sem saber onde a fachada está,
    // o pontinho flutuaria ou sumiria dentro do modelo; as luzes de pouso
    // no chão fazem o papel de "base acesa" sem esse risco (a casinha de
    // reserva já tem janelas próprias).
    // comMastroEBandeira = false na casinha por código, que já tem os seus.
    private void GarantirAdornosBase(bool comMastroEBandeira)
    {
        Transform existente = transform.Find("Adornos_Base");
        if (existente != null)
        {
            // Veio no clone (portal do Onda) ou já foi criado: só realinha
            // ao mundo na posição/rotação atuais da raiz, sem duplicar.
            AlinharAdornosAoMundo(existente);
            GarantirPadBase(existente);
            return;
        }

        GameObject adornos = new GameObject("Adornos_Base");
        adornos.transform.SetParent(transform, false);
        AlinharAdornosAoMundo(adornos.transform);
        Transform t = adornos.transform;
        GarantirPadBase(t);

        // Mede o visual atual para dimensionar mastros sem encostar no
        // modelo: altura do topo e meia-largura, com limites seguros.
        float alturaModelo = ehBaseCentral ? 5.2f : 3.8f;
        float raioModelo = ehBaseCentral ? 2.6f : 2.0f;
        GameObject alvoMedicao = visualCasinha;
        if (alvoMedicao != null)
        {
            bool mediu = false;
            Bounds limites = new Bounds();
            foreach (Renderer r in alvoMedicao.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || r is ParticleSystemRenderer) continue;
                if (!r.enabled || !r.gameObject.activeSelf) continue;
                if (!mediu) { limites = r.bounds; mediu = true; }
                else limites.Encapsulate(r.bounds);
            }
            if (mediu)
            {
                float soloY = transform.position.y - 0.5f;
                alturaModelo = Mathf.Clamp(limites.max.y - soloY,
                    ehBaseCentral ? 3.4f : 2.7f, ehBaseCentral ? 6.4f : 5.0f);
                raioModelo = Mathf.Clamp(
                    Mathf.Max(limites.size.x, limites.size.z) * 0.5f,
                    1.5f, ehBaseCentral ? 3.1f : 2.5f);
            }
        }

        Color corInicial = new Color(1f, 0.85f, 0.1f);
        Color metalEscuro = new Color(0.28f, 0.30f, 0.34f);

        if (comMastroEBandeira)
        {
            // Mastro da bandeira aterrado ao lado da base (fora da pegada
            // do modelo), bandeira tremulando por cima da borda do teto.
            // Aterrado de propósito: mastro espetado no centro do FBX
            // poderia flutuar ou atravessar uma torre do modelo.
            float alturaMastro = alturaModelo + (ehBaseCentral ? 1.35f : 1.1f);
            float limiteAnel = (ehBaseCentral ? 3.4f : 2.7f) - 0.12f;
            Vector3 posMastro = new Vector3(
                -Mathf.Min(raioModelo + 0.55f, limiteAnel), 0f,
                -raioModelo * 0.55f);
            ModeloOrbit.Parte(t, "Base_Mastro", PrimitiveType.Cylinder,
                posMastro + Vector3.up * 0.09f,
                new Vector3(0.42f, 0.09f, 0.42f), metalEscuro);
            ModeloOrbit.Parte(t, "Mastro_Bandeira", PrimitiveType.Cylinder,
                posMastro + Vector3.up * (alturaMastro * 0.5f),
                new Vector3(0.07f, alturaMastro * 0.5f, 0.07f), metalEscuro);
            ModeloOrbit.Parte(t, "Ponta_Mastro", PrimitiveType.Sphere,
                posMastro + Vector3.up * (alturaMastro + 0.05f),
                new Vector3(0.13f, 0.13f, 0.13f),
                new Color(0.85f, 0.70f, 0.25f), false, false);

            // Pano em 5 segmentos encadeados (caixa fina): visível dos dois
            // lados sem material dupla-face, ondula por rotação senoidal
            // de cada pivô (ver BandeiraSegmentadaBaseOrbit).
            float comprimentoPano = ehBaseCentral ? 1.25f : 1.0f;
            float alturaPano = ehBaseCentral ? 0.66f : 0.54f;
            int segmentos = 5;
            float seg = comprimentoPano / segmentos;
            GameObject raizBandeira = new GameObject("Bandeira_Base");
            raizBandeira.transform.SetParent(t, false);
            raizBandeira.transform.localPosition =
                posMastro + Vector3.up * (alturaMastro - alturaPano * 0.5f - 0.04f);
            raizBandeira.AddComponent<BandeiraSegmentadaBaseOrbit>();
            Transform pivoPai = raizBandeira.transform;
            for (int i = 0; i < segmentos; i++)
            {
                GameObject pivo = new GameObject("PivoBandeira_" + i);
                pivo.transform.SetParent(pivoPai, false);
                pivo.transform.localPosition =
                    i == 0 ? Vector3.zero : new Vector3(seg, 0f, 0f);
                ModeloOrbit.Parte(pivo.transform, "Faccao_BandeiraSeg_" + i,
                    PrimitiveType.Cube, new Vector3(seg * 0.5f, 0f, 0f),
                    new Vector3(seg * 1.02f, alturaPano, 0.035f), corInicial);
                pivoPai = pivo.transform;
            }

            // Antena com luz de sinalização do outro lado: esfera emissiva
            // pulsante na cor do dono. Luz de verdade (PointLight) só na
            // base central e só na qualidade Alta, sem sombra; nos postos
            // é só emissivo, para não pesar com muitas bases na tela.
            float alturaAntena = alturaModelo + (ehBaseCentral ? 0.85f : 0.65f);
            Vector3 posAntena = new Vector3(
                Mathf.Min(raioModelo + 0.45f, limiteAnel), 0f,
                -raioModelo * 0.55f);
            ModeloOrbit.Parte(t, "Base_Antena", PrimitiveType.Cylinder,
                posAntena + Vector3.up * 0.09f,
                new Vector3(0.36f, 0.09f, 0.36f), metalEscuro);
            ModeloOrbit.Parte(t, "Mastro_Antena", PrimitiveType.Cylinder,
                posAntena + Vector3.up * (alturaAntena * 0.5f),
                new Vector3(0.055f, alturaAntena * 0.5f, 0.055f), metalEscuro);
            float diametroLuz = ehBaseCentral ? 0.36f : 0.29f;
            GameObject luzTopo = ModeloOrbit.Parte(t, "Luz_TopoBase",
                PrimitiveType.Sphere,
                posAntena + Vector3.up * (alturaAntena + diametroLuz * 0.4f),
                Vector3.one * diametroLuz, corInicial, true, false);
            LuzTopoBaseOrbit compLuz = luzTopo.AddComponent<LuzTopoBaseOrbit>();
            compLuz.corDono = corInicial;
            compLuz.ehBaseCentral = ehBaseCentral;
            compLuz.escalaBase = diametroLuz;
            if (ehBaseCentral)
            {
                GameObject objLuzReal = new GameObject("LuzReal_TopoBase");
                objLuzReal.transform.SetParent(luzTopo.transform, false);
                Light luzReal = objLuzReal.AddComponent<Light>();
                luzReal.type = LightType.Point;
                luzReal.shadows = LightShadows.None;
                luzReal.range = 7f;
                luzReal.intensity = 0f; // quem liga é o LuzTopoBaseOrbit
                luzReal.color = corInicial;
            }
        }

        // Luzes de pouso: pontinhos emissivos no chão ao redor do anel,
        // na cor do dono, acendendo em sequência suave (paradas e fracas
        // com "reduzir clarões" ou na qualidade Baixa).
        float raioPouso = (ehBaseCentral ? 3.4f : 2.7f) - 0.32f;
        int qtdPouso = ehBaseCentral ? 8 : 6;
        for (int i = 0; i < qtdPouso; i++)
        {
            float angulo = (i / (float)qtdPouso) * Mathf.PI * 2f + 0.39f;
            Vector3 pos = new Vector3(
                Mathf.Cos(angulo) * raioPouso, 0f,
                Mathf.Sin(angulo) * raioPouso);
            ModeloOrbit.Parte(t, "Base_LuzPouso_" + i, PrimitiveType.Cylinder,
                pos + Vector3.up * 0.035f, new Vector3(0.30f, 0.035f, 0.30f),
                metalEscuro, false, false);
            ModeloOrbit.Parte(t, "LuzPouso_" + i, PrimitiveType.Sphere,
                pos + Vector3.up * 0.10f, new Vector3(0.21f, 0.11f, 0.21f),
                corInicial, true, false);
        }
        LuzesPousoBaseOrbit compPouso = adornos.AddComponent<LuzesPousoBaseOrbit>();
        compPouso.corDono = corInicial;
    }


    // ------------------------------------------------------------------
    // Pad/fundacao 3D da base (pedido 21/12: o disco de terra marrom
    // nao estava legal). Fundacao octogonal chanfrada em camadas,
    // gerada por codigo: saia enterrada, laje com textura procedural
    // de concreto/pedra tingida pelo bioma, plinto onde a base assenta,
    // rampa na frente, pilares baixos nos cantos e faixa emissiva na
    // cor do dono (troca ao dominar). Ao redor, um avental de terra
    // com alfa irregular dissolve a fundacao no chao do bioma, sem
    // recorte duro e sem voltar a plataforma cinza de placas de 20/12.
    // So visual, sem collider: unidade continua andando por cima/ao
    // redor como antes (o obstaculo continua sendo a propria base).
    // ------------------------------------------------------------------
    private void GarantirPadBase(Transform t)
    {
        int bioma = Mathf.Clamp(MapaTerrenoOrbit.IndiceMapaAtual, 0, 4);
        // Pad por bioma, remontado quando o mapa muda (25/12
        // 21:43): o visual da base nasce ANTES do terreno (Start
        // da cena / clone durante o carregamento), quando o
        // indice do mapa ainda e o da partida anterior (ou -1).
        // Sem remontar, o pad ficava com a cor do bioma errado
        // -- e os 2 postos extras, montados no carregamento,
        // saiam diferentes dos originais. O nome carrega o
        // bioma; GarantirAdornosBase chama aqui depois do
        // terreno pronto (OrientarFrentePara), e ai remonta.
        string nomePad = "Pad_Base_" + bioma;
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            Transform filho = t.GetChild(i);
            if (!filho.name.StartsWith("Pad_Base")) continue;
            if (filho.name == nomePad) return;
            DestroyImmediate(filho.gameObject);
        }
        float largura = ehBaseCentral ? 7.5f : 6.1f;
        float profundidade = ehBaseCentral ? 6.5f : 5.3f;

        GameObject pad = new GameObject(nomePad);
        pad.transform.SetParent(t, false);
        Transform pt = pad.transform;

        // Sem avental de terra (23/12, pedido do Edlu): o retangulo
        // marrom sobrava na frente/atras de todas as bases. A laje
        // agora fica rente ao modelo da base.

        // Saia da fundacao: faixa escura enterrada, aparece onde o
        // terreno desce e da peso de construcao assentada.
        CriarPrismaPad(pt, "Pad_Saia", largura + 0.55f, profundidade + 0.55f,
            0.03f, -0.60f, 0.10f, MaterialPadBioma(bioma, true));
        // Laje principal chanfrada.
        CriarPrismaPad(pt, "Pad_Laje", largura, profundidade,
            0.16f, -0.10f, 0.22f, MaterialPadBioma(bioma, false));
        // Plinto onde a base assenta (a base nasce no solo e emerge
        // dele, parecendo parafusada na fundacao).
        CriarPrismaPad(pt, "Pad_Plintho",
            (ehBaseCentral ? 7.1f : 5.8f), (ehBaseCentral ? 6.1f : 5.0f),
            0.21f, 0.05f, 0.16f, MaterialPadBioma(bioma, false));

        // Faixa emissiva da faccao contornando a laje (cor do dono).
        Color corInicialPad = CorFaccao(Dono.Neutro);
        float fx = largura * 0.5f - 0.34f;
        float fz = profundidade * 0.5f - 0.34f;
        ModeloOrbit.Parte(pt, "Faccao_PadFaixa_Frente", PrimitiveType.Cube,
            new Vector3(0f, 0.175f, fz), new Vector3(fx * 2f, 0.035f, 0.15f),
            corInicialPad, true, false);
        ModeloOrbit.Parte(pt, "Faccao_PadFaixa_Tras", PrimitiveType.Cube,
            new Vector3(0f, 0.175f, -fz), new Vector3(fx * 2f, 0.035f, 0.15f),
            corInicialPad, true, false);
        ModeloOrbit.Parte(pt, "Faccao_PadFaixa_Esq", PrimitiveType.Cube,
            new Vector3(-fx, 0.175f, 0f), new Vector3(0.15f, 0.035f, fz * 2f),
            corInicialPad, true, false);
        ModeloOrbit.Parte(pt, "Faccao_PadFaixa_Dir", PrimitiveType.Cube,
            new Vector3(fx, 0.175f, 0f), new Vector3(0.15f, 0.035f, fz * 2f),
            corInicialPad, true, false);

        // Pilares baixos nos cantos com tampa de luz da faccao e
        // parafusos escuros na laje.
        Color metalPad = new Color(0.24f, 0.27f, 0.32f);
        for (int sx = -1; sx <= 1; sx += 2)
        for (int sz = -1; sz <= 1; sz += 2)
        {
            Vector3 canto = new Vector3(sx * (largura * 0.5f - 0.55f), 0f,
                                        sz * (profundidade * 0.5f - 0.55f));
            ModeloOrbit.Parte(pt, "Pad_PilarCanto", PrimitiveType.Cube,
                canto + Vector3.up * 0.34f, new Vector3(0.46f, 0.52f, 0.46f),
                metalPad);
            ModeloOrbit.Parte(pt, "Faccao_PadLuzCanto", PrimitiveType.Cube,
                canto + Vector3.up * 0.63f, new Vector3(0.34f, 0.07f, 0.34f),
                corInicialPad, true, false);
            ModeloOrbit.Parte(pt, "Pad_Parafuso", PrimitiveType.Cylinder,
                new Vector3(sx * (largura * 0.5f - 1.25f), 0.19f,
                            sz * (profundidade * 0.5f - 1.25f)),
                new Vector3(0.17f, 0.035f, 0.17f), metalPad, false, false);
        }

        // Rampa frontal (+Z local = frente da base) descendo da laje
        // para a estrada, com bordas laterais baixas.
        ModeloOrbit.Parte(pt, "Pad_Rampa", PrimitiveType.Cube,
            new Vector3(0f, 0.045f, profundidade * 0.5f + 0.38f),
            new Vector3(2.5f, 0.10f, 1.15f), new Vector3(9f, 0f, 0f),
            new Color(0.38f, 0.40f, 0.43f));
        for (int sx = -1; sx <= 1; sx += 2)
            ModeloOrbit.Parte(pt, "Pad_RampaBorda", PrimitiveType.Cube,
                new Vector3(sx * 1.32f, 0.10f, profundidade * 0.5f + 0.38f),
                new Vector3(0.14f, 0.20f, 1.15f), new Vector3(9f, 0f, 0f),
                metalPad);
    }

    // Prisma octogonal (retangulo de cantos cortados) com chanfro no
    // topo: anel inferior cheio, anel do chanfro e face superior.
    private static void CriarPrismaPad(Transform pai, string nome,
        float largura, float profundidade, float yTopo, float yBase,
        float chanfro, Material material)
    {
        float hx = largura * 0.5f, hz = profundidade * 0.5f;
        float corte = Mathf.Min(hx, hz) * 0.34f;
        Vector2[] cantos =
        {
            new Vector2(-hx + corte, -hz), new Vector2(hx - corte, -hz),
            new Vector2(hx, -hz + corte), new Vector2(hx, hz - corte),
            new Vector2(hx - corte, hz), new Vector2(-hx + corte, hz),
            new Vector2(-hx, hz - corte), new Vector2(-hx, -hz + corte)
        };
        var vertices = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangulos = new List<int>();
        // Aneis: 0 = base, 1 = inicio do chanfro, 2 = topo (recuado).
        float[] ys = { yBase, yTopo - chanfro * 0.55f, yTopo };
        float[] recuos = { 0f, 0f, chanfro };
        for (int anel = 0; anel < 3; anel++)
        {
            float escalaX = (hx - recuos[anel]) / hx;
            float escalaZ = (hz - recuos[anel]) / hz;
            for (int i = 0; i < 8; i++)
            {
                Vector2 c = cantos[i];
                vertices.Add(new Vector3(c.x * escalaX, ys[anel],
                                         c.y * escalaZ));
                uvs.Add(new Vector2(c.x / largura + 0.5f,
                                    c.y / profundidade + 0.5f));
            }
        }
        for (int anel = 0; anel < 2; anel++)
            for (int i = 0; i < 8; i++)
            {
                int j = (i + 1) % 8;
                int a = anel * 8 + i, b = anel * 8 + j;
                int c2 = (anel + 1) * 8 + j, d = (anel + 1) * 8 + i;
                triangulos.Add(a); triangulos.Add(c2); triangulos.Add(b);
                triangulos.Add(a); triangulos.Add(d); triangulos.Add(c2);
            }
        // Face superior em leque a partir do centro.
        int centro = vertices.Count;
        vertices.Add(new Vector3(0f, yTopo, 0f));
        uvs.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i < 8; i++)
        {
            int j = (i + 1) % 8;
            triangulos.Add(centro);
            triangulos.Add(16 + j);
            triangulos.Add(16 + i);
        }
        Mesh malha = new Mesh { name = nome };
        malha.SetVertices(vertices);
        malha.SetUVs(0, uvs);
        malha.SetTriangles(triangulos, 0);
        malha.RecalculateNormals();
        malha.RecalculateBounds();

        GameObject obj = new GameObject(nome);
        obj.transform.SetParent(pai, false);
        obj.AddComponent<MeshFilter>().sharedMesh = malha;
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.receiveShadows = true;
    }

    private static readonly Dictionary<int, Material> materiaisPad =
        new Dictionary<int, Material>();
    private static Texture2D texturaPadBase;

    // Concreto/pedra procedural da laje, tingido pelo bioma: Planicie
    // concreto quente, Deserto arenito, Lua cinza azulado, Pantano
    // escuro com musgo, Cratera basalto. A saia usa a mesma textura
    // bem mais escura (terra/concreto enterrado).
    private static Material MaterialPadBioma(int bioma, bool saia)
    {
        int chave = bioma * 2 + (saia ? 1 : 0);
        if (materiaisPad.TryGetValue(chave, out Material existente) &&
            existente != null)
            return existente;
        if (texturaPadBase == null) texturaPadBase = CriarTexturaPad();
        Color[] tintas =
        {
            new Color(0.86f, 0.82f, 0.74f), new Color(0.92f, 0.80f, 0.62f),
            new Color(0.72f, 0.76f, 0.86f), new Color(0.62f, 0.70f, 0.58f),
            new Color(0.58f, 0.54f, 0.52f)
        };
        Color tinta = tintas[Mathf.Clamp(bioma, 0, 4)];
        if (saia) tinta *= 0.52f;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader) { name = "Material_PadBase" };
        material.mainTexture = texturaPadBase;
        if (material.HasProperty("_BaseMap"))
            material.SetTexture("_BaseMap", texturaPadBase);
        material.color = tinta;
        if (material.HasProperty("_BaseColor"))
            material.SetColor("_BaseColor", tinta);
        if (material.HasProperty("_Smoothness"))
            material.SetFloat("_Smoothness", saia ? 0.08f : 0.28f);
        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", 0.05f);
        materiaisPad[chave] = material;
        return material;
    }

    private static Texture2D CriarTexturaPad()
    {
        const int tamanho = 512;
        Texture2D textura = new Texture2D(tamanho, tamanho,
            TextureFormat.RGBA32, true)
        { name = "PadBase_Concreto", wrapMode = TextureWrapMode.Clamp };
        Color[] pixels = new Color[tamanho * tamanho];
        for (int y = 0; y < tamanho; y++)
        for (int x = 0; x < tamanho; x++)
        {
            float u = x / (float)tamanho, v = y / (float)tamanho;
            float ruido = Mathf.PerlinNoise(u * 9f + 3.1f, v * 9f + 7.7f) * 0.55f
                        + Mathf.PerlinNoise(u * 34f, v * 34f) * 0.30f
                        + Mathf.PerlinNoise(u * 110f, v * 110f) * 0.15f;
            float valor = 0.62f + (ruido - 0.5f) * 0.34f;
            // Manchas de sujeira/oleo e desgaste.
            float mancha = Mathf.PerlinNoise(u * 4f + 21f, v * 4f + 13f);
            valor *= 1f - 0.20f * Mathf.SmoothStep(0.58f, 0.85f, mancha);
            // Juntas dos paineis (grade 4x4) com sombra e fio de luz.
            float juntaU = Mathf.Abs((u * 4f) % 1f - 0.5f);
            float juntaV = Mathf.Abs((v * 4f) % 1f - 0.5f);
            float junta = Mathf.Max(
                1f - Mathf.SmoothStep(0.478f, 0.5f, juntaU),
                1f - Mathf.SmoothStep(0.478f, 0.5f, juntaV));
            valor *= 0.55f + 0.45f * junta;
            // Anel central discreto onde a base assenta.
            float distCentro = Vector2.Distance(
                new Vector2(u, v), new Vector2(0.5f, 0.5f));
            float anel = Mathf.Exp(-Mathf.Pow((distCentro - 0.30f) / 0.012f, 2f));
            valor *= 1f - anel * 0.28f;
            // Borda mais escura (terra encostando na laje).
            float borda = Mathf.Max(Mathf.Abs(u - 0.5f), Mathf.Abs(v - 0.5f)) * 2f;
            valor *= 1f - 0.22f * Mathf.SmoothStep(0.82f, 1f, borda);
            pixels[y * tamanho + x] = new Color(valor, valor, valor * 1.02f, 1f);
        }
        textura.SetPixels(pixels);
        textura.Apply(true);
        return textura;
    }

    private static readonly Dictionary<int, Material> materiaisAvental =
        new Dictionary<int, Material>();

    // Avental de terra batida com alfa irregular: dissolve a fundacao
    // no chao do bioma em vez do disco marrom recortado de antes.
    private static Material MaterialAventalPad(int bioma)
    {
        if (materiaisAvental.TryGetValue(bioma, out Material existente) &&
            existente != null)
            return existente;
        const int tamanho = 256;
        Texture2D textura = new Texture2D(tamanho, tamanho,
            TextureFormat.RGBA32, true)
        { name = "PadBase_Avental", wrapMode = TextureWrapMode.Clamp };
        Color[] terras =
        {
            new Color(0.45f, 0.36f, 0.24f), new Color(0.62f, 0.47f, 0.30f),
            new Color(0.42f, 0.44f, 0.50f), new Color(0.30f, 0.28f, 0.18f),
            new Color(0.28f, 0.24f, 0.22f)
        };
        Color terra = terras[Mathf.Clamp(bioma, 0, 4)];
        Color[] pixels = new Color[tamanho * tamanho];
        for (int y = 0; y < tamanho; y++)
        for (int x = 0; x < tamanho; x++)
        {
            float u = x / (float)tamanho - 0.5f;
            float v = y / (float)tamanho - 0.5f;
            float angulo = Mathf.Atan2(v, u);
            float irregular = 0.86f + 0.14f * Mathf.PerlinNoise(
                Mathf.Cos(angulo) * 1.6f + 5f, Mathf.Sin(angulo) * 1.6f + 9f);
            float raio = Mathf.Sqrt(u * u + v * v) * 2f / irregular;
            float alfa = (1f - Mathf.SmoothStep(0.52f, 1f, raio)) * 0.62f;
            float ruido = Mathf.PerlinNoise(u * 26f + 31f, v * 26f + 17f);
            alfa *= 0.75f + ruido * 0.35f;
            Color cor = terra * (0.82f + ruido * 0.36f);
            cor.a = Mathf.Clamp01(alfa);
            pixels[y * tamanho + x] = cor;
        }
        textura.SetPixels(pixels);
        textura.Apply(true);

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        bool urp = shader != null;
        if (!urp) shader = Shader.Find("Standard");
        Material material = new Material(shader) { name = "Material_AventalPad" };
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
            material.SetFloat("_Surface", 1f);
        material.renderQueue = 2940;
        materiaisAvental[bioma] = material;
        return material;
    }

    // Grupo de adornos alinhado ao mundo (mesma compensação do anel e da
    // casinha): em pé, pés no chão, sem herdar o giro/escala da raiz, e
    // girado junto com a fachada (mastro/luzes acompanham a frente).
    private void AlinharAdornosAoMundo(Transform adornos)
    {
        Quaternion rotFrente = Quaternion.Euler(0f, giroFrenteGraus, 0f);
        adornos.rotation = rotFrente;
        adornos.position = transform.position + Vector3.down * 0.5f;
        adornos.localScale = ModeloOrbit.EscalaLocalParaMundo(
            transform, rotFrente, 1f);
    }

    // Aponta a fachada da base para um ponto do mundo (a fachada dos
    // modelos foi alinhada para +Z na revisão dos FBX). O GameManager
    // chama depois de posicionar as bases de cada partida: central
    // olha para a central oposta e posto olha para o centro do mapa.
    // Orientação absoluta (não acumula giro entre partidas nem no
    // clone do modo Sobrevivência) e só visual: anel no chão e barra de vida
    // não giram, e trocar de dono não muda a frente.
    public void OrientarFrentePara(Vector3 alvoMundo)
    {
        Vector3 direcao = alvoMundo - transform.position;
        direcao.y = 0f;
        if (direcao.sqrMagnitude < 0.01f) return;
        giroFrenteGraus = Mathf.Atan2(direcao.x, direcao.z) * Mathf.Rad2Deg;

        GarantirVisualBase3D();

        if (visualCasinha != null)
        {
            Transform visual = visualCasinha.transform;
            // Ajuste próprio de cada visual: FBX usa a tabela de giro
            // e a casinha por código já tem a porta para +Z.
            Quaternion rotVisual;
            if (visualCasinhaEhModelo)
                // Giro do modelo realmente plugado (base do
                // personagem tem o dele na tabela BasePorLider).
                rotVisual = Quaternion.Euler(0f, giroFrenteGraus +
                    (float.IsNaN(giroModeloBaseAtual)
                        ? (ehBaseCentral
                            ? ModeloOrbit.AjusteGiro.BaseCentral
                            : ModeloOrbit.AjusteGiro.Casinha)
                        : giroModeloBaseAtual), 0f);
            else
                rotVisual = Quaternion.Euler(0f, giroFrenteGraus, 0f);

            float fatorNivel = 1f +
                (Mathf.Clamp(nivelBase, 1, 3) - 1) * 0.10f;
            visual.rotation = rotVisual;
            if (visualCasinhaEhModelo &&
                escalaMundoVisualEixos.x > 0f &&
                escalaMundoVisualEixos.y > 0f &&
                escalaMundoVisualEixos.z > 0f)
            {
                // Mantem a normalizacao por eixo ao girar (antes
                // voltava para escala uniforme pela altura e a base
                // achatava/esticava de novo).
                visual.localScale = ModeloOrbit.EscalaLocalParaMundo(
                    transform, rotVisual,
                    escalaMundoVisualEixos * fatorNivel);
            }
            else
            {
                float escalaMundo = escalaMundoVisual > 0f
                    ? escalaMundoVisual * fatorNivel
                    : Mathf.Max(Mathf.Abs(visual.lossyScale.y), 0.0001f);
                visual.localScale = ModeloOrbit.EscalaLocalParaMundo(
                    transform, rotVisual, escalaMundo);
            }
            // A evolução multiplica esta escala-base: guarda já
            // compensada para o novo giro, sem o fator de nível.
            escalaVisualCasinhaBase = visual.localScale / fatorNivel;

            if (visualCasinhaEhModelo)
            {
                // Reassenta o modelo girado: centro sobre a base e pés
                // no chão (o suporte nem sempre fica no centro da malha).
                bool mediu = false;
                Bounds limites = new Bounds();
                foreach (Renderer r in
                    visualCasinha.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || r is ParticleSystemRenderer) continue;
                    if (!mediu) { limites = r.bounds; mediu = true; }
                    else limites.Encapsulate(r.bounds);
                }
                if (mediu)
                {
                    Vector3 ancora = new Vector3(limites.center.x,
                        limites.min.y, limites.center.z);
                    Vector3 alvo = transform.position + Vector3.down * 0.5f;
                    visual.position += alvo - ancora;
                }
            }
            else
            {
                visual.position = transform.position + Vector3.down * 0.5f;
            }
        }
        Transform adornos = transform.Find("Adornos_Base");
        if (adornos != null) AlinharAdornosAoMundo(adornos);
    }

    // Cor do dono nos adornos (bandeira, luz de topo, luzes de pouso e a
    // luz da casinha de reserva). Chamado antes dos retornos antecipados
    // de AtualizarStatusPorNivel, senão o FBX/bunker trocaria de dono e
    // os adornos ficariam na cor antiga.
    private void AtualizarCorAdornos(Color corAlvo)
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            if (r.gameObject.name.StartsWith("Faccao_Bandeira"))
                r.sharedMaterial = ModeloOrbit.MaterialCor(corAlvo);
            if (r.gameObject.name.StartsWith("Faccao_Pad"))
                // Brilho contido: faixa de luz de pista, nao neon
                // estourado (foto 21/12, faixa rosa forte demais).
                r.sharedMaterial = ModeloOrbit.MaterialEmissivo(corAlvo, 0.65f);
        }
        foreach (LuzTopoBaseOrbit luz in GetComponentsInChildren<LuzTopoBaseOrbit>(true))
            luz.corDono = corAlvo;
        foreach (LuzesPousoBaseOrbit pouso in GetComponentsInChildren<LuzesPousoBaseOrbit>(true))
            pouso.corDono = corAlvo;
        foreach (LuzSinalizacaoBaseOrbit sinal in GetComponentsInChildren<LuzSinalizacaoBaseOrbit>(true))
            sinal.corDono = corAlvo;
    }

    // Casinha composta por código: paredes, telhado piramidal na cor da
    // facção, torre com bandeira, porta, janelas acesas e chaminé.
    // Peças com nome "Faccao_" mudam de cor ao trocar de dono.
    private void CriarCasinhaPadrao()
    {
        float escala = ehBaseCentral ? 1.18f : 0.92f;
        GameObject casinha = new GameObject("Visual_Casinha_Padrao");
        casinha.transform.SetParent(transform, false);
        // Alinhada ao mundo (a raiz da base está girada/escalada na cena):
        // em pé, pés no chão (raiz a 0,5 m do solo), sem deformar.
        casinha.transform.rotation = Quaternion.identity;
        casinha.transform.position = transform.position + Vector3.down * 0.5f;
        casinha.transform.localScale = ModeloOrbit.EscalaLocalParaMundo(
            transform, Quaternion.identity, escala);
        visualCasinha = casinha;
        visualCasinhaEhModelo = false;
        escalaVisualCasinhaBase = casinha.transform.localScale;

        Transform t = casinha.transform;
        Color parede = new Color(0.88f, 0.82f, 0.70f);
        Color madeira = new Color(0.42f, 0.28f, 0.16f);
        Color pedra = new Color(0.52f, 0.52f, 0.55f);
        Color janela = new Color(1f, 0.82f, 0.40f);

        ModeloOrbit.Parte(t, "Fundacao", PrimitiveType.Cylinder,
            new Vector3(0f, 0.12f, 0f), new Vector3(4.3f, 0.12f, 4.3f), pedra);
        ModeloOrbit.Parte(t, "Parede", PrimitiveType.Cube,
            new Vector3(0f, 1.25f, 0f), new Vector3(3.4f, 2.3f, 3.4f), parede);
        ModeloOrbit.Parte(t, "Viga_Esq", PrimitiveType.Cube,
            new Vector3(-1.72f, 1.25f, 1.72f), new Vector3(0.18f, 2.3f, 0.18f), madeira);
        ModeloOrbit.Parte(t, "Viga_Dir", PrimitiveType.Cube,
            new Vector3(1.72f, 1.25f, 1.72f), new Vector3(0.18f, 2.3f, 0.18f), madeira);
        ModeloOrbit.Parte(t, "Faccao_Faixa", PrimitiveType.Cube,
            new Vector3(0f, 2.18f, 1.72f), new Vector3(3.44f, 0.34f, 0.06f),
            new Color(1f, 0.85f, 0.1f));
        ModeloOrbit.PartePiramide(t, "Faccao_Telhado",
            new Vector3(0f, 3.05f, 0f), new Vector3(5.7f, 1.35f, 5.7f),
            Vector3.zero, new Color(1f, 0.85f, 0.1f));
        ModeloOrbit.Parte(t, "Porta", PrimitiveType.Cube,
            new Vector3(0f, 0.85f, 1.72f), new Vector3(0.95f, 1.7f, 0.08f), madeira);
        ModeloOrbit.Parte(t, "Macaneta", PrimitiveType.Sphere,
            new Vector3(0.32f, 0.85f, 1.80f), new Vector3(0.10f, 0.10f, 0.10f),
            new Color(0.85f, 0.70f, 0.25f), false, false);
        ModeloOrbit.Parte(t, "Janela_Esq", PrimitiveType.Cube,
            new Vector3(-1.05f, 1.55f, 1.72f), new Vector3(0.62f, 0.62f, 0.06f),
            janela, true, false);
        ModeloOrbit.Parte(t, "Janela_Dir", PrimitiveType.Cube,
            new Vector3(1.05f, 1.55f, 1.72f), new Vector3(0.62f, 0.62f, 0.06f),
            janela, true, false);
        ModeloOrbit.Parte(t, "Janela_Lateral", PrimitiveType.Cube,
            new Vector3(1.72f, 1.55f, 0f), new Vector3(0.06f, 0.62f, 0.62f),
            janela, true, false);
        ModeloOrbit.Parte(t, "Chamine", PrimitiveType.Cube,
            new Vector3(-1.15f, 3.35f, -0.85f), new Vector3(0.45f, 1.1f, 0.45f), pedra);

        // Torre central com bandeira da facção e luz de sinalização.
        ModeloOrbit.Parte(t, "Torre", PrimitiveType.Cylinder,
            new Vector3(0f, 3.85f, 0f), new Vector3(0.85f, 0.55f, 0.85f), parede);
        ModeloOrbit.ParteCone(t, "Faccao_TopoTorre",
            new Vector3(0f, 4.62f, 0f), new Vector3(1.25f, 0.75f, 1.25f),
            Vector3.zero, new Color(1f, 0.85f, 0.1f));
        ModeloOrbit.Parte(t, "Mastro", PrimitiveType.Cylinder,
            new Vector3(0f, 5.25f, 0f), new Vector3(0.05f, 0.42f, 0.05f),
            madeira, false, false);
        GameObject bandeira = ModeloOrbit.Parte(t, "Faccao_Bandeira",
            PrimitiveType.Cube, new Vector3(0.34f, 5.48f, 0f),
            new Vector3(0.68f, 0.36f, 0.04f), new Color(1f, 0.85f, 0.1f));
        bandeira.AddComponent<BandeiraBaseOrbit>();
        GameObject luzSinal = ModeloOrbit.Parte(t, "Luz_Sinalizacao",
            PrimitiveType.Sphere, new Vector3(0f, 5.72f, 0f),
            new Vector3(0.16f, 0.16f, 0.16f), new Color(1f, 0.85f, 0.35f),
            true, false);
        luzSinal.AddComponent<LuzSinalizacaoBaseOrbit>();
    }

    public void AtualizarStatusPorNivel()
    {
        GarantirVisualBase3D();
        BarraVida3D.GarantirBarraNoObjeto(gameObject);

        Color corAlvo = CorFaccao(dono);

        // Base evoluída fica um pouco maior (só visual).
        if (visualCasinha != null)
        {
            float fatorNivel = 1f + (Mathf.Clamp(nivelBase, 1, 3) - 1) * 0.10f;
            visualCasinha.transform.localScale = escalaVisualCasinhaBase * fatorNivel;
        }

        // Anel do chão sempre na cor do dono atual.
        Transform anel = transform.Find("Faccao_AnelChao");
        if (anel != null)
        {
            MeshRenderer mrAnel = anel.GetComponent<MeshRenderer>();
            if (mrAnel != null)
                // Faixa fina do anel (nao e mais o disco cheio):
                // alfa maior para a cor do dono ler de longe sem
                // virar pizza amarela sob a base neutra.
                mrAnel.sharedMaterial = ModeloOrbit.MaterialTransparente(
                    new Color(corAlvo.r, corAlvo.g, corAlvo.b, 0.55f));
        }

        // Pad no bioma desta partida (remonta se nasceu com o
        // indice do mapa anterior -- ver GarantirPadBase).
        Transform adornosPad = transform.Find("Adornos_Base");
        if (adornosPad != null) GarantirPadBase(adornosPad);

        // Bandeira/luzes acompanham o dono em todos os visuais (FBX
        // e casinha), antes dos retornos antecipados abaixo.
        AtualizarCorAdornos(corAlvo);

        if (visualCasinhaEhModelo && visualCasinha != null)
        {
            // Posto neutro: sem tingimento (cor original cinza/branca).
            // Dominado: pega a cor de quem dominou — azul jogador,
            // vermelho inimigo. Se o FBX tiver material FactionColor,
            // só ele troca exato; sem ele, tingimento forte no modelo
            // todo a partir da cor original (não suja ao trocar dono).
            float forca = ehBaseCentral ? 0.22f
                        : (dono == Dono.Neutro ? 0f : 0.42f);
            ModeloOrbit.Tingir(visualCasinha, corAlvo, forca);
            return;
        }

        // Casinha por código: só as peças "Faccao_" mudam de cor; parede,
        // porta e janelas mantêm as cores próprias.
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r == null) continue;
            if (!r.gameObject.name.StartsWith("Faccao_")) continue;
            if (r.gameObject.name == "Faccao_AnelChao") continue;
            r.material = ModeloOrbit.MaterialCor(corAlvo);
        }
    }

}

public class FeixeCuraBase : MonoBehaviour
{
    private Transform alvoNave;
    private float velocidade = 18f;
    private bool emUso = false;
    private int quadroNascimento = -1;

    // Bolinha de cura reusada do pool: nasce a cada 0,18 s enquanto o
    // líder se cura na base; antes era CreatePrimitive + Destroy.
    public const long ChavePool = -105;
    public const int Preaquecer = 4;
    public const int MaximoPool = 12;

    public static GameObject CriarParaPool()
    {
        GameObject esfera = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        esfera.name = "Efeito_FeixeCura";
        Destroy(esfera.GetComponent<Collider>());
        esfera.transform.localScale = Vector3.one * 0.34f;
        MeshRenderer mr = esfera.GetComponent<MeshRenderer>();
        if (mr != null)
            mr.material.color = new Color(0.15f, 1f, 0.35f);
        esfera.AddComponent<FeixeCuraBase>();
        esfera.SetActive(false);
        return esfera;
    }

    private static readonly System.Func<GameObject> fabrica = CriarParaPool;

    public static void Criar(Vector3 origemBase, Transform alvo)
    {
        if (alvo == null) return;
        GameObject obj = PoolOrbit.Obter(ChavePool, fabrica);
        FeixeCuraBase feixe = obj.GetComponent<FeixeCuraBase>();
        // Reset completo do reuso: alvo, velocidade, posição, escala e
        // rotação (a cor/material já nascem certos na fábrica e nunca
        // mudam durante a vida da bolinha).
        feixe.alvoNave = alvo;
        feixe.velocidade = 18f;
        feixe.emUso = true;
        feixe.quadroNascimento = Time.frameCount;
        obj.transform.position = origemBase + new Vector3(Random.Range(-0.9f, 0.9f), 0f, Random.Range(-0.9f, 0.9f));
        obj.transform.rotation = Quaternion.identity;
        obj.transform.localScale = Vector3.one * 0.34f;
        obj.SetActive(true);
    }

    private void DevolverAoPool()
    {
        if (!emUso) return;
        emUso = false;
        alvoNave = null;
        PoolOrbit.Devolver(ChavePool, gameObject, MaximoPool);
    }

    void Update()
    {
        if (!emUso || Time.frameCount <= quadroNascimento) return;
        if (alvoNave == null)
        {
            DevolverAoPool();
            return;
        }

        transform.position = Vector3.MoveTowards(transform.position, alvoNave.position, velocidade * Time.deltaTime);
        if (Vector3.Distance(transform.position, alvoNave.position) <= 0.6f)
        {
            DevolverAoPool();
        }
    }
}
// Bandeira da casinha balançando no vento (só visual).
public class BandeiraBaseOrbit : MonoBehaviour
{
    private Vector3 escalaBase;
    private float fase;

    void Start()
    {
        escalaBase = transform.localScale;
        fase = Random.Range(0f, 6.28f);
    }

    void Update()
    {
        fase += Time.deltaTime * 5.5f;
        float onda = Mathf.Sin(fase) * 0.16f;
        transform.localRotation = Quaternion.Euler(0f, onda * 55f, onda * 18f);
        transform.localScale = new Vector3(
            escalaBase.x * (1f - Mathf.Abs(onda) * 0.35f),
            escalaBase.y, escalaBase.z);
    }
}

// Luz de sinalização no topo da torre da casinha: pisca devagar na cor
// do dono (com "reduzir clarões" ligado, fica acesa fraca e parada).
public class LuzSinalizacaoBaseOrbit : MonoBehaviour
{
    public Color corDono = new Color(1f, 0.85f, 0.35f);

    private MeshRenderer renderizador;
    private float fase;

    void Start()
    {
        renderizador = GetComponent<MeshRenderer>();
        fase = Random.Range(0f, 6.28f);
        OpcoesOrbit.GarantirCarregado();
    }

    void Update()
    {
        if (renderizador == null) return;
        float brilho;
        if (OpcoesOrbit.reduzirClaroes)
        {
            brilho = 0.55f;
        }
        else
        {
            fase += Time.deltaTime * 2.6f;
            brilho = 0.45f + 0.85f * (0.5f + 0.5f * Mathf.Sin(fase));
        }
        Material matLuz = ModeloOrbit.MaterialEmissivo(corDono, brilho);
        if (renderizador.sharedMaterial != matLuz)
            renderizador.sharedMaterial = matLuz;
    }
}

// Bandeira segmentada da base com modelo FBX/bunker: cada pivô gira com
// seno defasado, formando a onda do pano no vento (só visual).
public class BandeiraSegmentadaBaseOrbit : MonoBehaviour
{
    private Transform[] pivos;
    private float fase;

    void Start()
    {
        System.Collections.Generic.List<Transform> lista =
            new System.Collections.Generic.List<Transform>();
        foreach (Transform filho in GetComponentsInChildren<Transform>(true))
        {
            if (filho.name.StartsWith("PivoBandeira_"))
                lista.Add(filho);
        }
        lista.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        pivos = lista.ToArray();
        fase = Random.Range(0f, 6.28f);
    }

    void Update()
    {
        if (pivos == null) return;
        fase += Time.deltaTime * 6.2f;
        for (int i = 0; i < pivos.Length; i++)
        {
            if (pivos[i] == null) continue;
            float onda = Mathf.Sin(fase - i * 0.95f);
            // Amplitude cresce para a ponta livre do pano.
            float forca = 5f + i * 3.5f;
            pivos[i].localRotation = Quaternion.Euler(
                0f, onda * forca, onda * forca * 0.22f);
        }
    }
}

// Luz de topo da antena (base com FBX/bunker): esfera emissiva pulsante
// na cor do dono. PointLight de verdade só na base central, na qualidade
// Alta e sem "reduzir clarões" (sem sombra); no resto é só emissivo.
public class LuzTopoBaseOrbit : MonoBehaviour
{
    public Color corDono = new Color(1f, 0.85f, 0.1f);
    public bool ehBaseCentral = false;
    public float escalaBase = 0.32f;

    private MeshRenderer renderizador;
    private Light luzReal;
    private float fase;

    void Start()
    {
        renderizador = GetComponent<MeshRenderer>();
        luzReal = GetComponentInChildren<Light>(true);
        if (escalaBase <= 0.01f) escalaBase = transform.localScale.x;
        fase = Random.Range(0f, 6.28f);
        OpcoesOrbit.GarantirCarregado();
    }

    void Update()
    {
        OpcoesOrbit.GarantirCarregado();
        float brilho;
        float pulsoEscala = 1f;
        if (OpcoesOrbit.reduzirClaroes)
        {
            brilho = 0.6f;
        }
        else
        {
            fase += Time.deltaTime * 2.3f;
            float seno = 0.5f + 0.5f * Mathf.Sin(fase);
            brilho = 0.5f + 1.15f * seno;
            if (OpcoesOrbit.qualidadeGrafica > 0)
                pulsoEscala = 1f + 0.13f * Mathf.Sin(fase);
        }
        if (renderizador != null)
        {
            Material matTopo = ModeloOrbit.MaterialEmissivo(corDono, brilho);
            if (renderizador.sharedMaterial != matTopo)
                renderizador.sharedMaterial = matTopo;
        }
        transform.localScale = Vector3.one * (escalaBase * pulsoEscala);

        if (luzReal != null)
        {
            bool podeLuzReal = ehBaseCentral &&
                OpcoesOrbit.qualidadeGrafica >= 2 &&
                !OpcoesOrbit.reduzirClaroes;
            luzReal.enabled = podeLuzReal;
            if (podeLuzReal)
            {
                luzReal.color = corDono;
                luzReal.intensity = 0.55f + 0.75f * brilho;
            }
        }
    }
}

// Luzes de pouso ao redor da base: acendem em sequência suave na cor do
// dono. Com "reduzir clarões" ou na qualidade Baixa, ficam acesas fracas
// e paradas (sem troca de material a cada quadro).
public class LuzesPousoBaseOrbit : MonoBehaviour
{
    public Color corDono = new Color(1f, 0.85f, 0.1f);

    private MeshRenderer[] luzes;
    private float fase;
    private bool paradoAplicado = false;
    private Color corParadaAplicada = Color.clear;

    void Start()
    {
        System.Collections.Generic.List<MeshRenderer> lista =
            new System.Collections.Generic.List<MeshRenderer>();
        foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r != null && r.gameObject.name.StartsWith("LuzPouso_"))
                lista.Add(r);
        }
        lista.Sort((a, b) => string.CompareOrdinal(
            a.gameObject.name, b.gameObject.name));
        luzes = lista.ToArray();
        fase = Random.Range(0f, 6.28f);
        OpcoesOrbit.GarantirCarregado();
    }

    void Update()
    {
        if (luzes == null || luzes.Length == 0) return;
        OpcoesOrbit.GarantirCarregado();
        bool parado = OpcoesOrbit.reduzirClaroes ||
                      OpcoesOrbit.qualidadeGrafica <= 0;
        if (parado)
        {
            if (paradoAplicado && corParadaAplicada == corDono) return;
            paradoAplicado = true;
            corParadaAplicada = corDono;
            Material fraco = ModeloOrbit.MaterialEmissivo(corDono, 0.75f);
            foreach (MeshRenderer r in luzes)
                if (r != null) r.sharedMaterial = fraco;
            return;
        }
        paradoAplicado = false;
        fase += Time.deltaTime * 2.6f;
        for (int i = 0; i < luzes.Length; i++)
        {
            if (luzes[i] == null) continue;
            float onda = 0.5f + 0.5f * Mathf.Sin(
                fase - i * (Mathf.PI * 2f / luzes.Length));
            float brilho = 0.45f + 0.95f * onda * onda;
            Material matPouso = ModeloOrbit.MaterialEmissivo(corDono, brilho);
            if (luzes[i].sharedMaterial != matPouso)
                luzes[i].sharedMaterial = matPouso;
        }
    }
}
