using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Layout-safe hover effect for pause-menu buttons. This component never creates
/// children or changes scale. Assign separate decorative hover Graphics in the
/// Inspector to show them only while hovered.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(UnityEngine.UI.Button))]
public sealed class PauseMenuButtonHover : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    ISelectHandler,
    IDeselectHandler
{
    [Header("Hover targets (optional)")]
    [SerializeField] private List<UnityEngine.UI.Graphic> hoverTargetGraphics = new List<UnityEngine.UI.Graphic>();

    [Header("Recoloured content")]
    [SerializeField] private TMP_Text[] textTargets;
    [SerializeField] private UnityEngine.UI.Graphic[] iconTargets;
    [SerializeField] private Color hoverColour = new Color(1f, 0.76f, 0.31f, 1f);

    [Header("Audio")]
    [SerializeField] private AudioClip hoverSound;
    [SerializeField] private AudioClip clickSound;
    [SerializeField, Range(0f, 1f)] private float hoverVolume = 0.45f;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 0.65f;

    private UnityEngine.UI.Button button;
    private Color[] originalTextColours;
    private Color[] originalIconColours;

    private void Awake()
    {
        button = GetComponent<UnityEngine.UI.Button>();
        ConfigureAudio();
        if (textTargets == null || textTargets.Length == 0)
            textTargets = GetComponentsInChildren<TMP_Text>(true);
        CacheColours();
        Apply(false);
    }

    public void OnPointerEnter(PointerEventData eventData) => Apply(true);
    public void OnPointerExit(PointerEventData eventData) => Apply(false);
    public void OnSelect(BaseEventData eventData) => Apply(true);
    public void OnDeselect(BaseEventData eventData) => Apply(false);
    private void OnDisable() => Apply(false);

    private void CacheColours()
    {
        originalTextColours = new Color[textTargets == null ? 0 : textTargets.Length];
        for (int i = 0; i < originalTextColours.Length; i++)
            if (textTargets[i] != null) originalTextColours[i] = textTargets[i].color;

        originalIconColours = new Color[iconTargets == null ? 0 : iconTargets.Length];
        for (int i = 0; i < originalIconColours.Length; i++)
            if (iconTargets[i] != null) originalIconColours[i] = iconTargets[i].color;
    }

    public void ConfigureAudio(AudioClip newHoverSound, AudioClip newClickSound, float newHoverVolume, float newClickVolume)
    {
        hoverSound = newHoverSound;
        clickSound = newClickSound;
        hoverVolume = Mathf.Clamp01(newHoverVolume);
        clickVolume = Mathf.Clamp01(newClickVolume);
        ConfigureAudio();
    }

    private void ConfigureAudio()
    {
        if (hoverSound == null && clickSound == null)
            return;

        UIButtonAudio audio = GetComponent<UIButtonAudio>();
        if (audio == null)
            audio = gameObject.AddComponent<UIButtonAudio>();
        audio.Configure(hoverSound, clickSound, hoverVolume, clickVolume);
    }

    private void Apply(bool hovered)
    {
        bool active = hovered && button != null && button.interactable;

        foreach (UnityEngine.UI.Graphic target in hoverTargetGraphics)
        {
            // Never disable the Button's own target graphic: it is commonly the
            // raycast target, and disabling it would make the button unclickable.
            if (target != null && target != button.targetGraphic)
                target.enabled = active;
        }

        for (int i = 0; i < (textTargets == null ? 0 : textTargets.Length); i++)
        {
            if (textTargets[i] == null) continue;
            Color colour = active ? hoverColour : originalTextColours[i];
            colour.a = originalTextColours[i].a;
            textTargets[i].color = colour;
        }

        for (int i = 0; i < (iconTargets == null ? 0 : iconTargets.Length); i++)
        {
            if (iconTargets[i] == null) continue;
            Color colour = active ? hoverColour : originalIconColours[i];
            colour.a = originalIconColours[i].a;
            iconTargets[i].color = colour;
        }
    }
}
