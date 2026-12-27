using UnityEngine;

public class TropaController : MonoBehaviour
{
    // Patrulhar entra no fim (valor 3) para nao mudar o numero
    // das ordens antigas em prefab/save: Avancar 0, Seguir 1,
    // Defender 2, Patrulhar 3 (4a ordem, estudo AirMech).
    public enum OrdemTropa { Avancar, Seguir, Defender, Patrulhar }

    [Header("Identificação e Ordem")]
    public BaseController.Dono dono = BaseController.Dono.Jogador;
    public OrdemTropa ordemAtual = OrdemTropa.Avancar;
    public bool sendoCarregada = false;
    // Soldadinho automatico da base central (estilo AirMech): nasce
    // sem custo, marcha sozinho para a casinha mais proxima e nao
    // obedece as ordens do jogador nem entra na fila de construcao.
    public bool ehCreepAutomatico = false;

    // ---- Ganchos da IA inimiga (comandante, InimigoIA) ----
    // Base que o comandante mandou atacar/capturar. Null (padrão,
    // tropas do jogador e creeps sem ordem) = comportamento de
    // sempre: posto não-dominado mais perto, depois a central.
    // Se a base indicada já virar do mesmo dono, volta ao padrão.
    public BaseController baseObjetivoIA;

    // Ponto de guarda atual (lido pela IA para não reordenar à toa).
    public Vector3 PontoDefesaAtual => posicaoDefesa;

    // Ordem Defender num ponto escolhido por quem comanda (ex.:
    // defender um posto ameaçado, recuar ferido para perto do
    // Médico). O Start fixa o ponto no nascimento; ordens do
    // comandante vêm depois, no tick de decisão dele.
    public void DefinirPontoDefesa(Vector3 ponto)
    {
        // Estrutura fixa nao recebe ponto de defesa novo: o
        // lugar dela e onde foi solta (reposicionar = reembarcar).
        if (EhEstrutura) return;
        posicaoDefesa = ponto;
        defesaDefinida = true;
        ordemAtual = OrdemTropa.Defender;
    }

    // ---- Ordem Patrulhar (4a ordem, estilo AirMech [G]) ----
    // Ida-e-volta entre dois pontos: A = onde a tropa esta ao
    // receber a ordem; B = na direcao da base/posto aliado mais
    // perto (parando a 4,5 m dele, sem entrar no modelo), com o
    // trecho limitado a 18 m -- base longe demais vira patrulha
    // de 18 m rumo a ela, nao uma travessia do mapa. Perto demais
    // de uma base aliada (< 9 m) ou sem base aliada, B fica a
    // 14 m para a frente do rumo atual. Inimigo que entra no
    // alcance e atacado pelo passo 1 do Update (igual as outras
    // ordens) e inimigo um pouco fora do alcance e perseguido
    // por poucos metros; depois a tropa retoma o trecho. A horda
    // da Sobrevivencia nunca patrulha (trava no Update forca
    // Avancar) e a IA inimiga nao usa esta ordem.
    private Vector3 pontoPatrulhaA;
    private Vector3 pontoPatrulhaB;
    private bool patrulhaDefinida = false;
    private bool indoParaPontoB = true;
    private TropaController alvoPatrulhaCache;
    private float proximaBuscaPatrulha = 0f;

    public void DefinirPatrulha()
    {
        if (EhEstrutura) return; // fixa: nao patrulha
        pontoPatrulhaA = transform.position;
        Vector3 rumo = transform.forward;
        rumo.y = 0f;
        if (rumo.sqrMagnitude < 0.01f) rumo = Vector3.forward;
        rumo.Normalize();

        BaseController baseAliada = null;
        float menorDist2 = float.MaxValue;
        if (GameManager.Instance != null &&
            GameManager.Instance.todasAsBases != null)
        {
            foreach (BaseController b in
                GameManager.Instance.todasAsBases)
            {
                if (b == null || !b.gameObject.activeInHierarchy ||
                    b.dono != dono) continue;
                // Sobrevivencia: posto e portal de invasao, nao
                // ponto de patrulha; so a central do jogador.
                if (GameManager.modoSelecionado ==
                        GameManager.ModoJogo.Sobrevivencia &&
                    !b.ehBaseCentral) continue;
                float dx = b.transform.position.x -
                    transform.position.x;
                float dz = b.transform.position.z -
                    transform.position.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < menorDist2)
                {
                    menorDist2 = d2;
                    baseAliada = b;
                }
            }
        }

