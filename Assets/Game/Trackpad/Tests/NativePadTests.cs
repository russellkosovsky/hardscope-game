using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The plugin inside Unity: loads, finds the pad, starts and stops, and does not disturb anything. Needs a Mac with a trackpad; skipped elsewhere.</summary>
    public class NativePadTests
    {
        static NativePad Open() { var p = NativePad.Open(); if (p == null) Assert.Ignore("no plugin on this platform"); if (!p.Present) { p.Close(); Assert.Ignore("no trackpad attached"); } return p; }
        [Test] public void StructsMatchTheHeader() { Assert.AreEqual(48, System.Runtime.InteropServices.Marshal.SizeOf<Contact>()); Assert.AreEqual(504, System.Runtime.InteropServices.Marshal.SizeOf<TouchFrame>()); Assert.AreEqual(56, System.Runtime.InteropServices.Marshal.SizeOf<PadEvent>()); }
        [Test] public void OpensThePad() { var p = Open(); var i = p.Status; p.Close(); Debug.Log($"[HS] pad {i.Width} x {i.Height} mm, framework {i.FrameworkLoaded}, running {i.Running}, layout {i.StructVerified}, force {i.Force}, mouse {i.MouseAttached}"); Assert.AreEqual(1, i.FrameworkLoaded); Assert.AreEqual(1, i.Running); Assert.AreEqual(1, i.StructVerified); Assert.That(i.Width, Is.InRange(80f, 200f)); Assert.That(i.Height, Is.InRange(50f, 150f)); Assert.AreEqual(1, i.Monitor); }
        [Test] public void StartsAndStopsFortyTimes() { for (var n = 0; n < 40; n++) { var p = Open(); p.Rescan(); p.Close(); p.Close(); } var q = Open(); Assert.AreEqual(1, q.Status.Running); q.Close(); Assert.AreEqual(0, q.Status.Running); }
        [Test] public void ClockRuns() { var p = Open(); var a = p.Now; System.Threading.Thread.Sleep(20); Assert.That(p.Now - a, Is.InRange(0.015, 0.5)); p.Close(); }
        [Test] public void DrainingAllocatesNothing() { var p = Open(); var f = new TouchFrame[256]; var e = new PadEvent[1024]; p.Frames(TouchBackend.Multitouch, f); p.Events(e); var before = System.GC.GetAllocatedBytesForCurrentThread(); for (var i = 0; i < 100; i++) { p.Frames(TouchBackend.Multitouch, f); p.Events(e); _ = p.Focused; _ = p.MouseAttached; } var spent = System.GC.GetAllocatedBytesForCurrentThread() - before; p.Close(); Assert.Less(spent, 100); }
    }
}
