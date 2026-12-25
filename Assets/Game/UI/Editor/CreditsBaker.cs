using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>Tools/assets/credits.json to the text the credits page shows. Runs before every player build, so what is shared always carries its attributions.</summary>
    public class CreditsBaker : IPreprocessBuildWithReport
    {
        public int callbackOrder => -100;
        public void OnPreprocessBuild(BuildReport report) => Bake();
        const string Out = "Assets/Game/UI/Resources/Credits.txt";

        /// <summary>Where a licence can be read, and the notice it wants shown with the work.</summary>
        static (string link, string notice) Terms(string licence) => licence switch
        {
            "CC BY 4.0" => ("https://creativecommons.org/licenses/by/4.0/", null), "CC BY 3.0" => ("https://creativecommons.org/licenses/by/3.0/", null), "CC0 1.0" => ("https://creativecommons.org/publicdomain/zero/1.0/", null), "SIL Open Font License 1.1" => ("https://openfontlicense.org", null), "Apache 2.0" => ("https://www.apache.org/licenses/LICENSE-2.0", null),
            "MIT" => ("https://opensource.org/license/mit", "Copyright (c) Microsoft Corporation. Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the \"Software\"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions: The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software. THE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE."),
            _ => (null, null)
        };

        [MenuItem("Hardscope/UI/Bake Credits")]
        public static void Bake()
        {
            var json = File.ReadAllText("Tools/assets/credits.json"); var all = new List<Dictionary<string, string>>();
            foreach (System.Text.RegularExpressions.Match m in Regex.Matches(json, "\"(?:[^\"\\\\]|\\\\.)*\"\\s*:\\s*\\{(?<b>[^{}]*)\\}")) { var d = new Dictionary<string, string>(); foreach (System.Text.RegularExpressions.Match f in Regex.Matches(m.Groups["b"].Value, "\"(?<k>[^\"]+)\"\\s*:\\s*\"(?<v>(?:[^\"\\\\]|\\\\.)*)\"")) d[f.Groups["k"].Value] = Regex.Unescape(f.Groups["v"].Value); if (d.ContainsKey("title")) all.Add(d); }
            string G(Dictionary<string, string> d, string k, string or = "") => d.TryGetValue(k, out var v) && v.Length > 0 ? v : or; var s = new StringBuilder(); s.AppendLine("# HARDSCOPE").AppendLine("Every model, sound, texture and typeface below is used under an open licence. Changes made for this game are noted beside each work. The full licence texts are inside the app, in Contents/Resources/Licences.txt. Built with Unity.");
            foreach (var lic in all.GroupBy(d => G(d, "license", "Licence not recorded").Replace("SIL OFL", "SIL Open Font License")).OrderBy(g => g.Key.StartsWith("CC BY") ? 0 : g.Key.StartsWith("CC0") ? 2 : 1).ThenByDescending(g => g.Count()))
            {
                var free = lic.Key.StartsWith("CC0"); s.AppendLine("# " + lic.Key); var (link, notice) = Terms(lic.Key); if (link != null) s.AppendLine(link); else Debug.LogWarning("[HS] no link for the licence " + lic.Key); if (notice != null) s.AppendLine(notice); foreach (var d in lic) if (notice != null && !notice.Contains(G(d, "author", "?"))) Debug.LogError($"[HS] the {lic.Key} notice does not name {G(d, "author", "?")}: give {G(d, "title")} its own");
                foreach (var a in lic.GroupBy(d => G(d, "author", "Unknown")).OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
                {
                    s.AppendLine("@ " + a.Key); if (free) { s.AppendLine(string.Join(", ", a.Select(d => G(d, "title").Replace('_', ' ')).Distinct().OrderBy(x => x, StringComparer.OrdinalIgnoreCase))); continue; } // given away without conditions: thanks, but no list of links
                    foreach (var d in a.OrderBy(d => G(d, "title"))) { var made = G(d, "changes", lic.Key.StartsWith("CC BY") ? "modified for this game" : ""); s.AppendLine($"{G(d, "title")}    {(made.Length > 0 ? "(" + made.TrimEnd('.') + ")    " : "")}{G(d, "url")}"); }
                }
            }
            var text = s.ToString(); if (File.Exists(Out) && File.ReadAllText(Out) == text) return; File.WriteAllText(Out, text); AssetDatabase.ImportAsset(Out); Debug.Log($"[HS] credits: {all.Count} works by {all.Select(d => G(d, "author")).Distinct().Count()} authors"); if (all.Any(d => G(d, "author") == "" || G(d, "license") == "")) Debug.LogWarning("[HS] some credits have no author or licence");
        }
    }
}
