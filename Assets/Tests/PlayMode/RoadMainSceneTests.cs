using System.Collections;
using System.Linq;
using NUnit.Framework;
using RenkYolu.Campaign;
using RenkYolu.Mobile;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace RenkYolu.Tests
{
    public sealed partial class RoadMainSceneTests
    {
        private const string Key = "RenkYolu.Campaign.1";
        private const int Seed = 92871;
        private string oldSave;
        private bool hadSave;
        private string oldLanguage;
        private bool hadLanguage;
        private const string Audience = RoadApp.AudienceKey;
        private int previousAudience;

        [UnitySetUp]
        public IEnumerator OpenGame()
        {
            hadSave = PlayerPrefs.HasKey(Key);
            oldSave = PlayerPrefs.GetString(Key);
            hadLanguage = PlayerPrefs.HasKey(RoadLocale.PreferenceKey);
            oldLanguage = PlayerPrefs.GetString(RoadLocale.PreferenceKey);
            previousAudience = PlayerPrefs.GetInt(Audience, -1);
            PlayerPrefs.SetInt(Audience, 1);
            RoadLocale.Save(RoadLanguage.English);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(new RoadProgress(Seed) { muted = true }));
            yield return SceneManager.LoadSceneAsync("MainScene");
            yield return null;
        }

        [TearDown]
        public void RestoreSave()
        {
            if (previousAudience < 0) PlayerPrefs.DeleteKey(Audience);
            else PlayerPrefs.SetInt(Audience, previousAudience);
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

        private static RoadProgress SavedGame() => JsonUtility.FromJson<RoadProgress>(PlayerPrefs.GetString(Key));

        [UnityTest]
        public IEnumerator ShopPurchaseSpendsOnceAndTheCompanionSurvivesReload()
        {
            Click("Shop");
            Click("Buy  ·  50");
            Assert.AreEqual(0, SavedGame().Coins);
            Assert.AreEqual("pet_1", SavedGame().Equipped(WearSlot.Pet, null));
            Click("Take off");
            Assert.IsNull(SavedGame().Equipped(WearSlot.Pet, null));
            Click("Equip");
            yield return SceneManager.LoadSceneAsync("MainScene");
            yield return null;
            Click("Coins");
            Assert.That(Exists("Equipped"));
            Click("pet_2");
            Assert.IsFalse(ButtonNamed("Buy  ·  225").interactable);
            Assert.IsFalse(ButtonNamed("Watch ad  0/3").interactable);
            Assert.AreEqual(50, SavedGame().spentCoins);
        }

        [UnityTest]
        public IEnumerator WardrobeVideosRequireTheRightCompletionAndNeverGrantLevelRewards()
        {
            var app = Object.FindAnyObjectByType<RoadApp>();
            int token = 0;
            app.AdCommand = (action, id, _) => { Assert.AreEqual("video", action); token = id; };
            app.OnAdEvent("video:1");
            Click("Shop");
            Click("Outfits");
            Click("outfit_2");
            Click("Watch ad  0/2");
            app.OnAdEvent("earned:" + (token + 1));
            app.OnAdEvent("closed:" + token);
            Assert.AreEqual(0, SavedGame().journal.shopVideos);
            for (int i = 0; i < 2; i++)
            {
                app.OnAdEvent("video:1");
                yield return null;
                Click("Watch ad  " + i + "/2");
                app.OnAdEvent("earned:" + token);
                app.OnAdEvent("earned:" + token);
                app.OnAdEvent("closed:" + token);
                app.OnAdEvent("earned:" + token);
                Assert.AreEqual(i + 1, SavedGame().journal.shopVideos);
            }
            Assert.AreEqual("outfit_2", SavedGame().Equipped(WearSlot.Outfit, null));
            Assert.AreEqual(50, SavedGame().Coins);
            Assert.AreEqual(0, SavedGame().journal.videosClaimed);
            Assert.IsFalse(SavedGame().memoryBonus);
        }

        [UnityTest]
        public IEnumerator PlayPricePendingOwnershipRestorationAndRevocationStayDistinct()
        {
            var app = Object.FindAnyObjectByType<RoadApp>();
            string command = null;
            app.BillingCommand = action => command = action;
            Click("Shop");
            Click("pet_3");
            Click("View set");
            Assert.IsFalse(ButtonNamed("Price unavailable").interactable);
            app.OnBillingEvent("price:huehop_starlight:€2.49");
            yield return null;
            Assert.IsTrue(ButtonNamed("Buy set  ·  €2.49").interactable);
            app.OnBillingEvent("price:huehop_starlight:");
            yield return null;
            Assert.IsFalse(ButtonNamed("Price unavailable").interactable);
            app.OnBillingEvent("price:huehop_starlight:€2.49");
            yield return null;
            Click("Buy set  ·  €2.49");
            Assert.AreEqual(RoadShop.Starlight, command);
            app.OnBillingEvent("pending:huehop_starlight:1");
            app.OnBillingEvent("status:pending");
            app.OnBillingEvent("owned:unknown:1");
            app.OnBillingEvent("owned:huehop_starlight:true");
            yield return null;
            Assert.IsFalse(Exists("Equip set"));
            Assert.IsTrue(Exists("Awaiting payment confirmation"));
            Assert.IsFalse(ButtonNamed("Payment pending").interactable);
            Click("Wardrobe");
            Click("Ad-free");
            Assert.IsFalse(Exists("Awaiting payment confirmation"));
            Click("Wardrobe");
            Click("View set");
            Click("Restore purchases");
            Assert.AreEqual("restore", command);
            app.OnBillingEvent("owned:huehop_starlight:1");
            app.OnBillingEvent("status:restored");
            yield return null;
            Assert.IsFalse(Exists("Awaiting payment confirmation"));
            Click("Equip set");
            Assert.AreEqual(4, SavedGame().worn.Count);
            Assert.IsFalse(SavedGame().Owns(RoadShop.Get("pet_3"), null));
            Assert.IsTrue(Exists("Equipped"));
            app.OnBillingEvent("owned:huehop_starlight:0");
            yield return null;
            Assert.IsTrue(Exists("View set"));
            Assert.AreEqual(50, SavedGame().Coins);
        }

        [UnityTest]
        public IEnumerator SubscribersKeepLimitedRewardsWithNoAdRequests()
        {
            var app = AtBreak();
            string request = null;
            app.BillingCommand = action => request = action;
            Click("Settings");
            Click("Ad-free pass");
            app.OnBillingEvent("price:huehop_no_ads:₺59,00");
            yield return null;
            Click("Subscribe  ·  ₺59,00 / month");
            Assert.AreEqual(RoadShop.AdFree, request);
            app.OnBillingEvent("owned:huehop_no_ads:1");
            app.OnBillingEvent("status:purchased");
            yield return null;
            Click("Manage in Google Play");
            Assert.AreEqual("manage", request);
            app.AdCommand = (action, _, _) => Assert.Fail("Unexpected ad " + action);
            app.OnAdEvent("video:1");
            app.OnAdEvent("break:1");
            Click("Wardrobe");
            Click("pet_2");
            for (int i = 0; i < 3; i++) Click("Stamp  " + i + "/3");
            Assert.AreEqual("pet_2", SavedGame().Equipped(WearSlot.Pet, null));
            Click("Hats");
            Click("accessory_2");
            Assert.IsFalse(ButtonNamed("Stamp  0/1").interactable);
            CloseModal();
            yield return FirstWin();
            Click("Collect   +3 crystals");
            Assert.AreEqual(1, SavedGame().journal.videosClaimed);
            Click("Next Level");
            Assert.That(Exists("Memory bonus   +5s"));
        }

        [UnityTest]
        public IEnumerator PremiumDemoTriesBothSetsAndRewardsWithoutCheckoutOrSaving()
        {
            var app = Object.FindAnyObjectByType<RoadApp>();
            string original = PlayerPrefs.GetString(Key);
            app.BillingCommand = action => Assert.Fail("Unexpected billing command " + action);
            app.OnBillingEvent("price:huehop_no_ads:₺59,00");
            Click("Settings");
            Click("Premium demo");
            Click("Start demo");
            Assert.IsTrue(Exists("Exit demo"));
            app.AdCommand = (action, _, _) => Assert.Fail("Unexpected ad " + action);
            Click("Shop");
            Click("Buy  ·  50");
            Assert.AreEqual(50, SavedGame().Coins);
            Click("pet_2");
            Click("Stamp  0/3");
            Assert.IsTrue(Exists("Stamp  1/3"));
            foreach (string pet in new[] { "pet_3", "pet_4" })
            {
                Click(pet);
                Click("Equip");
                Assert.IsTrue(Exists("Equipped"));
            }
            Click("Ad-free");
            Assert.IsTrue(Exists("Demo mode"));
            Assert.IsFalse(Exists("Subscribe  ·  ₺59,00 / month"));
            Assert.IsFalse(Exists("Manage in Google Play"));
            Assert.IsFalse(Exists("Restore purchases"));
            CloseModal();

            Click("Play");
            Click("Ready");
            Click("Draw now");
            foreach (int cell in app.CurrentRound.Level.Solution.ShortRoute)
                Drag(cell, cell);
            Click("Confirm Route");
            yield return WaitForResult("Level complete!");
            Click("Collect   +3 crystals");
            Assert.IsTrue(Exists("+3 crystals collected!"));
            Click("Main Menu");
            Assert.AreEqual(original, PlayerPrefs.GetString(Key));
            app.AdCommand = null;
            app.BillingCommand = null;
            Click("Exit demo");
            yield return null;
            Assert.IsFalse(Exists("Exit demo"));
            Assert.IsTrue(Exists("Play"));
            Assert.AreEqual(original, PlayerPrefs.GetString(Key));
            Click("Shop");
            Assert.IsTrue(ButtonNamed("Buy  ·  50").interactable);
            Click("pet_2");
            Assert.IsTrue(Exists("Watch ad  0/3"));
            Click("pet_3");
            Assert.IsTrue(Exists("View set"));
            Click("pet_4");
            Assert.IsTrue(Exists("View set"));
        }

        [UnityTest]
        public IEnumerator LeavingPremiumDemoRestoresTheRealLookWithLatestPlayOwnership()
        {
            var app = Object.FindAnyObjectByType<RoadApp>();
            Click("Shop");
            Click("Buy  ·  50");
            CloseModal();
            string original = PlayerPrefs.GetString(Key);
            app.OnBillingEvent("owned:huehop_starlight:1");
            app.OnBillingEvent("owned:huehop_no_ads:1");
            yield return null;
            Click("Settings");
            Click("Premium demo");
            Click("Start demo");
            app.OnBillingEvent("owned:huehop_starlight:0");
            app.OnBillingEvent("owned:huehop_woodland:1");
            app.OnBillingEvent("owned:huehop_no_ads:0");
            yield return null;
            Click("Shop");
            Assert.IsTrue(ButtonNamed("Buy  ·  50").interactable);
            Click("pet_3");
            Click("Equip");
            Click("pet_2");
            Assert.IsTrue(ButtonNamed("Stamp  0/3").interactable);
            CloseModal();
            Click("Settings");
            // The home screen behind the settings panel has its own exit button.
            Button exit = ButtonNamed("Privacy policy").transform.parent.GetComponentsInChildren<Button>()
                .Single(button => button.name == "Exit demo");
            Assert.IsTrue(exit.interactable);
            exit.onClick.Invoke();
            yield return null;
            Assert.AreEqual(original, PlayerPrefs.GetString(Key));
            Assert.AreEqual(0, SavedGame().Coins);
            Click("Shop");
            Assert.IsTrue(Exists("Bunny"));
            Assert.IsTrue(Exists("Equipped"));
            Click("pet_2");
            Assert.IsTrue(Exists("Watch ad  0/3"));
            Click("pet_3");
            Assert.IsTrue(Exists("View set"));
            Click("pet_4");
            Click("Equip");
            Assert.IsTrue(Exists("Equipped"));
        }

        [UnityTest]
        public IEnumerator FirstRunAllowsOnlyFamilyBannersForMinorsAndNoAdsForSkips()
        {
            string firstRun = PlayerPrefs.GetString(Key);
            foreach (string response in new[] { "5 or under", "6–8", "9–12", "13–15", "16–17", "Skip" })
            {
                // A preceding case may have equipped the restored set in its own save.
                PlayerPrefs.SetString(Key, firstRun);
                PlayerPrefs.DeleteKey(Audience);
                yield return SceneManager.LoadSceneAsync("MainScene");
                yield return null;
                Assert.IsTrue(Exists("Your age group"));
                var app = Object.FindAnyObjectByType<RoadApp>();
                int room = 0;
                app.AdCommand = (action, value, _) =>
                {
                    Assert.AreNotEqual("Skip", response);
                    Assert.AreEqual("banner", action);
                    room = value;
                };
                app.BillingCommand = action => Assert.AreEqual("restore", action);
                app.OnBillingEvent("owned:huehop_no_ads:0");
                app.OnBillingEvent("price:huehop_woodland:€1.99");
                app.OnAdEvent("consent:1");
                Assert.Zero(room);
                Click(response);
                app.OnAdEvent("privacy:1");
                app.OnAdEvent("video:1");
                yield return null;
                Assert.AreEqual(response == "Skip" ? 0 : 2, PlayerPrefs.GetInt(Audience));
                Assert.AreEqual(response != "Skip", room > 0);
                Assert.IsFalse(Exists("Your age group"));
                Click("Junior");
                Assert.Zero(room);
                CloseModal();
                Assert.AreEqual(response != "Skip", room > 0);
                Click("Settings");
                Assert.Zero(room);
                Assert.IsFalse(Exists("Privacy choices"));
                Assert.IsFalse(Exists("Ad-free pass"));
                Click("Restore purchases");
                CloseModal();
                Click("Shop");
                Click("pet_2");
                Assert.IsFalse(Exists("Watch ad  0/3"));
                Click("pet_4");
                Assert.IsFalse(Exists("View set"));
                Assert.IsTrue(Exists("Premium demo"));
                app.OnBillingEvent("owned:huehop_woodland:1");
                yield return null;
                Click("Equip");
                Assert.IsTrue(Exists("Equipped"));
                app.BillingCommand = null;
                app.AdCommand = null;
            }
        }

        [UnityTest]
        public IEnumerator FamilyBannersOnlyOnHomeAndFirstWinAndDisappearForSubscribers()
        {
            PlayerPrefs.SetInt(Audience, 2);
            yield return SceneManager.LoadSceneAsync("MainScene");
            yield return null;
            var app = AtBreak();
            int room = 0;
            app.AdCommand = (action, value, _) =>
            {
                if (action == "dispose") { room = 0; return; }
                Assert.AreEqual("banner", action);
                room = value;
            };
            app.OnAdEvent("video:1");
            app.OnAdEvent("consent:1");
            app.OnBillingEvent("owned:huehop_no_ads:0");
            yield return null;
            Assert.Positive(room);
            Click("Play");
            Assert.Zero(room);
            Click("Ready");
            Click("Draw now");
            Drag(0, RoadGenerator.Generate(Seed, 1).Solution.ShortRoute[1]);
            Click("Confirm Route");
            Assert.Zero(room);
            yield return WaitForResult("Level complete!");
            Assert.Positive(room);
            Assert.IsFalse(Exists("Watch ad   +3 crystals"));
            Click("Review route");
            Assert.Zero(room);
            Click("Back to results");
            Assert.Positive(room);
            Click("Next Level");
            Assert.Zero(room);
            Assert.IsTrue(Exists("Level 2"));
            app.OnBillingEvent("owned:huehop_no_ads:1");
            Assert.Zero(room);
        }

        [UnityTest]
        public IEnumerator FirstRunStoresOnlyTheAgeDecisionAndLoadsItBeforeBilling()
        {
            PlayerPrefs.DeleteKey(Audience);
            RoadLocale.Save(RoadLanguage.Russian);
            yield return SceneManager.LoadSceneAsync("MainScene");
            yield return null;
            Assert.IsTrue(Exists("Твой возраст"));
            Click("18+");
            Assert.AreEqual(1, PlayerPrefs.GetInt(Audience));
            yield return SceneManager.LoadSceneAsync("MainScene");
            yield return null;
            Assert.IsFalse(Exists("Твой возраст"));
            Click("Настройки");
            Assert.IsTrue(Exists("Без рекламы"));
        }

        [UnityTest]
        public IEnumerator PrivacyPolicyIsScrollableAndLocalized()
        {
            Click("Settings");
            Click("Privacy policy");
            yield return null;
            var view = Object.FindAnyObjectByType<ScrollRect>();
            Assert.Greater(view.content.rect.height, view.viewport.rect.height);
            Click("Back to Settings");
            Click("Русский");
            Click("Политика конфиденциальности");
            Assert.IsTrue(Exists("Игра на этом устройстве"));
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

        [TestCase("ru", "US", "Russian")]
        [TestCase("DE", "RU", "German")]
        [TestCase("", "RU", "Russian")]
        [TestCase("tr,", "US", "Turkish")]
        [TestCase(", tr ,de", "DE", "Turkish")]
        [TestCase("unknown", "TR", "Turkish")]
        [TestCase(null, "KZ", "English")]
        [TestCase(" ", null, "English")]
        [TestCase("US", "TR", "English")]
        [TestCase("AT", "DE", "English")]
        [TestCase("BR", "ES", "English")]
        [TestCase(null, "DE", "German")]
        [TestCase("mx", "DE", "Spanish")]
        public void RegionSelectionUsesTheCurrentNetworkFirst(string network, string region, string expected)
        {
            Assert.That(RoadLocale.ForCountries(network, region).ToString(), Is.EqualTo(expected));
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
        public void InterfaceFontsIncludeLocalizedCharactersWithoutFallback()
        {
            // Check the actual font face. A system fallback can render a thinner letter.
            const string required = "AtlasЯёлка×÷−" + "ÇçĞğİıÖöŞşÜüÂâÎîÛû₺" + "ÄäßÁáÉéÍíÑñÓóÚú¿¡";
            var theme = new RoadTheme();
            FontEngine.InitializeFontEngine();
            foreach (Font font in new[] { theme.Display, theme.Bold, theme.Body })
            {
                Assert.That(font.name, Does.StartWith("Inter"));
                Assert.That(FontEngine.LoadFontFace(font), Is.EqualTo(FontEngineError.Success), font.name);
                foreach (char letter in required)
                    Assert.That(FontEngine.TryGetGlyphIndex(letter, out uint index) && index != 0,
                        Is.True, $"{font.name} is missing {letter} (U+{(int)letter:X4})");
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
