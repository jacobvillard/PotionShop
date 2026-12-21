using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LiquidRequirement
{
    public LiquidIngredient ingredient;
    [Min(0f)] public float amount = 1f;
}

[Serializable]
public class PetalRequirement
{
    public PetalType type;
    public PetalState state = PetalState.Dried;
    [Min(1)] public int amount = 1;
}

[Serializable]
public class AdditionalIngredientRequirement
{
    [Tooltip("The ingredient ID supplied by an ICauldronIngredient implementation.")]
    public string ingredientId;
    [Min(1)] public int amount = 1;
}

[Serializable]
public class PotionRecipe
{
    public string potionName = "New Potion";
    public GameObject potionPrefab;
    public bool requiresBoiled = true;
    public List<LiquidRequirement> liquids = new List<LiquidRequirement>();
    public List<PetalRequirement> petals = new List<PetalRequirement>();
    [Tooltip("For future non-petal ICauldronIngredient types.")]
    public List<AdditionalIngredientRequirement> additionalIngredients =
        new List<AdditionalIngredientRequirement>();
}

/// <summary>
/// Global list of exact cauldron recipes. Create/edit the shared asset under
/// Assets/Resources/PotionRecipeBook.asset.
/// </summary>
[CreateAssetMenu(fileName = "PotionRecipeBook", menuName = "Potions/Potion Recipe Book")]
public class PotionRecipeBook : ScriptableObject
{
    [SerializeField] private List<PotionRecipe> recipes = new List<PotionRecipe>();

    public PotionRecipe FindByName(string potionName)
    {
        return recipes.Find(recipe => recipe != null &&
            string.Equals(recipe.potionName, potionName, StringComparison.OrdinalIgnoreCase));
    }

    public static string DescribeIngredients(PotionRecipe recipe)
    {
        if (recipe == null) return "Formula data not found.";
        List<string> ingredients = new List<string>();
        foreach (LiquidRequirement liquid in recipe.liquids)
            if (liquid != null && liquid.amount > 0f) ingredients.Add($"{liquid.amount:0.#}x {liquid.ingredient}");
        foreach (PetalRequirement petal in recipe.petals)
        {
            if (petal == null || petal.amount <= 0) continue;
            string flower = GetFlowerName(petal.type);
            string unit = petal.amount == 1 ? "petal" : "petals";
            ingredients.Add($"{petal.amount}x {petal.state} {flower} {unit}");
        }
        foreach (AdditionalIngredientRequirement item in recipe.additionalIngredients)
            if (item != null && item.amount > 0 && !string.IsNullOrWhiteSpace(item.ingredientId))
                ingredients.Add($"{item.amount}x {Readable(item.ingredientId)}");
        if (recipe.requiresBoiled) ingredients.Add("Requires boiling.");
        return ingredients.Count == 0 ? "No ingredients recorded." : string.Join("\n", ingredients);
    }

    /// <summary>What is in a cauldron, in the words the Potiondex uses.</summary>
    internal static string DescribeContents(Cauldron cauldron)
    {
        List<string> parts = new List<string>();
        foreach (LiquidIngredient liquid in Enum.GetValues(typeof(LiquidIngredient)))
            if (cauldron.GetLiquidAmount(liquid) > 0f) parts.Add($"{cauldron.GetLiquidAmount(liquid):0.#}x {liquid}");
        foreach (Cauldron.AdditionalIngredientContent item in cauldron.AdditionalIngredients)
            if (item != null && item.amount > 0) parts.Add($"{item.amount}x {item.displayName}");
        if (parts.Count == 0) return "an empty cauldron";
        parts.Add(cauldron.IsBoiled ? "boiled" : "not boiled");
        return string.Join(", ", parts);
    }

    /// <summary>Tells the player how a failed brew differs from the nearest open formula, when it is a near miss.</summary>
    /// <summary>Whether the last failed brew was within two differences of an open formula.</summary>
    internal static bool LastWasNear { get; private set; }
    /// <summary>Whether the last failed brew named a hidden ingredient.</summary>
    internal static bool LastLearned { get; private set; }

    internal string DescribeMismatch(Cauldron cauldron)
    {
        const int nearMiss = 2;
        LastWasNear = LastLearned = false;
        if (cauldron.CurrentLiquidAmount <= 0f && cauldron.AdditionalIngredients.Count == 0)
            return "There is nothing in there to turn into a potion.";

        // Learning comes first, so a guess that named something is not then described as unknown.
        string learned = FormulaClues.Learn(cauldron, recipes);
        PotionRecipe nearest = null;
        List<string> fewest = null;
        foreach (PotionRecipe recipe in recipes)
        {
            if (recipe == null || !PotiondexGraph.IsAvailable(PotiondexGraph.FindByRecipe(recipe.potionName))) continue;
            List<string> differences = Differences(recipe, cauldron);
            if (fewest != null && differences.Count >= fewest.Count) continue;
            nearest = recipe;
            fewest = differences;
        }
        string verdict = nearest != null && fewest.Count <= nearMiss
            ? $"Nearly {nearest.potionName}. {string.Join(" ", fewest)}"
            : "The spell finds no formula in there. The chalkboard shows what a cauldron holds.";
        LastWasNear = nearest != null && fewest.Count <= nearMiss;
        LastLearned = learned != null;
        return learned != null ? $"{learned} {verdict}" : verdict;
    }

