using System.Collections;
using UnityEngine;

/// <summary>
/// One visitor. Walks in, waits at the counter for as long as it takes, accepts the right potion and leaves.
/// The model is any prefab with children named Body, Head, ArmL, ArmR, LegL and LegR.
/// </summary>
[RequireComponent(typeof(CapsuleCollider))]
public sealed class Customer : MonoBehaviour, IInteractable
{
    [Tooltip("Matches an id in CustomerStories.json. Leave empty for a regular.")]
    [SerializeField] private string storyId;
    [SerializeField, Min(.1f)] private float walkSpeed = 1.15f;
    [Tooltip("How much the arms shake, in degrees. Aldrice calms down as his story goes on.")]
    [SerializeField, Min(0f)] private float tremble;
    [Tooltip("Coloured per visit, so one regular model can play several people.")]
    [SerializeField] private Renderer[] tintedParts;

    private CapsuleCollider shape;
    private Transform body, head, armL, armR, legL, legR;
    private CustomerDirector director;
    private CustomerRequest request;
    private Transform player;
    private Vector3 bodyRest;
    private float stride, walking, nod;
    private bool greeted, served;

    public string StoryId => storyId;
    public string DisplayName => request?.Name ?? name;
    public bool CanTalk { get; private set; }
    public CustomerRequest Request => request;

    private void Awake()
    {
        shape = GetComponent<CapsuleCollider>();
        body = Find("Body");
        head = Find("Head");
        armL = Find("ArmL");
        armR = Find("ArmR");
        legL = Find("LegL");
        legR = Find("LegR");
        if (body != null) bodyRest = body.localPosition;
    }

    internal void Begin(CustomerDirector owner, CustomerRequest visit, Color? tint)
    {
        director = owner;
        request = visit;
        if (PlayerController.Instance != null) player = PlayerController.Instance.transform;
        tremble *= Mathf.Max(0f, 1f - visit.Step * .28f);
        if (tint.HasValue)
            foreach (Renderer part in tintedParts)
                if (part != null) part.material.color = tint.Value;
        StartCoroutine(Visit());
    }

    private IEnumerator Visit()
    {
        shape.enabled = false;
        yield return director.OpenDoor();
        for (int i = 1; i < director.PathLength; i++) yield return WalkTo(director.PathPoint(i));
        director.CloseDoor();
        yield return Turn(director.CounterFacing);
        shape.enabled = true;
        CanTalk = true;
        ShopHud.Say(request.Name, PlayerEffects.Instance != null && PlayerEffects.Instance.Has(PotionEffect.Invisibility)
            ? "Hello? The counter's floating things about by itself. I'll wait." : request.Greeting);

        while (!served) yield return null;

        CanTalk = false;
        yield return new WaitForSeconds(3.5f);
        shape.enabled = false;
        for (int i = director.PathLength - 2; i >= 0; i--)
        {
            if (i == 0) yield return director.OpenDoor();
            yield return WalkTo(director.PathPoint(i));
        }
        director.CloseDoor();
        director.Finished(this);
        Destroy(gameObject);
    }

    public void Interact()
    {
        if (!CanTalk) return;
        nod = 1f;
        // The greeting stays readable on the first press, and the request follows on the next.
        ShopHud.Say(request.Name, greeted || request.Greeting.Length == 0 ? request.Ask : $"{request.Greeting}\n{request.Ask}");
        greeted = true;
        director.MarkAsked();
    }

    /// <summary>Takes the right potion. The wrong one stays in the player's hand.</summary>
    internal void Offer(PotionBottle potion, PlayerInteraction from)
    {
        if (!CanTalk || served) return;
        if (!string.Equals(potion.RecipeName, request.Potion, System.StringComparison.OrdinalIgnoreCase))
        {
            ShopHud.Say(request.Name, $"{request.Wrong} ({request.Potion}, please.)");
            PlaytestLog.Event("Customer", $"{request.Name} was offered {potion.RecipeName} instead of {request.Potion}");
            return;
        }

        served = true;
        nod = 1f;
        from.ConsumeHeld(potion.gameObject);
        ShopHud.Say(request.Name, request.Thanks);
        director.Served(request);
    }

    private IEnumerator WalkTo(Vector3 target)
    {
        while (true)
        {
            Vector3 offset = target - transform.position;
            offset.y = 0f;
            if (offset.magnitude < .04f) break;
            walking = Mathf.MoveTowards(walking, 1f, Time.deltaTime * 5f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(offset), 300f * Time.deltaTime);
            transform.position += Vector3.ClampMagnitude(offset, walkSpeed * Time.deltaTime);
            yield return null;
        }
    }

    private IEnumerator Turn(Quaternion facing)
    {
        while (Quaternion.Angle(transform.rotation, facing) > 1f)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 240f * Time.deltaTime);
            walking = Mathf.MoveTowards(walking, 0f, Time.deltaTime * 4f);
            yield return null;
        }
    }

    private void LateUpdate()
    {
        if (shape.enabled) walking = Mathf.MoveTowards(walking, 0f, Time.deltaTime * 4f);
        stride += walkSpeed * 6.5f * walking * Time.deltaTime;
        float swing = Mathf.Sin(stride) * 32f * walking;
        float shake = tremble * (Mathf.PerlinNoise(Time.time * 14f, 0f) - .5f) * 2f;
        Rotate(legL, swing);
        Rotate(legR, -swing);
        Rotate(armL, -swing * .8f + shake);
        Rotate(armR, swing * .8f - shake);
        if (body != null)
            body.localPosition = bodyRest + Vector3.up *
                (Mathf.Abs(Mathf.Sin(stride)) * .025f * walking + Mathf.Sin(Time.time * 1.8f) * .006f);

        if (head == null) return;
        nod = Mathf.MoveTowards(nod, 0f, Time.deltaTime * 1.4f);
        Quaternion look = Quaternion.Euler(Mathf.Sin(nod * Mathf.PI * 2f) * 12f, 0f, 0f);
        if (walking < .1f && player != null)
        {
            Vector3 toPlayer = transform.InverseTransformPoint(player.position + Vector3.up * .4f) - transform.InverseTransformPoint(head.position);
            float yaw = Mathf.Clamp(Mathf.Atan2(toPlayer.x, toPlayer.z) * Mathf.Rad2Deg, -65f, 65f);
            look = Quaternion.Euler(0f, yaw, 0f) * look;
        }
        head.localRotation = Quaternion.Slerp(head.localRotation, look, Time.deltaTime * 6f);
    }

    private static void Rotate(Transform part, float angle)
    {
        if (part != null) part.localRotation = Quaternion.Euler(angle, 0f, 0f);
    }

    private Transform Find(string part)
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
            if (child.name == part) return child;
        return null;
    }
}
