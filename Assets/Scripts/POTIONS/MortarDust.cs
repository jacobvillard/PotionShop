using UnityEngine;

/// <summary>One ground batch, consumed with its bowl by the cauldron deposit.</summary>
public sealed class MortarDust : MonoBehaviour, ICauldronIngredient
{
    private string ingredientId;
    private Mesh powderMesh;
    private Texture2D powderTexture;
    private bool collectible;

    public string CauldronIngredientId => collectible ? ingredientId : null;
    public string CauldronIngredientDisplayName { get; private set; }

    public void Initialize(string id, string displayName, Mesh mesh, Texture2D texture)
    {
        ingredientId = id;
        CauldronIngredientDisplayName = displayName;
        powderMesh = mesh;
        powderTexture = texture;
    }

    public void MakeCollectible()
    {
        collectible = true;
    }

    private void OnDestroy()
    {
        Destroy(powderMesh);
        Destroy(powderTexture);
    }
}
