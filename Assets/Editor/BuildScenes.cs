using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Keeps the scene list in File > Build Profiles in the right order: the main
/// menu first (so a build opens on it), then the level. Any other scenes, like
/// Unity's unused SampleScene, stay listed but turned off.
/// </summary>
public static class BuildScenes
{
    public const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
    public const string LevelPath = "Assets/Level-1.unity";

    public static void Update()
    {
        var scenes = new List<EditorBuildSettingsScene>();

        foreach (string path in new[] { MainMenuPath, LevelPath })
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(path, true));
            }
        }

        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
        {
            if (existing.path != MainMenuPath && existing.path != LevelPath)
            {
                scenes.Add(new EditorBuildSettingsScene(existing.path, false));
            }
        }

        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("Build scenes: " + string.Join(", ", scenes.FindAll(s => s.enabled).ConvertAll(s => s.path)));
    }
}
