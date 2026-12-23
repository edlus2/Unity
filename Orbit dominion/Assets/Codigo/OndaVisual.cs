using System;
using UnityEngine;

// ============================================================================
// OndaVisual — disco transparente que expande e some (poder, captura,
// pouso/decolagem, morte, cura do Médico, ordens...). Segue a altura do
// relevo (antes ficava enterrada nos morros) e respeita "reduzir clarões".
//
// Reusada pelo PoolOrbit: antes cada onda fazia CreatePrimitive +
// AddComponent + material novo e Destroy no fim — e o material novo nunca
// era destruído, vazando um por onda a batalha inteira. Agora o objeto e
// o material próprio nascem uma vez (pré-aquecidos na entrada da partida)
// e voltam para a pilha; quem chama não muda nada (CriarOnda igual).
// Teto de ondas vivas: em tiroteio pesado as ondas pequenas excedentes são
// cortadas em vez de empilhar disco transparente sobre disco (overdraw e
// clarão no Xbox); na qualidade Baixa o teto é menor ainda.
// ============================================================================
public class OndaVisual : MonoBehaviour
{
    public const long ChavePool = -106;
    public const int Preaquecer = 8;
    public const int MaximoPool = 24;
    private const int MaxOndasVivas = 24;
    private const int MaxOndasVivasBaixa = 14;
    private static int ondasVivas = 0;

    private float tamanhoMaximo = 12f;
    private float duracao = 0.45f;
    private float tempo = 0f;
    private float alfaInicial = 0.5f;
    private Color corBase = Color.white;
    private MeshRenderer renderizador;
    private Material materialProprio;
    private bool contado = false;
    private bool emUso = false;
    private int quadroNascimento = -1;

    // Fábrica do pool: objeto INATIVO, com material próprio criado uma
    // única vez (o alfa muda a cada quadro sem sujar o cache
    // compartilhado do ModeloOrbit).
    public static GameObject CriarParaPool()
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = "Efeito_Onda";
        Destroy(obj.GetComponent<Collider>());
        obj.transform.localScale = new Vector3(0.5f, 0.05f, 0.5f);
        MeshRenderer mr = obj.GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.material = new Material(
                ModeloOrbit.MaterialTransparente(Color.white));
            mr.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }
        obj.AddComponent<OndaVisual>();
        obj.SetActive(false);
        return obj;
    }

    private static readonly Func<GameObject> fabrica = CriarParaPool;

    public static void CriarOnda(Vector3 posicao, Color cor, float raioMax, float duracao = 0.45f)
    {
        OpcoesOrbit.GarantirCarregado();
        int teto = OpcoesOrbit.qualidadeGrafica <= 0
            ? MaxOndasVivasBaixa : MaxOndasVivas;
        if (ondasVivas >= teto) return;

        GameObject obj = PoolOrbit.Obter(ChavePool, fabrica);
        OndaVisual onda = obj.GetComponent<OndaVisual>();

        float alturaSolo = MapaTerrenoOrbit.AlturaSolo(posicao);
        float y = Mathf.Clamp(posicao.y, alturaSolo + 0.16f, alturaSolo + 1.1f);
        obj.transform.position = new Vector3(posicao.x, y, posicao.z);
        obj.transform.rotation = Quaternion.identity;
        obj.transform.localScale = new Vector3(0.5f, 0.05f, 0.5f);

        float alfa = 0.52f * (0.40f + 0.60f * OpcoesOrbit.FatorClaroes);

        // Reset completo do reuso: nenhum campo da onda anterior vaza.
        onda.tamanhoMaximo = raioMax * 2f;
        onda.duracao = Mathf.Max(0.08f, duracao);
        onda.tempo = 0f;
        onda.alfaInicial = alfa;
        onda.corBase = cor;
        onda.quadroNascimento = Time.frameCount;
        onda.emUso = true;
        onda.contado = true;
        ondasVivas++;
        if (onda.materialProprio != null)
            onda.materialProprio.color =
                new Color(cor.r, cor.g, cor.b, alfa);
        if (onda.renderizador != null)
            onda.renderizador.enabled = true;
        obj.SetActive(true);
    }

    void Awake()
    {
        renderizador = GetComponent<MeshRenderer>();
        if (renderizador != null)
            materialProprio = renderizador.material;
    }

    void Update()
    {
        // Não expande no quadro em que nasceu (igual ao objeto novo de
        // antes, cujo Update só rodava no quadro seguinte).
        if (!emUso || Time.frameCount <= quadroNascimento) return;
        tempo += Time.deltaTime;
        float t = Mathf.Clamp01(tempo / duracao);
        float suave = 1f - (1f - t) * (1f - t);
        float tamanho = Mathf.Lerp(0.5f, tamanhoMaximo, suave);
        transform.localScale = new Vector3(tamanho, 0.05f, tamanho);

        if (materialProprio != null)
        {
            float alfa = alfaInicial * (1f - t);
            materialProprio.color =
                new Color(corBase.r, corBase.g, corBase.b, alfa);
        }

        if (t >= 1f)
            DevolverAoPool();
    }

    private void DevolverAoPool()
    {
        if (!emUso) return;
        emUso = false;
        Descontar();
        PoolOrbit.Devolver(ChavePool, gameObject, MaximoPool);
    }

    private void Descontar()
    {
        if (!contado) return;
        contado = false;
        ondasVivas = Mathf.Max(0, ondasVivas - 1);
    }

    void OnDestroy()
    {
        // Destruído de verdade (teto do pool/troca de cena): desconta do
        // teto e libera o material próprio (antes vazava um por onda).
        Descontar();
        if (materialProprio != null) Destroy(materialProprio);
    }
}
