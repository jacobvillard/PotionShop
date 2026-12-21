using System.Collections.Generic;
using NUnit.Framework;

public sealed class BonesGameTests
{
    private static BonesGame Game(params int[] bones)
    {
        var queue = new Queue<int>(bones);
        return new BonesGame(new[] { ("Maud", 10), ("Pike", 12) }, () => queue.Dequeue());
    }

    [Test]
    public void GhostsThrowFirstAndThePersonLast()
    {
        BonesGame game = Game(3, 4, 6, 6, 2, 2);
        Assert.AreEqual("Maud", game.Current.Name);
        Assert.AreEqual("You", game.Players[game.Players.Count - 1].Name);
    }

    [Test]
    public void GhostsThrowUntilTheirOwnMark()
    {
        // Maud has 5, throws a 6 and stops at 11. Pike already has twelve, so he stands.
        BonesGame game = Game(2, 3, 6, 6, 4, 4, 6);
        Assert.IsTrue(game.GhostWantsToThrow());
        game.Throw();
        Assert.AreEqual(11, game.Players[0].Total);
        Assert.IsFalse(game.GhostWantsToThrow());
        game.Stand();
        Assert.IsFalse(game.GhostWantsToThrow(), "Pike stands on twelve");
        game.Stand();
        Assert.IsTrue(game.Current.IsPerson);
    }

    [Test]
    public void ThePersonWinsTies()
    {
        BonesGame game = Game(5, 6, 5, 6, 5, 6);
        while (!game.Over) game.Stand();
        Assert.AreSame(game.Person, game.Winner);
    }

    [Test]
    public void GhostsTiedAtTheTopWinNothing()
    {
        BonesGame game = Game(6, 6, 6, 6, 1, 1);
        while (!game.Over) game.Stand();
        Assert.IsNull(game.Winner);
    }

    [Test]
    public void ABrokenHandNeverWins()
    {
        BonesGame game = Game(6, 6, 2, 2, 6, 6, 6);
        game.Stand();
        game.Stand();
        game.Throw();
        Assert.IsTrue(game.Person.Broke);
        Assert.AreEqual("Maud", game.Winner.Name);
    }
}
