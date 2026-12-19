using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// The root of a world prefab. It is created when the player steps through the portal and removed on the way back,
/// so every trip has a fresh set of ingredients in new places.
/// </summary>
public sealed class SmallWorld : MonoBehaviour
{
    [Serializable]
    private sealed class Growth
    {
        public Petal ingredient;
        [Min(1)] public int perTrip = 3;
        public WildHabit habit;
        [Tooltip("Each trip uses a random few of these places.")]
        public Transform[] places;
        [Tooltip("Something that hides the ingredient until it is dug out, such as a log or a block of ice.")]
        public GameObject cover;
        [Min(1)] public int digs = 1;
    }

    [SerializeField] private string worldId;
    [SerializeField] private Transform arrival;
    [SerializeField] private Growth[] growths;
    [Tooltip("What sunlit and moonlit ingredients wait for: the sunbeam or the wisp.")]
    [SerializeField] private Transform wanderingLight;
    [SerializeField, Min(.1f)] private float lightRadius = 2.6f;
    [Tooltip("Falling below this local height puts the player back at the portal.")]
    [SerializeField] private float fallHeight = -3f;

    [Header("Air")]
    [SerializeField] private Color ambient = Color.grey;
    [SerializeField] private Color fogColour = Color.grey;
    [SerializeField, Min(0f)] private float fogDensity = .02f;

    private int remaining;

    public WorldInfo Info => WorldCatalog.Find(worldId);
    public Transform Arrival => arrival;
    internal Color Ambient => ambient;
    internal Color FogColour => fogColour;
    internal float FogDensity => fogDensity;
    internal int Remaining => remaining;

    internal bool IsLit(Vector3 point) => wanderingLight != null &&
        Vector3.ProjectOnPlane(point - wanderingLight.position, Vector3.up).sqrMagnitude < lightRadius * lightRadius;

    internal bool HasFallen(Vector3 point) => point.y < transform.position.y + fallHeight;

    private void Start()
    {
        foreach (Growth growth in growths)
        {
            // Only ingredients that an open formula can use are worth the walk.
            if (growth.ingredient == null || !WorldCatalog.IsWanted(growth.ingredient.RareSpecies)) continue;
            foreach (Transform place in Pick(growth.places, growth.perTrip))
            {
                var wild = new GameObject(growth.ingredient.RareSpecies).AddComponent<WildIngredient>();
                wild.transform.SetParent(place, false);
                wild.Grow(this, growth.ingredient, growth.habit, growth.cover, growth.digs);
                remaining++;
            }
        }
    }

    internal void Picked(string species)
    {
        remaining--;
        ShopProgress.ChangeRareStock(species, 1);
        PlaytestLog.Event("Picked", RareIngredients.DisplayName(species));
        ShopHud.Toast(remaining > 0
            ? $"{RareIngredients.DisplayName(species)} sent to your rack. {remaining} more to find here."
            : $"{RareIngredients.DisplayName(species)} sent to your rack. That is everything for this trip.");
    }

    private static IEnumerable<Transform> Pick(Transform[] places, int count) =>
        places.Where(place => place != null).OrderBy(_ => UnityEngine.Random.value).Take(count);
}
