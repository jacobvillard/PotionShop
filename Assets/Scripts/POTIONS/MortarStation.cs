using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interacting with the mortar switches the player camera
/// to a top-down view of the worktable, releases the cursor, and blocks movement,
/// mouse look, and normal world interactions while keeping the world running.
/// Escape and Interact leave the station. A committed batch finishes in the world.
/// </summary>
public class MortarStation : MonoBehaviour, IInteractable
{
    [Header("Camera")]
    [Tooltip("Target transform above the worktable defining the top-down camera pose.")]
    [SerializeField] private Transform topDownViewPoint;
    [Tooltip("Height offset used if no Top Down View Point transform is assigned.")]
    [SerializeField, Min(0.2f)] private float fallbackViewHeight = 0.95f;
    [SerializeField] private Camera playerCamera;

    [Header("Staging")]
    [SerializeField] private BoxCollider stagingPad;

    [Header("Crushing")]
    [Tooltip("Local X is the hinge axis. Author the pivot at the bottom of its stroke.")]
    [SerializeField] private Transform pestlePivot;
    [SerializeField] private Transform pestleTip;
    [SerializeField] private Transform pestleVisual;
    [SerializeField, Min(1)] private int requiredHitCount = 6;
    [Tooltip("Minimum circular mouse speed in degrees per second.")]
    [SerializeField, Min(1f)] private float minimumGrindSpeed = 300f;
    [Tooltip("Seconds the mouse must sustain the minimum circular speed to smash.")]
    [SerializeField, Min(.1f)] private float grindTimePerSmash = .9f;
    [Tooltip("Top speed of the pestle animation in degrees per second.")]
    [SerializeField, Min(1f)] private float pestleSpinSpeed = 900f;
    [Tooltip("How quickly the pestle animation speeds up or slows down.")]
    [SerializeField, Min(1f)] private float pestleSpinAcceleration = 1800f;
    [SerializeField] private AudioClip impactSound;
    [SerializeField] private Mesh fragmentMesh;
    [SerializeField] private Material fragmentMaterial;
    [Tooltip("One entry per impact before the final hit. Element 0 is the first hit. Extra hits reuse the last entry.")]
    [SerializeField] private FragmentStage[] fragmentStages =
    {
        new FragmentStage(15, .0115f),
        new FragmentStage(20, .0100f),
        new FragmentStage(26, .0085f),
        new FragmentStage(32, .0070f),
        new FragmentStage(37, .0055f)
    };
    [SerializeField, Min(.01f)] private float solidFragmentSizeMultiplier = 2f;

    [Header("Receiving Bowl")]
    [SerializeField] private Transform depositPoint;
    [SerializeField] private MeshRenderer receivingBowlModel;
    [SerializeField, Min(.1f)] private float bowlPhaseDuration = .45f;
    [Tooltip("Height of the settled powder above the base of the receiving bowl.")]
    [SerializeField, Min(0f)] private float settledPowderHeight = .0317f;
    [SerializeField, Min(.01f)] private float settledPowderScale = 1.3182f;

    [Header("Flying Dust")]
    [SerializeField] private Material flyingDustMaterial;
    [SerializeField, Min(.1f)] private float dustTransferDuration = 1.35f;
    [SerializeField, Min(.05f)] private float dustArcHeight = .24f;
    [Tooltip("Radius of the dust stream at the middle of the arc, in metres.")]
    [SerializeField, Min(.001f)] private float dustStreamRadius = .012f;
    [SerializeField, Min(0)] private int flyingGrainCount = 12000;
    [SerializeField, Min(.0001f)] private float minFlyingGrainSize = .00035f;
    [UnityEngine.Serialization.FormerlySerializedAs("flyingGrainSize")]
    [SerializeField, Min(.0001f)] private float maxFlyingGrainSize = .00085f;

    private const float LiftAngle = 30f;
    private const float SmashLiftTime = .12f;
    private const float SmashStrikeTime = .07f;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");

    private const int PetalsPerBatch = 3;
    private const float BowlSurfaceHeight = .09f;
    private const float BowlOpeningRadius = .073f;
    private const float LoadedIngredientHeight = .064f;
    private const float LoadedPetalSpacing = .022f;
    private const float FragmentFloorHeight = .057f;
    private const float FragmentPileRadius = .038f;
    private const float PowderPileRadius = .052f;
    private const float DragLift = .045f;

    [System.Serializable]
    private struct FragmentStage
    {
        [Min(0)] public int count;
        [Min(.0001f)] public float size;

        public FragmentStage(int count, float size)
        {
            this.count = count;
            this.size = size;
        }
    }

    private sealed class Ingredient
    {
        public Rigidbody Body;
        public Transform OriginalParent;
        public Quaternion Rotation;
        public float PivotHeight;
        public bool IsPetal;
        public bool Loaded;
        public string DustId;
        public string DustName;
    }

    private readonly List<Ingredient> ingredients = new(PetalsPerBatch);
    private Ingredient draggedIngredient;
    private Vector3 dragOffset;

