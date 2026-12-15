using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FCG.Editor
{
    public static class SkyTools
    {
        public const string Scene = "Assets/Scenes/SkyRelay.unity";

        [MenuItem("FCG/Open Sky Relay")]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Scene);
        }

        [MenuItem("FCG/Export iOS Device")]
        public static void Export() => Build(iOSSdkVersion.DeviceSDK, "Builds/iOS");

        [MenuItem("FCG/Export iOS Simulator")]
        public static void ExportSimulator() => Build(iOSSdkVersion.SimulatorSDK, "Builds/iOSSimulator");

        [MenuItem("FCG/Build macOS")]
        public static void BuildMac()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneOSX)
                throw new InvalidOperationException("Switch to macOS in Build Profiles before building.");
            var report = BuildPipeline.BuildPlayer(new[] { Scene }, "Builds/macOS/SkyRelay.app",
                BuildTarget.StandaloneOSX, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("FCG macOS build: " + report.summary.result);
            Debug.Log("FCG macOS build succeeded: " + report.summary.outputPath);
        }

        static void Build(iOSSdkVersion sdk, string destination)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
                throw new InvalidOperationException("Switch to iOS in Build Profiles before exporting.");
            var previousSdk = PlayerSettings.iOS.sdkVersion;
            var previousArch = PlayerSettings.iOS.simulatorSdkArchitecture;
            try
            {
                PlayerSettings.iOS.sdkVersion = sdk;
                if (sdk == iOSSdkVersion.SimulatorSDK)
                    PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
                var report = BuildPipeline.BuildPlayer(new[] { Scene }, destination, BuildTarget.iOS, BuildOptions.None);
                if (report.summary.result != BuildResult.Succeeded) throw new Exception("FCG iOS export: " + report.summary.result);
                Debug.Log("FCG iOS export succeeded: " + report.summary.outputPath);
            }
            finally
            {
                PlayerSettings.iOS.simulatorSdkArchitecture = previousArch;
                PlayerSettings.iOS.sdkVersion = previousSdk;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
