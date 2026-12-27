using System;
using System.Collections.Generic;
using System.Text;

namespace SevenEmbers.Core
{
    /// <summary>
    /// Zero-dependency deterministic JSON serializer compatible with Unity JsonUtility and .NET tests.
    /// </summary>
    public static class SaveSystem
    {
        public static string Serialize(PersistentSaveData data)
        {
            if (data == null) data = new PersistentSaveData();
            var sb = new StringBuilder();
            sb.Append('{');
            sb.Append("\"Version\":").Append(data.Version).Append(',');
            sb.Append("\"EquippedSinArt\":").Append(data.EquippedSinArt).Append(',');
            AppendIntArray(sb, "DefeatedSins", data.DefeatedSins);
            sb.Append(',');
            AppendIntArray(sb, "UnlockedSinPassives", data.UnlockedSinPassives);
            sb.Append(',');
            AppendIntArray(sb, "UnlockedSinArts", data.UnlockedSinArts);
            sb.Append('}');
            return sb.ToString();
        }

        public static PersistentSaveData Deserialize(string json)
        {
            var data = new PersistentSaveData();
            if (string.IsNullOrWhiteSpace(json)) return data;

            data.Version = ParseIntField(json, "Version", 1);
            data.EquippedSinArt = ParseIntField(json, "EquippedSinArt", -1);
            data.DefeatedSins = ParseSinListField(json, "DefeatedSins");
            data.UnlockedSinPassives = ParseSinListField(json, "UnlockedSinPassives");
            data.UnlockedSinArts = ParseSinListField(json, "UnlockedSinArts");
            return data;
        }

        private static void AppendIntArray(StringBuilder sb, string key, List<SinId> list)
        {
            sb.Append('"').Append(key).Append("\":[");
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append((int)list[i]);
                }
            }
            sb.Append(']');
        }

        private static int ParseIntField(string json, string key, int fallback)
        {
            string token = "\"" + key + "\":";
            int idx = json.IndexOf(token, StringComparison.Ordinal);
            if (idx < 0) return fallback;
            idx += token.Length;
            while (idx < json.Length && char.IsWhiteSpace(json[idx])) idx++;
            int start = idx;
            if (idx < json.Length && json[idx] == '-') idx++;
            while (idx < json.Length && char.IsDigit(json[idx])) idx++;
            if (idx <= start) return fallback;
            return int.TryParse(json.Substring(start, idx - start), out int val) ? val : fallback;
        }

        private static List<SinId> ParseSinListField(string json, string key)
        {
            var result = new List<SinId>();
            string token = "\"" + key + "\":";
            int idx = json.IndexOf(token, StringComparison.Ordinal);
            if (idx < 0) return result;
            int open = json.IndexOf('[', idx + token.Length);
            int close = open >= 0 ? json.IndexOf(']', open + 1) : -1;
            if (open < 0 || close < 0) return result;
            string inner = json.Substring(open + 1, close - open - 1).Trim();
            if (inner.Length == 0) return result;
            string[] parts = inner.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                if (int.TryParse(parts[i].Trim(), out int n) && Enum.IsDefined(typeof(SinId), n))
                {
                    var sin = (SinId)n;
                    if (!result.Contains(sin)) result.Add(sin);
                }
            }
            return result;
        }
    }
}