    private Quaternion pestleContactRotation;
    private Vector3 pestlePivotRestPosition;
    private Vector3 grindPivotLocalPosition;
    private Vector3 pestleVisualOffset;
    private Quaternion pestleVisualRotation;
    private float smashElapsed = -1f;
    private Vector2? previousGrindPosition;
    private Vector2 previousGrindDirection;
    private float displayedGrindAngle;
    private float displayedGrindSpeed;
    private float grindSpeed;
    private float sustainedGrindTime;
    private GameObject fragments;
    private Mesh powderMesh;
    private Texture2D powderTexture;
    private float impactTime;
    private Rigidbody output;
    private MeshCollider outputCollider;
    private MortarDust outputIngredient;
    private Transform settledPowder;
    // Unity reserves room for both object-to-world and world-to-object matrices.
    private const int DustBatchSize = 511;
    private readonly Matrix4x4[] grainMatrices = new Matrix4x4[DustBatchSize];
    private readonly Matrix4x4[] glintMatrices = new Matrix4x4[DustBatchSize];
    private const int RibbonSamples = 32;
    private readonly Vector3[] ribbonVertices = new Vector3[RibbonSamples * 4];
    private readonly Color[] ribbonColors = new Color[RibbonSamples * 4];
    private readonly Vector2[] ribbonUv = new Vector2[RibbonSamples * 4];
    private Mesh ribbonMesh;
    private Material ribbonMaterial;
    private RenderParams ribbonRenderParams;
    private Color ribbonColor;
    private Mesh grainMesh;
    private Material grainMaterial;
    private RenderParams grainRenderParams;
    private RenderParams glintRenderParams;
    private float outputElapsed;
    private Vector3 dustOrigin;
    private Vector3 dustDestination;
    private Quaternion bowlRotation;

    public int CrushHitCount { get; private set; }
    public bool IsCrushComplete { get; private set; }
    public bool IsReadyToCrush => !IsCrushComplete && ingredients.Count > 0 &&
        ingredients.Count == (ingredients[0].IsPetal ? PetalsPerBatch : 1) &&
        ingredients.TrueForAll(ingredient => ingredient.Body != null && ingredient.Loaded);

    private PlayerController playerController;
    private PlayerInteraction playerInteraction;
    private InteractionCrosshair interactionCrosshair;
    private Transform cameraTransform;

    private Vector3 savedCameraLocalPosition;
    private Quaternion savedCameraLocalRotation;
    private bool playerControllerWasEnabled;
    private bool isActive;
    private int enteredFrame = -1;

    private static int lastExitFrame = -1;

    public static MortarStation ActiveStation { get; private set; }
    public static bool IsAnyActive => ActiveStation != null;
    public static bool BlocksPause => ActiveStation != null || lastExitFrame == Time.frameCount;

    public bool IsActive => isActive;

    private void Awake()
    {
        if (pestlePivot != null)
        {
            pestleContactRotation = pestlePivot.localRotation;
            pestlePivotRestPosition = pestlePivot.localPosition;
            if (pestleTip != null)
                grindPivotLocalPosition = transform.InverseTransformPoint(pestleTip.position);
            if (pestleVisual != null)
            {
                pestleVisualOffset = pestlePivot.InverseTransformPoint(pestleVisual.position);
                pestleVisualRotation = Quaternion.Inverse(pestlePivot.rotation) * pestleVisual.rotation;
            }
        }
    }

    public static void TryStageDroppedIngredient(Rigidbody body)
    {
        if (body == null || body.isKinematic ||
            body.GetComponentInChildren<ICauldronIngredient>() == null)
            return;

        foreach (MortarStation station in FindObjectsByType<MortarStation>(FindObjectsSortMode.None))
        {
            if (station.TryStage(body))
                return;
        }
    }

    private bool TryStage(Rigidbody body)
    {
        if (!isActiveAndEnabled || isActive || IsCrushComplete || output != null ||
            stagingPad == null || depositPoint == null || receivingBowlModel == null ||
            fragmentMesh == null || fragmentMaterial == null)
            return false;

        Transform pad = stagingPad.transform;
        Vector3 localDrop = pad.InverseTransformPoint(body.position) - stagingPad.center;
        Vector3 halfSize = stagingPad.size * .5f;
        float heightAbovePad = (localDrop.y - halfSize.y) * Mathf.Abs(pad.lossyScale.y);
        if (Mathf.Abs(localDrop.x) > halfSize.x || Mathf.Abs(localDrop.z) > halfSize.z ||
            heightAbovePad < -.06f || heightAbovePad > .38f)
            return false;
        ingredients.RemoveAll(ingredient => ingredient.Body == null);
        Petal petal = body.GetComponentInChildren<Petal>();
        // Rare ingredients share the petal processing states but grind one at a time.
        bool isPetal = petal != null && !petal.IsRare;
        string dustId;
        string dustName;
        if (isPetal)
        {
            (dustId, dustName) = petal.Type switch
            {
                PetalType.Rose => ("ingredient:rose:dust", "Rose Dust"),
                PetalType.PinkDaisy => ("ingredient:pink-daisy:dust", "Pink Daisy Dust"),
                PetalType.WhiteDaisy => ("ingredient:white-daisy:dust", "White Daisy Dust"),
                _ => (null, null)
            };
        }
        else
        {
            ICauldronIngredient source = body.GetComponentInChildren<ICauldronIngredient>();
            string[] idParts = source.CauldronIngredientId?.Split(':');
            if (idParts == null || idParts.Length != 3 || idParts[0] != "ingredient" ||
                string.IsNullOrEmpty(idParts[1]) || idParts[2] == "dust")
                return false;

            dustId = $"ingredient:{idParts[1]}:dust";
            dustName = $"{idParts[1].Replace('-', ' ')} Dust";
        }

        if (dustId == null)
            return false;

        if (ingredients.Count >= (isPetal ? PetalsPerBatch : 1) ||
            (ingredients.Count > 0 && ingredients[0].DustId != dustId))
            return false;

        float lowestPoint = body.position.y;
        foreach (Collider collider in body.GetComponentsInChildren<Collider>())
        {
            if (collider.enabled && !collider.isTrigger)
                lowestPoint = Mathf.Min(lowestPoint, collider.bounds.min.y);
        }

        ingredients.Add(new Ingredient
        {
            Body = body,
            OriginalParent = body.transform.parent,
            Rotation = body.rotation,
            PivotHeight = body.position.y - lowestPoint,
            IsPetal = isPetal,
            DustId = dustId,
            DustName = dustName
        });
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.isKinematic = true;
        body.transform.SetParent(transform, true);
        ArrangeIngredients();
        return true;
    }

