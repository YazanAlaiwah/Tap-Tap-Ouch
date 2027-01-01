using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MyFault.Tests
{
    public class LookTests
    {
        static LookList Looks => AssetDatabase.LoadAssetAtPath<LookList>("Assets/MyFault/Art/Looks.asset");

        [Test]
        public void EveryWorldHasALookOfItsOwn()
        {
            LookList.Look[] used = Enumerable.Range(0, Levels.WorldCount + 1).Select(Looks.Of).ToArray();
            CollectionAssert.AllItemsAreUnique(used.Select(look => look.name));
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
                foreach (Color color in new[] { look.back, look.dotColor, look.gold, look.road, look.number }) Assert.AreEqual(1, color.a, look.name);
            }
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
