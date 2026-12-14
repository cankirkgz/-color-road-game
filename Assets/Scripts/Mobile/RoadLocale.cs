using System;
using System.Globalization;
using UnityEngine;

namespace RenkYolu.Mobile
{
    internal enum RoadLanguage { English, Russian, German, Spanish }

    internal static class RoadLocale
    {
        internal const string PreferenceKey = "RenkYolu.Language";

        internal static RoadLanguage Load()
        {
            string saved = PlayerPrefs.GetString(PreferenceKey);
            if (saved == "en")
                return RoadLanguage.English;
            if (saved == "ru")
                return RoadLanguage.Russian;
            if (saved == "de")
                return RoadLanguage.German;
            if (saved == "es")
                return RoadLanguage.Spanish;

#if UNITY_ANDROID && !UNITY_EDITOR
            string networkCountry = ReadAndroidNetworkCountry();
            string deviceCountry = string.IsNullOrWhiteSpace(networkCountry) ? ReadAndroidDeviceCountry() : "";
            RoadLanguage chosen = ForCountries(networkCountry, deviceCountry, Application.systemLanguage);
#else
            RoadLanguage chosen = ForCountries(null, RegionInfo.CurrentRegion.TwoLetterISORegionName, Application.systemLanguage);
#endif
            Save(chosen);
            return chosen;
        }

        internal static RoadLanguage ForCountries(string networkCountry, string deviceCountry,
            SystemLanguage systemLanguage = SystemLanguage.Unknown)
        {
            string country = string.IsNullOrWhiteSpace(networkCountry) ? deviceCountry : networkCountry;
            if (string.Equals(country?.Trim(), "RU", StringComparison.OrdinalIgnoreCase))
                return RoadLanguage.Russian;
            return systemLanguage switch
            {
                SystemLanguage.German => RoadLanguage.German,
                SystemLanguage.Spanish => RoadLanguage.Spanish,
                _ => RoadLanguage.English
            };
        }

        internal static void Save(RoadLanguage language)
        {
            PlayerPrefs.SetString(PreferenceKey, language switch
            {
                RoadLanguage.Russian => "ru",
                RoadLanguage.German => "de",
                RoadLanguage.Spanish => "es",
                _ => "en"
            });
            PlayerPrefs.Save();
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static string ReadAndroidNetworkCountry()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using AndroidJavaObject phone = activity?.Call<AndroidJavaObject>("getSystemService", "phone");
                return phone?.Call<string>("getNetworkCountryIso");
            }
            catch (AndroidJavaException)
            {
                return null;
            }
        }

        private static string ReadAndroidDeviceCountry()
        {
            try
            {
                using var locale = new AndroidJavaClass("java.util.Locale");
                using AndroidJavaObject current = locale.CallStatic<AndroidJavaObject>("getDefault");
                return current?.Call<string>("getCountry");
            }
            catch (AndroidJavaException)
            {
                return null;
            }
        }
#endif
    }
}
