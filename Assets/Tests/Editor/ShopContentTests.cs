using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>Content checks. They only read assets, so they never touch the saved game.</summary>
public sealed class ShopContentTests
{
    private static PotionRecipeBook Book => Resources.Load<PotionRecipeBook>("PotionRecipeBook");

    [Test]
    public void EveryRecipe_HasItsOwnLookPrefabAndLiquidShader()
    {
        var shaders = new HashSet<string>();
        var prefabs = new HashSet<GameObject>();
        foreach (PotionRecipe recipe in Recipes())
        {
            PotionLook look = PotionCatalog.Find(recipe.potionName);
            Assert.That(look, Is.Not.Null, recipe.potionName);
            Assert.That(recipe.potionPrefab, Is.Not.Null, recipe.potionName);
            Assert.That(prefabs.Add(recipe.potionPrefab), recipe.potionName + " shares a prefab");
            Assert.That(recipe.potionPrefab.GetComponent<PotionBottle>()?.RecipeName, Is.EqualTo(recipe.potionName));
            Material liquid = recipe.potionPrefab.transform.Find("Liquid").GetComponent<Renderer>().sharedMaterial;
            Assert.That(liquid, Is.Not.Null, recipe.potionName);
            Assert.That(shaders.Add(liquid.shader.name), recipe.potionName + " shares a liquid shader");
        }
        Assert.That(PotionCatalog.All.Count(), Is.EqualTo(prefabs.Count));
        Assert.That(PotiondexGraph.All.Count(), Is.EqualTo(prefabs.Count));
    }

    [Test]
    public void EveryBoiledRecipe_HasALiquidAndAUniqueFormula()
    {
        var formulas = new Dictionary<string, string>();
        foreach (PotionRecipe recipe in Recipes())
        {
            Assert.That(!recipe.requiresBoiled || recipe.liquids.Count > 0, recipe.potionName + " can never boil");
            var parts = recipe.liquids.Select(item => $"{item.ingredient}:{item.amount}")
                .Concat(recipe.petals.Select(item => $"{item.type}/{item.state}:{item.amount}"))
                .Concat(recipe.additionalIngredients.Select(item => $"{item.ingredientId}:{item.amount}"))
                .OrderBy(part => part, System.StringComparer.Ordinal);
            string formula = string.Join("|", parts);
            Assert.That(formulas.ContainsKey(formula), Is.False, $"{recipe.potionName} has the same formula as another potion");
            formulas.Add(formula, recipe.potionName);
        }
    }

    [Test]
    public void Wards_CoverRealSectionsAndEnchantmentKeysAreUnique()
    {
        var sections = new HashSet<string>(PotiondexGraph.All.Select(entry => entry.Section));
        foreach (Enchantment enchantment in EnchantmentCatalog.All)
            if (enchantment.Section != null) Assert.That(sections, Does.Contain(enchantment.Section));
        Assert.That(EnchantmentCatalog.All.Select(enchantment => enchantment.Key), Is.Unique);
    }

    /// <summary>Plays the whole game as data: a new shop must be able to finish every story and brew every potion.</summary>
    [Test]
    public void NewGame_CanFinishEveryStoryAndBrewEveryPotion()
    {
        CustomerStory[] stories = CustomerStories.Load().customers;
        Assert.That(stories.Length, Is.GreaterThanOrEqualTo(3));
        var brewed = new HashSet<string>();
        var rare = new HashSet<string>();
        var steps = stories.ToDictionary(story => story.id, _ => 0);

        for (int renown = 0; renown < 200; renown++)
        {
            while (true)
            {
                PotionRecipe next = Recipes().FirstOrDefault(recipe => !brewed.Contains(recipe.potionName) && CanBrew(recipe, brewed, rare, renown));
                if (next == null) break;
                brewed.Add(next.potionName);
            }

            CustomerStory story = stories.Where(item => steps[item.id] < item.visits.Length)
                .Where(item => brewed.Contains(item.visits[steps[item.id]].potion)).OrderBy(item => steps[item.id]).FirstOrDefault();
            if (story == null) continue;
            StoryVisit visit = story.visits[steps[story.id]++];
            if (string.IsNullOrEmpty(visit.gift)) continue;
            Assert.That(RareIngredients.Contains(visit.gift), $"{story.id} gives an unknown ingredient: {visit.gift}");
            rare.Add(visit.gift);
        }

        foreach (CustomerStory story in stories)
            Assert.That(steps[story.id], Is.EqualTo(story.visits.Length), story.name + " gets stuck");
        Assert.That(Recipes().Select(recipe => recipe.potionName).Except(brewed), Is.Empty);
    }

    private static bool CanBrew(PotionRecipe recipe, HashSet<string> brewed, HashSet<string> rare, int renown)
    {
        PotiondexGraph.Entry entry = PotiondexGraph.FindByRecipe(recipe.potionName);
        Enchantment ward = EnchantmentCatalog.WardOver(entry.Section);
        if (ward != null && (renown < ward.Renown || ward.Brewed != null && !brewed.Contains(ward.Brewed))) return false;
        Dictionary<string, string> recipeById = PotiondexGraph.All.ToDictionary(item => item.Id, item => item.Recipe);
        return entry.Prerequisites.All(id => brewed.Contains(recipeById[id])) &&
            recipe.additionalIngredients.All(item => !(RareIngredients.SpeciesOf(item.ingredientId) is string species) || rare.Contains(species));
    }

    private static IEnumerable<PotionRecipe> Recipes()
    {
        foreach (PotiondexGraph.Entry entry in PotiondexGraph.All)
        {
            PotionRecipe recipe = Book.FindByName(entry.Recipe);
            Assert.That(recipe, Is.Not.Null, entry.Recipe + " is missing from the recipe book");
            yield return recipe;
        }
    }
}
