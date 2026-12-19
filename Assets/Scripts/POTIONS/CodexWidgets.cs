using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Drag and wheel zoom for a tree of squares. The Potiondex and the enchantments both use it.</summary>
internal sealed class CodexPanSurface : MonoBehaviour, IDragHandler, IScrollHandler
{
    private RectTransform map;
    private PotiondexSettings settings;
    private float zoom = 1f;

    public void Initialize(RectTransform target, PotiondexSettings source)
    {
        map = target;
        settings = source;
    }

    public void OnDrag(PointerEventData eventData)
    {
        map.anchoredPosition += eventData.delta * settings.dragSpeed;
        Clamp();
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (Mathf.Approximately(eventData.scrollDelta.y, 0f)) return;
        zoom += eventData.scrollDelta.y * settings.zoomStep;
        Refit();
    }

    internal void ResetView()
    {
        zoom = settings.openingZoom;
        map.anchoredPosition = settings.openingMapPosition;
        Refit();
    }

    internal void Refit()
    {
        zoom = Mathf.Clamp(zoom, settings.minimumZoom, settings.maximumZoom);
        map.localScale = Vector3.one * zoom;
        Clamp();
    }

    private void Clamp()
    {
        if (map.parent is not RectTransform viewport) return;
        float halfViewportWidth = viewport.rect.width * .5f;
        float halfViewportHeight = viewport.rect.height * .5f;
        float halfMapWidth = map.rect.width * map.localScale.x * .5f;
        float mapHeight = map.rect.height * map.localScale.y;
        float reach = Mathf.Abs(halfViewportWidth - halfMapWidth);
        float maxY = Mathf.Max(halfViewportHeight, mapHeight - halfViewportHeight);
        map.anchoredPosition = new Vector2(Mathf.Clamp(map.anchoredPosition.x, -reach, reach),
            Mathf.Clamp(map.anchoredPosition.y, halfViewportHeight, maxY));
    }
}

/// <summary>The bordered note that follows the cursor over a square.</summary>
internal sealed class CodexTooltip : MonoBehaviour
{
    private RectTransform rect;
    private TextMeshProUGUI text;
    private PotiondexSettings settings;

    internal void Initialize(TextMeshProUGUI label, PotiondexSettings source)
    {
        rect = (RectTransform)transform;
        text = label;
        settings = source;
    }

    internal void Show(string value, Vector2 screenPosition)
    {
        text.text = value;
        Vector2 preferred = text.GetPreferredValues(400f, 0f);
        float width = Mathf.Clamp(preferred.x + 28f, 210f, 430f);
        float height = Mathf.Clamp(text.GetPreferredValues(width - 28f, 0f).y + 26f, 72f, 360f);
        rect.localScale = Vector3.one * settings.tooltipScale;
        rect.sizeDelta = new Vector2(width, height);
        text.rectTransform.sizeDelta = new Vector2(width - 28f, height - 24f);
        float scaledWidth = width * settings.tooltipScale;
        float scaledHeight = height * settings.tooltipScale;
        float x = screenPosition.x + 18f;
        float y = screenPosition.y - 18f;
        if (x + scaledWidth > Screen.width) x = screenPosition.x - scaledWidth - 18f;
        if (y - scaledHeight < 0f) y = screenPosition.y + scaledHeight + 18f;
        rect.position = new Vector2(x, y);
        gameObject.SetActive(true);
    }

    internal void Hide() => gameObject.SetActive(false);
}
