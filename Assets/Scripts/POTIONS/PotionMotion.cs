using UnityEngine;

/// <summary>
/// Gives a loose bottle a life of its own: Jump hops, Speed runs about on little legs, Levitation hovers.
/// It stops while the bottle is shelved, and stays near where the player left it.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class PotionMotion : MonoBehaviour
{
    [SerializeField] private PotionMotionStyle style;
    [SerializeField, Min(.1f)] private float roamRadius = .6f;
    [SerializeField, Min(0f)] private float runSpeed = .55f;
    [SerializeField, Min(0f)] private float hopSpeed = 2.1f;
    [Tooltip("Hip pivots used by the running style. Local X is the swing axis.")]
    [SerializeField] private Transform leftLeg;
    [SerializeField] private Transform rightLeg;
    [SerializeField, Min(0f)] private float legLength = .075f;

    private static readonly Quaternion Upright = Quaternion.Euler(-90f, 0f, 0f);
    private readonly RaycastHit[] hits = new RaycastHit[8];

    private Rigidbody body;
    private Collider shape;
    private PlayerInteraction player;
    private Vector3 home;
    private float heading;
    private float nextChange;
    private bool resting;
    private bool wasLoose;
    private float stride;

    private bool IsHeld => player != null && player.IsHolding(body);

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        shape = GetComponent<Collider>();
    }

    private void Start() => player = FindAnyObjectByType<PlayerInteraction>();

    private void FixedUpdate()
    {
        if (body.isKinematic || IsHeld)
        {
            wasLoose = false;
            return;
        }

        if (!wasLoose)
        {
            wasLoose = true;
            home = body.position;
            heading = Random.Range(0f, 360f);
            nextChange = Time.time + Random.Range(.4f, .9f);
        }

        // A bottle that fell settles in its new place instead of straining towards the old one.
        if (Mathf.Abs(body.position.y - home.y) > .5f) home = body.position;

        switch (style)
        {
            case PotionMotionStyle.Hop: Hop(); break;
            case PotionMotionStyle.Run: Run(); break;
            case PotionMotionStyle.Hover: Hover(); break;
        }
    }

    private void Hop()
    {
        Bounds bounds = shape.bounds;
        bool grounded = FindGround(bounds.center, bounds.extents.y + .03f, out _);
        TurnUpright(heading, grounded ? 10f : 6f);
        if (!grounded || Time.time < nextChange) return;

        nextChange = Time.time + Random.Range(.7f, 1.5f);
        Vector3 direction = PickDirection();
        // Hop on the spot rather than off an edge.
        if (!FindGround(bounds.center + direction * .3f, bounds.extents.y + .2f, out _))
            direction = Vector3.zero;
        heading = direction == Vector3.zero ? heading + 90f : Quaternion.LookRotation(direction).eulerAngles.y;
        body.linearVelocity = direction * .45f + Vector3.up * (hopSpeed * Random.Range(.8f, 1.15f));
    }

    private void Run()
    {
        Bounds bounds = shape.bounds;
        if (!FindGround(bounds.center, bounds.extents.y + legLength + .12f, out RaycastHit ground))
        {
            TurnUpright(heading, 6f);
            return;
        }

        if (Time.time >= nextChange)
        {
            resting = !resting;
            nextChange = Time.time + (resting ? Random.Range(.8f, 1.6f) : Random.Range(1.8f, 3.5f));
            heading = Quaternion.LookRotation(PickDirection()).eulerAngles.y;
        }

        Vector3 forward = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
        bool blocked = !FindGround(bounds.center + forward * .14f, bounds.extents.y + legLength + .15f, out _) ||
            body.SweepTest(forward, out _, .08f, QueryTriggerInteraction.Ignore);
        Vector3 back = Flat(home - body.position);
        if (blocked || back.magnitude > roamRadius && Vector3.Dot(forward, back) < 0f)
            heading += 220f * Time.fixedDeltaTime;
        else if (!resting)
            heading += Mathf.Sin(Time.time * 2.3f) * 70f * Time.fixedDeltaTime;

        float speed = resting || blocked ? 0f : runSpeed;
        stride += (speed * 34f + (resting ? 2f : 0f)) * Time.fixedDeltaTime;

        // The legs carry the bottle, so hold it above the ground instead of letting it rest.
        float target = ground.point.y + bounds.extents.y + legLength + Mathf.Abs(Mathf.Sin(stride)) * .012f;
        Vector3 velocity = forward * speed;
        velocity.y = Mathf.Clamp((target - bounds.center.y) * 14f, -1.5f, 1.5f);
        body.linearVelocity = velocity;
        body.angularVelocity = Vector3.zero;
        float roll = Mathf.Sin(stride) * (resting ? 4f : 13f);
        Quaternion pose = Quaternion.Euler(0f, heading, 0f) * Quaternion.Euler(resting ? 0f : 8f, 0f, roll) * Upright;
        body.MoveRotation(Quaternion.Slerp(body.rotation, pose, 12f * Time.fixedDeltaTime));
    }

    private void Hover()
    {
        float target = home.y + .22f + Mathf.Sin(Time.time * 1.3f) * .05f;
        Vector3 drift = Vector3.ClampMagnitude(Flat(home - body.position), .2f);
        body.linearVelocity = new Vector3(drift.x, Mathf.Clamp((target - body.position.y) * 3f, -.5f, .5f), drift.z);
        TurnUpright(Time.time * 18f, 3f);
    }

    private void LateUpdate()
    {
        if (leftLeg == null || rightLeg == null) return;

        float size = Mathf.MoveTowards(leftLeg.localScale.x, body.isKinematic ? 0f : 1f, Time.deltaTime * 5f);
        leftLeg.localScale = rightLeg.localScale = Vector3.one * size;
        bool held = IsHeld;
        // In the hand the legs keep kicking.
        if (held) stride += 16f * Time.deltaTime;
        float swing = Mathf.Sin(stride) * (resting && !held ? 5f : 48f);
        leftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
        rightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
    }

    private Vector3 PickDirection()
    {
        Vector2 random = Random.insideUnitCircle.normalized;
        Vector3 direction = new Vector3(random.x, 0f, random.y) + Flat(home - body.position) / roamRadius * 1.5f;
        return direction.sqrMagnitude > .001f ? direction.normalized : Vector3.forward;
    }

    private void TurnUpright(float yaw, float strength)
    {
        Quaternion pose = Quaternion.Euler(0f, yaw, 0f) * Upright;
        body.angularVelocity = Vector3.zero;
        body.MoveRotation(Quaternion.Slerp(body.rotation, pose, strength * Time.fixedDeltaTime));
    }

    private bool FindGround(Vector3 from, float distance, out RaycastHit nearest)
    {
        nearest = default;
        float best = float.MaxValue;
        int count = Physics.RaycastNonAlloc(from, Vector3.down, hits, distance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].rigidbody == body || hits[i].distance >= best) continue;
            best = hits[i].distance;
            nearest = hits[i];
        }
        return best < float.MaxValue;
    }

    private static Vector3 Flat(Vector3 value) => new Vector3(value.x, 0f, value.z);
}
