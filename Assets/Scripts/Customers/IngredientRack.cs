using TMPro;
using UnityEngine;

/// <summary>
/// The rare ingredient rack on the counter. Customers stock it, and it slowly regrows every ingredient the
/// shop has been given, so a spilled or wasted ingredient never blocks a recipe.
/// </summary>
public sealed class IngredientRack : MonoBehaviour
{
    [Tooltip("One prefab per rare ingredient. Each carries its species on its Petal component.")]
    [SerializeField] private Petal[] ingredients;
    [SerializeField, Min(1f)] private float regrowSeconds = 80f;
    [SerializeField, Min(1)] private int regrowUpTo = 4;
    [SerializeField, Min(1)] private int slotsPerRow = 6;
    [SerializeField] private Vector2 spacing = new Vector2(.2f, .2f);
    [SerializeField] private Material traySurface;

    private IngredientRackSlot[] slots;
    private GameObject riser;
    private float nextGrowth;

    public static IngredientRack Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
        slots = new IngredientRackSlot[ingredients.Length];
        for (int i = 0; i < ingredients.Length; i++)
        {
            int row = i / slotsPerRow;
            int inRow = Mathf.Min(slotsPerRow, ingredients.Length - row * slotsPerRow);
            var slot = new GameObject(ingredients[i].RareSpecies, typeof(BoxCollider), typeof(IngredientRackSlot));
            slot.transform.SetParent(transform, false);
            // The back row stands a step higher so both rows can be read from behind the counter.
            slot.transform.localPosition = new Vector3((i % slotsPerRow - (inRow - 1) * .5f) * spacing.x, row * .09f, row * -spacing.y);
            slots[i] = slot.GetComponent<IngredientRackSlot>();
            slots[i].Initialize(ingredients[i], traySurface);
        }
        BuildRiser();
        nextGrowth = Time.time + regrowSeconds;
        ShopProgress.Changed += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        ShopProgress.Changed -= Refresh;
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (Time.time < nextGrowth) return;
        nextGrowth = Time.time + EnchantmentCatalog.Tune(EnchantmentCatalog.Rack, regrowSeconds, .5f);
        GrowAll();
    }

    internal void GrowAll()
    {
        int limit = ShopProgress.Has(EnchantmentCatalog.Rack) ? regrowUpTo * 2 : regrowUpTo;
        foreach (Petal ingredient in ingredients)
            if (ShopProgress.KnowsRare(ingredient.RareSpecies) && ShopProgress.RareStock(ingredient.RareSpecies) < limit)
                ShopProgress.ChangeRareStock(ingredient.RareSpecies, 1);
    }

    private void Refresh()
    {
        foreach (IngredientRackSlot slot in slots) slot.Refresh();
        bool backRow = false;
        for (int i = slotsPerRow; i < ingredients.Length; i++) backRow |= ShopProgress.KnowsRare(ingredients[i].RareSpecies);
        riser.SetActive(backRow);
    }

    /// <summary>The shelf under the back row. It appears with the first ingredient that stands on it.</summary>
    private void BuildRiser()
    {
        riser = GameObject.CreatePrimitive(PrimitiveType.Cube);
        riser.name = "Riser";
        riser.transform.SetParent(transform, false);
        riser.transform.localPosition = new Vector3(0f, .044f, -spacing.y);
        riser.transform.localScale = new Vector3(slotsPerRow * spacing.x, .088f, .17f);
        if (traySurface != null) riser.GetComponent<Renderer>().sharedMaterial = traySurface;
    }
}

/// <summary>One dish on the rack. Interact takes one ingredient into the player's hand.</summary>
public sealed class IngredientRackSlot : MonoBehaviour, IInteractable
{
    private Petal prefab;
    private GameObject display;
    private GameObject dish;
    private TextMeshPro label;
    private BoxCollider shape;

    internal void Initialize(Petal ingredient, Material surface)
    {
        prefab = ingredient;
        shape = GetComponent<BoxCollider>();
        shape.center = new Vector3(0f, .06f, 0f);
        shape.size = new Vector3(.17f, .13f, .15f);

        dish = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(dish.GetComponent<Collider>());
        dish.transform.SetParent(transform, false);
        dish.transform.localScale = new Vector3(.15f, .012f, .15f);
        dish.transform.localPosition = Vector3.up * .012f;
        if (surface != null) dish.GetComponent<Renderer>().sharedMaterial = surface;

        display = new GameObject("Display");
        display.transform.SetParent(transform, false);
        display.transform.localPosition = Vector3.up * .055f;
        foreach (MeshFilter source in prefab.GetComponentsInChildren<MeshFilter>(true))
        {
            var part = new GameObject(source.name, typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(display.transform, false);
            Matrix4x4 local = Matrix4x4.TRS(-prefab.transform.position, Quaternion.identity, Vector3.one) * source.transform.localToWorldMatrix;
            part.transform.localPosition = local.GetColumn(3);
            part.transform.localRotation = source.transform.rotation;
            part.transform.localScale = source.transform.lossyScale;
            part.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            part.GetComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
        }

        label = new GameObject("Label").AddComponent<TextMeshPro>();
        label.transform.SetParent(transform, false);
        // Read from the player's side of the counter, which the rack's forward axis points at.
        label.transform.localPosition = new Vector3(0f, .02f, .085f);
        label.transform.localRotation = Quaternion.Euler(35f, 180f, 0f);
        label.rectTransform.sizeDelta = new Vector2(.19f, .05f);
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = .05f;
        label.fontSizeMax = .22f;
        label.color = new Color(1f, .9f, .68f);
    }

    internal void Refresh()
    {
        bool known = ShopProgress.KnowsRare(prefab.RareSpecies);
        int stock = ShopProgress.RareStock(prefab.RareSpecies);
        dish.SetActive(known);
        shape.enabled = known;
        display.SetActive(known && stock > 0);
        label.text = known ? $"{RareIngredients.DisplayName(prefab.RareSpecies)} {stock}" : string.Empty;
    }

    public void Interact()
    {
        if (ShopProgress.RareStock(prefab.RareSpecies) <= 0)
        {
            ShopHud.Toast($"{RareIngredients.DisplayName(prefab.RareSpecies)} is still growing back.");
            return;
        }

        ShopProgress.ChangeRareStock(prefab.RareSpecies, -1);
        Petal taken = Instantiate(prefab, display.transform.position + Vector3.up * .05f, prefab.transform.rotation);
        PlayerEffects.Instance?.Interaction.TryPickupFromStation(taken.GetComponent<Rigidbody>());
    }

    private void Update()
    {
        if (display.activeSelf) display.transform.Rotate(0f, 25f * Time.deltaTime, 0f, Space.World);
    }
}
