using NUnit.Framework;

[TestFixture]
public class NetworkSessionTests
{
    [Test]
    public void TeamForDuelID_AssignsByConvention()
    {
        // DuelID/team convention locked in plan:
        //   team 0 = DuelIDs 0,1   (host's pair)
        //   team 1 = DuelIDs 2,3   (guest's pair)
        Assert.AreEqual(0, NetworkSession.TeamForDuelID(0));
        Assert.AreEqual(0, NetworkSession.TeamForDuelID(1));
        Assert.AreEqual(1, NetworkSession.TeamForDuelID(2));
        Assert.AreEqual(1, NetworkSession.TeamForDuelID(3));
    }
}
