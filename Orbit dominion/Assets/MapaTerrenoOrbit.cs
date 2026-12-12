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

        return raiz;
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
                                                           corTonalidade, trechos, semente);
        objetoTerreno.AddComponent<MeshCollider>().sharedMesh = malha;
    }

    // Textura pintada por código: cor do bioma por altura/inclinação + estrada desenhada.
    private static Material CriarMaterialTerreno(
        int indiceMapa, Vector2 tamanhoMapa, float larguraEstrada,
        Color corTonalidade, List<Vector2[]> trechos, int semente)
    {
        int texLargura = 512;
        int texAltura = 384;
        Texture2D textura = new Texture2D(texLargura, texAltura, TextureFormat.RGB24, true);
        textura.name = "Textura_Terreno_Mapa" + (indiceMapa + 1);
        textura.wrapMode = TextureWrapMode.Clamp;

        PaletaBioma(indiceMapa, out Color corBaixa, out Color corMedia, out Color corAlta, out Color corEstrada);

        float larguraTotal = tamanhoMapa.x + 52f;
        float comprimentoTotal = tamanhoMapa.y + 52f;

        for (int py = 0; py < texAltura; py++)
        {
            for (int px = 0; px < texLargura; px++)
            {
                float mundoX = -larguraTotal * 0.5f + (px / (float)(texLargura - 1)) * larguraTotal;
                float mundoZ = -comprimentoTotal * 0.5f + (py / (float)(texAltura - 1)) * comprimentoTotal;
                Vector2 ponto = new Vector2(mundoX, mundoZ);

                float altura = AlturaSolo(new Vector3(mundoX, 0f, mundoZ));
                float variacao = RuidoFbm(mundoX * 0.11f, mundoZ * 0.11f, semente + 77, 3);

                Color cor = altura < 1.2f
                    ? Color.Lerp(corBaixa, corMedia, Mathf.Clamp01(altura / 1.2f))
                    : Color.Lerp(corMedia, corAlta, Mathf.Clamp01((altura - 1.2f) / 4.5f));
                cor = Color.Lerp(cor, cor * 0.82f, variacao * 0.55f);

                if (trechos.Count > 0)
                {
                    float distEstrada = DistanciaAteEstrada(ponto, trechos, out _, null);
                    float meiaLargura = larguraEstrada * 0.5f;
                    if (distEstrada < meiaLargura + 1.1f)
                    {
                        float peso = 1f - Mathf.SmoothStep(meiaLargura - 0.4f, meiaLargura + 1.1f, distEstrada);
                        Color corVia = Color.Lerp(corEstrada, corEstrada * 0.85f, variacao);
                        cor = Color.Lerp(cor, corVia, peso);
                    }
                }

                textura.SetPixel(px, py, cor * corTonalidade);
            }
        }
        textura.Apply();

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader) { name = "Material_Terreno_Mapa" + (indiceMapa + 1) };
        material.mainTexture = textura;
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.08f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.08f);
        return material;
    }

    private static void PaletaBioma(int indiceMapa, out Color baixa, out Color media, out Color alta, out Color estrada)
    {
        switch (indiceMapa)
        {
            case 1: // Deserto
                baixa = new Color(0.80f, 0.63f, 0.38f);
                media = new Color(0.88f, 0.71f, 0.45f);
                alta = new Color(0.66f, 0.47f, 0.30f);
                estrada = new Color(0.55f, 0.42f, 0.30f);
                break;
            case 2: // Base Lunar
                baixa = new Color(0.42f, 0.45f, 0.52f);
                media = new Color(0.55f, 0.58f, 0.65f);
                alta = new Color(0.72f, 0.75f, 0.82f);
                estrada = new Color(0.30f, 0.32f, 0.38f);
                break;
            case 3: // Pântano
                baixa = new Color(0.20f, 0.32f, 0.22f);
                media = new Color(0.30f, 0.42f, 0.26f);
                alta = new Color(0.42f, 0.48f, 0.32f);
                estrada = new Color(0.38f, 0.30f, 0.20f);
                break;
            case 4: // Cratera (vulcânico)
                baixa = new Color(0.28f, 0.20f, 0.18f);
                media = new Color(0.40f, 0.27f, 0.22f);
                alta = new Color(0.55f, 0.38f, 0.30f);
                estrada = new Color(0.20f, 0.16f, 0.15f);
                break;
            default: // 0 Planície
                baixa = new Color(0.30f, 0.52f, 0.28f);
                media = new Color(0.42f, 0.62f, 0.33f);
                alta = new Color(0.55f, 0.58f, 0.42f);
                estrada = new Color(0.52f, 0.42f, 0.30f);
                break;
        }
    }

    // ------------------------------------------------------------------ estradas (faixas no chão)
    private static void GerarEstradas(Transform pai, int indiceMapa, float larguraEstrada, List<Vector2[]> trechos)
    {
        PaletaBioma(indiceMapa, out _, out _, out _, out Color corEstrada);
        Material matEstrada = CriarMaterialCor(corEstrada * 0.92f);
        Material matFaixa = CriarMaterialCor(new Color(0.92f, 0.88f, 0.70f));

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
            List<int> triangulos = new List<int>();
            for (int s = 0; s <= segmentos; s++)
            {
                Vector2 centro = Vector2.Lerp(a, b, s / (float)segmentos);
                Vector2 esquerda = centro + perpendicular * (larguraEstrada * 0.5f);
                Vector2 direita = centro - perpendicular * (larguraEstrada * 0.5f);
                vertices.Add(new Vector3(esquerda.x, AlturaSolo(new Vector3(esquerda.x, 0f, esquerda.y)) + 0.07f, esquerda.y));
                vertices.Add(new Vector3(direita.x, AlturaSolo(new Vector3(direita.x, 0f, direita.y)) + 0.07f, direita.y));
                if (s < segmentos)
                {
                    int i = s * 2;
                    triangulos.Add(i); triangulos.Add(i + 2); triangulos.Add(i + 1);
                    triangulos.Add(i + 1); triangulos.Add(i + 2); triangulos.Add(i + 3);
                }
            }

            Mesh malha = new Mesh { name = "Estrada_" + numero };
            malha.SetVertices(vertices);
            malha.SetTriangles(triangulos, 0);
            malha.RecalculateNormals();
            malha.RecalculateBounds();

            GameObject estrada = new GameObject("Estrada_" + numero);
            estrada.transform.SetParent(pai, false);
            estrada.AddComponent<MeshFilter>().sharedMesh = malha;
            estrada.AddComponent<MeshRenderer>().sharedMaterial = matEstrada;

            // Faixas centrais tracejadas
            GameObject grupoFaixas = CriarGrupo(pai, "Faixas_Estrada_" + numero);
            for (float d = 2f; d < comprimento - 1f; d += 4.5f)
            {
                Vector2 centro = a + direcao * d;
                GameObject faixa = GameObject.CreatePrimitive(PrimitiveType.Cube);
                faixa.name = "Faixa";
                Destroy(faixa.GetComponent<Collider>());
                faixa.transform.SetParent(grupoFaixas.transform, false);
                faixa.transform.position = new Vector3(centro.x, AlturaSolo(new Vector3(centro.x, 0f, centro.y)) + 0.10f, centro.y);
                faixa.transform.rotation = Quaternion.LookRotation(new Vector3(direcao.x, 0f, direcao.y));
                faixa.transform.localScale = new Vector3(0.28f, 0.04f, 1.7f);
                faixa.GetComponent<MeshRenderer>().sharedMaterial = matFaixa;
            }

            numero++;
        }
    }

    private static void GerarMarcadoresCasinhas(Transform pai, List<Vector3> casinhas)
    {
        Material matAnel = CriarMaterialCor(new Color(0.85f, 0.82f, 0.72f));
        for (int i = 0; i < casinhas.Count; i++)
        {
            Vector3 pos = casinhas[i];
            GameObject anel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            anel.name = "Marcador_Casinha_" + (i + 1);
            Destroy(anel.GetComponent<Collider>());
            anel.transform.SetParent(pai, false);
            anel.transform.position = new Vector3(pos.x, AlturaSolo(pos) + 0.09f, pos.z);
            anel.transform.localScale = new Vector3(11f, 0.09f, 11f);
            anel.GetComponent<MeshRenderer>().sharedMaterial = matAnel;
        }
    }

    // ------------------------------------------------------------------ decorações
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
                GameObject modelo = modelosExclusivos[rng.Next(modelosExclusivos.Length)];
                if (modelo == null) continue;
                GameObject instancia = Instantiate(modelo, posicao, Quaternion.Euler(0f, rotacaoY, 0f));
                instancia.name = "ModeloMapa_" + (colocados + 1);
                instancia.transform.SetParent(pai, true);
                float escala = Mathf.Lerp(escalaMinMax.x, escalaMinMax.y, (float)rng.NextDouble());
                instancia.transform.localScale *= escala;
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

        switch (indiceMapa)
        {
            case 1: // Deserto: cactos e pedras
                if (sorteio < 0.45f) CriarCacto(pai, numero, posicao, rotacaoY, escala);
                else CriarPedra(pai, numero, posicao, rotacaoY, escala, new Color(0.62f, 0.48f, 0.34f));
                break;
            case 2: // Lua: pedras, cristais e craterinhas
                if (sorteio < 0.35f) CriarCristal(pai, numero, posicao, rotacaoY, escala, new Color(0.55f, 0.85f, 1f));
                else if (sorteio < 0.6f) CriarCraterinha(pai, numero, posicao, escala);
                else CriarPedra(pai, numero, posicao, rotacaoY, escala, new Color(0.52f, 0.55f, 0.62f));
                break;
            case 3: // Pântano: árvores escuras, lagoas e pedras com musgo
                if (sorteio < 0.45f) CriarArvore(pai, numero, posicao, rotacaoY, escala, new Color(0.16f, 0.30f, 0.18f), true);
                else if (sorteio < 0.65f) CriarLagoa(pai, numero, posicao, escala);
                else CriarPedra(pai, numero, posicao, rotacaoY, escala, new Color(0.35f, 0.42f, 0.32f));
                break;
            case 4: // Cratera: rochas vulcânicas e cristais de lava
                if (sorteio < 0.4f) CriarCristal(pai, numero, posicao, rotacaoY, escala, new Color(1f, 0.45f, 0.12f));
                else CriarPedra(pai, numero, posicao, rotacaoY, escala * 1.25f, new Color(0.30f, 0.22f, 0.20f));
                break;
            default: // Planície: árvores, pedras e arbustos
                if (sorteio < 0.55f) CriarArvore(pai, numero, posicao, rotacaoY, escala, new Color(0.20f, 0.48f, 0.22f), false);
                else if (sorteio < 0.8f) CriarArbusto(pai, numero, posicao, escala);
                else CriarPedra(pai, numero, posicao, rotacaoY, escala, new Color(0.55f, 0.55f, 0.52f));
                break;
        }
    }

    private static GameObject Primitiva(Transform pai, string nome, PrimitiveType tipo,
                                        Vector3 posicao, Vector3 escala, Color cor, float rotacaoY = 0f)
    {
        GameObject obj = GameObject.CreatePrimitive(tipo);
        obj.name = nome;
        Destroy(obj.GetComponent<Collider>());
        obj.transform.SetParent(pai, false);
        obj.transform.position = posicao;
        obj.transform.rotation = Quaternion.Euler(0f, rotacaoY, 0f);
        obj.transform.localScale = escala;
        obj.GetComponent<MeshRenderer>().sharedMaterial = CriarMaterialCor(cor);
        return obj;
    }

    private static void CriarArvore(Transform pai, int numero, Vector3 pos, float rotY, float escala, Color corCopa, bool torta)
    {
        GameObject arvore = CriarGrupo(pai, "Arvore_" + numero);
        arvore.transform.position = pos;
        arvore.transform.rotation = Quaternion.Euler(torta ? 6f : 0f, rotY, torta ? -5f : 0f);
        arvore.transform.localScale = Vector3.one * escala;

        Primitiva(arvore.transform, "Tronco", PrimitiveType.Cylinder,
                  new Vector3(0f, 0.9f, 0f), new Vector3(0.45f, 0.9f, 0.45f),
                  new Color(0.36f, 0.24f, 0.14f));
        Primitiva(arvore.transform, "Copa", PrimitiveType.Sphere,
                  new Vector3(0f, 2.4f, 0f), new Vector3(2.3f, 2.0f, 2.3f), corCopa);
        Primitiva(arvore.transform, "Copa_Topo", PrimitiveType.Sphere,
                  new Vector3(0.5f, 3.2f, 0.3f), new Vector3(1.5f, 1.3f, 1.5f), corCopa * 1.12f);
    }

    private static void CriarArbusto(Transform pai, int numero, Vector3 pos, float escala)
    {
        Primitiva(pai, "Arbusto_" + numero, PrimitiveType.Sphere,
                  pos + Vector3.up * 0.45f * escala,
                  new Vector3(1.5f, 0.95f, 1.5f) * escala,
                  new Color(0.26f, 0.52f, 0.26f));
    }

    private static void CriarPedra(Transform pai, int numero, Vector3 pos, float rotY, float escala, Color cor)
    {
        GameObject pedra = Primitiva(pai, "Pedra_" + numero, PrimitiveType.Sphere,
                  pos + Vector3.up * 0.35f * escala,
                  new Vector3(1.7f, 1.05f, 1.35f) * escala, cor, rotY);
        pedra.transform.rotation = Quaternion.Euler(8f, rotY, -6f);
    }

    private static void CriarCacto(Transform pai, int numero, Vector3 pos, float rotY, float escala)
    {
        GameObject cacto = CriarGrupo(pai, "Cacto_" + numero);
        cacto.transform.position = pos;
        cacto.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        cacto.transform.localScale = Vector3.one * escala;
        Color verde = new Color(0.24f, 0.52f, 0.30f);
        Primitiva(cacto.transform, "Corpo", PrimitiveType.Cylinder,
                  new Vector3(0f, 1.1f, 0f), new Vector3(0.55f, 1.1f, 0.55f), verde);
        Primitiva(cacto.transform, "Braco_Esquerdo", PrimitiveType.Cylinder,
                  new Vector3(-0.55f, 1.35f, 0f), new Vector3(0.32f, 0.55f, 0.32f), verde);
        Primitiva(cacto.transform, "Braco_Direito", PrimitiveType.Cylinder,
                  new Vector3(0.55f, 1.05f, 0f), new Vector3(0.32f, 0.45f, 0.32f), verde);
    }

    private static void CriarCristal(Transform pai, int numero, Vector3 pos, float rotY, float escala, Color cor)
    {
        GameObject cristal = CriarGrupo(pai, "Cristal_" + numero);
        cristal.transform.position = pos;
        cristal.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        cristal.transform.localScale = Vector3.one * escala;
        GameObject ponta = Primitiva(cristal.transform, "Ponta", PrimitiveType.Cube,
                  new Vector3(0f, 0.95f, 0f), new Vector3(0.55f, 1.9f, 0.55f), cor);
        ponta.transform.rotation = Quaternion.Euler(45f, 0f, 12f);
        GameObject ponta2 = Primitiva(cristal.transform, "Ponta_Menor", PrimitiveType.Cube,
                  new Vector3(0.55f, 0.55f, 0.25f), new Vector3(0.38f, 1.1f, 0.38f), cor * 0.85f);
        ponta2.transform.rotation = Quaternion.Euler(-30f, 20f, -18f);
    }

    private static void CriarCraterinha(Transform pai, int numero, Vector3 pos, float escala)
    {
        Primitiva(pai, "Craterinha_" + numero, PrimitiveType.Cylinder,
                  pos + Vector3.up * 0.06f,
                  new Vector3(4.2f, 0.10f, 4.2f) * escala,
                  new Color(0.34f, 0.37f, 0.44f));
    }

    private static void CriarLagoa(Transform pai, int numero, Vector3 pos, float escala)
    {
        Primitiva(pai, "Lagoa_" + numero, PrimitiveType.Cylinder,
                  pos + Vector3.up * 0.07f,
                  new Vector3(5.0f, 0.10f, 3.8f) * escala,
                  new Color(0.16f, 0.38f, 0.42f));
    }

    private static readonly Dictionary<Color, Material> materiaisPorCor = new Dictionary<Color, Material>();

    private static Material CriarMaterialCor(Color cor)
    {
        if (materiaisPorCor.TryGetValue(cor, out Material existente) && existente != null)
            return existente;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader) { color = cor };
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.12f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.12f);
        materiaisPorCor[cor] = material;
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
