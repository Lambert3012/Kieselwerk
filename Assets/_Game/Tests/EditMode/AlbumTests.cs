using KW.Core.Economy;
using NUnit.Framework;

namespace KW.Core.Tests
{
    /// <summary>Pebble book (plan 18 top 4): sorts collected by hand, first finds, completion bonus on hand value.</summary>
    public class AlbumTests
    {
        static GameSession NewSession()
        {
            var s = new GameSession(TestData.Config(), TestData.SmallWorld());
            s.State.SetLevel("bin", 3);
            return s;
        }

        [Test]
        public void TheFirstStoneOfASort_IsNew_FurtherOnesOnlyCount()
        {
            var s = NewSession();
            Assert.That(Album.Collect(s.State, "granit"), Is.True);
            Assert.That(Album.Collect(s.State, "granit", 3), Is.False);
            Assert.That(Album.Count(s.State, "granit"), Is.EqualTo(4));
            Assert.That(Album.Found(s.State), Is.EqualTo(1));
            Assert.That(Album.Collect(s.State, "nonsense"), Is.False, "unknown ids are ignored");
            Assert.That(Album.Found(s.State), Is.EqualTo(1));
        }

        [Test]
        public void SevenEverydaySorts_Give10Percent_AllTen_20Percent()
        {
            var s = NewSession();
            s.State.bag = 10;
            double v0 = s.Economy.BagValue;
            for (int i = 0; i < Album.Common - 1; i++) Album.Collect(s.State, Album.Ids[i]);
            Assert.That(s.Economy.BagValue, Is.EqualTo(v0).Within(1e-9), "six are not enough");
            Album.Collect(s.State, Album.Ids[Album.Common - 1]);
            Assert.That(Album.CommonComplete(s.State), Is.True);
            Assert.That(s.Economy.BagValue, Is.EqualTo(v0 * 1.1).Within(1e-9));
            foreach (var id in Album.Ids) Album.Collect(s.State, id);
            Assert.That(Album.AllComplete(s.State), Is.True);
            Assert.That(s.Economy.BagValue, Is.EqualTo(v0 * 1.2).Within(1e-9));
        }

        [Test]
        public void TheBook_SurvivesSellingTheWorks()
        {
            var s = NewSession();
            Album.Collect(s.State, "achat");
            var meta = s.State.meta;
            Assert.That(meta.album.Count, Is.EqualTo(1));
            Assert.That(Album.IsRare("achat"), Is.True);
            Assert.That(Album.IsRare("granit"), Is.False);
            Assert.That(Album.Name("ammonit", false), Is.EqualTo("Ammonit"));
        }
    }
}
