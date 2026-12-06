using UnityEngine;

/// <summary>
/// Ondas noturnas: a cada noite um evento diferente, avisado na tela.
/// Noite 1: ATAQUE ZUMBI! | Noite 2: INVASÃO ET! | Noite 3: MATILHA DE LOBOS!
/// Depois o ciclo repete, com mais inimigos a cada noite.
/// Sobreviver à noite dá +2 comida e +2 água.
/// </summary>
public class WaveManager : MonoBehaviour
{
    public int NightNumber = 0;
    public bool WaveActive = false;

    private bool rewardGiven = false;

    public void OnNightStart()
    {
        NightNumber++;
        WaveActive = true;
        rewardGiven = false;

        Enemy.EnemyType type;
        string banner;
        switch (NightNumber % 3)
        {
            case 1:
                type = Enemy.EnemyType.Zombie;
                banner = "ATAQUE ZUMBI!";
                break;
            case 2:
                type = Enemy.EnemyType.Alien;
                banner = "INVASÃO ET!";
                break;
            default:
                type = Enemy.EnemyType.Wolf;
                banner = "MATILHA DE LOBOS!";
                break;
        }

        int count = 4 + NightNumber * 2;
        float angleOffset = Random.Range(0f, Mathf.PI * 2f);
        for (int i = 0; i < count; i++)
        {
            float angle = angleOffset + (i * Mathf.PI * 2f / count);
            Vector3 pos = new Vector3(Mathf.Cos(angle) * 44f, 0f, Mathf.Sin(angle) * 44f);
            Enemy.Spawn(type, pos);
        }

        GameManager.Instance.UI.ShowEventBanner(banner + "  (Noite " + NightNumber + ")");
    }

    void Update()
    {
        if (!WaveActive) return;
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.State != GameManager.GameState.Playing) return;

        if (Enemy.All.Count == 0 && !rewardGiven)
        {
            rewardGiven = true;
            WaveActive = false;
            GameManager.Instance.Inventory.Add(ResourceType.Food, 2);
            GameManager.Instance.Inventory.Add(ResourceType.Water, 2);
            GameManager.Instance.UI.ShowEventBanner("Noite sobrevivida! +2 comida, +2 água");
        }
    }
}
