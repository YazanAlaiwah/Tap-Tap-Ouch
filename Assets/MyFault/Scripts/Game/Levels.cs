using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace MyFault
{
    /// <summary>Loads the levels made by the level maker (Resources/levels.json).</summary>
    [AutoStaticsCleanup]
    public static partial class Levels
    {
        public const int PerWorld = 20;

        static Level[] all;

        static Level[] All => all ??= JsonUtility.FromJson<LevelList>(Resources.Load<TextAsset>("levels").text).levels;

        public static int Count => All.Length;
        public static int WorldCount => (Count + PerWorld - 1) / PerWorld;

        /// <summary>Levels are numbered from 1.</summary>
        public static Level Get(int number) => All[number - 1];

        public static int WorldOf(int number) => (number - 1) / PerWorld + 1;
    }
}
