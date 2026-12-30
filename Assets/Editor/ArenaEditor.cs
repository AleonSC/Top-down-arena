using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Arena.EditorTools
{
    /// Creates the (empty) main scene and build settings on first open, and adds
    /// an "Arena" menu with a one-click Windows build.
    [InitializeOnLoad]
    static class ArenaEditor
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string BuildPath = "Build/VectorSectorArena/Vector Sector Arena.exe";

        static ArenaEditor()
        {
            EditorApplication.delayCall += EnsureSetup;
            EditorApplication.delayCall += EnsureInput;
        }

        static void EnsureSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("Arena: created " + ScenePath + ". Press Play to run the game.");
            }
            if (EditorBuildSettings.scenes.Length == 0)
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.productName = "Top-Down Arena";  // the old name, kept: settings and saves live under it (Game/GameTitle.cs puts the new one on the window)
            PlayerSettings.runInBackground = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            // Gamma, not Linear (a new Unity 6 project's default): the game draws with raw vertex colours, which Unity
            // doesn't convert in Linear, so there every colour and see-through layer came out lighter and greyer and
            // glows and fades blended differently from the mockups (which blend like any browser: in gamma).
            if (PlayerSettings.colorSpace != ColorSpace.Gamma)
            {
                PlayerSettings.colorSpace = ColorSpace.Gamma;
                Debug.Log("Arena: switched the colour space to Gamma so colours, glows and fades look as designed (it was " + "Linear).");
            }
        }

        /// The game reads keys and the mouse with UnityEngine.Input, which throws on every read when Active Input Handling is
        /// "Input System Package (New)" (a new Unity 6 project's default, and what installing that package offers to pick).
        /// Then it's set to Both, which Unity only takes up when it restarts.
        static void EnsureInput()
        {
            const int newOnly = 1, both = 2;  // (0 is the old Input Manager alone)
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets.Length == 0)
                return;
            var settings = new SerializedObject(assets[0]);
            var handler = settings.FindProperty("activeInputHandler");  // (PlayerSettings has no public member for it)
            if (handler == null || handler.intValue != newOnly)
                return;
            handler.intValue = both;
            settings.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            Debug.LogWarning("Arena: switched Active Input Handling to Both, since the game reads keys and the mouse the old way. Restart Unity for it to take effect.");
            if (!Application.isBatchMode
                && EditorUtility.DisplayDialog("Restart Unity", "Keys and the mouse were switched off for this game in Player Settings. That's fixed now, but Unity has to restart for it to take effect.", "Restart now", "Later")
                && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorApplication.OpenProject(Directory.GetCurrentDirectory());
        }

        [MenuItem("Arena/Build Windows Game")]
        static void BuildWindows()
        {
            EnsureSetup();
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = BuildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("Arena: built " + BuildPath + ". Zip the whole VectorSectorArena folder and send it to your friend.");
                EditorUtility.RevealInFinder(BuildPath);
            }
            else
            {
                Debug.LogError("Arena: build " + report.summary.result + ". Is Windows Build Support installed for this Unity version (Unity Hub → Installs → Add modules)?");
            }
        }

        [MenuItem("Arena/Open Main Scene")]
        static void OpenScene()
        {
            EnsureSetup();
            EditorSceneManager.OpenScene(ScenePath);
        }
    }
}
