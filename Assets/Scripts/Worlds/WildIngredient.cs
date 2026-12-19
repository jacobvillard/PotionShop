using UnityEngine;

/// <summary>How a wild ingredient behaves until it is picked.</summary>
public enum WildHabit { Still, Lit, Runs, Drifts, Buried, Steaming, Mirrored, Falls }

/// <summary>One ingredient growing in a small world. Interact picks it once its habit allows.</summary>
public sealed class WildIngredient : MonoBehaviour, IInteractable
{
    private const float DisplayScale = 3.2f;
    private const float FallSeconds = 1.6f, LandedSeconds = 14f, WarningSeconds = 2.5f;
    private const float SteamPeriod = 5f, SteamSeconds = 2f;
    private const float RunSpeed = 6.2f, RunSeconds = 1.1f, Breath = 3.5f;

    private SmallWorld world;
    private Petal prefab;
    private WildHabit habit;
    private GameObject display, cover, reflection, ring;
    private SphereCollider shape;
    private Transform player;
    private Vector3 home;
    private float phase, open, clock, runUntil, restUntil;
    private Vector3 runDirection;
    private int digsLeft, runsLeft;
    private bool picked;
    private ParticleSystem steam;

    internal string Species => prefab.RareSpecies;
    /// <summary>True when one press of Interact picks it.</summary>
    internal bool CanPick => !picked && digsLeft == 0 && open > .6f && !IsSteaming;

    private bool IsSteaming => habit == WildHabit.Steaming && digsLeft > 0 && clock % SteamPeriod < SteamSeconds;

    internal void Grow(SmallWorld owner, Petal ingredient, WildHabit behaviour, GameObject coverPrefab, int digs)
    {
        world = owner;
        prefab = ingredient;
        habit = behaviour;
        phase = Random.Range(0f, 10f);
        clock = phase;
        home = transform.localPosition;
        runsLeft = 3;
        player = PlayerController.Instance != null ? PlayerController.Instance.transform : null;
        transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        display = IngredientDisplay.Build(ingredient, transform, DisplayScale);
        display.transform.localPosition = Vector3.up * .12f;
        shape = gameObject.AddComponent<SphereCollider>();
        shape.isTrigger = true;
        shape.radius = .38f;
        shape.center = Vector3.up * .25f;

        if (habit == WildHabit.Buried || habit == WildHabit.Steaming)
        {
            digsLeft = digs;
            if (coverPrefab != null) cover = Instantiate(coverPrefab, transform);
            if (habit == WildHabit.Steaming) steam = WorldFx.Steam(transform);
        }
        if (habit == WildHabit.Mirrored)
        {
            reflection = IngredientDisplay.Build(ingredient, transform, DisplayScale);
            reflection.transform.localPosition = Vector3.down * .12f;
            reflection.transform.localScale = new Vector3(DisplayScale, -DisplayScale, DisplayScale);
        }
        if (habit == WildHabit.Falls)
        {
            ring = WorldFx.Ring(transform, new Color(1f, .9f, .55f));
            clock = Random.Range(0f, WarningSeconds + FallSeconds + LandedSeconds);
        }
    }

    public void Interact()
    {
        if (picked) return;
        if (IsSteaming)
        {
            ShopHud.Toast("Too hot. Wait for the steam to settle.");
            return;
        }
        if (digsLeft > 0)
        {
            digsLeft--;
            WorldFx.Burst(transform.position + Vector3.up * .2f, habit == WildHabit.Steaming ? new Color(.5f, .28f, .16f) : new Color(.85f, .95f, 1f));
            if (cover != null)
            {
                if (digsLeft == 0) Destroy(cover);
                else cover.transform.localScale *= .82f;
            }
            return;
        }
        if (open < .6f)
        {
            ShopHud.Toast(habit == WildHabit.Lit ? "It is shut tight. It opens in the light." : "Not yet.");
            return;
        }

        picked = true;
        WorldFx.Burst(display.transform.position, world.Info.Colour);
        world.Picked(Species);
        Destroy(gameObject);
    }

