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
    public sealed class RoadJuniorTests
    {
        private const string GameKey = "RenkYolu.Campaign.1";
        private const string AgeKey = RoadApp.AudienceKey;
        private string oldGame, oldLanguage;
        private int? oldAge;

        [UnitySetUp]
        public IEnumerator StartGame()
        {
            oldGame = PlayerPrefs.HasKey(GameKey) ? PlayerPrefs.GetString(GameKey) : null;
            oldLanguage = PlayerPrefs.HasKey(RoadLocale.PreferenceKey) ? PlayerPrefs.GetString(RoadLocale.PreferenceKey) : null;
            oldAge = PlayerPrefs.HasKey(AgeKey) ? PlayerPrefs.GetInt(AgeKey) : null;
            PlayerPrefs.DeleteKey(AgeKey);
            PlayerPrefs.SetString(GameKey, JsonUtility.ToJson(new RoadProgress(711) { muted = true }));
            RoadLocale.Save(RoadLanguage.English);
            yield return SceneManager.LoadSceneAsync("MainScene");
            yield return null;
            var skip = Object.FindObjectsByType<Button>().SingleOrDefault(button => button.name == "Skip");
            if (skip != null) skip.onClick.Invoke();
            yield return null;
        }

        [TearDown]
        public void RestorePreferences()
        {
            if (oldGame != null) PlayerPrefs.SetString(GameKey, oldGame);
            else PlayerPrefs.DeleteKey(GameKey);
            if (oldLanguage != null) PlayerPrefs.SetString(RoadLocale.PreferenceKey, oldLanguage);
            else PlayerPrefs.DeleteKey(RoadLocale.PreferenceKey);
            if (oldAge.HasValue) PlayerPrefs.SetInt(AgeKey, oldAge.Value);
            else PlayerPrefs.DeleteKey(AgeKey);
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator TapsAndDragsFinishWithoutRewardsAdsOrPurchases()
        {
            var app = Object.FindAnyObjectByType<RoadApp>();
            string before = PlayerPrefs.GetString(GameKey);
            app.AdCommand = (action, room, _) =>
            {
                if ((action == "banner" && room > 0) || action == "start" || action == "video" || action == "break")
                    Assert.Fail("Unexpected ad command " + action);
            };
            app.BillingCommand = action =>
            {
                if (action != "resume" && action != "dispose") Assert.Fail("Unexpected billing command " + action);
            };
            Click("Junior");
            yield return null;
            Canvas.ForceUpdateCanvases();
            var board = GameObject.Find("Junior board");
            var sample = GameObject.Find("Match").transform.GetChild(0).GetComponent<Image>();
            var tiles = board.transform.Cast<RectTransform>().Where(child => child.name == "Tile").ToArray();
            Assert.AreEqual(9, tiles.Length);
            bool Matches(RectTransform tile) => tile.GetChild(1).GetComponent<Image>().sprite == sample.sprite;
            bool Checked(RectTransform tile) => tile.Find("check").GetComponent<Image>().enabled;

            // An unrelated touch offers a hint without changing the puzzle.
            Touch(tiles.First(tile => !Matches(tile)));
            Assert.AreEqual(0, tiles.Count(Checked));
            for (int group = 1; group <= 3; group++)
            {
                var matches = tiles.Where(Matches).ToArray();
                Assert.AreEqual(3, matches.Length);
                Touch(matches[0]);
                Touch(matches[0]);
                Assert.AreEqual(group * 3 - 2, tiles.Count(Checked));
                Touch(matches[1], matches[2]);
                Assert.AreEqual(group * 3, tiles.Count(Checked));
            }
            Assert.IsTrue(Object.FindObjectsByType<Text>().Any(text => text.text == "You found them all!"));
            Click("New shapes");
            yield return null;
            Assert.IsFalse(Object.FindObjectsByType<Text>().Any(text => text.text == "You found them all!"));
            Close();
            yield return null;
            Assert.IsNull(GameObject.Find("Junior board"));
            Assert.IsNull(app.CurrentRound);
            Assert.AreEqual(before, PlayerPrefs.GetString(GameKey));

            void Touch(RectTransform start, RectTransform end = null)
            {
                Vector2 Center(RectTransform tile) =>
                    RectTransformUtility.WorldToScreenPoint(null, tile.TransformPoint(tile.rect.center));
                var data = new PointerEventData(EventSystem.current)
                {
                    pointerId = 1, button = PointerEventData.InputButton.Left, position = Center(start)
                };
                ExecuteEvents.Execute(board, data, ExecuteEvents.pointerDownHandler);
                if (end != null)
                {
                    data.position = Center(end);
                    ExecuteEvents.Execute(board, data, ExecuteEvents.dragHandler);
                }
                ExecuteEvents.Execute(board, data, ExecuteEvents.pointerUpHandler);
            }
        }

        [UnityTest]
        public IEnumerator RussianBoardSurvivesPauseAndClosesMidGame()
        {
            Click("Settings");
            Click("Русский");
            Close();
            Click("Малышам");
            var app = Object.FindAnyObjectByType<RoadApp>();
            app.SendMessage("OnApplicationPause", true);
            yield return null;
            app.SendMessage("OnApplicationPause", false);
            yield return null;
            Assert.IsTrue(Object.FindObjectsByType<Text>().Any(text => text.text == "Найди такие же фигуры"));
            Click("Ещё раз");
            Close();
            yield return null;
            Assert.IsNull(GameObject.Find("Junior board"));
            Assert.IsTrue(Object.FindObjectsByType<Button>().Any(button => button.name == "Играть"));
        }

        private static void Click(string name) =>
            Object.FindObjectsByType<Button>().Single(button => button.name == name).onClick.Invoke();

        private static void Close() =>
            Object.FindObjectsByType<Button>().Single(button => button.transform.Find("close") != null).onClick.Invoke();
    }
}
