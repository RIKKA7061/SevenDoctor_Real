using System.Collections.Generic;
using System.Globalization;

namespace SevenDoctors.Data
{
    /// <summary>
    /// 연출 속도처럼 손으로 맞춰 보는 숫자들. Resources/Data/Tuning.csv (key, value, 설명).
    /// 표에 없거나 숫자가 아니면 코드에 적힌 기본값을 씁니다 — 줄을 지워도 게임은 그대로 돕니다.
    /// </summary>
    public static class Tuning
    {
        static readonly Dictionary<string, float> Values = new();

        public static void Clear() => Values.Clear();

        public static void Register(string key, string value)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (float.TryParse((value ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
                Values[key.Trim()] = v;
        }

        public static float Get(string key, float fallback) => Values.TryGetValue(key, out var v) ? v : fallback;
    }
}
