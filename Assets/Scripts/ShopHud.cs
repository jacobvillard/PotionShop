using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>On-screen text while playing: customer speech, short notices, active potions and what a press will do.</summary>
public sealed class ShopHud : MonoBehaviour
{
    private static ShopHud instance;

    private CanvasGroup speechGroup, toastGroup;
    private TextMeshProUGUI speaker, speech, toast, effects, hint;
    private Image shade;
    private PlayerInteraction player;
    private PotiondexController style;
    private readonly Queue<string> toasts = new Queue<string>();
    private readonly StringBuilder builder = new StringBuilder();
    private float speechEnd, toastEnd, blinkStart = -10f;
    private float fade, fadeTarget, fadeSpeed = 1f;

    private const float BlinkSeconds = 2.4f;

    public static void Say(string name, string line)
    {
        if (instance == null) return;
        instance.speaker.text = name;
        instance.speech.text = line;
        instance.speechEnd = Time.time + 2.5f + line.Length * .055f;
    }

    public static void HideSpeech()
    {
        if (instance != null) instance.speechEnd = 0f;
    }

    public static void Toast(string message)
    {
        if (instance == null || string.IsNullOrEmpty(message)) return;
        // Old news is worth less than new news.
        while (instance.toasts.Count > 2) instance.toasts.Dequeue();
        instance.toasts.Enqueue(message);
    }

    public static void Blink()
    {
        if (instance != null) instance.blinkStart = Time.time;
    }

    /// <summary>Covers or uncovers the whole screen, for stepping through a portal.</summary>
    internal static void Fade(float target, float seconds)
    {
        if (instance == null) return;
        instance.fadeTarget = target;
        instance.fadeSpeed = 1f / Mathf.Max(.01f, seconds);
    }

    private void Awake()
    {
        instance = this;
        player = FindAnyObjectByType<PlayerInteraction>();

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(1280, 720);

        shade = Panel("Sleep shade", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);

        Image box = Panel("Speech", transform, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 118f), new Vector2(760f, 124f), new Color(.1f, .07f, .14f, .88f));
        speechGroup = box.gameObject.AddComponent<CanvasGroup>();
        speaker = Text("Speaker", box.transform, 23f, new Color(.78f, .61f, 1f), new Vector2(24f, 84f), new Vector2(-24f, -10f));
        speech = Text("Line", box.transform, 22f, new Color(.95f, .92f, 1f), new Vector2(24f, 12f), new Vector2(-24f, -42f));
        speech.enableAutoSizing = true;
        speech.fontSizeMin = 16f;
        speech.fontSizeMax = 22f;

        Image notice = Panel("Notice", transform, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -58f), new Vector2(720f, 48f), new Color(.1f, .07f, .14f, .8f));
        toastGroup = notice.gameObject.AddComponent<CanvasGroup>();
        toast = Text("Message", notice.transform, 20f, new Color(1f, .93f, .74f), new Vector2(16f, 4f), new Vector2(-16f, -4f));
        toast.alignment = TextAlignmentOptions.Center;
        toast.enableAutoSizing = true;
        toast.fontSizeMin = 14f;
        toast.fontSizeMax = 20f;

        Image list = Panel("Active potions", transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(160f, -130f), new Vector2(280f, 220f), Color.clear);
        effects = Text("List", list.transform, 20f, Color.white, Vector2.zero, Vector2.zero);

        Image line = Panel("Hint", transform, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 34f), new Vector2(760f, 32f), Color.clear);
        hint = Text("Text", line.transform, 19f, new Color(.92f, .88f, 1f, .9f), Vector2.zero, Vector2.zero);
        hint.alignment = TextAlignmentOptions.Center;
        speechGroup.alpha = toastGroup.alpha = 0f;
    }

    private void Start()
    {
        style = FindAnyObjectByType<PotiondexController>();
        if (style == null || style.MenuFont == null) return;
        foreach (TextMeshProUGUI text in GetComponentsInChildren<TextMeshProUGUI>(true)) text.font = style.MenuFont;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Update()
    {
        speechGroup.alpha = Mathf.MoveTowards(speechGroup.alpha, Time.time < speechEnd ? 1f : 0f, Time.deltaTime * 5f);

        if (Time.time >= toastEnd && toasts.Count > 0)
        {
            toast.text = toasts.Dequeue();
            toastEnd = Time.time + 2.5f + toast.text.Length * .03f;
        }
        toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, Time.time < toastEnd ? 1f : 0f, Time.deltaTime * 5f);

        float blink = (Time.time - blinkStart) / BlinkSeconds;
        fade = Mathf.MoveTowards(fade, fadeTarget, Time.deltaTime * fadeSpeed);
        shade.color = new Color(.02f, .01f, .06f, Mathf.Max(fade, blink is > 0f and < 1f ? Mathf.Sin(blink * Mathf.PI) : 0f));
        effects.text = DescribeEffects();
        hint.text = DescribeHint();
    }

    private string DescribeEffects()
    {
        if (PlayerEffects.Instance == null || PlayerEffects.Instance.Active.Count == 0) return string.Empty;
        builder.Clear();
        foreach (PotionLook look in PotionCatalog.All)
        {
            if (look.Seconds <= 0f || !PlayerEffects.Instance.Active.TryGetValue(look.Effect, out float end)) continue;
            builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(Color.Lerp(look.B, Color.white, .35f))).Append('>')
                .Append(look.Recipe).Append("</color>  ").Append(Mathf.CeilToInt(end - Time.time)).AppendLine("s");
        }
        return builder.ToString();
    }

    private string DescribeHint()
    {
        if (player == null || player.IsReadingNote || MortarStation.IsAnyActive || Cursor.visible) return string.Empty;
        string interact = SettingsManager.Current?.interactKey ?? Key.E.ToString();
        Customer customer = player.AimedCustomer;
        PotionBottle held = player.HeldPotion;
        if (customer != null && customer.CanTalk)
            return held != null ? $"[{interact}] Offer {held.RecipeName}" : $"[{interact}] Talk to {customer.DisplayName}";
        if (held?.Look == null || !held.Look.IsDrinkable) return string.Empty;
        string use = SettingsManager.Current?.useBinding ?? "MouseLeft";
        return $"[{(use == "MouseLeft" ? "Left click" : use == "MouseRight" ? "Right click" : use)}] Drink {held.RecipeName}";
    }

    private static Image Panel(string name, Transform parent, Vector2 min, Vector2 max, Vector2 position, Vector2 size, Color color)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI Text(string name, Transform parent, float size, Color color, Vector2 bottomLeft, Vector2 topRight)
    {
        var text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        RectTransform rect = text.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = bottomLeft;
        rect.offsetMax = topRight;
        text.fontSize = size;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }
}
