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
    public void Enchantments_FollowARealStationAndOpenByTheEndOfTheStories()
    {
        int storyVisits = CustomerStories.Load().customers.Sum(story => story.visits.Length);
        Assert.That(EnchantmentCatalog.All.Select(enchantment => enchantment.Key), Is.Unique);
        foreach (Enchantment enchantment in EnchantmentCatalog.All)
        {
            Assert.That(StationGuide.Find(enchantment.Station), Is.Not.Null, enchantment.Name);
            Assert.That(enchantment.Renown, Is.LessThanOrEqualTo(storyVisits), enchantment.Name);
            if (enchantment.After == null) continue;
            Enchantment first = EnchantmentCatalog.Find(enchantment.After);
            Assert.That(first, Is.Not.Null, enchantment.Name);
            Assert.That(first.Renown, Is.LessThanOrEqualTo(enchantment.Renown), enchantment.Name);
        }
    }

    [Test]
    public void EveryRareIngredient_GrowsInExactlyOneWorld()
    {
        Assert.That(WorldCatalog.All.SelectMany(world => world.Species), Is.EquivalentTo(RareIngredients.All));
        foreach (string species in RareIngredients.All)
            Assert.That(WorldCatalog.RecipesUsing(species), Is.Not.Empty, species + " is in no recipe");
    }

    /// <summary>Plays the whole game as data: without any enchantment, a new shop can brew everything and finish every story.</summary>
    [Test]
    public void NewGame_CanFinishEveryStoryAndBrewEveryPotion()
    {
        var brewed = new HashSet<string>();
        Dictionary<string, string> recipeById = PotiondexGraph.All.ToDictionary(item => item.Id, item => item.Recipe);
        while (PotiondexGraph.All.FirstOrDefault(entry => !brewed.Contains(entry.Recipe) &&
            entry.Prerequisites.All(id => brewed.Contains(recipeById[id]))) is PotiondexGraph.Entry next)
            brewed.Add(next.Recipe);
        Assert.That(Recipes().Select(recipe => recipe.potionName).Except(brewed), Is.Empty);

        CustomerStory[] stories = CustomerStories.Load().customers;
        Assert.That(stories.Length, Is.GreaterThanOrEqualTo(3));
        foreach (StoryVisit visit in stories.SelectMany(story => story.visits))
        {
            Assert.That(brewed, Does.Contain(visit.potion));
            Assert.That(RareIngredients.Contains(visit.gift), $"Unknown gift: {visit.gift}");
            Assert.That(visit.amount, Is.GreaterThan(0));
        }
    }

    /// <summary>Each story ends after the whole Potiondex, and between them the last visits bring every keepsake.</summary>
    [Test]
    public void TheLastVisits_BringEveryKeepsakeForLiquidFate()
    {
        CustomerStory[] stories = CustomerStories.Load().customers;
        var keepsakes = stories.Select(story => story.visits[story.visits.Length - 1]).ToList();
        Assert.That(keepsakes.All(visit => visit.afterAll), "A story's last visit should wait for the whole Potiondex");
        Assert.That(keepsakes.Select(visit => visit.keepsake), Is.EquivalentTo(UncleEnding.Keepsakes.Select(item => item.Id)));
        Assert.That(stories.SelectMany(story => story.visits.Take(story.visits.Length - 1)).All(visit => string.IsNullOrEmpty(visit.keepsake) && !visit.afterAll));
        foreach ((string species, int amount) in UncleEnding.Ingredients)
            Assert.That(RareIngredients.Contains(species) && amount > 0, species);
        Assert.That(PotionCatalog.Find(UncleEnding.FateRecipe), Is.SameAs(PotionCatalog.Fate));
        Assert.That(PotiondexGraph.FindByRecipe(UncleEnding.FateRecipe), Is.Null, "Liquid Fate is in no book");
        Assert.That(UncleEnding.Destinies.Select(destiny => destiny.Id), Is.Unique);
        Assert.That(CustomerStories.Load().regulars.Where(regular => !string.IsNullOrEmpty(regular.fate))
            .All(regular => UncleEnding.Destinies.Any(destiny => destiny.Id == regular.fate)));
    }

    /// <summary>Every hidden ingredient of a clued formula gets a clue a player can act on.</summary>
    [Test]
    public void CluedFormulas_PointAtAWorldOrTheGarden()
    {
        int clued = 0;
        foreach (PotionRecipe recipe in Recipes())
        {
            PotiondexGraph.Entry entry = PotiondexGraph.FindByRecipe(recipe.potionName);
            if (entry.X < 880f) continue;
            clued++;
            foreach (FormulaClues.Part part in FormulaClues.Parts(recipe))
            {
                string clue = FormulaClues.Clue(part.Id);
                Assert.That(clue, Does.Contain("garden").Or.Contain("grows in the").Or.Contain("extractor"), $"{recipe.potionName}: {part.Id} gives \"{clue}\"");
            }
        }
        Assert.That(clued, Is.InRange(15, 30));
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
