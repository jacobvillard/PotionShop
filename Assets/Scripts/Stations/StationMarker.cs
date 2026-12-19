using UnityEngine;

/// <summary>
/// The little circle at a station. It is yellow with an exclamation mark until the player has been shown how the
/// station works, and a quiet ring from then on.
/// </summary>
public sealed class StationMarker : MonoBehaviour, IInteractable
{
    [Tooltip("An id from StationGuide.")]
    [SerializeField] private string stationId;
    [Tooltip("Interacting with any of these for the first time opens the explanation as well.")]
    [SerializeField] private Transform[] parts;
    [Tooltip("Optional object the circle stays above, such as the staff.")]
    [SerializeField] private Transform follow;
    [SerializeField, Min(.02f)] private float size = .2f;
    [SerializeField, Min(.5f)] private float quietRange = 3.6f;

    private static Sprite newSprite, quietSprite;

    private SpriteRenderer picture;
    private SphereCollider shape;
    private Camera view;
    private Vector3 offset;
    private bool learned;

    public string StationId => stationId;
    internal bool IsLearned => learned;

    private void Awake()
    {
        if (follow != null) offset = transform.position - follow.position;
        picture = new GameObject("Circle").AddComponent<SpriteRenderer>();
        picture.transform.SetParent(transform, false);
        shape = gameObject.AddComponent<SphereCollider>();
        shape.isTrigger = true;
        shape.radius = size * .6f;
    }

    private void OnEnable()
    {
        StationGuide.Changed += Refresh;
        Refresh();
    }

    private void OnDisable() => StationGuide.Changed -= Refresh;

    private void Start() => view = FindAnyObjectByType<PlayerInteraction>()?.PlayerCamera;

    private void Refresh()
    {
        learned = StationGuide.IsLearned(stationId);
        picture.sprite = learned ? quietSprite ??= Draw(false) : newSprite ??= Draw(true);
        // Once learned, the circle must not stand between the crosshair and the station.
        shape.enabled = !learned;
    }

    public void Interact() => Teach();

    /// <summary>Opens the explanation when this is the first time the player touches the station behind a hit.</summary>
    internal static bool TryTeach(Collider hit)
    {
        foreach (StationMarker marker in FindObjectsByType<StationMarker>())
        {
            if (marker.learned) continue;
            foreach (Transform part in marker.parts)
            {
                if (part == null || !hit.transform.IsChildOf(part)) continue;
                marker.Teach();
                return true;
            }
        }
        return false;
    }

    private void Teach()
    {
        StationInfo station = StationGuide.Find(stationId);
        if (station == null) return;
        StationGuide.Learn(stationId);
        ShopMenus.ShowLesson(station);
    }

    private void LateUpdate()
    {
        if (follow != null) transform.position = follow.position + offset;
        if (view == null) return;

        Vector3 toCamera = view.transform.position - transform.position;
        float distance = toCamera.magnitude;
        picture.transform.rotation = Quaternion.LookRotation(-toCamera);
        float beat = learned ? 1f : 1f + Mathf.Sin(Time.time * 3.2f) * .1f;
        picture.transform.localScale = Vector3.one * (size * beat * (learned ? .55f : 1f));
        picture.transform.localPosition = Vector3.up * (learned ? 0f : Mathf.Abs(Mathf.Sin(Time.time * 1.6f)) * .03f);

        // Quiet rings fade in as the player walks up. Nothing is drawn right in front of the eyes.
        float alpha = Mathf.Clamp01((distance - .5f) * 3f);
        if (learned) alpha *= Mathf.Clamp01(quietRange - distance) * .75f;
        picture.color = new Color(1f, 1f, 1f, alpha);
    }

    private static Sprite Draw(bool isNew)
    {
        const int pixels = 128;
        var texture = new Texture2D(pixels, pixels, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        Color yellow = new Color(1f, .8f, .16f), ink = new Color(.2f, .11f, .24f), cream = new Color(1f, .95f, .8f);
        for (int y = 0; y < pixels; y++)
        for (int x = 0; x < pixels; x++)
        {
            Vector2 point = new Vector2(x + .5f, y + .5f) / pixels * 2f - Vector2.one;
            float radius = point.magnitude;
            Color colour;
            if (isNew)
            {
                colour = Color.Lerp(yellow, ink, Inside(Mathf.Abs(radius - .82f) - .05f));
                float stroke = Mathf.Max(Mathf.Abs(point.x) - Mathf.Lerp(.07f, .13f, (point.y + .1f) / .65f), Mathf.Abs(point.y - .22f) - .34f);
                float dot = (point - new Vector2(0f, -.42f)).magnitude - .12f;
                colour = Color.Lerp(colour, ink, Inside(Mathf.Min(stroke, dot)));
                colour.a = Inside(radius - .96f);
            }
            else
            {
                colour = cream;
                colour.a = Mathf.Max(Inside(Mathf.Abs(radius - .8f) - .09f), Inside(radius - .24f));
            }
            texture.SetPixel(x, y, colour);
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, pixels, pixels), new Vector2(.5f, .5f), pixels);

        // One soft pixel at the edge of a signed distance.
        static float Inside(float distance) => Mathf.Clamp01(.5f - distance * pixels * .5f);
    }
}
