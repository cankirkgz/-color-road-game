using System.IO;
using UnityEngine;
using static RenkYolu.Mobile.RoadTheme;

namespace RenkYolu.Mobile
{
    public sealed partial class RoadApp
    {
        private const string AudienceKey = "Huehop.Audience.1";
        private bool AdultPlayer { get; set; }
        private bool agePrompt;

        // Keep only a local yes/no decision. Android backup must not carry an adult
        // selection across to another device. Missing or malformed data fails closed.
#if UNITY_ANDROID && !UNITY_EDITOR
        private static string AudiencePath()
        {
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var directory = activity.Call<AndroidJavaObject>("getNoBackupFilesDir");
            return Path.Combine(directory.Call<string>("getAbsolutePath"), AudienceKey);
        }
#endif

        private static int LocalAudience(int value = -1)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                string path = AudiencePath();
                if (value >= 0) File.WriteAllText(path, value == 1 ? "1" : "0");
                if (!File.Exists(path)) return -1;
                return File.ReadAllText(path) switch { "1" => 1, "0" => 0, _ => -1 };
            }
            catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException ||
                                            e is AndroidJavaException || e is System.ArgumentException)
            {
                return -1;
            }
#else
            if (value >= 0)
            {
                PlayerPrefs.SetInt(AudienceKey, value);
                PlayerPrefs.Save();
            }
            return PlayerPrefs.GetInt(AudienceKey, -1);
#endif
        }

        private void ShowAgePrompt()
        {
            agePrompt = true;
            string title = T("Your age group", "Твой возраст");
            var card = OpenModal(title, 653, false);
            theme.Icon(card, "spark", 203, 26, 62, Amber);
            FitNumber(Label(card, title, 22, 96, 424, 52, 37, Cream, theme.Display, TextAnchor.MiddleCenter), 23);
            Label(card, T("Choose your age range. Your answer stays on this device.",
                "Выбери свой возраст. Ответ останется на этом устройстве."),
                28, 154, 412, 82, 21, Muted, theme.Body, TextAnchor.MiddleCenter);
            string[] choices = { T("5 or under", "До 5 включ."), "6–8", "9–12", "13–15", "16–17", "18+" };
            for (int i = 0; i < choices.Length; i++)
            {
                bool adult = i == choices.Length - 1;
                theme.Button(card, choices[i], 24 + 218 * (i % 2), 256 + 93 * (i / 2), 202, 76,
                    Raised, Cream, () => SelectAudience(adult));
            }
            theme.Button(card, T("Skip", "Пропустить"), 24, 558, 420, 62, Background, Mint, () => SelectAudience(false));
        }

        private void SelectAudience(bool adult)
        {
            if (!agePrompt) return;
            agePrompt = false;
            AdultPlayer = LocalAudience(adult ? 1 : 0) == 1 && adult;
            ShowHome();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (AdultPlayer && adsAllowed) StartAds();
#endif
        }
    }
}
