using UnityEngine;

/// <summary>
/// Vida, fome e sede do jogador.
/// Fome e sede caem com o tempo; zeradas, tiram vida.
/// Q = comer, R = beber (teclas tratadas no PlayerController).
/// </summary>
public class SurvivalStats : MonoBehaviour
{
    public float Health = 100f;
    public float Hunger = 100f;
    public float Thirst = 100f;

    // 100 de fome em ~5 minutos; 100 de sede em ~4 minutos.
    public float HungerDrainPerSecond = 100f / 300f;
    public float ThirstDrainPerSecond = 100f / 240f;
    public float StarveDamagePerSecond = 2f;
    public float DehydrateDamagePerSecond = 2f;

    public float MaxHealth = 100f;

    private bool isDead = false;

    void Update()
    {
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.State != GameManager.GameState.Playing) return;
        if (isDead) return;

        Hunger = Mathf.Max(0f, Hunger - HungerDrainPerSecond * Time.deltaTime);
        Thirst = Mathf.Max(0f, Thirst - ThirstDrainPerSecond * Time.deltaTime);

        if (Hunger <= 0f) TakeDamage(StarveDamagePerSecond * Time.deltaTime, "Você morreu de fome.");
        if (Thirst <= 0f) TakeDamage(DehydrateDamagePerSecond * Time.deltaTime, "Você morreu de sede.");
    }

    /// <summary>Come 1 comida e recupera 30 de fome.</summary>
    public void Eat()
    {
        Inventory inv = GameManager.Instance.Inventory;
        if (inv == null || inv.Food <= 0) return;
        if (inv.Spend(ResourceType.Food, 1))
        {
            Hunger = Mathf.Min(100f, Hunger + 30f);
        }
    }

    /// <summary>Bebe 1 água e recupera 35 de sede.</summary>
    public void Drink()
    {
        Inventory inv = GameManager.Instance.Inventory;
        if (inv == null || inv.Water <= 0) return;
        if (inv.Spend(ResourceType.Water, 1))
        {
            Thirst = Mathf.Min(100f, Thirst + 35f);
        }
    }

    public void Heal(float amount)
    {
        if (isDead) return;
        Health = Mathf.Min(MaxHealth, Health + amount);
    }

    public void TakeDamage(float amount)
    {
        TakeDamage(amount, "Você foi morto.");
    }

    public void TakeDamage(float amount, string deathReason)
    {
        if (isDead) return;
        Health -= amount;
        if (Health <= 0f)
        {
            Health = 0f;
            isDead = true;
            GameManager.Instance.GameOver(deathReason);
        }
    }
}
