using UnityEngine;

public class OndaVisual : MonoBehaviour
{
    private float velocidadeExpansao = 18f;
    private float tamanhoMaximo = 12f;
    private Material mat;

    public static void CriarOnda(Vector3 posicao, Color cor, float raioMax, float duracao = 0.45f)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = "Efeito_Onda";
        Destroy(obj.GetComponent<Collider>());

        obj.transform.position = new Vector3(posicao.x, 0.25f, posicao.z);
        obj.transform.localScale = new Vector3(0.5f, 0.05f, 0.5f);

        OndaVisual onda = obj.AddComponent<OndaVisual>();
        onda.tamanhoMaximo = raioMax * 2f;
        onda.velocidadeExpansao = onda.tamanhoMaximo / duracao;

        MeshRenderer mr = obj.GetComponent<MeshRenderer>();
        mr.material.color = cor;
        onda.mat = mr.material;

        Destroy(obj, duracao);
    }

    void Update()
    {
        float passo = velocidadeExpansao * Time.deltaTime;
        transform.localScale += new Vector3(passo, 0f, passo);
    }
}