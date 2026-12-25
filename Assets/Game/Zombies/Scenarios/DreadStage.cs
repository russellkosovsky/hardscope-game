using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hardscope
{
    /// <summary>What the dread scenarios share: pieces out of a bundle (-hsDread file, made by DreadBuilder.Bundle) put into the rooms of the finished game, a quiet house, and strips of pictures.</summary>
    public abstract class DreadStage : Scenario
    {
        public override MatchConfig Config { get { Load(); return ZmKit.Match(ZmKit.WhiteHouse); } }
        protected const float Low = -1.2f, Up = 5.4f, Deep = -5.6f; protected static readonly Dictionary<string, GameObject> Pieces = new(); protected ScenarioRunner T; protected ZombiesMode M; protected ZmTestHero H; protected ZmDread D; protected Camera Eye;

        static void Load()
        {
            var file = ScenarioRunner.Arg("-hsDread"); if (file == null || Pieces.Count > 0) return; var b = File.Exists(file) ? AssetBundle.LoadFromFile(file) : null; if (!b) { Debug.LogError("[HS] -hsDread: cannot read " + file); return; }
            foreach (var g in b.LoadAllAssets<GameObject>()) Pieces[g.name.Replace("P_Dread_", "")] = g; DreadKit.Test = b.LoadAllAssets<DreadKit>().FirstOrDefault(); Debug.Log($"[HS] {Pieces.Count} dread pieces from {Path.GetFileName(file)}");
        }
        protected GameObject Put(string name, float x, float y, float z, float yaw = 0, float scale = 1, float tall = 0)
        {
            if (!Pieces.TryGetValue(name, out var p)) { T.Fail("no piece " + name); return null; } var g = Object.Instantiate(p, new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0)); g.name = name; g.transform.localScale = new Vector3(scale, tall > 0 ? tall : scale, scale); if (g.TryGetComponent<DreadPiece>(out var d)) d.CurrentFrom = 0f; return g;
        }
        protected IEnumerator Quiet()
        {
            yield return T.Until(() => ZmKit.Mode && ZmKit.Mode.Phase == MatchPhase.Playing, 25, "mode running"); M = ZmKit.Mode; H = ZmKit.Hero; H.Invulnerable = true; H.Fight = false; Eye = Local.View; Eye.GetUniversalAdditionalCameraData().renderPostProcessing = true; ZmDread.Asleep = true; ZmBosses.Quiet = true; M.Undead.Hold = true; M.Undead.ClearAll(); M.Undead.Pending = 1; yield return null; D = ZmDread.Current; T.Expect(D, "the director is here"); if (ScenarioRunner.Arg("-hsPower", "0") == "1") { M.TurnPowerOn(); yield return new WaitForSeconds(9f); }
        }
        protected void Stand(float x, float y, float z, float yaw, float pitch = 0) { H.Teleport(new Vector3(x, y, z), yaw); H.Aim(H.EyePosition + Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * 5f); }
        protected IEnumerator Strip(string name, int frames, float gap) { for (var i = 0; i < frames; i++) { T.Shot($"{name}_{i:00}", Eye, 640, 414); yield return new WaitForSeconds(gap); } }
        protected static bool Wants(string name) { var o = ScenarioRunner.Arg("-hsOnly"); return string.IsNullOrEmpty(o) || System.Array.IndexOf(o.Split(','), name) >= 0; }
    }
}
