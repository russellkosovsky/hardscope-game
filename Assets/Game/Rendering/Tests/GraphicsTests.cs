using NUnit.Framework;

namespace Hardscope
{
    public class GraphicsTests
    {
        // GPU name as macOS reports it, video memory MB, system memory MB, expected tier
        // Never a tier whose dearest places run below 60 there.
        [TestCase("Apple M1", 5461, 8192, 0)] [TestCase("Apple M1", 10922, 16384, 0)] [TestCase("Apple M1 Pro", 10922, 16384, 1)] [TestCase("Apple M1 Max", 21845, 32768, 3)]
        [TestCase("Apple M2", 5461, 8192, 0)] [TestCase("Apple M3", 10922, 16384, 0)] [TestCase("Apple M2 Pro", 10922, 16384, 2)] [TestCase("Apple M3 Pro", 12288, 18432, 2)] [TestCase("Apple M3 Max", 27648, 36864, 3)] [TestCase("Apple M4", 10922, 16384, 1)] [TestCase("Apple M4", 5461, 8192, 1)] [TestCase("Apple M4 Pro", 16384, 24576, 3)] [TestCase("Apple M4 Max", 27648, 36864, 3)] [TestCase("Apple M2 Ultra", 49152, 65536, 3)] [TestCase("Apple M5", 10922, 16384, 1)] [TestCase("Apple M9 Pro", 16384, 24576, 3)]
        [TestCase("Intel(R) Iris(TM) Plus Graphics 655", 1536, 16384, 0)] [TestCase("Intel(R) UHD Graphics 630", 1536, 16384, 0)] [TestCase("AMD Radeon Pro 5300M", 4080, 16384, 0)] [TestCase("AMD Radeon Pro 5500M", 8176, 16384, 1)] [TestCase("AMD Radeon Pro 5700 XT", 16368, 32768, 2)] [TestCase("AMD Radeon Pro 555X", 4096, 16384, 0)] [TestCase("AMD Radeon R9 M370X", 2048, 16384, 0)]
        [TestCase(null, 0, 16384, 1)]
        public void PicksTier(string gpu, int video, int memory, int tier) => Assert.AreEqual(tier, GraphicsApplier.Detect(gpu, video, memory));

        [Test] public void RetinaRendersAtTheTierBudget() { var s = GraphicsApplier.Scale(2, 3456, 2234, 1f); Assert.AreEqual(2.3f, 3456 * s * 2234 * s / 1e6f, 0.05f); }
        [Test] public void SmallScreensRenderAtFullSize() => Assert.AreEqual(1f, GraphicsApplier.Scale(2, 1440, 900, 1f));
        [TestCase(0.016f, 2, 1f, 2, 1f)] [TestCase(0.0167f, 2, 1f, 2, 1f)] [TestCase(0.0182f, 2, 1f, 1, 1f)] [TestCase(0.030f, 2, 1f, 1, 1f)] [TestCase(0.030f, 1, 1f, 0, 1f)] [TestCase(0.030f, 0, 1f, 0, 0.75f)] [TestCase(0.030f, 0, 0.6f, 0, 0.6f)]
        public void StepsDownWhenBelowSixty(float frame, int tier, float scale, int toTier, float toScale) { var r = GraphicsApplier.After(frame, tier, scale); Assert.AreEqual(toTier, r.tier); Assert.AreEqual(toScale, r.scale, 1e-4f); }
        [Test] public void NeverBelowFortyPercent() => Assert.AreEqual(0.4f, GraphicsApplier.Scale(0, 6016, 3384, 0.5f));
    }
}
