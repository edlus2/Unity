using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// ============================================================================
// PersonagemChaoOrbit — forma de chão animada do líder (Batedora ET, id 1).
//
// Pousar vira o personagem (FBX com rig em
// Assets/Resources/Modelos3D/Personagens/Personagem_1_BatedoraET.fbx,
// textura solta em Modelos3D/Texturas/Personagem_1_BatedoraET_Color.jpg,
// aplicada pelo ModeloOrbit); decolar vira a nave de novo. A troca é por
// código: a forma que sai encolhe com brilho, a que entra cresce no mesmo
// lugar (sem animação de transformação no Tripo). Os outros personagens
// continuam pousando como a mesma nave menor, como antes — este componente
// só monta para o id 1 e só se o FBX estiver na pasta; sem o arquivo, o
// pouso volta a ser a nave menor (fallback silencioso).
//
// Animações: clips do próprio FBX (agree = parado/idle, walk = andando,
// shoot = atirando), tocados por Playables (AnimationMixerPlayable) montado
// por código — não precisa criar AnimatorController no Editor. O shoot do
// Tripo tem ~9 s (levanta a arma, atira, abaixa); no jogo só o trecho do
// disparo repete em loop enquanto o jogador atira (constantes abaixo,
// ajustar depois do teste jogando se o trecho cair fora do disparo).
//
// Mira/movimento no chão: as pernas acompanham a direção do deslocamento
// (o corpo inteiro gira para onde anda; parado, gira para a mira) e o
// tronco (Spine/Chest/UpperChest) torce para a mira por cima da animação,
// no LateUpdate. Sem modelo de arma ainda: o tiro sai da mão direita
// (LiderController.DispararProjetil usa PosicaoMaoDireita).
// ============================================================================
public class PersonagemChaoOrbit : MonoBehaviour
{
    // Personagem do catálogo que tem forma de chão animada.
    public const int IdLiderComPersonagem = 1; // Batedora ET

    // Altura do personagem em pé (soldado comum tem 1,30 m; o líder é
    // um pouco maior para se destacar no meio das tropas).
    private const float AlturaPersonagem = 1.75f;

    // Duração da transformação nave <-> personagem (encolhe/cresce).
    private const float DuracaoTransformacao = 0.5f;

    // Trecho do clip shoot (9 s) que repete enquanto atira.
    private const float ShootInicioTrecho = 2.5f;
    private const float ShootFimTrecho = 4.0f;

    // Torção máxima do tronco para a mira (graus). Andando para trás em
    // relação à mira o tronco vira até aqui; o tiro continua saindo da
    // mão na direção da mira mesmo assim.
    private const float TorcaoMaximaTroncoGraus = 85f;

    private LiderController lider;
    private GameObject pivo;          // filho do líder; pés do personagem
    private GameObject brilhoTransformacao;
    private Transform suporteNave;    // "Modelo_Voo_Lider" (cache)
    private Transform ossoSpine;
    private Transform ossoChest;
    private Transform ossoUpperChest;
    private Transform maoDireita;

    // 0 = forma nave, 1 = forma personagem. Anda em direção ao alvo
    // (pousado perto do chão = 1, voando/morto = 0); inverter o pouso no
    // meio da transformação só inverte o sentido, sem pulo.
    private float progresso = 0f;
    private float progressoAnterior = 0f;

    private Quaternion rotacaoCorpo = Quaternion.identity;
    private bool rotacaoCorpoInicializada = false;
    private float torcaoTroncoSuave = 0f;
    private float fatorAndarSuave = 0f;

    // Playables: mixer com idle (agree), walk e shoot.
    private PlayableGraph grafo;
    private AnimationMixerPlayable mixer;
    private AnimationClipPlayable tocadorIdle;
    private AnimationClipPlayable tocadorWalk;
    private AnimationClipPlayable tocadorShoot;
    private AnimationClip clipIdle;
    private AnimationClip clipWalk;
    private AnimationClip clipShoot;
    private float pesoIdle = 1f;
    private float pesoWalk = 0f;
    private float pesoShoot = 0f;
    private bool estavaAtirando = false;

