using NUnit.Framework;

[TestFixture]
public class FocusEconomyTests
{
    [Test]
    public void CostOf_DeftHit_IsTwo()
    {
        Assert.AreEqual(2, FocusEconomy.CostOf(isDeft: true));
    }

    [Test]
    public void CostOf_NormalHit_IsOne()
    {
        Assert.AreEqual(1, FocusEconomy.CostOf(isDeft: false));
    }

    [Test]
    public void CostOf_NullHitBit_IsOne()
    {
        Assert.AreEqual(1, FocusEconomy.CostOf((IHitBit)null));
    }

    [Test]
    public void Available_ReadsTheCorrectPool()
    {
        var fake = new FakeReactor { BlockFocus = 7, DodgeFocus = 3, ParryFocus = 5 };

        Assert.AreEqual(7, FocusEconomy.Available(fake, FocusType.Block));
        Assert.AreEqual(3, FocusEconomy.Available(fake, FocusType.Dodge));
        Assert.AreEqual(5, FocusEconomy.Available(fake, FocusType.Parry));
    }

    [Test]
    public void Available_NullReactor_IsZero()
    {
        Assert.AreEqual(0, FocusEconomy.Available(null, FocusType.Block));
    }

    [Test]
    public void CanAfford_TrueWhenPoolMeetsCost()
    {
        var fake = new FakeReactor { BlockFocus = 2 };
        Assert.IsTrue(FocusEconomy.CanAfford(fake, FocusType.Block, 2));
        Assert.IsTrue(FocusEconomy.CanAfford(fake, FocusType.Block, 1));
    }

    [Test]
    public void CanAfford_FalseWhenPoolBelowCost()
    {
        var fake = new FakeReactor { BlockFocus = 1 };
        Assert.IsFalse(FocusEconomy.CanAfford(fake, FocusType.Block, 2));
    }

    [Test]
    public void TryCharge_ChargesPoolOnSuccess()
    {
        var fake = new FakeReactor { BlockFocus = 3 };
        bool charged = FocusEconomy.TryCharge(fake, FocusType.Block, 2);

        Assert.IsTrue(charged);
        Assert.AreEqual(FocusType.Block, fake.LastConsumedType);
        Assert.AreEqual(2, fake.LastConsumedCost);
    }

    [Test]
    public void TryCharge_DoesNothingOnFailure()
    {
        var fake = new FakeReactor { BlockFocus = 1 };
        bool charged = FocusEconomy.TryCharge(fake, FocusType.Block, 2);

        Assert.IsFalse(charged);
        Assert.AreEqual(0, fake.ConsumeCallCount, "ConsumeFocus should not have been called");
    }

    [Test]
    public void TryChargeForHit_DeftHitChargesTwo()
    {
        var fake = new FakeReactor { ParryFocus = 5 };
        var hit = new FakeHit { IsDeft = true };

        bool charged = FocusEconomy.TryChargeForHit(fake, FocusType.Parry, hit);

        Assert.IsTrue(charged);
        Assert.AreEqual(2, fake.LastConsumedCost);
    }

    [Test]
    public void TryChargeForHit_NormalHitChargesOne()
    {
        var fake = new FakeReactor { ParryFocus = 5 };
        var hit = new FakeHit { IsDeft = false };

        bool charged = FocusEconomy.TryChargeForHit(fake, FocusType.Parry, hit);

        Assert.IsTrue(charged);
        Assert.AreEqual(1, fake.LastConsumedCost);
    }

    // ---- fakes ----

    private class FakeReactor : IFocusReactor
    {
        public int BlockFocus { get; set; }
        public int DodgeFocus { get; set; }
        public int ParryFocus { get; set; }
        public FocusType LastConsumedType;
        public int LastConsumedCost;
        public int ConsumeCallCount;

        public void ConsumeFocus(FocusType type, int cost)
        {
            LastConsumedType = type;
            LastConsumedCost = cost;
            ConsumeCallCount++;
            switch (type)
            {
                case FocusType.Block: BlockFocus -= cost; break;
                case FocusType.Dodge: DodgeFocus -= cost; break;
                case FocusType.Parry: ParryFocus -= cost; break;
            }
        }
    }

    // Minimal IHitBit fake. CostOf only reads IsDeft, so the rest can throw if
    // anything else is unexpectedly invoked — that itself is a useful test
    // signal (catches accidental coupling).
    private class FakeHit : IHitBit
    {
        public bool IsDeft { get; set; }

        public ICharacter Actor => throw new System.NotImplementedException();
        public float Damage => throw new System.NotImplementedException();
        public float NegationPen => throw new System.NotImplementedException();
        public float TrueStrike => throw new System.NotImplementedException();
        public float DamageBonus => throw new System.NotImplementedException();
#pragma warning disable CS0067
        public event System.Action<IReaction> OnReactToHit;
#pragma warning restore CS0067
        public void SetReaction(IReaction r) { }
        public void Resolve(out string info) { info = ""; }
    }
}
