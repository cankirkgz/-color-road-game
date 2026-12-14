using System;
using RenkYolu.Campaign;
using UnityEngine;
using UnityEngine.UI;
using static RenkYolu.Mobile.RoadTheme;

namespace RenkYolu.Mobile
{
    public sealed partial class RoadApp
    {
        private Vector2 petSeat;
        private Action refreshShop;
        private bool shopDirty, homeDirty;
        private RoadPet previewPet;
        private Vector2 previewSeat;
        private string selected = "pet_1";
        private string stampTarget;

        private string Wearing(WearSlot slot) => progress.Equipped(slot, WardrobePacks);

        private RoadPet Companion(RectTransform parent, float size)
        {
            string pet = Wearing(WearSlot.Pet);
            return pet == null ? null : new RoadPet(theme, parent, size, pet, Wearing(WearSlot.Charm));
        }

        private void UpdateShop()
        {
            if (homeDirty && phase == Phase.Home && modal == null) ShowHome();
            if (shopDirty && refreshShop != null && activeAd == null) refreshShop();
            previewPet?.Show(previewSeat, Time.unscaledTime);
        }

        private void Balance(RectTransform parent, float x, float y, float width)
        {
            Coin(parent, x, y, 30);
            FitNumber(Label(parent, Format(progress.Coins), x + 36, y - 1, width - 36, 32, 21,
                Cream, theme.Bold), 12);
        }

        private void Coin(RectTransform parent, float x, float y, float size)
        {
            theme.Box(parent, "Coin", x, y + 2, size, size, Hex(0xBC6A26), 20);
            theme.Box(parent, "Gold", x, y, size, size, Amber, 20);
            theme.Icon(parent, "spark", x + .15f * size, y + .15f * size, size * .7f, Hex(0xC8751D));
        }

        private void Center(RectTransform parent, string text, float x, float y, float w, float h, int size, Color color) =>
            FitNumber(Label(parent, text, x, y, w, h, size, color, theme.Bold, TextAnchor.MiddleCenter), 13);

        private void FittingRoom(RectTransform card, WearItem sample, string pack = null)
        {
            string TryOn(WearSlot slot)
            {
                if (pack != null)
                    foreach (var piece in RoadShop.Items)
                        if (piece.Pack == pack && piece.Slot == slot) return piece.Id;
                return sample?.Slot == slot ? sample.Id : Wearing(slot);
            }
            var sky = theme.Box(card, "Island", 22, 91, 424, 225, Background, 22);
            sky.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var scene = Place(sky.rectTransform, "View", -58, -152, 540, 540);
            theme.Scenery(scene, 0, 475, false);
            string pet = TryOn(WearSlot.Pet);
            if (sample?.Slot == WearSlot.Charm && pet == null) pet = "pet_1";
            int style = progress.cube;
            new RoadCube(theme, sky.rectTransform, 103, style, TryOn(WearSlot.Outfit), TryOn(WearSlot.Accessory))
                .Draw(new Vector2(pet == null ? 210 : 168, 148), 0, 0, -4, CubeColors[style]);
            if (pet != null)
            {
                previewPet = new RoadPet(theme, sky.rectTransform, 72, pet, TryOn(WearSlot.Charm));
                previewSeat = new Vector2(285, 113);
                previewPet.Show(previewSeat, Time.unscaledTime);
            }
        }

        private string ItemName(WearItem item) => T(item.English, item.Russian);
        private string PackName(string id) => id == RoadShop.Starlight ? T("Starlight", "Звёздный свет") : T("Woodland", "Лесные друзья");

