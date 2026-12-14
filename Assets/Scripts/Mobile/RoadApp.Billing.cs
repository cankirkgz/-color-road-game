using System;
using System.Collections.Generic;
using RenkYolu.Campaign;
using UnityEngine;
using UnityEngine.Scripting;
using static RenkYolu.Mobile.RoadTheme;

namespace RenkYolu.Mobile
{
    public sealed partial class RoadApp
    {
        private readonly HashSet<string> packs = new HashSet<string>();
        private readonly HashSet<string> pending = new HashSet<string>();
        private readonly Dictionary<string, string> prices = new Dictionary<string, string>();
        // Keep Play callbacks live. A demo never writes to the verified inventory.
        private readonly HashSet<string> demoPacks = new HashSet<string> { RoadShop.Starlight, RoadShop.Woodland };
        private RoadProgress regularProgress;
        private RoadLanguage regularLanguage;
        private bool regularTutorialShown;
        private bool InDemo => regularProgress != null;
        private ISet<string> WardrobePacks => InDemo ? demoPacks : packs;
        private bool AdFree => InDemo || packs.Contains(RoadShop.AdFree);
        private bool adsAllowed;
        private bool billingBusy;
        private string billingState, checkoutItem;
        internal Action<string> BillingCommand;

        private string ExitDemoLabel => T("Exit demo", "Выйти из демо", "Demo beenden", "Salir de la demo", "Demodan çık");

        private void ShowDemo()
        {
            string title = T("Premium demo", "Премиум-демо", "Premium-Demo", "Demo prémium", "Premium deneme");
            var card = OpenModal(title, 483);
            FitNumber(Label(card, title, 26, 21, 350, 55, 37, Cream, theme.Display), 22);
            theme.Icon(card, "crown", 196, 87, 76, Amber);
            Label(card, T("Play without ads, collect rewards without videos and equip both premium sets in the Shop.",
                "Играй без рекламы, получай награды без видео и примеряй оба набора в магазине.",
                "Spiel werbefrei, hol Belohnungen ohne Videos und probiere beide Sets im Shop an.",
                "Juega sin anuncios, recibe premios sin vídeos y prueba ambos conjuntos prémium en la tienda.", "Reklamsız oyna, video izlemeden ödülleri al ve mağazadaki iki özel seti de dene."),
                28, 170, 412, 105, 22, Cream, theme.Body, TextAnchor.MiddleCenter);
            Label(card, T("No purchases. Demo progress disappears when you exit. Your saved game stays safe.",
                "Без покупок. Прогресс демо исчезнет при выходе. Твоя основная игра сохранится.",
                "Keine Käufe. Die Demo endet ohne Speichern. Dein Spielstand bleibt erhalten.",
                "Sin compras. Al salir, solo se borra el progreso de la demo. Tu partida queda intacta.", "Satın alma yapılmaz. Çıkınca demo ilerlemen silinir. Kayıtlı oyunun korunur."),
                28, 279, 412, 90, 19, Muted, theme.Body, TextAnchor.MiddleCenter);
            theme.Primary(card, T("Start demo", "Начать демо", "Demo starten", "Probar demo", "Demoyu başlat"), 24, 390, 420, 64, StartDemo, "play");
        }

        private void StartDemo()
        {
            if (InDemo || activeAd != null || phase != Phase.Home) return;
            regularProgress = progress;
            regularLanguage = language;
            regularTutorialShown = tutorialShown;
            progress = new RoadProgress(Guid.NewGuid().GetHashCode()) { muted = progress.muted };
            tutorialShown = false;
            selected = "pet_1";
            ShowHome();
        }

