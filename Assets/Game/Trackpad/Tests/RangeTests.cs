using NUnit.Framework;

namespace Hardscope
{
    public class RangeTests
    {
        [Test] public void OneQuickscopeIsNotPlural() { Assert.AreEqual("0 quickscopes", PracticeDrill.Named(0)); Assert.AreEqual("1 quickscope", PracticeDrill.Named(1)); Assert.AreEqual("12 quickscopes", PracticeDrill.Named(12)); }
    }
}
