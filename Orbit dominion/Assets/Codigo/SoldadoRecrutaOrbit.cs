using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// ============================================================================
// SoldadoRecrutaOrbit — robô azul do Tripo como o SOLDADO básico
// (Soldado Recruta, tropa id 0 — correção do Edlu em 19/12: não é
// sniper), substituindo o modelo estático antigo do soldado. Id, nome de
// arquivo, preço e atributos do catálogo NÃO mudam (save intacto): o FBX
// novo entra com o mesmo nome de sempre,
// Assets/Resources/Modelos3D/Soldados/Tropa_0_SoldadoRecruta.fbx, com a
// textura solta Texturas/Tropa_0_SoldadoRecruta_Color.jpg aplicada pelo
// ModeloOrbit.
//
// Clips do próprio FBX (revisão 19/12): "walk" (~2,3 s, andando) e
// "Full body shot of a standing character aiming a sniper rifle fo..."
// (~5,0 s, parado mirando/atirando). Não veio clip de idle separado:
// parado ele toca o clip de mira devagar (soldado em posição) e atirando
// repete o trecho final do mesmo clip, mais rápido. Playables montados
// por código, igual ao SoldadoETOrbit — sem AnimatorController no Editor.
// Sem o FBX novo (ou sem clips), quem chamou (TropaController.
// CriarVisualTropa) monta a forma primitiva.
//
// Arma: ainda NÃO existe (Edlu vai gerar depois). O encaixe já está
// pronto igual ao do ET: quando existir
// Modelos3D/Armas/Arma_0_SoldadoRecruta.fbx (+ textura
// Texturas/Arma_0_SoldadoRecruta_Color.jpg), ela entra sozinha presa
// na mão direita (osso Right_Hand), cano para a frente da tropa, e o
// tiro passa a sair da ponta dela. Sem a arma, sem erro no Console.
// ============================================================================
public class SoldadoRecrutaOrbit : MonoBehaviour
{
    // Id da tropa no catálogo (PerfilManager).
    public const int IdTropa = 0;

    // Trecho do clip de mira (~5,0 s) que repete enquanto a tropa
    // atira, em fração do clip: a parte final, já em posição de
    // tiro. Ajustar depois do teste jogando se o trecho cair fora
    // do disparo. Parado, o mesmo clip toca inteiro e devagar.
    private const float ShootInicioFracao = 0.55f;
    private const float ShootFimFracao = 0.97f;

    // ---- Ajustes da arma na mão (mexer aqui depois do teste) ----
    // Comprimento da arma em relação à altura do soldado
    // (na altura de batalha do soldado, rifle comum, não de sniper).
    private const float ArmaComprimentoRelativo = 0.62f;
    // O centro da arma fica um pouco atrás da mão, para a coronha/
    // empunhadura cair na mão e o cano sobrar para a frente (metros,
    // na escala da batalha; na vitrine acompanha o tamanho).
    private const float ArmaRecuoCentro = 0.22f;
    private const float ArmaSubidaNaMao = 0.03f;
    // Cano ao longo do +X do arquivo da arma (conferido na revisão
    // do FBX). Se no teste ela apontar para trás, trocar para false.
    private const bool ArmaCanoEhMaisX = true;
    // Giro extra (graus, em torno do eixo vertical) somado ao
    // alinhamento automático do cano com a frente da tropa. Se a
    // arma ficar de lado no teste, é aqui que corrige (90 / -90).
    private const float ArmaGiroExtraGraus = 0f;

    private TropaController tropa;   // null na vitrine da loja (idle)
    private float alturaAlvo = 1.60f;
    private Transform maoDireita;
    private GameObject suporteArma;  // vazio filho do osso da mão
    private Transform instanciaArma; // raiz importada do FBX da arma
    private Quaternion rotacaoBaseArma = Quaternion.identity;

    // Playables: mixer com parado (mira lenta), walk e atirando.
    private PlayableGraph grafo;
    private bool grafoPausadoLonge = false;
    private float proximaChecagemDistancia = 0f;
    private static Camera cameraCacheAnimacao;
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
    private float fatorAndarSuave = 0f;
    private bool estavaAtirando = false;

    public bool TemArma => suporteArma != null && instanciaArma != null;

