using System;
using UnityEngine;

// ============================================================================
// EfeitosOrbit — efeitos visuais por código do Orbit Dominion (sem assets).
//
// Partículas geradas por código: rastro do motor, explosões, fumaça de dano,
// faíscas de impacto, anel de captura, flash de impacto e poeira de
// pouso/decolagem. Tudo com limite de quantidade para não pesar e
// respeitando as opções de acessibilidade (reduzir clarões) e a qualidade
// gráfica escolhida nas Opções.
// ============================================================================
public static class EfeitosOrbit
{
    // Limite de sistemas de partículas temporários vivos ao mesmo tempo.
    private const int MaxSistemasTemporarios = 48;
    private static int sistemasTemporariosVivos = 0;

    // Flash vermelho na tela ao o jogador tomar dano (o HUD de batalha lê).
    private static float flashTelaAteQuando = 0f;
    private static float flashTelaInicio = 0f;
    private static float flashTelaForca = 0f;

    public static void FlashTelaDano(float forca = 1f)
    {
        OpcoesOrbit.GarantirCarregado();
        float agora = Time.unscaledTime;
        if (agora - flashTelaInicio < 0.12f) return; // não empilha a cada tiro
        flashTelaInicio = agora;
        flashTelaAteQuando = agora + 0.38f;
        flashTelaForca = Mathf.Clamp01(forca) * OpcoesOrbit.FatorClaroes;
    }

    // 0 = sem flash; sobe rápido e some suave. O HUD desenha a vinheta.
    public static float FlashTelaAlpha
    {
        get
        {
            float agora = Time.unscaledTime;
            if (agora >= flashTelaAteQuando) return 0f;
            float restante = (flashTelaAteQuando - agora) / 0.38f;
            return flashTelaForca * restante * restante;
        }
    }

    public static void LimparFlashTela()
    {
        flashTelaAteQuando = 0f;
        flashTelaForca = 0f;
    }

    // Fator de quantidade de partículas conforme a qualidade gráfica.
    private static float FatorQuantidade
    {
        get
        {
            OpcoesOrbit.GarantirCarregado();
            if (OpcoesOrbit.qualidadeGrafica <= 0) return 0.45f;
            if (OpcoesOrbit.qualidadeGrafica == 1) return 0.75f;
            return 1f;
        }
    }

    private static int Qtd(int baseQuantidade)
    {
        return Mathf.Max(2, Mathf.RoundToInt(baseQuantidade * FatorQuantidade));
    }

    // ------------------------------------------------------------------ explosões
    // Explosão comum (morte de tropa/guarda). escala 1 = tropa, 2+ = base.
    public static void Explosao(Vector3 posicao, float escala = 1f, Color? corChama = null)
    {
        Color chama = corChama ?? new Color(1f, 0.55f, 0.15f);
        OpcoesOrbit.GarantirCarregado();
        float brilho = OpcoesOrbit.FatorClaroes;

        // Chamas + faíscas voando
        CriarBurst(posicao, new ConfigBurst
        {
            quantidade = Qtd(Mathf.RoundToInt(26f * escala)),
            duracaoVida = 0.55f * Mathf.Sqrt(escala),
            velocidade = 5.5f * escala,
            tamanho = 0.42f * escala,
            corInicio = new Color(chama.r, chama.g, chama.b, 0.95f * brilho + 0.25f),
            corFim = new Color(0.85f, 0.20f, 0.05f, 0f),
            gravidade = -0.15f,
            raioEmissao = 0.35f * escala
        });

        // Fumaça escura subindo
        CriarBurst(posicao + Vector3.up * 0.3f * escala, new ConfigBurst
        {
            quantidade = Qtd(Mathf.RoundToInt(14f * escala)),
            duracaoVida = 1.15f * Mathf.Sqrt(escala),
            velocidade = 1.6f * escala,
            tamanho = 0.75f * escala,
            corInicio = new Color(0.16f, 0.15f, 0.15f, 0.55f),
            corFim = new Color(0.25f, 0.24f, 0.24f, 0f),
            gravidade = -0.55f,
            raioEmissao = 0.45f * escala,
            crescer = 2.2f
        });

        FlashImpacto(posicao, chama, 1.6f * escala);
    }

