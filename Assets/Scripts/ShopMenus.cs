using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(100)]
internal sealed class ShopMenus : MonoBehaviour
{
    private enum Page { Closed, Story, Customers, Equipment, Enchantments }

    private static readonly Color Ink = new Color(.92f, .88f, 1f);
    private static readonly Color NodeFill = new Color(.12f, .09f, .17f);
    private static readonly Color RuneAccent = new Color(.78f, .61f, 1f);

    private static readonly (string Name, string Instructions)[] Equipment =
    {
        ("Sink", "Place an empty cauldron under the tap until it locks in. Interact with the tap to fill it. Wait for the water to stop before lifting the cauldron out."),
        ("Drying box", "Place fresh petals in the drying box and leave them there until they dry. Collect the dried petals when they are ready."),
        ("Mortar", "Stage up to three matching petals or one compatible solid ingredient. Interact with the mortar, drag the ingredients into the bowl, then draw circles with the mouse to grind them. Collect the receiving bowl after the powder settles."),
        ("Oven", "Set petals on an upright tray and insert it into the oven. Interact while it cooks to try the timing check. A successful check saves time. Collect the tray when it returns."),
        ("Essence extractor", "Fit a honey or milk jar and a cauldron into the extractor. Use the handle to line up the needle with the target, then wait for the essence to collect in the cauldron."),
        ("Liquid dispenser", "Take a jar from the honey or milk cupboard and fit it into the dispenser. Put the cauldron underneath to collect the liquid."),
        ("Cauldron and staff", "Add the ingredients shown in the Potiondex (K). When the formula calls for boiling, heat the cauldron on the tripod. Aim the staff at the cauldron and use it to finish the potion.")
    };

    private PauseMenu pause;
    private PotiondexController codexStyle;
    private PlayerInteraction player;
    private UncleNote will;
    private GameObject overlay;
    private RectTransform panel;
    private RectTransform content;
    private TMP_Text title;
    private Page page;

