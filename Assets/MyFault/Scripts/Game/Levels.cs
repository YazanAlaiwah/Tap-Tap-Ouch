using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace MyFault
{
    /// <summary>Loads the levels made by the level maker (Resources/levels.json).</summary>
    [AutoStaticsCleanup]
    public static partial class Levels
    {
        public const int PerWorld = 10;

        /// <summary>A boss level doesn't look like the other levels around it.</summary>
        public const int BossWorld = 0;

        static LevelList list;

        static LevelList List => list ??= JsonUtility.FromJson<LevelList>(Resources.Load<TextAsset>("levels").text);

        public static int Version => List.version;
        public static int Count => List.levels.Length;
        public static int WorldCount => (Count + PerWorld - 1) / PerWorld;

        /// <summary>Levels are numbered from 1.</summary>
        public static Level Get(int number) => List.levels[number - 1];

        public static int WorldOf(int number) => Get(number).boss ? BossWorld : (number - 1) / PerWorld + 1;
    }
}
