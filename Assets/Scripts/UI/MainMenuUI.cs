using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Slopocalypse
{
    /// <summary>Character selection (GDD 10), temperature (GDD 14) and local scores (GDD 3.3).</summary>
    public class MainMenuUI : MonoBehaviour
    {
        public CharacterDefinition[] characters;
        public CharacterCard cardPrefab;
        public Transform cardContainer;
        public Text detailText;
        public Button quitButton;
        public string gameScene = "Game";

        [Header("Temperature")]
        public Text temperatureText;
        public Button temperatureMinus;
        public Button temperaturePlus;

        [Header("Scores")]
        public Text scoresText;

        void Start()
        {
            Time.timeScale = 1f;
            CharacterCard firstPlayable = null;

            foreach (CharacterDefinition def in characters)
            {
                if (def == null) continue;
                bool unlocked = Progress.IsUnlocked(def);
                CharacterCard card = Instantiate(cardPrefab, cardContainer);
                card.name = "Card_" + def.id;
                card.Setup(def, GameSession.GetRecord(def), unlocked, Select, ShowDetails);
                if (firstPlayable == null && unlocked) firstPlayable = card;
            }

            if (quitButton != null) quitButton.onClick.AddListener(Quit);
            if (temperatureMinus != null) temperatureMinus.onClick.AddListener(() => ChangeTemperature(-1));
            if (temperaturePlus != null) temperaturePlus.onClick.AddListener(() => ChangeTemperature(1));
            RefreshTemperature();
            RefreshScores();

            if (firstPlayable != null)
            {
                ShowDetails(firstPlayable.Definition);
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(firstPlayable.button.gameObject);
            }
        }

        void ChangeTemperature(int delta)
        {
            GameSession.Temperature += delta;
            RefreshTemperature();
        }

        void RefreshTemperature()
        {
            if (temperatureText == null) return;
            int t = GameSession.Temperature;
            temperatureText.text = "Temperature: " + t + "  <size=20>(" + (t == 0 ? "Normal" : "+" + t * 10 + "% enemy HP/damage, faster spawns") + ")</size>";
        }

        void RefreshScores()
        {
            if (scoresText == null) return;
            var sb = new StringBuilder("<b>High Scores</b>\n");
            var scores = Progress.GetScores();
            if (scores.Count == 0) sb.Append("No runs yet.");
            for (int i = 0; i < scores.Count; i++)
            {
                Progress.Score s = scores[i];
                sb.Append(i + 1).Append(". Wave ").Append(s.wave).Append(" · ").Append(s.kills).Append(" kills · ")
                  .Append(Progress.FormatTime(s.time)).Append(" · ").Append(s.character);
                if (s.temperature > 0) sb.Append(" · T").Append(s.temperature);
                sb.Append('\n');
            }
            scoresText.text = sb.ToString();
        }

        void ShowDetails(CharacterDefinition def)
        {
            if (detailText == null || def == null) return;
            string status = Progress.IsUnlocked(def) ? "Click to play" : "Locked: " + Progress.UnlockText(def);
            detailText.text = def.displayName + "  —  " + status;
        }

        void Select(CharacterDefinition def)
        {
            if (def == null) return;
            if (!Progress.IsUnlocked(def))
            {
                ShowDetails(def);
                return;
            }
            GameSession.SelectedCharacter = def;
            SceneManager.LoadScene(gameScene);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
