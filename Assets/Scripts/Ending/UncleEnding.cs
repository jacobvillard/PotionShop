using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// The end of the game as saved state. Once every formula in the Potiondex is brewed, the honey cupboard moves and
/// the door to Alderwick's hidden study can be opened. Each story's last visit leaves a keepsake. With all three on
/// the rim, his cauldron brews Liquid Fate, the forty-third potion, and drinking it lets the player pick a destiny.
/// </summary>
public static class UncleEnding
{
    public const string FateRecipe = "Liquid Fate";

    public sealed class Keepsake
    {
        public string Id, Name, From;
    }

    public sealed class Destiny
    {
        public string Id, Title, Choice, Epilogue;
    }

    /// <summary>The three things the uncle left with friends. Each story's last visit returns one.</summary>
    public static readonly Keepsake[] Keepsakes =
    {
        new Keepsake { Id = "bottle", Name = "the first bottle Alderwick ever sold", From = "Ser Aldrice" },
        new Keepsake { Id = "notebook", Name = "the last page of Alderwick's notebook", From = "Wynne Ashgrove" },
        new Keepsake { Id = "lamp", Name = "the lamp that never went out", From = "Pip Fennick" },
    };

    /// <summary>The papers in the study, in the order they make sense.</summary>
    public static readonly (string Title, string Text)[] Notes =
    {
        ("ON THE DESK",
            "<i>Liquid Fate. Attempt three hundred and twelve.</i>\n\n" +
            "Every potion I know changes a body. Quicker legs, warmer hands, a bigger nose for a bet. This one is meant to change a road.\n\n" +
            "Starbloom for the sky you can't reach. Moonflower for the nights. Sunpetal for the mornings. That much I am sure of. " +
            "It still won't take. It sits in the cauldron like cold soup and looks at me.\n\n" +
            "Something is missing. It has been missing for thirty years. I have tried every root in the valley."),
        ("PINNED TO THE BOARD",
            "<i>A list, crossed out and written again many times.</i>\n\n" +
            "1. Brew everything I know first. A fate can only be as wide as the person holding the spoon.\n" +
            "2. Something kept.\n" +
            "3. Something finished.\n" +
            "4. Something that waited.\n\n" +
            "<i>Underneath, in newer ink:</i> It isn't an ingredient. It's people. Of course it's people. I've spent thirty years in a cellar."),
        ("A LETTER, SEALED WITH HONEY",
            "<i>To whoever moved the cupboard,</i>\n\n" +
            "If you are reading this, you brewed everything I knew, and probably some things I didn't. Well done. I'm a little jealous.\n\n" +
            "I got Liquid Fate to work once, the night I left. I only had enough for a sip, and I followed the first thread I saw to make sure it held. " +
            "It held. I just couldn't find my way back along it.\n\n" +
            "I gave three things to three friends before I went: a bottle to a boy who wanted courage, a page to a girl who apologises to doors, " +
            "and a lamp to someone who has opinions about lamps. When they bring them back, set them on the rim of my cauldron.\n\n" +
            "Then brew it, and choose better than I did. Or choose me. I wouldn't mind.\n\n" +
            "<i>Your uncle, Alderwick</i>\n<i>P.S. The will was a bit dramatic. Sorry about the will.</i>"),
    };

    public static string NotesText() => string.Join("\n\n", Notes.Select(note => $"<b>{note.Title}</b>\n{note.Text}"));

    /// <summary>What a cauldron of Liquid Fate costs on top of the keepsakes, which stay on the rim.</summary>
    public static readonly (string Species, int Amount)[] Ingredients =
    {
        ("starbloom", 1), ("moonflower", 1), ("sunpetal", 1),
    };

    public static readonly Destiny[] Destinies =
    {
        new Destiny
        {
            Id = "home", Title = "Bring Alderwick home", Choice = "Pull the thread with his name on it.",
            Epilogue = "Somewhere a door that is not that door opens, and an old man steps out of it brushing honey off his sleeve. " +
                "He will be in for a potion now and then. He insists on paying, and he never has the right change."
        },
        new Destiny
        {
            Id = "rest", Title = "Let the round table rest", Choice = "Deal the ghosts one last hand and let them win it.",
            Epilogue = "Old Maud, Captain Pike and the Widow Crane play one last game of Bones, and for once all three of them win. " +
                "They leave their pouches on the table. The chairs are just chairs now."
        },
        new Destiny
        {
            Id = "luck", Title = "Keep the shop's luck", Choice = "Tie the shop's thread in a bow and leave it be.",
            Epilogue = "Nothing seems to change. Then every customer who walks in finds a little extra in their pocket, " +
                "and leaves it on your counter. It keeps happening."
        },
    };

