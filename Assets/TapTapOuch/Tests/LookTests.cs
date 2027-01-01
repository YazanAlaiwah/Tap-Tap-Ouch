using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TapTapOuch.Tests
{
    public class LookTests
    {
        static LookList Looks => AssetDatabase.LoadAssetAtPath<LookList>("Assets/TapTapOuch/Art/Looks.asset");

        [Test]
        public void EveryWorldHasALookOfItsOwn()
        {
            LookList.Look[] all = Enumerable.Range(0, Looks.Count + 1).Select(Looks.Of).ToArray();
            CollectionAssert.AllItemsAreUnique(all.Select(look => look.name));
            Assert.AreSame(Looks.Of(1), Looks.Of(Looks.Count + 1), "after the last look it starts again");
        }

        [Test]
        public void NothingIsMissingInALook()
        {
            for (int world = 0; world <= Looks.Count; world++)
            {
                LookList.Look look = Looks.Of(world);
                Assert.IsTrue(look.ring && look.spike && look.dot, look.name);
                Assert.Greater(look.ringWidth, 0, look.name);
                Assert.IsTrue(look.layers.All(layer => layer.sprite && layer.size > 0), look.name);
                foreach (Color color in new[] { look.back, look.ink, look.dotColor, look.gold, look.road, look.number }) Assert.AreEqual(1, color.a, look.name);
            }
        }

        // First the worlds by day, then the same ones at night.
        [Test]
        public void NightComesAfterTheDay()
        {
            int half = Looks.Count / 2;
            for (int world = 1; world <= Looks.Count; world++) Assert.AreEqual(world > half, Looks.Of(world).night, Looks.Of(world).name);
            for (int world = 1; world <= half; world++) Assert.AreEqual(Looks.Of(world).name + " Night", Looks.Of(world + half).name);
        }

        [Test]
        public void TextsCanBeRead()
        {
            for (int world = 0; world <= Looks.Count; world++)
            {
                LookList.Look look = Looks.Of(world);
                Assert.Greater(Contrast(look.ink, look.back), 4.5f, look.name);
                Assert.Greater(Contrast(look.OnDark, Palette.Ink), 4.5f, look.name + " on a dark screen");
            }
        }

        // From 1 for the same colour to 21 for black on white.
        static float Contrast(Color a, Color b)
        {
            float light = Light(a) + 0.05f, dark = Light(b) + 0.05f;
            return Mathf.Max(light, dark) / Mathf.Min(light, dark);

            float Light(Color color) => 0.2126f * color.linear.r + 0.7152f * color.linear.g + 0.0722f * color.linear.b;
        }

        // The ball and the dots sit right next to the line. A thicker line would hide them.
        [Test]
        public void TheLineLeavesRoomForTheBall()
        {
            for (int world = 0; world <= Looks.Count; world++) Assert.LessOrEqual(Looks.Of(world).ringWidth, 0.12f + 1e-4f, Looks.Of(world).name);
        }

        [Test]
        public void TheLastLevelsStayInTheLastWorld()
        {
            Assert.AreEqual(1, Levels.WorldOf(1));
            Assert.AreEqual(1, Levels.WorldOf(Levels.PerWorld));
            Assert.AreEqual(2, Levels.WorldOf(Levels.PerWorld + 1));
            Assert.AreEqual(Levels.WorldCount, Levels.WorldOf(Levels.Count - 1));
            Assert.AreEqual(Levels.BossWorld, Levels.WorldOf(Levels.Count));
        }
    }
}
