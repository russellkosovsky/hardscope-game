using TMPro;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The painted board by the firing line.</summary>
    public class ScoreBoard : MonoBehaviour
    {
        public TextMeshPro now, best; int _shown = -1; float _next;
        void Update()
        {
            var m = RangeMaster.Current; if (!m || Time.time < _next) return; _next = Time.time + 0.25f; var d = m.Drill; if (d.Version == _shown && !d.Running) return; _shown = d.Version;
            now.text = d.Running ? $"{Mathf.CeilToInt(d.Left)}" + $"\n{d.Quickscopes}\n{d.Accuracy * 100:0}%\n{(d.Reaction > 0 ? d.Reaction.ToString("0.00") : "-")}" : $"free\n{d.Quickscopes}\n{(d.Shots > 0 ? $"{d.Accuracy * 100:0}%" : "-")}\n{(d.LastSeconds > 0 ? d.LastSeconds.ToString("0.00") : "-")}";
            best.text = PracticeDrill.BestQuickscopes == 0 ? " \n-\n-\n-" : $" \n{PracticeDrill.BestQuickscopes}\n{PracticeDrill.BestAccuracy * 100:0}%\n{(PracticeDrill.BestReaction > 0 ? PracticeDrill.BestReaction.ToString("0.00") : "-")}";
        }
    }
}
