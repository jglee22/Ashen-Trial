using System;
using System.Globalization;
using UnityEngine;

namespace AshenTrial
{
    public static class PersonalRecords
    {
        public enum ComparisonStatus { NoRecord, First, NewRecord, Equal, Slower }

        public struct Comparison
        {
            public bool HasCurrent { get; internal set; }
            public bool HasPrevious { get; internal set; }
            public double Current { get; internal set; }
            public double Previous { get; internal set; }
            public ComparisonStatus Status { get; internal set; }
        }

        private const string ClearKey = "Records.ClearBest";
        private static readonly string[] BossKeys = { "Records.Boss01Best", "Records.Boss02Best", "Records.Boss03Best" };

        public static bool TryGetClear(out double value) => TryRead(ClearKey, out value);
        public static bool TryGetBoss(int index, out double value)
        {
            value = 0d;
            return index >= 0 && index < BossKeys.Length && TryRead(BossKeys[index], out value);
        }

        public static Comparison RecordClear(double seconds) => Record(ClearKey, seconds);
        public static Comparison RecordBoss(int index, double seconds)
        {
            return index >= 0 && index < BossKeys.Length ? Record(BossKeys[index], seconds) : default;
        }

        private static bool IsValid(double seconds) => !double.IsNaN(seconds) && !double.IsInfinity(seconds) && seconds >= 0d && seconds <= TimeSpan.MaxValue.TotalSeconds;
        private static bool TryRead(string key, out double value)
        {
            value = 0d;
            return PlayerPrefs.HasKey(key) && double.TryParse(PlayerPrefs.GetString(key), NumberStyles.Float,
                CultureInfo.InvariantCulture, out value) && IsValid(value);
        }

        private static Comparison Record(string key, double seconds)
        {
            if (!IsValid(seconds)) return default;
            bool hasPrevious = TryRead(key, out double previous);
            var comparison = new Comparison { HasCurrent = true, HasPrevious = hasPrevious, Current = seconds, Previous = previous };
            if (!hasPrevious) comparison.Status = ComparisonStatus.First;
            else if (seconds < previous) comparison.Status = ComparisonStatus.NewRecord;
            else if (seconds == previous) comparison.Status = ComparisonStatus.Equal;
            else comparison.Status = ComparisonStatus.Slower;
            if (comparison.Status == ComparisonStatus.First || comparison.Status == ComparisonStatus.NewRecord)
            {
                PlayerPrefs.SetString(key, seconds.ToString("R", CultureInfo.InvariantCulture));
                PlayerPrefs.Save();
            }
            return comparison;
        }

        public static string FormatTime(double seconds)
        {
            long totalMilliseconds = (long)Math.Round(Math.Max(0d, seconds) * 1000d, MidpointRounding.AwayFromZero);
            long minutes = totalMilliseconds / 60000;
            long remainingSeconds = totalMilliseconds / 1000 % 60;
            long milliseconds = totalMilliseconds % 1000;
            return $"{minutes:00}:{remainingSeconds:00}.{milliseconds:000}";
        }

        public static string FormatDifference(double difference)
        {
            if (difference == 0d) return "±00:00.000";
            string sign = difference < 0d ? "−" : "+";
            double absolute = Math.Abs(difference);
            return absolute < 0.001d ? sign + "<00:00.001" : sign + FormatTime(absolute);
        }
    }
}