    // Explosão grande (base central destruída, líder abatido).
    public static void ExplosaoGrande(Vector3 posicao, Color? corChama = null)
    {
        Explosao(posicao, 2.6f, corChama);
        AnelCaptura(posicao, corChama ?? new Color(1f, 0.55f, 0.15f), 9f);
        Poeira(new Vector3(posicao.x, MapaTerrenoOrbit.AlturaSolo(posicao), posicao.z), 2.2f);
    }

    private static float ultimoFaiscas = -1f;

    // Faíscas ao um tiro acertar (e clarãozinho na boca do canhão).
    // Com limite de frequência: tiroteio pesado não vira nuvem de sistemas.
    public static void Faiscas(Vector3 posicao, Color cor, int quantidade = 9)
    {
        if (Time.time - ultimoFaiscas < 0.035f) return;
        ultimoFaiscas = Time.time;
        CriarBurst(posicao, new ConfigBurst
        {
            quantidade = Qtd(quantidade),
            duracaoVida = 0.32f,
            velocidade = 4.2f,
            tamanho = 0.13f,
            corInicio = new Color(cor.r, cor.g, cor.b, 1f),
            corFim = new Color(1f, 0.85f, 0.35f, 0f),
            gravidade = 0.9f,
            raioEmissao = 0.12f
        });
    }

    // Poeira ao pousar/decolar (e em explosões grandes).
    public static void Poeira(Vector3 posicaoSolo, float escala = 1f)
    {
        CriarBurst(posicaoSolo + Vector3.up * 0.25f, new ConfigBurst
        {
            quantidade = Qtd(Mathf.RoundToInt(22f * escala)),
            duracaoVida = 0.85f,
            velocidade = 3.4f * escala,
            tamanho = 0.55f * escala,
            corInicio = new Color(0.72f, 0.66f, 0.55f, 0.42f),
            corFim = new Color(0.72f, 0.66f, 0.55f, 0f),
            gravidade = -0.08f,
            raioEmissao = 0.9f * escala,
            achatarVertical = 0.25f,
            crescer = 1.9f
        });
    }

    // Flash de impacto: esfera de luz que expande e some (respeita clarões).
    public static void FlashImpacto(Vector3 posicao, Color cor, float raio = 1.2f)
    {
        OpcoesOrbit.GarantirCarregado();
        float alfa = 0.55f * OpcoesOrbit.FatorClaroes;
        if (alfa <= 0.02f) return;

        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = "Efeito_FlashImpacto";
        UnityEngine.Object.Destroy(obj.GetComponent<Collider>());
        obj.transform.position = posicao;
        obj.transform.localScale = Vector3.one * raio * 0.35f;

        MeshRenderer mr = obj.GetComponent<MeshRenderer>();
        mr.sharedMaterial = ModeloOrbit.MaterialTransparente(
            new Color(cor.r, cor.g, cor.b, alfa));
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        EfeitoExpansao expansao = obj.AddComponent<EfeitoExpansao>();
        expansao.tamanhoFinal = raio * 2f;
        expansao.duracao = 0.22f;
        expansao.alfaInicial = alfa;
        expansao.corBase = cor;
    }

    // Anel expandindo no chão ao dominar uma casinha (ou explosão grande).
    public static void AnelCaptura(Vector3 posicao, Color cor, float raioFinal = 7f)
    {
        float y = MapaTerrenoOrbit.AlturaSolo(posicao) + 0.22f;
        GameObject obj = new GameObject("Efeito_AnelCaptura");
        obj.transform.position = new Vector3(posicao.x, y, posicao.z);
        obj.transform.localScale = Vector3.one * 0.6f;

        MeshFilter filtro = obj.AddComponent<MeshFilter>();
        filtro.sharedMesh = MalhaAnel();
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        OpcoesOrbit.GarantirCarregado();
        float alfa = 0.85f * (0.45f + 0.55f * OpcoesOrbit.FatorClaroes);
        mr.sharedMaterial = ModeloOrbit.MaterialTransparente(
            new Color(cor.r, cor.g, cor.b, alfa));
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        EfeitoExpansao expansao = obj.AddComponent<EfeitoExpansao>();
        expansao.tamanhoFinal = raioFinal * 2f;
        expansao.duracao = 0.65f;
        expansao.alfaInicial = alfa;
        expansao.corBase = cor;
        expansao.soHorizontal = true;
    }

