using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The engine as the running game has it: installed by itself, fed from real frames, on the tape instead of the pad.</summary>
    public class HapticsPlay : Scenario
    {
        public override string Scene => "Practice_Range";
        sealed class PadInUse : ITrackpad
        {
            public WeaponDef Gun; public bool Available => true; public bool Active { get; set; } = true; public TrackpadScheme Scheme => TrackpadScheme.TwoFinger; public Vector2 ConsumeLook(in LookContext c) => Vector2.zero;
            public bool AimHeld => false; public bool FireHeld => false; public bool FirePressed => false; public bool ZoomToggled => false; public void Haptic(HapticKind kind) { } public WeaponDef Weapon => Gun;
        }
        readonly PadPulse[] _into = new PadPulse[512]; readonly List<PadPulse> _felt = new();
        void Read() { int n; while ((n = HapticsDriver.Tape.History(_into)) > 0) _felt.AddRange(_into.Take(n)); }
        List<PadPulse> Take() { Read(); var l = new List<PadPulse>(_felt); _felt.Clear(); return l; }

        public override IEnumerator Run(ScenarioRunner t)
        {
            t.Expect(Haptics.Current is { Available: true }, "the engine installs itself"); t.Expect(HapticsDriver.Pad == null && HapticsDriver.Tape != null, "an unattended run writes a tape and leaves the pad alone"); if (HapticsDriver.Tape == null) yield break;
            var before = Trackpad.Current; var pad = new PadInUse(); Trackpad.Current = pad; yield return new WaitForSeconds(0.5f); Take();
            foreach (var id in new[] { "p9", "carbine", "smg9", "lmg", "spx", "longbow", "reaper" })
            {
                var gun = WeaponCatalog.Get(id); if (!gun) { t.Fail("no " + id); continue; } pad.Gun = gun; var auto = gun.fireMode == FireMode.Auto; var rounds = auto ? 12 : 2; var start = Time.timeAsDouble; var gap = auto ? gun.ShotInterval : 0.6f;
                for (var fired = 0; fired < rounds;) { if (Time.timeAsDouble - start >= fired * gap) { fired++; Haptics.Play(auto ? HapticKind.Shot : HapticKind.ShotHeavy, 0.8f, gun); } yield return null; }
                yield return new WaitForSeconds(0.6f); var p = Take(); var blows = p.Where(x => x.Rank == 5).ToList(); t.Expect(blows.Count == rounds, $"{id}: {blows.Count} of {rounds} rounds felt, {p.Count} pulses");
                if (blows.Count == rounds) { var worst = 0.0; for (var i = 1; i < rounds; i++) worst = System.Math.Max(worst, System.Math.Abs(blows[i].At - blows[i - 1].At - gap)); t.Expect(worst < 0.018, $"{id}: rhythm within a frame, {worst * 1000:0} ms off at most"); }
            }
            Haptics.Shake(RumbleLane.Blast, 1f, 1f); yield return new WaitForSeconds(0.3f); t.Expect(Take().Count > 5, "a shake is felt"); UiState.MenuOpen = true; yield return null; yield return null; Take(); yield return new WaitForSeconds(0.4f); t.Expect(Take().Count == 0, "a menu ends it");
            Haptics.Play(HapticKind.UiClick); yield return new WaitForSeconds(0.1f); t.Expect(Take().Count == 1, "the menu's own click is felt"); UiState.MenuOpen = false; yield return null;
            Haptics.Shake(RumbleLane.Damage, 1f, 2f); yield return new WaitForSeconds(0.2f); pad.Active = false; yield return null; yield return null; Take(); yield return new WaitForSeconds(0.4f); t.Expect(Take().Count == 0, "silent when the pad is not in use");
            Trackpad.Current = before;
        }
    }
}