    public void ReleaseStagedIngredient(Rigidbody body)
    {
        if (isActive || IsCrushComplete)
            return;

        int index = ingredients.FindIndex(ingredient => ingredient.Body == body);
        if (index < 0)
            return;

        ReleaseIngredient(ingredients[index]);
        ingredients.RemoveAt(index);
        ArrangeIngredients();
    }

    public bool TryCollectOutput(Rigidbody body, PlayerInteraction player)
    {
        if (isActive || IsCrushComplete || output == null || body != output || player.IsHoldingObject)
            return false;

        body.transform.SetParent(null, true);
        body.isKinematic = false;
        output = null;
        outputCollider = null;
        outputIngredient = null;
        return player.TryPickupFromStation(body);
    }

    private static void ReleaseIngredient(Ingredient ingredient)
    {
        if (ingredient.Body == null)
            return;

        ingredient.Body.transform.SetParent(ingredient.OriginalParent, true);
        ingredient.Body.isKinematic = false;
    }

    private void ArrangeIngredients()
    {
        for (int i = 0; i < ingredients.Count; i++)
        {
            Ingredient ingredient = ingredients[i];
            if (ingredient.Body == null)
                continue;

            int slot = ingredient.IsPetal ? i - 1 : 0;
            Vector3 bowlRight = topDownViewPoint != null ? topDownViewPoint.right : transform.right;
            Vector3 position = ingredient.Loaded
                ? transform.position + slot * LoadedPetalSpacing * bowlRight + Vector3.up * LoadedIngredientHeight
                : GetStagingPosition(slot);
            ingredient.Body.transform.SetPositionAndRotation(
                position + Vector3.up * ingredient.PivotHeight, ingredient.Rotation);
        }
    }

    private Vector3 GetStagingPosition(int slot)
    {
        Vector3 size = stagingPad.size;
        Vector3 surface = stagingPad.center + new Vector3(slot * size.x * .28f, size.y * .5f, 0f);
        return stagingPad.transform.TransformPoint(surface);
    }

    private void UpdateIngredientDrag(Mouse mouse)
    {
        Ray pointer = playerCamera.ScreenPointToRay(mouse.position.ReadValue());
        Plane bowlPlane = new(Vector3.up, transform.position + Vector3.up * BowlSurfaceHeight);
        if (!bowlPlane.Raycast(pointer, out float distance))
            return;

        Vector3 pointerPosition = pointer.GetPoint(distance);
        if (mouse.leftButton.wasPressedThisFrame && Physics.Raycast(pointer, out RaycastHit hit))
        {
            draggedIngredient = ingredients.Find(ingredient =>
                !ingredient.Loaded && ingredient.Body != null && ingredient.Body == hit.rigidbody);
            if (draggedIngredient != null)
                dragOffset = Vector3.ProjectOnPlane(draggedIngredient.Body.position - pointerPosition, Vector3.up);
        }

        if (draggedIngredient == null || draggedIngredient.Body == null)
            return;

        Vector3 ingredientPosition = pointerPosition + dragOffset;
        if (mouse.leftButton.isPressed)
        {
            draggedIngredient.Body.transform.position = ingredientPosition +
                Vector3.up * (DragLift + draggedIngredient.PivotHeight);
            return;
        }

        Vector3 fromBowl = Vector3.ProjectOnPlane(ingredientPosition - transform.position, Vector3.up);
        draggedIngredient.Loaded = fromBowl.sqrMagnitude <= BowlOpeningRadius * BowlOpeningRadius;
        draggedIngredient = null;
        ArrangeIngredients();
    }

    public void Interact()
    {
        if (!isActiveAndEnabled || IsCrushComplete || output != null ||
            BlocksPause || SkillCheck.BlocksPause || Time.timeScale == 0f)
            return;

        ResolvePlayerReferences();
        if (playerInteraction != null && playerInteraction.IsHoldingObject)
            return;

        EnterStation();
    }

    private void Update()
    {
        if (GrindsItself)
            GrindByItself(Time.deltaTime);

        if (!isActive || Time.frameCount == enteredFrame)
            return;

        if ((Keyboard.current?.escapeKey.wasPressedThisFrame ?? false) || SettingsManager.InteractPressed())
        {
            ExitStation();
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null || IsCrushComplete || GrindsItself)
            return;

        if (IsReadyToCrush && pestlePivot != null && pestleTip != null)
            UpdatePestle(mouse, Time.unscaledDeltaTime);
        else
            UpdateIngredientDrag(mouse);
    }

    /// <summary>True while the Tireless Pestle enchantment is working through a loaded bowl.</summary>
    private bool GrindsItself => IsReadyToCrush && pestlePivot != null && pestleTip != null &&
        ShopProgress.Has(EnchantmentCatalog.AutoMortar);

#if UNITY_EDITOR
    // The automated playtest has no mouse to drag with.
    internal Vector3 StagingSpot => stagingPad.bounds.center + Vector3.up * .06f;
    internal void LoadStaged()
    {
        foreach (Ingredient ingredient in ingredients) ingredient.Loaded = true;
        ArrangeIngredients();
    }
#endif

    internal void GrindByItself(float deltaTime)
    {
        sustainedGrindTime += deltaTime;
        displayedGrindSpeed = Mathf.MoveTowards(displayedGrindSpeed, pestleSpinSpeed * .6f, pestleSpinAcceleration * deltaTime);
        displayedGrindAngle = Mathf.Repeat(displayedGrindAngle + displayedGrindSpeed * deltaTime, 360f);
        AdvanceSmash(deltaTime);
    }

