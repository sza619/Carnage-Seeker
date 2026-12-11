using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>Pressing Play in the editor always starts the game from the main menu,
/// whichever scene is open, like the real build does.</summary>
[InitializeOnLoad]
static class PlayFromMainMenu
{
    static PlayFromMainMenu()
    {
        EditorSceneManager.playModeStartScene =
            AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Main Menu.unity");
    }
}