        private void ShowShop()
        {
            RefreshDay();
            WearItem item = RoadShop.Get(selected);
            string title = T("Wardrobe", "Гардероб");
            var card = OpenModal(title, 862);
            refreshShop = ShowShop;
            FitNumber(Label(card, title, 26, 22, 218, 52, 37, Cream, theme.Display), 22);
            Balance(card, 255, 33, 123);
            FittingRoom(card, item);
            bool owned = progress.Owns(item, WardrobePacks);
            bool equipped = Wearing(item.Slot) == item.Id;
            string tag = equipped ? T("Equipped", "Надето") : owned && InDemo && item.Pack != null ? T("Demo", "Демо") : owned ? T("Owned", "Куплено") :
                item.Pack != null ? PackName(item.Pack) : T("Preview", "Примерка");
            FitNumber(Label(card, ItemName(item), 26, 320, 258, 52, 27, Cream, theme.Display), 16);
            FitNumber(Label(card, tag, 286, 320, 154, 52, 18, owned ? Mint : Lilac, theme.Bold, TextAnchor.MiddleRight), 14);

            Tab(WearSlot.Outfit, T("Outfits", "Костюмы"));
            Tab(WearSlot.Accessory, T("Hats", "Шапки"));
            Tab(WearSlot.Pet, T("Pets", "Питомцы"));
            Tab(WearSlot.Charm, T("Pet gear", "Декор"));
            int i = 0;
            foreach (WearItem option in RoadShop.Items)
                if (option.Slot == item.Slot) Thumbnail(card, option, 22 + 108 * i++);

            if (owned)
            {
                bool needsPet = item.Slot == WearSlot.Charm && Wearing(WearSlot.Pet) == null;
                Center(card, needsPet ? T("Equip a pet to see this accessory.", "Выбери питомца для украшения.") :
                    T("Your look travels with you on every board.", "Твой образ сохранится на всех уровнях."), 20, 583, 428, 35, 18, Muted);
                theme.Button(card, equipped ? T("Take off", "Снять") : T("Equip", "Надеть"),
                    22, 627, 424, 62, equipped ? Raised : Mint, equipped ? Cream : Ink, () =>
                {
                    if (progress.ToggleWear(item.Id, WardrobePacks)) SaveLook();
                }, equipped ? "undo" : "check");
            }
            else if (item.Pack != null && !AdultPlayer)
            {
                Center(card, T("Try this look in a separate game.", "Примерь этот образ в отдельной игре."),
                    20, 583, 428, 35, 18, Muted);
                theme.Primary(card, T("Premium demo", "Премиум-демо"), 22, 627, 424, 62, ShowDemo);
            }
            else if (item.Pack != null)
            {
                Center(card, T("One purchase unlocks all four pieces.", "Одна покупка откроет все четыре предмета."),
                    20, 583, 428, 35, 18, Muted);
                theme.Primary(card, T("View set", "Смотреть набор"), 22, 627, 424, 62, () => ShowBundle(item.Pack));
            }
            else CoinOffer(card, item);

            if (!AdultPlayer && !InDemo)
            {
                theme.Button(card, T("Quests", "Задания"), 22, 719, 424, 71, Hex(0x403770), Cream, ShowQuests, "star");
                Center(card, T("Earn coins from levels, stars and crystals.", "Монеты за уровни, звёзды и кристаллы."),
                    20, 797, 428, 43, 18, Muted);
                return;
            }
            var row = theme.Button(card, "", 22, 719, 424, 71, Hex(0x403770), Cream, ShowMembership);
            row.name = "Ad-free";
            var strip = (RectTransform)row.transform;
            theme.Icon(strip, "crown", 16, 17, 36, Amber);
            FitNumber(Label(strip, InDemo ? T("Premium demo", "Премиум-демо") : AdFree ? T("Ad-free is active", "Реклама отключена") : T("Play without ads", "Игра без рекламы"),
                70, 8, 306, 55, 24, Cream, theme.Display), 17);
            theme.Icon(strip, "right", 373, 22, 26, Lilac);
            Center(card, T("Earn coins from levels, stars and crystals.", "Монеты за уровни, звёзды и кристаллы."),
                20, 797, 428, 43, 18, Muted);

            void Tab(WearSlot slot, string name)
            {
                bool current = slot == item.Slot;
                var tab = theme.Button(card, name, 22 + 108 * (int)slot, 379, 100, 48,
                    current ? Mint : Raised, current ? Ink : Cream, () =>
                    {
                        string id = Wearing(slot);
                        if (id == null)
                            foreach (var piece in RoadShop.Items)
                                if (piece.Slot == slot) { id = piece.Id; break; }
                        SelectItem(id);
                    });
                tab.GetComponentInChildren<Text>().resizeTextMaxSize = 17;
            }
        }

        private void SelectItem(string id)
        {
            selected = id;
            ShowShop();
        }

