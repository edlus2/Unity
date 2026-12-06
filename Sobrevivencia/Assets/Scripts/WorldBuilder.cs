using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Materiais simples de cor para os placeholders.
/// PONTO DE TROCA (modelos 3D): quando trocar um placeholder por modelo 3D,
/// apague o uso de PlaceholderMaterials naquele objeto e use o material do modelo.
/// </summary>
public static class PlaceholderMaterials
{
    private static Dictionary<Color, Material> cache = new Dictionary<Color, Material>();

    public static Material Get(Color color)
    {
        Material mat;
        if (cache.TryGetValue(color, out mat)) return mat;
        mat = new Material(Shader.Find("Standard"));
        mat.color = color;
        cache[color] = mat;
        return mat;
    }

    /// <summary>Material semitransparente (usado no fantasma da construção).</summary>
    public static Material GetTransparent(Color color)
    {
        Material mat = new Material(Shader.Find("Standard"));
        Color c = color;
        c.a = 0.4f;
        mat.color = c;
        mat.SetFloat("_Mode", 3f); // Transparent
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_ZWrite", 0);
        mat.DisableKeyword("_ALPHATEST_ON");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.renderQueue = 3000;
        return mat;
    }
}

/// <summary>
/// Constrói o mundo inteiro em runtime com primitivas do Unity.
/// Terreno, lago, árvores, pedras, arbustos e os destroços do avião.
/// PONTO DE TROCA (modelos 3D): cada método Create* monta um placeholder.
/// Para trocar, substitua o conteúdo do método pelo prefab do modelo 3D
/// (ex.: Instantiate(Resources.Load("Modelos/Arvore"))), mantendo o
/// componente Gatherable no objeto raiz quando houver.
/// </summary>
public class WorldBuilder : MonoBehaviour
{
    public float MapHalfSize = 48f; // jogador fica dentro de -48..48
    public Vector3 PlayerSpawn = new Vector3(4f, 0f, 6f);
    public Vector3 LakeCenter = new Vector3(30f, 0f, -25f);
    public float LakeRadius = 9f;

    private System.Random rng = new System.Random(12345);

    public void BuildWorld()
    {
        CreateGround();
        CreateLake();
        CreatePlaneWreck();
        CreateTrees(45);
        CreateRocks(22);
        CreateBushes(28);
        CreateStartingResources();
    }

    // ---------- Terreno ----------

