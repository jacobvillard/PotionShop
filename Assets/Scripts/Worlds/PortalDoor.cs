using System;
using UnityEngine;

/// <summary>The walk-in part of a portal. Tells its owner when the player steps through.</summary>
[RequireComponent(typeof(Collider))]
public sealed class PortalDoor : MonoBehaviour
{
    internal event Action Entered;

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerController>() != null) Entered?.Invoke();
    }
}
