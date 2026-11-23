using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Slopocalypse
{
    /// <summary>Short messages in the middle of the screen (prompt results, crates, unlocks…).</summary>
    public class ToastUI : MonoBehaviour
    {
        public Text text;
        public float lifetime = 3.5f;
        public int maxLines = 5;

        struct Line
        {
            public string message;
            public Color color;
            public float time;
        }

        static ToastUI instance;
        readonly List<Line> lines = new List<Line>();
        readonly StringBuilder sb = new StringBuilder();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        void Awake() => instance = this;

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static void Show(string message, Color color)
        {
            if (instance == null) return;
            instance.lines.Add(new Line { message = message, color = color, time = 0f });
            while (instance.lines.Count > instance.maxLines) instance.lines.RemoveAt(0);
            instance.Rebuild();
        }

        void Update()
        {
            if (lines.Count == 0) return;
            bool removed = false;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                Line l = lines[i];
                l.time += Time.unscaledDeltaTime;
                lines[i] = l;
                if (l.time > lifetime)
                {
                    lines.RemoveAt(i);
                    removed = true;
                }
            }
            Rebuild();
            if (removed && lines.Count == 0 && text != null) text.text = "";
        }

        void Rebuild()
        {
            if (text == null) return;
            sb.Clear();
            foreach (Line l in lines)
            {
                Color c = l.color;
                c.a = Mathf.Clamp01((lifetime - l.time) / 0.6f);
                sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(c)).Append('>').Append(l.message).Append("</color>\n");
            }
            text.text = sb.ToString();
        }
    }
}
