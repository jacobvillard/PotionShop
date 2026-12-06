using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class ShelfPotion : MonoBehaviour, IInteractable
{
    [SerializeField] private string recipeName;
    [SerializeField] private Quaternion uprightRotation = Quaternion.Euler(-90f, 0f, 0f);

    public string RecipeName => recipeName;
    internal Quaternion UprightRotation => uprightRotation;
    internal PotionShelf Shelf { get; set; }
    internal PotionShelf WithdrawalShelf { get; set; }

    internal Vector3 WorldCenter => TryGetComponent<Collider>(out var collider)
        ? collider.bounds.center
        : transform.position;

    internal void Initialize(string recipe, Quaternion rotation)
    {
        recipeName = recipe;
        uprightRotation = rotation;
    }

    public void Interact() => Shelf?.Release(this);
}
