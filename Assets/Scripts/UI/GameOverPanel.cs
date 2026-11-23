using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Slopocalypse
{
    /// <summary>End of run summary: score and build (GDD 3.3).</summary>
    public class GameOverPanel : Panel
    {
        public Text titleText;
        public Text statsText;
        public Text buildText;
        public Button retryButton;
        public Button menuButton;

        protected override void Wire()
        {
            if (retryButton != null) retryButton.onClick.AddListener(() => { if (!JustOpened) GameManager.Instance?.Retry(); });
            if (menuButton != null) menuButton.onClick.AddListener(() => { if (!JustOpened) GameManager.Instance?.BackToMenu(); });
        }

        public void Show(GameManager gm, int wavesCompleted, bool newRecord, int rank)
        {
            Show();
            if (titleText != null) titleText.text = "Submergé par le Slop…";

            string stats = "Personnage : " + (gm.Character != null ? gm.Character.displayName : "?") +
                           "\nVague atteinte : " + gm.Wave + "   (vagues terminées : " + wavesCompleted + ")" +
                           "\nEnnemis tués : " + gm.Kills +
                           "\nTemps de survie : " + Progress.FormatTime(gm.SurvivalTime) +
                           "\nTempérature : " + gm.Temperature +
                           "\n" + gm.Slop.Describe();
            if (newRecord) stats += "\n\n<color=#FFD94A>NOUVEAU RECORD pour ce personnage !</color>";
            if (rank >= 0) stats += "\n<color=#9AD8FF>Classement local : #" + (rank + 1) + "</color>";
            if (statsText != null) statsText.text = stats;

            PlayerController p = gm.Player;
            if (buildText != null && p != null)
            {
                var weapons = new List<string>();
                foreach (Weapon w in p.Weapons.Weapons) weapons.Add(TextFormat.WeaponTitle(w.Definition, w.Level));
                var counts = new Dictionary<string, int>();
                var order = new List<string>();
                foreach (PlayerInventory.OwnedItem it in p.Inventory.Items)
                {
                    string n = it.definition.displayName;
                    if (!counts.ContainsKey(n))
                    {
                        counts[n] = 0;
                        order.Add(n);
                    }
                    counts[n]++;
                }
                var items = new List<string>();
                foreach (string n in order) items.Add(counts[n] > 1 ? n + " ×" + counts[n] : n);

                PlayerStats s = p.Stats;
                buildText.text = "<b>Armes</b> : " + TextFormat.Join(weapons) +
                                 "\n<b>Objets</b> : " + TextFormat.Join(items) +
                                 "\n<b>Stats</b> : PV " + s.MaxHpValue + " · Dégâts " + TextFormat.StatValue(StatType.Damage, s.Get(StatType.Damage)) +
                                 " · Vit. d'attaque " + TextFormat.StatValue(StatType.AttackSpeed, s.Get(StatType.AttackSpeed)) +
                                 " · Armure " + s.Get(StatType.Armor) + " · Évasion " + TextFormat.StatValue(StatType.Dodge, s.Get(StatType.Dodge));
            }
        }
    }
}
