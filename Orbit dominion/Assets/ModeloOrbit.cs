using System.Collections.Generic;
using UnityEngine;

// ============================================================================
// ModeloOrbit — sistema único de alinhamento de modelos 3D do Orbit Dominion.
//
// O Edlu cria os modelos no PC e sobe os FBX para Assets/Resources/Modelos3D/
// com os nomes combinados (ver LEIA-ME.md). Este sistema pluga o modelo no
// jogo sem ele precisar se preocupar com escala, origem ou orientação:
//
// - Suporte vazio entre o pai e o modelo: a escala/centralização é aplicada
//   no suporte, SEM tocar na rotação importada do FBX (foi zerar essa
//   rotação que deixou a nave de bico para baixo no primeiro teste).
// - Escala automática para o tamanho alvo (maior dimensão ou só a altura).
// - Centralização pelo centro (nave) ou pela base (pés no chão: tropas,
//   decorações, casinha).
// - Colliders do modelo são removidos (quem manda na colisão é o jogo).
// - Tingimento de facção suave, que parte sempre das cores originais do
//   modelo (não estraga a textura nem acumula cor a cada captura).
//
// AJUSTE DE GIRO: se algum modelo ficar de costas ou de lado no jogo, mude
// o valor dele na tabela "AjusteGiro" abaixo (graus no eixo Y: 180 = vira
// de costas, 90 / -90 = vira de lado). É um número por tipo de modelo.
// ============================================================================
public static class ModeloOrbit
{
    public enum Ancoragem { Centro, Base }

    public class Opcoes
    {
        public string nomeSuporte = "Modelo_Plugado";
        public float tamanhoAlvo = 2.6f;      // metros no mundo
        public bool usarAltura = false;       // true: tamanhoAlvo é a altura; false: maior dimensão
        public bool manterTamanhoOriginal = false; // true: não reescala, só centraliza
        public Ancoragem ancoragem = Ancoragem.Centro;
        public float giroYGraus = 0f;         // ajuste fino de orientação (ver AjusteGiro)
        public float deslocamentoY = 0f;      // sobe/desce o modelo (metros no mundo)
        public bool aplicarTint = false;
        public Color corTint = Color.white;
        public float forcaTint = 0.55f;       // 0 = cor original, 1 = cor da facção chapada
        public bool removerColliders = true;
    }

    // ---- Tabela de ajuste de giro (graus Y) por tipo de modelo ----
    // Mexa aqui se um modelo novo entrar virado. Não precisa mexer em mais nada.
    public static class AjusteGiro
    {
        public const float Nave = 0f;
        public const float Casinha = 0f;      // Base_Casinha.fbx (posto)
        public const float BaseCentral = 0f;  // Base_Central.fbx
        public const float Decoracao = 0f;    // todas as Decoracao_*.fbx

        // Na ordem do catálogo: Soldado, Atirador, Tanque, Artilharia,
        // Colosso, Corredor, Sniper, Walker, Orbital, Titã.
        public static readonly float[] TropaPorTipo =
        {
            0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f
        };
    }

    // Cache de Resources.Load (inclusive dos que não existem, para não
    // procurar o mesmo FBX ausente dezenas de vezes por partida).
    private static readonly Dictionary<string, GameObject> cacheModelos =
        new Dictionary<string, GameObject>();

    public static GameObject CarregarModelo(string caminhoResources)
    {
        if (string.IsNullOrEmpty(caminhoResources)) return null;
        if (cacheModelos.TryGetValue(caminhoResources, out GameObject emCache))
            return emCache;
        GameObject prefab = Resources.Load<GameObject>(caminhoResources);
        cacheModelos[caminhoResources] = prefab;
        return prefab;
    }

    public static bool ExisteModelo(string caminhoResources)
    {
        return CarregarModelo(caminhoResources) != null;
    }

