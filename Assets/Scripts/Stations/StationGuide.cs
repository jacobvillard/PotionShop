using System;
using System.Collections.Generic;

/// <summary>What the player is taught about one station.</summary>
public sealed class StationInfo
{
    public string Id, Name, Purpose;
    public string[] Steps;
}

/// <summary>
/// Every station and how to use it. The first-use window and the Journal both read from here.
/// Pictures and clips are Resources/Stations/{Id}, recorded by Tools > Potion Shop > Record Station Clips.
/// </summary>
public static class StationGuide
{
    private const string LearnedPrefix = "Shop.Station.";

    public static readonly StationInfo[] All =
    {
        Station("sink", "Sink", "Fills a cauldron with water.",
            "Take an empty cauldron from under the sink.",
            "Hold it under the tap until it locks in place.",
            "Interact with the tap, then lift the cauldron out when the water stops.",
            "When the cupboard is empty, use the staff on the sink and it fills with cauldrons again."),
        Station("garden", "Flower pots", "Grows daisies and roses.",
            "Interact with a flower to pick its petals.",
            "Pick up the petals, or catch them on a tray.",
            "The plant grows back by itself after a while."),
        Station("drying", "Drying box", "Turns fresh petals into dried ones.",
            "Drop fresh petals or rare ingredients inside.",
            "Wait for the hourglass to finish.",
            "Pick them up again. They are darker when dried."),
        Station("mortar", "Mortar", "Grinds ingredients into dust.",
            "Drop three matching petals, or one rare ingredient, beside the mortar.",
            "Interact, then drag everything into the bowl.",
            "Draw circles with the mouse until it is ground.",
            "Pick up the bowl of dust and tip it into a cauldron."),
        Station("oven", "Oven", "Cooks petals and rare ingredients.",
            "Put the ingredients on a tray.",
            "Hold the tray in the oven mouth until the door closes.",
            "Interact for a timing check. Press any key in the green to finish sooner.",
            "Interact again to take the tray when it is done."),
        Station("tripod", "Tripod", "Boils a filled cauldron.",
            "Fill the cauldron first. An empty one will not boil.",
            "Set it on the stand over the flame.",
            "Wait until the hourglass goes away."),
        Station("extractor", "Essence extractor", "Draws essence out of honey or milk.",
            "Fit a jar of honey or milk into the holder.",
            "Fit a cauldron into the other holder.",
            "Interact with the handle and move the mouse until the needle meets the marker.",
            "Let go, and the essence runs into the cauldron."),
        Station("dispenser", "Dispenser", "Pours honey or milk into a cauldron.",
            "Take a jar from the honey cupboard and fit it on top.",
            "Stand a cauldron underneath.",
            "Interact with the burner to pour."),
        Station("detector", "Chalkboard", "Writes down what is in a cauldron.",
            "Hold a cauldron or an ingredient in front of the board.",
            "Compare the list with the formula in the Potiondex (K)."),
        Station("staff", "Staff", "Finishes potions, refills cupboards and wakes portals.",
            "Pick up the staff and aim it.",
            "Use it and wait for the spell to gather.",
            "Hit a finished cauldron to bottle the potion.",
            "Hit an empty cupboard to fill it, or the portal arch to open it."),
        Station("rack", "Rare ingredient rack", "Keeps what customers give you and what you find.",
            "Interact with a dish to take one ingredient.",
            "The number shows how many are left. They do not grow back.",
            "Serve customers or go through the portal for more."),
        Station("portal", "Portal arch", "Leads to small worlds where rare ingredients grow.",
            "Use the staff on the arch to open it.",
            "Use the staff again, or interact, to turn to another world.",
            "Walk through. What you pick goes straight to your rack.",
            "Walk back through the portal whenever you like."),
        Station("disposal", "Disposal cauldron", "Makes mistakes disappear.",
            "Drop a spoiled cauldron, potion or ingredient into the swirling one on the floor.",
            "Anything you still need is thrown back out.")
    };

    /// <summary>Raised when the player is taught a station.</summary>
    internal static event Action Changed;

    public static StationInfo Find(string id) => Array.Find(All, station => station.Id == id);

    public static bool IsLearned(string id) => ShopProgress.Has(LearnedPrefix + id);

    internal static void Learn(string id)
    {
        if (IsLearned(id)) return;
        ShopProgress.Record(LearnedPrefix + id);
        PlaytestLog.Event("Learned", Find(id)?.Name ?? id);
        Changed?.Invoke();
    }

    internal static IEnumerable<string> SaveKeys
    {
        get { foreach (StationInfo station in All) yield return LearnedPrefix + station.Id; }
    }

    private static StationInfo Station(string id, string name, string purpose, params string[] steps) =>
        new StationInfo { Id = id, Name = name, Purpose = purpose, Steps = steps };
}