    private static List<string> Differences(PotionRecipe recipe, Cauldron cauldron)
    {
        List<string> differences = new List<string>();
        foreach (LiquidIngredient liquid in Enum.GetValues(typeof(LiquidIngredient)))
        {
            float wanted = 0f;
            foreach (LiquidRequirement requirement in recipe.liquids)
                if (requirement != null && requirement.ingredient == liquid) wanted += requirement.amount;
            float held = cauldron.GetLiquidAmount(liquid);
            if (!Mathf.Approximately(held, wanted))
                differences.Add(held < wanted ? $"It needs more {liquid.ToString().ToLowerInvariant()}." : $"There is too much {liquid.ToString().ToLowerInvariant()}.");
        }

        Dictionary<string, int> expected = new Dictionary<string, int>();
        foreach (PetalRequirement petal in recipe.petals)
            if (petal != null) AddExpectedIngredient(expected, Petal.GetCauldronIngredientId(petal.type, petal.state), petal.amount);
        foreach (AdditionalIngredientRequirement item in recipe.additionalIngredients)
            if (item != null) AddExpectedIngredient(expected, item.ingredientId, item.amount);
        foreach (Cauldron.AdditionalIngredientContent item in cauldron.AdditionalIngredients)
        {
            if (item == null || item.amount <= 0) continue;
            expected.TryGetValue(item.ingredientId, out int wanted);
            expected.Remove(item.ingredientId);
            if (item.amount > wanted) differences.Add($"{item.amount - wanted} {item.displayName} too many.");
            else if (item.amount < wanted) differences.Add($"It needs {wanted - item.amount} more {item.displayName}.");
        }
        foreach (KeyValuePair<string, int> missing in expected)
            differences.Add(FormulaClues.IsNamed(recipe.potionName, missing.Key)
                ? $"It needs {missing.Value} {ReadableIngredient(missing.Key)}."
                : $"It needs {missing.Value}x {FormulaClues.Clue(missing.Key)}.");

        if (recipe.requiresBoiled != cauldron.IsBoiled)
            differences.Add(recipe.requiresBoiled ? "It has not been boiled." : "It should not be boiled.");
        return differences;
    }

    internal static string ReadableIngredient(string id)
    {
        // Petal IDs look like petal:WhiteDaisy:Dried.
        string[] parts = id.Split(':');
        return parts.Length == 3 && parts[0] == "petal" && Enum.TryParse(parts[1], out PetalType type)
            ? $"{parts[2].ToLowerInvariant()} {GetFlowerName(type)}"
            : Readable(id);
    }

    private static string GetFlowerName(PetalType type) => type switch
    {
        PetalType.WhiteDaisy => "white daisy",
        PetalType.PinkDaisy => "pink daisy",
        _ => type.ToString().ToLowerInvariant()
    };

    private static string Readable(string id)
    {
        const string essencePrefix = "essence_";
        const string ingredientPrefix = "ingredient:";
        if (id.StartsWith(essencePrefix, StringComparison.OrdinalIgnoreCase))
            return id.Substring(essencePrefix.Length).Replace('_', ' ') + " essence";

        if (id.StartsWith(ingredientPrefix, StringComparison.OrdinalIgnoreCase))
            id = id.Substring(ingredientPrefix.Length);

        return id.Replace(':', ' ').Replace('-', ' ').Replace('_', ' ');
    }

    public bool TryGetMatchingRecipe(Cauldron cauldron, out PotionRecipe matchingRecipe)
    {
        foreach (PotionRecipe recipe in recipes)
        {
            if (recipe != null && recipe.potionPrefab != null && Matches(recipe, cauldron))
            {
                matchingRecipe = recipe;
                return true;
            }
        }

        matchingRecipe = null;
        return false;
    }

    private static bool Matches(PotionRecipe recipe, Cauldron cauldron)
    {
        if (recipe.requiresBoiled != cauldron.IsBoiled)
            return false;

        Dictionary<LiquidIngredient, float> expectedLiquids = new Dictionary<LiquidIngredient, float>();
        foreach (LiquidRequirement requirement in recipe.liquids)
        {
            if (requirement == null)
                continue;

            expectedLiquids.TryGetValue(requirement.ingredient, out float currentAmount);
            expectedLiquids[requirement.ingredient] = currentAmount + requirement.amount;
        }

        foreach (LiquidIngredient ingredient in Enum.GetValues(typeof(LiquidIngredient)))
        {
            expectedLiquids.TryGetValue(ingredient, out float expectedAmount);
            if (!Mathf.Approximately(cauldron.GetLiquidAmount(ingredient), expectedAmount))
                return false;
        }

        Dictionary<string, int> expectedIngredients = new Dictionary<string, int>();
        foreach (PetalRequirement requirement in recipe.petals)
        {
            if (requirement == null)
                continue;

            AddExpectedIngredient(
                expectedIngredients,
                Petal.GetCauldronIngredientId(requirement.type, requirement.state),
                requirement.amount);
        }

        foreach (AdditionalIngredientRequirement requirement in recipe.additionalIngredients)
        {
            if (requirement == null || string.IsNullOrWhiteSpace(requirement.ingredientId))
                continue;

            AddExpectedIngredient(expectedIngredients, requirement.ingredientId, requirement.amount);
        }

        foreach (Cauldron.AdditionalIngredientContent ingredient in cauldron.AdditionalIngredients)
        {
            if (ingredient == null || ingredient.amount <= 0)
                continue;

            if (!expectedIngredients.TryGetValue(ingredient.ingredientId, out int expectedAmount) ||
                expectedAmount != ingredient.amount)
                return false;

            expectedIngredients.Remove(ingredient.ingredientId);
        }

        return expectedIngredients.Count == 0;
    }

    private static void AddExpectedIngredient(
        Dictionary<string, int> ingredients,
        string ingredientId,
        int amount)
    {
        if (string.IsNullOrWhiteSpace(ingredientId) || amount <= 0)
            return;

        ingredients.TryGetValue(ingredientId, out int currentAmount);
        ingredients[ingredientId] = currentAmount + amount;
    }
}
