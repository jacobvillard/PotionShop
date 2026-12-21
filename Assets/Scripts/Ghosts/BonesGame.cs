using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Bones, the ghosts' dice game. Everyone starts with two bones. In turn, each player throws one more or stands.
/// Going over thirteen breaks your hand. The highest hand that did not break wins. The ghosts throw first, so the
/// person can see what they have to beat, and a tie the person is part of goes to them: the living win ties.
/// A tie between ghosts alone wins nothing.
/// </summary>
public sealed class BonesGame
{
    public const int Target = 13, Sides = 6;

    public sealed class Player
    {
        public readonly string Name;
        /// <summary>A ghost keeps throwing while its total is below this. Zero for the person at the table.</summary>
        public readonly int StandsAt;
        public readonly List<int> Bones = new List<int>();
        public bool Standing;

        public Player(string name, int standsAt)
        {
            Name = name;
            StandsAt = standsAt;
        }

        public int Total => Bones.Sum();
        public bool Broke => Total > Target;
        public bool Done => Standing || Broke || Total == Target;
        public bool IsPerson => StandsAt == 0;
    }

    private readonly Func<int> roll;

    public IReadOnlyList<Player> Players { get; }
    public int Turn { get; private set; }
    public bool Over => Turn >= Players.Count;
    public Player Current => Over ? null : Players[Turn];

    /// <param name="ghosts">Each ghost's name and the total it stands at.</param>
    /// <param name="roll">Returns one bone, from 1 to 6. Tests pass their own.</param>
    public BonesGame(IEnumerable<(string Name, int StandsAt)> ghosts, Func<int> roll)
    {
        this.roll = roll;
        // The person throws last, after seeing every ghost's hand.
        Players = ghosts.Select(ghost => new Player(ghost.Name, ghost.StandsAt)).Concat(new[] { new Player("You", 0) }).ToArray();
        foreach (Player player in Players)
        {
            player.Bones.Add(roll());
            player.Bones.Add(roll());
        }
        SkipFinished();
    }

    /// <summary>The current player throws one more bone. Returns the bone.</summary>
    public int Throw()
    {
        if (Over) throw new InvalidOperationException("The round is over.");
        int bone = roll();
        Current.Bones.Add(bone);
        SkipFinished();
        return bone;
    }

    /// <summary>The current player keeps what they have.</summary>
    public void Stand()
    {
        if (Over) throw new InvalidOperationException("The round is over.");
        Current.Standing = true;
        SkipFinished();
    }

    /// <summary>What a ghost does on its turn: true to throw.</summary>
    public bool GhostWantsToThrow() => Current != null && !Current.IsPerson && Current.Total < Current.StandsAt;

    public Player Person => Players[Players.Count - 1];

    /// <summary>The highest hand that did not break. Null when nobody is left, or when only ghosts tie at the top.</summary>
    public Player Winner
    {
        get
        {
            if (!Over) return null;
            Player[] alive = Players.Where(player => !player.Broke).ToArray();
            if (alive.Length == 0) return null;
            int best = alive.Max(player => player.Total);
            Player[] top = alive.Where(player => player.Total == best).ToArray();
            if (top.Contains(Person)) return Person;
            return top.Length == 1 ? top[0] : null;
        }
    }

    private void SkipFinished()
    {
        while (!Over && Current.Done) Turn++;
    }
}
