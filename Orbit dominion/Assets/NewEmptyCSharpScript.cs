using UnityEngine;

public class AjusteAlturaRelevo : MonoBehaviour
{
    public float deslocamentoAltura = 0.5f;
    public bool seguirInstantaneo = true;

    void LateUpdate()
    {
        Terrain terrenoAtivo = Terrain.activeTerrain;
        if (terrenoAtivo == null) return;

        // Não mexe na altura se a tropa estiver sendo carregada no ar pelo líder
        TropaController tc = GetComponent<TropaController>();
        if (tc != null && tc.sendoCarregada) return;

        float alturaSolo = terrenoAtivo.SampleHeight(transform.position) + terrenoAtivo.transform.position.y;
        Vector3 pos = transform.position;

        if (seguirInstantaneo)
            pos.y = alturaSolo + deslocamentoAltura;
        else
            pos.y = Mathf.Max(pos.y, alturaSolo + deslocamentoAltura);

        transform.position = pos;
    }
}