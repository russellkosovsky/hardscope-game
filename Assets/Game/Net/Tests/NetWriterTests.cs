using System;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    public class NetWriterTests
    {
        static NetReader Back(NetWriter w) => new NetReader().Set(w.Buffer, 0, w.Length);

        [Test] public void WhatIsWrittenIsRead()
        {
            var v = new Vector3(1.5f, -200.25f, 1e6f);
            var w = new NetWriter().Byte(200).Bool(true).UShort(65535).Short(-1234).Int(int.MinValue).Long(-5L << 40).Float(-0.1f).Double(Math.PI).Vector(v).Text("Zoë 🎯").LongText(new string('x', 3000)).Text(null).Unit(1f).Byte(7);
            var r = Back(w);
            Assert.AreEqual(200, r.Byte()); Assert.IsTrue(r.Bool()); Assert.AreEqual(65535, r.UShort()); Assert.AreEqual(-1234, r.Short()); Assert.AreEqual(int.MinValue, r.Int()); Assert.AreEqual(-5L << 40, r.Long());
            Assert.AreEqual(-0.1f, r.Float()); Assert.AreEqual(Math.PI, r.Double()); Assert.AreEqual(v, r.Vector()); Assert.AreEqual("Zoë 🎯", r.Text()); Assert.AreEqual(3000, r.LongText().Length); Assert.AreEqual("", r.Text()); Assert.AreEqual(1f, r.Unit()); Assert.AreEqual(7, r.Byte());
            Assert.AreEqual(0, r.Left); Assert.IsFalse(r.Bad); Assert.AreEqual(0, r.Byte()); Assert.IsTrue(r.Bad);
        }

        [Test] public void PlacesAndDirectionsAreExactEnough()
        {
            var dice = new System.Random(3); float R(float m) => (float)(dice.NextDouble() * 2 - 1) * m;
            for (var i = 0; i < 2000; i++)
            {
                var p = new Vector3(R(64), R(64), R(64)); var d = new Vector3(R(1), R(1), R(1)).normalized; var r = Back(new NetWriter().Place(p).Direction(d));
                Assert.Less((r.Place() - p).magnitude, 0.002f); var e = r.Direction(); Assert.Less((e - d).magnitude, 0.0002f); Assert.AreEqual(1f, e.magnitude, 1e-4f);
            }
            var far = Back(new NetWriter().Place(new Vector3(500, -500, 0))).Place(); Assert.AreEqual(64f, far.x, 0.01f); Assert.AreEqual(-64f, far.y, 0.01f);
        }

        [Test] public void LongNamesAreCutBetweenLetters()
        {
            var s = Back(new NetWriter().Text(new string('é', 200))).Text(); Assert.AreEqual(new string('é', 127), s); Assert.LessOrEqual(Encoding.UTF8.GetByteCount(s), 255);
        }

        [Test] public void RubbishIsBadButNeverThrows()
        {
            var dice = new System.Random(9); var b = new byte[64]; var r = new NetReader();
            for (var i = 0; i < 20000; i++)
            {
                dice.NextBytes(b); r.Set(b, dice.Next(8), dice.Next(56));
                for (var k = 0; k < 20; k++)
                    switch (dice.Next(9))
                    {
                        case 0: r.Text(); break; case 1: r.LongText(); break; case 2: r.Int(); break; case 3: r.Long(); break; case 4: r.UShort(); break; case 5: r.Place(); break;
                        case 6: var v = r.Vector(); Assert.IsFalse(float.IsNaN(v.x + v.y + v.z)); break; case 7: Assert.AreEqual(1f, r.Direction().magnitude, 1e-3f); break; case 8: Assert.IsFalse(double.IsNaN(r.Double())); break;
                    }
                Assert.GreaterOrEqual(r.Left, 0);
            }
            var nan = Back(new NetWriter().Float(float.NaN).Float(1f)); Assert.AreEqual(0f, nan.Float()); Assert.IsTrue(nan.Bad);
        }
    }
}
