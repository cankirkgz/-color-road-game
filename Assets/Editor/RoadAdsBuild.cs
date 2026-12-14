#if UNITY_ANDROID
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace RenkYolu.Editor
{
    // Keep the checked-in project and local builds on Google's Android sample inventory.
    public sealed class RoadAdsBuild : IPostGenerateGradleAndroidProject
    {
        private const string Sample = "ca-app-pub-3940256099942544";
        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string mode = Environment.GetEnvironmentVariable("HUEHOP_ADMOB_LIVE");
            if (!string.IsNullOrEmpty(mode) && mode != "0" && mode != "1")
                throw new BuildFailedException("HUEHOP_ADMOB_LIVE must be 0 or 1.");
            bool live = mode == "1";
            string app = Id("APP", "~3347511713");
            string banner = Id("BANNER", "/9214589741");
            string interstitial = Id("INTERSTITIAL", "/1033173712");
            string rewarded = Id("REWARDED", "/5224354917");
            var units = new HashSet<string> { banner, interstitial, rewarded };
            if (units.Count != 3 || units.Any(unit => !unit.StartsWith(app.Split('~')[0] + "/", StringComparison.Ordinal)))
                throw new BuildFailedException("Supply three different AdMob units from the app's publisher.");

            string main = Path.Combine(path, "src", "main");
            string package = Path.Combine(main, "java", "com", "cankirkgz", "huehop");
            Directory.CreateDirectory(package);
            string source = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Native", "Android", "HuehopAds.java"));
            File.Copy(source, Path.Combine(package, "HuehopAds.java"), true);
            File.WriteAllText(Path.Combine(package, "AdUnits.java"),
                "package com.cankirkgz.huehop;\nfinal class AdUnits {\n" +
                $"    static final String BANNER = \"{banner}\";\n" +
                $"    static final String INTERSTITIAL = \"{interstitial}\";\n" +
                $"    static final String REWARDED = \"{rewarded}\";\n}}\n");

            AppendOnce(Path.Combine(path, "build.gradle"),
                "dependencies {\n" +
                "    implementation 'com.google.android.gms:play-services-ads:25.5.0'\n" +
                "    implementation 'com.google.android.ump:user-messaging-platform:4.0.0'\n}");
            AppendOnce(Path.Combine(path, "proguard-unity.txt"),
                "-keep class com.cankirkgz.huehop.HuehopAds { public *; }");

            XNamespace android = "http://schemas.android.com/apk/res/android";
            string manifest = Path.Combine(main, "AndroidManifest.xml");
            XDocument document = XDocument.Load(manifest);
            XElement application = document.Root.Element("application");
            foreach (XElement activity in application.Elements("activity"))
                if (((string)activity.Attribute(android + "name"))?.StartsWith("com.unity3d.player.") == true)
                    activity.SetAttributeValue(android + "hardwareAccelerated", "true");
            Meta("com.google.android.gms.ads.APPLICATION_ID", app);
            Meta("com.google.android.gms.ads.DELAY_APP_MEASUREMENT_INIT", "true");
            File.WriteAllText(manifest, document.ToString());
            RestrictAdStartup(Path.Combine(path, "..", "launcher", "src", "main", "AndroidManifest.xml"));
            Debug.Log("Huehop AdMob build " + (live ? "LIVE" : "TEST"));

            void Meta(string name, string value)
            {
                application.Elements("meta-data").Where(element => (string)element.Attribute(android + "name") == name).Remove();
                application.Add(new XElement("meta-data", new XAttribute(android + "name", name),
                    new XAttribute(android + "value", value)));
            }

            string Id(string kind, string suffix)
            {
                if (!live) return Sample + suffix;
                string key = "HUEHOP_ADMOB_" + kind;
                string value = Environment.GetEnvironmentVariable(key) ?? "";
                if (value.StartsWith(Sample, StringComparison.Ordinal) ||
                    !Regex.IsMatch(value, @"\Aca-app-pub-[0-9]{16}" + suffix[0] + @"[0-9]{10}\z"))
                    throw new BuildFailedException("Missing or invalid live AdMob ID in " + key);
                return value;
            }
        }

        // Use the application manifest. A library's merge rules can lose to
        // permissions added by a sibling dependency such as play-services-ads.
        private static void RestrictAdStartup(string manifest)
        {
            XNamespace android = "http://schemas.android.com/apk/res/android";
            XNamespace tools = "http://schemas.android.com/tools";
            var doc = XDocument.Load(manifest);
            var root = doc.Root;
            root.SetAttributeValue(XNamespace.Xmlns + "tools", tools.NamespaceName);
            foreach (string permission in new[]
            {
                "com.google.android.gms.permission.AD_ID",
                "android.permission.ACCESS_ADSERVICES_AD_ID",
                "android.permission.ACCESS_ADSERVICES_ATTRIBUTION",
                "android.permission.ACCESS_ADSERVICES_TOPICS"
            })
                RemoveFromMerge(root, "uses-permission", permission);

            // No Mobile Ads provider should start when Android creates the process.
            // HuehopAds applies the audience restrictions and checks UMP before SDK initialization.
            RemoveFromMerge(root.Element("application"), "provider", "com.google.android.gms.ads.MobileAdsInitProvider");
            // AGP reads the launcher manifest as text when resolving versionCode.
            // Write UTF-8 without a byte order mark so its XML parser sees '<' first.
            File.WriteAllText(manifest, doc.ToString());

            void RemoveFromMerge(XElement parent, string kind, string name)
            {
                parent.Elements(kind).Where(node => (string)node.Attribute(android + "name") == name).Remove();
                parent.Add(new XElement(kind, new XAttribute(android + "name", name), new XAttribute(tools + "node", "remove")));
            }
        }

        private static void AppendOnce(string path, string block)
        {
            if (!File.Exists(path) || !File.ReadAllText(path).Replace("\r", "").Contains(block))
                File.AppendAllText(path, "\n" + block + "\n");
        }
    }
}
#endif
