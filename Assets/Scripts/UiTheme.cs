using UnityEngine;

/// <summary>
/// The fonts the on-screen text uses. The asset lives at
/// Assets/Resources/UiTheme.asset so every scene can load it; select it there
/// to swap fonts.
/// </summary>
[CreateAssetMenu(menuName = "Tower Defense/UI Theme")]
public class UiTheme : ScriptableObject
{
    [Tooltip("Font for big headings like the game title and YOU WIN!")]
    [SerializeField] private Font titleFont;

    [Tooltip("Font for everything else: buttons, instructions, the lives and wave counter.")]
    [SerializeField] private Font bodyFont;

    private static UiTheme instance;
    private static bool triedLoading;

    private static UiTheme Instance
    {
        get
        {
            if (instance == null && !triedLoading)
            {
                instance = Resources.Load<UiTheme>("UiTheme");
                triedLoading = true;

                if (instance == null)
                {
                    Debug.LogWarning("No UiTheme in a Resources folder, so text uses Unity's default font.");
                }
            }

            return instance;
        }
    }

    /// <summary>A copy of a built-in style (like GUI.skin.label) in the theme's font and the given size.</summary>
    public static GUIStyle Style(GUIStyle baseStyle, int fontSize, bool isTitle = false)
    {
        GUIStyle style = new GUIStyle(baseStyle) { fontSize = fontSize };
        UiTheme theme = Instance;

        if (theme != null)
        {
            style.font = isTitle && theme.titleFont != null ? theme.titleFont : theme.bodyFont;
        }

        return style;
    }
}
