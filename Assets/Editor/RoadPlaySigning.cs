#if UNITY_ANDROID
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace RenkYolu.Editor
{
    // The standard Unity Build Profiles button would skip our upload signing step.
    internal sealed class RoadPlayReleaseGuard : IPreprocessBuildWithReport
    {
        public int callbackOrder => -100;

        public void OnPreprocessBuild(BuildReport report)
        {
            string mode = Environment.GetEnvironmentVariable("HUEHOP_PLAY_RELEASE");
            if (report.summary.platform == BuildTarget.Android &&
                (mode == "1" || mode == "closed") && !RoadBuild.SigningPlayBundle)
                throw new BuildFailedException("Use Huehop Atlas > Build Android App Bundle to sign a Play release.");
        }
    }

    // Unity writes custom signing settings into its generated Gradle project. Sign the
    // staged bundle separately with the configured Android JDK and password env names.
    internal sealed class RoadPlaySigning
    {
        private const string StorePassword = "HUEHOP_UPLOAD_STORE_PASSWORD";
        private const string KeyPassword = "HUEHOP_UPLOAD_KEY_PASSWORD";
        private readonly string storeOptions;
        private readonly string alias;

        internal RoadPlaySigning(bool closed)
        {
            if (closed)
            {
                if (Required("HUEHOP_ADMOB_LIVE") != "0" ||
                    !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("HUEHOP_PLAY_PUBLIC_KEY")))
                    throw new BuildFailedException("Closed tests require sample ads and purchases disabled.");
            }
            else
            {
                Required("HUEHOP_PLAY_PUBLIC_KEY");
                if (Required("HUEHOP_ADMOB_LIVE") != "1")
                    throw new BuildFailedException("A Play release requires HUEHOP_ADMOB_LIVE=1.");
                foreach (string id in new[] { "APP", "BANNER", "INTERSTITIAL", "REWARDED" })
                    Required("HUEHOP_ADMOB_" + id);
            }

            int target = (int)PlayerSettings.Android.targetSdkVersion;
            if (target == (int)AndroidSdkVersions.AndroidApiLevelAuto)
            {
                string platforms = Path.Combine(AndroidExternalToolsSettings.sdkRootPath, "platforms");
                target = Directory.EnumerateDirectories(platforms, "android-*")
                    .Select(path => int.TryParse(Path.GetFileName(path).Substring("android-".Length), out int api) ? api : 0)
                    .DefaultIfEmpty().Max();
            }
            if (target < 36)
                throw new BuildFailedException("Target Android API 36 or higher for Google Play.");
            if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0)
                throw new BuildFailedException("Enable ARM64 for Google Play.");

            string store = Required("HUEHOP_UPLOAD_KEYSTORE");
            alias = Required("HUEHOP_UPLOAD_ALIAS");
            Required(StorePassword);
            Required(KeyPassword);
            string project = Path.GetFullPath(".").TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!Path.IsPathRooted(store) || !File.Exists(store) ||
                Path.GetFullPath(store).StartsWith(project, StringComparison.OrdinalIgnoreCase) ||
                Path.GetFileName(store).Equals("debug.keystore", StringComparison.OrdinalIgnoreCase) ||
                alias.Equals("androiddebugkey", StringComparison.OrdinalIgnoreCase) || alias.StartsWith("-"))
                throw new BuildFailedException("Use an external upload keystore and a non-debug alias.");

            storeOptions = $"-keystore {Quote(store)} -storepass:env {StorePassword}";
            string pem = Run("keytool", $"-exportcert -rfc {storeOptions} -alias {Quote(alias)}");
            string encoded = Regex.Match(pem, @"-----BEGIN CERTIFICATE-----([A-Za-z0-9+/=\s]+)-----END CERTIFICATE-----").Groups[1].Value;
            if (encoded.Length == 0)
                throw new BuildFailedException("Unable to read the upload certificate.");
            using var cert = new X509Certificate2(Convert.FromBase64String(encoded));
            if (cert.Subject.IndexOf("Android Debug", StringComparison.OrdinalIgnoreCase) >= 0 ||
                cert.NotBefore > DateTime.Now || cert.NotAfter <= DateTime.Now)
                throw new BuildFailedException("The upload certificate is a debug certificate or outside its validity period.");
        }

        internal static void WithoutPasswords(Action build)
        {
            // Gradle and Unity diagnostics can include the child process environment.
            string store = Environment.GetEnvironmentVariable(StorePassword);
            string key = Environment.GetEnvironmentVariable(KeyPassword);
            try
            {
                Environment.SetEnvironmentVariable(StorePassword, null);
                Environment.SetEnvironmentVariable(KeyPassword, null);
                build();
            }
            finally
            {
                Environment.SetEnvironmentVariable(StorePassword, store);
                Environment.SetEnvironmentVariable(KeyPassword, key);
            }
        }

        internal void SignAndVerify(string bundle)
        {
            // jarsigner otherwise preserves the original debug signer as a second signer.
            using (var archive = ZipFile.Open(bundle, ZipArchiveMode.Update))
            {
                if (archive.GetEntry("BundleConfig.pb") == null || archive.GetEntry("base/manifest/AndroidManifest.xml") == null)
                    throw new BuildFailedException("The Android output is not an app bundle.");
                foreach (var entry in archive.Entries.Where(e => Regex.IsMatch(e.FullName,
                    @"\AMETA-INF/(MANIFEST\.MF|[^/]+\.(SF|RSA|DSA|EC))\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)).ToArray())
                    entry.Delete();
            }
            string target = $"{Quote(bundle)} {Quote(alias)}";
            Run("jarsigner", $"{storeOptions} -keypass:env {KeyPassword} {target}");
            Run("jarsigner", $"-verify -strict {storeOptions} {target}");
        }

        private static string Required(string name)
        {
            string value = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(value))
                throw new BuildFailedException("Missing release environment variable " + name);
            return value;
        }

        private static string Quote(string value)
        {
            if (value.Contains('"') || value.EndsWith("\\") || value.Any(char.IsControl))
                throw new BuildFailedException("Invalid path or upload alias.");
            return "\"" + value + "\"";
        }

        private static string Run(string tool, string arguments)
        {
            string executable = tool + (Path.DirectorySeparatorChar == '\\' ? ".exe" : "");
            var start = new ProcessStartInfo(Path.Combine(AndroidExternalToolsSettings.jdkRootPath, "bin", executable), arguments)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true,
                RedirectStandardOutput = true, RedirectStandardError = true
            };
            using var process = Process.Start(start);
            process.StandardInput.Close();
            var output = process.StandardOutput.ReadToEndAsync();
            var errors = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(120000))
            {
                process.Kill();
                throw new BuildFailedException(tool + " timed out during Google Play signing.");
            }
            errors.GetAwaiter().GetResult();
            if (process.ExitCode != 0)
                throw new BuildFailedException(tool + " failed. Check the upload keystore, credentials and certificate.");
            return output.GetAwaiter().GetResult();
        }
    }
}
#endif
