using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The portal arch in the shop. A staff blast opens it, another turns it to the next world, and walking in travels there.
/// The world is a prefab that exists only while the player is inside it.
/// </summary>
public sealed class PortalGate : MonoBehaviour, IStaffable, IInteractable
{
    [Serializable]
    private sealed class Destination
    {
        public SmallWorld world;
        [Tooltip("Particles shown in the arch while it leads here.")]
        public GameObject effect;
        public Material surface;
    }

    [SerializeField] private Destination[] destinations;
    [SerializeField] private Renderer surface;
    [SerializeField] private PortalDoor door;
    [Tooltip("Where the player stands after coming back.")]
    [SerializeField] private Transform exit;
    [SerializeField] private TextMeshPro sign;
    [SerializeField] private Light glow;
    [SerializeField] private AudioClip openSfx;
    [SerializeField] private AudioClip travelSfx;

    // Far enough away that no shop light, sound or collider reaches a world.
    private static readonly Vector3 WorldOrigin = new Vector3(600f, 0f, 0f);
    private const float FadeSeconds = .45f;

    private int selected = -1;
    private SmallWorld world;
    private bool travelling;

    private AmbientMode shopAmbientMode;
    private Color shopAmbient, shopFogColour;
    private FogMode shopFogMode;
    private float shopFogDensity;
    private bool shopFog, shopCulling;

    public static PortalGate Instance { get; private set; }
    /// <summary>The world the player is in, or null while they are in the shop.</summary>
    internal static WorldInfo CurrentWorld => Instance != null && Instance.world != null ? Instance.world.Info : null;
    internal static bool IsAway => CurrentWorld != null;

    internal bool IsOpen => selected >= 0;
    internal WorldInfo Selected => selected >= 0 ? destinations[selected].world.Info : null;
    internal SmallWorld World => world;

    private void Awake()
    {
        Instance = this;
        door.Entered += Enter;
        Show();
    }

    private void OnDestroy()
    {
        door.Entered -= Enter;
        if (Instance == this) Instance = null;
    }

    public void GetStaffedBiatch() => TurnToNext();

    public void Interact()
    {
        if (IsOpen) TurnToNext();
        else ShopHud.Toast("The arch is asleep. Use the staff on it.");
    }

    private void TurnToNext()
    {
        if (travelling) return;
        int[] open = Enumerable.Range(0, destinations.Length).Where(index => destinations[index].world.Info.IsOpen).ToArray();
        if (open.Length == 0)
        {
            ShopHud.Toast("The arch hums, then goes quiet. Brew a Health potion and it will have somewhere to lead.");
            return;
        }

        int next = open.Where(index => index > selected).DefaultIfEmpty(open[0]).First();
        if (next == selected)
        {
            ShopHud.Toast($"{Selected.Name} is the only world in reach for now. New formulas open more.");
            return;
        }
        Select(next);
    }

    internal void Select(int index)
    {
        selected = index;
        SfxAudio.PlayAt(openSfx, transform.position, .8f);
        WorldFx.Burst(surface.transform.position, Selected.Colour, 60, 2.5f);
        PlaytestLog.Event("Station", $"Portal arch: turned to {Selected.Name}");
        Show();
    }

    private void Show()
    {
        for (int i = 0; i < destinations.Length; i++)
            if (destinations[i].effect != null) destinations[i].effect.SetActive(i == selected);
        surface.enabled = IsOpen;
        if (IsOpen) surface.sharedMaterial = destinations[selected].surface;
        glow.enabled = IsOpen;
        if (IsOpen) glow.color = Selected.Colour;
        sign.text = IsOpen
            ? $"{Selected.Name}\n<size=60%>{string.Join(", ", Selected.Species.Where(WorldCatalog.IsWanted).Select(RareIngredients.DisplayName))}</size>"
            : string.Empty;
    }

    private void Enter()
    {
        if (IsOpen && !travelling && world == null) StartCoroutine(Travel(true));
    }

    internal void Leave()
    {
        if (!travelling && world != null) StartCoroutine(Travel(false));
    }

