using NUnit.Framework;

// Test-only Buff subclasses. They live in the test assembly and are picked up by
// BuffRegistry's reflection scan. Names are chosen to be alphabetically distinct
// so we can assert ordering without depending on production buff names.
public class TestBuffAardvark : Buff { }
public class TestBuffZebra : Buff { }

[TestFixture]
public class BuffRegistryTests
{
    [Test]
    public void GetID_ReturnsStableIDAcrossCalls()
    {
        int first = BuffRegistry.GetID(typeof(TestBuffAardvark));
        int second = BuffRegistry.GetID(typeof(TestBuffAardvark));
        Assert.AreNotEqual(-1, first, "test Buff subclass should be discovered");
        Assert.AreEqual(first, second);
    }

    [Test]
    public void GetID_OrdersAlphabeticallyByTypeName()
    {
        int aardvarkID = BuffRegistry.GetID(typeof(TestBuffAardvark));
        int zebraID = BuffRegistry.GetID(typeof(TestBuffZebra));
        Assert.Less(aardvarkID, zebraID, "Aardvark sorts before Zebra");
    }

    [Test]
    public void GetTypeAndGetID_AreInverses()
    {
        int id = BuffRegistry.GetID(typeof(TestBuffAardvark));
        Assert.AreEqual(typeof(TestBuffAardvark), BuffRegistry.GetType(id));
    }

    [Test]
    public void GetID_OfNonBuffType_ReturnsNegativeOne()
    {
        Assert.AreEqual(-1, BuffRegistry.GetID(typeof(string)));
    }

    [Test]
    public void GetType_OutOfRange_ReturnsNull()
    {
        Assert.IsNull(BuffRegistry.GetType(-1));
        Assert.IsNull(BuffRegistry.GetType(int.MaxValue));
    }
}
