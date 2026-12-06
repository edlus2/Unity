using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Inimigo com IA simples: persegue o jogador, ataca o jogador ou os muros.
/// Tipos: Zumbi (lento, corpo a corpo), ET (rápido, tiro à distância),
/// Lobo (muito rápido, corpo a corpo, deixa carne ao morrer).
/// PONTO DE TROCA (modelos 3D): o corpo é montado em BuildBody() com primitivas.
/// Para trocar, substitua BuildBody() pelo prefab do modelo 3D (zumbi, ET ou
/// lobo) mantendo este componente no objeto raiz e um colisor para o machado.
/// </summary>
public class Enemy : MonoBehaviour
{
    public enum EnemyType { Zombie, Alien, Wolf }

    public static List<Enemy> All = new List<Enemy>();

    public EnemyType Type;
    public float MaxHP = 60f;
    public float HP = 60f;
    public float Speed = 2.2f;
    public float Damage = 10f;
    public float AttackRange = 1.8f;
    public float AttackCooldown = 1.2f;
    public bool IsRanged = false;
    public float FireCooldown = 2f;

    private float attackTimer = 0f;
    private float fireTimer = 0f;
    private Transform targetTransform; // jogador ou null (usa construção)
    private Buildable targetBuildable;

    /// <summary>Cria um inimigo do tipo dado na posição dada.</summary>
    public static Enemy Spawn(EnemyType type, Vector3 position)
    {
        GameObject go = new GameObject(type.ToString());
        go.transform.position = position;
        Enemy e = go.AddComponent<Enemy>();
        e.Setup(type);
        return e;
    }

    public void Setup(EnemyType type)
    {
        Type = type;
        switch (type)
        {
            case EnemyType.Zombie:
                MaxHP = 60f; Speed = 2.2f; Damage = 10f;
                AttackRange = 1.8f; AttackCooldown = 1.2f; IsRanged = false;
                break;
            case EnemyType.Alien:
                MaxHP = 40f; Speed = 3.6f; Damage = 8f;
                AttackRange = 14f; AttackCooldown = 2f; IsRanged = true;
                break;
            case EnemyType.Wolf:
                MaxHP = 45f; Speed = 5f; Damage = 12f;
                AttackRange = 1.7f; AttackCooldown = 0.9f; IsRanged = false;
                break;
        }
        HP = MaxHP;
        BuildBody(type);
        All.Add(this);
    }

    void OnDestroy()
    {
        All.Remove(this);
    }

    void Update()
    {
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.State != GameManager.GameState.Playing) return;

        if (attackTimer > 0f) attackTimer -= Time.deltaTime;
        if (fireTimer > 0f) fireTimer -= Time.deltaTime;