        float distBase = baseAliada != null
            ? Mathf.Sqrt(menorDist2) : 0f;
        if (baseAliada != null && distBase >= 9f)
        {
            Vector3 paraBase = baseAliada.transform.position -
                transform.position;
            paraBase.y = 0f;
            paraBase.Normalize();
            float trecho = Mathf.Min(distBase - 4.5f, 18f);
            pontoPatrulhaB = transform.position +
                paraBase * trecho;
        }
        else
        {
            pontoPatrulhaB = transform.position + rumo * 14f;
        }
        pontoPatrulhaB.y = transform.position.y;
        patrulhaDefinida = true;
        indoParaPontoB = true;
        alvoPatrulhaCache = null;
        ordemAtual = OrdemTropa.Patrulhar;
    }

    // Anda o trecho A<->B, virando ao chegar a 1,2 m da ponta.
    private void MoverPatrulha()
    {
        if (!patrulhaDefinida) DefinirPatrulha();
        Vector3 destino = indoParaPontoB
            ? pontoPatrulhaB : pontoPatrulhaA;
        if (DistanciaXZ(transform.position, destino) <= 1.2f)
        {
            indoParaPontoB = !indoParaPontoB;
            destino = indoParaPontoB
                ? pontoPatrulhaB : pontoPatrulhaA;
        }
        MoverPara(destino);
    }

    // Inimigo um pouco fora do alcance (ate 1,7x): a patrulha
    // sai do trecho por poucos metros para engajar em vez de
    // apanhar andando de costas; fora desse raio, ignora e
    // retoma o trecho. So tropas (guarda neutro/lider so sao
    // atacados ja dentro do alcance, passo 1 do Update).
    // Busca em tick de 0,25 s com cache validado, como as outras.
    private TropaController BuscarInimigoPatrulha()
    {
        float raioBusca = alcanceAtaque * 1.7f;
        if (alvoPatrulhaCache != null)
        {
            if (alvoPatrulhaCache.dono != dono &&
                !alvoPatrulhaCache.sendoCarregada &&
                DistanciaXZ(transform.position,
                    alvoPatrulhaCache.transform.position) <=
                    raioBusca * 1.15f)
                return alvoPatrulhaCache;
            alvoPatrulhaCache = null;
        }
        if (Time.time < proximaBuscaPatrulha) return null;
        proximaBuscaPatrulha = Time.time + 0.25f;
        float menorDist2 = raioBusca * raioBusca;
        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null || t.dono == dono ||
                t.sendoCarregada) continue;
            float dx = t.posicaoCache.x - posicaoCache.x;
            float dz = t.posicaoCache.z - posicaoCache.z;
            float d2 = dx * dx + dz * dz;
            if (d2 <= menorDist2)
            {
                menorDist2 = d2;
                alvoPatrulhaCache = t;
            }
        }
        return alvoPatrulhaCache;
    }

    [Header("Atributos de Combate")]
    public float vidaMaxima = 100f;
    public float vidaAtual = 100f;
    public float dano = 15f;
    public float velocidade = 4.5f;
    public float alcanceAtaque = 6.5f;
    public float cadenciaAtaque = 1.0f;

    private float cronometroAtaque = 0f;

    // ---- Caminhão Médico (tropa id 12, suporte puro) ----
    // Não atira: procura o aliado ferido mais perto, vai até ele
    // e cura TODOS os aliados dentro do raio (tropas do mesmo
    // dono + líder pousado do mesmo lado; ele mesmo não se cura,
    // precisa de escolta). Raio igual ao alcance do catálogo
    // (5,5 m). Balanceamento 22/12: cura 6%/s -> 4,5%/s e NÃO
    // empilha entre médicos (antes 2 médicos = 12%/s, vida cheia
    // em ~8 s, e um Titã curava 24/s -- mais que o DPS de 2
    // Soldados). Agora: vida cheia em ~22 s parado no raio, o
    // Titã cura ~17/s e o segundo médico só cobre outro lugar.
    public const int IdTropaMedico = 12;

    // ---- Estruturas fixas compráveis (estudo AirMech) ----
    // Torre Fixa (13) e Gerador de Energia (14): constroem na
    // base, embarcam e são soltas onde o jogador quer; depois
    // de soltas NÃO andam (ordens não as movem, velocidade 0 no
    // catálogo e caminho próprio no Update) e podem ser
    // reembarcadas para reposicionar. A Torre atira sozinha em
    // inimigo no alcance (unidade/guarda/líder pousado; base
    // ela NÃO ataca -- é defesa de ponto, não cerco). O Gerador
    // não atira: rende EnergiaGeradorPorSegundo p/ o dono
    // enquanto vivo e solto no chão (embarcado/pronto na base
    // não rende; destruído, some da renda na hora -- quem soma
    // é o GameManager, no tick de renda de 1 s).
    // Médico CURA torre/gerador: são máquinas aliadas, igual a
    // tanque/rover (decisão registrada; o Médico só não os usa
    // de "frente" para acompanhar, ver AtualizarCaminhaoMedico).
    public const int IdTropaTorreFixa = 13;
    public const int IdTropaGerador = 14;
    public const int EnergiaGeradorPorSegundo = 3;

    public static bool EhEstruturaDoTipo(int tipo)
    {
        return tipo == IdTropaTorreFixa || tipo == IdTropaGerador;
    }

    public bool EhEstrutura => EhEstruturaDoTipo(tipoTropa);

    // ---- Infantaria de captura de posto (estudo AirMech) ----
    // Quem conta dentro do anel do posto neutralizado
    // (BaseController.RaioCapturaPosto): so infantaria leve
    // a pe -- 0 Soldado, 1 Atirador, 5 Corredor, 6 Sniper
    // ET e 11 ET. Creep automatico e tipo 0, entao CONTA
    // (decisao registrada no BaseController). Veiculo
    // (2/3/8/10), pesado de pernas (4 Colosso, 7 Walker,
    // 9 Tita -- infantaria no TIRO, mas nao na captura),
    // Medico (12), Torre/Gerador (13/14) e o comandante
    // pousado nao contam: capturar exige soldado de verdade.
    public static bool EhInfantariaCapturaDoTipo(int tipo)
    {
        return tipo == 0 || tipo == 1 || tipo == 5 ||
               tipo == 6 || tipo == 11;
    }

    public bool EhInfantariaCaptura =>
        EhInfantariaCapturaDoTipo(tipoTropa < 0 ? 0 : tipoTropa);

    // ---- Categoria de tiro: veículo x infantaria (a pé) ----
    // Classificação pela forma REAL de cada tropa do catálogo
    // (modelo primitivo/FBX: esteira, roda ou plataforma =
    // veículo; pernas = anda, mesmo sendo mech gigante):
    //   Veículo:    2 Tanque (esteiras), 3 Artilharia (rodas),
    //               8 Canhão Orbital (plataforma flutuante),
    //               10 Rover (6 rodas), 12 Caminhão Médico
    //               (rodas, mas suporte: não atira, cura) e
    //               13 Torre Fixa (estrutura: obús/feixe grosso
    //               de veículo, um por ciclo). O 14 Gerador é
    //               suporte: não atira, rende energia.
    //   Infantaria: 0 Soldado, 1 Atirador, 4 Colosso (pernas),
    //               5 Corredor, 6 Sniper ET, 7 Walker (4 pernas),
    //               9 Titã (pernas) e 11 ET.
    // O tiro de cada categoria (ver AtirarEm/DispararUm):
    //   Veículo = UM obús grosso e mais lento por ciclo, clarão
    //     de boca e impacto maiores, som grave do tipo.
    //   Infantaria = rajada de 3 tracers finos e rápidos por
    //     ciclo, clarão/impacto menores, som agudo repetido.
    // Balanceamento: dano TOTAL e cadência do catálogo não
    // mudam — a rajada reparte o mesmo dano em 3 (dano/3 cada,
    // 0,12 s entre pulsos, remirando o alvo a cada pulso) e o
    // obús leva o dano inteiro de uma vez. Alcance, vida, custo
    // e tempo de construção também ficam como estavam; o que
    // muda é só como o dano do ciclo é entregue e lido na tela.
    public enum CategoriaTiro { Infantaria, Veiculo, Suporte }

    public static CategoriaTiro CategoriaTiroDoTipo(int tipo)
    {
        switch (tipo)
        {
            case 2:  // Tanque Blindado (esteiras)
            case 3:  // Artilharia Pesada (rodas)
            case 8:  // Canhão Orbital (plataforma flutuante)
            case 10: // Rover Blindado (6 rodas)
            case IdTropaTorreFixa: // Torre Fixa: feixe grosso
                return CategoriaTiro.Veiculo;
            case IdTropaMedico: // Caminhão Médico: veículo, mas cura
            case IdTropaGerador: // Gerador: rende energia, sem tiro
                return CategoriaTiro.Suporte;
            default: // 0, 1, 4, 5, 6, 7, 9, 11: andam (pernas)
                return CategoriaTiro.Infantaria;
        }
    }

    // Verdadeiro para quem tem forma de veículo, inclusive o
    // Médico (que é Suporte no tiro, mas continua um caminhão).
    public static bool EhVeiculoDoTipo(int tipo)
    {
        return CategoriaTiroDoTipo(tipo) != CategoriaTiro.Infantaria;
    }

    public CategoriaTiro CategoriaDeTiro =>
        CategoriaTiroDoTipo(tipoTropa < 0 ? 0 : tipoTropa);

    // Rajada da infantaria: pulsos por ciclo e intervalo entre
    // eles. 3 pulsos em 0,24 s cabem folgados na menor cadência
    // de infantaria do catálogo (Corredor, 0,8 s).
    private const int PulsosRajadaInfantaria = 3;
    private const float IntervaloRajadaInfantaria = 0.12f;
    private int pulsosRajadaRestantes = 0;
    private float cronometroRajada = 0f;
    private float danoPorPulsoRajada = 0f;
    private Transform alvoRajada;

    public const float RaioCuraMedico = 5.5f;
    public const float FracaoCuraMedicoPorSegundo = 0.045f;
    // Tick da cura: a varredura de aliados roda a cada 0,1 s
    // (antes a cada quadro, por medico) aplicando o tempo
    // acumulado de uma vez -- a cura por segundo e a mesma.
    private const float IntervaloTickCuraMedico = 0.1f;
    private float acumuladoTickCuraMedico = 0f;
    // Último quadro em que um Médico curou ESTA tropa (trava do
    // não-empilha; o líder tem o campo dele no LiderController/
    // InimigoIA).
    public float instanteUltimaCuraMedico = -999f;
    // Morte já contada (conquista Caçador): o Destroy é adiado
    // e tiros no mesmo quadro não contam a mesma tropa 2 vezes.
    private bool morteJaContada = false;
    // Desmontada pelo jogador (reciclar unidade): nao e morte,
    // nao explode nem conta conquista; dano no mesmo quadro
    // (Destroy e adiado) nao a atinge mais.
    private bool reciclada = false;
    // Para a esta distância do ferido (dentro do raio, sem
    // empurrar o aliado) e fica curando quem estiver em volta.
    private const float DistanciaPararCura = 3.4f;
    private float cronometroEfeitoCura = 0f;
    // Anti-travamento entre obstáculos: se marchando quase não sai
    // do lugar (ex.: vão estreito entre duas pedras, onde o desvio
    // dos dois lados se cancela), dá um passo lateral temporário
    // para sair do beco e retoma a marcha. Lado alterna a cada vez.
    private float cronometroSemProgresso = 0f;
    private float tempoPassoLateral = 0f;
    private Vector3 direcaoPassoLateral = Vector3.right;
    private bool ultimoPassoFoiParaDireita = false;
    private Vector3 posicaoDefesa;
    private bool defesaDefinida = false;
    private bool estavaSendoCarregada = false;

    [Header("Visual (preenchido ao nascer na base)")]
    [Tooltip("Tipo no catálogo (0..14). -1 = ainda não definido (usa Soldado).")]
    public int tipoTropa = -1;
    public Color corFaccao = new Color(0.20f, 0.55f, 1f);
    [Tooltip("Ligado quando a tropa nasceu de um prefab do Inspector " +
             "(prefabsSoldados3D): o visual dele é respeitado como está.")]
    public bool visualExterno = false;

    private Transform visualTropa;
    // Peças móveis do visual primitivo das estruturas: o topo
    // da Torre gira p/ o alvo e o núcleo do Gerador pulsa.
    // Null com FBX/prefab sem essas peças (a Torre gira a raiz).
    private Transform pecaGiratoriaTorre;
    private Transform nucleoGerador;
    private Vector3 escalaNucleoGerador = Vector3.one;
    private Transform anelGerador;
    private SoldadoETOrbit soldadoET; // só a tropa 11 (Batedora ET)
    private SoldadoRecrutaOrbit soldadoRecruta; // só a tropa 0 (Soldado)

    // Lidos pelo SoldadoETOrbit/SoldadoRecrutaOrbit (clips).
    public float SegundosDesdeUltimoTiro => tempoDesdeTiro;
    public float IntensidadeAndarVisual => intensidadeAndar;
    private Vector3 visualPosicaoBase;
    private float faseBalanco = 0f;
    private float faseRespiracao = 0f;
    private float recuoTiro = 0f;
    private float tempoDesdeTiro = 999f;
    private float intensidadeAndar = 0f;
    private float velocidadeSuave = 0f;
    private Vector3 direcaoMovimentoLocal = Vector3.forward;
    private Vector3 posicaoAnteriorAnimacao;
    private bool animacaoInicializada = false;
    private Transform sombraContato;
    private bool sombraVisivel = true;
    private float diametroSombra = 1f;

    // Posição em cache (atualizada no início do Update): as buscas
    // de alvo/impacto de todas as outras unidades leem daqui em vez
    // de transform.position (chamada nativa) por candidato. Pode
    // estar um quadro atrás — irrelevante para alcance/impacto.
    public Vector3 posicaoCache;

    // Busca de alvo/base em tick escalonado (desempenho Xbox): antes
    // cada tropa varria TODAS as tropas a cada quadro (exército
    // grande = custo quadrático). Agora o alvo encontrado fica em
    // cache e só é revalidado (dono/embarque/distância, barato);
    // a varredura completa roda no máximo a cada ~0,15 s por tropa,
    // desencontrada entre elas. Reação a inimigo novo atrasa no
    // máximo esse tick — o tiro e o movimento não mudam.
    private TropaController alvoTropaCache;
    private GuardaNeutro alvoGuardaCache;
    private Transform alvoLiderCache;
    private float proximaBuscaAlvo = 0f;
    private BaseController baseAlvoCache;
    private float proximaBuscaBase = 0f;
    // Sobrevivência, ordem Avançar do jogador: inimigo perseguido
    // (não há base para conquistar; ver o passo 4 do Update).
    private TropaController alvoPerseguicaoCache;
    private float proximaBuscaPerseguicao = 0f;
    // Médico: destino (ferido/aliada) também em tick.
    private TropaController feridoTropaCache;
    private Transform feridoLiderCache;
    private float proximaBuscaFerido = 0f;
    private TropaController aliadaCache;
    private float proximaBuscaAliada = 0f;

    void OnEnable()
    {
        posicaoCache = transform.position;
        // Fase do tick pelo id: o exército não varre todo junto.
        float fase = (GetHashCode() & 15) * 0.01f;
        proximaBuscaAlvo = Time.time + fase;
        proximaBuscaBase = Time.time + fase;
        proximaBuscaFerido = Time.time + fase;
        proximaBuscaAliada = Time.time + fase;
        RegistroOrbit.Registrar(this);
    }
    void OnDisable() { RegistroOrbit.Remover(this); }

    void Start()
    {
        vidaAtual = vidaMaxima;
        AplicarVisual();
        AjustarAlturaNoRelevo();
        posicaoDefesa = transform.position;
        defesaDefinida = true;

        if (dono == BaseController.Dono.Jogador && GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia)
            ordemAtual = OrdemTropa.Defender;
        // Inimigo da onda nunca defende/seguir: nasce marchando
        // para a central do jogador (ver SpawnarUnidadePorTipo).
        if (dono == BaseController.Dono.Inimigo && GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia)
            ordemAtual = OrdemTropa.Avancar;

        BarraVida3D.GarantirBarraNoObjeto(gameObject);
    }

    void Update()
    {
        posicaoCache = transform.position;
        if (GameManager.Instance == null || !GameManager.Instance.JogoEstaAtivo()) return;

        AtualizarAnimacaoVisual();

        // Se acabou de ser solto pela nave, fixa o novo ponto de guarda onde foi colocado!
        if (estavaSendoCarregada && !sendoCarregada)
        {
            AjustarAlturaNoRelevo();
            posicaoDefesa = transform.position;
            defesaDefinida = true;
            if (dono == BaseController.Dono.Jogador && GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia)
                ordemAtual = OrdemTropa.Defender;
            // Solta em outro lugar patrulhando: o trecho antigo
            // ficou para tras, redefine A/B onde foi colocada.
            else if (ordemAtual == OrdemTropa.Patrulhar)
                DefinirPatrulha();
        }
        estavaSendoCarregada = sendoCarregada;

        if (sendoCarregada)
        {
            // Embarcou no meio da rajada: os pulsos que faltavam
            // não saem de dentro da nave.
            pulsosRajadaRestantes = 0;
            alvoRajada = null;
            return;
        }

        // Trava da horda: inimigo na Sobrevivência sempre em
        // Avançar, venha a ordem de onde vier (prefab, clone ou
        // ordem antiga) -- Defender/Seguir aqui = onda parada.
        if (dono == BaseController.Dono.Inimigo &&
            GameManager.modoSelecionado ==
                GameManager.ModoJogo.Sobrevivencia &&
            ordemAtual != OrdemTropa.Avancar)
            ordemAtual = OrdemTropa.Avancar;

        AjustarAlturaNoRelevo();

        // Modelo 3D é sólido: quem nasceu dentro da base (tropa
        // pronta nasce no centro) ou foi solto sobre uma pedra sai
        // deslizando, mesmo parado em Defender/atirando.
        transform.position = ObstaculosOrbit.Resolver(
            transform.position, RaioCorpo, Time.deltaTime);

        if (!defesaDefinida)
        {
            posicaoDefesa = transform.position;
            defesaDefinida = true;
        }

        cronometroAtaque += Time.deltaTime;

        // Estrutura fixa: caminho próprio (Torre mira/atira do
        // lugar, Gerador só pulsa o núcleo). Nenhuma ordem a
        // move daqui; reembarcar continua valendo (o embarque
        // nem passa por este Update).
        if (EhEstrutura)
        {
            AtualizarEstruturaFixa();
            return;
        }

        // Pulsos restantes da rajada de infantaria (o primeiro
        // saiu no AtirarEm): remira o alvo a cada pulso, então
        // alvo andando não escapa dos pulsos seguintes; se o
        // alvo morreu/sumiu, a rajada acaba ali (sem gastar os
        // pulsos no vazio). Roda antes das ordens para a rajada
        // terminar mesmo se a tropa voltar a marchar no meio.
        if (pulsosRajadaRestantes > 0)
        {
            cronometroRajada -= Time.deltaTime;
            if (cronometroRajada <= 0f)
            {
                if (alvoRajada == null)
                {
                    pulsosRajadaRestantes = 0;
                }
                else
                {
                    cronometroRajada = IntervaloRajadaInfantaria;
                    pulsosRajadaRestantes--;
                    DispararUm(alvoRajada.position,
                        danoPorPulsoRajada, false);
                    if (pulsosRajadaRestantes <= 0)
                        alvoRajada = null;
                }
            }
        }

        // Caminhão Médico não atira nem conquista base: caminho
        // próprio de suporte (cura + ordens), sem passar pelo
        // tiro/avanço das outras tropas.
        if (tipoTropa == IdTropaMedico)
        {
            AtualizarCaminhaoMedico();
            return;
        }

        // 1. Atira em qualquer inimigo dentro do alcance sem sair do posto se estiver em Defender!
        Transform alvoUnidade = ObterAlvoNoAlcance();
        if (alvoUnidade != null)
        {
            VirarSuavePara(alvoUnidade.position - transform.position);

            if (cronometroAtaque >= cadenciaAtaque)
            {
                cronometroAtaque = 0f;
                AtirarEm(alvoUnidade);
            }
            return;
        }

        // 2. Ordem Defender (Padrão na Sobrevivência): fica parado exatamente onde foi colocado!
        if (ordemAtual == OrdemTropa.Defender)
        {
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(posicaoDefesa.x, posicaoDefesa.z));
            if (d > 0.8f)
                MoverPara(posicaoDefesa);
            return;
        }

        // 3. Ordem Seguir: escolta o líder do próprio lado (jogador
        // ou comandante inimigo, que usa isto para escolta no
        // ataque à central/defesa).
        if (ordemAtual == OrdemTropa.Seguir)
        {
            Vector3? posLider = PosicaoLiderDoLado();
            if (posLider.HasValue)
            {
                Vector3 destino = new Vector3(posLider.Value.x, transform.position.y, posLider.Value.z);
                float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(destino.x, destino.z));
                if (d > 3.5f)
                    MoverPara(destino);
            }
            return;
        }

        // 3b. Ordem Patrulhar: ida-e-volta no trecho A<->B. O
        // tiro em quem ja esta no alcance saiu no passo 1; aqui
        // so persegue por poucos metros quem esta um pouco fora
        // do alcance e depois retoma o trecho.
        if (ordemAtual == OrdemTropa.Patrulhar)
        {
            TropaController inimigoPerto = BuscarInimigoPatrulha();
            if (inimigoPerto != null &&
                DistanciaXZ(transform.position,
                    inimigoPerto.transform.position) >
                    alcanceAtaque * 0.85f)
                MoverPara(inimigoPerto.transform.position);
            else
                MoverPatrulha();
            return;
        }

        // 4. Ordem Avançar: conquista Postos Avançados primeiro e depois a Base Central
        BaseController baseAlvo = BuscarProximaBaseParaConquistar();
        if (baseAlvo != null)
        {
            float distBase = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(baseAlvo.transform.position.x, baseAlvo.transform.position.z));
            if (baseAlvo.postoNeutralizado)
            {
                // Posto em disputa: ninguem atira nele (esta
                // invulneravel; o passo 1 continua atirando em
                // UNIDADE inimiga no alcance, que e como se
                // contesta). Infantaria entra no anel e FICA
                // capturando (nao sai correndo p/ o proximo
                // alvo); o resto (veiculo/pesado) aproxima ate
                // a distancia de tiro e guarda a infantaria.
                if (EhInfantariaCaptura)
                {
                    float raioFicar =
                        BaseController.RaioCapturaPosto * 0.72f;
                    if (distBase > raioFicar)
                    {
                        Vector3 dirDoPosto = transform.position -
                            baseAlvo.transform.position;
                        dirDoPosto.y = 0f;
                        if (dirDoPosto.sqrMagnitude < 0.01f)
                        {
                            dirDoPosto = transform.forward;
                            dirDoPosto.y = 0f;
                        }
                        if (dirDoPosto.sqrMagnitude < 0.01f)
                            dirDoPosto = Vector3.forward;
                        Vector3 pontoCaptura =
                            baseAlvo.transform.position +
                            dirDoPosto.normalized *
                            (BaseController.RaioCapturaPosto * 0.66f);
                        MoverPara(pontoCaptura);
                    }
                    else
                    {
                        VirarSuavePara(baseAlvo.transform.position -
                            transform.position);
                    }
                }
                else if (distBase > alcanceAtaque * 0.85f)
                {
                    MoverPara(baseAlvo.transform.position);
                }
                else
                {
                    VirarSuavePara(baseAlvo.transform.position -
                        transform.position);
                }
                return;
            }
            if (distBase > alcanceAtaque * 0.85f)
            {
                MoverPara(baseAlvo.transform.position);
            }
            else
            {
                VirarSuavePara(baseAlvo.transform.position - transform.position);

                if (cronometroAtaque >= cadenciaAtaque)
                {
                    cronometroAtaque = 0f;
                    AtirarEm(baseAlvo.transform);
                }
            }
            return;
        }

        // Sobrevivência (jogador): não há base para conquistar —
        // os portais são invulneráveis e a central inimiga nem
        // entra em campo. Antes a tropa em Avançar marchava até
        // o portal e atirava nele para sempre (o projétil ignora
        // portal neste modo). Agora Avançar caça o inimigo vivo
        // mais perto; sem inimigo (preparo), fica onde está.
        if (dono == BaseController.Dono.Jogador &&
            GameManager.modoSelecionado ==
                GameManager.ModoJogo.Sobrevivencia)
        {
            if (alvoPerseguicaoCache == null ||
                alvoPerseguicaoCache.dono == dono ||
                alvoPerseguicaoCache.sendoCarregada ||
                Time.time >= proximaBuscaPerseguicao)
            {
                proximaBuscaPerseguicao = Time.time + 0.4f;
                alvoPerseguicaoCache = null;
                float menorDist2 = float.MaxValue;
                foreach (TropaController t in RegistroOrbit.Tropas)
                {
                    if (t == null || t.dono == dono ||
                        t.sendoCarregada) continue;
                    float dx = t.posicaoCache.x - posicaoCache.x;
                    float dz = t.posicaoCache.z - posicaoCache.z;
                    float d2 = dx * dx + dz * dz;
                    if (d2 < menorDist2)
                    {
                        menorDist2 = d2;
                        alvoPerseguicaoCache = t;
                    }
                }
            }
            if (alvoPerseguicaoCache != null)
            {
                Vector3 destino = alvoPerseguicaoCache.transform.position;
                float distAlvo = DistanciaXZ(transform.position, destino);
                if (distAlvo > alcanceAtaque * 0.85f)
                    MoverPara(destino);
                else
                    VirarSuavePara(destino - transform.position);
            }
        }
    }

    // ========================================================================
    // ESTRUTURAS FIXAS (ids 13/14): sem marcha, sem ordem.
    //
    // Torre: alvo no alcance pela mesma busca das tropas
    // (unidade inimiga, guarda neutro, líder adversário
    // pousado), topo girando p/ ele e um feixe grosso de
    // veículo por ciclo (cadência do catálogo). Sem alvo, o
    // topo fica onde parou. Base/posto ela não ataca.
    // Gerador: só o pulso visual do núcleo/anel; a renda é do
    // GameManager (tick de 1 s), não daqui.
    // ========================================================================
    private void AtualizarEstruturaFixa()
    {
        if (tipoTropa == IdTropaGerador)
        {
            if (nucleoGerador != null)
            {
                float pulso = 1f + 0.13f *
                    Mathf.Sin(Time.time * 4.2f);
                nucleoGerador.localScale =
                    escalaNucleoGerador * pulso;
            }
            if (anelGerador != null)
                anelGerador.Rotate(0f, 55f * Time.deltaTime, 0f,
                    Space.Self);
            return;
        }

        Transform alvo = ObterAlvoNoAlcance();
        if (alvo == null) return;

        Vector3 direcao = alvo.position - transform.position;
        direcao.y = 0f;
        if (direcao.sqrMagnitude > 0.01f)
        {
            if (pecaGiratoriaTorre != null)
            {
                // Topo gira no próprio eixo (a base fica parada):
                // rumo mundial convertido p/ o espaço da peça.
                Quaternion rumoMundial =
                    Quaternion.LookRotation(direcao.normalized);
                Transform pai = pecaGiratoriaTorre.parent;
                Quaternion rumoLocal = pai != null
                    ? Quaternion.Inverse(pai.rotation) * rumoMundial
                    : rumoMundial;
                pecaGiratoriaTorre.localRotation = GirarSuave(
                    pecaGiratoriaTorre.localRotation, rumoLocal,
                    300f, Time.deltaTime);
            }
            else
            {
                // FBX/prefab sem topo separado: gira a raiz toda
                // p/ o alvo (continua fixa no lugar).
                VirarSuavePara(direcao);
            }
        }

        if (cronometroAtaque >= cadenciaAtaque)
        {
            cronometroAtaque = 0f;
            AtirarEm(alvo);
        }
    }

    // ========================================================================
    // CAMINHÃO MÉDICO (id 12): cura em área, sem tiro.
    //
    // A cura roda em qualquer ordem (quem estiver no raio recebe),
    // o que muda é para onde ele se move:
    // - Defender: fica no posto onde foi colocado (volta se sair
    //   do ponto); não persegue ferido longe — cura quem vier.
    // - Seguir (jogador): acompanha o líder; só desvia para um
    //   ferido bem perto dele (até ~2x o raio), sem abandonar a
    //   escolta para atravessar o mapa.
    // - Patrulhar: anda o trecho A<->B curando quem estiver no
    //   raio; desvia so para ferido bem perto (ate ~2x o raio),
    //   igual ao Seguir, sem abandonar a patrulha.
    // - Avançar (e o resto): procura o aliado ferido mais perto
    //   no mapa, vai até perto dele e cura a área; sem ninguém
    //   ferido, acompanha a tropa aliada mais perto (frente) e,
    //   sozinho, avança até perto da próxima base sem entrar nela.
    // Embarcado não cura (o Update nem chega aqui) e a fila/card
    // são os do catálogo, como qualquer tropa.
    // ========================================================================
    private void AtualizarCaminhaoMedico()
    {
        bool curouAlguem = CurarAliadosNoRaio();
        cronometroEfeitoCura -= Time.deltaTime;
        if (curouAlguem && cronometroEfeitoCura <= 0f)
        {
            // Efeito discreto: um anel verde baixo expandindo até o
            // raio de cura, de tempos em tempos enquanto cura.
            cronometroEfeitoCura = 1.2f;
            OndaVisual.CriarOnda(transform.position,
                new Color(0.25f, 0.95f, 0.45f), RaioCuraMedico, 0.8f);
            EfeitosOrbit.Cura(transform.position, RaioCuraMedico);
            // Pulso sonoro junto do anel, só do Médico do jogador
            // (o do inimigo não polui a mixagem); trava de 0,9 s no
            // SonsOrbit segura vários médicos curando juntos.
            if (dono == BaseController.Dono.Jogador)
                SonsOrbit.TocarPosicional(SonsOrbit.Som.Cura, 0.5f,
                    transform.position);
        }

        if (ordemAtual == OrdemTropa.Defender)
        {
            float d = DistanciaXZ(transform.position, posicaoDefesa);
            if (d > 0.8f)
                MoverPara(posicaoDefesa);
            return;
        }

        if (ordemAtual == OrdemTropa.Seguir)
        {
            Vector3? liderDoLado = PosicaoLiderDoLado();
            if (!liderDoLado.HasValue) return;
            Vector3 posLider = liderDoLado.Value;
            // Ferido colado na escolta: atende sem largar o líder.
            if (BuscarAliadoFeridoMaisPerto(out Vector3 posFerido) &&
                DistanciaXZ(transform.position, posFerido) >
                    DistanciaPararCura &&
                DistanciaXZ(transform.position, posFerido) <=
                    RaioCuraMedico * 2f)
            {
                MoverPara(posFerido);
                return;
            }
            if (DistanciaXZ(transform.position, posLider) > 3.5f)
                MoverPara(posLider);
            return;
        }

        if (ordemAtual == OrdemTropa.Patrulhar)
        {
            if (BuscarAliadoFeridoMaisPerto(out Vector3 posFeridoPat) &&
                DistanciaXZ(transform.position, posFeridoPat) >
                    DistanciaPararCura &&
                DistanciaXZ(transform.position, posFeridoPat) <=
                    RaioCuraMedico * 2f)
            {
                MoverPara(posFeridoPat);
                return;
            }
            MoverPatrulha();
            return;
        }

        // Avançar: o ferido mais perto manda no destino.
        if (BuscarAliadoFeridoMaisPerto(out Vector3 destinoFerido))
        {
            if (DistanciaXZ(transform.position, destinoFerido) >
                DistanciaPararCura)
                MoverPara(destinoFerido);
            else
                VirarSuavePara(destinoFerido - transform.position);
            return;
        }

        // Ninguém ferido: acompanha a tropa aliada mais perto
        // (outro médico não conta, senão dois se seguem em círculo).
        // Busca em tick de 0,3 s com cache validado (ver alvo).
        if (aliadaCache != null &&
            (aliadaCache.dono != dono || aliadaCache.sendoCarregada))
            aliadaCache = null;
        if (aliadaCache == null && Time.time >= proximaBuscaAliada)
        {
            proximaBuscaAliada = Time.time + 0.3f;
            float menorDist2 = float.MaxValue;
            foreach (TropaController t in RegistroOrbit.Tropas)
            {
                // Estrutura fixa nao e "frente" p/ acompanhar
                // (senao o Medico estaciona no Gerador); ferida,
                // ela entra pela busca de ferido e e curada.
                if (t == null || t == this || t.dono != dono ||
                    t.sendoCarregada || t.tipoTropa == IdTropaMedico ||
                    t.EhEstrutura)
                    continue;
                float dx = t.posicaoCache.x - posicaoCache.x;
                float dz = t.posicaoCache.z - posicaoCache.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < menorDist2) { menorDist2 = d2; aliadaCache = t; }
            }
        }
        if (aliadaCache != null)
        {
            float dxA = aliadaCache.transform.position.x - transform.position.x;
            float dzA = aliadaCache.transform.position.z - transform.position.z;
            if (dxA * dxA + dzA * dzA > 4.5f * 4.5f)
                MoverPara(aliadaCache.transform.position);
            return;
        }

        // Sozinho no mapa: chega perto da frente e espera ali
        // (não entra na base nem atira nela).
        BaseController baseAlvo = BuscarProximaBaseParaConquistar();
        // Posto em disputa: chega um pouco mais perto p/ o
        // raio de cura alcancar a infantaria capturando no
        // anel (ele nao conta na captura, so apoia).
        float distanciaPararMedico = baseAlvo != null &&
            baseAlvo.postoNeutralizado ? 6.5f : 8f;
        if (baseAlvo != null &&
            DistanciaXZ(transform.position, baseAlvo.transform.position) > distanciaPararMedico)
            MoverPara(baseAlvo.transform.position);
    }

    private static float DistanciaXZ(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // Aliado ferido mais perto: tropa do mesmo dono no chão
    // (embarcada não) ou o líder do mesmo lado pousado. Ele mesmo
    // fica fora (não se cura). Distância ao quadrado, sem raiz
    // por candidato, igual ao ObterAlvoNoAlcance.
    private bool BuscarAliadoFeridoMaisPerto(out Vector3 posicao)
    {
        posicao = transform.position;
        // Cache validado + varredura em tick de 0,3 s (antes varria
        // todas as tropas a cada quadro por médico). A posição
        // devolvida é a atual do ferido em cache, não a da busca.
        if (feridoTropaCache != null &&
            (feridoTropaCache.dono != dono ||
             feridoTropaCache.sendoCarregada ||
             feridoTropaCache.vidaAtual >=
                 feridoTropaCache.vidaMaxima - 0.5f))
            feridoTropaCache = null;
        if (feridoLiderCache != null && !LiderFeridoValido())
            feridoLiderCache = null;
        if (feridoTropaCache != null)
        {
            posicao = feridoTropaCache.transform.position;
            return true;
        }
        if (feridoLiderCache != null)
        {
            posicao = feridoLiderCache.position;
            return true;
        }
        if (Time.time < proximaBuscaFerido) return false;
        proximaBuscaFerido = Time.time + 0.3f;

        bool achou = false;
        float menorDist2 = float.MaxValue;
        float meuX = posicaoCache.x;
        float meuZ = posicaoCache.z;

        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null || t == this || t.dono != dono ||
                t.sendoCarregada || t.vidaAtual >= t.vidaMaxima - 0.5f)
                continue;
            float dx = t.posicaoCache.x - meuX;
            float dz = t.posicaoCache.z - meuZ;
            float d2 = dx * dx + dz * dz;
            if (d2 < menorDist2)
            {
                menorDist2 = d2;
                feridoTropaCache = t;
                achou = true;
            }
        }

        // Líder do mesmo lado, pousado e ferido (voando ele está
        // fora do alcance do caminhão de chão).
        Transform liderFerido = null;
        float distLider2 = float.MaxValue;
        if (dono == BaseController.Dono.Jogador)
        {
            LiderController lider = RegistroOrbit.Lider;
            if (lider != null && !lider.estaMorto && !lider.estaVoando &&
                lider.vidaAtual < lider.vidaMaxima - 0.5f)
            {
                float dx = lider.transform.position.x - meuX;
                float dz = lider.transform.position.z - meuZ;
                distLider2 = dx * dx + dz * dz;
                liderFerido = lider.transform;
            }
        }
        else if (dono == BaseController.Dono.Inimigo)
        {
            InimigoIA liderIni = RegistroOrbit.Inimigo;
            if (liderIni != null && !liderIni.estaMorto &&
                liderIni.gameObject.activeInHierarchy &&
                !liderIni.estaVoando &&
                liderIni.vidaAtual < liderIni.vidaMaxima - 0.5f)
            {
                float dx = liderIni.transform.position.x - meuX;
                float dz = liderIni.transform.position.z - meuZ;
                distLider2 = dx * dx + dz * dz;
                liderFerido = liderIni.transform;
            }
        }
        if (liderFerido != null && distLider2 < menorDist2)
        {
            feridoTropaCache = null;
            feridoLiderCache = liderFerido;
            posicao = liderFerido.position;
            return true;
        }
        if (achou && feridoTropaCache != null)
            posicao = feridoTropaCache.transform.position;
        return achou;
    }

    private bool LiderFeridoValido()
    {
        if (dono == BaseController.Dono.Jogador)
        {
            LiderController lider = RegistroOrbit.Lider;
            return lider != null && !lider.estaMorto &&
                !lider.estaVoando &&
                lider.vidaAtual < lider.vidaMaxima - 0.5f &&
                feridoLiderCache == lider.transform;
        }
        if (dono == BaseController.Dono.Inimigo)
        {
            InimigoIA liderIni = RegistroOrbit.Inimigo;
            return liderIni != null && !liderIni.estaMorto &&
                liderIni.gameObject.activeInHierarchy &&
                !liderIni.estaVoando &&
                liderIni.vidaAtual < liderIni.vidaMaxima - 0.5f &&
                feridoLiderCache == liderIni.transform;
        }
        return false;
    }

    // Cura contínua: FracaoCuraMedicoPorSegundo da vida máxima de
    // cada aliado no raio, por segundo. Devolve se alguém recebeu
    // cura neste tick (para o efeito visual). A varredura roda em
    // tick de 0,1 s com o tempo acumulado (dt do tick), entao o
    // total curado por segundo nao muda -- so deixa de varrer
    // todas as tropas a cada quadro por medico no Xbox.
    private bool CurarAliadosNoRaio()
    {
        bool curou = false;
        // Vida realmente restaurada neste quadro (conquista
        // Anjo da Guarda): só conta o Médico do jogador e só
        // o que faltava para encher, sem excesso.
        float curaAplicada = 0f;
        // Tick de 0,1 s: acumula o tempo dos quadros e so varre/
        // cura quando fecha o intervalo, aplicando o acumulado
        // inteiro (em quadro lento, dt maior que 0,1 s cura o
        // tempo todo de uma vez, igual a soma dos quadros).
        acumuladoTickCuraMedico += Time.deltaTime;
        if (acumuladoTickCuraMedico < IntervaloTickCuraMedico)
            return false;
        float dt = acumuladoTickCuraMedico;
        acumuladoTickCuraMedico = 0f;
        float raio2 = RaioCuraMedico * RaioCuraMedico;
        float meuX = posicaoCache.x;
        float meuZ = posicaoCache.z;

        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null || t == this || t.dono != dono ||
                t.sendoCarregada || t.vidaAtual >= t.vidaMaxima)
                continue;
            float dx = t.posicaoCache.x - meuX;
            float dz = t.posicaoCache.z - meuZ;
            if (dx * dx + dz * dz > raio2) continue;
            // Nao empilha: cura no maximo o tempo desde a ultima
            // cura desta tropa (outro medico no mesmo tick/quadro
            // cura 0; medico com tick defasado cura so a fatia
            // desde a ultima, e a taxa total continua 1x).
            float dtCura = DtCuraSemEmpilhar(dt,
                t.instanteUltimaCuraMedico);
            if (dtCura <= 0f) continue;
            float vidaAntes = t.vidaAtual;
            t.vidaAtual = Mathf.Min(t.vidaMaxima,
                t.vidaAtual + t.vidaMaxima *
                    FracaoCuraMedicoPorSegundo * dtCura);
            curaAplicada += t.vidaAtual - vidaAntes;
            t.instanteUltimaCuraMedico = Time.time;
            curou = true;
        }

        if (dono == BaseController.Dono.Jogador)
        {
            LiderController lider = RegistroOrbit.Lider;
            if (lider != null && !lider.estaMorto && !lider.estaVoando &&
                lider.vidaAtual < lider.vidaMaxima &&
                DistanciaXZ(transform.position,
                    lider.transform.position) <= RaioCuraMedico)
            {
                float dtCuraLider = DtCuraSemEmpilhar(dt,
                    lider.instanteUltimaCuraMedico);
                if (dtCuraLider > 0f)
                {
                    float vidaAntesLider = lider.vidaAtual;
                    lider.vidaAtual = Mathf.Min(lider.vidaMaxima,
                        lider.vidaAtual + lider.vidaMaxima *
                            FracaoCuraMedicoPorSegundo * dtCuraLider);
                    curaAplicada += lider.vidaAtual - vidaAntesLider;
                    lider.instanteUltimaCuraMedico = Time.time;
                    curou = true;
                }
            }
        }
        else if (dono == BaseController.Dono.Inimigo)
        {
            InimigoIA liderIni = RegistroOrbit.Inimigo;
            if (liderIni != null && !liderIni.estaMorto &&
                liderIni.gameObject.activeInHierarchy &&
                !liderIni.estaVoando &&
                liderIni.vidaAtual < liderIni.vidaMaxima &&
                DistanciaXZ(transform.position,
                    liderIni.transform.position) <= RaioCuraMedico)
            {
                float dtCuraLiderIni = DtCuraSemEmpilhar(dt,
                    liderIni.instanteUltimaCuraMedico);
                if (dtCuraLiderIni > 0f)
                {
                    liderIni.vidaAtual = Mathf.Min(liderIni.vidaMaxima,
                        liderIni.vidaAtual + liderIni.vidaMaxima *
                            FracaoCuraMedicoPorSegundo *
                            dtCuraLiderIni);
                    liderIni.instanteUltimaCuraMedico = Time.time;
                    curou = true;
                }
            }
        }
        if (dono == BaseController.Dono.Jogador && curaAplicada > 0f)
            ProgressoOrbit.RegistrarCuraMedico(curaAplicada);
        return curou;
    }

    // Fatia do tick que pode curar sem empilhar: no maximo o
    // tempo desde a ultima cura do alvo. Com um medico so, o
    // tick de 0,1 s cura 0,1 s; com dois, o segundo no mesmo
    // instante cura 0 e o defasado cura so o que passou desde
    // a cura do primeiro -- a taxa total segue a de um medico.
    private static float DtCuraSemEmpilhar(float dtTick,
                                           float instanteUltimaCura)
    {
        return Mathf.Max(0f, Mathf.Min(dtTick,
            Time.time - instanteUltimaCura));
    }

    private void AjustarAlturaNoRelevo()
    {
        // Segue o relevo gerado do mapa (morros/estradas). Sem terreno
        // gerado, AlturaSolo é 0 e a unidade fica no chão plano de antes.
        // (Antes lia o Terrain solto da cena, que não era o chão do mapa.)
        Vector3 p = transform.position;
        // Suave: desce/sobe acompanhando o relevo, sem teleporte de
        // altura na borda da ponte ou da cratera.
        p.y = Mathf.MoveTowards(p.y, MapaTerrenoOrbit.AlturaSolo(p) + 0.5f,
            3.5f * Time.deltaTime);
        transform.position = p;
    }

    // Raio do corpo para colisão com decoração/base: pesado ocupa
    // mais chão. Mesmo raciocínio de "pesado" do VirarSuavePara.
    private float RaioCorpo
    {
        get
        {
            int tipo = tipoTropa < 0 ? 0 : tipoTropa;
            bool pesado = tipo == 2 || tipo == 4 || tipo == 7 || tipo == 9 || tipo == IdTropaMedico;
            if (EhEstruturaDoTipo(tipo)) return 0.75f;
            return pesado ? 0.65f : 0.45f;
        }
    }

    private void MoverPara(Vector3 destino)
    {
        if (EhEstrutura) return; // fixa: nenhuma ordem a move
        // Mapa da ponte: cruza pelo ponto de passagem, sem travar na beira.
        destino = MapaTerrenoOrbit.DestinoTerrestre(transform.position, destino);
        Vector3 dir = (new Vector3(destino.x, transform.position.y, destino.z) - transform.position);
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f)
        {
            // Contorna árvore/pedra/base em vez de atravessar: desvio
            // tangencial ao se aproximar + empurrão para fora se
            // encostar. Vale para tropa comprada e creep automático
            // (os dois marcham por aqui).
            Vector3 dirDesviando = ObstaculosOrbit.DirecaoDesviando(
                transform.position, dir, RaioCorpo);
            // Na ponte o desvio nao pode empurrar para a grade nem
            // inverter a marcha: pista larga (z = +-4,2), correcao
            // lateral suave e sempre avancando para o outro lado
            // (era o agarramento da foto 25/12).
            if (MapaTerrenoOrbit.MapaPonteAtivo &&
                Mathf.Abs(transform.position.x) <= 26f &&
                Mathf.Abs(transform.position.z) <= 7f)
            {
                float sinalMarcha = dir.x >= 0f ? 1f : -1f;
                if (dirDesviando.x * sinalMarcha < 0.55f)
                    dirDesviando.x = sinalMarcha * 0.55f;
                dirDesviando.z = Mathf.Clamp(dirDesviando.z, -0.4f, 0.4f);
                dirDesviando.y = 0f;
                dirDesviando.Normalize();
            }
            if (tempoPassoLateral > 0f)
            {
                tempoPassoLateral -= Time.deltaTime;
                dirDesviando = direcaoPassoLateral;
            }

            Vector3 posicaoAntes = transform.position;
            VirarSuavePara(dirDesviando);
            transform.position += dirDesviando * velocidade * Time.deltaTime;
            transform.position = ObstaculosOrbit.Resolver(
                transform.position, RaioCorpo, Time.deltaTime);
            // Ponte: nunca andar no fundo do canion/embaixo do
            // tabuleiro (foto 25/12) -- ResolverCorte existia mas
            // ninguem chamava.
            transform.position = MapaTerrenoOrbit.ResolverCorte(
                transform.position, Time.deltaTime);
            AjustarAlturaNoRelevo();

            // Progresso real muito menor que o passo tentado por um
            // tempo = presa entre obstáculos: passo lateral de 0,8 s
            // perpendicular à marcha para sair do beco.
            float passoTentado = velocidade * Time.deltaTime;
            Vector3 deslocamento = transform.position - posicaoAntes;
            deslocamento.y = 0f;
            if (tempoPassoLateral <= 0f && passoTentado > 0.001f &&
                deslocamento.magnitude < passoTentado * 0.25f)
            {
                cronometroSemProgresso += Time.deltaTime;
                if (cronometroSemProgresso > 0.7f)
                {
                    cronometroSemProgresso = 0f;
                    tempoPassoLateral = 0.8f;
                    Vector3 dirMarcha = dir.normalized;
                    if (MapaTerrenoOrbit.MapaPonteAtivo &&
                        Mathf.Abs(transform.position.x) <= 26f &&
                        Mathf.Abs(transform.position.z) <= 7f)
                    {
                        // Na ponte o passo perpendicular jogava a
                        // tropa contra a grade lateral invisível e
                        // ela ficava agarrada (foto 25/12). Aqui o
                        // passo e diagonal: avanca para o outro lado
                        // corrigindo para a pista do proprio lado
                        // (z = +-4,2, fora das torres neutras dos
                        // cantos do posto do meio).
                        float zAtual = transform.position.z;
                        float pistaAlvo = (zAtual >= 0f ? 1f : -1f) * 4.2f;
                        Vector3 passoPonte = dirMarcha * 0.85f +
                            new Vector3(0f, 0f,
                                Mathf.Sign(pistaAlvo - zAtual) * 0.55f);
                        direcaoPassoLateral = passoPonte.normalized;
                    }
                    else
                    {
                        ultimoPassoFoiParaDireita =
                            !ultimoPassoFoiParaDireita;
                        direcaoPassoLateral = ultimoPassoFoiParaDireita
                            ? new Vector3(dirMarcha.z, 0f, -dirMarcha.x)
                            : new Vector3(-dirMarcha.z, 0f, dirMarcha.x);
                    }
                }
            }
            else
            {
                cronometroSemProgresso = 0f;
            }
        }
    }

    // Giro só visual (o movimento e o tiro já usam a direção real, sem
    // depender do rumo): pesado vira devagar, corredor vira rápido, e o
    // passo diminui perto do rumo final para não passar do ponto.
    private void VirarSuavePara(Vector3 direcao)
    {
        direcao.y = 0f;
        if (direcao.sqrMagnitude <= 0.01f) return;
        int tipo = Mathf.Clamp(tipoTropa < 0 ? 0 : tipoTropa, 0, ArquivosModeloPorTipo.Length - 1);
        bool pesado = tipo == 2 || tipo == 4 || tipo == 7 || tipo == 9 || tipo == IdTropaMedico;
        float grausPorSegundo = tipo == 5 ? 640f : (pesado ? 340f : 520f);
        transform.rotation = GirarSuave(transform.rotation,
            Quaternion.LookRotation(direcao.normalized),
            grausPorSegundo, Time.deltaTime);
    }

    // Interpolação angular com teto de velocidade e desaceleração no fim
    // do giro (sem o tranco inicial do Slerp proporcional ao ângulo).
    // Compartilhado com o GuardaNeutro.
    public static Quaternion GirarSuave(
        Quaternion atual, Quaternion alvo, float grausPorSegundo, float dt)
    {
        if (dt <= 0f) return atual;
        float angulo = Quaternion.Angle(atual, alvo);
        if (angulo < 0.01f) return alvo;
        float passo = grausPorSegundo * dt * Mathf.Clamp01(0.30f + angulo / 45f);
        return Quaternion.RotateTowards(atual, alvo, passo);
    }

    // Alvo no alcance com cache + tick (ver campos no topo): o
    // alvo em cache é revalidado a cada quadro (morreu, embarcou,
    // trocou de dono, saiu do alcance, líder decolou/morreu) e a
    // varredura completa — tropa adversária mais perto no alcance,
    // senão guarda, senão o líder adversário pousado, mesma regra
    // de sempre — roda no máximo a cada ~0,15 s por tropa.
    private Transform ObterAlvoNoAlcance()
    {
        float alcance2 = alcanceAtaque * alcanceAtaque;
        float meuX = posicaoCache.x;
        float meuZ = posicaoCache.z;

        if (alvoTropaCache != null)
        {
            if (alvoTropaCache.dono != dono &&
                !alvoTropaCache.sendoCarregada)
            {
                float dx = alvoTropaCache.posicaoCache.x - meuX;
                float dz = alvoTropaCache.posicaoCache.z - meuZ;
                if (dx * dx + dz * dz <= alcance2)
                    return alvoTropaCache.transform;
            }
            alvoTropaCache = null;
        }
        if (alvoGuardaCache != null)
        {
            float dx = alvoGuardaCache.posicaoCache.x - meuX;
            float dz = alvoGuardaCache.posicaoCache.z - meuZ;
            if (dx * dx + dz * dz <= alcance2)
                return alvoGuardaCache.transform;
            alvoGuardaCache = null;
        }
        if (alvoLiderCache != null)
        {
            if (LiderAlvoValido())
            {
                float dx = alvoLiderCache.position.x - meuX;
                float dz = alvoLiderCache.position.z - meuZ;
                if (dx * dx + dz * dz <= alcance2)
                    return alvoLiderCache;
            }
            alvoLiderCache = null;
        }

        if (Time.time < proximaBuscaAlvo) return null;
        proximaBuscaAlvo = Time.time + 0.15f;

        float menorDist2 = alcance2;
        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null || t.dono == dono || t.sendoCarregada) continue;
            float dx = t.posicaoCache.x - meuX;
            float dz = t.posicaoCache.z - meuZ;
            float d2 = dx * dx + dz * dz;
            if (d2 > alcance2) continue;
            // IA v35: tropa inimiga foca quem esta quase caindo
            // (finaliza em vez de espalhar dano); jogador/creep
            // continuam no mais perto, como antes.
            float pontuacao = d2;
            if (dono == BaseController.Dono.Inimigo &&
                t.vidaMaxima > 0f &&
                t.vidaAtual / t.vidaMaxima < 0.40f)
                pontuacao = d2 * 0.45f;
            if (pontuacao <= menorDist2)
            {
                menorDist2 = pontuacao;
                alvoTropaCache = t;
            }
        }
        if (alvoTropaCache != null) return alvoTropaCache.transform;

        foreach (GuardaNeutro g in RegistroOrbit.Guardas)
        {
            if (g == null) continue;
            float dx = g.posicaoCache.x - meuX;
            float dz = g.posicaoCache.z - meuZ;
            float d2 = dx * dx + dz * dz;
            if (d2 <= menorDist2)
            {
                menorDist2 = d2;
                alvoGuardaCache = g;
            }
        }
        if (alvoGuardaCache != null) return alvoGuardaCache.transform;

        if (dono == BaseController.Dono.Inimigo)
        {
            LiderController liderJog = RegistroOrbit.Lider;
            if (liderJog != null && !liderJog.estaMorto && !liderJog.estaVoando)
            {
                float dx = liderJog.transform.position.x - meuX;
                float dz = liderJog.transform.position.z - meuZ;
                if (dx * dx + dz * dz <= menorDist2)
                    alvoLiderCache = liderJog.transform;
            }
        }
        else if (dono == BaseController.Dono.Jogador)
        {
            InimigoIA liderIni = RegistroOrbit.Inimigo;
            if (liderIni != null && !liderIni.estaMorto && liderIni.gameObject.activeInHierarchy && !liderIni.estaVoando)
            {
                float dx = liderIni.transform.position.x - meuX;
                float dz = liderIni.transform.position.z - meuZ;
                if (dx * dx + dz * dz <= menorDist2)
                    alvoLiderCache = liderIni.transform;
            }
        }
        return alvoLiderCache;
    }

    private bool LiderAlvoValido()
    {
        if (dono == BaseController.Dono.Inimigo)
        {
            LiderController liderJog = RegistroOrbit.Lider;
            return liderJog != null && !liderJog.estaMorto &&
                !liderJog.estaVoando &&
                alvoLiderCache == liderJog.transform;
        }
        if (dono == BaseController.Dono.Jogador)
        {
            InimigoIA liderIni = RegistroOrbit.Inimigo;
            return liderIni != null && !liderIni.estaMorto &&
                liderIni.gameObject.activeInHierarchy &&
                !liderIni.estaVoando &&
                alvoLiderCache == liderIni.transform;
        }
        return false;
    }

    // Posição do líder do próprio lado (para a ordem Seguir dos
    // dois lados), ou null se ele não existe/está morto/inativo.
    private Vector3? PosicaoLiderDoLado()
    {
        if (dono == BaseController.Dono.Jogador)
        {
            LiderController lider = RegistroOrbit.Lider;
            if (lider != null && !lider.estaMorto)
                return lider.transform.position;
        }
        else if (dono == BaseController.Dono.Inimigo)
        {
            InimigoIA liderIni = RegistroOrbit.Inimigo;
            if (liderIni != null && !liderIni.estaMorto &&
                liderIni.gameObject.activeInHierarchy)
                return liderIni.transform.position;
        }
        return null;
    }

    private BaseController BuscarProximaBaseParaConquistar()
    {
        if (GameManager.Instance.todasAsBases == null) return null;

        // Objetivo indicado pelo comandante inimigo (foco de
        // captura, segunda frente ou empurrão direto na central):
        // manda enquanto a base não for do mesmo dono. Sem
        // indicação (jogador, creep sem ordem), vale o padrão
        // abaixo, igual a antes.
        if (baseObjetivoIA != null &&
            baseObjetivoIA.gameObject.activeInHierarchy &&
            baseObjetivoIA.dono != dono)
            return baseObjetivoIA;

        // Cache de 0,4 s validado a cada quadro: se a base-alvo foi
        // dominada pelo meu lado (ou sumiu), rebusca na hora; senão
        // a tropa marchando não revarre as bases todo quadro.
        if (baseAlvoCache != null &&
            baseAlvoCache.gameObject.activeInHierarchy &&
            baseAlvoCache.dono != dono &&
            Time.time < proximaBuscaBase)
            return baseAlvoCache;
        proximaBuscaBase = Time.time + 0.4f;

        BaseController melhorPosto = null;
        float menorDistPosto2 = float.MaxValue;
        BaseController baseCentralInimiga = null;

        foreach (BaseController b in GameManager.Instance.todasAsBases)
        {
            if (b == null || !b.gameObject.activeInHierarchy || b.dono == dono) continue;
            // Sobrevivência: posto não-central é portal de
            // invasão invulnerável, não objetivo (tropa do
            // jogador e Médico em Avançar iam até ele e ficavam
            // atirando/parados no ponto de nascimento da horda).
            if (GameManager.modoSelecionado ==
                    GameManager.ModoJogo.Sobrevivencia &&
                !b.ehBaseCentral) continue;

            if (b.ehBaseCentral)
            {
                baseCentralInimiga = b;
            }
            else
            {
                float dx = b.transform.position.x - posicaoCache.x;
                float dz = b.transform.position.z - posicaoCache.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < menorDistPosto2)
                {
                    menorDistPosto2 = d2;
                    melhorPosto = b;
                }
            }
        }

        baseAlvoCache = (melhorPosto != null) ? melhorPosto : baseCentralInimiga;
        return baseAlvoCache;
    }

    // Um ciclo de tiro da tropa, pelo tipo de tiro da categoria:
    // veículo dispara UM obús com o dano inteiro; infantaria abre
    // uma rajada de 3 pulsos de dano/3 (o primeiro sai já, os
    // outros dois saem do Update, remirando este alvo). O dano
    // total do ciclo e a cadência são os do catálogo nos dois
    // casos — só a entrega muda.
    private void AtirarEm(Transform alvo)
    {
        if (tipoTropa == IdTropaMedico ||
            tipoTropa == IdTropaGerador || alvo == null) return;
        if (CategoriaDeTiro == CategoriaTiro.Veiculo)
        {
            DispararUm(alvo.position, dano, true);
            return;
        }
        danoPorPulsoRajada = dano / PulsosRajadaInfantaria;
        pulsosRajadaRestantes = PulsosRajadaInfantaria - 1;
        cronometroRajada = IntervaloRajadaInfantaria;
        alvoRajada = alvo;
        DispararUm(alvo.position, danoPorPulsoRajada, false);
    }

    // Um projétil só, com a cara da categoria:
    // - Veículo: feixe grosso (artilharia/orbital: míssil),
    //   mais lento (20 m/s),
    //   nasce na boca do canhão, núcleo esbranquiçado de quente,
    //   halo/rastro/impacto maiores e som do tipo mais presente.
    // - Infantaria: feixe fino e comprido na direção do tiro,
    //   rápido (29 m/s), cor pura
    //   da facção, halo/rastro/impacto menores e som mais baixo
    //   por pulso (são 3 por ciclo).
    // Halo, rastro, faíscas e flash já respeitam qualidade Baixa
    // e "reduzir clarões" dentro do Projetil/EfeitosOrbit; aqui
    // só entram os fatores de tamanho de cada categoria.
    private void DispararUm(Vector3 alvoPos, float danoDisparo,
        bool ehVeiculo)
    {
        // Batedora ET e Soldado atiram da ponta da arma na mão (o
        // soldado, da mão enquanto a arma não existe); veículo
        // atira da altura do canhão; as demais, do centro do
        // corpo, como sempre.
        Vector3 origem = soldadoET != null
            ? soldadoET.PosicaoBocaArma()
            : soldadoRecruta != null
                ? soldadoRecruta.PosicaoBocaArma()
                : transform.position + Vector3.up *
                    (tipoTropa == IdTropaTorreFixa ? 0.80f
                        : ehVeiculo ? 0.55f : 0.4f);
        Vector3 dir = (new Vector3(alvoPos.x, origem.y, alvoPos.z) - origem).normalized;
        if (dir.sqrMagnitude < 0.001f) dir = transform.forward;
        tempoDesdeTiro = 0f;

        Color corFaccaoTiro = dono == BaseController.Dono.Jogador
            ? Color.cyan : new Color(1f, 0.35f, 0.2f);
        // Obús com núcleo quente (cor da facção clareada); tracer
        // na cor pura da facção. A leitura de lado não muda.
        Color cor = ehVeiculo
            ? Color.Lerp(corFaccaoTiro, Color.white, 0.28f)
            : corFaccaoTiro;
        // Clarão de boca: canhão de veículo estoura maior que
        // arma de mão (Faiscas já corta na Baixa e amortece com
        // "reduzir clarões", e tem trava de frequência própria).
        EfeitosOrbit.Faiscas(origem + dir * (ehVeiculo ? 0.85f : 0.65f),
            ehVeiculo ? cor
                : dono == BaseController.Dono.Jogador
                    ? Color.cyan : new Color(1f, 0.45f, 0.20f),
            ehVeiculo ? 9 : 3);

        // Timbre de tiro próprio de cada tipo do catálogo (os
        // veículos já têm timbre grave com sub no SonsOrbit; a
        // infantaria, agudo — a rajada repete o dela 3 vezes).
        SonsOrbit.TocarTiroTropa(tipoTropa,
            ehVeiculo ? 0.40f : 0.26f, origem);

        // Projétil reusado do pool. Nasce um pouco à frente da
        // origem (boca do canhão/arma), já virado na direção do
        // tiro para o tracer esticado apontar para o alvo.
        float velocidadeTiro = ehVeiculo ? 20f : 29f;
        Vector3 boca = origem + dir * (ehVeiculo ? 0.55f : 0.25f);
        Projetil p = Projetil.ObterEsfera(boca,
            Quaternion.LookRotation(dir), ehVeiculo ? 0.44f : 0.17f);
        p.transform.localScale = ehVeiculo
            ? new Vector3(0.44f, 0.44f, 0.58f)
            : new Vector3(0.17f, 0.17f, 0.62f);
        p.velocidade = velocidadeTiro;
        // Vida do projétil pela distância que ele precisa cobrir
        // (alcance + folga), em vez dos 3 s cheios: a rajada não
        // enche a tela de tracers perdidos voando pelo mapa e o
        // obús não acerta coisa muito atrás do alvo. A folga de
        // 0,6 s cobre alvo recuando na borda do alcance.
        p.tempoVida = Mathf.Max(0.9f,
            alcanceAtaque / velocidadeTiro + 0.6f);
        p.fatorHaloTiro = ehVeiculo ? 1.35f : 0.70f;
        p.fatorRastroTiro = ehVeiculo ? 1.50f : 0.75f;
        p.escalaImpactoTiro = ehVeiculo ? 1.45f : 0.65f;
        // Referencia AirMech: tiro e risco brilhante. So a
        // Artilharia (3) e o Canhao Orbital (8) lancam missil
        // com chama/fumaca; tanque/rover e infantaria, feixe.
        p.estiloVisual = (tipoTropa == 3 || tipoTropa == 8)
            ? EstiloVisualProjetil.Missil
            : EstiloVisualProjetil.Feixe;
        p.Lancar(dir, danoDisparo, dono, cor);
        p.tiroAereo = false;
    }

    public void ReceberDano(float quantia)
    {
        if (reciclada) return;
        vidaAtual -= quantia;
        if (vidaAtual <= 0f)
        {
            if (!morteJaContada)
            {
                morteJaContada = true;
                if (dono == BaseController.Dono.Inimigo)
                    ProgressoOrbit.RegistrarInimigoDerrotado();
            }
            float escalaExplosao = (tipoTropa >= 4 && tipoTropa != SoldadoETOrbit.IdTropa) ? 1.5f : 1f;
            EfeitosOrbit.Explosao(transform.position + Vector3.up * 0.4f, escalaExplosao);
            OndaVisual.CriarOnda(transform.position, Color.yellow, 2.5f, 0.25f);
            // Morte dos tipos grandes explode maior (com o grave novo);
            // os demais mantêm a explosão comum, um pouco mais presente
            // nos tipos pesados. Só som: dano/vida não mudam.
            int tipoSom = Mathf.Clamp(tipoTropa < 0 ? 0 : tipoTropa, 0, ArquivosModeloPorTipo.Length - 1);
            if (tipoSom == 4 || tipoSom == 8 || tipoSom == 9)
                SonsOrbit.TocarPosicional(SonsOrbit.Som.ExplosaoGrande,
                    0.42f, transform.position);
            else if (tipoSom == 2 || tipoSom == 3 || tipoSom == 7)
                SonsOrbit.TocarPosicional(SonsOrbit.Som.Explosao,
                    0.38f, transform.position);
            else
                SonsOrbit.TocarPosicional(SonsOrbit.Som.Explosao,
                    0.28f, transform.position);
            Destroy(gameObject);
        }
    }

    // Reciclar unidade (LiderController): sai de cena na hora
    // (SetActive(false) dispara o OnDisable que a tira do
    // RegistroOrbit, entao ninguem mira/cura uma tropa que ja
    // virou energia) e o Destroy limpa o objeto no fim do quadro.
    public void DesmontarParaReciclagem()
    {
        if (reciclada) return;
        reciclada = true;
        morteJaContada = true;
        pulsosRajadaRestantes = 0;
        alvoRajada = null;
        transform.SetParent(null);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    // ========================================================================
    // VISUAL PRÓPRIO POR TIPO (primitivas compostas ou FBX plugado)
    //
    // Cada um dos 10 tipos do catálogo tem forma e cor próprias, com peças na
    // cor da facção. Se o Edlu subir o FBX do tipo em
    // Assets/Resources/Modelos3D/Soldados/ (Tropa_0_SoldadoRecruta.fbx,
    // Tropa_2_TanqueBlindado.fbx...; nomes antigos também valem),
    // o modelo dele entra no lugar, alinhado e na altura certa sozinho.
    // ========================================================================

    // Nome novo com número e nome da tropa; o carregador do
    // ModeloOrbit também acha o nome antigo (Tropa_Soldado, Chao_0...).
    private static readonly string[] ArquivosModeloPorTipo =
    {
        "Modelos3D/Tropa_0_SoldadoRecruta",    // 0 (era Tropa_Soldado)
        "Modelos3D/Tropa_1_AtiradorPreciso",   // 1 (era Tropa_Atirador)
        "Modelos3D/Tropa_2_TanqueBlindado",    // 2 (era Tropa_Tanque)
        "Modelos3D/Tropa_3_ArtilhariaPesada",  // 3 (era Tropa_Artilharia)
        "Modelos3D/Tropa_4_ColossoDeCerco",    // 4 (era Tropa_Colosso)
        "Modelos3D/Tropa_5_CorredorMutante",   // 5 (era Tropa_Corredor)
        "Modelos3D/Tropa_6_SniperAlienigena",  // 6 (era Tropa_Sniper)
        "Modelos3D/Tropa_7_WalkerDePlasma",    // 7 (era Tropa_Walker)
        "Modelos3D/Tropa_8_CanhaoOrbital",     // 8 (era Tropa_Orbital)
        "Modelos3D/Tropa_9_TitaDestruidor",    // 9 (era Tropa_Tita)
        "Modelos3D/Tropa_10_RoverBlindado",    // 10 Rover (era Chao_0)
        "Modelos3D/Tropa_11_ET",               // 11 ET (Soldados/;
                                               // antigo Personagem_1_*)
        "Modelos3D/Tropa_12_CaminhaoMedico",   // 12 Caminhão Médico
                                               // (Soldados/)
        "Modelos3D/Tropa_13_TorreFixa",        // 13 Torre Fixa
                                               // (estrutura; sem FBX,
                                               // forma por código)
        "Modelos3D/Tropa_14_GeradorEnergia"    // 14 Gerador de Energia
                                               // (estrutura; idem)
    };

    private static readonly float[] AlturaAlvoPorTipo =
    {
        1.30f, 1.45f, 1.05f, 1.35f, 1.95f, 1.25f, 1.60f, 1.75f, 1.85f, 2.45f, 1.10f, 1.65f, 1.25f, 1.90f, 1.55f
    };

    private static readonly Color[] CoresPorTipo =
    {
        new Color(0.35f, 0.45f, 0.30f), // 0 Soldado: verde militar
        new Color(0.30f, 0.38f, 0.48f), // 1 Atirador: azul acinzentado
        new Color(0.32f, 0.36f, 0.28f), // 2 Tanque: verde blindado
        new Color(0.45f, 0.36f, 0.24f), // 3 Artilharia: marrom areia
        new Color(0.28f, 0.28f, 0.34f), // 4 Colosso: grafite
        new Color(0.35f, 0.72f, 0.25f), // 5 Corredor: verde mutante
        new Color(0.45f, 0.62f, 0.55f), // 6 Sniper ET: verde alien
        new Color(0.40f, 0.30f, 0.55f), // 7 Walker: roxo plasma
        new Color(0.55f, 0.45f, 0.25f), // 8 Orbital: dourado escuro
        new Color(0.38f, 0.22f, 0.22f), // 9 Titã: vermelho escuro
        new Color(0.85f, 0.88f, 0.92f), // 10 Rover: branco da Vanguarda
        new Color(0.30f, 0.68f, 0.66f), // 11 Batedora ET: verde-água ET
        new Color(0.93f, 0.95f, 0.96f), // 12 Caminhão Médico: branco
        new Color(0.30f, 0.36f, 0.44f), // 13 Torre Fixa: aço azulado
        new Color(0.42f, 0.46f, 0.52f)  // 14 Gerador: cinza industrial
    };

    public static Color CorDoTipo(int tipo)
    {
        return CoresPorTipo[Mathf.Clamp(tipo, 0, CoresPorTipo.Length - 1)];
    }

    public static float AlturaAlvoDoTipo(int tipo)
    {
        return AlturaAlvoPorTipo[Mathf.Clamp(tipo, 0, AlturaAlvoPorTipo.Length - 1)];
    }

    // Diâmetro (m) da sombra de contato no chão, pela pegada de cada tipo
    // (tanque/walker são largos e baixos; titã é o maior de todos).
    private static readonly float[] DiametroSombraPorTipo =
    {
        1.00f, 0.95f, 1.50f, 1.45f, 1.70f, 1.05f, 0.95f, 1.55f, 1.50f, 2.10f, 1.45f, 1.05f, 1.65f, 1.70f, 1.75f
    };

    public static float DiametroSombraDoTipo(int tipo)
    {
        return DiametroSombraPorTipo[
            Mathf.Clamp(tipo, 0, DiametroSombraPorTipo.Length - 1)];
    }

    // Monta (ou remonta) o visual desta tropa. Chamado no Start; a base
    // preenche tipoTropa/corFaccao/visualExterno antes disso.
    public void AplicarVisual()
    {
        int tipo = Mathf.Clamp(tipoTropa < 0 ? 0 : tipoTropa, 0, ArquivosModeloPorTipo.Length - 1);

        // Sombra de contato vale para qualquer visual (FBX plugado, forma
        // por código e até prefab do Inspector): é filha da raiz, não do
        // visual, então não briga com o suporte alinhado ao mundo.
        diametroSombra = DiametroSombraPorTipo[tipo];
        sombraContato = CriarSombraContato(transform, diametroSombra);
        sombraVisivel = sombraContato.gameObject.activeSelf;

        // Fases sorteadas: o esquadrão não marcha nem respira em uníssono.
        faseBalanco = Random.Range(0f, Mathf.PI * 2f);
        faseRespiracao = Random.Range(0f, Mathf.PI * 2f);
        intensidadeAndar = 0f;
        velocidadeSuave = 0f;
        tempoDesdeTiro = 999f;
        recuoTiro = 0f;

        if (visualExterno)
        {
            // Prefab do Inspector de estrutura: topo/núcleo só
            // se o prefab tiver as peças com estes nomes.
            pecaGiratoriaTorre = transform.Find("Torre_Giratoria");
            nucleoGerador = transform.Find("Nucleo_Gerador");
            if (nucleoGerador != null)
                escalaNucleoGerador = nucleoGerador.localScale;
            anelGerador = transform.Find("Anel_Gerador");
            visualTropa = null;
            posicaoAnteriorAnimacao = transform.position;
            animacaoInicializada = true;
            return;
        }

        // Remove visual anterior (ex.: tropa clonada de outra em campo).
        Transform antigo = transform.Find("Visual_Tropa");
        if (antigo != null) Destroy(antigo.gameObject);

        // O visual é montado em metros; compensa a escala da raiz (que vem
        // do catálogo) para não deformar a forma.
        Vector3 escalaRaiz = transform.localScale;
        Vector3 compensacao = new Vector3(
            Mathf.Abs(escalaRaiz.x) > 0.01f ? 1f / escalaRaiz.x : 1f,
            Mathf.Abs(escalaRaiz.y) > 0.01f ? 1f / escalaRaiz.y : 1f,
            Mathf.Abs(escalaRaiz.z) > 0.01f ? 1f / escalaRaiz.z : 1f);

        GameObject visual = CriarVisualTropa(transform, tipo, corFaccao, compensacao, this);
        pecaGiratoriaTorre = visual.transform.Find("Torre_Giratoria");
        nucleoGerador = visual.transform.Find("Nucleo_Gerador");
        if (nucleoGerador != null)
            escalaNucleoGerador = nucleoGerador.localScale;
        anelGerador = visual.transform.Find("Anel_Gerador");
        soldadoET = visual.GetComponent<SoldadoETOrbit>();
        soldadoRecruta = visual.GetComponent<SoldadoRecrutaOrbit>();
        visualTropa = visual.transform;
        // Raiz fica 0,5 m acima do solo: pés do visual no chão.
        visualPosicaoBase = new Vector3(0f, -0.5f * compensacao.y, 0f);
        visualTropa.localPosition = visualPosicaoBase;

        // Esconde a cápsula/modelo genérico de origem (prefabTropa, clone):
        // quem aparece é o visual do tipo. Modelo próprio por tipo entra
        // pelo prefabsSoldados3D (visualExterno) ou pelo FBX de Resources.
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            if (r.transform.IsChildOf(visualTropa)) continue;
            if (r.gameObject.name.Contains("BarraVida")) continue;
            if (r.gameObject.name.StartsWith("Efeito")) continue; // sombra de contato
            r.enabled = false;
        }

        posicaoAnteriorAnimacao = transform.position;
        animacaoInicializada = true;
    }

    // Cria o visual de um tipo sob o pai dado (tropa ou guarda neutro).
    // Tenta o FBX do tipo; sem FBX, monta a forma composta por código.
    public static GameObject CriarVisualTropa(
        Transform pai, int tipo, Color corFaccao, Vector3 compensacaoEscala,
        TropaController tropaDona = null, float alturaAlvo = -1f)
    {
        int tipoSeguro = Mathf.Clamp(tipo, 0, ArquivosModeloPorTipo.Length - 1);
        GameObject visual = new GameObject("Visual_Tropa");
        visual.transform.SetParent(pai, false);
        visual.transform.localScale = compensacaoEscala;

        // Soldado básico (robô azul do Tripo, tropa 0): personagem
        // animado, arma depois (SoldadoRecrutaOrbit). Sem o FBX
        // novo/clips, cai na forma primitiva — extrair o pacote do
        // soldado antes de testar, senão o modelo antigo some.
        if (tipoSeguro == SoldadoRecrutaOrbit.IdTropa)
        {
            if (SoldadoRecrutaOrbit.TentarMontar(visual, corFaccao, tropaDona,
                    alturaAlvo > 0.1f
                        ? alturaAlvo : AlturaAlvoPorTipo[tipoSeguro]))
                return visual;
            MontarVisualPrimitivo(visual.transform, tipoSeguro, corFaccao);
            return visual;
        }

        // Batedora ET: personagem animado + arma na mão
        // (SoldadoETOrbit). Sem o FBX do personagem, cai na forma
        // primitiva abaixo, como as outras tropas sem modelo.
        if (tipoSeguro == SoldadoETOrbit.IdTropa)
        {
            if (SoldadoETOrbit.TentarMontar(visual, corFaccao, tropaDona,
                    alturaAlvo > 0.1f
                        ? alturaAlvo : AlturaAlvoPorTipo[tipoSeguro]))
                return visual;
            // Sem FBX/clips: forma primitiva direto (não plugar o FBX
            // cru pelo caminho genérico, que viria em pose de descanso).
            MontarVisualPrimitivo(visual.transform, tipoSeguro, corFaccao);
            return visual;
        }

        GameObject modelo = ModeloOrbit.Plugar(
            visual.transform, ArquivosModeloPorTipo[tipoSeguro],
            new ModeloOrbit.Opcoes
            {
                nomeSuporte = "Modelo_Tropa",
                tamanhoAlvo = AlturaAlvoPorTipo[tipoSeguro],
                usarAltura = true,
                ancoragem = ModeloOrbit.Ancoragem.Base,
                giroYGraus = ModeloOrbit.AjusteGiro.GiroTropa(tipoSeguro),
                aplicarTint = true,
                corTint = corFaccao,
                forcaTint = 0.35f
            });
        if (modelo != null) return visual;

        MontarVisualPrimitivo(visual.transform, tipoSeguro, corFaccao);
        return visual;
    }

    // ========================================================================
    // TROPAS COM VIDA (só visual: não toca velocidade, dano, alcance nem IA)
    //
    // Tudo é aplicado no Visual_Tropa (a embalagem que guarda o suporte do
    // FBX ou as peças por código), nunca no transform de gameplay. A fase
    // do passo avança pela DISTÂNCIA andada (comprimento do passo por
    // tipo), então o balanço é proporcional à velocidade e não desliza;
    // uma intensidade suavizada liga/desliga o ciclo sem tranco ao parar.
    // O bob é sempre >= 0: os pés levantam, nunca afundam no chão.
    // ========================================================================
    private void AtualizarAnimacaoVisual()
    {
        // FPS batalha v35: longe da camera nao gasta matematica de
        // bob/inclinacao/recuo -- so mantem a posicao anterior em dia
        // para nao dar salto quando voltar para a tela.
        if (LongeDaCamera())
        {
            posicaoAnteriorAnimacao = transform.position;
            animacaoInicializada = true;
            if (tempoDesdeTiro < 10f) tempoDesdeTiro += Time.deltaTime;
            return;
        }
        float dt = Time.deltaTime;
        if (!animacaoInicializada)
        {
            posicaoAnteriorAnimacao = transform.position;
            animacaoInicializada = true;
        }

        Vector3 deslocamento = transform.position - posicaoAnteriorAnimacao;
        deslocamento.y = 0f;
        posicaoAnteriorAnimacao = transform.position;

        // Carregada pela nave (ou recém-solta): o deslocamento é da nave/
        // do pouso, não passo da tropa. O teto também ignora teleporte.
        bool soltaAgora = estavaSendoCarregada && !sendoCarregada;
        float distancia = (sendoCarregada || soltaAgora)
            ? 0f : deslocamento.magnitude;
        float distanciaMaxima = velocidade * dt * 1.6f + 0.02f;
        if (distancia > distanciaMaxima) distancia = distanciaMaxima;

        float velocidadeReal = dt > 0f ? distancia / dt : 0f;
        velocidadeSuave = Mathf.Lerp(velocidadeSuave, velocidadeReal,
            1f - Mathf.Exp(-dt * 9f));
        float alvoIntensidade = sendoCarregada ? 0f
            : Mathf.Clamp01(velocidadeSuave / Mathf.Max(velocidade * 0.85f, 0.1f));
        intensidadeAndar = Mathf.MoveTowards(intensidadeAndar, alvoIntensidade,
            dt * (alvoIntensidade > intensidadeAndar ? 5f : 3.5f));

        int tipo = Mathf.Clamp(tipoTropa < 0 ? 0 : tipoTropa, 0, ArquivosModeloPorTipo.Length - 1);
        bool pesado = tipo == 2 || tipo == 4 || tipo == 7 || tipo == 9 || tipo == IdTropaMedico;
        bool corredor = tipo == 5;

        // Um ciclo = dois passos. Os comprimentos são maiores que a
        // passada real de propósito: a velocidade de jogo é de corrida
        // (2,6 a 7,2 m/s) e passo realista viraria tremedeira. Assim o
        // bob fica em torno de 2 a 4 batidas por segundo, por tipo.
        float comprimentoCiclo = pesado ? 2.60f : (corredor ? 3.40f : 2.90f);
        if (distancia > 0.0001f)
            faseBalanco += distancia * (Mathf.PI * 2f / comprimentoCiclo);

        // Direção do movimento no espaço da tropa, para inclinar o corpo
        // para onde ela realmente vai (inclusive no meio da curva).
        if (distancia > 0.001f && deslocamento.sqrMagnitude > 0.000001f)
        {
            Vector3 dirMovimento = deslocamento.normalized;
            Vector3 local = new Vector3(
                Vector3.Dot(dirMovimento, transform.right), 0f,
                Vector3.Dot(dirMovimento, transform.forward));
            direcaoMovimentoLocal = Vector3.Lerp(direcaoMovimentoLocal, local,
                1f - Mathf.Exp(-dt * 7f));
            if (direcaoMovimentoLocal.sqrMagnitude > 0.0001f)
                direcaoMovimentoLocal.Normalize();
        }

        if (tempoDesdeTiro < 10f) tempoDesdeTiro += dt;
        // Recuo pela categoria de tiro: o obús do veículo empurra
        // o casco por mais tempo; cada pulso da rajada de
        // infantaria é um coice curto (o próximo pulso renova).
        bool ehVeiculoTiro =
            CategoriaTiroDoTipo(tipo) == CategoriaTiro.Veiculo;
        float duracaoRecuo = ehVeiculoTiro ? 0.46f
            : pesado ? 0.36f : (corredor ? 0.24f : 0.28f);
        recuoTiro = CurvaRecuoTiro(tempoDesdeTiro, duracaoRecuo);

        float senoPasso = Mathf.Sin(faseBalanco);
        float fatorBob = senoPasso * senoPasso * intensidadeAndar;

        // Longe demais da câmera para estar na tela (borda visível
        // no zoom máximo fica a ~81 m; 95 m é margem segura): o
        // bob/sombra não são escritos neste quadro. Intensidade,
        // fase e relógio do tiro acima continuam atualizando, então
        // ao voltar para a tela a animação retoma sem salto.
        if (LongeDaCamera()) return;

        // Sombra de contato: some enquanto carregada e encolhe no topo do
        // bob (a tropa "descola" do chão), esticando um pouco ao andar.
        if (sombraContato != null)
        {
            bool visivel = !sendoCarregada;
            if (visivel != sombraVisivel)
            {
                sombraContato.gameObject.SetActive(visivel);
                sombraVisivel = visivel;
            }
            if (visivel)
                PosicionarSombraContato(sombraContato, diametroSombra,
                    fatorBob, intensidadeAndar);
        }

        if (visualTropa == null) return; // prefab externo: só a sombra

        // Estrutura fixa não respira/balança/recua: o visual fica
        // assentado (o topo da Torre e o núcleo do Gerador se
        // mexem por conta própria no AtualizarEstruturaFixa).
        if (EhEstrutura)
        {
            visualTropa.localPosition = visualPosicaoBase;
            visualTropa.localRotation = Quaternion.identity;
            return;
        }

        // Batedora ET e Soldado já animam pelos clips
        // (andar/parado/atirar): sem bob/inclinação por código por
        // cima, senão dobra.
        if (soldadoET != null || soldadoRecruta != null)
        {
            visualTropa.localPosition = visualPosicaoBase;
            visualTropa.localRotation = Quaternion.identity;
            return;
        }

        faseRespiracao += dt * 2.1f;
        float pesoParado = 1f - intensidadeAndar;

        float amplitudeBob = pesado ? 0.040f : (corredor ? 0.080f : 0.065f);
        // O giro do visual é em torno dos pés: inclinar/recuar mergulha a
        // ponta do pé ou o calcanhar. Esta folga compensa o mergulho.
        float folgaInclinacao = intensidadeAndar
                * (corredor ? 0.032f : (pesado ? 0.004f : 0.012f))
            + Mathf.Max(recuoTiro, 0f) * 0.020f;
        float bob = amplitudeBob * fatorBob + folgaInclinacao
            + (0.008f + 0.008f * Mathf.Sin(faseRespiracao))
                * pesoParado * (pesado ? 0.5f : 1f);

        float amplitudeBalanco = pesado ? 2.4f : (corredor ? 5.0f : 4.2f);
        float balancoLateral = senoPasso * amplitudeBalanco * intensidadeAndar
            + Mathf.Sin(faseRespiracao * 0.5f) * 0.5f * pesoParado;
        float giroOmbros = senoPasso * (pesado ? 1.0f : 2.0f) * intensidadeAndar;
        float desvioLateral = senoPasso * (pesado ? 0.040f : 0.025f)
            * intensidadeAndar;

        // Inclinação na direção do movimento + recuo para trás ao atirar.
        float inclinacaoMaxima = corredor ? 11f : (pesado ? 1.8f : 4.0f);
        float inclinacaoFrente = inclinacaoMaxima * intensidadeAndar
                * direcaoMovimentoLocal.z
            - recuoTiro * (pesado ? 5f : 7f)
            + Mathf.Sin(faseRespiracao) * 0.5f * pesoParado;
        float inclinacaoLateral = balancoLateral
            - inclinacaoMaxima * 0.55f * intensidadeAndar
                * direcaoMovimentoLocal.x;

        float amplitudeRecuo = ehVeiculoTiro ? 0.20f
            : pesado ? 0.15f : (corredor ? 0.10f : 0.11f);

        Vector3 escalaRaiz = transform.localScale;
        float compX = Mathf.Abs(escalaRaiz.x) > 0.01f ? 1f / escalaRaiz.x : 1f;
        float compY = Mathf.Abs(escalaRaiz.y) > 0.01f ? 1f / escalaRaiz.y : 1f;
        float compZ = Mathf.Abs(escalaRaiz.z) > 0.01f ? 1f / escalaRaiz.z : 1f;

        visualTropa.localPosition = visualPosicaoBase + new Vector3(
            desvioLateral * compX,
            bob * compY,
            -recuoTiro * amplitudeRecuo * compZ);
        visualTropa.localRotation = Quaternion.Euler(
            inclinacaoFrente, giroOmbros, inclinacaoLateral);
    }

    private static Camera cameraCacheVisual;

    // Verdadeiro quando a tropa está certamente fora da tela.
    // Câmera cacheada (Camera.main busca por tag a cada acesso).
    private bool LongeDaCamera()
    {
        if (cameraCacheVisual == null)
            cameraCacheVisual = Camera.main;
        if (cameraCacheVisual == null) return false;
        Vector3 cam = cameraCacheVisual.transform.position;
        float dx = posicaoCache.x - cam.x;
        float dz = posicaoCache.z - cam.z;
        return dx * dx + dz * dz > 95f * 95f;
    }

    // Curva do recuo (0..1): empurrão rápido para trás, retorno suave e
    // um fiapo de avanço no assentamento. Sem o salto de um quadro que o
    // recuo antigo tinha ao ligar em 1 de uma vez. Compartilhada com o
    // GuardaNeutro.
    public static float CurvaRecuoTiro(float tempoDesdeTiro, float duracao)
    {
        if (tempoDesdeTiro < 0f || tempoDesdeTiro >= duracao) return 0f;
        float subida = duracao * 0.22f;
        if (tempoDesdeTiro < subida)
        {
            float s = tempoDesdeTiro / subida;
            return s * s * (3f - 2f * s);
        }
        float r = (tempoDesdeTiro - subida) / (duracao - subida);
        float retorno = r * r * (3f - 2f * r);
        return 1f - retorno - 0.08f * Mathf.Sin(r * Mathf.PI) * r;
    }

    // ------------------------------------------------------------------
    // Sombra de contato (blob): disco escuro translúcido de borda suave
    // sob a unidade. Filha da raiz (que AjustarAlturaNoRelevo já mantém
    // em AlturaSolo + 0,5 todo quadro), então segue o relevo sem raycast
    // e sem chamada extra de altura. Fica 0,20 m acima do solo para não
    // sumir sob a estrada (+0,07), as faixas (+0,12) e a pracinha das
    // casinhas (topo em +0,175), onde os guardas ficam de pé. Malha e
    // material são compartilhados por todas as tropas/guardas.
    // ------------------------------------------------------------------
    private const float AlturaSombraSobreSolo = 0.20f;

    public static Transform CriarSombraContato(Transform pai, float diametro)
    {
        Transform existente = pai.Find("Efeito_SombraContato");
        GameObject sombra;
        if (existente != null)
        {
            sombra = existente.gameObject; // tropa clonada: reaproveita
        }
        else
        {
            sombra = new GameObject("Efeito_SombraContato");
            sombra.transform.SetParent(pai, false);
            sombra.AddComponent<MeshFilter>().sharedMesh = MalhaDiscoSombra();
            MeshRenderer mr = sombra.AddComponent<MeshRenderer>();
            mr.sharedMaterial = ModeloOrbit.MaterialTransparente(
                new Color(0.02f, 0.02f, 0.03f, 0.36f));
            mr.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            // Desenha cedo entre os transparentes: barra de vida, anéis e
            // água misturam por cima da sombra, não o contrário.
            mr.sortingOrder = -1;
        }
        PosicionarSombraContato(sombra.transform, diametro, 0f, 0f);
        return sombra.transform;
    }

    // Assenta o disco no chão compensando a escala da raiz (que vem do
    // catálogo, às vezes achatada): encolhimento = topo do bob (0..1),
    // esticamento = intensidade do andar (0..1). Sem alocação por quadro.
    public static void PosicionarSombraContato(
        Transform sombra, float diametro, float encolhimento, float esticamento)
    {
        if (sombra == null || sombra.parent == null) return;
        Vector3 escalaRaiz = sombra.parent.localScale;
        float compX = Mathf.Abs(escalaRaiz.x) > 0.01f ? 1f / escalaRaiz.x : 1f;
        float compY = Mathf.Abs(escalaRaiz.y) > 0.01f ? 1f / escalaRaiz.y : 1f;
        float compZ = Mathf.Abs(escalaRaiz.z) > 0.01f ? 1f / escalaRaiz.z : 1f;

        float tamanho = diametro * (1f - 0.09f * Mathf.Clamp01(encolhimento));
        sombra.localPosition = new Vector3(
            0f, (AlturaSombraSobreSolo - 0.5f) * compY, 0f);
        sombra.localRotation = Quaternion.identity;
        sombra.localScale = new Vector3(
            tamanho * (1f - 0.03f * esticamento) * compX,
            1f,
            tamanho * (1f + 0.07f * esticamento) * compZ);
    }

    private static Mesh malhaDiscoSombra;

    // Disco de diâmetro 1 no plano XZ com alfa radial (centro firme,
    // borda some): a borda suave esconde o corte do disco nas encostas.
    private static Mesh MalhaDiscoSombra()
    {
        if (malhaDiscoSombra != null) return malhaDiscoSombra;
        const int lados = 24;
        // centro + anel do meio + anel da borda
        Vector3[] vertices = new Vector3[1 + lados * 2];
        Color[] cores = new Color[vertices.Length];
        int[] triangulos = new int[lados * 9];

        vertices[0] = Vector3.zero;
        cores[0] = new Color(1f, 1f, 1f, 1f);
        for (int i = 0; i < lados; i++)
        {
            float angulo = i / (float)lados * Mathf.PI * 2f;
            float cos = Mathf.Cos(angulo);
            float sin = Mathf.Sin(angulo);
            vertices[1 + i] = new Vector3(cos * 0.28f, 0f, sin * 0.28f);
            cores[1 + i] = new Color(1f, 1f, 1f, 0.72f);
            vertices[1 + lados + i] = new Vector3(cos * 0.5f, 0f, sin * 0.5f);
            cores[1 + lados + i] = new Color(1f, 1f, 1f, 0f);
        }
        for (int i = 0; i < lados; i++)
        {
            int proximo = (i + 1) % lados;
            int t = i * 9;
            triangulos[t] = 0;
            triangulos[t + 1] = 1 + proximo;
            triangulos[t + 2] = 1 + i;
            triangulos[t + 3] = 1 + i;
            triangulos[t + 4] = 1 + proximo;
            triangulos[t + 5] = 1 + lados + i;
            triangulos[t + 6] = 1 + proximo;
            triangulos[t + 7] = 1 + lados + proximo;
            triangulos[t + 8] = 1 + lados + i;
        }

        malhaDiscoSombra = new Mesh { name = "DiscoSombra_Orbit" };
        malhaDiscoSombra.vertices = vertices;
        malhaDiscoSombra.colors = cores;
        malhaDiscoSombra.triangles = triangulos;
        malhaDiscoSombra.RecalculateNormals();
        malhaDiscoSombra.RecalculateBounds();
        return malhaDiscoSombra;
    }

    // ------------------------------------------------ formas compostas por tipo
    // Convenção: frente = +Z, pés em y=0, altura em metros (AlturaAlvoPorTipo).
    private static void MontarVisualPrimitivo(Transform raiz, int tipo, Color faccao)
    {
        Color corpo = CoresPorTipo[tipo];
        Color escuro = new Color(0.16f, 0.17f, 0.20f);
        Color metal = new Color(0.45f, 0.48f, 0.52f);
        Color pele = new Color(0.85f, 0.65f, 0.48f);

        switch (tipo)
        {
            case 1: // Atirador Preciso: alto e magro, rifle longo, capa
                Pernas(raiz, 0.62f, 0.13f, escuro);
                Parte(raiz, "Torso", PrimitiveType.Capsule, new Vector3(0f, 0.92f, 0f),
                    new Vector3(0.34f, 0.34f, 0.28f), corpo);
                Parte(raiz, "Colete_Faccao", PrimitiveType.Cube, new Vector3(0f, 0.95f, 0.10f),
                    new Vector3(0.36f, 0.42f, 0.14f), faccao);
                Parte(raiz, "Capa", PrimitiveType.Cube, new Vector3(0f, 0.78f, -0.20f),
                    new Vector3(0.40f, 0.85f, 0.05f), new Vector3(8f, 0f, 0f), corpo * 0.7f);
                Cabeca(raiz, 1.32f, pele, faccao);
                Parte(raiz, "Viseira", PrimitiveType.Cube, new Vector3(0f, 1.34f, 0.14f),
                    new Vector3(0.24f, 0.07f, 0.05f), Color.cyan, true);
                Rifle(raiz, new Vector3(0.16f, 1.02f, 0.34f), 0.95f, escuro);
                Parte(raiz, "Antena", PrimitiveType.Cylinder, new Vector3(-0.14f, 1.52f, -0.05f),
                    new Vector3(0.025f, 0.20f, 0.025f), metal, false, false);
                break;

            case 2: // Tanque Blindado: esteiras, casco, torre e canhão
                Parte(raiz, "Esteira_Esq", PrimitiveType.Cube, new Vector3(-0.42f, 0.22f, 0f),
                    new Vector3(0.30f, 0.44f, 1.25f), escuro);
                Parte(raiz, "Esteira_Dir", PrimitiveType.Cube, new Vector3(0.42f, 0.22f, 0f),
                    new Vector3(0.30f, 0.44f, 1.25f), escuro);
                for (int i = 0; i < 3; i++)
                {
                    float z = -0.42f + i * 0.42f;
                    Parte(raiz, "Roda_Esq", PrimitiveType.Cylinder, new Vector3(-0.58f, 0.22f, z),
                        new Vector3(0.30f, 0.06f, 0.30f), new Vector3(0f, 0f, 90f), metal, false, false);
                    Parte(raiz, "Roda_Dir", PrimitiveType.Cylinder, new Vector3(0.58f, 0.22f, z),
                        new Vector3(0.30f, 0.06f, 0.30f), new Vector3(0f, 0f, 90f), metal, false, false);
                }
                Parte(raiz, "Casco", PrimitiveType.Cube, new Vector3(0f, 0.52f, 0f),
                    new Vector3(0.85f, 0.34f, 1.15f), corpo);
                Parte(raiz, "Faixa_Faccao", PrimitiveType.Cube, new Vector3(0f, 0.62f, 0.30f),
                    new Vector3(0.87f, 0.12f, 0.50f), faccao);
                Parte(raiz, "Torre", PrimitiveType.Cylinder, new Vector3(0f, 0.82f, -0.08f),
                    new Vector3(0.62f, 0.20f, 0.62f), corpo * 1.1f);
                Parte(raiz, "Canhao", PrimitiveType.Cylinder, new Vector3(0f, 0.86f, 0.48f),
                    new Vector3(0.11f, 0.55f, 0.11f), new Vector3(90f, 0f, 0f), escuro);
                Parte(raiz, "Luz_Frontal", PrimitiveType.Sphere, new Vector3(0f, 0.55f, 0.60f),
                    new Vector3(0.13f, 0.13f, 0.08f), new Color(1f, 0.9f, 0.5f), true, false);
                Parte(raiz, "Antena", PrimitiveType.Cylinder, new Vector3(0.24f, 1.18f, -0.30f),
                    new Vector3(0.02f, 0.30f, 0.02f), metal, false, false);
                break;

            case 3: // Artilharia Pesada: canhão grosso inclinado, escudo, rodas
                Parte(raiz, "Plataforma", PrimitiveType.Cube, new Vector3(0f, 0.30f, 0f),
                    new Vector3(0.80f, 0.22f, 1.05f), corpo);
                Parte(raiz, "Roda_Esq", PrimitiveType.Cylinder, new Vector3(-0.48f, 0.34f, 0.18f),
                    new Vector3(0.62f, 0.10f, 0.62f), new Vector3(0f, 0f, 90f), escuro);
                Parte(raiz, "Roda_Dir", PrimitiveType.Cylinder, new Vector3(0.48f, 0.34f, 0.18f),
                    new Vector3(0.62f, 0.10f, 0.62f), new Vector3(0f, 0f, 90f), escuro);
                Parte(raiz, "Apoio_Traseiro", PrimitiveType.Cube, new Vector3(0f, 0.16f, -0.62f),
                    new Vector3(0.55f, 0.12f, 0.45f), new Vector3(18f, 0f, 0f), escuro);
                Parte(raiz, "Escudo_Faccao", PrimitiveType.Cube, new Vector3(0f, 0.72f, 0.42f),
                    new Vector3(0.85f, 0.70f, 0.08f), new Vector3(-14f, 0f, 0f), faccao);
                Parte(raiz, "Canhao", PrimitiveType.Cylinder, new Vector3(0f, 0.92f, 0.28f),
                    new Vector3(0.20f, 0.62f, 0.20f), new Vector3(58f, 0f, 0f), metal);
                Parte(raiz, "Boca_Canhao", PrimitiveType.Cylinder, new Vector3(0f, 1.22f, 0.58f),
                    new Vector3(0.26f, 0.14f, 0.26f), new Vector3(58f, 0f, 0f), escuro);
                Parte(raiz, "Caixa_Municao", PrimitiveType.Cube, new Vector3(-0.30f, 0.52f, -0.38f),
                    new Vector3(0.34f, 0.26f, 0.34f), corpo * 0.75f);
                Parte(raiz, "Caixa_Municao2", PrimitiveType.Cube, new Vector3(0.30f, 0.52f, -0.38f),
                    new Vector3(0.34f, 0.26f, 0.34f), corpo * 0.85f);
                break;

            case 4: // Colosso de Cerco: gigante de ombreiras e canhões duplos
                Pernas(raiz, 0.70f, 0.24f, escuro);
                Parte(raiz, "Torso", PrimitiveType.Cube, new Vector3(0f, 1.18f, 0f),
                    new Vector3(0.95f, 0.85f, 0.62f), corpo);
                Parte(raiz, "Peito_Faccao", PrimitiveType.Cube, new Vector3(0f, 1.28f, 0.33f),
                    new Vector3(0.70f, 0.55f, 0.08f), faccao);
                Parte(raiz, "Nucleo", PrimitiveType.Sphere, new Vector3(0f, 1.28f, 0.40f),
                    new Vector3(0.24f, 0.24f, 0.12f), faccao, true, false);
                Parte(raiz, "Ombreira_Esq", PrimitiveType.Sphere, new Vector3(-0.62f, 1.52f, 0f),
                    new Vector3(0.48f, 0.42f, 0.48f), corpo * 1.15f);
                Parte(raiz, "Ombreira_Dir", PrimitiveType.Sphere, new Vector3(0.62f, 1.52f, 0f),
                    new Vector3(0.48f, 0.42f, 0.48f), corpo * 1.15f);
                Parte(raiz, "Canhao_Esq", PrimitiveType.Cylinder, new Vector3(-0.62f, 1.62f, 0.38f),
                    new Vector3(0.14f, 0.42f, 0.14f), new Vector3(90f, 0f, 0f), escuro);
                Parte(raiz, "Canhao_Dir", PrimitiveType.Cylinder, new Vector3(0.62f, 1.62f, 0.38f),
                    new Vector3(0.14f, 0.42f, 0.14f), new Vector3(90f, 0f, 0f), escuro);
                Parte(raiz, "Braco_Esq", PrimitiveType.Cylinder, new Vector3(-0.66f, 1.02f, 0.05f),
                    new Vector3(0.22f, 0.42f, 0.22f), corpo * 0.9f);
                Parte(raiz, "Braco_Dir", PrimitiveType.Cylinder, new Vector3(0.66f, 1.02f, 0.05f),
                    new Vector3(0.22f, 0.42f, 0.22f), corpo * 0.9f);
                Parte(raiz, "Cabeca", PrimitiveType.Cube, new Vector3(0f, 1.78f, 0.05f),
                    new Vector3(0.34f, 0.30f, 0.34f), escuro);
                Parte(raiz, "Visor", PrimitiveType.Cube, new Vector3(0f, 1.80f, 0.24f),
                    new Vector3(0.26f, 0.07f, 0.04f), Color.red, true, false);
                break;

            case 5: // Corredor Mutante: inclinado, garras e espinhos
                Parte(raiz, "Perna_Esq", PrimitiveType.Cylinder, new Vector3(-0.16f, 0.32f, -0.08f),
                    new Vector3(0.15f, 0.36f, 0.15f), new Vector3(24f, 0f, 6f), corpo * 0.8f);
                Parte(raiz, "Perna_Dir", PrimitiveType.Cylinder, new Vector3(0.16f, 0.32f, 0.14f),
                    new Vector3(0.15f, 0.36f, 0.15f), new Vector3(-28f, 0f, -6f), corpo * 0.8f);
                Parte(raiz, "Torso", PrimitiveType.Capsule, new Vector3(0f, 0.82f, 0.08f),
                    new Vector3(0.40f, 0.40f, 0.34f), new Vector3(18f, 0f, 0f), corpo);
                Parte(raiz, "Faixa_Faccao", PrimitiveType.Cube, new Vector3(0f, 0.88f, 0.28f),
                    new Vector3(0.42f, 0.16f, 0.10f), new Vector3(18f, 0f, 0f), faccao);
                Parte(raiz, "Cabeca", PrimitiveType.Sphere, new Vector3(0f, 1.22f, 0.26f),
                    new Vector3(0.34f, 0.32f, 0.46f), corpo * 1.1f);
                Parte(raiz, "Olho_Esq", PrimitiveType.Sphere, new Vector3(-0.09f, 1.27f, 0.47f),
                    new Vector3(0.07f, 0.07f, 0.05f), new Color(1f, 0.85f, 0.2f), true, false);
                Parte(raiz, "Olho_Dir", PrimitiveType.Sphere, new Vector3(0.09f, 1.27f, 0.47f),
                    new Vector3(0.07f, 0.07f, 0.05f), new Color(1f, 0.85f, 0.2f), true, false);
                Parte(raiz, "Braco_Esq", PrimitiveType.Cylinder, new Vector3(-0.34f, 0.78f, 0.22f),
                    new Vector3(0.12f, 0.40f, 0.12f), new Vector3(38f, 0f, 14f), corpo);
                Parte(raiz, "Braco_Dir", PrimitiveType.Cylinder, new Vector3(0.34f, 0.78f, 0.22f),
                    new Vector3(0.12f, 0.40f, 0.12f), new Vector3(38f, 0f, -14f), corpo);
                ModeloOrbit.ParteCone(raiz, "Garra_Esq", new Vector3(-0.44f, 0.48f, 0.48f),
                    new Vector3(0.16f, 0.42f, 0.16f), new Vector3(115f, 0f, 0f), new Color(0.92f, 0.90f, 0.80f));
                ModeloOrbit.ParteCone(raiz, "Garra_Dir", new Vector3(0.44f, 0.48f, 0.48f),
                    new Vector3(0.16f, 0.42f, 0.16f), new Vector3(115f, 0f, 0f), new Color(0.92f, 0.90f, 0.80f));
                for (int i = 0; i < 3; i++)
                {
                    ModeloOrbit.ParteCone(raiz, "Espinho_Costas", new Vector3(0f, 1.02f - i * 0.20f, -0.16f - i * 0.04f),
                        new Vector3(0.14f, 0.34f - i * 0.05f, 0.14f), new Vector3(-32f, 0f, 0f), corpo * 0.65f);
                }
                break;

            case 6: // Sniper Alienígena: cabeça grande, olhos enormes, rifle fino
                Pernas(raiz, 0.68f, 0.11f, corpo * 0.8f);
                Parte(raiz, "Torso", PrimitiveType.Capsule, new Vector3(0f, 0.98f, 0f),
                    new Vector3(0.32f, 0.34f, 0.26f), corpo);
                Parte(raiz, "Colete_Faccao", PrimitiveType.Cube, new Vector3(0f, 1.00f, 0.09f),
                    new Vector3(0.34f, 0.40f, 0.12f), faccao);
                Parte(raiz, "Tanque_Costas", PrimitiveType.Cylinder, new Vector3(0f, 1.02f, -0.24f),
                    new Vector3(0.26f, 0.34f, 0.26f), metal);
                Parte(raiz, "Cabeca", PrimitiveType.Sphere, new Vector3(0f, 1.42f, 0.02f),
                    new Vector3(0.46f, 0.42f, 0.42f), new Color(0.62f, 0.78f, 0.62f));
                Parte(raiz, "Olho_Esq", PrimitiveType.Sphere, new Vector3(-0.12f, 1.46f, 0.20f),
                    new Vector3(0.13f, 0.17f, 0.07f), new Color(0.10f, 0.12f, 0.18f), true, false);
                Parte(raiz, "Olho_Dir", PrimitiveType.Sphere, new Vector3(0.12f, 1.46f, 0.20f),
                    new Vector3(0.13f, 0.17f, 0.07f), new Color(0.10f, 0.12f, 0.18f), true, false);
                Parte(raiz, "Antena_Esq", PrimitiveType.Cylinder, new Vector3(-0.14f, 1.70f, 0f),
                    new Vector3(0.02f, 0.16f, 0.02f), new Vector3(0f, 0f, 18f), metal, false, false);
                Parte(raiz, "Antena_Dir", PrimitiveType.Cylinder, new Vector3(0.14f, 1.70f, 0f),
                    new Vector3(0.02f, 0.16f, 0.02f), new Vector3(0f, 0f, -18f), metal, false, false);
                Rifle(raiz, new Vector3(0.15f, 1.06f, 0.40f), 1.15f, escuro);
                Parte(raiz, "Ponta_Plasma", PrimitiveType.Sphere, new Vector3(0.15f, 1.06f, 1.02f),
                    new Vector3(0.09f, 0.09f, 0.09f), new Color(0.45f, 1f, 0.65f), true, false);
                break;

            case 7: // Walker de Plasma: cabine alta sobre 4 pernas
                Vector3[] pes = new Vector3[]
                {
                    new Vector3(-0.52f, 0f, 0.42f), new Vector3(0.52f, 0f, 0.42f),
                    new Vector3(-0.52f, 0f, -0.42f), new Vector3(0.52f, 0f, -0.42f)
                };
                foreach (Vector3 pe in pes)
                {
                    float sinalX = Mathf.Sign(pe.x);
                    float sinalZ = Mathf.Sign(pe.z);
                    Parte(raiz, "Perna_Walker", PrimitiveType.Cylinder,
                        new Vector3(pe.x * 0.72f, 0.48f, pe.z * 0.72f),
                        new Vector3(0.13f, 0.58f, 0.13f),
                        new Vector3(sinalZ * 22f, 0f, -sinalX * 22f), escuro);
                    Parte(raiz, "Pe_Walker", PrimitiveType.Cube,
                        new Vector3(pe.x, 0.05f, pe.z),
                        new Vector3(0.26f, 0.10f, 0.34f), metal);
                }
                Parte(raiz, "Cabine", PrimitiveType.Sphere, new Vector3(0f, 1.22f, 0f),
                    new Vector3(0.82f, 0.72f, 0.92f), corpo);
                Parte(raiz, "Faixa_Faccao", PrimitiveType.Cube, new Vector3(0f, 1.34f, 0.36f),
                    new Vector3(0.60f, 0.18f, 0.22f), faccao);
                Parte(raiz, "Olho_Plasma", PrimitiveType.Sphere, new Vector3(0f, 1.24f, 0.46f),
                    new Vector3(0.22f, 0.22f, 0.12f), new Color(0.75f, 0.45f, 1f), true, false);
                Parte(raiz, "Canhao_Esq", PrimitiveType.Cylinder, new Vector3(-0.48f, 1.10f, 0.34f),
                    new Vector3(0.10f, 0.40f, 0.10f), new Vector3(90f, 0f, 0f), escuro);
                Parte(raiz, "Canhao_Dir", PrimitiveType.Cylinder, new Vector3(0.48f, 1.10f, 0.34f),
                    new Vector3(0.10f, 0.40f, 0.10f), new Vector3(90f, 0f, 0f), escuro);
                Parte(raiz, "Antena", PrimitiveType.Cylinder, new Vector3(0.20f, 1.72f, -0.20f),
                    new Vector3(0.02f, 0.26f, 0.02f), metal, false, false);
                Parte(raiz, "Ponta_Antena", PrimitiveType.Sphere, new Vector3(0.20f, 1.99f, -0.20f),
                    new Vector3(0.07f, 0.07f, 0.07f), new Color(0.75f, 0.45f, 1f), true, false);
                break;

            case 8: // Canhão Orbital: plataforma flutuante e canhão para o céu
                Parte(raiz, "Sombra_Base", PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f),
                    new Vector3(1.05f, 0.06f, 1.05f), escuro);
                Parte(raiz, "Plataforma", PrimitiveType.Cylinder, new Vector3(0f, 0.42f, 0f),
                    new Vector3(1.10f, 0.14f, 1.10f), corpo);
                Parte(raiz, "Anel_Faccao", PrimitiveType.Cylinder, new Vector3(0f, 0.52f, 0f),
                    new Vector3(0.92f, 0.07f, 0.92f), faccao);
                Parte(raiz, "Torre", PrimitiveType.Cylinder, new Vector3(0f, 0.82f, -0.10f),
                    new Vector3(0.55f, 0.34f, 0.55f), corpo * 1.1f);
                Parte(raiz, "Canhao_Orbital", PrimitiveType.Cylinder, new Vector3(0f, 1.28f, 0.22f),
                    new Vector3(0.22f, 0.68f, 0.22f), new Vector3(48f, 0f, 0f), metal);
                Parte(raiz, "Boca_Orbital", PrimitiveType.Cylinder, new Vector3(0f, 1.62f, 0.55f),
                    new Vector3(0.32f, 0.16f, 0.32f), new Vector3(48f, 0f, 0f), escuro);
                Parte(raiz, "Nucleo", PrimitiveType.Sphere, new Vector3(0f, 0.86f, 0.24f),
                    new Vector3(0.26f, 0.26f, 0.16f), new Color(1f, 0.75f, 0.25f), true, false);
                Parte(raiz, "Painel_Esq", PrimitiveType.Cube, new Vector3(-0.58f, 0.78f, -0.18f),
                    new Vector3(0.06f, 0.55f, 0.70f), new Vector3(0f, 0f, 14f), new Color(0.16f, 0.28f, 0.55f));
                Parte(raiz, "Painel_Dir", PrimitiveType.Cube, new Vector3(0.58f, 0.78f, -0.18f),
                    new Vector3(0.06f, 0.55f, 0.70f), new Vector3(0f, 0f, -14f), new Color(0.16f, 0.28f, 0.55f));
                break;

            case 9: // Titã Destruidor: o maior de todos, braço-canhão gigante
                Pernas(raiz, 0.85f, 0.30f, escuro);
                Parte(raiz, "Torso", PrimitiveType.Cube, new Vector3(0f, 1.48f, 0f),
                    new Vector3(1.20f, 1.05f, 0.78f), corpo);
                Parte(raiz, "Peito_Faccao", PrimitiveType.Cube, new Vector3(0f, 1.60f, 0.41f),
                    new Vector3(0.88f, 0.68f, 0.08f), faccao);
                Parte(raiz, "Nucleo", PrimitiveType.Sphere, new Vector3(0f, 1.60f, 0.48f),
                    new Vector3(0.32f, 0.32f, 0.14f), new Color(1f, 0.45f, 0.15f), true, false);
                Parte(raiz, "Ombreira_Esq", PrimitiveType.Cube, new Vector3(-0.78f, 1.92f, 0f),
                    new Vector3(0.52f, 0.42f, 0.62f), corpo * 1.15f);
                Parte(raiz, "Ombreira_Dir", PrimitiveType.Cube, new Vector3(0.78f, 1.92f, 0f),
                    new Vector3(0.52f, 0.42f, 0.62f), corpo * 1.15f);
                Parte(raiz, "Braco_Canhao", PrimitiveType.Cylinder, new Vector3(0.84f, 1.42f, 0.42f),
                    new Vector3(0.30f, 0.62f, 0.30f), new Vector3(90f, 0f, 0f), escuro);
                Parte(raiz, "Boca_Canhao", PrimitiveType.Cylinder, new Vector3(0.84f, 1.42f, 1.08f),
                    new Vector3(0.38f, 0.18f, 0.38f), new Vector3(90f, 0f, 0f), metal);
                Parte(raiz, "Braco_Garra", PrimitiveType.Cylinder, new Vector3(-0.82f, 1.28f, 0.08f),
                    new Vector3(0.26f, 0.55f, 0.26f), new Vector3(12f, 0f, 8f), corpo * 0.9f);
                ModeloOrbit.ParteCone(raiz, "Garra_Tita", new Vector3(-0.92f, 0.78f, 0.28f),
                    new Vector3(0.34f, 0.62f, 0.34f), new Vector3(160f, 0f, 0f), metal);
                Parte(raiz, "Cabeca", PrimitiveType.Cube, new Vector3(0f, 2.22f, 0.06f),
                    new Vector3(0.42f, 0.36f, 0.42f), escuro);
                Parte(raiz, "Visor", PrimitiveType.Cube, new Vector3(0f, 2.26f, 0.29f),
                    new Vector3(0.34f, 0.08f, 0.04f), Color.red, true, false);
                ModeloOrbit.ParteCone(raiz, "Chifre_Esq", new Vector3(-0.28f, 2.48f, 0f),
                    new Vector3(0.14f, 0.42f, 0.14f), new Vector3(0f, 0f, 24f), metal);
                ModeloOrbit.ParteCone(raiz, "Chifre_Dir", new Vector3(0.28f, 2.48f, 0f),
                    new Vector3(0.14f, 0.42f, 0.14f), new Vector3(0f, 0f, -24f), metal);
                Parte(raiz, "Chamine_Esq", PrimitiveType.Cylinder, new Vector3(-0.34f, 2.05f, -0.42f),
                    new Vector3(0.16f, 0.42f, 0.16f), escuro);
                Parte(raiz, "Chamine_Dir", PrimitiveType.Cylinder, new Vector3(0.34f, 2.05f, -0.42f),
                    new Vector3(0.16f, 0.42f, 0.16f), escuro);
                break;

            case 10: // Rover Blindado: veículo baixo de 6 rodas e canhão
                Parte(raiz, "Casco", PrimitiveType.Cube, new Vector3(0f, 0.42f, 0f),
                    new Vector3(0.85f, 0.42f, 1.35f), corpo);
                Parte(raiz, "Cabine", PrimitiveType.Cube, new Vector3(0f, 0.74f, -0.08f),
                    new Vector3(0.62f, 0.30f, 0.72f), corpo * 0.9f);
                Parte(raiz, "ParaBrisa_Faccao", PrimitiveType.Cube, new Vector3(0f, 0.76f, 0.30f),
                    new Vector3(0.54f, 0.20f, 0.06f), faccao, true);
                Parte(raiz, "Canhao", PrimitiveType.Cylinder, new Vector3(0f, 0.92f, 0.42f),
                    new Vector3(0.11f, 0.42f, 0.11f), new Vector3(90f, 0f, 0f), escuro);
                foreach (float ladoX in new[] { -0.48f, 0.48f })
                    foreach (float rodaZ in new[] { -0.48f, 0f, 0.48f })
                        Parte(raiz, "Roda", PrimitiveType.Cylinder,
                            new Vector3(ladoX, 0.24f, rodaZ),
                            new Vector3(0.24f, 0.10f, 0.24f),
                            new Vector3(0f, 0f, 90f), escuro);
                break;

            case 11: // Batedora ET sem FBX: ET cinza de cabeça grande e arma de plasma
                Pernas(raiz, 0.68f, 0.12f, new Color(0.42f, 0.48f, 0.50f));
                Parte(raiz, "Torso", PrimitiveType.Capsule, new Vector3(0f, 1.00f, 0f),
                    new Vector3(0.34f, 0.36f, 0.28f), corpo);
                Parte(raiz, "Colete_Faccao", PrimitiveType.Cube, new Vector3(0f, 1.02f, 0.10f),
                    new Vector3(0.36f, 0.42f, 0.13f), faccao);
                Parte(raiz, "Cabeca", PrimitiveType.Sphere, new Vector3(0f, 1.46f, 0.02f),
                    new Vector3(0.50f, 0.46f, 0.44f), new Color(0.62f, 0.70f, 0.68f));
                Parte(raiz, "Olho_Esq", PrimitiveType.Sphere, new Vector3(-0.13f, 1.50f, 0.21f),
                    new Vector3(0.14f, 0.19f, 0.07f), new Color(0.08f, 0.14f, 0.16f), true, false);
                Parte(raiz, "Olho_Dir", PrimitiveType.Sphere, new Vector3(0.13f, 1.50f, 0.21f),
                    new Vector3(0.14f, 0.19f, 0.07f), new Color(0.08f, 0.14f, 0.16f), true, false);
                Parte(raiz, "Braco_Esq", PrimitiveType.Cylinder, new Vector3(-0.28f, 0.98f, 0.14f),
                    new Vector3(0.11f, 0.32f, 0.11f), new Vector3(46f, 0f, 14f), new Color(0.50f, 0.58f, 0.56f));
                Parte(raiz, "Braco_Dir", PrimitiveType.Cylinder, new Vector3(0.28f, 0.98f, 0.14f),
                    new Vector3(0.11f, 0.32f, 0.11f), new Vector3(46f, 0f, -14f), new Color(0.50f, 0.58f, 0.56f));
                Rifle(raiz, new Vector3(0.14f, 1.08f, 0.38f), 0.85f, escuro);
                Parte(raiz, "Ponta_Plasma", PrimitiveType.Sphere, new Vector3(0.14f, 1.10f, 0.86f),
                    new Vector3(0.10f, 0.10f, 0.10f), new Color(0.35f, 0.95f, 0.90f), true, false);
                break;

            case 12: // Caminhão Médico sem FBX: baú branco, cruz verde
                     // nas laterais/teto, cruz vermelha atrás, sem arma
                Color verdeMedico = new Color(0.10f, 0.72f, 0.30f);
                Color vermelhoMedico = new Color(0.88f, 0.16f, 0.16f);
                Parte(raiz, "Chassi", PrimitiveType.Cube, new Vector3(0f, 0.32f, 0f),
                    new Vector3(0.88f, 0.18f, 1.85f), escuro);
                Parte(raiz, "Bau", PrimitiveType.Cube, new Vector3(0f, 0.80f, -0.30f),
                    new Vector3(0.95f, 0.80f, 1.18f), corpo);
                Parte(raiz, "Teto_Bau", PrimitiveType.Cube, new Vector3(0f, 1.22f, -0.30f),
                    new Vector3(0.98f, 0.07f, 1.22f), corpo * 0.92f);
                Parte(raiz, "Cabine", PrimitiveType.Cube, new Vector3(0f, 0.68f, 0.60f),
                    new Vector3(0.88f, 0.62f, 0.56f), corpo);
                Parte(raiz, "ParaBrisa_Faccao", PrimitiveType.Cube, new Vector3(0f, 0.84f, 0.89f),
                    new Vector3(0.72f, 0.32f, 0.05f), faccao, true);
                Parte(raiz, "Grade", PrimitiveType.Cube, new Vector3(0f, 0.46f, 0.90f),
                    new Vector3(0.68f, 0.20f, 0.05f), escuro);
                Parte(raiz, "Farol_Esq", PrimitiveType.Sphere, new Vector3(-0.33f, 0.52f, 0.91f),
                    new Vector3(0.13f, 0.13f, 0.07f), new Color(1f, 0.92f, 0.55f), true, false);
                Parte(raiz, "Farol_Dir", PrimitiveType.Sphere, new Vector3(0.33f, 0.52f, 0.91f),
                    new Vector3(0.13f, 0.13f, 0.07f), new Color(1f, 0.92f, 0.55f), true, false);
                // Faixa da facção em volta do baú (azul jogador/vermelho inimigo).
                Parte(raiz, "Faixa_Faccao", PrimitiveType.Cube, new Vector3(0f, 0.50f, -0.30f),
                    new Vector3(0.97f, 0.13f, 1.20f), faccao);
                // Cruz verde nas duas laterais do baú.
                foreach (float ladoX in new[] { -0.49f, 0.49f })
                {
                    Parte(raiz, "Cruz_Lateral_V", PrimitiveType.Cube,
                        new Vector3(ladoX, 0.88f, -0.30f),
                        new Vector3(0.03f, 0.46f, 0.16f), verdeMedico, true, false);
                    Parte(raiz, "Cruz_Lateral_H", PrimitiveType.Cube,
                        new Vector3(ladoX, 0.88f, -0.30f),
                        new Vector3(0.03f, 0.16f, 0.46f), verdeMedico, true, false);
                }
                // Cruz verde no teto (lê de cima, câmera do jogo).
                Parte(raiz, "Cruz_Teto_V", PrimitiveType.Cube, new Vector3(0f, 1.27f, -0.30f),
                    new Vector3(0.16f, 0.03f, 0.52f), verdeMedico, true, false);
                Parte(raiz, "Cruz_Teto_H", PrimitiveType.Cube, new Vector3(0f, 1.27f, -0.30f),
                    new Vector3(0.52f, 0.03f, 0.16f), verdeMedico, true, false);
                // Cruz vermelha na traseira.
                Parte(raiz, "Cruz_Traseira_V", PrimitiveType.Cube, new Vector3(0f, 0.88f, -0.90f),
                    new Vector3(0.16f, 0.46f, 0.03f), vermelhoMedico, true, false);
                Parte(raiz, "Cruz_Traseira_H", PrimitiveType.Cube, new Vector3(0f, 0.88f, -0.90f),
                    new Vector3(0.46f, 0.16f, 0.03f), vermelhoMedico, true, false);
                // Sirene verde/vermelha no teto da cabine.
                Parte(raiz, "Sirene_Base", PrimitiveType.Cube, new Vector3(0f, 1.02f, 0.60f),
                    new Vector3(0.42f, 0.07f, 0.16f), escuro);
                Parte(raiz, "Sirene_Verde", PrimitiveType.Sphere, new Vector3(-0.12f, 1.10f, 0.60f),
                    new Vector3(0.14f, 0.12f, 0.14f), verdeMedico, true, false);
                Parte(raiz, "Sirene_Vermelha", PrimitiveType.Sphere, new Vector3(0.12f, 1.10f, 0.60f),
                    new Vector3(0.14f, 0.12f, 0.14f), vermelhoMedico, true, false);
                foreach (float ladoX in new[] { -0.48f, 0.48f })
                    foreach (float rodaZ in new[] { -0.60f, 0.58f })
                    {
                        Parte(raiz, "Roda", PrimitiveType.Cylinder,
                            new Vector3(ladoX, 0.24f, rodaZ),
                            new Vector3(0.44f, 0.11f, 0.44f),
                            new Vector3(0f, 0f, 90f), escuro);
                        Parte(raiz, "Calota", PrimitiveType.Cylinder,
                            new Vector3(ladoX * 1.08f, 0.24f, rodaZ),
                            new Vector3(0.20f, 0.12f, 0.20f),
                            new Vector3(0f, 0f, 90f), metal, false, false);
                    }
                Parte(raiz, "ParaChoque_Traseiro", PrimitiveType.Cube, new Vector3(0f, 0.34f, -0.95f),
                    new Vector3(0.90f, 0.14f, 0.08f), metal);
                break;

            case 13: // Torre Fixa sem FBX: base larga, coluna e
                     // topo giratório com canhão (Torre_Giratoria
                     // gira p/ o alvo; a base nunca se mexe)
                Parte(raiz, "Base_Torre", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.10f, 0f),
                    new Vector3(1.55f, 0.10f, 1.55f), escuro);
                Parte(raiz, "Anel_Faccao", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.24f, 0f),
                    new Vector3(1.30f, 0.06f, 1.30f), faccao);
                Parte(raiz, "Coluna", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.62f, 0f),
                    new Vector3(0.78f, 0.42f, 0.78f), corpo);
                Parte(raiz, "Coluna_Faixa", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.88f, 0f),
                    new Vector3(0.84f, 0.07f, 0.84f), faccao);
                foreach (float ladoX in new[] { -0.62f, 0.62f })
                    foreach (float ladoZ in new[] { -0.62f, 0.62f })
                        Parte(raiz, "Pe_Torre", PrimitiveType.Cube,
                            new Vector3(ladoX, 0.16f, ladoZ),
                            new Vector3(0.30f, 0.32f, 0.30f), metal);
                {
                    GameObject topo = new GameObject(
                        "Torre_Giratoria");
                    topo.transform.SetParent(raiz, false);
                    topo.transform.localPosition =
                        new Vector3(0f, 1.08f, 0f);
                    Transform t = topo.transform;
                    Parte(t, "Cabine_Torre", PrimitiveType.Cube,
                        new Vector3(0f, 0.22f, 0f),
                        new Vector3(0.78f, 0.44f, 0.86f), corpo);
                    Parte(t, "Blindagem_Faccao", PrimitiveType.Cube,
                        new Vector3(0f, 0.26f, 0.40f),
                        new Vector3(0.62f, 0.34f, 0.10f), faccao);
                    Parte(t, "Teto_Torre", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.50f, -0.05f),
                        new Vector3(0.62f, 0.07f, 0.62f), escuro);
                    Parte(t, "Canhao_Torre", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.28f, 0.72f),
                        new Vector3(0.15f, 0.46f, 0.15f),
                        new Vector3(90f, 0f, 0f), escuro);
                    Parte(t, "Boca_Torre", PrimitiveType.Cylinder,
                        new Vector3(0f, 0.28f, 1.16f),
                        new Vector3(0.22f, 0.10f, 0.22f),
                        new Vector3(90f, 0f, 0f), metal);
                    Parte(t, "Sensor_Torre", PrimitiveType.Sphere,
                        new Vector3(0f, 0.62f, 0.18f),
                        new Vector3(0.18f, 0.18f, 0.18f),
                        faccao, true, false);
                    Parte(t, "Antena_Torre", PrimitiveType.Cylinder,
                        new Vector3(0.30f, 0.72f, -0.28f),
                        new Vector3(0.025f, 0.26f, 0.025f),
                        metal, false, false);
                }
                break;

            case 14: // Gerador sem FBX: caixa industrial, painéis
                     // laterais e núcleo brilhante pulsante
                     // (Nucleo_Gerador/Anel_Gerador animados)
                Parte(raiz, "Base_Gerador", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.09f, 0f),
                    new Vector3(1.65f, 0.09f, 1.65f), escuro);
                Parte(raiz, "Caixa_Gerador", PrimitiveType.Cube,
                    new Vector3(0f, 0.50f, 0f),
                    new Vector3(1.00f, 0.66f, 1.00f), corpo);
                Parte(raiz, "Faixa_Faccao", PrimitiveType.Cube,
                    new Vector3(0f, 0.34f, 0f),
                    new Vector3(1.04f, 0.14f, 1.04f), faccao);
                Parte(raiz, "Grade_Frente", PrimitiveType.Cube,
                    new Vector3(0f, 0.62f, 0.51f),
                    new Vector3(0.66f, 0.34f, 0.04f), escuro);
                foreach (float ladoX in new[] { -0.78f, 0.78f })
                {
                    Parte(raiz, "Painel_Gerador", PrimitiveType.Cube,
                        new Vector3(ladoX, 0.72f, 0f),
                        new Vector3(0.06f, 0.62f, 0.92f),
                        new Vector3(0f, 0f, ladoX < 0f ? 16f : -16f),
                        new Color(0.14f, 0.30f, 0.62f));
                    Parte(raiz, "Suporte_Painel",
                        PrimitiveType.Cylinder,
                        new Vector3(ladoX * 0.72f, 0.42f, 0f),
                        new Vector3(0.07f, 0.30f, 0.07f),
                        new Vector3(0f, 0f, 90f), metal, false, false);
                }
                foreach (float ladoX in new[] { -0.42f, 0.42f })
                    foreach (float ladoZ in new[] { -0.42f, 0.42f })
                        Parte(raiz, "Coluna_Gerador",
                            PrimitiveType.Cylinder,
                            new Vector3(ladoX, 1.02f, ladoZ),
                            new Vector3(0.09f, 0.24f, 0.09f), metal);
                Parte(raiz, "Nucleo_Gerador", PrimitiveType.Sphere,
                    new Vector3(0f, 1.08f, 0f),
                    new Vector3(0.52f, 0.52f, 0.52f),
                    new Color(1f, 0.82f, 0.25f), true, false);
                {
                    GameObject anel = new GameObject("Anel_Gerador");
                    anel.transform.SetParent(raiz, false);
                    anel.transform.localPosition =
                        new Vector3(0f, 1.08f, 0f);
                    Parte(anel.transform, "Anel_Nucleo",
                        PrimitiveType.Cylinder,
                        Vector3.zero,
                        new Vector3(0.92f, 0.035f, 0.92f),
                        faccao, true, false);
                    Parte(anel.transform, "Satelite_Anel",
                        PrimitiveType.Sphere,
                        new Vector3(0.46f, 0f, 0f),
                        new Vector3(0.13f, 0.13f, 0.13f),
                        faccao, true, false);
                }
                Parte(raiz, "Topo_Gerador", PrimitiveType.Cylinder,
                    new Vector3(0f, 1.40f, 0f),
                    new Vector3(0.70f, 0.06f, 0.70f), escuro);
                Parte(raiz, "Luz_Topo", PrimitiveType.Sphere,
                    new Vector3(0f, 1.50f, 0f),
                    new Vector3(0.14f, 0.14f, 0.14f),
                    faccao, true, false);
                break;

            default: // 0 Soldado Recruta: o clássico de capacete e rifle
                Pernas(raiz, 0.55f, 0.15f, escuro);
                Parte(raiz, "Torso", PrimitiveType.Capsule, new Vector3(0f, 0.84f, 0f),
                    new Vector3(0.42f, 0.36f, 0.34f), corpo);
                Parte(raiz, "Colete_Faccao", PrimitiveType.Cube, new Vector3(0f, 0.86f, 0.13f),
                    new Vector3(0.44f, 0.46f, 0.14f), faccao);
                Parte(raiz, "Mochila", PrimitiveType.Cube, new Vector3(0f, 0.88f, -0.24f),
                    new Vector3(0.36f, 0.44f, 0.16f), corpo * 0.75f);
                Cabeca(raiz, 1.22f, pele, faccao);
                Parte(raiz, "Braco_Esq", PrimitiveType.Cylinder, new Vector3(-0.30f, 0.86f, 0.16f),
                    new Vector3(0.12f, 0.30f, 0.12f), new Vector3(42f, 0f, 16f), corpo);
                Parte(raiz, "Braco_Dir", PrimitiveType.Cylinder, new Vector3(0.30f, 0.86f, 0.16f),
                    new Vector3(0.12f, 0.30f, 0.12f), new Vector3(42f, 0f, -16f), corpo);
                Rifle(raiz, new Vector3(0.10f, 0.94f, 0.32f), 0.72f, escuro);
                break;
        }
    }

    private static GameObject Parte(
        Transform pai, string nome, PrimitiveType tipo, Vector3 posicao,
        Vector3 escala, Color cor, bool emissivo = false, bool sombra = true)
    {
        return ModeloOrbit.Parte(pai, nome, tipo, posicao, escala, Vector3.zero, cor, emissivo, sombra);
    }

    private static GameObject Parte(
        Transform pai, string nome, PrimitiveType tipo, Vector3 posicao,
        Vector3 escala, Vector3 rotacao, Color cor,
        bool emissivo = false, bool sombra = true)
    {
        return ModeloOrbit.Parte(pai, nome, tipo, posicao, escala, rotacao, cor, emissivo, sombra);
    }

    private static void Pernas(Transform raiz, float altura, float grossura, Color cor)
    {
        float afastamento = grossura * 0.85f;
        Parte(raiz, "Perna_Esq", PrimitiveType.Cylinder,
            new Vector3(-afastamento, altura * 0.5f, 0f),
            new Vector3(grossura, altura * 0.5f, grossura), cor);
        Parte(raiz, "Perna_Dir", PrimitiveType.Cylinder,
            new Vector3(afastamento, altura * 0.5f, 0f),
            new Vector3(grossura, altura * 0.5f, grossura), cor);
        Parte(raiz, "Bota_Esq", PrimitiveType.Cube,
            new Vector3(-afastamento, 0.045f, 0.06f),
            new Vector3(grossura * 1.15f, 0.09f, grossura * 2.1f), cor * 0.7f);
        Parte(raiz, "Bota_Dir", PrimitiveType.Cube,
            new Vector3(afastamento, 0.045f, 0.06f),
            new Vector3(grossura * 1.15f, 0.09f, grossura * 2.1f), cor * 0.7f);
    }

    private static void Cabeca(Transform raiz, float alturaCentro, Color pele, Color faccao)
    {
        Parte(raiz, "Cabeca", PrimitiveType.Sphere, new Vector3(0f, alturaCentro, 0f),
            new Vector3(0.30f, 0.32f, 0.30f), pele);
        Parte(raiz, "Capacete_Faccao", PrimitiveType.Sphere,
            new Vector3(0f, alturaCentro + 0.07f, -0.02f),
            new Vector3(0.36f, 0.26f, 0.36f), faccao);
        Parte(raiz, "Aba_Capacete", PrimitiveType.Cylinder,
            new Vector3(0f, alturaCentro + 0.03f, 0.10f),
            new Vector3(0.34f, 0.03f, 0.34f), faccao * 0.85f, false, false);
    }

    private static void Rifle(Transform raiz, Vector3 posicao, float comprimento, Color cor)
    {
        Parte(raiz, "Rifle_Corpo", PrimitiveType.Cube, posicao,
            new Vector3(0.07f, 0.11f, comprimento * 0.55f), cor);
        Parte(raiz, "Rifle_Cano", PrimitiveType.Cylinder,
            posicao + new Vector3(0f, 0.02f, comprimento * 0.42f),
            new Vector3(0.045f, comprimento * 0.30f, 0.045f),
            new Vector3(90f, 0f, 0f), cor * 1.3f, false, false);
        Parte(raiz, "Rifle_Mira", PrimitiveType.Cube,
            posicao + new Vector3(0f, 0.10f, 0.02f),
            new Vector3(0.05f, 0.07f, 0.16f), cor * 0.8f, false, false);
    }
}