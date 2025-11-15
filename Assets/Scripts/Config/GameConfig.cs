using UnityEngine;

public class GameConfig : MonoBehaviour
{
    public static GameConfig Instance { get; private set; }

    [Header("Backend URLs")]
    public string usersApiUrl = "http://localhost:8000/api/v1";
    public string gamesApiUrl = "http://localhost:8001/api/v1";
    public string gameLogicWsUrl = "http://localhost:8002";

    [Header("Screen Settings")]
    public int screenWidth = 1360;
    public int screenHeight = 765;

    [Header("Game Settings")]
    public float fps = 60f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // Leer variables de entorno si existen
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("USERS_API_URL")))
            usersApiUrl = Environment.GetEnvironmentVariable("USERS_API_URL");
        
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GAMES_API_URL")))
            gamesApiUrl = Environment.GetEnvironmentVariable("GAMES_API_URL");
        
        if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GAME_LOGIC_WS_URL")))
            gameLogicWsUrl = Environment.GetEnvironmentVariable("GAME_LOGIC_WS_URL");
    }
}