    // Tenta montar o soldado animado (+ arma) sob o visual dado. Devolve
    // false sem deixar resto para trás se o FBX do personagem não
    // estiver no projeto ou vier sem clips — aí vale a forma
    // primitiva do TropaController.
    public static bool TentarMontar(
        GameObject visual, Color corFaccao,
        TropaController tropaDona, float alturaAlvo)
    {
        if (visual == null) return false;
        SoldadoRecrutaOrbit soldado = visual.AddComponent<SoldadoRecrutaOrbit>();
        if (soldado.Configurar(corFaccao, tropaDona, alturaAlvo))
            return true;
        Destroy(soldado);
        return false;
    }

    private bool Configurar(
        Color corFaccao, TropaController tropaDona, float altura)
    {
        tropa = tropaDona;
        alturaAlvo = altura > 0.1f ? altura : 1.60f;

        string caminho = "Modelos3D/" +
            ModeloOrbit.NomesTropaPorTipo[IdTropa];
        if (!ModeloOrbit.ExisteModelo(caminho)) return false;

        GameObject suporte = ModeloOrbit.Plugar(
            transform, caminho,
            new ModeloOrbit.Opcoes
            {
                nomeSuporte = "Modelo_SoldadoRecruta",
                tamanhoAlvo = alturaAlvo,
                usarAltura = true,
                ancoragem = ModeloOrbit.Ancoragem.Base,
                giroYGraus = ModeloOrbit.AjusteGiro.GiroTropa(IdTropa),
                aplicarTint = true,
                corTint = corFaccao,
                forcaTint = 0.30f
            });
        if (suporte == null) return false;

        if (!MontarAnimacoes(caminho, suporte))
        {
            // Sem clips não vale mostrar o soldado em pose de descanso.
            suporte.SetActive(false);
            Destroy(suporte);
            return false;
        }

        maoDireita = EncontrarMaoDireita(suporte.transform);
        AnexarArma();
        return true;
    }

    void OnDestroy()
    {
        if (grafo.IsValid()) grafo.Destroy();
    }

    // Clips são sub-assets do FBX: Resources.LoadAll no caminho real
    // do modelo traz walk + o clip de mira (mesma lógica do
    // SoldadoETOrbit). O Animator fica na raiz importada do FBX;
    // sem controller, quem toca é o grafo de Playables.
    private bool MontarAnimacoes(string caminho, GameObject suporte)
    {
        int barra = caminho.LastIndexOf('/');
        string nome = barra >= 0 ? caminho.Substring(barra + 1) : caminho;
        string[] caminhosClips =
        {
            "Modelos3D/Soldados/" + nome,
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
                // walk = andando; o clip de mira ("Full body shot of
                // a standing character aiming a sniper rifle...")
                // serve de parado (lento) e de atirando (trecho
                // final). Nomes futuros shoot/idle também valem.
                if (clipWalk == null &&
                    (nomeClip.Contains("walk") ||
                     nomeClip.Contains("caminh")))
                    clipWalk = clip;
                else if (clipShoot == null &&
                    (nomeClip.Contains("sniper") ||
                     nomeClip.Contains("aiming") ||
                     nomeClip.Contains("shoot") ||
                     nomeClip.Contains("full body")))
                    clipShoot = clip;
                else if (clipIdle == null &&
                    (nomeClip.Contains("idle") ||
                     nomeClip.Contains("agree")))
                    clipIdle = clip;
            }
        }
        if (clipWalk == null && clipShoot == null && clipIdle == null)
            return false;
        // Sem idle próprio: parado é o clip de mira devagar.
        if (clipIdle == null) clipIdle = clipShoot != null ? clipShoot : clipWalk;
        if (clipWalk == null) clipWalk = clipIdle;
        if (clipShoot == null) clipShoot = clipIdle;

