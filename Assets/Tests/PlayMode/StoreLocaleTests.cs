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
        public void SpanishRegionsIncludeLatinAmericaAndEquatorialGuinea()
        {
            foreach (string code in "ES MX CO AR PE VE CL EC GT CU BO DO HN PY SV NI CR PA UY GQ PR".Split(' '))
                Assert.AreEqual(RoadLanguage.Spanish, RoadLocale.ForCountries(null, code), code);
        }

        [Test]
        public void ManualLanguageCanBeClearedWithoutSavingAutomaticDetection()
        {
            RoadLocale.Save(RoadLanguage.Turkish);
            Assert.AreEqual(RoadLanguage.Turkish, RoadLocale.Load());
            RoadLocale.Save(null);
            Assert.AreEqual(RoadLocale.Detect(), RoadLocale.Load());
            Assert.IsFalse(PlayerPrefs.HasKey(RoadLocale.PreferenceKey));
        }

        [UnityTest]
        public IEnumerator TurkishStarGoalBlocksContinueAndOpensTheRightLevelAfterAReplay()
        {
            const int seed = 48;
            var p = new RoadProgress(seed) { muted = true };
            for (int i = 1; i <= 5; i++)
            {
                var round = RoadRound.Campaign(seed, i);
                p.Complete(round, round.Play(round.Level.Solution.ShortRoute), false);
            }
            RoadLocale.Save(RoadLanguage.Turkish);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(p));
            yield return SceneManager.LoadSceneAsync("MainScene");
            yield return null;
            Click("Devam et  ·  Bölüm 6");
            var app = Object.FindAnyObjectByType<RoadApp>();
            Click("Çizime başla");
            foreach (int cell in app.CurrentRound.Level.Solution.ShortRoute)
                Drag(cell, cell);
            Click("Rotayı onayla");
            yield return WaitForResult("Bölüm 7 için 1 yıldız daha");
            yield return new WaitForSecondsRealtime(.7f);
            Assert.IsTrue(Exists("7 / 8"));
            Assert.IsFalse(Exists("Sonraki bölüm"));
            Assert.AreEqual(6, SavedGame().unlocked);
            RenderStoreScreen("tr-TR", "StarResult");
            Click("Bölüm seç");
            Assert.IsFalse(ButtonNamed("Bölüm 7").interactable);
            CloseModal();
            yield return SceneManager.LoadSceneAsync("MainScene");
            yield return null;
            Assert.IsTrue(Exists("Bölüm 7 için 1 yıldız daha"));
            RenderStoreScreen("tr-TR", "StarHome");
            Click("Bölüm seç");
            RenderStoreScreen("tr-TR", "StarLevels");
            Click("Bölüm 1");
            app = Object.FindAnyObjectByType<RoadApp>();
            Click("Çizime başla");
            foreach (int cell in app.CurrentRound.Level.Solution.BestRoute)
                Drag(cell, cell);
            Click("Rotayı onayla");
            yield return WaitForResult("Bölüm 7 açıldı!");
            yield return new WaitForSecondsRealtime(.7f);
            Assert.AreEqual(7, SavedGame().unlocked);
            Assert.AreEqual(9, SavedGame().TotalStars);
            RenderStoreScreen("tr-TR", "StarUnlock");
            Click("Bölüm 7");
            Assert.AreEqual(7, app.CurrentRound.Level.Difficulty.Level);
        }

        [UnityTest]
        public IEnumerator NegativeFinishStaysOnLevelTwelveInTurkish()
        {
            RoadLocale.Save(RoadLanguage.Turkish);
            var before = new RoadProgress(Seed) { muted = true, unlocked = 12 };
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(before));
            yield return SceneManager.LoadSceneAsync("MainScene");
            yield return null;
            Click("Devam et  ·  Bölüm 12");
            Click("Çizime başla");
            foreach (int cell in new[] { 0, 4, 5, 6, 10, 14, 15 })
                Drag(cell, cell);
            Click("Rotayı onayla");
            yield return WaitForResult("Kazanmak için en az 1 puanla bitir.");
            yield return new WaitForSecondsRealtime(.5f);
            Assert.IsTrue(Exists("-70"));
            Assert.IsFalse(Exists("Sonraki bölüm"));
            Assert.IsTrue(Exists("Tekrar dene"));
            var after = SavedGame();
            Assert.AreEqual(12, after.unlocked);
            Assert.AreEqual(0, after.TotalStars);
            Assert.AreEqual(before.Coins, after.Coins);
            Assert.AreEqual(0, after.TotalShards);
            RenderStoreScreen("tr-TR", "NegativeFinish");
            Click("Tekrar dene");
            Assert.IsTrue(Exists("Bölüm 12"));
            Assert.IsTrue(Exists("Tahtayı ezberle"));
        }

        [UnityTest]
        public IEnumerator LocalizedJourney()
        {
            foreach (string locale in new[] { "de-DE", "es-ES", "tr-TR" })
            {
                string L(string de, string es, string tr) => locale == "tr-TR" ? tr : locale == "de-DE" ? de : es;
                void Capture(string name) => RenderStoreScreen(locale, name);
                RoadLocale.Save(RoadLanguage.English);
                PlayerPrefs.SetString(Key, JsonUtility.ToJson(new RoadProgress(86421116) { muted = true }));
                yield return SceneManager.LoadSceneAsync("MainScene");
                yield return null;
                Click("Settings");
                Click(L("Deutsch", "Español", "Türkçe"));
                Assert.IsTrue(Exists(L("Sprache", "Idioma del juego", "Oyun dili")));
                Capture("Settings");
                Click(L("Datenschutz", "Política de privacidad", "Gizlilik politikası"));
                Assert.IsTrue(Exists(L("Kinder und Familien", "Menores y familias", "Çocuklar ve aileler")));
                Capture("Privacy");
                yield return SceneManager.LoadSceneAsync("MainScene");
                yield return null;
                Assert.AreEqual(L("de", "es", "tr"), PlayerPrefs.GetString(RoadLocale.PreferenceKey));
                Capture("04-Home");
                Click(L("Shop", "Tienda", "Mağaza"));
                Assert.IsTrue(Exists(L("Häschen", "Conejito", "Tavşan")));
                Capture("05-Pets");
                Click("Ad-free");
                Capture("Pass");
                CloseModal();
                Click(L("Junior", "Júnior", "Minikler"));
                Capture("07-Junior");
                CloseModal();
                Click(L("Shop", "Tienda", "Mağaza"));
                Click(L("Kaufen  ·  50", "Comprar  ·  50", "Satın al  ·  50"));
                CloseModal();
                Click(L("Spielen", "Jugar", "Oyna"));
                Capture("Tutorial");
                Click(L("Bereit", "¡Listo!", "Hazırım"));
                Capture("01-Memory");
                Click(L("Jetzt zeichnen", "Trazar ahora", "Çizime başla"));
                var app = Object.FindAnyObjectByType<RoadApp>();
                foreach (int cell in app.CurrentRound.Level.Solution.BestRoute)
                    Drag(cell, cell);
                Capture("02-Path");
                Click(L("Weg bestätigen", "Confirmar ruta", "Rotayı onayla"));
                yield return WaitForResult(L("Level geschafft!", "¡Nivel superado!", "Bölüm tamamlandı!"));
                yield return new WaitForSecondsRealtime(.7f);
                Assert.AreEqual(1728, SavedGame().TotalScore);
                Capture("03-Win");
                Click(L("Hauptmenü", "Menú principal", "Ana menü"));
                Click(L("Aufgaben", "Misiones", "Görevler"));
                Capture("06-Quests");
                Assert.IsTrue(Exists(L("Tagesaufgaben", "Misiones diarias", "Günlük görevler")));
            }
        }

        // Only an explicit graphical test run writes store assets. Render the actual UI
        // at phone resolution, then restore overlay mode for normal pointer input.
        private static void RenderStoreScreen(string locale, string name)
        {
            string capture = System.Environment.GetEnvironmentVariable("HUEHOP_CAPTURE_STORE");
            if (capture != "1" && capture != locale) return;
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
