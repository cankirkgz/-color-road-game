using System.Collections;
using System.Linq;
using NUnit.Framework;
using RenkYolu.Campaign;
using RenkYolu.Mobile;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RenkYolu.Tests
{
    public sealed class RoadMainSceneTests
    {
        private const string Key = "RenkYolu.Campaign.1";
        private const int Seed = 92871;
        private string oldSave;
        private bool hadSave;
        private string oldLanguage;
        private bool hadLanguage;

        [UnitySetUp]
        public IEnumerator OpenGame()
        {
            hadSave = PlayerPrefs.HasKey(Key);
            oldSave = PlayerPrefs.GetString(Key);
            hadLanguage = PlayerPrefs.HasKey(RoadLocale.PreferenceKey);
            oldLanguage = PlayerPrefs.GetString(RoadLocale.PreferenceKey);
            RoadLocale.Save(RoadLanguage.English);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(new RoadProgress(Seed) { muted = true }));
            yield return SceneManager.LoadSceneAsync("MainScene");
            yield return null;
        }

        [TearDown]
        public void RestoreSave()
        {
            if (hadSave)
                PlayerPrefs.SetString(Key, oldSave);
            else
                PlayerPrefs.DeleteKey(Key);
            if (hadLanguage)
                PlayerPrefs.SetString(RoadLocale.PreferenceKey, oldLanguage);
            else
                PlayerPrefs.DeleteKey(RoadLocale.PreferenceKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator ADragWinsUnlocksNextLevelAndPersistsAfterReload()
        {
            Assert.That(Exists("Play"), Is.True);
            Click("Settings");
            Click("Русский");
            Assert.That(Exists("Язык интерфейса"), Is.True);
            CloseModal();
            Assert.That(Exists("Play"), Is.False);
            Click("Играть");
            Assert.That(Exists("Как играть"), Is.True);
            Click("Начать");
            Assert.That(Exists("Запомни поле"), Is.True);
            Assert.That(Exists("СТАРТ"), Is.True);
            yield return new WaitForSecondsRealtime(10.2f);
            Assert.That(Exists("Нарисуй маршрут"), Is.True);

            RoadLevel level = RoadGenerator.Generate(Seed, 1);
            int target = level.Solution.ShortRoute[1];
            Drag(0, target);
            Assert.That(ButtonNamed("Подтвердить маршрут").interactable, Is.True);
            Click("Подтвердить маршрут");
            yield return new WaitForSecondsRealtime(1.1f);

            Assert.That(Exists("Уровень пройден!"), Is.True);
            var save = JsonUtility.FromJson<RoadProgress>(PlayerPrefs.GetString(Key));
            Assert.That(save.unlocked, Is.EqualTo(2));
            Assert.That(save.Find(1).stars, Is.EqualTo(1));
            Assert.That(save.TotalShards, Is.EqualTo(1));
            Click("Следующий уровень");
            Assert.That(Exists("Уровень 2"), Is.True);

            yield return SceneManager.LoadSceneAsync("MainScene");
            yield return null;
            Assert.That(Exists("Продолжить с уровня 2"), Is.True);
            Click("Уровни");
            Assert.That(Exists("Назад"), Is.True);
            Assert.That(Exists("Далее"), Is.True);
            CloseModal();
            Click("Настройки");
            Click("English");
            Assert.That(Exists("Interface language"), Is.True);
            Assert.That(Exists("Continue to Level 2"), Is.True);
        }

        [UnityTest]
        public IEnumerator PauseHoldsTimerAndAnEmptyRouteTimesOutWithoutSaving()
        {
            Click("Play");
            Click("Ready");
            yield return null;
            Button pause = Object.FindObjectsByType<Button>()
                .Single(button => button.transform.Find("pause") != null);
            pause.onClick.Invoke();
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(Exists("Paused"), Is.True);
            Assert.That(Exists("10"), Is.True);
            Click("Resume");

            yield return new WaitForSecondsRealtime(10.2f);
            Assert.That(ButtonNamed("Confirm Route").interactable, Is.False);
            Drag(0, RoadGenerator.Generate(Seed, 1).Solution.ShortRoute[1]);
            Assert.That(ButtonNamed("Confirm Route").interactable, Is.True);
            Button undo = Object.FindObjectsByType<Button>()
                .Single(button => button.transform.Find("undo") != null);
            undo.onClick.Invoke();
            Assert.That(ButtonNamed("Confirm Route").interactable, Is.False);
            yield return new WaitForSecondsRealtime(25.5f);
            Assert.That(Exists("Time's up."), Is.True);
            Assert.That(JsonUtility.FromJson<RoadProgress>(PlayerPrefs.GetString(Key)).unlocked, Is.EqualTo(1));
            Click("Try Again");
            Assert.That(Exists("Memorize the board"), Is.True);
        }

        [UnityTest]
        public IEnumerator DailyTrailSupportsPeekReviewAndReplayWithoutAdvancingCampaign()
        {
            Click("Daily Trail");
            Click("Start Trail");
            Click("Draw now");
            Click("Peek");
            Assert.That(ButtonNamed("Peek").interactable, Is.False);
            yield return new WaitForSecondsRealtime(2);
            RoadRound daily = RoadRound.Daily(RoadJournal.Today);
            foreach (int cell in daily.Level.Solution.BestRoute)
                Drag(cell, cell, daily.Level.Board.Size);
            Click("Confirm Route");
            yield return WaitForResult("Trail complete!");
            RoadProgress save = JsonUtility.FromJson<RoadProgress>(PlayerPrefs.GetString(Key));
            Assert.That(save.journal.best, Is.EqualTo(daily.Level.Solution.Maximum));
            Assert.That(save.journal.stars, Is.EqualTo(3));
            Assert.That(save.journal.noPeekWins, Is.Zero);
            Assert.That(save.unlocked, Is.EqualTo(1));
            Click("Review route");
            Assert.That(ButtonNamed("Next step").interactable, Is.False);
            Click("Previous step");
            Assert.That(ButtonNamed("Next step").interactable, Is.True);
            Click("Next step");
            Assert.That(ButtonNamed("Next step").interactable, Is.False);
            Click("Back to results");
            Click("Replay");
            Assert.That(Exists("Daily Trail"), Is.True);
            Click("Draw now");
            Assert.That(ButtonNamed("Peek").interactable, Is.True);
        }

        [UnityTest]
        public IEnumerator ReplayingTheFirstLevelThroughTheMapImprovesOneStarToThree()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(new RoadProgress(86421116) { muted = true }));
            yield return SceneManager.LoadSceneAsync("MainScene");
            yield return null;
            Click("Levels");
            Assert.That(ButtonNamed("Level 2").interactable, Is.False);
            Click("Level 1");
            Click("Ready");
            RoadLevel level = Object.FindAnyObjectByType<RoadApp>().CurrentRound.Level;
            Click("Draw now");
            foreach (int cell in level.Solution.ShortRoute)
                Drag(cell, cell);
            Click("Confirm Route");
            yield return WaitForResult("Level complete!");
            RoadProgress first = JsonUtility.FromJson<RoadProgress>(PlayerPrefs.GetString(Key));
            Assert.That(first.Find(1).best, Is.EqualTo(20));
            Assert.That(first.TotalStars, Is.EqualTo(1));
            Assert.That(Exists("2 stars at  208     3 stars at  432"), Is.True);
            Click("Main Menu");
            Click("Levels");
            Assert.That(ButtonNamed("Level 2").interactable, Is.True);
            Click("Level 1");
            Click("Draw now");
            foreach (int cell in level.Solution.BestRoute)
                Drag(cell, cell);
            Click("Confirm Route");
            yield return WaitForResult("All three stars!");
            RoadProgress best = JsonUtility.FromJson<RoadProgress>(PlayerPrefs.GetString(Key));
            Assert.That(best.unlocked, Is.EqualTo(2));
            Assert.That(best.TotalScore, Is.EqualTo(1728));
            Assert.That(best.TotalStars, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator PracticeKeepsValuesVisibleAndLeavesTheCampaignAlone()
        {
            Click("Practice");
            Click("7 × 7");
            yield return null;
            Assert.That(Exists("+10"), Is.True);
            Assert.That(Exists("Draw your route"), Is.True);
            Assert.That(Exists("Draw now"), Is.False);
            RoadRound round = Object.FindAnyObjectByType<RoadApp>().CurrentRound;
            foreach (int cell in round.Level.Solution.ShortRoute)
                Drag(cell, cell, 7);
            Click("Confirm Route");
            yield return WaitForResult("Nice route!");
            Click("New board");
            Assert.That(Exists("7 × 7"), Is.True);
            var save = JsonUtility.FromJson<RoadProgress>(PlayerPrefs.GetString(Key));
            Assert.That(save.unlocked, Is.EqualTo(1));
            Assert.That(save.TotalShards, Is.Zero);
            Assert.That(save.journal.wins, Is.Zero);
        }

        private static IEnumerator FirstWin()
        {
            Click("Play");
            Click("Ready");
            Click("Draw now");
            Drag(0, RoadGenerator.Generate(Seed, 1).Solution.ShortRoute[1]);
            Click("Confirm Route");
            yield return WaitForResult("Level complete!");
        }

        private static RoadApp AtBreak()
        {
            var app = Object.FindAnyObjectByType<RoadApp>();
            app.Cadence.Play(95);
            app.Cadence.NewCampaignWin();
            app.Cadence.NewCampaignWin();
            app.OnAdEvent("break:1");
            return app;
        }

        [UnityTest]
        public IEnumerator OnlyEarnedVideoCanCreditOnceAndItWaivesTheBreak()
        {
            RoadApp app = AtBreak();
            int request = 0;
            app.AdCommand = (action, id, _) =>
            {
                Assert.AreEqual("video", action);
                request = id;
            };
            app.OnAdEvent("video:1");
            yield return FirstWin();
            Click("Watch ad   +3 crystals");
            Assert.Greater(request, 0);
            app.OnAdEvent("shown:" + request);
            app.OnAdEvent("earned:" + (request + 1));
            RoadProgress Save() => JsonUtility.FromJson<RoadProgress>(PlayerPrefs.GetString(Key));
            Assert.IsFalse(Save().memoryBonus);
            app.OnAdEvent("earned:" + request);
            app.OnAdEvent("earned:" + request);
            app.OnAdEvent("closed:" + request);
            Assert.IsTrue(Save().memoryBonus);
            Assert.AreEqual(4, Save().TotalShards);
            Assert.AreEqual(1, Save().journal.videosClaimed);
            Click("Next Level");
            Assert.That(Exists("Level 2"), Is.True);
            Assert.That(Exists("Memory bonus   +5s"), Is.True);
            Assert.That(Exists((app.CurrentRound.Level.Difficulty.MemorySeconds + 5).ToString()), Is.True);
            app.OnAdEvent("earned:" + request);
            Assert.IsFalse(Save().memoryBonus);
            Assert.AreEqual(4, Save().TotalShards);
        }

        [UnityTest]
        public IEnumerator SkippedVideoGivesNothingAndNeverTriggersAnImmediateBreak()
        {
            RoadApp app = AtBreak();
            app.AdCommand = (action, id, _) =>
            {
                Assert.AreEqual("video", action);
                app.OnAdEvent("shown:" + id);
                app.OnAdEvent("closed:" + id);
            };
            app.OnAdEvent("video:1");
            yield return FirstWin();
            Click("Watch ad   +3 crystals");
            Assert.IsTrue(Exists("No reward this time"));
            Click("Next Level");
            Assert.IsTrue(Exists("Level 2"));
            Assert.IsFalse(Exists("Memory bonus   +5s"));
            Assert.AreEqual(1, JsonUtility.FromJson<RoadProgress>(PlayerPrefs.GetString(Key)).TotalShards);
        }

        [UnityTest]
        public IEnumerator AnUnavailableBreakNeverDelaysOrInterruptsTheNextBoard()
        {
            RoadApp app = AtBreak();
            app.OnAdEvent("break:0");
            app.AdCommand = (action, _, _) => Assert.Fail("Unexpected request " + action);
            yield return FirstWin();
            Click("Next Level");
            app.OnAdEvent("break:1");
            yield return null;
            Assert.IsTrue(Exists("Level 2"));
        }

        [UnityTest]
        public IEnumerator ReturningFromAnAndroidAdOrBackgroundPreservesMemorization()
        {
            RoadApp app = AtBreak();
            int token = 0;
            app.AdCommand = (action, id, _) =>
            {
                if (action == "break") token = id;
            };
            yield return FirstWin();
            Click("Next Level");
            Assert.Greater(token, 0);
            app.OnAdEvent("shown:" + token);
            app.SendMessage("OnApplicationPause", true);
            Assert.Zero(app.PlaySeconds(42));
            app.OnAdEvent("closed:" + token);
            app.SendMessage("OnApplicationPause", false);
            Assert.Zero(app.PlaySeconds(42));
            yield return null;
            Assert.Zero(app.PlaySeconds(42));
            Assert.IsTrue(Exists("Memorize the board"));
            Assert.IsTrue(Exists(app.CurrentRound.Level.Difficulty.MemorySeconds.ToString()));
            yield return null;
            Assert.AreEqual(.02f, app.PlaySeconds(.02f));
            Assert.AreEqual(.25f, app.PlaySeconds(42));
            app.SendMessage("OnApplicationPause", true);
            yield return null;
            app.SendMessage("OnApplicationPause", false);
            Assert.Zero(app.PlaySeconds(80));
            Assert.IsTrue(Exists("Memorize the board"));
        }

        [UnityTest]
        public IEnumerator AFailedBreakContinuesExactlyOnceAndCannotGrantVideoRewards()
        {
            RoadApp app = AtBreak();
            int token = 0;
            app.AdCommand = (action, id, _) =>
            {
                Assert.AreEqual("break", action);
                token = id;
            };
            yield return FirstWin();
            Assert.AreEqual(0, token);
            Click("Next Level");
            Assert.Greater(token, 0);
            Assert.IsTrue(Exists("Level complete!"));
            app.OnAdEvent("earned:" + token);
            app.OnAdEvent("closed:" + token);
            Click("Draw now");
            app.OnAdEvent("closed:" + token);
            Assert.IsTrue(Exists("Draw your route"));
            Assert.AreEqual(1, JsonUtility.FromJson<RoadProgress>(PlayerPrefs.GetString(Key)).TotalShards);
        }

        private static IEnumerator WaitForResult(string title)
        {
            float timeout = Time.realtimeSinceStartup + 14;
            while (!Exists(title) && Time.realtimeSinceStartup < timeout)
                yield return new WaitForSecondsRealtime(.1f);
            Assert.That(Exists(title), Is.True);
        }

        [TestCase("ru", "US", true)]
        [TestCase("DE", "RU", false)]
        [TestCase("", "RU", true)]
        [TestCase(null, "KZ", false)]
        [TestCase(" ", null, false)]
        public void RegionSelectionUsesTheCurrentNetworkFirst(string network, string region, bool expectRussian)
        {
            Assert.That(RoadLocale.ForCountries(network, region),
                Is.EqualTo(expectRussian ? RoadLanguage.Russian : RoadLanguage.English));
        }

        [Test]
        public void HomeSharesOneTextureAndMarksTheStarMigrationComplete()
        {
            var theme = new RoadTheme();
            Assert.That(theme.Symbol("star").texture, Is.SameAs(theme.Rounded(23).texture));
            Assert.That(theme.Symbol("fade").texture, Is.SameAs(theme.Symbol("sun").texture));
            foreach (string key in RoadAtlas.Icons)
                Assert.That(theme.Symbol(key).rect.width, Is.EqualTo(64));
            foreach (Rect region in RoadAtlas.Rounds)
                Assert.That(region.yMax, Is.LessThanOrEqualTo(RoadAtlas.Size));
            Assert.That(JsonUtility.FromJson<RoadProgress>(PlayerPrefs.GetString(Key)).starRulesVersion, Is.EqualTo(1));
        }

        [Test]
        public void InterfaceFontsIncludeCyrillicAndLatin()
        {
            var theme = new RoadTheme();
            foreach (Font font in new[] { theme.Display, theme.Bold, theme.Body })
            {
                Assert.That(font.name, Does.StartWith("Inter"));
                foreach (char letter in "AtlasЯёлка×÷−")
                    Assert.That(font.HasCharacter(letter), Is.True, font.name + " " + letter);
            }
        }

        private static void Drag(int start, int finish, int size = 4)
        {
            Canvas.ForceUpdateCanvases();
            GameObject board = GameObject.Find("Tahta");
            float pitch = (476 - 26) / (float)size;
            PointerEventData data = new PointerEventData(EventSystem.current)
            {
                pointerId = 1,
                button = PointerEventData.InputButton.Left,
                position = Point(start)
            };
            ExecuteEvents.Execute(board, data, ExecuteEvents.pointerDownHandler);
            data.position = Point(finish);
            ExecuteEvents.Execute(board, data, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(board, data, ExecuteEvents.pointerUpHandler);

            Vector2 Point(int cell) => RectTransformUtility.WorldToScreenPoint(null,
                board.transform.TransformPoint(new Vector3(13 + (cell % size + .5f) * pitch,
                    -13 - (size - cell / size - .5f) * pitch)));
        }

        private static bool Exists(string text) =>
            Object.FindObjectsByType<Text>().Any(label => label.text == text);

        private static Button ButtonNamed(string name) =>
            Object.FindObjectsByType<Button>().Single(button => button.name == name);

        private static void Click(string name)
        {
            Button button = ButtonNamed(name);
            Assert.That(button.interactable, Is.True, name);
            button.onClick.Invoke();
        }

        private static void CloseModal() =>
            Object.FindObjectsByType<Button>().Single(button => button.transform.Find("close") != null).onClick.Invoke();
    }
}