    public bool Disponivel => pivo != null;

    // Nave some na segunda metade da transformação e na forma personagem.
    public bool NaveOculta => Disponivel && progresso > 0.5f;

    public bool PersonagemVisivel => Disponivel && progresso > 0.5f;

    // Tiro sai da mão só com a transformação praticamente completa.
    public bool PodeAtirarDaMao => Disponivel && progresso >= 0.95f;

    // Fator de escala da nave durante a transformação (o RastroMotorOrbit
    // multiplica no suporte da nave): 1 na forma nave, encolhe até sumir
    // na primeira metade do pouso e cresce de volta na decolagem.
    public float FatorEscalaNaveTransformacao
    {
        get
        {
            if (!Disponivel) return 1f;
            float fator = progresso < 0.5f
                ? 1f - Suavizar(progresso * 2f)
                : 0f;
            return Mathf.Max(0.02f, fator);
        }
    }

    private float FatorEscalaPersonagem
    {
        get
        {
            float fator = progresso > 0.5f
                ? Suavizar((progresso - 0.5f) * 2f)
                : 0f;
            return Mathf.Lerp(0.02f, 1f, fator);
        }
    }

    private static float Suavizar(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    // Monta (ou desmonta) a forma de chão conforme o personagem equipado.
    // Chamado pelo LiderController ao plugar os visuais; se o FBX ainda
    // não estiver na pasta, devolve false e o pouso segue como nave menor
    // (a próxima troca de personagem / início de partida tenta de novo).
    public bool Configurar(LiderController dono, int liderId)
    {
        lider = dono;
        if (liderId != IdLiderComPersonagem)
        {
            Desmontar();
            return false;
        }
        if (Disponivel) return true;

        string caminho = ModeloOrbit.CaminhoModeloPersonagemLider(liderId);
        if (caminho == null) return false;

        // Pivô filho do líder: os pés do personagem ficam na posição do
        // pivô, e o componente controla posição/rotação/escala de MUNDO
        // do pivô a cada quadro (a raiz do líder é achatada e inclinada
        // pelo banking, o personagem não pode herdar isso).
        pivo = new GameObject("Personagem_Chao_Pivo");
        pivo.transform.SetParent(transform, false);
        pivo.transform.position = transform.position;
        pivo.transform.rotation = Quaternion.identity;
        pivo.transform.localScale = ModeloOrbit.EscalaLocalParaMundo(
            transform, Quaternion.identity, 1f);

        ModeloOrbit.Opcoes opcoes = new ModeloOrbit.Opcoes
        {
            nomeSuporte = "Modelo_Personagem_Chao",
            tamanhoAlvo = AlturaPersonagem,
            usarAltura = true,
            ancoragem = ModeloOrbit.Ancoragem.Base,
            giroYGraus = ModeloOrbit.AjusteGiro.PersonagemBatedoraET,
            deslocamentoY = 0f
        };
        GameObject suporte = ModeloOrbit.Plugar(
            pivo.transform, caminho, opcoes);
        if (suporte == null)
        {
            Desmontar();
            return false;
        }

        ossoSpine = EncontrarOsso(pivo.transform, "Spine");
        ossoChest = EncontrarOsso(pivo.transform, "Chest");
        ossoUpperChest = EncontrarOsso(pivo.transform, "UpperChest");
        maoDireita = EncontrarOsso(pivo.transform, "Right_Hand");
        if (maoDireita == null)
            maoDireita = EncontrarOsso(pivo.transform, "RightHand");

        if (!MontarAnimacoes(caminho, suporte))
        {
            // Sem clips não vale mostrar o ET parado em A-pose: volta
            // para a nave pousada menor, como os outros personagens.
            Debug.LogWarning(
                "PersonagemChaoOrbit: clips agree/walk/shoot não " +
                "encontrados em " + caminho + "; pouso continua nave.");
            Desmontar();
            return false;
        }

        // Nasce na forma certa sem animar a transformação (ex.: trocar
        // para a Batedora já pousado na bolsa).
        progresso = (lider != null && !lider.estaVoando && !lider.estaMorto)
            ? 1f : 0f;
        progressoAnterior = progresso;
        rotacaoCorpoInicializada = false;
        pivo.SetActive(PersonagemVisivel);
        return true;
    }

    private void Desmontar()
    {
        if (grafo.IsValid()) grafo.Destroy();
        grafo = default;
        if (pivo != null)
        {
            pivo.SetActive(false);
            Destroy(pivo);
            pivo = null;
        }
        if (brilhoTransformacao != null)
        {
            brilhoTransformacao.SetActive(false);
            Destroy(brilhoTransformacao);
            brilhoTransformacao = null;
        }
        ossoSpine = ossoChest = ossoUpperChest = maoDireita = null;
        clipIdle = clipWalk = clipShoot = null;
        progresso = 0f;
        progressoAnterior = 0f;
        pesoIdle = 1f;
        pesoWalk = 0f;
        pesoShoot = 0f;
        estavaAtirando = false;
    }

    void OnDestroy()
    {
        if (grafo.IsValid()) grafo.Destroy();
    }

    // Clips são sub-assets do FBX: Resources.LoadAll no caminho do modelo
    // traz agree/walk/shoot. O Animator fica na raiz importada do FBX
    // (os caminhos das curvas são relativos a ela); sem controller, quem
    // toca é o grafo de Playables.
    private bool MontarAnimacoes(string caminho, GameObject suporte)
    {
        // O caminho do ModeloOrbit não traz a subpasta (quem resolve é
        // o carregador dele); o LoadAll precisa do caminho real do FBX.
        int barra = caminho.LastIndexOf('/');
        string nome = barra >= 0 ? caminho.Substring(barra + 1) : caminho;
        string[] caminhosClips =
        {
            "Modelos3D/Personagens/" + nome,
            caminho,
            "Modelos3D/" + nome
        };
        AnimationClip[] clips = null;
        foreach (string caminhoClips in caminhosClips)
        {
            clips = Resources.LoadAll<AnimationClip>(caminhoClips);
            if (clips != null && clips.Length > 0) break;
        }
        if (clips != null)
        {
            foreach (AnimationClip clip in clips)
            {
                if (clip == null || string.IsNullOrEmpty(clip.name)) continue;
                string nomeClip = clip.name.ToLowerInvariant();
                if (nomeClip.Contains("preview")) continue;
                if (clipIdle == null && nomeClip.Contains("agree"))
                    clipIdle = clip;
                else if (clipWalk == null && nomeClip.Contains("walk"))
                    clipWalk = clip;
                else if (clipShoot == null && nomeClip.Contains("shoot"))
                    clipShoot = clip;
            }
        }
        if (clipIdle == null && clipWalk == null && clipShoot == null)
            return false;
        // Falta um dos clips: o outro cobre (parado usa walk parado no
        // tempo 0 não serve; melhor repetir o que existe).
        if (clipIdle == null) clipIdle = clipWalk != null ? clipWalk : clipShoot;
        if (clipWalk == null) clipWalk = clipIdle;
        if (clipShoot == null) clipShoot = clipIdle;

        Animator animator = suporte.GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            // Raiz importada do FBX é o primeiro filho do suporte.
            Transform raizImportada = suporte.transform.childCount > 0
                ? suporte.transform.GetChild(0) : suporte.transform;
            animator = raizImportada.gameObject.AddComponent<Animator>();
        }
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        grafo = PlayableGraph.Create("PersonagemChao_BatedoraET");
        grafo.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        mixer = AnimationMixerPlayable.Create(grafo, 3);
        AnimationPlayableOutput saida = AnimationPlayableOutput.Create(
            grafo, "PersonagemChao", animator);
        saida.SetSourcePlayable(mixer);

        tocadorIdle = CriarTocador(clipIdle, 0);
        tocadorWalk = CriarTocador(clipWalk, 1);
        tocadorShoot = CriarTocador(clipShoot, 2);
        mixer.SetInputWeight(0, 1f);
        mixer.SetInputWeight(1, 0f);
        mixer.SetInputWeight(2, 0f);
        grafo.Play();
        return true;
    }