        private void ExitDemo()
        {
            if (!InDemo || activeAd != null || phase != Phase.Home) return;
            progress = regularProgress;
            regularProgress = null;
            UseLanguage(regularLanguage);
            sounds.Muted = progress.muted;
            tutorialShown = regularTutorialShown;
            selected = "pet_1";
            ShowHome();
#if UNITY_ANDROID && !UNITY_EDITOR
            // Billing may have finished its initial query while the demo was open.
            if (adsAllowed) StartAds();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject store;

        private void StartBilling()
        {
            try
            {
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                store = new AndroidJavaObject("com.cankirkgz.huehop.HuehopBilling", activity, gameObject.name);
                BillingCommand = action => store.Call("command", action);
                SendBilling("start");
            }
            catch (AndroidJavaException)
            {
                OnBillingEvent("status:unavailable");
            }
        }
#endif

        private void SendBilling(string action)
        {
            if ((!AdultPlayer || InDemo) && action != "start" && action != "resume" &&
                action != "restore" && action != "dispose") return;
            if (BillingCommand == null) return;
            try { BillingCommand(action); }
            catch (AndroidJavaException) { OnBillingEvent("status:unavailable"); }
        }

        // Never infer ownership from a price, a payment-sheet result or a saved preference.
        [Preserve]
        public void OnBillingEvent(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            var fields = message.Split(new[] { ':' }, 3);
            if (fields.Length < 2) return;
            string id = fields[1];
            if (fields[0] == "status")
            {
                if (id == "unconfigured") AllowAds(true);
                if (id == "verifying") return;
                if (id == "ready" && !billingBusy && billingState != "unavailable" && billingState != "pending") return;
                billingState = id;
                billingBusy = false;
                shopDirty = true;
                return;
            }
            if (fields.Length != 3 || (id != RoadShop.AdFree && id != RoadShop.Woodland && id != RoadShop.Starlight)) return;
            if (fields[0] == "price")
            {
                if (string.IsNullOrWhiteSpace(fields[2]))
                {
                    if (prices.Remove(id)) shopDirty = true;
                    return;
                }
                if (prices.TryGetValue(id, out string value) && value == fields[2]) return;
                prices[id] = fields[2];
                shopDirty = true;
                return;
            }
            if (fields[2] != "0" && fields[2] != "1") return;
            bool active = fields[2] == "1";
            if (fields[0] == "pending")
            {
                if (active ? pending.Add(id) : pending.Remove(id)) shopDirty = true;
                return;
            }
            if (fields[0] != "owned") return;
            if (active && pending.Remove(id)) shopDirty = true;
            if (active ? packs.Add(id) : packs.Remove(id)) homeDirty = shopDirty = true;
            if (id == RoadShop.AdFree) AllowAds(!active);
        }

        private void AllowAds(bool allowed)
        {
            if (adsAllowed != allowed) homeDirty = true;
            adsAllowed = allowed;
            if (!allowed)
            {
                breakReady = videoReady = needsConsent = privacyRequired = reserveBanner = false;
                Cadence.ResetBreak();
                SendAdCommand("dispose");
#if UNITY_ANDROID && !UNITY_EDITOR
                platform?.Dispose();
                platform = null;
                AdCommand = null;
#endif
                if (activeAd != null) FinishAd();
                FitCanvas(false);
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            else StartAds();
#endif
        }

        private void ShowBundle(string id)
        {
            if (!AdultPlayer) return;
            var card = OpenModal(PackName(id), 821);
            refreshShop = () => ShowBundle(id);
            FitNumber(Label(card, PackName(id), 26, 21, 350, 55, 37, Cream, theme.Display), 22);
            FittingRoom(card, null, id);
            Center(card, T("All four pieces are yours to keep", "Все четыре предмета навсегда", "Alle vier Teile gehören dir für immer", "Las cuatro piezas son tuyas para siempre", "Dört parça da kalıcı olarak senin"),
                23, 325, 422, 52, 22, Mint);
            int index = 0;
            foreach (var piece in RoadShop.Items)
            {
                if (piece.Pack != id) continue;
                int x = 23 + index % 2 * 215, y = 384 + (index / 2) * 57;
                theme.Box(card, "Piece", x, y, 207, 48, Raised, 15);
                theme.Icon(card, "spark", x + 10, y + 13, 22, Lilac);
                Center(card, ItemName(piece), x + 35, y + 1, 163, 46, 18, Cream);
                index++;
            }
            Center(card, T("One-time purchase via Google Play", "Разовая покупка в Google Play", "Einmaliger Kauf über Google Play", "Pago único en Google Play", "Google Play ile tek seferlik satın alma"), 20, 503, 428, 44, 19, Muted);
            Checkout(card, id, 560);
        }

        private void ShowMembership()
        {
            if (!AdultPlayer && !InDemo) return;
            string title = InDemo ? T("Premium demo", "Премиум-демо", "Premium-Demo", "Demo prémium", "Premium deneme") : T("Ad-free pass", "Без рекламы", "Werbefrei-Abo", "Pase sin anuncios", "Reklamsız üyelik");
            var card = OpenModal(title, InDemo ? 640 : 821);
            refreshShop = ShowMembership;
            FitNumber(Label(card, title, 26, 21, 350, 55, 37, Cream, theme.Display), 22);
            theme.Box(card, "Pass", 22, 93, 424, 166, Hex(0x403770), 26);
            theme.Icon(card, "spark", 124, 139, 33, Lilac);
            theme.Icon(card, "spark", 317, 119, 25, Mint);
            theme.Icon(card, "crown", 190, 105, 88, Amber);
            Center(card, InDemo ? T("Demo mode", "Деморежим", "Demomodus", "Modo demo", "Demo modu") :
                AdFree ? T("Active", "Подписка активна", "Aktiv", "Activo", "Etkin") : T("Monthly subscription", "Ежемесячная подписка", "Monatsabo", "Suscripción mensual", "Aylık abonelik"),
                35, 193, 398, 49, 26, Cream);
            Benefit(280, T("No banners or ad breaks", "Без баннеров и рекламных пауз", "Keine Banner oder Werbepausen", "Sin banners ni pausas publicitarias", "Banner ve reklam arası yok"));
            Benefit(333, T("Claim rewards without videos", "Награды без просмотра видео", "Belohnungen ohne Videos", "Recibe premios sin ver vídeos", "Video izlemeden ödül al"));
            Benefit(386, T("Same daily reward limits", "Дневные лимиты не меняются", "Unveränderte Tageslimits", "Se mantienen los límites diarios", "Günlük ödül sınırları aynı"));
            if (InDemo)
            {
                Label(card, T("Both sets are available in the Shop. Items and rewards stay in this demo only.",
                    "Оба набора доступны в магазине. Предметы и награды действуют только в демо.",
                    "Beide Sets sind im Shop. Gegenstände und Belohnungen bleiben in der Demo.",
                    "Los dos conjuntos están en la tienda. Los objetos y premios de la demo solo se pueden usar en ella.", "İki seti de mağazada deneyebilirsin. Eşyalar ve ödüller yalnızca demoda geçerli."),
                    27, 439, 414, 92, 20, Muted, theme.Body, TextAnchor.MiddleCenter);
                theme.Button(card, T("Wardrobe", "Гардероб", "Garderobe", "Vestuario", "Gardırop"), 22, 548, 424, 61, Raised, Mint, ShowShop, "left");
                return;
            }
            Label(card, T("Playing is free. This pass renews monthly until cancelled in Google Play. Benefits last until the end of the paid period.",
                "Играть можно бесплатно. Автопродление каждый месяц до отмены в Google Play. Бонусы действуют до конца оплаченного периода.",
                "Spielen ist gratis. Monatliche Verlängerung bis zur Kündigung bei Google Play. Vorteile gelten bis zum Ende des bezahlten Zeitraums.",
                "Jugar es gratis. El pase se renueva cada mes hasta que lo canceles en Google Play. Conservas las ventajas hasta que acabe el periodo pagado.", "Oyun ücretsizdir. Abonelik, Google Play'den iptal edilene kadar her ay yenilenir. Avantajlar ödenen dönem sonuna kadar geçerlidir."),
                27, 441, 414, 103, 18, Muted, theme.Body, TextAnchor.MiddleCenter);
            Checkout(card, RoadShop.AdFree, 560);

            void Benefit(int y, string text)
            {
                theme.Icon(card, "check", 36, y + 8, 28, Mint);
                FitNumber(Label(card, text, 82, y, 360, 42, 21, Cream, theme.Bold), 16);
            }
        }

        private void Checkout(RectTransform card, string id, int y)
        {
            if (InDemo || !AdultPlayer) return;
            bool sub = id == RoadShop.AdFree;
            bool owned = packs.Contains(id);
            bool waitingForPayment = !owned && pending.Contains(id);
            bool available = prices.TryGetValue(id, out string price) && BillingCommand != null;
            string label = owned ? (sub ? T("Manage in Google Play", "Управлять в Google Play", "In Google Play verwalten", "Gestionar en Google Play", "Google Play'de yönet") : T("Equip set", "Надеть набор", "Set anlegen", "Equipar conjunto", "Seti giy")) :
                waitingForPayment ? T("Payment pending", "Ожидание оплаты", "Zahlung ausstehend", "Pago pendiente", "Ödeme bekleniyor") :
                !available ? T("Price unavailable", "Цена недоступна", "Preis nicht verfügbar", "Precio no disponible", "Fiyat alınamadı") :
                sub ? T("Subscribe  ·  ", "Подписка  ·  ", "Abonnieren  ·  ", "Suscribirme  ·  ", "Abone ol  ·  ") + price + T(" / month", " / мес.", " / Monat", " / mes", " / ay") :
                T("Buy set  ·  ", "Купить набор  ·  ", "Set kaufen  ·  ", "Comprar conjunto  ·  ", "Seti al  ·  ") + price;
            theme.Primary(card, label, 22, y, 424, 64, () =>
            {
                if (!owned) { Request(id); return; }
                if (sub) { SendBilling("manage"); return; }
                if (!packs.Contains(id)) return;
                foreach (var piece in RoadShop.Items)
                    if (piece.Pack == id && Wearing(piece.Slot) != piece.Id) progress.ToggleWear(piece.Id, packs);
                SaveLook();
            }, "crown").interactable = !billingBusy && !waitingForPayment && (owned || available);
            string hint = billingBusy ? T("Checking Google Play…", "Проверка в Google Play…", "Google Play wird geprüft…", "Consultando Google Play…", "Google Play kontrol ediliyor…") :
                waitingForPayment ? T("Awaiting payment confirmation", "Ожидается подтверждение оплаты", "Warte auf Zahlungsbestätigung", "Esperando la confirmación del pago", "Ödeme onayı bekleniyor") : billingState switch
            {
                "cancelled" when checkoutItem == id => T("Purchase cancelled", "Покупка отменена", "Kauf abgebrochen", "Compra cancelada", "Satın alma iptal edildi"),
                "failed" when checkoutItem == id => T("Could not verify. Try restoring.", "Ошибка проверки. Восстанови покупки.", "Prüfung fehlgeschlagen. Bitte wiederherstellen.", "No se pudo verificar. Restaura las compras.", "Doğrulanamadı. Geri yüklemeyi dene."),
                "restored" => T("Purchases checked", "Покупки проверены", "Käufe geprüft", "Compras verificadas", "Satın alımlar kontrol edildi"),
                "unavailable" => T("Google Play unavailable. Try again.", "Google Play недоступен. Повтори позже.", "Google Play nicht erreichbar. Versuch es erneut.", "Google Play no está disponible. Vuelve a intentarlo.", "Google Play'e erişilemedi. Tekrar dene."),
                _ => owned ? T("Active on your Play account", "Доступно в твоём аккаунте Play", "In deinem Play-Konto aktiv", "Activo en tu cuenta de Google Play", "Play hesabında etkin") :
                    available ? T("Payment through Google Play", "Оплата через Google Play", "Zahlung über Google Play", "Pago a través de Google Play", "Google Play üzerinden ödeme") :
                    T("No offer from Google Play right now.", "Сейчас в Google Play нет предложения.", "Derzeit kein Angebot bei Google Play.", "Google Play no tiene ofertas ahora.", "Şu anda Google Play'de teklif yok.")
            };
            Center(card, hint, 20, y + 77, 428, 42, 17, Muted);
            theme.Button(card, T("Restore purchases", "Восстановить покупки", "Käufe wiederherstellen", "Restaurar compras", "Satın alımları geri yükle"), 22, y + 128, 424, 51, Raised,
                Cream, () => Request("restore")).interactable = !billingBusy && BillingCommand != null && billingState != "unconfigured";
            theme.Button(card, T("Wardrobe", "Гардероб", "Garderobe", "Vestuario", "Gardırop"), 22, y + 187, 424, 51, Background, Mint, ShowShop, "left");

            void Request(string action)
            {
                if (!AdultPlayer || InDemo || billingBusy || BillingCommand == null || (action != "restore" &&
                    (!available || !prices.ContainsKey(id) || packs.Contains(id) || pending.Contains(id)))) return;
                checkoutItem = id;
                billingBusy = true;
                shopDirty = true;
                SendBilling(action);
            }
        }
    }
}