    private static Mesh malhaAnel;

    // Anel plano (rosquinha achatada) de raio externo 0,5, no plano XZ.
    private static Mesh MalhaAnel()
    {
        if (malhaAnel != null) return malhaAnel;
        const int lados = 40;
        const float raioExterno = 0.5f;
        const float raioInterno = 0.40f;
        Vector3[] vertices = new Vector3[lados * 2];
        int[] triangulos = new int[lados * 6];
        for (int i = 0; i < lados; i++)
        {
            float angulo = i / (float)lados * Mathf.PI * 2f;
            float cos = Mathf.Cos(angulo);
            float sin = Mathf.Sin(angulo);
            vertices[i * 2] = new Vector3(cos * raioInterno, 0f, sin * raioInterno);
            vertices[i * 2 + 1] = new Vector3(cos * raioExterno, 0f, sin * raioExterno);
            int proximo = ((i + 1) % lados) * 2;
            int t = i * 6;
            triangulos[t] = i * 2;
            triangulos[t + 1] = proximo;
            triangulos[t + 2] = i * 2 + 1;
            triangulos[t + 3] = i * 2 + 1;
            triangulos[t + 4] = proximo;
            triangulos[t + 5] = proximo + 1;
        }
        malhaAnel = new Mesh { name = "Anel_Orbit" };
        malhaAnel.vertices = vertices;
        malhaAnel.triangles = triangulos;
        malhaAnel.RecalculateNormals();
        malhaAnel.RecalculateBounds();
        return malhaAnel;
    }

    // ------------------------------------------------- efeitos contínuos (anexados)
    // Rastro do motor da nave (jogador e inimigo) + brilho do motor.
    public static void GarantirRastroMotor(
        GameObject dono, Func<bool> estaVoando, Func<bool> estaMorto, Color cor)
    {
        if (dono == null || dono.GetComponent<RastroMotorOrbit>() != null) return;
        RastroMotorOrbit rastro = dono.AddComponent<RastroMotorOrbit>();
        rastro.Inicializar(estaVoando, estaMorto, cor);
    }

    // Fumaça contínua quando a vida está baixa (< 30%).
    // percentualVida: função que devolve 0..1. offsetLocal: de onde sai a fumaça.
    public static void GarantirFumacaDano(
        GameObject dono, Func<float> percentualVida, Vector3 offsetLocal, float escala = 1f)
    {
        if (dono == null || dono.GetComponent<FumacaDanoOrbit>() != null) return;
        FumacaDanoOrbit fumaca = dono.AddComponent<FumacaDanoOrbit>();
        fumaca.Inicializar(percentualVida, offsetLocal, escala);
    }

    // ------------------------------------------------------------- partículas base
    private class ConfigBurst
    {
        public int quantidade = 16;
        public float duracaoVida = 0.6f;
        public float velocidade = 4f;
        public float tamanho = 0.35f;
        public Color corInicio = Color.white;
        public Color corFim = new Color(1f, 1f, 1f, 0f);
        public float gravidade = 0f;          // positivo cai, negativo sobe
        public float raioEmissao = 0.3f;
        public float achatarVertical = 1f;    // <1 espalha mais na horizontal
        public float crescer = 1f;            // tamanho final / inicial
    }

