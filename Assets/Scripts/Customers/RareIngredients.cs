using System;
using System.Globalization;

/// <summary>Ingredients that customers give and the portal worlds grow. IDs match the PotionRecipeBook.</summary>
public static class RareIngredients
{
    public static readonly string[] All =
    {
        "silverleaf", "swiftmint", "moonflower", "emberroot", "cloudmoss", "mirror-orchid",
        "nightshade", "glowcap-mushroom", "starbloom", "frostroot", "sunpetal"
    };

    public static bool Contains(string species) => Array.IndexOf(All, species) >= 0;

    public static string DisplayName(string species) =>
        CultureInfo.InvariantCulture.TextInfo.ToTitleCase(species.Replace('-', ' '));

    /// <summary>The rare species in an ID such as ingredient:silverleaf:dust, or null for anything the shop grows itself.</summary>
    public static string SpeciesOf(string ingredientId)
    {
        string[] parts = ingredientId?.Split(':');
        return parts != null && parts.Length == 3 && parts[0] == "ingredient" && Contains(parts[1]) ? parts[1] : null;
    }
}
