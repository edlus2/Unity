using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace QuestForHer
{
    // Sobe o jogo sozinho ao dar Play, mesmo numa cena vazia.
    // Assim a cena Principal pode ser simples e o Play nunca depende
    // de objetos montados na mao no Editor.
    public static class InicializadorQuest
    {
        // Roda a cada Play, mesmo com "domain reload" desligado no
        // Editor: sem isto, material/malha da sessao anterior (ja
        // destruidos) voltam do cache e o mapa nasce roxo/magenta.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void LimparEstadoEntrePlays()
        {
            ModelosQuest.LimparCaches();
            EntradaQuest.Reiniciar();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            ModelosQuest.LimparCaches();
            EntradaQuest.Reiniciar();
            if (UnityEngine.Object.FindFirstObjectByType<JogoQuestForHer>() != null) return;
            var go = new GameObject("QuestForHer");
            go.AddComponent<JogoQuestForHer>();
        }
    }

    public enum Tela
    {
        Titulo,
        EscolhaHeroi,
        ComoJogar,
        Mapa,
        Vilarejo,
        VilarejoInterno,
        Batalha,
        Vitoria
    }

    public enum EstadoMapa
    {
        AguardandoRoleta,
        Girando,
        Movendo,
        EscolhendoCaminho
    }

    // Classe principal. Interface (OnGUI), vilarejo e batalha ficam
    // nos arquivos JogoQuestForHer.Interface/Vilarejo/Batalha.cs.
    public partial class JogoQuestForHer : MonoBehaviour
    {
        const string ChaveSave = "QuestForHer_Save";

        MapaQuest mapa;
        SonsQuest sons;
        Camera cam;
        GameObject heroiObj;
        Transform heroiT;
        RoletaQuest roleta;
        GameObject conjugeObj;
        GameObject filhaObj;

        SaveJogo save;
        Tela tela = Tela.Titulo;
        EstadoMapa estadoMapa = EstadoMapa.AguardandoRoleta;

        float zoom = 1f;
        bool cameraSnap = true; // proximo frame posiciona sem deslizar
        int roletaMostrado = 1;
        int passosRestantes;
        bool semSaidaNoTurno;
        int casaAnterior = -1;
        bool heroiAndando;
        List<int> opcoesCaminho = new List<int>();
        int opcaoSelecionada;
        int escolhaCaminho = -1;

        string toast = "";
        float toastTimer;
        bool confirmarNovoJogo;
        bool menuPausa;
        bool mapaMundiAberto;
        float mapaZoom = 1f;              // visao do alto (Lote 3)
        Vector2 mapaPan = Vector2.zero;   // deslocamento normalizado
        GameObject pedestalHeroi;
        GameObject anelHeroi;
        float aberturaOverlay;
        // Lote 6: pilha do caminho do turno (voltar devolve passos),
        // paineis HABILIDADES/MISSOES e cena curta do portao abrindo.
        readonly List<int> pilhaCaminhoTurno = new List<int>();
        bool painelHabilidades;
        bool painelMissoes;
        int regiaoCenaPortao = -1;
        float fimCenaPortao = -10f;
        string ultimoAvisoPortao = "";
        float tempoUltimoAvisoPortao = -10f;

        // Foco de menu navegavel por controle/teclado (Interface.cs)
        int focoIndice;
        int totalBotoesFrame;
        readonly List<bool> botoesHabilitadosFrame = new List<bool>();
        List<bool> botoesHabilitadosUltimo = new List<bool>();
        bool confirmarPendente;
        int confirmarPendenteFrame = -10;
        int contextoFoco = -1; // empacotado, sem string por frame

        // Direcao guardada durante a animacao de andar (buffer)
        Vector2 direcaoBuffer;
        float tempoBuffer = -10f;

        // Roletinha do bau
        bool bauAberto;
        bool bauGirando;
        bool bauPular;
        int bauDestaque;
        int bauResultado;
        string bauTexto = "";
        bool giroExtraPendente;
        static readonly string[] BauRotulos =
        {
            "OURO", "POÇÕES", "ELIXIR", "EQUIPAMENTO",
            "GIRO EXTRA", "ARMADILHA", "NADA", "TESOURO"
        };

        // Dialogo em casa (vilarejo interno)
        bool dialogoAberto;
        string dialogoNome = "";
        readonly List<string> dialogoFalas = new List<string>();
        int dialogoIndice;

        // Vilarejo interno / origem do painel de servicos
        int origemVilarejo; // 0 mapa, 1 interno, 2 bolsa, 3 viajante
        // Viajante da casa neutra onde pousou (Lote 4)
        GameObject viajanteObj;
        int viajanteAtual = -1;      // indice em Catalogo.Viajantes
        int regiaoViajante;          // regiao da casa do viajante
        MapaQuest.PontoInteracao pontoProximo;
        float tempoAndandoInterno;

        // Modal de mensagem e prompt Sim/Nao (overlay sobre qualquer tela)
        bool mensagemAberta;
        string mensagemTitulo = "";
        string mensagemTexto = "";
        Action aoFecharMensagem;
        bool promptAberto;
        string promptTitulo = "";
        string promptTexto = "";
        Action aoPromptSim;
        Action aoPromptNao;

        int QualidadeEfetiva()
        {
            if (save != null && save.qualidadeGrafica >= 1)
                return Mathf.Clamp(save.qualidadeGrafica, 1, 3);
            bool console =
                Application.platform == RuntimePlatform.GameCoreXboxOne ||
                Application.platform == RuntimePlatform.GameCoreXboxSeries;
            return console ? 1 : 2;
        }

        string NomeQualidade()
        {
            int q = QualidadeEfetiva();
            string nome = q == 1 ? "BAIXA" : q == 3 ? "ALTA" : "MEDIA";
            if (save == null || save.qualidadeGrafica == 0)
                nome += " (AUTO)";
            return nome;
        }

        void AplicarQualidade()
        {
            int q = QualidadeEfetiva();
            if (q == 1)
            {
                QualitySettings.shadows = ShadowQuality.Disable;
                QualitySettings.shadowDistance = 60f;
                QualitySettings.shadowResolution = ShadowResolution.Low;
                QualitySettings.pixelLightCount = 1;
                QualitySettings.antiAliasing = 0;
                QualitySettings.anisotropicFiltering =
                    AnisotropicFiltering.Disable;
                TexturasQuest.DefinirAnisotropia(2);
            }
            else if (q == 3)
            {
                QualitySettings.shadows = ShadowQuality.All;
                QualitySettings.shadowDistance = 220f;
                QualitySettings.shadowResolution = ShadowResolution.High;
                QualitySettings.pixelLightCount = 4;
                QualitySettings.antiAliasing = 4;
                QualitySettings.anisotropicFiltering =
                    AnisotropicFiltering.Enable;
                TexturasQuest.DefinirAnisotropia(8);
            }
            else
            {
                QualitySettings.shadows = ShadowQuality.HardOnly;
                QualitySettings.shadowDistance = 120f;
                QualitySettings.shadowResolution = ShadowResolution.Medium;
                QualitySettings.pixelLightCount = 2;
                QualitySettings.antiAliasing = 2;
                QualitySettings.anisotropicFiltering =
                    AnisotropicFiltering.Enable;
                TexturasQuest.DefinirAnisotropia(4);
            }
            if (mapa != null) mapa.DefinirQualidadeClima(q - 1);
            Debug.Log("[Quest for Her] Qualidade: " + NomeQualidade());
        }

        void Awake()
        {
            sons = gameObject.AddComponent<SonsQuest>();
            mapa = gameObject.AddComponent<MapaQuest>();
            mapa.Construir();
            ModelosQuest.RegistrarContagemDesempenho();
            CriarCamera();
            var roletaGo = new GameObject("Roleta3D");
            roleta = roletaGo.AddComponent<RoletaQuest>();
            roleta.Construir(cam);
            roleta.Mostrar(false);

            SaveJogo carregado = CarregarSave();
            save = carregado != null ? carregado : NovoSave(0);
            save.Normalizar();
            AplicarQualidade();
            mapa.DefinirDiaSemana(save.turnos);
            GarantirEventoSemana();
            GarantirQuadroMissoes();
            sons.DefinirMusicaLigada(save.musicaLigada);
            RecriarHeroiVisual();
            PosicionarHeroiNaCasa(save.casaAtual);
            mapa.DefinirPortaoAberto(save.portaoAberto);
            AtualizarPortoesRegiao();
            tela = Tela.Titulo;
            if (!mapa.MapaValido) MapaBloqueado();
        }

        void CriarCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Camera Principal");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.58f, 0.80f, 0.98f);
            cam.nearClipPlane = 0.3f;
            // Lote 7: mapa 1,7x maior e vilarejo interno/arena
            // afastados p/ z=+-820; far maior p/ titulo enxergar o
            // fundo do mapa sem cortar montanha.
            cam.farClipPlane = 1500f;
            cam.fieldOfView = 46f;
            // Nunca nascer na origem (dentro do heroi/terreno do spawn):
            // comeca ja na vista do titulo e o primeiro AtualizarCamera
            // encaixa direto (cameraSnap), sem atravessar objetos.
            cam.transform.position = new Vector3(0f, 82f, -124f);
            cam.transform.LookAt(new Vector3(0f, 0f, -6f));
            if (FindFirstObjectByType<AudioListener>() == null)
                cam.gameObject.AddComponent<AudioListener>();
        }

        void Update()
        {
            EntradaQuest.Atualizar();
            if (toastTimer > 0f) toastTimer -= Time.deltaTime;
            if (Mathf.Abs(EntradaQuest.ZoomDelta) > 0.01f)
                zoom = Mathf.Clamp(zoom - EntradaQuest.ZoomDelta * 0.0009f, 0.60f, 1.70f);

            AtualizarTutorial(); // Lote 10: dicas contextuais
            AtualizarEntrada();
            if (tela == Tela.Titulo && sons != null)
                sons.PrecarregarProximoEssencial();
            AtualizarTemaMusica();
            VerificarAnuncioEvento();
            AtualizarVilarejoInterno();
            AtualizarCamera();
            if (roleta != null)
                roleta.Mostrar(tela == Tela.Mapa && !mapaMundiAberto && !menuPausa &&
                               !painelConquistas &&
                               !mensagemAberta && !promptAberto && !bauAberto);
            if (pedestalHeroi != null)
                pedestalHeroi.SetActive(tela == Tela.Mapa);
            if (anelHeroi != null)
            {
                float pulso = 3.55f + Mathf.Sin(Time.time * 4.2f) * 0.22f;
                anelHeroi.transform.localScale =
                    new Vector3(pulso, 0.07f, pulso);
            }
        }

        void AtualizarCamera()
        {
            if (cam == null) return;
            Vector3 alvo;
            Vector3 posicaoDesejada;
            // Janela mais estreita que 16:9 (PC) enxerga menos dos
            // lados com o mesmo FOV vertical: afasta a camera na
            // proporcao, com teto, p/ casas vizinhas nao sumirem.
            // Na TV 16:9 o fator e 1 (enquadramento de referencia).
            float aspecto = cam.aspect > 0.1f ? cam.aspect : 1.78f;
            float fatorAspecto = Mathf.Clamp(1.78f / aspecto, 1f, 1.5f);
            if (tela == Tela.Titulo || tela == Tela.EscolhaHeroi || tela == Tela.ComoJogar)
            {
                float ang = Time.time * 0.045f;
                alvo = new Vector3(0f, 0f, -6f);
                posicaoDesejada = alvo + new Vector3(
                    Mathf.Sin(ang) * 118f, 80f,
                    -Mathf.Cos(ang) * 118f) * fatorAspecto;
            }
            else if (regiaoCenaPortao >= 2 && Time.time < fimCenaPortao &&
                     tela == Tela.Mapa)
            {
                // Cena curta: camera olha o portao da proxima regiao
                // abrindo, do lado do vilarejo, e depois volta sozinha.
                Vector3 portao = mapa.PosicaoPortaoRegiao(regiaoCenaPortao);
                Vector3 doVilarejo = -portao;
                doVilarejo.y = 0f;
                if (doVilarejo.sqrMagnitude < 0.01f)
                    doVilarejo = Vector3.back;
                doVilarejo.Normalize();
                alvo = portao + new Vector3(0f, 4.2f, 0f);
                posicaoDesejada = portao + doVilarejo * 30f * fatorAspecto +
                                  new Vector3(0f, 17f, 0f);
            }
            else if (tela == Tela.Batalha)
            {
                // Batalha em outro local, vista de lado (Lote 5):
                // heroi a esquerda, monstro a direita, fundo do bioma.
                // Referencia dele (27/12): personagens grandes de
                // frente um p/ outro sobre a imagem. Pedido dele
                // (29/12, foto): pes pousados no chao do fundo, sem
                // voar -- alvo e camera sobem juntos (+3 m), o que
                // desce os personagens no quadro p/ a parte baixa
                // (pes ~80% da altura) sem mudar o angulo nem o
                // tamanho; a UI foi toda p/ cima (DesenharBatalha).
                alvo = MapaQuest.CentroArenaBatalha + new Vector3(0f, 5.4f, 0f);
                posicaoDesejada = MapaQuest.CentroArenaBatalha +
                    new Vector3(0f, 8.6f, -20f) * zoom * fatorAspecto;
            }
            else if (heroiT != null)
            {
                // Tabuleiro 3D (Lote 7): casas vizinhas agora ficam a
                // ~20 m; camera um pouco mais alta/afastada que no
                // Lote 6 mostra heroi + vizinhas + caminho sem o
                // heroi ficar pequeno. O alvo fica AO SUL do heroi
                // (antes era +2,8 m ao norte): isso sobe o heroi no
                // quadro, p/ cima da roleta/HUD de baixo -- na foto
                // do Lote 6 ele sumia atras da roleta.
                // Lote 14 (pedido dele, foto do Lote 13: "deixa a
                // tela um pouco afastada"): SO o mapa recua x1,20
                // no mesmo raio -- afastamento (37,-25,5) ->
                // (44,4,-30,6), distancia ao heroi 44,9 -> 53,9 m,
                // mesmo angulo de ~61 graus (nao vira camera de
                // cima) e FOV segue 46. O alvo sul escala junto
                // (-5,2 -> -6,24) p/ o heroi ficar na MESMA altura
                // do quadro (~39% do topo, longe da roleta); chao
                // visivel (16:9) vai de z=-21..+22 p/ z=-26..+27 m
                // e a largura na altura do heroi de ~68 p/ ~81 m:
                // as casas vizinhas de ~20 m entram no quadro sem
                // encostar no HUD. Vilarejo interno, batalha,
                // titulo e cena do portao NAO mudam (ramos acima/
                // abaixo); o mapa do alto e desenho 2D, sem camera.
                bool interno = tela == Tela.VilarejoInterno;
                alvo = heroiT.position + (interno
                    ? new Vector3(0f, 0.8f, 1.5f)
                    : new Vector3(0f, 0.8f, -6.24f));
                Vector3 afastamento = interno
                    ? new Vector3(0f, 29f, -20f)
                    : new Vector3(0f, 44.4f, -30.6f);
                posicaoDesejada = heroiT.position +
                    afastamento * zoom * fatorAspecto;
            }
            else return;

            if (cameraSnap)
            {
                cameraSnap = false;
                cam.transform.position = posicaoDesejada;
            }
            else
            {
                float suavidade = 1f - Mathf.Exp(-3.2f * Time.deltaTime);
                cam.transform.position = Vector3.Lerp(cam.transform.position, posicaoDesejada, suavidade);
            }
            cam.transform.LookAt(alvo);
        }

        // ---------------- Entrada (teclado + Xbox, sem clicar) ----------------
        // Menus navegam por setas/WASD/analogico/D-pad, confirmam com
        // Enter/Espaco/botao A e voltam com Esc/botao B. Start (Tab/M)
        // abre o mapa-mundi. Andar casa a casa le a direcao na corrotina
        // de movimento; aqui ficam menus, overlays e atalhos.
        void AtualizarEntrada()
        {
            // Contexto do foco: mudou de tela/subtela, foco volta ao inicio
            // (prompt comeca no "agora nao", por seguranca).
            // Empacotado em int: montar string aqui alocava a
            // cada frame (GC no Xbox) so p/ comparar contexto.
            int contexto = (int)tela | (subTelaVilarejo << 4) |
                           (abaBolsa << 8) | (slotBolsa << 12) |
                           ((int)estadoMapa << 16) |
                           (menuPausa ? 1 << 20 : 0) |
                           (mensagemAberta ? 1 << 21 : 0) |
                           (promptAberto ? 1 << 22 : 0) |
                           (bauAberto ? 1 << 23 : 0) |
                           (dialogoAberto ? 1 << 24 : 0) |
                           (mapaMundiAberto ? 1 << 25 : 0) |
                           (painelHabilidades ? 1 << 26 : 0) |
                           (painelMissoes ? 1 << 27 : 0) |
                           (painelConquistas ? 1 << 28 : 0) |
                           (mostrandoItensBatalha ? 1 << 29 : 0) |
                           (confirmarNovoJogo ? 1 << 30 : 0);
            if (contexto != contextoFoco)
            {
                contextoFoco = contexto;
                focoIndice = promptAberto ? 1 : 0;
                confirmarPendente = false;
            }

            if (mapaMundiAberto)
            {
                // Visao do alto: direcao/analogico desloca, rodinha e
                // Confirmar aproximam (alterna), Start/B/Esc fecha.
                if (EntradaQuest.Direcao != Vector2.zero && mapaZoom > 1.01f)
                    mapaPan += new Vector2(EntradaQuest.Direcao.x,
                                           -EntradaQuest.Direcao.y) * 0.14f / mapaZoom;
                if (Mathf.Abs(EntradaQuest.ZoomDelta) > 0.01f)
                    mapaZoom = Mathf.Clamp(
                        mapaZoom + EntradaQuest.ZoomDelta * 0.0012f, 1f, 3.2f);
                if (EntradaQuest.Confirmar)
                    mapaZoom = mapaZoom > 1.6f ? 1f : 2.2f;
                float limitePan = 0.5f * (1f - 1f / mapaZoom);
                mapaPan.x = Mathf.Clamp(mapaPan.x, -limitePan, limitePan);
                mapaPan.y = Mathf.Clamp(mapaPan.y, -limitePan, limitePan);
                if (EntradaQuest.Start || EntradaQuest.Voltar)
                {
                    mapaMundiAberto = false;
                    sons.Tocar("voltar");
                }
                return;
            }
            if (EntradaQuest.Start &&
                (tela == Tela.Mapa || tela == Tela.VilarejoInterno) &&
                !mensagemAberta && !promptAberto && !bauAberto && !dialogoAberto &&
                !menuPausa && !painelHabilidades && !painelMissoes &&
                !painelConquistas)
            {
                mapaMundiAberto = true;
                sons.Tocar("confirmar");
                return;
            }

            if (EntradaQuest.Bolsa && !mensagemAberta && !promptAberto &&
                !bauAberto && !dialogoAberto && !menuPausa &&
                !painelHabilidades && !painelMissoes && !painelConquistas &&
                ((tela == Tela.Mapa &&
                  estadoMapa == EstadoMapa.AguardandoRoleta) ||
                 tela == Tela.VilarejoInterno))
            {
                AbrirBolsa(tela == Tela.VilarejoInterno ? 4 : 2, 1);
                sons.Tocar("confirmar");
                return;
            }

            bool overlayRecente = Time.time - aberturaOverlay < 0.30f;

            if (mensagemAberta || promptAberto)
            {
                // Overlay e modal: se o foco caiu num botao
                // desabilitado de baixo dele (ex.: ATACAR sob a
                // mensagem de vitoria), pula p/ o primeiro
                // habilitado (o OK), senao o A nunca fecha.
                if (focoIndice < 0 ||
                    focoIndice >= botoesHabilitadosUltimo.Count ||
                    !botoesHabilitadosUltimo[focoIndice])
                    for (int i = 0; i < botoesHabilitadosUltimo.Count; i++)
                        if (botoesHabilitadosUltimo[i]) { focoIndice = i; break; }
                NavegarFoco();
                if (!overlayRecente && EntradaQuest.Confirmar)
                    MarcarConfirmacao();
                if (!overlayRecente && EntradaQuest.Voltar)
                {
                    if (mensagemAberta) FecharMensagem();
                    else ResponderPrompt(false);
                }
                return;
            }
            if (painelConquistas)
            {
                AtualizarEntradaConquistas();
                return;
            }
            if (dialogoAberto)
            {
                if (!overlayRecente && EntradaQuest.Confirmar)
                    AvancarDialogo();
                else if (!overlayRecente && historiaAtiva && EntradaQuest.Voltar)
                    EncerrarDialogoHistoria(); // pula a cena
                return;
            }
            if (bauAberto)
            {
                NavegarFoco();
                if (EntradaQuest.Confirmar)
                {
                    if (bauGirando) bauPular = true;
                    else MarcarConfirmacao();
                }
                if (EntradaQuest.Voltar && !bauGirando)
                    FecharBau();
                return;
            }
            if (menuPausa)
            {
                // Lote 9/11: esquerda/direita em volume, texto e
                // qualidade (foco 4 a 7) ajusta em vez de navegar.
                if (EntradaQuest.Direcao.x != 0f &&
                    focoIndice >= 4 && focoIndice <= 7)
                {
                    float delta = EntradaQuest.Direcao.x > 0f ? 0.1f : -0.1f;
                    if (focoIndice == 4) sons.AjustarVolumeMusica(delta);
                    else if (focoIndice == 5)
                    {
                        sons.AjustarVolumeEfeitos(delta);
                        sons.Tocar("confirmar");
                    }
                    else if (focoIndice == 6)
                    {
                        save.tamanhoTexto =
                            (save.tamanhoTexto + (delta > 0f ? 1 : 2)) % 3;
                        sons.Tocar("confirmar");
                        Salvar();
                    }
                    else
                    {
                        int atual = QualidadeEfetiva();
                        save.qualidadeGrafica = delta > 0f
                            ? (atual >= 3 ? 1 : atual + 1)
                            : (atual <= 1 ? 3 : atual - 1);
                        AplicarQualidade();
                        sons.Tocar("confirmar");
                        Salvar();
                    }
                }
                else NavegarFoco();
                if (EntradaQuest.Confirmar) MarcarConfirmacao();
                if (EntradaQuest.Voltar)
                {
                    menuPausa = false;
                    sons.Tocar("voltar");
                }
                return;
            }

            if (painelHabilidades || painelMissoes)
            {
                NavegarFoco();
                if (EntradaQuest.Confirmar) MarcarConfirmacao();
                if (EntradaQuest.Voltar)
                {
                    painelHabilidades = false;
                    painelMissoes = false;
                    sons.Tocar("voltar");
                }
                return;
            }

            switch (tela)
            {
                case Tela.Titulo:
                case Tela.Vitoria:
                    NavegarFoco();
                    if (EntradaQuest.Confirmar) MarcarConfirmacao();
                    break;
                case Tela.EscolhaHeroi:
                    NavegarFoco();
                    if (EntradaQuest.Confirmar) MarcarConfirmacao();
                    if (EntradaQuest.Voltar) tela = Tela.Titulo;
                    break;
                case Tela.ComoJogar:
                    NavegarFoco();
                    if (EntradaQuest.Confirmar) MarcarConfirmacao();
                    if (EntradaQuest.Voltar) tela = voltarDeComoJogar;
                    break;
                case Tela.Vilarejo:
                    NavegarFoco();
                    if (EntradaQuest.Confirmar) MarcarConfirmacao();
                    if (EntradaQuest.Voltar) FecharVilarejo();
                    break;
                case Tela.Batalha:
                    NavegarFoco();
                    if (EntradaQuest.Confirmar) MarcarConfirmacao();
                    if (EntradaQuest.Voltar && mostrandoItensBatalha)
                        mostrandoItensBatalha = false;
                    break;
                case Tela.Mapa:
                    // Fade de entrada da batalha: tela ainda e Mapa
                    // por 0,38 s, mas o mapa ja nao e jogavel.
                    if (batalhaOcupada) break;
                    if (estadoMapa == EstadoMapa.AguardandoRoleta)
                    {
                        NavegarFoco();
                        if (EntradaQuest.Confirmar) MarcarConfirmacao();
                        if (EntradaQuest.Voltar)
                        {
                            menuPausa = true;
                            sons.Tocar("confirmar");
                        }
                    }
                    // Girando/Movendo/EscolhendoCaminho: direcao e lida
                    // na corrotina de movimento (sem clicar para andar).
                    break;
                case Tela.VilarejoInterno:
                    if (EntradaQuest.Confirmar)
                        InteragirVilarejoInterno();
                    if (EntradaQuest.Voltar)
                    {
                        menuPausa = true;
                        sons.Tocar("confirmar");
                    }
                    break;
            }
        }

        // Confirmacao vale so no frame do toque: A apertado com
        // o botao desabilitado (animacao da batalha, sem ouro na
        // loja) nao pode ficar enfileirado e disparar sozinho
        // quando o botao liberar ou o foco andar.
        void MarcarConfirmacao()
        {
            confirmarPendente = true;
            confirmarPendenteFrame = Time.frameCount;
        }

        void NavegarFoco()
        {
            Vector2 dir = EntradaQuest.Direcao;
            if (dir == Vector2.zero) return;
            int total = botoesHabilitadosUltimo.Count;
            if (total == 0) return;
            int passo = (dir.x > 0f || dir.y < 0f) ? 1 : -1;
            int focoAntes = focoIndice;
            for (int i = 0; i < total; i++)
            {
                focoIndice = (focoIndice + passo + total) % total;
                if (botoesHabilitadosUltimo[focoIndice]) break;
            }
            if (focoIndice != focoAntes) sons.Tocar("foco");
        }

        void FecharMensagem()
        {
            mensagemAberta = false;
            Action acao = aoFecharMensagem;
            aoFecharMensagem = null;
            sons.Tocar("confirmar");
            if (acao != null) acao();
        }

        void ResponderPrompt(bool sim)
        {
            promptAberto = false;
            Action acao = sim ? aoPromptSim : aoPromptNao;
            aoPromptSim = null;
            aoPromptNao = null;
            sons.Tocar(sim ? "confirmar" : "voltar");
            if (acao != null) acao();
        }

        // ---------------- Save ----------------

        SaveJogo NovoSave(int heroi)
        {
            var s = new SaveJogo();
            s.heroi = heroi;
            s.hp = Regras.HpMax(s);
            s.mp = Regras.MpMax(s);
            s.casaAtual = 0;
            return s;
        }

        void Salvar()
        {
            if (save == null) return;
            PlayerPrefs.SetString(ChaveSave, JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }

        SaveJogo CarregarSave()
        {
            if (!PlayerPrefs.HasKey(ChaveSave)) return null;
            try
            {
                SaveJogo s = JsonUtility.FromJson<SaveJogo>(PlayerPrefs.GetString(ChaveSave));
                if (s == null) return null;
                s.Normalizar();
                if (s.versao < 3)
                {
                    // Lote 2: mapa gigante com ids novos. Mantem nivel,
                    // itens, chaves e ouro; a posicao volta ao vilarejo.
                    s.casaAtual = 0;
                }
                if (s.versao < 4)
                {
                    // Lote 3: equipamentos viram pecas colecionaveis da
                    // Bolsa. O nivel antigo do ferreiro (0..5) vira a
                    // peca daquele tier, ja equipada, sem perder forca.
                    // Lote 14: so arma/escudo/roupa (slots 0..2, ids
                    // 0..29 sem renumerar); o 4o slot antigo nao e
                    // mais convertido nem equipado. Campo velho no
                    // JSON e ignorado pelo JsonUtility e peca velha
                    // na lista sai no Normalizar (fora do catalogo).
                    int[] niveisAntigos = { s.armaNivel, s.escudoNivel,
                                            s.armaduraNivel };
                    int[] slotsAntigos = { 0, 1, 2 };
                    for (int i = 0; i < slotsAntigos.Length; i++)
                    {
                        int tier = Mathf.Clamp(niveisAntigos[i], 0, 9);
                        int id = slotsAntigos[i] * 10 + tier;
                        if (!s.equipamentos.Contains(id)) s.equipamentos.Add(id);
                        if (slotsAntigos[i] == 0) s.equipArma = id;
                        else if (slotsAntigos[i] == 1) s.equipEscudo = id;
                        else s.equipRoupa = id;
                    }
                    s.versao = 4;
                    s.Normalizar();
                }
                if (s.versao < 5)
                {
                    // Lote 4: a missao unica antiga vira missao ativa do
                    // quadro, com o progresso que ja tinha (se ja estava
                    // completa, fica pronta para entregar na taverna).
                    // missoesFeitas, evento e musica nascem nos padroes.
                    if (s.missaoAtual >= 0 &&
                        s.missaoAtual < Catalogo.Missoes.Length &&
                        !s.missoesAtivas.Contains(s.missaoAtual) &&
                        s.missoesAtivas.Count < 2)
                    {
                        s.missoesAtivas.Add(s.missaoAtual);
                        s.missoesProgresso.Add(Mathf.Clamp(s.missaoProgresso, 0,
                            Catalogo.Missoes[s.missaoAtual].quantidade));
                    }
                    s.missaoAtual = -1;
                    s.missaoProgresso = 0;
                    s.versao = 5;
                    s.Normalizar();
                }
                if (s.versao < 6)
                {
                    // Lote 9: contadores de conquistas aditivos; o
                    // progresso que ja existe conta inteiro.
                    s.Normalizar();
                    s.versao = 6;
                }
                if (s.versao < 7)
                {
                    // Lote 10: tutorial de dicas. Save antigo com
                    // progresso e de quem ja sabe jogar: nasce com
                    // tudo aprendido e partidas no teto, para nao
                    // ser incomodado. Save zerado comeca o tutorial
                    // normal. Nenhum outro campo e tocado.
                    bool veterano = s.turnos >= 3 || s.nivel > 1 ||
                                    s.TotalChaves > 0 || s.vitorias > 0;
                    if (veterano)
                    {
                        s.tutorialDicasAprendidas =
                            TutorialTodasAprendidas;
                        s.tutorialPartidas = TutorialTetoPartidas + 1;
                    }
                    s.versao = 7;
                    s.Normalizar();
                }
                if (s.versao < 8)
                {
                    // Lote 11: texto/qualidade aditivos.
                    s.versao = 8;
                    s.Normalizar();
                }
                if (s.versao < 9)
                {
                    // Lote 13: mapa espalhado pelo disco todo com
                    // ids novos (423 -> 620 casas) + 5 vilarejos
                    // locais por regiao travando o subchefe. A
                    // posicao volta ao Vilarejo Inicial (id antigo
                    // nao aponta mais para a mesma casa); nivel,
                    // XP, ouro/banco, itens, equipamentos, chaves,
                    // arenas/habilidades, missoes, conquistas e
                    // tutorial ficam intactos. Regiao com chave ja
                    // conquistada nasce com os 5 vilarejos
                    // liberados: ninguem refaz o que ja venceu.
                    s.casaAtual = 0;
                    s.Normalizar();
                    for (int regiao = 1; regiao <= 5; regiao++)
                        if (s.TemChave(regiao - 1))
                            for (int i = 0; i < 5; i++)
                                s.vilarejosLiberados[
                                    (regiao - 1) * 5 + i] = true;
                    s.versao = 9;
                    s.Normalizar();
                }
                if (s.casaAtual < 0 || s.casaAtual >= mapa.Casas.Count) s.casaAtual = 0;
                s.hp = Mathf.Clamp(s.hp, 1, Regras.HpMax(s));
                s.mp = Mathf.Clamp(s.mp, 0, Regras.MpMax(s));
                return s;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Quest for Her] save ilegivel, ignorando: " + e.Message);
                return null;
            }
        }

        bool TemSave()
        {
            return PlayerPrefs.HasKey(ChaveSave);
        }

        // Mapa invalido (validacao na subida, MapaQuest): o jogo
        // nao comeca e o save fica intocado -- Novo Jogo apagaria o
        // progresso para pousar num tabuleiro quebrado.
        bool MapaBloqueado()
        {
            if (mapa != null && mapa.MapaValido) return false;
            string motivo = mapa != null && mapa.ErroMapa.Length > 0
                ? mapa.ErroMapa : "mapa não carregado";
            MostrarMensagem("Mapa não carregado",
                "O mapa do jogo não passou na conferência da " +
                "inicialização, então a partida não começa e o seu " +
                "progresso salvo fica como esta.\n\nMotivo: " +
                motivo + ".\n\nConfira se a pasta " +
                "Assets/Resources/Mapa veio junto no Pull e tente " +
                "de novo.");
            return true;
        }

        void ComecarNovoJogo(int heroi)
        {
            if (MapaBloqueado()) return;
            int textoAntes = save != null ? save.tamanhoTexto : 0;
            int qualidadeAntes = save != null ? save.qualidadeGrafica : 0;
            bool musicaAntes = save == null || save.musicaLigada;
            save = NovoSave(heroi);
            save.tamanhoTexto = textoAntes;
            save.qualidadeGrafica = qualidadeAntes;
            save.musicaLigada = musicaAntes;
            AplicarQualidade();
            mapa.DefinirDiaSemana(save.turnos);
            GarantirEventoSemana();
            GarantirQuadroMissoes();
            sons.DefinirMusicaLigada(save.musicaLigada);
            RemoverViajanteVisual();
            casaAnterior = -1;
            passosRestantes = 0;
            estadoMapa = EstadoMapa.AguardandoRoleta;
            menuPausa = false;
            confirmarNovoJogo = false;
            mapa.DefinirPortaoAberto(false);
            AtualizarPortoesRegiao();
            mapa.DefinirMapaVisivel(true);
            mapa.DefinirVilarejoInternoVisivel(false);
            mapa.LimparDestaques();
            if (filhaObj != null) { Destroy(filhaObj); filhaObj = null; }
            RecriarHeroiVisual();
            PosicionarHeroiNaCasa(0);
            cameraSnap = true;
            TutorialRegistrarPartida(true); // Lote 10
            Salvar();
            tela = Tela.Mapa;
            mapa.LimparRastro();
            IniciarAberturaHistoria();
        }

        void ContinuarJogo()
        {
            if (MapaBloqueado()) return;
            SaveJogo carregado = CarregarSave();
            if (carregado == null)
            {
                // Chave existe mas o conteudo nao le: avisa em vez
                // de CONTINUAR morto em silencio. Nada e apagado;
                // NOVO JOGO comeca do zero se ele quiser.
                MostrarMensagem("Save não lido",
                    "O progresso salvo existe, mas não deu para ler " +
                    "(arquivo cortado ou de outra versão). Nada foi " +
                    "apagado.\n\nSe quiser recomeçar, use NOVO JOGO.");
                return;
            }
            save = carregado;
            AplicarQualidade();
            mapa.DefinirDiaSemana(save.turnos);
            GarantirEventoSemana();
            GarantirQuadroMissoes();
            sons.DefinirMusicaLigada(save.musicaLigada);
            RemoverViajanteVisual();
            casaAnterior = -1;
            passosRestantes = 0;
            estadoMapa = EstadoMapa.AguardandoRoleta;
            menuPausa = false;
            mapa.DefinirPortaoAberto(save.portaoAberto);
            AtualizarPortoesRegiao();
            mapa.DefinirMapaVisivel(true);
            mapa.DefinirVilarejoInternoVisivel(false);
            mapa.LimparDestaques();
            RecriarHeroiVisual();
            PosicionarHeroiNaCasa(save.casaAtual);
            cameraSnap = true;
            tela = Tela.Mapa;
            // Se parou numa casa neutra, o viajante ja esta la.
            CasaDados casa = mapa.Casa(save.casaAtual);
            if (casa.TipoEnum == TipoCasa.Neutra)
            {
                viajanteAtual = IndiceViajanteDaCasa(casa);
                regiaoViajante = casa.regiao;
                MostrarViajanteVisual(casa);
            }
            TutorialRegistrarPartida(false); // Lote 10: conta a partida
            Toast("Bem-vindo de volta!"); // objetivo ja esta no painel do topo
            VerificarConquistas(); // retroativo do save atual, com resumo
        }

        void RecriarHeroiVisual()
        {
            Vector3 posAntes = heroiT != null ? heroiT.position : Vector3.zero;
            Quaternion rotAntes = heroiT != null ? heroiT.rotation : Quaternion.identity;
            bool tinhaPosicao = heroiT != null;
            if (heroiObj != null) Destroy(heroiObj);
            // Pecas equipadas na Bolsa (arma/escudo/roupa, Lote
            // 14): caminho exato por id do save, sem passar cor
            // de peca que nao existe mais nem adivinhar tier.
            heroiObj = ModelosQuest.CriarHeroiEquipado(
                save.heroi, save);
            heroiObj.transform.SetParent(transform, false);
            heroiObj.transform.localScale = Vector3.one * 1.28f;
            heroiT = heroiObj.transform;
            if (tinhaPosicao)
            {
                heroiT.position = posAntes;
                heroiT.rotation = rotAntes;
            }
            // Pedestal dourado com brilho sob o heroi, como na
            // referencia (visivel no mapa e na batalha).
            pedestalHeroi = new GameObject("PedestalHeroi");
            pedestalHeroi.transform.SetParent(heroiT, false);
            pedestalHeroi.transform.localPosition = Vector3.zero;
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, pedestalHeroi.transform,
                "BasePedestal", new Vector3(0f, 0.10f, 0f),
                new Vector3(2.15f, 0.20f, 2.15f),
                new Color(0.80f, 0.60f, 0.26f), 0.45f);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, pedestalHeroi.transform,
                "TopoPedestal", new Vector3(0f, 0.24f, 0f),
                new Vector3(1.70f, 0.14f, 1.70f),
                new Color(0.98f, 0.82f, 0.38f), 0.65f);
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, pedestalHeroi.transform,
                "BrilhoPedestal", new Vector3(0f, 0.05f, 0f),
                new Vector3(3.10f, 0.05f, 3.10f),
                new Color(1f, 0.88f, 0.42f), 1.0f);
            // Anel dourado no chao em volta do heroi (referencia v2);
            // pulsa no Update.
            anelHeroi = ModelosQuest.Primitivo(PrimitiveType.Cylinder,
                pedestalHeroi.transform, "AnelDouradoHeroi",
                new Vector3(0f, 0.16f, 0f),
                new Vector3(3.55f, 0.07f, 3.55f),
                new Color(1f, 0.80f, 0.28f), 1.15f);
        }

        // Entrega uma peca de equipamento (drop/baú/arena/chefe).
        // Retorna texto para a mensagem de recompensa.
        string GanharEquipamento(int id)
        {
            // Id fora do catalogo atual (sorteio antigo) nunca
            // entra na Bolsa nem vira outra peca pelo clamp do
            // EquipPorId: vende como repetido, igual ao -1.
            if (id < 0 || id >= Catalogo.Equipamentos.Length)
            {
                save.ouro += 250;
                return "\nEquipamento repetido vendido por 250 de ouro.";
            }
            EquipDef peca = Catalogo.EquipPorId(id);
            if (save.equipamentos.Contains(id))
            {
                int venda = Mathf.Max(40, peca.preco / 4);
                save.ouro += venda;
                return "\n" + peca.nome + " (repetida) vendida por " + venda + " de ouro.";
            }
            save.equipamentos.Add(id);
            sons.Tocar("chave");
            return "\nNOVO EQUIPAMENTO: " + peca.nome + " (" +
                   Catalogo.NomesRaridade[Catalogo.RaridadeDoTier(peca.tier)] +
                   ")! Equipe na Bolsa (Y/LB ou canto esquerdo).";
        }

        void PosicionarHeroiNaCasa(int casaId)
        {
            if (heroiT == null) return;
            Vector3 pos = mapa.PosicaoCasa(casaId);
            // Lote 8: topo da casa em ~0,84; heroi pousa sobre ela,
            // nao enterrado no disco.
            pos.y = 0.82f;
            heroiT.position = pos;
            heroiT.rotation = Quaternion.identity;
        }

        string NomeHeroi()
        {
            return save.heroi == 0 ? "Pai" : "Mãe";
        }

        // Contador inspirado no RPG de tabuleiro da foto: cada turno
        // completo (girar + andar ate pousar) avanca um dia.
        static readonly string[] DiasSemana =
            { "Segunda", "Terça", "Quarta", "Quinta",
              "Sexta", "Sábado", "Domingo" };

        string TextoSemanaDia()
        {
            int total = Mathf.Max(0, save.turnos);
            return "Semana " + (1 + total / 7) + " · " +
                   DiasSemana[total % 7];
        }

        // Objetivo sempre aponta a PROXIMA regiao da ordem (Lote 6).
        string TextoObjetivo()
        {
            if (save.chefeFinalDerrotado)
                return "Sua filha foi resgatada. Obrigado por jogar!";
            int proxima = save.ProximaRegiao();
            if (proxima <= 5)
            {
                // Lote 13: antes do subchefe, liberar os 5
                // vilarejos locais da regiao (chefe local em cada).
                int vilarejos = save.VilarejosLiberadosNaRegiao(proxima);
                if (vilarejos < 5)
                    return "Objetivo: liberte os vilarejos de " +
                           Catalogo.NomesRegiao[proxima] +
                           " (Vilarejos liberados " + vilarejos +
                           "/5). Com os 5, " +
                           Catalogo.Subchefes[proxima - 1].nome +
                           " pode ser desafiado pela " +
                           Catalogo.NomesChave[proxima - 1] + " (" +
                           save.TotalChaves + "/5).";
                return "Objetivo: derrote " +
                       Catalogo.Subchefes[proxima - 1].nome + " (" +
                       Catalogo.NomesRegiao[proxima] +
                       ", vilarejos liberados 5/5) e pegue a " +
                       Catalogo.NomesChave[proxima - 1] + " (" +
                       save.TotalChaves + "/5).";
            }
            if (!save.portaoAberto)
                return "Objetivo: vá ao Portão das 5 Chaves, ao norte do vilarejo.";
            return "Objetivo: derrote o Soberano das Sombras e resgate sua filha!";
        }

        // Grades/casas trancadas conforme as chaves do save.
        void AtualizarPortoesRegiao()
        {
            if (mapa == null || save == null) return;
            var liberadas = new bool[7];
            for (int regiao = 0; regiao <= 6; regiao++)
                liberadas[regiao] = save.RegiaoLiberada(regiao);
            mapa.DefinirPortoesRegiao(liberadas);
        }

        // Casa de regiao trancada nao e escolhivel. Excecao de save
        // antigo: quem JA esta dentro de uma regiao trancada pode
        // andar nela e sair para o vilarejo (nao fica preso), mas
        // nao reentra depois de sair.
        bool CasaBloqueadaPorPortao(CasaDados atual, CasaDados destino)
        {
            if (destino.regiao == 0) return false;
            if (save.RegiaoLiberada(destino.regiao)) return false;
            if (atual != null && atual.regiao == destino.regiao)
                return false;
            return true;
        }

        string TextoAvisoPortaoTrancado(int regiaoDestino)
        {
            int falta = save.ChaveQueFaltaPara(regiaoDestino);
            int proxima = save.ProximaRegiao();
            string texto = "Portão de " + Catalogo.NomesRegiao[regiaoDestino] +
                           " trancado!";
            if (falta >= 0)
                texto += " Falta a " + Catalogo.NomesChave[falta] +
                         " (" + Catalogo.NomesRegiao[falta + 1] + ").";
            if (proxima <= 5)
                texto += " Próxima região: " +
                         Catalogo.NomesRegiao[proxima] + ".";
            return texto;
        }

        void AvisarPortaoTrancado(int regiaoDestino)
        {
            string texto = TextoAvisoPortaoTrancado(regiaoDestino);
            // Segurar a direcao nao repete o som/toast a cada flick.
            if (texto == ultimoAvisoPortao &&
                Time.time - tempoUltimoAvisoPortao < 2.5f)
                return;
            ultimoAvisoPortao = texto;
            tempoUltimoAvisoPortao = Time.time;
            sons.Tocar("negado");
            Toast(texto);
        }

        // Lote 13: casa do subchefe bloqueada ate liberar os 5
        // vilarejos locais da regiao (padrao dos portoes do
        // Lote 6: a casa nem e oferecida, tentar ir avisa quantos
        // faltam sem gastar passo). O chefe e folha no grafo (um
        // vizinho so), entao bloquear a entrada nao prende ninguem:
        // da ante-casa sempre da para voltar pelo caminho.
        bool CasaBloqueadaPorVilarejos(CasaDados destino)
        {
            return destino.TipoEnum == TipoCasa.Subchefe &&
                   !save.ChefeRegiaoLiberado(destino.regiao);
        }

        void AvisarChefeBloqueado(int regiao)
        {
            int liberados = save.VilarejosLiberadosNaRegiao(regiao);
            string texto = Catalogo.Subchefes[regiao - 1].nome +
                " esta protegido pelos vilarejos de " +
                Catalogo.NomesRegiao[regiao] +
                ": liberte os 5 vilarejos primeiro (Vilarejos " +
                "liberados " + liberados + "/5, faltam " +
                (5 - liberados) + ").";
            if (texto == ultimoAvisoPortao &&
                Time.time - tempoUltimoAvisoPortao < 2.5f)
                return;
            ultimoAvisoPortao = texto;
            tempoUltimoAvisoPortao = Time.time;
            sons.Tocar("negado");
            Toast(texto);
        }

        // Cena curta ao conquistar a chave que libera a proxima
        // regiao: aviso, som de portao, camera olha a grade abrindo.
        IEnumerator CenaPortaoRegiao(int regiao)
        {
            if (regiao < 2 || regiao > 5) yield break;
            AtualizarPortoesRegiao();
            mapa.AnimarAberturaPortaoRegiao(regiao);
            sons.Tocar("portao");
            Toast("O portão de " + Catalogo.NomesRegiao[regiao] +
                  " se abre! Próxima região liberada: " +
                  Catalogo.NomesRegiao[regiao] + ".");
            regiaoCenaPortao = regiao;
            fimCenaPortao = Time.time + 2.6f;
            cameraSnap = false;
            yield return new WaitForSeconds(2.6f);
            regiaoCenaPortao = -1;
        }

        void Toast(string texto)
        {
            toast = texto;
            toastTimer = 5.5f;
        }

        void MostrarMensagem(string titulo, string texto, Action depois = null)
        {
            mensagemTitulo = titulo;
            mensagemTexto = texto;
            aoFecharMensagem = depois;
            mensagemAberta = true;
            aberturaOverlay = Time.time;
        }

        void MostrarPrompt(string titulo, string texto, Action sim, Action nao = null)
        {
            promptTitulo = titulo;
            promptTexto = texto;
            aoPromptSim = sim;
            aoPromptNao = nao;
            promptAberto = true;
            aberturaOverlay = Time.time;
        }

        // ---------------- Roleta e movimento ----------------

        void GirarRoleta()
        {
            if (mapa == null || !mapa.MapaValido) return;
            if (estadoMapa != EstadoMapa.AguardandoRoleta || tela != Tela.Mapa) return;
            if (mensagemAberta || promptAberto || menuPausa || bauAberto || mapaMundiAberto) return;
            if (batalhaOcupada) return; // fade p/ a batalha
            RemoverViajanteVisual(); // o viajante fica para tras
            mapa.LimparRastro(); // rastro novo a cada turno
            int valor = UnityEngine.Random.Range(1, 7);
            int bonus = (save.TemHabilidade(1) ? 1 : 0) +      // Passo Leve
                        (EventoAtivo(2) ? 1 : 0);            // Vento a Favor
            int total = valor + bonus;
            estadoMapa = EstadoMapa.Girando;
            StartCoroutine(AnimarRoleta(valor, total));
        }

        // Roleta 3D embaixo da tela: gira varias voltas e desacelera
        // ate o segmento sorteado parar no ponteiro.
        IEnumerator AnimarRoleta(int valor, int total)
        {
            // Lote 11: disco girando de verdade dentro da moldura,
            // tique por pino desacelerando, parada exata no valor.
            yield return roleta.GirarPara(valor,
                intensidade => sons.Tocar("roleta",
                    0.55f + 0.45f * intensidade,
                    0.92f + 0.25f * (1f - intensidade)),
                () => sons.Tocar("roletaParada"));
            roletaMostrado = total;
            if (total != valor)
                Toast("Roleta: " + valor + " + " + (total - valor) +
                      (EventoAtivo(2) && save.TemHabilidade(1)
                          ? " (Passo Leve + Vento a Favor)"
                          : EventoAtivo(2) ? " do Vento a Favor"
                          : " do Passo Leve") +
                      " = " + total + " casas!");
            yield return new WaitForSeconds(0.15f);
            passosRestantes = total;
            pilhaCaminhoTurno.Clear();
            pilhaCaminhoTurno.Add(save.casaAtual);
            estadoMapa = EstadoMapa.Movendo;
            yield return StartCoroutine(MoverPassos());
        }

        // Escolhe a casa vizinha mais alinhada com a direcao pedida
        // (relativa a camera). Retorna -1 se nenhuma alinhar o bastante.
        int CasaNaDirecao(Vector2 direcao, List<int> opcoes)
        {
            float nota;
            return CasaNaDirecaoNota(direcao, opcoes, out nota);
        }

        int CasaNaDirecaoNota(Vector2 direcao, List<int> opcoes,
                              out float notaMelhor)
        {
            Vector3 frente = cam.transform.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
            frente.Normalize();
            Vector3 direita = cam.transform.right;
            direita.y = 0f;
            direita.Normalize();
            Vector3 desejada = direita * direcao.x + frente * direcao.y;
            Vector3 origem = mapa.PosicaoCasa(save.casaAtual);
            int melhor = -1;
            float melhorNota = 0.35f;
            notaMelhor = melhorNota;
            foreach (int opcao in opcoes)
            {
                Vector3 delta = mapa.PosicaoCasa(opcao) - origem;
                delta.y = 0f;
                if (delta.sqrMagnitude < 0.01f) continue;
                float nota = Vector3.Dot(delta.normalized, desejada.normalized);
                if (nota > melhorNota)
                {
                    melhorNota = nota;
                    melhor = opcao;
                }
            }
            notaMelhor = melhorNota;
            return melhor;
        }

        IEnumerator MoverPassos()
        {
            // Lote 6: voltar pelo passo exatamente inverso do anterior
            // DEVOLVE o passo (restante sobe +1 e o rastro daquele
            // passo apaga), quantas vezes seguidas ele desfizer.
            // Casa diferente consome normal. A pilha guarda o caminho
            // do turno; so o topo-1 conta como "voltar".
            if (pilhaCaminhoTurno.Count == 0)
                pilhaCaminhoTurno.Add(save.casaAtual);
            while (passosRestantes > 0)
            {
                CasaDados atual = mapa.Casa(save.casaAtual);
                List<int> opcoes = new List<int>();
                List<int> bloqueadas = new List<int>();
                foreach (int vizinho in atual.vizinhos)
                {
                    CasaDados destino = mapa.Casa(vizinho);
                    // Portao das 5 Chaves fechado: alem dele nao entra.
                    bool alemFechado =
                        atual.TipoEnum == TipoCasa.Portao &&
                        destino.alemPortao && !save.portaoAberto &&
                        save.TotalChaves < 5;
                    // Regiao fora da ordem ainda trancada: a casa nem
                    // e oferecida (o portao fisico fecha a estrada).
                    if (alemFechado ||
                        CasaBloqueadaPorPortao(atual, destino) ||
                        CasaBloqueadaPorVilarejos(destino))
                    {
                        bloqueadas.Add(vizinho);
                        continue;
                    }
                    opcoes.Add(vizinho);
                }
                if (opcoes.Count == 0)
                {
                    // Sem saida (ex.: mapa nao carregou e nasceu so a
                    // casa de emergencia, sem vizinhos): marca para o
                    // fechamento nao consumir o turno sem andar.
                    semSaidaNoTurno = true;
                    break;
                }

                // Sem clicar para andar: destaca as casas alcancaveis e
                // espera o jogador se mover na direcao (setas/WASD,
                // analogico ou D-pad). Cada toque = um passo.
                opcoesCaminho = opcoes;
                estadoMapa = EstadoMapa.EscolhendoCaminho;
                mapa.DestacarCasas(opcoes, save.casaAtual);
                int destinoId = -1;
                while (destinoId < 0)
                {
                    // Mapa do alto aberto no meio do turno (planejar
                    // rota): direcao ali desloca a vista com zoom,
                    // nao pode andar atras do mapa nem gastar passo.
                    if (mapaMundiAberto)
                    {
                        direcaoBuffer = Vector2.zero;
                        tempoBuffer = -10f;
                        yield return null;
                        continue;
                    }
                    Vector2 direcao = Vector2.zero;
                    if (Time.time - tempoBuffer < 0.65f)
                    {
                        direcao = direcaoBuffer;
                        direcaoBuffer = Vector2.zero;
                        tempoBuffer = -10f;
                    }
                    else if (EntradaQuest.Direcao != Vector2.zero)
                    {
                        direcao = EntradaQuest.Direcao;
                    }
                    if (direcao != Vector2.zero)
                    {
                        float notaLivre;
                        destinoId = CasaNaDirecaoNota(direcao, opcoes,
                                                      out notaLivre);
                        // Tentou ir para a regiao trancada (direcao mais
                        // alinhada com a casa bloqueada): avisa qual
                        // chave falta e qual e a proxima regiao, sem
                        // gastar passo nem andar.
                        if (bloqueadas.Count > 0)
                        {
                            float notaBloqueada;
                            int casaBloqueada = CasaNaDirecaoNota(
                                direcao, bloqueadas, out notaBloqueada);
                            if (casaBloqueada >= 0 &&
                                notaBloqueada > notaLivre + 0.05f)
                            {
                                destinoId = -1;
                                CasaDados destinoBloqueado =
                                    mapa.Casa(casaBloqueada);
                                if (destinoBloqueado.alemPortao)
                                    Toast("Portão das 5 Chaves selado: " +
                                          "faltam chaves (" +
                                          save.TotalChaves + "/5). " +
                                          TextoObjetivo());
                                else if (CasaBloqueadaPorVilarejos(
                                             destinoBloqueado))
                                    AvisarChefeBloqueado(
                                        destinoBloqueado.regiao);
                                else
                                    AvisarPortaoTrancado(
                                        destinoBloqueado.regiao);
                            }
                        }
                        if (destinoId < 0 &&
                            Time.time - tempoUltimoAvisoPortao > 0.4f)
                            sons.Tocar("negado");
                    }
                    if (destinoId < 0) yield return null;
                }
                mapa.LimparDestaques();
                estadoMapa = EstadoMapa.Movendo;

                int casaDeOndeVeio = save.casaAtual;
                bool desfazendo = pilhaCaminhoTurno.Count >= 2 &&
                    destinoId ==
                        pilhaCaminhoTurno[pilhaCaminhoTurno.Count - 2];
                yield return StartCoroutine(AndarAteCasa(destinoId, desfazendo));
                if (desfazendo)
                {
                    pilhaCaminhoTurno.RemoveAt(pilhaCaminhoTurno.Count - 1);
                    mapa.RemoverUltimoRastro();
                    passosRestantes++; // devolve o passo desfeito
                }
                else
                {
                    pilhaCaminhoTurno.Add(destinoId);
                    mapa.MarcarRastro(casaDeOndeVeio, destinoId);
                    passosRestantes--;
                }

                CasaDados chegou = mapa.Casa(save.casaAtual);

                // REGRA DO EDLU: so para no fim da contagem da roleta.
                // Passar por cima de vilarejo/arena/chefe/bau/loja/evento
                // com passos restantes NAO dispara nada nem pergunta:
                // ele tem que gastar todos os passos andando. O efeito
                // da casa so acontece ao pousar nela no ultimo passo
                // (ResolverCasaAtual, depois do laco). Voltar desfazendo
                // tambem nao dispara nada: so o pouso final resolve.
                // Unica excecao mecanica: o portao abre ao passar com as
                // 5 chaves, senao nao daria para atravessar; sem as
                // chaves, o caminho alem do portao nem e oferecido.
                if (chegou.TipoEnum == TipoCasa.Portao && !save.portaoAberto &&
                    save.TotalChaves >= 5)
                {
                    yield return StartCoroutine(AbrirPortaoAnimacao());
                }
            }

            // Guarda (observacao da Toqi na issue #6): sem saida e sem
            // ter andado nenhum passo, o turno NAO e consumido nem a
            // casa resolve — avisa e volta pra roleta. Se ja andou e
            // travou depois, o fechamento normal abaixo vale.
            if (semSaidaNoTurno && pilhaCaminhoTurno.Count <= 1)
            {
                semSaidaNoTurno = false;
                passosRestantes = 0;
                pilhaCaminhoTurno.Clear();
                estadoMapa = EstadoMapa.AguardandoRoleta;
                Debug.LogWarning("[Quest] sem opcoes de caminho e sem " +
                                 "andar: turno nao consumido. Confira " +
                                 "se Resources/Mapa/mapa.json veio junto.");
                MostrarMensagem("Sem caminho",
                    "Não há para onde andar a partir daqui, então o " +
                    "turno não foi consumido. Se o mapa não carregou, " +
                    "confira a pasta Assets/Resources/Mapa.");
                yield break;
            }
            semSaidaNoTurno = false;

            // Turno completo: pousou no fim da contagem, o dia avanca.
            // A casa resolve ainda sob o evento da semana que terminou;
            // so depois a semana vira (novo evento + anuncio em painel
            // assim que a tela estiver livre).
            pilhaCaminhoTurno.Clear();
            save.turnos++;
            mapa.DefinirDiaSemana(save.turnos);
            estadoMapa = EstadoMapa.AguardandoRoleta;
            Salvar();
            VerificarConquistas();
            ResolverCasaAtual();
            if (save.semanaEvento != SemanaAtual())
            {
                GarantirEventoSemana();
                Salvar();
            }
        }

        // desfazendo: voltar pelo caminho devolve o passo, entao
        // tambem nao pode curar (Pele de Carvalho) nem machucar
        // (veneno) de novo -- senao ida-e-volta cura infinito
        // sem gastar passo nem turno.
        IEnumerator AndarAteCasa(int destinoId, bool desfazendo)
        {
            Vector3 de = heroiT.position;
            Vector3 para = mapa.PosicaoCasa(destinoId);
            para.y = 0.82f;
            float distancia = Vector3.Distance(de, para);
            float duracao = Mathf.Clamp(distancia / 15f, 0.32f, 1.4f); // Lote 7: mapa 1,7x
            Vector3 direcao = para - de;
            direcao.y = 0f;
            Quaternion rotAlvo = direcao.sqrMagnitude > 0.01f
                ? Quaternion.LookRotation(direcao.normalized)
                : heroiT.rotation;
            sons.Tocar("passo");
            heroiAndando = true;
            float tempo = 0f;
            while (tempo < duracao)
            {
                tempo += Time.deltaTime;
                float frac = Mathf.Clamp01(tempo / duracao);
                Vector3 pos = Vector3.Lerp(de, para, frac);
                // Desce da casa (0,82) para a estrada (topo 0,28)
                // no meio do passo e sobe na casa seguinte, com
                // pulinhos; ponte (topo ~0,24) fica abaixo do pe.
                pos.y = Mathf.Lerp(de.y, para.y, frac)
                        - Mathf.Sin(frac * Mathf.PI) * 0.45f
                        + Mathf.Abs(Mathf.Sin(frac * Mathf.PI * 3f)) * 0.10f;
                heroiT.position = pos;
                heroiT.rotation = Quaternion.Slerp(heroiT.rotation, rotAlvo,
                                                   1f - Mathf.Exp(-8f * Time.deltaTime));
                if (!mapaMundiAberto &&
                    EntradaQuest.Direcao != Vector2.zero)
                {
                    direcaoBuffer = EntradaQuest.Direcao;
                    tempoBuffer = Time.time;
                }
                yield return null;
            }
            heroiT.position = para;
            heroiAndando = false;
            casaAnterior = save.casaAtual;
            save.casaAtual = destinoId;

            if (!desfazendo && save.TemHabilidade(3)) // Pele de Carvalho
                save.hp = Mathf.Min(Regras.HpMax(save), save.hp + 2);
            if (!desfazendo && save.envenenado)
            {
                save.hp = Mathf.Max(1, save.hp - 2);
                Toast("O veneno machuca... HP " + save.hp + "/" + Regras.HpMax(save) +
                      ". Use um antídoto!");
            }
        }

        IEnumerator AbrirPortaoAnimacao()
        {
            sons.Tocar("portao");
            Toast("As 5 chaves se encaixam... o Portão das 5 Chaves se abre!");
            // As 5 fechaduras acendem uma a uma, na cor de cada chave
            CasaDados casaPortao = null;
            foreach (CasaDados c in mapa.Casas)
                if (c.TipoEnum == TipoCasa.Portao) casaPortao = c;
            var fechaduras = new List<GameObject>();
            if (casaPortao != null)
            {
                for (int i = 0; i < 5; i++)
                {
                    sons.Tocar("chave");
                    fechaduras.Add(ModelosQuest.Primitivo(PrimitiveType.Sphere,
                        transform, "FechaduraAcesa" + i,
                        casaPortao.Posicao + new Vector3(-4.8f + i * 2.4f, 7.6f, -1.8f),
                        new Vector3(1.15f, 1.15f, 1.15f), Catalogo.CoresChave[i], 1.3f));
                    yield return new WaitForSeconds(0.38f);
                }
            }
            float tempo = 0f;
            Vector3 pos = mapa.PortaPortao.transform.localPosition;
            while (tempo < 1.4f)
            {
                tempo += Time.deltaTime;
                pos.y = Mathf.Lerp(MapaQuest.PortaFechadaY, MapaQuest.PortaAbertaY,
                                   Mathf.Clamp01(tempo / 1.4f));
                mapa.PortaPortao.transform.localPosition = pos;
                yield return null;
            }
            foreach (GameObject f in fechaduras)
                if (f != null) Destroy(f);
            save.portaoAberto = true;
            mapa.DefinirPortaoAberto(true);
            Salvar();
            Toast("Portão aberto! A rota final leva ao Soberano das Sombras.");
        }

        // ---------------- Resolucao da casa onde parou ----------------

        void ResolverCasaAtual()
        {
            save.Normalizar();
            CasaDados casa = mapa.Casa(save.casaAtual);
            switch (casa.TipoEnum)
            {
                case TipoCasa.Batalha:
                    IniciarBatalhaComum(casa);
                    break;
                case TipoCasa.Evento:
                    ResolverEvento(casa);
                    break;
                case TipoCasa.Bau:
                    ResolverBau(casa);
                    break;
                case TipoCasa.Neutra:
                {
                    viajanteAtual = IndiceViajanteDaCasa(casa);
                    regiaoViajante = casa.regiao;
                    MostrarViajanteVisual(casa);
                    sons.Tocar("viajante");
                    string texto = Catalogo.Viajantes[viajanteAtual].nome +
                        " está aqui. " +
                        Catalogo.Viajantes[viajanteAtual].fala;
                    texto += AplicarChuvaAbencoada();
                    Toast(texto);
                    break;
                }
                case TipoCasa.EntradaVilarejo:
                case TipoCasa.Vilarejo:
                    Toast("Você está no Vilarejo Inicial. Confirme ENTRAR NO VILAREJO para andar lá dentro.");
                    break;
                case TipoCasa.Arena:
                {
                    int regiao = Mathf.Clamp(casa.regiao, 1, 5);
                    save.Normalizar();
                    bool jaVenceu = save.arenas[regiao - 1];
                    string texto = jaVenceu
                        ? "Você já venceu esta arena e pegou a recompensa única.\n" +
                          "Quer desafiar de novo só pelo ouro e XP? (sem fugir!)"
                        : "Desafio opcional: uma horda de combates seguidos, fechando " +
                          "com um elite. Sem fugir!\n\nRecompensa única: " +
                          Catalogo.NomesRecompensaArena[regiao - 1] + ".\n" +
                          Catalogo.DescricoesRecompensaArena[regiao - 1] +
                          "\n\nSe perder, volta ao vilarejo e perde parte do ouro carregado.";
                    MostrarPrompt(casa.rotulo, texto,
                        delegate { IniciarBatalhaArena(casa); },
                        delegate { Toast("Você deixou a arena para depois."); });
                    break;
                }
                case TipoCasa.VilarejoLocal:
                {
                    // Lote 13: pousar no vilarejo chama o chefe
                    // local (so para no fim da contagem, regra de
                    // sempre). Ja liberado: moradores agradecem,
                    // sem batalha nem recompensa repetida.
                    VilarejoDef vilarejo = Catalogo.VilarejoDaCasa(casa);
                    if (vilarejo == null)
                    {
                        Toast("Um vilarejo simples de " +
                              Catalogo.NomesRegiao[casa.regiao] + ".");
                    }
                    else if (save.VilarejoLiberado(casa.regiao,
                                                    casa.vilarejo))
                    {
                        Toast(vilarejo.nome + " esta livre! Os " +
                              "moradores agradecem. Vilarejos " +
                              "liberados " +
                              save.VilarejosLiberadosNaRegiao(
                                  casa.regiao) + "/5 em " +
                              Catalogo.NomesRegiao[casa.regiao] + ".");
                    }
                    else
                    {
                        IniciarBatalhaVilarejo(casa);
                    }
                    break;
                }
                case TipoCasa.Subchefe:
                {
                    int regiao = Mathf.Clamp(casa.regiao, 1, 5);
                    if (save.TemChave(regiao - 1))
                    {
                        Toast("O subchefe já foi derrotado. A " +
                              Catalogo.NomesChave[regiao - 1] + " é sua.");
                    }
                    else if (!save.ChefeRegiaoLiberado(regiao))
                    {
                        // Rede de seguranca: o movimento ja bloqueia
                        // a entrada (CasaBloqueadaPorVilarejos); se
                        // pousar aqui por save antigo/editado, avisa
                        // sem batalha e sem punir.
                        AvisarChefeBloqueado(regiao);
                    }
                    else
                    {
                        IniciarBatalhaSubchefe(casa);
                    }
                    break;
                }
                case TipoCasa.Portao:
                    if (save.portaoAberto)
                        Toast("O Portão das 5 Chaves está aberto.");
                    else if (save.TotalChaves >= 5)
                        StartCoroutine(AbrirPortaoAnimacao());
                    else
                        MostrarMensagem("Portão das 5 Chaves",
                            "O portão está selado. Você tem " + save.TotalChaves +
                            " de 5 chaves.\n\n" + TextoObjetivo());
                    break;
                case TipoCasa.ChefeFinal:
                    if (save.chefeFinalDerrotado)
                        Toast("O trono está vazio. Sua filha já foi resgatada.");
                    else
                        IniciarBatalhaChefeFinal(casa);
                    break;
            }
        }

        void ResolverEvento(CasaDados casa)
        {
            int sorte = UnityEngine.Random.Range(0, 8);
            string titulo = "Casa de evento";
            string texto;
            switch (sorte)
            {
                case 0:
                {
                    int ouro = UnityEngine.Random.Range(30, 91);
                    save.ouro += ouro;
                    sons.Tocar("moeda");
                    texto = "Você achou uma bolsa esquecida na estrada: +" + ouro + " de ouro!" +
                            RegistrarProgressoMissao(6, casa.regiao, ouro);
                    break;
                }
                case 1:
                {
                    int cura = Mathf.RoundToInt(Regras.HpMax(save) * 0.30f);
                    save.hp = Mathf.Min(Regras.HpMax(save), save.hp + cura);
                    sons.Tocar("cura");
                    texto = "Uma fonte cristalina restaura suas forças: +" + cura + " de HP.";
                    break;
                }
                case 2:
                {
                    int item = UnityEngine.Random.Range(0, 3);
                    sons.Tocar("moeda");
                    texto = "Um viajante agradecido lhe deu: " +
                            GanharItem(item, 1) + "!";
                    break;
                }
                case 3:
                {
                    int xp = UnityEngine.Random.Range(25, 61);
                    texto = "Você treinou com um andarilho misterioso: +" + xp + " de XP." +
                            GanharXp(xp);
                    break;
                }
                case 4:
                {
                    int perda = Mathf.Min(save.ouro, UnityEngine.Random.Range(20, 71));
                    save.ouro -= perda;
                    sons.Tocar("negado");
                    texto = "Armadilha de bandidos! Você perdeu " + perda +
                            " de ouro carregado. (O banco protege o que está guardado.)";
                    break;
                }
                case 5:
                {
                    int dano = Mathf.RoundToInt(Regras.HpMax(save) * 0.12f);
                    save.hp = Mathf.Max(1, save.hp - dano);
                    sons.Tocar("dano");
                    texto = "Você caiu numa armadilha de espinhos: -" + dano + " de HP.";
                    break;
                }
                case 6:
                    if (save.envenenado)
                    {
                        texto = "Um enxame de insetos passa zumbindo, mas você se protege a tempo.";
                    }
                    else
                    {
                        save.envenenado = true;
                        sons.Tocar("dano");
                        texto = "Insetos venenosos picaram você! Está envenenado: " +
                                "perde HP ao andar e nas batalhas. Use um antídoto.";
                    }
                    break;
                default:
                {
                    int mana = Mathf.RoundToInt(Regras.MpMax(save) * 0.40f);
                    save.mp = Mathf.Min(Regras.MpMax(save), save.mp + mana);
                    sons.Tocar("cura");
                    texto = "Um círculo de runas brilha sob seus pés: +" + mana + " de MP.";
                    break;
                }
            }
            texto += AplicarChuvaAbencoada();
            texto += RegistrarEventoVivido();
            Salvar();
            MostrarMensagem(titulo, texto);
        }

        // ---------------- Roletinha do bau ----------------
        // Destaque percorre os resultados rapido e desacelera ate cair
        // certinho no sorteado. A/Enter durante o giro pula para o fim.
        void ResolverBau(CasaDados casa)
        {
            bauAberto = true;
            bauGirando = true;
            bauPular = false;
            bauTexto = "";
            aberturaOverlay = Time.time;
            // Semana da Fortuna: menos armadilha/vazio, mais
            // tesouro/equipamento/elixir (mesma roletinha).
            int[] pesos = EventoAtivo(4)
                ? new[] { 26, 16, 10, 15, 8, 5, 3, 17 }
                : new[] { 24, 16, 7, 10, 8, 12, 9, 14 };
            int totalPesos = 0;
            foreach (int peso in pesos) totalPesos += peso;
            int sorteio = UnityEngine.Random.Range(0, totalPesos);
            bauResultado = 0;
            while (bauResultado < pesos.Length - 1 &&
                   sorteio >= pesos[bauResultado])
            {
                sorteio -= pesos[bauResultado];
                bauResultado++;
            }
            bauDestaque = UnityEngine.Random.Range(0, BauRotulos.Length);
            sons.Tocar("bauAbrir");
            StartCoroutine(GirarRoletinhaBau(casa));
        }

        IEnumerator GirarRoletinhaBau(CasaDados casa)
        {
            int passos = 18 + ((bauResultado - bauDestaque) % BauRotulos.Length +
                               BauRotulos.Length) % BauRotulos.Length;
            for (int i = 0; i < passos; i++)
            {
                if (bauPular) break;
                bauDestaque = (bauDestaque + 1) % BauRotulos.Length;
                sons.Tocar("roleta");
                float frac = (float)i / passos;
                float espera = Mathf.Lerp(0.055f, 0.42f, frac * frac);
                yield return new WaitForSeconds(espera);
            }
            bauDestaque = bauResultado;
            bauGirando = false;
            bauTexto = AplicarResultadoBau(casa, bauResultado) +
                       RegistrarProgressoMissao(3, casa.regiao) +
                       RegistrarBauAberto();
            Salvar();
        }

        string AplicarResultadoBau(CasaDados casa, int resultado)
        {
            switch (resultado)
            {
                case 0:
                {
                    int ouro = UnityEngine.Random.Range(80, 201) + casa.nivel * 18;
                    if (EventoAtivo(4)) ouro = Mathf.RoundToInt(ouro * 1.5f);
                    save.ouro += ouro;
                    sons.Tocar("bauPremio");
                    return "O baú estava cheio de moedas: +" + ouro + " de ouro!" +
                           (EventoAtivo(4) ? " (Semana da Fortuna!)" : "") +
                           RegistrarProgressoMissao(6, casa.regiao, ouro);
                }
                case 1:
                    sons.Tocar("bauPremio");
                    return "Poções guardadas com carinho: +" +
                           GanharItem(0, 2) + " e +" +
                           GanharItem(1, 1) + "!";
                case 2:
                    sons.Tocar("bauPremio");
                    return "Um tesouro raro: " + GanharItem(3, 1) +
                           "! Recupera todo o HP e MP.";
                case 3:
                {
                    int id = Catalogo.SortearEquipamento(save, casa.regiao, 1);
                    sons.Tocar("bauPremio");
                    return "Equipamento no baú!" + GanharEquipamento(id);
                }
                case 4:
                    giroExtraPendente = true;
                    sons.Tocar("vitoria");
                    return "Sorte grande: GIRO EXTRA da roleta ao fechar o baú!";
                case 5:
                    if (UnityEngine.Random.value < 0.5f)
                    {
                        int perda = Mathf.Min(save.ouro, UnityEngine.Random.Range(40, 121));
                        save.ouro -= perda;
                        sons.Tocar("armadilha");
                        return "Era uma armadilha! Um ladrãozinho levou " + perda +
                               " de ouro carregado.";
                    }
                    int dano = Mathf.RoundToInt(Regras.HpMax(save) * 0.12f);
                    save.hp = Mathf.Max(1, save.hp - dano);
                    sons.Tocar("armadilha");
                    return "Era uma armadilha de agulhas: -" + dano + " de HP!";
                case 6:
                    sons.Tocar("bauVazio");
                    return "O baú estava vazio... alguém passou aqui antes.";
                default:
                {
                    int ouro = UnityEngine.Random.Range(50, 121) + casa.nivel * 10;
                    if (EventoAtivo(4)) ouro = Mathf.RoundToInt(ouro * 1.5f);
                    int item = UnityEngine.Random.Range(0, 3);
                    save.ouro += ouro;
                    sons.Tocar("bauPremio");
                    return "Tesouro completo: +" + ouro + " de ouro e " +
                           GanharItem(item, 1) + "!" +
                           (EventoAtivo(4) ? " (Semana da Fortuna!)" : "") +
                           RegistrarProgressoMissao(6, casa.regiao, ouro);
                }
            }
        }

        void FecharBau()
        {
            bauAberto = false;
            sons.Tocar("voltar");
            if (giroExtraPendente)
            {
                giroExtraPendente = false;
                GirarRoleta();
            }
        }

        // ---------------- Vilarejo por dentro ----------------

        void EntrarVilarejoInterno()
        {
            RemoverViajanteVisual();
            tela = Tela.VilarejoInterno;
            cameraSnap = true;
            mapa.DefinirMapaVisivel(false);
            mapa.DefinirVilarejoInternoVisivel(true);
            mapa.LimparDestaques();
            heroiT.position = MapaQuest.CentroVilarejoInterno + new Vector3(0f, 0.10f, -21f);
            heroiT.rotation = Quaternion.identity;
            RecriarConjuge();
            sons.Tocar("cura");
            string textoVisita = "";
            if (save.ultimoTurnoVisitaVilarejo != save.turnos)
            {
                save.ultimoTurnoVisitaVilarejo = save.turnos;
                textoVisita = RegistrarProgressoMissao(5, 0);
                Salvar();
            }
            Toast("Vilarejo Inicial: ande com WASD/setas ou analógico/D-pad. " +
                  "Aproxime-se e confirme com A/Enter." + textoVisita);
        }

        void SairVilarejoInterno()
        {
            mapa.DefinirVilarejoInternoVisivel(false);
            mapa.DefinirMapaVisivel(true);
            if (conjugeObj != null) { Destroy(conjugeObj); conjugeObj = null; }
            PosicionarHeroiNaCasa(save.casaAtual);
            cameraSnap = true;
            tela = Tela.Mapa;
            estadoMapa = EstadoMapa.AguardandoRoleta;
            casaAnterior = -1;
            Salvar();
            sons.Tocar("passo");
        }

        void RecriarConjuge()
        {
            if (conjugeObj != null) Destroy(conjugeObj);
            conjugeObj = ModelosQuest.CriarHeroi(save.heroi == 0 ? 1 : 0);
            conjugeObj.transform.SetParent(transform, false);
            conjugeObj.transform.localScale = Vector3.one * 1.28f;
            conjugeObj.transform.position =
                MapaQuest.CentroVilarejoInterno + new Vector3(2.6f, 0.10f, 15.5f);
            conjugeObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        }

        void AtualizarVilarejoInterno()
        {
            if (tela != Tela.VilarejoInterno || heroiT == null) return;
            if (mensagemAberta || promptAberto || dialogoAberto || menuPausa ||
                mapaMundiAberto)
                return;

            Vector2 entrada = EntradaQuest.Continua;
            if (entrada.sqrMagnitude > 0.02f)
            {
                Vector3 frente = cam.transform.forward;
                frente.y = 0f;
                frente.Normalize();
                Vector3 direita = cam.transform.right;
                direita.y = 0f;
                direita.Normalize();
                Vector3 direcao = direita * entrada.x + frente * entrada.y;
                if (direcao.sqrMagnitude > 1f) direcao.Normalize();
                tempoAndandoInterno += Time.deltaTime;
                if (tempoAndandoInterno % 0.32f < Time.deltaTime)
                    sons.Tocar("passo", 0.6f);
                Vector3 pos = heroiT.position + direcao * 9.5f * Time.deltaTime;
                Vector3 centro = MapaQuest.CentroVilarejoInterno;
                pos.x = Mathf.Clamp(pos.x, centro.x - 31f, centro.x + 31f);
                pos.z = Mathf.Clamp(pos.z, centro.z - 29f, centro.z + 29f);
                // Colisao simples: empurra para fora dos predios/fonte
                foreach (Vector3 obstaculo in mapa.ObstaculosInterno)
                {
                    Vector3 centroObs = centro + new Vector3(obstaculo.x, 0f, obstaculo.z);
                    Vector3 delta = pos - centroObs;
                    delta.y = 0f;
                    float distancia = delta.magnitude;
                    if (distancia > 0.01f && distancia < obstaculo.y)
                        pos = centroObs + delta.normalized * obstaculo.y;
                }
                pos.y = 0.10f + Mathf.Abs(Mathf.Sin(tempoAndandoInterno * 9f)) * 0.14f;
                heroiT.position = pos;
                Quaternion alvo = Quaternion.LookRotation(direcao);
                heroiT.rotation = Quaternion.Slerp(heroiT.rotation, alvo,
                    1f - Mathf.Exp(-10f * Time.deltaTime));
            }
            else
            {
                Vector3 pos = heroiT.position;
                pos.y = Mathf.Lerp(pos.y, 0.10f, 1f - Mathf.Exp(-8f * Time.deltaTime));
                heroiT.position = pos;
            }

            // Ponto de interacao mais perto
            pontoProximo = null;
            float melhorDistancia = 4.6f;
            foreach (MapaQuest.PontoInteracao ponto in mapa.PontosVilarejo)
            {
                float distancia = Vector3.Distance(heroiT.position, ponto.posicao);
                if (distancia < melhorDistancia)
                {
                    melhorDistancia = distancia;
                    pontoProximo = ponto;
                }
            }

            // Conjuge esperando em frente de casa, olhando para o heroi
            if (conjugeObj != null)
            {
                Vector3 posConjuge = conjugeObj.transform.position;
                posConjuge.y = 0.10f + Mathf.Abs(Mathf.Sin(Time.time * 2.2f)) * 0.06f;
                conjugeObj.transform.position = posConjuge;
                Vector3 paraHeroi = heroiT.position - posConjuge;
                paraHeroi.y = 0f;
                if (paraHeroi.magnitude < 9f && paraHeroi.sqrMagnitude > 0.01f)
                {
                    Quaternion alvo = Quaternion.LookRotation(paraHeroi.normalized);
                    conjugeObj.transform.rotation = Quaternion.Slerp(
                        conjugeObj.transform.rotation, alvo,
                        1f - Mathf.Exp(-5f * Time.deltaTime));
                }
            }
        }

        void InteragirVilarejoInterno()
        {
            if (pontoProximo == null) return;
            sons.Tocar("confirmar");
            switch (pontoProximo.id)
            {
                case "mercado": AbrirServicoVilarejo(1); break;
                case "ferreiro": AbrirServicoVilarejo(2); break;
                case "hospedaria": AbrirServicoVilarejo(3); break;
                case "taverna": AbrirServicoVilarejo(4); break;
                case "banco": AbrirServicoVilarejo(5); break;
                case "casa": AbrirDialogoCasa(); break;
                case "sair": SairVilarejoInterno(); break;
            }
        }

        void AbrirDialogoCasa()
        {
            dialogoFalas.Clear();
            bool paiJogando = save.heroi == 0;
            dialogoNome = paiJogando ? "A Mãe (Estrategista)" : "O Pai (Guardião)";
            int chaves = save.TotalChaves;
            if (save.chefeFinalDerrotado)
            {
                dialogoFalas.Add("Você voltou... e trouxe nossa filha de volta. " +
                                 "Eu sabia que conseguiria.");
                dialogoFalas.Add("Ela não larga o ursinho nem dormindo. " +
                                 "Obrigada por nunca desistir dela.");
                dialogoFalas.Add("Agora a casa está completa de novo. " +
                                 "Descansa, herói da família.");
            }
            else if (chaves == 0)
            {
                dialogoFalas.Add(paiJogando
                    ? "Você voltou para casa... A caminha dela continua arrumada, " +
                      "esperando. Eu não consigo olhar para ela sem chorar."
                    : "Você voltou... Eu deixei o escudo dela... digo, o ursinho dela " +
                      "na sua cadeira. Para você lembrar pelo que está lutando.");
                dialogoFalas.Add("Os chefes das cinco regiões guardam as chaves. " +
                                 "Comece por onde quiser, mas volte vivo, por favor.");
                dialogoFalas.Add("Guarde o ouro no banco, durma na hospedaria e " +
                                 "não tenha vergonha de fugir de batalha difícil.");
            }
            else if (chaves < 5)
            {
                dialogoFalas.Add(chaves + (chaves == 1 ? " chave" : " chaves") +
                                 " já! Eu conto para os vizinhos toda noite. " +
                                 "Ela vai adorar ouvir essa história.");
                dialogoFalas.Add("Faltam " + (5 - chaves) + ". Cada chefe vencido " +
                                 "deixa o Soberano das Sombras mais nervoso... e eu " +
                                 "mais esperançosa.");
                dialogoFalas.Add("Coma alguma coisa, descanse, e depois continue. " +
                                 "Nossa filha está esperando por nós.");
            }
            else
            {
                dialogoFalas.Add("As cinco chaves! Você conseguiu todas!");
                dialogoFalas.Add("O Portão das 5 Chaves fica ao norte do vilarejo. " +
                                 "Atrás dele está o Reino das Sombras... e nossa filha.");
                dialogoFalas.Add("Vá com HP cheio, elixir na bolsa e o coração " +
                                 "firme. Traga ela para casa.");
            }
            if (save.conversasCasa > 0 && !save.chefeFinalDerrotado)
                dialogoFalas.Add("Eu fico aqui protegendo o vilarejo. " +
                                 "Você é a nossa esperança lá fora.");
            if (save.ultimoTurnoConversaCasa != save.turnos)
            {
                save.ultimoTurnoConversaCasa = save.turnos;
                // Conquista "Coracao de Casa" conta na mesma trava
                // anti-farm da missao (1x por turno): reabrir o
                // dialogo sem andar nao soma conversa nem paga
                // os niveis da familia sem jogar.
                save.conversasCasa++;
                string progresso = RegistrarProgressoMissao(4, 0);
                if (!string.IsNullOrEmpty(progresso))
                    dialogoFalas.Add(progresso.Trim());
            }
            Salvar();
            dialogoIndice = 0;
            dialogoAberto = true;
            aberturaOverlay = Time.time;
        }

        void AvancarDialogo()
        {
            sons.Tocar("clique");
            if (dialogoFalas.Count == 0)
            {
                Debug.LogWarning("[Quest] dialogo sem falas fechado.");
                dialogoAberto = false;
                if (aoTerminarDialogo != null || historiaAtiva)
                    EncerrarDialogoHistoria();
                return;
            }
            dialogoIndice++;
            if (dialogoIndice >= dialogoFalas.Count)
            {
                if (aoTerminarDialogo != null || historiaAtiva)
                    EncerrarDialogoHistoria();
                else
                    dialogoAberto = false;
            }
        }

        // Filha ao lado do heroi no resgate (tela de vitoria)
        void MostrarFilhaAoLado()
        {
            if (filhaObj != null) Destroy(filhaObj);
            filhaObj = ModelosQuest.CriarFilha();
            filhaObj.transform.SetParent(transform, false);
            filhaObj.transform.localScale = Vector3.one * 1.15f;
            Vector3 lado = heroiT.right;
            lado.y = 0f;
            if (lado.sqrMagnitude < 0.01f) lado = Vector3.right;
            Vector3 pos = heroiT.position + lado.normalized * 2.4f;
            pos.y = 0.10f;
            filhaObj.transform.position = pos;
            filhaObj.transform.rotation = heroiT.rotation;
            cameraSnap = true;
        }

        // ---------------- Progresso ----------------

        string GanharXp(int xp)
        {
            save.xp += xp;
            string texto = "";
            while (save.xp >= Regras.XpParaProximoNivel(save))
            {
                save.xp -= Regras.XpParaProximoNivel(save);
                save.nivel++;
                int curaHp = Mathf.RoundToInt(Regras.HpMax(save) * 0.35f);
                int curaMp = Mathf.RoundToInt(Regras.MpMax(save) * 0.35f);
                save.hp = Mathf.Min(Regras.HpMax(save), save.hp + curaHp);
                save.mp = Mathf.Min(Regras.MpMax(save), save.mp + curaMp);
                texto += "\nSUBIU PARA O NÍVEL " + save.nivel + "! HP/MP máximos aumentaram.";
                sons.Tocar("subiuNivel");
            }
            return texto;
        }

        // ---------------- Evento da semana (Lote 4) ----------------

        int SemanaAtual()
        {
            return 1 + Mathf.Max(0, save.turnos) / 7;
        }

        // O evento vale ate ser trocado na virada (a casa do ultimo
        // dia ainda resolve sob o evento da semana que terminou).
        bool EventoAtivo(int id)
        {
            return save != null && save.eventoSemana == id;
        }

        private EventoSemanaDef EventoAtualDef()
        {
            if (save == null || save.eventoSemana < 0 ||
                save.eventoSemana >= Catalogo.EventosSemana.Length)
                return null;
            return Catalogo.EventosSemana[save.eventoSemana];
        }

        string TextoEventoSemana()
        {
            EventoSemanaDef evento = EventoAtualDef();
            if (evento == null) return "Sem evento esta semana";
            return "[" + evento.icone + "] " + evento.nome;
        }

        // Sorteia o evento da semana atual se ainda nao houver um
        // para ela (novo jogo, save antigo ou virada de semana).
        // Nunca repete o da semana anterior.
        void GarantirEventoSemana()
        {
            if (save == null) return;
            if (save.eventoSemana >= 0 && save.semanaEvento == SemanaAtual())
                return;
            int anterior = save.eventoSemana;
            int sorteado = anterior;
            while (sorteado == anterior)
                sorteado = UnityEngine.Random.Range(
                    0, Catalogo.EventosSemana.Length);
            save.eventoSemana = sorteado;
            save.semanaEvento = SemanaAtual();
            save.anuncioEventoPendente = true;
        }

        // Painel de anuncio assim que a tela estiver livre (depois da
        // mensagem de abertura, da batalha, do bau etc.).
        void VerificarAnuncioEvento()
        {
            if (save == null || !save.anuncioEventoPendente) return;
            if (tela != Tela.Mapa ||
                estadoMapa != EstadoMapa.AguardandoRoleta) return;
            if (mensagemAberta || promptAberto || menuPausa || bauAberto ||
                dialogoAberto || mapaMundiAberto) return;
            EventoSemanaDef evento = EventoAtualDef();
            if (evento == null) { save.anuncioEventoPendente = false; return; }
            save.anuncioEventoPendente = false;
            Salvar();
            sons.Tocar("eventoSemana");
            MostrarMensagem("Semana " + SemanaAtual() + " · " + evento.nome,
                evento.descricao +
                "\n\nVale a semana toda (7 dias de viagem). O evento fica " +
                "indicado no cartão de evento do HUD e no STATUS.");
        }

        // Chuva Abencoada: pousar em casa neutra/evento cura 15% HP.
        string AplicarChuvaAbencoada()
        {
            if (!EventoAtivo(1)) return "";
            int cura = Mathf.RoundToInt(Regras.HpMax(save) * 0.15f);
            int antes = save.hp;
            save.hp = Mathf.Min(Regras.HpMax(save), save.hp + cura);
            if (save.hp <= antes) return "";
            sons.Tocar("cura");
            Salvar();
            return "\nChuva Abençoada: +" + (save.hp - antes) + " de HP.";
        }

        // ---------------- Missoes da taverna (Lote 4) ----------------
        // Quadro com 3 ofertas, ate 2 ativas. Completar o objetivo
        // deixa a missao PRONTA; a recompensa so sai ao ENTREGAR na
        // taverna. Ao entregar, o quadro ganha oferta nova.

        void GarantirQuadroMissoes()
        {
            if (save == null) return;
            save.Normalizar(); // missoesFeitas/ativas sempre validas
            int guarda = 0;
            while (save.missoesOfertadas.Count < 3 && guarda++ < 60)
            {
                var candidatos = new List<int>();
                for (int i = 0; i < Catalogo.Missoes.Length; i++)
                {
                    if (save.missoesAtivas.Contains(i)) continue;
                    if (save.missoesOfertadas.Contains(i)) continue;
                    if (save.missoesFeitas[i] &&
                        !Catalogo.Missoes[i].repetivel) continue;
                    candidatos.Add(i);
                }
                if (candidatos.Count == 0) break;
                save.missoesOfertadas.Add(
                    candidatos[UnityEngine.Random.Range(0, candidatos.Count)]);
            }
        }

        // Progresso seguro: listas paralelas desencontradas (save
        // antigo) retornam 0 em vez de estourar indice no HUD.
        int ProgressoMissao(int indiceAtiva)
        {
            if (save.missoesProgresso == null || indiceAtiva < 0 ||
                indiceAtiva >= save.missoesProgresso.Count)
                return 0;
            return save.missoesProgresso[indiceAtiva];
        }

        bool MissaoPronta(int indiceAtiva)
        {
            if (save.missoesAtivas == null || indiceAtiva < 0 ||
                indiceAtiva >= save.missoesAtivas.Count)
                return false;
            int id = save.missoesAtivas[indiceAtiva];
            if (id < 0 || id >= Catalogo.Missoes.Length) return false;
            return ProgressoMissao(indiceAtiva) >=
                   Catalogo.Missoes[id].quantidade;
        }

        string TextoMissaoAtiva(int indiceAtiva)
        {
            if (save.missoesAtivas == null || indiceAtiva < 0 ||
                indiceAtiva >= save.missoesAtivas.Count)
                return "Missões: nenhuma (taverna)";
            int id = save.missoesAtivas[indiceAtiva];
            if (id < 0 || id >= Catalogo.Missoes.Length)
                return "Missão inválida (save antigo) - desista na taverna.";
            MissaoDef missao = Catalogo.Missoes[id];
            return missao.nome + " (" + ProgressoMissao(indiceAtiva) +
                   "/" + missao.quantidade + ")" +
                   (MissaoPronta(indiceAtiva)
                       ? " - PRONTA: entregue na taverna!" : "");
        }

        // Versao curta para o HUD (uma linha por missao).
        string TextoMissoesResumo()
        {
            if (save.missoesAtivas.Count == 0)
                return "Missões: nenhuma (taverna)";
            string texto = "";
            for (int i = 0; i < save.missoesAtivas.Count; i++)
            {
                int id = save.missoesAtivas[i];
                if (id < 0 || id >= Catalogo.Missoes.Length) continue;
                if (i > 0 && texto.Length > 0) texto += "\n";
                texto += "Missão: " + Catalogo.Missoes[id].nome + " (" +
                         ProgressoMissao(i) + "/" +
                         Catalogo.Missoes[id].quantidade + ")" +
                         (MissaoPronta(i) ? " ★ PRONTA" : "");
            }
            return texto;
        }

        string TextoMissoesDetalhe()
        {
            if (save.missoesAtivas.Count == 0)
                return "Missões: nenhuma (pegue no quadro da taverna)";
            string texto = "Missão: " + TextoMissaoAtiva(0);
            if (save.missoesAtivas.Count > 1)
                texto += "\nMissão: " + TextoMissaoAtiva(1);
            return texto;
        }

        string TextoRecompensaMissao(MissaoDef missao)
        {
            string texto = missao.recompensaOuro + " de ouro";
            if (missao.recompensaItem >= 0 &&
                missao.recompensaItem < Catalogo.Itens.Length)
                texto += " + " + Catalogo.Itens[missao.recompensaItem].nome;
            if (missao.recompensaEquipBonus >= 0)
                texto += " + equipamento";
            return texto;
        }

        bool AceitarMissao(int id)
        {
            save.Normalizar();
            if (id < 0 || id >= Catalogo.Missoes.Length)
            {
                Debug.LogWarning("[Quest] missao invalida nao aceita: " + id);
                return false;
            }
            if (save.missoesAtivas.Count >= 2) return false;
            if (save.missoesAtivas.Contains(id)) return false;
            save.missoesOfertadas.Remove(id);
            save.missoesAtivas.Add(id);
            save.missoesProgresso.Add(0);
            GarantirQuadroMissoes();
            focoIndice = 0;
            Salvar();
            return true;
        }

        void AbandonarMissao(int indiceAtiva)
        {
            if (indiceAtiva < 0 || indiceAtiva >= save.missoesAtivas.Count)
                return;
            int id = save.missoesAtivas[indiceAtiva];
            save.missoesAtivas.RemoveAt(indiceAtiva);
            if (indiceAtiva < save.missoesProgresso.Count)
                save.missoesProgresso.RemoveAt(indiceAtiva);
            else
                Debug.LogWarning("[Quest] progresso de missao desencontrado " +
                                 "ao desistir (indice " + indiceAtiva + ").");
            // Volta ao quadro (progresso recomeca do zero ao aceitar).
            if (!save.missoesOfertadas.Contains(id))
                save.missoesOfertadas.Insert(0, id);
            while (save.missoesOfertadas.Count > 3)
                save.missoesOfertadas.RemoveAt(save.missoesOfertadas.Count - 1);
            focoIndice = 0;
            Salvar();
        }

        // Item ganho (missao/bau/evento) respeitando o teto de
        // 999 que o Normalizar impoe: o que nao couber vira ouro
        // pelo preco do item, em vez de sumir em silencio depois
        // de o texto prometer o item. Retorna o texto do ganho.
        string GanharItem(int indice, int quantidade)
        {
            save.Normalizar();
            int espaco = Mathf.Max(0, 999 - save.itens[indice]);
            int entra = Mathf.Min(quantidade, espaco);
            save.itens[indice] += entra;
            int sobra = quantidade - entra;
            if (sobra <= 0)
                return (quantidade > 1 ? quantidade + "x " : "") +
                       Catalogo.Itens[indice].nome;
            int ouro = sobra * Mathf.Max(1, Catalogo.Itens[indice].preco);
            save.ouro += ouro;
            if (entra == 0)
                return ouro + " de ouro (mochila cheia de " +
                       Catalogo.Itens[indice].nome + ")";
            return entra + "x " + Catalogo.Itens[indice].nome +
                   " e " + ouro + " de ouro (o resto nao coube)";
        }

        // Entrega na taverna: paga ouro/item/equipamento, marca como
        // feita e renova o quadro. Retorna o texto da recompensa.
        string EntregarMissao(int indiceAtiva)
        {
            if (!MissaoPronta(indiceAtiva)) return "";
            int id = save.missoesAtivas[indiceAtiva];
            if (id < 0 || id >= Catalogo.Missoes.Length) return "";
            MissaoDef missao = Catalogo.Missoes[id];
            save.missoesAtivas.RemoveAt(indiceAtiva);
            if (indiceAtiva < save.missoesProgresso.Count)
                save.missoesProgresso.RemoveAt(indiceAtiva);
            else
                Debug.LogWarning("[Quest] progresso de missao desencontrado " +
                                 "ao entregar (indice " + indiceAtiva + ").");
            save.Normalizar();
            save.missoesFeitas[id] = true;
            save.missoesConcluidasTotal++;
            save.ouro += missao.recompensaOuro;
            string texto = "MISSÃO ENTREGUE: \"" + missao.nome + "\"! +" +
                           missao.recompensaOuro + " de ouro";
            if (missao.recompensaItem >= 0 &&
                missao.recompensaItem < Catalogo.Itens.Length)
            {
                texto += " e " + GanharItem(missao.recompensaItem, 1);
            }
            if (missao.recompensaEquipBonus >= 0)
            {
                int regiao = missao.regiaoAlvo > 0 ? missao.regiaoAlvo : 1;
                int peca = Catalogo.SortearEquipamento(
                    save, regiao, missao.recompensaEquipBonus);
                if (peca < 0)
                {
                    save.ouro += 150;
                    texto += "\nSem peça nova para dar: +150 de ouro no lugar.";
                }
                else texto += GanharEquipamento(peca);
            }
            texto += "\nO quadro da taverna ganhou uma missão nova.";
            GarantirQuadroMissoes();
            sons.Tocar("entrega");
            focoIndice = 0;
            Salvar();
            return texto;
        }

        // Avanca todas as missoes ativas que combinam com o feito.
        // tipo: ver MissaoDef. quantidade > 1 para ouro coletado.
        // Retorna linhas de progresso/pronta (ou vazio).
        string RegistrarProgressoMissao(int tipoEvento, int regiaoEvento,
                                        int quantidade = 1)
        {
            if (save == null || save.missoesAtivas.Count == 0) return "";
            string texto = "";
            bool algumaPronta = false;
            bool mudou = false;
            save.Normalizar(); // sincroniza ativas/progresso do save
            for (int i = 0; i < save.missoesAtivas.Count; i++)
            {
                int idMissao = save.missoesAtivas[i];
                if (idMissao < 0 || idMissao >= Catalogo.Missoes.Length) continue;
                MissaoDef missao = Catalogo.Missoes[idMissao];
                if (missao.tipo != tipoEvento) continue;
                if (missao.regiaoAlvo != 0 &&
                    missao.regiaoAlvo != regiaoEvento) continue;
                if (ProgressoMissao(i) >= missao.quantidade) continue;
                save.missoesProgresso[i] = Mathf.Min(missao.quantidade,
                    ProgressoMissao(i) + Mathf.Max(1, quantidade));
                mudou = true;
                if (ProgressoMissao(i) >= missao.quantidade)
                {
                    algumaPronta = true;
                    texto += "\nMISSÃO PRONTA: \"" + missao.nome +
                             "\"! Entregue na taverna do vilarejo para " +
                             "pegar a recompensa (" +
                             TextoRecompensaMissao(missao) + ").";
                }
                else
                {
                    texto += "\nMissão \"" + missao.nome + "\": " +
                             ProgressoMissao(i) + "/" +
                             missao.quantidade + ".";
                }
            }
            if (mudou) Salvar();
            if (algumaPronta) sons.Tocar("missaoPronta");
            return texto;
        }

        // ---------------- Viajantes (Lote 4) ----------------

        // Quem esta na casa neutra: muda por casa e por semana.
        int IndiceViajanteDaCasa(CasaDados casa)
        {
            int semana = SemanaAtual();
            int valor = casa.id * 7 + semana * 3 + casa.regiao;
            return ((valor % Catalogo.Viajantes.Length) +
                    Catalogo.Viajantes.Length) % Catalogo.Viajantes.Length;
        }

        void RemoverViajanteVisual()
        {
            if (viajanteObj != null) Destroy(viajanteObj);
            viajanteObj = null;
        }

        // Bonequinho provisorio distinto por viajante (cor da roupa +
        // acessorio), ao lado do heroi, olhando para ele.
        void MostrarViajanteVisual(CasaDados casa)
        {
            RemoverViajanteVisual();
            if (viajanteAtual < 0) return;
            ViajanteDef viajante = Catalogo.Viajantes[viajanteAtual];
            viajanteObj = new GameObject("Viajante_" + viajante.nomeCurto);
            viajanteObj.transform.SetParent(transform, false);
            Vector3 direita = heroiT.right;
            direita.y = 0f;
            if (direita.sqrMagnitude < 0.01f) direita = Vector3.right;
            Vector3 frente = heroiT.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
            Vector3 pos = heroiT.position + direita.normalized * 3.1f +
                          frente.normalized * 0.9f;
            pos.y = 0.10f;
            viajanteObj.transform.position = pos;
            Vector3 paraHeroi = heroiT.position - pos;
            paraHeroi.y = 0f;
            if (paraHeroi.sqrMagnitude > 0.01f)
                viajanteObj.transform.rotation =
                    Quaternion.LookRotation(paraHeroi.normalized);
            Transform t = viajanteObj.transform;
            // Corpo, cabeca e chapeu na cor do oficio
            ModelosQuest.Primitivo(PrimitiveType.Capsule, t, "Corpo",
                new Vector3(0f, 1.05f, 0f), new Vector3(0.95f, 1.05f, 0.95f),
                viajante.corRoupa);
            ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "Cabeca",
                new Vector3(0f, 2.15f, 0f), Vector3.one * 0.78f,
                new Color(1f, 0.85f, 0.70f));
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "AbaChapeu",
                new Vector3(0f, 2.52f, 0f), new Vector3(1.05f, 0.10f, 1.05f),
                viajante.corAcessorio);
            ModelosQuest.Cone(t, "Chapeu", new Vector3(0f, 2.55f, 0f),
                0.42f, 0.62f, viajante.corAcessorio, 12);
            // Tapetinho da lojinha no chao
            ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "Tapete",
                new Vector3(0f, 0.06f, 0.55f), new Vector3(2.3f, 0.08f, 2.3f),
                viajante.corRoupa, 0.15f);
            switch (viajante.acessorio)
            {
                case 0: // mercador: mochila/caixa nas costas
                    ModelosQuest.Primitivo(PrimitiveType.Cube, t, "Mochila",
                        new Vector3(0f, 1.45f, -0.62f),
                        new Vector3(0.95f, 1.25f, 0.55f),
                        viajante.corAcessorio);
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "SacoOuro",
                        new Vector3(0.72f, 0.42f, 0.75f), Vector3.one * 0.55f,
                        new Color(0.98f, 0.80f, 0.28f), 0.35f);
                    break;
                case 1: // ferreira: martelo e bigorna pequena
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "Cabo",
                        new Vector3(0.72f, 1.25f, 0.30f),
                        new Vector3(0.13f, 0.85f, 0.13f),
                        new Color(0.45f, 0.30f, 0.16f), 0f,
                        new Vector3(0f, 0f, -38f));
                    ModelosQuest.Primitivo(PrimitiveType.Cube, t, "Martelo",
                        new Vector3(1.02f, 1.68f, 0.30f),
                        new Vector3(0.62f, 0.34f, 0.34f),
                        viajante.corAcessorio);
                    ModelosQuest.Primitivo(PrimitiveType.Cube, t, "Bigorna",
                        new Vector3(-0.85f, 0.38f, 0.80f),
                        new Vector3(0.95f, 0.55f, 0.55f),
                        new Color(0.35f, 0.38f, 0.45f));
                    break;
                case 2: // curandeira: cruz no peito e maleta
                    ModelosQuest.Primitivo(PrimitiveType.Cube, t, "CruzV",
                        new Vector3(0f, 1.45f, 0.50f),
                        new Vector3(0.22f, 0.72f, 0.10f),
                        viajante.corAcessorio, 0.25f);
                    ModelosQuest.Primitivo(PrimitiveType.Cube, t, "CruzH",
                        new Vector3(0f, 1.52f, 0.50f),
                        new Vector3(0.56f, 0.22f, 0.10f),
                        viajante.corAcessorio, 0.25f);
                    ModelosQuest.Primitivo(PrimitiveType.Cube, t, "Maleta",
                        new Vector3(0.85f, 0.35f, 0.70f),
                        new Vector3(0.85f, 0.50f, 0.45f),
                        new Color(0.95f, 0.93f, 0.88f));
                    break;
                default: // bardo: alaude
                    ModelosQuest.Primitivo(PrimitiveType.Sphere, t, "Alaude",
                        new Vector3(0.35f, 1.05f, 0.62f),
                        new Vector3(0.85f, 1.05f, 0.38f),
                        viajante.corAcessorio);
                    ModelosQuest.Primitivo(PrimitiveType.Cylinder, t, "BracoAlaude",
                        new Vector3(0.85f, 1.62f, 0.62f),
                        new Vector3(0.11f, 0.85f, 0.11f),
                        new Color(0.40f, 0.27f, 0.15f), 0f,
                        new Vector3(0f, 0f, -42f));
                    break;
            }
        }

        // ---------------- Musica por bioma (Lote 4) ----------------

        void AtualizarTemaMusica()
        {
            if (sons == null || save == null) return;
            string tema;
            switch (tela)
            {
                case Tela.Titulo:
                case Tela.EscolhaHeroi:
                    tema = "titulo";
                    break;
                case Tela.Batalha:
                    tema = tipoBatalha == 3 ? "sombras" : "batalha";
                    break;
                case Tela.VilarejoInterno:
                    tema = "vila";
                    break;
                case Tela.Vilarejo:
                    // Loja do viajante mantem o clima do bioma.
                    tema = origemVilarejo == 3 || origemVilarejo == 5
                        ? TemaDaRegiao(regiaoViajante) : "vila";
                    break;
                default: // Mapa, Vitoria, ComoJogar
                    tema = tela == Tela.ComoJogar &&
                           voltarDeComoJogar == Tela.Titulo
                        ? "titulo"
                        : TemaDaRegiao(mapa.Casa(save.casaAtual).regiao);
                    break;
            }
            sons.DefinirTemaMusica(tema);
        }

        static string TemaDaRegiao(int regiao)
        {
            switch (regiao)
            {
                case 1: return "vulcao";
                case 2: return "deserto";
                case 3: return "ilhas";
                case 4: return "floresta";
                case 5: return "gelo";
                case 6: return "sombras";
                default: return "vila";
            }
        }

        // Usar item fora de batalha. Retorna mensagem para mostrar.
        string UsarItem(int indice)
        {
            if (indice < 0 || indice >= Catalogo.Itens.Length)
            {
                Debug.LogWarning("[Quest] uso de item invalido pulado: " + indice);
                return "Item inválido.";
            }
            save.Normalizar();
            if (save.itens[indice] <= 0) return "Você não tem esse item.";
            switch (indice)
            {
                case 0:
                    if (save.hp >= Regras.HpMax(save)) return "Seu HP já está cheio.";
                    save.itens[indice]--;
                    save.hp = Mathf.Min(Regras.HpMax(save),
                        save.hp + Mathf.RoundToInt(Regras.HpMax(save) * 0.5f));
                    sons.Tocar("cura");
                    Salvar();
                    return "Poção de Vida usada. HP: " + save.hp + "/" + Regras.HpMax(save) + ".";
                case 1:
                    if (save.mp >= Regras.MpMax(save)) return "Seu MP já está cheio.";
                    save.itens[indice]--;
                    save.mp = Mathf.Min(Regras.MpMax(save),
                        save.mp + Mathf.RoundToInt(Regras.MpMax(save) * 0.5f));
                    sons.Tocar("cura");
                    Salvar();
                    return "Poção de Mana usada. MP: " + save.mp + "/" + Regras.MpMax(save) + ".";
                case 2:
                    if (!save.envenenado) return "Você não está envenenado.";
                    save.itens[indice]--;
                    save.envenenado = false;
                    sons.Tocar("cura");
                    Salvar();
                    return "Antídoto usado. O veneno passou.";
                case 3:
                    if (save.hp >= Regras.HpMax(save) && save.mp >= Regras.MpMax(save))
                        return "HP e MP já estão cheios.";
                    save.itens[indice]--;
                    save.hp = Regras.HpMax(save);
                    save.mp = Regras.MpMax(save);
                    save.envenenado = false;
                    sons.Tocar("cura");
                    Salvar();
                    return "Elixir usado. HP e MP restaurados por completo!";
                case 4:
                    save.itens[indice]--;
                    RemoverViajanteVisual();
                    save.casaAtual = 0;
                    casaAnterior = -1;
                    mapa.DefinirVilarejoInternoVisivel(false);
                    mapa.DefinirMapaVisivel(true);
                    if (conjugeObj != null) { Destroy(conjugeObj); conjugeObj = null; }
                    PosicionarHeroiNaCasa(0);
                    cameraSnap = true;
                    sons.Tocar("magia");
                    Salvar();
                    tela = Tela.Mapa;
                    estadoMapa = EstadoMapa.AguardandoRoleta;
                    Toast("O pergaminho brilha e você volta ao Vilarejo Inicial.");
                    return "";
                default:
                    return "";
            }
        }
    }
}
