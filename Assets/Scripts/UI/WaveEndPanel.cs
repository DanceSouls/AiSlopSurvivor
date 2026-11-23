using UnityEngine.UI;

namespace Slopocalypse
{
    /// <summary>Between waves. Placeholder for the shop (next step).</summary>
    public class WaveEndPanel : Panel
    {
        public Text titleText;
        public Text infoText;
        public Button continueButton;

        protected override void Wire()
        {
            if (continueButton != null)
                continueButton.onClick.AddListener(() => GameManager.Instance?.ContinueToNextWave());
        }

        public void Show(int wave, int coins)
        {
            Show();
            if (titleText != null) titleText.text = "Vague " + wave + " terminée !";
            if (infoText != null) infoText.text = "Sous : " + coins + "\n\nLa boutique arrive bientôt…";
        }
    }
}
