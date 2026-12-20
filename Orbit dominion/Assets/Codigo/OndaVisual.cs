using UnityEngine;

// Onda de choque visual: disco transparente que expande e some.
// Segue a altura do relevo (antes ficava enterrada nos morros) e
// respeita a opção "reduzir clarões".
public class OndaVisual : MonoBehaviour
{
    private float tamanhoMaximo = 12f;
    private float duracao = 0.45f;
    private float tempo = 0f;
    private float alfaInicial = 0.5f;
    private Color corBase = Color.white;
    private MeshRenderer renderizador;

    public static void CriarOnda(Vector3 posicao, Color cor, float raioMax, float duracao = 0.45f)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = "Efeito_Onda";
        Destroy(obj.GetComponent<Collider>());

        float alturaSolo = MapaTerrenoOrbit.AlturaSolo(posicao);
        float y = Mathf.Clamp(posicao.y, alturaSolo + 0.16f, alturaSolo + 1.1f);
        obj.transform.position = new Vector3(posicao.x, y, posicao.z);
        obj.transform.localScale = new Vector3(0.5f, 0.05f, 0.5f);

        OpcoesOrbit.GarantirCarregado();
        float alfa = 0.52f * (0.40f + 0.60f * OpcoesOrbit.FatorClaroes);

        OndaVisual onda = obj.AddComponent<OndaVisual>();
        onda.tamanhoMaximo = raioMax * 2f;
        onda.duracao = Mathf.Max(0.08f, duracao);
        onda.alfaInicial = alfa;
        onda.corBase = cor;

        MeshRenderer mr = obj.GetComponent<MeshRenderer>();
        mr.material = new Material(ModeloOrbit.MaterialTransparente(
            new Color(cor.r, cor.g, cor.b, alfa)));
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        onda.renderizador = mr;
    }

    void Update()
    {
        tempo += Time.deltaTime;
        float t = Mathf.Clamp01(tempo / duracao);
        float suave = 1f - (1f - t) * (1f - t);
        float tamanho = Mathf.Lerp(0.5f, tamanhoMaximo, suave);
        transform.localScale = new Vector3(tamanho, 0.05f, tamanho);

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
