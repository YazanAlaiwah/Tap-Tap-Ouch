using NUnit.Framework;

namespace MyFault.Tests
{
    /// <summary>The texts and buttons have to fit on every screen: from the tallest phone to a wide browser window.</summary>
    public sealed class ScreenFitTests
    {
        // The size that all texts and buttons are made for.
        const float Width = 1080, Height = 1920;

        [TestCase(1080, 2640)]
        [TestCase(720, 1280)]
        [TestCase(1200, 1920)]
        [TestCase(1536, 2048)]
        public void PhonesAndTabletsStayAsTheyWere(int width, int height) => Assert.AreEqual(0.5f, ScreenFit.Match((float)width / height));

        [TestCase(800, 800)]
        [TestCase(960, 600)]
        [TestCase(1920, 1080)]
        [TestCase(3440, 1440)]
        public void AWideWindowShowsTheWholeHeight(int width, int height)
        {
            float match = ScreenFit.Match((float)width / height);
            Assert.AreEqual(1, match);
            float scale = UnityEngine.Mathf.Pow(width / Width, 1 - match) * UnityEngine.Mathf.Pow(height / Height, match);
            Assert.AreEqual(Height, height / scale, 0.5f);
            Assert.GreaterOrEqual(width / scale, Width);
        }

        [Test]
        public void BetweenThemNothingJumps()
        {
            float last = ScreenFit.Match(0.7f);
            for (float aspect = 0.7f; aspect < 1.1f; aspect += 0.01f)
            {
                float match = ScreenFit.Match(aspect);
                Assert.GreaterOrEqual(match, last);
                Assert.Less(match - last, 0.03f);
                last = match;
            }
        }
    }
}