    private static void CriarBurst(Vector3 posicao, ConfigBurst cfg)
    {
        if (sistemasTemporariosVivos >= MaxSistemasTemporarios) return;

        GameObject obj = new GameObject("Efeito_Particulas");
        obj.transform.position = posicao;
        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        ConfigurarSistema(ps, cfg.corInicio, cfg.corFim, cfg.duracaoVida,
                          cfg.tamanho, cfg.gravidade, cfg.crescer);
        ParticleSystem.MainModule main = ps.main;
        main.loop = false;
        main.duration = 0.12f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(cfg.velocidade * 0.45f, cfg.velocidade);
        main.maxParticles = Mathf.Max(8, cfg.quantidade * 2);

        ParticleSystem.EmissionModule emissao = ps.emission;
        emissao.rateOverTime = 0f;
        emissao.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)cfg.quantidade) });

        ParticleSystem.ShapeModule forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = cfg.raioEmissao;
        forma.scale = new Vector3(1f, cfg.achatarVertical, 1f);

        sistemasTemporariosVivos++;
        float tempoTotal = 0.15f + cfg.duracaoVida + 0.1f;
        EfeitoAutoDestruir auto = obj.AddComponent<EfeitoAutoDestruir>();
        auto.tempoRestante = tempoTotal;
        auto.aoDestruir = () => sistemasTemporariosVivos =
            Mathf.Max(0, sistemasTemporariosVivos - 1);
        ps.Play();
    }

    // Configuração comum dos sistemas (burst e contínuos).
    internal static void ConfigurarSistema(
        ParticleSystem ps, Color corInicio, Color corFim,
        float duracaoVida, float tamanho, float gravidade, float crescer = 1f)
    {
        // AddComponent<ParticleSystem> já nasce tocando (playOnAwake padrão):
        // sem parar antes, mudar duration/loop gera o erro
        // "Setting the duration while system is still playing" no Console.
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(duracaoVida * 0.65f, duracaoVida);
        main.startSize = new ParticleSystem.MinMaxCurve(tamanho * 0.7f, tamanho * 1.25f);
        main.startColor = corInicio;
        main.gravityModifier = gravidade;
        main.maxParticles = 220;

        // Cor ao longo da vida: da cor inicial até sumir.
        ParticleSystem.ColorOverLifetimeModule corVida = ps.colorOverLifetime;
        corVida.enabled = true;
        Gradient gradiente = new Gradient();
        gradiente.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(corInicio.r, corInicio.g, corInicio.b), 0f),
                new GradientColorKey(new Color(corFim.r, corFim.g, corFim.b), 1f)
            },
            new[]
            {
                new GradientAlphaKey(corInicio.a, 0f),
                new GradientAlphaKey(corInicio.a, 0.55f),
                new GradientAlphaKey(corFim.a, 1f)
            });
        corVida.color = new ParticleSystem.MinMaxGradient(gradiente);

        if (Mathf.Abs(crescer - 1f) > 0.01f)
        {
            ParticleSystem.SizeOverLifetimeModule tamanhoVida = ps.sizeOverLifetime;
            tamanhoVida.enabled = true;
            AnimationCurve curva = new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(1f, crescer));
            tamanhoVida.size = new ParticleSystem.MinMaxCurve(1f, curva);
        }

        ParticleSystemRenderer renderizador = ps.GetComponent<ParticleSystemRenderer>();
        if (renderizador != null)
        {
            renderizador.material = MaterialParticula();
            renderizador.renderMode = ParticleSystemRenderMode.Billboard;
            renderizador.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderizador.receiveShadows = false;
        }
    }

    private static Material materialParticula;

    private static Material MaterialParticula()
    {
        if (materialParticula != null) return materialParticula;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        materialParticula = new Material(shader)
        {
            name = "Material_Particulas_Orbit",
            mainTexture = TexturaCirculoSuave()
        };
        return materialParticula;
    }

    private static Texture2D texturaCirculo;

    // Bolinha macia desenhada por código (sem asset de textura).
    private static Texture2D TexturaCirculoSuave()
    {
        if (texturaCirculo != null) return texturaCirculo;
        const int tamanho = 64;
        texturaCirculo = new Texture2D(tamanho, tamanho, TextureFormat.RGBA32, false);
        texturaCirculo.name = "CirculoSuave_Orbit";
        for (int y = 0; y < tamanho; y++)
        {
            for (int x = 0; x < tamanho; x++)
            {
                float dx = (x / (float)(tamanho - 1)) * 2f - 1f;
                float dy = (y / (float)(tamanho - 1)) * 2f - 1f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alfa = Mathf.Clamp01(1f - dist);
                alfa = alfa * alfa * (3f - 2f * alfa);
                texturaCirculo.SetPixel(x, y, new Color(1f, 1f, 1f, alfa));
            }
        }
        texturaCirculo.Apply();
        return texturaCirculo;
    }
}

