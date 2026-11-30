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

    [Tooltip("Background color around the edges of the map.")]
    [SerializeField] private Color skyColor = new Color(0.55f, 0.78f, 0.95f);

    public int Lives { get; private set; }
    public bool IsGameOver => Lives <= 0;
    public bool HasWon { get; private set; }

    /// <summary>True once the game is won or lost, so nothing else should happen.</summary>
    public bool IsFinished => IsGameOver || HasWon;

    private EnemySpawner spawner;

    // The HUD strip covers y = 0 to HudStripBottom. The lives line sits above
    // HudLineSplit and TowerPlacer's tower selection line below it.
    public const float HudLineSplit = 66f;
    public const float HudStripBottom = 108f;

    /// <summary>Draws one horizontal band of the dark HUD strip, full screen width.</summary>
    public static void DrawHudStrip(float top, float bottom)
    {
        GUI.color = new Color(0f, 0f, 0f, 0.5f);
        GUI.DrawTexture(new Rect(0, top, Screen.width, bottom - top), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    // Levels are scenes named Level-1, Level-2, ... and play in that order.
    private const string LevelPrefix = "Level-";

    /// <summary>This level's number, or 0 if the scene isn't named Level-N.</summary>
    public int LevelNumber { get; private set; }

    /// <summary>The scene that comes after this one, or null if this is the last level.</summary>
    public string NextLevel { get; private set; }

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

        // The camera looks down at the map, so a skybox would only show its muddy
        // "ground" half around the edges. A flat sky color looks cleaner.
        if (Camera.main != null)
        {
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = skyColor;

            // Scroll-wheel zoom in every level, without adding it to each scene by hand.
            if (!Camera.main.TryGetComponent(out CameraZoom _))
            {
                Camera.main.gameObject.AddComponent<CameraZoom>();
            }
        }

        string sceneName = SceneManager.GetActiveScene().name;

        if (sceneName.StartsWith(LevelPrefix) && int.TryParse(sceneName.Substring(LevelPrefix.Length), out int number))
        {
            LevelNumber = number;
            string next = LevelPrefix + (number + 1);

            // Only offer the next level if it exists and is in File > Build Profiles.
            NextLevel = Application.CanStreamedLevelBeLoaded(next) ? next : null;
        }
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

        if (!IsFinished && spawner != null && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            spawner.StartNextWaveNow();
        }

        if (HasWon && NextLevel != null && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
        {
            GoToNextLevel();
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

    public void GoToNextLevel()
    {
        if (NextLevel == null)
        {
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(NextLevel);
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
        // A dark strip across the top keeps the HUD readable over the map. This is
        // the top half; TowerPlacer draws the bottom half behind its own line, since
        // Unity doesn't guarantee which script's OnGUI draws first.
        DrawHudStrip(0f, HudLineSplit);

        GUIStyle style = UiTheme.Style(GUI.skin.label, 32);
        string levelText = LevelNumber > 0 ? $"Level {LevelNumber}    " : "";
        string waveText = spawner != null ? $"    Wave: {spawner.CurrentWave} / {spawner.WaveCount}" : "";
        GUI.Label(new Rect(20, 20, 900, 50), $"{levelText}Lives: {Mathf.Max(Lives, 0)}{waveText}", style);

        if (!IsFinished && spawner != null && spawner.IsCountingDown)
        {
            DrawCountdown();
        }

        if (IsFinished)
        {
            DrawEndScreen();
        }
    }

    // "WAVE 2 IN 4   Space: start now", right-aligned on the HUD's top line,
    // so it never covers the map.
    private void DrawCountdown()
    {
        int seconds = Mathf.CeilToInt(spawner.Countdown);
        GUIContent heading = new GUIContent($"WAVE {spawner.CurrentWave + 1} IN {seconds}");
        GUIContent hint = new GUIContent("Space: start now");

        GUIStyle big = UiTheme.Style(GUI.skin.label, 36, isTitle: true);
        big.normal.textColor = new Color(1f, 0.85f, 0.3f);
        GUIStyle small = UiTheme.Style(GUI.skin.label, 24);

        Vector2 headingSize = big.CalcSize(heading);
        Vector2 hintSize = small.CalcSize(hint);
        const float gap = 24f;
        const float rightMargin = 24f;

        // Both pieces centered vertically on the top line, which ends at HudLineSplit.
        float lineCenter = HudLineSplit / 2f + 6f;
        float hintX = Screen.width - rightMargin - hintSize.x;
        float headingX = hintX - gap - headingSize.x;

        GUI.Label(new Rect(headingX, lineCenter - headingSize.y / 2f, headingSize.x, headingSize.y), heading, big);
        GUI.Label(new Rect(hintX, lineCenter - hintSize.y / 2f, hintSize.x, hintSize.y), hint, small);
    }

    private void DrawEndScreen()
    {
        // Darken the game behind the message.
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUIStyle title = UiTheme.Style(GUI.skin.label, 72, isTitle: true);
        title.alignment = TextAnchor.MiddleCenter;
        title.normal.textColor = HasWon ? new Color(0.4f, 1f, 0.4f) : new Color(1f, 0.35f, 0.35f);

        GUIStyle subtitle = UiTheme.Style(GUI.skin.label, 28);
        subtitle.alignment = TextAnchor.MiddleCenter;
        GUIStyle button = UiTheme.Style(GUI.skin.button, 28);

        float centerX = Screen.width / 2f;
        float centerY = Screen.height / 2f;

        bool hasNextLevel = HasWon && NextLevel != null;

        string heading;
        string detail;

        if (!HasWon)
        {
            heading = "GAME OVER";
            detail = "A UFO made it to the exit portal.";
        }
        else if (hasNextLevel)
        {
            heading = LevelNumber > 0 ? $"LEVEL {LevelNumber} COMPLETE" : "LEVEL COMPLETE";
            detail = "Every wave defeated. On to the next one!";
        }
        else
        {
            heading = "YOU WIN!";
            detail = LevelNumber > 1 ? "You beat every level." : "Every wave defeated.";
        }

        GUI.Label(new Rect(centerX - 600, centerY - 140, 1200, 100), heading, title);
        GUI.Label(new Rect(centerX - 400, centerY - 50, 800, 50), detail, subtitle);

        // A row of buttons, centered: Next Level (when there is one), Restart, Main Menu.
        const float buttonWidth = 240f;
        const float gap = 20f;
        int buttonCount = hasNextLevel ? 3 : 2;
        float x = centerX - (buttonCount * buttonWidth + (buttonCount - 1) * gap) / 2f;

        if (hasNextLevel)
        {
            if (GUI.Button(new Rect(x, centerY + 20, buttonWidth, 60), "Next Level", button))
            {
                GoToNextLevel();
            }

            x += buttonWidth + gap;
        }

        if (GUI.Button(new Rect(x, centerY + 20, buttonWidth, 60), "Restart", button))
        {
            Restart();
        }

        x += buttonWidth + gap;

        if (GUI.Button(new Rect(x, centerY + 20, buttonWidth, 60), "Main Menu", button))
        {
            GoToMainMenu();
        }

        string keys = hasNextLevel
            ? "Enter for the next level, R to restart, Esc for the menu"
            : "or press R to restart, Esc for the menu";
        GUI.Label(new Rect(centerX - 500, centerY + 90, 1000, 40), keys, subtitle);
    }
}
