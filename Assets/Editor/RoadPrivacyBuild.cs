#if UNITY_ANDROID
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEditor.Build;

namespace RenkYolu.Editor
{
    // The contact is public. Keep it in the generated manifest, outside the source scene.
    public sealed class RoadPrivacyBuild : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 120;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            const string key = "com.cankirkgz.huehop.PRIVACY_EMAIL";
            string email = Environment.GetEnvironmentVariable("HUEHOP_PRIVACY_EMAIL")?.Trim() ?? "mcankirkgoz@gmail.com";
            bool release = Environment.GetEnvironmentVariable("HUEHOP_PLAY_RELEASE") is "1" or "closed";
            if ((release || email.Length > 0) && !ValidEmail(email))
                throw new BuildFailedException("Supply a public support email address in HUEHOP_PRIVACY_EMAIL.");

            XNamespace android = "http://schemas.android.com/apk/res/android";
            string manifest = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            var document = XDocument.Load(manifest);
            var app = document.Root.Element("application");
            // Also clear a previous contact when switching back to an unconfigured test build.
            app.Elements("meta-data").Where(m => (string)m.Attribute(android + "name") == key).Remove();
            if (email.Length > 0)
                app.Add(new XElement("meta-data", new XAttribute(android + "name", key),
                    new XAttribute(android + "value", email)));
            document.Save(manifest);
        }

        private static bool ValidEmail(string email)
        {
            if (email.Length > 254 || email.Contains("..") ||
                !Regex.IsMatch(email, @"\A[A-Za-z0-9_+%-][A-Za-z0-9._+%-]{0,63}@[A-Za-z0-9.-]+\.[A-Za-z]{2,63}\z"))
                return false;
            var parts = email.Split('@');
            string domain = parts[1].ToLowerInvariant();
            return !parts[0].EndsWith(".") &&
                   !domain.Split('.').Any(label => label.Length is 0 or > 63 || label.StartsWith("-") || label.EndsWith("-")) &&
                   !Regex.IsMatch(domain, @"(^|\.)(example\.(com|org|net)|example|invalid|test|localhost)$");
        }
    }
}
#endif