    private void Update()
    {
        clock += Time.deltaTime;
        float target = 1f;
        Vector3 offset = Vector3.zero;
        float distance = player != null ? Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up).magnitude : 99f;

        switch (habit)
        {
            case WildHabit.Lit:
                target = world.IsLit(transform.position) ? 1f : .25f;
                break;
            case WildHabit.Runs:
                Run(distance);
                break;
            case WildHabit.Drifts:
                // Mostly out of reach, then a slow dip to waist height.
                float dip = Mathf.Pow(.5f + .5f * Mathf.Sin(clock * .55f), 2f);
                offset = new Vector3(Mathf.Sin(clock * .3f) * 1.2f, Mathf.Lerp(4.6f, .7f, dip), Mathf.Cos(clock * .23f) * 1.2f);
                break;
            case WildHabit.Buried:
            case WildHabit.Steaming:
                target = digsLeft > 0 ? 0f : 1f;
                if (steam != null)
                {
                    ParticleSystem.EmissionModule emission = steam.emission;
                    emission.enabled = IsSteaming;
                }
                break;
            case WildHabit.Mirrored:
                target = distance < 1.9f ? 1f : 0f;
                break;
            case WildHabit.Falls:
                offset = Fall(out target);
                break;
        }

        open = Mathf.MoveTowards(open, target, Time.deltaTime * 2.2f);
        display.SetActive(open > .02f);
        display.transform.localScale = Vector3.one * (DisplayScale * Mathf.SmoothStep(0f, 1f, open));
        display.transform.localPosition = offset + Vector3.up * (.12f + Mathf.Sin(clock * 1.6f) * .02f);
        display.transform.Rotate(0f, 20f * Time.deltaTime, 0f, Space.World);
        shape.center = offset + Vector3.up * .25f;
        // The falling ones cannot be touched before they land.
        shape.enabled = habit != WildHabit.Falls || open > .6f;
    }

    private void Run(float distance)
    {
        if (Time.time < runUntil)
        {
            Vector3 next = transform.position + runDirection * (RunSpeed * Time.deltaTime);
            // Stay on the ground and near home instead of running off the edge of the world.
            if (WorldFx.FindGround(next + Vector3.up * 1.5f, 4f, out Vector3 ground) &&
                Vector3.Distance(transform.parent.InverseTransformPoint(ground), home) < 7f)
                transform.position = ground;
            else
                runDirection = Quaternion.Euler(0f, 130f, 0f) * runDirection;
            return;
        }
        if (distance > 3.2f || Time.time < restUntil || player == null) return;
        if (runsLeft == 0)
        {
            // Out of breath. It stays put long enough to be caught.
            runsLeft = 3;
            restUntil = Time.time + Breath * 2f;
            return;
        }
        runsLeft--;
        runUntil = Time.time + RunSeconds;
        restUntil = runUntil + .35f;
        Vector3 away = Vector3.ProjectOnPlane(transform.position - player.position, Vector3.up).normalized;
        runDirection = Quaternion.Euler(0f, Random.Range(-50f, 50f), 0f) * (away == Vector3.zero ? Vector3.forward : away);
    }

    private Vector3 Fall(out float target)
    {
        float cycle = clock % (WarningSeconds + FallSeconds + LandedSeconds);
        ring.SetActive(cycle < WarningSeconds + FallSeconds);
        if (cycle < WarningSeconds)
        {
            target = 0f;
            return Vector3.up * 14f;
        }
        target = 1f;
        float fallen = Mathf.Clamp01((cycle - WarningSeconds) / FallSeconds);
        if (fallen < 1f) open = Mathf.Min(open, .5f);
        return Vector3.up * (14f * (1f - fallen * fallen));
    }
}