    private void UpdatePestle(Mouse mouse, float deltaTime)
    {
        UpdateGrinding(mouse.position.ReadValue(), deltaTime);
        float targetSpin = Mathf.Abs(grindSpeed) >= minimumGrindSpeed
            ? Mathf.Sign(grindSpeed) * pestleSpinSpeed
            : 0f;
        displayedGrindSpeed = Mathf.MoveTowards(displayedGrindSpeed, targetSpin, pestleSpinAcceleration * deltaTime);
        displayedGrindAngle = Mathf.Repeat(displayedGrindAngle + displayedGrindSpeed * deltaTime, 360f);
        AdvanceSmash(deltaTime);
    }

    private void UpdateGrinding(Vector2 position, float deltaTime)
    {
        if (!playerCamera.pixelRect.Contains(position))
        {
            previousGrindPosition = null;
            previousGrindDirection = Vector2.zero;
            grindSpeed = 0f;
            sustainedGrindTime = 0f;
            return;
        }

        previousGrindPosition ??= position;
        Vector2 movement = position - previousGrindPosition.Value;
        float turn = 0f;
        // Measure the curve of the stroke, regardless of where its centre is on screen.
        if (movement.sqrMagnitude >= 4f)
        {
            Vector2 direction = movement.normalized;
            if (previousGrindDirection != Vector2.zero)
                turn = -Vector2.SignedAngle(previousGrindDirection, direction);
            previousGrindPosition = position;
            previousGrindDirection = direction;
        }
        if (Mathf.Abs(turn) >= 160f)
            turn = 0f;

        // Smooth the signed speed so pointer jitter and back-and-forth motion cancel out.
        grindSpeed = Mathf.Lerp(grindSpeed, turn / Mathf.Max(.001f, deltaTime),
            1f - Mathf.Exp(-18f * deltaTime));
        sustainedGrindTime = Mathf.Abs(grindSpeed) >= minimumGrindSpeed
            ? sustainedGrindTime + deltaTime
            : 0f;
    }

    private void AdvanceSmash(float deltaTime)
    {
        if (smashElapsed < 0f)
        {
            SetPestleLift(0f);
            if (sustainedGrindTime >= grindTimePerSmash)
            {
                sustainedGrindTime = 0f;
                smashElapsed = 0f;
            }
            return;
        }

        smashElapsed += deltaTime;
        if (smashElapsed < SmashLiftTime + SmashStrikeTime)
        {
            float lift = smashElapsed < SmashLiftTime
                ? Mathf.SmoothStep(0f, 1f, smashElapsed / SmashLiftTime)
                : 1f - Mathf.SmoothStep(0f, 1f, (smashElapsed - SmashLiftTime) / SmashStrikeTime);
            SetPestleLift(LiftAngle * lift);
            return;
        }

        smashElapsed = -1f;
        SetPestleLift(0f);
        RegisterImpact();
    }

    private void SetPestleLift(float angle)
    {
        if (pestlePivot == null)
            return;

        pestlePivot.localPosition = pestlePivotRestPosition;
        pestlePivot.localRotation = pestleContactRotation * Quaternion.AngleAxis(angle, Vector3.right);
        if (displayedGrindAngle != 0f)
        {
            // Rotate the whole smash pose around the stationary tip at its authored contact point.
            Vector3 center = transform.TransformPoint(grindPivotLocalPosition);
            Quaternion spin = Quaternion.AngleAxis(displayedGrindAngle, Vector3.up);
            pestlePivot.SetPositionAndRotation(center + spin * (pestlePivot.position - center),
                spin * pestlePivot.rotation);
        }
        if (pestleVisual != null)
        {
            pestleVisual.SetPositionAndRotation(pestlePivot.TransformPoint(pestleVisualOffset),
                pestlePivot.rotation * pestleVisualRotation);
        }
    }

    private void ResetGrinding()
    {
        grindSpeed = 0f;
        sustainedGrindTime = 0f;
        displayedGrindAngle = 0f;
        displayedGrindSpeed = 0f;
        previousGrindPosition = null;
        previousGrindDirection = Vector2.zero;
        smashElapsed = -1f;
    }

    private void RegisterImpact()
    {
        if (!IsReadyToCrush)
            return;

        CrushHitCount++;
        int hitsNeeded = Mathf.Max(1, requiredHitCount -
            (ShopProgress.Has(ShopProgress.Mortar) ? 2 : 0) - PlayerEffects.ExtraMortarHits);
        IsCrushComplete = CrushHitCount >= hitsNeeded;
        foreach (Ingredient ingredient in ingredients)
            ingredient.Body.gameObject.SetActive(false);

        BuildFragments();
        impactTime = Time.time;
        SfxAudio.PlayAt(impactSound, pestleTip.position, .7f);
        if (IsCrushComplete)
            CommitOutput();
    }

