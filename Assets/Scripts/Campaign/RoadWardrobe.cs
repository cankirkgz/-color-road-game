using System;
using System.Collections.Generic;

namespace RenkYolu.Campaign
{
    public enum WearSlot { Outfit, Accessory, Pet, Charm }

    public sealed class WearItem
    {
        public readonly WearSlot Slot;
        public readonly string Id, English, Russian, German, Spanish, Turkish, Pack;
        public readonly int Price, Stamps;

        internal WearItem(WearSlot slot, string id, string english, string russian, string german, string spanish, string turkish,
            int coins = 0, int stamps = 0, string pack = null)
        {
            Slot = slot;
            Id = id;
            English = english;
            Russian = russian;
            German = german;
            Spanish = spanish;
            Turkish = turkish;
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
            new WearItem(WearSlot.Outfit, "outfit_1", "Sailor suit", "Матроска", "Matrosenanzug", "Traje marinero", "Denizci takımı", 75),
            new WearItem(WearSlot.Outfit, "outfit_2", "Coral hoodie", "Коралловое худи", "Korallenhoodie", "Sudadera coral", "Mercan kapüşonlu", 145, 2),
            new WearItem(WearSlot.Outfit, "outfit_3", "Star cape", "Звёздный плащ", "Sternenumhang", "Capa estelar", "Yıldız pelerini", pack: Starlight),
            new WearItem(WearSlot.Outfit, "outfit_4", "Leaf cloak", "Плащ из листьев", "Blättermantel", "Capa de hojas", "Yaprak pelerini", pack: Woodland),
            new WearItem(WearSlot.Accessory, "accessory_1", "Headphones", "Наушники", "Kopfhörer", "Auriculares", "Kulaklık", 95),
            new WearItem(WearSlot.Accessory, "accessory_2", "Daisy", "Ромашка", "Margerite", "Margarita", "Papatya", 115, 1),
            new WearItem(WearSlot.Accessory, "accessory_3", "Star crown", "Звёздная корона", "Sternenkrone", "Corona estelar", "Yıldız tacı", pack: Starlight),
            new WearItem(WearSlot.Accessory, "accessory_4", "Antlers", "Оленьи рожки", "Geweih", "Astas de ciervo", "Geyik boynuzu", pack: Woodland),
            new WearItem(WearSlot.Pet, "pet_1", "Bunny", "Зайка", "Häschen", "Conejito", "Tavşan", 50),
            new WearItem(WearSlot.Pet, "pet_2", "Bumble", "Шмель", "Hummel", "Abejorro", "Bombus", 225, 3),
            new WearItem(WearSlot.Pet, "pet_3", "Star dragon", "Дракончик", "Sternendrache", "Dragón estelar", "Yıldız ejderi", pack: Starlight),
            new WearItem(WearSlot.Pet, "pet_4", "Fox", "Лисёнок", "Fuchs", "Zorrito", "Tilki", pack: Woodland),
            new WearItem(WearSlot.Charm, "charm_1", "Ruby bow", "Алый бант", "Rubinschleife", "Lazo rubí", "Yakut fiyonk", 65),
            new WearItem(WearSlot.Charm, "charm_2", "Cozy scarf", "Тёплый шарф", "Kuschelschal", "Bufanda de lana", "Yün atkı", 120, 2),
            new WearItem(WearSlot.Charm, "charm_3", "Halo", "Нимб", "Heiligenschein", "Aureola", "Hale", pack: Starlight),
            new WearItem(WearSlot.Charm, "charm_4", "Sprout", "Росток", "Spross", "Brote", "Filiz", pack: Woodland)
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
