using System;
using System.Globalization;
using UnityEngine;

namespace RenkYolu.Mobile
{
    internal enum RoadLanguage { English, Russian, German, Spanish, Turkish }

    internal static class RoadLocale
    {
        // Older builds stored automatic and manual choices under the same key.
        // Only a deliberate choice overrides country detection from this version on.
        internal const string PreferenceKey = "RenkYolu.LanguageOverride";

        internal static RoadLanguage? Override => PlayerPrefs.GetString(PreferenceKey) switch
        {
            "en" => RoadLanguage.English,
            "ru" => RoadLanguage.Russian,
            "de" => RoadLanguage.German,
            "es" => RoadLanguage.Spanish,
            "tr" => RoadLanguage.Turkish,
            _ => null
        };

        internal static RoadLanguage Load() => Override ?? Detect();

        internal static RoadLanguage Detect()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            string network = CountryCode(ReadAndroidNetworkCountry());
            return ForCountries(network, network == null ? ReadAndroidDeviceCountry() : null);
#else
            return ForCountries(null, RegionInfo.CurrentRegion.TwoLetterISORegionName);
#endif
        }

        private static string CountryCode(string countries)
        {
            if (string.IsNullOrWhiteSpace(countries)) return null;
            foreach (string entry in countries.Split(','))
            {
                string code = entry.Trim().ToUpperInvariant();
                if (code.Length == 2 && code[0] >= 'A' && code[0] <= 'Z' &&
                    code[1] >= 'A' && code[1] <= 'Z' && code != "ZZ")
                    return code;
            }
            return null;
        }

        internal static RoadLanguage ForCountries(string networkCountry, string deviceCountry) =>
            (CountryCode(networkCountry) ?? CountryCode(deviceCountry)) switch
            {
                "TR" => RoadLanguage.Turkish,
                "RU" => RoadLanguage.Russian,
                "DE" => RoadLanguage.German,
                "ES" or "AR" or "BO" or "CL" or "CO" or "CR" or "CU" or "DO" or "EC" or "GQ" or
                "GT" or "HN" or "MX" or "NI" or "PA" or "PE" or "PR" or "PY" or "SV" or "UY" or
                "VE" => RoadLanguage.Spanish,
                _ => RoadLanguage.English
            };

        internal static void Save(RoadLanguage? language)
        {
            if (!language.HasValue)
                PlayerPrefs.DeleteKey(PreferenceKey);
            else
                PlayerPrefs.SetString(PreferenceKey, language.Value switch
                {
                    RoadLanguage.Russian => "ru",
                    RoadLanguage.German => "de",
                    RoadLanguage.Spanish => "es",
                    RoadLanguage.Turkish => "tr",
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
