using System.IO;
using UnityEngine;
using static RenkYolu.Mobile.RoadTheme;

namespace RenkYolu.Mobile
{
    public sealed partial class RoadApp
    {
        // Version 1 combined minors and skips. Ask again rather than turning a skip into ad eligibility.
        internal const string AudienceKey = "Huehop.Audience.2";
        private enum Audience { Unset = -1, Skipped = 0, Adult = 1, Family = 2 }
        private Audience audience = Audience.Unset;
        private bool AdultPlayer => audience == Audience.Adult;
        private bool FamilyPlayer => audience == Audience.Family;
        private bool agePrompt;

        // Keep only the treatment. Android backup must not carry an adult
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

        private static Audience LocalAudience(Audience value = Audience.Unset)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                string path = AudiencePath();
                if (value != Audience.Unset) File.WriteAllText(path, ((int)value).ToString());
                if (!File.Exists(path)) return Audience.Unset;
                return File.ReadAllText(path) switch
                {
                    "1" => Audience.Adult, "2" => Audience.Family, "0" => Audience.Skipped, _ => Audience.Unset
                };
            }
            catch (System.Exception e) when (e is IOException || e is System.UnauthorizedAccessException ||
                                            e is AndroidJavaException || e is System.ArgumentException)
            {
                return Audience.Unset;
            }
#else
            if (value != Audience.Unset)
            {
                PlayerPrefs.SetInt(AudienceKey, (int)value);
                PlayerPrefs.Save();
            }
            int saved = PlayerPrefs.GetInt(AudienceKey, -1);
            return saved is >= 0 and <= 2 ? (Audience)saved : Audience.Unset;
#endif
        }

        private void ShowAgePrompt()
        {
            agePrompt = true;
            string title = T("Your age group", "Твой возраст", "Deine Altersgruppe", "Tu edad", "Yaş grubun");
            var card = OpenModal(title, 653, false);
            theme.Icon(card, "spark", 203, 26, 62, Amber);
            FitNumber(Label(card, title, 22, 96, 424, 52, 37, Cream, theme.Display, TextAnchor.MiddleCenter), 23);
            Label(card, T("Choose your age range. We use it to set ad and purchase options.",
                "Выбери свой возраст. От него зависят настройки рекламы и покупок.",
                "Wähle deine Altersgruppe für passende Werbe- und Kaufoptionen.",
                "Elige tu grupo de edad para ajustar los anuncios y las compras.", "Yaş aralığını seç. Reklam ve satın alma seçeneklerini buna göre ayarlarız."),
                28, 154, 412, 82, 21, Muted, theme.Body, TextAnchor.MiddleCenter);
            string[] choices = { T("5 or under", "До 5 включ.", "Bis 5 Jahre", "5 o menos", "5 yaş ve altı"), "6–8", "9–12", "13–15", "16–17", "18+" };
            for (int i = 0; i < choices.Length; i++)
            {
                Audience choice = i == choices.Length - 1 ? Audience.Adult : Audience.Family;
                theme.Button(card, choices[i], 24 + 218 * (i % 2), 256 + 93 * (i / 2), 202, 76,
                    Raised, Cream, () => SelectAudience(choice));
            }
            theme.Button(card, T("Skip", "Пропустить", "Überspringen", "Omitir", "Atla"), 24, 558, 420, 62, Background, Mint, () => SelectAudience(Audience.Skipped));
        }

        private void SelectAudience(Audience choice)
        {
            if (!agePrompt) return;
            agePrompt = false;
            audience = LocalAudience(choice) == choice ? choice : Audience.Unset;
            ShowHome();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (adsAllowed) StartAds();
#endif
        }
    }
}
