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
        return Mathf.Lerp(Mathf.Lerp(h00, h10, fx), Mathf.Lerp(h01, h11, fx), fz);
    }

    public static void Limpar()
    {
        if (raizAtual != null)
            Destroy(raizAtual);
        raizAtual = null;
        gradeAlturas = null;
    }

    // Gera o mapa inteiro e devolve o objeto raiz (para o GameManager limpar depois).
    public static GameObject Gerar(
        int indiceMapa, string nomeMapa, Vector2 tamanhoMapa,
        float alturaMorros, int semente, int quantidadeDecoracoes, float larguraEstrada,
        bool gerarDecoracoes, GameObject[] modelosExclusivos, Vector2 escalaMinMaxObjetos,
        Color corTonalidade, List<Vector3> posicoesCasinhas)
    {
        Limpar();

        GameObject raiz = new GameObject("MapaEditavel_" + nomeMapa);
        raizAtual = raiz;

        MapaTerrenoOrbit parametros = raiz.AddComponent<MapaTerrenoOrbit>();
        parametros.indiceMapa = indiceMapa;
        parametros.nomeMapa = nomeMapa;
        parametros.tamanhoMapa = tamanhoMapa;
        parametros.alturaMorros = alturaMorros;
        parametros.semente = semente;
        parametros.quantidadeDecoracoes = quantidadeDecoracoes;
        parametros.larguraEstrada = larguraEstrada;
        parametros.gerarDecoracoes = gerarDecoracoes;
        parametros.posicoesCasinhas = new List<Vector3>(posicoesCasinhas);

        // Estrada = rede ligando as casinhas (cada uma à vizinha mais próxima,
        // garantindo que todas fiquem conectadas).
        List<Vector2[]> trechosEstrada = MontarTrechosEstrada(posicoesCasinhas);

        // 1) Relevo com morros
        GameObject grupoRelevo = CriarGrupo(raiz.transform, "01_Relevo");
        GerarRelevo(grupoRelevo.transform, indiceMapa, tamanhoMapa, alturaMorros, semente,
                    larguraEstrada, corTonalidade, posicoesCasinhas, trechosEstrada);

        // 2) Estradas sobre o relevo
        GameObject grupoEstradas = CriarGrupo(raiz.transform, "02_Estradas");
        GerarEstradas(grupoEstradas.transform, indiceMapa, larguraEstrada, trechosEstrada);

        // 3) Marcadores das casinhas
        GameObject grupoCasinhas = CriarGrupo(raiz.transform, "03_Casinhas");
        GerarMarcadoresCasinhas(grupoCasinhas.transform, posicoesCasinhas);

        // 4) Decorações do bioma (ou modelos exclusivos, se o mapa tiver)
        if (gerarDecoracoes && quantidadeDecoracoes > 0)
        {
            GameObject grupoDecoracoes = CriarGrupo(raiz.transform, "04_Decoracoes");
            GerarDecoracoes(grupoDecoracoes.transform, indiceMapa, tamanhoMapa, semente,
                            quantidadeDecoracoes, larguraEstrada, modelosExclusivos,
                            escalaMinMaxObjetos, posicoesCasinhas, trechosEstrada);
        }

        // 5) Céu: nuvens 3D se movendo devagar (menos na Lua/Cratera)
        GameObject grupoCeu = CriarGrupo(raiz.transform, "05_Ceu");
        GerarNuvens(grupoCeu.transform, indiceMapa, tamanhoMapa, semente);

        return raiz;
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
                intensidadeSol = 1.35f;
                forcaSombra = 0.85f;
                anguloSol = new Vector3(64f, -18f, 0f);
                corNeblina = new Color(0.92f, 0.78f, 0.55f);
                neblinaInicio = 95f;
                neblinaFim = 230f;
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
                intensidadeSol = 1.25f;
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
                ambienteCeu = new Color(0.20f, 0.24f, 0.34f);
                ambienteMeio = new Color(0.30f, 0.34f, 0.44f);
                ambienteChao = new Color(0.16f, 0.18f, 0.24f);
                break;
            case 3: // Pântano: luz esverdeada difusa, névoa baixa por perto
                corSol = new Color(0.82f, 0.95f, 0.78f);
                intensidadeSol = 0.95f;
                forcaSombra = 0.55f;
                anguloSol = new Vector3(44f, -30f, 0f);
                corNeblina = new Color(0.42f, 0.55f, 0.42f);
                neblinaInicio = 42f;
                neblinaFim = 150f;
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
                intensidadeSol = 1.10f;
                forcaSombra = 0.80f;
                anguloSol = new Vector3(30f, -125f, 0f);
                corNeblina = new Color(0.45f, 0.30f, 0.26f);
                neblinaInicio = 60f;
                neblinaFim = 190f;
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
                corSol = new Color(1f, 0.97f, 0.88f);
                intensidadeSol = 1.20f;
                forcaSombra = 0.75f;
                anguloSol = new Vector3(52f, -38f, 0f);
                corNeblina = new Color(0.72f, 0.84f, 0.95f);
                neblinaInicio = 110f;
                neblinaFim = 260f;
                corCeuTopo = new Color(0.36f, 0.58f, 0.92f);
                corHorizonte = new Color(0.78f, 0.86f, 0.92f);
                exposicaoCeu = 1.12f;
                espessuraAtmosfera = 0.90f;
                tamanhoSolCeu = 0.045f;
                ambienteCeu = new Color(0.45f, 0.58f, 0.72f);
                ambienteMeio = new Color(0.48f, 0.54f, 0.50f);
                ambienteChao = new Color(0.30f, 0.36f, 0.26f);
                break;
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
            materialCeuBioma.SetFloat("_SunSizeConvergence", 6f);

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
        sol.shadowBias = 0.04f;
        sol.shadowNormalBias = 0.35f;
        sol.shadowNearPlane = 0.2f;

        switch (qualidade)
        {
            case 0: // Baixa: sombra leve, alcance curto
                sol.shadowCustomResolution = 1024;
                sol.shadowRadius = 2f;
                QualitySettings.shadowResolution = ShadowResolution.Low;
                QualitySettings.shadowDistance = 95f;
                QualitySettings.shadowCascades = 2;
                QualitySettings.shadowNearPlaneOffset = 2f;
                break;
            case 2: // Alta: sombra nítida até longe
                sol.shadowCustomResolution = 4096;
                sol.shadowRadius = 4f;
                QualitySettings.shadowResolution = ShadowResolution.High;
                QualitySettings.shadowDistance = 195f;
                QualitySettings.shadowCascades = 4;
                QualitySettings.shadowNearPlaneOffset = 3f;
                break;
            default: // Média
                sol.shadowCustomResolution = 2048;
                sol.shadowRadius = 3f;
                QualitySettings.shadowResolution = ShadowResolution.Medium;
                QualitySettings.shadowDistance = 145f;
                QualitySettings.shadowCascades = 2;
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
                corNuvem = new Color(0.32f, 0.28f, 0.28f, 0.50f);
                alturaBase = 34f;
                vento = new Vector2(1f, 0.45f);
                velocidadeVento = 1.15f;
                break;
            case 3: // Pântano: névoa baixa e espessa, quase parada
                quantidade = 12;
                corNuvem = new Color(0.78f, 0.86f, 0.78f, 0.34f);
                alturaBase = 22f;
                vento = new Vector2(1f, 0.10f);
                velocidadeVento = 0.45f;
                break;
            case 1: // Deserto: nuvens altas e ralas, vento rápido
                quantidade = 8;
                corNuvem = new Color(1f, 0.96f, 0.90f, 0.42f);
                alturaBase = 38f;
                vento = new Vector2(1f, -0.30f);
                velocidadeVento = 1.45f;
                break;
            default: // Planície
                quantidade = 14;
                corNuvem = new Color(1f, 1f, 1f, 0.55f);
                alturaBase = 32f;
                vento = new Vector2(1f, 0.18f);
                velocidadeVento = 1f;
                break;
        }
        if (OpcoesOrbit.qualidadeGrafica >= 2)
            quantidade = Mathf.RoundToInt(quantidade * 1.4f);
        vento = vento.normalized;

        System.Random rng = new System.Random(semente * 17 + indiceMapa * 313);
        Material materialNuvem = ModeloOrbit.MaterialTransparente(corNuvem);
        // Barriga da nuvem: mesmo tom, mais escuro (volume sem sombra real).
        Color corBarriga = new Color(
            corNuvem.r * 0.78f, corNuvem.g * 0.80f, corNuvem.b * 0.86f,
            corNuvem.a);
        Material materialBarriga = ModeloOrbit.MaterialTransparente(corBarriga);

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

            int bolas = 4 + rng.Next(3);
            float escalaNuvem = 1.6f + (float)rng.NextDouble() * 2.2f;
            for (int b = 0; b < bolas; b++)
            {
                GameObject bola = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                bola.name = "Bola_Nuvem";
                Object.Destroy(bola.GetComponent<Collider>());
                bola.transform.SetParent(nuvem.transform, false);
                float alturaBola = (float)rng.NextDouble() * 0.9f * escalaNuvem;
                bola.transform.localPosition = new Vector3(
                    (b - (bolas - 1) * 0.5f) * 2.6f * escalaNuvem * 0.62f,
                    alturaBola,
                    (float)(rng.NextDouble() * 2.0 - 1.0) * 1.4f * escalaNuvem);
                float raio = (2.2f + (float)rng.NextDouble() * 2.4f) * escalaNuvem;
                bola.transform.localScale = new Vector3(raio * 1.5f, raio * 0.52f, raio);
                MeshRenderer mr = bola.GetComponent<MeshRenderer>();
                // Bolas de baixo = barriga sombreada; as de cima pegam o sol.
                mr.sharedMaterial = alturaBola < 0.45f * escalaNuvem
                    ? materialBarriga
                    : materialNuvem;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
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
    private static List<Vector2[]> MontarTrechosEstrada(List<Vector3> casinhas)
    {
        List<Vector2[]> trechos = new List<Vector2[]>();
        if (casinhas == null || casinhas.Count < 2) return trechos;

        List<Vector2> pontos = new List<Vector2>();
        foreach (Vector3 c in casinhas)
            pontos.Add(new Vector2(c.x, c.z));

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
            trechos.Add(new[] { pontos[melhorDe], pontos[melhorPara] });
            ligados.Add(melhorPara);
        }
        return trechos;
    }

    private static float DistanciaAteEstrada(Vector2 ponto, List<Vector2[]> trechos, out float alturaEstradaAlvo, float[,] alturasBrutas)
    {
        float menor = float.MaxValue;
        alturaEstradaAlvo = 0f;
        foreach (Vector2[] trecho in trechos)
        {
            Vector2 a = trecho[0], b = trecho[1];
            Vector2 ab = b - a;
            float comprimento2 = ab.sqrMagnitude;
            float t = comprimento2 > 0.001f
                ? Mathf.Clamp01(Vector2.Dot(ponto - a, ab) / comprimento2)
                : 0f;
            Vector2 projecao = a + ab * t;
            float d = Vector2.Distance(ponto, projecao);
            if (d < menor)
            {
                menor = d;
                if (alturasBrutas != null)
                    alturaEstradaAlvo = AmostrarGrade(alturasBrutas, projecao);
            }
        }
        return menor;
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
    private static void GerarRelevo(
        Transform pai, int indiceMapa, Vector2 tamanhoMapa, float alturaMorros, int semente,
        float larguraEstrada, Color corTonalidade, List<Vector3> casinhas, List<Vector2[]> trechos)
    {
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

                // Montanhas de borda fora da área jogável (fecha o cenário).
                float foraX = Mathf.Max(0f, Mathf.Abs(mundoX) - tamanhoMapa.x * 0.5f) / margem;
                float foraZ = Mathf.Max(0f, Mathf.Abs(mundoZ) - tamanhoMapa.y * 0.5f) / margem;
                float fora = Mathf.Max(foraX, foraZ);
                altura += fora * fora * (alturaMorros * 1.6f + 4f);

                alturas[x, z] = altura;
            }
        }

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
                        float alturaPlato = AmostrarGrade(alturasBrutas, new Vector2(casinha.x, casinha.z)) * 0.45f;
                        float peso = 1f - Mathf.SmoothStep(8.5f, 19f, dist);
                        altura = Mathf.Lerp(altura, alturaPlato, peso);
                    }
                }

                alturas[x, z] = altura;
            }
        }

        gradeAlturas = alturas;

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
        malha.uv = uvs;
        malha.triangles = triangulos;
        malha.RecalculateNormals();
        malha.RecalculateBounds();

        GameObject objetoTerreno = new GameObject("Terreno_Morros");
        objetoTerreno.transform.SetParent(pai, false);
        MeshFilter filtro = objetoTerreno.AddComponent<MeshFilter>();
        filtro.sharedMesh = malha;
        MeshRenderer renderizador = objetoTerreno.AddComponent<MeshRenderer>();
        renderizador.sharedMaterial = CriarMaterialTerreno(indiceMapa, tamanhoMapa, larguraEstrada,
                                                           corTonalidade, trechos, semente, casinhas);
        objetoTerreno.AddComponent<MeshCollider>().sharedMesh = malha;
    }

    // Textura pintada por código no estilo da referência: chão detalhado do
    // bioma (grama/areia/regolito com variação e pontinhos), manchas de terra
    // batida, crateras, pedrinhas/tufos e acostamento de terra ao longo da
    // estrada. O asfalto com faixas vai na fita da estrada (GerarEstradas),
    // para ficar nítido de perto.
    private static Material CriarMaterialTerreno(
        int indiceMapa, Vector2 tamanhoMapa, float larguraEstrada,
        Color corTonalidade, List<Vector2[]> trechos, int semente, List<Vector3> casinhas)
    {
        int texLargura = 1024;
        int texAltura = 768;
        Texture2D textura = new Texture2D(texLargura, texAltura, TextureFormat.RGB24, true);
        textura.name = "Textura_Terreno_Mapa" + (indiceMapa + 1);
        textura.wrapMode = TextureWrapMode.Clamp;
        textura.anisoLevel = 4;

        PaletaBioma(indiceMapa, out Color corBaixa, out Color corMedia, out Color corAlta, out Color corEstrada, out Color corRocha);
        CoresDetalheBioma(indiceMapa, out Color corTerra, out Color corTerraEscura,
                          out Color corCratera, out Color corBordaCratera, out Color corTufo, out int qtdCrateras);

        float larguraTotal = tamanhoMapa.x + 52f;
        float comprimentoTotal = tamanhoMapa.y + 52f;
        float meiaLargura = larguraEstrada * 0.5f;

        // Crateras/buracos sorteados longe de estrada e das casinhas.
        List<Vector3> crateras = new List<Vector3>(); // x, z, raio
        for (int i = 0; i < qtdCrateras * 6 && crateras.Count < qtdCrateras; i++)
        {
            float cx = (Hash(i, 17, semente + 555) - 0.5f) * (tamanhoMapa.x + 24f);
            float cz = (Hash(23, i, semente + 777) - 0.5f) * (tamanhoMapa.y + 24f);
            float raio = 2.4f + Hash(i, 41, semente + 999) * 3.2f;
            Vector2 centro = new Vector2(cx, cz);
            if (trechos.Count > 0 && DistanciaAteEstrada(centro, trechos, out _, null) < meiaLargura + raio + 3.5f) continue;
            bool pertoCasinha = false;
            foreach (Vector3 casinha in casinhas)
                if (Vector2.Distance(centro, new Vector2(casinha.x, casinha.z)) < 15f + raio) { pertoCasinha = true; break; }
            if (!pertoCasinha) crateras.Add(new Vector3(cx, cz, raio));
        }

        // Alturas primeiro (uma amostragem por pixel; inclinação sai dos vizinhos).
        float[] alturasPx = new float[texLargura * texAltura];
        for (int py = 0; py < texAltura; py++)
        {
            float mundoZ = -comprimentoTotal * 0.5f + (py / (float)(texAltura - 1)) * comprimentoTotal;
            for (int px = 0; px < texLargura; px++)
            {
                float mundoX = -larguraTotal * 0.5f + (px / (float)(texLargura - 1)) * larguraTotal;
                alturasPx[py * texLargura + px] = AlturaSolo(new Vector3(mundoX, 0f, mundoZ));
            }
        }
        float passoPx = larguraTotal / texLargura;

        Color[] pixels = new Color[texLargura * texAltura];
        for (int py = 0; py < texAltura; py++)
        {
            float mundoZ = -comprimentoTotal * 0.5f + (py / (float)(texAltura - 1)) * comprimentoTotal;
            for (int px = 0; px < texLargura; px++)
            {
                float mundoX = -larguraTotal * 0.5f + (px / (float)(texLargura - 1)) * larguraTotal;
                Vector2 ponto = new Vector2(mundoX, mundoZ);
                float altura = alturasPx[py * texLargura + px];

                float variacao = RuidoFbm(mundoX * 0.11f, mundoZ * 0.11f, semente + 77, 2);
                float manchas = RuidoFbm(mundoX * 0.020f, mundoZ * 0.020f, semente + 913, 3);
                float detalhe = RuidoFbm(mundoX * 0.60f, mundoZ * 0.60f, semente + 31, 2);
                float grao = Hash(px, py, semente + 4242);

                // Base do bioma por altura, com variação e detalhe fino.
                Color cor = altura < 1.2f
                    ? Color.Lerp(corBaixa, corMedia, Mathf.Clamp01(altura / 1.2f))
                    : Color.Lerp(corMedia, corAlta, Mathf.Clamp01((altura - 1.2f) / 4.5f));
                cor = Color.Lerp(cor, cor * 0.80f, variacao * 0.55f);
                cor = Color.Lerp(cor, cor * 1.16f, Mathf.Clamp01((manchas - 0.58f) * 1.8f) * 0.45f);
                cor *= 0.92f + detalhe * 0.16f;
                cor *= 0.97f + grao * 0.06f;

                // Manchas orgânicas de terra batida (clareiras da referência).
                float pesoTerra = Mathf.SmoothStep(0.60f, 0.74f, manchas + (detalhe - 0.5f) * 0.10f);
                if (pesoTerra > 0f)
                {
                    Color terra = Color.Lerp(corTerraEscura, corTerra, variacao);
                    terra *= 0.94f + detalhe * 0.12f;
                    cor = Color.Lerp(cor, terra, pesoTerra * 0.92f);
                }

                // Encosta íngreme vira rocha exposta do bioma.
                float altDir = alturasPx[py * texLargura + Mathf.Min(px + 3, texLargura - 1)];
                float altCima = alturasPx[Mathf.Min(py + 3, texAltura - 1) * texLargura + px];
                float inclinacao = (Mathf.Abs(altDir - altura) + Mathf.Abs(altCima - altura)) / (passoPx * 3f);
                float pesoRocha = Mathf.Clamp01((inclinacao - 0.42f) * 1.5f);
                if (pesoRocha > 0f)
                {
                    Color rocha = Color.Lerp(corRocha, corRocha * 0.78f, variacao);
                    rocha *= 0.92f + detalhe * 0.16f;
                    cor = Color.Lerp(cor, rocha, pesoRocha * 0.88f);
                }

                // Crateras: miolo escuro, borda levantada mais clara.
                foreach (Vector3 cratera in crateras)
                {
                    float dx = mundoX - cratera.x;
                    if (dx > cratera.z * 1.5f || dx < -cratera.z * 1.5f) continue;
                    float dz = mundoZ - cratera.y;
                    if (dz > cratera.z * 1.5f || dz < -cratera.z * 1.5f) continue;
                    float distC = Mathf.Sqrt(dx * dx + dz * dz) + (detalhe - 0.5f) * 0.9f;
                    float r = cratera.z;
                    if (distC < r * 1.35f)
                    {
                        float dentro = 1f - Mathf.SmoothStep(r * 0.55f, r, distC);
                        Color miolo = Color.Lerp(corCratera * 1.12f, corCratera * 0.72f,
                                                 1f - Mathf.Clamp01(distC / r));
                        cor = Color.Lerp(cor, miolo, dentro * 0.95f);
                        float anel = Mathf.Clamp01(1f - Mathf.Abs(distC - r * 1.08f) / (r * 0.28f));
                        cor = Color.Lerp(cor, corBordaCratera, anel * 0.75f);
                    }
                }

                // Pracinha de terra ao redor das casinhas (embaixo do marcador).
                foreach (Vector3 casinha in casinhas)
                {
                    float dist = Vector2.Distance(ponto, new Vector2(casinha.x, casinha.z));
                    if (dist < 11.5f)
                    {
                        float peso = 1f - Mathf.SmoothStep(8.8f, 11.5f, dist);
                        Color terra = Color.Lerp(corTerraEscura, corTerra, variacao) * (0.95f + detalhe * 0.10f);
                        cor = Color.Lerp(cor, terra, peso * 0.85f);
                    }
                }

                // Acostamento de terra + asfalto de reserva sob a fita da estrada.
                if (trechos.Count > 0)
                {
                    float distEstrada = DistanciaAteEstrada(ponto, trechos, out _, null);
                    if (distEstrada < meiaLargura + 2.6f)
                    {
                        float pesoAcostamento = 1f - Mathf.SmoothStep(meiaLargura + 0.5f, meiaLargura + 2.6f, distEstrada);
                        Color acostamento = Color.Lerp(corTerraEscura, corTerra, variacao + (detalhe - 0.5f) * 0.3f);
                        cor = Color.Lerp(cor, acostamento, pesoAcostamento * 0.95f);
                        if (distEstrada < meiaLargura + 0.35f)
                        {
                            float pesoAsfalto = 1f - Mathf.SmoothStep(meiaLargura - 0.25f, meiaLargura + 0.35f, distEstrada);
                            cor = Color.Lerp(cor, corEstrada * (0.9f + detalhe * 0.2f), pesoAsfalto);
                        }
                    }
                }

                // Pontinhos: tufos claros, sombra de mato e pedrinhas.
                if (grao > 0.965f) cor = Color.Lerp(cor, corTufo, 0.65f);
                else if (grao < 0.035f) cor *= 0.82f;
                if (Hash(px + 913, py + 371, semente + 8181) > 0.992f)
                    cor = Color.Lerp(cor, new Color(0.62f, 0.60f, 0.56f), 0.8f);

                pixels[py * texLargura + px] = cor * corTonalidade;
            }
        }
        textura.SetPixels(pixels);
        textura.Apply();

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader) { name = "Material_Terreno_Mapa" + (indiceMapa + 1) };
        material.mainTexture = textura;
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.08f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.08f);
        return material;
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
                terra = new Color(0.64f, 0.51f, 0.35f);
                terraEscura = new Color(0.49f, 0.38f, 0.26f);
                cratera = new Color(0.42f, 0.32f, 0.22f);
                bordaCratera = new Color(0.70f, 0.58f, 0.42f);
                tufo = new Color(0.62f, 0.80f, 0.38f);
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
                baixa = new Color(0.80f, 0.63f, 0.38f);
                media = new Color(0.88f, 0.71f, 0.45f);
                alta = new Color(0.66f, 0.47f, 0.30f);
                estrada = new Color(0.50f, 0.40f, 0.28f);
                rocha = new Color(0.58f, 0.40f, 0.26f);
                break;
            case 2: // Base Lunar
                baixa = new Color(0.42f, 0.45f, 0.52f);
                media = new Color(0.55f, 0.58f, 0.65f);
                alta = new Color(0.72f, 0.75f, 0.82f);
                estrada = new Color(0.27f, 0.29f, 0.35f);
                rocha = new Color(0.34f, 0.37f, 0.44f);
                break;
            case 3: // Pântano
                baixa = new Color(0.20f, 0.32f, 0.22f);
                media = new Color(0.30f, 0.42f, 0.26f);
                alta = new Color(0.42f, 0.48f, 0.32f);
                estrada = new Color(0.34f, 0.27f, 0.18f);
                rocha = new Color(0.30f, 0.34f, 0.28f);
                break;
            case 4: // Cratera (vulcânico)
                baixa = new Color(0.28f, 0.20f, 0.18f);
                media = new Color(0.40f, 0.27f, 0.22f);
                alta = new Color(0.55f, 0.38f, 0.30f);
                estrada = new Color(0.19f, 0.16f, 0.15f);
                rocha = new Color(0.22f, 0.17f, 0.16f);
                break;
            default: // 0 Planície: grama rica da referência, asfalto escuro
                baixa = new Color(0.25f, 0.47f, 0.21f);
                media = new Color(0.37f, 0.59f, 0.27f);
                alta = new Color(0.53f, 0.60f, 0.34f);
                estrada = new Color(0.23f, 0.23f, 0.25f);
                rocha = new Color(0.50f, 0.48f, 0.44f);
                break;
        }
    }

    // Textura da fita da estrada (repete a cada 9 m): asfalto com grão e
    // rachaduras, faixa branca de borda, tracejado central e bordas de terra.
    // Deserto/Pântano viram estrada de terra com trilhos de pneu.
    private static Material CriarMaterialEstrada(int indiceMapa)
    {
        PaletaBioma(indiceMapa, out _, out _, out _, out Color corEstrada, out _);
        CoresDetalheBioma(indiceMapa, out Color corTerra, out Color corTerraEscura,
                          out _, out _, out _, out _);
        bool asfalto = indiceMapa == 0 || indiceMapa == 2 || indiceMapa == 4;

        int largura = 256;
        int altura = 256;
        Texture2D textura = new Texture2D(largura, altura, TextureFormat.RGB24, true);
        textura.name = "Textura_Estrada_Mapa" + (indiceMapa + 1);
        textura.wrapMode = TextureWrapMode.Repeat;
        textura.anisoLevel = 4;

        Color faixa = new Color(0.93f, 0.92f, 0.86f);
        Color[] pixels = new Color[largura * altura];
        for (int py = 0; py < altura; py++)
        {
            float v = py / (float)altura; // ao longo da estrada
            for (int px = 0; px < largura; px++)
            {
                float u = px / (float)largura; // 0 e 1 = bordas, 0.5 = centro
                float grao = Hash(px, py, 20240 + indiceMapa);
                float ruido = RuidoFbm(u * 14f, v * 14f, 606 + indiceMapa, 2);

                Color cor = corEstrada * (0.88f + ruido * 0.24f);
                cor *= 0.96f + grao * 0.08f;
                // Rachaduras/mancha escura do asfalto gasto.
                float rachadura = RuidoFbm(u * 22f, v * 30f, 909 + indiceMapa, 2);
                if (rachadura > 0.72f) cor *= 0.78f;

                if (asfalto)
                {
                    // Faixas brancas de borda, gastas pelo uso.
                    float desgaste = 0.55f + ruido * 0.45f;
                    if ((u > 0.055f && u < 0.105f) || (u > 0.895f && u < 0.945f))
                        cor = Color.Lerp(cor, faixa, 0.88f * desgaste);
                    // Tracejado central (cerca de 3 m pintados, 6 m de vão).
                    if (u > 0.478f && u < 0.522f && v > 0.06f && v < 0.40f)
                        cor = Color.Lerp(cor, faixa, 0.90f * desgaste);
                }
                else
                {
                    // Estrada de terra: dois trilhos de pneu mais escuros.
                    float trilho = Mathf.Exp(-Mathf.Pow((u - 0.30f) / 0.07f, 2f)) +
                                   Mathf.Exp(-Mathf.Pow((u - 0.70f) / 0.07f, 2f));
                    cor = Color.Lerp(cor, corTerraEscura, Mathf.Clamp01(trilho) * 0.55f);
                    cor = Color.Lerp(cor, corTerra, Mathf.Clamp01(1f - trilho) * 0.25f);
                }

                // Bordas virando terra (encontra o acostamento do terreno).
                float borda = Mathf.Clamp01(1f - Mathf.Min(u, 1f - u) / 0.045f);
                if (borda > 0f)
                    cor = Color.Lerp(cor, Color.Lerp(corTerraEscura, corTerra, ruido), borda * 0.9f);

                pixels[py * largura + px] = cor;
            }
        }
        textura.SetPixels(pixels);
        textura.Apply();

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader) { name = "Material_Estrada_Mapa" + (indiceMapa + 1) };
        material.mainTexture = textura;
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.10f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.10f);
        return material;
    }

    // ------------------------------------------------------------------ estradas (faixas no chão)
    private static void GerarEstradas(Transform pai, int indiceMapa, float larguraEstrada, List<Vector2[]> trechos)
    {
        Material matEstrada = CriarMaterialEstrada(indiceMapa);

        int numero = 1;
        foreach (Vector2[] trecho in trechos)
        {
            Vector2 a = trecho[0], b = trecho[1];
            float comprimento = Vector2.Distance(a, b);
            int segmentos = Mathf.Max(2, Mathf.CeilToInt(comprimento / 3f));
            Vector2 direcao = (b - a).normalized;
            Vector2 perpendicular = new Vector2(-direcao.y, direcao.x);

            // Fita da estrada seguindo o relevo
            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uvsEstrada = new List<Vector2>();
            List<int> triangulos = new List<int>();
            for (int s = 0; s <= segmentos; s++)
            {
                Vector2 centro = Vector2.Lerp(a, b, s / (float)segmentos);
                Vector2 esquerda = centro + perpendicular * (larguraEstrada * 0.5f);
                Vector2 direita = centro - perpendicular * (larguraEstrada * 0.5f);
                vertices.Add(new Vector3(esquerda.x, AlturaSolo(new Vector3(esquerda.x, 0f, esquerda.y)) + 0.07f, esquerda.y));
                vertices.Add(new Vector3(direita.x, AlturaSolo(new Vector3(direita.x, 0f, direita.y)) + 0.07f, direita.y));
                float vEstrada = comprimento * (s / (float)segmentos) / 9f; // textura repete a cada 9 m
                uvsEstrada.Add(new Vector2(0f, vEstrada));
                uvsEstrada.Add(new Vector2(1f, vEstrada));
                if (s < segmentos)
                {
                    int i = s * 2;
                    triangulos.Add(i); triangulos.Add(i + 2); triangulos.Add(i + 1);
                    triangulos.Add(i + 1); triangulos.Add(i + 2); triangulos.Add(i + 3);
                }
            }

            Mesh malha = new Mesh { name = "Estrada_" + numero };
            malha.SetVertices(vertices);
            malha.SetUVs(0, uvsEstrada);
            malha.SetTriangles(triangulos, 0);
            malha.RecalculateNormals();
            malha.RecalculateBounds();

            GameObject estrada = new GameObject("Estrada_" + numero);
            estrada.transform.SetParent(pai, false);
            estrada.AddComponent<MeshFilter>().sharedMesh = malha;
            estrada.AddComponent<MeshRenderer>().sharedMaterial = matEstrada;

            // Postes de luz alternando os lados da estrada.
            GameObject grupoPostes = CriarGrupo(pai, "Postes_Estrada_" + numero);
            Color corLuzPoste = indiceMapa == 2 ? new Color(0.65f, 0.90f, 1f)
                              : indiceMapa == 4 ? new Color(1f, 0.55f, 0.25f)
                              : indiceMapa == 3 ? new Color(0.70f, 1f, 0.65f)
                              : new Color(1f, 0.88f, 0.55f);
            int ladoPoste = 1;
            for (float d = 9f; d < comprimento - 6f; d += 17f)
            {
                Vector2 centro = a + direcao * d;
                Vector2 posPoste = centro + perpendicular * ladoPoste * (larguraEstrada * 0.5f + 1.3f);
                ladoPoste = -ladoPoste;
                float soloPoste = AlturaSolo(new Vector3(posPoste.x, 0f, posPoste.y));

                GameObject poste = CriarGrupo(grupoPostes.transform, "Poste_Luz");
                poste.transform.position = new Vector3(posPoste.x, soloPoste, posPoste.y);
                ModeloOrbit.Parte(poste.transform, "Mastro", PrimitiveType.Cylinder,
                    new Vector3(0f, 1.55f, 0f), new Vector3(0.13f, 1.55f, 0.13f),
                    new Color(0.22f, 0.24f, 0.28f));
                ModeloOrbit.Parte(poste.transform, "Base_Poste", PrimitiveType.Cylinder,
                    new Vector3(0f, 0.16f, 0f), new Vector3(0.42f, 0.16f, 0.42f),
                    new Color(0.40f, 0.42f, 0.45f));
                ModeloOrbit.Parte(poste.transform, "Lampada", PrimitiveType.Sphere,
                    new Vector3(0f, 3.25f, 0f), new Vector3(0.42f, 0.42f, 0.42f),
                    corLuzPoste, true, false);
                ModeloOrbit.ParteCone(poste.transform, "Chapeu_Poste",
                    new Vector3(0f, 3.62f, 0f), new Vector3(0.85f, 0.38f, 0.85f),
                    Vector3.zero, new Color(0.22f, 0.24f, 0.28f));
            }

            numero++;
        }
    }

    private static void GerarMarcadoresCasinhas(Transform pai, List<Vector3> casinhas)
    {
        Material matAnel = CriarMaterialCor(new Color(0.85f, 0.82f, 0.72f));
        Material matCentro = CriarMaterialCor(new Color(0.62f, 0.58f, 0.50f));
        for (int i = 0; i < casinhas.Count; i++)
        {
            Vector3 pos = casinhas[i];
            float solo = AlturaSolo(pos);

            GameObject grupo = CriarGrupo(pai, "Marcador_Casinha_" + (i + 1));
            grupo.transform.position = new Vector3(pos.x, solo, pos.z);

            GameObject anel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            anel.name = "Anel_Externo";
            Destroy(anel.GetComponent<Collider>());
            anel.transform.SetParent(grupo.transform, false);
            anel.transform.localPosition = new Vector3(0f, 0.09f, 0f);
            anel.transform.localScale = new Vector3(11f, 0.09f, 11f);
            anel.GetComponent<MeshRenderer>().sharedMaterial = matAnel;

            GameObject centro = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            centro.name = "Centro_Praca";
            Destroy(centro.GetComponent<Collider>());
            centro.transform.SetParent(grupo.transform, false);
            centro.transform.localPosition = new Vector3(0f, 0.13f, 0f);
            centro.transform.localScale = new Vector3(9.2f, 0.09f, 9.2f);
            centro.GetComponent<MeshRenderer>().sharedMaterial = matCentro;

            // Pedrinhas decorativas ao redor da pracinha da casinha.
            for (int p = 0; p < 8; p++)
            {
                float angulo = p / 8f * Mathf.PI * 2f + i * 0.4f;
                Vector3 posPedra = new Vector3(
                    Mathf.Cos(angulo) * 5.1f, 0.22f, Mathf.Sin(angulo) * 5.1f);
                ModeloOrbit.Parte(grupo.transform, "Pedrinha_Praca",
                    PrimitiveType.Sphere, posPedra,
                    new Vector3(0.55f, 0.38f, 0.45f),
                    new Vector3(0f, p * 37f, 0f),
                    new Color(0.66f, 0.64f, 0.60f), false, false);
            }
        }
    }

    // ------------------------------------------------------------------ decorações
    // Tipos de decoração plugáveis: se existir o FBX em
    // Assets/Resources/Modelos3D/Decoracao_<Nome>.fbx, ele entra no lugar
    // da primitiva composta, com alinhamento automático (pés no chão).
    private enum TipoDecoracao
    {
        Arvore, Pinheiro, Arbusto, Pedra, Cacto, Osso, Cristal,
        Ruina, Cogumelo, Tronco, Lagoa, Craterinha, PocoLava, Flor, Antena
    }

    private static string ArquivoDecoracao(TipoDecoracao tipo)
    {
        switch (tipo)
        {
            case TipoDecoracao.Arvore: return "Modelos3D/Decoracao_Arvore";
            case TipoDecoracao.Pinheiro: return "Modelos3D/Decoracao_Pinheiro";
            case TipoDecoracao.Arbusto: return "Modelos3D/Decoracao_Arbusto";
            case TipoDecoracao.Pedra: return "Modelos3D/Decoracao_Pedra";
            case TipoDecoracao.Cacto: return "Modelos3D/Decoracao_Cacto";
            case TipoDecoracao.Osso: return "Modelos3D/Decoracao_Osso";
            case TipoDecoracao.Cristal: return "Modelos3D/Decoracao_Cristal";
            case TipoDecoracao.Ruina: return "Modelos3D/Decoracao_Ruina";
            case TipoDecoracao.Cogumelo: return "Modelos3D/Decoracao_Cogumelo";
            case TipoDecoracao.Tronco: return "Modelos3D/Decoracao_Tronco";
            default: return null; // lagoa/craterinha/lava/flor/antena: só primitiva
        }
    }

    private static float AlturaAlvoDecoracao(TipoDecoracao tipo)
    {
        switch (tipo)
        {
            case TipoDecoracao.Arvore: return 4.6f;
            case TipoDecoracao.Pinheiro: return 5.4f;
            case TipoDecoracao.Arbusto: return 1.3f;
            case TipoDecoracao.Pedra: return 1.8f;
            case TipoDecoracao.Cacto: return 2.9f;
            case TipoDecoracao.Osso: return 2.4f;
            case TipoDecoracao.Cristal: return 2.6f;
            case TipoDecoracao.Ruina: return 3.6f;
            case TipoDecoracao.Cogumelo: return 1.7f;
            case TipoDecoracao.Tronco: return 1.4f;
            default: return 2f;
        }
    }

    private static void GerarDecoracoes(
        Transform pai, int indiceMapa, Vector2 tamanhoMapa, int semente,
        int quantidade, float larguraEstrada, GameObject[] modelosExclusivos,
        Vector2 escalaMinMax, List<Vector3> casinhas, List<Vector2[]> trechos)
    {
        System.Random rng = new System.Random(semente * 31 + indiceMapa * 101);
        float limX = tamanhoMapa.x * 0.5f - 4f;
        float limZ = tamanhoMapa.y * 0.5f - 4f;
        bool temModelos = modelosExclusivos != null && modelosExclusivos.Length > 0;

        int colocados = 0;
        int tentativas = 0;
        while (colocados < quantidade && tentativas < quantidade * 30)
        {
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
            }
            else
            {
                CriarDecoracaoBioma(pai, indiceMapa, colocados + 1, posicao, rotacaoY, rng);
            }
            colocados++;
        }
    }

    private static void CriarDecoracaoBioma(Transform pai, int indiceMapa, int numero, Vector3 posicao, float rotacaoY, System.Random rng)
    {
        float sorteio = (float)rng.NextDouble();
        float escala = 0.8f + (float)rng.NextDouble() * 0.9f;
        TipoDecoracao tipo;

        switch (indiceMapa)
        {
            case 1: // Deserto: cactos, ossos, pedras e arbustos secos
                if (sorteio < 0.38f) tipo = TipoDecoracao.Cacto;
                else if (sorteio < 0.52f) tipo = TipoDecoracao.Osso;
                else if (sorteio < 0.68f) tipo = TipoDecoracao.Arbusto;
                else tipo = TipoDecoracao.Pedra;
                break;
            case 2: // Lua: cristais, pedras, craterinhas, ruína e antena
                if (sorteio < 0.30f) tipo = TipoDecoracao.Cristal;
                else if (sorteio < 0.48f) tipo = TipoDecoracao.Craterinha;
                else if (sorteio < 0.58f) tipo = TipoDecoracao.Ruina;
                else if (sorteio < 0.65f) tipo = TipoDecoracao.Antena;
                else tipo = TipoDecoracao.Pedra;
                break;
            case 3: // Pântano: árvores tortas, cogumelos, troncos e lagoas
                if (sorteio < 0.34f) tipo = TipoDecoracao.Arvore;
                else if (sorteio < 0.52f) tipo = TipoDecoracao.Cogumelo;
                else if (sorteio < 0.66f) tipo = TipoDecoracao.Tronco;
                else if (sorteio < 0.82f) tipo = TipoDecoracao.Lagoa;
                else tipo = TipoDecoracao.Pedra;
                break;
            case 4: // Cratera: cristais de lava, ruínas, poços de lava, rochas
                if (sorteio < 0.30f) tipo = TipoDecoracao.Cristal;
                else if (sorteio < 0.48f) tipo = TipoDecoracao.Ruina;
                else if (sorteio < 0.60f) tipo = TipoDecoracao.PocoLava;
                else if (sorteio < 0.70f) tipo = TipoDecoracao.Tronco;
                else tipo = TipoDecoracao.Pedra;
                break;
            default: // Planície: árvores, pinheiros, arbustos, flores e lagoas
                if (sorteio < 0.36f) tipo = TipoDecoracao.Arvore;
                else if (sorteio < 0.52f) tipo = TipoDecoracao.Pinheiro;
                else if (sorteio < 0.68f) tipo = TipoDecoracao.Arbusto;
                else if (sorteio < 0.80f) tipo = TipoDecoracao.Flor;
                else if (sorteio < 0.88f) tipo = TipoDecoracao.Lagoa;
                else tipo = TipoDecoracao.Pedra;
                break;
        }

        // FBX plugável do Edlu tem prioridade sobre a primitiva composta.
        string arquivo = ArquivoDecoracao(tipo);
        if (arquivo != null)
        {
            GameObject modelo = ModeloOrbit.PlugarEmPosicao(pai, arquivo, posicao, rotacaoY,
                new ModeloOrbit.Opcoes
                {
                    nomeSuporte = tipo.ToString() + "_" + numero,
                    tamanhoAlvo = AlturaAlvoDecoracao(tipo) * escala,
                    usarAltura = true,
                    ancoragem = ModeloOrbit.Ancoragem.Base,
                    giroYGraus = ModeloOrbit.AjusteGiro.Decoracao
                });
            if (modelo != null) return;
        }

        CriarDecoracaoPrimitiva(pai, indiceMapa, tipo, numero, posicao, rotacaoY, escala, rng);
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
            case TipoDecoracao.Antena:
                CriarAntenaQuebrada(pai, numero, posicao, rotacaoY, escala);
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

        // Rocha facetada: blocos girados encaixados, meio enterrados.
        ModeloOrbit.Parte(t, "Bloco_Principal", PrimitiveType.Cube,
            new Vector3(0f, 0.55f, 0f), new Vector3(1.65f, 1.25f, 1.35f),
            new Vector3(9f, 18f, -7f), cor);
        ModeloOrbit.Parte(t, "Bloco_Superior", PrimitiveType.Cube,
            new Vector3(0.35f, 1.15f, -0.15f), new Vector3(1.05f, 0.85f, 0.95f),
            new Vector3(-12f, -24f, 10f), cor * 1.12f);
        ModeloOrbit.Parte(t, "Bloco_Lateral", PrimitiveType.Cube,
            new Vector3(-0.85f, 0.32f, 0.45f), new Vector3(0.80f, 0.65f, 0.75f),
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

    private static void CriarLagoa(Transform pai, int numero, Vector3 pos, float escala, bool pantano)
    {
        GameObject lagoa = GrupoDecoracao(pai, "Lagoa_" + numero, pos, 0f, escala);
        Transform t = lagoa.transform;

        // Margem de areia/lama ao redor da água.
        ModeloOrbit.Parte(t, "Margem_Lagoa", PrimitiveType.Cylinder,
            new Vector3(0f, 0.05f, 0f), new Vector3(5.9f, 0.08f, 4.6f),
            pantano ? new Color(0.34f, 0.30f, 0.20f) : new Color(0.76f, 0.68f, 0.50f),
            false, false);

        // Água com brilho animado (componente AguaOrbit).
        GameObject agua = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        agua.name = "Agua_Lagoa";
        Destroy(agua.GetComponent<Collider>());
        agua.transform.SetParent(t, false);
        agua.transform.localPosition = new Vector3(0f, 0.10f, 0f);
        agua.transform.localScale = new Vector3(5.2f, 0.08f, 4.0f);
        MeshRenderer mrAgua = agua.GetComponent<MeshRenderer>();
        Color corAgua = pantano
            ? new Color(0.14f, 0.42f, 0.40f, 0.82f)
            : new Color(0.18f, 0.52f, 0.85f, 0.78f);
        // Material Lit transparente e bem liso: pega o brilho do sol do
        // bioma (o transparente comum é fosco e não reflete nada).
        mrAgua.sharedMaterial = MaterialAgua(corAgua);
        mrAgua.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mrAgua.receiveShadows = false;
        AguaOrbit animacao = agua.AddComponent<AguaOrbit>();
        animacao.corBase = corAgua;
        animacao.escalaBase = agua.transform.localScale;

        // Reflexo claro deslizando sobre a água.
        GameObject reflexo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        reflexo.name = "Reflexo_Agua";
        Destroy(reflexo.GetComponent<Collider>());
        reflexo.transform.SetParent(t, false);
        reflexo.transform.localPosition = new Vector3(-0.9f, 0.15f, 0.5f);
        reflexo.transform.localScale = new Vector3(2.5f, 0.04f, 1.15f);
        MeshRenderer mrReflexo = reflexo.GetComponent<MeshRenderer>();
        mrReflexo.sharedMaterial = ModeloOrbit.MaterialTransparente(
            new Color(1f, 1f, 1f, 0.30f));
        mrReflexo.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mrReflexo.receiveShadows = false;
        AguaOrbit animReflexo = reflexo.AddComponent<AguaOrbit>();
        animReflexo.corBase = new Color(1f, 1f, 1f, 0.30f);
        animReflexo.escalaBase = reflexo.transform.localScale;
        animReflexo.deslizar = true;

        if (pantano)
        {
            // Vitórias-régias e junco na margem.
            for (int i = 0; i < 3; i++)
            {
                float angulo = i * 2.2f + numero;
                ModeloOrbit.Parte(t, "Vitoria_Regia", PrimitiveType.Cylinder,
                    new Vector3(Mathf.Cos(angulo) * 1.5f, 0.16f, Mathf.Sin(angulo) * 1.1f),
                    new Vector3(0.85f, 0.04f, 0.85f),
                    new Color(0.24f, 0.52f, 0.30f), false, false);
            }
            for (int i = 0; i < 5; i++)
            {
                float angulo = i * 1.35f + numero * 0.7f;
                ModeloOrbit.Parte(t, "Junco", PrimitiveType.Cylinder,
                    new Vector3(Mathf.Cos(angulo) * 2.75f, 0.55f, Mathf.Sin(angulo) * 2.1f),
                    new Vector3(0.06f, 0.58f, 0.06f),
                    new Vector3(Mathf.Sin(angulo) * 10f, 0f, -Mathf.Cos(angulo) * 10f),
                    new Color(0.35f, 0.55f, 0.32f), false, false);
            }
        }
    }

    private static void CriarPocoLava(Transform pai, int numero, Vector3 pos, float escala)
    {
        GameObject poco = GrupoDecoracao(pai, "PocoLava_" + numero, pos, 0f, escala);
        Transform t = poco.transform;

        ModeloOrbit.Parte(t, "Borda_Rocha", PrimitiveType.Cylinder,
            new Vector3(0f, 0.10f, 0f), new Vector3(4.6f, 0.16f, 3.8f),
            new Color(0.24f, 0.18f, 0.16f), false, false);

        GameObject lava = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        lava.name = "Lava_Poco";
        Destroy(lava.GetComponent<Collider>());
        lava.transform.SetParent(t, false);
        lava.transform.localPosition = new Vector3(0f, 0.16f, 0f);
        lava.transform.localScale = new Vector3(3.9f, 0.10f, 3.1f);
        MeshRenderer mrLava = lava.GetComponent<MeshRenderer>();
        Color corLava = new Color(1f, 0.42f, 0.10f, 0.96f);
        mrLava.sharedMaterial = ModeloOrbit.MaterialEmissivo(
            new Color(corLava.r, corLava.g, corLava.b), 1.5f);
        mrLava.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mrLava.receiveShadows = false;
        AguaOrbit animacao = lava.AddComponent<AguaOrbit>();
        animacao.corBase = corLava;
        animacao.escalaBase = lava.transform.localScale;
        animacao.ehLava = true;

        // Bolhas de lava e pedras ao redor.
        for (int i = 0; i < 4; i++)
        {
            float angulo = i * 1.65f + numero;
            ModeloOrbit.Parte(t, "Bolha_Lava", PrimitiveType.Sphere,
                new Vector3(Mathf.Cos(angulo) * 1.15f, 0.24f, Mathf.Sin(angulo) * 0.85f),
                new Vector3(0.42f, 0.26f, 0.42f),
                new Color(1f, 0.62f, 0.18f), true, false);
            ModeloOrbit.Parte(t, "Pedra_Poco", PrimitiveType.Cube,
                new Vector3(Mathf.Cos(angulo + 0.8f) * 2.45f, 0.28f,
                            Mathf.Sin(angulo + 0.8f) * 1.95f),
                new Vector3(0.72f, 0.55f, 0.62f),
                new Vector3(10f, i * 43f, -8f),
                new Color(0.30f, 0.22f, 0.20f), false, false);
        }
    }

    private static void CriarCraterinha(Transform pai, int numero, Vector3 pos, float escala, System.Random rng)
    {
        GameObject craterinha = GrupoDecoracao(pai, "Craterinha_" + numero, pos, 0f, escala);
        Transform t = craterinha.transform;

        ModeloOrbit.Parte(t, "Borda_Cratera", PrimitiveType.Cylinder,
            new Vector3(0f, 0.10f, 0f), new Vector3(4.4f, 0.14f, 4.4f),
            new Color(0.58f, 0.61f, 0.68f), false, false);
        ModeloOrbit.Parte(t, "Fundo_Cratera", PrimitiveType.Cylinder,
            new Vector3(0f, 0.15f, 0f), new Vector3(3.5f, 0.10f, 3.5f),
            new Color(0.34f, 0.37f, 0.44f), false, false);
        for (int i = 0; i < 6; i++)
        {
            float angulo = i / 6f * 6.28f + (float)rng.NextDouble() * 0.5f;
            ModeloOrbit.Parte(t, "Pedra_Borda", PrimitiveType.Sphere,
                new Vector3(Mathf.Cos(angulo) * 2.15f, 0.24f, Mathf.Sin(angulo) * 2.15f),
                new Vector3(0.52f, 0.36f, 0.44f),
                new Color(0.52f, 0.55f, 0.62f), false, false);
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

    private static void CriarAntenaQuebrada(Transform pai, int numero, Vector3 pos, float rotY, float escala)
    {
        GameObject antena = GrupoDecoracao(pai, "AntenaQuebrada_" + numero, pos, rotY, escala);
        Transform t = antena.transform;
        Color metal = new Color(0.55f, 0.58f, 0.62f);
        Color metalEscuro = new Color(0.32f, 0.34f, 0.38f);

        ModeloOrbit.Parte(t, "Base_Antena", PrimitiveType.Cylinder,
            new Vector3(0f, 0.22f, 0f), new Vector3(1.05f, 0.22f, 1.05f), metalEscuro);
        ModeloOrbit.Parte(t, "Mastro_Antena", PrimitiveType.Cylinder,
            new Vector3(0f, 1.65f, 0f), new Vector3(0.14f, 1.45f, 0.14f),
            new Vector3(0f, 0f, 7f), metal);
        // Prato parabólico torto apontando para o céu.
        ModeloOrbit.Parte(t, "Prato_Antena", PrimitiveType.Sphere,
            new Vector3(0.42f, 3.05f, 0f), new Vector3(1.65f, 0.55f, 1.65f),
            new Vector3(-32f, 0f, -14f), metal);
        ModeloOrbit.Parte(t, "Ponta_Antena", PrimitiveType.Cylinder,
            new Vector3(0.72f, 3.45f, 0.28f), new Vector3(0.05f, 0.55f, 0.05f),
            new Vector3(48f, 0f, -20f), metalEscuro, false, false);
        ModeloOrbit.Parte(t, "Luz_Antena", PrimitiveType.Sphere,
            new Vector3(0.88f, 3.78f, 0.52f), new Vector3(0.14f, 0.14f, 0.14f),
            new Color(1f, 0.30f, 0.25f), true, false);
        ModeloOrbit.Parte(t, "Caixa_Equipamento", PrimitiveType.Cube,
            new Vector3(-0.75f, 0.42f, 0.55f), new Vector3(0.85f, 0.85f, 0.65f),
            new Vector3(0f, 24f, 0f), metalEscuro);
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
