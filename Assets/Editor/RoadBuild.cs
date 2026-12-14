using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
#if UNITY_ANDROID
using Unity.Android.Types;
using DebugSymbols = UnityEditor.Android.UserBuildSettings.DebugSymbols;
#endif

namespace RenkYolu.Editor
{
    public static class RoadBuild
    {
        internal static bool SigningPlayBundle { get; private set; }

        [MenuItem("Huehop Atlas/Build Android APK")]
        public static void Android() => BuildAndroid(false);

        [MenuItem("Huehop Atlas/Build Android App Bundle")]
        public static void AndroidBundle() => BuildAndroid(true);

        [MenuItem("Huehop Atlas/Build Windows")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, OutputPath("Builds/Windows/HuehopAtlas.exe"));

        private static void BuildAndroid(bool bundle)
        {
#if UNITY_ANDROID
            string mode = Environment.GetEnvironmentVariable("HUEHOP_PLAY_RELEASE");
            if (!string.IsNullOrEmpty(mode) && mode != "0" && mode != "1" && mode != "closed")
                throw new BuildFailedException("HUEHOP_PLAY_RELEASE must be 0, closed or 1.");
            bool closed = mode == "closed";
            bool release = mode == "1" || closed;
            if (release && !bundle)
                throw new BuildFailedException("Use RoadBuild.AndroidBundle for a Google Play release.");

            var signer = release ? new RoadPlaySigning(closed) : null;
            string location = OutputPath(!bundle ? "Builds/HuehopAtlas.apk" :
                closed ? "Builds/HuehopAtlas-closed.aab" :
                release ? "Builds/HuehopAtlas.aab" : "Builds/HuehopAtlas-test.aab");
            // A failed signing attempt must never leave a debug bundle at the release path.
            string staging = release ? Path.Combine(Path.GetDirectoryName(location),
                $"HuehopAtlas-staging-{Guid.NewGuid():N}.aab") : location;
            bool previousBundle = EditorUserBuildSettings.buildAppBundle;
            bool previousExport = EditorUserBuildSettings.exportAsGoogleAndroidProject;
            bool previousKeystore = PlayerSettings.Android.useCustomKeystore;
            bool previousMinify = PlayerSettings.Android.minifyRelease;
            var previousSymbols = DebugSymbols.level;
            var previousFormat = DebugSymbols.format;
            try
            {
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                EditorUserBuildSettings.buildAppBundle = bundle;
                PlayerSettings.Android.useCustomKeystore = false;
                if (release)
                {
                    // Ship the exact R8 and native symbol data with each signed Play build.
                    PlayerSettings.Android.minifyRelease = true;
                    DebugSymbols.level = DebugSymbolLevel.SymbolTable;
                    DebugSymbols.format = DebugSymbolFormat.IncludeInBundle;
                }
                SigningPlayBundle = release;
                RoadPlaySigning.WithoutPasswords(() => Build(BuildTarget.Android, staging));
                if (release)
                {
                    signer.SignAndVerify(staging);
                    if (File.Exists(location)) File.Replace(staging, location, null);
                    else File.Move(staging, location);
                    Debug.Log("Verified Google Play upload signature on " + location);
                }
                else
                {
                    Debug.Log("Local Android test build with debug signing. Do not upload to Play.");
                }
            }
            finally
            {
                SigningPlayBundle = false;
                DebugSymbols.format = previousFormat;
                DebugSymbols.level = previousSymbols;
                PlayerSettings.Android.minifyRelease = previousMinify;
                PlayerSettings.Android.useCustomKeystore = previousKeystore;
                EditorUserBuildSettings.buildAppBundle = previousBundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = previousExport;
                if (release) File.Delete(staging);
            }
#else
            throw new BuildFailedException("Switch to Android first or pass -buildTarget Android to Unity.");
#endif
        }

        private static string OutputPath(string defaultPath)
        {
            string location = Path.GetFullPath(Argument("-roadOutput") ?? defaultPath);
            string extension = Path.GetExtension(defaultPath);
            if (!string.Equals(Path.GetExtension(location), extension, StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("Expected a " + extension + " output file.");
            Directory.CreateDirectory(Path.GetDirectoryName(location));
            return location;
        }

        private static void Build(BuildTarget target, string location)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0 || scenes.Any(scene => !File.Exists(scene)))
                throw new InvalidOperationException("An enabled build scene is missing.");

            // The Android icons are assigned in ProjectSettings. Preserve any platform overrides.
            if (target == BuildTarget.Android && AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/RenkYoluIcon.png") == null)
                throw new BuildFailedException("The app icon could not be imported.");

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = location,
                target = target,
                options = BuildOptions.CompressWithLz4
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException(PlayerSettings.productName + " build failed: " + report.summary.result);

            Debug.Log(PlayerSettings.productName + " build complete: " + location + " (" + report.summary.totalSize + " bytes)");
        }

        private static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}