    private AnimationClipPlayable CriarTocador(AnimationClip clip, int entrada)
    {
        AnimationClipPlayable tocador =
            AnimationClipPlayable.Create(grafo, clip);
        tocador.SetApplyFootIK(false);
        grafo.Connect(tocador, 0, mixer, entrada);
        return tocador;
    }

    private static Transform EncontrarOsso(Transform raiz, string nome)
    {
        if (raiz == null) return null;
        if (raiz.name == nome) return raiz;
        for (int i = 0; i < raiz.childCount; i++)
        {
            Transform achado = EncontrarOsso(raiz.GetChild(i), nome);
            if (achado != null) return achado;
        }
        return null;
    }

    public Vector3 PosicaoMaoDireita()
    {
        if (maoDireita != null && PersonagemVisivel)
            return maoDireita.position;
        return transform.position + Vector3.up * 0.2f;
    }

    void Update()
    {
        if (!Disponivel || lider == null) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        AtualizarTransformacao(dt);
        AtualizarAnimacoes(dt);
    }

    private void AtualizarTransformacao(float dt)
    {
        // Alvo: personagem só pousado, vivo e já perto do chão (a nave
        // desce voando e só vira personagem ao encostar). Decolar ou
        // morrer volta para a nave na hora.
        float alturaAcimaSolo = transform.position.y -
            MapaTerrenoOrbit.AlturaSolo(transform.position);
        bool querPersonagem = !lider.estaVoando && !lider.estaMorto &&
            alturaAcimaSolo <= lider.alturaChao + 0.45f;
        float alvo = querPersonagem ? 1f : 0f;
        if (lider.estaMorto) alvo = 0f;

        progressoAnterior = progresso;
        if (lider.estaMorto)
        {
            // Morto some tudo (explosão); renasce voando como nave.
            progresso = 0f;
        }
        else if (progresso != alvo)
        {
            if ((progressoAnterior == 0f && alvo == 1f) ||
                (progressoAnterior == 1f && alvo == 0f))
            {
                // Começo da transformação: brilho + onda no lugar.
                Vector3 centro = CentroTransformacao();
                EfeitosOrbit.FlashImpacto(
                    centro, new Color(0.35f, 0.90f, 1f), 1.6f);
                EfeitosOrbit.Faiscas(
                    centro, new Color(0.35f, 0.90f, 1f), 10);
                OndaVisual.CriarOnda(
                    transform.position, Color.cyan, 3.2f, 0.35f);
                SonsOrbit.Tocar(SonsOrbit.Som.Poder, 0.30f);
            }
            progresso = Mathf.MoveTowards(
                progresso, alvo, dt / DuracaoTransformacao);
            // Cruzou o meio: troca de forma com um clarãozinho.
            if ((progressoAnterior < 0.5f && progresso >= 0.5f) ||
                (progressoAnterior > 0.5f && progresso <= 0.5f))
            {
                EfeitosOrbit.FlashImpacto(
                    CentroTransformacao(),
                    new Color(0.45f, 0.95f, 1f), 1.3f);
            }
        }

        bool mostrarPersonagem = PersonagemVisivel && !lider.estaMorto;
        if (pivo.activeSelf != mostrarPersonagem)
            pivo.SetActive(mostrarPersonagem);

        // Nave: o LiderController já respeita NaveOculta, mas aqui também
        // garante no mesmo quadro da troca (ordem de Update não importa).
        if (suporteNave == null)
            suporteNave = transform.Find("Modelo_Voo_Lider");
        if (suporteNave != null)
        {
            bool mostrarNave = !NaveOculta && !lider.estaMorto;
            if (suporteNave.gameObject.activeSelf != mostrarNave)
                suporteNave.gameObject.SetActive(mostrarNave);
        }

        AtualizarBrilhoTransformacao();
    }

