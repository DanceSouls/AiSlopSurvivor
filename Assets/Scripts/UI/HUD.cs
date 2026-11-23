using UnityEngine;
using UnityEngine.UI;

namespace Slopocalypse
{
    /// <summary>HP bar, coins, wave and countdown (GDD 13.2).</summary>
    public class HUD : MonoBehaviour
    {
        public RectTransform hpFill;
        public Text hpText;
        public Text coinsText;
        public Text waveText;
        public Text timerText;
        public Text killsText;

        int lastHp = -1, lastMax = -1, lastCoins = -1, lastWave = -1, lastTime = -1, lastKills = -1;

        void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return;

            PlayerHealth h = gm.Player.Health;
            if (h.Current != lastHp || h.Max != lastMax)
            {
                lastHp = h.Current;
                lastMax = h.Max;
                if (hpFill != null) hpFill.anchorMax = new Vector2(h.Max > 0 ? (float)h.Current / h.Max : 0f, 1f);
                if (hpText != null) hpText.text = h.Current + " / " + h.Max;
            }

            int coins = gm.Player.Wallet.Coins;
            if (coins != lastCoins && coinsText != null) coinsText.text = "Sous : " + coins;
            lastCoins = coins;

            if (gm.Wave != lastWave && waveText != null) waveText.text = "VAGUE " + gm.Wave;
            lastWave = gm.Wave;

            int t = Mathf.CeilToInt(Mathf.Max(0f, gm.WaveTimeLeft));
            if (t != lastTime && timerText != null)
            {
                timerText.text = t.ToString();
                timerText.color = t <= 5 ? new Color(1f, 0.4f, 0.4f) : Color.white;
            }
            lastTime = t;

            if (gm.Kills != lastKills && killsText != null) killsText.text = "Ennemis tués : " + gm.Kills;
            lastKills = gm.Kills;
        }
    }
}