    internal void Initialize(PauseMenu owner)
    {
        pause = owner;
        codexStyle = FindAnyObjectByType<PotiondexController>();
        player = FindAnyObjectByType<PlayerInteraction>();
        will = FindAnyObjectByType<UncleNote>();

        overlay = new GameObject("Shop menus", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(overlay, gameObject.scene);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(1000, 740);

        RectTransform shade = MakeImage((RectTransform)overlay.transform, "Backdrop", new Color32(16, 10, 19, 190));
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.sizeDelta = Vector2.zero;
        panel = MakeImage(shade, "Arcane panel", NodeFill);
        Place(panel, new Rect(-430, 315, 860, 630), new Vector2(.5f, .5f));
        codexStyle?.StyleCompanionPanel(panel.GetComponent<Image>());
        title = Label(panel, "Journal", new Rect(35, -28, 620, 54), 40);
        title.color = RuneAccent;
        Button close = AddButton(panel, "Close", new Rect(717, -31, 108, 40), () => Show(Page.Closed));
        close.image.color = PotiondexController.CloseButtonColor;
        content = NewRect(panel, "Page");
        Place(content, new Rect(35, -95, 790, 500));
        overlay.SetActive(false);
    }

    private void OnDestroy()
    {
        if (overlay != null) Destroy(overlay);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (page != Page.Closed && keyboard.escapeKey.wasPressedThisFrame)
        {
            Show(Page.Closed);
            return;
        }

        if (page == Page.Closed &&
            (pause.IsOpen || pause.HasExternalMenu || MortarStation.IsAnyActive || SkillCheck.BlocksPause ||
             (player != null && player.IsReadingNote)))
            return;

        if (keyboard.jKey.wasPressedThisFrame)
            Show(page == Page.Story || page == Page.Customers || page == Page.Equipment ? Page.Closed : Page.Story);
        else if (keyboard.lKey.wasPressedThisFrame)
            Show(page == Page.Enchantments ? Page.Closed : Page.Enchantments);
    }

    private void Show(Page next)
    {
        page = next;
        bool open = page != Page.Closed;
        overlay.SetActive(open);
        pause.SetExternalMenuCursor(open);
        if (!open) return;

        foreach (Transform child in content)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        title.text = page == Page.Enchantments ? $"Enchantments   <size=60%>Renown {ShopProgress.Renown}</size>" : "Journal";
        switch (page)
        {
            case Page.Story:
            case Page.Customers:
            case Page.Equipment:
                AddButton(content, "Story", new Rect(0, 0, 145, 42), () => Show(Page.Story)).interactable = page != Page.Story;
                AddButton(content, "Customers", new Rect(155, 0, 145, 42), () => Show(Page.Customers)).interactable = page != Page.Customers;
                AddButton(content, "Equipment", new Rect(310, 0, 145, 42), () => Show(Page.Equipment)).interactable = page != Page.Equipment;
                if (page == Page.Story) BuildStory();
                else if (page == Page.Customers) BuildCustomers();
                else BuildEquipment();
                break;
            case Page.Enchantments:
                for (int index = 0; index < EnchantmentCatalog.All.Count; index++)
                    BuildEnchantment(EnchantmentCatalog.All[index], index);
                break;
        }
    }

    private void BuildStory()
    {
        string entry = ShopProgress.Has(ShopProgress.Will) && will != null
            ? will.Message
            : "Read Alderwick’s will at the shop counter to record your first story entry.";
        TMP_Text body = Label(content, entry, new Rect(8, -65, 770, 430), 24);
        body.enableAutoSizing = true;
        body.fontSizeMin = 16;
        body.fontSizeMax = 24;
    }

    private void BuildEquipment()
    {
        TMP_Text name = Label(content, Equipment[0].Name, new Rect(268, -72, 500, 48), 32);
        TMP_Text instructions = Label(content, Equipment[0].Instructions, new Rect(268, -130, 490, 345), 25);
        for (int index = 0; index < Equipment.Length; index++)
        {
            var equipment = Equipment[index];
            AddButton(content, equipment.Name, new Rect(0, -64 - 58 * index, 230, 46), () =>
            {
                name.text = equipment.Name;
                instructions.text = equipment.Instructions;
            });
        }
    }

    private void BuildCustomers()
    {
        CustomerRequest waiting = CustomerDirector.Instance != null ? CustomerDirector.Instance.KnownRequest : null;
        var text = new System.Text.StringBuilder();
        if (waiting != null)
            text.Append("<color=#FFE0A0>").Append(waiting.Name).Append(" is at the counter, waiting for ").Append(waiting.Potion).AppendLine(".</color>\n");

        foreach (CustomerStory story in CustomerStories.Load().customers)
        {
            int step = ShopProgress.StoryStep(story.id);
            if (step == 0) continue;
            text.Append("<color=#C79CFF><size=115%>").Append(story.name).Append("</size></color>  <i>").Append(story.bio).AppendLine("</i>");
            for (int visit = 0; visit < Mathf.Min(step, story.visits.Length); visit++)
                text.Append("  ").AppendLine(story.visits[visit].journal);
            if (step < story.visits.Length && !CustomerDirector.CanBrew(story.visits[step].potion))
                text.Append("  <color=#A89BBB>Back once the ").Append(story.visits[step].potion).AppendLine(" formula is open in the Potiondex.</color>");
            text.AppendLine();
        }

        TMP_Text body = Label(content, text.Length > 0 ? text.ToString() : "Nobody has called in yet. Customers come once you have read the will.",
            new Rect(8, -62, 770, 438), 21);
        body.enableAutoSizing = true;
        body.fontSizeMin = 13;
        body.fontSizeMax = 21;
    }

    private void BuildEnchantment(Enchantment enchantment, int index)
    {
        RectTransform card = MakeImage(content, enchantment.Name, NodeFill);
        ApplyRoundedShape(card.GetComponent<Image>());
        Place(card, new Rect(index % 2 * 400, index / 2 * -72, 390, 66));
        bool ready = enchantment.IsApplied || enchantment.CanApply;
        TMP_Text name = Label(card, enchantment.Name, new Rect(14, -7, 250, 25), 20);
        name.color = enchantment.Section != null ? new Color(1f, .82f, .5f) : RuneAccent;
        TMP_Text description = Label(card, enchantment.Description, new Rect(14, -32, 252, 30), 15);
        description.enableAutoSizing = true;
        description.fontSizeMin = 11;
        description.fontSizeMax = 15;
        if (!ready) name.alpha = description.alpha = .55f;

        string caption = enchantment.IsApplied ? "Applied" : enchantment.CanApply ? "Enchant" : enchantment.Requirement;
        Button button = AddButton(card, caption, new Rect(272, -15, 106, 36), () =>
        {
            ShopProgress.Record(enchantment.Key);
            if (enchantment.Section != null) ShopHud.Toast($"{enchantment.Section} is open in the Potiondex (K).");
            Show(Page.Enchantments);
        });
        button.interactable = enchantment.CanApply;
        TMP_Text label = button.GetComponentInChildren<TMP_Text>();
        label.enableAutoSizing = true;
        label.fontSizeMin = 10;
        label.fontSizeMax = 18;
    }

    private Button AddButton(RectTransform parent, string name, Rect rect, UnityEngine.Events.UnityAction action)
    {
        RectTransform slot = MakeImage(parent, name, new Color(.31f, .21f, .44f));
        Place(slot, rect);
        Button button = slot.gameObject.AddComponent<Button>();
        button.targetGraphic = slot.GetComponent<Image>();
        ApplyRoundedShape(button.image);
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, .86f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(.85f, .77f, 1f);
        button.colors = colors;
        button.onClick.AddListener(action);
        TMP_Text label = Label(slot, name, new Rect(0, 0, rect.width, rect.height), 22);
        label.alignment = TextAlignmentOptions.Center;
        return button;
    }

    private void ApplyRoundedShape(Image image)
    {
        if (codexStyle == null) return;
        image.sprite = codexStyle.MenuShape;
        image.type = Image.Type.Sliced;
    }

    private TMP_Text Label(RectTransform parent, string value, Rect rect, float size)
    {
        RectTransform slot = NewRect(parent, "Text");
        Place(slot, rect);
        var label = slot.gameObject.AddComponent<TextMeshProUGUI>();
        if (codexStyle != null && codexStyle.MenuFont != null)
            label.font = codexStyle.MenuFont;
        label.text = value;
        label.color = Ink;
        label.fontSize = size;
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform MakeImage(RectTransform parent, string name, Color color)
    {
        RectTransform slot = NewRect(parent, name);
        slot.gameObject.AddComponent<Image>().color = color;
        return slot;
    }

    private static RectTransform NewRect(RectTransform parent, string name)
    {
        var slot = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        slot.SetParent(parent, false);
        return slot;
    }

    private static void Place(RectTransform target, Rect rect, Vector2? anchor = null)
    {
        target.anchorMin = target.anchorMax = anchor ?? Vector2.up;
        target.pivot = Vector2.up;
        target.anchoredPosition = rect.position;
        target.sizeDelta = rect.size;
    }
}
