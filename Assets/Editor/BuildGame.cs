using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DinoRescue.EditorTools
{
    public static class BuildGame
    {
        public const string ScenePath = "Assets/Scenes/AshfallValley.unity";

        [InitializeOnLoadMethod]
        private static void SetPlayScene()
        {
            EditorApplication.delayCall += () =>
            {
                var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
                if (scene)
                    EditorSceneManager.playModeStartScene = scene;
            };
        }

        [MenuItem("Dino Rescue/Open Ashfall Valley")]
        public static void OpenScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Dino Rescue/Check route")]
        public static void CheckRoute()
        {
            var trail = new Trail(File.ReadAllText("Assets/Resources/Route.csv"));
            var summary = RouteChecks.Verify(trail);
            Debug.Log(summary);
            if (!Application.isBatchMode)
                EditorUtility.DisplayDialog("Dino Rescue", summary, "OK");
        }

        [MenuItem("Dino Rescue/Build/Windows 64-bit")]
        public static void Windows()
        {
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/DinoRescue.exe");
        }

        [MenuItem("Dino Rescue/Build/Android test APK")]
        public static void AndroidTest()
        {
            Android(false);
        }

        [MenuItem("Dino Rescue/Build/Android store bundle")]
        public static void AndroidStore()
        {
            Android(true);
        }

        private static void Android(bool bundle)
        {
            if (
                bundle
                && (
                    !PlayerSettings.Android.useCustomKeystore
                    || string.IsNullOrEmpty(PlayerSettings.Android.keystoreName)
                )
            )
                throw new BuildFailedException(
                    "Choose your own upload keystore in Player Settings > Android > Publishing Settings before building a store bundle."
                );
            bool previous = EditorUserBuildSettings.buildAppBundle;
            try
            {
                EditorUserBuildSettings.buildAppBundle = bundle;
                Build(BuildTarget.Android, "Builds/Android/DinoRescue." + (bundle ? "aab" : "apk"));
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = previous;
            }
        }

        [MenuItem("Dino Rescue/Build/iOS Xcode project")]
        public static void IOS()
        {
            Build(BuildTarget.iOS, "Builds/iOS");
        }

        private static void Build(BuildTarget target, string path)
        {
            var group = BuildPipeline.GetBuildTargetGroup(target);
            if (!BuildPipeline.IsBuildTargetSupported(group, target))
                throw new BuildFailedException(
                    "Add the " + target + " build module for this Editor in Unity Hub."
                );
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            BuildReport report = BuildPipeline.BuildPlayer(
                new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = path,
                    target = target,
                    options = BuildOptions.None,
                }
            );
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Dino Rescue build result: " + report.summary.result);
            Debug.Log("Dino Rescue built at " + Path.GetFullPath(path));
        }
    }
}
