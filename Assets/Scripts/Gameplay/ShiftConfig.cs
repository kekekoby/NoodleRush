using System;
using UnityEngine;

namespace NoodleRush
{
    [Serializable]
    public class ShiftConfig
    {
        [Tooltip("How many customers must be served in this shift.")]
        [Min(1)] public int Orders = 20;

        [Tooltip("Average seconds between arrival waves. Lower = customers arrive faster.")]
        [Min(0.2f)] public float SpawnInterval = 3f;

        [Tooltip("Fewest customers that arrive together in one wave.")]
        [Range(1, 4)] public int BatchMin = 1;

        [Tooltip("Most customers that arrive together in one wave (max 4, one per lane).")]
        [Range(1, 4)] public int BatchMax = 2;

        [Tooltip("Seconds each customer waits before leaving angry.")]
        [Min(1f)] public float Patience = 10f;

        [Tooltip("Seconds for the slider to travel bottom to top. Lower = faster slider = harder.")]
        [Min(0.5f)] public float FillSeconds = 3f;

        [Tooltip("Fraction of orders that must be Perfect to clear the shift.")]
        [Range(0f, 1f)] public float RequiredRatio = 0.5f;

        [Tooltip("Hardness levels customers can order in this shift.")]
        public NoodleType[] Types =
        {
            NoodleType.Hard, NoodleType.Regular, NoodleType.Soft
        };

        public int RequiredCount { get { return Mathf.CeilToInt(Orders * RequiredRatio); } }

        public float AverageBatch
        {
            get
            {
                int min = Mathf.Max(1, BatchMin);
                int max = Mathf.Max(min, BatchMax);
                return (min + max) / 2f;
            }
        }
    }

    public static class ShiftPlan
    {
        private static NoodleType[] Easy() { return new[] { NoodleType.Hard, NoodleType.Regular, NoodleType.Soft }; }

        private static NoodleType[] Medium()
        {
            return new[] { NoodleType.VeryHard, NoodleType.Hard, NoodleType.Regular, NoodleType.Soft, NoodleType.VerySoft };
        }

        private static NoodleType[] All()
        {
            return new[]
            {
                NoodleType.Dunk, NoodleType.VeryHard, NoodleType.Hard,
                NoodleType.Regular, NoodleType.Soft, NoodleType.VerySoft
            };
        }

        public static ShiftConfig[] CreateDefaults()
        {
            return new[]
            {
                new ShiftConfig { Orders = 40, SpawnInterval = 3.5f, BatchMin = 1, BatchMax = 2, Patience = 12f, FillSeconds = 3.2f, RequiredRatio = 0.5f, Types = Easy() },
                new ShiftConfig { Orders = 50, SpawnInterval = 3.0f, BatchMin = 1, BatchMax = 3, Patience = 10f, FillSeconds = 3.0f, RequiredRatio = 0.5f, Types = Medium() },
                new ShiftConfig { Orders = 60, SpawnInterval = 2.6f, BatchMin = 2, BatchMax = 3, Patience = 9f,  FillSeconds = 2.7f, RequiredRatio = 0.5f, Types = All() },
                new ShiftConfig { Orders = 70, SpawnInterval = 2.2f, BatchMin = 2, BatchMax = 4, Patience = 8f,  FillSeconds = 2.4f, RequiredRatio = 0.5f, Types = All() },
            };
        }
    }
}
