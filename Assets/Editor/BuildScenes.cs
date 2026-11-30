using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Keeps the scene list in File > Build Profiles in the right order: the main
/// menu first (so a build opens on it), then every scene named Level-1,
/// Level-2, ... in number order. Any other scenes, like Unity's unused
/// SampleScene, stay listed but turned off.
/// </summary>
public static class BuildScenes
{
    public const string MainMenuPath = "Assets/Scenes/MainMenu.unity";

    private static readonly Regex LevelName = new Regex(@"^Level-(\d+)$");

    [MenuItem("Tower Defense/Update Build Scenes")]
    public static void Update()
    {
        var scenes = new List<EditorBuildSettingsScene>();

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuPath) != null)
        {
            scenes.Add(new EditorBuildSettingsScene(MainMenuPath, true));
        }

        foreach (string levelPath in FindLevels())
        {
            scenes.Add(new EditorBuildSettingsScene(levelPath, true));
        }

        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
        {
            if (!scenes.Any(scene => scene.path == existing.path))
            {
                scenes.Add(new EditorBuildSettingsScene(existing.path, false));
            }
        }

        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("Build scenes: " + string.Join(", ", scenes.Where(s => s.enabled).Select(s => s.path)));
    }

    // Every Level-N scene in the project, sorted by N (so Level-10 comes after Level-9).
    private static IEnumerable<string> FindLevels()
    {
        return AssetDatabase.FindAssets("t:Scene Level-", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(path => (path, match: LevelName.Match(System.IO.Path.GetFileNameWithoutExtension(path))))
            .Where(level => level.match.Success)
            .OrderBy(level => int.Parse(level.match.Groups[1].Value))
            .Select(level => level.path);
    }
}