    // Pluga o FBX de Resources como filho do pai. Devolve o suporte criado,
    // ou null se o modelo não existir (aí quem chamou usa o visual primitivo).
    public static GameObject Plugar(Transform pai, string caminhoResources, Opcoes opcoes)
    {
        GameObject prefab = CarregarModelo(caminhoResources);
        if (prefab == null || pai == null) return null;
        return PlugarPrefab(pai, prefab, opcoes);
    }

    // Pluga um prefab/FBX já referenciado (ex.: campo do Inspector).
    public static GameObject PlugarPrefab(Transform pai, GameObject prefab, Opcoes opcoes)
    {
        if (pai == null || prefab == null) return null;
        if (opcoes == null) opcoes = new Opcoes();

        GameObject suporte = new GameObject(opcoes.nomeSuporte);
        suporte.transform.SetParent(pai, false);
        suporte.transform.localPosition = Vector3.zero;
        suporte.transform.localRotation = Quaternion.Euler(0f, opcoes.giroYGraus, 0f);
        suporte.transform.localScale = Vector3.one;

        GameObject instancia = Object.Instantiate(prefab, suporte.transform);
        instancia.name = opcoes.nomeSuporte + "_Importado";
        // Não resetar localPosition/localRotation/localScale da instância:
        // são a orientação e a escala que o Unity importou do FBX.

        if (opcoes.removerColliders)
        {
            foreach (Collider col in instancia.GetComponentsInChildren<Collider>(true))
                Object.Destroy(col);
        }

        // Animação do FBX (se tiver) não pode arrastar o objeto pelo mapa.
        foreach (Animator anim in instancia.GetComponentsInChildren<Animator>(true))
            anim.applyRootMotion = false;

        if (!AlinharSuporte(suporte, instancia, opcoes))
        {
            Object.Destroy(suporte);
            return null;
        }

        if (opcoes.aplicarTint)
            Tingir(suporte, opcoes.corTint, opcoes.forcaTint);

        return suporte;
    }

    // Pluga o FBX numa posição do mundo (decorações do mapa), já girado.
    public static GameObject PlugarEmPosicao(
        Transform pai, string caminhoResources, Vector3 posicaoMundo,
        float rotacaoYGraus, Opcoes opcoes)
    {
        if (opcoes == null) opcoes = new Opcoes();
        float giroOriginal = opcoes.giroYGraus;
        opcoes.giroYGraus = rotacaoYGraus + giroOriginal;
        GameObject suporte = Plugar(pai, caminhoResources, opcoes);
        opcoes.giroYGraus = giroOriginal;
        if (suporte == null) return null;

        // O alinhamento foi calculado em relação à origem do pai; aqui só
        // desloca o conjunto inteiro para o ponto do mapa (mantém o giro).
        Vector3 deslocamento = posicaoMundo - pai.position;
        suporte.transform.position += deslocamento;
        return suporte;
    }

    // Mede o modelo, escala o suporte para o tamanho alvo e centraliza.
    private static bool AlinharSuporte(GameObject suporte, GameObject instancia, Opcoes opcoes)
    {
        Renderer[] renderizadores = instancia.GetComponentsInChildren<Renderer>(true);
        List<Renderer> validos = new List<Renderer>();
        foreach (Renderer r in renderizadores)
        {
            if (r != null && !(r is ParticleSystemRenderer))
                validos.Add(r);
        }
        if (validos.Count == 0) return false;

        // Limites do modelo em coordenadas do suporte (antes de escalar),
        // pelos cantos das caixas de cada parte — funciona com qualquer
        // rotação importada do FBX.
        Bounds limitesLocais = new Bounds();
        bool primeiro = true;
        foreach (Renderer r in validos)
        {
            Bounds b = r.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 canto = new Vector3(
                    (i & 1) == 0 ? b.min.x : b.max.x,
                    (i & 2) == 0 ? b.min.y : b.max.y,
                    (i & 4) == 0 ? b.min.z : b.max.z);
                Vector3 cantoLocal = suporte.transform.InverseTransformPoint(canto);
                if (primeiro)
                {
                    limitesLocais = new Bounds(cantoLocal, Vector3.zero);
                    primeiro = false;
                }
                else
                {
                    limitesLocais.Encapsulate(cantoLocal);
                }
            }
        }

