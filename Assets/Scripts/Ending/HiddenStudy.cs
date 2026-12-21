using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// The secret behind the honey cupboard. Once every formula is brewed the cupboard swings out from the alchemy
/// room wall, and the door it hid leads to Alderwick's study. The study is a prefab that exists only while the
/// player is in it, far from the shop like the portal worlds.
/// </summary>
public sealed class HiddenStudy : MonoBehaviour
{
    [SerializeField] private Transform cupboard;
    [SerializeField] private Transform chair;
    [SerializeField] private Collider door;
    [Tooltip("Where the player stands after coming back, facing into the alchemy room.")]
    [SerializeField] private Transform exit;
    [SerializeField] private UncleStudy studyPrefab;
    [SerializeField] private AudioClip swingSfx;
    [SerializeField] private AudioClip travelSfx;
    [SerializeField, Min(.5f)] private float swingSeconds = 2.6f;
    [Tooltip("The cupboard swings open once the player can see it from this close, so they watch it move.")]
    [SerializeField, Min(1f)] private float noticeDistance = 6.5f;

    private static readonly Vector3 StudyOrigin = new Vector3(0f, 0f, -600f);
    private const float FadeSeconds = .5f;
    private static readonly Vector3 Step = new Vector3(0f, 0f, .55f);

    public static HiddenStudy Instance { get; private set; }
    internal static bool IsInside => Instance != null && Instance.study != null;
    internal UncleStudy Study => study;
    internal bool IsSwinging => swinging;
    internal Vector3 DoorPosition => door.bounds.center;
    internal Collider Door => door;

    private UncleStudy study;
    private bool swinging, travelling;
    private Vector3 hinge;
    private readonly List<Rigidbody> carried = new List<Rigidbody>();
    private readonly List<Rigidbody> chairLoad = new List<Rigidbody>();

    private AmbientMode shopAmbientMode;
    private Color shopAmbient;
    private bool shopFog, shopCulling;

    private void Awake()
    {
        Instance = this;
        // The back corner beside the door, where a hinge would be if cupboards had them.
        Bounds bounds = BoundsOf(cupboard);
        hinge = new Vector3(bounds.min.x, cupboard.position.y, bounds.min.z);
    }

    private void Start()
    {
        if (UncleEnding.HasOpenedStudy) StartCoroutine(Swing(true));
        RefreshDoor();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (!UncleEnding.IsRevealed)
        {
            if (!UncleEnding.BrewedEverything) return;
            UncleEnding.Reveal();
            ShopHud.Toast("Something heavy shifts in the alchemy room. It sounded like a cupboard.");
        }

        if (!UncleEnding.HasOpenedStudy && !swinging && CanSeeCupboard()) StartCoroutine(Swing(false));
    }

    /// <summary>The cupboard only moves while the player is near enough to watch it, with no wall in between.</summary>
    private bool CanSeeCupboard()
    {
        Camera eye = PlayerEffects.Instance != null ? PlayerEffects.Instance.Interaction.PlayerCamera : null;
        if (eye == null || ShopMenus.IsOpen || IsInside) return false;
        Vector3 from = eye.transform.position, to = BoundsOf(cupboard).center;
        if (Vector3.Distance(from, to) > noticeDistance) return false;
        return !Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(cupboard);
    }

    private void RefreshDoor()
    {
        StudyDoor knob = door.GetComponent<StudyDoor>();
        if (knob == null) knob = door.gameObject.AddComponent<StudyDoor>();
        knob.Study = this;
    }