    private void CommitOutput()
    {
        Ingredient batch = ingredients[0];
        PlaytestLog.Event("Station", $"Mortar: {batch.DustName}");
        Mesh bowlMesh = receivingBowlModel.GetComponent<MeshFilter>().sharedMesh;
        var bowl = new GameObject(batch.DustName, typeof(MeshFilter), typeof(MeshRenderer),
            typeof(Rigidbody), typeof(MeshCollider), typeof(MortarDust));
        bowl.transform.SetParent(transform, true);
        bowlRotation = depositPoint.rotation * receivingBowlModel.transform.localRotation;
        bowl.transform.SetPositionAndRotation(depositPoint.position, bowlRotation);
        bowl.transform.localScale = Vector3.one * .01f;
        bowl.GetComponent<MeshFilter>().sharedMesh = bowlMesh;
        bowl.GetComponent<MeshRenderer>().sharedMaterials = receivingBowlModel.sharedMaterials;

        output = bowl.GetComponent<Rigidbody>();
        output.isKinematic = true;
        outputCollider = bowl.GetComponent<MeshCollider>();
        outputCollider.enabled = false;
        outputCollider.convex = true;
        outputCollider.sharedMesh = bowlMesh;
        outputIngredient = bowl.GetComponent<MortarDust>();
        outputIngredient.Initialize(batch.DustId, batch.DustName, powderMesh, powderTexture);
        powderMesh = null;
        powderTexture = null;

        dustOrigin = fragments.transform.position;
        dustDestination = depositPoint.position + depositPoint.up * settledPowderHeight;
        settledPowder = Instantiate(fragments, output.transform).transform;
        settledPowder.name = "Settled Powder";
        var powderProperties = new MaterialPropertyBlock();
        fragments.GetComponent<MeshRenderer>().GetPropertyBlock(powderProperties);
        settledPowder.GetComponent<MeshRenderer>().SetPropertyBlock(powderProperties);
        settledPowder.gameObject.SetActive(false);
        outputElapsed = 0f;
        PrepareFlyingDust(GetFragmentColor(batch.Body));

        foreach (Ingredient ingredient in ingredients)
            Destroy(ingredient.Body.gameObject);
        ingredients.Clear();
        ResetGrinding();
        SetPestleLift(0f);
    }

    private void AnimateOutput()
    {
        outputElapsed += Time.deltaTime;
        float phase = Mathf.Clamp01(outputElapsed / bowlPhaseDuration);
        float reveal = Mathf.SmoothStep(0f, 1f, phase);
        output.transform.localScale = Vector3.one * Mathf.Lerp(.01f, 1f, reveal);
        output.transform.SetPositionAndRotation(
            depositPoint.position + depositPoint.up * (.045f * (1f - reveal)),
            Quaternion.AngleAxis(-35f * (1f - reveal), depositPoint.up) * bowlRotation);
        if (phase < 1f)
            return;

        float transfer = Mathf.Clamp01((outputElapsed - bowlPhaseDuration) / dustTransferDuration);
        const float emissionDuration = .55f;
        const float flightDuration = 1f - emissionDuration;
        float remaining = 1f - Mathf.Clamp01(transfer / emissionDuration);
        fragments.transform.localScale = Vector3.one * Mathf.Pow(remaining, 1f / 3f);
        float arrived = Mathf.Clamp01((transfer - flightDuration) / emissionDuration);
        if (arrived > 0f)
        {
            settledPowder.SetPositionAndRotation(dustDestination, fragments.transform.rotation);
            settledPowder.localScale = Vector3.one * (settledPowderScale * Mathf.Pow(arrived, 1f / 3f));
            if (!settledPowder.gameObject.activeSelf)
                settledPowder.gameObject.SetActive(true);
        }

        DrawFlyingDust(transfer, emissionDuration, flightDuration);

        if (transfer < 1f)
            return;

        ClearFragments();
        settledPowder = null;
        outputIngredient.MakeCollectible();
        outputCollider.enabled = true;
        ExitStation();
        IsCrushComplete = false;
        CrushHitCount = 0;
    }

    private void PrepareFlyingDust(Color color)
    {
        if (grainMesh == null)
        {
            grainMesh = CreateGrainMesh();
            grainMaterial = new Material(flyingDustMaterial != null ? flyingDustMaterial : fragmentMaterial)
            {
                enableInstancing = true
            };
            grainRenderParams = new RenderParams(grainMaterial)
            {
                matProps = new MaterialPropertyBlock(),
                layer = gameObject.layer,
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off
            };
            glintRenderParams = grainRenderParams;
            glintRenderParams.matProps = new MaterialPropertyBlock();
            glintRenderParams.matProps.SetColor(BaseColor, new Color(1f, .68f, .32f));
            Shader ribbonShader = Resources.Load<Shader>("MortarDustRibbon");
            if (ribbonShader != null)
                CreateDustRibbon(ribbonShader);
        }

        grainRenderParams.matProps.SetColor(BaseColor, color);
        ribbonColor = Color.Lerp(color, new Color(.74f, .42f, .34f), .25f);
    }

