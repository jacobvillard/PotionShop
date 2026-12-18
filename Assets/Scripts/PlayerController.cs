using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    
    public static PlayerController Instance;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private float jumpHeight = 1.5f;

    /// <summary>
    /// Height of a jump under the Jump potion. There is no jump without one.
    /// </summary>
    public float JumpHeight => jumpHeight;
    public Transform CameraTransform => cameraTransform;

    [Header("Mouse Look")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float maxLookAngle = 80f;
    [Tooltip("Smooths small mouse-input steps. Set to 0 for raw mouse look.")]
    [SerializeField, Range(0f, 0.15f)] private float mouseSmoothing = 0.03f;

    private CharacterController controller;
    private Vector3 velocity;
    private float cameraPitch;
    private Vector2 smoothedMouseDelta;
    private Vector2 mouseSmoothVelocity;
    private PlayerEffects effects;
    private Vector3 dashVelocity;
    private float nextDash;

    private const float DashSeconds = .16f;
    private const float DashCooldown = .8f;
    private const float RiseSpeed = 1.4f;


    private void Awake()
    {
        
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        controller = GetComponent<CharacterController>();
        effects = GetComponent<PlayerEffects>();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnDisable()
    {
        velocity = Vector3.zero;
        dashVelocity = Vector3.zero;
        smoothedMouseDelta = Vector2.zero;
        mouseSmoothVelocity = Vector2.zero;
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        HandleMovement();
        HandleMouseLook();
    }

    private void HandleMovement()
    {
        Vector2 input = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed)
                input.y += 1;

            if (Keyboard.current.sKey.isPressed)
                input.y -= 1;

            if (Keyboard.current.dKey.isPressed)
                input.x += 1;

            if (Keyboard.current.aKey.isPressed)
                input.x -= 1;
        }

        Vector3 move =
            transform.right * input.x +
            transform.forward * input.y;

        move = Vector3.ClampMagnitude(move, 1f);
        if (effects != null)
            move *= effects.SpeedMultiplier * effects.InputSign;

        if (effects != null && effects.CanPhase)
        {
            // Walls are ignored, so the floor is too. Hold the height instead of falling.
            velocity = Vector3.zero;
            transform.position += move * moveSpeed * Time.deltaTime;
            return;
        }

        // The sideways move below resets isGrounded, so keep what the last downward move found.
        bool grounded = controller.isGrounded;
        controller.Move((move * moveSpeed + Dash(move)) * Time.deltaTime);

        if (grounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }

        ApplyVerticalEffects(grounded);

        if ((controller.Move(velocity * Time.deltaTime) & CollisionFlags.Above) != 0 && velocity.y > 0f)
            velocity.y = 0f;
    }

    private void ApplyVerticalEffects(bool grounded)
    {
        bool space = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
        if (effects != null && effects.CanRise)
        {
            float target = space ? RiseSpeed : -.35f;
            if (space && grounded) velocity.y = 0f;
            velocity.y = Mathf.MoveTowards(velocity.y, target, 6f * Time.deltaTime);
            return;
        }

        if (effects != null && effects.JumpHeight > 0f && grounded &&
            Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            velocity.y = Mathf.Sqrt(2f * -gravity * effects.JumpHeight);

        float pull = effects != null && velocity.y < 0f && !grounded ? effects.FallGravity : 1f;
        velocity.y += gravity * pull * Time.deltaTime;
    }

    private Vector3 Dash(Vector3 move)
    {
        if (effects != null && effects.CanDash && Time.time >= nextDash &&
            Keyboard.current != null && Keyboard.current.leftShiftKey.wasPressedThisFrame)
        {
            nextDash = Time.time + DashCooldown;
            Vector3 direction = move.sqrMagnitude > .01f ? move.normalized : transform.forward;
            dashVelocity = direction * (effects.DashDistance / DashSeconds);
        }

        if (Time.time > nextDash - DashCooldown + DashSeconds) dashVelocity = Vector3.zero;
        return dashVelocity;
    }

    private void HandleMouseLook()
    {
        if (Mouse.current == null || cameraTransform == null)
            return;

        Vector2 rawMouseDelta = Mouse.current.delta.ReadValue();
        smoothedMouseDelta = mouseSmoothing > 0f
            ? Vector2.SmoothDamp(
                smoothedMouseDelta,
                rawMouseDelta,
                ref mouseSmoothVelocity,
                mouseSmoothing)
            : rawMouseDelta;

        float sensitivity = SettingsManager.Current != null
            ? SettingsManager.Current.mouseSensitivity
            : mouseSensitivity;
        float mouseX = smoothedMouseDelta.x * sensitivity;
        float mouseY = smoothedMouseDelta.y * sensitivity;

        // Turn player left/right
        transform.Rotate(Vector3.up * mouseX);

        // Look up/down
        cameraPitch -= mouseY;
        cameraPitch = Mathf.Clamp(
            cameraPitch,
            -maxLookAngle,
            maxLookAngle
        );

        cameraTransform.localRotation =
            Quaternion.Euler(cameraPitch, 0f, effects != null ? effects.CameraRoll : 0f);
    }
}
