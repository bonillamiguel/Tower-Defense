using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// The first time someone opens this project (for example after downloading it
/// from GitHub), Unity shows an empty "Untitled" scene, since the last-opened
/// scene is stored in the Library folder, which isn't in the repo. This opens
/// the main menu instead, so pressing Play starts the game right away.
/// It never replaces a scene you already have open.
/// </summary>
[InitializeOnLoad]
public static class OpenMainMenuOnStartup
{
    // SessionState lasts until the editor closes, so this runs once per launch,
    // not after every script recompile.
    private const string CheckedKey = "TowerDefense.OpenedMainMenuOnStartup";

    static OpenMainMenuOnStartup()
    {
        if (SessionState.GetBool(CheckedKey, false))
        {
            return;
        }

        SessionState.SetBool(CheckedKey, true);

        // Wait until the editor has finished loading before touching scenes.
        EditorApplication.delayCall += OpenMainMenuIfNothingIsOpen;
    }

    private static void OpenMainMenuIfNothingIsOpen()
    {
        Scene active = SceneManager.GetActiveScene();
        bool onlyAnEmptyUntitledScene = SceneManager.sceneCount == 1
            && string.IsNullOrEmpty(active.path)
            && !active.isDirty;

        if (!onlyAnEmptyUntitledScene || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BuildScenes.MainMenuPath) != null)
        {
            EditorSceneManager.OpenScene(BuildScenes.MainMenuPath);
        }
    }
}
