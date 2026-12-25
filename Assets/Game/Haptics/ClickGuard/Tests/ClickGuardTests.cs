using System.IO;
using System.Threading;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The way from Unity to the helper. Silence is never asked for here: the guarantees are tested in Tools/native/clickguard.</summary>
    public class ClickGuardTests
    {
        [Test] public void TheHelperInsideTheBundleStartsAndAnswers()
        {
            if (Application.platform != RuntimePlatform.OSXEditor) Assert.Ignore("Mac only");
            var folder = Path.Combine(Path.GetTempPath(), "clickguard-" + System.Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
            try
            {
                Assert.AreEqual(1, ClickGuard.cg_start(folder)); var state = ClickGuard.Starting;
                for (var i = 0; i < 800 && state == ClickGuard.Starting; i++) { Thread.Sleep(10); state = ClickGuard.cg_want(0); }
                Debug.Log("[HS] click guard helper says " + state);
                Assert.That(state, Is.EqualTo(ClickGuard.Normal).Or.EqualTo(ClickGuard.Never)); // never: a Mac without a Force Touch pad
                Assert.IsTrue(File.Exists(Path.Combine(folder, "clickguard.lock")), "the helper did not run"); Assert.IsFalse(File.Exists(Path.Combine(folder, "trackpad-click-is-off.txt")));
            }
            finally { ClickGuard.cg_stop(); Thread.Sleep(300); Directory.Delete(folder, true); }
        }
        [Test] public void NothingHappensInTheEditor() { var g = new ClickGuard(); g.Want(true); g.Tick(); Assert.IsFalse(g.Supported); Assert.IsFalse(g.Silenced); g.GiveBack(); g.Stop(); }
    }
}
