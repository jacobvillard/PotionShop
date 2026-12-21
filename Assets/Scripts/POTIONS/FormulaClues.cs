using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// The deeper half of the Potiondex is learned, not read. An open formula from the third column on shows its liquids,
/// whether it boils and how much of each thing it takes, but names an ingredient only as a clue: where it grows and how
/// it is prepared. A staff blast on a cauldron that holds a hidden ingredient of an open formula names it in the
/// Potiondex for good. Brewing the formula names everything. The first two columns stay plain so the start is gentle.
/// </summary>
public static class FormulaClues
{
    private const string SaveKey = "Potiondex.Clues";
    private const float CluedFromColumn = 880f;
    internal static readonly string[] SaveKeys = { SaveKey };

    private static readonly HashSet<string> Named = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private static bool loaded;

    /// <summary>One thing a formula needs that is not a liquid.</summary>
    public readonly struct Part
    {
        public readonly string Id;
        public readonly int Amount;
        public Part(string id, int amount) { Id = id; Amount = amount; }
    }

    /// <summary>True while a formula still hides any of its ingredients from the player.</summary>
    public static bool IsClued(string recipe)
    {
        PotiondexGraph.Entry entry = PotiondexGraph.FindByRecipe(recipe);
        return entry != null && entry.X >= CluedFromColumn && !PotiondexProgress.HasBrewed(recipe);
    }

    public static bool IsNamed(string recipe, string id)
    {
        if (!IsClued(recipe)) return true;
        Load();
        return Named.Contains(Key(recipe, id));
    }

    public static IEnumerable<Part> Parts(PotionRecipe recipe)
    {
        foreach (PetalRequirement petal in recipe.petals)
            if (petal != null && petal.amount > 0) yield return new Part(Petal.GetCauldronIngredientId(petal.type, petal.state), petal.amount);
        foreach (AdditionalIngredientRequirement item in recipe.additionalIngredients)
            if (item != null && item.amount > 0 && !string.IsNullOrWhiteSpace(item.ingredientId)) yield return new Part(item.ingredientId, item.amount);
    }

    public static int Hidden(PotionRecipe recipe) => recipe == null ? 0 : Parts(recipe).Count(part => !IsNamed(recipe.potionName, part.Id));

    /// <summary>The Potiondex text for a formula: plain where it is known, a clue where it is not.</summary>
    public static string Describe(PotionRecipe recipe)
    {
        if (recipe == null) return "Formula data not found.";
        if (!IsClued(recipe.potionName)) return PotionRecipeBook.DescribeIngredients(recipe);

        var lines = new List<string>();
        foreach (LiquidRequirement liquid in recipe.liquids)
            if (liquid != null && liquid.amount > 0f) lines.Add($"{liquid.amount:0.#}x {liquid.ingredient}");
        foreach (Part part in Parts(recipe))
            lines.Add(IsNamed(recipe.potionName, part.Id)
                ? $"{part.Amount}x {PotionRecipeBook.ReadableIngredient(part.Id)}"
                : $"<color=#C9A6FF>{part.Amount}x {Clue(part.Id)}</color>");
        if (recipe.requiresBoiled) lines.Add("Requires boiling.");
        int hidden = Hidden(recipe);
        if (hidden > 0)
            lines.Add($"\n<size=80%><i>{hidden} still unnamed. Put your best guess in a cauldron and use the staff. " +
                "The spell names whatever it recognises.</i></size>");
        return string.Join("\n", lines);
    }

    /// <summary>A hint at an ingredient: where it comes from and how it is prepared, but not what it is.</summary>
    public static string Clue(string id)
    {
        if (id.StartsWith("essence_", StringComparison.OrdinalIgnoreCase)) return "an essence from the extractor";
        string[] bits = id.Split(':');
        string state = bits.Length == 3 ? Prepared(bits[2]) : "prepared somehow";
        if (bits.Length == 3 && bits[0] == "petal") return $"petals of a garden flower, {state}";
        if (bits.Length == 3 && bits[0] == "ingredient")
        {
            WorldInfo world = WorldCatalog.WorldOf(bits[1]);
            return world != null ? $"something that grows in the {world.Name}, {state}" : $"something from the garden, {state}";
        }
        return "something nobody has named yet";
    }

    private static string Prepared(string state) => state.ToLowerInvariant() switch
    {
        "fresh" => "fresh",
        "dried" => "dried",
        "dust" => "ground to dust",
        "cooked" => "cooked",
        _ => state.ToLowerInvariant()
    };

    /// <summary>
    /// Names every hidden ingredient of an open formula that the cauldron holds, prepared the right way.
    /// Returns what was learned, or null when nothing was.
    /// </summary>
    public static string Learn(Cauldron cauldron, IEnumerable<PotionRecipe> recipes)
    {
        var held = new HashSet<string>(cauldron.AdditionalIngredients.Where(item => item != null && item.amount > 0).Select(item => item.ingredientId),
            StringComparer.OrdinalIgnoreCase);
        var learned = new List<string>();
        foreach (PotionRecipe recipe in recipes)
        {
            if (recipe == null || !IsClued(recipe.potionName) || !PotiondexGraph.IsAvailable(PotiondexGraph.FindByRecipe(recipe.potionName))) continue;
            foreach (Part part in Parts(recipe))
            {
                if (!held.Contains(part.Id) || IsNamed(recipe.potionName, part.Id)) continue;
                Load();
                Named.Add(Key(recipe.potionName, part.Id));
                learned.Add($"{PotionRecipeBook.ReadableIngredient(part.Id)} belongs in {recipe.potionName}");
                PlaytestLog.Event("Clue", $"{recipe.potionName}: {part.Id}");
            }
        }
        if (learned.Count == 0) return null;
        Save();
        PotiondexProgress.NotifyChanged();
        return $"The Potiondex writes something down: {string.Join(", ", learned.Distinct())}.";
    }

    public static void ClearAll()
    {
        Load();
        Named.Clear();
        Save();
    }

    internal static void Reload()
    {
        loaded = false;
        Named.Clear();
    }

    private static string Key(string recipe, string id) => recipe + "#" + id;

    private static void Load()
    {
        if (loaded) return;
        loaded = true;
        foreach (string entry in PlayerPrefs.GetString(SaveKey, string.Empty).Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries))
            Named.Add(entry);
    }

    private static void Save()
    {
        PlayerPrefs.SetString(SaveKey, string.Join("|", Named));
        PlayerPrefs.Save();
    }
}
