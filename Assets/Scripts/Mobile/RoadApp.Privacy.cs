using UnityEngine;
using UnityEngine.UI;

namespace RenkYolu.Mobile
{
    public sealed partial class RoadApp
    {
        private void ShowPrivacy()
        {
            string title = T("Privacy policy", "Политика конфиденциальности");
            RectTransform card = OpenModal(title, 742);
            Label(card, title, 27, 14, 350, 69, language == RoadLanguage.Russian ? 25 : 36, RoadTheme.Cream, theme.Display);
            Label(card, "Huehop Atlas  ·  " + Application.version, 28, 88, 412, 25, 17, RoadTheme.Sky, theme.Bold);

            const float height = 461;
            Image viewport = theme.Box(card, "Policy", 27, 128, 398, height, Color.clear, 0);
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 36;
            var content = RoadTheme.Place(scroll.viewport, "Policy text", 0, 0, 398, height);
            float top = 0;

            Heading(T("Your game on this device", "Игра на этом устройстве"));
            Paragraph(T("You can play without a game account. The app saves levels, scores, settings, currency, rewards and wardrobe choices on your device so you can continue playing.",
                "Играть можно без регистрации. Игра сохраняет на устройстве уровни, очки, настройки, валюту, награды и выбранные образы, чтобы можно было продолжить игру."));
            Paragraph(T("On first launch, the game checks the mobile network country or device region locally to choose a language. It saves the language. You can change it in Settings.",
                "При первом запуске игра определяет язык по стране мобильной сети или региону устройства. Проверка проходит на устройстве. Игра запоминает язык. Его можно сменить в настройках."));

            Heading(T("Ads and consent", "Реклама и согласие"));
            Paragraph(T("The game skips ads when Google Play confirms an active ad-free pass. Otherwise Google's consent tool checks which options apply and saves your choice. The game requests ads only when the tool allows it. You can review your choices in Settings when the option appears.",
                "Когда Google Play подтверждает подписку без рекламы, игра отключает рекламу. В остальных случаях сервис согласия Google определяет доступные варианты и сохраняет ваш выбор. Игра запрашивает рекламу, только когда сервис это допускает. Если в настройках доступен пункт управления согласием, там можно изменить свой выбор."));
            Paragraph(T("Google AdMob collects and shares data for ads, analytics and fraud prevention. This can include your IP address and approximate location, app launches, taps, video views, diagnostics, advertising ID and account identifiers. The app set ID can help with analytics and fraud prevention. Google encrypts ad data in transit.",
                "Google AdMob собирает и передаёт данные для показа рекламы, аналитики и защиты от мошенничества. Среди них могут быть IP-адрес, примерное местоположение, запуски игры, нажатия, просмотры видео, данные диагностики, рекламный идентификатор и идентификаторы аккаунта. Для аналитики и защиты от мошенничества Google может использовать идентификатор набора приложений. Google шифрует эти данные при передаче."));

            Heading(T("Google Play purchases", "Покупки в Google Play"));
            Paragraph(T("Google Play processes payments. The game checks signed purchase details on your device and uses product IDs, purchase status and tokens to confirm purchases and restore access. It never receives your card details.",
                "Платежи обрабатывает Google Play. Игра проверяет цифровую подпись покупки на устройстве и использует код товара, статус и токен покупки для подтверждения оплаты и восстановления доступа. Игра не получает данные банковской карты."));

            Heading(T("Storage and deletion", "Хранение и удаление"));
            Paragraph(T("Clear the app's storage in Android settings to delete the local save. You will lose your progress. Device backups may keep a copy. Clearing storage or uninstalling the game leaves Google records and subscriptions in place. Manage subscriptions in Google Play.",
                "Чтобы удалить локальные данные, очистите хранилище игры в настройках Android. Прогресс будет потерян. Копия может остаться в резервной копии устройства. Удаление игры или её данных не отменяет подписку и не удаляет записи Google. Управлять подпиской можно в Google Play."));
            Paragraph(T("Google's policy explains how long Google keeps data and how to request deletion. You can also reset or delete your advertising ID in Android settings.",
                "В политике Google указаны сроки хранения данных и порядок их удаления. Рекламный идентификатор можно сбросить или удалить в настройках Android."));

            Heading(T("Contact the developer", "Связь с разработчиком"));
            string email = PrivacyEmail();
            if (string.IsNullOrEmpty(email))
                Paragraph(T("For privacy questions, see App support on the game's Google Play page.",
                    "По вопросам обработки данных см. раздел поддержки на странице игры в Google Play."));
            else
            {
                Paragraph(T("For privacy questions and data requests, email", "По вопросам обработки данных пишите на адрес") + "\n" + email);
                Paragraph(T("The developer keeps your email and message as long as needed to answer and meet applicable obligations. Please leave out passwords and payment details.",
                    "Разработчик хранит адрес и текст письма, пока это необходимо для ответа и выполнения применимых обязательств. Не отправляйте пароли и платёжные данные."));
            }

            content.sizeDelta = new Vector2(398, top);
            scroll.content = content;
            theme.Box(card, "Track", 436, 128, 4, height, RoadTheme.Rim, 2);
            float length = Mathf.Clamp(height * height / top, 36, height);
            var marker = theme.Box(card, "Position", 435, 128, 6, length, RoadTheme.Mint, 3).rectTransform;
            scroll.onValueChanged.AddListener(pos =>
                marker.anchoredPosition = new Vector2(435, -128 - (height - length) * (1 - Mathf.Clamp01(pos.y))));
            theme.Button(card, T("Google Privacy Policy", "Политика конфиденциальности Google"), 27, 608, 414, 49,
                RoadTheme.Raised, RoadTheme.Cream,
                () => Application.OpenURL("https://policies.google.com/privacy?hl=" + T("en", "ru")));
            theme.Button(card, T("Back to Settings", "Назад к настройкам"), 27, 668, 414, 50,
                RoadTheme.Mint, RoadTheme.Ink, ShowSettings, "left");

            void Heading(string text) => Line(text, 22, theme.Bold, RoadTheme.Amber, 8);
            void Paragraph(string text) => Line(text, 19, theme.Body, RoadTheme.Cream, 18);

            void Line(string text, int size, Font font, Color color, int gap)
            {
                var label = Label(content, text, 0, top, 398, 1, size, color, font, TextAnchor.UpperLeft);
                label.supportRichText = false;
                float measured = Mathf.Ceil(label.preferredHeight);
                label.rectTransform.sizeDelta = new Vector2(398, measured);
                top += measured + gap;
            }
        }

        private static string PrivacyEmail()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                using var manager = activity.Call<AndroidJavaObject>("getPackageManager");
                const int getMetaData = 128;
                using var app = manager.Call<AndroidJavaObject>("getApplicationInfo",
                    activity.Call<string>("getPackageName"), getMetaData);
                using var data = app.Get<AndroidJavaObject>("metaData");
                return data?.Call<string>("getString", "com.cankirkgz.huehop.PRIVACY_EMAIL");
            }
            catch (AndroidJavaException) { return null; }
#elif UNITY_EDITOR
            return System.Environment.GetEnvironmentVariable("HUEHOP_PRIVACY_EMAIL");
#else
            return null;
#endif
        }
    }
}