    private const string RevealedKey = "Ending.Revealed";
    private const string OpenedKey = "Ending.StudyOpened";
    private const string NotesKey = "Ending.NotesRead";
    private const string BrewedKey = "Ending.FateBrewed";
    private const string FateKey = "Ending.Fate";
    private const string CreditsKey = "Ending.Credits";
    private const string KeepsakePrefix = "Ending.Keepsake.";

    internal static IEnumerable<string> SaveKeys =>
        new[] { RevealedKey, OpenedKey, NotesKey, BrewedKey, FateKey, CreditsKey }.Concat(Keepsakes.Select(item => KeepsakePrefix + item.Id));

    /// <summary>True once every formula in the Potiondex has been brewed at least once.</summary>
    public static bool BrewedEverything => PotiondexGraph.All.All(entry => PotiondexProgress.HasBrewed(entry.Recipe));

    /// <summary>The cupboard has moved and the study door can be opened.</summary>
    public static bool IsRevealed => PlayerPrefs.GetInt(RevealedKey) == 1;

    /// <summary>The cupboard swing has been seen, so it stays to one side.</summary>
    public static bool HasOpenedStudy => PlayerPrefs.GetInt(OpenedKey) == 1;

    public static bool HasReadNotes => PlayerPrefs.GetInt(NotesKey) == 1;
    public static int TimesBrewed => PlayerPrefs.GetInt(BrewedKey);
    public static bool HasSeenCredits => PlayerPrefs.GetInt(CreditsKey) == 1;
    public static string Fate => PlayerPrefs.GetString(FateKey);
    public static Destiny ChosenDestiny => Destinies.FirstOrDefault(destiny => destiny.Id == Fate);

    public static bool Has(string keepsake) => PlayerPrefs.GetInt(KeepsakePrefix + keepsake) == 1;
    public static bool HasAllKeepsakes => Keepsakes.All(item => Has(item.Id));
    public static Keepsake FindKeepsake(string id) => Keepsakes.FirstOrDefault(item => item.Id == id);

    /// <summary>Marks the study as found. Returns true the first time.</summary>
    public static bool Reveal()
    {
        if (IsRevealed) return false;
        Set(RevealedKey);
        PlaytestLog.Event("Ending", "The honey cupboard moved");
        return true;
    }

    public static void MarkStudyOpened() => Set(OpenedKey);
    public static void MarkNotesRead() => Set(NotesKey);

    public static void Give(string keepsake)
    {
        if (FindKeepsake(keepsake) == null || Has(keepsake)) return;
        Set(KeepsakePrefix + keepsake);
        PlaytestLog.Event("Ending", $"Keepsake: {keepsake}");
    }

    public static bool CanBrew => HasAllKeepsakes && Ingredients.All(item => ShopProgress.RareStock(item.Species) >= item.Amount);

    /// <summary>Takes the ingredients for one bottle of Liquid Fate.</summary>
    public static bool Brew()
    {
        if (!CanBrew) return false;
        foreach ((string species, int amount) in Ingredients) ShopProgress.ChangeRareStock(species, -amount);
        PlayerPrefs.SetInt(BrewedKey, TimesBrewed + 1);
        PlayerPrefs.Save();
        PlaytestLog.Event("Ending", "Brewed Liquid Fate");
        return true;
    }

    /// <summary>Saves the destiny the player picked and applies the parts that happen at once.</summary>
    public static void Choose(string destiny)
    {
        if (Destinies.All(candidate => candidate.Id != destiny)) return;
        PlayerPrefs.SetString(FateKey, destiny);
        PlayerPrefs.Save();
        PlaytestLog.Event("Ending", $"Destiny: {destiny}");
        if (destiny == "rest") GhostTable.Instance?.LayToRest();
    }

    public static void MarkCreditsSeen() => Set(CreditsKey);

    private static void Set(string key)
    {
        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();
    }
}
