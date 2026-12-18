using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// A repeatable oven skill check. While it is open, the interact key or Escape
/// closes it; every other keyboard key and the configured Use binding attempts it.
/// </summary>
public class SkillCheck : MonoBehaviour
{
    public static bool BlocksPause { get; private set; }

    [Header("Dial")]
    [SerializeField] private RectTransform target;
    [SerializeField] private float start = -197.85f;
    [SerializeField] private float end = -498.4f;
    [SerializeField] private RectTransform point;
    [SerializeField] private UnityEngine.UI.Image pointerImage;
    [SerializeField] private Color acceptablePointerColor = new(0.35f, 1f, 0.35f);
    [SerializeField, Range(1f, 90f)] private float successWindowDegrees = 22.5f;

    [Header("Pointer Speeds")]
    [SerializeField, Min(1f)] private float slowPointSpeed = 300f;
    [SerializeField, Min(1f)] private float mediumPointSpeed = 450f;
    [SerializeField, Min(1f)] private float fastPointSpeed = 600f;
    [SerializeField, Range(0f, 1f)] private float slowSpeedChance = 0.4f;
    [SerializeField, Range(0f, 1f)] private float mediumSpeedChance = 0.4f;

    [Header("Incorrect Press Feedback")]
    [SerializeField] private TextMeshProUGUI incorrectPressMarker;
    [SerializeField, Min(0f)] private float incorrectMarkerRadius = 172f;
    [SerializeField, Min(0.05f)] private float incorrectMarkerDuration = 0.45f;

    [Header("Oven Time")]
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private Color normalTextColor = Color.white;
    [SerializeField] private Color successTextColor = new(0.65f, 1f, 0.65f);
    [SerializeField] private Color failureTextColor = new(1f, 0.55f, 0.4f);
    [SerializeField, Min(0.05f)] private float feedbackDuration = 0.45f;

    private Action<bool> onCheckResolved;
    private float remainingSeconds;
    private float targetGraphicRotation;
    private float targetRotation;
    private float currentPointSpeed;
    private float pointerTravelDegrees;
    private float incorrectMarkerEndsAt;
    private string changeText = string.Empty;
    private float feedbackEndsAt;
    private bool isOpen;
    private int openedFrame;
    private Color normalPointerColor;

    private void Awake()
    {
        if (pointerImage == null && point != null)
            pointerImage = point.GetComponent<UnityEngine.UI.Image>();

        if (pointerImage != null)
            normalPointerColor = pointerImage.color;

        EnsureTimerText();
        gameObject.SetActive(false);
    }

    public bool IsOpen => isOpen;

    public void Open(float secondsLeft, Action<bool> checkResolved)
    {
        EnsureTimerText();

        remainingSeconds = Mathf.Max(0f, secondsLeft);
        onCheckResolved = checkResolved;
        isOpen = true;
        BlocksPause = true;
        openedFrame = Time.frameCount;
        changeText = string.Empty;
        feedbackEndsAt = 0f;
        gameObject.SetActive(true);
        HideIncorrectMarker();

        StartNextCheck();
        RefreshText(normalTextColor);
    }

    public void Close()
    {
        isOpen = false;
        BlocksPause = false;
        onCheckResolved = null;
        HideIncorrectMarker();
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        // Covers external deactivation as well as Close().
        isOpen = false;
        BlocksPause = false;
    }

    public void SetRemainingTime(float secondsLeft)
    {
        remainingSeconds = Mathf.Max(0f, secondsLeft);

        if (isOpen)
            RefreshText(Time.unscaledTime < feedbackEndsAt ? timerText.color : normalTextColor);
    }

    public void ShowTimeChange(float timeDelta)
    {
        changeText = timeDelta < 0f
            ? $"{timeDelta:0}s"
            : $"+{timeDelta:0}s";

        feedbackEndsAt = Time.unscaledTime + feedbackDuration;
        RefreshText(timeDelta < 0f ? successTextColor : failureTextColor);
    }

    private void Update()
    {
        if (!isOpen)
            return;

        if (point != null)
        {
            float rotationThisFrame = currentPointSpeed * Time.unscaledDeltaTime;
            point.Rotate(0f, 0f, -rotationThisFrame);
            pointerTravelDegrees += rotationThisFrame;
        }

        UpdatePointerColor();

        if (incorrectPressMarker != null &&
            Time.unscaledTime >= incorrectMarkerEndsAt)
        {
            incorrectPressMarker.gameObject.SetActive(false);
        }

        if (pointerTravelDegrees >= 360f)
        {
            ShowIncorrectMarker();
            ResolveAttempt(false);
            return;
        }

        if (Time.unscaledTime >= feedbackEndsAt && !string.IsNullOrEmpty(changeText))
        {
            changeText = string.Empty;
            RefreshText(normalTextColor);
        }

        // Do not turn the same interact-key press that opened this root into
        // an immediate attempt.
        if (Time.frameCount == openedFrame || Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
            return;
        }

        // Pressing Interact a second time dismisses this UI instead of making
        // an attempt. This also matches the physical oven interaction key.
        if (SettingsManager.InteractPressed())
        {
            Close();
            return;
        }

        bool attemptPressed = Keyboard.current.anyKey.wasPressedThisFrame ||
                              SettingsManager.UsePressed();

        if (!attemptPressed)
            return;

        bool success = IsPointerInTarget(out _);

        if (!success)
            ShowIncorrectMarker();

        ResolveAttempt(success);
    }