        private void Thumbnail(RectTransform card, WearItem option, float x)
        {
            var button = theme.Button(card, "", x, 440, 100, 135, selected == option.Id ? Mint : Rim,
                Ink, () => SelectItem(option.Id));
            button.name = option.Id;
            var tile = (RectTransform)button.transform;
            theme.Box(tile, "Tile", 3, 3, 94, 129, selected == option.Id ? Hex(0x244466) : Background, 19);
            bool hat = option.Slot == WearSlot.Accessory;
            if (hat || option.Slot == WearSlot.Outfit)
                new RoadCube(theme, tile, 54, progress.cube, hat ? null : option.Id, hat ? option.Id : null)
                    .Draw(new Vector2(50, 61), 0, 0, 0, CubeColors[progress.cube]);
            else
                new RoadPet(theme, tile, 55, option.Slot == WearSlot.Pet ? option.Id : Wearing(WearSlot.Pet) ?? "pet_1",
                    option.Slot == WearSlot.Charm ? option.Id : null).Show(new Vector2(50, 54), 0);
            if (progress.Owns(option, WardrobePacks))
                theme.Icon(tile, "check", 36, 96, 28, Wearing(option.Slot) == option.Id ? Mint : Muted);
            else if (option.Pack != null)
                theme.Icon(tile, "crown", 36, 94, 29, Lilac);
            else
            {
                Coin(tile, 15, 98, 20);
                Center(tile, Format(option.Price), 36, 92, 51, 32, 21, Amber);
                    if (option.Stamps > 0 && (AdultPlayer || AdFree)) theme.Icon(tile, "play", 74, 9, 17, Mint);
            }
        }

        private void SaveLook()
        {
            SaveProgress();
            ShowHome();
            ShowShop();
        }

        private void CoinOffer(RectTransform card, WearItem item)
        {
            bool alternate = item.Stamps > 0 && (AdultPlayer || AdFree);
            bool enough = progress.Coins >= item.Price;
            string info = enough ? T("Buy once and keep it.", "Предмет останется у тебя.") :
                T("Coins needed: ", "Не хватает монет: ") + Format(item.Price - progress.Coins);
            if (alternate)
            {
                int remaining = RoadShop.DailyStamps - progress.journal.shopVideos;
                info = remaining < 1 ? T("Daily limit reached. Come back tomorrow!", "Лимит на сегодня исчерпан. До завтра!") :
                    !videoReady && !AdFree ? T("No ad available right now.", "Реклама пока недоступна.") :
                    T("Unlock with coins or stamps. Left today: ", "Купи за монеты или собери марки. Осталось: ") + remaining;
            }
            Center(card, info, 20, 583, 428, 35, 18, Muted);
            string buy = T("Buy", "Купить") + "  ·  " + Format(item.Price);
            theme.Button(card, buy, 22, 627, alternate ? 195 : 424, 62, Amber, Ink, () =>
            {
                if (!progress.BuyWithCoins(item.Id)) return;
                progress.ToggleWear(item.Id, WardrobePacks);
                SaveLook();
            }, "spark").interactable = enough;
            if (!alternate) return;
            string earn = (AdFree ? T("Stamp", "Марка") : T("Watch ad", "Реклама")) +
                "  " + progress.StampCount(item.Id) + "/" + item.Stamps;
            var reward = theme.Button(card, earn, 227, 627, 219, 62, Mint, Ink, () =>
            {
                if (activeAd != null || !progress.CanStamp(item)) return;
                if (AdFree) { Complete(progress.Stamp(item.Id)); return; }
                if (!videoReady) return;
                videoReady = false;
                stampTarget = item.Id;
                Cadence.ResetBreak();
                OpenAd("video", Complete);
            }, AdFree ? "plus" : "play");
            reward.GetComponentInChildren<Text>().resizeTextMaxSize = 19;
            reward.interactable = progress.CanStamp(item) && (videoReady || AdFree);

            void Complete(bool earned)
            {
                stampTarget = null;
                if (earned && progress.Owns(item, WardrobePacks)) progress.ToggleWear(item.Id, WardrobePacks);
                if (earned) SaveLook();
                else ShowShop();
            }
        }
    }
}
