using System;
using NUnit.Framework;
using UnityEngine;

public class NetworkProtocolTests
{
    [TestCase(0, 0)]
    [TestCase(1, 0)]
    [TestCase(2, 1)]
    [TestCase(3, 1)]
    [TestCase(-1, -1)]
    [TestCase(4, -1)]
    [TestCase(int.MaxValue, -1)]
    public void TeamForDuelID_MapsOnlyTheFourMatchHeroes(int duelID, int expectedTeam)
    {
        Assert.That(NetworkProtocol.TeamForDuelID(duelID), Is.EqualTo(expectedTeam));
        Assert.That(NetworkSession.TeamForDuelID(duelID), Is.EqualTo(expectedTeam));
    }

    [TestCase(0, 0, true)]
    [TestCase(0, 1, true)]
    [TestCase(0, 2, false)]
    [TestCase(1, 2, true)]
    [TestCase(1, 3, true)]
    [TestCase(1, 1, false)]
    [TestCase(-1, 0, false)]
    [TestCase(2, 3, false)]
    public void TeamOwnership_IsExclusive(int team, int duelID, bool expected)
    {
        Assert.That(NetworkProtocol.TeamOwnsDuelID(team, duelID), Is.EqualTo(expected));
    }

    [Test]
    public void TwoPlayers_CanOwnEveryAlternatingTurnWithoutOverlap()
    {
        int[] twoRounds = { 0, 2, 1, 3, 0, 2, 1, 3 };
        for (int i = 0; i < twoRounds.Length; i++)
        {
            int active = twoRounds[i];
            int owner = NetworkProtocol.TeamForDuelID(active);
            Assert.That(NetworkProtocol.TeamOwnsDuelID(owner, active), Is.True);
            Assert.That(NetworkProtocol.TeamOwnsDuelID(1 - owner, active), Is.False);
        }
    }

    [TestCase(ActionKind.Move)]
    [TestCase(ActionKind.Sprint)]
    [TestCase(ActionKind.Jump)]
    [TestCase(ActionKind.JumpMove)]
    [TestCase(ActionKind.JumpSprint)]
    [TestCase(ActionKind.Save)]
    [TestCase(ActionKind.BasicAttack)]
    public void SupportedAction_IsAcceptedForItsDeclaredHero(ActionKind kind)
    {
        ActionPayload payload = ActionPayload.Empty(kind, 2);
        Assert.That(NetworkProtocol.TryValidateTurn(2, new[] { payload }, out string error), Is.True, error);
    }

    [Test]
    public void Turn_IsRejectedWhenAnyActionImpersonatesAnotherHero()
    {
        ActionPayload owned = ActionPayload.Empty(ActionKind.Save, 2);
        ActionPayload injected = ActionPayload.Empty(ActionKind.Move, 0);
        Assert.That(NetworkProtocol.TryValidateTurn(2, new[] { owned, injected }, out string error), Is.False);
        StringAssert.Contains("belongs to hero 0", error);
    }

    [TestCase(-1)]
    [TestCase(4)]
    public void Turn_IsRejectedForOutOfMatchHero(int duelID)
    {
        Assert.That(NetworkProtocol.TryValidateTurn(duelID,
            new[] { ActionPayload.Empty(ActionKind.Save, duelID) }, out _), Is.False);
    }

    [Test]
    public void Turn_IsRejectedWhenEmptyOrOverActionBudget()
    {
        Assert.That(NetworkProtocol.TryValidateTurn(0, Array.Empty<ActionPayload>(), out _), Is.False);
        var tooMany = new ActionPayload[NetworkProtocol.MaxActionsPerTurn + 1];
        for (int i = 0; i < tooMany.Length; i++) tooMany[i] = ActionPayload.Empty(ActionKind.Save, 0);
        Assert.That(NetworkProtocol.TryValidateTurn(0, tooMany, out _), Is.False);
    }

    [Test]
    public void Turn_IsRejectedForUnknownActionOrOversizedPath()
    {
        Assert.That(NetworkProtocol.TryValidateTurn(0,
            new[] { ActionPayload.Empty(ActionKind.Unknown, 0) }, out _), Is.False);

        ActionPayload oversized = ActionPayload.Empty(ActionKind.Move, 0);
        oversized.path = new Vector2Int[NetworkProtocol.MaxPathSpaces + 1];
        Assert.That(NetworkProtocol.TryValidateTurn(0, new[] { oversized }, out _), Is.False);
    }

    [Test]
    public void UnsupportedSkillPayload_IsRejectedInsteadOfSilentlyDroppingTheAction()
    {
        Assert.That(NetworkProtocol.TryValidateTurn(0,
            new[] { ActionPayload.Empty(ActionKind.Skill, 0) }, out string error), Is.False);
        StringAssert.Contains("unsupported kind", error);
    }

    [TestCase(0, -1, -1, true)]
    [TestCase(2, 13, 0, true)]
    [TestCase(2, 13, -1, false)]
    [TestCase(-1, -1, -1, false)]
    [TestCase(4, -1, -1, false)]
    [TestCase(1, -2, 0, false)]
    public void ReactionPayload_RequiresARealHeroAndHitForSelections(
        int hero, int reaction, int hit, bool expected)
    {
        Assert.That(NetworkProtocol.TryValidateReaction(hero, reaction, hit, out _), Is.EqualTo(expected));
    }
}