    private bool IsPointerInTarget(out float difference)
    {
        if (point == null || target == null)
        {
            difference = float.PositiveInfinity;
            return false;
        }

        // The dial graphic starts already rotated. Compare against its
        // offset from the authored start angle, not its raw transform angle.
        difference = Mathf.Abs(Mathf.DeltaAngle(
            point.localEulerAngles.z,
            targetRotation
        ));

        return difference <= EnchantmentCatalog.Tune(EnchantmentCatalog.SteadyHand, successWindowDegrees, 1.33f) * PlayerEffects.Precision;
    }

    private void UpdatePointerColor()
    {
        if (pointerImage == null)
            return;

        pointerImage.color = IsPointerInTarget(out _)
            ? acceptablePointerColor
            : normalPointerColor;
    }

    private void ResolveAttempt(bool success)
    {
        onCheckResolved?.Invoke(success);

        // The oven may have completed and closed us during the callback.
        if (isOpen)
            StartNextCheck();
    }

    private void StartNextCheck()
    {
        if (target == null || point == null)
            return;

        // Keep the graphic on its authored start/end sweep, then convert that
        // absolute angle into the pointer's local-angle space for hit testing.
        float newRotation = UnityEngine.Random.Range(
            Mathf.Min(start, end),
            Mathf.Max(start, end)
        );
        targetGraphicRotation = Mathf.Clamp(
            newRotation,
            Mathf.Min(start, end),
            Mathf.Max(start, end)
        );
        target.localRotation = Quaternion.Euler(0f, 0f, targetGraphicRotation);
        targetRotation = targetGraphicRotation;
        point.localRotation = Quaternion.identity;
        pointerTravelDegrees = 0f;
        currentPointSpeed = SelectPointSpeed();
    }

    private float SelectPointSpeed()
    {
        float roll = UnityEngine.Random.value;
        float slowChance = Mathf.Clamp01(slowSpeedChance);
        float mediumChance = Mathf.Clamp01(mediumSpeedChance);

        if (roll < slowChance)
            return slowPointSpeed;

        if (roll < slowChance + mediumChance)
            return mediumPointSpeed;

        return fastPointSpeed;
    }

    private void ShowIncorrectMarker()
    {
        EnsureIncorrectMarker();

        if (incorrectPressMarker == null || point == null)
            return;

        float radians = point.localEulerAngles.z * Mathf.Deg2Rad;
        Vector2 direction = new(-Mathf.Sin(radians), Mathf.Cos(radians));
        incorrectPressMarker.rectTransform.anchoredPosition =
            direction * incorrectMarkerRadius;
        incorrectPressMarker.gameObject.SetActive(true);
        incorrectMarkerEndsAt = Time.unscaledTime + incorrectMarkerDuration;
    }

    private void RefreshText(Color color)
    {
        if (timerText == null)
            return;

        int seconds = Mathf.CeilToInt(remainingSeconds);
        timerText.color = color;
        timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
    }

    private void EnsureTimerText()
    {
        if (timerText != null)
            return;

        GameObject label = new("Oven Time", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(transform, false);

        RectTransform rect = label.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -130f);
        rect.sizeDelta = new Vector2(420f, 170f);

        timerText = label.GetComponent<TextMeshProUGUI>();
        timerText.alignment = TextAlignmentOptions.Center;
        timerText.fontSize = 52f;
        timerText.textWrappingMode = TextWrappingModes.NoWrap;
        timerText.raycastTarget = false;
    }

    private void HideIncorrectMarker()
    {
        if (incorrectPressMarker != null)
            incorrectPressMarker.gameObject.SetActive(false);
    }

    private void EnsureIncorrectMarker()
    {
        if (incorrectPressMarker != null)
            return;

        GameObject marker = new(
            "Skill Check Incorrect Press",
            typeof(RectTransform),
            typeof(TextMeshProUGUI)
        );
        marker.transform.SetParent(transform, false);

        RectTransform rect = marker.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(32f, 32f);

        incorrectPressMarker = marker.GetComponent<TextMeshProUGUI>();
        incorrectPressMarker.text = "×";
        incorrectPressMarker.alignment = TextAlignmentOptions.Center;
        incorrectPressMarker.color = Color.red;
        incorrectPressMarker.fontSize = 34f;
        incorrectPressMarker.raycastTarget = false;
        incorrectPressMarker.gameObject.SetActive(false);
    }
}
