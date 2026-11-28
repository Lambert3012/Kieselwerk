using System.Collections;
using KW.Core.Economy;
using KW.Presentation.UI;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace KW.Presentation.Tests
{
    public class PrestigeTests
    {
        [UnityTest]
        public IEnumerator SellingTheWorks_StartsANewMountain_WithTheStars()
        {
            yield return SliceScene.Load();
            var g = GameRoot.Instance;
            var c = g.Session.Config;
            g.Session.State.stats.earned = c.prestigeBase * 16;   // 4 stars
            g.Session.State.money = 999;
            g.Session.Field.Take(g.Session.Field.CellAt(0, 0), 5);
            g.SellWorks();
            yield return null;
            yield return null;
            g = GameRoot.Instance;
            var s = g.Session.State;
            Assert.That(s.meta.stars, Is.EqualTo(4));
            Assert.That(s.meta.prestiges, Is.EqualTo(1));
            Assert.That(s.money, Is.EqualTo(0));
            Assert.That(g.Session.Field.Total, Is.EqualTo(25_000_000L), "a fresh mountain");
            Assert.That(g.Session.Economy.PrestigeMult, Is.EqualTo(1 + 4 * c.prestigeBonusPerStar).Within(1e-9));
            Assert.That(Prestige.Pending(c, s), Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator TheOfficeTab_ShowsTheAchievements()
        {
            yield return SliceScene.Load();
            var g = GameRoot.Instance;
            g.Session.State.stats.dugByHand = 1;
            g.Session.CheckAchievements();
            g.Shop.Open();
            g.Shop.Show(ShopPanel.Tab.Office);
            g.Shop.Tick(0.016f);
            yield return null;
            Assert.That(g.Shop.Office.Root.resolvedStyle.display, Is.EqualTo(UnityEngine.UIElements.DisplayStyle.Flex));
            Assert.That(Achievements.Has(g.Session.State, "first_pebble"), Is.True);
            g.Shop.Close();
        }
    }
}
