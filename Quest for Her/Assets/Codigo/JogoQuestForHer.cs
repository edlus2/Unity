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
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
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
        Batalha,
        Vitoria
    }

    public enum EstadoMapa
    {
        AguardandoRoleta,
        Girando,
        Movendo,
        EscolhendoCaminho,
        PerguntandoVilarejo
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

        SaveJogo save;
        Tela tela = Tela.Titulo;
        EstadoMapa estadoMapa = EstadoMapa.AguardandoRoleta;

        float zoom = 1f;
        int roletaMostrado = 1;
        int passosRestantes;
        int casaAnterior = -1;
        bool heroiAndando;
        List<int> opcoesCaminho = new List<int>();
        int opcaoSelecionada;
        int escolhaCaminho = -1;
        int decisaoVilarejo = -1; // 0 continuar, 1 entrar

        string toast = "";
        float toastTimer;
        bool confirmarNovoJogo;
        bool menuPausa;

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
            cam.backgroundColor = new Color(0.62f, 0.78f, 0.95f);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 350f;
            cam.fieldOfView = 50f;
            if (FindFirstObjectByType<AudioListener>() == null)
                cam.gameObject.AddComponent<AudioListener>();
        }

        void Update()
        {
            if (toastTimer > 0f) toastTimer -= Time.deltaTime;
            float roda = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(roda) > 0.001f)
                zoom = Mathf.Clamp(zoom - roda * 0.6f, 0.55f, 1.6f);

            AtualizarCamera();
            AtualizarTeclado();
        }

        void AtualizarCamera()
        {
            if (cam == null) return;
            Vector3 alvo;
            Vector3 posicaoDesejada;
            if (tela == Tela.Titulo || tela == Tela.EscolhaHeroi || tela == Tela.ComoJogar)
            {
                float ang = Time.time * 0.05f;
                alvo = new Vector3(0f, 0f, 8f);
                posicaoDesejada = alvo + new Vector3(Mathf.Sin(ang) * 52f, 36f, -Mathf.Cos(ang) * 52f);
            }
            else if (tela == Tela.Batalha && inimigoObj != null && heroiT != null)
            {
                Vector3 meio = (heroiT.position + inimigoObj.transform.position) * 0.5f;
                alvo = meio + Vector3.up * 1.2f;
                float yaw = heroiT.eulerAngles.y;
                posicaoDesejada = meio + Quaternion.Euler(0f, yaw, 0f) * new Vector3(9f, 10f, -13f) * zoom;
            }
            else if (heroiT != null)
            {
                alvo = heroiT.position + new Vector3(0f, 1f, 3f);
                posicaoDesejada = heroiT.position + new Vector3(0f, 30f, -25f) * zoom;
            }
            else return;

            float suavidade = 1f - Mathf.Exp(-3.2f * Time.deltaTime);
            cam.transform.position = Vector3.Lerp(cam.transform.position, posicaoDesejada, suavidade);
            cam.transform.LookAt(alvo);
        }

        void AtualizarTeclado()
        {
            if (mensagemAberta || promptAberto) return;

            if (tela == Tela.Mapa && Input.GetKeyDown(KeyCode.Escape) &&
                estadoMapa == EstadoMapa.AguardandoRoleta)
            {
                menuPausa = !menuPausa;
                sons.Tocar("clique");
                return;
            }
            if (menuPausa) return;
            if (tela != Tela.Mapa) return;

            bool confirmar = Input.GetKeyDown(KeyCode.Space) ||
                             Input.GetKeyDown(KeyCode.Return) ||
                             Input.GetKeyDown(KeyCode.KeypadEnter) ||
                             Input.GetKeyDown(KeyCode.JoystickButton0);

            if (estadoMapa == EstadoMapa.AguardandoRoleta && confirmar)
            {
                GirarRoleta();
            }
            else if (estadoMapa == EstadoMapa.EscolhendoCaminho)
            {
                for (int i = 0; i < opcoesCaminho.Count && i < 9; i++)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                    {
                        EscolherCaminho(i);
                        return;
                    }
                }
                Vector2 direcao = Vector2.zero;
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) direcao = Vector2.up;
                else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) direcao = Vector2.down;
                else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) direcao = Vector2.left;
                else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) direcao = Vector2.right;
                if (direcao != Vector2.zero)
                {
                    int melhor = opcaoSelecionada;
                    float melhorNota = -2f;
                    Vector3 origem = mapa.PosicaoCasa(save.casaAtual);
                    for (int i = 0; i < opcoesCaminho.Count; i++)
                    {
                        Vector3 delta = mapa.PosicaoCasa(opcoesCaminho[i]) - origem;
                        Vector2 dir = new Vector2(delta.x, delta.z).normalized;
                        float nota = Vector2.Dot(dir, direcao);
                        if (nota > melhorNota) { melhorNota = nota; melhor = i; }
                    }
                    opcaoSelecionada = melhor;
                    sons.Tocar("clique");
                }
                else if (confirmar)
                {
                    EscolherCaminho(opcaoSelecionada);
                }
            }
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
            RecriarHeroiVisual();
            PosicionarHeroiNaCasa(0);
            Salvar();
            tela = Tela.Mapa;
            MostrarMensagem("Jornada por Ela",
                "O Chefe das Sombras raptou sua filha e a levou para a fortaleza " +
                "no topo do mundo.\n\nColete as 5 chaves derrotando os subchefes das " +
                "regiões, abra o Portão das 5 Chaves ao norte e resgate-a.\n\n" +
                "Gire a roleta para andar pelo tabuleiro. Boa jornada!");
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
            RecriarHeroiVisual();
            PosicionarHeroiNaCasa(save.casaAtual);
            tela = Tela.Mapa;
            Toast("Bem-vindo de volta! " + TextoObjetivo());
        }

        void RecriarHeroiVisual()
        {
            if (heroiObj != null) Destroy(heroiObj);
            heroiObj = ModelosQuest.CriarHeroi(save.heroi);
            heroiObj.transform.SetParent(transform, false);
            heroiT = heroiObj.transform;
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

        string TextoObjetivo()
        {
            if (save.chefeFinalDerrotado)
                return "Sua filha foi resgatada. Obrigado por jogar!";
            if (save.TotalChaves < 5)
                return "Objetivo: conquiste as 5 chaves (" + save.TotalChaves + "/5).";
            if (!save.portaoAberto)
                return "Objetivo: vá ao Portão das 5 Chaves, ao norte do vilarejo.";
            return "Objetivo: derrote o Chefe das Sombras e resgate sua filha!";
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
        }

        void MostrarPrompt(string titulo, string texto, Action sim, Action nao = null)
        {
            promptTitulo = titulo;
            promptTexto = texto;
            aoPromptSim = sim;
            aoPromptNao = nao;
            promptAberto = true;
        }

        // ---------------- Roleta e movimento ----------------

        void GirarRoleta()
        {
            if (estadoMapa != EstadoMapa.AguardandoRoleta || tela != Tela.Mapa) return;
            if (mensagemAberta || promptAberto || menuPausa) return;
            save.turnos++;
            int valor = UnityEngine.Random.Range(1, 7);
            if (save.habilidades[1]) valor += 1; // Passo Leve
            estadoMapa = EstadoMapa.Girando;
            StartCoroutine(AnimarRoleta(valor));
        }

        IEnumerator AnimarRoleta(int valorFinal)
        {
            float tempo = 0f;
            while (tempo < 0.9f)
            {
                roletaMostrado = UnityEngine.Random.Range(1, 7);
                sons.Tocar("roleta");
                yield return new WaitForSeconds(0.08f);
                tempo += 0.08f;
            }
            roletaMostrado = valorFinal;
            sons.Tocar("moeda");
            yield return new WaitForSeconds(0.4f);
            passosRestantes = valorFinal;
            estadoMapa = EstadoMapa.Movendo;
            yield return StartCoroutine(MoverPassos());
        }

        void EscolherCaminho(int indice)
        {
            if (estadoMapa != EstadoMapa.EscolhendoCaminho) return;
            if (indice < 0 || indice >= opcoesCaminho.Count) return;
            sons.Tocar("clique");
            escolhaCaminho = opcoesCaminho[indice];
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

                int destinoId;
                if (opcoes.Count > 1)
                {
                    opcoesCaminho = opcoes;
                    opcaoSelecionada = 0;
                    escolhaCaminho = -1;
                    estadoMapa = EstadoMapa.EscolhendoCaminho;
                    while (escolhaCaminho < 0) yield return null;
                    destinoId = escolhaCaminho;
                    escolhaCaminho = -1;
                    estadoMapa = EstadoMapa.Movendo;
                }
                else
                {
                    destinoId = opcoes[0];
                }

                yield return StartCoroutine(AndarAteCasa(destinoId));
                passosRestantes--;

                CasaDados chegou = mapa.Casa(save.casaAtual);

                // Portao: abre ao chegar com as 5 chaves; sem elas, para aqui.
                if (chegou.TipoEnum == TipoCasa.Portao && !save.portaoAberto)
                {
                    if (save.TotalChaves >= 5)
                    {
                        yield return StartCoroutine(AbrirPortaoAnimacao());
                    }
                    else if (passosRestantes > 0)
                    {
                        passosRestantes = 0;
                        estadoMapa = EstadoMapa.AguardandoRoleta;
                        Salvar();
                        MostrarMensagem("Portão das 5 Chaves",
                            "O portão está selado. Faltam " + (5 - save.TotalChaves) +
                            " chave(s): você tem " + save.TotalChaves + " de 5.\n\n" +
                            "Derrote os subchefes das regiões para coletar todas.");
                        yield break;
                    }
                }

                // Passando por uma entrada do vilarejo: pode entrar.
                if (passosRestantes > 0 && chegou.TipoEnum == TipoCasa.EntradaVilarejo)
                {
                    decisaoVilarejo = -1;
                    estadoMapa = EstadoMapa.PerguntandoVilarejo;
                    while (decisaoVilarejo < 0) yield return null;
                    int decisao = decisaoVilarejo;
                    decisaoVilarejo = -1;
                    if (decisao == 1)
                    {
                        passosRestantes = 0;
                        estadoMapa = EstadoMapa.AguardandoRoleta;
                        Salvar();
                        AbrirVilarejo();
                        yield break;
                    }
                    estadoMapa = EstadoMapa.Movendo;
                }
            }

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
            float duracao = Mathf.Clamp(distancia / 7.5f, 0.35f, 1.6f);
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
            Toast("Portão aberto! A rota final leva ao Chefe das Sombras.");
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
                    Toast("Você está no Vilarejo Inicial. Toque em ENTRAR NO VILAREJO.");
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
                            " de 5 chaves.\n\nDerrote os subchefes das regiões " +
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

        void ResolverBau(CasaDados casa)
        {
            int sorte = UnityEngine.Random.Range(0, 10);
            string texto;
            if (sorte <= 4)
            {
                int ouro = UnityEngine.Random.Range(60, 181) + casa.nivel * 15;
                save.ouro += ouro;
                sons.Tocar("moeda");
                texto = "O baú estava cheio de moedas: +" + ouro + " de ouro!";
            }
            else if (sorte <= 7)
            {
                int item = UnityEngine.Random.Range(0, Catalogo.Itens.Length);
                save.itens[item]++;
                sons.Tocar("moeda");
                texto = "Dentro do baú: " + Catalogo.Itens[item].nome + "!";
            }
            else if (sorte == 8)
            {
                save.itens[3]++; // elixir
                sons.Tocar("chave");
                texto = "Um tesouro raro: Elixir! Recupera todo o HP e MP.";
            }
            else
            {
                sons.Tocar("negado");
                texto = "O baú estava vazio... alguém passou aqui antes.";
            }
            Salvar();
            MostrarMensagem("Baú do tesouro", texto);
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
                    PosicionarHeroiNaCasa(0);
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
