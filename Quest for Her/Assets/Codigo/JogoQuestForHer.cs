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
        float aberturaOverlay;

        // Foco de menu navegavel por controle/teclado (Interface.cs)
        int focoIndice;
        int totalBotoesFrame;
        readonly List<bool> botoesHabilitadosFrame = new List<bool>();
        List<bool> botoesHabilitadosUltimo = new List<bool>();
        bool confirmarPendente;
        string contextoFoco = "";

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
        int origemVilarejo; // 0 mapa, 1 interno, 2 bolsa, 3 ambulante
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

        void Awake()
        {
            sons = gameObject.AddComponent<SonsQuest>();
            mapa = gameObject.AddComponent<MapaQuest>();
            mapa.Construir();
            CriarCamera();
            var roletaGo = new GameObject("Roleta3D");
            roleta = roletaGo.AddComponent<RoletaQuest>();
            roleta.Construir(cam);
            roleta.Mostrar(false);

            SaveJogo carregado = CarregarSave();
            save = carregado != null ? carregado : NovoSave(0);
            RecriarHeroiVisual();
            PosicionarHeroiNaCasa(save.casaAtual);
            mapa.DefinirPortaoAberto(save.portaoAberto);
            tela = Tela.Titulo;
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
            cam.farClipPlane = 900f;
            cam.fieldOfView = 46f;
            // Nunca nascer na origem (dentro do heroi/terreno do spawn):
            // comeca ja na vista do titulo e o primeiro AtualizarCamera
            // encaixa direto (cameraSnap), sem atravessar objetos.
            cam.transform.position = new Vector3(0f, 58f, -92f);
            cam.transform.LookAt(new Vector3(0f, 0f, -4f));
            if (FindFirstObjectByType<AudioListener>() == null)
                cam.gameObject.AddComponent<AudioListener>();
        }

        void Update()
        {
            EntradaQuest.Atualizar();
            if (toastTimer > 0f) toastTimer -= Time.deltaTime;
            if (Mathf.Abs(EntradaQuest.ZoomDelta) > 0.01f)
                zoom = Mathf.Clamp(zoom - EntradaQuest.ZoomDelta * 0.0009f, 0.60f, 1.70f);

            AtualizarEntrada();
            AtualizarVilarejoInterno();
            AtualizarCamera();
            if (roleta != null)
                roleta.Mostrar(tela == Tela.Mapa && !mapaMundiAberto && !menuPausa &&
                               !mensagemAberta && !promptAberto && !bauAberto);
            if (pedestalHeroi != null)
                pedestalHeroi.SetActive(tela == Tela.Mapa || tela == Tela.Batalha);
        }

        void AtualizarCamera()
        {
            if (cam == null) return;
            Vector3 alvo;
            Vector3 posicaoDesejada;
            if (tela == Tela.Titulo || tela == Tela.EscolhaHeroi || tela == Tela.ComoJogar)
            {
                float ang = Time.time * 0.045f;
                alvo = new Vector3(0f, 0f, -4f);
                posicaoDesejada = alvo + new Vector3(Mathf.Sin(ang) * 74f, 50f, -Mathf.Cos(ang) * 74f);
            }
            else if (tela == Tela.Batalha && inimigoObj != null && heroiT != null)
            {
                Vector3 meio = (heroiT.position + inimigoObj.transform.position) * 0.5f;
                alvo = meio + Vector3.up * 1.2f;
                float yaw = heroiT.eulerAngles.y;
                posicaoDesejada = meio + Quaternion.Euler(0f, yaw, 0f) * new Vector3(9f, 9.5f, -13f) * zoom;
            }
            else if (heroiT != null)
            {
                // Tabuleiro 3D: heroi, casas vizinhas e marcos no quadro,
                // sem voltar a ficar pequeno (pedido dele).
                alvo = heroiT.position + new Vector3(0f, 0.8f, 2.8f);
                Vector3 afastamento = tela == Tela.VilarejoInterno
                    ? new Vector3(0f, 29f, -20f)
                    : new Vector3(0f, 34f, -23f);
                posicaoDesejada = heroiT.position + afastamento * zoom;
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
            string contexto = tela + "|" + subTelaVilarejo + "|" + menuPausa + "|" +
                              mensagemAberta + "|" + promptAberto + "|" + bauAberto + "|" +
                              dialogoAberto + "|" + mapaMundiAberto + "|" +
                              mostrandoItensBatalha + "|" + confirmarNovoJogo + "|" +
                              abaBolsa + "|" + slotBolsa + "|" +
                              estadoMapa;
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
                    sons.Tocar("clique");
                }
                return;
            }
            if (EntradaQuest.Start &&
                (tela == Tela.Mapa || tela == Tela.VilarejoInterno) &&
                !mensagemAberta && !promptAberto && !bauAberto && !dialogoAberto &&
                !menuPausa)
            {
                mapaMundiAberto = true;
                sons.Tocar("clique");
                return;
            }

            if (EntradaQuest.Bolsa && !mensagemAberta && !promptAberto &&
                !bauAberto && !dialogoAberto && !menuPausa &&
                ((tela == Tela.Mapa &&
                  estadoMapa == EstadoMapa.AguardandoRoleta) ||
                 tela == Tela.VilarejoInterno))
            {
                AbrirBolsa(tela == Tela.VilarejoInterno ? 4 : 2, 1);
                sons.Tocar("clique");
                return;
            }

            bool overlayRecente = Time.time - aberturaOverlay < 0.30f;

            if (mensagemAberta || promptAberto)
            {
                NavegarFoco();
                if (!overlayRecente && EntradaQuest.Confirmar)
                    confirmarPendente = true;
                if (!overlayRecente && EntradaQuest.Voltar)
                {
                    if (mensagemAberta) FecharMensagem();
                    else ResponderPrompt(false);
                }
                return;
            }
            if (dialogoAberto)
            {
                if (!overlayRecente && EntradaQuest.Confirmar)
                    AvancarDialogo();
                return;
            }
            if (bauAberto)
            {
                NavegarFoco();
                if (EntradaQuest.Confirmar)
                {
                    if (bauGirando) bauPular = true;
                    else confirmarPendente = true;
                }
                if (EntradaQuest.Voltar && !bauGirando)
                    FecharBau();
                return;
            }
            if (menuPausa)
            {
                NavegarFoco();
                if (EntradaQuest.Confirmar) confirmarPendente = true;
                if (EntradaQuest.Voltar)
                {
                    menuPausa = false;
                    sons.Tocar("clique");
                }
                return;
            }

            switch (tela)
            {
                case Tela.Titulo:
                case Tela.Vitoria:
                    NavegarFoco();
                    if (EntradaQuest.Confirmar) confirmarPendente = true;
                    break;
                case Tela.EscolhaHeroi:
                    NavegarFoco();
                    if (EntradaQuest.Confirmar) confirmarPendente = true;
                    if (EntradaQuest.Voltar) tela = Tela.Titulo;
                    break;
                case Tela.ComoJogar:
                    NavegarFoco();
                    if (EntradaQuest.Confirmar) confirmarPendente = true;
                    if (EntradaQuest.Voltar) tela = voltarDeComoJogar;
                    break;
                case Tela.Vilarejo:
                    NavegarFoco();
                    if (EntradaQuest.Confirmar) confirmarPendente = true;
                    if (EntradaQuest.Voltar) FecharVilarejo();
                    break;
                case Tela.Batalha:
                    NavegarFoco();
                    if (EntradaQuest.Confirmar) confirmarPendente = true;
                    if (EntradaQuest.Voltar && mostrandoItensBatalha)
                        mostrandoItensBatalha = false;
                    break;
                case Tela.Mapa:
                    if (estadoMapa == EstadoMapa.AguardandoRoleta)
                    {
                        NavegarFoco();
                        if (EntradaQuest.Confirmar) confirmarPendente = true;
                        if (EntradaQuest.Voltar)
                        {
                            menuPausa = true;
                            sons.Tocar("clique");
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
                        sons.Tocar("clique");
                    }
                    break;
            }
        }

        void NavegarFoco()
        {
            Vector2 dir = EntradaQuest.Direcao;
            if (dir == Vector2.zero) return;
            int total = botoesHabilitadosUltimo.Count;
            if (total == 0) return;
            int passo = (dir.x > 0f || dir.y < 0f) ? 1 : -1;
            for (int i = 0; i < total; i++)
            {
                focoIndice = (focoIndice + passo + total) % total;
                if (botoesHabilitadosUltimo[focoIndice]) break;
            }
            sons.Tocar("clique");
        }

        void FecharMensagem()
        {
            mensagemAberta = false;
            Action acao = aoFecharMensagem;
            aoFecharMensagem = null;
            sons.Tocar("clique");
            if (acao != null) acao();
        }

        void ResponderPrompt(bool sim)
        {
            promptAberto = false;
            Action acao = sim ? aoPromptSim : aoPromptNao;
            aoPromptSim = null;
            aoPromptNao = null;
            sons.Tocar("clique");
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
                    int[] niveisAntigos = { s.armaNivel, s.escudoNivel,
                                            s.armaduraNivel, s.cajadoNivel };
                    int[] slotsAntigos = { 0, 1, 2, 3 };
                    for (int i = 0; i < 4; i++)
                    {
                        int tier = Mathf.Clamp(niveisAntigos[i], 0, 9);
                        int id = slotsAntigos[i] * 10 + tier;
                        if (!s.equipamentos.Contains(id)) s.equipamentos.Add(id);
                        if (slotsAntigos[i] == 0) s.equipArma = id;
                        else if (slotsAntigos[i] == 1) s.equipEscudo = id;
                        else if (slotsAntigos[i] == 2) s.equipRoupa = id;
                        else s.equipCajado = id;
                    }
                    s.versao = 4;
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

        void ComecarNovoJogo(int heroi)
        {
            save = NovoSave(heroi);
            casaAnterior = -1;
            passosRestantes = 0;
            estadoMapa = EstadoMapa.AguardandoRoleta;
            menuPausa = false;
            confirmarNovoJogo = false;
            mapa.DefinirPortaoAberto(false);
            mapa.DefinirMapaVisivel(true);
            mapa.DefinirVilarejoInternoVisivel(false);
            mapa.LimparDestaques();
            if (filhaObj != null) { Destroy(filhaObj); filhaObj = null; }
            RecriarHeroiVisual();
            PosicionarHeroiNaCasa(0);
            cameraSnap = true;
            Salvar();
            tela = Tela.Mapa;
            MostrarMensagem("Jornada por Ela",
                "O Soberano das Sombras raptou sua filha e a levou para a fortaleza " +
                "no topo do mundo.\n\nColete as 5 chaves derrotando os chefes das " +
                "regiões, abra o Portão das 5 Chaves ao norte e resgate-a.\n\n" +
                "Gire a roleta 3D com A/Enter e ande casa a casa com as setas, " +
                "WASD, analógico ou D-pad. Start abre o mapa-múndi. Boa jornada!");
        }

        void ContinuarJogo()
        {
            SaveJogo carregado = CarregarSave();
            if (carregado == null) return;
            save = carregado;
            casaAnterior = -1;
            passosRestantes = 0;
            estadoMapa = EstadoMapa.AguardandoRoleta;
            menuPausa = false;
            mapa.DefinirPortaoAberto(save.portaoAberto);
            mapa.DefinirMapaVisivel(true);
            mapa.DefinirVilarejoInternoVisivel(false);
            mapa.LimparDestaques();
            RecriarHeroiVisual();
            PosicionarHeroiNaCasa(save.casaAtual);
            cameraSnap = true;
            tela = Tela.Mapa;
            Toast("Bem-vindo de volta! " + TextoObjetivo());
        }

        void RecriarHeroiVisual()
        {
            Vector3 posAntes = heroiT != null ? heroiT.position : Vector3.zero;
            Quaternion rotAntes = heroiT != null ? heroiT.rotation : Quaternion.identity;
            bool tinhaPosicao = heroiT != null;
            if (heroiObj != null) Destroy(heroiObj);
            // Cores das pecas equipadas na Bolsa (Lote 3)
            heroiObj = ModelosQuest.CriarHeroi(save.heroi,
                Catalogo.EquipPorId(save.equipArma).cor,
                Catalogo.EquipPorId(save.equipEscudo).cor,
                Catalogo.EquipPorId(save.equipRoupa).cor,
                Catalogo.EquipPorId(save.equipCajado).cor);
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
        }

        // Entrega uma peca de equipamento (drop/baú/arena/chefe).
        // Retorna texto para a mensagem de recompensa.
        string GanharEquipamento(int id)
        {
            if (id < 0)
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
            pos.y = 0.10f;
            heroiT.position = pos;
            heroiT.rotation = Quaternion.identity;
        }

        string NomeHeroi()
        {
            return save.heroi == 0 ? "Pai" : "Mãe";
        }

        // Contador inspirado no RPG de tabuleiro da foto: cada turno
        // completo (girar + andar ate pousar) avanca um dia.
        string TextoSemanaDia()
        {
            string[] dias = { "Segunda", "Terça", "Quarta", "Quinta",
                              "Sexta", "Sábado", "Domingo" };
            int total = Mathf.Max(0, save.turnos);
            return "Semana " + (1 + total / 7) + " · " + dias[total % 7];
        }

        string TextoObjetivo()
        {
            if (save.chefeFinalDerrotado)
                return "Sua filha foi resgatada. Obrigado por jogar!";
            if (save.TotalChaves < 5)
                return "Objetivo: conquiste as 5 chaves (" + save.TotalChaves + "/5).";
            if (!save.portaoAberto)
                return "Objetivo: vá ao Portão das 5 Chaves, ao norte do vilarejo.";
            return "Objetivo: derrote o Soberano das Sombras e resgate sua filha!";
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
            if (estadoMapa != EstadoMapa.AguardandoRoleta || tela != Tela.Mapa) return;
            if (mensagemAberta || promptAberto || menuPausa || bauAberto || mapaMundiAberto) return;
            int valor = UnityEngine.Random.Range(1, 7);
            int total = valor + (save.habilidades[1] ? 1 : 0); // Passo Leve
            estadoMapa = EstadoMapa.Girando;
            StartCoroutine(AnimarRoleta(valor, total));
        }

        // Roleta 3D embaixo da tela: gira varias voltas e desacelera
        // ate o segmento sorteado parar no ponteiro.
        IEnumerator AnimarRoleta(int valor, int total)
        {
            float inicio = roleta.Rotacao;
            float alvo = roleta.AnguloFinalPara(valor, 4);
            float duracao = 1.75f;
            float tempo = 0f;
            int ultimoSegmento = Mathf.FloorToInt(inicio / 60f);
            while (tempo < duracao)
            {
                tempo += Time.deltaTime;
                float frac = Mathf.Clamp01(tempo / duracao);
                float suave = 1f - Mathf.Pow(1f - frac, 3f); // desacelera
                float rotacao = Mathf.Lerp(inicio, alvo, suave);
                roleta.DefinirRotacao(rotacao);
                int segmento = Mathf.FloorToInt(rotacao / 60f);
                if (segmento != ultimoSegmento)
                {
                    ultimoSegmento = segmento;
                    sons.Tocar("roleta");
                }
                yield return null;
            }
            roleta.DefinirRotacao(alvo);
            roletaMostrado = total;
            sons.Tocar("moeda");
            if (total != valor)
                Toast("Roleta: " + valor + " + 1 do Passo Leve = " + total + " casas!");
            yield return new WaitForSeconds(0.45f);
            passosRestantes = total;
            estadoMapa = EstadoMapa.Movendo;
            yield return StartCoroutine(MoverPassos());
        }

        // Escolhe a casa vizinha mais alinhada com a direcao pedida
        // (relativa a camera). Retorna -1 se nenhuma alinhar o bastante.
        int CasaNaDirecao(Vector2 direcao, List<int> opcoes)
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
            return melhor;
        }

        IEnumerator MoverPassos()
        {
            while (passosRestantes > 0)
            {
                CasaDados atual = mapa.Casa(save.casaAtual);
                List<int> opcoes = new List<int>();
                foreach (int vizinho in atual.vizinhos)
                {
                    if (vizinho == casaAnterior) continue;
                    CasaDados destino = mapa.Casa(vizinho);
                    // Nao atravessa o portao fechado sem as 5 chaves.
                    if (atual.TipoEnum == TipoCasa.Portao && destino.alemPortao &&
                        !save.portaoAberto && save.TotalChaves < 5)
                        continue;
                    opcoes.Add(vizinho);
                }
                if (opcoes.Count == 0)
                {
                    // Beco sem saida: volta pelo caminho que veio
                    // (mas nunca atravessa o portao fechado sem as chaves).
                    foreach (int vizinho in atual.vizinhos)
                    {
                        CasaDados destino = mapa.Casa(vizinho);
                        if (atual.TipoEnum == TipoCasa.Portao && destino.alemPortao &&
                            !save.portaoAberto && save.TotalChaves < 5)
                            continue;
                        opcoes.Add(vizinho);
                    }
                }
                if (opcoes.Count == 0) break;

                // Sem clicar para andar: destaca as casas alcancaveis e
                // espera o jogador se mover na direcao (setas/WASD,
                // analogico ou D-pad). Cada toque = um passo.
                opcoesCaminho = opcoes;
                estadoMapa = EstadoMapa.EscolhendoCaminho;
                mapa.DestacarCasas(opcoes);
                int destinoId = -1;
                while (destinoId < 0)
                {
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
                        destinoId = CasaNaDirecao(direcao, opcoes);
                        if (destinoId < 0) sons.Tocar("negado");
                    }
                    if (destinoId < 0) yield return null;
                }
                mapa.LimparDestaques();
                estadoMapa = EstadoMapa.Movendo;

                yield return StartCoroutine(AndarAteCasa(destinoId));
                passosRestantes--;

                CasaDados chegou = mapa.Casa(save.casaAtual);

                // REGRA DO EDLU: so para no fim da contagem da roleta.
                // Passar por cima de vilarejo/arena/chefe/bau/loja/evento
                // com passos restantes NAO dispara nada nem pergunta:
                // ele tem que gastar todos os passos andando. O efeito
                // da casa so acontece ao pousar nela no ultimo passo
                // (ResolverCasaAtual, depois do laco).
                // Unica excecao mecanica: o portao abre ao passar com as
                // 5 chaves, senao nao daria para atravessar; sem as
                // chaves, o caminho alem do portao nem e oferecido e ele
                // escolhe outra direcao (sem parar nem abrir mensagem).
                if (chegou.TipoEnum == TipoCasa.Portao && !save.portaoAberto &&
                    save.TotalChaves >= 5)
                {
                    yield return StartCoroutine(AbrirPortaoAnimacao());
                }
            }

            // Turno completo: pousou no fim da contagem, o dia avanca.
            save.turnos++;
            estadoMapa = EstadoMapa.AguardandoRoleta;
            Salvar();
            ResolverCasaAtual();
        }

        IEnumerator AndarAteCasa(int destinoId)
        {
            Vector3 de = heroiT.position;
            Vector3 para = mapa.PosicaoCasa(destinoId);
            para.y = 0.10f;
            float distancia = Vector3.Distance(de, para);
            float duracao = Mathf.Clamp(distancia / 11f, 0.32f, 1.4f);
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
                pos.y = 0.10f + Mathf.Abs(Mathf.Sin(frac * Mathf.PI * 3f)) * 0.16f;
                heroiT.position = pos;
                heroiT.rotation = Quaternion.Slerp(heroiT.rotation, rotAlvo,
                                                   1f - Mathf.Exp(-8f * Time.deltaTime));
                if (EntradaQuest.Direcao != Vector2.zero)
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

            if (save.habilidades[3]) // Pele de Carvalho
                save.hp = Mathf.Min(Regras.HpMax(save), save.hp + 2);
            if (save.envenenado)
            {
                save.hp = Mathf.Max(1, save.hp - 2);
                Toast("O veneno machuca... HP " + save.hp + "/" + Regras.HpMax(save) +
                      ". Use um antídoto!");
            }
        }

        IEnumerator AbrirPortaoAnimacao()
        {
            sons.Tocar("portao");
            sons.Tocar("chave");
            Toast("As 5 chaves se encaixam... o Portão das 5 Chaves se abre!");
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
            save.portaoAberto = true;
            mapa.DefinirPortaoAberto(true);
            Salvar();
            Toast("Portão aberto! A rota final leva ao Soberano das Sombras.");
        }

        // ---------------- Resolucao da casa onde parou ----------------

        void ResolverCasaAtual()
        {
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
                    Toast("Casa segura. Há um mercador ambulante por aqui.");
                    break;
                case TipoCasa.EntradaVilarejo:
                case TipoCasa.Vilarejo:
                    Toast("Você está no Vilarejo Inicial. Confirme ENTRAR NO VILAREJO para andar lá dentro.");
                    break;
                case TipoCasa.Arena:
                {
                    int regiao = casa.regiao;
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
                case TipoCasa.Subchefe:
                {
                    int regiao = casa.regiao;
                    if (save.chaves[regiao - 1])
                    {
                        Toast("O subchefe já foi derrotado. A " +
                              Catalogo.NomesChave[regiao - 1] + " é sua.");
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
                            " de 5 chaves.\n\nDerrote os chefes das regiões " +
                            "para coletar todas.");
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
                    texto = "Você achou uma bolsa esquecida na estrada: +" + ouro + " de ouro!";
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
                    save.itens[item]++;
                    sons.Tocar("moeda");
                    texto = "Um viajante agradecido lhe deu: " + Catalogo.Itens[item].nome + "!";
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
            int[] pesos = { 24, 16, 7, 10, 8, 12, 9, 14 };
            int totalPesos = 0;
            foreach (int peso in pesos) totalPesos += peso;
            int sorteio = UnityEngine.Random.Range(0, totalPesos);
            bauResultado = 0;
            while (sorteio >= pesos[bauResultado])
            {
                sorteio -= pesos[bauResultado];
                bauResultado++;
            }
            bauDestaque = UnityEngine.Random.Range(0, BauRotulos.Length);
            sons.Tocar("chave");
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
            bauTexto = AplicarResultadoBau(casa, bauResultado);
            Salvar();
        }

        string AplicarResultadoBau(CasaDados casa, int resultado)
        {
            switch (resultado)
            {
                case 0:
                {
                    int ouro = UnityEngine.Random.Range(80, 201) + casa.nivel * 18;
                    save.ouro += ouro;
                    sons.Tocar("moeda");
                    return "O baú estava cheio de moedas: +" + ouro + " de ouro!";
                }
                case 1:
                    save.itens[0] += 2;
                    save.itens[1] += 1;
                    sons.Tocar("moeda");
                    return "Poções guardadas com carinho: +2 Poção de Vida e +1 Poção de Mana!";
                case 2:
                    save.itens[3]++;
                    sons.Tocar("chave");
                    return "Um tesouro raro: Elixir! Recupera todo o HP e MP.";
                case 3:
                {
                    int id = Catalogo.SortearEquipamento(save, casa.regiao, 1);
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
                        sons.Tocar("negado");
                        return "Era uma armadilha! Um ladrãozinho levou " + perda +
                               " de ouro carregado.";
                    }
                    int dano = Mathf.RoundToInt(Regras.HpMax(save) * 0.12f);
                    save.hp = Mathf.Max(1, save.hp - dano);
                    sons.Tocar("dano");
                    return "Era uma armadilha de agulhas: -" + dano + " de HP!";
                case 6:
                    sons.Tocar("negado");
                    return "O baú estava vazio... alguém passou aqui antes.";
                default:
                {
                    int ouro = UnityEngine.Random.Range(50, 121) + casa.nivel * 10;
                    int item = UnityEngine.Random.Range(0, 3);
                    save.ouro += ouro;
                    save.itens[item]++;
                    sons.Tocar("moeda");
                    return "Tesouro completo: +" + ouro + " de ouro e " +
                           Catalogo.Itens[item].nome + "!";
                }
            }
        }

        void FecharBau()
        {
            bauAberto = false;
            sons.Tocar("clique");
            if (giroExtraPendente)
            {
                giroExtraPendente = false;
                GirarRoleta();
            }
        }

        // ---------------- Vilarejo por dentro ----------------

        void EntrarVilarejoInterno()
        {
            tela = Tela.VilarejoInterno;
            cameraSnap = true;
            mapa.DefinirMapaVisivel(false);
            mapa.DefinirVilarejoInternoVisivel(true);
            mapa.LimparDestaques();
            heroiT.position = MapaQuest.CentroVilarejoInterno + new Vector3(0f, 0.10f, -21f);
            heroiT.rotation = Quaternion.identity;
            RecriarConjuge();
            sons.Tocar("cura");
            Toast("Vilarejo Inicial: ande com WASD/setas ou analógico/D-pad. " +
                  "Aproxime-se e confirme com A/Enter.");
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
            sons.Tocar("clique");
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
            save.conversasCasa++;
            Salvar();
            dialogoIndice = 0;
            dialogoAberto = true;
            aberturaOverlay = Time.time;
        }

        void AvancarDialogo()
        {
            sons.Tocar("clique");
            dialogoIndice++;
            if (dialogoIndice >= dialogoFalas.Count)
                dialogoAberto = false;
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
                sons.Tocar("vitoria");
            }
            return texto;
        }

        // Retorna texto de missao concluida (ou vazio).
        string RegistrarProgressoMissao(int tipoEvento, int regiaoEvento)
        {
            if (save.missaoAtual < 0) return "";
            MissaoDef missao = Catalogo.Missoes[save.missaoAtual];
            if (missao.tipo != tipoEvento) return "";
            if (missao.regiaoAlvo != 0 && missao.regiaoAlvo != regiaoEvento) return "";
            save.missaoProgresso++;
            if (save.missaoProgresso < missao.quantidade)
                return "\nMissão \"" + missao.nome + "\": " + save.missaoProgresso +
                       "/" + missao.quantidade + ".";
            save.missoesFeitas[save.missaoAtual] = true;
            save.missaoAtual = -1;
            save.missaoProgresso = 0;
            save.ouro += missao.recompensaOuro;
            string texto = "\nMISSÃO CONCLUÍDA: \"" + missao.nome + "\"! +" +
                           missao.recompensaOuro + " de ouro";
            if (missao.recompensaItem >= 0)
            {
                save.itens[missao.recompensaItem]++;
                texto += " e " + Catalogo.Itens[missao.recompensaItem].nome;
            }
            texto += ".";
            sons.Tocar("moeda");
            return texto;
        }

        // Usar item fora de batalha. Retorna mensagem para mostrar.
        string UsarItem(int indice)
        {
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
