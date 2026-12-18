using UnityEngine;

/// <summary>Identifies a finished potion. Pressing Use while holding one drinks it, if it has an effect.</summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class PotionBottle : MonoBehaviour, IUseable
{
    [SerializeField] private string recipeName;

    public string RecipeName => recipeName;
    public PotionLook Look => PotionCatalog.Find(recipeName);

    public void Use()
    {
        PotionLook look = Look;
        if (look == null || PlayerEffects.Instance == null) return;
        if (!look.IsDrinkable)
        {
            ShopHud.Toast($"{recipeName} is best saved for a customer.");
            return;
        }

        if (PlayerEffects.Instance.TryDrink(look))
            PlayerEffects.Instance.Interaction.ConsumeHeld(gameObject);
    }
}
