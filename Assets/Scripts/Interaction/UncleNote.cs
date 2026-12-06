using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public sealed class UncleNote : MonoBehaviour, IInteractable
{
    [SerializeField] private PlayerInteraction reader;
    [SerializeField, TextArea(8, 16)] private string message;
    [SerializeField] private TMP_FontAsset letterFont;
    [SerializeField] private Texture2D parchmentTexture;
    [SerializeField, Min(0.2f)] private float hoverHeight = 0.45f;
    [SerializeField] private float recoveryHeight = -5f;

    private const float PageWidth = 420f;
    private const float PageHeight = 500f;
    private const float RestScale = 0.00048f;
    private RectTransform page;
    private RectTransform worldCanvas;
    private RectTransform readingCanvas;
    private TextMeshProUGUI prompt;
    private TextMeshProUGUI seal;
    private BoxCollider pickupCollider;
    private Rigidbody body;
    private Vector3 counterPosition;
    private Quaternion counterRotation;
    private bool hovering = true;
    internal string Message => message;

    [System.Serializable]
    private struct SavedPose
    {
        public Vector3 position;
        public Quaternion rotation;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        counterPosition = transform.position;
        counterRotation = transform.rotation;
        body.isKinematic = true;
        CreatePage();
    }

    private void Start()
    {
        if (ShopProgress.Has(ShopProgress.Will))
        {
            hovering = false;
            body.isKinematic = false;
            string saved = PlayerPrefs.GetString(ShopProgress.WillPose);
            if (!string.IsNullOrEmpty(saved))
            {
                SavedPose pose = JsonUtility.FromJson<SavedPose>(saved);
                body.position = pose.position;
                body.rotation = pose.rotation;
            }
            return;
        }

        Vector3 hoverPosition = counterPosition + Vector3.up * hoverHeight;
        Vector3 forward = reader != null && reader.PlayerCamera != null
            ? hoverPosition - reader.PlayerCamera.transform.position
            : Vector3.forward;
        if (forward.sqrMagnitude > 0.001f)
            body.rotation = Quaternion.LookRotation(forward);
        body.position = hoverPosition;
    }

    private void FixedUpdate()
    {
        if (hovering)
        {
            float height = hoverHeight + 0.035f * Mathf.Sin(Time.time * 2f);
            body.MovePosition(counterPosition + Vector3.up * height);
        }
        else if (!body.isKinematic && body.position.y < recoveryHeight)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = counterPosition;
            body.rotation = counterRotation;
            SavePose();
        }
    }

    private void CreatePage()
    {
        pickupCollider = GetComponent<BoxCollider>();
        var world = new GameObject("Will in shop", typeof(RectTransform), typeof(Canvas));
        worldCanvas = world.GetComponent<RectTransform>();
        worldCanvas.SetParent(transform, false);
        world.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        var overlay = new GameObject("Will reading overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        readingCanvas = overlay.GetComponent<RectTransform>();
        readingCanvas.SetParent(transform, false);
        Canvas canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(PageWidth, PageHeight) / 0.84f;

        var paper = new GameObject("Paper", typeof(RectTransform), typeof(RawImage));
        page = paper.GetComponent<RectTransform>();
        page.sizeDelta = new Vector2(PageWidth, PageHeight);
        RawImage background = paper.GetComponent<RawImage>();
        background.texture = parchmentTexture;
        // Trim the streaks at the top and bottom of OldPaper while keeping its torn sides.
        background.uvRect = new Rect(0f, 12f / 256f, 1f, 232f / 256f);
        background.color = parchmentTexture != null ? Color.white : new Color32(238, 215, 167, 255);
        background.raycastTarget = false;

        var letter = AddText("Letter", message, 24f, new Vector2(38f, 60f), new Vector2(38f, 36f));
        if (letterFont != null)
            letter.font = letterFont;
        letter.enableAutoSizing = true;
        letter.fontSizeMin = 12f;
        letter.fontSizeMax = 24f;
        seal = AddText("Seal", "●", 34f, new Vector2(31f, 15f), new Vector2(31f, 435f));
        seal.alignment = TextAlignmentOptions.Center;
        seal.color = new Color32(136, 29, 43, 255);
        prompt = AddText("Close prompt", "", 17f, new Vector2(38f, 25f), new Vector2(38f, 452f));
        prompt.alignment = TextAlignmentOptions.Center;
        AttachPage();
    }

    public void Interact()
    {
        if (reader != null)
            reader.ReadNote(this);
    }

    internal bool TryHoldUp()
    {
        if (!isActiveAndEnabled || !Application.isPlaying) return false;
        if (page == null) CreatePage();

        hovering = false;
        body.isKinematic = true;
        readingCanvas.gameObject.SetActive(true);
        page.SetParent(readingCanvas, false);
        page.anchoredPosition3D = Vector3.zero;
        page.localScale = Vector3.one;
        prompt.text = $"[{SettingsManager.Current.interactKey}] Close";
        prompt.gameObject.SetActive(true);
        seal.gameObject.SetActive(false);
        pickupCollider.enabled = false;
        ShopProgress.Record(ShopProgress.Will);
        return true;
    }

    internal void Drop()
    {
        Quaternion rotation = counterRotation;
        if (reader != null && reader.PlayerCamera != null)
        {
            Transform view = reader.PlayerCamera.transform;
            Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.01f)
                forward = Vector3.Cross(view.right, Vector3.up).normalized;

            // The front of the canvas faces local -Z, and the top points along local Y.
            rotation = Quaternion.LookRotation(Vector3.down, forward);
            Vector3 origin = view.position - Vector3.up * 0.12f;
            float distance = 0.75f;
            Vector3 halfExtents = Vector3.Scale(pickupCollider.size, transform.lossyScale) * 0.5f;
            foreach (RaycastHit hit in Physics.BoxCastAll(origin, halfExtents, forward,
                         rotation, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(reader.transform.root))
                    continue;

                distance = Mathf.Min(distance, Mathf.Max(0f, hit.distance - 0.02f));
            }

            body.position = origin + forward * distance;
        }

        Release(rotation);
        SavePose();
    }

    internal void SavePose()
    {
        if (hovering || body.isKinematic) return;
        var pose = new SavedPose { position = body.position, rotation = body.rotation };
        PlayerPrefs.SetString(ShopProgress.WillPose, JsonUtility.ToJson(pose));
        PlayerPrefs.Save();
    }

    private void Release(Quaternion rotation)
    {
        body.rotation = rotation;
        AttachPage();
        body.isKinematic = false;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }

    private void AttachPage()
    {
        if (page == null) return;

        page.SetParent(worldCanvas, false);
        page.anchoredPosition3D = Vector3.zero;
        page.localRotation = Quaternion.identity;
        page.localScale = Vector3.one * RestScale;
        prompt.gameObject.SetActive(false);
        seal.gameObject.SetActive(true);
        pickupCollider.enabled = true;
        readingCanvas.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (page != null && page.parent == readingCanvas)
            Release(counterRotation);
    }

    private TextMeshProUGUI AddText(string objectName, string text, float size, Vector2 bottomLeft, Vector2 topRight)
    {
        var textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        var label = textObject.GetComponent<TextMeshProUGUI>();
        RectTransform rect = label.rectTransform;
        rect.SetParent(page, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = bottomLeft;
        rect.offsetMax = -topRight;
        label.text = text;
        label.fontSize = size;
        label.color = new Color32(54, 33, 21, 255);
        label.raycastTarget = false;
        return label;
    }
}
