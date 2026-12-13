using System.Collections.Generic;
using NUnit.Framework;
using RenkYolu.Campaign;
using UnityEngine;

namespace RenkYolu.Tests
{
    public sealed class RoadWardrobeTests
    {
        [Test]
        public void OldSavesHaveCreditAndCannotFarmRepeatedWins()
        {
            var p = JsonUtility.FromJson<RoadProgress>("{\"seed\":73,\"levels\":[],\"unlocked\":1}");
            p.RecordWin(1, 20, 1, 1);
            Assert.AreEqual(72, p.Coins);
            p.RecordWin(1, 20, 1, 1);
            Assert.AreEqual(72, p.Coins);
            p.RecordWin(1, 300, 2, 1);
            Assert.AreEqual(77, p.Coins);
            Assert.IsTrue(p.BuyWithCoins("outfit_1"));
            Assert.IsFalse(p.BuyWithCoins("outfit_1"));
            Assert.IsFalse(p.BuyWithCoins("pet_1"));
            Assert.IsFalse(p.BuyWithCoins("pet_3"));
            Assert.AreEqual(2, p.Coins);
            Assert.AreEqual(300, p.TotalScore);
            Assert.AreEqual(2, p.TotalStars);
            Assert.AreEqual(1, p.TotalShards);
        }

        [Test]
        public void StampsSurviveReloadAndRespectDailyLimit()
        {
            var p = new RoadProgress(3);
            p.OpenDay(34);
            Assert.IsFalse(p.Stamp("pet_3"));
            Assert.IsTrue(p.Stamp("outfit_2"));
            Assert.IsTrue(p.Stamp("pet_2"));
            p = JsonUtility.FromJson<RoadProgress>(JsonUtility.ToJson(p));
            Assert.IsTrue(p.Stamp("outfit_2"));
            Assert.IsTrue(p.Owns(RoadShop.Get("outfit_2"), null));
            Assert.IsFalse(p.Stamp("pet_2"));
            p.OpenDay(35);
            Assert.IsFalse(p.Stamp("outfit_2"));
            Assert.AreEqual(1, p.StampCount("pet_2"));
            Assert.IsTrue(p.Stamp("pet_2"));
            Assert.IsTrue(p.Stamp("pet_2"));
            Assert.IsFalse(p.Stamp("pet_2"));
            Assert.IsTrue(p.Owns(RoadShop.Get("pet_2"), null));
            Assert.AreEqual(50, p.Coins);
        }

        [Test]
        public void RevokingAPackAlsoUnequipsItAndNeverSpendsTheBalance()
        {
            var packs = new HashSet<string>();
            var p = new RoadProgress(1);
            Assert.IsFalse(p.ToggleWear("pet_4", packs));
            Assert.IsTrue(p.BuyWithCoins("pet_1"));
            Assert.IsTrue(p.ToggleWear("pet_1", packs));
            packs.Add(RoadShop.Woodland);
            Assert.IsTrue(p.ToggleWear("pet_4", packs));
            Assert.IsTrue(p.ToggleWear("charm_4", packs));
            p = JsonUtility.FromJson<RoadProgress>(JsonUtility.ToJson(p));
            Assert.AreEqual("pet_4", p.Equipped(WearSlot.Pet, packs));
            Assert.AreEqual("charm_4", p.Equipped(WearSlot.Charm, packs));
            packs.Clear();
            Assert.IsNull(p.Equipped(WearSlot.Pet, packs));
            Assert.IsNull(p.Equipped(WearSlot.Charm, packs));
            Assert.IsTrue(p.ToggleWear("pet_1", packs));
            Assert.AreEqual("pet_1", p.Equipped(WearSlot.Pet, packs));
            Assert.IsTrue(p.ToggleWear("pet_1", packs));
            Assert.IsNull(p.Equipped(WearSlot.Pet, packs));
            Assert.AreEqual(0, p.Coins);
        }
    }
}
