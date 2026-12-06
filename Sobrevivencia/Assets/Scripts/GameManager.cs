using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Bootstrap do jogo: vive no GameObject "Bootstrap" da cena Main.
/// Cria o mundo, o jogador, o sol, os sistemas e a interface — tudo em runtime.
/// A cena .unity é mínima de propósito (Main Camera + Bootstrap).
/// Estados: Menu -> Playing -> GameOver.
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum GameState { Menu, Playing, GameOver }

    public static GameManager Instance;

    public GameState State = GameState.Menu;
    public Inventory Inventory;
    public SurvivalStats Stats;
    public PlayerController Player;
    public WorldBuilder World;
    public DayNightCycle DayNight;
    public BuildSystem BuildSystem;
    public WaveManager WaveManager;
    public UIManager UI;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        Inventory = new Inventory();
        BuildWorldAndSystems();

        State = GameState.Menu;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        UI.ShowMenu();
    }

    private void BuildWorldAndSystems()
    {
        World = new GameObject("World").AddComponent<WorldBuilder>();
        World.BuildWorld();

        GameObject playerObj = new GameObject("Player");
        playerObj.transform.position = World.PlayerSpawn;
        playerObj.AddComponent<CharacterController>();
        Player = playerObj.AddComponent<PlayerController>();
        Stats = playerObj.AddComponent<SurvivalStats>();

        DayNight = new GameObject("DayNight").AddComponent<DayNightCycle>();
        DayNight.Setup();

        BuildSystem = new GameObject("BuildSystem").AddComponent<BuildSystem>();
        WaveManager = new GameObject("WaveManager").AddComponent<WaveManager>();

        UI = new GameObject("UI").AddComponent<UIManager>();
        UI.Setup();
    }

    void Update()
    {
        // Esc volta ao menu (recarrega a cena, que recomeça no menu).
        if (State == GameState.Playing && Input.GetKeyDown(KeyCode.Escape))
        {
            ReturnToMenu();
        }
    }

    /// <summary>Botão INICIAR JOGO.</summary>
    public void StartGame()
    {
        State = GameState.Playing;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        UI.ShowHUD();
    }

    /// <summary>Botão JOGAR DE NOVO (recarrega a cena do zero).</summary>
    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GameOver(string reason)
    {
        if (State == GameState.GameOver) return;
        State = GameState.GameOver;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        UI.ShowGameOver(reason);
    }

    /// <summary>Volta ao menu inicial (recarrega a cena do zero).</summary>
    public void ReturnToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    /// <summary>Botão SAIR (no editor não faz nada visível).</summary>
    public void QuitGame()
    {
        Application.Quit();
    }
}
