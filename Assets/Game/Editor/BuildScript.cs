using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BattleGame.EditorTools
{
    /// <summary>
    /// Menu items and command-line entry points for builds. From a terminal:
    ///   Unity.exe -batchmode -quit -projectPath . -executeMethod BattleGame.EditorTools.BuildScript.BuildAndroid
    ///   Unity.exe -batchmode -quit -projectPath . -executeMethod BattleGame.EditorTools.BuildScript.BuildWindows
    /// Output goes to Builds/.
    /// </summary>
    public static class BuildScript
    {
        const string ScenePath = "Assets/Scenes/Battle.unity";

        [MenuItem("Battle Game/Set Up Project")]
        public static void SetUp()
        {
            EnsureScene();
            PlayerSettings.companyName = "Tactia";
            PlayerSettings.productName = "Tactia";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.refought.game");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, "com.refought.game");
            // Landscape first, both ways round.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            // Desktop: start in a resizable 16:9 window rather than taking over the screen.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            EnsurePlaceholderIcon();
            AssetDatabase.SaveAssets();
            Debug.Log("Battle Game: project set up");
        }

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                // The scene only needs a camera: BattleView boots itself at runtime.
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        [MenuItem("Battle Game/Build Android APK")]
        public static void BuildAndroid()
        {
            SetUp();
            EditorUserBuildSettings.buildAppBundle = false;
            Build(BuildTarget.Android, "Builds/Android/Refought.apk");
        }

        [MenuItem("Battle Game/Build Windows")]
        public static void BuildWindows()
        {
            SetUp();
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/Refought.exe");
        }

        /// <summary>
        /// CI entry point for iOS: writes an Xcode project to build/iOS. Settings come from the command line so
        /// nothing Apple-specific lives in the repo:
        ///   -bundleId com.example.game   -teamId ABCDE12345   -buildNumber 42
        /// </summary>
        public static void BuildIOS()
        {
            SetUp();
            string bundleId = Arg("-bundleId");
            if (!string.IsNullOrEmpty(bundleId)) PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.iOS, bundleId);
            string team = Arg("-teamId");
            if (!string.IsNullOrEmpty(team)) PlayerSettings.iOS.appleDeveloperTeamID = team;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            string number = Arg("-buildNumber");
            if (!string.IsNullOrEmpty(number)) PlayerSettings.iOS.buildNumber = number;
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            // TestFlight tester builds: -testerBuild yes turns on the mock generals shop (fake purchases) so paid generals can be tried.
            // Leave it off for an App Store release build.
            if (Arg("-testerBuild") == "yes")
            {
                var target = UnityEditor.Build.NamedBuildTarget.iOS;
                PlayerSettings.GetScriptingDefineSymbols(target, out string[] defs);
                var list = new System.Collections.Generic.List<string>(defs);
                if (!list.Contains("REFOUGHT_TESTER")) list.Add("REFOUGHT_TESTER");
                PlayerSettings.SetScriptingDefineSymbols(target, list.ToArray());
            }
            Build(BuildTarget.iOS, "build/iOS");
        }

        static string Arg(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }

        const string IconPath = "Assets/Game/Art/PlaceholderIcon.png";

        /// <summary>Stores need an app icon. Until real art exists, draw a gold hex on dark red.</summary>
        static void EnsurePlaceholderIcon()
        {
            // The real icon (Brand/AppIcon-1024, wired by BrandTool) wins. This used to overwrite it on every CI build,
            // so TestFlight kept showing the old placeholder hex.
            var current = PlayerSettings.GetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, IconKind.Any);
            if (current != null && current.Length > 0 && current[0] != null) return;
            if (!File.Exists(IconPath))
            {
                const int n = 1024;
                var tex = new Texture2D(n, n, TextureFormat.RGB24, false);
                var bg = new Color(0.45f, 0.08f, 0.08f);
                var gold = new Color(0.86f, 0.64f, 0.16f);
                float c = n / 2f, r = n * 0.36f;
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // Flat-top hexagon test: |dy| <= sqrt3/2 r and |dx|*sqrt3/2 + |dy|/2 <= sqrt3/2 r.
                    float dx = Mathf.Abs(x - c), dy = Mathf.Abs(y - c), h = r * 0.8660254f;
                    bool inside = dy <= h && dx * 0.8660254f + dy * 0.5f <= h;
                    tex.SetPixel(x, y, inside ? gold : bg);
                }
                Directory.CreateDirectory(Path.GetDirectoryName(IconPath));
                File.WriteAllBytes(IconPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(IconPath);
            }
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        static void Build(BuildTarget target, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("Build " + target + ": " + report.summary.result + ", " + report.summary.totalErrors + " errors, " + path);
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
