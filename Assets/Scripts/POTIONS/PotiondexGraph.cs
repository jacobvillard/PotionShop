using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// The Potiondex tree as data: which formulas exist, where they sit and what has to be brewed first.
/// PotiondexController draws it. Customers use it to ask only for formulas the player can see.
/// </summary>
public static class PotiondexGraph
{
    public sealed class Entry
    {
        public string Id, Recipe, Section;
        public float X, Y;
        public string[] Prerequisites;
    }

    private static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>();

    public static IEnumerable<Entry> All => Entries.Values;

    public static Entry FindByRecipe(string recipe) =>
        Entries.Values.FirstOrDefault(entry => string.Equals(entry.Recipe, recipe, StringComparison.OrdinalIgnoreCase));

    /// <summary>A formula is open once its prerequisites are brewed and any ward over its section is applied.</summary>
    public static bool IsAvailable(Entry entry) =>
        entry != null && (PotiondexProgress.HasBrewed(entry.Recipe) ||
            EnchantmentCatalog.IsSectionOpen(entry.Section) &&
            entry.Prerequisites.All(id => PotiondexProgress.HasBrewed(Entries[id].Recipe)));

    static PotiondexGraph()
    {
        Add("Potion of Greater Healing", "Health", "Restoration", 140, -170);
        Add("Potion of Regeneration", "Regeneration", "Restoration", 510, -170, "Potion of Greater Healing");
        Add("Potion of Rejuvenation", "Rejuvenation", "Restoration", 880, -170, "Potion of Regeneration");
        Add("Curing Panacea", "Antidote", "Restoration", 510, -380, "Potion of Greater Healing");
        Add("Strength Aether", "Strength", "Restoration", 880, -300, "Potion of Regeneration");
        Add("Poisonous Venom", "Poison", "Restoration", 1250, -300, "Curing Panacea", "Strength Aether");
        Add("Potion of Resurrection", "Resurrection", "Restoration", 1620, -170, "Potion of Rejuvenation", "Poisonous Venom");

        Add("Speed", "Speed", "Movement", 140, -850, "Potion of Greater Healing");
        Add("Levitation", "Levitation", "Movement", 510, -850, "Speed");
        Add("Jump", "Jump", "Movement", 510, -1050, "Speed");
        Add("Featherfall", "Feather Fall", "Movement", 880, -850, "Levitation");
        Add("Dash", "Dash", "Movement", 880, -1050, "Jump");
        Add("Gravity Shift Concoction", "Teleport", "Movement", 1250, -850, "Featherfall");
        Add("Ethereal Passage", "Phase Walk", "Movement", 1620, -950, "Gravity Shift Concoction", "Dash");

        Add("Elixir of Trangenderism", "Gender Change", "Transformation", 140, -1530, "Speed");
        Add("Elixir of Therianthropy", "Elixir of Therianthropy", "Transformation", 510, -1530, "Elixir of Trangenderism");
        Add("Diminution", "Miniaturisation", "Transformation", 510, -1730, "Elixir of Trangenderism");
        Add("Elixir of Metamorphosis", "Shapeshift", "Transformation", 880, -1530, "Elixir of Therianthropy");
        Add("Colossal Growth", "Gigantism", "Transformation", 880, -1730, "Diminution");
        Add("Invisibility", "Invisibility", "Transformation", 1250, -1530, "Elixir of Metamorphosis");
        Add("False Visage", "Disguise", "Transformation", 1620, -1530, "Invisibility");

        Add("Nocturnal Sight", "Night Vision", "Perception", 140, -2210, "Elixir of Trangenderism");
        Add("Clairvoyance", "Clarity", "Perception", 510, -2210, "Nocturnal Sight");
        Add("Truesight", "Truth Sight", "Perception", 880, -2210, "Clairvoyance");
        Add("Oneiromancy", "Dream Sight", "Perception", 880, -2410, "Clairvoyance");
        Add("Foresight", "Foresight", "Perception", 1250, -2210, "Truesight");
        Add("Spectral Vision", "Spirit Sight", "Perception", 1250, -2410, "Oneiromancy");
        Add("Echolocation Infusion", "Echo Sense", "Perception", 1620, -2210, "Foresight", "Spectral Vision");

        Add("Mana Restoration", "Mana Restoration", "Elemental & Arcane", 140, -2890, "Nocturnal Sight");
        Add("Summoning Draught", "Summoning", "Elemental & Arcane", 510, -2890, "Mana Restoration");
        Add("Cryomancy Potion", "Frost", "Elemental & Arcane", 510, -3090, "Mana Restoration");
        Add("Arcane Aegis", "Magic Ward", "Elemental & Arcane", 880, -2890, "Summoning Draught");
        Add("Pyromancy Potion", "Fire Breath", "Elemental & Arcane", 880, -3090, "Cryomancy Potion");
        Add("Electromancy Potion", "Lightning", "Elemental & Arcane", 1250, -3090, "Pyromancy Potion");
        Add("Arcane Mimicry", "Duplication", "Elemental & Arcane", 1620, -2890, "Arcane Aegis", "Electromancy Potion");

        Add("Fortune's Favour", "Luck", "Mischief & Utility", 140, -3570, "Mana Restoration");
        Add("Armorous Persuasion", "Love", "Mischief & Utility", 510, -3570, "Fortune's Favour");
        Add("Bottle o' Confusion", "Confusion", "Mischief & Utility", 510, -3770, "Fortune's Favour");
        Add("Bottle o' Serenity", "Content", "Mischief & Utility", 880, -3570, "Armorous Persuasion");
        Add("Luminescence", "Glow", "Mischief & Utility", 880, -3690, "Armorous Persuasion");
        Add("Bottle o' Sleep", "Sleep", "Mischief & Utility", 880, -3770, "Bottle o' Confusion");
        Add("Death's Embrace", "Death", "Mischief & Utility", 1250, -3770, "Bottle o' Sleep");
    }

    private static void Add(string id, string recipe, string section, float x, float y, params string[] prerequisites) =>
        Entries.Add(id, new Entry { Id = id, Recipe = recipe, Section = section, X = x, Y = y, Prerequisites = prerequisites });
}