    /// <summary>Swings the cupboard out from the wall, carrying the honey jars on its shelves.</summary>
    private IEnumerator Swing(bool instantly)
    {
        swinging = true;
        Collect();
        Vector3 chairShift = new Vector3(1.15f, 0f, .85f);
        Vector3 chairStart = chair != null ? chair.position : Vector3.zero;
        Quaternion start = cupboard.rotation;
        Vector3 startPosition = cupboard.position;
        if (!instantly)
        {
            SfxAudio.PlayAt(swingSfx, cupboard.position, 1f);
            PlaytestLog.Event("Ending", "The honey cupboard swings open");
        }

        for (float time = instantly ? swingSeconds : 0f; ; time += Time.deltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / swingSeconds));
            Quaternion turn = Quaternion.Euler(0f, -90f * t, 0f);
            // It turns on its back corner and steps out from the wall, so the whole door is clear.
            cupboard.SetPositionAndRotation(hinge + Step * t + turn * (startPosition - hinge), turn * start);
            if (chair != null) MoveChair(chairStart + chairShift * Mathf.Clamp01(t * 1.6f));
            if (t >= 1f) break;
            yield return null;
        }

        Release();
        if (!instantly)
        {
            UncleEnding.MarkStudyOpened();
            ShopHud.Toast("The honey cupboard has swung out from the wall. There was a door behind it all along.");
        }
        swinging = false;
    }

    private void Collect()
    {
        carried.Clear();
        chairLoad.Clear();
        Bounds shelves = BoundsOf(cupboard);
        shelves.Expand(new Vector3(-.05f, .05f, -.05f));
        Bounds seat = chair != null ? BoundsOf(chair) : default;
        if (chair != null) seat.Expand(new Vector3(.05f, .6f, .05f));
        foreach (Rigidbody body in FindObjectsByType<Rigidbody>())
        {
            if (body.transform.IsChildOf(cupboard) || chair != null && body.transform.IsChildOf(chair)) continue;
            if (shelves.Contains(body.position)) carried.Add(body);
            else if (chair != null && seat.Contains(body.position)) chairLoad.Add(body);
        }
        foreach (Rigidbody body in carried.Concat(chairLoad).Append(chair != null ? chair.GetComponent<Rigidbody>() : null))
        {
            if (body == null) continue;
            body.isKinematic = true;
        }
        foreach (Rigidbody body in carried) body.transform.SetParent(cupboard, true);
    }

    private void MoveChair(Vector3 position)
    {
        Vector3 delta = position - chair.position;
        chair.position = position;
        foreach (Rigidbody body in chairLoad) body.transform.position += delta;
    }

    private void Release()
    {
        foreach (Rigidbody body in carried)
        {
            body.transform.SetParent(null, true);
            body.isKinematic = false;
        }
        foreach (Rigidbody body in chairLoad) body.isKinematic = false;
        if (chair != null && chair.TryGetComponent(out Rigidbody seat)) seat.isKinematic = false;
        if (cupboard.TryGetComponent(out RegenCupboard regen)) regen.MoveSpawns(hinge, Quaternion.Euler(0f, -90f, 0f), Step);
        Physics.SyncTransforms();
    }

    private static Bounds BoundsOf(Transform target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    // Going in and coming back

    internal void Enter()
    {
        if (!UncleEnding.IsRevealed || swinging || travelling || study != null) return;
        if (!UncleEnding.HasOpenedStudy) return;
        StartCoroutine(Travel(true));
    }

    internal void Leave()
    {
        if (!travelling && study != null) StartCoroutine(Travel(false));
    }

    private IEnumerator Travel(bool inside)
    {
        travelling = true;
        PlayerController player = PlayerController.Instance;
        player.enabled = false;
        SfxAudio.PlayAt(travelSfx, player.transform.position, .8f);
        ShopHud.Fade(1f, FadeSeconds);
        yield return new WaitForSeconds(FadeSeconds);

        if (inside)
        {
            study = Instantiate(studyPrefab, StudyOrigin, Quaternion.identity);
            study.Home = this;
            RememberShopAir();
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = study.Ambient;
            RenderSettings.fog = false;
            PlayerEffects.Instance.Interaction.PlayerCamera.useOcclusionCulling = false;
            PortalGate.PlacePlayer(player, study.Arrival);
            PlaytestLog.Event("Ending", "Into the hidden study");
            if (!UncleEnding.HasReadNotes) ShopHud.Toast("Dust, candle smoke and honey. Your uncle's notes are everywhere.");
        }
        else
        {
            BringLooseThingsHome();
            PortalGate.PlacePlayer(player, exit);
            RestoreShopAir();
            Destroy(study.gameObject);
            study = null;
            PlaytestLog.Event("Ending", "Back from the hidden study");
        }

        yield return null;
        player.enabled = true;
        ShopHud.Fade(0f, FadeSeconds);
        travelling = false;
    }

    /// <summary>Whatever was put down in the study comes back to the alchemy room with the player.</summary>
    private void BringLooseThingsHome()
    {
        int count = 0;
        foreach (Rigidbody body in FindObjectsByType<Rigidbody>())
        {
            if (body.transform.IsChildOf(study.transform) || PlayerEffects.Instance.Interaction.IsHolding(body) ||
                Vector3.Distance(body.position, StudyOrigin) > 60f)
                continue;
            Vector3 spot = exit.position + exit.forward * .6f + exit.right * (.3f * (count % 3 - 1)) + Vector3.up * (.5f + .25f * (count / 3));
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
        shopCulling = PlayerEffects.Instance.Interaction.PlayerCamera.useOcclusionCulling;
    }

    private void RestoreShopAir()
    {
        RenderSettings.ambientMode = shopAmbientMode;
        RenderSettings.ambientLight = shopAmbient;
        RenderSettings.fog = shopFog;
        PlayerEffects.Instance.Interaction.PlayerCamera.useOcclusionCulling = shopCulling;
    }
}
