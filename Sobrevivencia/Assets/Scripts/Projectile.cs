using UnityEngine;

/// <summary>
/// Projétil do ET: esfera brilhante que voa em linha reta.
/// Atinge o jogador ou uma construção e some.
/// PONTO DE TROCA (modelos 3D): troque a esfera por um prefab de projétil
/// (ex.: esfera de energia) mantendo este componente.
/// </summary>
public class Projectile : MonoBehaviour
{
    public float Speed = 14f;
    public float Damage = 8f;
    public float Life = 3f;

    private Vector3 direction = Vector3.forward;

    public void Setup(Vector3 dir, float damage)
    {
        direction = dir.normalized;
        Damage = damage;
        transform.forward = direction;
    }

    void Start()
    {
        // Esfera pequena e brilhante (placeholder do projétil de energia).
        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.transform.SetParent(transform);
        ball.transform.localPosition = Vector3.zero;
        ball.transform.localScale = new Vector3(0.25f, 0.25f, 0.25f);
        ball.GetComponent<Renderer>().material = PlaceholderMaterials.Get(new Color(0.4f, 1f, 0.9f));
        Destroy(ball.GetComponent<Collider>());
    }

    void Update()
    {
        transform.position += direction * Speed * Time.deltaTime;
        Life -= Time.deltaTime;
        if (Life <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        if (GameManager.Instance == null) return;

        // Atingiu o jogador?
        PlayerController player = GameManager.Instance.Player;
        if (player != null)
        {
            Vector3 playerChest = player.transform.position + Vector3.up * 1f;
            if (Vector3.Distance(transform.position, playerChest) < 1.2f)
            {
                GameManager.Instance.Stats.TakeDamage(Damage);
                Destroy(gameObject);
                return;
            }
        }

        // Atingiu uma construção?
        BuildSystem build = GameManager.Instance.BuildSystem;
        if (build != null)
        {
            foreach (Buildable b in build.AllBuildables)
            {
                if (b == null) continue;
                if (Vector3.Distance(transform.position, b.transform.position + Vector3.up * 1f) < 1.6f)
                {
                    b.TakeDamage(Damage);
                    Destroy(gameObject);
                    return;
                }
            }
        }

        // Bateu no chão?
        if (transform.position.y <= 0.05f)
        {
            Destroy(gameObject);
        }
    }
}