// Expande e some (flash de impacto e anel de captura).
public class EfeitoExpansao : MonoBehaviour
{
    public float tamanhoFinal = 3f;
    public float duracao = 0.3f;
    public float alfaInicial = 0.6f;
    public Color corBase = Color.white;
    public bool soHorizontal = false;

    private float tempo = 0f;
    private float tamanhoInicial;
    private MeshRenderer renderizador;

    void Start()
    {
        tamanhoInicial = transform.localScale.x;
        renderizador = GetComponent<MeshRenderer>();
        if (renderizador != null)
        {
            // Material próprio: o alfa muda a cada quadro sem sujar o cache.
            renderizador.material = new Material(renderizador.sharedMaterial);
        }
    }

    void Update()
    {
        tempo += Time.deltaTime;
        float t = duracao > 0f ? Mathf.Clamp01(tempo / duracao) : 1f;
        float suave = 1f - (1f - t) * (1f - t);
        float tamanho = Mathf.Lerp(tamanhoInicial, tamanhoFinal, suave);
        transform.localScale = soHorizontal
            ? new Vector3(tamanho, 1f, tamanho)
            : Vector3.one * tamanho;

        if (renderizador != null)
        {
            float alfa = alfaInicial * (1f - t);
            renderizador.material.color =
                new Color(corBase.r, corBase.g, corBase.b, alfa);
        }

        if (t >= 1f)
            Destroy(gameObject);
    }
}

// Destrói o objeto de efeito depois do tempo (e avisa o contador de limite).
public class EfeitoAutoDestruir : MonoBehaviour
{
    public float tempoRestante = 1f;
    public Action aoDestruir;

    void Update()
    {
        tempoRestante -= Time.deltaTime;
        if (tempoRestante <= 0f)
        {
            if (aoDestruir != null) aoDestruir();
            Destroy(gameObject);
        }
    }
}

// Rastro do motor + brilho pulsante atrás da nave, só enquanto voa.
public class RastroMotorOrbit : MonoBehaviour
{
    private Func<bool> estaVoando;
    private Func<bool> estaMorto;
    private Color cor;
    private ParticleSystem particulas;
    private GameObject brilhoMotor;
    private float fasePulso;

    public void Inicializar(Func<bool> voando, Func<bool> morto, Color corRastro)
    {
        estaVoando = voando;
        estaMorto = morto;
        cor = corRastro;

        GameObject emissor = new GameObject("Efeito_RastroMotor");
        emissor.transform.SetParent(transform, false);
        emissor.transform.localPosition = new Vector3(0f, -0.05f, -1.25f);

        particulas = emissor.AddComponent<ParticleSystem>();
        EfeitosOrbit.ConfigurarSistema(
            particulas,
            new Color(cor.r, cor.g, cor.b, 0.75f),
            new Color(cor.r, cor.g, cor.b, 0f),
            0.5f, 0.34f, 0f, 2.4f);

        ParticleSystem.MainModule main = particulas.main;
        main.loop = true;
        main.duration = 1f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
        main.maxParticles = 90;

        ParticleSystem.EmissionModule emissao = particulas.emission;
        emissao.rateOverTime = 0f;

        ParticleSystem.ShapeModule forma = particulas.shape;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 0.16f;

        // Brilho do motor (esfera emissiva pulsante na traseira).
        brilhoMotor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        brilhoMotor.name = "Efeito_BrilhoMotor";
        Destroy(brilhoMotor.GetComponent<Collider>());
        brilhoMotor.transform.SetParent(transform, false);
        brilhoMotor.transform.localPosition = new Vector3(0f, -0.05f, -1.3f);
        brilhoMotor.transform.localScale = Vector3.one * 0.42f;
        MeshRenderer mr = brilhoMotor.GetComponent<MeshRenderer>();
        mr.sharedMaterial = ModeloOrbit.MaterialEmissivo(cor, 2.0f);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        particulas.Play();
    }

