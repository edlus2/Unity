using UnityEngine;

/// <summary>
/// Tipos de recurso do jogo.
/// PONTO DE TROCA (modelos 3D): nada aqui — o inventário é só número.
/// </summary>
public enum ResourceType
{
    Wood,   // Madeira (de árvores)
    Stone,  // Pedra (de pedras)
    Food,   // Comida (frutas de arbustos / carne de lobo)
    Water   // Água (do lago/rio)
}

/// <summary>
/// Inventário simples do jogador: só contadores.
/// Não é MonoBehaviour: vive dentro do GameManager.
/// </summary>
public class Inventory
{
    public int Wood;
    public int Stone;
    public int Food;
    public int Water;

    public void Add(ResourceType type, int amount)
    {
        if (amount <= 0) return;
        switch (type)
        {
            case ResourceType.Wood: Wood += amount; break;
            case ResourceType.Stone: Stone += amount; break;
            case ResourceType.Food: Food += amount; break;
            case ResourceType.Water: Water += amount; break;
        }
    }

    /// <summary>Retorna true e desconta, ou false se não houver o bastante.</summary>
    public bool Spend(ResourceType type, int amount)
    {
        if (Get(type) < amount) return false;
        switch (type)
        {
            case ResourceType.Wood: Wood -= amount; break;
            case ResourceType.Stone: Stone -= amount; break;
            case ResourceType.Food: Food -= amount; break;
            case ResourceType.Water: Water -= amount; break;
        }
        return true;
    }

    public int Get(ResourceType type)
    {
        switch (type)
        {
            case ResourceType.Wood: return Wood;
            case ResourceType.Stone: return Stone;
            case ResourceType.Food: return Food;
            case ResourceType.Water: return Water;
            default: return 0;
        }
    }
}
