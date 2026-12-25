using System.Threading;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    /// <summary>The raw mouse path with a pretend mouse.</summary>
    public class RawMouseTests
    {
        float _x; int _events;
        int Take(out float x, out float y) { x = _x; y = 0f; var n = _events; _x = 0f; _events = 0; return n; }
        void Move(float counts) { _x += counts; _events++; }

        [SetUp] public void SetUp() { _x = 0f; _events = 0; RawMouse.Connect(Take); RawMouse.Read(Vector2.zero); }
        [TearDown] public void TearDown() => RawMouse.Connect(null);

        [Test] public void CountsArriveOnceAndReplaceTheSystemDelta()
        {
            Move(30); Move(12); Assert.AreEqual(42f, RawMouse.Read(new Vector2(99, 0)).x); Assert.AreEqual(0f, RawMouse.Read(new Vector2(99, 0)).x, "the system delta of the same movement is not added on top");
        }

        [Test] public void SilentPluginFallsBack() { Thread.Sleep(300); RawMouse.Read(Vector2.zero); Assert.AreEqual(7f, RawMouse.Read(new Vector2(7, 0)).x); }

        [Test] public void WhatTheMouseDidInMenusIsForgotten()
        {
            Move(5000); Thread.Sleep(300); Assert.AreEqual(0f, RawMouse.Read(Vector2.zero).x, "the first frame of a match"); Move(3); Assert.AreEqual(3f, RawMouse.Read(Vector2.zero).x, "and the next frame counts again");
        }

        [Test] public void NoPluginMeansSystemDeltas() { RawMouse.Connect(null); Assert.AreEqual(4f, RawMouse.Read(new Vector2(4, 0)).x); }
    }
}
