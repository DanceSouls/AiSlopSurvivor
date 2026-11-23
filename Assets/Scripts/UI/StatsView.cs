using System.Collections.Generic;
using UnityEngine;

namespace Slopocalypse
{
    /// <summary>List of all player stats, with an optional "after purchase" preview (GDD 8.2).</summary>
    public class StatsView : MonoBehaviour
    {
        public StatRow rowPrefab;
        public Transform container;

        readonly Dictionary<StatType, StatRow> rows = new Dictionary<StatType, StatRow>();

        void Build()
        {
            if (rows.Count > 0 || rowPrefab == null) return;
            Transform parent = container != null ? container : transform;
            foreach (StatType t in StatInfo.DisplayOrder)
            {
                StatRow r = Instantiate(rowPrefab, parent);
                r.name = "Row_" + t;
                r.label.text = StatInfo.Label(t);
                rows[t] = r;
            }
        }

        public void Refresh(PlayerStats stats, IList<StatModifier> preview = null)
        {
            Build();
            if (stats == null) return;
            foreach (KeyValuePair<StatType, StatRow> kv in rows)
            {
                float now = stats.Get(kv.Key);
                string text = TextFormat.StatValue(kv.Key, now);
                if (preview != null && preview.Count > 0)
                {
                    float after = stats.GetWithExtra(kv.Key, preview);
                    if (!Mathf.Approximately(after, now))
                    {
                        string col = after > now ? "#7CFC8A" : "#FF7070";
                        string arrow = after > now ? " ▲ " : " ▼ ";
                        text += "<color=" + col + ">" + arrow + TextFormat.StatValue(kv.Key, after) + "</color>";
                    }
                }
                Color c = now > StatInfo.BaseValue(kv.Key) + 0.01f ? new Color(0.75f, 1f, 0.75f)
                    : now < StatInfo.BaseValue(kv.Key) - 0.01f ? new Color(1f, 0.7f, 0.7f) : Color.white;
                kv.Value.value.text = text;
                kv.Value.value.color = c;
            }
        }
    }
}
