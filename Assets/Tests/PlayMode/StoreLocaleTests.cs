using System.Collections;
using System.IO;
using NUnit.Framework;
using RenkYolu.Campaign;
using RenkYolu.Mobile;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RenkYolu.Tests
{
    public sealed partial class RoadMainSceneTests
    {
        [Test]
        public void SystemLocaleRespectsRegionAndSupportsLatinAmerica()
        {
            Assert.AreEqual(RoadLanguage.Spanish, RoadLocale.ForCountries("MX", "US", SystemLanguage.Spanish));
            Assert.AreEqual(RoadLanguage.German, RoadLocale.ForCountries("AT", "DE", SystemLanguage.German));
            Assert.AreEqual(RoadLanguage.Russian, RoadLocale.ForCountries("RU", "DE", SystemLanguage.German));
            Assert.AreEqual(RoadLanguage.English, RoadLocale.ForCountries("US", "DE", SystemLanguage.French));
        }

        [UnityTest]
        public IEnumerator LocalizedJourney()
        {
            foreach (bool german in new[] { true, false })
            {
                string L(string de, string es) => german ? de : es;
                string locale = L("de-DE", "es-ES");
                void Capture(string name) => RenderStoreScreen(locale, name);
                RoadLocale.Save(RoadLanguage.English);
                PlayerPrefs.SetString(Key, JsonUtility.ToJson(new RoadProgress(86421116) { muted = true }));
                yield return SceneManager.LoadSceneAsync("MainScene");
                yield return null;
                Click("Settings");
                Click(L("Deutsch", "Español"));
                Assert.IsTrue(Exists(L("Sprache", "Idioma del juego")));
                Capture("Settings");
                Click(L("Datenschutz", "Política de privacidad"));
                Assert.IsTrue(Exists(L("Kinder und Familien", "Menores y familias")));
                Capture("Privacy");
                yield return SceneManager.LoadSceneAsync("MainScene");
                yield return null;
                Assert.AreEqual(L("de", "es"), PlayerPrefs.GetString(RoadLocale.PreferenceKey));
                Capture("04-Home");
                Click(L("Shop", "Tienda"));
                Assert.IsTrue(Exists(L("Häschen", "Conejito")));
                Capture("05-Pets");
                Click("Ad-free");
                Capture("Pass");
                CloseModal();
                Click(L("Junior", "Júnior"));
                Capture("07-Junior");
                CloseModal();
                Click(L("Shop", "Tienda"));
                Click(L("Kaufen  ·  50", "Comprar  ·  50"));
                CloseModal();
                Click(L("Spielen", "Jugar"));
                Capture("Tutorial");
                Click(L("Bereit", "¡Listo!"));
                Capture("01-Memory");
                Click(L("Jetzt zeichnen", "Trazar ahora"));
                var app = Object.FindAnyObjectByType<RoadApp>();
                foreach (int cell in app.CurrentRound.Level.Solution.BestRoute)
                    Drag(cell, cell);
                Capture("02-Path");
                Click(L("Weg bestätigen", "Confirmar ruta"));
                yield return WaitForResult(L("Level geschafft!", "¡Nivel superado!"));
                yield return new WaitForSecondsRealtime(.7f);
                Assert.AreEqual(1728, SavedGame().TotalScore);
                Capture("03-Win");
                Click(L("Hauptmenü", "Menú principal"));
                Click(L("Aufgaben", "Misiones"));
                Capture("06-Quests");
                Assert.IsTrue(Exists(L("Tagesaufgaben", "Misiones diarias")));
            }
        }

        // Only an explicit graphical test run writes store assets. Render the actual UI
        // at phone resolution, then restore overlay mode for normal pointer input.
        private static void RenderStoreScreen(string locale, string name)
        {
            if (System.Environment.GetEnvironmentVariable("HUEHOP_CAPTURE_STORE") != "1") return;
            string path = Path.Combine(Application.dataPath, "..", "Builds",
                char.IsDigit(name[0]) ? "PlayStore-1.5" : "Previews", locale);
            Directory.CreateDirectory(path);
            var canvas = Object.FindAnyObjectByType<RoadApp>().GetComponentInChildren<Canvas>();
            var camera = new GameObject("Store capture").AddComponent<Camera>();
            var target = RenderTexture.GetTemporary(1080, 1920, 24);
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            float scale = canvas.scaleFactor;
            try
            {
                camera.enabled = false;
                camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.scaleFactor = 2;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes(Path.Combine(path, name + ".png"), image.EncodeToPNG());
            }
            finally
            {
                canvas.worldCamera = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.scaleFactor = scale;
                Canvas.ForceUpdateCanvases();
                camera.targetTexture = null;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(image);
                Object.Destroy(camera.gameObject);
            }
        }
    }
}
