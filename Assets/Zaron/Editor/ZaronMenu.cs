using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Zaron.EditorTools
{
    public static class ZaronMenu
    {
        const string ScenePath = "Assets/Zaron/Scenes/Arena.unity";

        [MenuItem("ZARON/Jogar arena de teste")]
        static void PlayArena()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Luz e materiais realistas dependem do espaço de cor linear.
            if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;

            if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            else CreateArena();
            EditorApplication.isPlaying = true;
        }

        static void CreateArena()
        {
            PlayerSettings.companyName = "ZARON";
            PlayerSettings.productName = "ZARON";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Jogo").AddComponent<ArenaGame>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }
    }
}
