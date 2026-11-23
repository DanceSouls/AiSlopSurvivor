using UnityEngine;
using UnityEngine.UI;

namespace Slopocalypse
{
    /// <summary>HP bar, coins, wave, countdown, Token gauge, Slop level, boss bar (GDD 13.2).</summary>
    public class HUD : MonoBehaviour
    {
        [Header("Top left")]
        public RectTransform hpFill;
        public Text hpText;
        public Text coinsText;

        [Header("Top center")]
        public Text waveText;
        public Text timerText;

        [Header("Top right")]
        public Text killsText;

        [Header("Tokens (bottom left)")]
        public GameObject tokenRoot;
        public RectTransform tokenFill;
        public Text tokenText;
        public Text tierText;
        public Text slopText;

        [Header("Boss")]
        public GameObject bossRoot;
        public RectTransform bossFill;
        public Text bossName;

        int lastHp = -1, lastMax = -1, lastCoins = -1, lastWave = -1, lastTime = -1, lastKills = -1;
        float slopRefresh;

        void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Player == null) return;
            PlayerController p = gm.Player;

            PlayerHealth h = p.Health;
            if (h.Current != lastHp || h.Max != lastMax)
            {
                lastHp = h.Current;
                lastMax = h.Max;
                if (hpFill != null) hpFill.anchorMax = new Vector2(h.Max > 0 ? (float)h.Current / h.Max : 0f, 1f);
                if (hpText != null) hpText.text = h.Current + " / " + h.Max;
            }

            int coins = p.Wallet.Coins;
            if (coins != lastCoins && coinsText != null) coinsText.text = "Sous : " + coins;
            lastCoins = coins;

            if (gm.Wave != lastWave && waveText != null) waveText.text = "VAGUE " + gm.Wave;
            lastWave = gm.Wave;

            if (timerText != null)
            {
                if (gm.IsBossWave)
                {
                    timerText.text = "BOSS";
                    timerText.color = new Color(1f, 0.4f, 0.5f);
                    lastTime = -1;
                }
                else
                {
                    int t = Mathf.CeilToInt(Mathf.Max(0f, gm.WaveTimeLeft));
                    if (t != lastTime)
                    {
                        timerText.text = t.ToString();
                        timerText.color = t <= 5 ? new Color(1f, 0.4f, 0.4f) : Color.white;
                    }
                    lastTime = t;
                }
            }

            if (gm.Kills != lastKills && killsText != null) killsText.text = "Ennemis tués : " + gm.Kills;
            lastKills = gm.Kills;

            TokenSystem tk = p.Tokens;
            if (tokenRoot != null) tokenRoot.SetActive(!tk.Forbidden);
            if (!tk.Forbidden)
            {
                float cap = Mathf.Max(1, tk.Capacity);
                if (tokenFill != null) tokenFill.anchorMax = new Vector2(Mathf.Clamp01(tk.Tokens / cap), 1f);
                if (tokenText != null) tokenText.text = "Tokens " + Mathf.FloorToInt(tk.Tokens) + " / " + tk.Capacity;
                if (tierText != null)
                {
                    bool ready = tk.Tokens >= tk.SelectedCost;
                    tierText.text = "Palier : " + tk.SelectedCost + " (" + tk.SelectedPowerLabel + ")   [1/2/3]  Prompter : Espace";
                    tierText.color = ready ? new Color(0.85f, 0.7f, 1f) : new Color(0.6f, 0.6f, 0.65f);
                }
            }

            slopRefresh -= Time.unscaledDeltaTime;
            if (slopText != null && slopRefresh <= 0f)
            {
                slopRefresh = 0.25f;
                slopText.text = gm.Slop.Describe();
                slopText.color = gm.Slop.IsZero ? new Color(0.6f, 0.6f, 0.65f) : new Color(1f, 0.55f, 0.6f);
            }

            Enemy boss = gm.CurrentBoss;
            bool showBoss = boss != null && boss.IsAlive;
            if (bossRoot != null && bossRoot.activeSelf != showBoss) bossRoot.SetActive(showBoss);
            if (showBoss)
            {
                if (bossFill != null) bossFill.anchorMax = new Vector2(Mathf.Clamp01((float)boss.Hp / boss.MaxHp), 1f);
                if (bossName != null) bossName.text = boss.Definition.displayName;
            }
        }
    }
}
