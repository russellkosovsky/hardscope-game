using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace Hardscope.EditorTools
{
    /// <summary>
    /// Folder = cue: every clip in Audio/Clips/weapon/ak/fire/ becomes a variant of "weapon/ak/fire". Audio/Cues.txt says how each cue plays.
    /// Run "Hardscope/Audio/Build Sound Bank" after changing either.   python3 -I Tools/u.py method Hardscope.EditorTools.SoundBankBuilder.Build
    /// </summary>
    public class SoundBankBuilder : AssetPostprocessor
    {
        const string Root = "Assets/Game/Audio", Clips = Root + "/Clips/", Table = Root + "/Cues.txt", Asset = Root + "/Resources/SoundBank.asset";

        [MenuItem("Hardscope/Audio/Build Sound Bank")]
        public static void Build()
        {
            AssetDatabase.Refresh(); ProjectAudio(); var rows = Read(); var used = new HashSet<Row>(); var cues = new List<SoundCue>();
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { Clips.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, StringComparer.Ordinal).GroupBy(p => Path.GetDirectoryName(p).Replace('\\', '/').Substring(Clips.Length)).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                var row = rows.LastOrDefault(r => r.Pattern.IsMatch(g.Key)); if (row == null) { Debug.LogError($"[HS] FAIL {g.Key} has clips but no row in Cues.txt"); continue; }
                used.Add(row); var c = JsonUtility.FromJson<SoundCue>(JsonUtility.ToJson(row.Cue)); c.id = g.Key; c.clips = g.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray(); if (!string.IsNullOrEmpty(c.farCue)) c.farCue = c.farCue.Replace("*", g.Key.Contains('/') ? g.Key.Split('/')[1] : ""); cues.Add(c);
            }
            foreach (var r in rows.Where(r => !used.Contains(r))) Debug.Log("[HS] unused row " + r.Text);
            foreach (var c in cues.Where(c => !string.IsNullOrEmpty(c.farCue) && cues.All(o => o.id != c.farCue))) Debug.LogError($"[HS] FAIL {c.id} wants far cue {c.farCue}, which has no clips");
            Directory.CreateDirectory(Path.GetDirectoryName(Asset)); var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(Asset); if (!bank) { bank = ScriptableObject.CreateInstance<SoundBank>(); AssetDatabase.CreateAsset(bank, Asset); }
            bank.cues = cues.ToArray(); EditorUtility.SetDirty(bank); AssetDatabase.SaveAssets(); Debug.Log($"[HS] sound bank: {cues.Count} cues, {cues.Sum(c => c.clips.Length)} clips");
            foreach (var m in Missing(bank)) Debug.Log("[HS] missing " + m);
        }

        /// <summary>Cue ids from Core that have no clip.</summary>
        public static IEnumerable<string> Missing(SoundBank b) => typeof(Cues).GetFields().Concat(typeof(WhCues).GetFields()).Where(f => f.IsLiteral && f.FieldType == typeof(string) && f.Name != nameof(WhCues.Ambience)).Select(f => (string)f.GetRawConstantValue()).Where(id => id != Cues.MusicZombiesHigh && !b.Has(id));

        class Row { public Regex Pattern; public SoundCue Cue; public string Text; }
        static List<Row> Read()
        {
            var list = new List<Row>(); var n = 0;
            foreach (var raw in File.ReadAllLines(Table))
            {
                n++; var line = raw.Split('#')[0].Trim(); if (line.Length == 0) continue; var f = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries); if (f.Length < 11) throw new Exception($"Cues.txt line {n}: 11 columns needed");
                float F(int i) => f[i] == "-" ? 0f : float.Parse(f[i], CultureInfo.InvariantCulture);
                var c = new SoundCue { id = f[0], bus = (AudioBus)Enum.Parse(typeof(AudioBus), f[1], true), volume = F(2), volumeJitter = F(3), pitchJitter = F(4), near = F(5), far = F(6), priority = (int)F(7), max = (int)F(8), gap = F(9) / 1000f, reverb = F(10) };
                foreach (var x in f.Skip(11))
                    if (x == "loop") c.loop = true; else if (x == "delay") c.delay = true; else if (x == "clear") c.clear = true; else if (x.StartsWith("duck=")) c.duck = float.Parse(x.Substring(5), CultureInfo.InvariantCulture);
                    else if (x.StartsWith("order=")) c.inOrder = float.Parse(x.Substring(6), CultureInfo.InvariantCulture);
                    else if (x.StartsWith("far=")) { var m = Regex.Match(x, @"^far=(.+)@(\d+)-(\d+)$"); c.farCue = m.Groups[1].Value; c.farFrom = int.Parse(m.Groups[2].Value); c.farTo = int.Parse(m.Groups[3].Value); }
                    else throw new Exception($"Cues.txt line {n}: unknown option {x}");
                if (c.volume > 0) throw new Exception($"Cues.txt line {n}: volume cannot be above 0 dB, turn the others down");
                list.Add(new Row { Pattern = new Regex("^" + Regex.Escape(f[0]).Replace(@"\*", ".*") + "$"), Cue = c, Text = f[0] });
            }
            return list;
        }

        // Import settings by folder, set on first import so nothing is imported twice.
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Clips)) return; var a = (AudioImporter)assetImporter; var id = assetPath.Substring(Clips.Length); var s = a.defaultSampleSettings; var size = new FileInfo(assetPath).Length; a.loadInBackground = false; s.preloadAudioData = true; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            if (assetPath.EndsWith(".ogg")) { s.loadType = size > 900_000 ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = 0.75f; }
            else { s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = id.StartsWith("ui/") || id.Contains("/fire") && !id.Contains("_far") ? AudioCompressionFormat.PCM : AudioCompressionFormat.ADPCM; }
            a.defaultSampleSettings = s;
        }

        /// <summary>Low latency and enough real voices for the pool.</summary>
        static void ProjectAudio()
        {
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);
            void Set(string p, int v) { var x = so.FindProperty(p); if (x != null) x.intValue = v; else Debug.LogError("[HS] FAIL AudioManager has no " + p); }
            Set("m_DSPBufferSize", 256); Set("m_RequestedDSPBufferSize", 256); Set("m_RealVoiceCount", 80); Set("m_SampleRate", 48000); so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