        ChooseTarget();
        if (IsRanged)
        {
            UpdateRanged();
        }
        else
        {
            UpdateMelee();
        }
    }

    // ---------- Alvo: jogador perto, senão o muro mais próximo ----------

    private void ChooseTarget()
    {
        PlayerController player = GameManager.Instance.Player;
        targetTransform = null;
        targetBuildable = null;
        if (player == null) return;

        float distToPlayer = Vector3.Distance(transform.position, player.transform.position);
        if (distToPlayer < 30f)
        {
            targetTransform = player.transform;
            return;
        }

        // Longe do jogador: ataca a construção mais próxima.
        BuildSystem build = GameManager.Instance.BuildSystem;
        if (build == null) return;
        float best = 25f;
        foreach (Buildable b in build.AllBuildables)
        {
            if (b == null) continue;
            float d = Vector3.Distance(transform.position, b.transform.position);
            if (d < best)
            {
                best = d;
                targetBuildable = b;
            }
        }
        if (targetBuildable == null)
        {
            targetTransform = player.transform;
        }
    }

    private Vector3 TargetPosition()
    {
        if (targetTransform != null) return targetTransform.position;
        if (targetBuildable != null) return targetBuildable.transform.position;
        return transform.position;
    }

    // ---------- Corpo a corpo (zumbi e lobo) ----------

    private void UpdateMelee()
    {
        Vector3 targetPos = TargetPosition();
        Vector3 dir = targetPos - transform.position;
        dir.y = 0f;
        float dist = dir.magnitude;
        if (dist < 0.01f) return;

        transform.rotation = Quaternion.LookRotation(dir);
        if (dist > AttackRange)
        {
            transform.position += dir.normalized * Speed * Time.deltaTime;
        }
        else if (attackTimer <= 0f)
        {
            attackTimer = AttackCooldown;
            if (targetTransform != null)
            {
                GameManager.Instance.Stats.TakeDamage(Damage);
            }
            else if (targetBuildable != null)
            {
                targetBuildable.TakeDamage(Damage);
            }
        }
    }

    // ---------- À distância (ET) ----------

    private void UpdateRanged()
    {
        PlayerController player = GameManager.Instance.Player;
        if (player == null) return;
        Vector3 targetPos = player.transform.position;
        Vector3 dir = targetPos - transform.position;
        dir.y = 0f;
        float dist = dir.magnitude;
        if (dist < 0.01f) return;

        transform.rotation = Quaternion.LookRotation(dir);

        // Chega perto (até 12 m) e atira de lá.
        if (dist > 12f)
        {
            transform.position += dir.normalized * Speed * Time.deltaTime;
        }
        else if (fireTimer <= 0f && dist <= 16f)
        {
            fireTimer = FireCooldown;
            FireAt(player);
        }
    }

    private void FireAt(PlayerController player)
    {
        GameObject go = new GameObject("ProjetilET");
        go.transform.position = transform.position + Vector3.up * 1.5f;
        Projectile p = go.AddComponent<Projectile>();
        Vector3 aim = (player.transform.position + Vector3.up * 1f) - go.transform.position;
        p.Setup(aim, Damage);
    }

    // ---------- Dano e morte ----------

    public void TakeDamage(float amount)
    {
        HP -= amount;
        if (HP <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        // O lobo deixa carne (comida) ao morrer.
        if (Type == EnemyType.Wolf && GameManager.Instance != null)
        {
            GameManager.Instance.Inventory.Add(ResourceType.Food, 2);
        }
        Destroy(gameObject);
    }

    // ---------- Corpo (placeholder de primitivas) ----------

    private void BuildBody(EnemyType type)
    {
        if (type == EnemyType.Wolf)
        {
            BuildWolfBody();
            return;
        }

        Color bodyColor = type == EnemyType.Zombie
            ? new Color(0.35f, 0.55f, 0.25f)
            : new Color(0.55f, 0.35f, 0.75f);
        Color headColor = type == EnemyType.Zombie
            ? new Color(0.45f, 0.65f, 0.3f)
            : new Color(0.65f, 0.45f, 0.85f);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Corpo";
        body.transform.SetParent(transform);
        body.transform.localPosition = new Vector3(0f, 1f, 0f);
        body.transform.localScale = new Vector3(0.7f, 1f, 0.7f);
        body.GetComponent<Renderer>().material = PlaceholderMaterials.Get(bodyColor);

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Cabeca";
        head.transform.SetParent(transform);
        head.transform.localPosition = new Vector3(0f, 1.85f, 0f);
        head.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
        head.GetComponent<Renderer>().material = PlaceholderMaterials.Get(headColor);

        if (type == EnemyType.Alien)
        {
            // Olhos brilhantes do ET.
            for (int i = 0; i < 2; i++)
            {
                GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                eye.name = "Olho" + i;
                eye.transform.SetParent(transform);
                eye.transform.localPosition = new Vector3(-0.12f + i * 0.24f, 1.9f, 0.26f);
                eye.transform.localScale = new Vector3(0.12f, 0.12f, 0.12f);
                eye.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.4f, 1f, 0.9f));
                Destroy(eye.GetComponent<Collider>());
            }
        }
        else
        {
            // Braços do zumbi estendidos para frente.
            for (int i = 0; i < 2; i++)
            {
                GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
                arm.name = "Braco" + i;
                arm.transform.SetParent(transform);
                arm.transform.localPosition = new Vector3(-0.45f + i * 0.9f, 1.3f, 0.4f);
                arm.transform.localScale = new Vector3(0.2f, 0.2f, 0.8f);
                arm.GetComponent<Renderer>().material = PlaceholderMaterials.Get(bodyColor);
            }
        }
    }

    private void BuildWolfBody()
    {
        Color fur = new Color(0.4f, 0.35f, 0.3f);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Corpo";
        body.transform.SetParent(transform);
        body.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        body.transform.localScale = new Vector3(0.5f, 0.5f, 1.1f);
        body.GetComponent<Renderer>().material = PlaceholderMaterials.Get(fur);

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        head.name = "Cabeca";
        head.transform.SetParent(transform);
        head.transform.localPosition = new Vector3(0f, 0.75f, 0.65f);
        head.transform.localScale = new Vector3(0.4f, 0.4f, 0.45f);
        head.GetComponent<Renderer>().material = PlaceholderMaterials.Get(fur);

        // Focinho
        GameObject snout = GameObject.CreatePrimitive(PrimitiveType.Cube);
        snout.name = "Focinho";
        snout.transform.SetParent(transform);
        snout.transform.localPosition = new Vector3(0f, 0.65f, 0.95f);
        snout.transform.localScale = new Vector3(0.2f, 0.18f, 0.25f);
        snout.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.3f, 0.25f, 0.2f));

        // 4 patas
        for (int i = 0; i < 4; i++)
        {
            GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            leg.name = "Pata" + i;
            leg.transform.SetParent(transform);
            float x = (i % 2 == 0) ? -0.18f : 0.18f;
            float z = (i < 2) ? 0.4f : -0.4f;
            leg.transform.localPosition = new Vector3(x, 0.2f, z);
            leg.transform.localScale = new Vector3(0.12f, 0.4f, 0.12f);
            leg.GetComponent<Renderer>().material = PlaceholderMaterials.Get(fur);
        }
    }
}
