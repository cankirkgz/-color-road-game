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

            Heading(T("Children and families", "Дети и семьи"));
            Paragraph(T("We save only whether you confirmed you are 18 or older, on this device. We do not send your answer anywhere. Players under 18 and those who skip the question get no ads, ad consent prompts or new real-money purchases. Existing purchases can still be restored.",
                "Только на этом устройстве сохраняется отметка о том, подтвердили ли вы возраст 18 лет или старше. Ответ никуда не передаётся. Если вы младше 18 лет или пропустили вопрос, нет рекламы, запросов согласия на неё и новых покупок за деньги. Прошлые покупки можно восстановить."));
            Heading(T("Ads and consent", "Реклама и согласие"));
            Paragraph(T("Only adults without an active ad-free pass can receive non-personalized, G-rated ads. Google checks consent choices before ads are requested. You can review these choices in Settings when available. We do not request Android advertising ID permission.",
                "Только взрослым без активной подписки может показываться неперсонализированная реклама с рейтингом G. Google проверяет согласие перед запросом рекламы. Если в настройках доступен пункт управления согласием, там можно изменить свой выбор. Игра не запрашивает разрешение на рекламный идентификатор Android."));
            Paragraph(T("Google AdMob can collect and share IP addresses, approximate location, app activity, diagnostics and applicable device, app or account identifiers for ads, analytics and fraud prevention. Google encrypts ad data in transit.",
                "Google AdMob может собирать и передавать IP-адрес, примерное местоположение, сведения об использовании игры, диагностику и доступные идентификаторы устройства, приложения или аккаунта для рекламы, аналитики и защиты от мошенничества. Google шифрует эти данные при передаче."));

            Heading(T("Google Play purchases", "Покупки в Google Play"));
            Paragraph(T("Google Play processes payments. The game checks signed purchase details on your device and uses product IDs, purchase status and tokens to confirm purchases and restore access. It never receives your card details.",
                "Платежи обрабатывает Google Play. Игра проверяет цифровую подпись покупки на устройстве и использует код товара, статус и токен покупки для подтверждения оплаты и восстановления доступа. Игра не получает данные банковской карты."));

            Heading(T("Storage and deletion", "Хранение и удаление"));
            Paragraph(T("Clear the app's storage in Android settings to delete the local save. You will lose your progress. Device backups may keep a copy. Clearing storage or uninstalling the game leaves Google records and subscriptions in place. Manage subscriptions in Google Play.",
                "Чтобы удалить локальные данные, очистите хранилище игры в настройках Android. Прогресс будет потерян. Копия может остаться в резервной копии устройства. Удаление игры или её данных не отменяет подписку и не удаляет записи Google. Управлять подпиской можно в Google Play."));
            Paragraph(T("Google's policy explains how long Google keeps data and how to request deletion. A parent or guardian can contact DevGena Studio on a child's behalf.",
                "В политике Google указаны сроки хранения данных и порядок их удаления. Родитель или опекун может обратиться в DevGena Studio от имени ребёнка."));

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
            if (AdultPlayer)
                theme.Button(card, T("Read policy online", "Открыть политику в браузере"), 27, 608, 414, 49,
                    RoadTheme.Raised, RoadTheme.Cream,
                    () => Application.OpenURL("https://huehop-atlas-privacy.vercel.app/" + T("#en", "#ru")));
            else
                Label(card, "DevGena Studio", 27, 608, 414, 49, 20, RoadTheme.Muted, theme.Bold, TextAnchor.MiddleCenter);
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
