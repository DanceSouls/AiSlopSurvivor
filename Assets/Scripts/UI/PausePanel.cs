using UnityEngine.UI;

namespace Slopocalypse
{
    public class PausePanel : Panel
    {
        public Button resumeButton;
        public Button menuButton;

        protected override void Wire()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(() => GameManager.Instance?.TogglePause());
            if (menuButton != null) menuButton.onClick.AddListener(() => GameManager.Instance?.BackToMenu());
        }
    }
}