        float dimensao = opcoes.usarAltura
            ? limitesLocais.size.y
            : Mathf.Max(limitesLocais.size.x, limitesLocais.size.y, limitesLocais.size.z);
        if (dimensao <= 0.0001f) return false;

        Transform pai = suporte.transform.parent;
        float escalaPai = (pai != null && Mathf.Abs(pai.lossyScale.x) > 0.0001f)
            ? Mathf.Abs(pai.lossyScale.x) : 1f;
        float escalaPaiY = (pai != null && Mathf.Abs(pai.lossyScale.y) > 0.0001f)
            ? Mathf.Abs(pai.lossyScale.y) : 1f;

        float escala = opcoes.manterTamanhoOriginal
            ? 1f
            : opcoes.tamanhoAlvo / (dimensao * escalaPai);
        suporte.transform.localScale = Vector3.one * escala;

        // Ponto do modelo que deve cair na origem do pai.
        Vector3 pontoAlvoLocal = opcoes.ancoragem == Ancoragem.Base
            ? new Vector3(limitesLocais.center.x, limitesLocais.min.y, limitesLocais.center.z)
            : limitesLocais.center;

        // O suporte está girado (giroY): compensa o giro no deslocamento.
        Quaternion giro = Quaternion.Euler(0f, opcoes.giroYGraus, 0f);
        Vector3 posicaoSuporte = -(giro * (pontoAlvoLocal * escala));
        posicaoSuporte.y += opcoes.deslocamentoY / escalaPaiY;
        suporte.transform.localPosition = posicaoSuporte;
        return true;
    }

    // ------------------------------------------------------------------ tint
    // Tingimento suave de facção: mistura a cor original do modelo com a cor
    // da facção. As cores originais ficam guardadas na primeira vez, então
    // trocar de dono várias vezes não vai "sujando" o modelo.
    public static void Tingir(GameObject raiz, Color corFaccao, float forca)
    {
        if (raiz == null) return;
        ModeloOrbitCoresOriginais registro = raiz.GetComponent<ModeloOrbitCoresOriginais>();
        if (registro == null)
        {
            registro = raiz.AddComponent<ModeloOrbitCoresOriginais>();
            registro.Capturar(raiz);
        }
        registro.Aplicar(corFaccao, Mathf.Clamp01(forca));
    }

    // ------------------------------------------------------- materiais/primitivas
    // Helpers compartilhados para montar visuais por código (tropas,
    // decorações, casinha) com materiais reaproveitados por cor.
    private static readonly Dictionary<Color, Material> materiaisPorCor =
        new Dictionary<Color, Material>();
    private static readonly Dictionary<Color, Material> materiaisEmissivos =
        new Dictionary<Color, Material>();
    private static readonly Dictionary<Color, Material> materiaisTransparentes =
        new Dictionary<Color, Material>();

    private static Shader ShaderLit()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        return shader;
    }

    public static Material MaterialCor(Color cor)
    {
        if (materiaisPorCor.TryGetValue(cor, out Material existente) && existente != null)
            return existente;
        Material material = new Material(ShaderLit()) { color = cor };
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.18f);
        if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", 0.18f);
        materiaisPorCor[cor] = material;
        return material;
    }

    // Material que brilha sozinho (cristais, visores, núcleos, janelas).
    public static Material MaterialEmissivo(Color cor, float intensidade = 1.4f)
    {
        // Intensidade quantizada: luzes pulsantes não enchem o cache.
        intensidade = Mathf.Round(intensidade * 10f) / 10f;
        Color chave = new Color(cor.r, cor.g, cor.b, intensidade);
        if (materiaisEmissivos.TryGetValue(chave, out Material existente) && existente != null)
            return existente;
        Material material = new Material(ShaderLit()) { color = cor };
        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", cor * intensidade);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        materiaisEmissivos[chave] = material;
        return material;
    }

    // Material transparente simples (água, nuvens, brilhos, anéis).
    // Sprites/Default existe em qualquer pipeline e respeita o alfa.
    public static Material MaterialTransparente(Color cor)
    {
        if (materiaisTransparentes.TryGetValue(cor, out Material existente) && existente != null)
            return existente;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = ShaderLit();
        Material material = new Material(shader) { color = cor };
        materiaisTransparentes[cor] = material;
        return material;
    }

    // Uma peça primitiva do visual composto. Sem collider, material da cor.
    public static GameObject Parte(
        Transform pai, string nome, PrimitiveType tipo,
        Vector3 posicaoLocal, Vector3 escalaLocal, Color cor,
        bool emissivo = false, bool projetarSombra = true)
    {
        return Parte(pai, nome, tipo, posicaoLocal, escalaLocal,
                     Vector3.zero, cor, emissivo, projetarSombra);
    }

    public static GameObject Parte(
        Transform pai, string nome, PrimitiveType tipo,
        Vector3 posicaoLocal, Vector3 escalaLocal, Vector3 rotacaoLocal, Color cor,
        bool emissivo = false, bool projetarSombra = true)
    {
        GameObject obj = GameObject.CreatePrimitive(tipo);
        obj.name = nome;
        Object.Destroy(obj.GetComponent<Collider>());
        obj.transform.SetParent(pai, false);
        obj.transform.localPosition = posicaoLocal;
        obj.transform.localRotation = Quaternion.Euler(rotacaoLocal);
        obj.transform.localScale = escalaLocal;
        MeshRenderer mr = obj.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sharedMaterial = emissivo ? MaterialEmissivo(cor) : MaterialCor(cor);
            mr.shadowCastingMode = projetarSombra
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return obj;
    }

    // Cone e pirâmide não existem como primitivas do Unity: malha por código,
    // compartilhada por todo mundo (pinheiros, cristais, telhados, garras).
    private static Mesh malhaCone;
    private static Mesh malhaPiramide;

    public static GameObject ParteCone(
        Transform pai, string nome, Vector3 posicaoLocal, Vector3 escalaLocal,
        Vector3 rotacaoLocal, Color cor, bool emissivo = false, bool projetarSombra = true)
    {
        if (malhaCone == null) malhaCone = CriarMalhaCone(12);
        return ParteMalha(pai, nome, malhaCone, posicaoLocal, escalaLocal, rotacaoLocal, cor, emissivo, projetarSombra);
    }

    public static GameObject PartePiramide(
        Transform pai, string nome, Vector3 posicaoLocal, Vector3 escalaLocal,
        Vector3 rotacaoLocal, Color cor, bool emissivo = false, bool projetarSombra = true)
    {
        if (malhaPiramide == null) malhaPiramide = CriarMalhaCone(4);
        return ParteMalha(pai, nome, malhaPiramide, posicaoLocal, escalaLocal, rotacaoLocal, cor, emissivo, projetarSombra);
    }

    private static GameObject ParteMalha(
        Transform pai, string nome, Mesh malha, Vector3 posicaoLocal,
        Vector3 escalaLocal, Vector3 rotacaoLocal, Color cor,
        bool emissivo, bool projetarSombra)
    {
        GameObject obj = new GameObject(nome);
        obj.transform.SetParent(pai, false);
        obj.transform.localPosition = posicaoLocal;
        obj.transform.localRotation = Quaternion.Euler(rotacaoLocal);
        obj.transform.localScale = escalaLocal;
        obj.AddComponent<MeshFilter>().sharedMesh = malha;
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mr.sharedMaterial = emissivo ? MaterialEmissivo(cor) : MaterialCor(cor);
        mr.shadowCastingMode = projetarSombra
            ? UnityEngine.Rendering.ShadowCastingMode.On
            : UnityEngine.Rendering.ShadowCastingMode.Off;
        return obj;
    }

    // Cone de raio 0,5 e altura 1, base em y=-0,5 e ponta em y=+0,5
    // (mesma convenção de escala das primitivas do Unity).
    private static Mesh CriarMalhaCone(int lados)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangulos = new List<int>();

        Vector3 ponta = new Vector3(0f, 0.5f, 0f);
        Vector3 centroBase = new Vector3(0f, -0.5f, 0f);
        for (int i = 0; i < lados; i++)
        {
            float a0 = i / (float)lados * Mathf.PI * 2f;
            float a1 = (i + 1) / (float)lados * Mathf.PI * 2f;
            // Pirâmide (4 lados) alinhada aos eixos, como um telhado.
            if (lados == 4)
            {
                a0 += Mathf.PI * 0.25f;
                a1 += Mathf.PI * 0.25f;
            }
            Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, -0.5f, Mathf.Sin(a0) * 0.5f);
            Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.5f, -0.5f, Mathf.Sin(a1) * 0.5f);

            int inicio = vertices.Count;
            vertices.Add(p0);
            vertices.Add(p1);
            vertices.Add(ponta);
            triangulos.Add(inicio);
            triangulos.Add(inicio + 2);
            triangulos.Add(inicio + 1);

            inicio = vertices.Count;
            vertices.Add(p0);
            vertices.Add(p1);
            vertices.Add(centroBase);
            triangulos.Add(inicio);
            triangulos.Add(inicio + 1);
            triangulos.Add(inicio + 2);
        }

        Mesh malha = new Mesh { name = lados == 4 ? "Piramide_Orbit" : "Cone_Orbit" };
        malha.SetVertices(vertices);
        malha.SetTriangles(triangulos, 0);
        malha.RecalculateNormals();
        malha.RecalculateBounds();
        return malha;
    }
}

