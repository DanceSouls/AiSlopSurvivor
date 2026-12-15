using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Slopocalypse.EditorTools
{
    /// <summary>
    /// Zero-click setup: after scripts compile, generates/repairs the prefabs and scenes if needed,
    /// and makes the Play button always start from the MainMenu scene.
    /// </summary>
    [InitializeOnLoad]
    public static class SlopocalypseAutoSetup
    {
        static SlopocalypseAutoSetup()
        {
            EditorApplication.delayCall += Check;
        }

        static void Check()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += Check; // try again later
                return;
            }

            GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(SlopocalypseBuilder.ConfigPath);
            bool outdated = config == null || config.generatedVersion < SlopocalypseBuilder.Version;
            bool incomplete =
                !File.Exists(SlopocalypseBuilder.SystemsPrefabPath) ||
                !File.Exists(SlopocalypseBuilder.CameraPrefabPath) ||
                !File.Exists(SlopocalypseBuilder.MenuPrefabPath) ||
                !SlopocalypseBuilder.SceneIsValid(SlopocalypseBuilder.GameScenePath, SlopocalypseBuilder.SystemsPrefabPath) ||
                !SlopocalypseBuilder.SceneIsValid(SlopocalypseBuilder.MenuScenePath, SlopocalypseBuilder.MenuPrefabPath);

            if (outdated || incomplete)
            {
                Debug.Log(outdated
                    ? "[Slopocalypse] Generated content is outdated: regenerating prefabs, data and scenes."
                    : "[Slopocalypse] Missing prefabs or scenes: generating them.");
                SlopocalypseBuilder.Run(outdated);
            }
            else if (config.generatedVisualsVersion < SlopocalypseBuilder.VisualsVersion)
            {
                // Only the arena / UI / models / lighting changed: leave weapons, data and hand-edited enemies alone.
                Debug.Log("[Slopocalypse] Visuals (arena, UI, models) are outdated: regenerating them.");
                SlopocalypseBuilder.RebuildVisuals();
            }

            SetPlayModeStartScene();
        }

        static void SetPlayModeStartScene()
        {
            SceneAsset menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(SlopocalypseBuilder.MenuScenePath);
            if (menu != null) EditorSceneManager.playModeStartScene = menu;
        }

        [MenuItem("Slopocalypse/Play From Current Scene (disable menu start)", priority = 20)]
        static void PlayFromCurrentScene()
        {
            EditorSceneManager.playModeStartScene = null;
            Debug.Log("[Slopocalypse] Play now starts from the open scene (until the next script reload).");
        }
    }
}