    private void DrawFlyingDust(float transfer, float emissionDuration, float flightDuration)
    {
        if (flyingGrainCount == 0)
            return;

        Vector3 path = dustDestination - dustOrigin;
        Vector3 across = Vector3.Cross(Vector3.up, path).normalized;
        if (across == Vector3.zero)
            across = Vector3.right;

        float tail = Mathf.Clamp01((transfer - emissionDuration) / flightDuration);
        float head = Mathf.Clamp01(transfer / flightDuration);
        if (ribbonMesh != null && head > tail)
            DrawDustRibbon(path, across, tail, head);
        if (!SystemInfo.supportsInstancing)
            return;

        float emissionStep = emissionDuration / flyingGrainCount;
        int first = Mathf.Clamp(Mathf.FloorToInt((transfer - flightDuration) / emissionStep + .5f), 0, flyingGrainCount);
        int end = Mathf.Clamp(Mathf.FloorToInt(transfer / emissionStep + .5f), 0, flyingGrainCount);
        int batchCount = 0;
        int glintCount = 0;
        for (int i = first; i < end; i++)
        {
            float emissionTime = emissionStep * (i + .5f);
            float travel = Mathf.Clamp01((transfer - emissionTime) / flightDuration);
            Vector3 center = DustRibbonPoint(path, across, travel, out Vector3 widthAxis, out Vector3 depthAxis);
            float angle = i * 2.399963f + travel * 3f;
            float radialFraction = Mathf.Sqrt(Mathf.Repeat((i + .5f) * .754877666f, 1f));
            bool looseGrain = i % 17 == 0;
            float spread = Mathf.Sin(Mathf.PI * travel);
            float radius = dustStreamRadius * radialFraction * Mathf.Lerp(.4f, looseGrain ? 2.7f : 1.2f, spread);
            Vector3 position = center + radius *
                (widthAxis * Mathf.Cos(angle) + depthAxis * (.35f * Mathf.Sin(angle)));
            float size = Mathf.Lerp(minFlyingGrainSize, maxFlyingGrainSize, (i % 19) / 18f);
            if (i % 211 == 0)
            {
                float flashAt = Mathf.Lerp(.22f, .82f, Mathf.Repeat(i * .618034f, 1f));
                float flash = Mathf.Clamp01(1f - Mathf.Abs(travel - flashAt) / .065f);
                if (flash > 0f)
                {
                    glintMatrices[glintCount++] = Matrix4x4.TRS(position, Quaternion.identity, Vector3.one * (size * (1f + 3f * flash)));
                    if (glintCount == DustBatchSize)
                    {
                        Graphics.RenderMeshInstanced(glintRenderParams, grainMesh, 0, glintMatrices, glintCount);
                        glintCount = 0;
                    }
                    continue;
                }
            }

            grainMatrices[batchCount++] = Matrix4x4.TRS(position, Quaternion.identity, new Vector3(.65f, 1.25f, .8f) * size);
            if (batchCount == DustBatchSize)
            {
                Graphics.RenderMeshInstanced(grainRenderParams, grainMesh, 0, grainMatrices, batchCount);
                batchCount = 0;
            }
        }

        if (batchCount > 0)
            Graphics.RenderMeshInstanced(grainRenderParams, grainMesh, 0, grainMatrices, batchCount);
        if (glintCount > 0)
            Graphics.RenderMeshInstanced(glintRenderParams, grainMesh, 0, glintMatrices, glintCount);
    }

    private Vector3 DustRibbonPoint(Vector3 path, Vector3 across, float travel,
        out Vector3 widthAxis, out Vector3 depthAxis)
    {
        float arc = Mathf.PI * travel;
        float lift = Mathf.Sin(arc);
        Vector3 tangent = path + Vector3.up * (dustArcHeight * Mathf.PI * Mathf.Cos(arc));
        Vector3 outward = Vector3.Cross(tangent, across).normalized;
        float twist = travel * (2f * Mathf.PI);
        float sine = Mathf.Sin(twist);
        float cosine = Mathf.Cos(twist);
        widthAxis = across * cosine + outward * sine;
        depthAxis = outward * cosine - across * sine;
        float sway = Mathf.Sin(travel * 13f - outputElapsed * 7f) * lift * dustStreamRadius;
        return dustOrigin + path * travel + Vector3.up * (dustArcHeight * lift) + across * sway;
    }

    private void CreateDustRibbon(Shader shader)
    {
        ribbonMesh = new Mesh { name = "Mortar Dust Ribbon" };
        ribbonMesh.MarkDynamic();
        ribbonMesh.vertices = ribbonVertices;
        var indices = new int[(RibbonSamples - 1) * 12];
        int index = 0;
        for (int sample = 0; sample < RibbonSamples; sample++)
        {
            int vertex = sample * 4;
            for (int strip = 0; strip < 2; strip++)
            {
                int start = vertex + strip * 2;
                ribbonUv[start + 1] = Vector2.right;
                if (sample == RibbonSamples - 1)
                    continue;
                indices[index++] = start;
                indices[index++] = start + 1;
                indices[index++] = start + 4;
                indices[index++] = start + 1;
                indices[index++] = start + 5;
                indices[index++] = start + 4;
            }
        }

        ribbonMesh.triangles = indices;
        ribbonMaterial = new Material(shader);
        ribbonRenderParams = new RenderParams(ribbonMaterial) { layer = gameObject.layer };
    }

    private void DrawDustRibbon(Vector3 path, Vector3 across, float tail, float head)
    {
        for (int sample = 0; sample < RibbonSamples; sample++)
        {
            float span = sample / (RibbonSamples - 1f);
            float travel = Mathf.Lerp(tail, head, span);
            Vector3 center = DustRibbonPoint(path, across, travel, out Vector3 widthAxis, out Vector3 depthAxis);
            float width = dustStreamRadius * Mathf.Lerp(.35f, 1.5f, Mathf.Sin(travel * Mathf.PI));
            int i = sample * 4;
            ribbonVertices[i] = center - widthAxis * width;
            ribbonVertices[i + 1] = center + widthAxis * width;
            ribbonVertices[i + 2] = center - depthAxis * (width * .48f);
            ribbonVertices[i + 3] = center + depthAxis * (width * .48f);
            Color tint = ribbonColor;
            tint.a = .3f * Mathf.SmoothStep(0f, 1f, Mathf.Min(span, 1f - span) * 4f) *
                Mathf.Lerp(.35f, 1f, Mathf.Sin(travel * Mathf.PI)) * Mathf.Min(1f, (head - tail) * 3f);
            for (int corner = 0; corner < 4; corner++)
            {
                ribbonColors[i + corner] = tint;
                ribbonUv[i + corner].y = travel;
            }
        }

        ribbonMesh.vertices = ribbonVertices;
        ribbonMesh.colors = ribbonColors;
        ribbonMesh.uv = ribbonUv;
        ribbonMesh.RecalculateBounds();
        Graphics.RenderMesh(ribbonRenderParams, ribbonMesh, 0, Matrix4x4.identity);
    }

