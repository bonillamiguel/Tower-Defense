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

        GUIStyle title = UiTheme.Style(GUI.skin.label, 96, isTitle: true);
        title.wordWrap = true;
        title.normal.textColor = new Color(1f, 0.85f, 0.3f);
        GUIStyle subtitle = UiTheme.Style(GUI.skin.label, 30);
        subtitle.wordWrap = true;
        GUIStyle button = UiTheme.Style(GUI.skin.button, 40);

        // Each block is placed below the last one at its real height, so text
        // never gets cut off, whatever the font.
        float y = 160;
        y = DrawText(x, y, width, "TOWER\nDEFENSE", title) + 20;
        y = DrawText(x, y, width, "Stop the UFOs before they reach the exit portal.", subtitle) + 50;

        if (GUI.Button(new Rect(x, y, width, ButtonHeight), "Play", button))
        {
            Play();
        }

        y += ButtonHeight + ButtonGap;

        if (GUI.Button(new Rect(x, y, width, ButtonHeight), "How to Play", button))
        {
            showingHowToPlay = true;
        }

        y += ButtonHeight + ButtonGap;

        if (GUI.Button(new Rect(x, y, width, ButtonHeight), "Quit", button))
        {
            Quit();
        }
    }

    private void DrawHowToPlay(Rect panel)
    {
        float x = panel.x + 60;
        float width = panel.width - 120;

        GUIStyle heading = UiTheme.Style(GUI.skin.label, 64, isTitle: true);
        heading.normal.textColor = new Color(1f, 0.85f, 0.3f);
        GUIStyle body = UiTheme.Style(GUI.skin.label, 30);
        body.wordWrap = true;
        body.richText = true;
        GUIStyle button = UiTheme.Style(GUI.skin.button, 40);

        const string instructions =
            "UFOs fly along the road in waves. If a single one reaches the exit portal, you lose. " +
            "Destroy them all to win.\n\n" +
            "<b>1</b>  Rapid Tower: short, fires fast, light damage\n" +
            "<b>2</b>  Cannon Tower: tall, slow, heavy damage, long range\n" +
            "<b>3</b>  Sniper Tower: huge range, very slow, arrows pierce up to 3 UFOs\n\n" +
            "<b>Left-click</b> the grass to build the selected tower. The circle shows its range: " +
            "green where you can build, red where you can't. You only get 5 towers, so choose carefully.\n\n" +
            "<b>Scroll</b>  Zoom in and out. <b>WASD</b> or arrows move the view while zoomed in.\n\n" +
            "<b>Space</b>  Skip the countdown and send the next wave now\n" +
            "<b>R</b>  Restart the level\n" +
            "<b>Esc</b>  Back to this menu";

        float y = DrawText(x, 100, width, "How to Play", heading) + 30;

        // The Back button sits at the bottom; shrink the instructions until they fit above it.
        float backY = DesignHeight - 100 - ButtonHeight;
        float available = backY - 30 - y;

        while (body.fontSize > 16 && body.CalcHeight(new GUIContent(instructions), width) > available)
        {
            body.fontSize -= 2;
        }

        DrawText(x, y, width, instructions, body);

        if (GUI.Button(new Rect(x, backY, width, ButtonHeight), "Back", button))
        {
            showingHowToPlay = false;
        }
    }

    private const float ButtonHeight = 90f;
    private const float ButtonGap = 20f;

    // Draws wrapped text at its full height and returns the y just below it.
    private static float DrawText(float x, float y, float width, string text, GUIStyle style)
    {
        float height = style.CalcHeight(new GUIContent(text), width);
        GUI.Label(new Rect(x, y, width, height), text, style);
        return y + height;
    }
}
