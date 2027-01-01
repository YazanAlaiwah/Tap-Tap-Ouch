using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TapTapOuch.Tests
{
    /// <summary>The texts and buttons have to fit on every screen: from the tallest phone to a wide browser window.</summary>
    public sealed class ScreenFitTests
    {
        // The size that all texts and buttons are made for.
        const float Width = 1080, Height = 1920;

        // How far the ring with its spikes reaches, in units of the game.
        const float Reach = 3.9f;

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
            float scale = Mathf.Pow(width / Width, 1 - match) * Mathf.Pow(height / Height, match);
            Assert.AreEqual(Height, height / scale, 0.5f);
            Assert.GreaterOrEqual(width / scale, Width);
        }

        [TestCase(1440, 960, true)]
        [TestCase(960, 600, true)]
        [TestCase(1920, 1080, true)]
        [TestCase(800, 600, false)]
        [TestCase(1536, 2048, false)]
        public void OnlyAWideWindowMovesTheButtonsToTheSides(int width, int height, bool wide) => Assert.AreEqual(wide, ScreenFit.IsWide((float)width / height));

        [TestCase(0.45f)]
        [TestCase(0.5625f)]
        [TestCase(0.75f)]
        [TestCase(1.33f)]
        [TestCase(1.6f)]
        [TestCase(2.4f)]
        public void TheWholeRingIsOnTheScreen(float aspect)
        {
            float half = ScreenFit.HalfHeight(aspect, Reach), lift = ScreenFit.Lift(aspect) * half;
            Assert.LessOrEqual(Reach + lift, half);
            Assert.LessOrEqual(Reach, half * aspect);
        }

        [Test]
        public void InAWideWindowTheRingIsMuchBigger()
        {
            float size = Reach / ScreenFit.HalfHeight(1.6f, Reach), phone = Reach / ScreenFit.HalfHeight(0.75f, Reach);
            Assert.Greater(size / phone, 1.5f);
        }

        // At the narrowest wide window everything must still fit next to the ring.
        [Test]
        public void TheSidesHaveRoomForEverything()
        {
            const float aspect = 1.5f;
            float half = ScreenFit.HalfHeight(aspect, Reach), ringReach = Reach / half * Height / 2;
            var middle = new Vector2(0, ScreenFit.Lift(aspect) * Height / 2);
            var scene = EditorSceneManager.OpenPreviewScene("Assets/TapTapOuch/Scenes/Game.unity");
            try
            {
                var fit = new SerializedObject(scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ScreenFit>(true)).Single());
                SerializedProperty places = fit.FindProperty("places");
                Assert.GreaterOrEqual(places.arraySize, 10);
                for (int i = 0; i < places.arraySize; i++)
                {
                    var place = (WidePlace)places.GetArrayElementAtIndex(i).objectReferenceValue;
                    place.Use(true);
                    var rect = (RectTransform)place.transform;
                    if (rect.anchorMin != rect.anchorMax || rect.name == "Ring" || rect.name == "Extra Button") continue;
                    Vector2 halfSize = rect.sizeDelta * rect.localScale.x / 2;
                    Assert.Less(Mathf.Abs(rect.anchoredPosition.x) + halfSize.x, Height * aspect / 2, rect.name + " is on the screen");
                    Assert.Less(Mathf.Abs(rect.anchoredPosition.y) + halfSize.y, Height / 2, rect.name + " is on the screen");
                    Assert.Greater(Mathf.Abs(rect.anchoredPosition.x - middle.x) - halfSize.x, ringReach, rect.name + " is next to the ring");
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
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
