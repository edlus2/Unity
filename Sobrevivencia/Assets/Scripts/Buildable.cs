using UnityEngine;

/// <summary>
/// Peça construída pelo jogador (parede, chão ou telhado).
/// Tem HP e pode ser destruída pelos inimigos.
/// PONTO DE TROCA (modelos 3D): o visual é montado no BuildSystem.
/// Para trocar, substitua os primitivos criados lá por prefabs de modelo
/// 3D e mantenha este componente no objeto raiz da peça.
/// </summary>
public class Buildable : MonoBehaviour
{
    public BuildSystem.BuildPiece Piece;
    public float MaxHP = 60f;
    public float HP = 60f;

    public void Setup(BuildSystem.BuildPiece piece, float hp)
    {
        Piece = piece;
        MaxHP = hp;
        HP = hp;
    }

    public void TakeDamage(float amount)
    {
        HP -= amount;
        if (HP <= 0f)
        {
            HP = 0f;
            Destroy(gameObject);
        }
    }
}
