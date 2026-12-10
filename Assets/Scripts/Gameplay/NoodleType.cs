using UnityEngine;

namespace NoodleRush
{
    public enum NoodleType
    {
        Dunk = 0,
        VeryHard = 1,
        Hard = 2,
        Regular = 3,
        Soft = 4,
        VerySoft = 5
    }

    public enum Judgement { Perfect, Close, Miss, Timeout }

    public static class NoodleTypeExtensions
    {
        public const int Count = 6;

        public static string ToLabel(this NoodleType type)
        {
            switch (type)
            {
                case NoodleType.Dunk: return "Dunk";
                case NoodleType.VeryHard: return "Very Hard";
                case NoodleType.Hard: return "Hard";
                case NoodleType.Regular: return "Reg.";
                case NoodleType.Soft: return "Soft";
                case NoodleType.VerySoft: return "Very Soft";
                default: return type.ToString();
            }
        }

        public static NoodleType FromFill(float fill)
        {
            int zone = Mathf.Min((int)(fill * Count), Count - 1);
            return (NoodleType)Mathf.Max(zone, 0);
        }
    }
}
