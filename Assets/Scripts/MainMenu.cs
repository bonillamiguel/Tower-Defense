using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// The title screen: Play, How to Play, and Quit. Put one of these in the
/// MainMenu scene.
/// </summary>
public class MainMenu : MonoBehaviour
{
    /// <summary>Scene name the end screens use to come back here.</summary>
    public const string SceneName = "MainMenu";

    [Tooltip("Name of the scene that Play loads. It must be in File > Build Profiles.")]
    [SerializeField] private string levelScene = "Level-1";

    // The menu is laid out for a 1920x1080 screen and scaled to fit others.
    private const float DesignHeight = 1080f;

    private bool showingHowToPlay;

    private void Start()
    {
        Time.timeScale = 1f; // In case a game ended frozen before coming back here.
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
        {
            return;
        }

        if (keyboard.enterKey.wasPressedThisFrame && !showingHowToPlay)
        {
            Play();
        }

        if (keyboard.escapeKey.wasPressedThisFrame && showingHowToPlay)
        {
            showingHowToPlay = false;
        }
    }

    private void Play()
    {
        SceneManager.LoadScene(levelScene);
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // Quit does nothing in the editor.
#else
        Application.Quit();
#endif
    }

    private void OnGUI()
    {
        float scale = Screen.height / DesignHeight;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        // A dark panel down the left side; the diorama shows on the right.
        Rect panel = new Rect(100, 0, 720, DesignHeight);
        GUI.color = new Color(0.05f, 0.07f, 0.12f, 0.75f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = Color.white;

        if (showingHowToPlay)
        {
            DrawHowToPlay(panel);
        }
        else
        {
            DrawTitle(panel);
        }
    }

    private void DrawTitle(Rect panel)
    {
        float x = panel.x + 60;
        float width = panel.width - 120;

        GUIStyle title = new GUIStyle(GUI.skin.label) { fontSize = 96, fontStyle = FontStyle.Bold, wordWrap = true };
        title.normal.textColor = new Color(1f, 0.85f, 0.3f);
        GUIStyle subtitle = new GUIStyle(GUI.skin.label) { fontSize = 30, wordWrap = true };
        GUIStyle button = new GUIStyle(GUI.skin.button) { fontSize = 40 };

        GUI.Label(new Rect(x, 180, width, 250), "TOWER\nDEFENSE", title);
        GUI.Label(new Rect(x, 430, width, 100), "Stop the UFOs before they reach the exit portal.", subtitle);

        if (GUI.Button(new Rect(x, 580, width, 90), "Play", button))
        {
            Play();
        }

        if (GUI.Button(new Rect(x, 690, width, 90), "How to Play", button))
        {
            showingHowToPlay = true;
        }

        if (GUI.Button(new Rect(x, 800, width, 90), "Quit", button))
        {
            Quit();
        }
    }

    private void DrawHowToPlay(Rect panel)
    {
        float x = panel.x + 60;
        float width = panel.width - 120;

        GUIStyle heading = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold };
        heading.normal.textColor = new Color(1f, 0.85f, 0.3f);
        GUIStyle body = new GUIStyle(GUI.skin.label) { fontSize = 30, wordWrap = true, richText = true };
        GUIStyle button = new GUIStyle(GUI.skin.button) { fontSize = 40 };

        GUI.Label(new Rect(x, 120, width, 90), "How to Play", heading);

        const string instructions =
            "UFOs fly along the road in 4 waves. If a single one reaches the exit portal, you lose. " +
            "Destroy them all to win.\n\n" +
            "<b>1</b>  Rapid Tower: short, fires fast, light damage\n" +
            "<b>2</b>  Cannon Tower: tall, slow, heavy damage, long range\n\n" +
            "<b>Left-click</b> the grass to build the selected tower. The circle shows its range: " +
            "green where you can build, red where you can't. You only get 5 towers, so choose carefully.\n\n" +
            "<b>R</b>  Restart the level\n" +
            "<b>Esc</b>  Back to this menu";

        GUI.Label(new Rect(x, 230, width, 600), instructions, body);

        if (GUI.Button(new Rect(x, 860, width, 90), "Back", button))
        {
            showingHowToPlay = false;
        }
    }
}
