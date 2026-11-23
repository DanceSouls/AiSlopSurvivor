using UnityEngine.UI;

namespace Slopocalypse
{
    /// <summary>End of run summary (GDD 3.3).</summary>
    public class GameOverPanel : Panel
    {
        public Text titleText;
        public Text statsText;
        public Button retryButton;
        public Button menuButton;

        protected override void Wire()
        {
            if (retryButton != null) retryButton.onClick.AddListener(() => GameManager.Instance?.Retry());
            if (menuButton != null) menuButton.onClick.AddListener(() => GameManager.Instance?.BackToMenu());
        }

        public void Show(int waveReached, int kills, float survivalTime, int wavesCompleted, bool newRecord)
        {
            Show();
            if (titleText != null) titleText.text = "Submergé par le Slop…";
            int minutes = (int)(survivalTime / 60f);
            int seconds = (int)(survivalTime % 60f);
            string text = "Vague atteinte : " + waveReached +
                          "\nVagues terminées : " + wavesCompleted +
                          "\nEnnemis tués : " + kills +
                          "\nTemps de survie : " + minutes + ":" + seconds.ToString("00");
            if (newRecord) text += "\n\nNOUVEAU RECORD !";
            if (statsText != null) statsText.text = text;
        }
    }
}
