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
        private bool AdFree => packs.Contains(RoadShop.AdFree);
        private bool adsAllowed;
        private bool billingBusy;
        private string billingState, checkoutItem;
        internal Action<string> BillingCommand;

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
            var card = OpenModal(PackName(id), 821);
            refreshShop = () => ShowBundle(id);
            FitNumber(Label(card, PackName(id), 26, 21, 350, 55, 37, Cream, theme.Display), 22);
            FittingRoom(card, null, id);
            Center(card, T("All four pieces are yours to keep", "Все четыре предмета навсегда"),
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
            Center(card, T("One-time purchase via Google Play", "Разовая покупка в Google Play"), 20, 503, 428, 44, 19, Muted);
            Checkout(card, id, 560);
        }

        private void ShowMembership()
        {
            string title = T("Ad-free pass", "Без рекламы");
            var card = OpenModal(title, 821);
            refreshShop = ShowMembership;
            FitNumber(Label(card, title, 26, 21, 350, 55, 37, Cream, theme.Display), 22);
            theme.Box(card, "Pass", 22, 93, 424, 166, Hex(0x403770), 26);
            theme.Icon(card, "spark", 124, 139, 33, Lilac);
            theme.Icon(card, "spark", 317, 119, 25, Mint);
            theme.Icon(card, "crown", 190, 105, 88, Amber);
            Center(card, AdFree ? T("Active", "Подписка активна") : T("Monthly subscription", "Ежемесячная подписка"),
                35, 193, 398, 49, 26, Cream);
            Benefit(280, T("No banners or ad breaks", "Без баннеров и рекламных пауз"));
            Benefit(333, T("Claim rewards without videos", "Награды без просмотра видео"));
            Benefit(386, T("Same daily reward limits", "Дневные лимиты не меняются"));
            Label(card, T("Playing is free. This pass renews monthly until cancelled in Google Play. Benefits last until the end of the paid period.",
                "Играть можно бесплатно. Автопродление каждый месяц до отмены в Google Play. Бонусы действуют до конца оплаченного периода."),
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
            bool sub = id == RoadShop.AdFree;
            bool owned = packs.Contains(id);
            bool waitingForPayment = !owned && pending.Contains(id);
            bool available = prices.TryGetValue(id, out string price) && BillingCommand != null;
            string label = owned ? (sub ? T("Manage in Google Play", "Управлять в Google Play") : T("Equip set", "Надеть набор")) :
                waitingForPayment ? T("Payment pending", "Ожидание оплаты") :
                !available ? T("Price unavailable", "Цена недоступна") :
                sub ? T("Subscribe  ·  ", "Подписка  ·  ") + price + T(" / month", " / мес.") :
                T("Buy set  ·  ", "Купить набор  ·  ") + price;
            theme.Primary(card, label, 22, y, 424, 64, () =>
            {
                if (!owned) { Request(id); return; }
                if (sub) { SendBilling("manage"); return; }
                if (!packs.Contains(id)) return;
                foreach (var piece in RoadShop.Items)
                    if (piece.Pack == id && Wearing(piece.Slot) != piece.Id) progress.ToggleWear(piece.Id, packs);
                SaveLook();
            }, "crown").interactable = !billingBusy && !waitingForPayment && (owned || available);
            string hint = billingBusy ? T("Checking Google Play…", "Проверка в Google Play…") :
                waitingForPayment ? T("Awaiting payment confirmation", "Ожидается подтверждение оплаты") : billingState switch
            {
                "cancelled" when checkoutItem == id => T("Purchase cancelled", "Покупка отменена"),
                "failed" when checkoutItem == id => T("Could not verify. Try restoring.", "Ошибка проверки. Восстанови покупки."),
                "restored" => T("Purchases checked", "Покупки проверены"),
                "unavailable" => T("Google Play unavailable. Try again.", "Google Play недоступен. Повтори позже."),
                _ => owned ? T("Active on your Play account", "Доступно в твоём аккаунте Play") :
                    available ? T("Payment through Google Play", "Оплата через Google Play") :
                    T("No offer from Google Play right now.", "Сейчас в Google Play нет предложения.")
            };
            Center(card, hint, 20, y + 77, 428, 42, 17, Muted);
            theme.Button(card, T("Restore purchases", "Восстановить покупки"), 22, y + 128, 424, 51, Raised,
                Cream, () => Request("restore")).interactable = !billingBusy && BillingCommand != null && billingState != "unconfigured";
            theme.Button(card, T("Wardrobe", "Гардероб"), 22, y + 187, 424, 51, Background, Mint, ShowShop, "left");

            void Request(string action)
            {
                if (billingBusy || BillingCommand == null || (action != "restore" &&
                    (!available || !prices.ContainsKey(id) || packs.Contains(id) || pending.Contains(id)))) return;
                checkoutItem = id;
                billingBusy = true;
                shopDirty = true;
                SendBilling(action);
            }
        }
    }
}
