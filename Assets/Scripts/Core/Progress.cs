using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Saved totals, character unlocks (GDD 14) and local high scores (GDD 3.3).</summary>
    public static class Progress
    {
        const string KillsKey = "slop_total_kills";
        const string ScrapersKey = "slop_scraper_kills";
        const string PromptsKey = "slop_prompts";
        const string BestWaveKey = "slop_best_wave";
        const string BestNoTokenKey = "slop_best_wave_notoken";
        const string ScoresKey = "slop_scores";

        public static int TotalKills => PlayerPrefs.GetInt(KillsKey, 0);
        public static int ScraperKills => PlayerPrefs.GetInt(ScrapersKey, 0);
        public static int Prompts => PlayerPrefs.GetInt(PromptsKey, 0);
        public static int BestWave => PlayerPrefs.GetInt(BestWaveKey, 0);
        public static int BestWaveWithoutTokens => PlayerPrefs.GetInt(BestNoTokenKey, 0);

        static void Add(string key, int amount)
        {
            if (amount != 0) PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) + amount);
        }

        static void Max(string key, int value)
        {
            if (value > PlayerPrefs.GetInt(key, 0)) PlayerPrefs.SetInt(key, value);
        }

        /// <summary>Called at the end of each wave and at game over with the counters since the last flush.</summary>
        public static void Flush(int kills, int scraperKills, int prompts, int wavesCompleted, bool usedTokens)
        {
            Add(KillsKey, kills);
            Add(ScrapersKey, scraperKills);
            Add(PromptsKey, prompts);
            Max(BestWaveKey, wavesCompleted);
            if (!usedTokens) Max(BestNoTokenKey, wavesCompleted);
            PlayerPrefs.Save();
        }

        public static int CurrentValue(UnlockCondition condition)
        {
            switch (condition)
            {
                case UnlockCondition.ReachWave: return BestWave;
                case UnlockCondition.PromptCount: return Prompts;
                case UnlockCondition.WaveWithoutTokens: return BestWaveWithoutTokens;
                case UnlockCondition.TotalKills: return TotalKills;
                case UnlockCondition.ScraperKills: return ScraperKills;
                default: return 0;
            }
        }

        public static bool IsUnlocked(CharacterDefinition c)
        {
            if (c == null) return false;
            if (c.unlockCondition == UnlockCondition.None) return true;
            return CurrentValue(c.unlockCondition) >= c.unlockValue;
        }

        public static string UnlockText(CharacterDefinition c)
        {
            int v = Mathf.Min(CurrentValue(c.unlockCondition), c.unlockValue);
            switch (c.unlockCondition)
            {
                case UnlockCondition.ReachWave: return "Complete wave " + c.unlockValue + " (" + v + "/" + c.unlockValue + ")";
                case UnlockCondition.PromptCount: return "Use the Prompter " + c.unlockValue + " times (" + v + "/" + c.unlockValue + ")";
                case UnlockCondition.WaveWithoutTokens: return "Complete wave " + c.unlockValue + " without Tokens (" + v + "/" + c.unlockValue + ")";
                case UnlockCondition.TotalKills: return "Kill " + c.unlockValue + " enemies (" + v + "/" + c.unlockValue + ")";
                case UnlockCondition.ScraperKills: return "Kill " + c.unlockValue + " Scrapers (" + v + "/" + c.unlockValue + ")";
                default: return "";
            }
        }

        // ---------------- Scores ----------------

        public struct Score
        {
            public int wave;
            public int kills;
            public float time;
            public string character;
            public int temperature;
        }

        public static List<Score> GetScores()
        {
            var list = new List<Score>();
            string raw = PlayerPrefs.GetString(ScoresKey, "");
            foreach (string entry in raw.Split(';'))
            {
                string[] p = entry.Split('|');
                if (p.Length < 5) continue;
                if (!int.TryParse(p[0], out int wave) || !int.TryParse(p[1], out int kills)) continue;
                float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float time);
                int.TryParse(p[4], out int temp);
                list.Add(new Score { wave = wave, kills = kills, time = time, character = EnglishCharacterName(p[3]), temperature = temp });
            }
            return list;
        }

        static string EnglishCharacterName(string name)
        {
            switch (name)
            {
                case "Le Survivant": return "The Survivor";
                case "La Fermière": return "The Farmer";
                case "Le Dev Repenti": return "The Repentant Developer";
                case "Le Luddite": return "The Luddite";
                case "L'Artiste": return "The Artist";
                case "Le Hacker": return "The Hacker";
                default: return name;
            }
        }

        /// <summary>Keeps the top 5 (wave, then kills).</summary>
        public static int AddScore(Score s)
        {
            List<Score> list = GetScores();
            list.Add(s);
            list.Sort((a, b) => a.wave != b.wave ? b.wave.CompareTo(a.wave) : b.kills.CompareTo(a.kills));
            if (list.Count > 5) list.RemoveRange(5, list.Count - 5);
            var parts = new List<string>();
            foreach (Score x in list)
                parts.Add(x.wave + "|" + x.kills + "|" + x.time.ToString(CultureInfo.InvariantCulture) + "|" +
                          x.character.Replace("|", "").Replace(";", "") + "|" + x.temperature);
            PlayerPrefs.SetString(ScoresKey, string.Join(";", parts));
            PlayerPrefs.Save();
            for (int i = 0; i < list.Count; i++)
                if (list[i].wave == s.wave && list[i].kills == s.kills && Mathf.Approximately(list[i].time, s.time)) return i;
            return -1;
        }

        public static string FormatTime(float seconds)
        {
            int m = (int)(seconds / 60f);
            int sec = (int)(seconds % 60f);
            return m + ":" + sec.ToString("00");
        }
    }
}