    private Vector3 CentroTransformacao()
    {
        float solo = MapaTerrenoOrbit.AlturaSolo(transform.position);
        return new Vector3(transform.position.x, solo + 1.0f,
                           transform.position.z);
    }

    // Esfera de brilho ciano que incha no meio da transformação e some
    // nas pontas (respeita "reduzir clarões" via FatorClaroes).
    private void AtualizarBrilhoTransformacao()
    {
        bool transformando = progresso > 0f && progresso < 1f &&
            lider != null && !lider.estaMorto;
        if (!transformando)
        {
            if (brilhoTransformacao != null &&
                brilhoTransformacao.activeSelf)
                brilhoTransformacao.SetActive(false);
            return;
        }
        if (brilhoTransformacao == null)
        {
            brilhoTransformacao = GameObject.CreatePrimitive(
                PrimitiveType.Sphere);
            brilhoTransformacao.name = "Efeito_BrilhoTransformacao";
            Destroy(brilhoTransformacao.GetComponent<Collider>());
            brilhoTransformacao.transform.SetParent(transform, false);
            MeshRenderer mr = brilhoTransformacao.GetComponent<MeshRenderer>();
            mr.sharedMaterial = ModeloOrbit.MaterialTransparente(
                new Color(0.35f, 0.90f, 1f, 0.32f));
            mr.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
        if (!brilhoTransformacao.activeSelf)
            brilhoTransformacao.SetActive(true);

        OpcoesOrbit.GarantirCarregado();
        float pulso = Mathf.Sin(progresso * Mathf.PI);
        float diametro = (0.8f + 2.0f * pulso) *
            (0.55f + 0.45f * OpcoesOrbit.FatorClaroes);
        brilhoTransformacao.transform.position = CentroTransformacao();
        brilhoTransformacao.transform.localScale =
            ModeloOrbit.EscalaLocalParaMundo(
                transform, Quaternion.identity, diametro);
    }

    private void AtualizarAnimacoes(float dt)
    {
        if (!grafo.IsValid()) return;

        Vector3 movimento = lider.DirecaoMovimentoAtual;
        movimento.y = 0f;
        float intensidadeMovimento = Mathf.Clamp01(movimento.magnitude);
        bool andando = PersonagemVisivel && intensidadeMovimento > 0.15f;
        fatorAndarSuave = Mathf.Lerp(fatorAndarSuave,
            andando ? 1f : 0f, 1f - Mathf.Exp(-9f * dt));

        // Atirando: tiro recente do líder já na forma personagem. A
        // cadência é 0,28 s, então 0,35 s mantém o shoot contínuo
        // enquanto segura o gatilho e solta logo depois.
        bool atirando = PersonagemVisivel &&
            lider.SegundosDesdeUltimoTiro < 0.35f;
        if (atirando && !estavaAtirando && clipShoot != null)
        {
            // Entra direto no trecho do disparo, sem levantar a arma
            // de novo a cada rajada.
            tocadorShoot.SetTime(Mathf.Min(
                ShootInicioTrecho, Mathf.Max(0f, clipShoot.length - 0.05f)));
        }
        estavaAtirando = atirando;

        // Pesos: shoot entra por cima (0,85) e o resto divide entre
        // andar e parado — andando e atirando, as pernas continuam no
        // walk e o tronco/braços puxam para o shoot.
        float alvoShoot = atirando ? 0.85f : 0f;
        float resto = 1f - alvoShoot;
        float suavizar = 1f - Mathf.Exp(-11f * dt);
        pesoShoot = Mathf.Lerp(pesoShoot, alvoShoot, suavizar);
        pesoWalk = Mathf.Lerp(pesoWalk, resto * fatorAndarSuave, suavizar);
        pesoIdle = Mathf.Max(0f, 1f - pesoShoot - pesoWalk);
        mixer.SetInputWeight(0, pesoIdle);
        mixer.SetInputWeight(1, pesoWalk);
        mixer.SetInputWeight(2, pesoShoot);

        // Velocidade do walk acompanha a velocidade no chão (a Batedora
        // anda rápido: sem acelerar o clip, os pés patinam).
        float velocidadeChao = lider.velocidadeChao * intensidadeMovimento;
        tocadorWalk.SetSpeed(Mathf.Clamp(velocidadeChao / 3.2f, 0.7f, 2.4f));
        tocadorIdle.SetSpeed(1f);
        tocadorShoot.SetSpeed(1f);

        // Loop manual dos clips (o import do FBX pode vir sem loop).
        RepetirClip(tocadorIdle, clipIdle);
        RepetirClip(tocadorWalk, clipWalk);
        if (clipShoot != null && tocadorShoot.GetTime() >=
            Mathf.Min(ShootFimTrecho, clipShoot.length))
        {
            float inicio = Mathf.Min(ShootInicioTrecho,
                Mathf.Max(0f, clipShoot.length - 0.05f));
            tocadorShoot.SetTime(inicio);
        }
    }

    private static void RepetirClip(
        AnimationClipPlayable tocador, AnimationClip clip)
    {
        if (clip == null || clip.length <= 0.01f) return;
        double tempo = tocador.GetTime();
        if (tempo >= clip.length)
            tocador.SetTime(tempo % clip.length);
    }

    // Depois da animação: posiciona o pivô (pés no solo, corpo na direção
    // do movimento ou da mira, escala da transformação) e torce o tronco
    // para a mira por cima do clip.
    void LateUpdate()
    {
        if (!Disponivel || lider == null) return;
        if (!pivo.activeSelf) return;
        float dt = Time.deltaTime;

        Vector3 movimento = lider.DirecaoMovimentoAtual;
        movimento.y = 0f;
        Vector3 mira = lider.DirecaoMiraAtual;
        mira.y = 0f;
        if (mira.sqrMagnitude < 0.01f) mira = Vector3.right;
        mira.Normalize();

        Vector3 direcaoCorpo = movimento.magnitude > 0.15f
            ? movimento.normalized : mira;
        Quaternion rotacaoAlvo = Quaternion.LookRotation(
            direcaoCorpo, Vector3.up);
        if (!rotacaoCorpoInicializada)
        {
            rotacaoCorpo = rotacaoAlvo;
            rotacaoCorpoInicializada = true;
        }
        else if (dt > 0f)
        {
            rotacaoCorpo = Quaternion.RotateTowards(
                rotacaoCorpo, rotacaoAlvo, 540f * dt);
        }

        float solo = MapaTerrenoOrbit.AlturaSolo(transform.position);
        pivo.transform.position = new Vector3(
            transform.position.x, solo + 0.02f, transform.position.z);
        pivo.transform.rotation = rotacaoCorpo;
        pivo.transform.localScale = ModeloOrbit.EscalaLocalParaMundo(
            transform, rotacaoCorpo, FatorEscalaPersonagem);

        // Tronco para a mira: diferença entre para onde o corpo anda e
        // para onde mira, limitada e suavizada, dividida pela coluna.
        Vector3 frenteCorpo = rotacaoCorpo * Vector3.forward;
        float torcaoAlvo = Mathf.Clamp(
            Vector3.SignedAngle(frenteCorpo, mira, Vector3.up),
            -TorcaoMaximaTroncoGraus, TorcaoMaximaTroncoGraus);
        if (dt > 0f)
        {
            torcaoTroncoSuave = Mathf.Lerp(torcaoTroncoSuave, torcaoAlvo,
                1f - Mathf.Exp(-12f * dt));
        }
        else
        {
            torcaoTroncoSuave = torcaoAlvo;
        }
        TorcerOsso(ossoSpine, torcaoTroncoSuave * 0.30f);
        TorcerOsso(ossoChest, torcaoTroncoSuave * 0.35f);
        TorcerOsso(ossoUpperChest, torcaoTroncoSuave * 0.35f);
    }

    // Gira o osso em torno do eixo vertical do MUNDO por cima da pose do
    // clip (o eixo local do osso importado nem sempre é o "para cima").
    private static void TorcerOsso(Transform osso, float graus)
    {
        if (osso == null || Mathf.Abs(graus) < 0.01f) return;
        osso.rotation = Quaternion.AngleAxis(graus, Vector3.up) *
            osso.rotation;
    }
}
