using NUnit.Framework;

[TestFixture]
public class ResourceFieldTests
{
    [Test]
    public void Set_ClampsToMax()
    {
        var f = new ResourceField(initial: 5, min: 0, max: 10);
        f.Set(15);
        Assert.AreEqual(10, f.Value);
    }

    [Test]
    public void Set_ClampsToMin()
    {
        var f = new ResourceField(initial: 5, min: 0, max: 10);
        f.Set(-3);
        Assert.AreEqual(0, f.Value);
    }

    [Test]
    public void Constructor_ClampsInitialValueToBounds()
    {
        var f = new ResourceField(initial: 999, min: 0, max: 10);
        Assert.AreEqual(10, f.Value);
    }

    [Test]
    public void Set_FiresOnChangedWithPrevAndCurr()
    {
        var f = new ResourceField(initial: 5, min: 0, max: 10);
        int observedPrev = -1, observedCurr = -1;
        f.OnChanged += (p, c) => { observedPrev = p; observedCurr = c; };

        f.Set(7);

        Assert.AreEqual(5, observedPrev);
        Assert.AreEqual(7, observedCurr);
    }

    [Test]
    public void Set_DoesNotFireOnChangedWhenValueUnchanged()
    {
        var f = new ResourceField(initial: 5, min: 0, max: 10);
        int callCount = 0;
        f.OnChanged += (p, c) => callCount++;

        f.Set(5);

        Assert.AreEqual(0, callCount);
    }

    [Test]
    public void Delta_AddsAmountToValue()
    {
        var f = new ResourceField(initial: 5, min: 0, max: 10);
        f.Delta(2);
        Assert.AreEqual(7, f.Value);
    }

    [Test]
    public void Delta_RespectsClamping()
    {
        var f = new ResourceField(initial: 5, min: 0, max: 10);
        f.Delta(-100);
        Assert.AreEqual(0, f.Value);
    }

    [Test]
    public void IsAuthoritative_FalsePredicate_BlocksSet()
    {
        var f = new ResourceField(initial: 5, min: 0, max: 10);
        f.IsAuthoritative = () => false;

        f.Set(7);

        Assert.AreEqual(5, f.Value);
    }

    [Test]
    public void IsAuthoritative_FalsePredicate_BlocksDelta()
    {
        var f = new ResourceField(initial: 5, min: 0, max: 10);
        f.IsAuthoritative = () => false;

        f.Delta(2);

        Assert.AreEqual(5, f.Value);
    }

    [Test]
    public void ApplyAuthoritativeDelta_BypassesAuthorityGate()
    {
        var f = new ResourceField(initial: 5, min: 0, max: 10);
        f.IsAuthoritative = () => false; // gameplay path is blocked

        f.ApplyAuthoritativeDelta(7); // network path still writes

        Assert.AreEqual(7, f.Value);
    }

    [Test]
    public void ApplyAuthoritativeDelta_FiresOnChanged()
    {
        var f = new ResourceField(initial: 5, min: 0, max: 10);
        int observedCurr = -1;
        f.OnChanged += (p, c) => observedCurr = c;

        f.ApplyAuthoritativeDelta(8);

        Assert.AreEqual(8, observedCurr);
    }

    [Test]
    public void SetMaxAndRefill_IncreasesMaxAndRefillsToNewMax()
    {
        var f = new ResourceField(initial: 5, min: 0, max: 10);
        f.SetMaxAndRefill(15);

        Assert.AreEqual(15, f.Max);
        Assert.AreEqual(15, f.Value);
    }
}
