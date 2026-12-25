using NUnit.Framework;
using UnityEngine;

namespace Hardscope
{
    public class CoreTests
    {
        [Test] public void AFrameThatHangsDoesNotThrowTheGunAway([Values(3f, 6f, 8.5f, 12f)] float frequency, [Values(0.05f, 0.1f, 0.25f, 1f / 3f, 2f)] float frame)
        {
            var s = new Spring3 { Value = new Vector3(0.01f, 0, 0) }; var most = 0f;
            s.Step(Vector3.zero, frequency, 0.5f, frame); most = s.Value.magnitude; for (var i = 0; i < 120; i++) { s.Step(Vector3.zero, frequency, 0.5f, 1f / 60f); most = Mathf.Max(most, s.Value.magnitude); }
            Assert.Less(most, 0.0101f); Assert.Less(s.Value.magnitude, 0.0001f);
        }
        [Test] public void ALongFrameIsCutToATenthOfASecond() => Assert.AreEqual(0.1f, Time.maximumDeltaTime, 0.001f);
    }
}
