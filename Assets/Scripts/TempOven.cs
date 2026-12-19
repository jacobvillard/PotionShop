
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Accepts trays holding uncooked petals, cooks them on the longest remaining
/// timer, and returns the completed tray when the player interacts with it.
/// Displays periodic floating timer popups that fade out over time.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class TempOven : MonoBehaviour, IInteractable
{
    private enum OvenState { Empty, Cooking, Finished }

    [Header("Oven Parts")]
    [SerializeField] private Transform spinTransform;
    [SerializeField] private Transform traySlot;
    [SerializeField] private Transform cookposition;
    [SerializeField] private Transform doorTransform;
    [SerializeField] private Vector3 doorOpenOffsetEuler = new Vector3(0f, 90f, 0f);
    [SerializeField, Min(0.01f)] private float doorAnimationDuration = 0.35f;

    [Header("Cooking")]
    [SerializeField, Min(0f)] private float timeReductionPerInteraction = 60f;
    [SerializeField, Min(0f)] private float failedSkillCheckTimeIncrease = 10f;
    [SerializeField] private float spinSpeed = 180f;
    [SerializeField] private Vector3 spinAxis = Vector3.forward;
    [SerializeField, Min(1f)] private float interactionSpinMultiplier = 3f;
    [SerializeField, Min(0f)] private float interactionSpinBoostDuration = 0.4f;

    [Header("Floating Timer")]
    [SerializeField] private OvenTimerPopup timerPopupPrefab;
    [SerializeField, Min(0.1f)] private float timerEmitInterval = 2f;
    [SerializeField] private Transform timerSpawnPoint;    [SerializeField] private Color normalTimerColour = new Color(1f, 0.95f, 0.82f);
    [SerializeField] private Color interactionTimerColour = new Color(1f, 0.83f, 0.23f);
    [SerializeField] private Color finishedTimerColour = new Color(0.66f, 0.94f, 0.63f);

    [Header("Skill Check")]
    [SerializeField] private SkillCheck skillCheckUi;
    [SerializeField, Min(0.1f)] private float skillCheckCloseDistance = 3.5f;

    private readonly List<Petal> cookingPetals = new();

    private const float SelfCheckDelay = 3f;
    private float selfCheckTime;
    private OvenState state;
    private Tray tray;
    private Rigidbody trayRigidbody;
    private Transform trayOriginalParent;

    private bool trayWasKinematic;
    private bool trayUsedGravity;

    private Quaternion spinStartingLocalRotation;
    private float remainingCookTime;

    private Quaternion doorClosedRotation;
    private Coroutine doorRoutine;

    private Vector3 implicitTraySlotPosition;
    private bool usesImplicitTraySlot;

    private float spinBoostEndTime;
    private float nextTimerEmission;
    private Transform player;

    private void Awake()
    {
        // The existing furnace keeps its trigger on the root while this
        // script may live on the rotating Cylinder child.
        BoxCollider ovenCollider = GetComponentInParent<BoxCollider>();

        if (ovenCollider == null)
        {
            Debug.LogError(
                "TempOven needs a BoxCollider on itself or a parent.",
                this
            );

            enabled = false;
            return;
        }

        ovenCollider.isTrigger = true;

        if (spinTransform == null)
            spinTransform = transform;

        if (traySlot == null)
        {
            traySlot = ovenCollider.transform;
            implicitTraySlotPosition = ovenCollider.center;
            usesImplicitTraySlot = true;
        }

        if (doorTransform == null)
            doorTransform = transform.Find("GameObject/Cylinder.004");
        
    }

    private void Start()
    {
        if (doorTransform == null)
            return;

        // Capture the authored closed pose, then open the oven.
        doorClosedRotation = doorTransform.localRotation;
        SetDoorOpen(true, true);
    }

    private void Update()
    {
        if (state != OvenState.Cooking)
            return;

        // Spin faster briefly when the player interacts.
        float activeSpinSpeed = spinSpeed *
            (Time.time < spinBoostEndTime
                ? interactionSpinMultiplier
                : 1f);

        float rotationAmount = activeSpinSpeed * Time.deltaTime;

        spinTransform.Rotate(
            spinAxis.normalized,
            rotationAmount,
            Space.Self
        );

// Spin the tray independently
        if (tray != null)
        {
            tray.transform.Rotate(
                spinAxis.normalized,
                rotationAmount,
                Space.Self
            );
        }
        
        

        float cookSpeed = ShopProgress.Has(ShopProgress.Oven) ? 4f / 3f : 1f;
        remainingCookTime = Mathf.Max(
            0f,
            remainingCookTime - Time.deltaTime * cookSpeed
        );

        if (skillCheckUi != null && skillCheckUi.IsOpen)
        {
            skillCheckUi.SetRemainingTime(remainingCookTime);

            if (PlayerController.Instance != null &&
                (PlayerController.Instance.transform.position - transform.position)
                    .sqrMagnitude > skillCheckCloseDistance * skillCheckCloseDistance)
            {
                skillCheckUi.Close();
            }
        }

        // Emit a fresh floating timer at the configured interval.
        if (Time.time >= nextTimerEmission && remainingCookTime > 0f)
        {
            EmitTimer();
            nextTimerEmission = Time.time + timerEmitInterval;
        }

        if (remainingCookTime <= 0f)
        {
            FinishCooking();
            return;
        }

        if (Time.time >= selfCheckTime && ShopProgress.Has(EnchantmentCatalog.AutoOven))
        {
            selfCheckTime = float.PositiveInfinity;
            ReduceCookTime();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        TryAcceptTray(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryAcceptTray(other);
    }

    private void TryAcceptTray(Collider other)
    {
        if (state != OvenState.Empty)
            return;

        Tray candidate = other.GetComponentInParent<Tray>();

        if (candidate == null ||
            !TryGetUncookedPetals(candidate, cookingPetals))
        {
            return;
        }

        tray = candidate;
        trayRigidbody = tray.GetComponent<Rigidbody>();

        if (trayRigidbody == null)
        {
            cookingPetals.Clear();
            tray = null;
            return;
        }

        trayOriginalParent = tray.transform.parent;
        spinStartingLocalRotation = spinTransform.localRotation;

        trayWasKinematic = trayRigidbody.isKinematic;
        trayUsedGravity = trayRigidbody.useGravity;

        trayRigidbody.linearVelocity = Vector3.zero;
        trayRigidbody.angularVelocity = Vector3.zero;
        trayRigidbody.isKinematic = true;
        trayRigidbody.useGravity = false;

        tray.SetContentsLocked(true);

        // Preserve world scale when parenting beneath the furnace hierarchy.
        tray.transform.position = cookposition.transform.position;
        tray.transform.SetParent(cookposition);
  

        //tray.transform.localPosition = Vector3.zero;
        //tray.transform.localRotation = Quaternion.identity;

        // Preserve the authored starting orientation on insertion.
        // The tray inherits subsequent rotations from its parent.

        remainingCookTime = 0f;

        foreach (Petal petal in cookingPetals)
        {
            petal.BeginCooking();

            remainingCookTime = Mathf.Max(
                remainingCookTime,
                petal.RemainingCookingTime
            );
        }

        state = OvenState.Cooking;
        selfCheckTime = Time.time + SelfCheckDelay;

        // Immediately display the initial countdown.
        EmitTimer();
        nextTimerEmission = Time.time + timerEmitInterval;

        SetDoorOpen(false, false);
    }

    public void Interact()
    {
        if (state == OvenState.Cooking)
        {
            OpenSkillCheck();
            return;
        }

        if (state == OvenState.Finished)
            ReturnTrayToPlayer();
    }

    /// <summary>One timing check passed without the player, for the Watchful Oven enchantment.</summary>
    private void ReduceCookTime()
    {
        float reduction = Mathf.Min(
            timeReductionPerInteraction,
            remainingCookTime
        );

        if (reduction <= 0f)
            return;

        remainingCookTime -= reduction;

        spinBoostEndTime =
            Time.time + interactionSpinBoostDuration;

        foreach (Petal petal in cookingPetals)
        {
            if (petal != null)
                petal.AdvanceCooking(reduction);
        }

        // Emit a yellow, boosted countdown on interaction.
        EmitTimer(interaction: true);

        // Restart the regular countdown interval.
        nextTimerEmission = Time.time + timerEmitInterval;

        if (remainingCookTime <= 0f)
            FinishCooking();
    }

    private void OpenSkillCheck()
    {
        if (skillCheckUi == null)
            skillCheckUi = FindFirstObjectByType<SkillCheck>(FindObjectsInactive.Include);

        if (skillCheckUi == null || skillCheckUi.IsOpen)
            return;

        skillCheckUi.Open(remainingCookTime, ResolveSkillCheck);
    }

    private void ResolveSkillCheck(bool success)
    {
        if (state != OvenState.Cooking)
            return;

        PlaytestLog.Event("Check", success ? "Passed" : "Missed");
        float timeDelta = success
            ? -Mathf.Min(timeReductionPerInteraction, remainingCookTime)
            : failedSkillCheckTimeIncrease;

        remainingCookTime = Mathf.Max(0f, remainingCookTime + timeDelta);
        spinBoostEndTime = Time.time + interactionSpinBoostDuration;

        if (success)
        {
            foreach (Petal petal in cookingPetals)
            {
                if (petal != null)
                    petal.AdvanceCooking(-timeDelta);
            }
        }

        skillCheckUi?.SetRemainingTime(remainingCookTime);
        skillCheckUi?.ShowTimeChange(timeDelta);
        EmitTimer(interaction: true);
        nextTimerEmission = Time.time + timerEmitInterval;

        if (remainingCookTime <= 0f)
            FinishCooking();
    }

    private void FinishCooking()
    {
        if (state != OvenState.Cooking)
            return;

        foreach (Petal petal in cookingPetals)
        {
            if (petal != null)
                petal.SetCooked();
        }

        state = OvenState.Finished;
        PlaytestLog.Event("Station", $"Oven: {cookingPetals.Count} cooked");

        skillCheckUi?.Close();

        spinTransform.localRotation = spinStartingLocalRotation;
        SetDoorOpen(true, false);

        // Display a final green completion message.
        EmitTimer(finished: true);
    }

    private void ReturnTrayToPlayer()
    {
        if (tray == null || trayRigidbody == null)
        {
            ResetOven();
            return;
        }

        tray.transform.SetParent(trayOriginalParent, true);
        tray.SetContentsLocked(false);

        trayRigidbody.isKinematic = trayWasKinematic;
        trayRigidbody.useGravity = trayUsedGravity;

        trayRigidbody.linearVelocity = Vector3.zero;
        trayRigidbody.angularVelocity = Vector3.zero;

        if (!trayRigidbody.isKinematic)
        {
            FindFirstObjectByType<PlayerInteraction>()
                ?.TryPickupFromStation(trayRigidbody);
        }

        ResetOven();
    }

    private void ResetOven()
    {
        cookingPetals.Clear();

        if (tray != null)
            tray.SetContentsLocked(false);

        tray = null;
        trayRigidbody = null;
        trayOriginalParent = null;

        remainingCookTime = 0f;
        spinBoostEndTime = 0f;
        nextTimerEmission = 0f;

        state = OvenState.Empty;

        skillCheckUi?.Close();

        SetDoorOpen(true, false);
    }

    private static bool TryGetUncookedPetals(
        Tray candidate,
        List<Petal> results)
    {
        results.Clear();

        foreach (GameObject attachedObject in candidate.AttachedGameObjects)
        {
            if (attachedObject == null)
                continue;

            foreach (Petal petal in
                attachedObject.GetComponentsInChildren<Petal>(true))
            {
                if (petal != null &&
                    petal.State != PetalState.Cooked &&
                    !results.Contains(petal))
                {
                    results.Add(petal);
                }
            }
        }

        return results.Count > 0;
    }

    
    private void EmitTimer(bool interaction = false, bool finished = false)
    {
        if (timerPopupPrefab == null)
            return;
        



        string message;

        if (finished)
        {
            message = "DONE!";
        }
        else
        {
            int totalSeconds = Mathf.CeilToInt(remainingCookTime);
            message = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
        }

        Color colour = finished
            ? finishedTimerColour
            : interaction
                ? interactionTimerColour
                : normalTimerColour;



        
        if (timerSpawnPoint == null)
        {
            Debug.LogWarning("Timer Spawn Point not assigned!", this);
            return;
        }
        
        Vector3 spawnPosition = timerSpawnPoint.position;

        Vector3 direction = spawnPosition - PlayerController.Instance.transform.position;
        direction.y = 0f;

        Quaternion spawnRotation = direction.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(direction, Vector3.up) * Quaternion.Euler(0f, -90f, 0f)
            : Quaternion.Euler(0f, 90f, 0f);

        OvenTimerPopup popup = Instantiate(
            timerPopupPrefab,
            spawnPosition,
            spawnRotation
        );

        popup.Play(message, colour, interaction || finished);

    }


    private void SetDoorOpen(bool open, bool instant)
    {
        if (doorTransform == null)
            return;

        if (doorRoutine != null)
        {
            StopCoroutine(doorRoutine);
            doorRoutine = null;
        }

        Quaternion target =
            doorClosedRotation *
            Quaternion.Euler(
                open ? doorOpenOffsetEuler : Vector3.zero
            );

        if (instant)
        {
            doorTransform.localRotation = target;
            return;
        }

        doorRoutine = StartCoroutine(AnimateDoor(target));
    }

    private IEnumerator AnimateDoor(Quaternion target)
    {
        Quaternion start = doorTransform.localRotation;
        float elapsed = 0f;

        while (elapsed < doorAnimationDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(
                elapsed / doorAnimationDuration
            );

            doorTransform.localRotation =
                Quaternion.Slerp(start, target, t);

            yield return null;
        }

        doorTransform.localRotation = target;
        doorRoutine = null;
    }
}
