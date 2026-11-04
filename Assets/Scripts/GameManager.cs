using UnityEngine;

/// <summary>
/// Tracks the player's lives and ends the game when they run out.
/// Put one of these in the scene.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Tooltip("How many enemies can reach the end before the game is over.")]
    [SerializeField] private int startingLives = 3;

    public int Lives { get; private set; }
    public bool IsGameOver => Lives <= 0;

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
    }

    public void LoseLife()
    {
        if (IsGameOver)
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

    // Temporary on-screen display for greyboxing. Replace with real UI later.
    private void OnGUI()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 32 };
        string text = IsGameOver ? "GAME OVER" : $"Lives: {Lives}";
        GUI.Label(new Rect(20, 20, 400, 50), text, style);
    }
}
