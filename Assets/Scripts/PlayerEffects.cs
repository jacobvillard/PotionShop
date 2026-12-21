using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Potion effects on the player. PlayerController reads the movement values each frame,
/// and stations read Precision and ExtraMortarHits.
/// </summary>
[RequireComponent(typeof(PlayerController), typeof(CharacterController))]
public sealed class PlayerEffects : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(1f)] private float speedMultiplier = 1.8f;
    [SerializeField, Range(.1f, 1f)] private float poisonMultiplier = .55f;
    [SerializeField, Min(0f)] private float driftHeight = .7f;
    [SerializeField, Min(1f)] private float dashDistance = 3f;
    [SerializeField, Min(1f)] private float teleportRange = 9f;

    [Header("Size")]
    [SerializeField, Range(.2f, 1f)] private float shrunkScale = .45f;
    [Tooltip("The shop's doorways are just under two metres high, so stay below 1.22 at the authored player size.")]
    [SerializeField, Range(1f, 1.22f)] private float grownScale = 1.2f;

    public static PlayerEffects Instance { get; private set; }

    /// <summary>How forgiving the needle and oven timing are. Clarity doubles it.</summary>
    public static float Precision => Instance != null && Instance.Has(PotionEffect.Clarity) ? 2f : 1f;
    public static int ExtraMortarHits => Instance != null && Instance.Has(PotionEffect.Strength) ? 2 : 0;

    public PlayerInteraction Interaction { get; private set; }
    public IReadOnlyDictionary<PotionEffect, float> Active => endTimes;

    private readonly Dictionary<PotionEffect, float> endTimes = new Dictionary<PotionEffect, float>();
    private readonly List<PotionEffect> finished = new List<PotionEffect>();
    private PlayerController player;
    private CharacterController controller;
    private Vector3 authoredScale;
    private Vector3 safePosition;
    private Volume volume;
    private VolumeProfile profile;
    private ColorAdjustments colour;
    private Vignette vignette;
    private LensDistortion distortion;
    private ChromaticAberration aberration;
    private Light glow;

    public bool Has(PotionEffect effect) => endTimes.ContainsKey(effect);

    internal float SpeedMultiplier => (Has(PotionEffect.Speed) ? speedMultiplier : 1f) * (Has(PotionEffect.Poison) ? poisonMultiplier : 1f);
    internal float InputSign => Has(PotionEffect.Confusion) ? -1f : 1f;
    internal float CameraRoll => Has(PotionEffect.Confusion) ? Mathf.Sin(Time.time * 1.7f) * 9f
        : Has(PotionEffect.Poison) ? Mathf.Sin(Time.time * 1.1f) * 4f : 0f;
    internal bool CanRise => Has(PotionEffect.Levitation);
    internal bool CanDash => Has(PotionEffect.Dash);
    internal bool CanPhase => Has(PotionEffect.PhaseWalk);
    internal float DashDistance => dashDistance;
    internal float JumpHeight => Has(PotionEffect.Jump) ? player.JumpHeight : Has(PotionEffect.FeatherFall) ? driftHeight : 0f;
    internal float FallGravity => Has(PotionEffect.FeatherFall) ? .12f : 1f;

    private void Awake()
    {
        Instance = this;
        player = GetComponent<PlayerController>();
        controller = GetComponent<CharacterController>();
        Interaction = GetComponentInChildren<PlayerInteraction>();
        authoredScale = transform.localScale;
        safePosition = transform.position;
        BuildVolume();
        BuildGlow();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (volume != null) Destroy(volume.gameObject);
        if (profile != null) Destroy(profile);
    }

    /// <summary>Applies a potion. Returns false when it could do nothing, so the bottle is kept.</summary>
    internal bool TryDrink(PotionLook look)
    {
        switch (look.Effect)
        {
            case PotionEffect.Teleport when !TryTeleport():
                ShopHud.Toast("There is nowhere to land that way. Aim at a spot with open floor.");
                return false;
            case PotionEffect.Cleanse:
                End(PotionEffect.Poison);
                End(PotionEffect.Confusion);
                break;
            case PotionEffect.Luck:
                CustomerDirector.Instance?.MakeNextRewardLucky();
                break;
            case PotionEffect.Sleep:
                ShopHud.Blink();
                CustomerDirector.Instance?.SkipWait();
                break;
            case PotionEffect.Shrink:
                End(PotionEffect.Grow);
                break;
            case PotionEffect.Grow:
                End(PotionEffect.Shrink);
                break;
            case PotionEffect.Fate:
                ShopMenus.OpenDestinies();
                break;
        }

        if (look.Seconds > 0f)
            endTimes[look.Effect] = Time.time + look.Seconds;
        PlaytestLog.Event("Drank", look.Recipe);
        ShopHud.Toast(look.Taste);
        return true;
    }

    private void Update()
    {
        finished.Clear();
        foreach (KeyValuePair<PotionEffect, float> effect in endTimes)
            if (Time.time >= effect.Value) finished.Add(effect.Key);
        foreach (PotionEffect effect in finished) End(effect);

        UpdateSize();
        if (CanPhase && IsClear(transform.position, transform.localScale.y) && IsIndoors(transform.position))
            safePosition = transform.position;
        UpdateVisuals();
    }

    private void End(PotionEffect effect)
    {
        if (!endTimes.Remove(effect) || effect != PotionEffect.PhaseWalk) return;
        // Never leave the player inside a wall or outside the shop.
        if (!IsClear(transform.position, transform.localScale.y) || !IsIndoors(transform.position))
            MoveTo(safePosition);
    }

    private void UpdateSize()
    {
        float target = Has(PotionEffect.Shrink) ? shrunkScale : Has(PotionEffect.Grow) ? grownScale : 1f;
        float current = transform.localScale.y / authoredScale.y;
        if (Mathf.Approximately(current, target)) return;

        float next = Mathf.MoveTowards(current, target, Time.deltaTime * 1.5f);
        // Keep the feet on the floor while the capsule changes height.
        Vector3 position = transform.position + Vector3.up * ((next - current) * authoredScale.y * controller.height * .5f);
        // Under a table the player simply stays small until there is room.
        if (next > current && !IsClear(position, next * authoredScale.y)) return;
        controller.enabled = false;
        transform.localScale = authoredScale * next;
        transform.position = position;
        controller.enabled = true;
    }

    private bool TryTeleport()
    {
        Transform view = player.CameraTransform;
        float distance = teleportRange;
        foreach (RaycastHit hit in Physics.RaycastAll(view.position, view.forward, teleportRange, ~0, QueryTriggerInteraction.Ignore))
            if (!IsOwn(hit.collider)) distance = Mathf.Min(distance, hit.distance);

        float halfHeight = controller.height * transform.localScale.y * .5f;
        for (float step = distance - .25f; step > .75f; step -= .25f)
        {
            Vector3 point = view.position + view.forward * step;
            if (!FindFloor(point, out Vector3 floor)) continue;
            Vector3 landing = floor + Vector3.up * (halfHeight + controller.skinWidth);
            // A blink on the spot would waste the potion.
            if (Vector3.ProjectOnPlane(landing - transform.position, Vector3.up).magnitude < 1f) continue;
            if (!IsClear(landing, transform.localScale.y) || !IsIndoors(landing)) continue;
            MoveTo(landing);
            return true;
        }
        return false;
    }

    internal void MoveTo(Vector3 position)
    {
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
        safePosition = position;
    }

    private bool FindFloor(Vector3 from, out Vector3 floor)
    {
        floor = default;
        float nearest = float.MaxValue;
        foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance >= nearest || IsOwn(hit.collider)) continue;
            nearest = hit.distance;
            floor = hit.point;
        }
        return nearest < float.MaxValue;
    }

    private bool IsClear(Vector3 center, float scale)
    {
        float radius = controller.radius * scale * .95f;
        float half = controller.height * scale * .5f - radius;
        // Start just above the soles so the floor itself does not count.
        Vector3 bottom = center + Vector3.down * (half - .06f);
        foreach (Collider other in Physics.OverlapCapsule(bottom, center + Vector3.up * half, radius, ~0, QueryTriggerInteraction.Ignore))
            if (!IsOwn(other) && (other.attachedRigidbody == null || other.attachedRigidbody.isKinematic)) return false;
        return true;
    }

    /// <summary>Somewhere the player may stand: under the shop's roof, or on the ground of a small world.</summary>
    private bool IsIndoors(Vector3 position) =>
        (PortalGate.IsAway || Physics.Raycast(position, Vector3.up, 8f, ~0, QueryTriggerInteraction.Ignore)) && FindFloor(position, out _);

    private bool IsOwn(Collider other) =>
        other.transform.IsChildOf(transform) ||
        other.attachedRigidbody != null && Interaction.IsHolding(other.attachedRigidbody);

    private void BuildVolume()
    {
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        colour = profile.Add<ColorAdjustments>();
        vignette = profile.Add<Vignette>();
        distortion = profile.Add<LensDistortion>();
        aberration = profile.Add<ChromaticAberration>();
        foreach (VolumeComponent component in profile.components) component.active = false;

        volume = new GameObject("Potion effect volume").AddComponent<Volume>();
        volume.priority = 50f;
        volume.sharedProfile = profile;
        // Match whichever layer the gameplay camera reads its volumes from.
        var cameraData = GetComponentInChildren<Camera>().GetUniversalAdditionalCameraData();
        cameraData.renderPostProcessing = true;
        int mask = cameraData.volumeLayerMask;
        for (int layer = 0; layer < 32; layer++)
        {
            if ((mask & (1 << layer)) == 0) continue;
            volume.gameObject.layer = layer;
            break;
        }
    }

    private void BuildGlow()
    {
        glow = new GameObject("Potion glow").AddComponent<Light>();
        glow.transform.SetParent(GetComponent<PlayerController>().CameraTransform, false);
        glow.type = LightType.Point;
        glow.shadows = LightShadows.None;
        glow.intensity = 0f;
        glow.enabled = false;
    }

    private void UpdateVisuals()
    {
        bool night = Has(PotionEffect.NightVision), invisible = Has(PotionEffect.Invisibility);
        bool poison = Has(PotionEffect.Poison), confused = Has(PotionEffect.Confusion), phase = Has(PotionEffect.PhaseWalk);
        bool spirits = Has(PotionEffect.SpiritSight);

        colour.active = night || invisible || poison || phase || spirits;
        colour.postExposure.Override(night ? 1.6f : 0f);
        colour.saturation.Override(invisible || phase ? -60f : spirits ? -35f : poison ? -15f : 0f);
        colour.colorFilter.Override(night ? new Color(.72f, 1f, .76f) : poison ? new Color(.78f, 1f, .6f)
            : phase ? new Color(.72f, .95f, 1f) : spirits ? new Color(.8f, .95f, .98f) : Color.white);
        vignette.active = invisible || phase || poison || spirits;
        vignette.intensity.Override(invisible ? .42f : .34f);
        vignette.color.Override(invisible || phase ? new Color(.75f, .88f, .92f) : spirits ? new Color(.2f, .45f, .5f) : new Color(.16f, .3f, 0f));
        distortion.active = confused;
        distortion.intensity.Override(Mathf.Sin(Time.time * 1.3f) * .35f);
        aberration.active = confused || phase || Has(PotionEffect.Speed);
        aberration.intensity.Override(confused ? .9f : .35f);

        float target = Has(PotionEffect.Glow) ? 2.4f : night ? .7f : 0f;
        glow.intensity = Mathf.MoveTowards(glow.intensity, target, Time.deltaTime * 3f);
        glow.enabled = glow.intensity > 0f;
        glow.range = night ? 12f : 7f;
        glow.color = Has(PotionEffect.Glow) ? new Color(1f, .8f, .42f) : new Color(.7f, 1f, .8f);
    }
}
