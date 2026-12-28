using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Zaron.EditorTools
{
    public static class ZaronMenu
    {
        const string ScenePath = "Assets/Zaron/Scenes/Arena.unity";
        const string BuildPath = "Builds/ZARON/ZARON.exe";

        [MenuItem("ZARON/Jogar arena de teste")]
        static void PlayArena()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Prepare();
            EditorApplication.isPlaying = true;
        }

        /// <summary>Gera o jogo para computador: uma pasta com o ZARON.exe, que roda sem o Unity.</summary>
        [MenuItem("ZARON/Gerar jogo para Windows")]
        static void BuildWindows()
        {
            if (EditorApplication.isPlaying)
            {
                Tell("Pare o jogo antes: clique no botão de tocar, no alto da tela.");
                return;
            }
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            {
                Tell("Falta o módulo do Windows. No Unity Hub, em Instalações, abra as opções desta versão, escolha Adicionar módulos e marque Windows Build Support.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Prepare();
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            BuildPlayerOptions options = new BuildPlayerOptions();
            options.scenes = new[] { ScenePath };
            options.locationPathName = BuildPath;
            options.targetGroup = BuildTargetGroup.Standalone;
            options.target = BuildTarget.StandaloneWindows64;
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Tell("Não deu certo. Os erros aparecem em vermelho na janela Console.");
                return;
            }
            EditorUtility.RevealInFinder(BuildPath);
            Tell("Pronto! Na pasta que abriu, clique duas vezes em ZARON.exe para jogar.\n\nPara passar a outra pessoa, mande a pasta ZARON inteira, não só esse arquivo.");
        }

        static void Tell(string message)
        {
            EditorUtility.DisplayDialog("ZARON", message, "OK");
        }

        /// <summary>Deixa a cena e o projeto prontos para jogar ou gerar.</summary>
        static void Prepare()
        {
            PlayerSettings.companyName = "ZARON";
            PlayerSettings.productName = "ZARON";
            // Luz e materiais realistas dependem do espaço de cor linear.
            if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;

            if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
            else CreateArena();
        }

        static void CreateArena()
        {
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