    private IEnumerator Travel(bool away)
    {
        travelling = true;
        PlayerController player = PlayerController.Instance;
        player.enabled = false;
        SfxAudio.PlayAt(travelSfx, player.transform.position, .8f);
        ShopHud.Fade(1f, FadeSeconds);
        yield return new WaitForSeconds(FadeSeconds);

        if (away)
        {
            world = Instantiate(destinations[selected].world, WorldOrigin, Quaternion.identity);
            world.GetComponentInChildren<PortalDoor>().Entered += Leave;
            RememberShopAir();
            ApplyWorldAir();
            PlacePlayer(player, world.Arrival);
            PlaytestLog.Event("Portal", $"To {world.Info.Name}");
            ShopHud.Toast(world.Info.Hint);
        }
        else
        {
            string name = world.Info.Name;
            int left = world.Remaining;
            BringLooseThingsHome();
            PlacePlayer(player, exit);
            RestoreShopAir();
            Destroy(world.gameObject);
            world = null;
            PlaytestLog.Event("Portal", $"Back from {name} with {left} left behind");
        }

        // Let the new place render once before the fade lifts.
        yield return null;
        player.enabled = true;
        ShopHud.Fade(0f, FadeSeconds);
        travelling = false;
    }

    private void Update()
    {
        if (world == null || travelling || PlayerController.Instance == null) return;
        if (!world.HasFallen(PlayerController.Instance.transform.position)) return;
        PlacePlayer(PlayerController.Instance, world.Arrival);
        ShopHud.Blink();
        ShopHud.Toast("The world sets you back down by the portal.");
        PlaytestLog.Event("Portal", $"Fell in {world.Info.Name}");
    }

    internal static void PlacePlayer(PlayerController player, Transform spot)
    {
        Vector3 from = player.transform.position;
        float feet = player.GetComponent<CharacterController>().height * player.transform.localScale.y * .5f;
        player.transform.rotation = Quaternion.Euler(0f, spot.eulerAngles.y, 0f);
        PlayerEffects.Instance.MoveTo(spot.position + Vector3.up * (feet + .05f));
        // Whatever is in the player's hand comes along.
        PlayerEffects.Instance.Interaction.MoveHeld(player.transform.position - from);
    }

    /// <summary>Anything put down in the world, such as the staff, comes back to the arch.</summary>
    private void BringLooseThingsHome()
    {
        int count = 0;
        foreach (Rigidbody body in FindObjectsByType<Rigidbody>())
        {
            if (body.transform.IsChildOf(world.transform) || PlayerEffects.Instance.Interaction.IsHolding(body) ||
                Vector3.Distance(body.position, WorldOrigin) > 300f)
                continue;
            Vector3 spot = exit.position + exit.right * (.35f * (count % 3 - 1)) + Vector3.up * (.5f + .25f * (count / 3));
            count++;
            body.transform.position = body.position = spot;
            if (body.isKinematic) continue;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }

    private void RememberShopAir()
    {
        shopAmbientMode = RenderSettings.ambientMode;
        shopAmbient = RenderSettings.ambientLight;
        shopFog = RenderSettings.fog;
        shopFogMode = RenderSettings.fogMode;
        shopFogColour = RenderSettings.fogColor;
        shopFogDensity = RenderSettings.fogDensity;
        shopCulling = PlayerEffects.Instance.Interaction.PlayerCamera.useOcclusionCulling;
    }

    private void ApplyWorldAir()
    {
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = world.Ambient;
        RenderSettings.fog = world.FogDensity > 0f;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = world.FogColour;
        RenderSettings.fogDensity = world.FogDensity;
        // The baked occlusion data only describes the shop.
        PlayerEffects.Instance.Interaction.PlayerCamera.useOcclusionCulling = false;
    }

    private void RestoreShopAir()
    {
        RenderSettings.ambientMode = shopAmbientMode;
        RenderSettings.ambientLight = shopAmbient;
        RenderSettings.fog = shopFog;
        RenderSettings.fogMode = shopFogMode;
        RenderSettings.fogColor = shopFogColour;
        RenderSettings.fogDensity = shopFogDensity;
        PlayerEffects.Instance.Interaction.PlayerCamera.useOcclusionCulling = shopCulling;
    }
}
