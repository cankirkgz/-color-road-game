#if UNITY_ANDROID
using System;
using System.IO;
using System.Linq;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace RenkYolu.Editor
{
    public sealed class RoadBillingBuild : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 110;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string key = PlayPublicKey();
            string package = Path.Combine(path, "src", "main", "java", "com", "cankirkgz", "huehop");
            Directory.CreateDirectory(package);
            string source = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Native", "Android", "HuehopBilling.java"));
            File.Copy(source, Path.Combine(package, "HuehopBilling.java"), true);
            // Always overwrite the generated key, including on incremental builds without billing.
            File.WriteAllText(Path.Combine(package, "PlayKey.java"),
                "package com.cankirkgz.huehop;\nfinal class PlayKey {\n" +
                $"    static final String PUBLIC_KEY = \"{key}\";\n}}\n");

            AppendOnce(Path.Combine(path, "build.gradle"),
                "dependencies {\n    implementation 'com.android.billingclient:billing:9.2.1'\n}");
            AppendOnce(Path.Combine(path, "proguard-unity.txt"),
                "-keep class com.cankirkgz.huehop.HuehopBilling { public *; }");
            Debug.Log("Huehop Play Billing " + (key.Length == 0 ? "DISABLED" : "ENABLED"));
        }

        private static string PlayPublicKey()
        {
            string release = Environment.GetEnvironmentVariable("HUEHOP_PLAY_RELEASE");
            if (release == "closed") return "";
            if (!string.IsNullOrEmpty(release) && release != "0" && release != "1")
                throw new BuildFailedException("HUEHOP_PLAY_RELEASE must be 0, closed or 1.");

            const string variable = "HUEHOP_PLAY_PUBLIC_KEY";
            string raw = Environment.GetEnvironmentVariable(variable);
            if (string.IsNullOrWhiteSpace(raw) && release != "1") return "";
            const string error = "Supply the Base64 RSA licensing public key from Play Console in " + variable;
            byte[] der;
            try { der = Convert.FromBase64String(raw ?? ""); }
            catch (FormatException) { throw new BuildFailedException(error); }

            // Unity's Mono profile lacks ImportSubjectPublicKeyInfo. Check the SPKI
            // envelope and RSA algorithm identifier to reject private keys and certificates.
            byte[] rsa = { 0x30, 0x0D, 0x06, 0x09, 0x2A, 0x86, 0x48, 0x86, 0xF7, 0x0D, 1, 1, 1, 5, 0, 3, 0x82 };
            if (der.Length < 294 || der.Length > 550 || der[0] != 0x30 || der[1] != 0x82 ||
                der[2] * 256 + der[3] != der.Length - 4 || !der.Skip(4).Take(rsa.Length).SequenceEqual(rsa) ||
                der[21] * 256 + der[22] != der.Length - 23 || der[23] != 0 || der[24] != 0x30)
                throw new BuildFailedException(error);
            return Convert.ToBase64String(der);
        }

        private static void AppendOnce(string path, string block)
        {
            if (!File.Exists(path) || !File.ReadAllText(path).Replace("\r", "").Contains(block))
                File.AppendAllText(path, "\n" + block + "\n");
        }
    }
}
#endif
