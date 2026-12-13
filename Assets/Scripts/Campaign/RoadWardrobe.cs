using System;
using System.Collections.Generic;

namespace RenkYolu.Campaign
{
    public enum WearSlot { Outfit, Accessory, Pet, Charm }

    public sealed class WearItem
    {
        public readonly WearSlot Slot;
        public readonly string Id, English, Russian, Pack;
        public readonly int Price, Stamps;

        internal WearItem(WearSlot slot, string id, string english, string russian,
            int coins = 0, int stamps = 0, string pack = null)
        {
            Slot = slot;
            Id = id;
            English = english;
            Russian = russian;
            Price = coins;
            Stamps = stamps;
            Pack = pack;
        }
    }

    public static class RoadShop
    {
        public const string AdFree = "huehop_no_ads";
        public const string Starlight = "huehop_starlight";
        public const string Woodland = "huehop_woodland";
        public const int DailyStamps = 3;
        public static readonly IReadOnlyList<WearItem> Items = Array.AsReadOnly(new[]
        {
            new WearItem(WearSlot.Outfit, "outfit_1", "Sailor suit", "Матроска", 75),
            new WearItem(WearSlot.Outfit, "outfit_2", "Coral hoodie", "Коралловое худи", 145, 2),
            new WearItem(WearSlot.Outfit, "outfit_3", "Star cape", "Звёздный плащ", pack: Starlight),
            new WearItem(WearSlot.Outfit, "outfit_4", "Leaf cloak", "Плащ из листьев", pack: Woodland),
            new WearItem(WearSlot.Accessory, "accessory_1", "Headphones", "Наушники", 95),
            new WearItem(WearSlot.Accessory, "accessory_2", "Daisy", "Ромашка", 115, 1),
            new WearItem(WearSlot.Accessory, "accessory_3", "Star crown", "Звёздная корона", pack: Starlight),
            new WearItem(WearSlot.Accessory, "accessory_4", "Antlers", "Оленьи рожки", pack: Woodland),
            new WearItem(WearSlot.Pet, "pet_1", "Bunny", "Зайка", 50),
            new WearItem(WearSlot.Pet, "pet_2", "Bumble", "Шмель", 225, 3),
            new WearItem(WearSlot.Pet, "pet_3", "Star dragon", "Дракончик", pack: Starlight),
            new WearItem(WearSlot.Pet, "pet_4", "Fox", "Лисёнок", pack: Woodland),
            new WearItem(WearSlot.Charm, "charm_1", "Ruby bow", "Алый бант", 65),
            new WearItem(WearSlot.Charm, "charm_2", "Cozy scarf", "Тёплый шарф", 120, 2),
            new WearItem(WearSlot.Charm, "charm_3", "Halo", "Нимб", pack: Starlight),
            new WearItem(WearSlot.Charm, "charm_4", "Sprout", "Росток", pack: Woodland)
        });

        public static WearItem Get(string id)
        {
            foreach (var item in Items)
                if (item.Id == id) return item;
            return null;
        }
    }

    // Play ownership is reconciled separately. A local save never grants a paid pack.
    public sealed partial class RoadProgress
    {
        public long spentCoins;
        public List<string> closet;
        public List<string> worn;
        public List<string> stamps;

        // Deriving earnings from permanent achievements gives older saves full credit.
        public long Coins => Math.Max(0L, 50L + 15L * levels.Count + 5L * TotalStars +
            15L * trailsCleared + 2L * TotalShards - Math.Max(0L, spentCoins));

        public bool Owns(WearItem item, ISet<string> packs) => item != null &&
            (item.Pack != null ? packs?.Contains(item.Pack) == true : closet?.Contains(item.Id) == true);

        public bool BuyWithCoins(string id)
        {
            var item = RoadShop.Get(id);
            if (item == null || item.Price <= 0 || Owns(item, null) || Coins < item.Price) return false;
            spentCoins = Math.Max(0L, spentCoins) + item.Price;
            Unlock(item);
            return true;
        }

        public int StampCount(string id) => stamps?.FindAll(s => s == id).Count ?? 0;

        public bool CanStamp(WearItem item) => item != null && item.Stamps > 0 && !Owns(item, null) &&
            journal != null && journal.shopVideos < RoadShop.DailyStamps;

        public bool Stamp(string id)
        {
            var item = RoadShop.Get(id);
            if (!CanStamp(item)) return false;
            journal.shopVideos++;
            (stamps ??= new List<string>()).Add(id);
            if (StampCount(id) >= item.Stamps) Unlock(item);
            return true;
        }

        private void Unlock(WearItem item)
        {
            (closet ??= new List<string>()).Add(item.Id);
            stamps?.RemoveAll(s => s == item.Id);
        }

        public string Equipped(WearSlot slot, ISet<string> packs)
        {
            if (worn == null) return null;
            foreach (string id in worn)
            {
                var item = RoadShop.Get(id);
                if (item?.Slot == slot && Owns(item, packs)) return id;
            }
            return null;
        }

        public bool ToggleWear(string id, ISet<string> packs)
        {
            var item = RoadShop.Get(id);
            if (!Owns(item, packs)) return false;
            worn ??= new List<string>();
            bool takeOff = worn.Contains(id);
            worn.RemoveAll(other => RoadShop.Get(other)?.Slot == item.Slot);
            if (!takeOff) worn.Add(id);
            return true;
        }
    }
}
