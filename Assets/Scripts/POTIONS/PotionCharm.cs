using UnityEngine;

/// <summary>
/// The look that tells one bottle from another: a ghost fades in and out, a seeing potion blinks, a summoning one
/// stands in a circle of runes. Movement is PotionMotion's job. The parts come from PotionContentBuilder.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public sealed class PotionCharm : MonoBehaviour
{
    [SerializeField] private PotionCharmStyle style;
    [SerializeField] private Renderer liquid;
    [Tooltip("Glass and cork, faded together with the liquid by the ghostly potions.")]
    [SerializeField] private Renderer[] shell = new Renderer[0];
    [SerializeField] private Transform[] parts = new Transform[0];
    [Tooltip("The potions a Disguise bottle pretends to be.")]
    [SerializeField] private Material[] masks = new Material[0];
    [SerializeField] private Light lamp;
    [SerializeField] private Color colour = Color.white;

    private static readonly int Glow = Shader.PropertyToID("_Glow"), Ghost = Shader.PropertyToID("_Ghost"),
        Tint = Shader.PropertyToID("_BaseColor");
    private static readonly Color GasColour = new Color(.55f, .85f, .15f, .22f), FlameColour = new Color(1f, .45f, .1f, .8f);

    private Rigidbody body;
    private Collider shape;
    private PotionMotion motion;
    private PlayerInteraction player;
    private ParticleSystem puffs;
    private MaterialPropertyBlock shellBlock;
    private Vector3 baseScale;
    private Vector3[] partScales;
    private Quaternion[] partRotations;
    private Material trueLiquid;
    private float baseGlow, lampBrightness, phase, nextEvent, flash, presence, nextGroundCheck, groundHeight;
    private bool grounded;
    private int mask = -1;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        shape = GetComponent<Collider>();
        motion = GetComponent<PotionMotion>();
        shellBlock = new MaterialPropertyBlock();
        baseScale = transform.localScale;
        trueLiquid = liquid.sharedMaterial;
        baseGlow = trueLiquid.HasProperty(Glow) ? trueLiquid.GetFloat(Glow) : 0f;
        if (lamp != null) lampBrightness = lamp.intensity;
        phase = Random.Range(0f, 10f);
        nextEvent = Time.time + Random.Range(1f, 3f);
        partScales = new Vector3[parts.Length];
        partRotations = new Quaternion[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            partScales[i] = parts[i].localScale;
            partRotations[i] = parts[i].localRotation;
        }
        switch (style)
        {
            case PotionCharmStyle.Gas: puffs = MakePuffs(GasColour, .2f, 2.4f); break;
            case PotionCharmStyle.Flames: puffs = MakePuffs(FlameColour, .07f, .7f); break;
            case PotionCharmStyle.Gather: puffs = MakePuffs(colour, .025f, 1.1f); break;
            case PotionCharmStyle.Gloom: puffs = MakePuffs(new Color(0f, 0f, 0f, .5f), .22f, 2.2f, Resources.Load<Material>("SoftShadow")); break;
        }
    }

    private void Start() => player = FindAnyObjectByType<PlayerInteraction>();

    private bool IsHeld => player != null && player.IsHolding(body);
    private Vector3 Middle => transform.TransformPoint(0f, 0f, .046f);
    private Vector3 Mouth => transform.TransformPoint(0f, 0f, .15f);
    private float Beat => motion != null ? motion.Beat : 0f;

    private void Update()
    {
        float time = Time.time + phase;
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 3f);
        bool loose = !body.isKinematic && !IsHeld;

        switch (style)
        {
            case PotionCharmStyle.Heartbeat:
                // Two quick beats, then a rest.
                float beat = Mathf.Repeat(time * 1.1f, 1f);
                SetGlow(1f + 1.6f * (Pulse(beat, .12f) + .7f * Pulse(beat, .34f)));
                break;
            case PotionCharmStyle.Sprout: Sprout(time); break;
            case PotionCharmStyle.Sweep:
                // A clean ring passes over the bottle from foot to neck.
                float climb = Mathf.Repeat(time * .45f, 1f);
                parts[0].localPosition = Vector3.forward * Mathf.Lerp(-.045f, .13f, climb);
                parts[0].localScale = partScales[0] * (Mathf.Lerp(1f, .45f, Mathf.Clamp01((climb - .4f) * 2f)) * Mathf.Clamp01(Mathf.Sin(climb * Mathf.PI) * 4f) + .001f);
                break;
            case PotionCharmStyle.Flex:
                for (int i = 0; i < parts.Length; i++)
                    parts[i].localRotation = partRotations[i] * Quaternion.Euler(0f, (i == 0 ? 1f : -1f) * (14f * Mathf.Max(0f, Mathf.Sin(time * 2.4f)) + 45f * Beat), 0f);
                SetGlow(1f + 2f * Beat);
                break;
            case PotionCharmStyle.Gas:
                if (Due(2.2f, 4.5f)) Puff(7, Vector3.up * .12f, .12f);
                break;
            case PotionCharmStyle.Flames:
                if (Due(2.5f, 5f)) flash = 1f;
                if (flash > .25f) Puff(2, transform.forward * 1.1f, .18f);
                SetGlow(1f + 2.5f * flash);
                break;
            case PotionCharmStyle.Revive:
                // Goes out while it lies there, and blazes as it stands up again.
                SetGlow(motion != null && motion.IsDown ? .05f : 1f + 4f * Beat);
                break;
            case PotionCharmStyle.Wag:
                // The ears twitch now and then. The tail never stops.
                for (int i = 0; i < parts.Length; i++)
                    parts[i].localRotation = partRotations[i] * (i < 2
                        ? Quaternion.Euler(22f * Pulse(Mathf.Repeat(time * .4f + i * .07f, 1f), .5f), 0f, 0f)
                        : Quaternion.Euler(0f, 0f, 28f * Mathf.Sin(time * 5f)));
                break;
            case PotionCharmStyle.Feathers:
                for (int i = 0; i < parts.Length; i++)
                    parts[i].localRotation = partRotations[i] * Quaternion.Euler(0f, (i == 0 ? 1f : -1f) * (Mathf.Sin(time * 2.2f) * 16f + 35f * Beat * Mathf.Sin(time * 22f)), 0f);
                break;
            case PotionCharmStyle.Shrink: Resize(loose, Vector3.one * Mathf.Lerp(1f, .34f, Plateau(time / 7f))); break;
            case PotionCharmStyle.Swell: Resize(loose, Vector3.one * Mathf.Lerp(1f, 1.75f, Plateau(time / 8f))); break;
            case PotionCharmStyle.Breathe:
                float breath = Mathf.Sin(time * 1.1f);
                Resize(loose, new Vector3(1f + .035f * breath, 1f + .035f * breath, 1f));
                SetGlow(.7f + .5f * breath);
                break;
            case PotionCharmStyle.Morph:
                Resize(loose, new Vector3(1f + .28f * Mathf.Sin(time * .9f), 1f + .28f * Mathf.Sin(time * 1.3f + 2f), 1f + .24f * Mathf.Sin(time * .7f + 4f)));
                break;
            case PotionCharmStyle.Spirit:
                // Never all there: the most solid it gets is a little over half.
                SetAlpha(Mathf.Lerp(.08f, .55f, .5f + .5f * Mathf.Sin(time * .9f)));
                break;
            case PotionCharmStyle.Phase:
                SetAlpha(Mathf.Lerp(.85f, .25f, motion != null ? motion.Sunk : 0f) * (.85f + .15f * Mathf.Sin(time * 9f)));
                break;
            case PotionCharmStyle.Vanish:
                // Found by walking up to it.
                float distance = player != null ? Vector3.Distance(player.transform.position, transform.position) : 99f;
                presence = Mathf.MoveTowards(presence, IsHeld ? .8f : Mathf.InverseLerp(3.4f, 1.3f, distance), Time.deltaTime * 1.2f);
                SetAlpha(.03f + .8f * presence + .05f * Pulse(Mathf.Repeat(time * .25f, 1f), .5f));
                break;
            case PotionCharmStyle.Disguise: Disguise(); break;
            case PotionCharmStyle.Eyes: Blink(time, .22f); break;
            case PotionCharmStyle.Eye: Blink(time, .13f); break;
            case PotionCharmStyle.Focus:
                // Wide rings tighten until they sit exactly on the bottle.
                float focus = Mathf.Repeat(time * .3f, 1f);
                for (int i = 0; i < parts.Length; i++)
                {
                    float tight = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(focus * 1.6f - i * .15f));
                    parts[i].localScale = partScales[i] * (Mathf.Lerp(2.4f, 1f, tight) * Mathf.Clamp01((1f - focus) * 6f) * Mathf.Clamp01(focus * 6f) + .001f);
                }
                break;
            case PotionCharmStyle.Cloud:
                parts[0].SetPositionAndRotation(transform.position + Vector3.down * .13f, Quaternion.Euler(0f, time * 8f, 0f));
                for (int i = 1; i < parts.Length; i++) parts[i].localScale = partScales[i] * (1f + .12f * Mathf.Sin(time * 1.2f + i * 1.7f));
                break;
            case PotionCharmStyle.Twin:
                // Steps out to the side, waits, and steps back in.
                float apart = Plateau(time / 6f);
                parts[0].localPosition = new Vector3(.14f * apart, 0f, 0f);
                parts[0].localScale = partScales[0] * (apart > .02f ? 1f : .001f);
                break;
            case PotionCharmStyle.Vision:
                // Where the bottle will be in a moment.
                bool foretold = loose && motion != null && motion.IsForetelling;
                parts[0].localScale = partScales[0] * (foretold ? 1f : .001f);
                if (foretold) parts[0].SetPositionAndRotation(motion.Foretold, transform.rotation);
                break;
            case PotionCharmStyle.Rings:
                FollowGround(1.5f);
                for (int i = 0; i < parts.Length; i++)
                {
                    float wave = Mathf.Repeat(time * .5f + i / (float)parts.Length, 1f);
                    LayOnGround(parts[i], partScales[i] * (Mathf.Lerp(.5f, 3.2f, wave) * Mathf.Clamp01((1f - wave) * 3f) * presence + .001f), Quaternion.Euler(90f, 0f, 0f));
                }
                break;
            case PotionCharmStyle.Circle:
                FollowGround(1.5f);
                for (int i = 0; i < parts.Length; i++)
                    LayOnGround(parts[i], partScales[i] * (presence + .001f), Quaternion.Euler(90f, time * (i % 2 == 0 ? 24f : -36f), 0f));
                SetGlow(1f + .6f * Mathf.Sin(time * 2f));
                break;
            case PotionCharmStyle.FrostDisc:
                // The frost creeps outwards for as long as the bottle is left alone.
                FollowGround(.25f);
                for (int i = 0; i < parts.Length; i++)
                    LayOnGround(parts[i], Vector3.Scale(partScales[i], new Vector3(presence + .001f, 1f, presence + .001f)), partRotations[i]);
                break;
            case PotionCharmStyle.Shield:
                bool near = !IsHeld && player != null && Vector3.Distance(player.transform.position, transform.position) < 2f;
                presence = Mathf.MoveTowards(presence, near ? 1f : 0f, Time.deltaTime * 3f);
                parts[0].localScale = partScales[0] * (Mathf.SmoothStep(0f, 1f, presence) * (1f + .03f * Mathf.Sin(time * 6f)) + .001f);
                break;
            case PotionCharmStyle.Gather: Gather(); break;
            case PotionCharmStyle.Zap: Zap(); break;
            case PotionCharmStyle.Orbit:
                for (int i = 0; i < parts.Length; i++)
                {
                    float angle = time * 1.5f + i * Mathf.PI * 2f / parts.Length;
                    parts[i].localPosition = new Vector3(Mathf.Cos(angle) * .085f, Mathf.Sin(angle) * .085f, .03f + .035f * Mathf.Sin(angle * 2f + time));
                }
                break;
            case PotionCharmStyle.Lantern:
                float light = 1f + .35f * Mathf.Sin(time * 1.4f);
                SetGlow(1.4f * light);
                lamp.intensity = lampBrightness * light;
                break;
            case PotionCharmStyle.Gloom:
                if (Due(.25f, .45f)) Puff(1, Vector3.up * .06f, .1f);
                SetGlow(.4f + .6f * Pulse(Mathf.Repeat(time * .3f, 1f), .5f));
                break;
        }
    }

    // -------------------------------------------------------------- shared moves

    private void SetGlow(float strength)
    {
        if (trueLiquid.HasProperty(Glow)) liquid.material.SetFloat(Glow, baseGlow * strength);
    }

    private void SetAlpha(float alpha)
    {
        liquid.material.SetFloat(Ghost, 1f - alpha);
        foreach (Renderer part in shell)
        {
            Color tint = part.sharedMaterial.GetColor(Tint);
            tint.a *= alpha;
            shellBlock.SetColor(Tint, tint);
            part.SetPropertyBlock(shellBlock);
        }
    }

    /// <summary>Only a loose bottle changes size. On a shelf or in the hand it goes back to its own.</summary>
    private void Resize(bool loose, Vector3 factor)
    {
        Vector3 target = Vector3.Scale(baseScale, loose ? factor : Vector3.one);
        transform.localScale = Vector3.MoveTowards(transform.localScale, target, Time.deltaTime * 3f);
    }

    private void Sprout(float time)
    {
        float cycle = Mathf.Repeat(time / 9f, 1f);
        for (int i = 0; i < parts.Length; i++)
        {
            float start = .5f * i / parts.Length;
            float grown = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((cycle - start) * 7f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - cycle) * 9f));
            parts[i].localScale = partScales[i] * (grown + .001f);
            parts[i].localRotation = partRotations[i] * Quaternion.Euler(6f * Mathf.Sin(time * 1.6f + i), 0f, 0f);
        }
    }

    /// <summary>Part zero carries the eyes round to face the player. The rest are the eyes.</summary>
    private void Blink(float time, float rate)
    {
        if (player != null)
        {
            Vector3 local = transform.InverseTransformPoint(player.PlayerCamera.transform.position);
            float yaw = Mathf.Atan2(local.x, -local.y) * Mathf.Rad2Deg;
            parts[0].localRotation = Quaternion.Slerp(parts[0].localRotation, Quaternion.Euler(0f, 0f, yaw), Time.deltaTime * 3f);
        }
        float lid = 1f - Pulse(Mathf.Repeat(time * rate, 1f), .5f, 34f);
        for (int i = 1; i < parts.Length; i++)
            parts[i].localScale = new Vector3(partScales[i].x, partScales[i].y, partScales[i].z * Mathf.Max(.06f, lid));
    }

    private void Disguise()
    {
        if (masks.Length == 0 || !Due(3.5f, 6f)) return;
        // Every other change it forgets itself and shows what it really is.
        mask = mask < 0 ? Random.Range(0, masks.Length) : -1;
        Material worn = liquid.material;
        // Assigning a shared material gives the bottle a copy of its own the next time one is asked for.
        liquid.sharedMaterial = mask < 0 ? trueLiquid : masks[mask];
        Destroy(worn);
        WorldFx.Burst(Middle, colour, 14, .7f, .03f);
    }

    private void Gather()
    {
        if (!Due(.1f, .22f)) return;
        Vector3 away = Random.onUnitSphere;
        away.y = Mathf.Abs(away.y);
        puffs.Emit(new ParticleSystem.EmitParams { position = Middle + away * .45f, velocity = away * -.42f, startLifetime = 1f }, 1);
    }

    private void Zap()
    {
        var bolt = parts[0].GetComponent<LineRenderer>();
        if (Due(1.2f, 3.4f))
        {
            flash = 1f;
            Vector3 from = Mouth, aim = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * new Vector3(0f, -1f, .7f).normalized;
            Vector3 to = Physics.Raycast(from + aim * .18f, aim, out RaycastHit hit, 1f, ~0, QueryTriggerInteraction.Ignore) ? hit.point : from + aim * .4f;
            for (int i = 0; i < bolt.positionCount; i++)
            {
                float along = i / (bolt.positionCount - 1f);
                bolt.SetPosition(i, Vector3.Lerp(from, to, along) + Random.insideUnitSphere * (.05f * Mathf.Sin(along * Mathf.PI)));
            }
            WorldFx.Burst(to, colour, 8, .9f, .02f);
        }
        bolt.enabled = flash > .55f;
        SetGlow(1f + 4f * flash);
    }

    // -------------------------------------------------------------- things on the ground

    private void FollowGround(float growth)
    {
        if (Time.time >= nextGroundCheck)
        {
            nextGroundCheck = Time.time + .2f;
            Bounds bounds = shape.bounds;
            grounded = WorldFx.FindGround(bounds.center, bounds.extents.y + .05f, out Vector3 point) && !IsHeld;
            if (grounded) groundHeight = point.y;
        }
        presence = Mathf.MoveTowards(presence, grounded ? 1f : 0f, Time.deltaTime * (grounded ? growth : 3f));
    }

    private void LayOnGround(Transform part, Vector3 scale, Quaternion rotation)
    {
        Vector3 at = Middle;
        at.y = groundHeight + .006f;
        part.SetPositionAndRotation(at, rotation);
        part.localScale = scale;
    }

    // -------------------------------------------------------------- small helpers

    private bool Due(float shortest, float longest)
    {
        if (Time.time < nextEvent) return false;
        nextEvent = Time.time + Random.Range(shortest, longest);
        return true;
    }

    private static float Pulse(float at, float centre, float sharpness = 9f) => Mathf.Max(0f, 1f - Mathf.Abs(at - centre) * sharpness);

    /// <summary>Zero, up to one, a while there, and back, over one unit of time.</summary>
    private static float Plateau(float at)
    {
        at = Mathf.Repeat(at, 1f);
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((at - .4f) * 8f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - at) * 8f));
    }

    private ParticleSystem MakePuffs(Color tint, float size, float life, Material material = null)
    {
        ParticleSystem system = WorldFx.Make("Puffs", transform, tint, size, life, material);
        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = false;
        ParticleSystem.MainModule main = system.main;
        main.maxParticles = 60;
        system.Play();
        return system;
    }

    private void Puff(int count, Vector3 drift, float spread)
    {
        for (int i = 0; i < count; i++)
            puffs.Emit(new ParticleSystem.EmitParams { position = Mouth, velocity = drift + Random.insideUnitSphere * spread }, 1);
    }
}
