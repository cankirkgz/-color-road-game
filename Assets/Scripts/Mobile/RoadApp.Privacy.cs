using UnityEngine;
using UnityEngine.UI;

namespace RenkYolu.Mobile
{
    public sealed partial class RoadApp
    {
        private void ShowPrivacy()
        {
            string title = T("Privacy policy", "Политика конфиденциальности", "Datenschutz", "Política de privacidad", "Gizlilik politikası");
            RectTransform card = OpenModal(title, 742);
            FitNumber(Label(card, title, 27, 21, 350, 55, 36, RoadTheme.Cream, theme.Display), 20);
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

            Heading(T("Your game on this device", "Игра на этом устройстве", "Dein Spiel auf diesem Gerät", "Tu partida en este dispositivo", "Bu cihazdaki oyunun"));
            Paragraph(T("You can play without a game account. The app saves levels, scores, settings, currency, rewards and wardrobe choices on your device so you can continue playing.",
                "Играть можно без регистрации. Игра сохраняет на устройстве уровни, очки, настройки, валюту, награды и выбранные образы, чтобы можно было продолжить игру.",
                "Du kannst ohne Spielkonto spielen. Die App speichert Level, Punktestände, Einstellungen, Spielwährung, Belohnungen und deine Auswahl in der Garderobe auf deinem Gerät, damit du später weiterspielen kannst.",
                "Puedes jugar sin crear una cuenta. Para que puedas retomar la partida, la aplicación guarda en tu dispositivo los niveles, los puntos, los ajustes, las monedas, los premios y el vestuario que hayas elegido.", "Oyun hesabı açmadan oynayabilirsin. Oyuna kaldığın yerden devam edebilmen için bölümler, puanlar, ayarlar, oyun parası, ödüller ve gardırop seçimleri cihazında saklanır."));
            Paragraph(T("The game checks the mobile network country or device region locally to choose a language automatically. A language you select in Settings is saved on this device.",
                    "Игра выбирает язык автоматически по стране мобильной сети или региону устройства. Проверка выполняется на устройстве. Игра сохраняет язык, выбранный в настройках.",
                    "Das Spiel wählt die Sprache automatisch anhand des Mobilfunklands oder der Geräteregion. Die Prüfung erfolgt lokal. Deine Sprachwahl in den Einstellungen wird auf dem Gerät gespeichert.",
                    "El juego elige el idioma automáticamente según el país de la red móvil o la región del dispositivo. La comprobación es local. El idioma que elijas en Ajustes se guarda en el dispositivo.", "Oyun, dili otomatik seçmek için mobil şebekenin ülkesini veya cihazın bölgesini cihazında kontrol eder. Ayarlardan seçtiğin dil cihazına kaydedilir."));

            Heading(T("Children and families", "Дети и семьи", "Kinder und Familien", "Menores y familias", "Çocuklar ve aileler"));
            Paragraph(T("Your device stores one setting (under 18, adult or skipped). We do not keep or send the age range you picked. If you skip, we do not request ads. Only adults can make new real-money purchases. Everyone can restore existing purchases.",
                "На устройстве хранится одна отметка (младше 18 лет, взрослый или вопрос пропущен). Выбранный возрастной диапазон не сохраняется и не передаётся. При пропуске вопроса реклама не запрашивается. Новые покупки за деньги доступны только взрослым. Восстановить покупки могут все.",
                "Dein Gerät speichert nur eine Angabe (unter 18, volljährig oder übersprungen). Deine genaue Altersgruppe wird weder gespeichert noch übermittelt. Überspringst du die Frage, fordern wir keine Werbung an. Nur Erwachsene können neue Käufe für echtes Geld tätigen. Frühere Käufe können alle wiederherstellen.",
                "Tu dispositivo guarda una sola opción (menor de 18 años, mayor de edad o pregunta omitida). No guardamos ni enviamos el intervalo de edad elegido. Si omites la pregunta, no solicitamos anuncios. Solo los adultos pueden hacer nuevas compras con dinero real. Cualquiera puede restaurar compras anteriores.", "Cihazında yalnızca tek bir tercih saklanır (18 yaş altı, yetişkin veya atlandı). Seçtiğin yaş aralığını saklamayız veya göndermeyiz. Atlarsan reklam istemeyiz. Sadece yetişkinler gerçek parayla yeni alışveriş yapabilir. Herkes önceki satın alımlarını geri yükleyebilir."));
            Paragraph(T("For players under 18, we tell Google to apply child protections and skip ad consent prompts. A single banner may appear on the main menu or after a first win. No ad breaks or rewarded videos are shown to these players. Junior mode has no ads.",
                "Для игроков младше 18 лет мы просим Google включить защиту для детей и не запрашивать согласие на рекламу. В главном меню или после первой победы может появиться один баннер. Для этих игроков нет рекламных пауз и видео за награды. В режиме «Малышам» рекламы нет.",
                "Für Personen unter 18 weisen wir Google an, den Kinderschutz zu aktivieren und keine Einwilligung zu Werbung abzufragen. Im Hauptmenü oder nach einem ersten Sieg kann ein einzelnes Banner erscheinen. Werbepausen und Videos mit Belohnungen gibt es für diese Gruppe nicht. Der Junior-Modus ist werbefrei.",
                "Para menores de 18 años, pedimos a Google que active la protección infantil y no solicite consentimiento publicitario. Puede aparecer un solo banner en el menú principal o tras una primera victoria. Los menores no ven pausas publicitarias ni vídeos con recompensa. El modo Júnior no tiene anuncios.", "18 yaş altındaysan Google'dan çocuklara yönelik korumaları uygulamasını isteriz ve reklam izni sorulmaz. Ana menüde veya ilk zaferden sonra tek bir banner gösterilebilir. Reklam arası ve ödüllü video yoktur. Minikler modunda reklam gösterilmez."));
            Heading(T("Ads and consent", "Реклама и согласие", "Werbung und Einwilligung", "Anuncios y consentimiento", "Reklamlar ve izinler"));
            Paragraph(T("All ads are requested with personalization off and a G rating. Google checks if ads can be requested. Adults can review privacy choices in Settings when available. The premium demo and an active ad-free pass remove ads. We do not request Android advertising ID permission.",
                "Игра запрашивает только неперсонализированную рекламу с рейтингом G. Google проверяет, можно ли запрашивать рекламу. Взрослые могут изменить параметры согласия в настройках, если они доступны. В премиум-демо и при активной подписке рекламы нет. Игра не запрашивает разрешение на рекламный идентификатор Android.",
                "Wir fordern nur nicht personalisierte Werbung mit der Einstufung G für alle Altersgruppen an. Google prüft, ob Werbung angefordert werden darf. Erwachsene können ihre Datenschutzoptionen in den Einstellungen einsehen, sofern verfügbar. Mit der Premium-Demo oder einem aktiven Werbefrei-Abo siehst du keine Werbung. Wir fordern keine Berechtigung für die Android-Werbe-ID an.",
                "Solo solicitamos anuncios sin personalizar y con clasificación G, para todos los públicos. Google comprueba si se pueden solicitar. Los adultos pueden revisar las opciones de privacidad en Ajustes cuando estén disponibles. La demo prémium y el pase sin anuncios activo eliminan la publicidad. No pedimos permiso para usar el ID de publicidad de Android.", "Tüm reklamlar kişiselleştirme kapalı ve G derecesiyle istenir. Google reklam istenip istenemeyeceğini kontrol eder. Yetişkinler, sunulduğunda Ayarlar'dan gizlilik tercihlerini inceleyebilir. Premium denemede ve reklamsız üyelik süresince reklam gösterilmez. Android reklam kimliği izni istemeyiz."));
            Paragraph(T("Google AdMob can collect and share IP addresses, approximate location, app activity, diagnostics and applicable device, app or account identifiers for ads, analytics and fraud prevention. Google encrypts ad data in transit.",
                "Google AdMob может собирать и передавать IP-адрес, примерное местоположение, сведения об использовании игры, диагностику и доступные идентификаторы устройства, приложения или аккаунта для рекламы, аналитики и защиты от мошенничества. Google шифрует эти данные при передаче.",
                "Google AdMob kann IP-Adressen, den ungefähren Standort, App-Aktivitäten, Diagnosedaten und gegebenenfalls Geräte-, App- oder Kontokennungen für Werbung, Analysen und Betrugsprävention erheben und weitergeben. Google verschlüsselt die Werbedaten bei der Übertragung.",
                "Google AdMob puede recopilar y compartir direcciones IP, ubicación aproximada, actividad en la aplicación, datos de diagnóstico y, cuando corresponda, identificadores de dispositivo, aplicación o cuenta con fines publicitarios, de análisis y de prevención del fraude. Google cifra los datos publicitarios durante la transmisión.", "Google AdMob reklam, analiz ve sahtekârlığı önleme amacıyla IP adreslerini, yaklaşık konumu, uygulama etkinliğini, tanılama bilgilerini ve ilgili cihaz, uygulama veya hesap kimliklerini toplayıp paylaşabilir. Google reklam verilerini aktarım sırasında şifreler."));

            Heading(T("Google Play purchases", "Покупки в Google Play", "Käufe über Google Play", "Compras en Google Play", "Google Play satın alımları"));
            Paragraph(T("Google Play processes payments. The game checks signed purchase details on your device and uses product IDs, purchase status and tokens to confirm purchases and restore access. It never receives your card details.",
                "Платежи обрабатывает Google Play. Игра проверяет цифровую подпись покупки на устройстве и использует код товара, статус и токен покупки для подтверждения оплаты и восстановления доступа. Игра не получает данные банковской карты.",
                "Google Play wickelt Zahlungen ab. Das Spiel prüft die signierten Kaufdaten auf deinem Gerät und verwendet Produkt-IDs, Kaufstatus und Tokens, um Käufe zu bestätigen und den Zugriff wiederherzustellen. Deine Kartendaten erhält das Spiel nie.",
                "Google Play procesa los pagos. El juego verifica en tu dispositivo los datos firmados de cada compra y usa los identificadores de producto, el estado de la compra y los códigos de compra para confirmar las operaciones y restaurar el acceso. El juego nunca recibe los datos de tu tarjeta.", "Ödemeleri Google Play işler. Oyun, imzalı satın alma bilgilerini cihazında kontrol eder. İşlemi doğrulamak ve erişimi geri yüklemek için ürün kimliklerini, satın alma durumunu ve işlem belirteçlerini kullanır. Kart bilgilerin oyuna iletilmez."));

            Heading(T("Storage and deletion", "Хранение и удаление", "Speicherung und Löschung", "Almacenamiento y eliminación", "Saklama ve silme"));
            Paragraph(T("Clear the app's storage in Android settings to delete the local save. You will lose your progress. Device backups may keep a copy. Clearing storage or uninstalling the game leaves Google records and subscriptions in place. Manage subscriptions in Google Play.",
                "Чтобы удалить локальные данные, очистите хранилище игры в настройках Android. Прогресс будет потерян. Копия может остаться в резервной копии устройства. Удаление игры или её данных не отменяет подписку и не удаляет записи Google. Управлять подпиской можно в Google Play.",
                "Wenn du in den Android-Einstellungen die App-Daten löschst, gehen dein lokaler Spielstand und dein Fortschritt verloren. In Gerätesicherungen kann eine Kopie verbleiben. Das Löschen der Daten oder die Deinstallation des Spiels hat keinen Einfluss auf die bei Google gespeicherten Daten und deine Abos. Deine Abos verwaltest du in Google Play.",
                "Si borras los datos de la aplicación en los ajustes de Android, se eliminará la partida local y perderás el progreso. Puede quedar una copia de seguridad en el dispositivo. Borrar los datos o desinstalar el juego no elimina los registros de Google ni cancela las suscripciones. Puedes gestionarlas en Google Play.", "Yerel kaydı silmek için Android ayarlarından uygulama verilerini temizle. İlerlemen silinir. Cihaz yedeklerinde bir kopya kalabilir. Verileri temizlemek veya oyunu kaldırmak Google kayıtlarını silmez ve abonelikleri iptal etmez. Aboneliklerini Google Play'den yönetebilirsin."));
            Paragraph(T("Google's policy explains how long Google keeps data and how to request deletion. A parent or guardian can contact DevGena Studio on a child's behalf.",
                "В политике Google указаны сроки хранения данных и порядок их удаления. Родитель или опекун может обратиться в DevGena Studio от имени ребёнка.",
                "In der Datenschutzerklärung von Google steht, wie lange Google Daten speichert und wie du die Löschung beantragen kannst. Eltern oder Erziehungsberechtigte können sich im Namen eines Kindes an DevGena Studio wenden.",
                "La política de Google explica cuánto tiempo conserva los datos y cómo solicitar que se eliminen. Los padres o tutores pueden ponerse en contacto con DevGena Studio en nombre de un menor.", "Google'ın politikasında verilerin ne kadar süre saklandığı ve nasıl silme talebi iletileceği açıklanır. Ebeveynler veya vasiler çocuk adına DevGena Studio ile iletişime geçebilir."));

            Heading(T("Contact the developer", "Связь с разработчиком", "Kontakt zum Entwickler", "Contacto con el desarrollador", "Geliştiriciye ulaş"));
            string email = PrivacyEmail();
            if (string.IsNullOrEmpty(email))
                Paragraph(T("For privacy questions, see App support on the game's Google Play page.",
                    "По вопросам обработки данных см. раздел поддержки на странице игры в Google Play.",
                    "Bei Fragen zum Datenschutz findest du Hilfe auf der Google Play-Seite des Spiels unter „App-Support“.",
                    "Si tienes dudas sobre privacidad, consulta la sección de asistencia de la ficha del juego en Google Play.", "Gizlilikle ilgili soruların için oyunun Google Play sayfasındaki Uygulama desteği bölümüne bak."));
            else
            {
                Paragraph(T("For privacy questions and data requests, email",
                    "По вопросам обработки данных пишите на адрес",
                    "Bei Datenschutzfragen und Datenanfragen schreib an",
                    "Para consultas de privacidad o solicitudes sobre tus datos, escribe a", "Gizlilik soruların ve veri taleplerin için e-posta adresimiz") + "\n" + email);
                Paragraph(T("The developer keeps your email and message as long as needed to answer and meet applicable obligations. Please leave out passwords and payment details.",
                    "Разработчик хранит адрес и текст письма, пока это необходимо для ответа и выполнения применимых обязательств. Не отправляйте пароли и платёжные данные.",
                    "Der Entwickler speichert deine E-Mail-Adresse und deine Nachricht so lange, wie es zur Beantwortung und zur Erfüllung geltender Pflichten nötig ist. Bitte sende keine Passwörter oder Zahlungsdaten.",
                    "El desarrollador conserva tu dirección de correo y tu mensaje el tiempo necesario para responder y cumplir sus obligaciones. No envíes contraseñas ni datos de pago.", "Geliştirici, e-postanı ve mesajını yanıt vermek ve yasal yükümlülüklerini yerine getirmek için gereken süre boyunca saklar. Lütfen şifrelerini veya ödeme bilgilerini paylaşma."));
            }

            content.sizeDelta = new Vector2(398, top);
            scroll.content = content;
            theme.Box(card, "Track", 436, 128, 4, height, RoadTheme.Rim, 2);
            float length = Mathf.Clamp(height * height / top, 36, height);
            var marker = theme.Box(card, "Position", 435, 128, 6, length, RoadTheme.Mint, 3).rectTransform;
            scroll.onValueChanged.AddListener(pos =>
                marker.anchoredPosition = new Vector2(435, -128 - (height - length) * (1 - Mathf.Clamp01(pos.y))));
            if (AdultPlayer)
                theme.Button(card, T("Read policy online", "Открыть политику в браузере", "Datenschutz online lesen", "Leer la política en la web", "Politikayı internette oku"), 27, 608, 414, 49,
                    RoadTheme.Raised, RoadTheme.Cream,
                    () => Application.OpenURL("https://huehop-atlas-privacy.vercel.app/" + T("#en", "#ru", "#de", "#es", "#tr")));
            else
                Label(card, "DevGena Studio", 27, 608, 414, 49, 20, RoadTheme.Muted, theme.Bold, TextAnchor.MiddleCenter);
            theme.Button(card, T("Back to Settings", "Назад к настройкам", "Zurück zu den Einstellungen", "Volver a Ajustes", "Ayarlara dön"), 27, 668, 414, 50,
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
