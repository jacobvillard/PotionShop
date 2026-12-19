using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>One small world behind the portal and what grows there.</summary>
public sealed class WorldInfo
{
    public string Id, Name, Hint;
    public string[] Species;
    public Color Colour;

    /// <summary>A world opens with the first formula that needs something from it, and then stays open.</summary>
    public bool IsOpen => Species.Any(WorldCatalog.IsWanted);
}

/// <summary>
/// The worlds and their ingredients. Nothing here depends on customers, so a formula the player can see
/// can always be gathered for.
/// </summary>
public static class WorldCatalog
{
    public static readonly WorldInfo[] All =
    {
        new WorldInfo
        {
            Id = "meadow", Name = "Windy Meadow", Species = new[] { "silverleaf", "swiftmint", "cloudmoss" },
            Colour = new Color(.45f, .85f, 1f),
            Hint = "Silverleaf only opens in the moving sunbeam. Swiftmint runs, but it tires. Cloudmoss drifts down when it feels like it."
        },
        new WorldInfo
        {
            Id = "cairn", Name = "Cinder Cairn", Species = new[] { "emberroot", "frostroot", "sunpetal" },
            Colour = new Color(1f, .42f, .16f),
            Hint = "Dig emberroot between puffs of steam. Crack the ice off frostroot. Sunpetal grows across the sinking stones."
        },
        new WorldInfo
        {
            Id = "marsh", Name = "Moonlit Marsh", Species = new[] { "moonflower", "nightshade", "glowcap-mushroom" },
            Colour = new Color(.45f, .95f, .55f),
            Hint = "Moonflowers open beside the wandering wisp. Nightshade hides under logs. Glowcaps light their own way."
        },
        new WorldInfo
        {
            Id = "glade", Name = "Starlit Glade", Species = new[] { "mirror-orchid", "starbloom" },
            Colour = new Color(.75f, .5f, 1f),
            Hint = "Mirror orchids show only in the pools until you stand close. Starbloom falls where the ring appears."
        }
    };

    private static Dictionary<string, string[]> recipesBySpecies;

    public static WorldInfo Find(string id) => Array.Find(All, world => world.Id == id);

    public static WorldInfo WorldOf(string species) => Array.Find(All, world => world.Species.Contains(species));

    /// <summary>True once any open formula uses this ingredient.</summary>
    public static bool IsWanted(string species) =>
        RecipesUsing(species).Any(recipe => PotiondexGraph.IsAvailable(PotiondexGraph.FindByRecipe(recipe)));

    public static IReadOnlyList<string> RecipesUsing(string species)
    {
        recipesBySpecies ??= BuildIndex();
        return recipesBySpecies.TryGetValue(species, out string[] recipes) ? recipes : Array.Empty<string>();
    }

    private static Dictionary<string, string[]> BuildIndex()
    {
        var book = Resources.Load<PotionRecipeBook>("PotionRecipeBook");
        return RareIngredients.All.ToDictionary(species => species, species => PotiondexGraph.All
            .Where(entry => book.FindByName(entry.Recipe) is PotionRecipe recipe &&
                recipe.additionalIngredients.Any(item => RareIngredients.SpeciesOf(item.ingredientId) == species))
            .Select(entry => entry.Recipe).ToArray());
    }
}
