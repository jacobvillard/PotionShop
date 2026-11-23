using NUnit.Framework;

public sealed class PotionRecipeBookTests
{
    [Test]
    public void DescribeIngredients_FormatsEverySupportedRequirementKind()
    {
        PotionRecipe recipe = new PotionRecipe
        {
            liquids =
            {
                new LiquidRequirement { ingredient = LiquidIngredient.Honey, amount = 0.5f }
            },
            petals =
            {
                new PetalRequirement
                {
                    type = PetalType.Rose,
                    state = PetalState.Dried,
                    amount = 2
                }
            },
            additionalIngredients =
            {
                new AdditionalIngredientRequirement
                {
                    ingredientId = "essence_milk",
                    amount = 1
                }
            }
        };

        Assert.That(
            PotionRecipeBook.DescribeIngredients(recipe),
            Is.EqualTo("0.5 × Honey\n2 × Dried Rose petal\n1 × milk"));
    }

    [Test]
    public void DescribeIngredients_HandlesMissingOrEmptyFormulaData()
    {
        Assert.That(
            PotionRecipeBook.DescribeIngredients(null),
            Is.EqualTo("Formula data not found."));
        Assert.That(
            PotionRecipeBook.DescribeIngredients(new PotionRecipe()),
            Is.EqualTo("No ingredients recorded."));
    }
}