    private static Mesh CreateGrainMesh()
    {
        // Smooth-shaded icosahedron. At sub-millimetre scale it reads as a sphere.
        const float phi = 1.618034f;
        Vector3[] vertices =
        {
            new(-1, phi, 0), new(1, phi, 0), new(-1, -phi, 0), new(1, -phi, 0),
            new(0, -1, phi), new(0, 1, phi), new(0, -1, -phi), new(0, 1, -phi),
            new(phi, 0, -1), new(phi, 0, 1), new(-phi, 0, -1), new(-phi, 0, 1)
        };
        int[] triangles =
        {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        };
        var normals = new Vector3[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            normals[i] = vertices[i].normalized;
            vertices[i] = normals[i] * .5f;
        }

        return new Mesh { name = "Flying Dust Grain", vertices = vertices, normals = normals, triangles = triangles };
    }

    private void BuildFragments()
    {
        ClearFragments();

        fragments = new GameObject("Crushed Ingredients");
        fragments.transform.SetParent(transform, false);
        fragments.transform.localPosition = Vector3.up * FragmentFloorHeight;

        if (IsCrushComplete)
        {
            BuildPowder();
            return;
        }

        if (fragmentStages.Length == 0)
            return;

        FragmentStage stage = fragmentStages[Mathf.Min(CrushHitCount - 1, fragmentStages.Length - 1)];
        int count = stage.count;
        float size = ingredients[0].IsPetal ? stage.size : stage.size * solidFragmentSizeMultiplier;
        var properties = new MaterialPropertyBlock();
        for (int i = 0; i < count; i++)
        {
            float angle = i * 2.399963f;
            float fragmentSize = size * (.7f + (i % 5) * .15f);
            // Reserve clearance for the full rotated mesh, including the largest chunks.
            float horizontalClearance = fragmentMesh.bounds.extents.magnitude * fragmentSize;
            float radius = Mathf.Max(0f, FragmentPileRadius - horizontalClearance) * Mathf.Sqrt((i + .5f) / count);
            var fragment = new GameObject("Fragment", typeof(MeshFilter), typeof(MeshRenderer));
            Transform piece = fragment.transform;
            piece.SetParent(fragments.transform, false);
            piece.localPosition = new Vector3(Mathf.Cos(angle) * radius, fragmentSize * .45f, Mathf.Sin(angle) * radius);
            piece.localRotation = Quaternion.Euler(i * 29f, i * 73f, i * 47f);
            piece.localScale = new Vector3(1f, .7f, .85f) * fragmentSize;
            fragment.GetComponent<MeshFilter>().sharedMesh = fragmentMesh;
            MeshRenderer renderer = fragment.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = fragmentMaterial;

            Color color = GetFragmentColor(ingredients[i % ingredients.Count].Body);
            color *= .8f + (i % 7) * .06f;
            color.a = 1f;
            properties.SetColor(BaseColor, color);
            properties.SetColor(ColorProperty, color);
            renderer.SetPropertyBlock(properties);
        }
    }

    private void BuildPowder()
    {
        const int rings = 12;
        const int segments = 64;
        const float height = .015f;
        var vertices = new Vector3[1 + rings * segments];
        var uv = new Vector2[vertices.Length];
        var triangles = new List<int>((2 * rings - 1) * segments * 3);
        vertices[0] = Vector3.up * height;
        uv[0] = Vector2.one * .5f;

        for (int ring = 0; ring < rings; ring++)
        {
            float t = (ring + 1f) / rings;
            int start = 1 + ring * segments;
            for (int segment = 0; segment < segments; segment++)
            {
                float angle = 2f * Mathf.PI * segment / segments;
                float radius = PowderPileRadius * t * (.94f + .04f * Mathf.Sin(5f * angle) + .02f * Mathf.Cos(9f * angle));
                float x = radius * Mathf.Cos(angle);
                float z = radius * Mathf.Sin(angle);
                float noise = Mathf.PerlinNoise(x * 420f + 11f, z * 420f + 11f) - .5f;
                float y = (1f - t * t) * (height + noise * .0015f);
                int current = start + segment;
                int next = start + (segment + 1) % segments;
                vertices[current] = new Vector3(x, y, z);
                uv[current] = new Vector2(x, z) / (2f * PowderPileRadius) + Vector2.one * .5f;

                if (ring == 0)
                {
                    triangles.Add(0);
                    triangles.Add(next);
                    triangles.Add(current);
                }
                else
                {
                    triangles.Add(current - segments);
                    triangles.Add(next - segments);
                    triangles.Add(current);
                    triangles.Add(next - segments);
                    triangles.Add(next);
                    triangles.Add(current);
                }
            }
        }

        powderMesh = new Mesh { name = "Settled Powder" };
        powderMesh.vertices = vertices;
        powderMesh.uv = uv;
        powderMesh.SetTriangles(triangles, 0);
        powderMesh.RecalculateNormals();

        Color tint = Color.clear;
        foreach (Ingredient ingredient in ingredients)
            tint += GetFragmentColor(ingredient.Body);
        tint /= ingredients.Count;
        tint = Color.Lerp(tint, new Color(.92f, .86f, .77f), .17f);
        tint.a = 1f;

        const int resolution = 128;
        powderTexture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, true)
        {
            name = "Powder Grain",
            wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[resolution * resolution];
        var grain = new System.Random(815);
        for (int i = 0; i < pixels.Length; i++)
        {
            float mottling = Mathf.PerlinNoise((i % resolution) * .16f, (i / resolution) * .16f);
            float brightness = .76f + .22f * (float)grain.NextDouble() + .14f * mottling;
            Color pixel = tint * brightness;
            pixel.a = 1f;
            pixels[i] = pixel;
        }

        powderTexture.SetPixels32(pixels);
        powderTexture.Apply(true, true);
        fragments.AddComponent<MeshFilter>().sharedMesh = powderMesh;
        var renderer = fragments.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = fragmentMaterial;
        var properties = new MaterialPropertyBlock();
        properties.SetTexture("_BaseMap", powderTexture);
        properties.SetColor(BaseColor, Color.white);
        properties.SetFloat("_Smoothness", 0f);
        properties.SetFloat("_Metallic", 0f);
        renderer.SetPropertyBlock(properties);
    }

