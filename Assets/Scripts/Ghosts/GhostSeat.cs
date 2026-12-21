using UnityEngine;
/// <summary>The empty chair at the ghosts' table.</summary>
public sealed class GhostSeat : MonoBehaviour, IInteractable
{
    internal GhostTable Table;

    public void Interact() => Table.Sit();
}
