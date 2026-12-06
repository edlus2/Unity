using UnityEngine;

/// <summary>
/// Nó de recurso do mundo: árvore (madeira), pedra (pedra),
/// arbusto (frutas) ou fonte de água (lago/rio).
/// E = coletar de uma vez | Clique (machado) = golpear e colher aos poucos.
/// PONTO DE TROCA (modelos 3D): o visual é montado no WorldBuilder.
/// Para trocar, substitua os primitivos criados lá por prefabs de modelo
/// 3D e mantenha este componente no objeto raiz do nó.
/// </summary>
public class Gatherable : MonoBehaviour
{
    public ResourceType Type = ResourceType.Wood;
    public int YieldPerHit = 2;   // quanto cada golpe do machado rende
    public int YieldOnCollect = 5; // quanto a tecla E rende de uma vez
    public int HitsLeft = 3;       // golpes até o nó acabar (-1 = infinito, ex.: água)

    private float collectCooldown = 0f;

    void Update()
    {
        if (collectCooldown > 0f) collectCooldown -= Time.deltaTime;
    }

    /// <summary>Golpe de machado: rende YieldPerHit e gasta 1 golpe.</summary>
    public void HitByAxe()
    {
        if (HitsLeft == 0) return;
        GameManager.Instance.Inventory.Add(Type, YieldPerHit);
        if (HitsLeft > 0)
        {
            HitsLeft--;
            if (HitsLeft == 0)
            {
                Destroy(gameObject);
            }
        }
    }

    /// <summary>Coleta com a tecla E: rende tudo de uma vez (com pequeno cooldown).</summary>
    public void Collect()
    {
        if (collectCooldown > 0f) return;
        collectCooldown = 0.6f;
        GameManager.Instance.Inventory.Add(Type, YieldOnCollect);
        if (HitsLeft > 0)
        {
            HitsLeft--;
            if (HitsLeft == 0)
            {
                Destroy(gameObject);
            }
        }
    }
}