    private void OnDestroy()
    {
        Destroy(grainMesh);
        Destroy(grainMaterial);
        Destroy(ribbonMesh);
        Destroy(ribbonMaterial);
        Destroy(powderMesh);
        Destroy(powderTexture);
    }

    private static Color GetFragmentColor(Rigidbody body)
    {
        Petal petal = body.GetComponentInChildren<Petal>(true);
        if (petal != null && !petal.IsRare)
        {
            return petal.Type switch
            {
                PetalType.Rose => new Color(.65f, .12f, .23f),
                PetalType.PinkDaisy => new Color(.81f, .4f, .58f),
                _ => new Color(.92f, .87f, .69f)
            };
        }

        var renderer = body.GetComponentInChildren<Renderer>(true);
        Material material = renderer != null ? renderer.sharedMaterial : null;
        return material != null && material.HasProperty(BaseColor)
            ? material.GetColor(BaseColor)
            : new Color(.55f, .38f, .23f);
    }

    private void LateUpdate()
    {
        if (IsCrushComplete)
        {
            AnimateOutput();
            return;
        }

        if (fragments == null)
            return;

        float age = Mathf.Clamp01((Time.time - impactTime) / .18f);
        float bounce = (IsCrushComplete ? .003f : .014f) * Mathf.Sin(age * Mathf.PI) * (1f - age);
        fragments.transform.localPosition = Vector3.up * (FragmentFloorHeight + bounce);
    }

    private void ClearFragments()
    {
        if (fragments == null)
            return;

        fragments.SetActive(false);
        Destroy(fragments);
        fragments = null;
    }

    private void ResetCrushing()
    {
        CrushHitCount = 0;
        ClearFragments();
        foreach (Ingredient ingredient in ingredients)
        {
            ingredient.Loaded = false;
            if (ingredient.Body != null)
                ingredient.Body.gameObject.SetActive(true);
        }

        ArrangeIngredients();
    }

    private void OnDisable()
    {
        if (isActive)
            ExitStation();

        if (!IsCrushComplete)
        {
            foreach (Ingredient ingredient in ingredients)
                ReleaseIngredient(ingredient);
            ingredients.Clear();
        }
    }

    private void EnterStation()
    {
        if (cameraTransform == null || playerController == null || playerInteraction == null)
        {
            Debug.LogWarning("MortarStation could not locate the player camera and controllers.", this);
            return;
        }

        savedCameraLocalPosition = cameraTransform.localPosition;
        savedCameraLocalRotation = cameraTransform.localRotation;

        isActive = true;
        ActiveStation = this;
        enteredFrame = Time.frameCount;
        ResetGrinding();

        if (playerController != null)
        {
            playerControllerWasEnabled = playerController.enabled;
            playerController.enabled = false;
        }

        playerInteraction?.SetInteractionsBlocked(true);
        interactionCrosshair?.SetSuppressed(true);

        if (topDownViewPoint != null)
        {
            cameraTransform.SetPositionAndRotation(topDownViewPoint.position, topDownViewPoint.rotation);
        }
        else
        {
            Vector3 fallbackPosition = transform.position + Vector3.up * fallbackViewHeight;
            Quaternion fallbackRotation = Quaternion.Euler(90f, 0f, 0f);
            cameraTransform.SetPositionAndRotation(fallbackPosition, fallbackRotation);
        }

        SetStationCursor(true);
    }

    public void ExitStation()
    {
        if (!isActive)
            return;

        isActive = false;
        if (ActiveStation == this)
            ActiveStation = null;

        lastExitFrame = Time.frameCount;
        draggedIngredient = null;
        // An enchanted pestle carries on with a loaded bowl after the player steps away.
        if (!GrindsItself)
        {
            ResetGrinding();
            SetPestleLift(0f);
            if (!IsCrushComplete)
                ResetCrushing();
        }

        if (cameraTransform != null)
        {
            cameraTransform.localPosition = savedCameraLocalPosition;
            cameraTransform.localRotation = savedCameraLocalRotation;
        }

        if (playerController != null)
            playerController.enabled = playerControllerWasEnabled;

        playerInteraction?.SetInteractionsBlocked(false);
        interactionCrosshair?.SetSuppressed(false);
        SetStationCursor(false);
    }

    private void ResolvePlayerReferences()
    {
        if (playerController == null)
            playerController = PlayerController.Instance != null
                ? PlayerController.Instance
                : FindAnyObjectByType<PlayerController>();

        if (playerInteraction == null)
            playerInteraction = FindAnyObjectByType<PlayerInteraction>();

        if (playerCamera == null)
        {
            if (playerInteraction != null && playerInteraction.PlayerCamera != null)
                playerCamera = playerInteraction.PlayerCamera;
            else if (playerController != null && playerController.CameraTransform != null)
                playerCamera = playerController.CameraTransform.GetComponent<Camera>();
            else if (Camera.main != null)
                playerCamera = Camera.main;
            else
                playerCamera = FindAnyObjectByType<Camera>();
        }

        if (interactionCrosshair == null)
            interactionCrosshair = playerCamera != null
                ? playerCamera.GetComponent<InteractionCrosshair>()
                : FindAnyObjectByType<InteractionCrosshair>();

        cameraTransform = playerCamera != null ? playerCamera.transform : null;
    }

    private static void SetStationCursor(bool active)
    {
        if (PauseMenu.Instance != null)
        {
            PauseMenu.Instance.SetStationCursorActive(active);
            return;
        }

        Cursor.lockState = active ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = active;
    }
}
