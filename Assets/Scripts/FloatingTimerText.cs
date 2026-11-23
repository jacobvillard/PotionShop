using TMPro;
using UnityEngine;

/// <summary>World-space TMP feedback that rises like a wisp of smoke and fades away.</summary>
[RequireComponent(typeof(TextMeshPro))]
public class FloatingTimerText : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float lifetime = 0.9f;
    [SerializeField, Min(0f)] private float riseDistance = 0.55f;
    [SerializeField, Min(0f)] private float swayDistance = 0.09f;
    [SerializeField] private Color textColour = new Color(1f, 0.82f, 0.3f, 1f);

    private TextMeshPro label;
    private float elapsed;
    private Vector3 startPosition;
    private float swaySeed;

    private void Awake()
    {
        label = GetComponent<TextMeshPro>();
    }

    public void Play(string value, Camera viewer)
    {
        if (label == null)
            label = GetComponent<TextMeshPro>();

        label.text = value;
        label.color = textColour;
        startPosition = transform.position;
        swaySeed = Random.value * Mathf.PI * 2f;
        if (viewer != null)
            transform.rotation = viewer.transform.rotation;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsed / lifetime);
        transform.position = startPosition + Vector3.up * riseDistance * progress +
            transform.right * Mathf.Sin(swaySeed + progress * Mathf.PI * 2f) * swayDistance * progress;

        if (Camera.main != null)
            transform.rotation = Camera.main.transform.rotation;

        Color colour = textColour;
        colour.a *= 1f - progress;
        label.color = colour;

        if (progress >= 1f)
            Destroy(gameObject);
    }
}
