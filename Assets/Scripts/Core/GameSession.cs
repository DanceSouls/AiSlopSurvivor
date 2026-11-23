using UnityEngine;

namespace Slopocalypse
{
    /// <summary>Data carried from the menu to the game, and per-character records (GDD 10.1).</summary>
    public static class GameSession
    {
        public static CharacterDefinition SelectedCharacter;

        // Domain reload is disabled in this project: reset statics on each Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => SelectedCharacter = null;

        /// <summary>Difficulty 0-5 (GDD 14 "Niveaux de Température").</summary>
        public static int Temperature
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("slop_temperature", 0), 0, 5);
            set
            {
                PlayerPrefs.SetInt("slop_temperature", Mathf.Clamp(value, 0, 5));
                PlayerPrefs.Save();
            }
        }

        static string RecordKey(CharacterDefinition c) => "slop_record_" + c.id;

        public static int GetRecord(CharacterDefinition c) => c == null ? 0 : PlayerPrefs.GetInt(RecordKey(c), 0);

        /// <summary>Returns true if this is a new record.</summary>
        public static bool SaveRecord(CharacterDefinition c, int wavesCompleted)
        {
            if (c == null || wavesCompleted <= GetRecord(c)) return false;
            PlayerPrefs.SetInt(RecordKey(c), wavesCompleted);
            PlayerPrefs.Save();
            return true;
        }
    }

    /// <summary>Progress color shown around each character (GDD 10.1).</summary>
    public static class RecordTier
    {
        public struct Tier
        {
            public string name;
            public string symbol; // color is always paired with a symbol (accessibility)
            public Color color;
        }

        public static Tier Get(int record)
        {
            if (record >= 67) return new Tier { name = "Prismatique", symbol = "VI", color = new Color(1f, 0.31f, 0.64f) };
            if (record >= 55) return new Tier { name = "Diamant", symbol = "V", color = new Color(0.24f, 0.77f, 0.88f) };
            if (record >= 45) return new Tier { name = "Or", symbol = "IV", color = new Color(0.9f, 0.7f, 0.13f) };
            if (record >= 30) return new Tier { name = "Argent", symbol = "III", color = new Color(0.75f, 0.78f, 0.82f) };
            if (record >= 20) return new Tier { name = "Bronze", symbol = "II", color = new Color(0.72f, 0.45f, 0.2f) };
            return new Tier { name = "Gris", symbol = "I", color = new Color(0.45f, 0.45f, 0.52f) };
        }
    }
}