    void Update()
    {
        bool ativo = estaVoando != null && estaVoando() &&
                     (estaMorto == null || !estaMorto()) &&
                     GameManager.Instance != null && GameManager.Instance.JogoEstaAtivo();

        if (particulas != null)
        {
            ParticleSystem.EmissionModule emissao = particulas.emission;
            OpcoesOrbit.GarantirCarregado();
            float taxa = OpcoesOrbit.qualidadeGrafica <= 0 ? 18f : 34f;
            emissao.rateOverTime = ativo ? taxa : 0f;

            // As partículas ficam para trás no mundo (velocidade contrária
            // ao bico da nave), formando o rastro.
            ParticleSystem.VelocityOverLifetimeModule velocidade =
                particulas.velocityOverLifetime;
            velocidade.enabled = true;
            velocidade.space = ParticleSystemSimulationSpace.World;
            Vector3 paraTras = -transform.forward * 3.2f;
            velocidade.x = paraTras.x;
            velocidade.y = paraTras.y;
            velocidade.z = paraTras.z;
        }

        if (brilhoMotor != null)
        {
            if (brilhoMotor.activeSelf != ativo)
                brilhoMotor.SetActive(ativo);
            if (ativo)
            {
                fasePulso += Time.deltaTime * 14f;
                float pulso = 0.40f + 0.09f * Mathf.Sin(fasePulso);
                brilhoMotor.transform.localScale = Vector3.one * pulso;
            }
        }
    }
}

// Fumaça escura contínua quando a vida cai abaixo de 30% (líder e bases).
public class FumacaDanoOrbit : MonoBehaviour
{
    private Func<float> percentualVida;
    private ParticleSystem particulas;
    private float escala = 1f;

    public void Inicializar(Func<float> percentual, Vector3 offsetLocal, float escalaFumaca)
    {
        percentualVida = percentual;
        escala = Mathf.Max(0.3f, escalaFumaca);

        GameObject emissor = new GameObject("Efeito_FumacaDano");
        emissor.transform.SetParent(transform, false);
        emissor.transform.localPosition = offsetLocal;

        particulas = emissor.AddComponent<ParticleSystem>();
        EfeitosOrbit.ConfigurarSistema(
            particulas,
            new Color(0.14f, 0.13f, 0.13f, 0.55f),
            new Color(0.30f, 0.29f, 0.29f, 0f),
            1.5f, 0.55f * escala, -0.65f, 2.6f);

        ParticleSystem.MainModule main = particulas.main;
        main.loop = true;
        main.duration = 1f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f * escala, 1.5f * escala);
        main.maxParticles = 70;

        ParticleSystem.EmissionModule emissao = particulas.emission;
        emissao.rateOverTime = 0f;

        ParticleSystem.ShapeModule forma = particulas.shape;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 0.35f * escala;

        particulas.Play();
    }

    void Update()
    {
        if (particulas == null || percentualVida == null) return;
        float pct = Mathf.Clamp01(percentualVida());
        bool partidaAtiva = GameManager.Instance != null && GameManager.Instance.JogoEstaAtivo();

        ParticleSystem.EmissionModule emissao = particulas.emission;
        if (!partidaAtiva || pct >= 0.30f || pct <= 0f)
        {
            emissao.rateOverTime = 0f;
            return;
        }

        // Quanto menor a vida, mais fumaça (e umas brasas de vez em quando).
        float intensidade = 1f - (pct / 0.30f);
        OpcoesOrbit.GarantirCarregado();
        float taxaBase = OpcoesOrbit.qualidadeGrafica <= 0 ? 7f : 14f;
        emissao.rateOverTime = taxaBase * (0.35f + intensidade);
    }
}
