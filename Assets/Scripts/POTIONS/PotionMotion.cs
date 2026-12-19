using UnityEngine;

/// <summary>
/// Gives a loose bottle a life of its own: Jump hops, Speed runs about on little legs, Spirit Sight floats from place to place.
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

    private float restHeight, actStart, actEnd;
    private bool settled, acting;
    private Vector3 goal;

    /// <summary>Jumps to one when the bottle does its trick and fades after. PotionCharm reads these.</summary>
    internal float Beat { get; private set; }
    internal float Sunk { get; private set; }
    internal bool IsDown { get; private set; }
    internal bool IsForetelling { get; private set; }
    internal Vector3 Foretold => goal;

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
            if (Sunk > 0f) shape.isTrigger = false;
            wasLoose = settled = acting = IsDown = IsForetelling = false;
            Sunk = 0f;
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
            case PotionMotionStyle.Flutter: Flutter(); break;
            case PotionMotionStyle.Dart: Dart(); break;
            case PotionMotionStyle.Blink: Blink(); break;
            case PotionMotionStyle.Sink: Sink(); break;
            case PotionMotionStyle.Foretell: Foretell(); break;
            case PotionMotionStyle.Drift: Drift(); break;
            case PotionMotionStyle.Slump: LieDown(80f, 1.2f); break;
            case PotionMotionStyle.Revive: Revive(); break;
            case PotionMotionStyle.Flip: Flip(); break;
            case PotionMotionStyle.Follow: Follow(); break;
            case PotionMotionStyle.Spin: Spin(); break;
            case PotionMotionStyle.Sway: Sway(); break;
            case PotionMotionStyle.Shove: Shove(); break;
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

    /// <summary>Feather Fall: never falls faster than a feather, and lifts itself now and then to do it again.</summary>
    private void Flutter()
    {
        bool onGround = IsGrounded();
        Vector3 velocity = body.linearVelocity;
        if (onGround && Time.time >= nextChange)
        {
            nextChange = Time.time + Random.Range(4.5f, 7f);
            Beat = 1f;
            velocity.y = 2.6f;
        }
        else if (!onGround)
        {
            velocity.y = Mathf.Max(velocity.y, -.28f);
            Vector3 back = Flat(home - body.position);
            velocity.x = Mathf.Sin(Time.time * 2.1f) * .22f + back.x * .5f;
            velocity.z = Mathf.Cos(Time.time * 1.6f) * .16f + back.z * .5f;
        }
        body.linearVelocity = velocity;
        body.angularVelocity = Vector3.zero;
        Quaternion pose = Quaternion.Euler(0f, heading, onGround ? 0f : Mathf.Sin(Time.time * 2.1f) * 22f) * Upright;
        body.MoveRotation(Quaternion.Slerp(body.rotation, pose, 5f * Time.fixedDeltaTime));
    }

    /// <summary>Dash: leans back, then is suddenly somewhere else.</summary>
    private void Dart()
    {
        if (acting)
        {
            float into = Time.time - actStart;
            bool running = into > .45f;
            Vector3 forward = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
            body.angularVelocity = Vector3.zero;
            body.linearVelocity = (running ? forward * 3.6f : Vector3.zero) + Vector3.up * body.linearVelocity.y;
            body.MoveRotation(Quaternion.Euler(0f, heading, 0f) * Quaternion.Euler(running ? 22f : -16f, 0f, 0f) * Upright);
            if (into < .58f) return;
            acting = false;
            Beat = 1f;
            body.linearVelocity = Vector3.zero;
            return;
        }
        TurnUpright(heading, 9f);
        if (Time.time < nextChange || !IsGrounded()) return;
        nextChange = Time.time + Random.Range(2.2f, 4f);
        Vector3 direction = PickDirection();
        // The way has to be clear and end on something solid.
        if (body.SweepTest(direction, out _, .6f, QueryTriggerInteraction.Ignore) || !HasFloorAlong(direction, .62f)) return;
        heading = Quaternion.LookRotation(direction).eulerAngles.y;
        acting = true;
        actStart = Time.time;
    }

    /// <summary>Teleport: gone in a puff, back in another.</summary>
    private void Blink()
    {
        TurnUpright(heading, 5f);
        if (Time.time < nextChange) return;
        nextChange = Time.time + Random.Range(3.5f, 6.5f);
        if (!IsGrounded() || !FindSpot(.9f, .5f, out Vector3 spot)) return;
        Puff();
        body.position = transform.position = spot;
        body.linearVelocity = Vector3.zero;
        Beat = 1f;
        Puff();
    }

    /// <summary>Phase Walk: sinks most of the way into whatever it stands on, thinks, and rises.</summary>
    private void Sink()
    {
        if (!Settle()) return;
        float cycle = Mathf.Repeat(Time.time - actStart, 9f);
        Sunk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((cycle - 3f) / 1.8f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((9f - cycle) / 1.8f));
        shape.isTrigger = Sunk > 0f;
        if (Sunk <= 0f) return;
        body.linearVelocity = Vector3.up * ((restHeight - Sunk * .24f - body.position.y) * 12f);
        TurnUpright(heading, 4f);
    }

    /// <summary>Foresight: shows where it will be, then goes there.</summary>
    private void Foretell()
    {
        TurnUpright(heading, 5f);
        if (acting)
        {
            if (Time.time < actStart) return;
            IsForetelling = false;
            Vector3 left = Flat(goal - body.position);
            body.linearVelocity = Vector3.ClampMagnitude(left * 4f, .55f) + Vector3.up * body.linearVelocity.y;
            if (Time.time > actEnd || left.magnitude < .03f) acting = false;
            return;
        }
        if (Time.time < nextChange || !IsGrounded()) return;
        nextChange = Time.time + Random.Range(6f, 9f);
        if (!FindSpot(.7f, .5f, out goal) || Mathf.Abs(goal.y - body.position.y) > .1f) return;
        Vector3 way = Flat(goal - body.position);
        if (body.SweepTest(way.normalized, out _, way.magnitude, QueryTriggerInteraction.Ignore) || !HasFloorAlong(way.normalized, way.magnitude)) return;
        acting = IsForetelling = true;
        actStart = Time.time + 1.8f;
        actEnd = actStart + 3f;
    }

    /// <summary>Spirit Sight: floats slowly between the floor and the surfaces around where it was left.</summary>
    private void Drift()
    {
        TurnUpright(heading + Time.time * 10f, 2f);
        if (!acting)
        {
            // Even at rest it comes down like a thought.
            if (!IsGrounded()) body.linearVelocity = Vector3.down * .12f;
            if (Time.time < nextChange) return;
            nextChange = Time.time + 1f;
            if (!FindSpot(1.7f, 2.2f, out goal)) return;
            acting = true;
            restHeight = body.position.y;
            actEnd = Time.time + 20f;
        }

        Vector3 flat = Flat(goal - body.position);
        bool above = flat.magnitude < .1f;
        // Over the top first, then down onto the target.
        float height = above ? goal.y : Mathf.Max(goal.y, restHeight) + .28f;
        float climb = height - body.position.y;
        Vector3 velocity = climb > .12f && !above ? Vector3.zero : Vector3.ClampMagnitude(flat, .24f);
        velocity.y = Mathf.Clamp(climb, -.14f, .2f) + Mathf.Sin(Time.time * 1.7f) * .02f;
        body.linearVelocity = velocity;
        if (!(above && body.position.y - goal.y < .025f) && Time.time < actEnd) return;
        acting = false;
        nextChange = Time.time + Random.Range(3f, 6f);
    }

    /// <summary>Resurrection: topples, lies quite still, then stands up in a blaze.</summary>
    private void Revive()
    {
        if (!Settle()) return;
        float cycle = Mathf.Repeat(Time.time - actStart, 11f);
        bool down = cycle > 5f && cycle < 9f;
        if (down) LieDown(86f, 5f);
        else TurnUpright(heading, 7f);
        if (IsDown && !down)
        {
            Beat = 1f;
            body.linearVelocity = Vector3.up * 1.5f;
            Puff();
        }
        IsDown = down;
    }

    /// <summary>Luck: tosses itself like a coin.</summary>
    private void Flip()
    {
        const float flight = .5f;
        if (acting)
        {
            float turned = Mathf.Clamp01((Time.time - actStart) / flight);
            body.angularVelocity = Vector3.zero;
            body.MoveRotation(Quaternion.Euler(0f, heading, 0f) * Quaternion.Euler(360f * turned, 0f, 0f) * Upright);
            if (turned < 1f) return;
            acting = false;
            Beat = 1f;
            nextChange = Time.time + Random.Range(3.5f, 6.5f);
            return;
        }
        TurnUpright(heading, 9f);
        if (Time.time < nextChange || !IsGrounded()) return;
        acting = true;
        actStart = Time.time;
        body.linearVelocity = Vector3.up * (-Physics.gravity.y * flight * .5f);
    }

    /// <summary>Love: shuffles after the player, as far as it dares.</summary>
    private void Follow()
    {
        Vector3 way = player != null ? Flat(player.transform.position - body.position) : Vector3.zero;
        if (way.magnitude > .01f) heading = Mathf.LerpAngle(heading, Quaternion.LookRotation(way).eulerAngles.y, 3f * Time.fixedDeltaTime);
        Vector3 forward = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
        bool keen = way.magnitude > 1.1f && way.magnitude < 4f && Flat(body.position + forward * .1f - home).magnitude < 1.6f &&
            IsGrounded() && HasFloorAlong(forward, .16f) && !body.SweepTest(forward, out _, .06f, QueryTriggerInteraction.Ignore);
        stride += Time.fixedDeltaTime * (keen ? 9f : 2.5f);
        if (keen) body.linearVelocity = forward * .28f + Vector3.up * body.linearVelocity.y;
        body.angularVelocity = Vector3.zero;
        Quaternion pose = Quaternion.Euler(0f, heading, Mathf.Sin(stride) * (keen ? 11f : 4f)) * Upright;
        body.MoveRotation(Quaternion.Slerp(body.rotation, pose, 9f * Time.fixedDeltaTime));
    }

    /// <summary>Confusion: reels like a top about to fall.</summary>
    private void Spin()
    {
        if (!IsGrounded()) return;
        float dizzy = .5f + .5f * Mathf.Sin(Time.time * .7f);
        heading += Mathf.Lerp(60f, 420f, dizzy) * Time.fixedDeltaTime;
        body.angularVelocity = Vector3.zero;
        Quaternion lean = Quaternion.AngleAxis(Mathf.Lerp(3f, 17f, dizzy), new Vector3(Mathf.Cos(Time.time * 3.1f), 0f, Mathf.Sin(Time.time * 3.1f)));
        body.MoveRotation(Quaternion.Slerp(body.rotation, lean * Quaternion.Euler(0f, heading, 0f) * Upright, 10f * Time.fixedDeltaTime));
    }

    /// <summary>Content: rocks from side to side, humming if it could.</summary>
    private void Sway()
    {
        if (!IsGrounded()) return;
        body.angularVelocity = Vector3.zero;
        body.MoveRotation(Quaternion.Slerp(body.rotation, Quaternion.Euler(0f, heading, Mathf.Sin(Time.time * 1.9f) * 11f) * Upright, 8f * Time.fixedDeltaTime));
    }

    /// <summary>Strength: flexes, and nudges whatever stands too close.</summary>
    private void Shove()
    {
        TurnUpright(heading, 5f);
        if (Time.time < nextChange) return;
        nextChange = Time.time + Random.Range(3f, 5.5f);
        Beat = 1f;
        foreach (Collider near in Physics.OverlapSphere(body.position, .34f, ~0, QueryTriggerInteraction.Ignore))
        {
            Rigidbody other = near.attachedRigidbody;
            if (other == null || other == body || other.isKinematic || player != null && player.IsHolding(other)) continue;
            other.AddForce(Flat(other.position - body.position).normalized * .4f, ForceMode.VelocityChange);
        }
    }

    private void LieDown(float tilt, float strength)
    {
        if (!IsGrounded()) return;
        body.linearVelocity = Vector3.up * Mathf.Min(body.linearVelocity.y, 0f);
        body.angularVelocity = Vector3.zero;
        Quaternion pose = Quaternion.Euler(0f, heading, 0f) * Quaternion.Euler(0f, 0f, tilt) * Upright;
        body.MoveRotation(Quaternion.Slerp(body.rotation, pose, strength * Time.fixedDeltaTime));
    }

    private bool IsGrounded() => FindGround(shape.bounds.center, shape.bounds.extents.y + .04f, out _);

    /// <summary>True once the bottle has come to rest after being put down.</summary>
    private bool Settle()
    {
        if (settled) return true;
        TurnUpright(heading, 6f);
        if (!IsGrounded() || body.linearVelocity.magnitude > .08f || Time.time < nextChange) return false;
        settled = true;
        restHeight = body.position.y;
        actStart = Time.time;
        return true;
    }

    private bool HasFloorAlong(Vector3 direction, float distance)
    {
        Bounds bounds = shape.bounds;
        for (float along = .1f; along < distance + .1f; along += .1f)
            if (!FindGround(bounds.center + direction * along, bounds.extents.y + .08f, out _)) return false;
        return true;
    }

    /// <summary>A free, level place near home that the bottle can see from where it stands.</summary>
    private bool FindSpot(float radius, float drop, out Vector3 spot)
    {
        float foot = body.position.y - shape.bounds.min.y;
        Vector3 eye = shape.bounds.center + Vector3.up * .3f;
        for (int attempt = 0; attempt < 10; attempt++)
        {
            Vector2 random = Random.insideUnitCircle * radius;
            Vector3 above = new Vector3(home.x + random.x, eye.y, home.z + random.y);
            if (Physics.Linecast(eye, above, ~0, QueryTriggerInteraction.Ignore)) continue;
            if (!FindGround(above, drop + .5f, out RaycastHit ground) || ground.normal.y < .95f || ground.rigidbody != null ||
                ground.collider is CharacterController) continue;
            spot = ground.point + Vector3.up * (foot + .01f);
            if (Flat(spot - body.position).magnitude < .25f ||
                Physics.CheckSphere(ground.point + Vector3.up * .15f, .11f, ~0, QueryTriggerInteraction.Ignore)) continue;
            return true;
        }
        spot = default;
        return false;
    }

    private void Puff()
    {
        PotionLook look = GetComponent<PotionBottle>().Look;
        WorldFx.Burst(shape.bounds.center, look != null ? look.C : Color.white, 18, .9f, .035f);
    }

    private void LateUpdate()
    {
        Beat = Mathf.MoveTowards(Beat, 0f, Time.deltaTime * 1.6f);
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
