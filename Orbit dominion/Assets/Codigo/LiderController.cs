using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class LiderController : MonoBehaviour
{
    [Header("Movimento e Voo")]
    public float velocidadeVoo = 14f;
    public float velocidadeChao = 8f;
    public float alturaVoo = 5.5f;
    public float alturaChao = 1.0f;
    public bool estaVoando = true;

    [Header("Visual Exclusivo de Nave por Personagem")]
    public GameObject modeloNaveZumbi;       // Arraste o filho Zumbi_Nave aqui no Inspector
    public GameObject modeloCorpoTerrestre; // Opcional: arraste o visual de chão aqui se separar em filho
    [Tooltip("Modelo 3D da nave do líder (FBX). Se ficar vazio, o jogo procura " +
             "Assets/Resources/Modelos3D/Naves/Padrao/Nave_Padrao.fbx " +
             "(aceita tambem em Naves/ e o nome antigo NaveLider.fbx) " +
             "automaticamente. " +
             "O modelo próprio do personagem (Naves/Nave_<id>_<Nome>.fbx, " +
             "antigo Voo_<id>.fbx) tem " +
             "prioridade sobre este campo. Pousado continua a mesma nave, " +
             "só um pouco menor (escalaNavePousada).")]
    public GameObject modeloNaveLider;
    [Tooltip("Tamanho da nave pousada em relação ao voo (0,82 = 82%). " +
             "Pousado é a MESMA nave do personagem, só menor, para dar " +
             "a sensação de que desceu ao chão.")]
    [Range(0.5f, 1f)]
    public float escalaNavePousada = 0.82f;
    private GameObject visualModeloNave;   // nave do personagem (voo e chão)
    // Robô de uma roda (forma pousada, decisão 19/12): se o personagem
    // tem Chao_<id>_<Nome> em Personagens/, pousar vira o robô com
    // brilho na hora; sem o modelo, continua a mini nave menor.
    private RoboChaoOrbit roboChao;
    private bool visuaisPlugados = false;
    private int liderAtualId = 0;
    private int idVisualAtual = -999;
    private int skinVisualAtual = -999;      // personagem dos visuais plugados
    private string faccaoAtual = "";

    [Header("Renascimento")]
    [Tooltip("Segundos de contagem para reviver ao morrer (igual ao Godot).")]
    public float tempoRenascimento = 5f;
    public bool estaMorto = false;
    public float tempoRestanteRenascimento = 0f;
    private float timerInvulneravel = 0f;
    private int ultimoSegundoContagem = -1;
    private Vector3 direcaoMovimentoAtual = Vector3.zero;

    public int SegundosParaRenascer => estaMorto ? Mathf.CeilToInt(Mathf.Max(0f, tempoRestanteRenascimento)) : 0;

    // Renascimento pago p/ acelerar (estudo AirMech, 24/12): morto,
    // [A]/[Espaco] (pousar/decolar -- livre enquanto morto, sem
    // conflito com pausa [Start], poderes [B]/[Y], ordens/fila
    // [D-pad]/[R3], zoom [LT]/[RT] nem [View] da Sobrevivencia)
    // volta na hora pagando energia DA PARTIDA (recursosJogador,
    // nunca moeda do save): 20 por segundo que falta, caindo com a
    // contagem (100 no comeco dos 5 s, ~2 soldados; esperar sai
    // gratis). Vale nos 3 modos (o ramo de morto e o mesmo).
    // Atraso de 0,5 s apos cair: o [A] apertado p/ pousar no
    // instante da morte nao gasta energia sem querer (vetavel:
    // zerar a constante). O comandante inimigo NAO acelera: os 5 s
    // dele sao o respiro de quem derrubou ele, e a IA gastando a
    // propria energia p/ voltar apagaria essa recompensa.
    public const int CustoAcelerarRenascimentoPorSegundo = 20;
    private const float AtrasoAcelerarRenascimento = 0.5f;

    // Preco ao vivo p/ a tela de morte (HUDXbox); 0 = vivo.
    public int CustoAcelerarRenascimento => estaMorto
        ? Mathf.Max(1, Mathf.CeilToInt(tempoRestanteRenascimento
            * CustoAcelerarRenascimentoPorSegundo))
        : 0;

    public bool PodePagarAcelerarRenascimento => estaMorto
        && GameManager.Instance != null
        && GameManager.Instance.recursosJogador
            >= CustoAcelerarRenascimento;

    [Header("Combate e Vida")]
    public float vidaMaxima = 280f;
    public float vidaAtual = 280f;
    public float danoTiro = 22f;
    public float cadenciaTiro = 0.28f;
    private float cronometroTiro = 0f;

    [Header("Poderes do Líder")]
    public int tipoPoder2 = 0;
    public float cooldownPoder1 = 6f;
    // Balanceamento 22/12: 15 s (a cena tinha 10 s serializado,
    // entao o AplicarDadosDoPerfil forca 6/15 a cada partida --
    // igual vida/dano, que ja vinham do catalogo). Com 10 s, o
    // Poder 2 tipo 2 curava 40% a cada 10 s (4%/s sustentado) e
    // o lider praticamente nao morria apertando o botao.
    public float cooldownPoder2 = 15f;
    // Ultimo quadro em que um Caminhao Medico curou este lider:
    // a cura de varios medicos nao empilha (TropaController).
    public float instanteUltimaCuraMedico = -999f;
    private float timerPoder1 = 0f;
    private float timerPoder2 = 0f;
    private float timerTurbo = 0f;
    // Turbo do Poder 2 por personagem (duracao e forca variam;
    // 1,45 era o multiplicador fixo de antes).
    private float fatorTurboAtual = 1.45f;
    // Conta os disparos normais (dispersao alternada da rajada,
    // fase do esporo ondulante).
    private int contadorDisparosNormais = 0;

    [Header("Prefabs e Referências")]
    public GameObject prefabProjetil;
    public Transform pontoDeTiro;

    [Header("Transporte de Tropas (Até 5 Unidades com Peso)")]
    public const int MAX_TROPAS_CARREGADAS = 5;
    public List<TropaController> tropasCarregadas = new List<TropaController>();
    public TropaController tropaCarregada => (tropasCarregadas.Count > 0) ? tropasCarregadas[0] : null;

    private int indiceTropaSelecionada = 0;
    private List<TropaController> tropasSelecionadas = new List<TropaController>();

    // Ordem atual das tropas (0 Avancar, 1 Seguir, 2 Defender,
    // 3 Patrulhar): [D-pad baixo] alterna no ciclo das 4, teclas
    // 1/2/3 escolhem direto e [G] e a patrulha (igual AirMech).
    private int indiceOrdemAtual = 0;

    // Segurar [D-pad cima] 0,6 s liga/desliga a fila automatica
    // do card selecionado (o toque curto continua criando 1, como
    // sempre; no PC e a tecla [C] ou clique direito no card).
    private float tempoSegurandoDpadCima = 0f;
    private bool dpadCimaJaAlternouAuto = false;

    // [R3] toque repete a ultima encomenda; segurar 0,6 s cancela a
    // ultima da fila (energia devolvida). Teclado: [V] repete (o [R]
    // ja e o Poder 1) e [Backspace] cancela.
    private float tempoSegurandoR3 = 0f;
    private bool r3JaCancelou = false;

    // Reciclar unidade (estudo AirMech, 24/12): segurar o botao de
    // selecionar ([LB] no controle, [Q] no PC) por 0,6 s marca a
    // tropa propria mais perto no chao (sem nenhuma perto, a
    // ultima embarcada); segurar de novo em ate 4 s confirma e
    // devolve metade do custo de energia, proporcional a vida
    // restante. Dois gestos de proposito: um toque so (que continua
    // selecionando tropas proximas) nunca desmonta tropa na luta.
    // Creep automatico nao recicla (nasce gratis: viraria farm de
    // energia); tropa pronta na base se cancela pela fila (reembolso
    // cheio, segurar [R3]/[Backspace]), nao por aqui.
    private const float RaioReciclarTropa = 7f;
    private const float TempoConfirmarReciclagem = 4f;
    private const float FracaoReembolsoReciclagem = 0.5f;
    private TropaController tropaMarcadaReciclar;
    private DadosTropaCatalogo dadosMarcadaReciclar;
    private float confirmacaoReciclarAte = -999f;
    private float tempoSegurandoSelecionar = 0f;
    private bool selecionarJaReciclou = false;
    // Lido pela dica contextual do HUD (aprendeu = reciclou 1 vez).
    public bool ReciclouAlgumaTropa { get; private set; }
    // Lidos pela plaquinha de confirmacao do HUD de batalha.
    public bool ReciclagemAguardandoConfirmacao =>
        tropaMarcadaReciclar != null
        && dadosMarcadaReciclar != null
        && tropaMarcadaReciclar.vidaAtual > 0f
        && Time.time < confirmacaoReciclarAte;
    public string NomeTropaMarcadaReciclar =>
        dadosMarcadaReciclar != null
            ? dadosMarcadaReciclar.nomeCurto : "";
    public int ValorReciclagemMarcada =>
        ReciclagemAguardandoConfirmacao
            ? CalcularValorReciclagem(
                dadosMarcadaReciclar, tropaMarcadaReciclar)
            : 0;
    public float FracaoTempoConfirmacaoReciclagem =>
        ReciclagemAguardandoConfirmacao
            ? Mathf.Clamp01((confirmacaoReciclarAte - Time.time)
                / TempoConfirmarReciclagem)
            : 0f;

    // Instante do ultimo dano sofrido: a cura no posto/base so
    // comeca depois de alguns segundos sem apanhar (BaseController).
    private float instanteUltimoDano = -999f;
    public float SegundosSemDano => Time.time - instanteUltimoDano;

    // O toque que inicia a partida / despausa ([A] nos menus e na
    // pausa) nao pode vazar para a batalha no mesmo quadro (pousar,
    // poder, criar soldado). Ao ativar/despausar, ignora a entrada
    // por 0,35 s (tempo real).
    private bool jogoAtivoAnterior = false;
    private bool pausadoAnterior = false;
    private float ignorarEntradaAte = 0f;

    private Vector3 direcaoMiraAtual = Vector3.right;
    private float instanteUltimoTiro = -999f;

    // Lidos pelo RoboChaoOrbit e pelo tiro.
    public Vector3 DirecaoMovimentoAtual => direcaoMovimentoAtual;
    public Vector3 DirecaoMiraAtual => direcaoMiraAtual;
    public float SegundosDesdeUltimoTiro => Time.time - instanteUltimoTiro;
    private Vector3 ultimaPosMouseMira;
    private bool mouseMiraInicializado = false;

    // Transição voar/pousar e inclinação suaves (só visual: a mira e o
    // tiro usam direcaoMiraAtual/posição, nunca o pitch/roll da raiz).
    private float velocidadeVerticalSuave = 0f;
    private float inclinacaoCurvaGraus = 0f;   // banking atual, em graus
    private float inclinacaoFrenteSuave = 0f;
    private Vector3 direcaoMiraAnterior = Vector3.right;
    private float velocidadeViradaSuave = 0f;  // graus/s da mira, suavizado
    private bool transicaoVooAtiva = false;

    void OnEnable() { RegistroOrbit.Lider = this; }
    void OnDisable()
    {
        if (RegistroOrbit.Lider == this) RegistroOrbit.Lider = null;
    }

    void Start()
    {
        vidaAtual = vidaMaxima;
        transform.position = new Vector3(transform.position.x, estaVoando ? alturaVoo : alturaChao, transform.position.z);
        direcaoMiraAtual = Vector3.right;
        direcaoMiraAnterior = Vector3.right;
        GarantirVisuaisDoLider();
        AtualizarVisibilidadeVisualNave();
        BarraVida3D.GarantirBarraNoObjeto(gameObject);
        EfeitosOrbit.GarantirRastroMotor(gameObject,
            () => estaVoando, () => estaMorto, new Color(0.30f, 0.85f, 1f),
            alturaChao, escalaNavePousada,
            () => roboChao != null && roboChao.RoboVisivel,
            () => roboChao != null && roboChao.TemRobo
                ? roboChao.FatorEscalaNave : 1f);
        EfeitosOrbit.GarantirFumacaDano(gameObject,
            () => vidaMaxima > 0f && !estaMorto ? vidaAtual / vidaMaxima : 1f,
            new Vector3(0f, 0.55f, -0.4f), 0.9f);
    }

    // Liga o modelo 3D da nave do personagem como filho do líder.
    // É a MESMA nave voando e pousado: no chão ela só fica um pouco
    // menor (escalaNavePousada, aplicado suave pelo RastroMotorOrbit
    // junto com o balanço de pouso/decolagem) e assentada no solo.
    // Não há mais troca para a navinha de ET nem para carro no pouso
    // (decisão do Edlu; o disco ET virou só a nave de voo do
    // personagem 3, Comandante Grey). Prioridade (arquivos em
    // Assets/Resources/Modelos3D/):
    //   Nave_<id>_<Nome>.fbx (antigo Voo_<id>) > Inspector >
    //   Nave_Padrao.fbx (antiga NaveLider)
    // Sem modelo nenhum, o visual primitivo continua valendo. O
    // alinhamento (suporte vazio alinhado ao mundo, escala automática
    // igual para todas voando, sem zerar a rotação importada do FBX)
    // é o sistema único do ModeloOrbit, ancorado pelo centro.
    private void GarantirVisuaisDoLider()
    {
        int numeroSkin = (PerfilManager.Instance != null &&
            PerfilManager.Instance.ObterLiderEquipado().id == liderAtualId)
            ? PerfilManager.Instance.ObterSkinEquipada().numeroSkin : 0;
        if (visuaisPlugados && idVisualAtual == liderAtualId &&
            skinVisualAtual == numeroSkin)
        {
            GarantirRoboChao();
            return;
        }

        // Troca de personagem: descarta o suporte do anterior
        // (esconde antes, senão os dois aparecem juntos por 1 quadro).
        if (visualModeloNave != null)
        {
            visualModeloNave.SetActive(false);
            Destroy(visualModeloNave);
        }
        visualModeloNave = null;
        idVisualAtual = liderAtualId;
        skinVisualAtual = numeroSkin;
        visuaisPlugados = true;

        visualModeloNave = PlugarModeloVoo(
            transform, liderAtualId, modeloNaveLider, Color.white, false);
        GarantirRoboChao();
    }

    // Monta/desmonta o robô de uma roda do personagem atual. Sem
    // Chao_<id>_<Nome> na pasta, RoboChaoOrbit fica sem modelo e o
    // pouso continua sendo a mini nave menor de sempre.
    private void GarantirRoboChao()
    {
        if (roboChao == null)
            roboChao = GetComponent<RoboChaoOrbit>();
        if (roboChao == null)
            roboChao = gameObject.AddComponent<RoboChaoOrbit>();
        string caminho = ModeloOrbit.CaminhoModeloChaoLider(liderAtualId);
        string nomeBase = caminho != null
            ? caminho.Substring(caminho.LastIndexOf('/') + 1) : null;
        roboChao.Configurar(nomeBase, Color.white, false, 0.55f,
            ModeloOrbit.AjusteGiro.GiroChao(liderAtualId), alturaChao,
            () => estaVoando, () => estaMorto,
            () => direcaoMiraAtual, () => SegundosDesdeUltimoTiro);
    }

    // Modelo de voo do personagem (id -1 = sem personagem próprio, é o
    // caso do comandante inimigo: usa o padrão dele, NaveLider).
    public static GameObject PlugarModeloVoo(Transform pai, int liderId,
        GameObject modeloDoInspector, Color corTint, bool aplicarTint)
    {
        ModeloOrbit.Opcoes opcoes = new ModeloOrbit.Opcoes
        {
            nomeSuporte = "Modelo_Voo_Lider",
            tamanhoAlvo = 2.6f,
            usarAltura = false,
            ancoragem = ModeloOrbit.Ancoragem.Centro,
            giroYGraus = ModeloOrbit.AjusteGiro.GiroVoo(liderId),
            aplicarTint = aplicarTint,
            corTint = corTint,
            forcaTint = 0.55f
        };

        // Nome novo (Nave_<id>_<Nome>); o antigo Voo_<id> continua
        // achado pelo alias do carregador do ModeloOrbit.
        int numeroSkin = (PerfilManager.Instance != null &&
            PerfilManager.Instance.ObterLiderEquipado().id == liderId)
            ? PerfilManager.Instance.ObterSkinEquipada().numeroSkin : 0;
        string caminhoProprio =
            ModeloOrbit.CaminhoModeloSkinLider(liderId, numeroSkin)
            ?? ModeloOrbit.CaminhoModeloVooProprioLider(liderId);
        if (caminhoProprio != null)
            return ModeloOrbit.Plugar(pai, caminhoProprio, opcoes);
        if (modeloDoInspector != null)
            return ModeloOrbit.PlugarPrefab(pai, modeloDoInspector, opcoes);
        return ModeloOrbit.Plugar(
            pai, "Modelos3D/" + ModeloOrbit.NomeNavePadrao, opcoes);
    }

    // DORMENTE (não é mais chamado): modelo de chão separado
    // (navinha de ET Chao_NavinhaET/Chao_ET ou carro Chao_<id>).
    // O Edlu decidiu que pousado continua a mesma nave, menor; o
    // método fica guardado caso um dia queira voltar à troca.
    // A base assenta no solo: a raiz do
    // líder pousado fica alturaChao acima do chão, então o suporte
    // desce esse tanto (com uma folguinha de 5 cm).
    public static GameObject PlugarModeloChao(Transform pai, int liderId,
        Color corTint, bool aplicarTint, float alturaChaoLider)
    {
        string caminho = ModeloOrbit.CaminhoModeloChaoLider(liderId);
        if (caminho == null) return null;

        ModeloOrbit.Opcoes opcoes = new ModeloOrbit.Opcoes
        {
            nomeSuporte = "Modelo_Chao_Lider",
            tamanhoAlvo = 2.8f,
            usarAltura = false,
            ancoragem = ModeloOrbit.Ancoragem.Base,
            giroYGraus = ModeloOrbit.AjusteGiro.GiroChao(liderId),
            deslocamentoY = -(alturaChaoLider - 0.05f),
            aplicarTint = aplicarTint,
            corTint = corTint,
            forcaTint = 0.55f
        };
        return ModeloOrbit.Plugar(pai, caminho, opcoes);
    }

    // Compatibilidade: nave padrão (sem personagem), como antes.
    public static GameObject PlugarModeloNave(Transform pai, GameObject modeloDoInspector, Color corTint, bool aplicarTint)
    {
        return PlugarModeloVoo(pai, -1, modeloDoInspector, corTint, aplicarTint);
    }

    // Zera o que a partida anterior deixou ligado no líder
    // reusado: invulnerabilidade do renascimento, turbo do
    // Poder 2, instantes de dano/cura (cura na base atrasada
    // sem motivo), ordem das tropas (HUD mostrando DEFENDER
    // com tropas novas em Avançar) e seleção velha.
    public void ReiniciarParaPartida()
    {
        timerInvulneravel = 0f;
        timerTurbo = 0f;
        fatorTurboAtual = 1.45f;
        contadorDisparosNormais = 0;
        cronometroTiro = 0f;
        instanteUltimoDano = -999f;
        instanteUltimaCuraMedico = -999f;
        indiceOrdemAtual = 0;
        tropasSelecionadas.Clear();
        tempoSegurandoR3 = 0f;
        r3JaCancelou = false;
        CancelarGestoReciclagem();
        ReciclouAlgumaTropa = false;
    }

    public void AplicarDadosDoPerfil(DadosLider dadosLider, DadosSkin dadosSkin, Material matJogador)
    {
        if (dadosLider != null)
        {
            liderAtualId = dadosLider.id;
            faccaoAtual = dadosLider.faccaoTag;
            velocidadeVoo = dadosLider.velocidadeVoo;
            velocidadeChao = dadosLider.velocidadeVoo * 0.62f;
            vidaMaxima = dadosLider.vidaMaxima;
            vidaAtual = vidaMaxima;
            danoTiro = dadosLider.danoTiro;
            tipoPoder2 = dadosLider.tipoPoder2;
            // Cadencia do disparo normal por personagem (lote
            // disparos 23/12): o dano por tiro do catalogo NAO
            // muda; cadencia x projeteis x fracao mantem o DPS
            // perto do antigo (1 tiro de 1,0x a cada 0,28 s),
            // com desconto onde ha area/perseguicao/ricochete.
            cadenciaTiro = CadenciaDoPersonagem(liderAtualId);
            contadorDisparosNormais = 0;
            timerTurbo = 0f;
            fatorTurboAtual = 1.45f;
            // Cooldowns mandam daqui, nao do Inspector/cena (a
            // cena guardava Poder 2 = 10 s, fora do balanceamento).
            cooldownPoder1 = 6f;
            cooldownPoder2 = 15f;
            timerPoder1 = 0f;
            timerPoder2 = 0f;
        }

        // Aplica o material/cor do jogador apenas na malha raiz (sem sobrescrever a textura da Zumbi_Nave)
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mr != null)
        {
            if (matJogador != null) mr.material = matJogador;
            if (dadosSkin != null && dadosSkin.numeroSkin > 0) mr.material.color = dadosSkin.corSkin;
        }

        // Personagem trocou na bolsa/loja: repluga voo/chão dele.
        GarantirVisuaisDoLider();
        AtualizarVisibilidadeVisualNave();
        BarraVida3D.GarantirBarraNoObjeto(gameObject);
    }

    // Mesma nave voando e pousado (pousado ela só encolhe suave e
    // assenta no solo, via RastroMotorOrbit). Só visual — a frente
    // segue a mira igual nos dois estados.
    private void AtualizarVisibilidadeVisualNave()
    {
        // Catálogo: id 2 = Mutante Alado Zumbi (o id 1 é a Nave Batedora ET).
        bool ehZumbi = (liderAtualId == 2) || faccaoAtual == "Zumbi";
        bool mostrarNaveZumbi = ehZumbi && visualModeloNave == null && !estaMorto;
        // No robô de uma roda, pousado a nave some na hora.
        bool naveOcultaPersonagem =
            roboChao != null && roboChao.NaveOculta;
        bool mostrarVoo = visualModeloNave != null && !estaMorto &&
            !naveOcultaPersonagem;

        if (visualModeloNave != null && visualModeloNave.activeSelf != mostrarVoo)
            visualModeloNave.SetActive(mostrarVoo);

        if (modeloNaveZumbi != null && modeloNaveZumbi.activeSelf != mostrarNaveZumbi)
            modeloNaveZumbi.SetActive(mostrarNaveZumbi);

        bool mostrarModelo = mostrarVoo ||
            (roboChao != null && roboChao.RoboVisivel && !estaMorto);
        if (modeloCorpoTerrestre != null)
        {
            bool mostrarCorpo = !mostrarNaveZumbi && !mostrarModelo && !estaMorto;
            if (modeloCorpoTerrestre.activeSelf != mostrarCorpo)
                modeloCorpoTerrestre.SetActive(mostrarCorpo);
        }
        else
        {
            if (mrRaizCache == null) mrRaizCache = GetComponent<MeshRenderer>();
            if (mrRaizCache != null)
                mrRaizCache.enabled = !mostrarNaveZumbi && !mostrarModelo && !estaMorto;
        }
    }

    void Update()
    {
        AtualizarVisibilidadeVisualNave();

        if (GameManager.Instance == null || !GameManager.Instance.JogoEstaAtivo())
        {
            jogoAtivoAnterior = false;
            // Gesto do [R3] nao atravessa menu/fim de partida.
            tempoSegurandoR3 = 0f;
            r3JaCancelou = false;
            CancelarGestoReciclagem();
            return;
        }

        if (!jogoAtivoAnterior)
        {
            jogoAtivoAnterior = true;
            ignorarEntradaAte = Time.unscaledTime + 0.35f;
        }

        // Pausado (timeScale 0): nenhum botao da batalha responde.
        // Sem isto, [A]/[B] da tela de pausa vazavam como
        // pousar/poder e o D-pad criava soldado com o jogo pausado.
        if (Time.timeScale <= 0f)
        {
            pausadoAnterior = true;
            // Gesto do [R3] nao atravessa a pausa (soltar pausado
            // nao pode repetir/cancelar ao despausar).
            tempoSegurandoR3 = 0f;
            r3JaCancelou = false;
            CancelarGestoReciclagem();
            return;
        }
        if (pausadoAnterior)
        {
            pausadoAnterior = false;
            ignorarEntradaAte = Time.unscaledTime + 0.35f;
        }
        if (Time.unscaledTime < ignorarEntradaAte) return;

        if (timerInvulneravel > 0f) timerInvulneravel -= Time.deltaTime;

        // Morto: contagem visível de 5 segundos e renasce na base central.
        if (estaMorto)
        {
            // Soltar o [R3] morto nao repete/cancela ao renascer.
            tempoSegurandoR3 = 0f;
            r3JaCancelou = false;
            CancelarGestoReciclagem();
            tempoRestanteRenascimento -= Time.deltaTime;
            int segundoAtual = Mathf.CeilToInt(Mathf.Max(0f, tempoRestanteRenascimento));
            if (segundoAtual != ultimoSegundoContagem && segundoAtual > 0)
            {
                ultimoSegundoContagem = segundoAtual;
                SonsOrbit.Tocar(SonsOrbit.Som.Contagem, 0.8f);
            }
            if (tempoRestanteRenascimento <= 0f)
                RenascerNaBase();
            else
                ProcessarAcelerarRenascimento();
            return;
        }

        tropasCarregadas.RemoveAll(t => t == null);

        if (cronometroTiro > 0f) cronometroTiro -= Time.deltaTime;
        if (timerPoder1 > 0f) timerPoder1 -= Time.deltaTime;
        if (timerPoder2 > 0f) timerPoder2 -= Time.deltaTime;
        if (timerTurbo > 0f) timerTurbo -= Time.deltaTime;

        ProcessarMovimentoEVoo();
        ProcessarMiraEDisparo();
        ProcessarGestaoDeTropasEBases();
    }

    private void ProcessarMovimentoEVoo()
    {
        Gamepad controleVoo = Gamepad.current;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0)
            || (controleVoo != null && controleVoo.buttonSouth.wasPressedThisFrame))
        {
            // Só pousa se não estiver carregando tropas na nave
            if (tropasCarregadas.Count == 0)
            {
                estaVoando = !estaVoando;
                transicaoVooAtiva = true;
                AtualizarVisibilidadeVisualNave();
                // Decolar sobe, pousar desce (antes era o Poder genérico).
                SonsOrbit.Tocar(estaVoando
                    ? SonsOrbit.Som.Decolar : SonsOrbit.Som.Pousar, 0.55f);
                OndaVisual.CriarOnda(transform.position, Color.cyan, 3.5f, 0.3f);
                Vector3 solo = new Vector3(transform.position.x,
                    MapaTerrenoOrbit.AlturaSolo(transform.position), transform.position.z);
                EfeitosOrbit.Poeira(solo, estaVoando ? 1.1f : 0.8f);
            }
            else
            {
                // Carregando tropas não pousa: negado em vez de silêncio.
                SonsOrbit.Tocar(SonsOrbit.Som.Negado, 0.45f);
            }
        }

        float moveX = 0f;
        float moveZ = 0f;
        // WASD e setas (as setas ja navegam nos menus; na batalha
        // nao tinham funcao e o jogador de teclado as espera).
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) moveX -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) moveX += 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) moveZ += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) moveZ -= 1f;

        bool usandoTecladoMov = Mathf.Abs(moveX) > 0.01f
            || Mathf.Abs(moveZ) > 0.01f;
        if (!usandoTecladoMov)
        {
            moveX = Input.GetAxis("Horizontal");
            moveZ = Input.GetAxis("Vertical");
            // Zona morta de 0,18 tambem no eixo legado: deriva
            // pequena do analogico nao arrasta a nave sozinha
            // nem bloqueia a reserva pelo InputSystem abaixo
            // (antes qualquer deriva != 0 desligava a reserva).
            if (moveX * moveX + moveZ * moveZ < 0.18f * 0.18f)
            {
                moveX = 0f;
                moveZ = 0f;
            }
        }

        // Reserva: analogico esquerdo pelo InputSystem, se o eixo
        // legado nao responder (mesmo stick, zona morta de 0,18
        // com reescala para o fim do curso continuar valendo 1).
        if (!usandoTecladoMov && moveX == 0f && moveZ == 0f
            && Gamepad.current != null)
        {
            Vector2 stickEsq = Gamepad.current.leftStick.ReadValue();
            float magStick = stickEsq.magnitude;
            if (magStick > 0.18f)
            {
                float escalaStick = Mathf.Min(1f,
                    (magStick - 0.18f) / (0.82f * magStick));
                moveX = stickEsq.x * escalaStick;
                moveZ = stickEsq.y * escalaStick;
            }
        }

        Vector3 direcaoMov = new Vector3(moveX, 0f, moveZ);
        if (direcaoMov.magnitude > 1f) direcaoMov.Normalize();

        float velAtual = estaVoando ? velocidadeVoo : velocidadeChao;

        // Reduz a velocidade proporcionalmente ao peso das tropas carregadas (-8% por tropa, até -40% com 5 tropas)
        if (tropasCarregadas.Count > 0)
        {
            float fatorPeso = 1f - (tropasCarregadas.Count * 0.08f);
            velAtual *= Mathf.Max(0.55f, fatorPeso);
        }

        if (timerTurbo > 0f) velAtual *= fatorTurboAtual;

        direcaoMovimentoAtual = direcaoMov;
        Vector3 novaPos = transform.position + direcaoMov * velAtual * Time.deltaTime;
        // Altura em relação ao relevo do mapa (morros), não ao zero do mundo.
        // SmoothDamp: decola/pousa acelerando e freando suave, sem tranco.
        float alturaSolo = MapaTerrenoOrbit.AlturaSolo(transform.position);
        float alvoY = alturaSolo + (estaVoando ? alturaVoo : alturaChao);
        // Com robô de chão a troca é rápida, sem delay: desce depressa
        // já na forma robô e decola depressa de volta à nave.
        float tempoTransicao = roboChao != null && roboChao.TemRobo
            ? (estaVoando ? 0.28f : 0.16f) : 0.42f;
        novaPos.y = Mathf.SmoothDamp(transform.position.y, alvoY,
            ref velocidadeVerticalSuave, tempoTransicao, Mathf.Infinity,
            Time.deltaTime);

        // Poeira maior no toque do pouso / na saída da decolagem.
        if (transicaoVooAtiva && Mathf.Abs(novaPos.y - alvoY) < 0.35f)
        {
            transicaoVooAtiva = false;
            Vector3 solo = new Vector3(novaPos.x,
                MapaTerrenoOrbit.AlturaSolo(novaPos), novaPos.z);
            EfeitosOrbit.Poeira(solo, 1.25f);
            OndaVisual.CriarOnda(solo, Color.cyan, 3.2f, 0.3f);
        }

        // Limite na linha da cerca das bordas (25/12 20:27):
        // 5,2 m recuado da borda do mapa, pedras fora.
        float limX = (GameManager.Instance != null) ? (GameManager.Instance.tamanhoMundoMapa.x * 0.5f) - 5.2f : 58f;
        float limZ = (GameManager.Instance != null) ? (GameManager.Instance.tamanhoMundoMapa.y * 0.5f) - 5.2f : 40f;

        novaPos.x = Mathf.Clamp(novaPos.x, -limX, limX);
        novaPos.z = Mathf.Clamp(novaPos.z, -limZ, limZ);

        // Pousado, a nave é unidade terrestre: desliza ao redor de
        // árvore/pedra/base em vez de atravessar o modelo. Voando
        // passa por cima de tudo. Como estaVoando vira false no
        // início da descida, pousar sobre um obstáculo já empurra
        // para o lado durante a descida, sem prender.
        if (!estaVoando)
            novaPos = ObstaculosOrbit.Resolver(
                novaPos, 0.85f, Time.deltaTime);

        transform.position = novaPos;
    }

    // Leitura direta do Input System (mesmo caminho do D-pad e do zoom
    // da câmera). Antes era reflection (Type.GetType + GetProperty +
    // Invoke) a cada quadro, que aloca e é bem lenta no IL2CPP do Xbox.
    private Vector2 LerSegundoAnalogicoExclusivo()
    {
        Gamepad controle = Gamepad.current;
        if (controle != null)
        {
            Vector2 val = controle.rightStick.ReadValue();
            if (val.magnitude > 0.25f)
                return val;
        }

        return Vector2.zero;
    }

    private Camera camMira;
    private MeshRenderer mrRaizCache;

    private bool MouseMexeuParaMira()
    {
        return mouseMiraInicializado
            && (Input.mousePosition - ultimaPosMouseMira).sqrMagnitude > 4f;
    }

    private Vector3 ObterDirecaoPeloMouse()
    {
        // Camera.main faz busca por tag a cada acesso: guarda em cache.
        if (camMira == null) camMira = Camera.main;
        if (camMira == null) camMira = FindFirstObjectByType<Camera>();
        Camera cam = camMira;
        if (cam == null) return direcaoMiraAtual;

        Ray raio = cam.ScreenPointToRay(Input.mousePosition);
        Plane planoAlvo = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));

        if (planoAlvo.Raycast(raio, out float distancia))
        {
            Vector3 pontoNoMundo = raio.GetPoint(distancia);
            Vector3 dir = new Vector3(pontoNoMundo.x - transform.position.x, 0f, pontoNoMundo.z - transform.position.z);
            if (dir.sqrMagnitude > 0.01f)
                return dir.normalized;
        }
        return direcaoMiraAtual;
    }

    private void ProcessarMiraEDisparo()
    {
        Vector2 stickDireito = LerSegundoAnalogicoExclusivo();
        bool atirandoComStickDireito = (stickDireito.magnitude > 0.25f);

        // Clique em card/PAUSA do HUD nao e tiro: sem isto o
        // mesmo clique encomendava o soldado E atirava.
        bool clicandoMouse = Input.GetMouseButton(0)
            && !HUDXbox.mouseSobreHudBatalha;
        Gamepad controleTiro = Gamepad.current;
        bool apertandoTeclaTiro = Input.GetKey(KeyCode.J) || Input.GetKey(KeyCode.JoystickButton2)
            || (controleTiro != null && controleTiro.buttonWest.isPressed);

        if (atirandoComStickDireito)
        {
            direcaoMiraAtual = new Vector3(stickDireito.x, 0f, stickDireito.y).normalized;
        }
        else if (clicandoMouse || Gamepad.current == null
            || MouseMexeuParaMira())
        {
            // Sem controle, ou mouse mexendo de verdade: mira do
            // mouse. No Xbox (sem mouse), soltar o analogico direito
            // mantem a ultima mira em vez de a nave virar sozinha
            // para a posicao parada do mouse na tela.
            direcaoMiraAtual = ObterDirecaoPeloMouse();
        }
        ultimaPosMouseMira = Input.mousePosition;
        mouseMiraInicializado = true;

        if (direcaoMiraAtual.sqrMagnitude > 0.01f)
        {
            // Nave aponta para a mira, inclinando nas curvas (banking
            // proporcional à velocidade da virada + deslize lateral) e
            // mergulhando/empinando conforme acelera para frente/trás.
            // Valores suavizados: a inclinação entra e sai sem solavanco,
            // e a subida/descida da transição também empina/mergulha.
            // Só visual: o tiro sai de direcaoMiraAtual (plana) e da
            // posição, então pitch/roll da raiz não mudam a mira.
            float dt = Time.deltaTime;
            Vector3 miraPlana = new Vector3(
                direcaoMiraAtual.x, 0f, direcaoMiraAtual.z);
            if (miraPlana.sqrMagnitude > 0.01f)
            {
                miraPlana.Normalize();
                if (dt > 0.0001f)
                {
                    // Virada da mira neste quadro (graus/s; positivo =
                    // virando para a direita). O teto ignora o chicote
                    // do mouse de um quadro só.
                    float viradaInstantanea = Mathf.Clamp(
                        Vector3.SignedAngle(direcaoMiraAnterior, miraPlana,
                                            Vector3.up) / dt,
                        -280f, 280f);
                    velocidadeViradaSuave = Mathf.Lerp(
                        velocidadeViradaSuave, viradaInstantanea,
                        1f - Mathf.Exp(-9f * dt));
                }
                direcaoMiraAnterior = miraPlana;
            }
            else
            {
                miraPlana = direcaoMiraAnterior;
            }

            bool noAr = estaVoando || transicaoVooAtiva;
            Vector3 direitaMira = Vector3.Cross(Vector3.up, miraPlana);
            float lateral = Vector3.Dot(direcaoMovimentoAtual, direitaMira);
            float frente = Vector3.Dot(direcaoMovimentoAtual, miraPlana);

            OpcoesOrbit.GarantirCarregado();
            float fatorAcessibilidade =
                OpcoesOrbit.reduzirTremida ? 0.65f : 1f;

            // Banking: virar rápido deita a nave para dentro da curva;
            // deslizar de lado também deita um pouco. No chão, volta a 0.
            float curvaAlvoGraus = noAr
                ? Mathf.Clamp(-velocidadeViradaSuave * 0.115f
                              - lateral * 17f, -31f, 31f)
                  * fatorAcessibilidade
                : 0f;
            float suavizar = 1f - Mathf.Exp(-6.5f * dt);
            inclinacaoCurvaGraus = Mathf.Lerp(
                inclinacaoCurvaGraus, curvaAlvoGraus, suavizar);
            inclinacaoFrenteSuave = Mathf.Lerp(
                inclinacaoFrenteSuave, noAr ? frente : 0f, suavizar);

            float empinaTransicao = Mathf.Clamp(
                -velocidadeVerticalSuave * 2.4f, -13f, 13f)
                * fatorAcessibilidade;
            Quaternion rotacaoAlvo =
                Quaternion.LookRotation(miraPlana, Vector3.up) *
                Quaternion.Euler(
                    inclinacaoFrenteSuave * 10f + empinaTransicao, 0f,
                    inclinacaoCurvaGraus);
            float fator = 1f - Mathf.Exp(-11f * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacaoAlvo, fator);
        }

        bool querAtirar = atirandoComStickDireito || clicandoMouse || apertandoTeclaTiro;

        if (querAtirar && cronometroTiro <= 0f)
        {
            cronometroTiro = cadenciaTiro;
            DispararNormal(direcaoMiraAtual);
        }

        // Poder 1 (Tecla R ou Botão B do Controle)
        if ((Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.JoystickButton1)
            || (controleTiro != null && controleTiro.buttonEast.wasPressedThisFrame)) && timerPoder1 <= 0f)
        {
            timerPoder1 = cooldownPoder1;
            UsarPoder1Especial();
        }

        // Poder 2 (Tecla T ou Botão Y do Controle)
        if ((Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.JoystickButton3)
            || (controleTiro != null && controleTiro.buttonNorth.wasPressedThisFrame)) && timerPoder2 <= 0f)
        {
            timerPoder2 = cooldownPoder2;
            UsarPoder2Especial();
        }
    }

    // ==================================================================
    // DISPAROS POR PERSONAGEM (23/12): cada nave (id 0..9 do
    // catalogo) tem disparo normal, Poder 1 e Poder 2 proprios.
    // Cooldowns NAO mudam (Poder 1 = 6 s, Poder 2 = 15 s) e o
    // danoTiro do catalogo tambem nao: o que muda e padrao,
    // cadencia, velocidade/alcance, cor/escala e o comportamento
    // do Projetil (perfurar, area, perseguir, ondular,
    // ricochetear, fragmentar). DPS normal fica perto do antigo
    // (1,0x a cada 0,28 s = 3,57x danoTiro/s); onde o tiro tem
    // utilidade (area/perseguicao/ricochete/fragmento) o DPS
    // direto cai de proposito. Tabela completa em
    // orbit-dominion-disparos/LEIA-ME-disparos.md.
    // ==================================================================
    private struct ConfigDisparo
    {
        public TipoProjetilOrbit tipo;
        public Color cor;
        public float velocidade;   // m/s
        public float alcance;      // m (tempoVida = alcance/vel.)
        public float escala;       // visual, 1 = tiro de sempre
        public float raioExtra;
        public int perfuracoes;
        public float raioArea;
        public float fracaoArea;
        public float perseguirGraus;
        public float alcancePerseguicao;
        public int ricochetes;
        public float alcanceRicochete;
        public int fragmentos;
        public float fracaoFragmento;
        public float amplitudeOnda;
        public float frequenciaOnda;
        public float fatorHalo;
        public float fatorRastro;
        public float escalaImpacto;
        public EstiloVisualProjetil estilo;
    }

    private static ConfigDisparo NovoConfig(TipoProjetilOrbit tipo,
        Color cor, float velocidade, float alcance, float escala)
    {
        ConfigDisparo c = new ConfigDisparo();
        c.tipo = tipo;
        c.cor = cor;
        c.velocidade = velocidade;
        c.alcance = alcance;
        c.escala = escala;
        c.alcancePerseguicao = 9f;
        c.alcanceRicochete = 7f;
        c.fracaoFragmento = 0.16f;
        c.frequenciaOnda = 8f;
        c.fatorHalo = 1f;
        c.fatorRastro = 1f;
        c.escalaImpacto = 1f;
        c.estilo = EstiloVisualProjetil.Feixe;
        return c;
    }

    // Cadencia (s entre disparos normais) por personagem.
    private static float CadenciaDoPersonagem(int id)
    {
        switch (id)
        {
            case 0: return 0.30f; // Vanguarda: pulso duplo
            case 1: return 0.24f; // Batedora ET: agulha rapida
            case 2: return 0.34f; // Mutante: cuspe toxico
            case 3: return 0.30f; // Grey: raio perfurante
            case 4: return 0.44f; // Colosso: bola pesada lenta
            case 5: return 0.12f; // Interceptor: rajada
            case 6: return 0.32f; // Rainha: esporo ondulante
            case 7: return 0.32f; // Arconte: arco em cadeia
            case 8: return 0.55f; // Tita X-9: canhao de trilho
            case 9: return 0.34f; // Imperador: lanca imperial
            default: return 0.28f;
        }
    }

    // Configuracao do tiro normal do personagem equipado.
    private ConfigDisparo ConfigTiroNormal()
    {
        ConfigDisparo c;
        switch (liderAtualId)
        {
            case 1: // Nave Batedora ET: agulha que persegue leve
                c = NovoConfig(TipoProjetilOrbit.Perseguidor,
                    new Color(0.35f, 1f, 0.85f), 30f, 66f, 0.78f);
                c.perseguirGraus = 55f;
                c.fatorHalo = 0.85f; c.escalaImpacto = 0.80f;
                return c;
            case 2: // Mutante Alado Zumbi: cuspe toxico em area
                c = NovoConfig(TipoProjetilOrbit.Area,
                    new Color(0.45f, 1f, 0.25f), 21f, 58f, 1.25f);
                c.raioArea = 2.2f; c.fracaoArea = 0.45f;
                c.estilo = EstiloVisualProjetil.Bola; // cuspe
                c.fatorHalo = 1.25f; c.fatorRastro = 1.15f;
                c.escalaImpacto = 1.30f;
                return c;
            case 3: // Comandante Grey: raio psionico perfurante
                c = NovoConfig(TipoProjetilOrbit.Perfurante,
                    new Color(0.70f, 0.45f, 1f), 32f, 78f, 0.85f);
                c.perfuracoes = 1; c.raioExtra = 0.04f;
                c.fatorRastro = 1.25f;
                return c;
            case 4: // Colosso Infectado: bola pesada em area
                c = NovoConfig(TipoProjetilOrbit.Pesado,
                    new Color(0.55f, 0.90f, 0.20f), 18f, 52f, 1.70f);
                c.raioExtra = 0.30f;
                c.raioArea = 3.0f; c.fracaoArea = 0.40f;
                c.estilo = EstiloVisualProjetil.Bola; // bola pesada
                c.fatorHalo = 1.45f; c.fatorRastro = 1.35f;
                c.escalaImpacto = 1.55f;
                return c;
            case 5: // Interceptor Ciborgue: rajada de tracers
                c = NovoConfig(TipoProjetilOrbit.Rapido,
                    new Color(1f, 0.65f, 0.20f), 34f, 68f, 0.70f);
                c.raioExtra = -0.04f;
                c.fatorHalo = 0.80f; c.fatorRastro = 0.85f;
                c.escalaImpacto = 0.70f;
                return c;
            case 6: // Rainha Enxame: esporo que serpenteia e estilhaca
                c = NovoConfig(TipoProjetilOrbit.Fragmentavel,
                    new Color(0.75f, 1f, 0.35f), 22f, 60f, 1.10f);
                c.fragmentos = 4; c.fracaoFragmento = 0.16f;
                c.estilo = EstiloVisualProjetil.Bola; // esporo
                c.amplitudeOnda = 4.5f; c.frequenciaOnda = 8f;
                c.fatorHalo = 1.10f; c.escalaImpacto = 1.10f;
                return c;
            case 7: // Arconte Plasmatico: arco que salta de alvo
                c = NovoConfig(TipoProjetilOrbit.Ricochete,
                    new Color(0.95f, 0.35f, 1f), 28f, 70f, 1.00f);
                c.ricochetes = 1; c.alcanceRicochete = 7f;
                c.fatorHalo = 1.10f; c.fatorRastro = 1.20f;
                return c;
            case 8: // Tita Mecanico X-9: trilho pesado perfurante
                c = NovoConfig(TipoProjetilOrbit.Perfurante,
                    new Color(1f, 0.80f, 0.30f), 36f, 84f, 1.45f);
                c.perfuracoes = 2; c.raioExtra = 0.18f;
                c.fatorHalo = 1.35f; c.fatorRastro = 1.40f;
                c.escalaImpacto = 1.45f;
                return c;
            case 9: // Imperador Galactico: lanca perseguidora perfurante
                c = NovoConfig(TipoProjetilOrbit.Perseguidor,
                    new Color(1f, 0.85f, 0.25f), 30f, 78f, 1.20f);
                c.perseguirGraus = 35f; c.perfuracoes = 1;
                c.raioExtra = 0.08f;
                c.fatorHalo = 1.25f; c.fatorRastro = 1.25f;
                c.escalaImpacto = 1.25f;
                return c;
            default: // 0 Vanguarda Estelar (e reserva): pulso ciano
                c = NovoConfig(TipoProjetilOrbit.Comum,
                    new Color(0.35f, 0.90f, 1f), 27f, 72f, 0.92f);
                return c;
        }
    }

    // Disparo normal: padrao proprio de cada personagem. As
    // fracoes sao do danoTiro do catalogo (ver DPS na tabela).
    private void DispararNormal(Vector3 dir)
    {
        ConfigDisparo c = ConfigTiroNormal();
        switch (liderAtualId)
        {
            case 0: // dois pulsos paralelos (0,55x cada)
                DispararComConfig(dir, danoTiro * 0.55f, c, -0.38f, true);
                DispararComConfig(dir, danoTiro * 0.55f, c, 0.38f, false);
                break;
            case 1: DispararComConfig(dir, danoTiro * 0.82f, c, 0f, true); break;
            case 2: DispararComConfig(dir, danoTiro * 1.05f, c, 0f, true); break;
            case 3: DispararComConfig(dir, danoTiro * 1.00f, c, 0f, true); break;
            case 4: DispararComConfig(dir, danoTiro * 1.45f, c, 0f, true); break;
            case 5: // rajada com dispersao alternada minima
                {
                    float desvio = (contadorDisparosNormais % 2 == 0)
                        ? -2.2f : 2.2f;
                    DispararComConfig(
                        Quaternion.Euler(0f, desvio, 0f) * dir,
                        danoTiro * 0.42f, c, 0f, true);
                }
                break;
            case 6: DispararComConfig(dir, danoTiro * 0.95f, c, 0f, true); break;
            case 7: DispararComConfig(dir, danoTiro * 1.00f, c, 0f, true); break;
            case 8: DispararComConfig(dir, danoTiro * 1.90f, c, 0f, true); break;
            case 9: DispararComConfig(dir, danoTiro * 1.15f, c, 0f, true); break;
            default: DispararComConfig(dir, danoTiro, c, 0f, true); break;
        }
        contadorDisparosNormais++;
    }

    // Um projetil com a configuracao dada (normal, Poder 1 ou 2).
    // deslocamentoLateral: tiros paralelos saem lado a lado.
    private void DispararComConfig(Vector3 dir, float danoProj,
        ConfigDisparo c, float deslocamentoLateral, bool tocarSom)
    {
        Vector3 dirPlana = new Vector3(dir.x, 0f, dir.z);
        if (dirPlana.sqrMagnitude < 0.01f) dirPlana = direcaoMiraAtual;
        dirPlana.Normalize();

        instanteUltimoTiro = Time.time;
        // Pousado como robo, o tiro sai da arma dele; voando, sai
        // do bico como sempre.
        Vector3 origem;
        if (roboChao != null && roboChao.RoboVisivel)
        {
            origem = roboChao.PosicaoTiro();
        }
        else
        {
            float alturaTiro = transform.position.y;
            origem = new Vector3(transform.position.x, alturaTiro,
                transform.position.z) + dirPlana * 1.1f;
        }
        if (Mathf.Abs(deslocamentoLateral) > 0.001f)
            origem += Vector3.Cross(Vector3.up, dirPlana)
                * deslocamentoLateral;
        // Faiscas na cor do tiro (EfeitosOrbit ja corta na Baixa
        // e amortece com "reduzir claroes"; tem trava de frequencia).
        EfeitosOrbit.Faiscas(origem, c.cor,
            c.escala >= 1.4f ? 7 : 4);
        if (tocarSom)
        {
            if (c.escala >= 1.4f)
                SonsOrbit.Tocar(SonsOrbit.Som.TiroPesado, 0.38f);
            else
                SonsOrbit.Tocar(SonsOrbit.Som.Tiro,
                    cadenciaTiro < 0.16f ? 0.20f : 0.30f);
        }

        // Projetil reusado do pool, configurado pelo tipo do
        // personagem. Velocidade/alcance proprios substituem o
        // padrao do prefab/esfera (antes 22/24 conforme a origem).
        Projetil p = prefabProjetil != null
            ? Projetil.ObterPrefab(prefabProjetil, origem,
                                   Quaternion.LookRotation(dirPlana))
            : Projetil.ObterEsfera(origem,
                                   Quaternion.LookRotation(dirPlana),
                                   0.35f * c.escala);
        if (prefabProjetil != null)
            p.transform.localScale *= c.escala;
        p.ConfigurarTipo(c.tipo, c.cor);
        p.dono = BaseController.Dono.Jogador;
        p.dano = danoProj;
        p.direcao = dirPlana;
        p.velocidade = c.velocidade;
        p.tempoVida = c.velocidade > 0.1f
            ? c.alcance / c.velocidade : 3f;
        p.tiroAereo = estaVoando;
        p.raioImpactoExtra = c.raioExtra;
        p.perfuracoesRestantes = c.perfuracoes;
        p.raioArea = c.raioArea;
        p.fracaoDanoArea = c.fracaoArea;
        p.perseguirGrausPorSegundo = c.perseguirGraus;
        p.alcancePerseguicao = c.alcancePerseguicao;
        p.ricochetesRestantes = c.ricochetes;
        p.alcanceRicochete = c.alcanceRicochete;
        p.fragmentos = c.fragmentos;
        p.fracaoDanoFragmento = c.fracaoFragmento;
        p.amplitudeOnda = c.amplitudeOnda;
        p.frequenciaOnda = c.frequenciaOnda;
        p.faseOndaInicial = contadorDisparosNormais * 1.7f;
        p.fatorHaloTiro = c.fatorHalo;
        p.fatorRastroTiro = c.fatorRastro;
        p.escalaImpactoTiro = c.escalaImpacto;
        p.estiloVisual = c.estilo;
        p.Ativar();
    }

    // Leque de projeteis centrado na mira (Poder 1 de varios).
    private void DispararLeque(Vector3 dirCentral, int quantidade,
        float aberturaGraus, float fracaoDano, ConfigDisparo c)
    {
        for (int i = 0; i < quantidade; i++)
        {
            float angulo = quantidade <= 1 ? 0f
                : -aberturaGraus + (2f * aberturaGraus * i)
                    / (quantidade - 1);
            DispararComConfig(
                Quaternion.Euler(0f, angulo, 0f) * dirCentral,
                danoTiro * fracaoDano, c, 0f, i == 0);
        }
    }

    // Poder 1 (cooldown de 6 s, como antes): especial de tiro
    // proprio de cada personagem. Soma de dano perto do tiro
    // triplo antigo (1,3+1,2+1,2 = 3,7x), menor onde ha
    // perseguicao/area/cadeia.
    private void UsarPoder1Especial()
    {
        ProgressoOrbit.RegistrarPoderUsado();
        Vector3 dirCentral = direcaoMiraAtual.sqrMagnitude > 0.01f
            ? direcaoMiraAtual : transform.forward;
        ConfigDisparo c = ConfigTiroNormal();
        float raioEfeito = 4.5f;

        SonsOrbit.Tocar(SonsOrbit.Som.TiroPesado, 0.6f);
        switch (liderAtualId)
        {
            case 1: // Enxame Guiado: 4 misseis perseguidores
                c.perseguirGraus = 72f;
                c.estilo = EstiloVisualProjetil.Missil;
                DispararLeque(dirCentral, 4, 18f, 0.88f, c);
                break;
            case 2: // Cuspes em Nuvem: 3 cuspes toxicos
                c.raioArea = 2.4f; c.fracaoArea = 0.40f;
                c.escala = 1.30f;
                DispararLeque(dirCentral, 3, 16f, 1.05f, c);
                raioEfeito = 5f;
                break;
            case 3: // Lancas Mentais: 3 raios perfurantes
                DispararLeque(dirCentral, 3, 10f, 1.15f, c);
                break;
            case 4: // Arremesso Infectado: 1 bomba gigante
                c.escala = 2.10f; c.velocidade = 17f;
                c.alcance = 52f; c.raioExtra = 0.35f;
                c.raioArea = 4.2f; c.fracaoArea = 0.55f;
                c.fatorHalo = 1.60f; c.escalaImpacto = 1.80f;
                DispararComConfig(dirCentral, danoTiro * 2.60f,
                    c, 0f, false);
                raioEfeito = 5.5f;
                break;
            case 5: // Rajada Concentrada: 7 tracers de uma vez
                DispararLeque(dirCentral, 7, 9f, 0.52f, c);
                break;
            case 6: // Chuva de Esporos: 6 esporos ondulantes
                // (sem fragmentar: ja sao 6 projeteis)
                c.fragmentos = 0;
                DispararLeque(dirCentral, 6, 30f, 0.60f, c);
                raioEfeito = 5f;
                break;
            case 7: // Tempestade em Cadeia: 3 arcos, 2 saltos
                c.ricochetes = 2; c.alcanceRicochete = 7.5f;
                DispararLeque(dirCentral, 3, 14f, 1.05f, c);
                break;
            case 8: // Tiro de Cerco: 1 trilho que atravessa tudo
                c.escala = 1.90f; c.velocidade = 34f;
                c.perfuracoes = 3;
                c.raioArea = 2.8f; c.fracaoArea = 0.35f;
                c.escalaImpacto = 1.70f;
                DispararComConfig(dirCentral, danoTiro * 3.40f,
                    c, 0f, false);
                raioEfeito = 5.5f;
                break;
            case 9: // Decreto Imperial: 5 misseis guiados
                c.perseguirGraus = 48f;
                c.estilo = EstiloVisualProjetil.Missil;
                DispararLeque(dirCentral, 5, 22f, 0.72f, c);
                raioEfeito = 5f;
                break;
            default: // 0 Leque Estelar: 5 pulsos
                DispararLeque(dirCentral, 5, 26f, 0.76f, c);
                break;
        }

        OndaVisual.CriarOnda(transform.position, c.cor, raioEfeito, 0.35f);
        EfeitosOrbit.Poder(transform.position, c.cor, raioEfeito);
    }

    private void CurarLider(float fracaoVida)
    {
        vidaAtual = Mathf.Min(vidaMaxima,
            vidaAtual + vidaMaxima * fracaoVida);
    }

    private void EscudoCurto(float duracao)
    {
        timerInvulneravel = Mathf.Max(timerInvulneravel, duracao);
    }

    // Area do Poder 2 (familia toxica): regra antiga mantida --
    // dano em tropa inimiga so pousado; cura de aliado sempre.
    private void AreaPoder2(float raio, float multiplicadorDano,
                            float curaAliado)
    {
        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null) continue;
            float d = Vector2.Distance(
                new Vector2(transform.position.x, transform.position.z),
                new Vector2(t.transform.position.x,
                            t.transform.position.z));
            if (d <= raio)
            {
                if (!estaVoando
                    && t.dono == BaseController.Dono.Inimigo)
                    t.ReceberDano(danoTiro * multiplicadorDano);
                else if (t.dono == BaseController.Dono.Jogador)
                    t.vidaAtual = Mathf.Min(t.vidaMaxima,
                        t.vidaAtual + curaAliado);
            }
        }
    }

    // Rajada em volta (familia sobrecarga), sem som por tiro.
    private void RadialPoder2(int quantidade, float fracaoDano,
                              ConfigDisparo c)
    {
        for (int i = 0; i < quantidade; i++)
        {
            Vector3 dir = Quaternion.Euler(0f,
                i * (360f / quantidade), 0f) * Vector3.forward;
            DispararComConfig(dir, danoTiro * fracaoDano, c, 0f, false);
        }
    }

    // Poder 2 (cooldown de 15 s, como antes): especial proprio
    // por personagem, dentro do orcamento da familia antiga
    // (tipo 0 turbo+cura 24%; tipo 1 area+cura 20%; tipo 2
    // radial+cura 28% -- balanceamento de 22/12). Acrescimo
    // (escudo, tiro traseiro, mais cobertura) e pago com cura
    // menor; a unica excecao e o Imperador (id 9, o mais caro,
    // "Poder Supremo Completo" que era so a nuvem generica).
    private void UsarPoder2Especial()
    {
        ProgressoOrbit.RegistrarPoderUsado();
        SonsOrbit.Tocar(SonsOrbit.Som.Poder, 0.8f);
        ConfigDisparo c = ConfigTiroNormal();
        Color cor = c.cor;
        float raioOnda = 6.5f;

        switch (liderAtualId)
        {
            case 1: // Super Velocidade: mais rapido, cura menor
                timerTurbo = 4.5f; fatorTurboAtual = 1.60f;
                CurarLider(0.20f);
                break;
            case 2: // Nuvem Toxica: area maior, dano/cura menores
                CurarLider(0.18f);
                raioOnda = 9f;
                AreaPoder2(9f, 2.0f, 45f);
                break;
            case 3: // Sobrecarga: radial de 10, cura menor
                CurarLider(0.24f);
                raioOnda = 8f;
                c.perfuracoes = 0; // ganho e cobertura, nao atravessar
                RadialPoder2(10, 0.82f, c);
                break;
            case 4: // Veneno Mortal: area menor e mais forte
                CurarLider(0.22f);
                raioOnda = 7.5f;
                AreaPoder2(7.5f, 2.6f, 30f);
                break;
            case 5: // Propulsao Maxima: arranque + tiro traseiro
                {
                    timerTurbo = 4f; fatorTurboAtual = 1.70f;
                    CurarLider(0.22f);
                    Vector3 tras = direcaoMiraAtual.sqrMagnitude > 0.01f
                        ? -direcaoMiraAtual : -transform.forward;
                    DispararLeque(tras, 3, 14f, 0.70f, c);
                }
                break;
            case 6: // Esporos Acidos: area maxima, cura da horda
                CurarLider(0.20f);
                raioOnda = 10f;
                AreaPoder2(10f, 1.8f, 55f);
                break;
            case 7: // Furia de Plasma: escudo + radial em cadeia
                CurarLider(0.22f);
                EscudoCurto(1.2f);
                raioOnda = 8f;
                RadialPoder2(8, 0.78f, c);
                break;
            case 8: // Blindagem Pesada: escudo longo, radial pesado
                CurarLider(0.26f);
                EscudoCurto(2.0f);
                raioOnda = 8f;
                c.escala = 1.30f;
                c.perfuracoes = 1;
                RadialPoder2(6, 1.05f, c);
                break;
            case 9: // Poder Supremo: nuvem + lancas em volta
                CurarLider(0.22f);
                raioOnda = 9.5f;
                AreaPoder2(9f, 2.2f, 45f);
                c.perseguirGraus = 40f;
                c.estilo = EstiloVisualProjetil.Missil;
                RadialPoder2(8, 0.65f, c);
                break;
            default: // 0 Turbo + Cura + Escudo Curto
                timerTurbo = 5f; fatorTurboAtual = 1.45f;
                CurarLider(0.22f);
                EscudoCurto(1.0f);
                cor = Color.green;
                break;
        }

        OndaVisual.CriarOnda(transform.position, cor, raioOnda, 0.5f);
        EfeitosOrbit.Poder(transform.position, cor, raioOnda);
    }

    private void ProcessarGestaoDeTropasEBases()
    {
        // Marcacao de reciclagem vencida/morta some sozinha (a
        // plaquinha do HUD le o mesmo estado e apaga junto).
        if (dadosMarcadaReciclar != null
            && (tropaMarcadaReciclar == null
                || Time.time >= confirmacaoReciclarAte
                || tropaMarcadaReciclar.vidaAtual <= 0f
                || tropaMarcadaReciclar.dono
                    != BaseController.Dono.Jogador))
            LimparMarcacaoReciclagem();

        if (Input.GetKeyDown(KeyCode.Tab) || Input.mouseScrollDelta.y < -0.1f)
            indiceTropaSelecionada = (indiceTropaSelecionada + 1) % 5;
        else if (Input.mouseScrollDelta.y > 0.1f)
            indiceTropaSelecionada = (indiceTropaSelecionada + 4) % 5;

        // Controle (Xbox): D-pad ←/→ troca o card selecionado e
        // D-pad ↑ cria o soldado selecionado. Era o buraco no Xbox:
        // criar tropa só tinha teclado (4–8/Z) e clique no card.
        // Input System (mesmo do zoom LT/RT da câmera, funciona no
        // UWP): wasPressedThisFrame dispara uma vez por toque, sem
        // repetir enquanto segurar. No legado o D-pad é eixo sem
        // nome definido no projeto, por isso não vai por GetAxis.
        Gamepad controle = Gamepad.current;
        if (controle != null)
        {
            if (controle.dpad.right.wasPressedThisFrame)
            {
                indiceTropaSelecionada = (indiceTropaSelecionada + 1) % 5;
                SonsOrbit.Tocar(SonsOrbit.Som.Foco, 0.75f);
            }
            else if (controle.dpad.left.wasPressedThisFrame)
            {
                indiceTropaSelecionada = (indiceTropaSelecionada + 4) % 5;
                SonsOrbit.Tocar(SonsOrbit.Som.Foco, 0.75f);
            }

            if (controle.dpad.up.wasPressedThisFrame)
                ComprarTropaAtual();

            // Segurar [D-pad cima] 0,6 s: liga/desliga a fila
            // automatica do card selecionado (selo AUTO no card).
            // Um disparo por gesto, igual ao segurar do [R3].
            if (controle.dpad.up.isPressed)
            {
                tempoSegurandoDpadCima += Time.deltaTime;
                if (tempoSegurandoDpadCima >= 0.6f &&
                    !dpadCimaJaAlternouAuto)
                {
                    dpadCimaJaAlternouAuto = true;
                    AlternarFilaAutomaticaSelecionada();
                }
            }
            else
            {
                tempoSegurandoDpadCima = 0f;
                dpadCimaJaAlternouAuto = false;
            }

            // D-pad baixo: alterna a ordem das tropas (Avancar ->
            // Seguir -> Defender -> Patrulhar -> Avancar...).
            if (controle.dpad.down.wasPressedThisFrame)
            {
                indiceOrdemAtual = (indiceOrdemAtual + 1) % 4;
                DarOrdemTropas((TropaController.OrdemTropa)indiceOrdemAtual);
            }

            // L3 (clique do analogico esquerdo): evoluir a base
            // perto. Era so a tecla E. View fica para iniciar a
            // onda ja no preparo (GameManager), sem conflito.
            if (controle.leftStickButton.wasPressedThisFrame)
                EvoluirBaseProxima();

            // [R3] toque curto repete a ultima tropa encomendada;
            // segurar 0,6 s cancela a ultima da fila e devolve a
            // energia. Um disparo por gesto, sem repetir segurando.
            if (controle.rightStickButton.isPressed)
            {
                tempoSegurandoR3 += Time.deltaTime;
                if (tempoSegurandoR3 >= 0.6f && !r3JaCancelou)
                {
                    r3JaCancelou = true;
                    CancelarUltimaConstrucao();
                }
            }
            else
            {
                if (tempoSegurandoR3 > 0f && !r3JaCancelou)
                    RepetirUltimaConstrucao();
                tempoSegurandoR3 = 0f;
                r3JaCancelou = false;
            }
        }

        if (Input.GetKeyDown(KeyCode.V))
            RepetirUltimaConstrucao();
        if (Input.GetKeyDown(KeyCode.Backspace))
            CancelarUltimaConstrucao();

        if (Input.GetKeyDown(KeyCode.Alpha4)) { indiceTropaSelecionada = 0; ComprarTropaAtual(); }
        if (Input.GetKeyDown(KeyCode.Alpha5)) { indiceTropaSelecionada = 1; ComprarTropaAtual(); }
        if (Input.GetKeyDown(KeyCode.Alpha6)) { indiceTropaSelecionada = 2; ComprarTropaAtual(); }
        if (Input.GetKeyDown(KeyCode.Alpha7)) { indiceTropaSelecionada = 3; ComprarTropaAtual(); }
        if (Input.GetKeyDown(KeyCode.Alpha8)) { indiceTropaSelecionada = 4; ComprarTropaAtual(); }

        if (Input.GetKeyDown(KeyCode.Z))
            ComprarTropaAtual();

        if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.JoystickButton5)
            || (controle != null && controle.rightShoulder.wasPressedThisFrame))
            PegarOuSoltarTropa();

        if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.JoystickButton4)
            || (controle != null && controle.leftShoulder.wasPressedThisFrame))
            SelecionarTropasProximas();

        // Segurar [LB]/[Q] 0,6 s: comando de reciclar (marcar e,
        // repetindo o gesto, confirmar). O toque curto acima
        // continua so selecionando; um disparo por gesto, igual
        // ao segurar do [R3] e do [D-pad cima].
        bool segurandoSelecionar = Input.GetKey(KeyCode.Q)
            || (controle != null
                && controle.leftShoulder.isPressed);
        if (segurandoSelecionar)
        {
            tempoSegurandoSelecionar += Time.deltaTime;
            if (tempoSegurandoSelecionar >= 0.6f
                && !selecionarJaReciclou)
            {
                selecionarJaReciclou = true;
                ComandoReciclarTropa();
            }
        }
        else
        {
            tempoSegurandoSelecionar = 0f;
            selecionarJaReciclou = false;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1)) DarOrdemTropas(TropaController.OrdemTropa.Avancar);
        if (Input.GetKeyDown(KeyCode.Alpha2)) DarOrdemTropas(TropaController.OrdemTropa.Seguir);
        if (Input.GetKeyDown(KeyCode.Alpha3)) DarOrdemTropas(TropaController.OrdemTropa.Defender);
        // [G] patrulha (mesma tecla do AirMech) e [C] fila
        // automatica do card selecionado.
        if (Input.GetKeyDown(KeyCode.G)) DarOrdemTropas(TropaController.OrdemTropa.Patrulhar);
        if (Input.GetKeyDown(KeyCode.C)) AlternarFilaAutomaticaSelecionada();

        if (Input.GetKeyDown(KeyCode.E))
            EvoluirBaseProxima();
    }

    public void ComprarTropaAtual()
    {
        if (PerfilManager.Instance == null || GameManager.Instance == null) return;

        DadosTropaCatalogo tropaEscolhida = PerfilManager.Instance.ObterTropaNoSlot(indiceTropaSelecionada);
        if (tropaEscolhida == null) return;

        BaseController baseCentralJog = ObterBaseCentralJogador();
        if (baseCentralJog == null) return;

        // Mesmo caminho de sempre (energia/fila/tempo validados na
        // base), agora com retorno sonoro: na TV, sem clique, não dá
        // para saber se a encomenda entrou ou se faltou energia/fila.
        bool encomendou = baseCentralJog.EncomendarConstrucaoTropa(tropaEscolhida);
        SonsOrbit.Tocar(encomendou ? SonsOrbit.Som.Compra : SonsOrbit.Som.Negado,
            encomendou ? 0.6f : 0.5f);
    }

    // [R3] toque / [V]: encomenda de novo a ultima tropa pedida
    // (vale tambem para encomenda feita clicando no card, pois quem
    // guarda a ultima e a propria base). Sem ultima ou sem
    // energia/fila: som de negado.
    public void RepetirUltimaConstrucao()
    {
        BaseController baseCentralJog = ObterBaseCentralJogador();
        bool encomendou = baseCentralJog != null
            && baseCentralJog.ultimaTropaEncomendada != null
            && baseCentralJog.EncomendarConstrucaoTropa(
                baseCentralJog.ultimaTropaEncomendada);
        SonsOrbit.Tocar(encomendou ? SonsOrbit.Som.Compra : SonsOrbit.Som.Negado,
            encomendou ? 0.6f : 0.5f);
    }

    // Segurar [R3] 0,6 s / [Backspace]: cancela a ultima encomenda
    // da fila (ou a que esta construindo, se a fila estiver vazia)
    // devolvendo a energia inteira. Fila vazia: som de negado.
    public void CancelarUltimaConstrucao()
    {
        BaseController baseCentralJog = ObterBaseCentralJogador();
        bool cancelou = baseCentralJog != null
            && baseCentralJog.CancelarUltimaConstrucao();
        SonsOrbit.Tocar(cancelou ? SonsOrbit.Som.Confirmar : SonsOrbit.Som.Negado,
            cancelou ? 0.55f : 0.5f);
        if (cancelou)
            OndaVisual.CriarOnda(baseCentralJog.transform.position
                + Vector3.up, Color.cyan, 4f, 0.35f);
    }

    // Liga/desliga a fila automatica de uma tropa (card
    // selecionado via segurar [D-pad cima]/[C], ou qualquer card
    // via clique direito no HUD). Som + anel na base: ciano =
    // ligou, cinza = desligou; o selo AUTO fica no card.
    public void AlternarFilaAutomaticaTropa(DadosTropaCatalogo tropa)
    {
        BaseController baseCentralJog = ObterBaseCentralJogador();
        if (baseCentralJog == null || tropa == null)
        {
            SonsOrbit.Tocar(SonsOrbit.Som.Negado, 0.5f);
            return;
        }
        bool ligou = baseCentralJog.AlternarFilaAutomatica(tropa);
        SonsOrbit.Tocar(ligou ? SonsOrbit.Som.Confirmar
            : SonsOrbit.Som.Clique, 0.55f);
        OndaVisual.CriarOnda(baseCentralJog.transform.position
            + Vector3.up,
            ligou ? Color.cyan : new Color(0.55f, 0.60f, 0.65f),
            4f, 0.35f);
    }

    private void AlternarFilaAutomaticaSelecionada()
    {
        if (PerfilManager.Instance == null) return;
        AlternarFilaAutomaticaTropa(
            PerfilManager.Instance.ObterTropaNoSlot(
                indiceTropaSelecionada));
    }

    // ---- Reciclar unidade (estudo AirMech) ----
    // 1o gesto marca a candidata e mostra a plaquinha com o valor
    // (HUD); 2o gesto igual, com a MESMA candidata ainda sendo a
    // mais perto/embarcada, confirma. Se outra tropa virar a mais
    // perto entre os gestos, o 2o gesto so troca a marcacao para
    // ela (nunca desmonta quem nao estava na plaquinha).
    public void ComandoReciclarTropa()
    {
        TropaController candidata =
            EncontrarCandidataReciclagem(
                out DadosTropaCatalogo dados);
        if (candidata == null)
        {
            LimparMarcacaoReciclagem();
            SonsOrbit.Tocar(SonsOrbit.Som.Negado, 0.5f);
            return;
        }

        if (tropaMarcadaReciclar == candidata
            && Time.time < confirmacaoReciclarAte)
        {
            ConfirmarReciclagem(candidata, dados);
            return;
        }

        tropaMarcadaReciclar = candidata;
        dadosMarcadaReciclar = dados;
        confirmacaoReciclarAte =
            Time.time + TempoConfirmarReciclagem;
        SonsOrbit.Tocar(SonsOrbit.Som.Foco, 0.8f);
        OndaVisual.CriarOnda(candidata.transform.position,
            new Color(1f, 0.62f, 0.25f), 2.6f, 0.4f);
        EfeitosOrbit.FlashImpacto(
            candidata.transform.position + Vector3.up * 0.6f,
            new Color(1f, 0.62f, 0.25f), 1.2f);
    }

    // Candidata: tropa propria viva no chao mais perto do lider
    // (ate RaioReciclarTropa, voando ou pousado); sem nenhuma no
    // chao perto, a ultima embarcada (o caso do AirMech, la sobre
    // a base; aqui em qualquer lugar, porque o reembolso parcial
    // ja paga o transporte). Fora: inimiga/neutra, creep
    // automatico (gratis), comandante (nao e TropaController) e
    // tropa pronta na base (ainda e encomenda, cancela pela fila).
    private TropaController EncontrarCandidataReciclagem(
        out DadosTropaCatalogo dados)
    {
        dados = null;
        if (PerfilManager.Instance == null
            || PerfilManager.Instance.catalogoTropas == null)
            return null;

        TropaController maisProxima = null;
        float menorDist = RaioReciclarTropa;
        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null || t.dono != BaseController.Dono.Jogador
                || t.sendoCarregada || t.ehCreepAutomatico
                || t.vidaAtual <= 0f)
                continue;
            float d = Vector2.Distance(
                new Vector2(transform.position.x,
                    transform.position.z),
                new Vector2(t.transform.position.x,
                    t.transform.position.z));
            if (d <= menorDist)
            {
                menorDist = d;
                maisProxima = t;
            }
        }

        TropaController candidata = maisProxima;
        if (candidata == null)
        {
            for (int i = tropasCarregadas.Count - 1; i >= 0; i--)
            {
                TropaController t = tropasCarregadas[i];
                if (t != null && !t.ehCreepAutomatico
                    && t.vidaAtual > 0f)
                {
                    candidata = t;
                    break;
                }
            }
        }
        if (candidata == null) return null;

        dados = PerfilManager.Instance.catalogoTropas
            .Find(x => x.id == candidata.tipoTropa);
        return dados != null ? candidata : null;
    }

    // Metade do custo de energia, proporcional a vida restante,
    // arredondado para baixo, minimo 1 e teto metade do custo:
    // Soldado cheio devolve 25, com metade da vida 12, quase
    // morto 1; Tita cheio devolve 147. Construir e reciclar
    // sempre perde energia (sem loop de farm, tambem na
    // Sobrevivencia, onde reciclar defensor p/ montar outro e
    // estrategia valida e nao quebra o modo).
    private static int CalcularValorReciclagem(
        DadosTropaCatalogo dados, TropaController tropa)
    {
        if (dados == null || tropa == null) return 0;
        float fracaoVida = tropa.vidaMaxima > 0f
            ? Mathf.Clamp01(tropa.vidaAtual / tropa.vidaMaxima)
            : 0f;
        int teto = Mathf.Max(1,
            Mathf.FloorToInt(dados.custoEnergiaPartida
                * FracaoReembolsoReciclagem));
        return Mathf.Clamp(
            Mathf.FloorToInt(dados.custoEnergiaPartida
                * FracaoReembolsoReciclagem * fracaoVida),
            1, teto);
    }

    private void ConfirmarReciclagem(
        TropaController tropa, DadosTropaCatalogo dados)
    {
        int valor = CalcularValorReciclagem(dados, tropa);
        Vector3 posicao = tropa.transform.position;
        if (tropasCarregadas.Remove(tropa))
            ReorganizarPosicoesTropasCarregadas();
        tropasSelecionadas.Remove(tropa);
        LimparMarcacaoReciclagem();
        ReciclouAlgumaTropa = true;

        if (GameManager.Instance != null)
            GameManager.Instance.recursosJogador += valor;

        // Desmontagem, nao explosao: feixe subindo (a energia
        // voltando), faiscas ciano e anel no chao, sem fumaca de
        // morte nem conquista de inimigo derrotado.
        EfeitosOrbit.FeixeEmbarque(posicao, true);
        EfeitosOrbit.Faiscas(posicao + Vector3.up * 0.6f,
            new Color(0.30f, 0.90f, 1f), 14);
        OndaVisual.CriarOnda(posicao, Color.cyan, 3.2f, 0.45f);
        SonsOrbit.TocarPosicional(SonsOrbit.Som.Reciclar, 0.65f,
            posicao);
        tropa.DesmontarParaReciclagem();
    }

    private void LimparMarcacaoReciclagem()
    {
        tropaMarcadaReciclar = null;
        dadosMarcadaReciclar = null;
        confirmacaoReciclarAte = -999f;
    }

    private void CancelarGestoReciclagem()
    {
        LimparMarcacaoReciclagem();
        tempoSegurandoSelecionar = 0f;
        selecionarJaReciclou = false;
    }

    private BaseController ObterBaseCentralJogador()
    {
        if (GameManager.Instance == null || GameManager.Instance.todasAsBases == null) return null;
        foreach (BaseController b in GameManager.Instance.todasAsBases)
        {
            if (b != null && b.ehBaseCentral && b.dono == BaseController.Dono.Jogador)
                return b;
        }
        return null;
    }

    public void PegarOuSoltarTropa()
    {
        if (!estaVoando) return;

        BaseController baseCentralJog = ObterBaseCentralJogador();
        bool estaPertoDaBaseCentral = false;
        if (baseCentralJog != null)
        {
            float distBase = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(baseCentralJog.transform.position.x, baseCentralJog.transform.position.z));
            estaPertoDaBaseCentral = (distBase <= 7.5f);
        }

        if (estaPertoDaBaseCentral && baseCentralJog.tropasProntasNaBase.Count > 0 && tropasCarregadas.Count < MAX_TROPAS_CARREGADAS)
        {
            TropaController retirada = baseCentralJog.RetirarTropaProntaDaBase();
            if (retirada != null)
            {
                EmbarcarTropaNaNave(retirada);
                return;
            }
        }

        if (tropasCarregadas.Count > 0)
        {
            DesembarcarTodasAsTropas();
            return;
        }

        float menorDist = 5.5f;
        TropaController maisProxima = null;
        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            if (t == null || t.dono != BaseController.Dono.Jogador || t.sendoCarregada || t.ehCreepAutomatico) continue;
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(t.transform.position.x, t.transform.position.z));
            if (d < menorDist)
            {
                menorDist = d;
                maisProxima = t;
            }
        }

        if (maisProxima != null && tropasCarregadas.Count < MAX_TROPAS_CARREGADAS)
        {
            EmbarcarTropaNaNave(maisProxima);
        }
    }

    private void EmbarcarTropaNaNave(TropaController tropa)
    {
        if (tropa == null || tropasCarregadas.Count >= MAX_TROPAS_CARREGADAS) return;

        EfeitosOrbit.FeixeEmbarque(tropa.transform.position, true);
        SonsOrbit.Tocar(SonsOrbit.Som.Embarque, 0.55f);
        tropa.sendoCarregada = true;
        tropa.transform.SetParent(transform);
        tropasCarregadas.Add(tropa);
        ReorganizarPosicoesTropasCarregadas();
        OndaVisual.CriarOnda(transform.position, Color.cyan, 2.8f, 0.25f);
    }

    private void ReorganizarPosicoesTropasCarregadas()
    {
        Vector3[] slotsCarga = new Vector3[]
        {
            new Vector3( 0.0f, -1.2f,  0.0f),
            new Vector3(-0.9f, -1.3f, -0.5f),
            new Vector3( 0.9f, -1.3f, -0.5f),
            new Vector3(-0.9f, -1.3f,  0.5f),
            new Vector3( 0.9f, -1.3f,  0.5f)
        };

        for (int i = 0; i < tropasCarregadas.Count; i++)
        {
            if (tropasCarregadas[i] != null)
                tropasCarregadas[i].transform.localPosition = slotsCarga[i % slotsCarga.Length];
        }
    }

    private void DesembarcarTodasAsTropas()
    {
        Vector3[] offsetsPouso = new Vector3[]
        {
            new Vector3( 0.0f, 0f,  0.0f),
            new Vector3(-1.6f, 0f,  1.2f),
            new Vector3( 1.6f, 0f,  1.2f),
            new Vector3(-1.6f, 0f, -1.2f),
            new Vector3( 1.6f, 0f, -1.2f)
        };

        for (int i = 0; i < tropasCarregadas.Count; i++)
        {
            TropaController t = tropasCarregadas[i];
            if (t == null) continue;

            t.transform.SetParent(null);
            Vector3 posPouso = new Vector3(transform.position.x, 0f, transform.position.z) + offsetsPouso[i % offsetsPouso.Length];
            posPouso.y = MapaTerrenoOrbit.AlturaSolo(posPouso) + 0.5f;
            t.transform.position = posPouso;
            t.sendoCarregada = false;
            EfeitosOrbit.FeixeEmbarque(posPouso, false);

            if (GameManager.modoSelecionado == GameManager.ModoJogo.Sobrevivencia ||
                t.EhEstrutura)
                t.ordemAtual = TropaController.OrdemTropa.Defender;
        }

        OndaVisual.CriarOnda(new Vector3(transform.position.x, MapaTerrenoOrbit.AlturaSolo(transform.position) + 0.4f, transform.position.z), Color.green, 4.5f, 0.35f);
        if (tropasCarregadas.Count > 0)
            SonsOrbit.Tocar(SonsOrbit.Som.Desembarque, 0.55f);
        tropasCarregadas.Clear();
    }

    private void SelecionarTropasProximas()
    {
        tropasSelecionadas.Clear();
        OndaVisual.CriarOnda(new Vector3(transform.position.x, 0.3f, transform.position.z), Color.cyan, 9f, 0.4f);

        foreach (TropaController t in RegistroOrbit.Tropas)
        {
            // Estrutura fixa nao entra na selecao de ordens
            // (ordem nao a move; reposicionar e reembarcar).
            if (t == null || t.dono != BaseController.Dono.Jogador || t.ehCreepAutomatico || t.EhEstrutura) continue;
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(t.transform.position.x, t.transform.position.z));
            if (d <= 9f)
                tropasSelecionadas.Add(t);
        }
    }

    private void DarOrdemTropas(TropaController.OrdemTropa novaOrdem)
    {
        indiceOrdemAtual = (int)novaOrdem;
        tropasSelecionadas.RemoveAll(t => t == null);
        if (tropasSelecionadas.Count == 0)
            SelecionarTropasProximas();

        foreach (TropaController t in tropasSelecionadas)
        {
            if (t == null || t.EhEstrutura) continue;
            // Patrulha define o trecho A<->B a partir de onde cada
            // tropa esta agora (ver TropaController.DefinirPatrulha).
            if (novaOrdem == TropaController.OrdemTropa.Patrulhar)
                t.DefinirPatrulha();
            else
                t.ordemAtual = novaOrdem;
        }

        // Retorno na TV: som + anel na cor da ordem (o nome fica
        // escrito no HUD de batalha, ObterOrdemAtualTexto).
        SonsOrbit.Tocar(SonsOrbit.Som.Clique, 0.55f);
        Color corOrdem = novaOrdem == TropaController.OrdemTropa.Avancar
            ? new Color(1f, 0.45f, 0.25f)
            : (novaOrdem == TropaController.OrdemTropa.Seguir
                ? Color.cyan
                : (novaOrdem == TropaController.OrdemTropa.Patrulhar
                    ? new Color(1f, 0.85f, 0.25f) : Color.green));
        OndaVisual.CriarOnda(transform.position, corOrdem, 5.5f, 0.35f);
    }

    public string ObterOrdemAtualTexto()
    {
        if (indiceOrdemAtual == 1) return "SEGUIR";
        if (indiceOrdemAtual == 2) return "DEFENDER";
        if (indiceOrdemAtual == 3) return "PATRULHA";
        return "AVANÇAR";
    }

    private void EvoluirBaseProxima()
    {
        if (GameManager.Instance == null || GameManager.Instance.todasAsBases == null) return;
        foreach (BaseController b in GameManager.Instance.todasAsBases)
        {
            if (b == null || b.dono != BaseController.Dono.Jogador) continue;
            float d = Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(b.transform.position.x, b.transform.position.z));
            if (d <= 6.5f)
            {
                // Sem energia ou ja no nivel maximo: som de negado,
                // para no controle nao parecer que o botao falhou.
                if (b.nivelBase >= 3
                    || GameManager.Instance.recursosJogador
                        < BaseController.CustoEvolucao(b.nivelBase))
                    SonsOrbit.Tocar(SonsOrbit.Som.Negado, 0.5f);
                else
                    b.EvoluirBase();
                return;
            }
        }
        SonsOrbit.Tocar(SonsOrbit.Som.Negado, 0.5f);
    }

    public void ReceberDano(float quantia)
    {
        if (estaMorto || timerInvulneravel > 0f) return;

        vidaAtual -= quantia;
        instanteUltimoDano = Time.time;
        SonsOrbit.Tocar(SonsOrbit.Som.Dano, 0.45f);
        EfeitosOrbit.FlashImpacto(transform.position, new Color(1f, 0.35f, 0.25f), 1.5f);
        EfeitosOrbit.FlashTelaDano(quantia >= 30f ? 1f : 0.65f);
        if (vidaAtual <= 0f)
            Morrer();
    }

    private void Morrer()
    {
        timerTurbo = 0f;
        fatorTurboAtual = 1.45f;
        if (tropasCarregadas.Count > 0)
            DesembarcarTodasAsTropas();

        vidaAtual = 0f;
        estaMorto = true;
        inclinacaoCurvaGraus = 0f;
        inclinacaoFrenteSuave = 0f;
        velocidadeViradaSuave = 0f;
        tempoRestanteRenascimento = tempoRenascimento;
        ultimoSegundoContagem = Mathf.CeilToInt(tempoRenascimento);
        EfeitosOrbit.ExplosaoGrande(transform.position, new Color(1f, 0.45f, 0.20f));
        SonsOrbit.Tocar(SonsOrbit.Som.ExplosaoGrande, 0.9f);
        CameraIsometrica.Tremer(0.45f);
        OndaVisual.CriarOnda(transform.position, Color.red, 8f, 0.5f);
        AtualizarVisibilidadeVisualNave();
    }

    // [A]/[Espaco] morto: paga e renasce ja pelo MESMO caminho da
    // contagem (RenascerNaBase: HP cheio e os 2 s de
    // invulnerabilidade intactos). Sem energia: som de negado e
    // nada acontece (a contagem segue). Pausado nem chega aqui
    // (o Update retorna no timeScale 0), entao o [A] da pausa nao
    // acelera; e o toque que acelera nao vaza como pousar ao
    // renascer (wasPressedThisFrame, e este quadro retorna aqui).
    private void ProcessarAcelerarRenascimento()
    {
        Gamepad controle = Gamepad.current;
        bool apertou = Input.GetKeyDown(KeyCode.Space)
            || Input.GetKeyDown(KeyCode.JoystickButton0)
            || (controle != null
                && controle.buttonSouth.wasPressedThisFrame);
        if (!apertou) return;

        float atraso = Mathf.Min(AtrasoAcelerarRenascimento,
            tempoRenascimento * 0.5f);
        if (tempoRenascimento - tempoRestanteRenascimento < atraso)
            return;

        int custo = CustoAcelerarRenascimento;
        if (GameManager.Instance == null
            || GameManager.Instance.recursosJogador < custo)
        {
            SonsOrbit.Tocar(SonsOrbit.Som.Negado, 0.5f);
            return;
        }

        GameManager.Instance.recursosJogador -= custo;
        SonsOrbit.Tocar(SonsOrbit.Som.Compra, 0.55f);
        RenascerNaBase();
    }

    private void RenascerNaBase()
    {
        estaMorto = false;
        tempoRestanteRenascimento = 0f;
        vidaAtual = vidaMaxima;
        estaVoando = true;
        timerInvulneravel = 2f;

        BaseController baseCentral = ObterBaseCentralJogador();
        Vector3 posicaoBase = baseCentral != null
            ? baseCentral.transform.position
            : new Vector3(-((GameManager.Instance != null ? GameManager.Instance.tamanhoMundoMapa.x : 120f) * 0.36f), 0f, 0f);
        transform.position = new Vector3(
            posicaoBase.x + 3.5f,
            MapaTerrenoOrbit.AlturaSolo(posicaoBase) + alturaVoo,
            posicaoBase.z);
        direcaoMiraAtual = Vector3.right;
        direcaoMiraAnterior = Vector3.right;
        transform.rotation = Quaternion.LookRotation(Vector3.right, Vector3.up);

        velocidadeVerticalSuave = 0f;
        inclinacaoCurvaGraus = 0f;
        inclinacaoFrenteSuave = 0f;
        velocidadeViradaSuave = 0f;
        transicaoVooAtiva = false;
        AtualizarVisibilidadeVisualNave();
        SonsOrbit.Tocar(SonsOrbit.Som.Renascer, 0.85f);
        EfeitosOrbit.AnelCaptura(transform.position, Color.green, 6f);
        EfeitosOrbit.FlashImpacto(transform.position, Color.green, 2.2f);
        OndaVisual.CriarOnda(transform.position, Color.green, 7f, 0.5f);
    }

    // Strings lidas pelo HUD a cada OnGUI: em cache, só remontam quando
    // o valor exibido muda (card trocado / décimo de segundo do poder).
    private string nomeTropaAtualCache;
    private int indiceNomeTropaCache = -1;
    private string nomeCurtoCache;

    public string ObterNomeTropaAtual()
    {
        if (PerfilManager.Instance == null) return "1.Soldado";
        DadosTropaCatalogo t = PerfilManager.Instance.ObterTropaNoSlot(indiceTropaSelecionada);
        if (nomeTropaAtualCache == null ||
            indiceNomeTropaCache != indiceTropaSelecionada ||
            nomeCurtoCache != t.nomeCurto)
        {
            indiceNomeTropaCache = indiceTropaSelecionada;
            nomeCurtoCache = t.nomeCurto;
            nomeTropaAtualCache = (indiceTropaSelecionada + 1) + "." + t.nomeCurto;
        }
        return nomeTropaAtualCache;
    }

    private string cooldownPoder1Cache;
    private int decimosPoder1Cache = -1;
    private string cooldownPoder2Cache;
    private int decimosPoder2Cache = -1;

    public string ObterCooldownPoder1()
    {
        if (timerPoder1 <= 0f) return "PRONTO";
        int decimos = Mathf.CeilToInt(timerPoder1 * 10f);
        if (decimos != decimosPoder1Cache)
        {
            decimosPoder1Cache = decimos;
            cooldownPoder1Cache = timerPoder1.ToString("F1") + "s";
        }
        return cooldownPoder1Cache;
    }

    public string ObterCooldownPoder2()
    {
        if (timerPoder2 <= 0f) return "PRONTO";
        int decimos = Mathf.CeilToInt(timerPoder2 * 10f);
        if (decimos != decimosPoder2Cache)
        {
            decimosPoder2Cache = decimos;
            cooldownPoder2Cache = timerPoder2.ToString("F1") + "s";
        }
        return cooldownPoder2Cache;
    }

    // 0 = pronto, 1 = acabou de usar (para a barrinha do HUD de batalha).
    public float FracaoCooldownPoder1 =>
        cooldownPoder1 > 0f ? Mathf.Clamp01(timerPoder1 / cooldownPoder1) : 0f;
    public float FracaoCooldownPoder2 =>
        cooldownPoder2 > 0f ? Mathf.Clamp01(timerPoder2 / cooldownPoder2) : 0f;
}