    private void CreateGround()
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Chao";
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = new Vector3(10f, 1f, 10f); // plano 10x10 -> 100x100 m
        ground.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.25f, 0.45f, 0.2f));
    }

    private void CreateLake()
    {
        GameObject lake = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        lake.name = "Lago";
        lake.transform.position = new Vector3(LakeCenter.x, 0.06f, LakeCenter.z);
        lake.transform.localScale = new Vector3(LakeRadius * 2f, 0.12f, LakeRadius * 2f);
        lake.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.15f, 0.45f, 0.8f));
        // Fonte de água infinita: E perto do lago enche água.
        Gatherable water = lake.AddComponent<Gatherable>();
        water.Type = ResourceType.Water;
        water.YieldPerHit = 2;
        water.YieldOnCollect = 5;
        water.HitsLeft = -1; // infinito
    }

    // ---------- Destroços do avião (ponto inicial) ----------

    private void CreatePlaneWreck()
    {
        GameObject wreck = new GameObject("AviaoDestruido");
        wreck.transform.position = Vector3.zero;

        // Fuselagem caída de lado
        GameObject fuselage = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        fuselage.name = "Fuselagem";
        fuselage.transform.SetParent(wreck.transform);
        fuselage.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        fuselage.transform.localRotation = Quaternion.Euler(0f, 0f, 80f);
        fuselage.transform.localScale = new Vector3(1.4f, 4f, 1.4f);
        fuselage.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.6f, 0.6f, 0.62f));

        // Asa esquerda
        GameObject wingL = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wingL.name = "AsaEsquerda";
        wingL.transform.SetParent(wreck.transform);
        wingL.transform.localPosition = new Vector3(-3.2f, 0.6f, 0.5f);
        wingL.transform.localRotation = Quaternion.Euler(0f, 25f, -8f);
        wingL.transform.localScale = new Vector3(4.5f, 0.15f, 1.6f);
        wingL.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.45f, 0.45f, 0.48f));

        // Asa direita (quebrada, caída no chão)
        GameObject wingR = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wingR.name = "AsaDireita";
        wingR.transform.SetParent(wreck.transform);
        wingR.transform.localPosition = new Vector3(4.5f, 0.2f, -1.5f);
        wingR.transform.localRotation = Quaternion.Euler(0f, -40f, 3f);
        wingR.transform.localScale = new Vector3(3.5f, 0.15f, 1.6f);
        wingR.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.45f, 0.45f, 0.48f));

        // Cauda
        GameObject tail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tail.name = "Cauda";
        tail.transform.SetParent(wreck.transform);
        tail.transform.localPosition = new Vector3(-0.5f, 2.2f, -3.6f);
        tail.transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);
        tail.transform.localScale = new Vector3(0.3f, 2.2f, 1.4f);
        tail.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.5f, 0.5f, 0.52f));

        // Caixas de carga espalhadas (decoração)
        for (int i = 0; i < 3; i++)
        {
            GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "CaixaCarga" + i;
            crate.transform.position = new Vector3(6f + i * 1.5f, 0.5f, -4f + i);
            crate.transform.localScale = new Vector3(1f, 1f, 1f);
            crate.transform.localRotation = Quaternion.Euler(0f, i * 30f, 0f);
            crate.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.55f, 0.4f, 0.2f));
        }
    }

    // ---------- Vegetação e pedras ----------

    private void CreateTrees(int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 pos = RandomGroundPosition(10f, 46f);
            if (Vector3.Distance(pos, LakeCenter) < LakeRadius + 3f) continue;
            if (Vector3.Distance(pos, Vector3.zero) < 7f) continue;
            CreateTree(pos, 0.8f + (float)rng.NextDouble() * 0.6f);
        }
    }

    private void CreateTree(Vector3 pos, float scale)
    {
        GameObject tree = new GameObject("Arvore");
        tree.transform.position = pos;
        tree.transform.localScale = Vector3.one * scale;

        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Tronco";
        trunk.transform.SetParent(tree.transform);
        trunk.transform.localPosition = new Vector3(0f, 1.25f, 0f);
        trunk.transform.localScale = new Vector3(0.5f, 2.5f, 0.5f);
        trunk.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.4f, 0.28f, 0.15f));

        GameObject leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leaves.name = "Copa";
        leaves.transform.SetParent(tree.transform);
        leaves.transform.localPosition = new Vector3(0f, 3.2f, 0f);
        leaves.transform.localScale = new Vector3(2.4f, 2.4f, 2.4f);
        leaves.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.12f, 0.4f, 0.12f));
        // A copa não bloqueia o jogador (só o tronco tem colisor).
        Destroy(leaves.GetComponent<Collider>());

        Gatherable g = tree.AddComponent<Gatherable>();
        g.Type = ResourceType.Wood;
        g.YieldPerHit = 2;
        g.YieldOnCollect = 6;
        g.HitsLeft = 3;
    }

    private void CreateRocks(int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 pos = RandomGroundPosition(8f, 46f);
            if (Vector3.Distance(pos, LakeCenter) < LakeRadius + 2f) continue;
            if (Vector3.Distance(pos, Vector3.zero) < 6f) continue;

            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = "Pedra";
            rock.transform.position = pos;
            float s = 0.8f + (float)rng.NextDouble() * 0.9f;
            rock.transform.localScale = new Vector3(s, s * 0.7f, s);
            rock.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.5f, 0.5f, 0.52f));

            Gatherable g = rock.AddComponent<Gatherable>();
            g.Type = ResourceType.Stone;
            g.YieldPerHit = 2;
            g.YieldOnCollect = 6;
            g.HitsLeft = 3;
        }
    }

    private void CreateBushes(int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 pos = RandomGroundPosition(8f, 46f);
            if (Vector3.Distance(pos, LakeCenter) < LakeRadius + 2f) continue;
            if (Vector3.Distance(pos, Vector3.zero) < 6f) continue;
            CreateBush(pos);
        }
    }

    private void CreateBush(Vector3 pos)
    {
        GameObject bush = new GameObject("Arbusto");
        bush.transform.position = pos;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        body.name = "Folhas";
        body.transform.SetParent(bush.transform);
        body.transform.localPosition = new Vector3(0f, 0.35f, 0f);
        body.transform.localScale = new Vector3(1.2f, 0.8f, 1.2f);
        body.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.15f, 0.45f, 0.15f));
        // O colisor do corpo fica: é ele que o raycast de coleta/ataque atinge.

        // Frutinhas vermelhas
        for (int i = 0; i < 3; i++)
        {
            GameObject fruit = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fruit.name = "Fruta" + i;
            fruit.transform.SetParent(bush.transform);
            fruit.transform.localPosition = new Vector3(-0.3f + i * 0.3f, 0.75f, 0.35f);
            fruit.transform.localScale = new Vector3(0.18f, 0.18f, 0.18f);
            fruit.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.85f, 0.15f, 0.15f));
            Destroy(fruit.GetComponent<Collider>());
        }

        Gatherable g = bush.AddComponent<Gatherable>();
        g.Type = ResourceType.Food;
        g.YieldPerHit = 3;
        g.YieldOnCollect = 3;
        g.HitsLeft = 1; // um arbusto = uma coleta
    }

    // ---------- Recursos iniciais perto do avião ----------

    private void CreateStartingResources()
    {
        CreateTree(new Vector3(8f, 0f, 2f), 1f);
        CreateTree(new Vector3(-7f, 0f, 5f), 1f);
        CreateTree(new Vector3(3f, 0f, -8f), 1f);
        CreateBush(new Vector3(6f, 0f, 9f));
        CreateBush(new Vector3(-5f, 0f, -6f));

        GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rock.name = "Pedra";
        rock.transform.position = new Vector3(9f, 0f, -3f);
        rock.transform.localScale = new Vector3(1f, 0.7f, 1f);
        rock.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.5f, 0.5f, 0.52f));
        Gatherable g = rock.AddComponent<Gatherable>();
        g.Type = ResourceType.Stone;
        g.YieldPerHit = 2;
        g.YieldOnCollect = 6;
        g.HitsLeft = 3;
    }

    // ---------- Utilidades ----------

    private Vector3 RandomGroundPosition(float minRadius, float maxRadius)
    {
        float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
        float radius = minRadius + (float)rng.NextDouble() * (maxRadius - minRadius);
        return new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
    }
}
