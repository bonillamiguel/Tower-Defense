using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Tracks lives, decides when the game is won or lost, shows the end screen,
/// and restarts the level. Put one of these in the scene.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Tooltip("How many enemies can reach the end before the game is over.")]
    [SerializeField] private int startingLives = 3;

    public int Lives { get; private set; }
    public bool IsGameOver => Lives <= 0;
    public bool HasWon { get; private set; }

    /// <summary>True once the game is won or lost, so nothing else should happen.</summary>
    public bool IsFinished => IsGameOver || HasWon;

    private EnemySpawner spawner;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("There is more than one GameManager in the scene.", this);
            enabled = false;
            return;
        }

        Instance = this;
        Lives = startingLives;
        Time.timeScale = 1f; // In case the last game ended frozen.
    }

    private void Start()
    {
        spawner = FindAnyObjectByType<EnemySpawner>();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Restart();
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            GoToMainMenu();
            return;
        }

        // You win once every wave has spawned and every enemy is gone.
        if (!IsFinished && spawner != null && spawner.AllWavesSpawned && Enemy.Active.Count == 0)
        {
            HasWon = true;
            Debug.Log("You win!");
            Time.timeScale = 0f;
        }
    }

    public void LoseLife()
    {
        if (IsFinished)
        {
            return;
        }

        Lives--;
        Debug.Log($"Lives remaining: {Lives}");

        if (IsGameOver)
        {
            Debug.Log("Game over.");
            Time.timeScale = 0f; // Freezes everything that moves using Time.deltaTime.
        }
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        Scene scene = SceneManager.GetActiveScene();

#if UNITY_EDITOR
        // Works in the editor even when the scene isn't in Build Settings.
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
            scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(scene.buildIndex);
#endif
    }

    public void GoToMainMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(MainMenu.SceneName))
        {
            Debug.LogWarning("The MainMenu scene isn't in the build yet. Run Tower Defense > Build Main Menu.");
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenu.SceneName);
    }

    // Temporary on-screen display for greyboxing. Replace with real UI later.
    private void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 32 };
        string waveText = spawner != null ? $"    Wave: {spawner.CurrentWave} / {spawner.WaveCount}" : "";
        GUI.Label(new Rect(20, 20, 800, 50), $"Lives: {Mathf.Max(Lives, 0)}{waveText}", style);

        if (IsFinished)
        {
            DrawEndScreen();
        }
    }

    private void DrawEndScreen()
    {
        // Darken the game behind the message.
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUIStyle title = new GUIStyle(GUI.skin.label)
        {
            fontSize = 72,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
        };
        title.normal.textColor = HasWon ? new Color(0.4f, 1f, 0.4f) : new Color(1f, 0.35f, 0.35f);

        GUIStyle subtitle = new GUIStyle(GUI.skin.label) { fontSize = 28, alignment = TextAnchor.MiddleCenter };
        GUIStyle button = new GUIStyle(GUI.skin.button) { fontSize = 28 };

        float centerX = Screen.width / 2f;
        float centerY = Screen.height / 2f;

        string heading = HasWon ? "YOU WIN!" : "GAME OVER";
        string detail = HasWon ? "Every wave defeated." : "A UFO made it to the end of the path.";

        GUI.Label(new Rect(centerX - 400, centerY - 140, 800, 100), heading, title);
        GUI.Label(new Rect(centerX - 400, centerY - 50, 800, 50), detail, subtitle);

        if (GUI.Button(new Rect(centerX - 250, centerY + 20, 240, 60), "Restart", button))
        {
            Restart();
        }

        if (GUI.Button(new Rect(centerX + 10, centerY + 20, 240, 60), "Main Menu", button))
        {
            GoToMainMenu();
        }

        GUI.Label(new Rect(centerX - 400, centerY + 90, 800, 40), "or press R to restart, Esc for the menu", subtitle);
    }
}
