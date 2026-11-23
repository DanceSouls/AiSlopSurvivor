using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Slopocalypse
{
    /// <summary>Character selection (GDD 10). Only unlocked characters can be played.</summary>
    public class MainMenuUI : MonoBehaviour
    {
        public CharacterDefinition[] characters;
        public CharacterCard cardPrefab;
        public Transform cardContainer;
        public Text detailText;
        public Button quitButton;
        public string gameScene = "Game";

        void Start()
        {
            Time.timeScale = 1f;
            CharacterCard firstPlayable = null;

            foreach (CharacterDefinition def in characters)
            {
                if (def == null) continue;
                CharacterCard card = Instantiate(cardPrefab, cardContainer);
                card.name = "Card_" + def.id;
                card.Setup(def, GameSession.GetRecord(def), Select, ShowDetails);
                if (firstPlayable == null && def.unlocked) firstPlayable = card;
            }

            if (quitButton != null) quitButton.onClick.AddListener(Quit);

            if (firstPlayable != null)
            {
                ShowDetails(firstPlayable.Definition);
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(firstPlayable.button.gameObject);
            }
        }

        void ShowDetails(CharacterDefinition def)
        {
            if (detailText == null || def == null) return;
            string status = def.unlocked ? "Cliquez pour jouer" : "Verrouillé : sera disponible plus tard";
            detailText.text = def.displayName + "  —  " + status;
        }

        void Select(CharacterDefinition def)
        {
            if (def == null || !def.unlocked) return;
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