// Guarda as cores originais de um modelo plugado para o tingimento de
// facção sempre partir do original (ver ModeloOrbit.Tingir).
public class ModeloOrbitCoresOriginais : MonoBehaviour
{
    private Renderer[] renderizadores;
    private Color[][] coresOriginais;

    public void Capturar(GameObject raiz)
    {
        List<Renderer> lista = new List<Renderer>();
        foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
        {
            if (r != null && !(r is ParticleSystemRenderer) &&
                !r.gameObject.name.Contains("BarraVida"))
                lista.Add(r);
        }
        renderizadores = lista.ToArray();
        coresOriginais = new Color[renderizadores.Length][];
        for (int i = 0; i < renderizadores.Length; i++)
        {
            Material[] materiais = renderizadores[i].materials;
            coresOriginais[i] = new Color[materiais.Length];
            for (int m = 0; m < materiais.Length; m++)
                coresOriginais[i][m] = LerCor(materiais[m]);
        }
    }

    public void Aplicar(Color corFaccao, float forca)
    {
        if (renderizadores == null) return;
        for (int i = 0; i < renderizadores.Length; i++)
        {
            if (renderizadores[i] == null) continue;
            Material[] materiais = renderizadores[i].materials;
            for (int m = 0; m < materiais.Length && m < coresOriginais[i].Length; m++)
            {
                Color original = coresOriginais[i][m];
                Color misturada = Color.Lerp(original, corFaccao, forca);
                misturada.a = original.a;
                EscreverCor(materiais[m], misturada);
            }
        }
    }

    private static Color LerCor(Material material)
    {
        if (material == null) return Color.white;
        if (material.HasProperty("_BaseColor")) return material.GetColor("_BaseColor");
        if (material.HasProperty("_Color")) return material.GetColor("_Color");
        return Color.white;
    }

    private static void EscreverCor(Material material, Color cor)
    {
        if (material == null) return;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", cor);
        else if (material.HasProperty("_Color")) material.SetColor("_Color", cor);
    }
}