        Animator animator = suporte.GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            Transform raizImportada = suporte.transform.childCount > 0
                ? suporte.transform.GetChild(0) : suporte.transform;
            animator = raizImportada.gameObject.AddComponent<Animator>();
        }
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        grafo = PlayableGraph.Create(
            "SoldadoRecruta_" + GetEntityId().GetHashCode());
        grafo.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        mixer = AnimationMixerPlayable.Create(grafo, 3);
        AnimationPlayableOutput saida = AnimationPlayableOutput.Create(
            grafo, "SoldadoRecruta", animator);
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

    // Mão direita do rig (Right_Hand no FBX do Tripo; reservas para
    // variações de nome do rig).
    private static Transform EncontrarMaoDireita(Transform raiz)
    {
        Transform mao = EncontrarOsso(raiz, "Right_Hand");
        if (mao == null) mao = EncontrarOsso(raiz, "RightHand");
        if (mao == null) mao = EncontrarOsso(raiz, "mixamorig:RightHand");
        if (mao != null || raiz == null) return mao;
        foreach (Transform filho in raiz.GetComponentsInChildren<Transform>(true))
        {
            string nome = filho.name.ToLowerInvariant();
            if (nome.Contains("right") && nome.Contains("hand") &&
                !nome.Contains("finger") && !nome.Contains("thumb"))
                return filho;
        }
        return null;
    }

    // Prende a arma na mão direita. Sem o FBX da arma (ou sem o osso
    // da mão), a tropa fica sem arma, sem erro: quando o pacote da
    // arma for extraído no projeto, ela entra sozinha.
    private void AnexarArma()
    {
        if (maoDireita == null) return;
        string caminhoArma = ModeloOrbit.CaminhoModeloArmaSoldadoRecruta();
        if (caminhoArma == null) return;

        // Suporte vazio filho do osso: a posição segue a mão; a
        // rotação/escala de mundo são reaplicadas no LateUpdate
        // (cano para a frente da tropa), sem zerar a rotação que o
        // Unity importou do FBX da arma.
        suporteArma = new GameObject("Suporte_Arma_SoldadoRecruta");
        suporteArma.transform.SetParent(maoDireita, false);
        suporteArma.transform.position = maoDireita.position;
        suporteArma.transform.rotation = Quaternion.identity;
        suporteArma.transform.localScale = ModeloOrbit.EscalaLocalParaMundo(
            maoDireita, Quaternion.identity, 1f);
        rotacaoBaseArma = Quaternion.identity;

        GameObject suporteModelo = ModeloOrbit.Plugar(
            suporteArma.transform, caminhoArma,
            new ModeloOrbit.Opcoes
            {
                nomeSuporte = "Modelo_Arma_SoldadoRecruta",
                tamanhoAlvo = alturaAlvo * ArmaComprimentoRelativo,
                usarAltura = false,
                ancoragem = ModeloOrbit.Ancoragem.Centro,
                giroYGraus = 0f
            });
        if (suporteModelo == null)
        {
            Destroy(suporteArma);
            suporteArma = null;
            return;
        }
        instanciaArma = suporteModelo.transform.childCount > 0
            ? suporteModelo.transform.GetChild(0)
            : suporteModelo.transform;
    }

    // Frente da tropa (para onde ela mira/marcha). Na vitrine, a
    // frente do visual.
    private Vector3 Frente()
    {
        Vector3 frente = tropa != null
            ? tropa.transform.forward : transform.forward;
        frente.y = 0f;
        if (frente.sqrMagnitude < 0.0001f) frente = Vector3.forward;
        return frente.normalized;
    }

    // Ponta do cano no mundo (origem do projétil). Sem arma, o peito.
    public Vector3 PosicaoBocaArma()
    {
        Vector3 frente = Frente();
        if (TemArma && maoDireita != null)
        {
            float comprimento = alturaAlvo * ArmaComprimentoRelativo;
            return maoDireita.position
                + frente * (comprimento * 0.55f)
                + Vector3.up * ArmaSubidaNaMao;
        }
        return transform.position
            + Vector3.up * (alturaAlvo * 0.62f)
            + frente * 0.3f;
    }

    void Update()
    {
        if (!grafo.IsValid()) return;
        // Longe demais da câmera para estar na tela (margem além
        // da borda visível no zoom máximo, ~81 m): pausa o grafo
        // de animação em vez de avaliar clips/ossos de soldados
        // que ninguém vê (creeps do outro lado do mapa). Checagem
        // a cada 0,25 s; ao voltar, retoma de onde parou. O tiro
        // continua saindo da mão (osso segue a raiz da tropa).
        if (Time.time >= proximaChecagemDistancia)
        {
            proximaChecagemDistancia = Time.time + 0.25f;
            if (cameraCacheAnimacao == null)
                cameraCacheAnimacao = Camera.main;
            bool longe = false;
            if (cameraCacheAnimacao != null && tropa != null)
            {
                Vector3 cam = cameraCacheAnimacao.transform.position;
                float dx = tropa.posicaoCache.x - cam.x;
                float dz = tropa.posicaoCache.z - cam.z;
                longe = dx * dx + dz * dz > 95f * 95f;
            }
            if (longe && !grafoPausadoLonge)
            {
                grafoPausadoLonge = true;
                grafo.Stop();
            }
            else if (!longe && grafoPausadoLonge)
            {
                grafoPausadoLonge = false;
                grafo.Play();
            }
        }
        if (grafoPausadoLonge) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // Estado da tropa: andando (intensidade do passo), atirando
        // (tiro recente; a cadência é 1,5 s, então 1,1 s mantém a
        // mira entre um tiro e outro) ou parada (mirando devagar).
        // Na vitrine (sem tropa) fica mirando devagar.
        bool andando = tropa != null && !tropa.sendoCarregada &&
            tropa.IntensidadeAndarVisual > 0.25f;
        fatorAndarSuave = Mathf.Lerp(fatorAndarSuave,
            andando ? 1f : 0f, 1f - Mathf.Exp(-9f * dt));

        bool atirando = tropa != null && !tropa.sendoCarregada &&
            tropa.SegundosDesdeUltimoTiro < 0.85f;
        if (atirando && !estavaAtirando && clipShoot != null)
        {
            // Entra direto no trecho final do clip de mira, já em
            // posição de tiro, sem refazer a mira a cada disparo.
            tocadorShoot.SetTime(
                clipShoot.length * ShootInicioFracao);
        }
        estavaAtirando = atirando;

        // Shoot manda (a tropa para para atirar); o resto divide
        // entre andar e parado.
        float alvoShoot = atirando ? 0.90f : 0f;
        float resto = 1f - alvoShoot;
        float suavizar = 1f - Mathf.Exp(-11f * dt);
        pesoShoot = Mathf.Lerp(pesoShoot, alvoShoot, suavizar);
        pesoWalk = Mathf.Lerp(pesoWalk, resto * fatorAndarSuave, suavizar);
        pesoIdle = Mathf.Max(0f, 1f - pesoShoot - pesoWalk);
        mixer.SetInputWeight(0, pesoIdle);
        mixer.SetInputWeight(1, pesoWalk);
        mixer.SetInputWeight(2, pesoShoot);

        // Velocidade do walk acompanha a velocidade da tropa.
        float velocidadeChao = tropa != null
            ? tropa.velocidade * tropa.IntensidadeAndarVisual : 0f;
        tocadorWalk.SetSpeed(
            Mathf.Clamp(velocidadeChao / 3.2f, 0.7f, 2.2f));
        tocadorIdle.SetSpeed(0.35f);
        tocadorShoot.SetSpeed(1.5f);

        // Loop manual dos clips (o import do FBX pode vir sem loop).
        RepetirClip(tocadorIdle, clipIdle);
        RepetirClip(tocadorWalk, clipWalk);
        if (clipShoot != null && tocadorShoot.GetTime() >=
            clipShoot.length * ShootFimFracao)
        {
            tocadorShoot.SetTime(
                clipShoot.length * ShootInicioFracao);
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

    // Depois da animação (o osso da mão já se moveu): assenta a arma
    // na mão com o cano apontado para a frente da tropa. Só gira em
    // torno do eixo vertical — a altura/inclinação natural da mão no
    // clip fica como está, e a rotação importada do FBX não é zerada
    // (a correção é medida no eixo real do cano, +X do arquivo).
    void LateUpdate()
    {
        if (!TemArma || maoDireita == null) return;

        Vector3 frente = Frente();
        float escala = alturaAlvo / 1.60f;

        suporteArma.transform.rotation = rotacaoBaseArma;
        suporteArma.transform.localScale = ModeloOrbit.EscalaLocalParaMundo(
            maoDireita, rotacaoBaseArma, 1f);
        suporteArma.transform.position = maoDireita.position
            - frente * (ArmaRecuoCentro * escala)
            + Vector3.up * (ArmaSubidaNaMao * escala);

        Vector3 dirCano = instanciaArma.TransformDirection(
            ArmaCanoEhMaisX ? Vector3.right : Vector3.left);
        dirCano.y = 0f;
        if (dirCano.sqrMagnitude > 0.0001f)
        {
            float giro = Vector3.SignedAngle(
                dirCano.normalized, frente, Vector3.up)
                + ArmaGiroExtraGraus;
            suporteArma.transform.rotation =
                Quaternion.AngleAxis(giro, Vector3.up) * rotacaoBaseArma;
            suporteArma.transform.localScale =
                ModeloOrbit.EscalaLocalParaMundo(
                    maoDireita, suporteArma.transform.rotation, 1f);
            // Reassenta a posição: trocar a rotação do suporte não
            // pode arrastar a arma para longe da mão.
            suporteArma.transform.position = maoDireita.position
                - frente * (ArmaRecuoCentro * escala)
                + Vector3.up * (ArmaSubidaNaMao * escala);
        }
    }
}
