using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Construção: B abre/fecha o modo construir, 1-4 escolhem a peça,
/// R gira, clique coloca (com grade de 1 m). As peças custam recursos
/// e têm HP — os inimigos podem destruí-las.
/// PONTO DE TROCA (modelos 3D): as peças são montadas em CreatePiece()
/// com primitivas. Para trocar, substitua o conteúdo de cada case pelo
/// prefab do modelo 3D (parede de madeira, parede de pedra, chão, telhado)
/// mantendo o componente Buildable no objeto raiz da peça.
/// </summary>
public class BuildSystem : MonoBehaviour
{
    public enum BuildPiece { WoodWall, StoneWall, Floor, Roof }

    public bool IsBuilding = false;
    public BuildPiece SelectedPiece = BuildPiece.WoodWall;
    public List<Buildable> AllBuildables = new List<Buildable>();

    private GameObject ghost;
    private float ghostRotationY = 0f;
    private Camera playerCamera;

    // Custos e HP de cada peça.
    public static ResourceType CostType(BuildPiece piece)
    {
        return piece == BuildPiece.StoneWall ? ResourceType.Stone : ResourceType.Wood;
    }

    public static int CostAmount(BuildPiece piece)
    {
        switch (piece)
        {
            case BuildPiece.WoodWall: return 5;
            case BuildPiece.StoneWall: return 8;
            case BuildPiece.Floor: return 4;
            case BuildPiece.Roof: return 6;
            default: return 5;
        }
    }

    public static float PieceHP(BuildPiece piece)
    {
        switch (piece)
        {
            case BuildPiece.WoodWall: return 60f;
            case BuildPiece.StoneWall: return 140f;
            case BuildPiece.Floor: return 40f;
            case BuildPiece.Roof: return 40f;
            default: return 60f;
        }
    }

    public static string PieceName(BuildPiece piece)
    {
        switch (piece)
        {
            case BuildPiece.WoodWall: return "Parede de Madeira";
            case BuildPiece.StoneWall: return "Parede de Pedra";
            case BuildPiece.Floor: return "Chão";
            case BuildPiece.Roof: return "Telhado";
            default: return "Peça";
        }
    }

    void Awake()
    {
        playerCamera = Camera.main;
    }

    void Update()
    {
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.State != GameManager.GameState.Playing)
        {
            if (ghost != null) ghost.SetActive(false);
            return;
        }

        // Limpa peças destruídas da lista.
        AllBuildables.RemoveAll(b => b == null);

        if (!IsBuilding)
        {
            if (ghost != null) ghost.SetActive(false);
            return;
        }

        UpdateGhost();

        // Clique direito também sai do modo construir.
        if (Input.GetMouseButtonDown(1))
        {
            ToggleBuildMode();
            return;
        }
        if (Input.GetMouseButtonDown(0))
        {
            TryPlace();
        }
    }

    public void ToggleBuildMode()
    {
        IsBuilding = !IsBuilding;
        if (IsBuilding && ghost == null) CreateGhost();
        if (ghost != null) ghost.SetActive(IsBuilding);
    }

    public void SelectPiece(int index)
    {
        if (index < 0 || index > 3) return;
        SelectedPiece = (BuildPiece)index;
        UpdateGhostShape();
    }

    public void RotateGhost()
    {
        ghostRotationY += 90f;
        if (ghostRotationY >= 360f) ghostRotationY -= 360f;
    }

    // ---------- Fantasma (pré-visualização) ----------

    private void CreateGhost()
    {
        ghost = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ghost.name = "FantasmaConstrucao";
        ghost.GetComponent<Renderer>().material = PlaceholderMaterials.GetTransparent(Color.green);
        Destroy(ghost.GetComponent<Collider>());
        UpdateGhostShape();
    }

    private void UpdateGhostShape()
    {
        if (ghost == null) return;
        switch (SelectedPiece)
        {
            case BuildPiece.WoodWall:
            case BuildPiece.StoneWall:
                ghost.transform.localScale = new Vector3(2f, 2.4f, 0.2f);
                break;
            case BuildPiece.Floor:
                ghost.transform.localScale = new Vector3(2f, 0.15f, 2f);
                break;
            case BuildPiece.Roof:
                ghost.transform.localScale = new Vector3(2.3f, 0.15f, 2.3f);
                break;
        }
    }

    private void UpdateGhost()
    {
        if (ghost == null || playerCamera == null) return;
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        RaycastHit hit;
        if (!Physics.Raycast(ray, out hit, 14f))
        {
            ghost.SetActive(false);
            return;
        }
        ghost.SetActive(true);
        Vector3 p = hit.point;
        p.x = Mathf.Round(p.x);
        p.z = Mathf.Round(p.z);
        p.y = SelectedPiece == BuildPiece.Floor ? 0.08f : 1.2f;
        ghost.transform.position = p;
        ghost.transform.rotation = Quaternion.Euler(0f, ghostRotationY, 0f);
    }

    // ---------- Colocar a peça ----------

    private void TryPlace()
    {
        if (ghost == null || !ghost.activeSelf) return;

        Vector3 pos = ghost.transform.position;
        // Não deixa colocar dentro do jogador.
        if (GameManager.Instance.Player != null &&
            Vector3.Distance(pos, GameManager.Instance.Player.transform.position) < 1.5f)
        {
            return;
        }

        ResourceType costType = CostType(SelectedPiece);
        int cost = CostAmount(SelectedPiece);
        if (!GameManager.Instance.Inventory.Spend(costType, cost))
        {
            GameManager.Instance.UI.ShowInteractHint("Recursos insuficientes!");
            return;
        }

        CreatePiece(SelectedPiece, pos, ghostRotationY);
    }

    private void CreatePiece(BuildPiece piece, Vector3 pos, float rotY)
    {
        GameObject root = new GameObject("Peca_" + piece);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, rotY, 0f);

        switch (piece)
        {
            case BuildPiece.WoodWall:
                AddBox(root, new Vector3(2f, 2.4f, 0.2f), new Vector3(0f, 1.2f, 0f), new Color(0.55f, 0.4f, 0.22f));
                AddBox(root, new Vector3(2f, 0.2f, 0.3f), new Vector3(0f, 2.45f, 0f), new Color(0.45f, 0.32f, 0.18f));
                break;
            case BuildPiece.StoneWall:
                AddBox(root, new Vector3(2f, 2.4f, 0.35f), new Vector3(0f, 1.2f, 0f), new Color(0.55f, 0.55f, 0.58f));
                break;
            case BuildPiece.Floor:
                AddBox(root, new Vector3(2f, 0.15f, 2f), new Vector3(0f, 0.08f, 0f), new Color(0.65f, 0.5f, 0.3f));
                break;
            case BuildPiece.Roof:
                GameObject roof = AddBox(root, new Vector3(2.3f, 0.12f, 2.3f), new Vector3(0f, 2.5f, 0f), new Color(0.5f, 0.15f, 0.12f));
                roof.transform.localRotation = Quaternion.Euler(25f, 0f, 0f);
                break;
        }

        Buildable b = root.AddComponent<Buildable>();
        b.Setup(piece, PieceHP(piece));
        AllBuildables.Add(b);
    }

    private GameObject AddBox(GameObject parent, Vector3 size, Vector3 localPos, Color color)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.transform.SetParent(parent.transform);
        box.transform.localPosition = localPos;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().material = PlaceholderMaterials.Get(color);
        return box;
    }
}
